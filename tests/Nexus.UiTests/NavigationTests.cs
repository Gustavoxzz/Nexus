using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nexus.App;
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
        var window = new MainWindow(startBackground: false); window.Show();
        try
        {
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
    private static void Click(Window window, string text)
    {
        var button = Assert.Single(window.GetVisualDescendants().OfType<Button>(), x => x.Content?.ToString()?.Contains(text, StringComparison.Ordinal) == true);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
