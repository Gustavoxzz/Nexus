using Nexus.Core;
using Nexus.Platform;
using Xunit;
namespace Nexus.Tests;
public sealed class CoreTests
{
    [Fact] public void MemoryParserUsesKibibytesAndRejectsMalformed() { Assert.Equal(4096UL, SystemInventory.ParseMemory(new[] { "MemTotal: 4 kB" }, "MemTotal:")); Assert.Null(SystemInventory.ParseMemory(new[] { "MemTotal: 4 MB" }, "MemTotal:")); }
    [Fact] public void MemoryBoundsRejectImpossibleValues()
    {
        Assert.True(SystemInventory.IsValidMemory(1024, 0));
        Assert.False(SystemInventory.IsValidMemory(0, 0));
        Assert.False(SystemInventory.IsValidMemory(1024, 1025));
    }
    [Fact] public void CpuParserIncludesIowaitInIdleAndExcludesGuest() { var x = SystemInventory.ParseCpu("cpu 10 2 3 40 5 1 2 3 999 999\n"); Assert.NotNull(x); Assert.Equal(45UL, x.Value.Idle); Assert.Equal(66UL, x.Value.Total); }
    [Fact] public void CpuDeltaRejectsCounterResetAndImpossibleIdle()
    {
        Assert.Equal(75d, SystemInventory.CalculateCpuPercent((100, 1000), (125, 1100)));
        Assert.Null(SystemInventory.CalculateCpuPercent((100, 1000), (125, 1000)));
        Assert.Null(SystemInventory.CalculateCpuPercent((100, 1000), (300, 1100)));
        Assert.Null(SystemInventory.CalculateCpuPercent((100, 1000), (99, 1100)));
    }
    [Fact] public void MissingMemoryIsNotAHealthPass() { var s = Sample(null, null); Assert.Contains(Diagnosis.Evaluate(s), f => f.Severity == "Desconhecido"); }
    [Fact] public void LowMemoryProducesWarning() { Assert.Contains(Diagnosis.Evaluate(Sample(1000, 50)), f => f.Severity == "Atenção"); }
    [Fact] public void DiagnosisAndHtmlRespectSelectedLanguage()
    {
        var s = Sample(1000, 50);
        Assert.Contains(Diagnosis.Evaluate(s, "en-US"), f => f.Severity == "Attention" && f.Evidence.Contains("5.0%", StringComparison.Ordinal));
        Assert.Contains("lang=\"en-US\"", Report.Html(s, "en-US"));
        Assert.Contains("Not evaluated", Report.Html(s, "en-US"));
        var english = s with { TotalMemoryBytes = s.TotalMemoryBytes with { Status = "Disponível" } };
        Assert.Equal("Available", Report.Create(english, "en-US").TotalMemoryBytes.Status);
    }
    [Fact] public void DiskDiagnosisUsesAggregatesAndDoesNotExportPaths()
    {
        var hardware = new HardwareInventory([], DateTimeOffset.UtcNow, [new("/private/secret-volume", 1000, 50, "Disponível"), new("hidden", null, null, "Indisponível")]);
        var s = Sample(1000, 500);
        var findings = Diagnosis.Evaluate(s, "en-US", hardware);
        Assert.Contains(findings, f => f.Severity == "Attention" && f.Evidence.Contains("1 of 1", StringComparison.Ordinal));
        Assert.Contains(findings, f => f.Severity == "Unknown");
        var json = Report.Json(s, "en-US", hardware);
        Assert.DoesNotContain("secret-volume", json); Assert.DoesNotContain("hidden", json);
    }
    [Fact] public void HtmlEscapesOperatingSystem() { Assert.DoesNotContain("<script>", Report.Html(Sample(100,50) with { OperatingSystem = "<script>" })); }
    [Fact] public void HwmonTemperatureRejectsFaultAndInvalidValues()
    {
        Assert.Equal((42.5, "Disponível"), HardwareDetails.ParseTemperature("42500", "Disponível", "0", "Disponível"));
        Assert.Null(HardwareDetails.ParseTemperature("42500", "Disponível", "1", "Disponível").Value);
        Assert.Null(HardwareDetails.ParseTemperature("99999999", "Disponível", null, null).Value);
        Assert.Equal("Sem permissão", HardwareDetails.ParseTemperature(null, "Sem permissão", null, null).Status);
    }
    [Fact] public void TrendKeepsMissingAndInvalidSamplesDistinctFromZero()
    {
        Assert.Equal("▁·█·", HistoryTrend.Cpu(new double?[] { 0, null, 100, 101 }));
        var stats = HistoryTrend.Statistics(new double?[] { 0, null, 100, 101 });
        Assert.NotNull(stats); Assert.Equal(0, stats.Value.Minimum); Assert.Equal(50, stats.Value.Mean); Assert.Equal(100, stats.Value.Maximum);
        Assert.Null(HistoryTrend.Statistics(new double?[] { null, -1, 101 }));
    }
    [Fact] public void FaultedOrStaleSensorValuesAreNotUsable()
    {
        var now = DateTimeOffset.UtcNow; var sample = new SensorSample("CPU", 80, "°C", "fixture", "Disponível", now);
        Assert.True(SensorQuality.IsUsable(sample, now, 3));
        Assert.False(SensorQuality.IsUsable(sample with { Status = "Falha do sensor" }, now, 3));
        Assert.False(SensorQuality.IsUsable(sample with { Value = double.NaN }, now, 3));
        Assert.False(SensorQuality.IsUsable(sample with { At = now.AddMinutes(-1) }, now, 3));
    }
    [Fact] public void SensorAlertHysteresisDoesNotClearOnMissingReadings()
    {
        var tracker = new SensorAlertTracker(); var rule = new SensorAlertRule("cpu", 80, 5);
        Assert.False(tracker.Observe(rule, 79).Active);
        Assert.True(tracker.Observe(rule, 80).Active);
        var missing = tracker.Observe(rule, null); Assert.False(missing.Known); Assert.True(missing.Active);
        Assert.True(tracker.Observe(rule, 76).Active);
        Assert.True(tracker.Observe(rule, 75).Active);
        Assert.False(tracker.Observe(rule, 74.9).Active);
        var zeroHysteresis = new SensorAlertRule("zero", 50, 0);
        Assert.True(tracker.Observe(zeroHysteresis, 50).Active);
        Assert.True(tracker.Observe(zeroHysteresis, 50).Active);
    }
    [Fact] public void InvalidAndDuplicateAlertRulesAreRejected()
    {
        var s = new UserSettings(SensorAlerts: [new("cpu", 80, 5), new("cpu", 90, 2), new("gpu", double.NaN, 1), new("other", 20, -1)]).Validate();
        Assert.Single(s.SensorAlerts!); Assert.Equal(80, s.SensorAlerts![0].Threshold);
    }
    [Fact] public void SensorHistoryIsBoundedAndExcludesMissingValues()
    {
        var series = new SensorSeries(); var now = DateTimeOffset.UtcNow;
        series.Add(null, now); series.Add(double.NaN, now);
        Assert.Null(series.Statistics());
        for (int i = 0; i < 70; i++) series.Add(i, now);
        Assert.Equal(60, series.Count); var stats = series.Statistics(); Assert.NotNull(stats);
        Assert.Equal(10, stats.Value.Minimum); Assert.Equal(69, stats.Value.Maximum); Assert.Equal(60, series.Trend().Length);
    }
    [Fact] public void FavoriteSensorSettingsAreBoundedAndDeduplicated()
    {
        var settings = new UserSettings(FavoriteSensors: new[] { "sensor-a", "sensor-a", "", new string('x', 257) }).Validate();
        Assert.Equal(new[] { "sensor-a" }, settings.FavoriteSensors);
    }
    [Fact] public void SensorSearchMatchesNameOrSourceWithoutChangingReadings()
    {
        var sensor = new SensorSample("GPU 0", 25, "%", "Linux DRM", "Disponível", DateTimeOffset.UtcNow);
        Assert.True(SensorSearch.Matches(sensor, " gpu "));
        Assert.True(SensorSearch.Matches(sensor, "drm"));
        Assert.False(SensorSearch.Matches(sensor, "temperature"));
        Assert.True(SensorSearch.Matches(sensor, "  "));
    }
    [Fact] public void FreshnessRejectsStaleAndFutureReadings()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(ReadingFreshness.IsFresh(now.AddSeconds(-10), now, 3));
        Assert.False(ReadingFreshness.IsFresh(now.AddSeconds(-11), now, 3));
        Assert.True(ReadingFreshness.IsFresh(now.AddSeconds(-30), now, 10));
        Assert.False(ReadingFreshness.IsFresh(now.AddSeconds(1), now, 3));
    }
    [Fact] public void GpuMetricRejectsInvalidPercentAndConvertsBytes()
    {
        Assert.Equal(50d, HardwareDetails.ParseGpuMetric("50", "Disponível", true).Value);
        Assert.Null(HardwareDetails.ParseGpuMetric("101", "Disponível", true).Value);
        Assert.Equal(2d, HardwareDetails.ParseGpuMetric("2097152", "Disponível", false).Value);
        Assert.Null(HardwareDetails.ParseGpuMetric(null, "Sem permissão", false).Value);
    }
    [Fact] public async Task ExportWritesValidJsonAndTruncatesExistingContent()
    {
        await using var stream = new MemoryStream();
        await stream.WriteAsync(new byte[4096]);
        await Report.WriteAsync(stream, Sample(1024, 512), false);
        stream.Position = 0;
        using var document = await System.Text.Json.JsonDocument.ParseAsync(stream);
        Assert.Equal("Other", document.RootElement.GetProperty("OperatingSystem").GetString());
        Assert.False(document.RootElement.TryGetProperty("MachineName", out _));
    }
    [Fact] public async Task FailedSerializationDoesNotTruncateTheDestination()
    {
        var s = Sample(1024, 512);
        var invalid = s with { CpuPercent = s.CpuPercent with { Value = double.NaN } };
        byte[] existing = System.Text.Encoding.UTF8.GetBytes("existing content");
        await using var stream = new MemoryStream(existing.ToArray());
        await Assert.ThrowsAsync<ArgumentException>(() => Report.WriteAsync(stream, invalid, false));
        Assert.Equal(existing, stream.ToArray());
    }
    [Fact] public void SharedSensorsExcludeDeviceNamesAndRejectStaleOrFaultedValues()
    {
        var now = DateTimeOffset.UtcNow;
        SensorSample[] sensors = [new("secret-serial", 42, "°C", "Linux hwmon · hwmon9", "Disponível", now), new("bad", 99, "°C", "Linux thermal sysfs", "Falha do sensor", now), new("old", 50, "°C", "Linux thermal sysfs", "Disponível", now.AddMinutes(-5)), new("private", 5, "%", "unknown", "Disponível", now), new("device", null, "°C", "Linux thermal sysfs", "secret-status", now)];
        var report = Report.Create(Sample(1024, 512), "en-US", null, sensors);
        Assert.Equal(4, report.Sensors.Count); Assert.Equal(42, report.Sensors[0].Value);
        Assert.Null(report.Sensors[1].Value); Assert.Equal("Sensor fault", report.Sensors[1].Status);
        Assert.Null(report.Sensors[2].Value); Assert.Equal("Stale", report.Sensors[2].Status); Assert.Equal("Unknown", report.Sensors[3].Status);
        string json = Report.Json(Sample(1024, 512), "en-US", null, sensors);
        Assert.DoesNotContain("secret-serial", json); Assert.DoesNotContain("hwmon9", json); Assert.DoesNotContain("private", json); Assert.DoesNotContain("secret-status", json);
    }
    [Fact] public void WindowsSensorExportPreservesValueButOmitsHardwareName()
    {
        var now = DateTimeOffset.UtcNow;
        SensorSample[] sensors = [new("GpuNvidia · private device · GPU Core", 58, "°C", "LibreHardwareMonitor", "Disponível", now), new("secret", 10, "invalid-unit", "LibreHardwareMonitor", "Disponível", now)];
        var report = Report.Create(Sample(1024, 512), "pt-BR", null, sensors);
        var value = Assert.Single(report.Sensors); Assert.Equal(58, value.Value); Assert.Equal("Sensor de hardware", value.Category);
        var json = Report.Json(Sample(1024, 512), "pt-BR", null, sensors);
        Assert.DoesNotContain("private device", json); Assert.DoesNotContain("secret", json);
    }
    [Fact] public async Task WindowsSensorCollectorReportsRealValuesOrExplicitUnavailability()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var monitor = new WindowsSensorMonitor();
        var before = DateTimeOffset.UtcNow;
        var values = await monitor.ReadSensorsAsync(CancellationToken.None);
        Assert.NotEmpty(values);
        Assert.All(values, reading => {
            Assert.Equal("LibreHardwareMonitor", reading.Source);
            Assert.True(reading.At >= before);
            Assert.True(reading.Value is null || double.IsFinite(reading.Value.Value));
            Assert.True(reading.Status is "Disponível" or "Indisponível" or "Falha de leitura");
            if (reading.Status == "Disponível") Assert.NotNull(reading.Value);
        });
    }
    [Fact] public void ReferenceGpuCatalogDoesNotGuessAmbiguousVariants()
    {
        Assert.Null(ResetExplode.GpuSpecDb.Find("1002", "7550", "Unknown GPU"));
        Assert.Equal("RDNA 4", ResetExplode.GpuSpecDb.Find("1002", "7550", "Radeon RX 9070 XT")?.Arch);
        var facts = new List<HardwareFact> { new("GPU", "1 · Name", "Radeon RX 9070 XT", "WMI", "Disponível"), new("GPU", "1 · PNPDeviceID", @"PCI\VEN_1002&DEV_7550", "WMI", "Disponível") };
        HardwareDetails.AppendReferenceGpuSpecifications(facts);
        Assert.Contains(facts, x => x.Name.Contains("Arquitetura (referência)", StringComparison.Ordinal) && x.Value == "RDNA 4");
        Assert.Contains(facts, x => x.Source == "ResetExplode · catálogo GPU");
    }
    [Fact] public void DashboardUsesAvailableSensorsAndNeverInventsMissingValues()
    {
        var now = DateTimeOffset.UtcNow;
        var snapshot = Sample(1024, 512) with { CpuPercent = new(45, "Disponível", "fixture", now), CollectedAt = now };
        SensorSample[] readings = [new("Cpu · Example · CPU Package", 72, "°C", "LibreHardwareMonitor", "Disponível", now, "Temperature"), new("GpuNvidia · Example · GPU Core", 65, "%", "LibreHardwareMonitor", "Disponível", now, "Load"), new("Cpu · Example · CPU Package", 120, "W", "LibreHardwareMonitor", "Falha de leitura", now, "Power")];
        var point = DashboardSeries.Capture(snapshot, readings, 3);
        Assert.Equal(45, point.CpuLoad); Assert.Equal(65, point.GpuLoad); Assert.Equal(72, point.CpuTemperature);
        Assert.Null(point.CpuPower); Assert.Null(point.GpuTemperature);
        var controlOnly = DashboardSeries.Capture(snapshot, [new("GpuNvidia · Example · Fan", 80, "%", "LibreHardwareMonitor", "Disponível", now, "Control")], 3);
        Assert.Null(controlOnly.GpuLoad);
        Assert.True(SensorCategory.Matches(readings[0], "Temperature")); Assert.False(SensorCategory.Matches(readings[0], "Load"));
        Assert.True(SensorSearch.Matches(readings[0], "Temperature"));
    }
    [Fact] public async Task WindowsInventoryIncludesMigratedReferenceCollectors()
    {
        if (!OperatingSystem.IsWindows()) return;
        var result = await new HardwareDetails().ReadAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(60));
        Assert.Contains(result.Facts, f => f.Source == "ResetExplode · WMI");
        Assert.Contains(result.Facts, f => f.Source == "ResetExplode · WMI Storage/S.M.A.R.T.");
    }
    [Fact] public void DiskHealthNeverAssociatesAmbiguousSerialsOrTreatsMissingHealthAsHealthy()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.Equal(1, ResetExplode.DiskHealth.UniqueSerialIndex(" abc ", [(1, "ABC"), (2, "def")]));
        Assert.Null(ResetExplode.DiskHealth.UniqueSerialIndex("abc", [(1, "ABC"), (2, "abc")]));
        Assert.Null(ResetExplode.DiskHealth.UniqueSerialIndex("", [(1, "")]));
        Assert.False(ResetExplode.DiskHealth.HasHealthAssessment(5, null));
        Assert.True(ResetExplode.DiskHealth.HasHealthAssessment(0, null));
        Assert.True(ResetExplode.DiskHealth.HasHealthAssessment(5, false));
    }
    [Fact] public void WindowsSensorUnitsMatchMeasurements()
    {
        Assert.Equal("°C", WindowsSensorMonitor.Unit(LibreHardwareMonitor.Hardware.SensorType.Temperature));
        Assert.Equal("MHz", WindowsSensorMonitor.Unit(LibreHardwareMonitor.Hardware.SensorType.Clock));
        Assert.Equal("B/s", WindowsSensorMonitor.Unit(LibreHardwareMonitor.Hardware.SensorType.Throughput));
    }
    [Fact] public void ReportDropsFreeFormOperatingSystemIdentifiers()
    {
        var json = Report.Json(Sample(1024, 512) with { OperatingSystem = "Linux secret-hostname" });
        Assert.DoesNotContain("secret-hostname", json); Assert.Contains("Linux", json);
    }
    [Fact] public async Task ExportWritesEscapedHtmlAsUtf8()
    {
        await using var stream = new MemoryStream();
        var s = Sample(1024, 512);
        await Report.WriteAsync(stream, s with { CpuPercent = s.CpuPercent with { Source = "<script>" } }, true);
        string html = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        Assert.DoesNotContain("<script>", html); Assert.Contains("script", html);
    }
    [Fact] public void ProcessArchitectureMatchesRequestedX86CiRun()
    {
        if (Environment.GetEnvironmentVariable("NEXUS_EXPECT_X86") == "1")
            Assert.Equal(System.Runtime.InteropServices.Architecture.X86, System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReportCanBeWrittenAndReadFromARealFile(bool html)
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-export-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, html ? "report.html" : "report.json");
            var hardware = new HardwareInventory([], DateTimeOffset.UtcNow, [new("sensitive-user-path", 1000, 50, "Disponível")]);
            await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await Report.WriteAsync(file, Sample(1024, 512), html, CancellationToken.None, "en-US", hardware);
            string text = await File.ReadAllTextAsync(path);
            Assert.DoesNotContain("sensitive-user-path", text);
            if (html) Assert.Contains("<html lang=\"en-US\">", text);
            else { using var doc = System.Text.Json.JsonDocument.Parse(text); Assert.Equal("Other", doc.RootElement.GetProperty("OperatingSystem").GetString()); }
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public async Task RealSystemCanReadPhysicalMemory()
    {
        var sample = await new SystemInventory().CollectAsync(CancellationToken.None);
        Assert.Equal("Disponível", sample.TotalMemoryBytes.Status);
        Assert.True(sample.TotalMemoryBytes.Value > 0);
        Assert.True(sample.AvailableMemoryBytes.Value <= sample.TotalMemoryBytes.Value);
    }
    [Fact] public async Task ConcurrentCpuSamplesRemainWithinValidBounds()
    {
        var inventory = new SystemInventory();
        var snapshots = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => inventory.CollectAsync(CancellationToken.None)));
        Assert.All(snapshots, s => Assert.True(s.CpuPercent.Value is null or >= 0 and <= 100));
    }
    [Fact] public async Task LinuxPerCoreReadingsUseTwoRealSamples()
    {
        if (!OperatingSystem.IsLinux()) return;
        var hardware = new HardwareDetails();
        await hardware.ReadSensorsAsync(CancellationToken.None);
        await Task.Delay(250);
        var sensors = await hardware.ReadSensorsAsync(CancellationToken.None);
        Assert.Contains(sensors, s => s.Source == "Linux /proc/stat" && s.Value is >= 0 and <= 100);
    }
    [Fact] public async Task CancellationIsHonoredBeforeCollecting()
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new SystemInventory().CollectAsync(cts.Token));
    }
    private static Snapshot Sample(ulong? total, ulong? free) { var t = DateTimeOffset.UtcNow; return new("Test OS", "x64", 4, new(total,"test","fixture",t), new(free,"test","fixture",t), new(null,"test","fixture",t), t); }
}
