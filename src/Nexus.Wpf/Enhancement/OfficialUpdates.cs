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
    internal DateTimeOffset? Published { get; init; }
    internal string FileName => $"Nexus-Setup-{Version}-x64.exe";
}

internal sealed class OfficialUpdates(HttpClient client, Func<string> credential)
{
    internal const string Browser = "https://github.com/Gustavoxzz/Nexus/releases/latest";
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
            HttpStatusCode.Unauthorized => "GitHub 401 · credencial inválida, revogada ou expirada. Configure outra.",
            HttpStatusCode.NotFound => "GitHub 404 · release inacessível. Confira a conta, o repositório e Contents: Read.",
            HttpStatusCode.Forbidden => "GitHub 403 · confira permissões, SSO e limite da API.",
            HttpStatusCode.TooManyRequests => "GitHub 429 · limite de consultas atingido. Tente mais tarde.",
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
        DateTimeOffset? published = release.TryGetProperty("published_at",out var date) &&
            date.ValueKind==JsonValueKind.String && date.TryGetDateTimeOffset(out var stamp) ? stamp : null;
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
        return new(releaseId, v, notes, id, size, hash[7..]) { Published=published };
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
        await TransferVerified(info,file,progress,ct);
    }

    internal async Task TransferVerified(ReleaseInfo info, Stream file, IProgress<int> progress, CancellationToken ct)
    {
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
        int count, last=-1;
        long size = 0;
        while ((count = await source.ReadAsync(buffer, ct)) > 0)
        {
            size += count;
            if (size > info.Size) throw new InvalidDataException("Tamanho divergente.");
            hash.AppendData(buffer, 0, count);
            await file.WriteAsync(buffer.AsMemory(0,count), ct);
            int percent=(int)(size*100/info.Size);
            if (percent!=last && percent<100) progress.Report(last=percent);
        }
        if (size != info.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(info.Digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Instalador incompleto ou SHA-256 divergente.");
        await file.FlushAsync(ct);
        progress.Report(100);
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
        public uint Persist, AttributeCount;
        public IntPtr Attributes, Alias, UserName;
    }

    [DllImport("advapi32.dll", EntryPoint="CredReadW", SetLastError=true, CharSet=CharSet.Unicode, ExactSpelling=true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr pointer);
    [DllImport("advapi32.dll")] private static extern void CredFree(IntPtr pointer);

    const string Target="Nexus/Gustavoxzz/Nexus";
    [DllImport("advapi32.dll",EntryPoint="CredWriteW",ExactSpelling=true,SetLastError=true)]
    static extern bool CredWrite(ref Credential c,uint flags);
    [DllImport("advapi32.dll",EntryPoint="CredDeleteW",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern bool CredDelete(string target,uint type,uint flags);

    internal static string Validate(string text)
    {
        var value=text.Trim().TrimEnd('\0');
        if (!value.StartsWith("github_pat_",StringComparison.Ordinal) || value.Length is < 24 or > 512 ||
            value.Any(c=>!char.IsAsciiLetterOrDigit(c) && c!='_'))
            throw new UnauthorizedAccessException("Use um token refinado do GitHub com leitura de conteúdo do Nexus.");
        return value;
    }

    internal static void Save(string text,string target=Target)
    {
        var value=Validate(text);
        var c=new Credential { Type=1, Persist=2, Length=(uint)value.Length*2 };
        try
        {
            c.Target=Marshal.StringToCoTaskMemUni(target);
            c.UserName=Marshal.StringToCoTaskMemUni("GitHub");
            c.Blob=Marshal.StringToCoTaskMemUni(value);
            if(!CredWrite(ref c,0)) throw new UnauthorizedAccessException("Windows não permitiu salvar a credencial.");
        }
        finally
        {
            Marshal.ZeroFreeCoTaskMemUnicode(c.Blob);
            Marshal.FreeCoTaskMem(c.Target);
            Marshal.FreeCoTaskMem(c.UserName);
        }
    }
    internal static void Forget(string target=Target)
    {
        if(!CredDelete(target,1,0) && Marshal.GetLastWin32Error()!=1168)
            throw new UnauthorizedAccessException("Windows não permitiu remover a credencial.");
    }

    internal static string Read()=>ReadFrom(Target);
    internal static string ReadFrom(string target)
    {
        if(!CredRead(target,1,0,out var pointer))
            throw new UnauthorizedAccessException(Marshal.GetLastWin32Error()==1168 ?
                "Credencial ausente. Selecione Configurar autenticação." : "Gerenciador de Credenciais indisponível neste perfil.");
        try
        {
            var c=Marshal.PtrToStructure<Credential>(pointer);
            if(c.Blob==IntPtr.Zero || c.Length is 0 or > 1100 || c.Length%2!=0)
                throw new UnauthorizedAccessException("Credencial incompatível. Configure novamente.");
            return Validate(Marshal.PtrToStringUni(c.Blob,(int)c.Length/2));
        }
        finally { CredFree(pointer); }
    }
}
