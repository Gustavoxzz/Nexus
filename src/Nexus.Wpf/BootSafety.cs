using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal sealed record UsbTarget(int Number,string Model,string Serial,string Unique,string Device,long Size,
    string Bus,string Scheme,string Partitions,string Volume,string Letter,string Format,long Free,long Capacity,
    bool Removable,bool SystemDisk,bool Boot,bool Page,bool Dump,bool Essential,bool Healthy)
{
    public int LogicalSectorSize {get;init;}
    public override string ToString()=>$"Disco {Number} · {Model} · {Size/1073741824d:N1} GiB · {Letter}";
    public string Describe()=>$"{this} · {Bus} / {Scheme} / {Format}\n{Partitions}\nSérie {Serial} · ID {Unique}\n{Free/1073741824d:N1} GiB livres de {Capacity/1073741824d:N1} GiB · {(Capacity-Free)/1073741824d:N1} GiB usados";
    internal string? Block(int sourceDisk)
    {
        if(sourceDisk<0||Number<0||Number==sourceDisk)return "Origem igual ao destino ou não identificada.";
        if(SystemDisk||Boot||Page||Dump||Essential)return "Disco protegido ou com partições essenciais.";
        if(Bus!="USB"||!Removable||!Healthy)return "Requer USB removível, online, íntegro e gravável.";
        if(new[]{Serial,Unique,Model,Device,Partitions}.Any(string.IsNullOrWhiteSpace)||
           Serial.Trim('0',' ').Length<3||Unique.Trim('0',' ').Length<3||
           !Regex.IsMatch(Volume,@"\A\\\\\?\\Volume\{[0-9a-fA-F-]{36}\}\\\z")||
           !Guid.TryParse(Volume[11..47],out var volumeId)||volumeId==Guid.Empty||
           !Regex.IsMatch(Letter,"^[A-Z]$"))return "Identidade insuficiente.";
        if(Scheme is not ("GPT" or "MBR")||Format!="FAT32"||Capacity<=0||Free<=0||Free>Capacity||Capacity>Size)
            return "Use uma única partição FAT32 já preparada. NTFS e formatação indisponíveis.";
        return null;
    }
}

internal sealed record MediaPlan(UsbTarget Target,int SourceDisk,string Source,string Sha,string Options,long Bytes,int Files,long Epoch)
{
    internal void Check()
    {
        if(Target.Block(SourceDisk) is string reason)throw new IOException(reason);
        if(Bytes<=0||Files<=0||Target.Free<Bytes)throw new IOException("Espaço insuficiente ou imagem incompleta.");
        if(!Regex.IsMatch(Sha,@"\A[A-F0-9]{64}\z")||Source.Length==0)throw new IOException("Origem inválida.");
    }
    internal string Code=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        System.Text.Json.JsonSerializer.Serialize(this))))[..10];
}

// Authority exists only in memory and is consumed even on mismatch.
internal sealed class MediaConsent(MediaPlan plan,TimeProvider? clock=null)
{
    readonly long issued=(clock??TimeProvider.System).GetTimestamp();
    readonly string nonce=Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
    int used;
    public string Challenge=>plan.Code+"-"+nonce;
    internal void Consume(MediaPlan now,string response)
    {
        if(Interlocked.Exchange(ref used,1)!=0||(clock??TimeProvider.System).GetElapsedTime(issued)>=TimeSpan.FromMinutes(2)||now!=plan||response!=Challenge)throw new IOException("Confirmação inválida ou plano alterado. Reanalise.");
        now.Check();
    }
}
