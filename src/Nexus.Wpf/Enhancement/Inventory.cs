using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace ResetExplode;

internal enum Exposure { Low, Moderate, High, Protected }
internal sealed record Package(string Name, string Id, string Version, string Vendor, string Source,
    string Scope, string State, string Dependencies, bool Eligible = false, string Size = "—")
{
    public Exposure Risk => AppPolicy.Rate(this);
    public string RiskLabel => Risk switch { Exposure.Low => "Baixo", Exposure.Moderate => "Moderado", Exposure.High => "Alto", _ => "Protegido" };
    public string Title => AppPolicy.Title(Name) ?? Name;
    public string Detail => $"{Title} · {Id} · {Vendor} · {Scope} · {State} · {Size}\nDependências / uso · {Dependencies} · " +
        (Risk == Exposure.Protected ? "Somente consulta. Nenhuma remoção autorizada." : "Remoção local. Dados podem ser perdidos. Reinstalação pela Store se disponível.");
}

internal static class AppPolicy
{
    // Only independently distributed, non-framework Store apps. Unknown identities fail closed.
    private static readonly Dictionary<string, (string Label, Exposure Risk, string Store)> Catalog = new()
    {
        ["Microsoft.BingNews"] = ("Microsoft Notícias", Exposure.Low, "9WZDNCRFHVFW"),
        ["Microsoft.BingWeather"] = ("Clima", Exposure.Moderate, "9WZDNCRFJ3Q2"),
        ["Microsoft.MicrosoftSolitaireCollection"] = ("Microsoft Solitaire Collection", Exposure.High, "9WZDNCRFHWD2")
    };
    internal static string? Title(string name) => Catalog.TryGetValue(name, out var item) ? item.Label : null;
    internal static string? Store(string name) => Catalog.TryGetValue(name, out var item) ? item.Store : null;
    internal static Exposure Rate(Package p)
    {
        if (!p.Eligible || p.Source != "AppX/MSIX" || p.Scope != "Usuário" || p.State != "Ok" ||
            !Catalog.TryGetValue(p.Name, out var entry) || !System.Version.TryParse(p.Version, out var version) ||
            version.Revision < 0 || version.ToString(4) != p.Version) return Exposure.Protected;
        foreach (string arch in new[] { "x64", "x86", "neutral" })
            if (p.Id == $"{p.Name}_{p.Version}_{arch}__8wekyb3d8bbwe") return entry.Risk;
        return Exposure.Protected;
    }
}

internal sealed record InventoryResult(List<Package> Items, List<string> Warnings);

internal static class WindowsInventory
{
    // Executed from the system module directories only. Never interpolate inventory text into a command.
    private const string Header = """
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $env:PSModulePath = "$PSHOME\Modules"
        """;
    internal const string Appx = """
        $apps = @(Get-AppxPackage -ErrorAction Stop)
        $usage = @{}
        foreach ($app in $apps) {
            foreach ($dep in $app.Dependencies) {
                if ($dep.PackageFullName) { $usage[$dep.PackageFullName] = $true }
            }
        }
        function Eligible($p) {
            return ($p.Status -eq 'Ok' -and $p.SignatureKind -eq 'Store' -and $p.PublisherId -eq '8wekyb3d8bbwe' -and
                $p.IsFramework -eq $false -and $p.NonRemovable -eq $false -and $p.IsResourcePackage -eq $false -and
                $p.IsDevelopmentMode -eq $false -and !$usage.ContainsKey($p.PackageFullName))
        }
        """;
    internal const string ListApps = """
        $rows = @(foreach ($p in $apps) {
            $deps = @($p.Dependencies | ForEach-Object { $_.Name }) -join ', '
            if (!$deps) { $deps = 'Nenhuma declarada' }
            if ($usage.ContainsKey($p.PackageFullName)) { $deps += ' / em uso por outro pacote' }
            [pscustomobject]@{Name=$p.Name;Id=$p.PackageFullName;Version=[string]$p.Version;Vendor=$p.Publisher;
                Source='AppX/MSIX';Scope='Usuário';State=[string]$p.Status;Dependencies=$deps;Eligible=(Eligible $p)}
        })
        ConvertTo-Json -Compress -InputObject $rows
        """;
    internal const string Remove = """
        $match = @($apps | Where-Object { $_.PackageFullName -ceq $env:NEXUS_TARGET })
        if ($match.Count -ne 1 -or !(Eligible $match[0])) { throw 'inventory' }
        Remove-AppxPackage -Package $match[0].PackageFullName -ErrorAction Stop
        if (@(Get-AppxPackage -Name $match[0].Name).Count -ne 0) { throw 'verify' }
        """;

