using ResetExplode;
using LibreHardwareMonitor.Hardware;
using Xunit;

public class PhaseTwoTests
{
    [Fact]
    public async Task MissingPulseStopsWithoutDispatcher()
    {
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var guard = new LoadGuard(signal.SetResult, 30);
        await signal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        guard.Pulse();
        Assert.True(guard.Expired);
    }

    [Fact]
    public void StableValuesDoNotNotifyAgain()
    {
        var row = new SensorRow();
        row.Update(1, 1, 3);
        var changes = new List<string?>();
        row.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        row.Update(1, 1, 3);
        Assert.Empty(changes);
        row.Update(null, 1, 3);
        Assert.Equal(new[] { "Value" }, changes);
    }

    [Fact]
    public void HotCoreOverridesCoolPackage()
    {
        using var monitor = new SensorMonitor();
        foreach (var (name, temp) in new[] { ("CPU Package", 62), ("Core #1", 98) })
        {
            var row = new SensorRow { HardwareType = HardwareType.Cpu, Type = SensorType.Temperature, Name = name };
            row.Update(temp, null, null);
            monitor.Rows.Add(row);
        }
        Assert.False(SensorMonitor.SafeForLoad(monitor.CpuTemperature, 95));
        Assert.False(monitor.Fresh);
    }

    [Theory]
    [InlineData("{\"GameProfiles\":{\"game\":{\"Helpers\":[null]}}}")]
    [InlineData("{\"CustomGames\":[null]}")]
    [InlineData("{\"StartupRemoved\":[null]}")]
    [InlineData("{\"OverlayScale\":-1}")]
    public void DamagedNestedSettingsRemainRecoverable(string json)
    {
        string file = System.IO.Path.GetTempFileName();
        try
        {
            System.IO.File.WriteAllText(file, json);
            var settings = AppSettings.LoadFrom(file);
            Assert.NotNull(settings.LoadError);
            Assert.Throws<System.IO.InvalidDataException>(() => settings.SaveTo(file));
            Assert.Equal(json, System.IO.File.ReadAllText(file));
        }
        finally { System.IO.File.Delete(file); }
    }

    [Fact]
    public void PreviewOnlyIncludesArduinoIndexesAndStaging()
    {
        var root = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            foreach (var name in new[] { "package_index.json", "user_index.json", "library_index.json.sig", "library_index.json.bak" })
                System.IO.File.WriteAllText(System.IO.Path.Combine(root.FullName, name), "123");
            foreach (var name in new[] { "staging", "packages" })
                System.IO.File.WriteAllText(System.IO.Path.Combine(root.CreateSubdirectory(name).FullName, "asset.zip"), "123");
            var items = MakerDrivers.PreviewCache(root.FullName);
            Assert.Equal(3, items.Count);
            Assert.Equal(9L, items.Sum(i => i.Bytes));
            Assert.Equal(6, root.GetFiles("*", System.IO.SearchOption.AllDirectories).Length);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void NoActionOnDifferentSessionOrReusedPid()
    {
        var app = new BackgroundApp { Instances = new() { (23, 50) } };
        Assert.False(app.Selected);
        Assert.False(app.Matches(3, 2, 23, 50));
        Assert.False(app.Matches(3, 3, 23, 51));
        Assert.False(app.Matches(3, 3, 24, 50));
        Assert.True(app.Matches(3, 3, 23, 50));
    }

    [Fact]
    public void LaterUpdatesDoNotRewriteReportSnapshot()
    {
        var row = new SensorRow { Type = SensorType.Load };
        row.Update(25, 10, 80);
        var copy = row.Snapshot();
        row.Update(null, null, null);
        Assert.Equal(25f, copy.RawValue);
        Assert.Equal("10 %", copy.Min);
        Assert.Equal("80 %", copy.Max);
    }
}

public class IntelThermalTests
{
    [Fact]
    public void DriverStoreRegistrationDoesNotRequireUninstaller()
    {
        Assert.Equal(SensorMonitor.CpuSensorProblem.ReadFailed, SensorMonitor.ClassifyPawn(true, false));
        Assert.Equal(SensorMonitor.CpuSensorProblem.Unknown, SensorMonitor.ClassifyPawn(null, false));
        Assert.Equal(SensorMonitor.CpuSensorProblem.PawnIOMissing, SensorMonitor.ClassifyPawn(false, false));
    }

    [Fact]
    public void OnlyCurrentAbsoluteReadingsAuthorizeLoad()
    {
        using var monitor = new SensorMonitor();
        foreach (var name in new[] { "CPU Core #1 Distance to TjMax", "Core Max", "Core Average" })
        {
            var row = new SensorRow { Name = name, HardwareType = HardwareType.Cpu, Type = SensorType.Temperature };
            row.Update(75, null, null);
            monitor.Rows.Add(row);
        }
        Assert.Null(monitor.CpuTemperature);
        Assert.False(SensorMonitor.SafeForLoad(monitor.CpuTemperature, 95));
        var core = new SensorRow { Name = "CPU Core #1", HardwareType = HardwareType.Cpu, Type = SensorType.Temperature };
        monitor.Rows.Add(core);
        core.Update(25, null, null);
        Assert.Equal(25f, monitor.CpuTemperature);
        core.Update(96, null, null);
        Assert.False(SensorMonitor.SafeForLoad(monitor.CpuTemperature, 95));
        core.Update(null, null, null);
        Assert.Null(monitor.CpuTemperature);
    }
}

public class SensorReportTests
{
    [Fact]
    public void ResolveDriverStoreWithoutFixedDirectory()
    {
        const string suffix = @"System32\DriverStore\FileRepository\pawnio.inf_amd64_123\PawnIO.sys";
        foreach (var prefix in new[] { @"\SystemRoot\", @"\??\D:\Win\", @"%SystemRoot%\", "" })
            Assert.Equal(@"D:\Win\" + suffix, DriverProbe.SystemDriver(prefix + suffix, @"D:\Win"));
        Assert.Null(DriverProbe.SystemDriver(@"D:\Win\System32\..\PawnIO.sys", @"D:\Win"));
        Assert.Null(DriverProbe.SystemDriver(@"\\host\share\PawnIO.sys", @"D:\Win"));
    }

    [Theory]
    [InlineData("Stopped", null, "não consultado")]
    [InlineData("Running", 5, "negado")]
    [InlineData("Running", 2, "falha")]
    [InlineData("Running", 0, "não comprova")]
    public void ServiceStateIsNotCommunication(string state, int? code, string expected) =>
        Assert.Contains(expected, DriverProbe.AccessResult(state, code));

    [Fact]
    public void ReportWithoutLoadOrDriver()
    {
        using var monitor = new SensorMonitor();
        var probe = new DriverProbe("Running", "PawnIO.sys", "2.2.0", "negado", "i5-10400T");
        var report = monitor.CpuReport(probe);
        Assert.Contains("Sem temperatura confiável", report);
        Assert.Contains("2.2.0", report);
        Assert.Contains("negado", report);
        Assert.False(monitor.IsOpen);
    }

    [Fact]
    public void StopImmediatelyOnLossOrExpiry()
    {
        Assert.False(SensorMonitor.MustStopCpu(true, 48, 90));
        Assert.True(SensorMonitor.MustStopCpu(false, 48, 90));
        Assert.True(SensorMonitor.MustStopCpu(true, null, 90));
        Assert.True(SensorMonitor.MustStopCpu(true, float.NaN, 90));
        Assert.True(SensorMonitor.MustStopCpu(true, 90, 90));
    }
}
