namespace Nexus.Core;

/// <summary>Amostras locais para o gráfico; valores ausentes permanecem ausentes.</summary>
public sealed record DashboardPoint(DateTimeOffset At, double? CpuLoad, double? GpuLoad, double? CpuTemperature, double? GpuTemperature, double? CpuPower, double? GpuPower, double? CpuClock, double? GpuClock);
public static class DashboardSeries
{
    public static DashboardPoint Capture(Snapshot snapshot, IEnumerable<SensorSample> sensors, int interval)
    {
        var now = DateTimeOffset.UtcNow;
        double? Read(string group, string unit, string category, string preferred)
        {
            var matches = sensors.Where(s => s.Source == "LibreHardwareMonitor" && s.Name.StartsWith(group, StringComparison.OrdinalIgnoreCase) && s.Unit == unit && s.Category == category && SensorQuality.IsUsable(s, now, interval));
            return matches.OrderByDescending(s => s.Name.Contains(preferred, StringComparison.OrdinalIgnoreCase)).Select(s => s.Value).FirstOrDefault();
        }
        double? cpu = ReadingFreshness.IsFresh(snapshot.CpuPercent.At, now, interval) && snapshot.CpuPercent.Status == "Disponível" && snapshot.CpuPercent.Value is >= 0 and <= 100 ? snapshot.CpuPercent.Value : null;
        return new(now, cpu, Read("Gpu", "%", "Load", "GPU Core"), Read("Cpu ·", "°C", "Temperature", "Package"), Read("Gpu", "°C", "Temperature", "GPU Core"), Read("Cpu ·", "W", "Power", "Package"), Read("Gpu", "W", "Power", "GPU"), Read("Cpu ·", "MHz", "Clock", "Core"), Read("Gpu", "MHz", "Clock", "GPU Core"));
    }
    public static (double? Cpu, double? Gpu) Select(DashboardPoint point, string metric) => metric switch
    {
        "temperature" => (point.CpuTemperature, point.GpuTemperature), "power" => (point.CpuPower, point.GpuPower), "frequency" => (point.CpuClock, point.GpuClock), _ => (point.CpuLoad, point.GpuLoad)
    };
}
public static class SensorCategory
{
    public static string Of(SensorSample sample) => sample.Category ?? (sample.Unit switch { "°C" => "Temperature", "MHz" => "Clock", "%" => "Load", "W" => "Power", "V" => "Voltage", "A" => "Current", "RPM" => "Fan", _ => "Other" });
    public static bool Matches(SensorSample sample, string filter) => filter == "All" || Of(sample) == filter;
}
