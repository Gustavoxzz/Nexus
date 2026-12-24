using ResetExplode;
using Xunit;
using System.IO;

public class BoostWindowsTests
{
    [Fact]
    public void NoNameOrFreeCommand()
    {
        var id=Guid.NewGuid();
        Assert.Throws<InvalidDataException>(()=>BoostWindows.AdapterScript(Guid.Empty,"Disabled"));
        Assert.Throws<InvalidDataException>(()=>BoostWindows.AdapterScript(id,"Other"));
        Assert.DoesNotContain("Set-NetAdapter",BoostWindows.AdapterScript(id,null));
        foreach(var value in new[]{"Enabled","Disabled"})
        {
            var input=BoostWindows.AdapterScript(id,value);
            Assert.Contains(id.ToString(),input);
            Assert.Contains("-Physical",input);
            Assert.Contains("-SelectiveSuspend "+value,input);
        }
    }
}
