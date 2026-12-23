using System.IO;
using System.Management;
using System.Text.Json;
using Microsoft.Win32;

namespace ResetExplode;

internal sealed record SelectionFile(string Module, string[] Items)
{
    internal static string Key(string module, Package p) => module == "Software" ? p.Id : p.Name;
    internal static bool Eligible(string module, Package p) => module switch
    {
        "Software" => p.Source == "WinGet" && Software.Known(p.Id),
        "Debloat" => p.Risk != Exposure.Protected,
        _ => false
    };

    internal Package[] Resolve(string module, IEnumerable<Package> visible)
    {
        if (module != Module || Items is not { Length: > 0 and <= 200 } ||
            Items.Any(i => string.IsNullOrWhiteSpace(i) || i.Length > 160) || Items.Distinct().Count() != Items.Length)
            throw new InvalidDataException("Lista incompatível, vazia ou duplicada.");
        var matches = visible.Where(p => Eligible(module, p) && Items.Contains(Key(module, p))).ToArray();
        if (matches.Length != Items.Length || matches.Select(p => Key(module,p)).Distinct().Count() != Items.Length)
            throw new InvalidDataException("Há itens protegidos, ausentes, filtrados ou ambíguos. Atualize o inventário.");
        return matches;
    }

    internal static bool Suggest(Package p, string profile) => p.Risk != Exposure.Protected && profile switch
    {
        "Low" => p.Risk == Exposure.Low,
        "Moderate" => p.Risk <= Exposure.Moderate,
        "Gamer" => p.Name is "Microsoft.BingNews" or "Microsoft.BingWeather" or "Microsoft.WindowsFeedbackHub" or "Microsoft.MicrosoftOfficeHub",
        "Minimal" => p.Risk <= Exposure.Moderate || p.Name is "Microsoft.MicrosoftSolitaireCollection" or "Microsoft.ZuneVideo",
        "High" => p.Risk <= Exposure.High,
        _ => false
    };
}

internal sealed record UserOption(string Name, string Key, string Property, int Before, int Desired, string Policy)
{
    private const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    internal static readonly UserOption[] All =
    [
        new("Exibir arquivos ocultos", Explorer,"Hidden",2,1,@"Software\Policies\Microsoft\Windows\Explorer"),
        new("Alinhar barra à esquerda", Explorer,"TaskbarAl",1,0,@"Software\Policies\Microsoft\Windows\Explorer"),
        new("Desativar ID de publicidade", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo","Enabled",1,0,@"Software\Policies\Microsoft\Windows\AdvertisingInfo"),
        new("Desativar experiências personalizadas", @"Software\Microsoft\Windows\CurrentVersion\Privacy","TailoredExperiencesWithDiagnosticDataEnabled",1,0,@"Software\Policies\Microsoft\Windows\CloudContent")
    ];

    internal static UserOption Find(string target) => All.Single(s => s.Name == target);
    internal Change Plan(Guid? restore = null) => new(restore == null ? OperationKind.Preference : OperationKind.UndoPreference,
        Name, (restore == null ? Before : Desired).ToString(), (restore == null ? Desired : Before).ToString(), Backup: restore);

    internal int Read()
    {
        if (Property == "TaskbarAl" && !OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))
            throw new InvalidOperationException("Exige Windows 11.");
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        foreach (var policy in new[] { Policy, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer",
            @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"Software\Policies\Microsoft\Windows\CloudContent" })
        {
            using var check = hive.OpenSubKey(policy);
            if (check is { ValueCount: > 0 }) throw new InvalidOperationException("Política detectada.");
        }
        using var key = Registry.CurrentUser.OpenSubKey(Key);
        if (key?.GetValue(Property) is int n && key.GetValueKind(Property) == RegistryValueKind.DWord &&
            (n == Before || n == Desired)) return n;
        throw new InvalidOperationException("Preferência indisponível.");
    }

