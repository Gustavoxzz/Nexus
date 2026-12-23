using ResetExplode;
using Xunit;
using System.IO;

public sealed class SupervisorTests
{
    [Theory]
    [InlineData("stress")]
    [InlineData("benchmark")]
    public void IndependentOfDispatcherAndPool(string module)
    {
        using var cancelled=new ManualResetEventSlim();
        using var guard=new LoadGuard(cancelled.Set,500,module);
        var thread=new Thread(() =>
        {
            for(int n=0;n<12;n++)
            {
                guard.Accept(Environment.TickCount64,StressPolicy.Block(true,false,true,63,null,90,85),"cpu=63");
                Thread.Sleep(60);
            }
        });
        thread.Start();
        Assert.True(thread.Join(3000));
        Assert.False(cancelled.IsSet);
        Assert.True(cancelled.Wait(1800));
        Assert.True(guard.Expired);
        guard.Pulse();
        Assert.True(guard.Expired);
    }

    [Theory]
    [InlineData(4000,63)]
    [InlineData(0,90)]
    [InlineData(0,null)]
    public void CannotRenewUnsafeSample(int age,int? degrees)
    {
        int count=0;
        using var g=new LoadGuard(()=>Interlocked.Increment(ref count),4000);
        g.Accept(Environment.TickCount64-age,StressPolicy.Block(true,false,true,degrees,null,90,85),"");
        g.Pulse();
        Assert.True(g.Expired);
        Assert.Equal(1,count);
    }

    [Fact]
    public void RamLeavesReserve()
    {
        Assert.Equal(0,StressTester.Budget(512L<<20,0.8));
        Assert.Equal(1L<<30,StressTester.Budget(2L<<30,0.8));
        Assert.Equal(0,StressTester.Budget(8L<<30,double.NaN));
    }

    [Fact]
    public void JournalRotates()
    {
        var dir=Directory.CreateTempSubdirectory();
        try
        {
            var path=Path.Combine(dir.FullName,"logs");
            JournalLog.Append(path,new string('x',JournalLog.Limit-4));
            JournalLog.Append(path,"erro de coleta");
            Assert.True(File.Exists(Path.Combine(path,"nexus.log.1")));
            Assert.Equal("erro de coleta",File.ReadAllText(Path.Combine(path,"nexus.log")).Trim());
            Assert.ThrowsAny<IOException>(()=>JournalLog.Append(Path.Combine(path,"nexus.log"),"falha"));
        }
        finally { dir.Delete(true); }
    }
}
