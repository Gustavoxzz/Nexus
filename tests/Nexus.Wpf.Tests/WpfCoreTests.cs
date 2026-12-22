using System.IO;
using System.Text.Json;
using LibreHardwareMonitor.Hardware;
using ResetExplode;
using Xunit;

namespace Nexus.Wpf.Tests;

public sealed class WpfCoreTests
{
    [Fact] public void ConfigurationUsesDedicatedNexusFolder()
    {
        Assert.EndsWith(Path.Combine("Nexus", "Wpf"), AppSettings.Folder, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ResetExplode", AppSettings.Folder, StringComparison.OrdinalIgnoreCase);
    }
    [Fact] public void ReportOmitsSerialFieldsAndEscapesHtml()
    {
        var root = new InfoNode { Header = "Sistema" }; root.Add("Nº de série", "secret-serial"); root.Add("Modelo", "<script>");
        var node = Assert.IsType<ReportNode>(ReportBuilder.ToNode(root));
        var data = new ReportData { Machine = "<machine>", System = [node] };
        string json = ReportBuilder.Json(data), html = ReportBuilder.Html(data);
        using var parsed = JsonDocument.Parse(json);
        Assert.DoesNotContain("secret-serial", json); Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html); Assert.Contains("&lt;machine&gt;", html);
    }
    [Fact] public void SensorRowsPreserveMissingAndRealReadings()
    {
        var row = new SensorRow { Type = SensorType.Temperature };
        row.Update(null, null, null); Assert.Null(row.RawValue); Assert.Equal("—", row.Value);
        row.Update(42, 40, 45); Assert.Equal(42, row.RawValue); Assert.Contains("42", row.Value);
        Assert.Equal("Temperatura", SensorRow.CategoryName(SensorType.Temperature));
    }
    [Fact] public void SteamVdfRoundTripRetainsOptions()
    {
        var source = "\"root\" { \"app\" { \"LaunchOptions\" \"-novid\" } }";
        var parsed = Vdf.Parse(source); string output = Vdf.Serialize(parsed);
        Assert.Equal("-novid", Vdf.Parse(output).Child("root")?.Child("app")?.Get("LaunchOptions"));
    }
    [Fact] public void ExistingStartupDestinationIsNeverOverwritten()
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-wpf-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string original = Path.Combine(dir, "original.lnk"), backup = Path.Combine(dir, "backup.lnk");
            File.WriteAllText(original, "new"); File.WriteAllText(backup, "old");
            var item = new StartupBackup { Kind = "Folder", Original = original, Backup = backup };
            Assert.Throws<IOException>(() => StartupManager.Restore(item));
            Assert.Throws<IOException>(() => StartupManager.RestoreFile(backup, original));
            Assert.Equal("new", File.ReadAllText(original)); Assert.Equal("old", File.ReadAllText(backup));
        }
        finally { Directory.Delete(dir, true); }
    }
    [Theory]
    [InlineData("NVIDIA", "NVIDIA Corporation", true)]
    [InlineData("NVIDIA", "Fake NVIDIA Corporation", false)]
    [InlineData("AMD", "Advanced Micro Devices, Inc.", true)]
    [InlineData("CORSAIR", "Unknown Corsair Ltd", false)]
    public void PublisherMatchingIsExact(string vendor, string name, bool expected) => Assert.Equal(expected, TrustedPublisher.IsAllowed(vendor, name));
    [Theory]
    [InlineData("NVIDIA", "https://us.download.nvidia.com/test.exe", true)]
    [InlineData("NVIDIA", "https://nvidia.com.attacker.test/test.exe", false)]
    [InlineData("NVIDIA", "http://nvidia.com/test.exe", false)]
    [InlineData("AMD", "https://drivers.amd.com/test.exe", true)]
    public void DriverDownloadsRequireOfficialHttpsHosts(string vendor, string url, bool expected) => Assert.Equal(expected, TrustedPublisher.IsOfficialDownload(vendor, new Uri(url)));
    [Fact] public void DiskBenchmarkScoreKeepsReferenceFormula()
    {
        var result = new DiskBenchResult("C:", 512, 100, 200, 300, 500, 0, 0, 1000);
        Assert.Equal(154.5, result.Score, 5);
    }
    [Fact] public void AmbiguousGpuVariantsAreNotGuessed()
    {
        Assert.Null(GpuSpecDb.Find("1002", "7550", "GPU desconhecida"));
        Assert.Equal("RDNA 4", GpuSpecDb.Find("1002", "7550", "Radeon RX 9070 XT")?.Arch);
    }
    [Fact] public void DiskHealthUsesUniqueSerialAndNeedsEvidence()
    {
        Assert.Equal(1, DiskHealth.UniqueSerialIndex("abc", [(1, "ABC"), (2, "def")]));
        Assert.Null(DiskHealth.UniqueSerialIndex("abc", [(1, "abc"), (2, "ABC")]));
        Assert.False(DiskHealth.HasHealthAssessment(5, null));
        Assert.True(DiskHealth.HasHealthAssessment(0, null));
    }
    [Fact] public void MissingHardwareReadingsDoNotProduceHealthyOrBalancedClaims()
    {
        var sample = new LoadSample(null, null, null, null, null, null, null, null, false, null);
        Assert.Equal(Limiter.Unknown, sample.Classify());
        Assert.Contains("insuficientes", BottleneckAnalyzer.Title(Limiter.Unknown));
        Assert.Contains("insuficientes", BottleneckAnalyzer.Balance(0, 0).Text);
    }
    [Fact] public void OverlayDefaultsReferenceExistingUniqueMetrics()
    {
        var keys = OverlayMetrics.All.Select(x => x.Key).ToArray();
        Assert.Equal(keys.Length, keys.Distinct(StringComparer.Ordinal).Count());
        Assert.All(OverlayMetrics.Defaults(), key => Assert.Contains(key, keys));
    }
}
