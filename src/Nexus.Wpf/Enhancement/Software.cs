using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal static class Software
{
    private static readonly Dictionary<string, InstallableApp> Catalog = AppInstaller.Catalog().ToDictionary(a => a.WingetId);

    internal static bool Known(string id) => Catalog.ContainsKey(id);

    // Never submit an arbitrary imported or online identifier for removal.
    internal static bool CanRemove(string id) => Catalog.TryGetValue(id, out var app) &&
        app.Category is "Criação" or "Multimídia" or "Comunicação" or "Produtividade" or "Jogos" or "Utilitários"
        && id is not ("Microsoft.Office" or "Microsoft.PowerToys" or "Microsoft.Teams");

    internal static string Query(string text)
    {
        string query = text.Trim();
        if (!Regex.IsMatch(query, @"\A[\p{L}\p{N}][\p{L}\p{N}. +_#-]{1,63}\z"))
            throw new InvalidOperationException("Informe de 2 a 64 caracteres de um nome, editor ou ID.");
        return query;
    }

    internal static IEnumerable<(string Name, string Id, string Version)> Parse(string output)
    {
        // Only consume unambiguous rows. Do not execute any part of returned text.
        foreach (string line in WingetHealth.Clean(output).Split('\n'))
        {
            if (line.Length > 512 || line.Contains('…')) continue;
            var match = Regex.Match(line.Trim(), @"\A(.+?)\s+([A-Za-z0-9][A-Za-z0-9_+-]*(?:\.[A-Za-z0-9_+-]+)+)\s+([0-9a-zA-Z][\w.+-]*)(?:\s+(?:Tag|Moniker|Command|Publisher): .*)?\z",
                RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
            if (match.Success) yield return (match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value);
        }
    }

    internal static async Task<(int Code, string Output)> Run(string[] args, CancellationToken ct, bool mutation = false,bool raw=false)
    {
        ct.ThrowIfCancellationRequested();
        if (WingetHealth.RestrictionNow is string reason)
        {
            JournalLog.Write("winget",reason,true);
            throw new InvalidOperationException(reason);
        }
        var info = new ProcessStartInfo(AppInstaller.WingetPath) { CreateNoWindow = true, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory=Environment.SystemDirectory, StandardErrorEncoding=Encoding.UTF8, StandardOutputEncoding = Encoding.UTF8 };
        foreach (var arg in raw ? args : args.Concat(new[] { "--source", "winget", "--disable-interactivity" })) info.ArgumentList.Add(arg);
        ct.ThrowIfCancellationRequested();
        using var process = Process.Start(info) ?? throw new IOException("WinGet indisponível.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (!mutation) deadline.CancelAfter(TimeSpan.FromSeconds(50));
        try { await Task.WhenAll(process.WaitForExitAsync(deadline.Token),output,errors).WaitAsync(deadline.Token); }
        catch (OperationCanceledException)
        {
            if (!mutation && !process.HasExited) process.Kill(true);
            ct.ThrowIfCancellationRequested();
            JournalLog.Write("winget","timeout",true); throw new TimeoutException("O WinGet não respondeu no prazo.");
        }
        await Task.WhenAll(output, errors);
        JournalLog.Write("winget",$"código=0x{process.ExitCode:X8} stderr={errors.Result.Length>0}",process.ExitCode!=0);
        return (process.ExitCode, WingetHealth.Clean(output.Result));
    }

    internal static async Task<List<Package>> Search(string text, IReadOnlyList<Package> local, CancellationToken ct)
    {
        var result = await Run(["search", "--query", Query(text), "--count", "50"], ct);
        if (result.Code != 0) throw new IOException($"Consulta WinGet inconclusiva (0x{result.Code:X8}). Confira a fonte e seus termos.");
        return Parse(result.Output).DistinctBy(r => r.Id).Take(50).Select(r =>
            local.FirstOrDefault(a => a.Id == r.Id) is Package app ? app with { Available = r.Version } :
            new Package(r.Name, r.Id, "—", "—", "WinGet", "Online", "Só consulta",
                "Fora do catálogo verificado. Instalação indisponível.") { Available = r.Version }).ToList();
    }

    internal static async Task<string> Remove(string id)
    {
        if (!CanRemove(id)) throw new InvalidOperationException("Remoção não autorizada.");
        string[] list = ["list", "--id", id, "--exact"];
        var before = await Run(list, default);
        if (before.Code != 0 || !before.Output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Contains(id))
            throw new InvalidOperationException("O WinGet não confirmou a identidade instalada.");
        var result = await Run(["uninstall", "--id", id, "--exact"], default, true);
        if (result.Code != 0 || (await Run(list, default)).Code != unchecked((int)0x8A150014))
            throw new IOException("Remoção não confirmada pelo WinGet.");
        return "WinGet não encontra mais o ID instalado";
    }
}
