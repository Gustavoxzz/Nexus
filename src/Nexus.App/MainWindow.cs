using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Nexus.Core;
using Nexus.Persistence;
using Nexus.Platform;

namespace Nexus.App;
public sealed class MainWindow : Window
{
    private readonly IHardwareInventory _inventory;
    private readonly IHardwareDetailsProvider _hardware;
    private readonly IAdditionalSensorProvider _sensorProvider;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _settingsGate = new(1, 1);
    private readonly ContentControl _page = new();
    private readonly StackPanel _nav = new() { Spacing = 6, Margin = new Thickness(16) };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
    private readonly Grid _layout = new() { ColumnDefinitions = new ColumnDefinitions("225,*") };
    private Snapshot? _snapshot;
    private HardwareInventory? _details;
    private IReadOnlyList<SensorSample> _sensors = [];
    private IReadOnlyList<HistorySample> _history = [];
    private readonly Queue<HistorySample> _recent = new();
    private readonly Queue<DashboardPoint> _chartHistory = new();
    private MonitorChart? _chart;
    private TextBlock? _chartStatus;
    private TextBlock? _metricStorage;
    private StackPanel? _detailRows;
    private string _chartMetric = "load", _sensorCategory = "All";
    private int _chartMinutes = 5;
    private readonly Dictionary<string, SensorSeries> _sensorHistory = new(StringComparer.Ordinal);
    private readonly SensorAlertTracker _alertTracker = new();
    private readonly Dictionary<string, SensorAlertObservation> _alertStates = new(StringComparer.Ordinal);
    private ILocalStore? _store;
    private UserSettings _settings = new();
    private DateTimeOffset _lastStored = DateTimeOffset.MinValue;
    private string _route = "overview";
    private string _sensorFilter = "";
    private string? _diagnosis;
    private TextBlock? _contentText;
    private TextBlock? _secondaryText;
    private TextBlock? _metricCpu;
    private TextBlock? _metricMemory;
    private TextBlock? _metricGpu;
    private TextBlock? _temperatureText;
    private ComboBox? _sensorChoices;
    private Button? _favoriteButton;
    private TextBox? _alertThreshold;
    private TextBox? _alertHysteresis;
    private TextBlock? _alertsText;
    private bool _busy;
    private bool _hardwareBusy;
    private bool _demo;
    private string? _storageProblem;
    private bool En => _settings.Language == "en-US";
    private string Tr(string pt, string en) => En ? en : pt;
    private IBrush Accent => Brush.Parse(_settings.DarkTheme ? "#818CF8" : "#4F46B8");
    private IBrush Surface => Brush.Parse(_settings.DarkTheme ? "#1A2130" : "#FFFFFF");

