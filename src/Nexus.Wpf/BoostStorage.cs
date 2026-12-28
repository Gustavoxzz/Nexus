using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ResetExplode;

internal record CleanArea(string Name, string Root, string[] Extensions, bool Recursive = false)
{
    public static CleanArea[] Catalog()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return [
            new("Temporários do usuário",Path.Combine(local,"Temp"),[".tmp",".temp"]),
            new("Temporários do Windows",Path.Combine(windows,"Temp"),[".tmp",".temp"]),
            new("Logs temporários",Path.Combine(local,"Temp"),[".log"]),
            new("Shaders DirectX",Path.Combine(local,"D3DSCache"),[".bin",".cache",".toc"],true),
            new("Shaders NVIDIA",Path.Combine(local,@"NVIDIA\DXCache"),[".bin",".toc",".nvph"],true),
            new("Shaders AMD",Path.Combine(local,@"AMD\DxCache"),[".bin",".cache"],true),
            new("Relatórios de erros",Path.Combine(local,@"Microsoft\Windows\WER\ReportArchive"),[".wer",".mdmp",".hdmp"],true),
            new("Cache de código do Teams",Path.Combine(local,@"Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams\EBWebView\Default\Code Cache\js"),[""],true),
            new("Cache JS do Chrome",Path.Combine(local,@"Google\Chrome\User Data\Default\Code Cache\js"),[""],true),
            new("Cache JS do Edge",Path.Combine(local,@"Microsoft\Edge\User Data\Default\Code Cache\js"),[""],true)
        ];
    }
}

internal record CleanItem(CleanArea Area,string File,long Size,long Modified,ulong Key,uint Volume);
internal class CleanReport
{
    public List<CleanItem> Items { get; } = [];
    public List<string> Skips { get; } = [];
    public int Ignored;
    public bool Cancelled;
    public long Bytes => Items.Sum(x=>x.Size);
    public void Skip(string path,string reason)
    {
        Ignored++;
        if (Skips.Count < 200) Skips.Add($"{path} · {reason}");
    }
}