    internal static string Apply(Change action)
    {
        action.Validate();
        var option = Find(action.Target);
        if (option.Read().ToString() != action.Before) throw new InvalidOperationException("Preferência alterada.");
        using var key = Registry.CurrentUser.OpenSubKey(option.Key, true) ?? throw new UnauthorizedAccessException();
        key.SetValue(option.Property, int.Parse(action.Desired), RegistryValueKind.DWord);
        if (option.Read().ToString() != action.Desired) throw new IOException("Estado não confirmado.");
        return action.Desired;
    }
}

internal static class Recovery
{
    internal static string Points()
    {
        using var policy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore");
        if (policy?.GetValue("DisableSR") is 1) return "Proteção desabilitada por política.";
        using var query = new ManagementObjectSearcher(@"root\default","SELECT SequenceNumber,CreationTime FROM SystemRestore");
        using var rows = query.Get();
        List<string> points = [];
        foreach (ManagementObject row in rows)
            using (row) points.Add($"#{row["SequenceNumber"]} · {ManagementDateTimeConverter.ToDateTime((string)row["CreationTime"]):g}");
        return $"Pontos encontrados: {points.Count}. Confirme a proteção por volume no painel do Windows.\n" + string.Join("\n",points);
    }

    internal static string Storage(CancellationToken ct)
    {
        var result = new List<string>();
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            result.Add($"{drive.Name} · {drive.AvailableFreeSpace / 1073741824d:N1} GB livres de {drive.TotalSize / 1073741824d:N1} GB");
        var temp = new DirectoryInfo(Path.GetTempPath());
        if (temp.FullName.StartsWith(@"\\") || temp.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Diretório temporário redirecionado.");
        var files = new List<(string Name,long Size)>();
        foreach (var file in temp.EnumerateFiles("*.tmp", SearchOption.TopDirectoryOnly).Take(2000))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if ((file.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System | FileAttributes.Directory)) == 0 &&
                    file.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-7)) files.Add((file.Name,file.Length));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        result.Add($"Temporários .tmp com mais de 7 dias · {files.Count} arquivos, {files.Sum(f => f.Size)/1048576d:N1} MB ocupados. Até 2.000 entradas da pasta temporária, sem subpastas. Espaço recuperável não confirmado.");
        result.AddRange(files.OrderByDescending(f => f.Size).Take(20).Select(f => $"{f.Size / 1048576d:N1} MB · {f.Name}"));
        result.Add("Consulta sem exclusão. Use Armazenamento do Windows para escolher arquivos e revisar a limpeza.");
        return string.Join("\n",result);
    }
}

internal static class RestorePoint
{
    internal static bool Confirmed(uint status, string expected, IEnumerable<string> actual) =>
        status == 0 && expected.StartsWith("Nexus ", StringComparison.Ordinal) && actual.Contains(expected, StringComparer.Ordinal);

    internal static string Create()
    {
        if (!SensorMonitor.IsElevated || !OperatingSystem.IsWindowsVersionAtLeast(10,0,17763))
            throw new UnauthorizedAccessException("Use ADMIN somente se autorizado.");
        using var policy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore");
        if (policy?.GetValue("DisableSR") is 1 || policy?.GetValue("DisableConfig") is 1)
            throw new InvalidOperationException("A Proteção do Sistema está sob política.");
        string name = $"Nexus {DateTime.Now:yyyy-MM-dd HH:mm:ss} {Guid.NewGuid():N}";
        using var provider = new ManagementClass(@"root\default:SystemRestore");
        using var input = provider.GetMethodParameters("CreateRestorePoint");
        input["Description"] = name;
        input["RestorePointType"] = 12u; // MODIFY_SETTINGS
        input["EventType"] = 100u; // BEGIN_SYSTEM_CHANGE
        using var result = provider.InvokeMethod("CreateRestorePoint",input,null);
        if (result?["ReturnValue"] is not uint code) throw new IOException("Resultado indisponível.");
        // A zero return can also mean that the daily limit suppressed creation.
        using var search = new ManagementObjectSearcher(@"root\default","SELECT Description FROM SystemRestore");
        using var rows = search.Get();
        var names = new List<string>();
        foreach (ManagementObject row in rows)
            using (row) if (row["Description"] is string title) names.Add(title);
        if (!Confirmed(code,name,names)) throw new IOException("Novo ponto não confirmado.");
        return name;
    }
}
