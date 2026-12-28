using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;

namespace ResetExplode;

internal static class BoostDns
{
    internal static bool IsSingleV4(string value)=>IPAddress.TryParse(value,out var addr) &&
        addr.AddressFamily==AddressFamily.InterNetwork && addr.ToString()==value &&
        !IPAddress.IsLoopback(addr) && addr.GetAddressBytes()[0] is >0 and <224;

    static NetworkInterface Find(Guid id)
    {
        LocalDelivery.Standalone();
        var up=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up &&
            n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).ToList();
        if(up.Count!=1 || !BoostWindows.IsPhysicalCandidate(up[0]) || Guid.Parse(up[0].Id)!=id)
            throw new IOException("Requer apenas uma interface ativa, sem VPN ou túneis.");
        return up[0];
    }

    public static string Read(Guid id)
    {
        var network=Find(id);
        using var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\"+id.ToString("B"))
            ?? throw new IOException("Interface não encontrada.");
        var value=key.GetValue("NameServer") as string ?? "";
        var active=network.GetIPProperties().DnsAddresses.Where(a=>a.AddressFamily==AddressFamily.InterNetwork).ToArray();
        if(value.Length==0 && network.GetIPProperties().GetIPv4Properties()?.IsDhcpEnabled==true) return "DHCP";
        if(!IsSingleV4(value) || active.Length!=1 || active[0].ToString()!=value) throw new IOException("DNS múltiplo, gerenciado ou indisponível. Configuração preservada.");
        return value;
    }
    public static void Set(Guid id,string value)
    {
        int index=Find(id).GetIPProperties().GetIPv4Properties()?.Index??throw new IOException("IPv4 indisponível");
        var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"netsh.exe")){UseShellExecute=false,CreateNoWindow=true};
        foreach(var item in new[]{"interface","ipv4","set","dnsservers","name="+index}) start.ArgumentList.Add(item);
        if(value=="DHCP") start.ArgumentList.Add("source=dhcp");
        else
        {
            if(!IsSingleV4(value)) throw new IOException("Endereço de DNS inválido.");
            start.ArgumentList.Add("source=static");
            start.ArgumentList.Add("address="+value);
        }
        using var p=Process.Start(start)??throw new IOException("netsh indisponível");
        if(!p.WaitForExit(10000) || p.ExitCode!=0) throw new IOException("DNS não confirmado. Revise o histórico.");
    }
}
