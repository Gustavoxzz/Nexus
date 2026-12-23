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
        Assert.Single(all.Where(x=>x.Matches(4)));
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
}
