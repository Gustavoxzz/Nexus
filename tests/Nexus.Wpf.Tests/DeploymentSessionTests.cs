using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using System.Xml.Linq;
using ResetExplode;
using S=Schneegans.Unattend;
using Xunit;

public class DeploymentSessionTests
{
    static readonly SetupImage Image=new(1,"Windows 11 Pro","Professional","amd64","10.0.26200.1","pt-BR");
    static readonly SetupPlan Plan=SetupPlan.Preset("Personalizado") with{Target=new()};
    static string Emit(DeploymentSession s)=>AnswerFile.Generate(Plan,Image,false,s);

    [Fact]
    public void FifteenSlotsPerPhaseAndUpstreamContract()
    {
        var s=new DeploymentSession{RestartExplorer=true};
        foreach(var phase in Enum.GetValues<S.ScriptPhase>())
        {
            var types=DeploymentSession.Types(phase);
            Assert.Equal(phase==S.ScriptPhase.DefaultUser?3:4,types.Length);
            for(int i=0;i<15;i++)
            {
                var type=types[i%types.Length];
                var prefix=type switch {S.ScriptType.Cmd=>"rem ",S.ScriptType.Reg=>"; ",S.ScriptType.Vbs=>"' ",_=>"# "};
                s.Scripts.Add(new(prefix+$"Nexus_{phase}_{i}_fixture",phase,type));
            }
        }
        var xml=Emit(s);
        AnswerFile.Validate(xml,Emit(s));
        var original=new S.UnattendGenerator();
        var straight=original.GenerateXml(UnattendEngine.Configure(Plan,Image) with{ScriptSettings=new S.ScriptSettings(s.Scripts,true)});
        foreach(var script in s.Scripts)
        {
            Assert.Contains(script.Content,straight.InnerText);
            Assert.Contains(script.Content,AnswerFile.Parse(xml).Value);
        }
        s.Scripts.Add(s.Scripts[0]);
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        Assert.Throws<S.ConfigurationException>(()=>new S.Script("' test",S.ScriptPhase.DefaultUser,S.ScriptType.Vbs));
    }

