using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace ResetExplode;

// Only known value names. A game's path is a value name, never a command.
internal sealed record GamePreference(string Id, string Path, string ValueName, string? Field=null, bool Invert=false)
{
    const string DirectX=@"Software\Microsoft\DirectX\UserGpuPreferences";
    const string Missing="<ausente>";
    internal static GamePreference For(string id) => id switch {
        "Modo de Jogo"=>new(id,@"Software\Microsoft\GameBar","AutoGameModeEnabled"),
        "Sem gravação histórica"=>new(id,@"Software\Microsoft\Windows\CurrentVersion\GameDVR","HistoricalCaptureEnabled",null,true),
        "Janela otimizada" when OperatingSystem.IsWindowsVersionAtLeast(10,0,22621)=>
            new(id,DirectX,"DirectXUserGlobalSettings","SwapEffectUpgradeEnable"),
        _ when id.StartsWith("GPU/",StringComparison.Ordinal) && System.IO.Path.IsPathFullyQualified(id[4..]) &&
            id.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)=>new(id,DirectX,id[4..],"GpuPreference"),
        _=>throw new InvalidOperationException("Selecione um jogo válido ou confira o suporte do Windows.")
    };
    internal string Read()
    {
        using var key=Registry.CurrentUser.OpenSubKey(Path);
        object? data=key?.GetValue(ValueName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        if(data==null) return Missing;
        if(Field==null && data is int v && v is 0 or 1) return v.ToString();
        if(Field!=null && data is string text && text!=Missing && key!.GetValueKind(ValueName)==RegistryValueKind.String) return text;
        throw new IOException("Preferência com formato desconhecido.");
    }
    internal string? Value(string raw)
    {
        if(raw==Missing) return null;
        if(Field==null) return raw;
        var matches=raw.Split(';').Where(x=>x.StartsWith(Field+"=",StringComparison.OrdinalIgnoreCase)).ToArray();
        if(matches.Length>1) throw new InvalidDataException("Preferência ambígua");
        return matches.SingleOrDefault()?[(Field.Length+1)..];
    }
    internal bool? Enabled(string raw)=>Value(raw) switch {
        null=>null, "2" when Field=="GpuPreference"=>true,
        "1" when Field!="GpuPreference"=>!Invert, "0"=>Invert,
        "1" when Field=="GpuPreference"=>false,
        _=>throw new InvalidDataException("Valor de preferência desconhecido.")
    };
    internal string Change(string raw,bool enable)
    {
        _=Enabled(raw);
        if(Field==null) return enable!=Invert?"1":"0";
        string code=enable ? Field=="GpuPreference"?"2":"1" : "0";
        var parts=raw==Missing?Array.Empty<string>():raw.Split(';',StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Where(x=>!x.StartsWith(Field+"=",StringComparison.OrdinalIgnoreCase)).Select(x=>x+";"))+Field+"="+code+";";
    }
    internal void Write(string raw)
    {
        if(SensorMonitor.IsElevated) throw new IOException("Use o perfil Windows sem elevação.");
        using var policy=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR");
        if(policy?.ValueCount>0) throw new IOException("Política de jogos detectada. Alteração bloqueada.");
        using var key=Registry.CurrentUser.CreateSubKey(Path);
        if(raw==Missing) key.DeleteValue(ValueName,false);
        else if(Field==null) key.SetValue(ValueName,int.Parse(raw),RegistryValueKind.DWord);
        else key.SetValue(ValueName,raw,RegistryValueKind.String);
    }
}

internal static class LocalDelivery
{
    const string Policy=@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization";
    [DllImport("netapi32.dll",CharSet=CharSet.Unicode)] static extern int NetGetJoinInformation(string? name,out nint buffer,out int status);
    [DllImport("netapi32.dll")] static extern int NetApiBufferFree(nint buffer);
    internal static void Standalone()
    {
        BoostWindows.CheckConsole();
        int result=NetGetJoinInformation(null,out var ptr,out int status);
        if(ptr!=0) NetApiBufferFree(ptr);
        if(result!=0 || status is not (1 or 2)) throw new IOException("Domínio ou gerenciamento desconhecido.");
        foreach(string path in new[]{@"SYSTEM\CurrentControlSet\Control\CloudDomainJoin\JoinInfo",
                @"SOFTWARE\Microsoft\Provisioning\OMADM\Accounts",@"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient",
                @"SOFTWARE\Microsoft\PolicyManager\current\device\DeliveryOptimization"})
        {
            using var key=Registry.LocalMachine.OpenSubKey(path);
            if(key!=null && (key.SubKeyCount>0 || key.ValueCount>0)) throw new IOException("Política ou gestão corporativa detectada.");
        }
    }
    internal static string Read()
    {
        using var k=Registry.LocalMachine.OpenSubKey(Policy);
        if(k==null || k.ValueCount==0) return "Sem política";
        if(k.ValueCount==1 && k.GetValue("DODownloadMode") is int mode && mode==0) return "HTTP";
        throw new InvalidOperationException("Política de entrega existente preservada.");
    }
    internal static void Write(string value)
    {
        Standalone();
        var current=Read();
        if(current=="Sem política" && value=="HTTP")
        {
            using var key=Registry.LocalMachine.CreateSubKey(Policy);
            key.SetValue("DODownloadMode",0,RegistryValueKind.DWord);
        }
        else if(current=="HTTP" && value=="Sem política")
        {
            using var key=Registry.LocalMachine.OpenSubKey(Policy,true);
            key?.DeleteValue("DODownloadMode");
        }
        else throw new IOException("Política de entrega mudou.");
    }
}
