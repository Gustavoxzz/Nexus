using System.IO;
using System.Xml.Linq;
using System.Text.Json;
using ResetExplode;
using Xunit;
using S=Schneegans.Unattend;

public class Engine140Tests
{
    static readonly SetupImage Modern=new(1,"Windows 11 Pro","Professional","amd64","10.0.26200.1","pt-BR");
    static SetupPlan Plan(params string[] options)=>SetupPlan.Preset("Personalizado") with{Target=new(){Choices=options}};

    [Fact]
    public void AnswerForNativeMedia()
    {
        var plan=Plan("LocalAccount","DisablePointerPrecision") with{Host="NEXUS-TEST"};
        var session=new DeploymentSession();
        session.Scripts.Add(new S.Script("# Nexus XML transport fixture",S.ScriptPhase.UserOnce,S.ScriptType.Ps1));
        string answer=AnswerFile.Generate(plan,null,false,session);
        Assert.Contains("Nexus XML transport fixture",answer);
        AnswerFile.Validate(answer,AnswerFile.Generate(plan,null,false,session));
        Assert.Contains(UnattendEngine.Revision,answer);
        if(Environment.GetEnvironmentVariable("NEXUS_LAB_EXPORT")=="fixture"&&Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")=="github-hosted")
            AnswerFile.Save(Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP")!,"nexus-lab-answer.xml"),answer);
    }

    [Fact]
    public void CompareWithIndependentGenerator()
    {
        var plan=Plan("LocalAccount","DisableWidgets","HideInfoTip","NumLock","ConfigureLocks") with{
            Host="NEXUS-TEST",Organization="São Paulo & Cia.",Privacy=true,LongPaths=true};
        var g=new S.UnattendGenerator();
        var config=UnattendEngine.Configure(plan,Modern);
        Assert.True(config.EnableLongPaths&&config.DisableWidgets&&config.HideInfoTip);
        Assert.IsType<S.InteractiveLocalAccountSettings>(config.AccountSettings);
        Assert.False(Assert.IsType<S.DefaultPESettings>(config.PESettings).BypassRequirementsCheck);
        var original=AnswerFile.Parse(g.GenerateXml(config).OuterXml);
        var xml=AnswerFile.Generate(plan,Modern);
        var actual=AnswerFile.Parse(xml);
        foreach(string key in new[]{"ComputerName","HideOnlineAccountScreens","TimeZone","ProtectYourPC","InputLocale","Hash"})
        {
            string Read(XElement root)=>root.Descendants().Last(x=>x.Name.LocalName==key).Value;
            Assert.Equal(Read(original),Read(actual));
        }
        Assert.Contains("São Paulo & Cia.",actual.Value);
        Assert.Contains(UnattendEngine.Revision,xml);
        Assert.Contains("InitialKeyboardIndicators",xml);
        Assert.Contains("LongPathsEnabled",xml);
        foreach(var key in new[]{"-ExecutionPolicy","Bypass","AutoLogon","ProductKey","AcceptEula","DiskConfiguration","HideEULAPage"})
            Assert.DoesNotContain(key,xml,StringComparison.OrdinalIgnoreCase);
        AnswerFile.Validate(xml,AnswerFile.Generate(JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(plan))!,Modern));
    }

    [Theory]
    [InlineData("IgnoreCapsLock","ConfigureLocks")]
    [InlineData("IgnoreNumLock","ConfigureLocks")]
    [InlineData("IgnoreScrollLock","ConfigureLocks")]
    [InlineData("ShowAllTrayIcons")]
    [InlineData("DisableLastAccess")]
    [InlineData("ConfigureLocks")]
    [InlineData("NumLock","ConfigureLocks")]
    [InlineData("CapsLock","ConfigureLocks")]
    [InlineData("ScrollLock","ConfigureLocks")]
    [InlineData("LocalAccount")]
    [InlineData("SkipWifi","LocalAccount")]
    [InlineData("ExpressEnable")]
    [InlineData("ClassicContextMenu")]
    [InlineData("DisableWidgets")]
    [InlineData("EmptyStartPins")]
    [InlineData("EmptyStartTiles")]
    [InlineData("EmptyTaskbarIcons")]
    [InlineData("SearchIcon")]
    [InlineData("SearchLabel")]
    [InlineData("DisableBingResults")]
    [InlineData("ShowProtected")]
    [InlineData("HideEdgeFre")]
    [InlineData("DisableEdgeStartupBoost")]
    [InlineData("TurnOffSystemSounds")]
    [InlineData("DisablePointerPrecision")]
    [InlineData("DisableAppSuggestions")]
    [InlineData("DisableFastStartup")]
    [InlineData("DisableAutomaticRestartSignOn")]
    [InlineData("PreventDeviceApps")]
    [InlineData("UseNarrator")]
    [InlineData("DeleteEdgeDesktopIcon")]
    [InlineData("PreventAutomaticReboot")]
    [InlineData("AuditProcesses")]
    [InlineData("HardenSystemDriveAcl")]
    public void OriginalOptionChangesDocument(string option,string? dependency=null)
    {
        var image=option=="EmptyStartTiles"?Modern with{Name="Windows 10 Pro",Version="10.0.19045.1"}:Modern;
        var first=Plan(dependency==null?[]:[dependency]) with{Hidden=option=="ShowProtected"};
        var next=first with{Target=first.Target with{Choices=[..first.Target.Choices,option]}};
        string xml=AnswerFile.Generate(next,image);
        Assert.NotEqual(AnswerFile.Generate(first,image),xml);
        AnswerFile.Validate(xml,AnswerFile.Generate(next,image));
    }

    [Fact]
    public void FailClosed()
    {
        foreach(var plan in new[]{Plan("NumLock"),Plan("ShowProtected"),Plan("SkipWifi"),Plan("EmptyStartTiles"),
            Plan("SearchIcon","TaskbarSearch"),Plan("ExpressEnable") with{Privacy=true},Plan("DisableUac")})
            Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(plan,Modern));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan("EmptyStartPins")));
        Assert.DoesNotContain("Bypass",AnswerFile.Generate(Plan()));
    }

    [Theory]
    [InlineData("windowsPE","International-Core-WinPE")]
    [InlineData("specialize","Shell-Setup")]
    [InlineData("oobeSystem","International-Core")]
    [InlineData("offlineServicing","CodeIntegrity")]
    [InlineData("auditSystem","CoreMmRes")]
    [InlineData("auditUser","CoreMmRes")]
    public void ValidatePassAndRejectDuplicates(string pass,string name)
    {
        var root=AnswerFile.Parse($"""
            <unattend xmlns="urn:schemas-microsoft-com:unattend"><settings pass="{pass}">
              <component name="Microsoft-Windows-{name}" processorArchitecture="amd64" language="neutral" publicKeyToken="31bf3856ad364e35" versionScope="nonSxS"/>
            </settings></unattend>
            """);
        UnattendAdapter.Validate(root);
        var parent=root.Elements().Single();
        parent.Add(new XElement(parent.Elements().Single()));
        Assert.Throws<InvalidDataException>(()=>UnattendAdapter.Validate(root));
    }

    public static IEnumerable<object[]> CatalogRows()=>UnattendEngine.VersionedIds.Select(id=>new object[]{id});

    [Theory,MemberData(nameof(CatalogRows))]
    public void FilterNativeRemovalStepsPerWindowsBuild(string id)
    {
        var item=UnattendEngine.Catalog.Bloatwares[id];
        var plan=Plan() with{Target=new(){RemoveProvisioned=[id]}};
        var hits=0;
        foreach(var build in new[]{19045,22631,26100,26200})
        {
            var image=Modern with{Name=build==19045?"Windows 10 Pro":Modern.Name,Version=$"10.0.{build}.1"};
            var expected=item.Steps.Where(step=>step.AppliesTo.Any(x=>x=="Windows "+image.Release||
                x==(build==19045?"Windows 10":"Windows 11"))).ToArray();
            if(expected.Length==0)
            {
                Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(plan,image));
                continue;
            }
            var config=UnattendEngine.Configure(plan,image);
            Assert.Equal(expected,Assert.Single(config.Bloatwares).Steps.ToArray());
            string xml=AnswerFile.Generate(plan,image);
            AnswerFile.Validate(xml,AnswerFile.Generate(plan,image));
            Assert.NotEqual(AnswerFile.Generate(Plan(),image),xml);
            foreach(var step in expected.OfType<S.SelectorBloatwareStep>())Assert.Contains(step.Selector,xml);
            hits++;
        }
        Assert.True(hits>0);
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(plan,Modern with{Edition="ServerStandard"}));
    }

    public static IEnumerable<object[]> SystemRemovals()=>UnattendEngine.RemovalIds
        .Except(UnattendEngine.PackageIds).Except(UnattendEngine.VersionedIds).Select(id=>new object[]{id});

    [Theory,MemberData(nameof(SystemRemovals))]
    public void OriginalSystemRemoval(string id)
    {
        var item=UnattendEngine.Packages.Single(x=>x.Id==id);
        var step=Assert.IsAssignableFrom<S.SelectorBloatwareStep>(Assert.Single(item.Steps));
        var plan=Plan() with{Target=new(){RemoveProvisioned=[id]}};
        var result=AnswerFile.Generate(plan,Modern);
        Assert.Contains(step.Selector,result);
        Assert.Contains(id=="RemovePowerShell2"?"Disable-WindowsOptionalFeature":"Remove-WindowsCapability",result);
        Assert.DoesNotContain(step.Selector,AnswerFile.Generate(Plan(),Modern));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(plan));
        AnswerFile.Validate(result,AnswerFile.Generate(plan,Modern));
    }

    public static IEnumerable<object[]> Ids()=>UnattendEngine.PackageIds.Select(id=>new object[]{id});
    [Theory,MemberData(nameof(Ids))]
    public void OriginalPackageStep(string id)
    {
        var item=UnattendEngine.Packages.Single(x=>x.Id==id);
        var step=Assert.IsType<S.PackageBloatwareStep>(Assert.Single(item.Steps));
        var image=step.AppliesTo.Contains("Windows 11")?Modern:Modern with{Name="Windows 10 Pro",Version="10.0.19045.1"};
        var plan=Plan() with{Target=new(){RemoveProvisioned=[id]}};
        var result=AnswerFile.Generate(plan,image);
        Assert.Contains(step.Selector,result);
        Assert.Contains("Remove-AppxProvisionedPackage",result,StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(step.Selector,AnswerFile.Generate(Plan(),image));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(plan));
        AnswerFile.Validate(result,AnswerFile.Generate(JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(plan))!,image));
    }

    [Theory]
    [InlineData(false,false)]
    [InlineData(true,false)]
    [InlineData(false,true)]
    [InlineData(true,true)]
    public void ExplicitColorModeUsesUpstreamDefaultsAndModifiers(bool systemDark,bool appsDark)
    {
        var choices=new List<string>{"CustomColorMode"};
        if(systemDark)choices.Add("SystemColorTheme");
        if(appsDark)choices.Add("AppsColorTheme");
        var p=Plan(choices.ToArray());
        Assert.IsType<S.DefaultColorSettings>(UnattendEngine.Configure(Plan(),null).ColorSettings);
        var original=UnattendEngine.Configure(Plan(),null) with{
            ColorSettings=new S.CustomColorSettings(systemDark?S.ColorTheme.Dark:S.ColorTheme.Light,
                appsDark?S.ColorTheme.Dark:S.ColorTheme.Light,true,false,false,System.Drawing.ColorTranslator.FromHtml("#0078D4"))};
        var expected=AnswerFile.Parse(new S.UnattendGenerator().GenerateXml(original).OuterXml);
        var xml=AnswerFile.Generate(p);
        static string Theme(XElement x)=>x.Descendants().Single(n=>n.Name.LocalName=="File"&&
            ((string?)n.Attribute("path"))?.EndsWith("SetColorTheme.ps1")==true).Value;
        Assert.Equal(Theme(expected),Theme(AnswerFile.Parse(xml)));
        Assert.Contains("#0078D4",Theme(expected));
        Assert.DoesNotContain("SetColorTheme.ps1",AnswerFile.Generate(Plan()));
        AnswerFile.Validate(xml,AnswerFile.Generate(JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(p))!));
    }

    [Fact]
    public void GameAssistIsCatalogBuildOnly()
    {
        var session=new DeploymentSession{SessionRemovals={"RemoveGameAssist"}};
        var image=Modern with{Version="10.0.27902.1000"};
        var original=UnattendEngine.Catalog.Bloatwares["RemoveGameAssist"];
        var step=Assert.IsAssignableFrom<S.SelectorBloatwareStep>(Assert.Single(original.Steps));
        Assert.Equal("Windows "+image.Release,Assert.Single(step.AppliesTo));
        var xml=AnswerFile.Generate(Plan(),image,false,session);
        Assert.Contains(step.Selector,xml);
        Assert.DoesNotContain(step.Selector,AnswerFile.Generate(Plan(),image));
        AnswerFile.Validate(xml,AnswerFile.Generate(Plan(),image,false,session));
        foreach(var version in new[]{"10.0.27902.999","10.0.27902.1001",Modern.Version})
            Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan(),image with{Version=version},false,session));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan(),image with{Edition="ServerStandard"},false,session));
    }

    [Fact]
    public void ConstrainProvisioningAndColorInput()
    {
        foreach(string id in new[]{"RemoveStore","RemoveWindowsHello","RemoveDefender","RemoveFamily","'bad'"})
            Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan() with{Target=new(){RemoveProvisioned=[id]}},Modern));
        var p=Plan() with{Target=new(){RemoveProvisioned=["RemoveNews"]}};
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(p,Modern with{Name="Windows 10 Pro",Version="10.0.19045.1"}));
        Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(Plan() with{Target=new(){Background="bad"}}));
        var custom=Plan() with{Target=new(){Accent="#223355",Background="#E3F6EE",AccentBorders=true}};
        var xml=AnswerFile.Generate(custom);
        Assert.Contains("SetColorTheme.ps1",xml);
        Assert.Contains("SetWallpaper.ps1",xml);
        Assert.Contains("#223355",xml,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#E3F6EE",xml,StringComparison.OrdinalIgnoreCase);
        AnswerFile.Validate(xml,AnswerFile.Generate(custom));
    }

    [Fact]
    public void OriginalAccountPolicies()
    {
        var d=new Destination{PasswordAge=30,FailureLimit=10,ResetMinutes=10,LockMinutes=15};
        var p=Plan() with{Target=d};
        var xml=AnswerFile.Generate(p);
        Assert.Contains("/maxpwage:30",xml);
        Assert.Contains("/lockoutthreshold:10 /lockoutduration:15 /lockoutwindow:10",xml);
        Assert.DoesNotContain("net.exe accounts",AnswerFile.Generate(Plan()));
        foreach(var bad in new[]{d with{PasswordAge=0},d with{FailureLimit=0},d with{LockMinutes=9},d with{ResetMinutes=null}})
            Assert.Throws<InvalidDataException>(()=>AnswerFile.Generate(p with{Target=bad}));
        AnswerFile.Validate(xml,AnswerFile.Generate(JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(p))!));
    }

    sealed class Clock:TimeProvider
    {
        internal long Now;
        public override long GetTimestamp()=>Now;
    }
    [Fact]
    public async Task NoPhysicalWriteAndTwoMinuteExpiry()
    {
        var u=new UsbTarget(3,"Removível","1234","ABCD","dev",12000,"USB","GPT","1 FAT32",
            @"\\?\Volume{03a8d5be-7df7-40c8-b1db-17a285fdd85a}\","T","FAT32",10000,11000,
            true,false,false,false,false,false,true);
        var plan=new MediaPlan(u,0,@"C:\fixture.iso",new string('F',64),"project",100,4,1);
        var clock=new Clock();
        var authorized=new MediaConsent(plan,clock);
        var expires=new MediaConsent(plan,clock);
        clock.Now=clock.TimestampFrequency*120-1;
        authorized.Consume(plan,authorized.Challenge);
        clock.Now++;
        Assert.Throws<IOException>(()=>expires.Consume(plan,expires.Challenge));
        var token=new MediaConsent(plan);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>BootEngine.Run(
            new BootInput(plan.Source,plan.Sha,u,null,"","standard",1),token,token.Challenge,()=>1,new Progress<Transfer>(),default));
    }
}
