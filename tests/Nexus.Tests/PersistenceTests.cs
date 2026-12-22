using Nexus.Core;
using Nexus.Persistence;
using Xunit;
namespace Nexus.Tests;
public sealed class PersistenceTests
{
    [Fact] public async Task SettingsAndSamplesSurviveReopenAndRetentionIsEnforced()
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "data.sqlite3"); var store = new LocalStore(path);
            await store.SaveSettingsAsync(new UserSettings("en-US", "development", 5, false, 2, ["Fixture | CPU 0"], [new("Fixture | CPU 0 | %", 80, 5)]), CancellationToken.None);
            var now = DateTimeOffset.UtcNow;
            await store.SaveSampleAsync(new(now.AddDays(-3), 25, 1024, 512), 2, CancellationToken.None);
            await store.SaveSampleAsync(new(now, 40, 1024, 256), 2, CancellationToken.None);
            var reopened = new LocalStore(path);
            var loaded = await reopened.LoadSettingsAsync(CancellationToken.None);
            Assert.Equal("development", loaded.Profile);
            Assert.Equal(new[] { "Fixture | CPU 0" }, loaded.FavoriteSensors);
            Assert.Single(loaded.SensorAlerts!); Assert.Equal(80, loaded.SensorAlerts![0].Threshold);
            string backupPath = Path.Combine(dir, "backup.sqlite3");
            await reopened.BackupToNewFileAsync(backupPath, CancellationToken.None);
            var backedUp = await new LocalStore(backupPath).LoadSettingsAsync(CancellationToken.None);
            Assert.Equal("development", backedUp.Profile); Assert.Single(backedUp.SensorAlerts!);
            await Assert.ThrowsAsync<IOException>(() => reopened.BackupToNewFileAsync(backupPath, CancellationToken.None));
            await Assert.ThrowsAsync<IOException>(() => reopened.BackupToNewFileAsync(path, CancellationToken.None));
            var samples = await reopened.ReadRecentAsync(10, CancellationToken.None);
            Assert.Single(samples); Assert.Equal(40, samples[0].CpuPercent); Assert.Equal(256UL, samples[0].MemoryAvailableBytes);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
    [Fact] public async Task NewerDatabaseVersionIsRejectedWithoutOverwriting()
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "data.sqlite3");
            using (var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "PRAGMA user_version=2;"; cmd.ExecuteNonQuery();
            }
            await Assert.ThrowsAsync<InvalidOperationException>(() => new LocalStore(path).LoadSettingsAsync(CancellationToken.None));
            using var check = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
            check.Open(); using var read = check.CreateCommand(); read.CommandText = "PRAGMA user_version;";
            Assert.Equal(2L, (long)read.ExecuteScalar()!);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public void InvalidSettingsFallBackAndClamp()
    {
        var s = new UserSettings("unknown", "invalid", 99, true, 0).Validate();
        Assert.Equal("pt-BR", s.Language); Assert.Equal("balanced", s.Profile); Assert.Equal(10, s.IntervalSeconds); Assert.Equal(1, s.RetentionDays);
    }
    [Fact] public async Task InventoryAlwaysReportsUnavailableInsteadOfEmptyGpu()
    {
        var details = await new Nexus.Platform.HardwareDetails().ReadAsync(CancellationToken.None);
        Assert.Contains(details.Facts, f => f.Category == "GPU");
    }
}
