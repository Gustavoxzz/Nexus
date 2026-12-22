using ResetExplode;
using Xunit;

public class DashboardTests
{
    [Theory]
    [InlineData("Memória", " MEMORIA ")]
    [InlineData("Temperatura", "temp")]
    public void SearchIgnoresAccentsAndCase(string text, string query) =>
        Assert.True(MainWindow.MatchesTool(text, query));

    [Fact]
    public void StatisticsIgnoreMissingValuesButKeepZero()
    {
        Assert.Equal("0 / 5 / 10", MainWindow.Stats(new float?[] { 0, 10, null, float.NaN }));
        Assert.Equal("—", MainWindow.Stats(new float?[] { null, float.PositiveInfinity }));
    }

    [Fact]
    public void CsvKeepsGapsAndRefusesOverwrite()
    {
        var sample = new MainWindow.DashSample(DateTimeOffset.UnixEpoch, 1001, null, 55.5f, 0, null, null, null);
        var data = MainWindow.WindowSamples(new[] { sample, sample with { Tick = 1000 } }, 61000, 60);
        Assert.Single(data);
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.csv");
        try
        {
            MainWindow.WriteMetrics(path, data);
            Assert.Throws<System.IO.IOException>(() => MainWindow.WriteMetrics(path, Array.Empty<MainWindow.DashSample>()));
            Assert.EndsWith(";;55.5;0;;;", System.IO.File.ReadAllLines(path)[1]);
        }
        finally { System.IO.File.Delete(path); }
    }
}
