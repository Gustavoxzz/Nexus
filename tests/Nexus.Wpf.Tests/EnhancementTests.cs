using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using ResetExplode;
using Xunit;

public class EnhancementTests
{
    private static Package News(string name = "Microsoft.BingNews") =>
        new(name, name + "_1.2.3.4_x64__8wekyb3d8bbwe", "1.2.3.4", "Microsoft", "AppX/MSIX", "Usuário", "Ok", "", true);

    [Theory]
    [InlineData("Microsoft.WindowsStore")]
    [InlineData("Microsoft.SecHealthUI")]
    [InlineData("Microsoft.GamingServices")]
    [InlineData("Microsoft.XboxApp")]
    [InlineData("Microsoft.EdgeWebView2")]
    [InlineData("Microsoft.VCLibs.140.00")]
    [InlineData("Microsoft.NET.Native.Runtime")]
    [InlineData("Unknown.App")]
    [InlineData("Microsoft.BingNewsPlus")]
    public void NoRemovalOutsideCatalog(string name)
    {
        Assert.Equal(Exposure.Protected, News(name).Risk);
        Assert.Throws<InvalidOperationException>(() => Operations.Simulate([Change.Remove(News(name))]));
    }

    [Fact]
    public void DifferentScopesDependenciesAndMalformedIdsFailClosed()
    {
        var item = News();
        Assert.Equal(Exposure.Low, item.Risk);
        Assert.Equal(Exposure.Moderate, News("Microsoft.BingWeather").Risk);
        Assert.Equal(Exposure.High, News("Microsoft.MicrosoftSolitaireCollection").Risk);
        foreach (var row in new[] { item with { Id = item.Id + "; command" }, item with { Source = "Win32" },
            item with { Eligible = false }, item with { Version = "1.2" }, item with { Scope = "Sistema" },
            item with { State = "Error" }, item with { Id = item.Id.Replace("8wekyb3d8bbwe","other") } })
            Assert.Equal(Exposure.Protected, row.Risk);
        Assert.Throws<InvalidOperationException>(() => (Change.Remove(item) with { Target = "another" }).Validate());
        Assert.Throws<InvalidOperationException>(() => Operations.Simulate([Change.Remove(item), Change.Remove(item)]));
    }

    [Theory]
    [InlineData("Valve.Steam --force")]
    [InlineData("7zip.7zip;cmd")]
    [InlineData("Unknown.Package")]
    public void NoArbitraryCommand(string id) =>
        Assert.Throws<InvalidOperationException>(() => Change.Software(id, false).Validate());

    private sealed class History : IJournal
    {
        public readonly List<Entry> Entries = [];
        public bool Denied;
        public void Save(Entry e)
        {
            if (Denied) throw new IOException();
            Entries.Insert(0,e);
        }
        public List<Entry> Read() => Entries;
    }

    [Fact]
    public async Task NoWriteOnSimulationDenialMissingPermissionOrBackupFailure()
    {
        var journal = new History();
        int calls = 0;
        bool allowed = true;
        var ops = new Operations(journal, _ => { calls++; return Task.FromResult("ok"); }, () => allowed);
        Change[] plan = [Change.Remove(News())];
        Assert.Contains("dados", Operations.Simulate(plan));
        await ops.RunAsync(plan, _ => false, null, default);
        Assert.Empty(journal.Entries);
        allowed = false;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ops.RunAsync(plan, _ => true, null, default));
        allowed = true;
        journal.Denied = true;
        await Assert.ThrowsAsync<IOException>(() => ops.RunAsync(plan, _ => true, null, default));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task PartialFailureIsRecordedWithoutRawErrorAndCancellationStopsNextItem()
    {
        using var cancel = new CancellationTokenSource();
        var journal = new History();
        var ops = new Operations(journal, c =>
        {
            if (c.App!.Risk == Exposure.Low) throw new IOException("private text");
            cancel.Cancel();
            return Task.FromResult("ok");
        }, () => true);
        var results = await ops.RunAsync([Change.Remove(News()), Change.Remove(News("Microsoft.BingWeather")),
            Change.Extensions()], _ => true, null, cancel.Token);
        Assert.Equal(new[] { "Falhou", "Concluído" }, results.Select(r => r.Result));
        Assert.DoesNotContain("private text", results[0].Error);
        Assert.Equal(4, journal.Entries.Count);
    }

