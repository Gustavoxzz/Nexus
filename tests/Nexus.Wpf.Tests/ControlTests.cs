using System.IO;
using System.Text.Json;
using ResetExplode;
using Xunit;

public class ControlTests
{
    private static Package App(string name) => new(name, name + "_1.2.3.4_x64__8wekyb3d8bbwe",
        "1.2.3.4","Microsoft","AppX/MSIX","Usuário","Ok","—",true);

    [Fact]
    public void CatalogHasNoAutomaticSelections()
    {
        var catalog = AppInstaller.Catalog();
        Assert.Equal(96, catalog.Count);
        Assert.Equal(12, catalog.Select(a => a.Category).Distinct().Count());
        Assert.Equal(catalog.Count,catalog.Select(a => a.WingetId.ToLowerInvariant()).Distinct().Count());
        foreach (var app in catalog)
        {
            Assert.False(app.PreSelect || app.Selected);
            Assert.Matches(@"^[a-zA-Z0-9][a-zA-Z0-9._+-]+$",app.WingetId);
            Change.Software(app.WingetId,false).Validate();
            Change.Software(app.WingetId,true).Validate();
        }
    }

    [Theory]
    [InlineData("--all")]
    [InlineData("foo;exit")]
    [InlineData("abc\nfoo")]
    [InlineData("x|more")]
    [InlineData("$(cmd)")]
    public void RejectUnsafeInput(string text) =>
        Assert.Throws<InvalidOperationException>(() => Software.Query(text));

    [Fact]
    public void SearchIsNotPermission()
    {
        var items = Software.Parse("Nome    Id   Versão\n-----\nMeu App    Vendor.Tool   4.1\nOutro…  x.y  1\n").ToList();
        var found = Assert.Single(items);
        Assert.Equal("Vendor.Tool",found.Id);
        Assert.Equal("4.1",found.Version);
        Assert.Throws<InvalidOperationException>(() => Change.Software(found.Id,false).Validate());
        Assert.Equal("Notepad++",Software.Query("Notepad++"));
    }

    [Theory]
    [InlineData("Microsoft.Edge")]
    [InlineData("Microsoft.EdgeWebView2Runtime")]
    [InlineData("Microsoft.VCRedist.2015+.x64")]
    [InlineData("Valve.Steam --all")]
    [InlineData("Microsoft.WindowsStore")]
    public void RestrictedUninstall(string id) =>
        Assert.Throws<InvalidOperationException>(() => Change.Uninstall(id).Validate());

    [Fact]
    public void SelectionRoundTripMustMatchCurrentInventory()
    {
        Package[] rows = [App("Microsoft.WindowsCalculator"), App("Microsoft.Paint")];
        var data = new SelectionFile("Debloat", rows.Select(p => p.Name).ToArray());
        var copy = JsonSerializer.Deserialize<SelectionFile>(JsonSerializer.Serialize(data))!;
        Assert.Equal(rows,copy.Resolve("Debloat",rows));
        Assert.Throws<InvalidDataException>(() => copy.Resolve("Software",rows));
        Assert.Throws<InvalidDataException>(() => copy.Resolve("Debloat",[rows[0],rows[1] with { Eligible = false }]));
        Assert.Throws<InvalidDataException>(() => copy.Resolve("Debloat",[rows[0],rows[0]]));
        Assert.Contains("dados",Operations.Simulate(rows.Select(Change.Remove)));
    }

    [Theory]
    [InlineData("Microsoft.WindowsStore")]
    [InlineData("Microsoft.MicrosoftEdge.Stable")]
    [InlineData("Microsoft.EdgeWebView2")]
    [InlineData("Microsoft.GamingServices")]
    [InlineData("Microsoft.SecHealthUI")]
    public void NoProfileCanOverrideProtection(string name)
    {
        var p=App(name);
        foreach (var profile in new[]{"Low","Moderate","Gamer","Minimal","High"})
            Assert.False(SelectionFile.Suggest(p,profile));
        Assert.Throws<InvalidOperationException>(() => Change.Remove(p).Validate());
    }

