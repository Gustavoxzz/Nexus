namespace Nexus.Core;
/// <summary>Bounded in-memory history; missing and nonfinite observations are excluded.</summary>
public sealed class SensorSeries
{
    private readonly Queue<double> _values = new();
    public DateTimeOffset LastSeen { get; private set; }
    public int Count => _values.Count;
    public void Add(double? value, DateTimeOffset at)
    {
        LastSeen = at;
        if (value is not { } n || !double.IsFinite(n)) return;
        _values.Enqueue(n);
        while (_values.Count > 60) _values.Dequeue();
    }
    public (double Minimum, double Mean, double Maximum)? Statistics() => _values.Count == 0 ? null : (_values.Min(), _values.Average(), _values.Max());
    public string Trend()
    {
        if (_values.Count == 0) return "";
        const string levels = "▁▂▃▄▅▆▇█";
        double min = _values.Min(), max = _values.Max();
        return new string(_values.Select(x => levels[max == min ? 3 : Math.Clamp((int)((x - min) / (max - min) * 7), 0, 7)]).ToArray());
    }
}
