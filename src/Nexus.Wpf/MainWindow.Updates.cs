using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Windows;

namespace ResetExplode;

public partial class MainWindow
{
    private readonly OfficialUpdates _updates = new(OfficialUpdates.Http, ReleaseCredential.Read);
    private ReleaseInfo? _available;
    private string _updateMessage = "Sem consulta nesta sessão.";
    private string _connection = "não verificada";
    private string _auth = "não verificada";
    private int _updateEpoch;
    private bool InstallBusy => WindowsBlocked || _lightRunning || ChkOverlay.IsChecked == true ||
        boost?.Busy==true || boost?.Armed==true;

    private void RenderUpdate()
    {
        WinAuto.IsChecked = _settings.CheckOnStartup;
        var details=_available is {} r ? $" · {r.Published?.ToLocalTime().ToString("g") ?? "sem data"} · {r.Size/1048576d:N2} MiB" : "";
        WinVersion.Text = $"Instalada {OfficialUpdates.Installed} · Última versão {_available?.Version.ToString() ?? "—"}{details}\\n" +
            $"Última consulta bem-sucedida {_settings.LastUpdateCheck?.ToLocalTime().ToString("g") ?? "—"} · {_updateMessage}\\n{_settings.InstallStatus}";
        WinConnection.Text=$"Conexão · {_connection}   |   Autenticação · {_auth}";
        WinDownload.IsEnabled = _available?.Version > OfficialUpdates.Installed;
        WinNotes.IsEnabled = _available != null;
        UpdateNotesText.Text=_available?.Notes ?? "";
        WinGuideInfo.Text = "O navegador exige uma conta GitHub autorizada no repositório privado. No Nexus, configure o acesso uma vez por perfil do Windows." +
            (SensorMonitor.IsElevated ? " Para instalar, reabra o Nexus sem administrador." : "");
    }