    private static async Task<string> Run(string script, CancellationToken ct, string? target = null)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
            RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8
        };
        foreach (var arg in new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-Command", Header + "\n" + script })
            start.ArgumentList.Add(arg);
        start.WorkingDirectory = Environment.SystemDirectory;
        if (target != null) start.Environment["NEXUS_TARGET"] = target;
        ct.ThrowIfCancellationRequested();
        using var process = Process.Start(start) ?? throw new IOException("Windows PowerShell indisponível.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            try { process.Kill(); } catch (InvalidOperationException) { }
            ct.ThrowIfCancellationRequested();
            throw new IOException("Tempo esgotado. Atualize o inventário antes de repetir.");
        }
        await Task.WhenAll(output, errors);
        if (process.ExitCode != 0 || errors.Result.Length > 0)
            throw new IOException("Windows recusou a operação ou o módulo está indisponível. Confira permissões, políticas e inventário.");
        return output.Result;
    }

    internal static async Task RemoveAsync(Package item)
    {
        if (item.Risk == Exposure.Protected || SensorMonitor.IsElevated || !OperatingSystem.IsWindowsVersionAtLeast(10,0,17763))
            throw new InvalidOperationException("Operação bloqueada por identidade, versão ou elevação.");
        await Run(Appx + "\n" + Remove, CancellationToken.None, item.Id);
    }

    private static readonly (string Source, string Query)[] Sources =
    {
        ("AppX/MSIX", Appx + "\n" + ListApps),
        ("Provisionado", "$rows = @(Get-AppxProvisionedPackage -Online | ForEach-Object { [pscustomobject]@{Name=$_.DisplayName;Id=$_.PackageName;Version=[string]$_.Version;State='Provisionado'} })"),
        ("Opcional", "$rows = @(Get-WindowsOptionalFeature -Online | ForEach-Object { [pscustomobject]@{Name=$_.FeatureName;Id=$_.FeatureName;State=[string]$_.State} })"),
        ("Capability", "$rows = @(Get-WindowsCapability -Online | ForEach-Object { [pscustomobject]@{Name=$_.Name;Id=$_.Name;State=[string]$_.State} })")
    };

    internal static async Task<InventoryResult> ReadAsync(CancellationToken ct)
    {
        var result = new InventoryResult(new(), new());
        foreach (var (source, query) in Sources)
        {
            ct.ThrowIfCancellationRequested();
            if (source != "AppX/MSIX" && !SensorMonitor.IsElevated)
            {
                result.Warnings.Add("Provisionados, recursos opcionais e capabilities exigem permissão administrativa.");
                break;
            }
            try
            {
                bool local = source == "AppX/MSIX";
                var json = await Run(query + (local ? "" : "\nConvertTo-Json -Compress -InputObject $rows"), ct);
                foreach (var row in JsonSerializer.Deserialize<Package[]>(json) ?? [])
                {
                    if (string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.Name)) continue;
                    result.Items.Add(row with { Source = source, Scope = local ? "Usuário" : "Sistema",
                        Version = row.Version ?? "—", Vendor = row.Vendor ?? "Microsoft", Dependencies = row.Dependencies ?? "Indisponíveis" });
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { result.Warnings.Add($"{source} indisponível."); }
        }
        foreach (var (hive, view) in new[] { (RegistryHive.CurrentUser, RegistryView.Default),
            (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32) })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var apps = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
                if (apps == null) continue;
                foreach (string id in apps.GetSubKeyNames())
                {
                    ct.ThrowIfCancellationRequested();
                    using var key = apps.OpenSubKey(id);
                    if (key?.GetValue("DisplayName") is not string name) continue;
                    result.Items.Add(new(name, id, key.GetValue("DisplayVersion") as string ?? "—",
                        key.GetValue("Publisher") as string ?? "—", "Win32", hive == RegistryHive.CurrentUser ? "Usuário" : "Sistema",
                        "Registrado", "Indisponíveis", false, key.GetValue("EstimatedSize") is int kb && kb > 0 ? $"{kb/1024d:N1} MB (estimativa)" : "—"));
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { result.Warnings.Add($"Inventário Win32 parcial ({view})."); }
        }
        return result;
    }
}
