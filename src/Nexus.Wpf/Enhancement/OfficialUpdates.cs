using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace ResetExplode;

internal sealed record ReleaseInfo(long ReleaseId, Version Version, string Notes, long AssetId, long Size, string Digest)
{
    internal string FileName => $"Nexus-Setup-{Version}-x64.exe";
}

internal sealed class OfficialUpdates(HttpClient client, Func<string> credential)
{
    private const string Api = "https://api.github.com/repos/Gustavoxzz/Nexus/releases";
    internal static readonly Version Installed = new(typeof(App).Assembly.GetName().Version!.ToString(3));
    internal static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 2_000_000 };

    private HttpRequestMessage Request(string suffix, string format)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, Api + suffix);
        request.Headers.UserAgent.ParseAdd($"Nexus/{Installed}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential());
        request.Headers.Accept.ParseAdd(format);
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        return request;
    }

    private static void Check(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.OK) return;
        throw new IOException(response.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.NotFound => "Verifique a credencial e a permissão de leitura do repositório privado.",
            HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests => "Acesso negado ou limite da API. Tente mais tarde.",
            _ => "GitHub indisponível. Confira sua conexão."
        });
    }

    internal static ReleaseInfo Parse(JsonElement release)
    {
        long releaseId = release.GetProperty("id").GetInt64();
        string tag = release.GetProperty("tag_name").GetString() ?? "";
        if (releaseId <= 0 || release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean() ||
            !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var v) || v.Build < 0 || tag != $"v{v.ToString(3)}" ||
            release.GetProperty("url").GetString() != $"{Api}/{releaseId}")
            throw new InvalidDataException("Release estável não confirmada.");
        string notes = release.GetProperty("body").GetString() ?? "";
        if (v <= Installed) return new(releaseId, v, notes, 0, 0, "");
        var assets = release.GetProperty("assets").EnumerateArray().Where(a =>
            a.GetProperty("name").GetString() == $"Nexus-Setup-{v}-x64.exe").ToList();
        if (assets.Count != 1) throw new InvalidDataException("Instalador x64 ausente ou ambíguo.");
        var asset = assets[0];
        long id = asset.GetProperty("id").GetInt64(), size = asset.GetProperty("size").GetInt64();
        string hash = asset.GetProperty("digest").GetString() ?? "";
        if (id <= 0 || asset.GetProperty("url").GetString() != $"{Api}/assets/{id}" ||
            size is <= 0 or > 524288000 || !hash.StartsWith("sha256:", StringComparison.Ordinal) ||
            hash.Length != 71 || !hash[7..].All(Uri.IsHexDigit))
            throw new InvalidDataException("Origem, tamanho ou SHA-256 inválido.");
        return new(releaseId, v, notes, id, size, hash[7..]);
    }

    internal async Task<ReleaseInfo> Latest(CancellationToken ct)
    {
        using var request = Request("/latest", "application/vnd.github+json");
        using var response = await client.SendAsync(request, ct);
        Check(response);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct));
        return Parse(doc.RootElement);
    }

    internal static bool AllowedRedirect(Uri uri) => uri.IsAbsoluteUri && uri.Scheme == "https" && uri.IsDefaultPort &&
        uri.UserInfo.Length == 0 && uri.Host is "release-assets.githubusercontent.com" or "objects.githubusercontent.com";

    internal async Task Download(ReleaseInfo info, Stream file, IProgress<int> progress, CancellationToken ct)
    {
        if (info.Version <= Installed || info != await Latest(ct)) throw new InvalidDataException("Release alterada. Verifique novamente.");
        using var request = Request($"/assets/{info.AssetId}", "application/octet-stream");
        using var first = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        HttpResponseMessage? redirected = null;
        if (first.StatusCode == HttpStatusCode.Found)
        {
            var location = first.Headers.Location;
            if (location == null || !AllowedRedirect(location)) throw new InvalidDataException("Redirecionamento não autorizado.");
            // The signed storage URL never receives the GitHub credential.
            redirected = await client.GetAsync(location, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        using var redirect = redirected;
        var response = redirected ?? first;
        Check(response);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var source = await response.Content.ReadAsStreamAsync(ct);
        byte[] buffer = new byte[81920];
        int count;
        long size = 0;
        while ((count = await source.ReadAsync(buffer, ct)) > 0)
        {
            size += count;
            if (size > info.Size) throw new InvalidDataException("Tamanho divergente.");
            hash.AppendData(buffer, 0, count);
            await file.WriteAsync(buffer.AsMemory(0,count), ct);
            progress.Report((int)(size * 100 / info.Size));
        }
        if (size != info.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(info.Digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Instalador incompleto ou SHA-256 divergente.");
        await file.FlushAsync(ct);
    }
}

internal static class ReleaseCredential
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Credential
    {
        public uint Flags, Type;
        public IntPtr Target, Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint Length;
        public IntPtr Blob;
    }

    [DllImport("advapi32.dll", EntryPoint="CredReadW", CharSet=CharSet.Unicode, ExactSpelling=true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr pointer);
    [DllImport("advapi32.dll")] private static extern void CredFree(IntPtr pointer);

    internal static string Read()
    {
        if (!CredRead("Nexus/Gustavoxzz/Nexus", 1, 0, out var pointer))
            throw new UnauthorizedAccessException("Credencial ausente. Use Releases no GitHub ou configure o acesso privado.");
        try
        {
            var entry = Marshal.PtrToStructure<Credential>(pointer);
            string value = Marshal.PtrToStringUni(entry.Blob, checked((int)entry.Length / 2));
            if (!value.StartsWith("github_pat_", StringComparison.Ordinal) || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
                throw new UnauthorizedAccessException("Configure uma credencial de acesso refinado do GitHub.");
            return value;
        }
        finally { CredFree(pointer); }
    }
}
