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
