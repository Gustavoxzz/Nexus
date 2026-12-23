using System.IO;
using System.Collections.ObjectModel;
using LibreHardwareMonitor.Hardware;

namespace ResetExplode;

/// <summary>Encapsula o LibreHardwareMonitorLib e mantém a lista de sensores atualizada.</summary>
public sealed partial class SensorMonitor : IDisposable
{
    private readonly Computer _computer;
    private readonly Dictionary<string, SensorRow> _index = new();
    private volatile bool _open;
    private volatile string? _openFailure;
    private volatile string? _cpuFailure;

    public ObservableCollection<SensorRow> Rows { get; } = new();
    public bool IsOpen => _open;

    internal static bool SafeForLoad(float? temperature, double limit) =>
        temperature is float t && float.IsFinite(t) && t > 0 && t < limit;

    internal static bool MustStopCpu(bool fresh, float? value, double limit) =>
        !fresh || !SafeForLoad(value, limit);

    public SensorMonitor()
    {
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsMotherboardEnabled = true,
            IsStorageEnabled = true,
            IsNetworkEnabled = true,
            IsControllerEnabled = true
        };
    }

    /// <summary>Detecta o hardware (leva de 0,5 a alguns segundos) fora da thread da janela. Até terminar, Refresh não faz nada.</summary>
    private readonly object _gate = new();
    private volatile bool _disposed;
    private Task? _poll;
    private long? _last;
    internal bool Fresh => _last is long t && Environment.TickCount64 - t < 4000;

    internal bool ExpireStaleReadings()
    {
        if (_last == null || Fresh) return false;
        _last = null;
        foreach (var row in Rows) row.Update(null, null, null);
        return true;
    }

    public Task OpenAsync() => Task.Run(() =>
    {
        lock (_gate)
        {
            if (_disposed) return;
            try { _computer.Open(); }
            catch (Exception ex) { _openFailure = ex.GetType().Name; throw; }
            _open = true;
        }
    });

    private readonly record struct Reading(string Id, string Hardware, string Name, SensorType Type,
        HardwareType Device, float? Value, float? Min, float? Max);

    // Chamado pelo Dispatcher. Só a captura nativa roda no worker.
    public Task RefreshAsync() => _poll is { IsCompleted: false } ? _poll : _poll = PollAsync();

    private async Task PollAsync()
    {
        if (!_open || _disposed) return;
        long started = Environment.TickCount64;
        var readings = new List<Reading>();
        await Task.Run(() =>
        {
            lock (_gate)
            {
                if (_disposed) return;
                try { foreach (var hw in _computer.Hardware) Walk(hw, readings); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Nexus: {0}", ex.Message); }
            }
        });
        if (_disposed) return;
        _last = started;
        _sampleTime = DateTimeOffset.Now.AddMilliseconds(started - Environment.TickCount64);
        if (!Fresh) readings.Clear();
        readings.RemoveAll(s => s.Device == HardwareType.Cpu && s.Type == SensorType.Temperature &&
            s.Name is "Core Max" or "Core Average");
        var missing = new HashSet<string>(_index.Keys);
        foreach (var s in readings)
        {
            if (!_index.TryGetValue(s.Id, out var row))
            {
                row = new SensorRow { Id = s.Id, Hardware = s.Hardware, Name = s.Name,
                    Category = SensorRow.CategoryName(s.Type), Type = s.Type, HardwareType = s.Device };
                _index[s.Id] = row;
                Rows.Add(row);
            }
            row.Update(s.Value, s.Min, s.Max);
            missing.Remove(s.Id);
        }
        foreach (var id in missing) _index[id].Update(null, null, null);
    }

    private void Walk(IHardware hw, List<Reading> readings)
    {
        try
        {
            hw.Update();
            if (hw.HardwareType == HardwareType.Cpu) _cpuFailure = null;
            foreach (var s in hw.Sensors)
                readings.Add(new(s.Identifier.ToString(), hw.Name, s.Name, s.SensorType, hw.HardwareType, s.Value, s.Min, s.Max));
            foreach (var sub in hw.SubHardware) Walk(sub, readings);
        }
        catch (Exception ex)
        {
            if (hw.HardwareType == HardwareType.Cpu) _cpuFailure = ex.GetType().Name;
            System.Diagnostics.Trace.TraceWarning("Nexus: {0}", ex.Message);
        }
    }

    /// <summary>Temperatura principal da CPU: maior leitura válida entre os sensores de CPU.</summary>
    public float? CpuTemperature
    {
        get
        {
            var temps = Rows.Where(r => r.HardwareType == HardwareType.Cpu
                                     && r.Type == SensorType.Temperature
                                     // IntelCpu 0.9.6 retains aggregates when all core reads fail.
                                     && r.Name is not ("Core Max" or "Core Average")
                                     && !r.IsMargin
                                     && r.RawValue is > 0).ToList();
            return temps.Max(r => r.RawValue);
        }
    }

    /// <summary>Carga total da CPU em %.</summary>
    public float? CpuLoad => Rows.FirstOrDefault(r => r.HardwareType == HardwareType.Cpu
                                                   && r.Type == SensorType.Load
                                                   && r.Name == "CPU Total")?.RawValue;

    /// <summary>Consumo do pacote da CPU em W.</summary>
    public float? CpuPower => Rows.FirstOrDefault(r => r.HardwareType == HardwareType.Cpu
                                                    && r.Type == SensorType.Power
                                                    && r.Name.Contains("Package"))?.RawValue;

    internal static CpuSensorProblem ClassifyPawn(bool? service, bool? uninstall) =>
        service == false && uninstall == false ? CpuSensorProblem.PawnIOMissing :
        service == true || uninstall == true ? CpuSensorProblem.ReadFailed : CpuSensorProblem.Unknown;

    private static CpuSensorProblem ProbePawn()
    {
        try
        {
            using var root = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine,
                Microsoft.Win32.RegistryView.Registry64);
            // A registered driver can live in DriverStore with no uninstall entry.
            using var driver = root.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO");
            if (driver != null) return ClassifyPawn(true, null);
            using var setup = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO");
            return ClassifyPawn(false, setup != null);
        }
        catch (Exception) { return CpuSensorProblem.Unknown; }
    }

    internal void RecordDiagnosis(CpuSensorProblem problem)
    {
        var cpu = Rows.Where(r => r.HardwareType == HardwareType.Cpu).ToArray();
        var summary = $"LHM={typeof(Computer).Assembly.GetName().Version} admin={IsElevated} open={IsOpen} " +
            $"fresh={Fresh} init={_openFailure ?? "-"} update={_cpuFailure ?? "-"} cpuRows={cpu.Length} " +
            $"tempRows={cpu.Count(r => r.Type == SensorType.Temperature)} cpuC={CpuTemperature} reason={problem}";
        _ = Task.Run(() => LogBlocked(summary));
    }

    private static void LogBlocked(string summary)
    {
        try
        {
            using var search = new System.Management.ManagementObjectSearcher(
                "SELECT State, PathName FROM Win32_SystemDriver WHERE Name='PawnIO'");
            using var results = search.Get();
            summary += $" drivers={results.Count}";
            foreach (System.Management.ManagementObject driver in results)
            {
                using (driver)
                {
                    var path = driver["PathName"] as string;
                    summary += $" state={driver["State"]} driverStore={path?.Contains("DriverStore", StringComparison.OrdinalIgnoreCase)}";
                }
            }
        }
        catch (Exception ex) { summary += " wmi=" + ex.GetType().Name; }
        try
        {
            Directory.CreateDirectory(AppSettings.Folder);
            File.AppendAllText(Path.Combine(AppSettings.Folder, "sensors.log"), $"{DateTimeOffset.Now:O} {summary}{Environment.NewLine}");
        }
        catch (Exception) { System.Diagnostics.Trace.TraceWarning(summary); }
    }

    public static bool IsElevated =>
        new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    public enum CpuSensorProblem { None, NotElevated, PawnIOMissing, ReadFailed, Unknown, Starting, Stale, InitFailed }

    /// <summary>Por que a temperatura/consumo da CPU não aparecem (o motivo mais provável primeiro).</summary>
    public CpuSensorProblem DiagnoseCpuSensors()
    {
        if (_openFailure != null) return CpuSensorProblem.InitFailed;
        if (!IsOpen || _poll == null) return CpuSensorProblem.Starting;
        if (!Fresh) return CpuSensorProblem.Stale;
        if (CpuTemperature != null) return CpuSensorProblem.None;
        if (!IsElevated) return CpuSensorProblem.NotElevated;
        return ProbePawn();
    }

    public static string Explain(CpuSensorProblem p) => p switch
    {
        CpuSensorProblem.NotElevated => "CPU sem temperatura. Use ADMIN para reabrir o Nexus e verificar o acesso aos sensores.",
        CpuSensorProblem.PawnIOMissing => "PawnIO não detectado no serviço nem na lista de instalação. Confirme a instalação antes de prosseguir.",
        CpuSensorProblem.ReadFailed => "PawnIO registrado, mas sem temperatura válida da CPU. Se o serviço iniciou depois do Nexus, reabra o aplicativo para reinicializar os sensores.",
        CpuSensorProblem.Unknown => "Não foi possível verificar o registro do PawnIO. Confira as permissões.",
        CpuSensorProblem.Starting => "Aguarde a primeira coleta dos sensores.",
        CpuSensorProblem.Stale => "Coleta térmica atrasada. Aguarde uma leitura recente.",
        CpuSensorProblem.InitFailed => "Falha ao inicializar os sensores. Consulte sensors.log.",
        _ => ""
    };

    public void Dispose()
    {
        _disposed = true;
        lock (_gate)
        {
            if (!_open) return;
            _open = false;
            try { _computer.Close(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Nexus: {0}", ex.Message); }
        }
    }
}
