using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Nexus.Core;

namespace Nexus.Persistence;
/// <summary>Only aggregate local readings and explicitly selected preferences are stored.</summary>
public sealed class LocalStore : ILocalStore
{
    private readonly string _connectionString;
    private readonly string _databasePath;
    public LocalStore(string databasePath)
    {
        _databasePath = Path.GetFullPath(databasePath);
        var parent = Path.GetDirectoryName(_databasePath) ?? throw new ArgumentException("Database directory is required", nameof(databasePath));
        if (!Directory.Exists(parent))
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(parent);
            else Directory.CreateDirectory(parent, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        _connectionString = new SqliteConnectionStringBuilder { DataSource = _databasePath, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = false }.ToString();
    }
    public static string DefaultPath()
    {
        string root;
        if (OperatingSystem.IsWindows()) root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        else
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            root = !string.IsNullOrWhiteSpace(xdg) && Path.IsPathFullyQualified(xdg) ? xdg : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        }
        if (string.IsNullOrWhiteSpace(root)) throw new InvalidOperationException("Local data directory unavailable.");
        return Path.Combine(root, "Nexus", "nexus.sqlite3");
    }
    private async Task<SqliteConnection> OpenAsync(CancellationToken ct)
    {
        var db = new SqliteConnection(_connectionString);
        try
        {
            await db.OpenAsync(ct);
            using var versionCommand = db.CreateCommand();
            versionCommand.CommandText = "PRAGMA user_version;";
            long version = Convert.ToInt64(await versionCommand.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
            if (version > 1) throw new InvalidOperationException("Database version is newer than this application.");
            if (version == 0)
            {
                using var tx = db.BeginTransaction();
                using var cmd = db.CreateCommand(); cmd.Transaction = tx;
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS settings (id INTEGER PRIMARY KEY CHECK (id = 1), json TEXT NOT NULL); CREATE TABLE IF NOT EXISTS samples (at INTEGER PRIMARY KEY, cpu REAL, total INTEGER, available INTEGER); PRAGMA user_version=1;";
                await cmd.ExecuteNonQueryAsync(ct); tx.Commit();
            }
            return db;
        }
        catch { await db.DisposeAsync(); throw; }
    }
    public async Task<UserSettings> LoadSettingsAsync(CancellationToken ct)
    {
        await using var db = await OpenAsync(ct);
        using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT json FROM settings WHERE id=1";
        var value = await cmd.ExecuteScalarAsync(ct);
        if (value is not string json) return new UserSettings();
        try { return (JsonSerializer.Deserialize<UserSettings>(json) ?? new UserSettings()).Validate(); }
        catch (JsonException) { throw new InvalidDataException("Stored preferences are invalid."); }
    }
    public async Task SaveSettingsAsync(UserSettings settings, CancellationToken ct)
    {
        await using var db = await OpenAsync(ct);
        using var cmd = db.CreateCommand(); cmd.CommandText = "INSERT INTO settings(id,json) VALUES(1,$json) ON CONFLICT(id) DO UPDATE SET json=excluded.json";
        cmd.Parameters.AddWithValue("$json", JsonSerializer.Serialize(settings.Validate())); await cmd.ExecuteNonQueryAsync(ct);
    }
    public async Task SaveSampleAsync(HistorySample sample, int retentionDays, CancellationToken ct)
    {
        await using var db = await OpenAsync(ct);
        using var tx = db.BeginTransaction(); using var cmd = db.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = "INSERT OR REPLACE INTO samples(at,cpu,total,available) VALUES($at,$cpu,$total,$available); DELETE FROM samples WHERE at < $cutoff; DELETE FROM samples WHERE at NOT IN (SELECT at FROM samples ORDER BY at DESC LIMIT 129600);";
        cmd.Parameters.AddWithValue("$at", sample.At.ToUnixTimeSeconds());
        cmd.Parameters.AddWithValue("$cpu", sample.CpuPercent is { } cpu && double.IsFinite(cpu) && cpu >= 0 && cpu <= 100 ? cpu : DBNull.Value);
        cmd.Parameters.AddWithValue("$total", sample.MemoryTotalBytes is { } total && total <= long.MaxValue ? (long)total : DBNull.Value);
        cmd.Parameters.AddWithValue("$available", sample.MemoryAvailableBytes is { } available && available <= long.MaxValue ? (long)available : DBNull.Value);
        cmd.Parameters.AddWithValue("$cutoff", sample.At.AddDays(-Math.Clamp(retentionDays, 1, 90)).ToUnixTimeSeconds());
        await cmd.ExecuteNonQueryAsync(ct); tx.Commit();
    }
    public async Task BackupToNewFileAsync(string destination, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        string target = Path.GetFullPath(destination);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(_databasePath, target, comparison)) throw new IOException("Backup destination is the active database.");
        // CreateNew refuses existing files, hard links, and existing symlinks; never overwrite user data.
        using (new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
        await using var source = await OpenAsync(ct);
        await using var backup = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = target, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
        await backup.OpenAsync(ct);
        source.BackupDatabase(backup);
    }
    public async Task<IReadOnlyList<HistorySample>> ReadRecentAsync(int count, CancellationToken ct)
    {
        await using var db = await OpenAsync(ct); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT at,cpu,total,available FROM samples ORDER BY at DESC LIMIT $count"; cmd.Parameters.AddWithValue("$count", Math.Clamp(count, 1, 1440));
        var result = new List<HistorySample>(); await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(new(DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(0)), reader.IsDBNull(1) ? null : reader.GetDouble(1), reader.IsDBNull(2) ? null : checked((ulong)reader.GetInt64(2)), reader.IsDBNull(3) ? null : checked((ulong)reader.GetInt64(3))));
        return result;
    }
}
