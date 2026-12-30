using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal static class BootStorage
{
    // Fixed read-only queries. No disk or program identifier is accepted as script text.
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]
    static extern uint GetDriveTypeW(string root);
    const string Inventory="""
    $page=@(Get-CimInstance Win32_PageFileUsage | ForEach-Object { $_.Name.Substring(0,1) })
    $dump=Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl'
    $targets=@($dump.DumpFile,$dump.MinidumpDir,$dump.DedicatedDumpFile) | Where-Object {$_} | ForEach-Object {[Environment]::ExpandEnvironmentVariables($_)}
    $disks=@(Get-Disk)
    $list=foreach($disk in $disks){
      if($disk.BusType -ne 'USB'){ continue }
      $parts=@(Get-Partition -DiskNumber $disk.Number)
      $desc=@($parts | ForEach-Object { "$($_.PartitionNumber) $($_.Type) $($_.DriveLetter) $($_.Size) B" }) -join ' / '
      $part=$parts | Select-Object -First 1
      $letter=([string]$part.DriveLetter).Trim([char]0)
      $volume=$null
      if($letter -match '^[A-Z]$'){ $volume=Get-Volume -DriveLetter $letter }
      $unique=@($disks|Where-Object {$_.UniqueId -eq $disk.UniqueId}).Count -eq 1
      $ok=$parts.Count -eq 1 -and $part.IsSystem -eq $false -and $part.IsBoot -eq $false -and $part.IsHidden -eq $false -and
        $part.IsReadOnly -eq $false -and (($disk.PartitionStyle -eq 'GPT' -and $part.GptType -eq '{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}') -or
        ($disk.PartitionStyle -eq 'MBR' -and $part.MbrType -in 11,12))
      $crash=@($targets | Where-Object { $_ -notmatch '^[A-Za-z]:\\' -or $_.StartsWith($letter+':',[StringComparison]::OrdinalIgnoreCase) }).Count -gt 0
      [pscustomobject]@{Number=[int]$disk.Number; Model=("$($disk.Manufacturer) $($disk.FriendlyName)").Trim()
        Serial=([string]$disk.SerialNumber).Trim(); Unique=[string]$disk.UniqueId; Device=[string]$disk.Path
        Size=[long]$disk.Size; LogicalSectorSize=[int]$disk.LogicalSectorSize; Bus=[string]$disk.BusType; Scheme=[string]$disk.PartitionStyle
        Partitions=$desc; Volume=[string]$volume.Path; Letter=$letter; Format=[string]$volume.FileSystem
        Free=[long]$volume.SizeRemaining; Capacity=[long]$volume.Size; Removable=($volume.DriveType -eq 'Removable')
        SystemDisk=($disk.IsSystem -ne $false -or $disk.IsBootFromDisk -eq $true); Boot=($disk.IsBoot -ne $false)
        Page=($letter -in $page); Dump=$crash; Essential=(!$ok)
        Healthy=($unique -and $disk.IsOffline -eq $false -and $disk.IsReadOnly -eq $false -and
          $disk.HealthStatus -eq 'Healthy' -and $volume.HealthStatus -eq 'Healthy' -and $disk.NumberOfPartitions -eq 1)}
    }
    ConvertTo-Json -InputObject @($list) -Compress
    """;
    const string Mount="""
    if ((Get-DiskImage -ImagePath $env:NEXUS_ISO).Attached){throw 'already mounted'}
    $d=Mount-DiskImage -StorageType ISO -ImagePath $env:NEXUS_ISO -Access ReadOnly -NoDriveLetter -PassThru
    try {
      $v=@($d|Get-Volume)
      if ($v.Count -ne 1 -or !$v[0].Path){throw 'ambiguous'}
      $v[0].Path
    } catch { Dismount-DiskImage -ImagePath $env:NEXUS_ISO | Out-Null; throw }
    """;
    const string Dismount="""
    if((Get-DiskImage -ImagePath $env:NEXUS_ISO | Get-Volume).Path -ne $env:NEXUS_ROOT){throw 'identity'}
    Dismount-DiskImage -ImagePath $env:NEXUS_ISO | Out-Null
    """;
    const string Source="""
    $p=@(Get-Partition -DriveLetter ($env:NEXUS_ISO.Substring(0,1)))
    if($p.Count -ne 1){throw 'source'}
    $p[0].DiskNumber
    """;
    static async Task<string> Query(string script,string iso="",string root="")
    {
        var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8
        };
        start.Environment["NEXUS_ISO"]=iso;
        start.Environment["NEXUS_ROOT"]=root;
        foreach(var arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-Command",
            "$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false);$env:PSModulePath=\"$PSHOME\\Modules\";"+script})
            start.ArgumentList.Add(arg);
        using var process=Process.Start(start)??throw new IOException("Windows Storage indisponível.");
        var text=process.StandardOutput.ReadToEndAsync();
        var errors=process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().ConfigureAwait(false);
        await errors.ConfigureAwait(false);
        if(process.ExitCode!=0)throw new IOException(script==Dismount?"Falha ao desmontar a ISO. Confira no Explorador.":
            script==Mount?"Não foi possível montar a ISO para leitura. Confira se já está montada.":"Não foi possível confirmar a topologia no Windows Storage.");
        return (await text.ConfigureAwait(false)).Trim();
    }
    internal static async Task<UsbTarget[]> Discover()=>JsonSerializer.Deserialize<UsbTarget[]>(await Query(Inventory))??throw new IOException("Inventário inválido.");
    internal static async Task<int> SourceNumber(string path)=>int.Parse(await Query(Source,path));
    internal static void CheckIso(string path)
    {
        if(!Regex.IsMatch(path,@"\A[A-Za-z]:\\")||!path.EndsWith(".iso",StringComparison.OrdinalIgnoreCase)||
            path[2..].Contains(':')||new DriveInfo(path[..3]).DriveType!=DriveType.Fixed||!File.Exists(path))throw new IOException("Use ISO em disco local fixo.");
        for(string? item=path;item!=null;item=Path.GetDirectoryName(item))
            if(File.GetAttributes(item).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("A origem contém redirecionamentos.");
    }
    internal static async Task<T> WithIso<T>(string path,Func<string,Task<T>> action)
    {
        CheckIso(path);
        var root=await Query(Mount,path);
        try
        {
            if(!Regex.IsMatch(root,@"\A\\\\\?\\Volume\{[0-9a-fA-F-]{36}\}\\\z")||GetDriveTypeW(root)!=5)
                throw new IOException("Volume de ISO não confirmado.");
            return await action(root);
        }
        finally { await Query(Dismount,path,root); }
    }
}
