using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace ResetExplode;

// No paths, interface names or free text from the UI enter a script.
internal static class BoostWindows
{
    [DllImport("kernel32")] static extern uint WTSGetActiveConsoleSessionId();

    internal static bool IsPhysicalCandidate(NetworkInterface n) =>
        n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211 &&
        Guid.TryParse(n.Id,out _);

    internal static void CheckConsole()
    {
        using var p=Process.GetCurrentProcess();
        if (!SensorMonitor.IsElevated || WTSGetActiveConsoleSessionId()!=p.SessionId)
            throw new InvalidOperationException("Exige administrador no console local.");
        if (NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.OperationalStatus==OperationalStatus.Up &&
            n.NetworkInterfaceType is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp))
            throw new InvalidOperationException("Túnel ou VPN ativo. Rede preservada.");
    }

    internal static string AdapterScript(Guid id,string? desired)
    {
        if(id==Guid.Empty || desired is not (null or "Enabled" or "Disabled")) throw new InvalidDataException();
        return "$n=@(NetAdapter\\Get-NetAdapter -Physical | Where-Object { $_.InterfaceGuid -eq [guid]'"+id.ToString("D")+"' });"+
            "if($n.Count -ne 1){throw 'adapter'};"+
            "$name=[System.Management.Automation.WildcardPattern]::Escape($n[0].Name);$pm=@(NetAdapter\\Get-NetAdapterPowerManagement -Name $name);"+
            "if($pm.Count -ne 1 -or [string]$pm[0].SelectiveSuspend -notin 'Enabled','Disabled'){throw 'unsupported'};"+
            (desired==null ? "[string]$pm[0].SelectiveSuspend" :
                "NetAdapter\\Set-NetAdapterPowerManagement -Name $name -SelectiveSuspend "+desired+" -Confirm:$false | Out-Null; 'OK'");
    }

    internal static string Adapter(Guid id,string? desired=null)
    {
        CheckConsole();
        var value=Run("NetAdapter",AdapterScript(id,desired));
        if(value is not ("Enabled" or "Disabled" or "OK")) throw new IOException("Adaptador incompatível");
        return value;
    }

    // Only count cached content reported by the supported module, never walk
    // Delivery Optimization's service directories or touch SoftwareDistribution.
    internal static long DeliveryCache(bool clear)
    {
        if(!SensorMonitor.IsElevated) throw new InvalidOperationException("Requer administrador.");
        string script="$files=@(DeliveryOptimization\\Get-DeliveryOptimizationStatus);"+
            "if(@($files | Where-Object { [string]$_.Status -notin 'Caching','Complete' }).Count -gt 0){throw 'busy'};"+
            "$snap=DeliveryOptimization\\Get-DeliveryOptimizationPerfSnap;"+
            "if($null -eq $snap.CurrentCacheSize){throw 'unknown'};"+
            (clear?"DeliveryOptimization\\Delete-DeliveryOptimizationCache -Force | Out-Null;":"")+
            "[long]$snap.CurrentCacheSize";
        var value=Run("DeliveryOptimization",script);
        return long.TryParse(value,out long size) && size>=0 ? size : throw new IOException("Cache indisponível");
    }

    static string Run(string module,string command)
    {
        string system=Environment.SystemDirectory;
        var start=new ProcessStartInfo(Path.Combine(system,@"WindowsPowerShell\v1.0\powershell.exe")){
            WorkingDirectory=system,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
        };
        start.Environment["PSModulePath"]=Path.Combine(system,@"WindowsPowerShell\v1.0\Modules");
        foreach(string arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-Command"}) start.ArgumentList.Add(arg);
        start.ArgumentList.Add("$ErrorActionPreference='Stop'; $WarningPreference='SilentlyContinue';"+
            "Import-Module ($PSHOME+'\\Modules\\"+module+"\\"+module+".psd1') -ErrorAction Stop;"+command);
        using var process=Process.Start(start)??throw new IOException("Windows PowerShell indisponível");
        var output=process.StandardOutput.ReadToEndAsync();
        var errors=process.StandardError.ReadToEndAsync();
        if(!process.WaitForExit(15000))
        {
            try { process.Kill(); } catch { }
            throw new IOException("Sem confirmação. Verifique o estado antes de repetir.");
        }
        if(process.ExitCode!=0 || !string.IsNullOrWhiteSpace(errors.GetAwaiter().GetResult()))
            throw new IOException("Operação ocupada, incompatível ou bloqueada. Confira políticas e suporte.");
        return output.GetAwaiter().GetResult().Trim();
    }
}
