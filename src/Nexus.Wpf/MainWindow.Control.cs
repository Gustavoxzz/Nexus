using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ResetExplode;

public partial class MainWindow
{
    private bool _onlyStars;
    private List<Package> _localSoftware = [];

    private void Options_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = WinOptions };
        void Add(string label, string command)
        {
            var item = new MenuItem { Header = label };
            item.Click += async (_, _) => await WindowsCommand(command);
            menu.Items.Add(item);
        }
        if (_module == "Software")
        {
            Add("Diagnóstico WinGet e logs","DiagnosticsCenter");
            Add("Atualizar logo da seleção via HTTPS","Logo");
            Add("Pesquisar texto no WinGet", "Online");
            Add("★ Alternar favoritos da seleção", "Star");
            Add(_onlyStars ? "Mostrar catálogo completo" : "Mostrar apenas favoritos", "Stars");
            Add("Revisar desinstalação via WinGet", "Uninstall");
        }
        if (_module == "History")
        {
            Add("Consultar pontos de restauração", "Points");
            Add("Criar ponto de restauração…", "Point");
            Add("Proteção do Sistema · configurar ou restaurar", "Protection");
            Add("Localizar aplicativos removidos que voltaram", "Returned");
            Add("Revisar reinstalação pelo catálogo", "Reinstall");
        }
        else
        {
            Add(_module == "Software" ? "Importar lista" : "Carregar perfil personalizado", "ImportList");
            Add(_module == "Software" ? "Exportar seleção" : "Salvar perfil personalizado", "SaveList");
            if (_module == "Debloat")
            {
                Add("Perfil Gamer", "Gamer");
                Add("Perfil Minimalista", "Minimal");
                Add("Gerenciar aplicativos no Windows", "Installed");
            }
        }
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private async Task SelectionCommand(string command, CancellationToken ct)
    {
        var selected = WinPackages.SelectedItems.Cast<Package>().ToArray();
        if (command == "Online")
        {
            var results = await Software.Search(WindowsSearch.Text, _localSoftware, ct);
            if (results.Count == 0) throw new InvalidOperationException("Nenhum resultado com identidade e versão legíveis. Consulte o catálogo.");
            _onlyStars = false;
            _packages = results;
            StoreCategory.SelectedIndex = StoreFilter.SelectedIndex = 0;
            WindowsSearch.Clear();
            FilterWindows();
            WinStatus.Text = $"{results.Count} resultados da fonte winget. Itens externos ao catálogo são apenas para consulta.";
            return;
        }
        if (command is "Stars" or "Star")
        {
            if (command == "Stars") _onlyStars = !_onlyStars;
            else
            {
                if (selected.Length == 0 || selected.Any(p => !Software.Known(p.Id))) throw new InvalidDataException("Selecione itens do catálogo.");
                foreach (var p in selected)
                    if (!_settings.SoftwareFavorites.Remove(p.Id)) _settings.SoftwareFavorites.Add(p.Id);
                SavePreferences();
            }
            FilterWindows();
            WinStatus.Text = $"{_settings.SoftwareFavorites.Count} favorito(s) · {(_onlyStars ? "filtro ativo" : "todos")}";
            return;
        }
        if (command == "SaveList")
        {
            if (selected.Length == 0 || selected.Any(p => !SelectionFile.Eligible(_module, p)))
                throw new InvalidDataException("Selecione apenas itens permitidos.");
            var data = new SelectionFile(_module, selected.Select(p => SelectionFile.Key(_module,p)).ToArray());
            data.Resolve(_module, _packages);
            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "JSON|*.json", FileName = $"Nexus-{_module}-{DateTime.Now:yyyyMMdd-HHmmss}.json" };
            if (dialog.ShowDialog(this) != true) return;
            await using var output = new FileStream(dialog.FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            await JsonSerializer.SerializeAsync(output,data,cancellationToken:ct);
            WinStatus.Text = "Seleção exportada. O arquivo contém somente identificadores e módulo.";
            return;
        }
        var open = new Microsoft.Win32.OpenFileDialog { Filter = "JSON|*.json" };
        if (open.ShowDialog(this) != true) return;
        await using var file = File.OpenRead(open.FileName);
        if (file.Length > 65536) throw new InvalidDataException("Lista maior que 64 KiB.");
        var selection = await JsonSerializer.DeserializeAsync<SelectionFile>(file,cancellationToken:ct) ?? throw new InvalidDataException();
        var items = selection.Resolve(_module, WinPackages.Items.Cast<Package>());
        WinPackages.UnselectAll();
        foreach (var item in items) WinPackages.SelectedItems.Add(item);
        ShowCatalog();
        WinStatus.Text = $"{items.Length} selecionados. Revise a lista. Nenhuma operação executada.";
    }

    private void OptionLinks(Action<string,string> link, bool privacy)
    {
        foreach (var option in UserOption.All.Where(o => o.Property is "Enabled" or "TailoredExperiencesWithDiagnosticDataEnabled" ? privacy : !privacy))
        {
            try
            {
                bool applied = option.Read() == option.Desired;
                WinGuideInfo.Text += $"\n{option.Name} · {(applied ? "já aplicado" : "não aplicado")}";
                if (!applied) link(option.Name, "Preference:" + option.Name);
            }
            catch { WinGuideInfo.Text += $"\n{option.Name} · indisponível ou sob política"; }
        }
    }

    private void RecoveryPanel(string body)
    {
        var panel = new DockPanel { Margin = new Thickness(18) };
        var button = new Button { Content = "Fechar", Style = (Style)FindResource("OutlineButton"), IsCancel = true };
        DockPanel.SetDock(button,Dock.Bottom);
        panel.Children.Add(button);
        panel.Children.Add(new TextBox { Text = body, IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,0,0,12) });
        new Window { Owner = this, Title = "Nexus · Consulta", Width = 610,Height = 440,Content = panel,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Card }.ShowDialog();
    }
}
