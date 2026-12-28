using System.IO;
using System.Text.Json;
using ResetExplode;
using Xunit;

public class DeploymentIntegrationTests
{
    [Fact]
    public void BothProfilesAndMigration()
    {
        Assert.Equal(new[]{"Nexus Gaming","Personalizado"},SetupPlan.Visible);
        var p=JsonSerializer.Deserialize<SetupPlan>("""{"Profile":"Corporativo","Host":"LAB","Organization":"Org","Brazil":true,"Privacy":false,"Extensions":true,"Hidden":true,"LongPaths":true,"Apps":["Valve.Steam"]}""")!;
        Assert.Equal(p with{Profile="Personalizado"},p.Migrate());
        Assert.Empty(SetupPlan.Preset("Personalizado").Apps);
        Assert.Contains("Valve.Steam",SetupPlan.Preset("Nexus Gaming").Apps);
        Assert.False(p.Target.Queue);
    }
    [Fact]
    public void TrustedCatalogsAndComponentPasses()
    {
        var p=SetupPlan.Preset("Personalizado") with {Target=new(){Setup="en-US",Choices=["GameMode","GameDVR","LaunchToThisPC"]}};
        string xml=AnswerFile.Generate(p);
        Assert.Contains("en-US",xml);
        Assert.Contains("AutoGameModeEnabled",xml);
        Assert.Contains("HistoricalCaptureEnabled",xml);
        AnswerFile.Validate(xml,xml);
        var bad=xml.Replace("Microsoft-Windows-International-Core-WinPE","Microsoft-Windows-Deployment");
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Validate(bad,bad));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(p with{Target=new(){Display="<tag>"}}));
    }
    [Fact]
    public void QueueAndConflicts()
    {
        var p=SetupPlan.Preset("Nexus Gaming") with{Target=new(){Queue=true,Gpu="Intel Arc",Power="Equilibrado"}};
        string xml=AnswerFile.Generate(p);
        AnswerFile.Validate(xml,xml);
        Assert.Contains("Get-FileHash",xml);
        var script=Provisioning.Script(p);
        Assert.Contains(BoostPower.Plans["Equilibrado"],script);
        Assert.Contains("Valve.Steam",script);
        Assert.DoesNotContain("-ExecutionPolicy",script);
        Assert.Throws<InvalidDataException>(()=>Provisioning.Script(p with{Apps=["x';exit"]}));
        Assert.Throws<InvalidDataException>(()=>Provisioning.Script(p with{Debloat=["Microsoft.GamingApp"]}));
        Assert.Throws<InvalidDataException>(()=>Provisioning.Script(p with{Target=new(){Queue=true}}));
        var dir=Directory.CreateTempSubdirectory();
        try
        {
            Provisioning.Export(dir.FullName,xml,p);
            Assert.Equal(script,AnswerFile.Read(Path.Combine(dir.FullName,Provisioning.Relative)));
            Assert.Throws<IOException>(()=>Provisioning.Export(dir.FullName,xml,p));
        }
        finally{dir.Delete(true);}
    }
}
