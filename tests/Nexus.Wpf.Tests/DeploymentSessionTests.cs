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
    [Theory]
    [InlineData("RemoveFamily","MicrosoftCorporationII.MicrosoftFamily")]
    [InlineData("RemoveWindowsHello","Hello.Face.20134")]
    public void ExplicitSessionPackagesRespectImage(string id,string selector)
    {
        var s=new DeploymentSession{SessionRemovals={id}};
        string xml=Emit(s);
        AnswerFile.Validate(xml,Emit(s));
        Assert.Contains(selector,xml);
        Assert.DoesNotContain(selector,Emit(new()));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan,null,false,s));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan,Image with{Edition="ServerStandard"},false,s));
        var ten=Image with{Name="Windows 10 Pro",Version="10.0.19045.1"};
        if(id=="RemoveFamily")Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan,ten,false,s));
        else
        {
            string older=AnswerFile.Generate(Plan,ten,false,s);
            Assert.Contains("Hello.Face.18967",older);
            Assert.DoesNotContain(selector,older);
        }
    }

    [Theory]
    [InlineData(S.PartitionLayout.Automatic,true)]
    [InlineData(S.PartitionLayout.GPT,false)]
    [InlineData(S.PartitionLayout.MBR,true)]
    public void GuardedGuestLayout(S.PartitionLayout layout,bool recovery)
    {
        var disk=new DeploymentVmLayout(layout,512,recovery?1200:null,64,128,true);
        var pe=new DeploymentSession.WinPe(false,false,true,null,null){Disk=disk};
        var s=new DeploymentSession{PE=pe};
        var xml=Emit(s);
        AnswerFile.Validate(xml,Emit(s));
        string Copy(string x)=>AnswerFile.Parse(x).Descendants().Single(n=>n.Name.LocalName=="PEScriptCopy").Value;
        var script=Copy(xml);
        var g=new S.UnattendGenerator();
        var config=UnattendEngine.Configure(Plan,Image) with{PESettings=pe.Build(Image,false,g)};
        Assert.Equal(Copy(g.GenerateXml(config).OuterXml),script);
        foreach(var marker in new[]{"QEMU HARDDISK","disk.Partitions","disks.Count","capacity","pause","diskpart.exe /s","CLEAN","SIZE=512"})
            Assert.Contains(marker,script);
        Assert.Equal(layout!=S.PartitionLayout.MBR,script.Contains("CONVERT GPT"));
        Assert.Equal(layout!=S.PartitionLayout.GPT,script.Contains("ACTIVE"));
        Assert.Equal(recovery,script.Contains("MINIMUM=1200"));
        foreach(var invalid in new[]{disk with{Confirmed=false},disk with{MinimumGiB=129},disk with{SystemMiB=-1},
            disk with{RecoveryMiB=1},disk with{Layout=(S.PartitionLayout)123}})
            Assert.Throws<InvalidDataException>(()=>Emit(new(){PE=pe with{Disk=invalid}}));
    }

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

    static XElement Part(string xml,string name)=>XElement.Parse(xml).Descendants().Single(x=>x.Name.LocalName==name);
    static string Original(DeploymentSession session,SetupImage image)
    {
        var generator=new S.UnattendGenerator();
        return generator.GenerateXml(session.Apply(UnattendEngine.Configure(Plan,image),image,generator)).OuterXml;
    }

    [Fact]
    public void EveryVisibleEditionUsesTheOriginalKeyAndDoesNotAcceptTerms()
    {
        var editions=UnattendEngine.Catalog.WindowsEditions.Values.Where(e=>e.Visible).ToList();
        Assert.Equal(13,editions.Count);
        foreach(var e in editions)
        {
            var image=Image with{Name="Windows 11 "+e.DisplayName};
            var session=new DeploymentSession{Edition=DeploymentSession.EditionMode.Generic,EditionId=e.Id};
            var xml=AnswerFile.Generate(Plan,image,false,session);
            Assert.Equal(Part(Original(session,image),"ProductKey").Value,Part(xml,"ProductKey").Value);
            Assert.Contains(e.ProductKey,xml);
            Assert.DoesNotContain("AcceptEula",xml);
            if(e.Id!="pro")Assert.Throws<InvalidDataException>(()=>Emit(session));
        }
        var firmware=new DeploymentSession{Edition=DeploymentSession.EditionMode.Firmware,ConfigurationSet=true};
        Assert.Equal("Never",Part(Emit(firmware),"ProductKey").Value);
        Assert.Equal("true",Part(Emit(firmware),"UseConfigurationSet").Value);
        firmware.PE=new(false,false,true,null,null);
        Assert.Throws<InvalidDataException>(()=>Emit(firmware));
    }

    [Fact]
    public void SessionKeysNeedConsentAndNeverAppearInDiagnosticsOrProfiles()
    {
        var s=new DeploymentSession{Edition=DeploymentSession.EditionMode.Custom,SetupKey=Guid.NewGuid().ToString()};
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.AllowSensitive=s.CleanupAfterLogon=true;
        Assert.DoesNotContain(s.SetupKey,Assert.Throws<InvalidDataException>(()=>Emit(s)).Message);
        s.SetupKey=string.Join("-",Enumerable.Repeat("XXXXX",5));
        var xml=Emit(s);
        Assert.Equal(2,AnswerFile.Parse(xml).Descendants().Count(x=>x.Name.LocalName=="ProductKey"&&x.Value.Contains(s.SetupKey)));
        Assert.DoesNotContain(s.SetupKey,JsonSerializer.Serialize(Plan));
        s.Activation=s.SetupKey;
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.Edition=DeploymentSession.EditionMode.Interactive;
        s.SetupKey="";
        Assert.Equal(s.Activation,Part(Emit(s),"ProductKey").Value);
    }

    [Fact]
    public void FirstAdministratorLoginIsExplicitAndMatchesUpstream()
    {
        var s=new DeploymentSession{OneSignIn=true,CleanupAfterLogon=true};
        var password=Guid.NewGuid().ToString();
        s.Accounts.Add(new("VisitorVM","VM",password,S.Constants.UsersGroup));
        s.Accounts.Add(new("OwnerVM","VM",password,S.Constants.AdministratorsGroup));
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.AllowSensitive=true;
        var xml=Emit(s);
        Assert.DoesNotContain(password,xml);
        Assert.True(XNode.DeepEquals(Part(Original(s,Image),"AutoLogon"),Part(xml,"AutoLogon")));
        Assert.Contains("AutoLogonCount",xml);
        Assert.Contains("unattend-original.xml",xml);
        s.Obscure=false;
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.Obscure=true;
        s.CleanupAfterLogon=false;
        Assert.Throws<InvalidDataException>(()=>Emit(s));
    }

    [Theory]
    [InlineData("VMwareTools")]
    [InlineData("ParallelsTools")]
    [InlineData("VirtIoGuestTools")]
    [InlineData("VBoxGuestAdditions")]
    public void OriginalGuestResourceIsEmbeddedOnce(string id)
    {
        var session=new DeploymentSession{Guest=id};
        static string Script(string xml,string name)=>AnswerFile.Parse(xml).Descendants()
            .Single(x=>((string?)x.Attribute("path"))?.EndsWith(name+".ps1",StringComparison.OrdinalIgnoreCase)==true).Value;
        Assert.Equal(Script(Original(session,Image),id),Script(Emit(session),id));
        Assert.DoesNotContain(id+".ps1",Emit(new()));
        session.Guest="unknown";
        Assert.Throws<InvalidDataException>(()=>Emit(session));
    }

    [Fact]
    public void OnlyValidatedAuditPolicyCanReachAppLocker()
    {
        var s=new DeploymentSession{Policy="""<AppLockerPolicy Version="1"><RuleCollection Type="Exe" EnforcementMode="AuditOnly"/></AppLockerPolicy>"""};
        Assert.Contains("Set-AppLockerPolicy",Emit(s));
        Assert.Contains("AppLockerPolicy.xml",Original(s,Image));
        s.Policy=s.Policy.Replace("AuditOnly","Enabled");
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.Policy="""<!DOCTYPE x><AppLockerPolicy/>""";
        Assert.Throws<System.Xml.XmlException>(()=>Emit(s));
    }

    [Fact]
    public void GuestNamingAndFirmwareChangesRequireOriginalPeModes()
    {
        var s=new DeploymentSession{DisableWpbt=true,DisableShortNames=true};
        Assert.Throws<InvalidDataException>(()=>Emit(s));
        s.PE=new(false,false,true,null,null);
        var script=Part(Emit(s),"PEScriptCopy").Value;
        Assert.Equal(Part(Original(s,Image),"PEScriptCopy").Value,script);
        Assert.Contains("8dot3name",script);
        Assert.Contains("DisableWpbtExecution",script);
    }

    [Fact]
    public void InteractiveLanguageCanUseEveryExplicitTimeZoneWithoutChangingTheProject()
    {
        var plan=Plan with{Brazil=false};
        foreach(var zone in UnattendAdapter.Zones)
        {
            var session=new DeploymentSession{ExplicitZone=zone.Id};
            string xml=AnswerFile.Generate(plan,Image,false,session);
            Assert.Equal(zone.Id,Part(xml,"TimeZone").Value);
            Assert.DoesNotContain("UserLocale",xml);
        }
        Assert.DoesNotContain("TimeZone",AnswerFile.Generate(plan,Image));
        Assert.Throws<InvalidDataException>(()=>Emit(new(){ExplicitZone="Invalid"}));
    }

    [Fact]
    public void SupplementalFieldsRetainOriginalCommandsEditionAndFirstSignIn()
    {
        var s=new DeploymentSession{OneSignIn=true,AllowSensitive=true,CleanupAfterLogon=true,
            Edition=DeploymentSession.EditionMode.Generic,EditionId="pro"};
        s.Accounts.Add(new("OwnerVM","VM",Guid.NewGuid().ToString(),S.Constants.AdministratorsGroup));
        var original=Emit(s);
        var key=new S.ComponentAndPass("Microsoft-Windows-Shell-Setup",S.Pass.oobeSystem);
        s.Markup.Add(key,"<RegisteredOwner>Test VM</RegisteredOwner>");
        s.Markup.Add(new("Microsoft-Windows-Setup",S.Pass.windowsPE),"<EnableNetwork>false</EnableNetwork>");
        var actual=Emit(s);
        Assert.Equal("Test VM",Part(actual,"RegisteredOwner").Value);
        Assert.Equal("false",Part(actual,"EnableNetwork").Value);
        foreach(string name in new[]{"AutoLogon","UserAccounts","FirstLogonCommands","ProductKey","ImageInstall"})
            Assert.True(XNode.DeepEquals(Part(original,name),Part(actual,name)),name);
        foreach(string bad in new[]{"<AutoLogon/>","<FirstLogonCommands/>","<RegisteredOwner><Password/></RegisteredOwner>",
            "<RegisteredOwner>A</RegisteredOwner><RegisteredOwner>B</RegisteredOwner>","<RegisteredOwner/>"})
        {
            s.Markup[key]=bad;
            Assert.Throws<InvalidDataException>(()=>Emit(s));
        }
    }
}
