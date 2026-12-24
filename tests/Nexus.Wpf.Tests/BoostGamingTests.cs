using ResetExplode;
using Xunit;
using System.IO;

public sealed class BoostGamingTests
{
    [Theory]
    [InlineData(0,false,false)]
    [InlineData(1,true,false)]
    [InlineData(2,true,true)]
    [InlineData(3,false,false)]
    public void ExplicitProfiles(int index,bool reduce,bool power)
    {
        var options=GameOptions.For(index);
        Assert.Equal(reduce,options.Reduced);
        Assert.Equal(power,options.SwitchPlan);
    }

    [Fact]
    public void NoSecurityOrUpdateServices()
    {
        foreach(var s in new[]{"WinDefend","wuauserv","BFE","MpsSvc","Other"})
            Assert.False(BoostAdvanced.Service(s));
        Assert.True(BoostAdvanced.Service("WSearch"));
        Assert.True(BoostAdvanced.Service("SysMain"));
        Assert.Equal("2",BoostAdvanced.ParseAccess("DisableLastAccess = 2 (System Managed)"));
        Assert.Throws<IOException>(()=>BoostAdvanced.ParseAccess("Access denied 1"));
    }

    [Fact]
    public void ProtectedRecoveryRoundTrip()
    {
        var dir=Directory.CreateTempSubdirectory();
        try
        {
            var path=Path.Combine(dir.FullName,"test.dat");
            var h=new BoostHistory();
            string current="1";
            h.Apply("Atraso","2",()=>current,x=>current=x,()=>h.Write(path));
            var recovered=BoostHistory.Read(path);
            var stale=BoostHistory.Read(path);
            recovered.Restore(Assert.Single(recovered.Pending),()=>current,x=>current=x,()=>recovered.Write(path));
            Assert.Equal("1",current);
            Assert.Empty(BoostHistory.Read(path).Pending);
            Assert.Throws<IOException>(()=>stale.Write(path));
            File.WriteAllText(path,"bad");
            Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(()=>BoostHistory.Read(path));
        }
        finally { dir.Delete(true); }
    }
}
