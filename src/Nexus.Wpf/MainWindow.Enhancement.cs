using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ResetExplode;

public partial class MainWindow
{
    private readonly OperationJournal _history = new(Path.Combine(AppSettings.Folder, "Operations"));
    private List<Package> _packages = [];
    private List<Entry> _entries = [];
    private CancellationTokenSource? _winCts;
    private string _module = "";
    private bool WindowsBlocked => !BtnReport.IsEnabled || TestRunning || AnyBenchRunning || _optimizing || _makerBusy || _appsBusy ||
        _drvBusy || _launchCts != null || _lightBusy || _netRunning || _bnSession != null;

    private async void WindowsTab_Checked(object sender, RoutedEventArgs e)
    {
        if (WindowsBody == null) return;
        ReleaseSecret.Clear();
        AuthPanel.Visibility = Visibility.Collapsed;
        _module = (string)((RadioButton)sender).Tag;
        bool debloat = _module == "Debloat", history = _module == "History", software = _module == "Software";
        bool list = debloat || history || software;
        static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
        WinList.Visibility = Show(list);
        WinGuide.Visibility = Show(!list);
        WinProfiles.Visibility = WinAllowed.Visibility = WinApply.Visibility = WinPreview.Visibility = Show(debloat);
        WinFailures.Visibility = WinHistory.Visibility = WinRestore.Visibility = WinExport.Visibility = Show(history);
        WinProbe.Visibility = WinUninstall.Visibility = WinInstall.Visibility = WinUpgrade.Visibility = Show(software);
        WinStore.Visibility = Show(history || debloat);
        WinPackages.Visibility = Show(!history);
        WinPackages.Columns[3].Visibility = Show(debloat);
        WinPackages.Columns[6].Visibility = Show(software);
        WinPackages.Columns[0].Header = software ? "Aplicativo" : "Componente";
        WinPackages.Columns[4].Header = software ? "Categoria" : "Escopo";
        WinOptions.Content = history ? "Recuperação ▾" : software ? "Catálogo ▾" : "Listas e perfis ▾";
        WinRefresh.Content = software ? "Catálogo local" : history ? "Atualizar histórico" : "Atualizar inventário";
        _onlyStars = false;
        if (software)
        {
            StoreCategory.ItemsSource = new[] {"Todas as categorias"}.Concat(AppInstaller.Catalog().Select(a=>a.Category).Distinct()).ToArray();
            StoreCategory.SelectedIndex = StoreFilter.SelectedIndex = 0;
        }
        WinUpdatePanel.Visibility = Show(_module == "Updates");
        WindowsSearch.Clear();
        WinDetail.Text = "";
        _packages = [];
        _entries = [];
        FilterWindows();
        WinStatus.Text = "";
        if (debloat)
        {
            WinStatus.Text = "Atualize o inventário sob demanda. Use Ctrl ou Shift para selecionar. Perfis apenas selecionam.";
            return;
        }
        if (list) await WindowsCommand("Refresh");
        else ShowGuide();
    }

    private async void WindowsFilter_Changed(object sender, RoutedEventArgs e)
    {
        _searchDelay?.Cancel();
        if (_module=="Software" && sender==WindowsSearch)
        {
            using var delay=new CancellationTokenSource();
            _searchDelay=delay;
            try { await Task.Delay(160, delay.Token); }
            catch (OperationCanceledException) { return; }
            finally { if (_searchDelay==delay) _searchDelay=null; }
        }
        if (WinPackages != null && WinHistory != null) FilterWindows();
    }

    private void FilterWindows()
    {
        string query = WindowsSearch.Text;
        var saved = WinPackages.SelectedItems.Cast<Package>().Select(x=>x.Id).ToHashSet();
        var filtered = _packages.Where(p =>
            (_module!="Software" || ((StoreCategory.SelectedIndex<=0 || p.Scope==StoreCategory.SelectedItem as string) &&
             CardFor(p).Matches(StoreFilter.SelectedIndex))) &&
            (_module != "Software" || !_onlyStars || _settings.SoftwareFavorites.Contains(p.Id)) &&
            (_module != "Debloat" || WinAllowed.IsChecked != true || p.Risk != Exposure.Protected) &&
            MatchesTool($"{p.Name} {p.Title} {p.Id} {p.Vendor} {p.Source} {p.RiskLabel} {p.Scope} {p.State} {p.Dependencies}", query)).ToList();
        WinPackages.ItemsSource = filtered;
        if (_module=="Software")
            foreach (var app in filtered.Where(x=>saved.Contains(x.Id))) WinPackages.SelectedItems.Add(app);
        ShowCatalog();
        WinHistory.ItemsSource = _entries.Where(h =>
            (WinFailures.IsChecked != true || h.Result is "Pendente" or "Falhou") && MatchesTool(h.Summary, query)).ToList();
    }

