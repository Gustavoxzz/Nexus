using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal sealed record RufusProbe(string[] Digests, Dictionary<string,string> Entries,bool? Marker)
{
    internal static Task<RufusProbe> Inspect(string file,CancellationToken cancel)=>Read(file,cancel,null);
    internal static Task<RufusProbe> InspectWindows(string file,string microsoftHash,CancellationToken cancel)=>
        Read(file,cancel,microsoftHash??"");

    static async Task<RufusProbe> Read(string file,CancellationToken cancel,string? expected)
    {
        cancel.ThrowIfCancellationRequested();
        var path=Path.GetFullPath(file);
        var kind=Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".iso"=>'I', ".img"=>'D',
            ".gz" or ".bz2" or ".zip" or ".xz" or ".lzma" or ".zst" or ".z" or ".vtsi"=>'C',
            _=>throw new InvalidDataException("Extensão de imagem não suportada.")
        };
        if(!Regex.IsMatch(path,@"^[A-Za-z]:\\[^:]+$")||new DriveInfo(path[..3]).DriveType!=DriveType.Fixed)
            throw new InvalidDataException("Selecione uma imagem em disco local.");
        for(FileSystemInfo? f=new FileInfo(path);f!=null;f=f is FileInfo fi?fi.Directory:((DirectoryInfo)f).Parent)
            if(f.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Links não são aceitos.");
        using var locked=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(expected!=null)
        {
            if(kind!='I'||expected.Length!=64||!expected.All(char.IsAsciiHexDigit))
                throw new InvalidDataException("Selecione uma ISO e informe o SHA-256 de 64 dígitos publicado pela Microsoft.");
            var actual=await System.Security.Cryptography.SHA256.HashDataAsync(locked,cancel);
            if(!Convert.ToHexString(actual).Equals(expected,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("O SHA-256 não corresponde. A imagem não foi entregue ao Rufus.");
        }
        var result=Parse(await Exchange(kind,path,cancel),kind=='I');
        if(expected!=null)result.CheckWindows(expected);
        return result;
    }

    internal const string Version="4.16.2445";
    private static readonly SemaphoreSlim Exclusive=new(1,1);
    [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
    static extern bool DuplicateHandle(nint sourceProcess,Microsoft.Win32.SafeHandles.SafeFileHandle source,
        nint targetProcess,out nint copy,uint access,bool inherit,uint options);
    static FileStream Pin(string file,string name)
    {
        string? expected=typeof(RufusProbe).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute),false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>().SingleOrDefault(x=>x.Key==name)?.Value;
        if(expected?.Length!=64||!File.Exists(file))
            throw new InvalidDataException($"Rufus {Version} indisponível. É necessária a instalação separada do componente verificado desta compilação.");
        for(FileSystemInfo? f=new FileInfo(file);f!=null;f=f is FileInfo fi?fi.Directory:((DirectoryInfo)f).Parent)
            if(f.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Link no caminho do componente.");
        var locked=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
        try
        {
            if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(locked))!=expected)
                throw new InvalidDataException("Componente Rufus incompatível ou alterado.");
            return locked;
        }
        catch {locked.Dispose();throw;}
    }
    internal static async Task CopyImage(string input,string output,IProgress<double>? progress,CancellationToken ct)
    {
        input=Path.GetFullPath(input);
        output=Path.GetFullPath(output);
        foreach(var file in new[]{input,output})
        {
            if(!Regex.IsMatch(file,@"^[A-Za-z]:\\[^:]+\.[iI][mM][gG]\z")||new DriveInfo(file[..3]).DriveType!=DriveType.Fixed)
                throw new InvalidDataException("Use dois arquivos IMG em disco fixo.");
            for(var dir=new FileInfo(file).Directory;dir!=null;dir=dir.Parent)
                if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Pasta vinculada.");
        }
        if(File.Exists(output)||Directory.Exists(output)||File.GetAttributes(input).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Escolha uma origem sem links e um destino novo.");
        using var source=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read);
        long length=source.Length;
        if(length<512||length%512!=0||length>new DriveInfo(output[..3]).AvailableFreeSpace-67108864)
            throw new IOException("Tamanho inválido ou espaço insuficiente para a cópia DD.");
        ct.ThrowIfCancellationRequested();
        string temp=Path.Combine(Path.GetDirectoryName(output)!,Guid.NewGuid().ToString("N")+".partial");
        bool created=false;
        try
        {
            using(var target=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))
            {
                created=true;
                await Exchange('J',input,ct,target:target,progress:progress,total:length);
                target.Position=0;
                byte[] actual=await System.Security.Cryptography.SHA256.HashDataAsync(target,ct);
                byte[] expected=await System.Security.Cryptography.SHA256.HashDataAsync(source,ct);
                if(target.Length!=length||!actual.SequenceEqual(expected))
                    throw new IOException("Falha de releitura DD.");
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temp,output,false);
            created=false;
            progress?.Report(100);
        }
        finally {if(created)File.Delete(temp);}
    }

    internal static async Task<string> Exchange(char kind,string? path,CancellationToken cancel,long size=0,int sector=0,
        FileStream? target=null,IProgress<double>? progress=null,long total=0,string? stage=null,IProgress<string>? written=null)
    {
        await Exclusive.WaitAsync(cancel);
        try {return await Execute(kind,path,cancel,size,sector,target,progress,total,stage,written);}
        finally {Exclusive.Release();}
    }
    static async Task<string> Execute(char kind,string? path,CancellationToken cancel,long size,int sector,
        FileStream? target,IProgress<double>? progress,long total,string? stage,IProgress<string>? written)
    {
#if RUFUS_LAB
        string folder=AppContext.BaseDirectory,exe=Path.Combine(folder,"Nexus.RufusLab.exe");
#else
#if PRIVATE_PREVIEW
        var basePath=Environment.SpecialFolder.LocalApplicationData;
#else
        var basePath=Environment.SpecialFolder.ProgramFiles;
#endif
        string folder=Path.Combine(Environment.GetFolderPath(basePath),"Nexus Engines","Rufus-"+Version);
        string exe=Path.Combine(folder,"Nexus.Rufus.exe");
        using var engine=Pin(exe,"RufusSHA256");
        using var resources=Pin(Path.Combine(folder,"embedded.loc"),"RufusLocaleSHA256");
#endif
        if((kind=='K')!=(stage!=null))throw new InvalidDataException("Operação de mídia inválida.");
        if(stage!=null)File.Copy(Path.Combine(folder,"embedded.loc"),Path.Combine(stage,"embedded.loc"),false);
        using var stagedLocale=stage==null?null:Pin(Path.Combine(stage,"embedded.loc"),"RufusLocaleSHA256");
        var start=new ProcessStartInfo(exe){
            WorkingDirectory=stage??folder,CreateNoWindow=true,UseShellExecute=false,
            RedirectStandardInput=true,RedirectStandardOutput=true
        };
        if(kind=='G')
        {
            start.Environment["NEXUS_BYTES"]=size.ToString(System.Globalization.CultureInfo.InvariantCulture);
            start.Environment["NEXUS_SECTOR"]=sector.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        if(path!=null)start.Environment["NEXUS_LOCAL_IMAGE"]=path;
        else start.Environment.Remove("NEXUS_LOCAL_IMAGE");
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromMinutes(30));
        using var child=Process.Start(start)??throw new IOException("Falha ao iniciar o componente Rufus.");
        try
        {
            child.StandardInput.BaseStream.WriteByte((byte)kind);
            child.StandardInput.BaseStream.Flush();
            long extracted=0;
            if(stage!=null)
            {
                var block=new byte[4];
                while(true)
                {
                    int count=await child.StandardOutput.BaseStream.ReadAtLeastAsync(block,4,false,limit.Token);
                    if(count==0)break;
                    int bytesWritten=BitConverter.ToInt32(block);
                    if(count!=4||bytesWritten<=0||(extracted+=bytesWritten)>16777216)
                        throw new InvalidDataException("Progresso nativo inválido.");
                    written?.Report($"Rufus · {extracted} bytes extraídos");
                    limit.Token.ThrowIfCancellationRequested();
                    child.StandardInput.BaseStream.WriteByte(1);
                    child.StandardInput.BaseStream.Flush();
                }
                child.StandardInput.Close();
            }
            else if(target!=null)
            {
                byte[] ready=new byte[1];
                await child.StandardOutput.BaseStream.ReadExactlyAsync(ready,limit.Token);
                if(ready[0]!='!'||!DuplicateHandle(-1,target.SafeFileHandle,child.Handle,out var copy,0,false,2))
                    throw new IOException("Falha ao autorizar o arquivo temporário.");
                child.StandardInput.BaseStream.Write(BitConverter.GetBytes(copy.ToInt64()));
                child.StandardInput.Close();
                var exit=child.WaitForExitAsync(limit.Token);
                while(!child.HasExited)
                {
                    progress?.Report(Math.Min(98,98d*RandomAccess.GetLength(target.SafeFileHandle)/total));
                    await Task.WhenAny(exit,Task.Delay(200,limit.Token));
                    limit.Token.ThrowIfCancellationRequested();
                }
            }
            else child.StandardInput.Close();
            var bytes=new byte[1025];
            int n=await child.StandardOutput.BaseStream.ReadAtLeastAsync(bytes,bytes.Length,false,limit.Token);
            if(n==bytes.Length)throw new InvalidDataException("Resposta muito longa.");
            await child.WaitForExitAsync(limit.Token);
            if(child.ExitCode is 66 or 67)throw new InvalidDataException("Imagem não autorizada, destino ocupado ou conflito de resposta.");
            if(child.ExitCode==68)throw new IOException("ExtractISO falhou. Verifique o espaço e as permissões.");
            if(child.ExitCode==69)throw new IOException("Não foi possível inserir a resposta sem sobrescrever arquivos.");
            if(child.ExitCode==30)throw new InvalidDataException("Resposta XML na ISO vazia, duplicada, ilegível ou acima de 512 KiB. Use uma origem limpa.");
            if(child.ExitCode==12)throw new InvalidDataException("O Rufus não concluiu a varredura da ISO.");
            if(child.ExitCode==11)throw new InvalidDataException("Não foi possível confirmar o marcador na imagem compactada.");
            if(child.ExitCode!=0)throw new IOException($"Operação Rufus falhou (código {child.ExitCode}).");
            if(stage!=null&&extracted==0)throw new IOException("Nenhum bloco de mídia confirmado.");
            return System.Text.Encoding.ASCII.GetString(bytes,0,n);
        }
        finally {
            if(!child.HasExited){child.Kill();await child.WaitForExitAsync();}
            Trace.WriteLine($"Rufus {Version} · {kind} · código {child.ExitCode}");
        }
    }
    internal sealed record Scan(long Projected,int Efi,int Links,int Manifest,int Large,bool Panther,
        int Syslinux,bool GrubVersion,bool Bootmgr,int WindowsImages,bool Ntfs,bool Casper,bool LongNames,bool HybridMarker)
    {
        internal static Scan Decode(string line)
        {
            var f=line.Split('=',',');
            int[] limits=[65535,2,2,255,1,65535,1,1,255,1,1,1,1];
            int[] v=new int[limits.Length];
            if(f.Length!=limits.Length+2||f[0]!="scan"||!long.TryParse(f[1],out var size)||size<0)
                throw new InvalidDataException("Relatório de ISO incompleto.");
            for(int i=0;i<v.Length;i++)
                if(!int.TryParse(f[i+2],out v[i])||v[i]<0||v[i]>limits[i])
                    throw new InvalidDataException("Metadados da ISO inválidos.");
            return new(size,v[0],v[1],v[2],v[3],v[4]!=0,v[5],v[6]!=0,v[7]!=0,v[8],v[9]!=0,v[10]!=0,v[11]!=0,v[12]!=0);
        }
        public override string ToString()
        {
            var details=new List<string>{$"Projeção Rufus · {Projected:N0} bytes"};
            if(Efi!=0)details.Add("EFI detectado");
            if(Bootmgr)details.Add("Bootmgr");
            if(WindowsImages>0)details.Add($"contêineres Windows · {WindowsImages}");
            if(Large!=0)details.Add("arquivo ≥ 4 GiB");
            if(Ntfs)details.Add("requer NTFS");
            if(Links!=0)details.Add(Links==1?"links Rock Ridge":"links UDF");
            if(Manifest!=0)details.Add(Manifest==1?"md5sum.txt":"MD5SUMS");
            if(Syslinux!=0)details.Add($"Syslinux {Syslinux>>8}.{Syslinux&255:D2}");
            if(GrubVersion)details.Add("versão GRUB detectada");
            if(Casper)details.Add("Casper");
            if(HybridMarker)details.Add("ISO com marcador DD · possível híbrida, boot não verificado");
            if(LongNames)details.Add("nomes longos");
            if(Panther)details.Add("resposta em Panther");
            return string.Join(" · ",details);
        }
    }
    internal Scan? Report {get;init;}
    internal bool HasAnswer=>Report?.Panther==true||Entries.Keys.Any(k=>k is "answer" or "unattend" or "sources_unattend" or "sources_auto");
    internal sealed record ClusterRule(string Format,int Default,int[] Allowed);
    internal static async Task<ClusterRule[]> Clusters(long size,int sector,CancellationToken token)
    {
        if(size<(8L<<20)||size>=(256L<<40)||sector is not (512 or 4096)||size%sector!=0)
            throw new InvalidDataException("Geometria não suportada. Confira o tamanho do setor lógico.");
        var rows=(await Exchange('G',null,token,size,sector)).Split('\n');
        string[] fs=["FAT16","FAT32","NTFS","UDF","exFAT","ReFS","ext2","ext3","ext4"];
        if(rows.Length!=fs.Length+1||rows[^1]!="")throw new InvalidDataException("Tabela de alocação incompleta.");
        var rules=new List<ClusterRule>();
        for(int i=0;i<fs.Length;i++)
        {
            var pair=rows[i].Split('=',',');
            if(pair.Length!=3||pair[0]!=i.ToString()||!int.TryParse(pair[1],out int mask)||!int.TryParse(pair[2],out int def)||
                mask<0||mask>=1<<28||def<0)throw new InvalidDataException("Resposta de geometria inválida.");
            if(mask==0&&def==0)continue;
            // 0x100 is Rufus' SINGLE_CLUSTERSIZE_DEFAULT, never a 256-byte cluster.
            int[] values=mask==256?[1]:Enumerable.Range(9,19).Select(i=>1<<i).Where(v=>(mask&v)!=0).ToArray();
            if(!values.Contains(def)||mask!=256&&(values.Sum()!=mask||values.Any(v=>v<sector)))
                throw new InvalidDataException("Tamanho de alocação incompatível.");
            rules.Add(new(fs[i],def,values));
        }
        return rules.ToArray();
    }
    internal sealed record Family(string Label,string Formats,string Schemes,string Firmware);
    internal static async Task<Family[]> Families(CancellationToken cancel)
    {
        string[] names=["Sem boot","MS-DOS","FreeDOS","","Syslinux 4","Syslinux 6","ReactOS","GRUB4DOS","GRUB 2","UEFI:NTFS"];
        string[] fs=["FAT16","FAT32","NTFS","UDF","exFAT","ReFS","ext2","ext3","ext4"];
        var list=new List<Family>();
        var rows=(await Exchange('R',null,cancel)).Split('\n');
        if(rows.Length!=10||rows[^1]!="")throw new InvalidDataException("Tabela de modos incompleta.");
        for(int i=0;i<names.Length;i++)
        {
            if(i==3)continue;
            var pair=rows[list.Count].Split('=');
            if(pair.Length!=2||pair[0]!=i.ToString()||!int.TryParse(pair[1],out int value)||value is <1 or >=32768)
                throw new InvalidDataException("Regra de boot inválida.");
            string Read(int bit,string[] labels)
            {
                var result=string.Join(", ",labels.Where((_,index)=>(value&(1<<(bit+index)))!=0));
                return result!=""?result:throw new InvalidDataException("Conjunto vazio.");
            }
            list.Add(new(names[i],Read(0,fs),Read(9,["MBR","GPT","SFD"]),Read(12,["BIOS","UEFI","Duplo"])));
        }
        return list.ToArray();
    }

    internal static RufusProbe Parse(string reply,bool iso)
    {
        string[] lines=reply.Split('\n');
        int[] widths=[32,40,64,128];
        if(lines.Length<5||lines.Length>(iso?14:6)||lines[^1]!=""||
           widths.Where((size,i)=>lines[i].Length!=size||!Regex.IsMatch(lines[i],"^[a-f0-9]+$")).Any())
            throw new InvalidDataException("Hashes inválidos.");
        Dictionary<string,string> entries=[];
        if(!iso)
        {
            if(lines.Length!=6||lines[4] is not ("marker=1" or "marker=0"))throw new InvalidDataException("Marcador inválido.");
            return new(lines[..4],entries,lines[4]=="marker=1");
        }
        var scan=Scan.Decode(lines[4]);
        foreach(var line in lines[5..^1])
        {
            var fields=line.Split('=');
            if(fields.Length!=2||fields[0] is not ("efi" or "grub" or "isolinux" or "bootmgr" or "answer" or "unattend" or "sources_unattend" or "sources_auto")||
               !Regex.IsMatch(fields[1],"^[a-f0-9]{64}$")||!entries.TryAdd(fields[0],fields[1]))
                throw new InvalidDataException("Índice de imagem inválido.");
        }
        return new(lines[..4],entries,null){Report=scan};
    }
    internal void CheckWindows(string expected)
    {
        CheckPlan(expected,null);
        if(Report is not {Bootmgr:true,WindowsImages:>0}||!Entries.ContainsKey("bootmgr"))
            throw new InvalidDataException("O Rufus não confirmou BOOTMGR e o contêiner do Windows.");
    }
    internal void CheckPlan(string expected,string? answer)
    {
        if(Report==null||Report.Links!=0)throw new InvalidDataException("Varredura ausente ou imagem com links. Integração bloqueada.");
        if(Marker!=null||!string.Equals(Digests[2],expected,StringComparison.OrdinalIgnoreCase)||!Entries.ContainsKey("efi"))
            throw new InvalidDataException("Leitura divergente da ISO ou EFI x64 ausente.");
        if(HasAnswer)
            throw new InvalidDataException(answer==null?"A ISO já contém uma resposta. Use uma origem limpa.":"O XML do projeto não pode sobrescrever a resposta da ISO.");

    }
}
