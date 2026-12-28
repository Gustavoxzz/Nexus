using System.IO;
using System.Xml;
using System.Text.Json;
using ResetExplode;
using Xunit;

public class DeploymentTests
{
    [Theory]
    [InlineData(26300,"11 26H2")]
    [InlineData(26200,"11 25H2")]
    [InlineData(28000,"11 26H1")]
    [InlineData(26100,"11 24H2")]
    [InlineData(22631,"11 23H2")]
    [InlineData(19045,"10 22H2")]
    public void Media(int build,string version)
    {
        var image=new SetupImage(3,"Windows "+version.Split(' ')[0]+" Pro","Professional","9",$"10.0.{build}.321","pt-BR");
        Assert.Equal(version,image.Release);
        var p=SetupPlan.Preset("Windows Clean");
        Assert.Contains("/IMAGE/INDEX",AnswerFile.Generate(p,image));
        Assert.Contains(image.Name,AnswerFile.Generate(p,image,true));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(p,image with{Languages="en-US"}));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(p,image with{Architecture="arm64"}));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(p,image with{Version="10.0.99999.0"}));
    }

    [Fact]
    public void OfflineProfiles()
    {
        foreach(string name in SetupPlan.Profiles)
        {
            var p=SetupPlan.Preset(name) with{Organization="A & B",Host="NEXUS-01"};
            var xml=AnswerFile.Generate(p);
            Assert.Contains("A &amp; B",xml);
            Assert.Contains("0416:00010416",xml);
            Assert.DoesNotContain("DiskConfiguration",xml);
            Assert.DoesNotContain("AutoLogon",xml);
            Assert.DoesNotContain("ProductKey",xml);
            AnswerFile.Validate(xml,AnswerFile.Generate(JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(p))!));
            Assert.Throws<InvalidDataException>(()=>AnswerFile.Validate(xml.Replace("NEXUS-01","OUTRO"),xml));
        }
    }

    [Fact]
    public void RejectUnsafe()
    {
        Assert.Throws<XmlException>(()=>AnswerFile.Parse("<!DOCTYPE doc [<!ENTITY leak SYSTEM 'file:///C:/dummy'>]><doc>&leak;</doc>"));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(SetupPlan.Preset("Windows Clean") with{Host="a&b"}));
        var dir=Directory.CreateTempSubdirectory();
        try{
            var file=Path.Combine(dir.FullName,"autounattend.xml");
            AnswerFile.Save(file,"original");
            Assert.Throws<IOException>(()=>AnswerFile.Save(file,"changed"));
            Assert.Equal("original",AnswerFile.Read(file));
        }finally{dir.Delete(true);}
    }

    [Fact]
    public async Task DisposableWim()
    {
        if(Environment.GetEnvironmentVariable("NEXUS_TEST_WIM") is string path)
            Assert.Equal("NexusFixture",Assert.Single(await SetupMedia.Scan(path)).Name);
        await Assert.ThrowsAsync<IOException>(()=>SetupMedia.Scan("malformed.txt"));
    }
}

public class DeploymentSelectionTests
{
    [Fact]
    public void ReusesSelectionContractWithoutRemovalCommands()
    {
        var plan=SetupPlan.Preset("Nexus Gaming") with{Apps=[AppInstaller.Catalog()[0].WingetId],Debloat=["Microsoft.BingNews"]};
        Assert.Equal(plan.Apps,plan.Selection("Software").Items);
        Assert.Equal(plan.Debloat,plan.Selection("Debloat").Items);
        Assert.Throws<InvalidDataException>(()=>(plan with{Debloat=["Microsoft.WindowsStore"]}).Check());
        Assert.Throws<InvalidDataException>(()=>(plan with{Apps=["arbitrary"]}).Check());
        Assert.DoesNotContain("BingNews",AnswerFile.Generate(plan));
    }
}

public class MatrixTests
{
    [Fact]
    public void LtscIsNotInferredFromBuildAlone()
    {
        var image=new SetupImage(1,"Windows 11 Enterprise LTSC","EnterpriseS","amd64","10.0.26100.500","pt-BR");
        Assert.Equal("11 LTSC 2024",image.Release);
        Assert.Equal("11 24H2",(image with {Edition="Enterprise"}).Release);
        Assert.Equal("10 LTSC 2021",(image with {Version="10.0.19044.1"}).Release);
        Assert.Contains("Incompatível",DeploymentMatrix.Describe(image with{Architecture="arm64"}));
        Assert.Contains("10.1.28000.3481",DeploymentMatrix.Describe(image with{Version="10.0.28000.1"}));
        Assert.DoesNotContain(DeploymentMatrix.Options,x=>x.Evidence=="Validado");
    }
}

public class DeploymentExportTests
{
    [Fact]
    public void EveryCardExportsTheReviewedResponse()
    {
        var temp=Directory.CreateTempSubdirectory();
        try
        {
            foreach(var profile in SetupPlan.Profiles)
            {
                var xml=AnswerFile.Generate(SetupPlan.Preset(profile));
                var path=Path.Combine(temp.FullName,profile+".xml");
                AnswerFile.Save(path,xml);
                AnswerFile.Validate(AnswerFile.Read(path),xml);
                Assert.Throws<IOException>(()=>AnswerFile.Save(path,"overwrite"));
            }
        }
        finally {temp.Delete(true);}
    }
}
