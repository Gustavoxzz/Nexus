using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace ResetExplode;

public sealed record FrameStats(int ProcessId, string ProcessName, double Fps, double FrameTimeMs, double Low1Fps,
                                IReadOnlyList<double> RecentFrameTimes)
{
    public double? LowPointOneFps { get; init; }
    public string Lows => (Low1Fps>0 ? $"1% low {Low1Fps:0}" : "1% low —") +
        (LowPointOneFps is double v ? $" · 0,1% low {v:0}" : "");
}

/// <summary>Chamadas Present aceitas pelo runtime, sem inferir exibição física.</summary>
public sealed class FrameMonitor : IDisposable
{
    private readonly string SessionName = "Nexus-Wpf-Frames-" + Guid.NewGuid().ToString("N");
    private static readonly Guid DxgiProvider = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    private static readonly Guid D3D9Provider = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");
    private const int DxgiPresentStart = 42, D3D9PresentStart = 1;
    private const double HistoryMs = 10_000; // janela para o 1% low

    private TraceEventSession? _session;
    private Thread? _thread;
    private readonly object _lock = new();
    private readonly Dictionary<(int Pid,int Thread,bool Dxgi),(ulong Chain,double Start)> pending=new();
    private readonly Dictionary<(int Pid,bool Dxgi,ulong Chain),Series> streams=new();
    private sealed class Series
    {
        internal readonly Queue<double> Times=new();
        internal double Last=double.NegativeInfinity;
        internal long Seen;
    }
    private long nextSweep;

    public bool Running => _thread?.IsAlive == true;
    public string? Error { get; private set; }

    public void Start()
    {
        if (Running) return;
        try
        {
            // Opção Create derruba uma sessão antiga com o mesmo nome (ex.: app fechado à força).
            _session = new TraceEventSession(SessionName, TraceEventSessionOptions.Create) { StopOnDispose = true };
            _session.EnableProvider(DxgiProvider, TraceEventLevel.Informational, ulong.MaxValue, null);
            _session.EnableProvider(D3D9Provider, TraceEventLevel.Informational, ulong.MaxValue, null);
            _session.Source.AllEvents += OnEvent;
            var source = _session.Source;
            _thread = new Thread(() =>
            {
                try { source.Process(); }
                catch (Exception ex) { Error = ex.Message; }
            }) { IsBackground = true, Name = "ETW frames" };
            _thread.Start();
            Error = null;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            try { _session?.Dispose(); } catch (Exception cleanup) { Error = cleanup.Message; }
            _session = null;
        }
    }

    private void OnEvent(TraceEvent e)
    {
        int id = (int)e.ID;
        bool dxgi=e.ProviderGuid==DxgiProvider;
        if(!dxgi && e.ProviderGuid!=D3D9Provider) return;
        int start=dxgi?DxgiPresentStart:D3D9PresentStart;
        if(id!=start && id!=start+1) return;
        // DXGI and D3D9 v0 Start use a 64-bit chain followed by 32-bit flags.
        if(e.Version!=0 || e.EventDataLength<(id==start?12:4)) return;
        var data=e.EventData();
        Observe(e.ProcessID,e.ThreadID,dxgi,id==start,e.TimeStampRelativeMSec,
            id==start?BitConverter.ToUInt64(data,0):0,BitConverter.ToUInt32(data,id==start?8:0));
    }

    internal void Observe(int pid,int tid,bool dxgi,bool start,double ms,ulong chain,uint flagsOrResult)
    {
        var thread=(pid,tid,dxgi);
        lock(_lock)
        {
            if(start)
            {
                pending.Remove(thread);
                if(chain==0 || (flagsOrResult & (dxgi?1u:4u))!=0) return;
                if(pending.Count>=4096) pending.Clear();
                pending[thread]=(chain,ms);
                return;
            }
            if(!pending.Remove(thread,out var request) || flagsOrResult!=0 || ms<request.Start) return;
            long now=Stopwatch.GetTimestamp();
            if(now>=nextSweep)
            {
                foreach(var key in streams.Where(k=>Stopwatch.GetElapsedTime(k.Value.Seen,now).TotalSeconds>12).Select(k=>k.Key).ToArray())
                    streams.Remove(key);
                nextSweep=now+Stopwatch.Frequency*5;
            }
            var keyId=(pid,dxgi,request.Chain);
            if(!streams.TryGetValue(keyId,out var series))
            {
                if(streams.Count>=512) return;
                streams.Add(keyId,series=new());
            }
            double t=request.Start;
            if(t<=series.Last) return;
            if(t-series.Last>2000) series.Times.Clear();
            series.Last=t;
            series.Seen=now;
            series.Times.Enqueue(t);
            while(series.Times.Count>20000 || series.Times.Peek()<t-HistoryMs) series.Times.Dequeue();
        }
    }

    public FrameStats? GetStats(int pid)
    {
        double[] ts;
        lock(_lock)
        {
            var candidates=streams.Where(x=>x.Key.Pid==pid && Stopwatch.GetElapsedTime(x.Value.Seen).TotalSeconds<2)
                .Select(x=>x.Value).ToArray();
            if(candidates.Length==0) return null;
            double cutoff=candidates.Max(x=>x.Last)-1000;
            var best=candidates.Where(x=>x.Times.Count>=3 && x.Last>=cutoff)
                .OrderByDescending(x=>x.Times.Count(t=>t>=cutoff))
                .ThenByDescending(x=>x.Last).FirstOrDefault();
            if(best==null) return null;
            ts=best.Times.ToArray();
        }
        int first=Array.FindIndex(ts,x=>x>=ts[^1]-1000);
        if(first>=ts.Length-1) return null;
        double mean=(ts[^1]-ts[first])/(ts.Length-first-1);
        double[] intervals=new double[ts.Length-1];
        for(int i=0;i<intervals.Length;i++) intervals[i]=ts[i+1]-ts[i];
        var recent=intervals.TakeLast(120).ToArray();
        Array.Sort(intervals);
        double? Low(int fraction)=>intervals.Length<fraction ? null :
            1000/intervals[(int)Math.Ceiling(intervals.Length*(1-1d/fraction))-1];
        return new FrameStats(pid,ProcessName(pid),1000/mean,mean,Low(100)??0,recent){LowPointOneFps=Low(1000)};
    }

    /// <summary>Estatísticas do programa em primeiro plano (o jogo que está na tela).</summary>
    public FrameStats? GetForegroundStats()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid == 0 || pid == Environment.ProcessId ? null : GetStats((int)pid);
    }

    private static string ProcessName(int pid)
    {
        try { using var process = Process.GetProcessById(pid); return process.ProcessName; }
        catch { return $"PID {pid}"; }
    }

    public void Dispose()
    {
        try { _session?.Source.StopProcessing(); } catch { }
        try { _session?.Dispose(); } catch (Exception ex) { Error = ex.Message; }
        _session = null;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
}