    [Fact]
    public async Task EncryptedBackupRoundTripsAndCannotBeReplayed()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var journal = new OperationJournal(directory.FullName);
            var ops = new Operations(journal, c => Task.FromResult(c.Desired), () => true);
            var entry = Assert.Single(await ops.RunAsync([Change.Extensions()], _ => true, null, default));
            Assert.Equal(entry, Assert.Single(journal.Read()));
            Assert.All(directory.GetFiles(), file => Assert.DoesNotContain("HideFileExt", File.ReadAllText(file.FullName)));
            var undo = ops.Restore(entry.Id);
            Assert.Equal("1", undo.Desired);
            Assert.Equal("Revertido", Assert.Single(await ops.RunAsync([undo], _ => true, null, default)).Result);
            Assert.Throws<InvalidOperationException>(() => ops.Restore(entry.Id));
        }
        finally { directory.Delete(true); }
    }

    private const string Root = "https://api.github.com/repos/Gustavoxzz/Nexus/releases";
    private static readonly byte[] Bytes = [1,2,3];
    private static JsonElement Response(string tag = "v1.10.0", bool draft = false, bool pre = false, string arch = "x64", string api = Root) =>
        JsonSerializer.SerializeToElement(new
        {
            id = 123, draft, prerelease = pre, tag_name = tag, url = api + "/123", body = "Notes",
            assets = new[] { new { id = 45, url = api + "/assets/45", size = 3, name = $"Nexus-Setup-{tag[1..]}-{arch}.exe",
                digest = "sha256:" + Convert.ToHexString(SHA256.HashData(Bytes)) } }
        });

    [Fact]
    public void OnlyStableOfficialX64()
    {
        Assert.True(OfficialUpdates.Parse(Response()).Version > new Version(1,9,9));
        foreach (var release in new[] { Response("v1.2.0-beta"), Response(draft:true), Response(pre:true),
            Response("v1.2.0-rc"), Response(arch:"arm64"), Response(api:"https://example.com") })
            Assert.Throws<InvalidDataException>(() => OfficialUpdates.Parse(release));
        Assert.False(OfficialUpdates.AllowedRedirect(new Uri("https://objects.githubusercontent.com.example.com")));
        Assert.False(OfficialUpdates.AllowedRedirect(new Uri("http://release-assets.githubusercontent.com")));
    }

    private sealed class FakeApi(Func<HttpRequestMessage,HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(handler(request));
        }
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(429)]
    [InlineData(500)]
    public async Task HttpErrorsDoNotExposeCredentials(int status)
    {
        using var client = new HttpClient(new FakeApi(_ => new((HttpStatusCode)status)));
        var service = new OfficialUpdates(client, () => "private-text");
        var error = await Assert.ThrowsAsync<IOException>(() => service.Latest(default));
        Assert.DoesNotContain("private-text", error.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DigestCheckedAndStorageNeverReceivesCredential(bool corrupt)
    {
        using var client = new HttpClient(new FakeApi(r =>
        {
            if (r.RequestUri!.Host != "api.github.com")
            {
                Assert.Null(r.Headers.Authorization);
                return new(HttpStatusCode.OK) { Content = new ByteArrayContent(corrupt ? [1,3,2] : Bytes) };
            }
            Assert.NotNull(r.Headers.Authorization);
            if (r.RequestUri.AbsoluteUri == Root + "/latest") return new(HttpStatusCode.OK) { Content = new StringContent(Response().GetRawText()) };
            Assert.Equal(Root + "/assets/45", r.RequestUri.AbsoluteUri);
            return new(HttpStatusCode.Found) { Headers = { Location = new Uri("https://release-assets.githubusercontent.com/artifact") } };
        }));
        var service = new OfficialUpdates(client, () => "example");
        var release = await service.Latest(default);
        using var stream = new MemoryStream();
        Task Download() => service.Download(release, stream, new Progress<int>(), default);
        if (corrupt) await Assert.ThrowsAsync<InvalidDataException>(Download);
        else { await Download(); Assert.Equal(Bytes, stream.ToArray()); }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.Latest(new CancellationToken(true)));
    }
}
