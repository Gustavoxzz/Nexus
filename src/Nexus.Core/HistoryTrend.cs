namespace Nexus.Core;
public static class HistoryTrend
{
    public static (double Minimum, double Mean, double Maximum)? Statistics(IEnumerable<double?> values)
    {
        var available = values.Where(v => v is { } x && double.IsFinite(x) && x >= 0 && x <= 100).Select(v => v!.Value).ToArray();
        return available.Length == 0 ? null : (available.Min(), available.Average(), available.Max());
    }
    /// <summary>CPU scale is always 0–100%; missing or invalid values are dots.</summary>
    public static string Cpu(IEnumerable<double?> values)
    {
        const string levels = "▁▂▃▄▅▆▇█";
        return new string(values.Select(v => v is { } x && double.IsFinite(x) && x >= 0 && x <= 100 ? levels[Math.Min(7, (int)(x * 8 / 100))] : '·').ToArray());
    }
}
