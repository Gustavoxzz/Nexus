using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows;

namespace ResetExplode;

public partial class MainWindow
{
    private readonly OfficialUpdates _updates = new(OfficialUpdates.Http, ReleaseCredential.Read);
    private ReleaseInfo? _available;
    private string _updateMessage = "Sem consulta nesta sessão.";
    private string? _startInstaller;

    private void RenderUpdate()
    {
        WinAuto.IsChecked = _settings.CheckOnStartup;
        WinVersion.Text = $"Instalada {OfficialUpdates.Installed} · Última versão {_available?.Version.ToString() ?? "—"}\n" +
            $"Última consulta {_settings.LastUpdateCheck?.ToLocalTime().ToString("g") ?? "—"} · {_updateMessage}\n{_settings.InstallStatus}";
        WinDownload.IsEnabled = _available?.Version > OfficialUpdates.Installed;
        WinNotes.IsEnabled = _available != null;
        WinGuideInfo.Text = "Use o link oficial ou configure uma credencial genérica do Windows com o endereço Nexus/Gustavoxzz/Nexus e um token refinado com leitura de conteúdo apenas neste repositório. Downloads exigem confirmação.";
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
        using var ct = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        try
        {
            var latest = await _updates.Latest(ct.Token);
            if (_closing || _winCts != null) return;
            RecordRelease(latest);
            if (latest.Version > OfficialUpdates.Installed) Toast("Nova versão do Nexus", $"Versão {latest.Version} em Windows → Atualizações.", "");
        }
        catch { JournalLog.Write("updater","consulta automática falhou",true); _updateMessage = "Consulta automática indisponível. Tente novamente."; }
    }

    private void RecordRelease(ReleaseInfo release)
    {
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
        if (WindowsBlocked || SensorMonitor.IsElevated || _lightRunning || ChkOverlay.IsChecked == true)
            throw new InvalidOperationException("Conclua operações, desligue integrações e use o Nexus sem elevação.");
        string? staged = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(12));
        var ct = deadline.Token;
        try
        {
            if (command == "Check")
            {
                _available = null;
                WinStatus.Text = "Consultando o GitHub…";
                UpdateNotesText.Text = "";
                RecordRelease(await _updates.Latest(ct));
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
            var progress = new Progress<int>(p => WinProgress.Value = p);
            await using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await _updates.Download(release, output, progress, ct);
            await using var locked = new FileStream(staged, FileMode.Open, FileAccess.Read, FileShare.Read);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(locked, ct));
            if (!hash.Equals(release.Digest, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
            bool signed = await SignatureStatus(staged, ct);
            if (!ConfirmChange($"SHA-256 verificado. {(signed ? "Assinatura válida." : "Sem assinatura digital.")} Salve seu trabalho. Fechar o Nexus e iniciar a instalação de {release.Version}?")) return;
            ct.ThrowIfCancellationRequested();
            if (WindowsBlocked || _lightRunning || ChkOverlay.IsChecked == true) throw new InvalidOperationException();
            _settings.PendingInstall = release.Version.ToString();
            _settings.Save();
            using var setup = Process.Start(new ProcessStartInfo(staged) { UseShellExecute = true, WorkingDirectory = directory })
                ?? throw new IOException();
            _startInstaller = staged;
        }
        catch (OperationCanceledException) { _updateMessage = "Cancelado ou tempo esgotado."; throw; }
        catch (Exception ex)
        {
            // Never render signed URLs, credentials, remote headers or process command lines.
            if (_startInstaller == null && _settings.PendingInstall != null)
            {
                _settings.PendingInstall = null;
                SavePreferences();
            }
            _updateMessage = ex is UnauthorizedAccessException or InvalidDataException || ex.GetType() == typeof(IOException)
                ? ex.Message : "Confira conexão, acesso privado, assinatura e espaço livre.";
            WinStatus.Text = "Falha na atualização. A instalação atual foi mantida.";
        }
        finally
        {
            if (staged != null && _startInstaller == null)
            {
                try { File.Delete(staged); } catch { WinStatus.Text = "Não foi possível limpar o download."; }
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
