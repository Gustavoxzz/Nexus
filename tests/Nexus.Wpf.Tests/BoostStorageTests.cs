using ResetExplode;
using Xunit;
using System.IO;

public sealed class BoostStorageTests : IDisposable
{
    readonly DirectoryInfo dir = Directory.CreateTempSubdirectory();
    CleanArea Area => new("Teste",dir.FullName,[".tmp"]);
    string FileName => Path.Combine(dir.FullName,"old.tmp");
    public void Dispose() => dir.Delete(true);
    CleanReport Scan() => BoostStorage.Scan([Area],DateTime.UtcNow.AddMinutes(1),default);

    [Fact]
    public void OnlyConfirmedFiles()
    {
        File.WriteAllText(FileName,"tmp");
        var keep=Path.Combine(dir.FullName,"setup.tmp");
        File.WriteAllText(keep,"installer");
        Assert.Empty(BoostStorage.Scan([Area],DateTime.UtcNow.AddDays(-7),default).Items);
        var preview=Scan();
        Assert.Single(preview.Items);
        Assert.Equal(3L,BoostStorage.Remove(preview.Items,DateTime.UtcNow.AddMinutes(1),default).Bytes);
        Assert.False(File.Exists(FileName));
        Assert.True(File.Exists(keep));
    }

    [Fact]
    public void LockedChangedAndCancelled()
    {
        File.WriteAllText(FileName,"old");
        var preview=Scan();
        Assert.Single(preview.Items);
        using (File.Open(FileName,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            Assert.Empty(Scan().Items);
        File.AppendAllText(FileName,"new");
        Assert.True(BoostStorage.Remove(preview.Items,DateTime.UtcNow.AddMinutes(1),new(true)).Cancelled);
        Assert.Equal(1,BoostStorage.Remove(preview.Items,DateTime.UtcNow.AddMinutes(1),default).Ignored);
        Assert.True(File.Exists(FileName));
    }

    [Theory]
    [InlineData(@"..\external.tmp")]
    [InlineData(@"sub\other.tmp")]
    [InlineData("keep.docx")]
    public void Reject(string name) => Assert.False(BoostStorage.Eligible(Area,Path.Combine(dir.FullName,name)));
}