    public MainWindow(bool startBackground = true, IHardwareInventory? inventory = null, IHardwareDetailsProvider? hardware = null, IAdditionalSensorProvider? sensors = null, ILocalStore? store = null)
    {
        var platform = new HardwareDetails();
        _inventory = inventory ?? new SystemInventory(); _hardware = hardware ?? platform;
        _sensorProvider = sensors ?? hardware as IAdditionalSensorProvider ?? (OperatingSystem.IsWindows() ? new WindowsSensorMonitor() : platform); _store = store;
        Title = "Nexus"; Width = 1100; Height = 740; MinWidth = 760; MinHeight = 520;
        _layout.Children.Add(new ScrollViewer { Content = _nav, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        var content = new DockPanel(); DockPanel.SetDock(_status, Dock.Bottom); _status.Margin = new Thickness(24, 6, 24, 12); content.Children.Add(_status);
        content.Children.Add(new ScrollViewer { Content = _page, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        Grid.SetColumn(content, 1); _layout.Children.Add(content); Content = _layout;
        ApplyTheme(); Navigate("overview");
        if (startBackground) Opened += async (_, _) => await InitializeAsync();
        _timer.Tick += async (_, _) => await RefreshAsync();
        Closed += (_, _) => { _timer.Stop(); _stop.Cancel(); if (_sensorProvider is WindowsSensorMonitor monitor) _ = Task.Run(monitor.Dispose); };
    }
    private async Task InitializeAsync()
    {
        try
        {
            var store = _store ?? await Task.Run<ILocalStore>(() => new LocalStore(LocalStore.DefaultPath()), _stop.Token);
            _store = store;
            _settings = await Task.Run(() => store.LoadSettingsAsync(_stop.Token), _stop.Token);
            ApplyTheme(); Navigate(_route);
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex) { _store = null; _storageProblem = ex.GetType().Name; _status.Text = StorageMessage(); }
        var detailsTask = RefreshHardwareAsync();
        await RefreshAsync();
        if (!_stop.IsCancellationRequested) { _timer.Interval = TimeSpan.FromSeconds(_settings.IntervalSeconds); _timer.Start(); }
        await detailsTask;
    }
    private bool IsFresh(DateTimeOffset at) => ReadingFreshness.IsFresh(at, DateTimeOffset.UtcNow, _settings.IntervalSeconds);
    private HardwareInventory? FreshHardware()
    {
        if (_details is not { } details) return null;
        var age = DateTimeOffset.UtcNow - details.CollectedAt;
        return age >= TimeSpan.Zero && age <= TimeSpan.FromMinutes(2) ? details : null;
    }
    private async Task RefreshHardwareAsync()
    {
        if (_hardwareBusy) return;
        _hardwareBusy = true;
        try { _details = await _hardware.ReadAsync(_stop.Token); UpdatePage(); }
        catch (OperationCanceledException) { _status.Text = Tr("Inventário cancelado.", "Inventory canceled."); }
        catch (Exception ex) { _details = null; _status.Text = Tr($"Inventário indisponível ({ex.GetType().Name}).", $"Inventory unavailable ({ex.GetType().Name})."); }
        finally { _hardwareBusy = false; }
    }
    private string StorageMessage() => Tr($"Persistência indisponível ({_storageProblem}); dados novos não serão salvos.", $"Storage unavailable ({_storageProblem}); new data will not be saved.");
    private string ProfileHint() => _settings.Profile switch
    {
        "gaming" => Tr("Jogos: observe a carga e compare medições antes de qualquer ajuste.", "Gaming: observe load and compare measurements before adjustments."),
        "office" => Tr("Escritório: acompanhe memória e espaço disponível.", "Office: monitor available memory and storage."),
        "development" => Tr("Desenvolvimento: acompanhe memória e capacidade para compilação e containers.", "Development: monitor memory and capacity for builds and containers."),
        "creator" => Tr("Criação: acompanhe memória, GPU e espaço para arquivos de trabalho.", "Creation: monitor memory, GPU and working space."),
        "laptop" => Tr("Notebook: considere autonomia e refrigeração antes de cargas maiores.", "Laptop: consider battery life and cooling before heavier workloads."),
        "support" => Tr("Suporte: revise as limitações e remova dados sensíveis antes de compartilhar relatórios.", "Support: review limitations and remove sensitive data before sharing reports."),
        "enthusiast" => Tr("Entusiasta: confira a origem e a disponibilidade de cada sensor.", "Enthusiast: check the source and availability of each sensor."),
        _ => Tr("Observe os dados antes de escolher qualquer ação.", "Observe the data before choosing an action.")
    };
    private void ApplyTheme()
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo(_settings.Language);
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
        if (Application.Current is { } app) app.RequestedThemeVariant = _settings.DarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        Background = Brush.Parse(_settings.DarkTheme ? "#10141D" : "#F2F5FA");
    }
    private void Navigate(string route)
    {
        _route = route; _nav.Children.Clear(); _contentText = null; _secondaryText = null; _metricCpu = null; _metricMemory = null; _metricGpu = null; _temperatureText = null; _sensorChoices = null; _favoriteButton = null; _alertThreshold = null; _alertHysteresis = null; _alertsText = null; _metricStorage = null; _chart = null; _chartStatus = null; _detailRows = null;
        _nav.Children.Add(new TextBlock { Text = "◈  NEXUS", FontSize = 22, FontWeight = FontWeight.Bold, Foreground = Accent, Margin = new Thickness(4, 8, 0, 2) });
        _nav.Children.Add(new TextBlock { Text = Tr("CENTRAL DO SEU COMPUTADOR", "YOUR COMPUTER HUB"), FontSize = 10, Opacity = 0.65, Margin = new Thickness(8, 0, 0, 20) });
        Button Nav(string id, string pt, string en, string icon)
        {
            var b = new Button { Content = icon + "   " + Tr(pt, en), HorizontalContentAlignment = HorizontalAlignment.Left, HorizontalAlignment = HorizontalAlignment.Stretch, Background = id == route ? Brush.Parse(_settings.DarkTheme ? "#31385E" : "#E5E7FF") : Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(7), Padding = new Thickness(10, 8) };
            b.Click += (_, _) => Navigate(id); return b;
        }
        void Group(string pt, string en, (string Id, string Pt, string En, string Icon)[] items)
        {
            var panel = new StackPanel { Spacing = 2 };
            foreach (var item in items) panel.Children.Add(Nav(item.Id, item.Pt, item.En, item.Icon));
            var groupSurface = Brush.Parse(_settings.DarkTheme ? "#151C29" : "#E7EDF7");
            _nav.Children.Add(new Expander { Header = Tr(pt, en), FontSize = 11, Background = groupSurface, BorderBrush = Brushes.Transparent, IsExpanded = items.Any(x => x.Id == route) || (route == "overview" && pt == "MONITORAMENTO"), Content = new Border { Background = groupSurface, Child = panel }, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 4) });
        }
        _nav.Children.Add(Nav("overview", "Visão geral", "Overview", "◫"));
        Group("MONITORAMENTO", "MONITORING", [("hardware", "Sistema", "System", "▦"), ("sensors", "Sensores", "Sensors", "◉"), ("gpu", "Placa de vídeo", "Graphics card", "◇"), ("ram", "Memória RAM", "Memory", "▤"), ("storage", "Armazenamento", "Storage", "▣"), ("energy", "Energia", "Power", "ϟ"), ("network", "Rede", "Network", "⌁")]);
        Group("DESEMPENHO", "PERFORMANCE", [("benchmark", "Benchmark", "Benchmark", "◴"), ("stress", "Stress test", "Stress test", "△"), ("stability", "Estabilidade", "Stability", "✓"), ("overclock", "Overclock", "Overclock", "⚙")]);
        Group("OTIMIZAÇÃO", "OPTIMIZATION", [("profiles", "Perfis de utilização", "Usage profiles", "◈"), ("processes", "Processos", "Processes", "▥"), ("tweaks", "Ajustes do Windows", "Windows settings", "⚙"), ("startup", "Inicialização", "Startup", "◷")]);
        Group("JOGOS", "GAMES", [("games", "Biblioteca", "Library", "▧"), ("fps", "FPS estimado", "Estimated FPS", "▱"), ("bottleneck", "Gargalo", "Bottleneck", "◇"), ("overlay", "Overlay", "Overlay", "⊞")]);
        Group("MANUTENÇÃO", "MAINTENANCE", [("drivers", "Drivers", "Drivers", "▣"), ("apps", "Aplicativos", "Apps", "▦"), ("diagnosis", "Diagnóstico", "Diagnosis", "✚"), ("com", "Portas COM", "COM ports", "⌁"), ("serial", "Drivers seriais", "Serial drivers", "▤"), ("rgb", "Iluminação RGB", "RGB lighting", "◉")]);
        _nav.Children.Add(Nav("history", "Histórico", "History", "◷"));
        _nav.Children.Add(Nav("reports", "Relatórios", "Reports", "▤"));
        _nav.Children.Add(Nav("settings", "Configurações", "Settings", "⚙"));
        _nav.Children.Add(new TextBlock { Text = Tr("ALPHA • SOMENTE LEITURA", "ALPHA • READ ONLY"), FontSize = 10, Opacity = 0.6, Margin = new Thickness(8, 20, 0, 0) });
        var stack = new StackPanel { Spacing = 16, Margin = new Thickness(28, 25, 28, 28) };
        string title = route switch { "hardware" => Tr("Sistema", "System"), "sensors" => Tr("Sensores", "Sensors"), "gpu" => Tr("Placa de vídeo", "Graphics card"), "ram" => Tr("Memória RAM", "Memory"), "storage" => Tr("Armazenamento", "Storage"), "network" => Tr("Rede", "Network"), "energy" => Tr("Energia", "Power"), "profiles" => Tr("Perfis de utilização", "Usage profiles"), "diagnosis" => Tr("Diagnóstico", "Diagnosis"), "history" => Tr("Histórico", "History"), "reports" => Tr("Relatórios", "Reports"), "settings" => Tr("Configurações", "Settings"), "benchmark" => "Benchmark", "stress" => "Stress test", "stability" => Tr("Estabilidade", "Stability"), "overclock" => "Overclock", "processes" => Tr("Processos", "Processes"), "tweaks" => Tr("Ajustes do Windows", "Windows settings"), "startup" => Tr("Inicialização", "Startup"), "games" => Tr("Biblioteca de jogos", "Game library"), "fps" => Tr("FPS estimado", "Estimated FPS"), "bottleneck" => Tr("Gargalo", "Bottleneck"), "overlay" => "Overlay", "drivers" => "Drivers", "apps" => Tr("Aplicativos", "Apps"), "com" => Tr("Portas COM", "COM ports"), "serial" => Tr("Drivers seriais", "Serial drivers"), "rgb" => Tr("Iluminação RGB", "RGB lighting"), _ => Tr("Visão geral", "Overview") };
        stack.Children.Add(new TextBlock { Text = _demo ? title + " · DEMO" : title, FontSize = 30, FontWeight = FontWeight.SemiBold });
        stack.Children.Add(new TextBlock { Text = Tr("Dados locais • nenhuma otimização é aplicada", "Local data • no optimization is applied"), Opacity = 0.7, TextWrapping = TextWrapping.Wrap });
        if (route is "settings" or "profiles") BuildSettings(stack);
        else if (route == "reports") BuildReports(stack);
        else
        {
            if (route == "sensors")
            {
                var search = new TextBox { PlaceholderText = Tr("Filtrar sensores adicionais por nome ou fonte", "Filter additional sensors by name or source"), Text = _sensorFilter };
                AutomationProperties.SetName(search, Tr("Filtrar sensores adicionais", "Filter additional sensors"));
                search.TextChanged += (_, _) => { _sensorFilter = search.Text ?? ""; UpdatePage(); }; stack.Children.Add(search);
                string[] filterKeys = ["All", "Temperature", "Clock", "Load", "Power", "Voltage", "Current", "Fan", "Data", "SmallData", "Throughput"];
                string[] filterLabels = En ? ["All types", "Temperature", "Clock", "Load", "Power", "Voltage", "Current", "Fans", "Data", "Small data", "Throughput"] : ["Todos os tipos", "Temperatura", "Frequência", "Carga", "Consumo", "Tensão", "Corrente", "Ventoinhas", "Dados", "Dados menores", "Taxa"];
                var typeFilter = new ComboBox { ItemsSource = filterLabels, SelectedIndex = Math.Max(0, Array.IndexOf(filterKeys, _sensorCategory)), MinWidth = 200 };
                AutomationProperties.SetName(typeFilter, Tr("Categoria do sensor", "Sensor category"));
                typeFilter.SelectionChanged += (_, _) => { if (typeFilter.SelectedIndex >= 0) { _sensorCategory = filterKeys[typeFilter.SelectedIndex]; UpdatePage(); } }; stack.Children.Add(typeFilter);
                _sensorChoices = new ComboBox { MinWidth = 260, IsEnabled = !_demo };
                AutomationProperties.SetName(_sensorChoices, Tr("Selecionar sensor", "Select sensor"));
                _favoriteButton = new Button { Content = Tr("Marcar favorito", "Add favorite"), IsEnabled = !_demo };
                _sensorChoices.SelectionChanged += (_, _) => { UpdateFavoriteButton(); UpdateAlertFields(); };
                _favoriteButton.Click += async (_, _) => await ToggleFavoriteAsync();
                stack.Children.Add(new WrapPanel { Children = { _sensorChoices, _favoriteButton } });
                _alertThreshold = new TextBox { PlaceholderText = Tr("Limite superior", "Upper threshold"), MinWidth = 150, IsEnabled = !_demo };
                _alertHysteresis = new TextBox { PlaceholderText = Tr("Histerese", "Hysteresis"), MinWidth = 150, IsEnabled = !_demo };
                AutomationProperties.SetName(_alertThreshold, Tr("Limite superior do sensor", "Sensor upper threshold"));
                AutomationProperties.SetName(_alertHysteresis, Tr("Histerese do alerta", "Alert hysteresis"));
                var saveAlert = new Button { Content = Tr("Salvar alerta", "Save alert"), IsEnabled = !_demo };
                saveAlert.Click += async (_, _) => await SaveAlertAsync(false);
                var removeAlert = new Button { Content = Tr("Remover alerta", "Remove alert"), IsEnabled = !_demo };
                removeAlert.Click += async (_, _) => await SaveAlertAsync(true);
                stack.Children.Add(new TextBlock { Text = Tr("Alerta superior na unidade exibida. Sem ação automática; o estado reinicia ao abrir o aplicativo.", "Upper alert in the displayed unit. No automatic action; state resets when the app starts."), TextWrapping = TextWrapping.Wrap, Opacity = 0.8 });
                stack.Children.Add(new WrapPanel { Children = { _alertThreshold, _alertHysteresis, saveAlert, removeAlert } });
            }
            _contentText = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 22 };
            if (route != "overview") stack.Children.Add(Card(title.ToUpperInvariant(), _contentText));
            if (route is "hardware" or "sensors" or "gpu" or "ram" or "storage" or "network")
            {
                _detailRows = new StackPanel { Spacing = 1 };
                stack.Children.Add(Card(Tr("DETALHES", "DETAILS"), _detailRows));
            }
            if (route == "overview")
            {
                _metricCpu = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 15, LineHeight = 22 };
                _metricMemory = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 15, LineHeight = 22 };
                _metricGpu = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 15, LineHeight = 22 };
                _metricStorage = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 15, LineHeight = 22 };
                var cards = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*") };
                var cpuCard = Card("CPU", _metricCpu); cpuCard.Margin = new Thickness(0, 0, 6, 0); cards.Children.Add(cpuCard);
                var gpuCard = Card("GPU", _metricGpu); gpuCard.Margin = new Thickness(2, 0, 4, 0); Grid.SetColumn(gpuCard, 1); cards.Children.Add(gpuCard);
                var memoryCard = Card(Tr("MEMÓRIA", "MEMORY"), _metricMemory); memoryCard.Margin = new Thickness(4, 0, 2, 0); Grid.SetColumn(memoryCard, 2); cards.Children.Add(memoryCard);
                var storageCard = Card(Tr("ARMAZENAMENTO", "STORAGE"), _metricStorage); storageCard.Margin = new Thickness(6, 0, 0, 0); Grid.SetColumn(storageCard, 3); cards.Children.Add(storageCard);
                stack.Children.Add(cards);
                var chartBox = new StackPanel { Spacing = 8 };
                var chartControls = new WrapPanel();
                string[] metrics = ["load", "temperature", "power", "frequency"];
                var metricBox = new ComboBox { ItemsSource = En ? new[] { "Utilization", "Temperature", "Power", "Frequency" } : new[] { "Utilização", "Temperatura", "Consumo", "Frequência" }, SelectedIndex = Math.Max(0, Array.IndexOf(metrics, _chartMetric)), MinWidth = 160 };
                AutomationProperties.SetName(metricBox, Tr("Métrica do gráfico", "Chart metric"));
                metricBox.SelectionChanged += (_, _) => { if (metricBox.SelectedIndex >= 0) { _chartMetric = metrics[metricBox.SelectedIndex]; UpdateChart(); } };
                int[] ranges = [1, 5, 15];
                var rangeBox = new ComboBox { ItemsSource = new[] { "1 min", "5 min", "15 min" }, SelectedIndex = Math.Max(0, Array.IndexOf(ranges, _chartMinutes)), MinWidth = 110, Margin = new Thickness(8, 0, 0, 0) };
                AutomationProperties.SetName(rangeBox, Tr("Intervalo do gráfico", "Chart interval"));
                rangeBox.SelectionChanged += (_, _) => { if (rangeBox.SelectedIndex >= 0) { _chartMinutes = ranges[rangeBox.SelectedIndex]; UpdateChart(); } };
                chartControls.Children.Add(metricBox); chartControls.Children.Add(rangeBox); chartBox.Children.Add(chartControls);
                _chart = new MonitorChart { Height = 160, Dark = _settings.DarkTheme }; chartBox.Children.Add(_chart);
                _chartStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 11, Opacity = 0.8 }; chartBox.Children.Add(_chartStatus);
                stack.Children.Add(Card(Tr("MONITORAMENTO EM TEMPO REAL", "REAL-TIME MONITORING"), chartBox));
                stack.Children.Add(Card(Tr("ESTE COMPUTADOR", "THIS COMPUTER"), _contentText));
                _temperatureText = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 24 };
                stack.Children.Add(Card(Tr("TEMPERATURAS DISPONÍVEIS", "AVAILABLE TEMPERATURES"), _temperatureText));
                if ((_settings.SensorAlerts ?? []).Length > 0)
                {
                    _alertsText = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 24 };
                    stack.Children.Add(Card(Tr("ALERTAS CONFIGURADOS", "CONFIGURED ALERTS"), _alertsText));
                }
            }
            if (route == "hardware")
            {
                var refreshHardware = new Button { Content = Tr("Atualizar inventário", "Refresh inventory"), IsEnabled = !_demo };
                refreshHardware.Click += async (_, _) => { refreshHardware.IsEnabled = false; try { await RefreshHardwareAsync(); } finally { refreshHardware.IsEnabled = !_demo; } };
                stack.Children.Add(refreshHardware);
            }
            if (route is "overview" or "diagnosis")
            {
                var analyze = new Button { Content = Tr("Analisar computador", "Analyze computer"), IsEnabled = !_demo };
                analyze.Click += async (_, _) =>
                {
                    if (_demo) return;
                    analyze.IsEnabled = false;
                    try
                    {
                        if (FreshHardware() is null) await RefreshHardwareAsync();
                        if (_snapshot is not { } s || !IsFresh(s.CollectedAt)) { _status.Text = Tr("Leitura obsoleta; aguarde nova coleta.", "Stale reading; wait for a new sample."); return; }
                        _diagnosis = FormatDiagnosis(s) + "\n\n" + Tr("Coletado em ", "Collected at ") + s.CollectedAt.ToLocalTime().ToString("g"); UpdatePage();
                    }
                    finally { analyze.IsEnabled = !_demo; }
                };
                stack.Children.Add(analyze);
                _secondaryText = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 24 };
                stack.Children.Add(Card(Tr("DIAGNÓSTICO RÁPIDO", "QUICK DIAGNOSIS"), _secondaryText));
            }
        }
        _page.Content = stack; UpdatePage();
    }
    private Border Card(string label, Control body) => new() { Background = Surface, BorderBrush = Brush.Parse(_settings.DarkTheme ? "#303949" : "#D8E0EA"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(16), Child = new StackPanel { Spacing = 10, Children = { new TextBlock { Text = label, FontSize = 11, Foreground = Accent, FontWeight = FontWeight.SemiBold }, body } } };
    private static string Value(HardwareFact f) => f.Value is { Length: > 0 } v ? v : f.Status;
    private string Status(string value) => En ? value switch { "Disponível" => "Available", "Indisponível" => "Unavailable", "Desconhecido" => "Unknown", "Sem permissão" => "Permission denied", "Não suportado" => "Unsupported", "Não implementado" => "Not implemented", "Falha de leitura" => "Read error", "Falha do sensor" => "Sensor fault", "Limitado" => "Limited", "Aguardando segunda amostra" => "Waiting for second sample", "Não suportado nesta versão" => "Unsupported in this version", "Leitura inválida" => "Invalid reading", _ => value } : value;
    private string HardwareCategory(string category) => En ? category switch
    {
        "Sistema" => "System", "Computador" => "Computer", "Placa-mãe" => "Motherboard", "Memória" => "Memory", "Discos físicos" => "Physical disks", "Volumes" => "Volumes", "Rede" => "Network", _ => category
    } : category;
    private static readonly Dictionary<string, (string Pt, string En)> WmiNames = new(StringComparer.Ordinal)
    {
        ["Caption"] = ("Edição", "Edition"), ["Version"] = ("Versão", "Version"), ["BuildNumber"] = ("Build", "Build"),
        ["OSArchitecture"] = ("Arquitetura do SO", "OS architecture"), ["Name"] = ("Nome", "Name"),
        ["Manufacturer"] = ("Fabricante", "Manufacturer"), ["Model"] = ("Modelo", "Model"), ["Product"] = ("Produto", "Product"),
        ["NumberOfCores"] = ("Núcleos", "Cores"), ["NumberOfLogicalProcessors"] = ("Processadores lógicos", "Logical processors"),
        ["MaxClockSpeed"] = ("Frequência máxima (MHz)", "Maximum frequency (MHz)"), ["L2CacheSize"] = ("Cache L2 (KiB)", "L2 cache (KiB)"), ["L3CacheSize"] = ("Cache L3 (KiB)", "L3 cache (KiB)"),
        ["AdapterRAM · bytes (WMI uint32, pode ser truncado)"] = ("VRAM WMI em bytes (uint32; pode ser truncado)", "WMI VRAM in bytes (uint32; may be truncated)"),
        ["DriverVersion"] = ("Versão do driver", "Driver version"), ["PNPDeviceID"] = ("ID PnP", "PnP ID"), ["ConfigManagerErrorCode"] = ("Código do dispositivo", "Device error code"),
        ["SMBIOSBIOSVersion"] = ("Versão BIOS", "BIOS version"), ["PartNumber"] = ("Número da peça", "Part number"),
        ["Capacity"] = ("Capacidade (bytes)", "Capacity (bytes)"), ["Size"] = ("Tamanho (bytes)", "Size (bytes)"),
        ["Speed"] = ("Velocidade nominal", "Rated speed"), ["ConfiguredClockSpeed"] = ("Velocidade configurada", "Configured speed"),
        ["FormFactor"] = ("Formato SMBIOS", "SMBIOS form factor"), ["SMBIOSMemoryType"] = ("Tipo SMBIOS", "SMBIOS type"), ["InterfaceType"] = ("Interface", "Interface")
    };
    private string HardwareName(HardwareFact fact)
    {
        string name = fact.Name;
        if (fact.Source.StartsWith("WMI ", StringComparison.Ordinal))
        {
            int split = name.IndexOf(" · ", StringComparison.Ordinal);
            if (split < 0) return name;
            string prefix = name[..(split + 3)], field = name[(split + 3)..];
            return WmiNames.TryGetValue(field, out var labels) ? prefix + (En ? labels.En : labels.Pt) : name;
        }
        if (!En || fact.Category == "Rede") return name;
        return name.Replace("Tempo ligado (aproximado)", "Uptime (approximate)", StringComparison.Ordinal).Replace("Fabricante", "Manufacturer", StringComparison.Ordinal).Replace("Modelo", "Model", StringComparison.Ordinal).Replace("Núcleos por pacote relatados", "Reported cores per package", StringComparison.Ordinal).Replace("Cache relatado", "Reported cache", StringComparison.Ordinal).Replace("Dispositivos", "Devices", StringComparison.Ordinal).Replace("Módulos individuais", "Individual modules", StringComparison.Ordinal).Replace("setores de 512 bytes", "512-byte sectors", StringComparison.Ordinal).Replace("produto ID", "product ID", StringComparison.Ordinal).Replace("fabricante ID", "vendor ID", StringComparison.Ordinal);
    }
    private static string SensorKey(SensorSample sensor) => sensor.Source + " | " + sensor.Name;
    private bool IsFavorite(SensorSample sensor) => (_settings.FavoriteSensors ?? []).Contains(SensorKey(sensor), StringComparer.Ordinal);
    private void UpdateFavoriteButton()
    {
        if (_favoriteButton is null) return;
        if (_sensorChoices?.SelectedItem is not string key) { _favoriteButton.IsEnabled = false; return; }
        _favoriteButton.IsEnabled = !_demo;
        bool favorite = (_settings.FavoriteSensors ?? []).Contains(key, StringComparer.Ordinal);
        _favoriteButton.Content = favorite ? Tr("Remover favorito", "Remove favorite") : Tr("Marcar favorito", "Add favorite");
    }
    private void UpdateFavoriteChoices()
    {
        if (_sensorChoices is null) return;
        var choices = _sensors.Select(SensorKey).Distinct(StringComparer.Ordinal).Take(400).ToArray();
        var existing = _sensorChoices.ItemsSource as string[];
        if (existing is not null && existing.SequenceEqual(choices, StringComparer.Ordinal)) return;
        string? previous = _sensorChoices.SelectedItem as string;
        _sensorChoices.ItemsSource = choices;
        _sensorChoices.SelectedIndex = previous is null ? (choices.Length == 0 ? -1 : 0) : Array.IndexOf(choices, previous);
        UpdateFavoriteButton();
    }
    private async Task ToggleFavoriteAsync()
    {
        if (_sensorChoices?.SelectedItem is not string key) { _status.Text = Tr("Selecione um sensor.", "Select a sensor."); return; }
        if (key.Length > 256) { _status.Text = Tr("Identificador do sensor excede o limite.", "Sensor identifier exceeds the limit."); return; }
        var favorites = (_settings.FavoriteSensors ?? []).ToList();
        if (favorites.Contains(key, StringComparer.Ordinal)) favorites.Remove(key);
        else if (favorites.Count < 64) favorites.Add(key);
        else { _status.Text = Tr("Limite de 64 favoritos atingido.", "The 64-favorite limit was reached."); return; }
        await SaveSettingsAsync(_settings with { FavoriteSensors = favorites.ToArray() });
        UpdateFavoriteButton(); UpdatePage();
    }
    private static string SensorSeriesKey(SensorSample sensor) => SensorKey(sensor) + " | " + sensor.Unit;
    private SensorSample? SelectedSensor() => _sensorChoices?.SelectedItem is string key ? _sensors.FirstOrDefault(sensor => SensorKey(sensor) == key) : null;
    private void UpdateAlertFields()
    {
        if (_alertThreshold is null || _alertHysteresis is null) return;
        var sensor = SelectedSensor();
        var rule = sensor is null ? null : (_settings.SensorAlerts ?? []).FirstOrDefault(x => x.Key == SensorSeriesKey(sensor));
        _alertThreshold.Text = rule?.Threshold.ToString("G", System.Globalization.CultureInfo.CurrentCulture) ?? "";
        _alertHysteresis.Text = rule?.Hysteresis.ToString("G", System.Globalization.CultureInfo.CurrentCulture) ?? "";
    }
    private void UpdateAlertStates()
    {
        var rules = _settings.SensorAlerts ?? [];
        _alertTracker.KeepOnly(rules.Select(rule => rule.Key)); _alertStates.Clear();
        foreach (var rule in rules)
        {
            var sample = _sensors.FirstOrDefault(sensor => SensorSeriesKey(sensor) == rule.Key);
            double? value = sample is not null && SensorQuality.IsUsable(sample, DateTimeOffset.UtcNow, _settings.IntervalSeconds) ? sample.Value : null;
            _alertStates[rule.Key] = _alertTracker.Observe(rule, value);
        }
    }
    private async Task SaveAlertAsync(bool remove)
    {
        var sensor = SelectedSensor();
        if (sensor is null) { _status.Text = Tr("Selecione um sensor.", "Select a sensor."); return; }
        string key = SensorSeriesKey(sensor);
        var rules = (_settings.SensorAlerts ?? []).ToList();
        bool existed = rules.RemoveAll(rule => rule.Key == key) > 0;
        if (!remove)
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            if (key.Length > 300 || !double.TryParse(_alertThreshold?.Text, System.Globalization.NumberStyles.Float, culture, out double threshold) || !double.TryParse(_alertHysteresis?.Text, System.Globalization.NumberStyles.Float, culture, out double hysteresis) || !double.IsFinite(threshold) || !double.IsFinite(hysteresis) || Math.Abs(threshold) > 1000000000 || hysteresis < 0 || hysteresis > 1000000000)
            { _status.Text = Tr("Informe limite e histerese numéricos válidos.", "Enter a valid numeric threshold and hysteresis."); return; }
            if (!existed && rules.Count >= 64) { _status.Text = Tr("Limite de 64 alertas atingido.", "The 64-alert limit was reached."); return; }
            rules.Add(new(key, threshold, hysteresis));
        }
        await SaveSettingsAsync(_settings with { SensorAlerts = rules.ToArray() });
        UpdateAlertFields(); UpdatePage();
    }
    private void UpdateSensorHistory(IReadOnlyList<SensorSample> samples)
    {
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(-5);
        foreach (var key in _sensorHistory.Where(pair => pair.Value.LastSeen < cutoff).Select(pair => pair.Key).ToArray()) _sensorHistory.Remove(key);
        foreach (var sample in samples)
        {
            string key = SensorSeriesKey(sample);
            if (!_sensorHistory.TryGetValue(key, out var series))
            {
                if (_sensorHistory.Count >= 400) continue;
                series = new SensorSeries(); _sensorHistory.Add(key, series);
            }
            series.Add(SensorQuality.IsUsable(sample, DateTimeOffset.UtcNow, _settings.IntervalSeconds) ? sample.Value : null, sample.At);
        }
    }
    private string FormatSensor(SensorSample sensor, bool detailed)
    {
        string name = En ? sensor.Name.Replace("CPU por núcleo", "CPU per core", StringComparison.Ordinal).Replace("Temperaturas", "Temperatures", StringComparison.Ordinal).Replace("VRAM usada", "VRAM used", StringComparison.Ordinal) : sensor.Name;
        string value = !IsFresh(sensor.At) ? Tr("Obsoleto", "Stale") : sensor.Status != "Disponível" ? Status(sensor.Status) : sensor.Value is { } n && double.IsFinite(n) ? $"{n:F1} {sensor.Unit}" : Tr("Leitura inválida", "Invalid reading");
        string star = IsFavorite(sensor) ? "★ " : "";
        if (!detailed) return $"{star}{name}: {value}";
        string details = $"{star}{name}: {value}  [{sensor.Source} · {sensor.At.ToLocalTime():T}]";
        if (_alertStates.TryGetValue(SensorSeriesKey(sensor), out var alert))
            details += !alert.Known ? Tr(" · alerta sem leitura atual", " · alert has no current reading") : alert.Active ? Tr(" · ALERTA: limite atingido", " · ALERT: threshold reached") : Tr(" · limite não atingido", " · threshold not reached");
        if (SensorQuality.IsUsable(sensor, DateTimeOffset.UtcNow, _settings.IntervalSeconds) && _sensorHistory.TryGetValue(SensorSeriesKey(sensor), out var series) && series.Statistics() is { } stats)
            details += $"\n  {Tr("mín/média/máx", "min/mean/max")}: {stats.Minimum:F1} / {stats.Mean:F1} / {stats.Maximum:F1} {sensor.Unit}";
        return details;
    }
    private void UpdatePage()
    {
        if (_contentText is null) return;
        var s = _snapshot;
        if (_demo)
        {
            _contentText.Text = Tr("DEMONSTRAÇÃO — dados ilustrativos, não são leituras do computador.\nCPU 32% · Memória 6 / 16 GiB · Temperatura indisponível", "DEMO — illustrative data, not readings from this computer.\nCPU 32% · Memory 6 / 16 GiB · Temperature unavailable");
            if (_metricCpu is not null) _metricCpu.Text = "32%\nDEMO";
            if (_metricMemory is not null) _metricMemory.Text = "6 / 16 GiB\nDEMO";
            if (_metricGpu is not null) _metricGpu.Text = Tr("Indisponível\nDEMO", "Unavailable\nDEMO");
            if (_temperatureText is not null) _temperatureText.Text = Tr("Indisponível · DEMO", "Unavailable · DEMO");
            if (_metricStorage is not null) _metricStorage.Text = Tr("Indisponível · DEMO", "Unavailable · DEMO");
            if (_chartStatus is not null) _chartStatus.Text = Tr("DEMO: gráfico sem leituras reais.", "DEMO: chart has no real readings.");
            if (_alertsText is not null) _alertsText.Text = Tr("Alertas reais desativados no DEMO.", "Real alerts are disabled in DEMO.");
            if (_secondaryText is not null) _secondaryText.Text = Tr("Diagnóstico e exportação desativados no modo DEMO.", "Diagnosis and export are disabled in DEMO mode.");
            return;
        }
        if (_route is "benchmark" or "stress" or "stability" or "overclock" or "processes" or "tweaks" or "startup" or "games" or "fps" or "bottleneck" or "overlay" or "drivers" or "apps" or "com" or "serial" or "rgb")
        {
            _contentText.Text = Tr("Indisponível nesta Alpha. A migração e a revisão de segurança deste módulo estão pendentes.", "Unavailable in this Alpha. Migration and security review for this module are pending.");
            return;
        }
        UpdateAlertStates();
        if (_alertsText is not null)
        {
            int active = _alertStates.Values.Count(x => x.Known && x.Active), unknown = _alertStates.Values.Count(x => !x.Known);
            _alertsText.Text = Tr($"{active} alerta(s) ativo(s) · {unknown} sem leitura atual", $"{active} active alert(s) · {unknown} without a current reading");
        }
        if (s is null)
        {
            _contentText.Text = Tr("Coletando dados em segundo plano…", "Collecting data in the background…");
            if (_metricCpu is not null) _metricCpu.Text = "—";
            if (_metricMemory is not null) _metricMemory.Text = "—";
            if (_metricGpu is not null) _metricGpu.Text = "—";
            if (_temperatureText is not null) _temperatureText.Text = "—";
            return;
        }
        string memory = !IsFresh(s.CollectedAt) ? Tr("Obsoleto", "Stale") : s.TotalMemoryBytes.Value is { } total && s.AvailableMemoryBytes.Value is { } free ? $"{free / 1073741824d:F2} / {total / 1073741824d:F2} GiB" : Status(s.TotalMemoryBytes.Status);
        string cpu = !IsFresh(s.CollectedAt) ? Tr("Obsoleto", "Stale") : s.CpuPercent.Value is { } c ? $"{c:F1}%" : Status(s.CpuPercent.Status);
        string temperatures = string.Join(" · ", _sensors.Where(x => x.Unit == "°C").Take(4).Select(x => FormatSensor(x, false)));
        string gpuSensors = string.Join(" · ", _sensors.Where(x => x.Source == "Linux DRM sysfs" || (x.Source == "LibreHardwareMonitor" && x.Name.StartsWith("Gpu", StringComparison.OrdinalIgnoreCase))).Take(6).Select(x => FormatSensor(x, false)));
        UpdateFavoriteChoices();
        string sensorDetails = string.Join("\n", _sensors.Where(x => SensorSearch.Matches(x, _sensorFilter) && SensorCategory.Matches(x, _sensorCategory)).OrderByDescending(IsFavorite).Take(400).Select(x => FormatSensor(x, true)));
        if (temperatures.Length == 0) temperatures = Tr("Indisponível", "Unavailable");
        if (gpuSensors.Length == 0) gpuSensors = Tr("Indisponível", "Unavailable");
        if (sensorDetails.Length == 0) sensorDetails = _sensors.Count > 0 && !string.IsNullOrWhiteSpace(_sensorFilter) ? Tr("Nenhum sensor corresponde ao filtro.", "No sensors match the filter.") : Tr("Aguardando coleta", "Waiting for readings");
        var stats = HistoryTrend.Statistics(_recent.Select(x => x.CpuPercent));
        string cpuStats = !IsFresh(s.CollectedAt) ? Tr("Dados anteriores obsoletos", "Previous data is stale") : stats is { } v ? $"{Tr("mín/média/máx", "min/mean/max")}: {v.Minimum:F1}% / {v.Mean:F1}% / {v.Maximum:F1}%" : Tr("Sem amostras recentes de CPU", "No recent CPU samples");
        string cpuName = _details?.Facts.FirstOrDefault(f => f.Category == "CPU" && (f.Name.Contains("Name", StringComparison.Ordinal) || f.Name == "Modelo"))?.Value ?? Tr("Desconhecido", "Unknown");
        string gpu = _details?.Facts.FirstOrDefault(f => f.Category == "GPU" && f.Value is not null)?.Value ?? Tr("Indisponível", "Unavailable");
        if (_metricCpu is not null) _metricCpu.Text = $"{cpuName}\n{cpu}\n{s.CpuPercent.Source}";
        string memoryUsed = s.TotalMemoryBytes.Value is { } totalMemory && totalMemory > 0 && s.AvailableMemoryBytes.Value is { } freeMemory && freeMemory <= totalMemory && IsFresh(s.CollectedAt) ? $"{100d * (totalMemory - freeMemory) / totalMemory:F1}% {Tr("em uso", "used")}" : Tr("Uso indisponível", "Usage unavailable");
        if (_metricMemory is not null) _metricMemory.Text = $"{memoryUsed}\n{memory}\n{Tr("disponível / total", "available / total")}";
        if (_metricGpu is not null) _metricGpu.Text = $"{gpu}\n{gpuSensors}";
        if (_temperatureText is not null) _temperatureText.Text = temperatures;
        if (_metricStorage is not null)
        {
            var vols = _details?.Volumes?.Where(v => v.TotalBytes is > 0 && v.AvailableBytes is >= 0).ToArray() ?? [];
            _metricStorage.Text = vols.Length == 0 ? Tr("Indisponível", "Unavailable") : $"{vols.Sum(v => (double)v.AvailableBytes!.Value) / 1073741824d:F1} GiB\n{Tr("livres nos volumes", "free across volumes")}";
        }
        UpdateChart(); UpdateDetailRows();
        _contentText.Text = _route switch
        {
            "hardware" or "gpu" or "ram" or "storage" or "network" => _details is null ? Tr("Inventário indisponível ou em andamento.", "Inventory unavailable or in progress.") : Tr("Coletado em ", "Collected at ") + _details.CollectedAt.ToLocalTime().ToString("g") + Tr(" · dados de catálogo são identificados como referência.", " · catalog values are labeled as reference."),
            "sensors" => Tr("Sensores variam conforme hardware e permissões; alguns exigem PawnIO instalado separadamente. O Nexus não instala drivers.", "Sensors depend on hardware and permissions; some require PawnIO installed separately. Nexus does not install drivers.") + "\n" + (sensorDetails.Length == 0 ? Tr("Aguardando leitura.", "Waiting for readings.") : Tr($"{_sensors.Count} sensores retornados pela coleta.", $"{_sensors.Count} sensors returned by the collector.")),
            "energy" => Tr("Detalhes de bateria ainda não migrados; confira os sensores de energia disponíveis.", "Battery details not migrated yet; check available power sensors."),
            "diagnosis" => Tr("Análise local e somente leitura. A ausência de alertas não comprova estabilidade ou integridade.", "Local read-only analysis. No alerts do not prove stability or integrity."),
            "benchmark" or "stress" or "stability" or "overclock" or "processes" or "tweaks" or "startup" or "games" or "fps" or "bottleneck" or "overlay" or "drivers" or "apps" or "com" or "serial" or "rgb" => Tr("Indisponível nesta Alpha. A migração e a revisão de segurança deste módulo estão pendentes.", "Unavailable in this Alpha. Migration and security review for this module are pending."),
            "history" => _history.Count == 0 ? Tr("Nenhuma amostra persistida. A coleta é limitada a uma amostra por minuto.", "No saved samples. Collection is limited to one sample per minute.") : Tr("Últimas medições de CPU e memória", "Recent CPU and memory samples") + "\n\n" + string.Join("\n", _history.Take(60).Select(h => $"{h.At.ToLocalTime():g}  ·  CPU {(h.CpuPercent is { } historicalCpu ? historicalCpu.ToString("F1") + "%" : "—")}  ·  RAM {(h.MemoryAvailableBytes is { } a ? (a / 1073741824d).ToString("F2") + " GiB" : "—")}  ·  {Tr("perfil", "profile")}: {h.Profile ?? "—"}")),
            _ => $"{s.OperatingSystem} · {s.Architecture}\nCPU: {cpuName} · {s.LogicalProcessors} {Tr("processadores lógicos", "logical processors")}\nGPU: {gpu}\n{Tr("Atualizado", "Updated")}: {s.CollectedAt.ToLocalTime():T}\n\n{ProfileHint()}"
        };
        if (_secondaryText is not null) _secondaryText.Text = _diagnosis ?? Tr("Diagnóstico ainda não executado.", "Diagnosis has not been run yet.");
    }
    private void UpdateChart()
    {
        if (_chart is null) return;
        _chart.Samples = _chartHistory.ToArray(); _chart.Metric = _chartMetric; _chart.Minutes = _chartMinutes; _chart.Dark = _settings.DarkTheme; _chart.InvalidateVisual();
        if (_chartStatus is not null)
        {
            var last = _chartHistory.LastOrDefault(); var pair = last is null ? (Cpu: (double?)null, Gpu: (double?)null) : DashboardSeries.Select(last, _chartMetric);
            string unit = _chartMetric switch { "temperature" => "°C", "power" => "W", "frequency" => "MHz", _ => "%" };
            string Show(double? v) => v is { } n && double.IsFinite(n) ? $"{n:F1} {unit}" : Tr("indisponível", "unavailable");
            _chartStatus.Text = _demo ? Tr("DEMO: gráfico sem leituras reais.", "DEMO: chart has no real readings.") : $"CPU {Show(pair.Cpu)} · GPU {Show(pair.Gpu)}  |  " + Tr("Escala automática; primeiro sensor compatível. Série iniciada ao abrir o Nexus.", "Automatic scale; first compatible sensor. History starts when Nexus opens.");
        }
    }
    private void UpdateDetailRows()
    {
        if (_detailRows is null) return;
        _detailRows.Children.Clear();
        void Row(string label, string value, string source)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,2*,2*"), Margin = new Thickness(0, 3) };
            grid.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, FontSize = 12 });
            var v = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, FontSize = 12 }; Grid.SetColumn(v, 1); grid.Children.Add(v);
            var o = new TextBlock { Text = source, TextWrapping = TextWrapping.Wrap, FontSize = 11, Opacity = 0.65 }; Grid.SetColumn(o, 2); grid.Children.Add(o);
            _detailRows.Children.Add(grid);
        }
        if (_demo) return;
        if (_route == "sensors")
        {
            foreach (var x in _sensors.Where(x => SensorSearch.Matches(x, _sensorFilter) && SensorCategory.Matches(x, _sensorCategory)).OrderByDescending(IsFavorite).Take(400))
            {
                string value = !IsFresh(x.At) ? Tr("Obsoleto", "Stale") : x.Status != "Disponível" ? Status(x.Status) : x.Value is { } n && double.IsFinite(n) ? $"{n:F1} {x.Unit}" : Tr("Leitura inválida", "Invalid reading");
                string label = (IsFavorite(x) ? "★ " : "") + x.Name;
                string detail = x.Source;
                if (_sensorHistory.TryGetValue(SensorSeriesKey(x), out var series) && series.Statistics() is { } stats) detail += $" · mín/média/máx {stats.Minimum:F1}/{stats.Mean:F1}/{stats.Maximum:F1}";
                if (_alertStates.TryGetValue(SensorSeriesKey(x), out var alert) && alert.Known && alert.Active) detail += Tr(" · ALERTA: limite atingido", " · ALERT: threshold reached");
                Row(label, value, detail);
            }
            return;
        }
        if (_details is null) return;
        IEnumerable<HardwareFact> rows = _details.Facts;
        rows = _route switch { "gpu" => rows.Where(f => f.Category == "GPU"), "ram" => rows.Where(f => f.Category == "Memória"), "storage" => rows.Where(f => f.Category is "Discos físicos" or "Volumes"), "network" => rows.Where(f => f.Category == "Rede"), _ => rows };
        foreach (var f in rows.Take(800)) Row(HardwareCategory(f.Category) + " · " + HardwareName(f), f.Value is null ? Status(f.Status) : Value(f), f.Source);
    }
    private string FormatDiagnosis(Snapshot s) => string.Join("\n\n", Diagnosis.Evaluate(s, _settings.Language, FreshHardware()).Select(x => $"{x.Severity} · {x.Evidence}\n{x.Recommendation}"));
    private void BuildReports(StackPanel stack)
    {
        stack.Children.Add(new TextBlock { Text = Tr("A exportação inclui SO, arquitetura, CPU, memória, achados e leituras sem nomes de dispositivos. Identificadores diretos não são incluídos; combinações de dados podem identificar um dispositivo.", "The export contains OS, architecture, CPU, memory, findings and readings without device names. Direct identifiers are excluded; combinations of data may identify a device."), TextWrapping = TextWrapping.Wrap });
        var buttons = new WrapPanel();
        foreach (bool html in new[] { false, true }) { var b = new Button { Content = html ? Tr("Exportar HTML", "Export HTML") : Tr("Exportar JSON", "Export JSON"), Margin = new Thickness(0, 0, 10, 0), IsEnabled = !_demo }; b.Click += async (_, _) => await ExportAsync(html); buttons.Children.Add(b); }
        stack.Children.Add(buttons);
    }
    private void BuildSettings(StackPanel stack)
    {
        void Label(string text) => stack.Children.Add(new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 0) });
        Label(Tr("Perfil de uso (não altera o sistema)", "Usage profile (does not change the system)"));
        string[] labels = En ? ["Balanced", "Gaming", "Office", "Development", "Creation", "Laptop", "Enthusiast", "Technical support", "Custom"] : ["Equilibrado", "Gaming", "Escritório", "Desenvolvimento", "Criação", "Notebook", "Entusiasta", "Suporte técnico", "Personalizado"];
        var profile = new ComboBox { ItemsSource = labels, SelectedIndex = Math.Max(0, Array.IndexOf(UserSettings.Profiles, _settings.Profile)), MinWidth = 230 };
        AutomationProperties.SetName(profile, Tr("Perfil de uso", "Usage profile"));
        profile.SelectionChanged += async (_, _) => { if (profile.SelectedIndex >= 0) await SaveSettingsAsync(_settings with { Profile = UserSettings.Profiles[profile.SelectedIndex] }); }; stack.Children.Add(profile);
        Label(Tr("Idioma", "Language"));
        var language = new ComboBox { ItemsSource = new[] { "Português (Brasil)", "English (US)" }, SelectedIndex = En ? 1 : 0, MinWidth = 230 };
        AutomationProperties.SetName(language, Tr("Idioma", "Language"));
        language.SelectionChanged += async (_, _) => { if (language.SelectedIndex < 0) return; await SaveSettingsAsync(_settings with { Language = language.SelectedIndex == 1 ? "en-US" : "pt-BR" }); _diagnosis = null; if (_route == "settings") Navigate("settings"); }; stack.Children.Add(language);
        Label(Tr("Atualização dos sensores", "Sensor refresh interval"));
        var interval = new ComboBox { ItemsSource = Enumerable.Range(1, 10).Select(i => $"{i} s").ToArray(), SelectedIndex = _settings.IntervalSeconds - 1, MinWidth = 230 };
        AutomationProperties.SetName(interval, Tr("Intervalo de atualização", "Refresh interval"));
        interval.SelectionChanged += async (_, _) => { if (interval.SelectedIndex < 0) return; await SaveSettingsAsync(_settings with { IntervalSeconds = interval.SelectedIndex + 1 }); _timer.Interval = TimeSpan.FromSeconds(_settings.IntervalSeconds); }; stack.Children.Add(interval);
        Label(Tr("Retenção do histórico", "History retention"));
        int[] retention = [1, 7, 30, 90]; var retentionBox = new ComboBox { ItemsSource = retention.Select(i => $"{i} " + Tr("dias", "days")).ToArray(), SelectedIndex = Math.Max(0, Array.IndexOf(retention, _settings.RetentionDays)), MinWidth = 230 };
        AutomationProperties.SetName(retentionBox, Tr("Retenção do histórico", "History retention"));
        retentionBox.SelectionChanged += async (_, _) => { if (retentionBox.SelectedIndex >= 0) await SaveSettingsAsync(_settings with { RetentionDays = retention[retentionBox.SelectedIndex] }); }; stack.Children.Add(retentionBox);
        var theme = new Button { Content = _settings.DarkTheme ? Tr("Usar tema claro", "Use light theme") : Tr("Usar tema escuro", "Use dark theme") };
        theme.Click += async (_, _) => { await SaveSettingsAsync(_settings with { DarkTheme = !_settings.DarkTheme }); ApplyTheme(); if (_route == "settings") Navigate("settings"); }; stack.Children.Add(theme);
        var backup = new Button { Content = Tr("Criar backup do histórico", "Back up history"), IsEnabled = !_demo };
        backup.Click += async (_, _) => await BackupAsync(); stack.Children.Add(backup);
        var demo = new Button { Content = _demo ? Tr("Sair do modo DEMO", "Exit DEMO mode") : Tr("Abrir modo DEMO", "Open DEMO mode") };
        demo.Click += (_, _) => { _demo = !_demo; Navigate("overview"); }; stack.Children.Add(demo);
        stack.Children.Add(new TextBlock { Text = Tr("O histórico armazena CPU e memória agregadas e o perfil escolhido; favoritos e alertas guardam nomes locais dos sensores selecionados. A exportação exclui identificadores diretos.", "History stores aggregate CPU and memory and the selected profile; favorites and alerts store selected local sensor names. Exports exclude direct identifiers."), TextWrapping = TextWrapping.Wrap, Opacity = 0.75 });
    }
    private async Task SaveSettingsAsync(UserSettings settings)
    {
        _settings = settings.Validate();
        var requested = _settings;
        try
        {
            await _settingsGate.WaitAsync(_stop.Token);
            try
            {
                if (!ReferenceEquals(requested, _settings)) return;
                if (_store is not { } store) throw new InvalidOperationException();
                await Task.Run(() => store.SaveSettingsAsync(requested, _stop.Token), _stop.Token);
                if (ReferenceEquals(requested, _settings)) { _storageProblem = null; _status.Text = Tr("Configurações salvas localmente.", "Settings saved locally."); }
            }
            finally { _settingsGate.Release(); }
        }
        catch (OperationCanceledException) { _status.Text = Tr("Operação cancelada.", "Operation canceled."); }
        catch (Exception ex) { _storageProblem = ex.GetType().Name; _status.Text = StorageMessage(); }
    }
    private async Task RefreshAsync()
    {
        if (_busy)
        {
            if (_snapshot is { } previous && !IsFresh(previous.CollectedAt)) _status.Text = Tr("Coleta em andamento; leituras anteriores estão obsoletas.", "Collection in progress; previous readings are stale.");
            UpdatePage(); return;
        }
        _busy = true;
        try
        {
            _snapshot = await Task.Run(() => _inventory.CollectAsync(_stop.Token), _stop.Token);
            var sample = _snapshot;
            _recent.Enqueue(new(sample.CollectedAt, sample.CpuPercent.Value, sample.TotalMemoryBytes.Value, sample.AvailableMemoryBytes.Value));
            while (_recent.Count > 600) _recent.Dequeue();
            UpdatePage();
            _sensors = await _sensorProvider.ReadSensorsAsync(_stop.Token);
            var point = DashboardSeries.Capture(_snapshot, _sensors, _settings.IntervalSeconds); _chartHistory.Enqueue(point);
            while (_chartHistory.Count > 1800 || (_chartHistory.Count > 0 && point.At - _chartHistory.Peek().At > TimeSpan.FromMinutes(15))) _chartHistory.Dequeue();
            UpdateSensorHistory(_sensors);
            if (!_demo) UpdateAlertStates();
            if (!_demo && _store is { } store && _snapshot.CollectedAt - _lastStored >= TimeSpan.FromMinutes(1))
            {
                var s = _snapshot;
                try
                {
                    await Task.Run(() => store.SaveSampleAsync(new(s.CollectedAt, s.CpuPercent.Value, s.TotalMemoryBytes.Value, s.AvailableMemoryBytes.Value, _settings.Profile), _settings.RetentionDays, _stop.Token), _stop.Token);
                    _lastStored = s.CollectedAt;
                    _history = await Task.Run(() => store.ReadRecentAsync(60, _stop.Token), _stop.Token);
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { _store = null; _storageProblem = ex.GetType().Name; }
            }
            _status.Text = _storageProblem is not null ? StorageMessage() : Tr($"Atualizado às {_snapshot.CollectedAt.ToLocalTime():T} · somente leitura", $"Updated at {_snapshot.CollectedAt.ToLocalTime():T} · read-only"); UpdatePage();
        }
        catch (OperationCanceledException) { _status.Text = Tr("Operação cancelada.", "Operation canceled."); }
        catch (Exception ex) { _status.Text = Tr($"Falha de coleta ou armazenamento ({ex.GetType().Name}).", $"Collection or storage failed ({ex.GetType().Name})."); UpdatePage(); }
        finally { _busy = false; }
    }
    private async Task BackupAsync()
    {
        if (_store is not { } store) { _status.Text = Tr("Armazenamento indisponível.", "Storage unavailable."); return; }
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = Tr("Escolha um novo arquivo para backup", "Choose a new backup file"), SuggestedFileName = "nexus-backup.sqlite3", DefaultExtension = "sqlite3" });
            if (file is null) return;
            var path = file.TryGetLocalPath() ?? throw new NotSupportedException();
            await Task.Run(() => store.BackupToNewFileAsync(path, _stop.Token), _stop.Token);
            _status.Text = Tr("Backup criado; ele contém preferências e histórico local.", "Backup created; it contains preferences and local history.");
        }
        catch (OperationCanceledException) { _status.Text = Tr("Backup cancelado; pode existir um arquivo parcial.", "Backup canceled; a partial file may exist."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or Microsoft.Data.Sqlite.SqliteException) { _status.Text = Tr($"Backup falhou ({ex.GetType().Name}); um arquivo parcial pode ter sido criado. Escolha um nome novo.", $"Backup failed ({ex.GetType().Name}); a partial file may exist. Choose a new name."); }
    }
    private async Task ExportAsync(bool html)
    {
        if (_snapshot is not { } s || _demo || !IsFresh(s.CollectedAt)) { _status.Text = Tr("Aguarde uma leitura real e atual.", "Wait for a current real reading."); return; }
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = Tr("Salvar relatório", "Save report"), SuggestedFileName = html ? "nexus-relatorio.html" : "nexus-relatorio.json", DefaultExtension = html ? "html" : "json" });
            if (file is null) return;
            await using var stream = await file.OpenWriteAsync(); await Report.WriteAsync(stream, s, html, _stop.Token, _settings.Language, FreshHardware(), _sensors, _settings.IntervalSeconds);
            _status.Text = Tr("Relatório salvo. Revise o conteúdo antes de compartilhá-lo.", "Report saved. Review it before sharing.");
        }
        catch (OperationCanceledException) { _status.Text = Tr("Exportação cancelada.", "Export canceled."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Text.Json.JsonException or ArgumentException) { _status.Text = Tr($"Não foi possível salvar ({ex.GetType().Name}).", $"Could not save ({ex.GetType().Name})."); }
    }
}
