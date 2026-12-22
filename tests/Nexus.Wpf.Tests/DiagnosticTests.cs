using LibreHardwareMonitor.Hardware;
using ResetExplode;
using Xunit;

namespace Nexus.Wpf.Tests;

public sealed class DiagnosticTests
{
    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidCpuTemperatureClearsPreviousValue(float value)
    {
        var row = new SensorRow { Type = SensorType.Temperature, HardwareType = HardwareType.Cpu };
        row.Update(50, 30, 80);
        row.Update(value, value, value);
        Assert.Null(row.RawValue);
        Assert.Equal("—", row.Min);
        Assert.Equal("—", row.Max);
    }

    [Fact]
    public void IdleIsDifferentFromInvalidLoad()
    {
        var row = new SensorRow { Type = SensorType.Load };
        row.Update(0, null, null);
        Assert.Equal(0f, row.RawValue);
        row.Update(101, null, null);
        Assert.Null(row.RawValue);
    }

    [Fact]
    public void DiskSummaryPreservesUncertaintyAndAlerts()
    {
        var summary = DiskHealth.Summary([DiskVerdict.Good, DiskVerdict.Unknown, DiskVerdict.Critical]);
        Assert.Contains("1 com alerta", summary);
        Assert.Contains("1 com saúde inconclusiva", summary);
        Assert.DoesNotContain("sem alertas", DiskHealth.Summary([DiskVerdict.Unknown]));
    }

    [Fact]
    public void RayTracingRequiresValidFramesAndConsistentPasses()
    {
        RtPass pass = new(60, 50, 600);
        GpuRtResult result = new([pass, pass with { AvgFps = 61 }, pass], 1920, 1080, "alta", "", 0);
        Assert.True(result.Reliable);
        Assert.Equal(600, result.Score);
        Assert.False((result with { Passes = [pass, pass, pass with { Frames = 0 }] }).Reliable);
        Assert.False((result with { Passes = [pass, pass, pass with { AvgFps = 80 }] }).Reliable);
        Assert.False((result with { Passes = [pass, pass] }).Reliable);
    }
    [Theory]
    [InlineData(null, false)]
    [InlineData(float.NaN, false)]
    [InlineData(-5f, false)]
    [InlineData(0f, false)]
    [InlineData(87f, true)]
    [InlineData(88f, false)]
    [InlineData(91f, false)]
    public void ThermalGuardNeedsValidReadingBelowLimit(float? value, bool allowed)
        => Assert.Equal(allowed, SensorMonitor.SafeForLoad(value, 88));

    [Fact]
    public void CpuPackagePowerDoesNotShowMissingTelemetryAsZeroWatts()
    {
        var row = new SensorRow { Type = SensorType.Power, HardwareType = HardwareType.Cpu, Name = "CPU Package" };
        row.Update(0, 0, 0);
        Assert.Null(row.RawValue);
        Assert.Equal("—", row.Value);
        row.Update(12, 0, 19);
        Assert.Equal(12f, row.RawValue);
        Assert.Equal("—", row.Min);
    }
}