    [Fact]
    public void AccountsKeepSecretsOutOfProjectsAndDoNotAutoLogon()
    {
        var s=new DeploymentSession();
        string temporary=Guid.NewGuid().ToString("N");
        for(int i=0;i<15;i++)s.Accounts.Add(new S.Account("Nx"+i,"Conta "+i,temporary,
            i==0?S.Constants.AdministratorsGroup:S.Constants.UsersGroup));
        var xml=Emit(s);
        Assert.DoesNotContain(temporary,xml);
        Assert.DoesNotContain(temporary,JsonSerializer.Serialize(Plan));
        Assert.DoesNotContain("AutoLogon",xml);
        var users=AnswerFile.Parse(xml).Descendants().Where(x=>x.Name.LocalName=="LocalAccount").ToArray();
        Assert.Equal(15,users.Length);
        for(int i=0;i<15;i++)
        {
            Assert.Contains("Conta "+i,users[i].Value);
            Assert.Contains(s.Accounts[i].Group,users[i].Value);
        }
        s.Obscure=false;
        Assert.Contains(temporary,Emit(s));
        s.Accounts.RemoveAt(0);
        Assert.Throws<S.ConfigurationException>(()=>Emit(s));
    }
    [Fact]
    public void ComponentAndPhaseAreNotArbitraryAndCannotReplaceExistingSettings()
    {
        var s=new DeploymentSession();
        var original=AnswerFile.Parse(AnswerFile.Generate(Plan,Image));
        var used=original.Descendants().Attributes("name").Select(a=>a.Value).ToHashSet();
        var catalog=UnattendEngine.Catalog.Components.Values;
        foreach(var item in catalog.Where(x=>DeploymentSession.AllowedComponent(x.Id)&&!used.Contains(x.Id)&&x.Passes.Count!=0).Take(15))
            s.Markup.Add(new(item.Id,item.Passes.First()),"<Probe>Fixture"+s.Markup.Count+"</Probe>");
        Assert.Equal(15,s.Markup.Count);
        var output=AnswerFile.Parse(Emit(s));
        Assert.Equal(15,output.Descendants().Count(x=>x.Name.LocalName=="Probe"));
        s.Markup.Clear();
        s.Markup.Add(new("Microsoft-Windows-Shell-Setup",S.Pass.specialize),"<Probe/>");
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        Assert.Throws<System.Xml.XmlException>(()=>DeploymentSession.Document("<!DOCTYPE bad><bad/>"));
    }
    [Fact]
    public void WifiAndProfile()
    {
        foreach(var auth in Enum.GetValues<S.WifiAuthentications>())
        {
            var network=DeploymentSession.Wifi("NxFixture",auth==S.WifiAuthentications.Open?"":Guid.NewGuid().ToString("N"),auth,true,"");
            var s=new DeploymentSession{Network=network};
            var xml=Emit(s);
            Assert.Contains("NxFixture",xml);
            s.Network=DeploymentSession.Wifi("","",S.WifiAuthentications.Open,false,network.ProfileXml.OuterXml);
            Assert.Contains("NxFixture",Emit(s));
        }
        Assert.Throws<InvalidDataException>(()=>DeploymentSession.Wifi("","",S.WifiAuthentications.Open,false,""));
    }
    [Theory]
    [InlineData("Wi$fi")]
    [InlineData("Wi”Fi")]
    [InlineData("Wi`Fi")]
    public void NetworkNamesAreDataOnly(string name)
    {
        var valid=DeploymentSession.Wifi("Fixture", "",S.WifiAuthentications.Open,false,"");
        Assert.Throws<InvalidDataException>(()=>DeploymentSession.Wifi(name,"",S.WifiAuthentications.Open,false,""));
        Assert.Throws<InvalidDataException>(()=>DeploymentSession.Wifi("","",S.WifiAuthentications.Open,false,
            valid.ProfileXml.OuterXml.Replace("Fixture",name)));
    }
    [Fact]
    public void ValidateInputsBeforeRendering()
    {
        Assert.ThrowsAny<JsonException>(()=>Emit(new(){Pins="{\"pinnedList\":["}));
        Assert.Throws<InvalidDataException>(()=>Emit(new(){Pins="{\"pinnedList\":{}}"}));
        Assert.Throws<InvalidDataException>(()=>Emit(new(){Tiles="<LayoutModificationTemplate/>"}));
        Assert.Throws<InvalidDataException>(()=>Emit(new(){NameScript="'Fixture'",PromptName=true}));
        var normal=Emit(new());
        foreach(var session in new DeploymentSession[]{new(){PromptName=true},new(){NameScript="'Fixture'"},
            new(){Pins="{\"pinnedList\":[]}"},new(){Wallpaper="# nx-wallpaper"},new(){LockScreen="# nx-screen"},
            new(){Taskbar="<LayoutModificationTemplate/>"}})
            Assert.NotEqual(normal,Emit(session));
    }
    [Theory]
    [InlineData(false,false,"/Index:1")]
    [InlineData(true,false,"/Name:")]
    [InlineData(false,true,"Windows %OS_VERSION% Pro")]
    public void UpstreamPePassMatchesOriginal(bool byName,bool edition,string marker)
    {
        var pe=new DeploymentSession.WinPe(edition,true,true,1024,2048);
        var session=new DeploymentSession{PE=pe};
        var xml=AnswerFile.Generate(Plan,Image,byName,session);
        var doc=AnswerFile.Parse(xml);
        var script=doc.Descendants().Single(x=>x.Name.LocalName=="PEScriptCopy").Value;
        var g=new S.UnattendGenerator();
        var configured=UnattendEngine.Configure(Plan,Image) with{PESettings=pe.Build(Image,byName,g)};
        var original=AnswerFile.Parse(g.GenerateXml(configured).OuterXml);
        Assert.Equal(original.Descendants().Single(x=>x.Name.LocalName=="PEScriptCopy").Value,script);
        Assert.Contains(marker,script);
        Assert.Contains("/Compact",script);
        Assert.Contains("/CheckIntegrity /Verify",script);
        Assert.Contains("1024 2048",script);
        Assert.Contains("Shift+F10",script);
        Assert.DoesNotContain("diskpart.exe /s",script);
        Assert.DoesNotContain("ImageInstall",xml);
        Assert.DoesNotContain("ProductKey",xml);
        AnswerFile.Validate(xml,AnswerFile.Generate(Plan,Image,byName,session));
    }
    [Fact]
    public void RejectAmbiguousOrUnsafePeInputs()
    {
        var s=new DeploymentSession{PE=new(false,false,true,null,null)};
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan,null,false,s));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan,Image with{Name="Windows 11 X&Y"},true,s));
        s.PE=s.PE with{ByEdition=true};
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan,Image,true,s));
        s.PE=s.PE with{Initial=4000,Maximum=1024};
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.PE=s.PE with{Initial=null,Maximum=null};
        s.Markup.Add(new("Microsoft-Windows-Setup",S.Pass.windowsPE),"<Probe/>");
        Assert.Throws<InvalidDataException>(()=>Emit(s));
    }

    [Fact]
    public void CleanupIsOptInAndCannotForceAutologon()
    {
        var s=new DeploymentSession();
        const string path=@"C:\Windows\Panther\unattend-original.xml";
        Assert.DoesNotContain(path,Emit(s));
        s.CleanupAfterLogon=true;
        var xml=Emit(s);
        var g=new S.UnattendGenerator();
        var baseline=g.GenerateXml(UnattendEngine.Configure(Plan,Image) with {KeepSensitiveFiles=false});
        Assert.Contains(path,baseline.OuterXml);
        Assert.Contains(path,xml);
        Assert.Contains(@"C:\Windows\Setup\Scripts\Wifi.xml",xml);
        Assert.DoesNotContain("AutoLogon",xml);
        s.Accounts.Add(new("Nx","Conta",Guid.NewGuid().ToString(),S.Constants.AdministratorsGroup));
        Assert.Throws<InvalidDataException>(()=>Emit(s));
    }

    [Theory]
    [InlineData("EnableLUA")]
    [InlineData("AdministratorPassword")]
    [InlineData("keyMaterial")]
    [InlineData("UseConfigurationSet")]
    public void CustomComponentCannotOverrideSensitiveSettings(string field)
    {
        var s=new DeploymentSession();
        s.Markup.Add(new("Microsoft-Windows-LUA-Settings",S.Pass.offlineServicing),$"<{field}>false</{field}>");
        Assert.Throws<InvalidDataException>(()=>Emit(s));
    }

    [Fact]
    public void WholeCatalogKeepsPassArchitectureAndOwnership()
    {
        var g=new S.UnattendGenerator();
        var config=UnattendEngine.Configure(Plan,Image);
        var basis=AnswerFile.Parse(g.GenerateXml(config).OuterXml);
        XNamespace u=basis.Name.Namespace;
        var pairs=g.Components.Values.SelectMany(component=>component.Passes.Select(
            pass=>new S.ComponentAndPass(component.Id,pass))).ToArray();
        Assert.Equal(147,pairs.Length);
        Assert.Equal(Enum.GetValues<S.Pass>().Order(),pairs.Select(key=>key.Pass).Distinct().Order());
        var free=new List<S.ComponentAndPass>();
        foreach(var key in pairs)
        {
            bool used=basis.Elements(u+"settings").Where(x=>(string?)x.Attribute("pass")==key.Pass.ToString())
                .Elements(u+"component").Any(x=>(string?)x.Attribute("name")==key.Component);
            if(!used&&key.Component is not ("Microsoft-Windows-Shell-Setup" or "Microsoft-Windows-Deployment" or "Microsoft-Windows-Setup"))
            {
                free.Add(key);
                continue;
            }
            var blocked=new DeploymentSession();
            blocked.Markup.Add(key,"<Probe>must not overwrite</Probe>");
            Assert.Throws<InvalidDataException>(()=>Emit(blocked));
        }
        // A marker checks transport, not the semantics of a Windows setting.
        static string[] Locations(XElement root)=>root.Descendants(root.Name.Namespace+"Probe")
            .Select(x=>$"{x.Parent!.Parent!.Attribute("pass")!.Value}/{x.Parent!.Attribute("name")!.Value}/{x.Parent!.Attribute("processorArchitecture")!.Value}/{x.Value}")
            .Order(StringComparer.Ordinal).ToArray();
        foreach(var batch in free.Chunk(DeploymentSession.Limit))
        {
            var session=new DeploymentSession();
            foreach(var key in batch)session.Markup.Add(key,$"<Probe>{session.Markup.Count}</Probe>");
            var original=g.GenerateXml(config with{Components=session.Markup.ToImmutableDictionary()});
            var expected=Locations(AnswerFile.Parse(original.OuterXml));
            Assert.Equal(batch.Length,expected.Length);
            Assert.Equal(expected,Locations(AnswerFile.Parse(Emit(session))));
        }
    }
}