    private void WindowsSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (WinDetail == null) return;
        if (_module=="Software" && _settings.CompactCatalog) UpdateStoreCount();
        if (_module == "History") WinDetail.Text = (WinHistory.SelectedItem as Entry)?.Summary ?? "";
        else if (WinPackages.SelectedItem is Package p)
            WinDetail.Text = $"{WinPackages.SelectedItems.Count} selecionado(s) · " +
                (_module == "Debloat" ? p.Detail : $"{(_settings.SoftwareFavorites.Contains(p.Id) ? "★ " : "")}{p.Id} · {p.Vendor} · {p.Dependencies} · Confirme a versão na fonte WinGet.");
        else WinDetail.Text = "";
    }

    private void ShowGuide()
    {
        WinLinks.Children.Clear();
        WinGuideTitle.Text = _module switch
        {
            "Privacy" => "Privacidade", "Optimize" => "Recursos do Windows", "Gaming" => "Jogos",
            "Custom" => "Personalização", _ => "Configurações · Atualizações"
        };
        WinGuideInfo.Text = "Revise o impacto de cada alteração. As páginas externas dependem da edição e das políticas do Windows. Alterações externas não entram no histórico do Nexus.";
        void Link(string label, string action)
        {
            var button = new Button { Content = label, Tag = action, Margin = new Thickness(0, 0, 8, 10),
                Style = (Style)FindResource("OutlineButton"), Padding = new Thickness(15, 9, 15, 9) };
            button.Click += WindowsAction_Click;
            WinLinks.Children.Add(button);
        }
        switch (_module)
        {
            case "Privacy":
                OptionLinks(Link, true);
                Link("Localização", "Location");
                Link("Aplicativos em segundo plano", "Background");
                Link("Publicidade e sugestões", "Privacy");
                Link("Diagnósticos opcionais", "Diagnostics");
                Link("Histórico de atividades", "Activity");
                Link("Permissões da câmera", "Camera");
                break;
            case "Gaming":
                Link("Modo de Jogo", "GameMode");
                Link("Energia", "Power");
                Link("Preferências gráficas", "Graphics");
                Link("Gargalos", "Bottleneck");
                Link("Overlay", "Overlay");
                Link("Jogos", "Launcher");
                break;
            case "Optimize":
                Link("Inicialização", "Startup");
                Link("Energia", "Power");
                Link("Analisar temporários e discos", "ScanStorage");
                Link("Armazenamento do Windows", "Storage");
                Link("Notificações", "Notifications");
                Link("Processos", "Processes");
                break;
            case "Custom":
                OptionLinks(Link, false);
                Link("Cores e transparência", "Colors");
                Link("Barra de tarefas", "Taskbar");
                Link("Iniciar", "Start");
                Link("Temas", "Themes");
                try
                {
                    int current = ExplorerSetting.Current();
                    WinGuideInfo.Text += current == 0 ? "\nExtensões de arquivos visíveis." :
                        "\nExtensões conhecidas ocultas. Exibi-las ajuda a reconhecer o tipo de arquivo. Restauração em Recuperação.";
                    if (current == 1) Link("Revisar exibição de extensões", "Extensions");
                }
                catch { WinGuideInfo.Text += "\nExtensões indisponíveis ou gerenciadas por política."; }
                break;
            case "Updates":
                WinGuideInfo.Text = "Use uma conta com leitura do repositório privado. O Nexus nunca baixa ou instala sem confirmação.";

                RenderUpdate();
                break;
        }
    }

    internal static string? Destination(string key) => key switch
    {
        "Location" => "ms-settings:privacy-location", "Background" => "ms-settings:privacy-backgroundapps",
        "Installed" => "ms-settings:appsfeatures", "Privacy" => "ms-settings:privacy", "Diagnostics" => "ms-settings:privacy-feedback",
        "Activity" => "ms-settings:privacy-activityhistory", "Camera" => "ms-settings:privacy-webcam",
        "GameMode" => "ms-settings:gaming-gamemode", "Graphics" => "ms-settings:display-advancedgraphics",
        "Power" => "ms-settings:powersleep", "Storage" => "ms-settings:storagesense",
        "Notifications" => "ms-settings:notifications", "Colors" => "ms-settings:colors",
        "Taskbar" => "ms-settings:taskbar", "Start" => "ms-settings:personalization-start",
        "Themes" => "ms-settings:themes", "Releases" => OfficialUpdates.Browser,
        _ => null
    };

    private async void WindowsAction_Click(object sender, RoutedEventArgs e) =>
        await WindowsCommand((string)((Button)sender).Tag);

    private void WinCancel_Click(object sender, RoutedEventArgs e)
    {
        _winCts?.Cancel();
        WinStatus.Text = "Cancelamento solicitado. Uma alteração já iniciada pode precisar terminar.";
    }

    private async Task WindowsCommand(string command)
    {
        if (_winCts != null) return;
        if(command=="DiagnosticsCenter") { OpenDiagnostics(null,new RoutedEventArgs()); return; }
        JournalLog.Write("operations",command);
        using var cancel = new CancellationTokenSource();
        _winCts = cancel;
        WinCancel.IsEnabled = true;
        WindowsBody.IsEnabled = false;
        WindowsTabs.IsEnabled = false;
        Sidebar.IsEnabled = false;
        try
        {
            if (Destination(command) is string link)
            {
                Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })?.Dispose();
                return;
            }
            switch (command)
            {
                case "Logo":
                    if (WinPackages.SelectedItems.Count!=1 || WinPackages.SelectedItem is not Package logo || !BrandAssets.Index.ContainsKey(logo.Id))
                        throw new InvalidOperationException("Selecione um aplicativo com vetor licenciado. Veja docs/LOGOS.md.");
                    if(!ConfirmChange("Atualizar o cache de "+logo.Name+" em cdn.jsdelivr.net? O servidor receberá a solicitação do ícone.")) return;
                    await BrandAssets.Read(logo.Id,ThemeManager.IsLight,true);
                    WinStatus.Text="Recurso conferido e armazenado por 30 dias.";
                    return;
                case "Online": case "SaveList": case "ImportList": case "Star": case "Stars":
                    await SelectionCommand(command, cancel.Token); return;
                case "Protection":
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"SystemPropertiesProtection.exe"))
                        { UseShellExecute = true, WorkingDirectory = Environment.SystemDirectory })?.Dispose();
                    return;
                case "Points":
                    try { RecoveryPanel(await Task.Run(Recovery.Points).WaitAsync(TimeSpan.FromSeconds(15),cancel.Token)); }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    { WinStatus.Text = "Consulta indisponível. Verifique a edição, as permissões e a Proteção do Sistema."; }
                    return;
                case "ScanStorage":
                    RecoveryPanel(await Task.Run(() => Recovery.Storage(cancel.Token), cancel.Token));
                    return;
                case "Returned":
                    var current = await Task.Run(() => WindowsInventory.ReadAsync(cancel.Token), cancel.Token);
                    var removed = _entries.Where(h => h.Action.Kind == OperationKind.RemoveApp && h.Result == "Concluído")
                        .Select(h => h.Action.App?.Name).ToHashSet();
                    var returned = current.Items.Where(p => p.Source == "AppX/MSIX" && removed.Contains(p.Name)).Select(p => p.Title);
                    RecoveryPanel("Removidos anteriormente e presentes agora. A origem da reinstalação é desconhecida. Nenhuma nova remoção.\n" +
                        string.Join("\n",returned.DefaultIfEmpty("Nenhuma correspondência nesta consulta.")) + "\n" + string.Join(" ",current.Warnings));
                    return;
                case "Processes": NavOptimize.IsChecked = true; return;
                case "Startup": NavStartup.IsChecked = true; return;
                case "Launcher": NavLauncher.IsChecked = true; return;
                case "Overlay": NavOverlay.IsChecked = true; return;
                case "Bottleneck": NavBottleneck.IsChecked = true; return;
                case "Authenticate": case "Notes": case "Check": case "Download": await UpdateCommand(command, cancel.Token); return;
                case "Clear": WinPackages.UnselectAll(); ShowCatalog(); return;
                case "Low": case "Moderate": case "High": case "Gamer": case "Minimal":
                    if (command is "High" or "Minimal" && !ConfirmChange("Incluir aplicativos de alto risco na seleção? Revise os dados salvos e as dependências antes da remoção.")) return;
                    WinPackages.UnselectAll();
                    foreach (Package item in WinPackages.Items)
                        if (SelectionFile.Suggest(item, command)) WinPackages.SelectedItems.Add(item);
                    WinStatus.Text = $"{WinPackages.SelectedItems.Count} selecionado(s) no filtro atual. Nenhuma ação executada.";
                    return;
                case "Refresh":
                    await RefreshWindows(cancel.Token);
                    return;
                case "Store":
                    string? store = _module == "History" ? (WinHistory.SelectedItem as Entry)?.Action.App?.Name :
                        (WinPackages.SelectedItem as Package)?.Name;
                    if (store == null || AppPolicy.Store(store) is not string product) throw new InvalidOperationException("Nenhuma página de reinstalação conhecida.");
                    Process.Start(new ProcessStartInfo($"ms-windows-store://pdp/?productid={product}") { UseShellExecute = true })?.Dispose();
                    return;
                case "Export":
                    var dialog = new Microsoft.Win32.SaveFileDialog { FileName = $"Nexus-historico-{DateTime.Now:yyyyMMdd-HHmmss}.json", Filter = "JSON|*.json", OverwritePrompt = false };
                    if (dialog.ShowDialog(this) != true) return;
                    var rows = WinHistory.Items.Cast<Entry>().ToArray();
                    await using (var output = new FileStream(dialog.FileName, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        await JsonSerializer.SerializeAsync(output, rows, cancellationToken: cancel.Token);
                    WinStatus.Text = $"{rows.Length} registros exportados. Revise antes de compartilhar.";
                    return;
            }
            if (command == "Point" && !SensorMonitor.IsElevated)
                throw new InvalidOperationException("A criação requer ADMIN e proteção ativa. Use elevação somente se autorizado.");
            var ops = command == "Point" ? Operations.Protection(_history) : Operations.Windows(_history);
            var selected = WinPackages.SelectedItems.Cast<Package>().ToList();
            if (command == "Probe")
            {
                var versionChecks = new List<string>();
                foreach (var item in selected.Where(p => p.State == "Instalado"))
                {
                    WinStatus.Text = $"Consultando {item.Id}…";
                    var check = await AppInstaller.CheckUpgrade(item.Id, cancel.Token);
                    if (check=="Atualização encontrada") _upgrades.Add(item.Id);
                    else _upgrades.Remove(item.Id);
                    versionChecks.Add($"{item.Name} · {check}");
                }
                FilterWindows();
                WinStatus.Text = versionChecks.Count == 0 ? "Selecione aplicativos instalados." : string.Join(" / ", versionChecks);
                return;
            }
            if (command is "Install" or "Upgrade" or "Uninstall" or "Reinstall" && !AppInstaller.WingetAvailable)
                throw new InvalidOperationException("Instale o App Installer pela Microsoft Store.");
            if (command is "Install" or "Upgrade" && selected.Any(p => p.State != (command == "Install" ? "Não detectado" : "Instalado")))
                throw new InvalidOperationException("Selecione apenas itens do catálogo no estado correspondente à ação.");
            Change[] plan = command switch
            {
                "Point" => [Change.Point()],
                "Extensions" => [Change.Extensions()],
                _ when command.StartsWith("Preference:", StringComparison.Ordinal) => [UserOption.Find(command[11..]).Plan()],
                "Restore" => WinHistory.SelectedItems.Cast<Entry>().Select(row => ops.Restore(row.Id)).ToArray(),
                "Reinstall" => WinHistory.SelectedItems.Cast<Entry>().Select(row =>
                    row.Action.Kind == OperationKind.Uninstall && row.Result == "Concluído" && Software.CanRemove(row.Target)
                        ? Change.Software(row.Target,false) : throw new InvalidOperationException("Selecione remoções confirmadas via WinGet.")).ToArray(),
                "Uninstall" => selected.Select(p => p.State == "Instalado" && Software.CanRemove(p.Id)
                    ? Change.Uninstall(p.Id) : throw new InvalidOperationException("Use o painel do Windows para itens sem remoção validada.")).ToArray(),
                "Install" or "Upgrade" => selected.Where(p => p.State == (command == "Install" ? "Não detectado" : "Instalado"))
                    .Select(p => Change.Software(p.Id, command == "Upgrade")).ToArray(),
                "Apply" or "Preview" => selected.Select(Change.Remove).ToArray(),
                _ => throw new InvalidOperationException("Selecione um backup compatível.")
            };
            if (command == "Preview") { Review(Operations.Simulate(plan), false); return; }
            if (plan.Length > 0 && plan.Any(c => c.Kind == OperationKind.RemoveApp && c.App?.Risk == Exposure.High)
                && !ConfirmChange("A seleção inclui remoção de alto risco. A cópia guarda somente metadados. Você já salvou os dados importantes e quer revisar a lista?")) return;
            if (WindowsBlocked) throw new InvalidOperationException("Conclua as outras operações antes de alterar o sistema.");
            var progress = new Progress<string>(text => { if (_winCts == cancel) WinStatus.Text = text; });
            var results = await ops.RunAsync(plan, preview => Review(preview, true), progress, cancel.Token);
            int ok = results.Count(r => r.Result is "Concluído" or "Revertido");
            if (results.Count > 0)
            {
                if (command == "Extensions" || command.StartsWith("Preference:", StringComparison.Ordinal)) ShowGuide();
                else if (command == "Apply") { _packages.Clear(); FilterWindows(); }
                else await RefreshWindows(CancellationToken.None);
            }
            string state = cancel.IsCancellationRequested || results.Count == 0 ? "Cancelado" :
                ok == plan.Length ? "Concluído" : ok > 0 ? "Concluído parcialmente" : "Falhou";
            WinStatus.Text = command == "Point" && results.Count != 0 && ok == 0
                ? "Ponto não confirmado. Confira a proteção, as políticas, os pontos existentes e o limite de frequência do Windows."
                : $"{state} · {ok}/{plan.Length} confirmados. Consulte o histórico e atualize o inventário.";
        }
        catch (OperationCanceledException) { WinStatus.Text = "Consulta cancelada."; }
        catch (Exception ex) { JournalLog.Write("operations",ex.GetType().Name,true); WinStatus.Text = $"Operação incompleta. {ex.Message}"; }
        finally
        {
            WinCancel.IsEnabled = false;
            Sidebar.IsEnabled = WindowsBody.IsEnabled = WindowsTabs.IsEnabled = true;
            _winCts = null;
            if (App.InstallPending) Close();
        }
    }

    private async Task RefreshWindows(CancellationToken ct)
    {
        WinStatus.Text = "Consultando…";
        if (_module == "History")
        {
            _entries = await Task.Run(_history.Read, ct);
            WinStatus.Text = $"{_entries.Count} registros locais. Backup protegido pelo Windows. A exportação JSON é legível.";
        }
        else if (_module == "Software")
        {
            var catalog = AppInstaller.Catalog();
            await Task.Run(() => AppInstaller.RefreshInstalled(catalog), ct);
            _upgrades.Clear();
            _localSoftware = _packages = catalog.Select(a => new Package(a.Name, a.WingetId, a.DetectedVersion, a.Publisher, "WinGet", a.Category,
                a.Installed ? "Instalado" : "Não detectado", a.Description) { IconPath=a.IconPath }).ToList();
            WinStatus.Text = $"{catalog.Count} aplicativos · " + (WingetHealth.RestrictionNow ?? "Detecção por nome. Verifique o WinGet no menu Catálogo.");
        }
        else
        {
            var result = await Task.Run(() => WindowsInventory.ReadAsync(ct), ct);
            _packages = result.Items;
            WinStatus.Text = $"{_packages.Count} itens · {_packages.Count(p => p.Risk != Exposure.Protected)} elegíveis. " + string.Join(" ", result.Warnings);
        }
        FilterWindows();
    }

    private bool Review(string preview, bool execute)
    {
        var body = new DockPanel { Margin = new Thickness(20) };
        var dialog = new Window { Title = execute ? "Nexus · Confirmação" : "Nexus · Simulação", Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Width = 570, Height = 420, Background = Card, Foreground = Fg, Content = body };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(buttons, Dock.Bottom);
        body.Children.Add(buttons);
        var close = new Button { Content = execute ? "Cancelar" : "Fechar", Style = (Style)FindResource("OutlineButton"), IsCancel = true, IsDefault = true };
        buttons.Children.Add(close);
        close.Click += (_, _) => dialog.DialogResult = false;
        if (execute)
        {
            var apply = new Button { Content = "Confirmar alterações", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(12,0,0,0) };
            apply.Click += (_, _) => dialog.DialogResult = true;
            buttons.Children.Add(apply);
        }
        body.Children.Add(new ScrollViewer { Content = new TextBlock { Text = preview, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,10,10) } });
        return dialog.ShowDialog() == true;
    }
}
