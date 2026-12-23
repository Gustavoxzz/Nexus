using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32;

namespace ResetExplode;

internal enum OperationKind { RemoveApp, ShowExtensions, RestoreExtensions, Install, Upgrade, Uninstall, Preference, UndoPreference, CreatePoint }

internal sealed record Change(OperationKind Kind, string Target, string Before, string Desired,
    Package? App = null, Guid? Backup = null)
{
    public string Area => Kind switch
    {
        OperationKind.CreatePoint => "Recuperação",
        OperationKind.RemoveApp => "Debloat",
        OperationKind.Install or OperationKind.Upgrade or OperationKind.Uninstall => "Software Center",
        OperationKind.Preference or OperationKind.UndoPreference => "Preferências",
        _ => "Explorador"
    };
    public string Impact => Kind switch
    {
        OperationKind.RemoveApp => $"{App?.RiskLabel} · {App?.Dependencies}. Pode perder arquivos internos, preferências, mensagens e associações. Serviços e integrações podem parar. Salve os dados antes. Backup apenas de metadados. Reinstalação pela Store sem garantia de recuperação.",
        OperationKind.Uninstall => "Alto · o desinstalador pode remover dados e afetar integrações. Dependências e reinicialização dependem do fabricante. Salve seus dados. Apenas metadados são registrados. Reinstalação sem garantia pelo catálogo.",
        OperationKind.Install or OperationKind.Upgrade => (Target is "AnyDesk.AnyDesk" or "TeamViewer.TeamViewer" or
            "Parsec.Parsec" or "Google.ChromeRemoteDesktopHost" ? "Alto · permite acesso remoto. Não forneça códigos de acesso a terceiros." :
            "Moderado · revise a licença e o fornecedor.") +
            " Modo silencioso quando suportado. Ao confirmar você aceita os termos da fonte e do pacote. Dependências, reinício ou elevação podem ser necessários. Sem reversão automática.",
        OperationKind.CreatePoint => "Moderado · requer administrador e proteção já ativa. Ocupa espaço e pode substituir pontos antigos. Não protege documentos nem garante recuperação. O Windows pode limitar a frequência.",
        _ => "Baixo · HKCU. Backup do valor anterior. Pode exigir nova sessão. Reversível se o estado não mudar."
    };
    public static Change Point() => new(OperationKind.CreatePoint, "Proteção do Sistema", "Pontos existentes", "Criar ponto de restauração");
    public string Preview => Kind == OperationKind.CreatePoint ? $"{Desired} · {Impact}" : $"{Area} · {Target}\n{Before} → {Desired} · Usuário atual, sem elevação do Nexus. {Impact}";
    public static Change Remove(Package app) => new(OperationKind.RemoveApp, app.Id, app.Version, "Removido", app);
    public static Change Software(string id, bool upgrade) =>
        new(upgrade ? OperationKind.Upgrade : OperationKind.Install, id, upgrade ? "Instalado" : "Não detectado",
            upgrade ? "Atualização via WinGet" : "Instalação via WinGet");
    public static Change Uninstall(string id) => new(OperationKind.Uninstall, id, "Instalado", "Desinstalar via WinGet");
    public static Change Extensions() => new(OperationKind.ShowExtensions, ExplorerSetting.Target, "1", "0");

    public void Validate()
    {
        bool allowed = Kind switch
        {
            OperationKind.CreatePoint => this == Point(),
            OperationKind.RemoveApp => App != null && App.Risk != Exposure.Protected && this == Remove(App),
            OperationKind.Preference => this == UserOption.Find(Target).Plan(),
            OperationKind.UndoPreference => Backup.HasValue && this == UserOption.Find(Target).Plan(Backup),
            OperationKind.Uninstall => ResetExplode.Software.CanRemove(Target) && this == Uninstall(Target),
            OperationKind.Install or OperationKind.Upgrade => ResetExplode.Software.Known(Target) && this == Software(Target, Kind == OperationKind.Upgrade),
            OperationKind.ShowExtensions => this == Extensions(),
            OperationKind.RestoreExtensions => Backup.HasValue && Target == ExplorerSetting.Target && Before == "0" && Desired == "1" && App == null,
            _ => false
        };
        if (!allowed) throw new InvalidOperationException("Operação ou componente protegido.");
    }
}

