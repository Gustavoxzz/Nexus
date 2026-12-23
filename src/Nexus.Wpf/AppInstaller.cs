using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Win32;

namespace ResetExplode;

/// <summary>App do catálogo "Instalar apps" (pós-formatação), instalado pelo winget.</summary>
public sealed class InstallableApp : INotifyPropertyChanged
{
    public string Category { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string DetectedVersion { get; set; } = "—";
    internal string IconPath { get; set; } = "";
    public string Publisher { get; set; } = "—";
    public string WingetId { get; init; } = "";
    /// <summary>Começo do nome em "Aplicativos instalados" (Painel de Controle), para saber se já está instalado.</summary>
    public string DisplayPrefix { get; init; } = "";
    public bool PreSelect { get; init; }

    private bool _selected, _installed;
    private string _status = "";

    public bool Selected { get => _selected; set => Set(ref _selected, value); }
    public bool Installed
    {
        get => _installed;
        set { Set(ref _installed, value); OnChanged(nameof(CanSelect)); }
    }
    public bool CanSelect => !Installed;
    public string Status { get => _status; set => Set(ref _status, value); }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? p = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
    private void Set<T>(ref T field, T value, [CallerMemberName] string? p = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnChanged(p);
    }
}

/// <summary>
/// Catálogo de apps essenciais e instalação silenciosa pelo winget (Gerenciador de Pacotes do Windows), que baixa
/// sempre a versão oficial mais recente do site do fabricante e confere o hash do instalador.
/// </summary>
public static class AppInstaller
{
    // The legacy "select all" page must not include remote access or system packages.
    internal static List<InstallableApp> Essentials() => Catalog().Where(a => a.WingetId is
        "Valve.Steam" or "Google.Chrome" or "Discord.Discord" or "Skillbrains.Lightshot" or
        "7zip.7zip" or "RARLab.WinRAR" or "VideoLAN.VLC").ToList();

