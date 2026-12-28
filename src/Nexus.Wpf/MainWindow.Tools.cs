using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ResetExplode;

public partial class MainWindow
{
    private readonly List<(RadioButton Nav, string Label)> _tools = new();

    internal static bool MatchesTool(string text, string term) =>
        CultureInfo.GetCultureInfo("pt-BR").CompareInfo.IndexOf(text, term.Trim(),
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    private void SetupTools()
    {
        foreach (var panel in new[] { Sections, GrpExplodeItems, GrpGamesItems, GrpPerfItems, GrpToolsItems, GrpMakerItems })
        foreach (var nav in panel.Children.OfType<RadioButton>())
            if (nav.Content is Panel content && content.Children.OfType<TextBlock>().LastOrDefault() is { } label)
                _tools.Add((nav, label.Text));

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.K || Keyboard.Modifiers != ModifierKeys.Control) return;
            ToolSearch.Focus();
            ToolSearch.SelectAll();
            e.Handled = true;
        };
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        SizeChanged += (_, _) =>
        {
            double scale = Math.Clamp(Math.Min((ActualWidth - 246) / 880, (ActualHeight - 54) / 595), 0.68, 1);
            WorkspaceScale.ScaleX = WorkspaceScale.ScaleY = scale;
            TitlePage.MaxWidth = Math.Clamp(ActualWidth - 645, 150, 360);
        };
        UpdateTools();
    }

    private void PinTool_Click(object sender, RoutedEventArgs e)
    {
        var current = _tools.FirstOrDefault(t => t.Nav.IsChecked == true).Nav;
        if (current == null) return;
        if (!_settings.Favorites.Remove(current.Name)) _settings.Favorites.Add(current.Name);
        SavePreferences();
        UpdateTools();
        NavScroll.ScrollToTop();
    }

    private void ToolSearch_Changed(object sender, TextChangedEventArgs e)
    {
        if (_tools.Count == 0) return;
        UpdateTools();
        NavScroll.ScrollToTop();
    }

    private void ToolSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) ToolSearch.Clear();
        else if (e.Key == Key.Enter && QuickTools.Children.OfType<Button>().FirstOrDefault()?.Tag is RadioButton nav)
            OpenTool(nav);
        else return;
        e.Handled = true;
    }

    private void OpenTool(RadioButton nav)
    {
        ToolSearch.Clear();
        nav.IsChecked = true;
        nav.Focus();
        nav.BringIntoView();
    }

    private void UpdateTools()
    {
        if (_tools.Count == 0) return;
        var current = _tools.FirstOrDefault(t => t.Nav.IsChecked == true).Nav;
        bool pinned = current != null && _settings.Favorites.Contains(current.Name);
        PinTool.Content = pinned ? "\uE735" : "\uE734";
        PinTool.ToolTip = pinned ? "Remover dos favoritos" : "Adicionar aos favoritos";
        bool searching = !string.IsNullOrWhiteSpace(ToolSearch.Text);
        Sections.Visibility = searching ? Visibility.Collapsed : Visibility.Visible;
        QuickTools.Children.Clear();
        foreach (var (nav, label) in _tools)
        {
            string aliases = nav.Name switch
            {
                "NavWindows" => "Windows Debloat aplicativos software center privacidade jogos personalização atualizações backup recuperação restauração armazenamento temporários histórico configurações",
                "NavDeployment" => "Windows Deployment instalação ISO imagem WIM ESD resposta XML autounattend regionalização",
                "NavBench" => "benchmark dxr setores varredura disco ram memória",
                "NavDash" => "painel dashboard monitoramento métricas csv",
                "NavSystem" => "relatório processador cpu windows",
                "NavMakerDrv" => "arduino serial cache",
                "NavOc" => "estabilidade overclock",
                "NavSensors" => "temperatura sensores cpu",
                "NavDisks" => "armazenamento saúde smart",
                "NavOverlay" => "fps",
                _ => ""
            };
            if (searching ? !MatchesTool($"{label} {aliases} {nav.Name[3..]}", ToolSearch.Text)
                          : !_settings.Favorites.Contains(nav.Name)) continue;
            var button = new Button { Tag = nav, Content = (searching ? "" : "★  ") + label,
                Style = (Style)FindResource("OutlineButton"), Padding = new Thickness(6),
                Margin = new Thickness(0, 2, 0, 2) };
            System.Windows.Automation.AutomationProperties.SetAutomationId(button, "Quick" + nav.Name);
            button.Click += (_, _) => OpenTool(nav);
            QuickTools.Children.Add(button);
        }
        if (searching && QuickTools.Children.Count == 0)
            QuickTools.Children.Add(new TextBlock { Text = "Nenhuma ferramenta encontrada.", TextWrapping = TextWrapping.Wrap, Foreground = Muted });
    }
}
