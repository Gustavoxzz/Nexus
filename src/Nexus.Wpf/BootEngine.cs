using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace ResetExplode;

internal sealed record BootInput(string Iso,string Expected,UsbTarget Usb,string? Xml,string Script,string Mode,long Epoch,SetupImage? Image=null);
internal sealed record BootPreview(MediaPlan Plan,bool Split,string Details);
internal sealed class BootEngine
{
    static int active;
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path,uint access,uint share,nint security,uint creation,uint flags,nint template);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern bool GetVolumeNameForVolumeMountPoint(string path,StringBuilder buffer,int size);
    [DllImport("kernel32.dll")]
    static extern bool GetFileInformationByHandle(SafeFileHandle handle,out BY_HANDLE_FILE_INFORMATION information);
    [StructLayout(LayoutKind.Sequential)]
    struct BY_HANDLE_FILE_INFORMATION
    {
        public uint Attributes,CreatedLow,CreatedHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Serial,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;
    }
    static async Task<UsbTarget> Match(UsbTarget selected)
    {
        var candidates=await BootStorage.Discover();
        var current=candidates.SingleOrDefault(x=>x.Volume==selected.Volume);
        if(current!=selected)throw new IOException("Identidade, estado ou capacidade do USB mudou. Atualize a lista.");
        return current;
    }
    internal static async Task SplitWim(MediaFile wim,List<MediaFile> files,DirectoryInfo temp,CancellationToken ct)
    {
        if(new DriveInfo(Path.GetPathRoot(temp.FullName)!).AvailableFreeSpace<wim.Length+512L*1024*1024)
            throw new IOException("Espaço temporário insuficiente para dividir a imagem.");
        var command=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"dism.exe")){
            WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true};
        foreach(string arg in new[]{"/Split-Image","/ImageFile:"+wim.Source,"/SWMFile:"+Path.Combine(temp.FullName,"install.swm"),"/FileSize:3800","/CheckIntegrity"})
            command.ArgumentList.Add(arg);
        using var child=Process.Start(command)??throw new IOException("DISM indisponível.");
        await child.WaitForExitAsync();
        ct.ThrowIfCancellationRequested();
        if(child.ExitCode!=0)throw new IOException($"DISM não dividiu o WIM (código {child.ExitCode}).");
        var pieces=temp.GetFiles("*.swm");
        if(pieces.Length<2)throw new IOException("Divisão incompleta.");
        for(int i=1;i<=pieces.Length;i++)
        {
            string name=i==1?"install.swm":$"install{i}.swm";
            var part=pieces.Single(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));
            if(part.Length<208||part.Length>uint.MaxValue||part.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Segmento SWM inválido.");
            using var r=new BinaryReader(part.OpenRead());
            if(Encoding.ASCII.GetString(r.ReadBytes(5))!="MSWIM")throw new IOException("Cabeçalho inválido.");
            r.BaseStream.Position=40;
            if(r.ReadUInt16()!=i||r.ReadUInt16()!=pieces.Length)throw new IOException("Sequência SWM inválida.");
            files.Add(new(@"sources\"+name,part.FullName,part.Length));
        }
        files.Remove(wim);
    }

    internal static async Task<BootPreview> Run(BootInput input,MediaConsent? consent,string response,Func<long> epoch,
        IProgress<Transfer> status,CancellationToken ct)
    {
        if(consent!=null)throw new InvalidOperationException("Gravação física bloqueada até homologação.");
        if(Interlocked.Exchange(ref active,1)!=0)throw new IOException("Outro plano está em andamento.");
        try
        {
            BootStorage.CheckIso(input.Iso);
            var disk=await BootStorage.SourceNumber(input.Iso);
            var usb=await Match(input.Usb);
            if(usb.Block(disk) is string error)throw new IOException(error);
            MediaFiles.Empty(usb.Volume);
            using var locked=MediaFile.Reader(input.Iso);
            string digest=await MediaFiles.Hash(locked,status,ct);
            if(!digest.Equals(input.Expected,StringComparison.OrdinalIgnoreCase))
                throw new IOException($"SHA-256 calculado · {digest}\nInforme a soma oficial correspondente à ISO. O hash sozinho não comprova origem.");
#if RUFUS_LAB || RUFUS_PINNED
            status.Report(new("Rufus · conferindo EFI, XML preexistente e hashes",0,0,0));
            var read=await RufusProbe.Inspect(input.Iso,ct);
            read.CheckPlan(digest,input.Xml);
#endif
            status.Report(new("Analisando índices e estrutura EFI",0,0,0));
            var images=await SetupMedia.Scan(input.Iso);
            if(images.Length==0||images.Any(x=>x.Architecture is not ("amd64" or "x64" or "9") || x.Release=="desconhecido" || x.CatalogPreview ||
                !x.Name.StartsWith("Windows "+x.Release.Split(' ')[0]+" ",StringComparison.OrdinalIgnoreCase)))
                throw new IOException("A imagem deve conter apenas edições Windows 10 ou 11 x64 reconhecidas.");
            if(input.Image!=null&&!images.Contains(input.Image))throw new IOException("O índice do projeto não corresponde à ISO.");
            ct.ThrowIfCancellationRequested();
            return await BootStorage.WithIso(input.Iso,async root=>{
                var files=MediaFiles.Scan(root,ct);
                var wim=files.SingleOrDefault(MediaFiles.Split);
                if(input.Xml!=null)files.Add(MediaFile.FromText("autounattend.xml",input.Xml));
                if(input.Script.Length!=0)files.Add(MediaFile.FromText(Provisioning.Relative,input.Script));
                var options=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input.Mode+"\0"+input.Xml+"\0"+input.Script)));
                var plan=new MediaPlan(usb,disk,input.Iso,digest,options,MediaFiles.Required(files),files.Count,input.Epoch);
                plan.Check();
                if(epoch()!=input.Epoch)throw new IOException("Topologia alterada.");
                var preview=new BootPreview(plan,wim!=null,string.Join("\n",images.Select(x=>x.ToString()))+
                    $"\nUEFI x64 · {usb.Scheme} existente · FAT32 · {(wim==null?"cópia direta":"divisão DISM em SWM")}"+
                    $"\n{files.Count} arquivos antes da divisão · reserva {plan.Bytes/1073741824d:N2} GiB · modo {input.Mode}\nSHA-256 · {digest}");
                if(consent==null)return preview;
                consent.Consume(plan,response);
                DirectoryInfo? temp=null;
                try
                {
                    if(wim!=null)
                    {
                        status.Report(new("Dividindo WIM · aguarde o DISM para cancelar",0,0,0));
                        if(new DriveInfo(Path.GetPathRoot(Path.GetTempPath())!).DriveType!=DriveType.Fixed)
                            throw new IOException("Pasta temporária deve ficar em disco fixo.");
                        temp=Directory.CreateTempSubdirectory("NexusSWM-");
                        await SplitWim(wim,files,temp,ct);
                        if(MediaFiles.Required(files)>usb.Free)throw new IOException("Partes SWM maiores que o espaço disponível.");
                    }
                    await Match(usb);
                    using var handle=CreateFile(usb.Volume,0x80,3,0,3,0x02000000,0);
                    if(handle.IsInvalid||!GetFileInformationByHandle(handle,out var initial))throw new IOException("Não foi possível fixar a raiz do USB.");
                    var name=new StringBuilder(128);
                    void Guard()
                    {
                        ct.ThrowIfCancellationRequested();
                        if(epoch()!=input.Epoch||!GetFileInformationByHandle(handle,out var live)||initial.Serial!=live.Serial||
                            !GetVolumeNameForVolumeMountPoint(usb.Letter+@":\",name,128)||
                            !name.ToString().Equals(usb.Volume,StringComparison.OrdinalIgnoreCase))
                            throw new IOException("O dispositivo ou a letra mudou. Não use a mídia incompleta.");
                    }
                    await MediaFiles.Copy(usb.Volume,files,Guard,status,ct);
                    var after=(await BootStorage.Discover()).SingleOrDefault(x=>x.Volume==usb.Volume);
                    if(after==null||(after with{Free=usb.Free})!=usb)throw new IOException("Topologia final não confirmada.");
                    Guard();
                    return preview;
                }
                finally {temp?.Delete(true);}
            });
        }
        finally{Volatile.Write(ref active,0);}
    }
}
