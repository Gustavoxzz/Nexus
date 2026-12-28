using System.IO;
using ResetExplode;
using Xunit;

public class FoundationTests
{
    [Fact]
    public void TwinChainsAndFailedPresentsDoNotDoubleTheRate()
    {
        using var monitor=new FrameMonitor();
        void Present(ulong chain,double t,uint flags=0,uint result=0)
        {
            monitor.Observe(42,5,true,true,t,chain,flags);
            monitor.Observe(42,5,true,false,t+.01,0,result);
        }
        for(int i=0;i<=1220;i++)
        {
            double t=i*1000d/222;
            Present(1,t); Present(1,t); Present(2,t+.1);
            Present(1,t+.2,1); Present(1,t+.3,0,0x087a0001);
        }
        var sample=Assert.IsType<FrameStats>(monitor.GetStats(42));
        Assert.Equal(222,sample.Fps,4);
        Assert.Equal(1000d/222,sample.FrameTimeMs,5);
        Assert.Equal(222,sample.Low1Fps,4);
        Assert.Equal(222,sample.LowPointOneFps!.Value,4);
        Assert.Null(monitor.GetStats(43));
        Present(1,15000);
        Assert.Null(monitor.GetStats(99));
    }
    [Fact]
    public void RequireCompletePresentsAndEnoughIntervals()
    {
        using var monitor=new FrameMonitor();
        for(int i=0;i<6;i++) monitor.Observe(42,i,true,true,i,9,0);
        Assert.Null(monitor.GetStats(42));
        for(int i=0;i<6;i++) monitor.Observe(42,i,true,false,i+.5,0,0);
        Assert.Null(monitor.GetStats(42)!.LowPointOneFps);
    }

    [Fact]
    public void EmbeddedShaderContainsDxilAndRootSignature()
    {
        var data=GpuRtBench.Shader();
        Assert.True(data.AsSpan().IndexOf("DXIL"u8)>0);
        Assert.True(data.AsSpan().IndexOf("RTS0"u8)>0);
    }

    [Fact]
    public void LocalizedHeaderAndExistingThirdParty()
    {
        var id=Guid.NewGuid();
        var other=Guid.NewGuid();
        var power=new BoostPower(cmd=>cmd switch {
            "/list"=>$"Esquemas de energia (* Ativo)\nGUID: {id} (ExitLag (custom))\nGUID: {other} (Equilibrado) *",
            "/getactivescheme"=>other.ToString(),
            _ when cmd=="/setactive "+id=>"ok",
            _=>throw new InvalidOperationException(cmd)
        });
        var choice=BoostPower.Choices(power.List()).Single(x=>x.StartsWith("ExitLag"));
        Assert.Equal(id,power.Resolve(choice,new(),()=>throw new IOException()));
        Assert.Throws<IOException>(()=>power.Activate(id.ToString()));
    }

    [Fact]
    public void WindowsReturnsTheActiveGuid()
    {
        var power=new BoostPower(WindowsTweaks.PowerCfg);
        Assert.Contains(Guid.Parse(power.Active()),power.List().Keys);
    }

    [Fact]
    public void ConsecutiveTrimsDoNotCachePriorResult()
    {
        var app=new BoostTarget(100,1,"browser",1,123);
        int attempts=0;
        foreach(var expected in new long[]{123,0,0})
        {
            long delta=BoostMemory.CheckedTrim(app,app,()=>{attempts++;return attempts==1?0:123;});
            Assert.Equal(expected,delta);
            if(expected==0) Assert.Contains("0 MiB",BoostPanel.Reduction(delta));
        }
        Assert.Equal(3,attempts);
    }
}

public class PreferenceTests
{
    [Fact]
    public void GameOverridesPreserveOtherFields()
    {
        var gpu=GamePreference.For(@"GPU/C:\Games\MyGame.exe");
        var result=gpu.Change("Other=1;GpuPreference=1;",true);
        Assert.Equal("Other=1;GpuPreference=2;",result);
        Assert.True(gpu.Enabled(result));
        Assert.False(gpu.Enabled(gpu.Change(result,false)));
        Assert.Throws<InvalidDataException>(()=>gpu.Change(result+result,true));
        Assert.Throws<InvalidOperationException>(()=>GamePreference.For("GPU/game.exe"));
        Assert.Equal("0",GamePreference.For("Sem gravação histórica").Change("<ausente>",true));
        Assert.Equal("1",GamePreference.For("Modo de Jogo").Change("<ausente>",true));
    }

    [Fact]
    public void OnlyOneExplicitDnsAddress()
    {
        Assert.True(BoostDns.IsSingleV4("1.1.1.1"));
        foreach(string bad in new[]{"127.0.0.1","0.0.0.0","1.1.1.1,8.8.8.8","::1","1.1.1.1 & echo","1.1"})
            Assert.False(BoostDns.IsSingleV4(bad));
    }
}
