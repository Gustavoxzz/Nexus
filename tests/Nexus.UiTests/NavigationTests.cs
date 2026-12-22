using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nexus.App;
using Nexus.Core;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Nexus.UiTests.TestAppBuilder))]
namespace Nexus.UiTests;
public sealed class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<global::Nexus.App.App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
public sealed class NavigationTests
{
    [AvaloniaFact]
    public void NavigationAndDemoModeExposeHonestStates()
    {
        var window = new MainWindow(startBackground: false) { Width = 1280, Height = 720 }; window.Show();
        try
        {
            Click(window, "Sensores");
            Assert.Contains(window.GetVisualDescendants().OfType<TextBox>(), x => AutomationProperties.GetName(x) == "Filtrar sensores adicionais");
            Click(window, "Configurações");
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), x => x.Text != null && x.Text.Contains("Perfil de uso", StringComparison.Ordinal));
            Click(window, "Abrir modo DEMO");
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), x => x.Text != null && x.Text.Contains("DEMONSTRAÇÃO", StringComparison.Ordinal));
            string? preview = Environment.GetEnvironmentVariable("NEXUS_UI_PREVIEW");
            if (!string.IsNullOrWhiteSpace(preview))
            {
                using var frame = window.CaptureRenderedFrame();
                Assert.NotNull(frame); frame.Save(preview, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            }
            Click(window, "Relatórios");
            var exports = window.GetVisualDescendants().OfType<Button>().Where(x => x.Content?.ToString()?.StartsWith("Exportar", StringComparison.Ordinal) == true).ToArray();
            Assert.Equal(2, exports.Length); Assert.All(exports, x => Assert.False(x.IsEnabled));
        }
        finally { window.Close(); }
    }
    [AvaloniaFact]
    public async Task DashboardChartAndUnavailableModulesAreClearlyLabeled()
    {
        var window = new MainWindow(startBackground: false); window.Show();
        try
        {
            var metric = Assert.Single(window.GetVisualDescendants().OfType<ComboBox>(), x => AutomationProperties.GetName(x) == "Métrica do gráfico");
            metric.SelectedIndex = 2;
            var range = Assert.Single(window.GetVisualDescendants().OfType<ComboBox>(), x => AutomationProperties.GetName(x) == "Intervalo do gráfico");
            range.SelectedIndex = 2;
            var chart = Assert.Single(window.GetVisualDescendants().OfType<MonitorChart>());
            Assert.Equal("power", chart.Metric); Assert.Equal(15, chart.Minutes);
            var group = Assert.Single(window.GetVisualDescendants().OfType<Expander>(), x => x.Header?.ToString() == "DESEMPENHO"); group.IsExpanded = true;
            await Task.Delay(100);
            Click(window, "Benchmark");
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), x => x.Text?.Contains("Indisponível nesta Alpha", StringComparison.Ordinal) == true);
        }
        finally { window.Close(); }
    }
    [AvaloniaFact]
    public void LanguageSelectionUpdatesNavigation()
    {
        var window = new MainWindow(startBackground: false); window.Show();
        try
        {
            Click(window, "Configurações");
            var choices = window.GetVisualDescendants().OfType<ComboBox>().ToArray();
            Assert.True(choices.Length >= 2); choices[1].SelectedIndex = 1;
            Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b => b.Content?.ToString()?.Contains("Overview", StringComparison.Ordinal) == true);
        }
        finally { window.Close(); }
    }
    [AvaloniaFact]
    public async Task SelectingFavoritePersistsAndMarksTheSensor()
    {
        var fake = new FakeServices();
        var window = new MainWindow(inventory: fake, hardware: fake, sensors: fake, store: fake); window.Show();
        try
        {
            Click(window, "Sensores");
            for (int i = 0; i < 100 && !window.GetVisualDescendants().OfType<ComboBox>().Any(x => AutomationProperties.GetName(x) == "Selecionar sensor" && x.SelectedItem is string); i++) await Task.Delay(30);
            var selection = Assert.Single(window.GetVisualDescendants().OfType<ComboBox>(), x => AutomationProperties.GetName(x) == "Selecionar sensor");
            Assert.Equal("Fixture | CPU 0", selection.SelectedItem);
            Click(window, "Marcar favorito");
            for (int i = 0; i < 100 && !(fake.Settings.FavoriteSensors ?? []).Contains("Fixture | CPU 0"); i++) await Task.Delay(30);
            Assert.Contains("Fixture | CPU 0", fake.Settings.FavoriteSensors ?? []);
            for (int i = 0; i < 100 && !window.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text?.Contains("★ CPU 0", StringComparison.Ordinal) == true); i++) await Task.Delay(30);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), x => x.Text?.Contains("★ CPU 0", StringComparison.Ordinal) == true);
            var threshold = Assert.Single(window.GetVisualDescendants().OfType<TextBox>(), x => x.PlaceholderText == "Limite superior");
            var hysteresis = Assert.Single(window.GetVisualDescendants().OfType<TextBox>(), x => x.PlaceholderText == "Histerese");
            threshold.Text = "20"; hysteresis.Text = "2"; Click(window, "Salvar alerta");
            for (int i = 0; i < 100 && (fake.Settings.SensorAlerts ?? []).Length == 0; i++) await Task.Delay(30);
            Assert.Single(fake.Settings.SensorAlerts ?? []);
            for (int i = 0; i < 100 && !window.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text?.Contains("ALERTA: limite atingido", StringComparison.Ordinal) == true); i++) await Task.Delay(30);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), x => x.Text?.Contains("ALERTA: limite atingido", StringComparison.Ordinal) == true);
            Click(window, "Configurações");
            var profile = window.GetVisualDescendants().OfType<ComboBox>().First();
            profile.SelectedIndex = 3;
            for (int i = 0; i < 100 && fake.Settings.Profile != "development"; i++) await Task.Delay(30);
            Assert.Equal("development", fake.Settings.Profile);
            Assert.Contains("Fixture | CPU 0", fake.Settings.FavoriteSensors ?? []);
            Assert.Single(fake.Settings.SensorAlerts ?? []);
        }
        finally { window.Close(); }
    }
    private sealed class FakeServices : IHardwareInventory, IHardwareDetailsProvider, IAdditionalSensorProvider, ILocalStore
    {
        public UserSettings Settings { get; private set; } = new();
        public Task<Snapshot> CollectAsync(CancellationToken ct)
        {
            var now = DateTimeOffset.UtcNow;
            return Task.FromResult(new Snapshot("Fixture", "X64", 4, new(1024, "Disponível", "Fixture", now), new(512, "Disponível", "Fixture", now), new(25, "Disponível", "Fixture", now), now));
        }
        public Task<HardwareInventory> ReadAsync(CancellationToken ct) => Task.FromResult(new HardwareInventory([], DateTimeOffset.UtcNow));
        public Task<IReadOnlyList<SensorSample>> ReadSensorsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<SensorSample>>([new("CPU 0", 25, "%", "Fixture", "Disponível", DateTimeOffset.UtcNow)]);
        public Task<UserSettings> LoadSettingsAsync(CancellationToken ct) => Task.FromResult(Settings);
        public Task SaveSettingsAsync(UserSettings settings, CancellationToken ct) { Settings = settings.Validate(); return Task.CompletedTask; }
        public Task SaveSampleAsync(HistorySample sample, int retentionDays, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<HistorySample>> ReadRecentAsync(int count, CancellationToken ct) => Task.FromResult<IReadOnlyList<HistorySample>>([]);
        public Task BackupToNewFileAsync(string destination, CancellationToken ct) => throw new NotSupportedException();
    }
    private static void Click(Window window, string text)
    {
        var button = Assert.Single(window.GetVisualDescendants().OfType<Button>(), x => x.Content?.ToString()?.Contains(text, StringComparison.Ordinal) == true);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