    private sealed class Journal : IJournal
    {
        public List<Entry> Entries = [];
        public void Save(Entry entry) => Entries.Insert(0,entry);
        public List<Entry> Read() => Entries.DistinctBy(e => e.Id).ToList();
    }

    [Fact]
    public async Task BatchRecoveryRequiresLatestRecords()
    {
        var journal = new Journal();
        var ops = new Operations(journal, a => Task.FromResult(a.Desired), () => true);
        var changes = UserOption.All.Select(o => o.Plan()).ToArray();
        var original = await ops.RunAsync(changes, _ => true,null,default);
        Assert.Equal(4,original.Count);
        var undo = original.Select(e => ops.Restore(e.Id)).ToArray();
        Assert.Throws<InvalidOperationException>(() => (undo[0] with { Desired = "77" }).Validate());
        var reverted = await ops.RunAsync(undo, _ => true,null,default);
        Assert.All(reverted,e => Assert.Equal("Revertido",e.Result));
        Assert.Throws<InvalidOperationException>(() => ops.Restore(original[0].Id));
    }

    [Fact]
    public async Task SoftwareQueueBacksUpBeforeEachOperation()
    {
        var journal = new Journal();
        var ops = new Operations(journal, a =>
        {
            Assert.Equal("Pendente",journal.Entries[0].Result);
            Assert.Equal(a.Target,journal.Entries[0].Target);
            return Task.FromResult("ok");
        }, () => true);
        var rows = await ops.RunAsync([Change.Software("Valve.Steam",false),Change.Software("Git.Git",true),
            Change.Uninstall("7zip.7zip")], _ => true,null,default);
        Assert.Equal(3,rows.Count);
        Assert.All(rows,e => Assert.Equal("Concluído",e.Result));
    }
}

public class RecoveryControlTests
{
    [Fact]
    public void CreationRequiresDedicatedPlanAndPostVerification()
    {
        Change.Point().Validate();
        Assert.Throws<InvalidOperationException>(() => Operations.Simulate([Change.Point(),Change.Extensions()]));
        Assert.Throws<InvalidOperationException>(() => (Change.Point() with { Target = "other" }).Validate());
        Assert.False(RestorePoint.Confirmed(0,"Nexus 2",["Nexus 1"]));
        Assert.False(RestorePoint.Confirmed(5,"Nexus 2",["Nexus 2"]));
        Assert.True(RestorePoint.Confirmed(0,"Nexus 2",["Nexus 1","Nexus 2"]));
    }

    [Fact]
    public void SelectAllRemainsLimited()
    {
        var essentials = AppInstaller.Essentials();
        Assert.Equal(7,essentials.Count);
        Assert.DoesNotContain(essentials, a => a.Category is "Acesso remoto" or "Runtimes");
    }

    [Fact]
    public void SoftwareListOnlyAcceptsKnownIds()
    {
        var app = new Package("Steam","Valve.Steam","—","—","WinGet","Jogos","Não detectado","—");
        Assert.Single(new SelectionFile("Software",[app.Id]).Resolve("Software",[app]));
        Assert.Throws<InvalidDataException>(() => new SelectionFile("Software",["Unknown.App"])
            .Resolve("Software",[app with { Id = "Unknown.App" }]));
    }

    [Fact]
    public void SelectionAndFavoritesSurviveReload()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(folder.FullName,"settings.json");
            var settings = new AppSettings { SoftwareFavorites = ["Valve.Steam"], Favorites = ["NavDash"] };
            File.WriteAllText(path,JsonSerializer.Serialize(settings));
            var saved = AppSettings.LoadFrom(path);
            Assert.Equal("Valve.Steam", Assert.Single(saved.SoftwareFavorites));
            Assert.Equal("NavDash", Assert.Single(saved.Favorites));
        }
        finally { folder.Delete(true); }
    }
}
