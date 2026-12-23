using ResetExplode;
using LibreHardwareMonitor.Hardware;
using Xunit;

public class StressPolicyTests
{
    [Theory]
    [InlineData("8086:9BC5","Integrada")]
    [InlineData("8086:56A0","Dedicada")]
    [InlineData("1002:1636","Integrada")]
    [InlineData("1002:73BF","Dedicada")]
    [InlineData("10DE:2684","Dedicada")]
    [InlineData("15AD:0405","Virtual")]
    [InlineData("8086:FFFF","Desconhecida")]
    public void Classification(string id,string kind) => Assert.Equal(kind,StressPolicy.Type(id));

    [Fact]
    public void CpuDoesNotRequireGraphics()
    {
        Assert.Null(StressPolicy.Block(true,false,true,55,null,90,0));
        Assert.NotNull(StressPolicy.Block(true,true,true,55,null,90,85));
        Assert.Null(StressPolicy.Block(false,true,true,null,55,0,85));
        Assert.NotNull(StressPolicy.Block(true,false,false,55,null,90,0));
        Assert.NotNull(StressPolicy.Block(true,false,true,null,null,90,0));
        Assert.NotNull(StressPolicy.Block(true,true,true,55,85,90,85));
        Assert.NotNull(StressPolicy.Block(false,true,true,55,float.NaN,90,85));
    }

    [Fact]
    public void PackageIsContextOnly()
    {
        var row = new SensorRow { HardwareType = HardwareType.Cpu, Type = SensorType.Temperature, Name="CPU Package", Hardware="Intel Core i5-10400T" };
        row.Update(55,null,null);
        Assert.Equal(55f,StressPolicy.Package("8086:9BC5",row.Hardware,[row],true));
        Assert.Null(StressPolicy.Package("8086:9BC5",row.Hardware,[row],false));
        Assert.Null(StressPolicy.Package("8086:9BC5",row.Hardware,[row,row],true));
        Assert.Null(StressPolicy.Package("10DE:2684",row.Hardware,[row],true));
        Assert.NotNull(StressPolicy.Block(false,true,true,55,null,90,85));
    }

    [Fact]
    public void HybridAdaptersRequireUniqueAssociation()
    {
        var intel = new GpuInfo { Name="Intel", Pci="8086:9BC5", Matched=true };
        var nv = new GpuInfo { Name="NVIDIA", Pci="10DE:2684", Matched=true };
        Assert.True(StressPolicy.Unique(intel,[intel,nv]));
        Assert.True(StressPolicy.Unique(nv,[intel,nv]));
        Assert.False(StressPolicy.Unique(nv,[intel,nv,nv]));
        Assert.False(StressPolicy.Unique(new GpuInfo(),[intel,nv]));
    }
}
