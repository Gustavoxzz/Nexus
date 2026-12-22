using System.Runtime.InteropServices;
using Nexus.Core;

namespace Nexus.Platform;
public sealed class SystemInventory : IHardwareInventory
{
    private (ulong Idle, ulong Total)? _previous;
    private readonly SemaphoreSlim _gate = new(1, 1);
    public async Task<Snapshot> CollectAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return await CollectCoreAsync(cancellationToken); }
        finally { _gate.Release(); }
    }
    private async Task<Snapshot> CollectCoreAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var at = DateTimeOffset.UtcNow;
        ulong? total = null, available = null;
        double? cpu = null;
        string memoryStatus = "Indisponível", cpuStatus = "Indisponível";
        string memorySource = OperatingSystem.IsWindows() ? "GlobalMemoryStatusEx" : "/proc/meminfo";
        string cpuSource = OperatingSystem.IsWindows() ? "GetSystemTimes" : "/proc/stat";
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var m = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
                if (GlobalMemoryStatusEx(ref m)) { total = m.TotalPhys; available = m.AvailPhys; }
            }
            else if (OperatingSystem.IsLinux())
            {
                var lines = await File.ReadAllLinesAsync("/proc/meminfo", cancellationToken);
                total = ParseMemory(lines, "MemTotal:"); available = ParseMemory(lines, "MemAvailable:");
            }
            if (total.HasValue && available.HasValue)
            {
                if (IsValidMemory(total.Value, available.Value)) memoryStatus = "Disponível";
                else { total = null; available = null; memoryStatus = "Leitura inválida"; }
            }
        }
        catch (UnauthorizedAccessException) { memoryStatus = "Sem permissão"; }
        catch (IOException) { memoryStatus = "Falha de leitura"; }
        try
        {
            (ulong Idle, ulong Total)? current = null;
            if (OperatingSystem.IsWindows() && GetSystemTimes(out var idle, out var kernel, out var user))
                current = (idle, checked(kernel + user));
            else if (OperatingSystem.IsLinux())
                current = ParseCpu(await File.ReadAllTextAsync("/proc/stat", cancellationToken));
            if (current is { } now)
            {
                if (_previous is { } prev)
                {
                    cpu = CalculateCpuPercent(prev, now);
                    cpuStatus = cpu.HasValue ? "Disponível" : "Leitura inválida";
                }
                else cpuStatus = "Aguardando segunda amostra";
                _previous = now;
            }
        }
        catch (UnauthorizedAccessException) { cpuStatus = "Sem permissão"; }
        catch (IOException) { cpuStatus = "Falha de leitura"; }
        catch (OverflowException) { cpuStatus = "Leitura inválida"; }
        string os = OperatingSystem.IsWindows() ? $"Windows NT {Environment.OSVersion.Version}" : RuntimeInformation.OSDescription;
        return new(os, RuntimeInformation.OSArchitecture.ToString(), Environment.ProcessorCount,
            new(total, memoryStatus, memorySource, at), new(available, memoryStatus, memorySource, at),
            new(cpu, cpuStatus, cpuSource, at), at);
    }
    public static double? CalculateCpuPercent((ulong Idle, ulong Total) previous, (ulong Idle, ulong Total) current)
    {
        if (current.Total <= previous.Total || current.Idle < previous.Idle) return null;
        ulong elapsed = current.Total - previous.Total, idleElapsed = current.Idle - previous.Idle;
        return idleElapsed <= elapsed ? 100.0 * (elapsed - idleElapsed) / elapsed : null;
    }
    public static bool IsValidMemory(ulong total, ulong available) => total > 0 && available <= total;
    public static ulong? ParseMemory(IEnumerable<string> lines, string key)
    {
        var line = lines.FirstOrDefault(x => x.StartsWith(key, StringComparison.Ordinal));
        if (line is null) return null;
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3 && parts[2] == "kB" && ulong.TryParse(parts[1], out var kb) && kb <= ulong.MaxValue / 1024 ? kb * 1024 : null;
    }
    public static (ulong Idle, ulong Total)? ParseCpu(string text)
    {
        var first = text.Split('\n')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (first.Length < 5 || first[0] != "cpu") return null;
        var values = new List<ulong>();
        foreach (var part in first.Skip(1).Take(8)) { if (!ulong.TryParse(part, out var n)) return null; values.Add(n); }
        try { return (checked(values[3] + (values.Count > 4 ? values[4] : 0)), values.Aggregate(0UL, (a,b) => checked(a+b))); }
        catch (OverflowException) { return null; }
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatus { public uint Length, MemoryLoad; public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual; }
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
}
