using System.Collections.ObjectModel;
using LibreHardwareMonitor.Hardware;

namespace ResetExplode;

/// <summary>Encapsula o LibreHardwareMonitorLib e mantém a lista de sensores atualizada.</summary>
public sealed class SensorMonitor : IDisposable
{
    private readonly Computer _computer;
    private readonly Dictionary<string, SensorRow> _index = new();
    private volatile bool _open;

    public ObservableCollection<SensorRow> Rows { get; } = new();
    public bool IsOpen => _open;

    internal static bool SafeForLoad(float? temperature, double limit) =>
        temperature is float t && float.IsFinite(t) && t > 0 && t < limit;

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
            _computer.Open();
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
        if (!Fresh) readings.Clear();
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

    private static void Walk(IHardware hw, List<Reading> readings)
    {
        try
        {
            hw.Update();
            foreach (var s in hw.Sensors)
                readings.Add(new(s.Identifier.ToString(), hw.Name, s.Name, s.SensorType, hw.HardwareType, s.Value, s.Min, s.Max));
            foreach (var sub in hw.SubHardware) Walk(sub, readings);
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Nexus: {0}", ex.Message); }
    }

    /// <summary>Temperatura principal da CPU: maior leitura válida entre os sensores de CPU.</summary>
    public float? CpuTemperature
    {
        get
        {
            var temps = Rows.Where(r => r.HardwareType == HardwareType.Cpu
                                     && r.Type == SensorType.Temperature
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

    /// <summary>
    /// Driver PawnIO (necessário para temperatura/consumo da CPU via MSR/SMN).
    /// A biblioteca procura exatamente esta chave de desinstalação.
    /// </summary>
    public static bool IsPawnIOInstalled
    {
        get
        {
            using var hklm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine,
                                                                     Microsoft.Win32.RegistryView.Registry64);
            using var key = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO");
            return key != null;
        }
    }

    public static bool IsElevated =>
        new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    public enum CpuSensorProblem { None, NotElevated, PawnIOMissing, ReadFailed }

    /// <summary>Por que a temperatura/consumo da CPU não aparecem (o motivo mais provável primeiro).</summary>
    public CpuSensorProblem DiagnoseCpuSensors()
    {
        if (CpuTemperature != null) return CpuSensorProblem.None;
        if (!IsElevated) return CpuSensorProblem.NotElevated;
        if (!IsPawnIOInstalled) return CpuSensorProblem.PawnIOMissing;
        return CpuSensorProblem.ReadFailed;
    }

    public static string Explain(CpuSensorProblem p) => p switch
    {
        CpuSensorProblem.NotElevated =>
            "O NEXUS não está rodando como administrador, e o Windows só libera os sensores internos da CPU " +
            "nesse modo. Feche e abra de novo aceitando o pedido de administrador.",
        CpuSensorProblem.PawnIOMissing =>
            "Falta o driver PawnIO, que lê a temperatura e o consumo da CPU. Ele é gratuito, assinado e usado também " +
            "pelo LibreHardwareMonitor e pelo FanControl. Depois de instalar, feche e abra o NEXUS.",
        CpuSensorProblem.ReadFailed =>
            "O PawnIO está instalado, mas a leitura falhou. Se acabou de instalar, reinicie o PC. Se continuar, " +
            "confira se o antivírus não bloqueou o driver ou se a CPU é muito antiga/recente para a biblioteca de sensores.",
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
