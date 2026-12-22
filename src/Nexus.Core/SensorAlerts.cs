namespace Nexus.Core;
public sealed record SensorAlertRule(string Key, double Threshold, double Hysteresis);
public sealed record SensorAlertObservation(string Key, bool Active, bool Known, double? Value);
/// <summary>Display-only threshold state with hysteresis; unknown readings never clear an active state.</summary>
public sealed class SensorAlertTracker
{
    private readonly Dictionary<string, bool> _active = new(StringComparer.Ordinal);
    public SensorAlertObservation Observe(SensorAlertRule rule, double? reading)
    {
        bool previous = _active.GetValueOrDefault(rule.Key);
        if (reading is not { } value || !double.IsFinite(value)) return new(rule.Key, previous, false, null);
        bool active = previous ? value >= rule.Threshold - rule.Hysteresis : value >= rule.Threshold;
        _active[rule.Key] = active;
        return new(rule.Key, active, true, value);
    }
    public void KeepOnly(IEnumerable<string> keys)
    {
        var keep = keys.ToHashSet(StringComparer.Ordinal);
        foreach (var key in _active.Keys.Where(key => !keep.Contains(key)).ToArray()) _active.Remove(key);
    }
}
