using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal sealed record MediaFile(string Relative,string? Source,long Length,byte[]? Body=null)
{
    internal static MediaFile FromText(string relative,string text)
    {
        var data=Encoding.UTF8.GetBytes(text);
        return new(relative,null,data.LongLength,data);
    }
    internal Stream Open()=>Body!=null?new MemoryStream(Body,false):Reader(Source!);
    internal static FileStream Reader(string file)=>new(file,FileMode.Open,FileAccess.Read,FileShare.Read,131072,
        FileOptions.Asynchronous|FileOptions.SequentialScan);
}
internal record Transfer(string Stage,long Done,long Total,int Files);
internal static class MediaFiles
{
    internal const string Efi=@"efi\boot\bootx64.efi", Wim=@"sources\install.wim", Esd=@"sources\install.esd";
    static readonly string[] Essential=[Efi,@"efi\microsoft\boot\bcd",@"sources\boot.wim","setup.exe","bootmgr"];
    static readonly StringComparer Match=StringComparer.OrdinalIgnoreCase;
    internal static bool Split(MediaFile file)
    {
        if(file.Length<=uint.MaxValue)return false;
        if(!Match.Equals(file.Relative,Wim))throw new InvalidDataException("Arquivo acima de 4 GiB sem divisão compatível.");
        return true;
    }
    internal static void ValidatePath(string relative)
    {
        if(relative.StartsWith("System Volume Information",StringComparison.OrdinalIgnoreCase)||relative.StartsWith("$RECYCLE.BIN",StringComparison.OrdinalIgnoreCase)||relative.Length>230||relative.Contains('/')||relative.Split('\\').Any(x=>
            x.Length==0||x.EndsWith(' ')||x.EndsWith('.')||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
            Regex.IsMatch(x,@"^(CON|NUL|AUX|PRN|COM[0-9]|LPT[0-9])(\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)))
            throw new InvalidDataException("Caminho incompatível com FAT32.");
    }
    internal static List<MediaFile> Scan(string root,CancellationToken ct)
    {
        var files=new List<MediaFile>();
        var names=new HashSet<string>(Match);
        void Walk(string directory,int depth)
        {
            if(depth>24)throw new IOException("Muitos níveis de pasta.");
            foreach(var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos())
            {
                ct.ThrowIfCancellationRequested();
                string rel=Path.GetRelativePath(root,entry.FullName);
                ValidatePath(rel);
                if(!names.Add(rel)||names.Count>60000||entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    throw new InvalidDataException("Redirecionamento, duplicata ou mídia excessiva.");
                if(entry.Name.Equals("$OEM$",StringComparison.OrdinalIgnoreCase)||entry.Name.Equals("autounattend.xml",StringComparison.OrdinalIgnoreCase)
                    ||entry.Name.Equals("unattend.xml",StringComparison.OrdinalIgnoreCase)||entry.Name.EndsWith(".swm",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Mídia já personalizada ou previamente dividida. Use ISO oficial original.");
                if(entry is DirectoryInfo)Walk(entry.FullName,depth+1);
                else
                {
                    var file=new MediaFile(rel,entry.FullName,((FileInfo)entry).Length);
                    Split(file);
                    files.Add(file);
                }
            }
        }
        Walk(root,0);
        if(Essential.Any(x=>!files.Any(f=>Match.Equals(f.Relative,x)&&f.Length>0))||
           files.Count(f=>(Match.Equals(f.Relative,Wim)||Match.Equals(f.Relative,Esd))&&f.Length>0)!=1)
            throw new InvalidDataException("Faltam EFI x64, Boot Manager, BCD, Setup, boot.wim ou imagem de instalação única.");
        using var reader=new BinaryReader(files.Single(f=>Match.Equals(f.Relative,Efi)).Open());
        if(reader.ReadUInt16()!=0x5a4d)throw new InvalidDataException("EFI inválido.");
        reader.BaseStream.Position=60;
        reader.BaseStream.Position=reader.ReadUInt32();
        if(reader.ReadUInt32()!=0x4550||reader.ReadUInt16()!=0x8664)throw new InvalidDataException("EFI incompatível com x64.");
        return files;
    }
    internal static long Required(IEnumerable<MediaFile> files)=>checked(files.Sum(x=>x.Length+65536)+64L*1024*1024);
    internal static async Task<string> Hash(Stream stream,IProgress<Transfer>? status,CancellationToken ct)
    {
        byte[] bytes=new byte[1024*1024];
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long total=stream.Length,read=0;
        int count;
        while((count=await stream.ReadAsync(bytes,ct))>0)
        {
            hash.AppendData(bytes,0,count);
            read+=count;
            status?.Report(new("SHA-256 da ISO",read,total,0));
        }
        if(read!=total)throw new EndOfStreamException();
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    internal static void Empty(string root)
    {
        if(!Directory.Exists(root)||Directory.EnumerateFileSystemEntries(root).Any(x=>
            !Match.Equals(Path.GetFileName(x),"System Volume Information")||!Directory.Exists(x)))
            throw new IOException("Use volume vazio. Nenhum dado será apagado.");
    }
    internal static async Task Copy(string root,IReadOnlyList<MediaFile> files,Action ensureSame,IProgress<Transfer>? status,CancellationToken ct)
    {
        if(files.Count==0)throw new IOException("Plano vazio.");
        ensureSame();
        Empty(root);
        long total=checked(files.Sum(f=>f.Length)*2),done=0;
        int count=0;
        var paths=new HashSet<string>(Match);
        foreach(var f in files)
        {
            ValidatePath(f.Relative);
            if(!paths.Add(f.Relative)||Split(f))throw new InvalidDataException("Arquivo duplicado ou grande demais.");
        }
        var buffer=new byte[1024*1024];
        // Copy the firmware entry last. No existing file is ever opened for writing.
        foreach(var file in files.OrderBy(f=>Match.Equals(f.Relative,Efi)?2:Match.Equals(f.Relative,"autounattend.xml")?1:0))
        {
            ct.ThrowIfCancellationRequested();
            ensureSame();
            string dest=Path.Combine(root,file.Relative);
            var dir=root;
            foreach(var part in file.Relative.Split('\\').SkipLast(1))
            {
                dir=Path.Combine(dir,part);
                if(Directory.CreateDirectory(dir).Attributes.HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException("Redirecionamento detectado.");
            }
            using var source=file.Open();
            if(source.Length!=file.Length)throw new IOException("Origem mudou.");
            using var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int n;
            long copied=0;
            using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,FileOptions.Asynchronous))
            {
                while((n=await source.ReadAsync(buffer,ct))>0)
                {
                    ensureSame();
                    sha.AppendData(buffer,0,n);
                    await output.WriteAsync(buffer.AsMemory(0,n),ct);
                    done+=n; copied+=n;
                    status?.Report(new("Copiando",done,total,count));
                }
                output.Flush(true);
            }
            if(copied!=file.Length)throw new IOException("Leitura incompleta.");
            byte[] expected=sha.GetHashAndReset();
            using var check=MediaFile.Reader(dest);
            while((n=await check.ReadAsync(buffer,ct))>0)
            {
                ensureSame();
                sha.AppendData(buffer,0,n);
                done+=n;
                status?.Report(new("Verificando",done,total,count));
            }
            if(!sha.GetHashAndReset().SequenceEqual(expected))throw new IOException("Conteúdo gravado divergente.");
            count++;
        }
        ct.ThrowIfCancellationRequested();
        ensureSame();
        status?.Report(new("Arquivos conferidos",done,total,count));
    }
}
