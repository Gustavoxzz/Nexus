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
}
