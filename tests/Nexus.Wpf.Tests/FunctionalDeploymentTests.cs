using System.IO;
using System.Text.Json;
using ResetExplode;
using Xunit;

public class FunctionalDeploymentTests
{
    static string Generate(Dictionary<string,string> values)
    {
        var p=SetupPlan.Preset("Personalizado") with{ Target=new(){Visual=values} };
        var copy=JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(p))!;
        Assert.Equal(values.Count,copy.Target.Visual.Count);
        string xml=AnswerFile.Generate(copy);
        AnswerFile.Validate(xml,xml);
        Assert.DoesNotContain("Bypass",xml);
        return xml;
    }
    public static IEnumerable<object[]> Settings()=>VisualModifier.Groups.SelectMany(g=>g.Fields.Keys.Select(k=>new object[]{g.Id,k}));
    [Theory,MemberData(nameof(Settings))]
    public void ToggleChangesOutput(string group,string key)
    {
        string off=Generate(new(){[group]="Custom"});
        string on=Generate(new(){[group]="Custom",[key]="On"});
        Assert.NotEqual(off,on);
        Assert.Contains(group switch{
            "EffectsMode"=>"VisualFXSetting",
            "DesktopIconsMode"=>"HideDesktopIcons",
            "StartFoldersMode"=>"VisiblePlaces",
            _=>"StickyKeys"
        },on);
        Assert.Throws<InvalidDataException>(()=>Generate(new(){[key]="On"}));
        Assert.Throws<InvalidDataException>(()=>Generate(new(){[group]="Custom",[key]="invalid"}));
    }
    [Fact]
    public void ModesAndConflicts()
    {
        foreach(var g in VisualModifier.Groups)
        {
            Assert.Equal(Generate(new()),Generate(new(){[g.Id]="Default"}));
            foreach(var mode in g.Modes.Skip(1)) Assert.NotEqual(Generate(new()),Generate(new(){[g.Id]=mode}));
        }
        Assert.Throws<InvalidDataException>(()=>Generate(new(){["EffectsMode"]="unknown"}));
        Assert.Throws<InvalidDataException>(()=>Generate(new(){["unknown"]="On"}));
        Assert.Contains("20d04fe0",Generate(new(){["DesktopIconsMode"]="Custom",["IconThisPC"]="On"}));
        Assert.Contains(@"""HKCU\Control Panel\Accessibility\StickyKeys""",Generate(new(){["StickyKeysMode"]="Disabled"}));
        Assert.Contains("REG_SZ /d 14",Generate(new(){["StickyKeysMode"]="Custom",["StickyKeysHotKeyActive"]="On"}));
    }
    [Fact]
    public void RegionalRoundTrip()
    {
        var target=new Destination{UseKeyboard2=true,UseKeyboard3=true,HomeLocation="32"};
        var p=SetupPlan.Preset("Personalizado") with{ Target=target };
        var copy=JsonSerializer.Deserialize<SetupPlan>(JsonSerializer.Serialize(p))!;
        string xml=AnswerFile.Generate(copy);
        AnswerFile.Validate(xml,xml);
        Assert.Contains("0416:00010416;0407:00000407;0c0a:0000040a",xml,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Set-WinHomeLocation -GeoId 32",xml);
        foreach(var keyboard in UnattendAdapter.Keyboards)
        {
            var selected=target with{Keyboard=keyboard.Id};
            var value=selected.Input.Split(';')[0];
            Assert.Equal(keyboard.Type=="IME"?keyboard.Id:"0416:"+keyboard.Id,value);
        }
        Assert.Throws<InvalidDataException>(()=>(target with{UseKeyboard2=false}).Check());
        Assert.Throws<InvalidDataException>(()=>(target with{HomeLocation="32 & cmd"}).Check());
    }
    [Fact]
    public void OptionalX86RuntimeIsBoundToConsent()
    {
        var p=SetupPlan.Preset("Personalizado") with{Target=new(){Choices=["VcX86"]}};
        Assert.Empty(Provisioning.Script(p));
        var body=Provisioning.Script(p with{Target=p.Target with{Queue=true}});
        Assert.Contains("Microsoft.VCRedist.2015+.x86",body);
        Assert.Contains("query-failed",body);
        Assert.Contains("offline",body);
    }
}
