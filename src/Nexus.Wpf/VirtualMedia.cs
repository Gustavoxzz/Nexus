using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace ResetExplode;

internal static class VirtualMedia
{
    static string Expected(string name)
    {
        var hash=typeof(VirtualMedia).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(x=>x.Key==name)?.Value;
        if(hash?.Length!=64)throw new InvalidDataException("Esta compilação não possui mídia autorizada.");
        return hash;
    }

    internal static void Capacity(long free,long isoSize)
    {
        if(isoSize is <=0 or >=16777216 || free<isoSize*2+67108864)
            throw new IOException("Tamanho da ISO inválido ou espaço insuficiente na área temporária.");
    }

    // Closed manifest for this runner image. Never trust archive names as output paths.
    static readonly string[] Files=["efi/boot/bootx64.efi","boot/grub/grub.cfg","sources/install.wim","autounattend.xml"];
    internal static void CheckNames(IEnumerable<(string Path,FileAttributes Flags)> entries)
    {
        var allowed=new HashSet<string>(Files,StringComparer.OrdinalIgnoreCase);
        var directories=new HashSet<string>(["efi","efi/boot","boot","boot/grub","sources"],StringComparer.OrdinalIgnoreCase);
        foreach(var (path,flags) in entries)
            if((flags&(FileAttributes.ReparsePoint|FileAttributes.Device))!=0||
               !(flags.HasFlag(FileAttributes.Directory)?directories:allowed).Remove(path))
                throw new InvalidDataException("Item inesperado, duplicado ou vinculado na mídia.");
        if(allowed.Count+directories.Count!=0)throw new InvalidDataException("Mídia incompleta. Faltam "+string.Join(", ",directories.Concat(allowed)));
    }

    static IEnumerable<(string,FileAttributes)> Tree(DirectoryInfo dir,string prefix="")
    {
        if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Diretório vinculado.");
        foreach(var item in dir.EnumerateFileSystemInfos())
        {
            var key=prefix+item.Name;
            yield return (key,item.Attributes);
            if(item is DirectoryInfo sub)
                foreach(var entry in Tree(sub,key+"/"))yield return entry;
        }
    }

    internal static async Task Verify(string root,string[] expected,CancellationToken ct)
    {
        CheckNames(Tree(new(root)));
        for(int i=0;i<Files.Length;i++)
        {
            ct.ThrowIfCancellationRequested();
            using var file=File.OpenRead(Path.Combine(root,Files[i]));
            var actual=Convert.ToHexString(await SHA256.HashDataAsync(file,ct));
            if(!actual.Equals(expected[i],StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Falha na releitura de "+Files[i]);
        }
    }

    internal static async Task<string> Assemble(string iso,SetupPlan plan,string preview,IProgress<string>? progress,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted"||
           Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"||plan.Target.Queue)
            throw new InvalidDataException("Operação restrita ao runner descartável, sem fila de instalação.");
        string expected=Expected("MediaISO");
        iso=Path.GetFullPath(iso);
        if(!Path.GetExtension(iso).Equals(".iso",StringComparison.OrdinalIgnoreCase)||
           iso.StartsWith(@"\\",StringComparison.Ordinal)||iso.AsSpan(2).Contains(':')||
           new DriveInfo(iso[..3]).DriveType!=DriveType.Fixed)
            throw new InvalidDataException("Selecione a ISO local autorizada.");
        for(FileSystemInfo? item=new FileInfo(iso);item!=null;item=item is FileInfo f?f.Directory:((DirectoryInfo)item).Parent)
            if(item.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Origem vinculada.");
        using var source=File.OpenRead(iso);
        var temp=Path.GetFullPath(Path.GetTempPath());
        if(temp.StartsWith(@"\\",StringComparison.Ordinal)||new DriveInfo(temp[..3]).DriveType!=DriveType.Fixed)
            throw new IOException("Área temporária inválida.");
        for(var d=new DirectoryInfo(temp);d!=null;d=d.Parent)
            if(d.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Área temporária vinculada.");
        Capacity(new DriveInfo(temp[..3]).AvailableFreeSpace,source.Length);
        progress?.Report("Conferindo SHA-256 da ISO autorizada");
        if(Convert.ToHexString(await SHA256.HashDataAsync(source,ct))!=expected)
            throw new InvalidDataException("ISO sem autorização para extração nesta compilação.");
        progress?.Report("Rufus · analisando conteúdo e conflitos");
        var scan=await RufusProbe.Inspect(iso,ct);
        scan.CheckPlan(expected,preview);
        if(!scan.Entries.ContainsKey("grub"))throw new InvalidDataException("GRUB ausente.");
        progress?.Report("Schneegans · gerando e validando resposta");
        var xml=AnswerFile.Generate(plan);
        AnswerFile.Validate(preview,xml);
        if(AnswerFile.Parse(xml).Descendants().Any(x=>x.Name.LocalName is "Password" or "ProductKey" or "AutoLogon" or "KeyMaterial" or "keyMaterial" or "Credentials"))
            throw new InvalidDataException("Respostas sensíveis não são permitidas.");
        var hashes=new[]{scan.Entries["efi"],scan.Entries["grub"],Expected("MediaWIM"),
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(xml)))};
        var stage=Directory.CreateTempSubdirectory("NexusMedia-");
        string media=Path.Combine(stage.FullName,"Media");
        bool complete=false;
        try
        {
            var answer=Path.Combine(stage.FullName,"answer.input");
            AnswerFile.Save(answer,xml);
            using(var held=File.OpenRead(answer))
            {
                progress?.Report("Rufus · extraindo ISO e incorporando resposta");
                await RufusProbe.Exchange('K',iso,ct,stage:stage.FullName,written:progress);
            }
            File.Delete(answer);
            File.Delete(Path.Combine(stage.FullName,"embedded.loc"));
            progress?.Report("Relendo EFI, GRUB, WIM e XML");
            await Verify(media,hashes,ct);
            ct.ThrowIfCancellationRequested();
            complete=true;
            return media;
        }
        finally {if(!complete)stage.Delete(true);}
    }
}
