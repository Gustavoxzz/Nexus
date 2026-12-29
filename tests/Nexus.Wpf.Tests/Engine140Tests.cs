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
        string answer=AnswerFile.Generate(plan);
        AnswerFile.Validate(answer,AnswerFile.Generate(plan));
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
