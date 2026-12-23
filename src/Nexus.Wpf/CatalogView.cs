using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ResetExplode;

internal sealed record StoreCard(Package Item, bool InitiallySelected, bool Favorite, bool Upgrade) : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    private string? _lookup;
    internal void SetLookup(string state)
    {
        _lookup=state;
        PropertyChanged?.Invoke(this,new(nameof(Status)));
    }

    public bool Selected { get; set; } = InitiallySelected;
    public string Star => Favorite ? "★" : "☆";
    public string Action => Item.State == "Só consulta" ? "Consultar" : Item.State != "Instalado" ? "Instalar" :
        Upgrade ? "Atualizar" : "Verificar";
    public bool Known => Software.Known(Item.Id);
    public bool ActionEnabled => !Known || (AppInstaller.WingetAvailable && !SensorMonitor.IsElevated);
    public string ActionText => ActionEnabled ? Action : AppInstaller.WingetAvailable ? "Sem elevação" : "Sem WinGet";
    public string ActionHint => ActionEnabled ? Action : WingetHealth.RestrictionNow ?? Action;
    public string Status => _lookup ?? (Upgrade ? "Atualização disponível" : Item.State) + (Item.Version=="—" ? "" : $" · {Item.Version}") + (Item.Available == "—" ? "" : $" → {Item.Available}");
    public bool Matches(int filter) => filter switch {
        1 => Item.State == "Instalado", 2 => Item.State == "Não detectado", 3 => Upgrade,
        4 => Favorite, 5 => Selected, _ => true };
}
internal sealed record StoreRow(string Heading, int Columns, StoreCard[] Cards)
{
    public Visibility ShowHeading => Heading == "" ? Visibility.Collapsed : Visibility.Visible;
    internal static IEnumerable<StoreRow> Build(IEnumerable<StoreCard> apps, int columns)
    {
        foreach (var group in apps.GroupBy(c => c.Item.Scope))
        {
            string label = group.Key switch {
                "Jogos" => "Jogos e launchers", "Hardware" => "Hardware e monitoramento",
                "Testes" => "Benchmarks e testes", "Criação" => "Criação de conteúdo",
                "Runtimes" => "Runtimes e dependências", _ => group.Key };
            foreach (var row in group.Chunk(columns))
            {
                yield return new(label,columns,row);
                label = "";
            }
        }
    }
}

internal static class CatalogIcon
{
    private static readonly SemaphoreSlim Slots = new(2);
    private static readonly Dictionary<string, (string Path, ImageSource? Image)> Cache = new();
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, out IntPtr large, IntPtr small, uint count);
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    // Standard installation resources only. ExtractIconEx reads the icon without launching the app.
    internal static string? InstalledResource(string id)
    {
        var relative = id switch
        {
            "Microsoft.PowerShell" => @"PowerShell\7\pwsh.exe",
            "Microsoft.Edge" => @"Microsoft\Edge\Application\msedge.exe",
            "Microsoft.VisualStudioCode" => @"Microsoft VS Code\Code.exe",
            "Valve.Steam" => @"Steam\steam.exe",
            "EpicGames.EpicGamesLauncher" => @"Epic Games\Launcher\Portal\Binaries\Win64\EpicGamesLauncher.exe",
            "Google.Chrome" => @"Google\Chrome\Application\chrome.exe",
            "Mozilla.Firefox" => @"Mozilla Firefox\firefox.exe",
            "Git.Git" => @"Git\git-bash.exe",
            "7zip.7zip" => @"7-Zip\7zFM.exe",
            "OpenJS.NodeJS.LTS" => @"nodejs\node.exe",
            "VideoLAN.VLC" => @"VideoLAN\VLC\vlc.exe",
            _ => null
        };
        if (relative==null) return null;
        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
        {
            var dir=Environment.GetFolderPath(folder);
            if (dir.Length < 4) continue;
            var candidate=Path.Combine(dir,relative);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    internal static string? LocalPath(string raw)
    {
        var file = raw.Trim();
        if (file.EndsWith(",0")) file = file[..^2];
        file = file.Trim().Trim('"');
        if (file.Length is < 4 or > 260 || file[1] != ':' || file[2] != '\\' ||
            !char.IsAsciiLetter(file[0]) || file[2..].Contains(':') || file.Contains('/') ||
            file.Contains("..") || !new[]{".exe",".ico"}.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase)) return null;
        return new[]{ Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
            .Select(Environment.GetFolderPath).Any(dir => dir.Length > 3 && file.StartsWith(dir+"\\", StringComparison.OrdinalIgnoreCase)) ? file : null;
    }

    internal static async Task<ImageSource?> Read(string id,string raw)
    {
        if (!Software.Known(id) || LocalPath(raw) is not string path) return null;
        await Slots.WaitAsync();
        try
        {
            lock(Cache) if (Cache.TryGetValue(id,out var previous) && previous.Path == path) return previous.Image;
            var result = await Task.Run(() => Extract(path));
            lock(Cache) Cache[id] = (path,result);
            return result;
        }
        catch { return null; }
        finally { Slots.Release(); }
    }

    private static ImageSource? Extract(string path)
    {
        var file = new FileInfo(path);
        var chain = new Stack<DirectoryInfo>();
        for (var dir=file.Directory; dir!=null; dir=dir.Parent) chain.Push(dir);
        if (chain.Any(dir => dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) ||
            file.Attributes.HasFlag(FileAttributes.ReparsePoint) || file.Length is <=0 or > 268435456) return null;
        if (ExtractIconEx(path,0,out var handle,IntPtr.Zero,1)!=1 || handle==IntPtr.Zero) return null;
        try
        {
            var bitmap=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(40,40));
            bitmap.Freeze();
            return bitmap;
        }
        finally { DestroyIcon(handle); }
    }
}