internal static class BoostStorage
{
    [StructLayout(LayoutKind.Sequential)]
    struct FileInfoWin
    {
        public FileAttributes Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Created, Access, Modified;
        public uint Serial, High, Low, Links, IdHigh, IdLow;
    }
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string name,uint rights,uint share,nint security,uint mode,uint flags,nint template);
    [DllImport("kernel32")] static extern bool GetFileInformationByHandle(SafeFileHandle handle,out FileInfoWin info);
    [DllImport("kernel32")] static extern bool SetFileInformationByHandle(SafeFileHandle handle,int kind,ref byte delete,uint size);

    static bool Safe(FileInfoWin f) => (f.Attributes & (FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Offline)) == 0;
    static ulong Join(uint hi,uint lo) => ((ulong)hi<<32)|lo;

    // Hold each ancestor without FILE_SHARE_DELETE until the leaf handle closes.
    static void Locked(string directory,Action work)
    {
        var dir = new DirectoryInfo(directory);
        if (dir.Parent == null)
        {
            if (new DriveInfo(dir.FullName).DriveType != DriveType.Fixed) throw new IOException("Volume não local");
            work();
            return;
        }
        Locked(dir.Parent.FullName,()=>{
            using var h = CreateFileW(dir.FullName,0x80,3,0,3,0x02200000,0);
            if (h.IsInvalid || !GetFileInformationByHandle(h,out var f) || !Safe(f) || !f.Attributes.HasFlag(FileAttributes.Directory))
                throw new IOException("Diretório ausente, protegido ou redirecionado");
            work();
        });
    }

    internal static bool Eligible(CleanArea area,string file)
    {
        if (!Path.IsPathFullyQualified(area.Root) || !Path.IsPathFullyQualified(file)) return false;
        var relative=Path.GetRelativePath(area.Root,file);
        if (relative.StartsWith('.') || relative.Contains(':') || Path.IsPathRooted(relative) ||
            (!area.Recursive && relative.Contains('\\'))) return false;
        var name = Path.GetFileName(file);
        if (name.StartsWith("msi",StringComparison.OrdinalIgnoreCase) ||
            name.Contains("setup",StringComparison.OrdinalIgnoreCase) || name.Contains("install",StringComparison.OrdinalIgnoreCase)) return false;
        if (area.Extensions.Contains("")) return System.Text.RegularExpressions.Regex.IsMatch(name,@"\A[0-9a-fA-F]{16}_[01]\z");
        return area.Extensions.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase);
    }

    static CleanItem Examine(CleanArea area,string path,DateTime cutoff,CleanItem? original=null)
    {
        if (!Eligible(area,path)) throw new IOException("Fora da seleção");
        using var h=CreateFileW(path,original==null?0x80000000u:0x80010000u,0,0,3,0x00200000,0);
        if (h.IsInvalid || !GetFileInformationByHandle(h,out var f) || !Safe(f) || f.Links!=1 ||
            (f.Attributes & (FileAttributes.Directory|FileAttributes.ReadOnly))!=0)
            throw new IOException("Em uso, protegido ou ligado");
        long modified=(long)Join((uint)f.Modified.dwHighDateTime,(uint)f.Modified.dwLowDateTime);
        if (modified>=cutoff.ToFileTimeUtc() || (long)Join((uint)f.Created.dwHighDateTime,(uint)f.Created.dwLowDateTime)>=cutoff.ToFileTimeUtc())
            throw new IOException("Recente");
        var item = new CleanItem(area,path,(long)Join(f.High,f.Low),modified,Join(f.IdHigh,f.IdLow),f.Serial);
        if (original!=null)
        {
            if (original!=item) throw new IOException("Alterado após análise");
            byte remove=1;
            if (!SetFileInformationByHandle(h,4,ref remove,1)) throw new IOException("Exclusão recusada");
        }
        return item;
    }

    public static CleanReport Scan(IEnumerable<CleanArea> areas,DateTime cutoff,CancellationToken ct,IProgress<int>? progress=null)
    {
        var report=new CleanReport();
        int visited=0;
        void Walk(CleanArea area,string dir,int depth)
        {
            if (depth>6 || ct.IsCancellationRequested || visited>=50000) return;
            try
            {
                Locked(dir,()=>{
                    foreach(var path in Directory.EnumerateFileSystemEntries(dir))
                    {
                        if (ct.IsCancellationRequested || visited>=50000) break;
                        if (++visited%128==0) progress?.Report(visited);
                        try
                        {
                            if (area.Recursive && Directory.Exists(path)) Walk(area,path,depth+1);
                            else if (Eligible(area,path)) report.Items.Add(Examine(area,path,cutoff));
                        }
                        catch(Exception e) { report.Skip(path,e.Message); }
                    }
                });
            }
            catch(Exception e) { report.Skip(dir,e.Message); }
        }
        foreach(var area in areas) Walk(area,area.Root,0);
        if (visited>=50000) report.Skip("Limite","50 mil entradas");
        report.Cancelled=ct.IsCancellationRequested;
        return report;
    }

    public static CleanReport Remove(IReadOnlyList<CleanItem> items,DateTime cutoff,CancellationToken ct,IProgress<int>? progress=null)
    {
        var report=new CleanReport();
        foreach(var item in items)
        {
            if (ct.IsCancellationRequested) { report.Cancelled=true; break; }
            try
            {
                Locked(Path.GetDirectoryName(item.File)!,()=>report.Items.Add(Examine(item.Area,item.File,cutoff,item)));
            }
            catch(Exception e) { report.Skip(item.File,e.Message); }
            if((report.Items.Count+report.Ignored)%Math.Max(1,items.Count/100)==0 || report.Items.Count+report.Ignored==items.Count)
                progress?.Report(report.Items.Count+report.Ignored);
        }
        return report;
    }
}
