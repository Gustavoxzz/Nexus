using System.IO;
using System.Net.Http;
using ResetExplode;
using Xunit;

public sealed class UpdaterHotfixTests
{
    [Fact]
    public void PrivateReleaseUsesShellAndHttps()
    {
        var link=MainWindow.ExternalUrl(OfficialUpdates.Browser);
        Assert.Equal("https://github.com/Gustavoxzz/Nexus/releases/latest",link.FileName);
        Assert.Equal(MainWindow.Destination("Releases"),link.FileName);
        Assert.True(link.UseShellExecute);
        Assert.Equal("open",link.Verb);
        Assert.Equal("ms-settings:gaming-gamemode",MainWindow.Destination("GameMode"));
        Assert.Equal("ms-settings:display-advancedgraphics",MainWindow.Destination("Graphics"));
        Assert.True(MainWindow.ExternalUrl("https://openrgb.org/").UseShellExecute);
    }

    [Theory]
    [InlineData("file:///c:/temp/other")]
    [InlineData("https://user@example.org")]
    [InlineData("http://example.org")]
    public void UnsafeLink(string url)=>Assert.Throws<InvalidOperationException>(()=>MainWindow.ExternalUrl(url));

    [Fact]
    public void UserVaultRoundTrip()
    {
        string target="Nexus/test/"+Guid.NewGuid().ToString("N");
        var value="github_pat_"+Guid.NewGuid().ToString("N");
        Assert.Throws<UnauthorizedAccessException>(()=>ReleaseCredential.ReadFrom(target));
        Assert.Throws<UnauthorizedAccessException>(()=>ReleaseCredential.Validate("invalid"));
        try
        {
            ReleaseCredential.Save(value,target);
            Assert.True(ReleaseCredential.ReadFrom(target)==value);
        }
        finally { ReleaseCredential.Forget(target); }
        Assert.Throws<UnauthorizedAccessException>(()=>ReleaseCredential.ReadFrom(target));
    }

    sealed class Offline : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
            =>throw new HttpRequestException("offline");
    }
    [Fact]
    public async Task NoSuccessWhenOffline()
    {
        using var client=new HttpClient(new Offline());
        var updater=new OfficialUpdates(client,()=>"test");
        await Assert.ThrowsAsync<HttpRequestException>(()=>updater.Latest(default));
    }

    [Fact]
    public void InstalledVersionIsNumeric()
    {
        var v=OfficialUpdates.Installed;
        Assert.Equal(-1,v.Revision);
        Assert.True(new Version(v.Major,v.Minor,v.Build+1)>v);
        Assert.True(new Version(1,2,3)<v);
    }

    sealed class Capture : IProgress<int>
    {
        public List<int> Steps {get;}=[];
        public void Report(int value)=>Steps.Add(value);
    }

    [Fact]
    public async Task PrivateReleaseOnline()
    {
        var token=Environment.GetEnvironmentVariable("NEXUS_CI_READ");
        Assert.False(string.IsNullOrEmpty(token));
        var updater=new OfficialUpdates(OfficialUpdates.Http,()=>token!);
        using var ct=new CancellationTokenSource(TimeSpan.FromMinutes(4));
        var info=await updater.Latest(ct.Token);
        Assert.NotNull(info.Published);
        Assert.True(info.Size>0);
        Assert.Equal(64,info.Digest.Length);
        string dir=Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP")!,"verified-update");
        Directory.CreateDirectory(dir);
        var progress=new Capture();
        await using var file=new FileStream(Path.Combine(dir,info.FileName),FileMode.CreateNew,FileAccess.Write,FileShare.None);
        await updater.TransferVerified(info,file,progress,ct.Token);
        Assert.Equal(info.Size,file.Length);
        Assert.Equal(100,progress.Steps.Last());
        Assert.True(progress.Steps.Count>2);
        Assert.True(progress.Steps.SequenceEqual(progress.Steps.Order()));
    }
}
