using ResetExplode;
using Xunit;
using System.IO;

public class BoostPowerTests
{
    [Fact]
    public void DetectCreateOnceAndRestore()
    {
        var old=BoostPower.Plans["Equilibrado"];
        var active=old;
        var id=Guid.NewGuid();
        int copies=0;
        string Run(string command)
        {
            if(command=="/list") return old+" (Equilibrado)\n"+(copies==0?"":id+" (Ultimate Performance)");
            if(command=="/getactivescheme") return active;
            if(command=="-duplicatescheme "+BoostPower.Ultimate){ copies++; return "GUID: "+id; }
            if(command.StartsWith("/setactive ")) return active=command.Split(' ')[1];
            throw new IOException(command);
        }
        var p=new BoostPower(Run);
        var state=new BoostHistory();
        for(int i=0;i<2;i++) Assert.Equal(id,p.Resolve("Ultimate Performance",state,()=>{}));
        Assert.Equal(1,copies);
        state.Apply("plan",id.ToString(),p.Active,p.Activate,()=>{});
        Assert.Equal(id.ToString(),active);
        state.Restore(state.Pending.Single(),p.Active,p.Activate,()=>{});
        Assert.Equal(old,active);
        Assert.Throws<InvalidOperationException>(()=>p.Resolve(BoostPower.Gaming,state,()=>{}));
    }

    [Fact]
    public void PendingSurvivesPartialFailure()
    {
        var h=new BoostHistory();
        string live="1";
        Assert.Throws<IOException>(()=>h.Apply("key","2",()=>live,x=>{live=x;throw new IOException();},()=>{}));
        var change=Assert.Single(h.Pending);
        live="3";
        Assert.Throws<InvalidOperationException>(()=>h.Restore(change,()=>live,x=>live=x,()=>{}));
        Assert.Equal("3",live);
        live="2";
        h.Restore(change,()=>live,x=>live=x,()=>{});
        Assert.Equal("1",live);
        Assert.Empty(h.Pending);
    }

    [Fact]
    public void FailedBackupPreventsChange()
    {
        var h=new BoostHistory();
        string live="1";
        Assert.Throws<IOException>(()=>h.Apply("key","2",()=>live,x=>live=x,()=>throw new IOException()));
        Assert.Equal("1",live);
    }
}
