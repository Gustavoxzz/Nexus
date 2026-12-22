namespace Nexus.Core;

/// <summary>A value read from the OS, never inferred from its absence.</summary>
public sealed record HardwareFact(string Category, string Name, string? Value, string Source, string Status);
public sealed record VolumeCapacity(string LocalName, long? TotalBytes, long? AvailableBytes, string Status);
public sealed record HardwareInventory(IReadOnlyList<HardwareFact> Facts, DateTimeOffset CollectedAt, IReadOnlyList<VolumeCapacity>? Volumes = null);
public sealed record SensorSample(string Name, double? Value, string Unit, string Source, string Status, DateTimeOffset At, string? Category = null);
public interface IHardwareDetailsProvider { Task<HardwareInventory> ReadAsync(CancellationToken cancellationToken); }
public interface IAdditionalSensorProvider { Task<IReadOnlyList<SensorSample>> ReadSensorsAsync(CancellationToken cancellationToken); }

public static class SensorSearch
{
    public static bool Matches(SensorSample sensor, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        string term = query.Trim();
        return sensor.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || sensor.Source.Contains(term, StringComparison.OrdinalIgnoreCase) || sensor.Status.Contains(term, StringComparison.OrdinalIgnoreCase) || (sensor.Category?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false);
    }
}
public static class ReadingFreshness
{
    public static bool IsFresh(DateTimeOffset sample, DateTimeOffset now, int intervalSeconds)
    {
        var age = now - sample;
        return age >= TimeSpan.Zero && age <= TimeSpan.FromSeconds(Math.Max(10, Math.Clamp(intervalSeconds, 1, 10) * 3));
    }
}
public static class SensorQuality
{
    public static bool IsUsable(SensorSample sample, DateTimeOffset now, int intervalSeconds) =>
        sample.Status == "Disponível" && sample.Value is { } value && double.IsFinite(value) && ReadingFreshness.IsFresh(sample.At, now, intervalSeconds);
}
public sealed record UserSettings(string Language = "pt-BR", string Profile = "balanced", int IntervalSeconds = 3, bool DarkTheme = true, int RetentionDays = 30, string[]? FavoriteSensors = null, SensorAlertRule[]? SensorAlerts = null)
{
    public static readonly string[] Profiles = ["balanced", "gaming", "office", "development", "creator", "laptop", "enthusiast", "support", "custom"];
    public UserSettings Validate()
    {
        var favorites = (FavoriteSensors ?? []).Where(x => !string.IsNullOrWhiteSpace(x) && x.Length <= 256).Distinct(StringComparer.Ordinal).Take(64).ToArray();
        var alerts = (SensorAlerts ?? []).Where(a => a is not null && !string.IsNullOrWhiteSpace(a.Key) && a.Key.Length <= 300 && double.IsFinite(a.Threshold) && Math.Abs(a.Threshold) <= 1000000000 && double.IsFinite(a.Hysteresis) && a.Hysteresis >= 0 && a.Hysteresis <= 1000000000).DistinctBy(a => a.Key, StringComparer.Ordinal).Take(64).ToArray();
        return new(Language is "en-US" ? "en-US" : "pt-BR", Profiles.Contains(Profile, StringComparer.Ordinal) ? Profile : "balanced", Math.Clamp(IntervalSeconds, 1, 10), DarkTheme, Math.Clamp(RetentionDays, 1, 90), favorites, alerts);
    }
}
public sealed record HistorySample(DateTimeOffset At, double? CpuPercent, ulong? MemoryTotalBytes, ulong? MemoryAvailableBytes, string? Profile = null);
public interface ILocalStore
{
    Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken);
    Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken);
    Task SaveSampleAsync(HistorySample sample, int retentionDays, CancellationToken cancellationToken);
    Task<IReadOnlyList<HistorySample>> ReadRecentAsync(int count, CancellationToken cancellationToken);
    Task BackupToNewFileAsync(string destination, CancellationToken cancellationToken);
}