internal sealed record Entry(Guid Id, DateTimeOffset At, string Windows, string Nexus, Change Action,
    string Result, string After, string Error)
{
    public string Category => Action.Area;
    public string Target => Action.Target;
    public string Restart => Category == "Explorador" ? "Nova sessão possível" : Category == "Debloat" ? "Não previsto" : "Depende do pacote";
    public string Recovery => Action.Kind switch
    {
        OperationKind.ShowExtensions or OperationKind.Preference => "Verificar valor atual e restaurar backup",
        OperationKind.RemoveApp => "Reinstalação manual pela Store, sem dados",
        _ => "Sem reversão automática"
    };
    public string Summary => $"{Action.Preview}\n{Result} · {After} · {Restart} · {Recovery} · {Error}\nRegistro {Id} · Windows {Windows} · Nexus {Nexus}";
}

internal interface IJournal
{
    void Save(Entry entry);
    List<Entry> Read();
}

internal sealed class OperationJournal(string folder) : IJournal
{
    public void Save(Entry entry)
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"{entry.Id:N}-{(entry.Result == "Pendente" ? "before" : "after")}.bin");
        byte[] blob = ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(entry), null, DataProtectionScope.CurrentUser);
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.Write(blob);
        file.Flush(true);
    }

    public List<Entry> Read()
    {
        if (!Directory.Exists(folder)) return [];
        var entries = new List<Entry>();
        foreach (var path in Directory.EnumerateFiles(folder, "*.bin"))
        {
            byte[] bytes = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
            var entry = JsonSerializer.Deserialize<Entry>(bytes) ?? throw new InvalidDataException();
            // A withdrawn catalog entry may be viewed, never replayed.
            if (entry.Action is null || !Enum.IsDefined(entry.Action.Kind)) throw new InvalidDataException();
            if (entry.Action.Kind is not (OperationKind.Install or OperationKind.Upgrade or OperationKind.Uninstall or OperationKind.RemoveApp))
                entry.Action.Validate();
            entries.Add(entry);
        }
        return entries.GroupBy(e => e.Id).Select(g => g.OrderBy(e => e.Result == "Pendente").First())
            .OrderByDescending(e => e.At).ToList();
    }
}