    public static List<InstallableApp> Catalog() => new()
    {
        new() { Name = "Steam", Description = "Loja e biblioteca de jogos", WingetId = "Valve.Steam", DisplayPrefix = "Steam", Category = "Jogos" },
        new() { Name = "Epic Games Launcher", Description = "Loja e biblioteca Epic", WingetId = "EpicGames.EpicGamesLauncher", DisplayPrefix = "Epic Games Launcher", Category = "Jogos" },
        new() { Name = "GOG GALAXY", Description = "Biblioteca unificada de jogos", WingetId = "GOG.Galaxy", DisplayPrefix = "GOG GALAXY", Category = "Jogos" },
        new() { Name = "Ubisoft Connect", Description = "Biblioteca de jogos Ubisoft", WingetId = "Ubisoft.Connect", DisplayPrefix = "Ubisoft Connect", Category = "Jogos" },
        new() { Name = "EA app", Description = "Jogos da Electronic Arts", WingetId = "ElectronicArts.EADesktop", DisplayPrefix = "EA app", Category = "Jogos" },
        new() { Name = "Battle.net", Description = "Jogos da Blizzard", WingetId = "Blizzard.BattleNet", DisplayPrefix = "Battle.net", Category = "Jogos" },
        new() { Name = "Playnite", Description = "Organizador de bibliotecas", WingetId = "Playnite.Playnite", DisplayPrefix = "Playnite", Category = "Jogos" },
        new() { Name = "Heroic Games Launcher", Description = "Gerenciador de jogos", WingetId = "HeroicGamesLauncher.HeroicGamesLauncher", DisplayPrefix = "Heroic Games Launcher", Category = "Jogos" },
        new() { Name = "itch", Description = "Jogos independentes", WingetId = "ItchIo.Itch", DisplayPrefix = "itch", Category = "Jogos" },
        new() { Name = "CPU-Z", Description = "Identificação de CPU e memória", WingetId = "CPUID.CPU-Z", DisplayPrefix = "CPU-Z", Category = "Hardware" },
        new() { Name = "GPU-Z", Description = "Informações da placa gráfica", WingetId = "TechPowerUp.GPU-Z", DisplayPrefix = "GPU-Z", Category = "Hardware" },
        new() { Name = "HWiNFO", Description = "Inventário e sensores", WingetId = "REALiX.HWiNFO", DisplayPrefix = "HWiNFO", Category = "Hardware" },
        new() { Name = "AIDA64 Extreme", Description = "Diagnóstico e testes", WingetId = "FinalWire.AIDA64.Extreme", DisplayPrefix = "AIDA64 Extreme", Category = "Hardware" },
        new() { Name = "CrystalDiskInfo", Description = "Saúde de discos", WingetId = "CrystalDewWorld.CrystalDiskInfo", DisplayPrefix = "CrystalDiskInfo", Category = "Hardware" },
        new() { Name = "HWMonitor", Description = "Leitura de sensores", WingetId = "CPUID.HWMonitor", DisplayPrefix = "HWMonitor", Category = "Hardware" },
        new() { Name = "Speccy", Description = "Resumo do hardware", WingetId = "Piriform.Speccy", DisplayPrefix = "Speccy", Category = "Hardware" },
        new() { Name = "Fan Control", Description = "Controle de ventoinhas", WingetId = "Rem0o.FanControl", DisplayPrefix = "Fan Control", Category = "Hardware" },
        new() { Name = "Libre Hardware Monitor", Description = "Monitor de hardware", WingetId = "LibreHardwareMonitor.LibreHardwareMonitor", DisplayPrefix = "Libre Hardware Monitor", Category = "Hardware" },
        new() { Name = "MSI Afterburner", Description = "Ajustes de GPU", WingetId = "Guru3D.Afterburner", DisplayPrefix = "MSI Afterburner", Category = "Hardware" },
        new() { Name = "RivaTuner Statistics Server", Description = "Estatísticas em tela", WingetId = "Guru3D.RTSS", DisplayPrefix = "RivaTuner Statistics Server", Category = "Hardware" },
        new() { Name = "Cinebench R23", Description = "Teste de renderização", WingetId = "Maxon.CinebenchR23", DisplayPrefix = "Cinebench R23", Category = "Testes" },
        new() { Name = "OCCT", Description = "Estabilidade do computador", WingetId = "OCBase.OCCT.Personal", DisplayPrefix = "OCCT", Category = "Testes" },
        new() { Name = "CrystalDiskMark", Description = "Desempenho de armazenamento", WingetId = "CrystalDewWorld.CrystalDiskMark", DisplayPrefix = "CrystalDiskMark", Category = "Testes" },
        new() { Name = "FurMark 2", Description = "Teste de GPU", WingetId = "Geeks3D.FurMark.2", DisplayPrefix = "FurMark 2", Category = "Testes" },
        new() { Name = "Geekbench 6", Description = "Medição de desempenho", WingetId = "PrimateLabs.Geekbench.6", DisplayPrefix = "Geekbench 6", Category = "Testes" },
        new() { Name = "Prime95", Description = "Estabilidade de CPU", WingetId = "mersenne.prime95", DisplayPrefix = "Prime95", Category = "Testes" },
        new() { Name = "Blender", Description = "Modelagem e animação 3D", WingetId = "BlenderFoundation.Blender", DisplayPrefix = "Blender", Category = "Criação" },
        new() { Name = "GIMP", Description = "Editor de imagens", WingetId = "GIMP.GIMP.3", DisplayPrefix = "GIMP", Category = "Criação" },
        new() { Name = "Krita", Description = "Pintura digital", WingetId = "KDE.Krita", DisplayPrefix = "Krita", Category = "Criação" },
        new() { Name = "Inkscape", Description = "Desenho vetorial", WingetId = "Inkscape.Inkscape", DisplayPrefix = "Inkscape", Category = "Criação" },
        new() { Name = "OBS Studio", Description = "Gravação e transmissão", WingetId = "OBSProject.OBSStudio", DisplayPrefix = "OBS Studio", Category = "Criação" },
        new() { Name = "paint.net", Description = "Edição de imagens", WingetId = "dotPDN.PaintDotNet", DisplayPrefix = "paint.net", Category = "Criação" },
        new() { Name = "Audacity", Description = "Edição de áudio", WingetId = "Audacity.Audacity", DisplayPrefix = "Audacity", Category = "Criação" },
        new() { Name = "Shotcut", Description = "Edição de vídeo", WingetId = "Meltytech.Shotcut", DisplayPrefix = "Shotcut", Category = "Criação" },
        new() { Name = "Kdenlive", Description = "Montagem de vídeo", WingetId = "KDE.Kdenlive", DisplayPrefix = "Kdenlive", Category = "Criação" },
        new() { Name = "HandBrake", Description = "Conversão de vídeo", WingetId = "HandBrake.HandBrake", DisplayPrefix = "HandBrake", Category = "Criação" },
        new() { Name = "Discord", Description = "Conversas de voz e texto", WingetId = "Discord.Discord", DisplayPrefix = "Discord", Category = "Comunicação" },
        new() { Name = "Telegram Desktop", Description = "Mensagens", WingetId = "Telegram.TelegramDesktop", DisplayPrefix = "Telegram Desktop", Category = "Comunicação" },
        new() { Name = "Microsoft Teams", Description = "Comunicação em equipe", WingetId = "Microsoft.Teams", DisplayPrefix = "Microsoft Teams", Category = "Comunicação" },
        new() { Name = "Zoom Workplace", Description = "Reuniões por vídeo", WingetId = "Zoom.Zoom", DisplayPrefix = "Zoom Workplace", Category = "Comunicação" },
        new() { Name = "Slack", Description = "Colaboração em canais", WingetId = "SlackTechnologies.Slack", DisplayPrefix = "Slack", Category = "Comunicação" },
        new() { Name = "Google Chrome", Description = "Navegador do Google", WingetId = "Google.Chrome", DisplayPrefix = "Google Chrome", Category = "Navegadores" },
        new() { Name = "Mozilla Firefox", Description = "Navegador da Mozilla", WingetId = "Mozilla.Firefox", DisplayPrefix = "Mozilla Firefox", Category = "Navegadores" },
        new() { Name = "Brave", Description = "Navegador com proteção de privacidade", WingetId = "Brave.Brave", DisplayPrefix = "Brave", Category = "Navegadores" },
        new() { Name = "Opera", Description = "Navegador de internet", WingetId = "Opera.Opera", DisplayPrefix = "Opera", Category = "Navegadores" },
        new() { Name = "Opera GX", Description = "Navegador voltado a jogos", WingetId = "Opera.OperaGX", DisplayPrefix = "Opera GX", Category = "Navegadores" },
        new() { Name = "Vivaldi", Description = "Navegador personalizável", WingetId = "Vivaldi.Vivaldi", DisplayPrefix = "Vivaldi", Category = "Navegadores" },
        new() { Name = "Microsoft Edge", Description = "Navegador da Microsoft", WingetId = "Microsoft.Edge", DisplayPrefix = "Microsoft Edge", Category = "Navegadores" },
        new() { Name = "Visual Studio Code", Description = "Editor de código", WingetId = "Microsoft.VisualStudioCode", DisplayPrefix = "Visual Studio Code", Category = "Desenvolvimento" },
        new() { Name = "Visual Studio Community 2022", Description = "Ambiente integrado de desenvolvimento", WingetId = "Microsoft.VisualStudio.2022.Community", DisplayPrefix = "Visual Studio Community 2022", Category = "Desenvolvimento" },
        new() { Name = "Git", Description = "Controle de versão", WingetId = "Git.Git", DisplayPrefix = "Git", Category = "Desenvolvimento" },
        new() { Name = "GitHub Desktop", Description = "Interface gráfica para Git", WingetId = "GitHub.GitHubDesktop", DisplayPrefix = "GitHub Desktop", Category = "Desenvolvimento" },
        new() { Name = "Python 3.13", Description = "Interpretador Python", WingetId = "Python.Python.3.13", DisplayPrefix = "Python 3.13", Category = "Desenvolvimento" },
        new() { Name = "Node.js", Description = "Execução de JavaScript", WingetId = "OpenJS.NodeJS.LTS", DisplayPrefix = "Node.js", Category = "Desenvolvimento" },
        new() { Name = "Microsoft OpenJDK 21", Description = "Kit de desenvolvimento Java", WingetId = "Microsoft.OpenJDK.21", DisplayPrefix = "Microsoft OpenJDK 21", Category = "Desenvolvimento" },
        new() { Name = "Notepad++", Description = "Editor de texto", WingetId = "Notepad++.Notepad++", DisplayPrefix = "Notepad++", Category = "Desenvolvimento" },
        new() { Name = "Docker Desktop", Description = "Gerenciamento de contêineres", WingetId = "Docker.DockerDesktop", DisplayPrefix = "Docker Desktop", Category = "Desenvolvimento" },
        new() { Name = "Postman", Description = "Teste de APIs", WingetId = "Postman.Postman", DisplayPrefix = "Postman", Category = "Desenvolvimento" },
        new() { Name = "DBeaver", Description = "Cliente de bancos de dados", WingetId = "DBeaver.DBeaver.Community", DisplayPrefix = "DBeaver", Category = "Desenvolvimento" },
        new() { Name = "PowerShell", Description = "Terminal de automação", WingetId = "Microsoft.PowerShell", DisplayPrefix = "PowerShell", Category = "Desenvolvimento" },
        new() { Name = "Windows Terminal", Description = "Host de terminais", WingetId = "Microsoft.WindowsTerminal", DisplayPrefix = "Windows Terminal", Category = "Desenvolvimento" },
        new() { Name = "LibreOffice", Description = "Suíte de escritório", WingetId = "TheDocumentFoundation.LibreOffice", DisplayPrefix = "LibreOffice", Category = "Produtividade" },
        new() { Name = "ONLYOFFICE Desktop Editors", Description = "Editores de documentos", WingetId = "ONLYOFFICE.DesktopEditors", DisplayPrefix = "ONLYOFFICE Desktop Editors", Category = "Produtividade" },
        new() { Name = "Obsidian", Description = "Notas em Markdown", WingetId = "Obsidian.Obsidian", DisplayPrefix = "Obsidian", Category = "Produtividade" },
        new() { Name = "Notion", Description = "Organização de projetos", WingetId = "Notion.Notion", DisplayPrefix = "Notion", Category = "Produtividade" },
        new() { Name = "Microsoft 365", Description = "Aplicativos de escritório", WingetId = "Microsoft.Office", DisplayPrefix = "Microsoft 365", Category = "Produtividade" },
        new() { Name = "SumatraPDF", Description = "Leitor de documentos", WingetId = "SumatraPDF.SumatraPDF", DisplayPrefix = "SumatraPDF", Category = "Produtividade" },
        new() { Name = "Adobe Acrobat Reader", Description = "Leitor de PDF", WingetId = "Adobe.Acrobat.Reader.64-bit", DisplayPrefix = "Adobe Acrobat Reader", Category = "Produtividade" },
        new() { Name = "PDF24 Creator", Description = "Ferramentas de PDF", WingetId = "geeksoftwareGmbH.PDF24Creator", DisplayPrefix = "PDF24 Creator", Category = "Produtividade" },
        new() { Name = "VLC media player", Description = "Reprodutor de mídia", WingetId = "VideoLAN.VLC", DisplayPrefix = "VLC media player", Category = "Multimídia" },
        new() { Name = "Spotify", Description = "Música e podcasts", WingetId = "Spotify.Spotify", DisplayPrefix = "Spotify", Category = "Multimídia" },
        new() { Name = "foobar2000", Description = "Reprodutor de áudio", WingetId = "PeterPawlowski.foobar2000", DisplayPrefix = "foobar2000", Category = "Multimídia" },
        new() { Name = "MPC-HC", Description = "Reprodutor de vídeo", WingetId = "clsid2.mpc-hc", DisplayPrefix = "MPC-HC", Category = "Multimídia" },
        new() { Name = "Plex", Description = "Biblioteca de mídia", WingetId = "Plex.Plex", DisplayPrefix = "Plex", Category = "Multimídia" },
        new() { Name = "7-Zip", Description = "Compactação de arquivos", WingetId = "7zip.7zip", DisplayPrefix = "7-Zip", Category = "Utilitários" },
        new() { Name = "WinRAR", Description = "Compactador comercial", WingetId = "RARLab.WinRAR", DisplayPrefix = "WinRAR", Category = "Utilitários" },
        new() { Name = "PowerToys", Description = "Ferramentas de produtividade", WingetId = "Microsoft.PowerToys", DisplayPrefix = "PowerToys", Category = "Utilitários" },
        new() { Name = "Rufus", Description = "Criação de mídia inicializável", WingetId = "Rufus.Rufus", DisplayPrefix = "Rufus", Category = "Utilitários" },
        new() { Name = "Ventoy", Description = "Gerenciamento de mídia inicializável", WingetId = "Ventoy.Ventoy", DisplayPrefix = "Ventoy", Category = "Utilitários" },
        new() { Name = "Everything", Description = "Busca de arquivos", WingetId = "voidtools.Everything", DisplayPrefix = "Everything", Category = "Utilitários" },
        new() { Name = "WizTree", Description = "Visualização do espaço ocupado", WingetId = "AntibodySoftware.WizTree", DisplayPrefix = "WizTree", Category = "Utilitários" },
        new() { Name = "TreeSize Free", Description = "Análise de pastas", WingetId = "JAMSoftware.TreeSize.Free", DisplayPrefix = "TreeSize Free", Category = "Utilitários" },
        new() { Name = "ShareX", Description = "Captura de tela", WingetId = "ShareX.ShareX", DisplayPrefix = "ShareX", Category = "Utilitários" },
        new() { Name = "Lightshot", Description = "Captura e anotação", WingetId = "Skillbrains.Lightshot", DisplayPrefix = "Lightshot", Category = "Utilitários" },
        new() { Name = "Ditto", Description = "Histórico da área de transferência", WingetId = "Ditto.Ditto", DisplayPrefix = "Ditto", Category = "Utilitários" },
        new() { Name = "AutoHotkey", Description = "Automação por atalhos", WingetId = "AutoHotkey.AutoHotkey", DisplayPrefix = "AutoHotkey", Category = "Utilitários" },
        new() { Name = "EarTrumpet", Description = "Volume por aplicativo", WingetId = "File-New-Project.EarTrumpet", DisplayPrefix = "EarTrumpet", Category = "Utilitários" },
        new() { Name = "AnyDesk", Description = "Suporte remoto. Nunca forneça acesso a desconhecidos", WingetId = "AnyDesk.AnyDesk", DisplayPrefix = "AnyDesk", Category = "Acesso remoto" },
        new() { Name = "TeamViewer", Description = "Suporte remoto. Autorize apenas pessoas de confiança", WingetId = "TeamViewer.TeamViewer", DisplayPrefix = "TeamViewer", Category = "Acesso remoto" },
        new() { Name = "Parsec", Description = "Transmissão remota da área de trabalho", WingetId = "Parsec.Parsec", DisplayPrefix = "Parsec", Category = "Acesso remoto" },
        new() { Name = "Chrome Remote Desktop Host", Description = "Acesso remoto do Chrome", WingetId = "Google.ChromeRemoteDesktopHost", DisplayPrefix = "Chrome Remote Desktop Host", Category = "Acesso remoto" },
        new() { Name = "Microsoft Visual C++ 2015", Description = "Bibliotecas de execução x64", WingetId = "Microsoft.VCRedist.2015+.x64", DisplayPrefix = "Microsoft Visual C++ 2015", Category = "Runtimes" },
        new() { Name = "Microsoft Windows Desktop Runtime - 10", Description = "Execução de aplicativos .NET", WingetId = "Microsoft.DotNet.DesktopRuntime.10", DisplayPrefix = "Microsoft Windows Desktop Runtime - 10", Category = "Runtimes" },
        new() { Name = "Temurin 21 JRE", Description = "Ambiente de execução Java", WingetId = "EclipseAdoptium.Temurin.21.JRE", DisplayPrefix = "Temurin 21 JRE", Category = "Runtimes" },
        new() { Name = "DirectX Runtime", Description = "Bibliotecas de jogos", WingetId = "Microsoft.DirectX", DisplayPrefix = "DirectX Runtime", Category = "Runtimes" },
        new() { Name = "Microsoft Edge WebView2 Runtime", Description = "Componente web compartilhado", WingetId = "Microsoft.EdgeWebView2Runtime", DisplayPrefix = "Microsoft Edge WebView2 Runtime", Category = "Runtimes" },
    };

