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
    private readonly ManualResetEventSlim _shutdown = new();
    private volatile bool _disposed;
    private Thread? _worker;
    private readonly TaskCompletionSource _ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
    private long? _last;
    internal bool Fresh => _last is long t && Environment.TickCount64 - t < 4000;
    internal bool ExpireStaleReadings()
    {
        if (_last == null || Fresh) return false;
        _last = null;
        foreach (var row in Rows) row.Update(null, null, null);
        return true;
    }

    internal readonly record struct Reading(string Id, string Hardware, string Name, SensorType Type,
        HardwareType Device, float? Value, float? Min, float? Max);
    private sealed record Sample(long Start, long Duration, Reading[] Values, string? Error)
    {
        internal float? Cpu => Values.Where(r=>r.Device==HardwareType.Cpu && r.Type==SensorType.Temperature &&
            !r.Name.Contains("Distance to TjMax",StringComparison.OrdinalIgnoreCase) && r.Value is >0).Max(r=>r.Value);
        internal float? Core(GpuInfo? target)
        {
            if(target==null) return null;
            var type=target.Vendor switch {"Intel"=>HardwareType.GpuIntel,"AMD"=>HardwareType.GpuAmd,
                "NVIDIA"=>HardwareType.GpuNvidia,_=>(HardwareType)(-1)};
            var rows=Values.Where(r=>r.Device==type && r.Type==SensorType.Temperature && r.Name=="GPU Core" &&
                r.Hardware.Equals(target.Name,StringComparison.OrdinalIgnoreCase)).ToArray();
            return rows.Length==1?rows[0].Value:null;
        }
    }
    private volatile Sample? _sample;
    private readonly object _subscription=new();
    private volatile Action<Sample>? _observe;
    private long _attempt=-1,_success=-1,_valid=-1;
    private static string Age(long time)=>time<0?"—":(Environment.TickCount64-time)+" ms";
    internal string Timing => $"Tentativa {Age(Interlocked.Read(ref _attempt))} · sucesso {Age(Interlocked.Read(ref _success))} · CPU válida {Age(Interlocked.Read(ref _valid))} · duração {_sample?.Duration} ms · erro {_sample?.Error ?? "—"}";

    internal LoadGuard Protect(Action stop,bool cpu,bool gpu,GpuInfo? target,double cl,double gl,string module)
    {
        var guard=new LoadGuard(stop,4000,module);
        guard.Write($"início CPU={cpu} GPU={gpu} limites={cl}/{gl}");
        void Observe(Sample s)
        {
            float? c=s.Cpu,g=s.Core(target);
            string? reason=cpu && s.Error!=null ? "Erro de coleta · "+s.Error : StressPolicy.Block(cpu,gpu,true,c,g,cl,gl);
            guard.Accept(s.Start,reason,$"cpu={c} gpu={g} duraçãoMs={s.Duration} erro={s.Error ?? "-"}");
        }
        lock(_subscription)
        {
            if (_observe!=null)
            {
                guard.Accept(Environment.TickCount64,"Supervisor já ocupado.","");
                return guard;
            }
            _observe=Observe;
            guard.Release=()=>{lock(_subscription) if(_observe==Observe) _observe=null;};
            if(_sample is Sample sample) Observe(sample);
            else guard.Accept(Environment.TickCount64,"Sem amostra térmica.","");
        }
        return guard;
    }

    public Task OpenAsync()
    {
        if(_worker==null)
        {
            _worker=new Thread(Collect) { Name="Nexus · sensores", IsBackground=true };
            _worker.Start();
        }
        return _ready.Task;
    }

    // Tests provide readings without opening LHM or accessing any physical device.
    private readonly Func<Reading[]>? _source;
    internal SensorMonitor(Func<Reading[]> source):this() => _source=source;

    private void Collect()
    {
        try
        {
            if(_source==null) _computer.Open();
            _open=true;
            while(!_disposed)
            {
                long started=Environment.TickCount64;
                Interlocked.Exchange(ref _attempt,started);
                List<Reading> values=[];
                string? failure=null;
                try
                {
                    if(_source!=null) values.AddRange(_source());
                    else foreach(var hw in _computer.Hardware)
                    {
                        if (_observe!=null && hw.HardwareType is not (HardwareType.Cpu or HardwareType.GpuAmd or HardwareType.GpuNvidia or HardwareType.GpuIntel)) continue;
                        Walk(hw,values);
                    }
                }
                catch(Exception e) { values.Clear(); failure=e.GetType().Name; }
                values.RemoveAll(s=>s.Device==HardwareType.Cpu && s.Type==SensorType.Temperature && s.Name is "Core Max" or "Core Average");
                long duration=Environment.TickCount64-started;
                var next=new Sample(started,duration,values.ToArray(),failure??_cpuFailure);
                if(duration<4000 && next.Error==null && values.Count>0) Interlocked.Exchange(ref _success,started);
                if(duration<4000 && next.Cpu is >0) Interlocked.Exchange(ref _valid,started);
                lock(_subscription) { _sample=next; _observe?.Invoke(next); }
                _ready.TrySetResult();
                if(next.Error!=null || duration>=4000) JournalLog.Write("sensors",Timing,true);
                if(_shutdown.Wait((int)Math.Max(100,900-duration))) break;
            }
        }
        catch(Exception e)
        {
            _openFailure=e.GetType().Name;
            _ready.TrySetException(e);
            JournalLog.Write("sensors",_openFailure,true);
        }
        finally { _open=false; try { if(_source==null) _computer.Close(); } catch(Exception e) { JournalLog.Write("sensors",e.GetType().Name,true); } }
    }

    public Task RefreshAsync()
    {
        if (!_open || _sample is not Sample sample || _disposed) { ExpireStaleReadings(); return Task.CompletedTask; }
        _last=sample.Start;
        _sampleTime=DateTimeOffset.Now.AddMilliseconds(sample.Start-Environment.TickCount64);
        if(ExpireStaleReadings()) return Task.CompletedTask;
        var readings=sample.Values;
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
        return Task.CompletedTask;
    }

    private void Walk(IHardware hw, List<Reading> readings)
    {
        int checkpoint=readings.Count;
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
            readings.RemoveRange(checkpoint,readings.Count-checkpoint);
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
        JournalLog.Write("sensors",summary,problem!=CpuSensorProblem.None);
    }

    public static bool IsElevated =>
        new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    public enum CpuSensorProblem { None, NotElevated, PawnIOMissing, ReadFailed, Unknown, Starting, Stale, InitFailed }

    /// <summary>Por que a temperatura/consumo da CPU não aparecem (o motivo mais provável primeiro).</summary>
    public CpuSensorProblem DiagnoseCpuSensors()
    {
        if (_openFailure != null) return CpuSensorProblem.InitFailed;
        if (!IsOpen || _sample == null) return CpuSensorProblem.Starting;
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
        _shutdown.Set();
        _worker?.Join(1500);
    }
}