internal static class ExplorerSetting
{
    internal const string Target = "Explorer / HideFileExt";
    private const string Path = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    internal static int Current()
    {
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        foreach (var path in new[] { @"Software\Policies\Microsoft\Windows\Explorer", @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" })
        {
            using var policy = hive.OpenSubKey(path);
            if (policy != null && policy.ValueCount > 0) throw new InvalidOperationException("Política do Explorador detectada.");
        }
        using var key = Registry.CurrentUser.OpenSubKey(Path);
        return key?.GetValue("HideFileExt") is int n && n is 0 or 1 ? n :
            throw new InvalidOperationException("Preferência de extensões indisponível.");
    }

    internal static string Set(Change action)
    {
        action.Validate();
        if (action.Target != Target || Current().ToString() != action.Before)
            throw new InvalidOperationException("O valor atual mudou. Revise o backup.");
        using var key = Registry.CurrentUser.OpenSubKey(Path, true) ?? throw new UnauthorizedAccessException();
        key.SetValue("HideFileExt", int.Parse(action.Desired), RegistryValueKind.DWord);
        if (Current().ToString() != action.Desired) throw new IOException("Valor não confirmado.");
        return action.Desired;
    }
}

internal sealed class Operations(IJournal journal, Func<Change, Task<string>> apply, Func<bool> permits)
{
    private int _active;
    internal static Operations Windows(IJournal history) => new(history, ApplyWindows,
        () => OperatingSystem.IsWindowsVersionAtLeast(10,0,17763) && !SensorMonitor.IsElevated);

    internal static Operations Protection(IJournal history) => new(history,
        action => action == Change.Point() ? Task.FromResult(RestorePoint.Create()) : throw new InvalidOperationException(),
        () => SensorMonitor.IsElevated && OperatingSystem.IsWindowsVersionAtLeast(10,0,17763));

    private static async Task<string> ApplyWindows(Change action)
    {
        if (action.Kind == OperationKind.CreatePoint) throw new InvalidOperationException();
        if (action.Kind is OperationKind.Preference or OperationKind.UndoPreference) return UserOption.Apply(action);
        if (action.Kind == OperationKind.Uninstall) return await Software.Remove(action.Target);
        if (action.Kind == OperationKind.RemoveApp)
        {
            await WindowsInventory.RemoveAsync(action.App!);
            return "Ausente para o usuário";
        }
        if (action.Kind is OperationKind.Install or OperationKind.Upgrade)
        {
            var app = AppInstaller.Catalog().Single(a => a.WingetId == action.Target);
            var result = await AppInstaller.InstallAsync(app, CancellationToken.None, action.Kind == OperationKind.Upgrade);
            if (!result.Ok) throw new IOException("O WinGet não confirmou a operação.");
            return result.Message;
        }
        return ExplorerSetting.Set(action);
    }

    internal Change Restore(Guid id)
    {
        var entries = journal.Read();
        var item = entries.SingleOrDefault(e => e.Id == id);
        if (item?.Action.Kind == OperationKind.Preference && item.Result is "Concluído" or "Pendente")
        {
            item.Action.Validate();
            if (entries.First(e => e.Target == item.Target).Id != id)
                throw new InvalidOperationException("Há uma operação posterior para esta preferência.");
            return UserOption.Find(item.Target).Plan(id);
        }
        var original = entries.FirstOrDefault(e => e.Action.Target == ExplorerSetting.Target);
        if (original?.Id != id || original.Action != Change.Extensions() || original.Result is not ("Concluído" or "Pendente"))
            throw new InvalidOperationException("Escolha o último backup válido do Explorador.");
        return new(OperationKind.RestoreExtensions, ExplorerSetting.Target, "0", "1", Backup: id);
    }

    internal static string Simulate(IEnumerable<Change> changes)
    {
        var list = changes.ToArray();
        if (list.Length == 0 || list.Length > 20 || list.Select(c => c.Target).Distinct().Count() != list.Length)
            throw new InvalidOperationException("Selecione de 1 a 20 itens distintos.");
        if (list.Length > 1 && list.Any(c => c.Kind == OperationKind.CreatePoint))
            throw new InvalidOperationException("Crie o ponto separadamente.");
        foreach (var change in list) change.Validate();
        return "Prévia · nenhuma alteração aplicada. O Nexus registra cada etapa. A remoção AppX normalmente dispensa reinício.\n\n" +
            string.Join("\n\n", list.Select(c => c.Preview));
    }

    internal async Task<List<Entry>> RunAsync(IEnumerable<Change> changes, Func<string,bool> confirm,
        IProgress<string>? progress, CancellationToken cancellation)
    {
        if (Interlocked.Exchange(ref _active, 1) == 1) throw new InvalidOperationException("Já existe uma operação.");
        try
        {
            var list = changes.ToArray();
            string preview = Simulate(list);
            if (!permits()) throw new UnauthorizedAccessException("Use o Nexus sem elevação em um Windows compatível.");
            if (cancellation.IsCancellationRequested || !confirm(preview)) return [];
            var results = new List<Entry>();
            foreach (var action in list)
            {
                if (cancellation.IsCancellationRequested) break;
                if (action.Backup is Guid id && Restore(id) != action) throw new InvalidOperationException("Backup inválido.");
                var entry = new Entry(Guid.NewGuid(), DateTimeOffset.Now, Environment.OSVersion.VersionString,
                    typeof(Operations).Assembly.GetName().Version!.ToString(3), action, "Pendente", "Desconhecido", "");
                progress?.Report($"{results.Count + 1}/{list.Length} · {action.Target}");
                // A durable before-image is required even for non-reversible operations.
                await Task.Run(() => journal.Save(entry));
                try
                {
                    if (cancellation.IsCancellationRequested) entry = entry with { Result = "Cancelado", After = action.Before };
                    else
                    {
                        string state = await Task.Run(() => apply(action));
                        entry = entry with { Result = action.Backup.HasValue ? "Revertido" : "Concluído", After = state };
                    }
                }
                catch (Exception ex)
                {
                    entry = entry with { Result = "Falhou", Error = $"Verifique o estado atual. {ex.GetType().Name} (0x{ex.HResult:X8})" };
                }
                await Task.Run(() => journal.Save(entry));
                results.Add(entry);
            }
            return results;
        }
        finally { Volatile.Write(ref _active, 0); }
    }
}
