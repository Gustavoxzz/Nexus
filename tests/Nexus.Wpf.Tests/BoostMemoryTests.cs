using ResetExplode;
using Xunit;
using System.IO;

public class BoostMemoryTests
{
    [Fact]
    public void PhysicalCounters()
    {
        var m = BoostMemory.Read();
        Assert.True(m.Total > 0);
        Assert.InRange(m.Free,0L,m.Total);
        Assert.InRange(m.Percent,0d,100d);
        Assert.True(m.Commit > 0);
    }

    [Theory]
    [InlineData(1,1,77,false,true)]
    [InlineData(1,1,99,false,false)]
    [InlineData(1,1,77,true,false)]
    [InlineData(1,2,77,false,false)]
    [InlineData(1,1,0,false,false)]
    public void Protect(int session,int mine,int front,bool critical,bool expected)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Mozilla Firefox\firefox.exe");
        Assert.Equal(expected,BoostMemory.Allowed(path,99,session,mine,front,critical));
        foreach(var name in new[]{"Nexus","lsass","MsMpEng","game","Benchmark"})
            Assert.False(BoostMemory.Allowed(name+".exe",99,session,mine,front,critical));
    }

    [Fact]
    public void IdentityAndDenial()
    {
        var t = new BoostTarget(99,12,"app",1,1200);
        int calls = 0;
        Assert.Throws<UnauthorizedAccessException>(()=>BoostMemory.CheckedTrim(t,t with { Born=13 },()=>++calls));
        Assert.Equal(0,calls);
        Assert.Throws<UnauthorizedAccessException>(()=>BoostMemory.CheckedTrim(t,t,()=>throw new UnauthorizedAccessException()));
        Assert.Equal(400L,BoostMemory.CheckedTrim(t,t,()=>800));
    }
}
