namespace ResetExplode;

// The collector checks every delivered sample. An independent deadline covers a stuck collector.
internal sealed class LoadGuard : IDisposable
{
    private readonly object _sync = new();
    private readonly Action _stop;
    private readonly int _ms;
    private readonly Thread _thread;
    private readonly string _id = Guid.NewGuid().ToString("N")[..10];
    private readonly string _module;
    private long _stamp, _logged;
    private bool _disposed;
    private volatile string? _reason;
    internal string? Reason => _reason;
    internal bool Expired => Reason != null;
    internal Action? Release;
    internal string Latest = "sem amostra";

    internal LoadGuard(Action stop, int ms = 5000, string module = "benchmark")
    {
        _stop=stop;
        _ms=ms;
        _module=module;
        _stamp=Environment.TickCount64;
        _thread=new Thread(Watch) { IsBackground=true, Name="Nexus · supervisor" };
        _thread.Start();
    }

    internal void Write(string text, bool error=false) => JournalLog.Write(_module, _id+" "+text,error);
    internal void Pulse() => Accept(Environment.TickCount64,null,"pulso");

    internal void Accept(long stamp, string? reason, string detail)
    {
        lock (_sync)
        {
            if (_disposed || Expired) return;
            long now=Environment.TickCount64;
            Latest=detail;
            if (now-_stamp>=_ms || now-stamp>=_ms || stamp>now)
                reason="Leitura térmica vencida ou coleta bloqueada.";
            if (reason!=null) { Abort(reason); return; }
            _stamp=stamp;
            if (_logged==0 || now-_logged>=10000) { _logged=now; Write("supervisão "+detail); }
            Monitor.PulseAll(_sync);
        }
    }

    private void Abort(string reason)
    {
        _reason=reason;
        try { _stop(); } catch (Exception e) { Write(e.GetType().Name,true); }
        Write($"{reason} idadeMs={Environment.TickCount64-_stamp} {Latest}",true);
        Monitor.PulseAll(_sync);
    }

    private void Watch()
    {
        lock (_sync)
            while (!_disposed && !Expired)
            {
                long left=_ms-(Environment.TickCount64-_stamp);
                if (left<=0) { Abort("Leitura térmica vencida ou coleta bloqueada."); return; }
                Monitor.Wait(_sync,(int)left);
            }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed=true;
            Monitor.PulseAll(_sync);
        }
        Release?.Invoke();
        Write($"fim da supervisão · {Reason ?? "encerrada"} · {Latest}");
    }
}
