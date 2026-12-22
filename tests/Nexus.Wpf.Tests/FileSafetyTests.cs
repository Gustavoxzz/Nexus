using System.IO;
using System.Text.Json;
using ResetExplode;
using Xunit;

namespace Nexus.Wpf.Tests;

public sealed class FileSafetyTests
{
    [Fact]
    public void PreCancelledScanDoesNotOpenAVolume()
    {
        Assert.Throws<OperationCanceledException>(() =>
            DiskSurfaceScan.Run("invalid", true, (_, _) => Assert.Fail("Leitura inesperada"), new CancellationToken(true)));
    }

    [Fact]
    public void StartupPathsMustBeDirectChildren()
    {
        Assert.True(StartupManager.IsDirectChild(@"C:\Nexus\test.lnk", @"C:\Nexus"));
        Assert.False(StartupManager.IsDirectChild(@"C:\Nexus\..\other.lnk", @"C:\Nexus"));
        Assert.False(StartupManager.IsDirectChild(@"C:\Nexus2\test.lnk", @"C:\Nexus"));
        Assert.False(StartupManager.IsDirectChild(@"C:\Nexus\test.lnk:other", @"C:\Nexus"));
    }

    [Fact]
    public void FailedRemovalBackupLeavesSourceIntact()
    {
        var dir = Directory.CreateTempSubdirectory("Nexus-");
        try
        {
            var source = Path.Combine(dir.FullName, "original.lnk");
            File.WriteAllText(source, "original");
            var entry = new StartupEntry { Kind = "Folder", FilePath = source };
            Assert.Throws<IOException>(() => StartupManager.Remove(entry, _ => throw new IOException("backup")));
            Assert.Equal("original", File.ReadAllText(source));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void SettingsRoundTripAndLockedFilePreservesBackup()
    {
        var dir = Directory.CreateTempSubdirectory("Nexus-");
        try
        {
            string file = Path.Combine(dir.FullName, "settings.json");
            var settings = new AppSettings { LightTheme = true, ComDbBackup = [1, 2] };
            settings.SaveTo(file);
            using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var error = Record.Exception(() => new AppSettings().SaveTo(file));
                Assert.True(error is IOException or UnauthorizedAccessException, error?.ToString());
            }
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file))!;
            Assert.True(loaded.LightTheme);
            Assert.Equal(settings.ComDbBackup, loaded.ComDbBackup);
            Assert.Single(dir.GetFiles());
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void DamagedSettingsAreNotOverwrittenWithDefaults()
    {
        var dir = Directory.CreateTempSubdirectory("Nexus-");
        try
        {
            string path = Path.Combine(dir.FullName, "settings.json");
            File.WriteAllText(path, "{");
            var settings = AppSettings.LoadFrom(path);
            Assert.Throws<InvalidDataException>(() => settings.SaveTo(path));
            Assert.Equal("{", File.ReadAllText(path));
        }
        finally { dir.Delete(true); }
    }
}
