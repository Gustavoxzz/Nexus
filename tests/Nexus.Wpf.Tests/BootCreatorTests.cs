using System.IO;
using ResetExplode;
using Xunit;

public class BootCreatorTests
{
    static readonly UsbTarget Usb=new(3,"USB Modelo","3817","ABCD","device",12000,"USB","GPT",
        "1 FAT32",@"\\?\Volume{03a8d5be-7df7-40c8-b1db-17a285fdd85a}\","T","FAT32",10000,11000,
        true,false,false,false,false,false,true);
    static readonly MediaPlan Plan=new(Usb,0,@"C:\original.iso",new string('A',64),"project",100,4,1);

    [Fact]
    public void BlockProtectedAndUnconfirmedDevices()
    {
        Assert.Null(Usb.Block(0));
        Assert.NotNull(Usb.Block(3));
        Assert.NotNull(Usb.Block(-1));
        foreach(var other in new[]{Usb with{Number=-1},Usb with{SystemDisk=true},Usb with{Boot=true},
            Usb with{Page=true},Usb with{Dump=true},Usb with{Essential=true},Usb with{Bus="NVMe"},
            Usb with{Healthy=false},Usb with{Serial=""},Usb with{Device=""},Usb with{Unique="0000"},
            Usb with{Volume="D:"},Usb with{Volume=@"\\?\Volume{00000000-0000-0000-0000-000000000000}\"},
            Usb with{Letter="Z:"},Usb with{Removable=false},Usb with{Format="NTFS"},Usb with{Scheme="RAW"}})
            Assert.NotNull(other.Block(0));
        Assert.Throws<IOException>(()=>(Plan with{Bytes=10001}).Check());
    }
    [Fact]
    public void BindEveryConfirmationAndRejectReplay()
    {
        Plan.Check();
        foreach(var change in new[]{Plan with{Target=Usb with{Letter="R"}},Plan with{Target=Usb with{Number=2}},
            Plan with{Target=Usb with{Serial="3818"}},Plan with{Target=Usb with{Unique="other"}},
            Plan with{Target=Usb with{Partitions="2"}},Plan with{Target=Usb with{Free=9000}},
            Plan with{Epoch=2},Plan with{Sha=new string('B',64)},Plan with{Options="edit"},Plan with{SourceDisk=3}})
        {
            var auth=new MediaConsent(Plan);
            Assert.Throws<IOException>(()=>auth.Consume(change,auth.Challenge));
            Assert.Throws<IOException>(()=>auth.Consume(Plan,auth.Challenge));
        }
        var token=new MediaConsent(Plan);
        Assert.Throws<IOException>(()=>token.Consume(Plan,"sim"));
        var single=new MediaConsent(Plan);
        int accepted=0;
        Parallel.For(0,16,_=>{try{single.Consume(Plan,single.Challenge);Interlocked.Increment(ref accepted);}catch(IOException){}});
        Assert.Equal(1,accepted);
    }
    [Theory]
    [InlineData(@"..\file")]
    [InlineData(@"D:\file")]
    [InlineData(@"sub\..\a")]
    [InlineData(@"AUX.log")]
    [InlineData(@"a::$DATA")]
    [InlineData(@"Windows \setup")]
    [InlineData("x/y")]
    [InlineData(@"System Volume Information\log")]
    public void RejectPaths(string path)=>Assert.Throws<InvalidDataException>(()=>MediaFiles.ValidatePath(path));

    [Fact]
    public void OnlySplitLargeWim()
    {
        Assert.False(MediaFiles.Split(new(MediaFiles.Wim,null,uint.MaxValue)));
        Assert.True(MediaFiles.Split(new(MediaFiles.Wim,null,uint.MaxValue+1L)));
        Assert.Throws<InvalidDataException>(()=>MediaFiles.Split(new(MediaFiles.Esd,null,uint.MaxValue+1L)));
    }

    [Fact]
    public async Task ReadBackAnswerAndProtectExistingFiles()
    {
        var folder=Directory.CreateTempSubdirectory();
        try {await CheckCopy(folder.FullName);}
        finally {folder.Delete(true);}
    }
    static async Task CheckCopy(string path)
    {
        var xml=AnswerFile.Generate(SetupPlan.Preset("Personalizado"));
        var files=new[]{MediaFile.FromText("autounattend.xml",xml),MediaFile.FromText(@"sources\sample.txt","Nexus")};
        await MediaFiles.Copy(path,files,()=>{},null,default);
        AnswerFile.Validate(File.ReadAllText(Path.Combine(path,"autounattend.xml")),xml);
        await Assert.ThrowsAsync<IOException>(()=>MediaFiles.Copy(path,[MediaFile.FromText("autounattend.xml","overwrite")],()=>{},null,default));
        Assert.Equal(xml,File.ReadAllText(Path.Combine(path,"autounattend.xml")));
    }
    [Fact]
    public async Task AbortBeforeFirmwareOnRemovalCancellationAndShortSource()
    {
        var dir=Directory.CreateTempSubdirectory();
        try
        {
            var efi=MediaFile.FromText(MediaFiles.Efi,"fixture");
            Task Copy(MediaFile file,Action check,CancellationToken ct=default)=>MediaFiles.Copy(dir.FullName,[efi,file],check,null,ct);
            var part=MediaFile.FromText("a","123");
            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Copy(part,()=>{},new CancellationToken(true)));
            await Assert.ThrowsAsync<IOException>(()=>Copy(part with{Length=4},()=>{}));
            Assert.Throws<InvalidDataException>(()=>MediaFiles.Scan(dir.FullName,default));
            int checks=0;
            await Assert.ThrowsAsync<IOException>(()=>Copy(part,()=>{if(++checks>=3)throw new IOException("removed");}));
            Assert.False(File.Exists(Path.Combine(dir.FullName,MediaFiles.Efi)));
        }
        finally{dir.Delete(true);}
    }
    [Fact]
    public async Task HostedDataIsoAndRejectionOfNonBootableImage()
    {
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted")return;
        string iso=Environment.GetEnvironmentVariable("NEXUS_TEST_ISO")!;
        BootStorage.CheckIso(iso);
        Assert.True(await BootStorage.SourceNumber(iso)>=0);
        using var source=MediaFile.Reader(iso);
        var hash=await MediaFiles.Hash(source,null,default);
        Assert.Equal(64,hash.Length);
        var image=Assert.Single(await SetupMedia.Scan(iso));
        Assert.Equal("NexusFixture",image.Name);
        Assert.False(image.Efi);
        await BootStorage.WithIso(iso,root=>{
            Assert.True(File.Exists(Path.Combine(root,MediaFiles.Wim)));
            Assert.Throws<InvalidDataException>(()=>MediaFiles.Scan(root,default));
            return Task.FromResult(true);
        });
        source.Position=0;
        Assert.Equal(hash,await MediaFiles.Hash(source,null,default));
    }
    [Fact]
    public async Task HostedDisposableVolume()
    {
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted")return;
        Assert.NotNull(await BootStorage.Discover());
        var root=Environment.GetEnvironmentVariable("NEXUS_TEST_VHD");
        Assert.Matches(@"^\\\\\?\\Volume\{[0-9a-fA-F-]{36}\}\\$",root);
        await CheckCopy(root!);
    }
    [Fact]
    public async Task HostedLargeWim()
    {
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted")return;
        string source=Environment.GetEnvironmentVariable("NEXUS_LARGE_WIM")!;
        var file=new MediaFile(MediaFiles.Wim,source,new FileInfo(source).Length);
        Assert.True(MediaFiles.Split(file));
        var parts=new List<MediaFile>{file};
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(source)!,"parts"));
        await BootEngine.SplitWim(file,parts,dir,default);
        Assert.True(parts.Count>1);
        Assert.All(parts,x=>Assert.False(MediaFiles.Split(x)));
    }
}
