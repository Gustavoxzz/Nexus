namespace ResetExplode;

/// <summary>O prazo expira fora do Dispatcher. A ação só sinaliza cancelamento, sem tocar na janela.</summary>
internal sealed class LoadGuard : IDisposable
{
    private readonly CancellationTokenSource _deadline = new();
    private readonly CancellationTokenRegistration _registration;
    private readonly int _ms;
    private bool _disposed;
    internal bool Expired => _deadline.IsCancellationRequested;

    internal LoadGuard(Action stop, int ms = 5000)
    {
        _ms = ms;
        _registration = _deadline.Token.Register(stop);
        Pulse();
    }

    internal void Pulse()
    {
        if (!_disposed && !Expired) _deadline.CancelAfter(_ms);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _registration.Dispose();
        _deadline.Dispose();
    }
}
