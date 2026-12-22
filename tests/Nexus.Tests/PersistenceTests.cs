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
                db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "PRAGMA user_version=3;"; cmd.ExecuteNonQuery();
            }
            await Assert.ThrowsAsync<InvalidOperationException>(() => new LocalStore(path).LoadSettingsAsync(CancellationToken.None));
            using var check = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
            check.Open(); using var read = check.CreateCommand(); read.CommandText = "PRAGMA user_version;";
            Assert.Equal(3L, (long)read.ExecuteScalar()!);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public async Task UnversionedForeignDatabaseIsNotModified()
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-foreign-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "foreign.sqlite3");
            using (var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "CREATE TABLE sentinel(value TEXT); INSERT INTO sentinel VALUES('preserve');"; cmd.ExecuteNonQuery();
            }
            await Assert.ThrowsAsync<InvalidDataException>(() => new LocalStore(path).LoadSettingsAsync(CancellationToken.None));
            using var check = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Mode = Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            check.Open(); using var read = check.CreateCommand(); read.CommandText = "SELECT value FROM sentinel;";
            Assert.Equal("preserve", read.ExecuteScalar());
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public async Task VersionOneIsBackedUpAndMigratedWithoutInventingProfiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-migrate-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "data.sqlite3");
            using (var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                db.Open(); using var cmd = db.CreateCommand();
                cmd.CommandText = "CREATE TABLE settings(id INTEGER PRIMARY KEY, json TEXT NOT NULL); CREATE TABLE samples(at INTEGER PRIMARY KEY, cpu REAL, total INTEGER, available INTEGER); INSERT INTO samples VALUES(1000,25,1024,512); PRAGMA user_version=1;"; cmd.ExecuteNonQuery();
            }
            var store = new LocalStore(path);
            var reads = await Task.WhenAll(Task.Run(() => store.ReadRecentAsync(10, CancellationToken.None)), Task.Run(() => new LocalStore(path).ReadRecentAsync(10, CancellationToken.None)));
            var old = reads[0]; Assert.Single(old); Assert.Single(reads[1]); Assert.Null(old[0].Profile);
            await store.SaveSampleAsync(new(DateTimeOffset.UtcNow, 30, 1024, 256, "gaming"), 90, CancellationToken.None);
            var current = await store.ReadRecentAsync(10, CancellationToken.None); Assert.Equal("gaming", current[0].Profile);
            string backup = Assert.Single(Directory.GetFiles(dir, "data.sqlite3.pre-v1-*.sqlite3"));
            using var check = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = backup, Mode = Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            check.Open(); using var version = check.CreateCommand(); version.CommandText = "PRAGMA user_version;";
            Assert.Equal(1L, (long)version.ExecuteScalar()!);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public async Task FailedMigrationLeavesOriginalVersionAndBackup()
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-migrate-fail-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "data.sqlite3");
            using (var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "CREATE TABLE sentinel(value TEXT); INSERT INTO sentinel VALUES('preserve'); PRAGMA user_version=1;"; cmd.ExecuteNonQuery();
            }
            await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => new LocalStore(path).LoadSettingsAsync(CancellationToken.None));
            Assert.Single(Directory.GetFiles(dir, "data.sqlite3.pre-v1-*.sqlite3"));
            using var check = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Mode = Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            check.Open(); using var cmd2 = check.CreateCommand(); cmd2.CommandText = "PRAGMA user_version;"; Assert.Equal(1L, (long)cmd2.ExecuteScalar()!);
            cmd2.CommandText = "SELECT value FROM sentinel;"; Assert.Equal("preserve", cmd2.ExecuteScalar());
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
