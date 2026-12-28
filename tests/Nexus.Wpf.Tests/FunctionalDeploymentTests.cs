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
        Assert.Contains("REG_SZ /d 14",Generate(new(){["StickyKeysMode"]="Custom",["StickyKeysHotKeyActive"]="On"}));
    }
}
