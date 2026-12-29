using ResetExplode;
using Xunit;
using System.IO;

public class BrandTests
{
    [Fact]
    public async Task ConcurrentReadersShareFrozenAsset()
    {
        foreach(string id in BrandAssets.Index.Keys)
        {
            var reads=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>BrandAssets.Read(id,true)));
            Assert.NotNull(reads[0]);
            Assert.All(reads,image=>Assert.Same(reads[0],image));
        }
    }

    [Fact]
    public async Task AllLicensedIconsRenderOffline()
    {
        Assert.Equal(21,BrandAssets.Index.Count);
        foreach(var (id,asset) in BrandAssets.Index)
        {
            Assert.True(Software.Known(id));
            Assert.StartsWith("https://cdn.jsdelivr.net/npm/",asset.Url);
            Assert.False(BrandAssets.Valid(new byte[65537],asset));
            Assert.Throws<InvalidDataException>(()=>BrandAssets.Decode([1,2,3],asset,false));
            var image=await BrandAssets.Read(id,false);
            Assert.NotNull(image);
            Assert.True(image.IsFrozen);
            Assert.Same(image,await BrandAssets.Read(id,false));
            Assert.NotNull(await BrandAssets.Read(id,true));
        }
        Assert.Null(await BrandAssets.Read("untrusted/path",false,true));
    }
}
