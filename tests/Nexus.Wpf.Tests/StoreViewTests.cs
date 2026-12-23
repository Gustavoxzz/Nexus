using ResetExplode;
using Xunit;
using System.Text.Json;

public class StoreViewTests
{
    private static StoreCard[] Cards() => AppInstaller.Catalog().Select((a,i) =>
        new StoreCard(new Package(a.Name,a.WingetId,"—","—","WinGet",a.Category,
            i==0?"Instalado":"Não detectado",a.Description),i<2,i==1,i==0)).ToArray();

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void LayoutPreservesCatalogAndSelection(int columns)
    {
        var rows=StoreRow.Build(Cards(),columns).ToArray();
        Assert.Equal(12,rows.Count(r=>r.Heading.Length>0));
        Assert.All(rows,r=>Assert.InRange(r.Cards.Length,1,columns));
        var all=rows.SelectMany(r=>r.Cards).ToArray();
        Assert.Equal(96,all.Select(x=>x.Item.Id).Distinct().Count());
        Assert.All(all,x=>Assert.NotEmpty(x.Item.Initials));
        Assert.Equal(2,all.Count(x=>x.Matches(5)));
        Assert.Single(all,x=>x.Matches(4));
        Assert.Equal("Atualizar",all.Single(x=>x.Matches(3)).Action);
        Assert.Equal(95,all.Count(x=>x.Matches(2)));
    }

    [Fact]
    public void PreferencesRoundTrip()
    {
        var a=new AppSettings();
        Assert.False(a.CompactCatalog);
        a.CompactCatalog=true;
        a.SoftwareFavorites.Add("Valve.Steam");
        var b=JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(a))!;
        Assert.True(b.CompactCatalog);
        Assert.Contains("Valve.Steam",b.SoftwareFavorites);
    }

    [Theory]
    [InlineData(@"\\host\share\app.exe")]
    [InlineData(@"C:\Windows\app.exe")]
    [InlineData(@"C:\Program Files\..\other.exe")]
    [InlineData(@"C:\Program Files\app.ps1")]
    [InlineData("https://example.com/test.ico")]
    public async Task RejectsExternalIcons(string path)
    {
        Assert.Null(CatalogIcon.LocalPath(path));
        Assert.Null(await CatalogIcon.Read("Valve.Steam",path));
    }

    [Fact]
    public async Task InstalledIconsAreFrozenAndReusable()
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") return;
        var apps=AppInstaller.Catalog();
        AppInstaller.RefreshInstalled(apps);
        int count=0,extra=0;
        foreach (var app in apps)
        {
            var source=await CatalogIcon.Read(app.WingetId,app.IconPath);
            if (source==null)
            {
                if(await BrandAssets.Read(app.WingetId,false)!=null) extra++;
                continue;
            }
            count++;
            Assert.True(source.IsFrozen);
            Assert.Same(source,await CatalogIcon.Read(app.WingetId,app.IconPath));
        }
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP")!;
        System.IO.File.WriteAllText(System.IO.Path.Combine(temp,"catalog-count.txt"),
            $"Ícones locais no runner · {count} disponíveis · {extra} vetores adicionais · {apps.Count-count-extra} monogramas");
        var shell=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PowerShell","7","pwsh.exe");
        var icon=await CatalogIcon.Read("Microsoft.PowerShell",shell);
        Assert.NotNull(icon);
        Assert.Same(icon,await CatalogIcon.Read("Microsoft.PowerShell",shell));
    }
}
