using System.Diagnostics;
using System.IO;
using System.Text.Json;
using ResetExplode;
using Xunit;

public class PackageProviderTests
{
    // Test the exact provider predicates with disposable objects. No AppX command is invoked.
    private static async Task<(int Exit, string Output)> Run(string setup, string operation)
    {
        var script = """
            $ErrorActionPreference='Stop'
            function TestInventory { if (!$script:removed) { $script:rows } }
            function TestRemoval { $script:removed=$true }
            $p = [pscustomobject]@{Name='Microsoft.BingNews'; PackageFullName='Microsoft.BingNews_1.2.3.4_x64__8wekyb3d8bbwe';
                PublisherId='8wekyb3d8bbwe'; IsFramework=$false;IsResourcePackage=$false;IsDevelopmentMode=$false;
                NonRemovable=$false;Status='Ok';SignatureKind='Store';Version='1.2.3.4';Dependencies=@()}
            $script:rows=@($p)
            $env:NEXUS_TARGET=$p.PackageFullName
            """ + "\n" + setup + "\n" + WindowsInventory.Appx + "\n" + operation;
        script = script.Replace("Get-AppxPackage", "TestInventory").Replace("Remove-AppxPackage", "TestRemoval");
        Assert.DoesNotContain("AppxPackage", script);
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
            { CreateNoWindow=true, UseShellExecute=false, RedirectStandardOutput=true };
        foreach (var arg in new[] { "-NoProfile", "-NonInteractive", "-Command", script }) info.ArgumentList.Add(arg);
        using var process = Process.Start(info)!;
        string output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, output);
    }

    [Fact]
    public async Task ActualPowerShellSerializationMatchesContract()
    {
        var result = await Run("", WindowsInventory.ListApps);
        Assert.Equal(0, result.Exit);
        Assert.Equal(Exposure.Low, Assert.Single(JsonSerializer.Deserialize<Package[]>(result.Output)!).Risk);
    }

    [Theory]
    [InlineData("",true)]
    [InlineData("$p.IsFramework=$true",false)]
    [InlineData("$p.NonRemovable=$true",false)]
    [InlineData("$p.SignatureKind='System'",false)]
    [InlineData("$p.Dependencies=@($p)",false)]
    [InlineData("$env:NEXUS_TARGET='changed'",false)]
    public async Task RecheckBeforeRemoval(string setup, bool allowed)
    {
        var result = await Run(setup, WindowsInventory.Remove);
        Assert.Equal(allowed, result.Exit == 0);
    }
}