    private void Release_Click(object sender,RoutedEventArgs e)
    {
        WinStatus.Text="Entre no GitHub com uma conta autorizada para acessar a release privada.";
        OpenUrl(OfficialUpdates.Browser);
    }
    private void Auth_Click(object sender,RoutedEventArgs e)
    {
        ReleaseSecret.Clear();
        AuthPanel.Visibility=AuthPanel.IsVisible?Visibility.Collapsed:Visibility.Visible;
        if(AuthPanel.IsVisible) ReleaseSecret.Focus();
    }
    private async void SaveAuth_Click(object sender,RoutedEventArgs e) => await WindowsCommand("Authenticate");
    private void Forget_Click(object sender,RoutedEventArgs e)
    {
        if(!ConfirmChange("Remover apenas a credencial do Nexus deste perfil do Windows?")) return;
        ++_updateEpoch;
        ReleaseSecret.Clear();
        try
        {
            ReleaseCredential.Forget();
            _available=null;
            _auth="sem credencial";
            _updateMessage="Configure a autenticação para consultar novamente.";
            WinProgress.Value=0;
            DownloadStatus.Text="";
            RenderUpdate();
        }
        catch { WinStatus.Text="Não foi possível remover a credencial do Windows."; }
    }
    private void CopyUpdate_Click(object sender,RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText($"Nexus {OfficialUpdates.Installed} · Windows {Environment.OSVersion.Version} · admin={SensorMonitor.IsElevated} · disponível={_available?.Version} · {_connection} · {_auth} · {_updateMessage} · {WinProgress.Value}%");
            WinStatus.Text="Diagnóstico copiado sem credenciais, links ou notas.";
        }
        catch { WinStatus.Text="Área de transferência indisponível."; }
    }
    private void UpdateFailure(Exception ex)
    {
        _available=null;
        _connection=ex is UnauthorizedAccessException ? "não verificada" :
            ex is HttpRequestException or OperationCanceledException ? "consulta interrompida" : "consulta não concluída";
        _auth=ex is UnauthorizedAccessException ? "verifique a credencial" : "não confirmada";
        _updateMessage=ex switch {
            OperationCanceledException=>"Operação cancelada ou tempo esgotado.",
            HttpRequestException=>"Falha de conexão. Confira rede, proxy e acesso a api.github.com.",
            UnauthorizedAccessException when ex.Message.StartsWith("Credencial") || ex.Message.StartsWith("Use um token") ||
                ex.Message.StartsWith("Gerenciador") || ex.Message.StartsWith("Windows não")=>ex.Message,
            InvalidDataException=>ex.Message,
            IOException when ex.GetType()==typeof(IOException) && (ex.Message.StartsWith("GitHub") || ex.Message.StartsWith("Espaço"))=>ex.Message,
            _=>"Não foi possível concluir. Verifique permissões, espaço livre e o formato da release."
        };
        if(_updateMessage.StartsWith("GitHub 4")) { _connection="GitHub respondeu"; _auth="verifique o acesso privado"; }
        WinStatus.Text=_updateMessage;
        JournalLog.Write("updater",ex.GetType().Name,true);
        if(_module=="Updates") RenderUpdate();
    }

    private void WinAuto_Click(object sender, RoutedEventArgs e)
    {
        _settings.CheckOnStartup = WinAuto.IsChecked == true;
        SavePreferences();
    }

    private async Task AutoCheckAsync()
    {
        if (_closing) return;
        if (_settings.PendingInstall is string target)
        {
            _settings.InstallStatus = target == OfficialUpdates.Installed.ToString() ?
                $"Instalação confirmada na abertura · {target}" : "A atualização solicitada não foi confirmada.";
            _settings.PendingInstall = null;
            SavePreferences();
        }
        if (!_settings.CheckOnStartup || SensorMonitor.IsElevated || WindowsBlocked || _winCts != null) return;
        int epoch=_updateEpoch;
        using var ct = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        try
        {
            var latest = await _updates.Latest(ct.Token);
            if (_closing || _winCts != null || epoch!=_updateEpoch) return;
            RecordRelease(latest);
            if (latest.Version > OfficialUpdates.Installed) Toast("Nova versão do Nexus", $"Versão {latest.Version} em Windows → Atualizações.", "");
        }
        catch(Exception ex) { if (!_closing && _winCts==null && epoch==_updateEpoch) UpdateFailure(ex); }
    }

    private void RecordRelease(ReleaseInfo release)
    {
        _connection="GitHub acessível";
        _auth="acesso confirmado";
        _available = release;
        _settings.LastUpdateCheck = DateTimeOffset.Now;
        _updateMessage = release.Version > OfficialUpdates.Installed ? "Atualização disponível." : "Nenhuma versão mais recente.";
        SavePreferences();
        if (_module == "Updates") RenderUpdate();
    }

    private async Task UpdateCommand(string command, CancellationToken token)
    {
        if (command == "Notes") { UpdateNotesText.Text = _available?.Notes ?? ""; return; }
        JournalLog.Write("updater","ação solicitada");
        ++_updateEpoch;
        if(command=="Download" && (InstallBusy || SensorMonitor.IsElevated))
        {
            WinStatus.Text="Para instalar, encerre cargas e sessões Boost, desligue overlay e iluminação e abra o Nexus sem administrador.";
            return;
        }
        WinProgress.Value=0;
        DownloadStatus.Text="";
        FileStream? locked=null;
        string? staged = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(12));
        var ct = deadline.Token;
        try
        {
            if (command is "Check" or "Authenticate")
            {
                _available = null;
                WinStatus.Text = "Consultando o GitHub…";
                UpdateNotesText.Text = "";
                _updateMessage="Consultando a release estável…";
                _connection="consultando";
                _auth="verificando";
                RenderUpdate();
                using var query=CancellationTokenSource.CreateLinkedTokenSource(ct);
                query.CancelAfter(TimeSpan.FromSeconds(30));
                if(command=="Authenticate")
                {
                    var value=ReleaseCredential.Validate(ReleaseSecret.Password);
                    ReleaseSecret.Clear();
                    var candidate=new OfficialUpdates(OfficialUpdates.Http,()=>value);
                    var validated=await candidate.Latest(query.Token);
                    query.Token.ThrowIfCancellationRequested();
                    ReleaseCredential.Save(value);
                    AuthPanel.Visibility=Visibility.Collapsed;
                    RecordRelease(validated);
                }
                else RecordRelease(await _updates.Latest(query.Token));
                WinStatus.Text = _updateMessage;
                return;
            }
            if (_available is not { } release || release.Version <= OfficialUpdates.Installed) return;
            if (!ConfirmChange($"Baixar {release.FileName} ({release.Size / 1048576d:N1} MB) do repositório privado?")) return;
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nexus", "Updates", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            if (new DriveInfo(Path.GetPathRoot(directory)!).AvailableFreeSpace < release.Size + 500_000_000)
                throw new IOException("Espaço livre insuficiente.");
            staged = Path.Combine(directory, release.FileName);
            WinStatus.Text = "Baixando e conferindo a integridade…";
            int epoch=_updateEpoch;
            var progress = new Progress<int>(p => {
                if (_updateEpoch!=epoch || _closing || _winCts==null || ct.IsCancellationRequested) return;
                WinProgress.Value=p;
                DownloadStatus.Text=$"{p}% de {release.Size / 1048576d:N2} MiB";
            });
            await using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await _updates.Download(release, output, progress, ct);
            locked = new FileStream(staged, FileMode.Open, FileAccess.Read, FileShare.Read);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(locked, ct));
            if (!hash.Equals(release.Digest, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("SHA-256 divergente após gravação.");
            bool signed = await SignatureStatus(staged, ct);
            if (!ConfirmChange($"SHA-256 verificado. {(signed ? "Assinatura válida." : "Sem assinatura digital.")} Salve seu trabalho. Fechar o Nexus e iniciar a instalação de {release.Version}?")) return;
            ct.ThrowIfCancellationRequested();
            if (InstallBusy) { WinStatus.Text="Conclua as operações do Nexus antes de instalar."; return; }
            _settings.PendingInstall = release.Version.ToString();
            _settings.Save();
            App.ScheduleInstall(locked);
            locked=null;
        }
        catch (Exception ex)
        {
            if (!App.InstallPending && _settings.PendingInstall != null)
            {
                _settings.PendingInstall = null;
                SavePreferences();
            }
            UpdateFailure(ex);
        }
        finally
        {
            locked?.Dispose();
            ReleaseSecret.Clear();
            if (staged != null && !App.InstallPending)
            {
                try { File.Delete(staged); Directory.Delete(Path.GetDirectoryName(staged)!); }
                catch { WinStatus.Text="Não foi possível limpar o download."; }
            }
            RenderUpdate();
        }
    }

    private static async Task<bool> SignatureStatus(string file, CancellationToken ct)
    {
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
            { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory };
        info.Environment["NEXUS_SETUP"] = file;
        foreach (string arg in new[] { "-NoProfile", "-NonInteractive", "-Command",
            "$env:PSModulePath = \"$PSHOME\\Modules\"; $s = Get-AuthenticodeSignature -LiteralPath $env:NEXUS_SETUP -ErrorAction Stop; if ($s.Status -eq 'Valid') {exit 0}; if ($s.Status -eq 'NotSigned') {exit 2}; exit 1" })
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException();
        await process.WaitForExitAsync(ct);
        return process.ExitCode switch { 0 => true, 2 => false, _ => throw new InvalidDataException("Assinatura inválida ou não verificável.") };
    }
}