    public static string WingetPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");

    private static readonly HashSet<string> Ids = Catalog().Select(a => a.WingetId).ToHashSet();
    internal static bool AllowedPackage(string id) =>
        id == "ArduinoSA.IDE.stable" || Ids.Contains(id);

    public static bool WingetAvailable => File.Exists(WingetPath);

    /// <summary>Nomes em "Aplicativos instalados" (máquina 64/32 bits e usuário atual).</summary>
    private static List<(string Name, string Version, string Publisher, string Icon)> InstalledNames()
    {
        var names = new List<(string, string, string, string)>();
        const string path = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
        foreach (var (hive, view) in new[] { (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32),
                                             (RegistryHive.CurrentUser, RegistryView.Default) })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var root = baseKey.OpenSubKey(path);
                if (root == null) continue;
                foreach (var sub in root.GetSubKeyNames())
                {
                    using var k = root.OpenSubKey(sub);
                    if (k?.GetValue("DisplayName") is string n && !string.IsNullOrWhiteSpace(n)) names.Add((n.Trim(), k.GetValue("DisplayVersion") as string ?? "—", k.GetValue("Publisher") as string ?? "—", k.GetValue("DisplayIcon") as string ?? ""));
                }
            }
            catch { }
        }
        return names;
    }

    public static void RefreshInstalled(IEnumerable<InstallableApp> apps)
    {
        var names = InstalledNames();
        foreach (var a in apps)
        {
            var matches = names.Where(n => n.Name.Equals(a.DisplayPrefix, StringComparison.OrdinalIgnoreCase) ||
                n.Name.StartsWith(a.DisplayPrefix + " ", StringComparison.OrdinalIgnoreCase)).Distinct().ToArray();
            a.Installed = matches.Length > 0;
            a.DetectedVersion = matches.Length == 1 ? matches[0].Version : "—";
            a.Publisher = matches.Length == 1 ? matches[0].Publisher : "—";
            a.IconPath = matches.Length == 1 ? CatalogIcon.InstalledResource(a.WingetId) ?? matches[0].Icon : "";
            if (a.Installed) a.Selected = false;
        }
    }

    internal static async Task<string> CheckUpgrade(string id, CancellationToken token)
    {
        if (SensorMonitor.IsElevated || !AllowedPackage(id) || !WingetAvailable)
            throw new InvalidOperationException("Verifique o catálogo, o WinGet e execute o Nexus sem elevação.");
        var info = new ProcessStartInfo(WingetPath) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in new[] { "list", "--id", id, "--exact", "--upgrade-available", "--source", "winget", "--disable-interactivity" })
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException("WinGet indisponível.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        try { await process.WaitForExitAsync(deadline.Token); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill();
            throw;
        }
        await Task.WhenAll(output, errors);
        return process.ExitCode switch
        {
            0 when output.Result.Contains(id, StringComparison.OrdinalIgnoreCase) => "Atualização encontrada",
            unchecked((int)0x8A150014) => "Sem atualização detectada",
            _ => "Consulta inconclusiva"
        };
    }

    /// <summary>Instala um app em silêncio. Retorna (ok, mensagem curta).</summary>
    public static async Task<(bool Ok, string Message)> InstallAsync(InstallableApp app, CancellationToken ct, bool upgrade = false)
    {
        if (SensorMonitor.IsElevated) return (false, "Use o Nexus sem elevação para executar o WinGet.");
        if (!AllowedPackage(app.WingetId)) return (false, "Pacote fora do catálogo.");
        if (!WingetAvailable) return (false, "WinGet indisponível.");
        var psi = new ProcessStartInfo(WingetPath)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in new[] { upgrade ? "upgrade" : "install", "--id", app.WingetId, "-e", "--source", "winget",
            "--silent", "--accept-package-agreements", "--accept-source-agreements", "--disable-interactivity" })
            psi.ArgumentList.Add(arg);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Não foi possível iniciar o winget.");
        var outTask = p.StandardOutput.ReadToEndAsync(ct);
        var errTask = p.StandardError.ReadToEndAsync(ct);
        try { await p.WaitForExitAsync(ct); }
        catch (OperationCanceledException) { try { p.Kill(true); } catch { } throw; }
        string output = await outTask + await errTask;

        return p.ExitCode switch
        {
            0 => (true, "Instalado."),
            unchecked((int)0x8A15002B) or unchecked((int)0x8A150061) => (false, "Nenhuma mudança confirmada. Confira a versão instalada."),
            unchecked((int)0x8A150014) => (false, "Pacote não encontrado no winget."),
            unchecked((int)0x8A150008) => (false, "Falha no download: confira a internet e tente de novo."),
            _ => (false, $"Falhou (código 0x{p.ExitCode:X8}). {LastLine(output)}".Trim()),
        };
    }

    /// <summary>Última linha útil da saída do winget (sem as barras de progresso).</summary>
    private static string LastLine(string output) =>
        output.Split('\n', '\r').Select(l => l.Trim())
              .LastOrDefault(l => l.Length > 3 && !l.All(c => "-\\|/█▒ ".Contains(c)) && !l.Contains("KB /") && !l.Contains("MB /")) ?? "";
}
