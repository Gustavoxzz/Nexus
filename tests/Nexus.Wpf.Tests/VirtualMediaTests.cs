using System.IO;
using ResetExplode;
using Xunit;

public class VirtualMediaTests
{
    static IEnumerable<(string Path,FileAttributes Flags)> Entries()
    {
        foreach(string dir in new[]{"efi","efi/boot","boot","boot/grub","sources"})
            yield return (dir,FileAttributes.Directory);
        foreach(string file in new[]{"efi/boot/bootx64.efi","boot/grub/grub.cfg","sources/install.wim","autounattend.xml"})
            yield return (file,FileAttributes.Normal);
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("efi/../autounattend.xml")]
    [InlineData("sources/install.wim:alternate")]
    [InlineData("sources/install.wim. ")]
    [InlineData("AUTOUNATTEND.XML")]
    [InlineData("unattend.xml")]
    [InlineData("sources/autounattend.xml")]
    [InlineData("sources/unattend.xml")]
    [InlineData("sources/$OEM$/$$/Panther/unattend.xml")]
    [InlineData("C:/outside")]
    [InlineData("CON")]
    public void RejectAliasesAndCollisions(string extra)
    {
        VirtualMedia.CheckNames(Entries());
        Assert.Throws<InvalidDataException>(()=>VirtualMedia.CheckNames(Entries().Append((extra,FileAttributes.Normal))));
    }

    [Fact]
    public void WindowsPreflightRequiresIndependentHashWindowsPayloadAndCleanAnswerPaths()
    {
        var hash=new string('a',64);
        var scan=new RufusProbe.Scan(5000000000,1,0,0,1,false,0,false,true,1,true,false,false,false);
        var result=new RufusProbe(["","",hash,""],new(){["bootmgr"]=hash,["efi"]=hash},null){Report=scan};
        result.CheckWindows(hash.ToUpperInvariant());
        Assert.Throws<InvalidDataException>(()=>result.CheckWindows(new string('b',64)));
        foreach(var bad in new[]{scan with{Links=1},scan with{Panther=true},scan with{WindowsImages=0},scan with{Bootmgr=false}})
            Assert.Throws<InvalidDataException>(()=>(result with{Report=bad}).CheckWindows(hash));
        foreach(var key in new[]{"answer","unattend","sources_auto","sources_unattend"})
        {
            result.Entries[key]=hash;
            Assert.Throws<InvalidDataException>(()=>result.CheckWindows(hash));
            result.Entries.Remove(key);
        }
        result.Entries.Remove("efi");
        Assert.Throws<InvalidDataException>(()=>result.CheckWindows(hash));
    }

    [Fact]
    public void RequireSpaceAndCompleteOrdinaryTree()
    {
        Assert.Throws<IOException>(()=>VirtualMedia.Capacity(1,2048));
        Assert.Throws<InvalidDataException>(()=>VirtualMedia.CheckNames(Entries().Skip(1)));
        Assert.Throws<InvalidDataException>(()=>VirtualMedia.CheckNames(Entries().Select(x=>
            x.Path=="efi"?(x.Path,x.Flags|FileAttributes.ReparsePoint):x)));
    }

    [Fact]
    public async Task DetectChangedOutputAndCancelReadback()
    {
        var root=Directory.CreateTempSubdirectory();
        try
        {
            foreach(var (name,flags) in Entries())
            {
                string path=Path.Combine(root.FullName,name);
                if(flags==FileAttributes.Directory)Directory.CreateDirectory(path);
                else File.WriteAllBytes(path,[]);
            }
            var hashes=Enumerable.Repeat(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Array.Empty<byte>())),4).ToArray();
            await VirtualMedia.Verify(root.FullName,hashes,default);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>VirtualMedia.Verify(root.FullName,hashes,new(true)));
            var xml=Path.Combine(root.FullName,"autounattend.xml");
            Assert.Throws<IOException>(()=>AnswerFile.Save(xml,"occupied"));
            File.WriteAllText(xml,"changed");
            await Assert.ThrowsAsync<InvalidDataException>(()=>VirtualMedia.Verify(root.FullName,hashes,default));
            using var locked=File.Open(xml,FileMode.Open,FileAccess.Read,FileShare.None);
            await Assert.ThrowsAsync<IOException>(()=>VirtualMedia.Verify(root.FullName,hashes,default));
        }
        finally{root.Delete(true);}
    }
}
