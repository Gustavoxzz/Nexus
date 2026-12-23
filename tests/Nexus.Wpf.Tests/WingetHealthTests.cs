using ResetExplode;
using Xunit;

public class WingetHealthTests
{
    [Theory]
    [InlineData("Valve.Steam","2.10.91.91")]
    [InlineData("Google.Chrome","159.0.8154.113")]
    [InlineData("Discord.Discord","1.0.9275")]
    public void OwnerExamples(string id,string version)
    {
        string output=$"\u001b[32m-\rNome   ID  Versão\nTeste português   {id}   {version}\u001b[0m";
        Assert.Equal("Disponível",WingetHealth.State(0,output,id));
        Assert.Equal(version,Assert.Single(Software.Parse(output)).Version);
    }

    [Theory]
    [InlineData(0x8A150014u,"Não localizado")]
    [InlineData(0x8A150045u,"Fonte indisponível")]
    [InlineData(0x8A15003Au,"Restrito por política")]
    [InlineData(1u,"Falha de consulta")]
    [InlineData(0u,"Resposta inconclusiva")]
    public void Codes(uint code,string status)=>Assert.Equal(status,WingetHealth.State(unchecked((int)code),"","Valve.Steam"));

    [Fact]
    public void ContextAndInstallationAreIndependent()
    {
        Assert.Null(WingetHealth.Restriction(true,false));
        Assert.Contains("elevação",WingetHealth.Restriction(true,true));
        Assert.Contains("Alias",WingetHealth.Restriction(false,false));
        Assert.Equal("v1.30.320",WingetHealth.Clean("\u001b[0mv1.30.320"));
    }
}
