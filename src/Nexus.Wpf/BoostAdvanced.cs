using System.Diagnostics;
using System.IO;
using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ResetExplode;

internal static class BoostAdvanced
{
    internal static bool Service(string key)=>key is "SysMain" or "WSearch";
    static ManagementObject Instance(string name)
    {
        if (!Service(name)) throw new InvalidOperationException("Serviço não permitido");
        var service = new ManagementObject($"Win32_Service.Name='{name}'");
        service.Get();
        return service;
    }

    internal static string Status(string name)
    {
        using var service=Instance(name);
        return $"{service["State"]}/{service["StartMode"]}";
    }

    internal static void SetStatus(string name,string next)
    {
        using var service=Instance(name);
        var mode=(string)service["StartMode"];
        if (!SensorMonitor.IsElevated || mode=="Disabled" ||
            next!="Running/"+mode && next!="Stopped/"+mode)
            throw new InvalidOperationException("Acesso ou tipo de inicialização incompatível.");
        var action=next.StartsWith("Running/")?"StartService":"StopService";
        var result=service.InvokeMethod(action,null);
        if(Convert.ToUInt32(result)!=0) throw new IOException($"Serviço recusou a operação ({result}).");
        for(int i=0;i<12;i++)
        {
            if(Status(name)==next) return;
            Thread.Sleep(100);
        }
    }
    static string Fs(string args)
    {
        var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"fsutil.exe"),args)
            {UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true};
        using var p=Process.Start(start)??throw new IOException();
        var output=p.StandardOutput.ReadToEndAsync();
        if(!p.WaitForExit(5000) || p.ExitCode!=0) throw new IOException("NTFS indisponível ou acesso negado");
        return output.GetAwaiter().GetResult();
    }
    public static string ParseAccess(string output)
    {
        var m=Regex.Match(output,@"(?im)^\s*DisableLastAccess\s*=\s*([0-3])\b");
        return m.Success?m.Groups[1].Value:throw new IOException("Estado NTFS não reconhecido");
    }
    public static string Access()=>ParseAccess(Fs("behavior query disablelastaccess"));
    public static void SetAccess(string value)
    {
        if(!SensorMonitor.IsElevated || value is not ("0" or "1") || Access() is not ("0" or "1"))
            throw new InvalidOperationException("Requer administrador e modo gerenciado pelo usuário.");
        Fs("behavior set disablelastaccess "+value);
    }

    public static string Delivery()
    {
        using var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization");
        return key?.GetValue("DODownloadMode") is int mode ? $"Política P2P · modo {mode}" : "P2P · consulte o estado nas Configurações";
    }
}