public partial class MainWindow
{
    private readonly HashSet<string> _upgrades = [];
    private int _cardColumns = 1;
    private CancellationTokenSource? _searchDelay;
    private StoreCard CardFor(Package item) => new(item, WinPackages.SelectedItems.Contains(item),
        _settings.SoftwareFavorites.Contains(item.Id), _upgrades.Contains(item.Id));

    private void UpdateStoreCount()
    {
        var items = WinPackages.Items.Cast<Package>().ToArray();
        StoreCount.Text = $"{items.Length} itens · {items.Count(x=>x.State=="Instalado")} detectados · {WinPackages.SelectedItems.Count} selecionados";
    }

    private void ShowCatalog()
    {
        bool software = _module == "Software";
        bool cards = software && !_settings.CompactCatalog;
        StoreTools.Visibility = software ? Visibility.Visible : Visibility.Collapsed;
        StoreRows.Visibility = cards ? Visibility.Visible : Visibility.Collapsed;
        WinPackages.Visibility = cards || _module=="History" ? Visibility.Collapsed : Visibility.Visible;
        if (!software) return;
        ChangeView.Content = cards ? "Lista" : "Cards";
        var items = WinPackages.Items.Cast<Package>().ToArray();
        UpdateStoreCount();
        StoreRows.ItemsSource = cards ? StoreRow.Build(items.Select(CardFor),_cardColumns).ToArray() : null;
    }

    private void StoreResize(object sender, SizeChangedEventArgs e)
    {
        int columns=Math.Clamp((int)((e.NewSize.Width-28)/246),1,6);
        if (_cardColumns==columns || _module!="Software") return;
        _cardColumns=columns;
        ShowCatalog();
    }

    private void SwitchStore(object sender,RoutedEventArgs e)
    {
        _settings.CompactCatalog = !_settings.CompactCatalog;
        SavePreferences();
        ShowCatalog();
    }

    private void SelectCard(object sender,RoutedEventArgs e)
    {
        if (sender is not CheckBox {DataContext: StoreCard card} box) return;
        if (!box.IsLoaded || box.IsChecked == card.Selected || !WinPackages.Items.Contains(card.Item)) return;
        card.Selected = box.IsChecked == true;
        if (card.Selected) WinPackages.SelectedItems.Add(card.Item);
        else WinPackages.SelectedItems.Remove(card.Item);
        if (StoreFilter.SelectedIndex==5) FilterWindows();
        else UpdateStoreCount();
    }

    private async void InspectPackage(object sender,RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: StoreCard card } button || _winCts!=null) return;
        var app=card.Item;
        using var cancel=new CancellationTokenSource();
        _winCts=cancel;
        WinCancel.IsEnabled=true;
        button.IsEnabled=false;
        card.SetLookup("Consultando…");
        WinStatus.Text="Consultando "+app.Id+"…";
        try
        {
            var status=card.Known ? await WingetHealth.Lookup(app.Id,cancel.Token) : "Somente consulta · "+app.Available;
            card.SetLookup(status);
            if(_module!="Software") return;
            WinDetail.Text=$"{app.Name} · {app.Scope} · {app.Id} · {app.Source} · {app.Vendor} · {app.State} {app.Version}\n{app.Dependencies}";
            WinStatus.Text=$"{app.Id} · {status} · "+(Software.CanRemove(app.Id)?"Remoção sujeita à confirmação local":"Sem remoção interna");
        }
        catch(OperationCanceledException){card.SetLookup("Consulta cancelada");WinStatus.Text="Consulta cancelada.";}
        finally { _winCts=null; WinCancel.IsEnabled=false; button.IsEnabled=true; }
    }

    private async void CardClick(object sender,RoutedEventArgs e)
    {
        if (sender is not Button {DataContext: StoreCard card} button || _winCts!=null) return;
        var p=card.Item;
        if (button.Tag as string=="Star" && card.Known)
        {
            if (!_settings.SoftwareFavorites.Remove(p.Id)) _settings.SoftwareFavorites.Add(p.Id);
            SavePreferences();
            FilterWindows();
            return;
        }
        if (!card.Known) { WinStatus.Text=$"{p.Name} · {p.Id} · {p.Available} · somente consulta"; return; }
        WinPackages.UnselectAll();
        WinPackages.SelectedItems.Add(p);
        ShowCatalog();
        await WindowsCommand(card.Action switch { "Instalar"=>"Install", "Atualizar"=>"Upgrade", _=>"Probe" });
    }

    private void IconChanged(object sender,DependencyPropertyChangedEventArgs e)
    {
        if(sender is Image image && image.IsLoaded) LoadIcon(image);
    }

    private void IconLoaded(object sender,RoutedEventArgs e) => LoadIcon((Image)sender);

    private async void LoadIcon(Image image)
    {
        System.Windows.Automation.AutomationProperties.SetAutomationId(image,"");
        image.Source=null;
        if (image.DataContext is not Package p || p.Source!="WinGet") return;
        try
        {
            var source=await CatalogIcon.Read(p.Id,p.IconPath) ?? await BrandAssets.Read(p.Id,ThemeManager.IsLight);
            if (source!=null && ReferenceEquals(image.DataContext,p))
            {
                image.Source=source;
                System.Windows.Automation.AutomationProperties.SetName(image,"Logo "+p.Name);
                System.Windows.Automation.AutomationProperties.SetAutomationId(image,"BrandLogo."+p.Id);
            }
        }
        catch(Exception ex) { JournalLog.Write("nexus",ex.GetType().Name,true); }
    }
}
