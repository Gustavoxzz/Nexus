using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace ResetExplode;

internal record BoostTarget(int Id, long Born, string Path, int Session, long Bytes)
{
    public override string ToString() => $"{System.IO.Path.GetFileName(Path)} · PID {Id} · {Bytes / 1048576:N0} MiB";
}

internal record RamSample(long Total, long Free, long? Cache, long? Commit)
{
    public double Percent => Total > 0 ? 100d * (Total - Free) / Total : double.NaN;
    public static string Mb(long? bytes) => bytes is long b ? $"{b / 1048576d:N1} MiB" : "indisponível";
    public override string ToString() => Total <= 0 ? "RAM indisponível" :
        $"Uso {Percent:N1}% · {Mb(Total-Free)} de {Mb(Total)} · disponível {Mb(Free)}\nCache do sistema {Mb(Cache)} · comprometida {Mb(Commit)}";
}

internal static class BoostMemory
{
    [StructLayout(LayoutKind.Sequential)]
    struct Performance
    {
        public uint Size;
        public nuint Commit, Limit, Peak, Total, Available, Cache, Kernel, Paged, NonPaged, Page;
        public uint Handles, Processes, Threads;
    }

    [DllImport("kernel32")] static extern bool K32GetPerformanceInfo(out Performance info, uint size);
    [DllImport("kernel32", SetLastError=true)] static extern bool K32EmptyWorkingSet(SafeProcessHandle handle);
    [DllImport("kernel32", SetLastError=true)] static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, int id);
    [DllImport("kernel32")] static extern bool IsProcessCritical(SafeProcessHandle handle, out bool critical);
    [DllImport("advapi32")] static extern bool OpenProcessToken(SafeProcessHandle handle, uint access, out SafeAccessTokenHandle token);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
    [DllImport("kernel32")] static extern bool GetProcessTimes(SafeProcessHandle handle, out long created, out long end, out long kernel, out long user);

    public static RamSample Read()
    {
        var (total, free) = Optimizer.MemoryStatus();
        var ok = K32GetPerformanceInfo(out var p, (uint)Marshal.SizeOf<Performance>()) && p.Page > 0;
        return new(total,free,ok ? (long)(p.Cache*p.Page) : null,ok ? (long)(p.Commit*p.Page) : null);
    }

    // Keep the entire browser family out of scope if a window is active.
    static readonly string[] Known = [
        @"Microsoft\Edge\Application\msedge.exe", @"Google\Chrome\Application\chrome.exe",
        @"Mozilla Firefox\firefox.exe", @"Microsoft OneDrive\OneDrive.exe",
        @"Dropbox\Client\Dropbox.exe", @"VideoLAN\VLC\vlc.exe", @"Notepad++\notepad++.exe"
    ];
    internal static bool Allowed(string path, int id, int session, int mine, int front, bool critical) =>
        !critical && id > 4 && front > 0 && id != front && id != Environment.ProcessId &&
        session > 0 && session == mine &&
        new[]{Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86}
            .Select(Environment.GetFolderPath).Where(Path.IsPathFullyQualified)
            .Any(dir => Known.Any(relative => Path.Combine(dir,relative).Equals(path,StringComparison.OrdinalIgnoreCase)));

    static BoostTarget Inspect(Process p, SafeProcessHandle h, int session)
    {
        if (h.IsInvalid || !IsProcessCritical(h,out var critical) ||
            !GetProcessTimes(h,out var born,out _,out _,out _) ||
            GetWindowThreadProcessId(GetForegroundWindow(),out var front)==0 ||
            !OpenProcessToken(h,8,out var token)) throw new UnauthorizedAccessException();
        using (token)
        using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
        using (var me = WindowsIdentity.GetCurrent())
        using (var active = Process.GetProcessById(front))
        {
            if (owner.User == null || me.User == null || !owner.User.Equals(me.User) ||
                active.ProcessName.Equals(p.ProcessName,StringComparison.OrdinalIgnoreCase) ||
                p.MainWindowHandle == IntPtr.Zero || p.StartTime.ToFileTime()!=born ||
                p.MainModule?.FileName is not string path ||
                !Allowed(path,p.Id,p.SessionId,session,front,critical))
                throw new UnauthorizedAccessException();
            return new(p.Id,born,path,session,p.WorkingSet64);
        }
    }

    public static IEnumerable<BoostTarget> List()
    {
        using var self = Process.GetCurrentProcess();
        foreach (var relative in Known)
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(relative)))
        using(p)
        {
            BoostTarget target;
            try
            {
                using var h = OpenProcess(0x400,false,p.Id);
                target = Inspect(p,h,self.SessionId);
            }
            catch { continue; }
            yield return target;
        }
    }

    internal static long CheckedTrim(BoostTarget expected, BoostTarget current, Func<long> trim)
    {
        if ((current with { Bytes = expected.Bytes }) != expected) throw new UnauthorizedAccessException();
        return current.Bytes - trim();
    }

    public static long Trim(BoostTarget target)
    {
        if (SensorMonitor.IsElevated) throw new InvalidOperationException("Use a sessão comum para otimizar RAM.");
        using var me = Process.GetCurrentProcess();
        using var p = Process.GetProcessById(target.Id);
        using var h = OpenProcess(0x400 | 0x100,false,target.Id);
        return CheckedTrim(target, Inspect(p,h,me.SessionId), () => {
            if (!K32EmptyWorkingSet(h)) throw new Win32Exception(Marshal.GetLastWin32Error());
            p.Refresh();
            return p.WorkingSet64;
        });
    }

    [DllImport("kernel32")] static extern uint GetPriorityClass(SafeProcessHandle process);
    [DllImport("kernel32")] static extern bool SetPriorityClass(SafeProcessHandle process,uint priority);

    // The journal stores only PID, creation time and direction. Never replay a
    // pending change into another process after PID reuse.
    internal static string PriorityKey(int pid,long born,bool game)=>$"Prioridade/{pid}/{born}/{(game?"jogo":"fundo")}";
    internal static string Priority(string key,string? set=null,BoostTarget? background=null,string? gamePath=null)
    {
        var fields=key.Split('/');
        int pid=int.Parse(fields[1]);
        long born=long.Parse(fields[2]);
        bool game=fields[3]=="jogo";
        using var self=Process.GetCurrentProcess();
        using var h=OpenProcess(set==null?0x400u:0x600u,false,pid);
        if(h.IsInvalid)
        {
            if(Marshal.GetLastWin32Error()==87) return "Ended";
            throw new UnauthorizedAccessException("Processo inacessível");
        }
        if(!GetProcessTimes(h,out var stamp,out var exit,out _,out _)) throw new UnauthorizedAccessException();
        if(stamp!=born || exit!=0) return "Ended";
        using var p=Process.GetProcessById(pid);
        if(pid<=4 || pid==self.Id || p.SessionId!=self.SessionId || self.SessionId==0 ||
           !IsProcessCritical(h,out bool critical) || critical || !OpenProcessToken(h,8,out var token))
            throw new UnauthorizedAccessException();
        using(token)
        using(var owner=new WindowsIdentity(token.DangerousGetHandle()))
        using(var me=WindowsIdentity.GetCurrent())
            if(owner.User==null || me.User==null || !owner.User.Equals(me.User)) throw new UnauthorizedAccessException();
        if(set!=null)
        {
            var desired=set switch {
                "Normal"=>32u, "AboveNormal" when game=>0x8000u, "BelowNormal" when !game=>0x4000u,
                _=>throw new InvalidOperationException("Prioridade fora dos limites")
            };
            if(desired!=32)
            {
                if(SensorMonitor.IsElevated || GetPriorityClass(h)!=32) throw new InvalidOperationException("Requer sessão comum e prioridade normal.");
                if(game)
                {
                    if(p.MainWindowHandle==0 || gamePath==null || !gamePath.Equals(p.MainModule?.FileName,StringComparison.OrdinalIgnoreCase) ||
                       !gamePath.Contains(@"\steamapps\common\",StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Prioridade disponível apenas para janela de jogo verificada na biblioteca Steam.");
                }
                else if(background==null || (Inspect(p,h,self.SessionId) with { Bytes=background.Bytes })!=background)
                    throw new InvalidOperationException("Aplicativo de fundo mudou");
            }
            else if(GetPriorityClass(h)!=(game?0x8000u:0x4000u)) throw new InvalidOperationException("Prioridade alterada externamente");
            if(!SetPriorityClass(h,desired)) throw new UnauthorizedAccessException();
        }
        return GetPriorityClass(h) switch {
            32=>"Normal",0x8000=>"AboveNormal",0x4000=>"BelowNormal",
            _=>throw new InvalidOperationException("Prioridade não gerenciada")
        };
    }
}
