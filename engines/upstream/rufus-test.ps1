# Read-only checks of our own build on a disposable GitHub-hosted Windows runner.
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or !$IsWindows) {throw 'Hosted Windows only'}
$src=$env:NEXUS_NATIVE_BUILD
$exe=(Resolve-Path artifacts/engines/Rufus/rufus.exe).Path
$bytes=[IO.File]::ReadAllBytes($exe)
if([BitConverter]::ToUInt16($bytes, [BitConverter]::ToInt32($bytes,60)+4) -ne 0x8664){throw 'Wrong PE machine'}
$vi=[Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if ("$($vi.FileMajorPart).$($vi.FileMinorPart).$($vi.FileBuildPart)" -ne '4.16.2445'){throw 'Wrong PE version'}
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class NativeInspection {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr LoadLibraryEx(string path,IntPtr file,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindResource(IntPtr h,IntPtr name,IntPtr type);
    [DllImport("kernel32.dll")] static extern IntPtr LoadResource(IntPtr h,IntPtr info);
    [DllImport("kernel32.dll")] static extern int SizeofResource(IntPtr h,IntPtr info);
    [DllImport("kernel32.dll")] static extern IntPtr LockResource(IntPtr data);
    [DllImport("kernel32.dll")] public static extern bool FreeLibrary(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetDlgItem(IntPtr w,int id);
    [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr w);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr w,uint msg,IntPtr a,IntPtr b,uint flags,uint timeout,out IntPtr value);
    public static int Count(IntPtr w) {
        IntPtr n;
        if(w==IntPtr.Zero || SendMessageTimeout(w,0x146,IntPtr.Zero,IntPtr.Zero,2,2000,out n)==IntPtr.Zero) throw new Exception("CB_GETCOUNT");
        return n.ToInt32();
    }
    public static byte[] Read(IntPtr h,int id) {
        var entry=FindResource(h,(IntPtr)id,(IntPtr)10);
        var size=SizeofResource(h,entry);
        if(entry==IntPtr.Zero) throw new Exception("Missing RCDATA "+id);
        if(size==0) return Array.Empty<byte>();
        var buffer=new byte[size];
        Marshal.Copy(LockResource(LoadResource(h,entry)),buffer,0,size);
        return buffer;
    }
}
'@
$index=@{}
foreach($line in Get-Content "$src/src/resource.h"){
    if($line -match '^#define\s+(\w+)\s+(\d+)\s*$'){$index[$Matches[1]]=[int]$Matches[2]}
}
$module=[NativeInspection]::LoadLibraryEx($exe,0,2)
if (!$module){throw 'LoadLibraryEx as data failed'}
try {
    $seen=@{}
    $empty=0
    foreach($line in Get-Content "$src/src/rufus.rc") {
        if($line -notmatch '^(\w+)\s+RCDATA\s+"([^"]+)"'){continue}
        $key=$Matches[1]; $path=$Matches[2]
        # MS resource compiler omits precisely these zero-length files in the official tree.
        if ($key -in 'IDR_DBX_IA64','IDR_DBX_RISCV64','IDR_DBX_LOONGARCH64') {
            if ((Get-Item -LiteralPath "$src/src/$path").Length -ne 0) {throw "Review changed DBX $key"}
            $empty++
            continue
        }
        $embedded=[NativeInspection]::Read($module,$index[$key])
        $actual=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($embedded))
        if((Get-FileHash -LiteralPath "$src/src/$path").Hash -ne $actual){throw "RCDATA differs: $key"}
        $seen[$key]=$actual
    }
    foreach ($key in 'IDR_LC_RUFUS_LOC','IDR_UEFI_NTFS','IDR_SETUP_X64','IDR_DBX_X64','IDR_FD_KERNEL_SYS','IDR_GR_GRUB2_CORE_IMG') {
        if(!$seen[$key]){throw "Resource not checked: $key"}
    }
    if ($seen.Count -ne 68 -or $empty -ne 3) {throw 'Unexpected RCDATA manifest'}
    Write-Host "PASS $($seen.Count) original RCDATA entries compared byte-for-byte by SHA256. $empty source DBX files empty."
} finally {[void][NativeInspection]::FreeLibrary($module)}
# Every explicitly linked Windows SDK library should resolve on this runner, including delay-load dependencies.
[xml]$project=Get-Content "$src/.vs/rufus.vcxproj" -Raw
$libs=@($project.Project.ItemDefinitionGroup.Link.AdditionalDependencies | ForEach-Object { $_ -split ';' } |
    Where-Object { $_ -match '^\w+\.lib$' } | Sort-Object -Unique)
if ($libs.Count -lt 10) {throw 'Could not read Windows SDK dependencies'}
foreach($lib in $libs){
    $dll=[IO.Path]::ChangeExtension($lib,'dll')
    if (!(Test-Path -LiteralPath "$env:SystemRoot/System32/$dll")){throw "Missing dependency $dll"}
}
Write-Host "PASS $($libs.Count) Windows SDK libraries present: $libs"
# No clicks or key events. Never pass a target or a write command.
$folder=Split-Path $exe
Set-Content -LiteralPath "$folder/rufus.ini" -Value 'UpdateCheckInterval = -1' -Encoding ascii -NoNewline
function Test-RufusDiscovery([int]$expected) {
$p=Start-Process -FilePath $exe -ArgumentList '-g' -WorkingDirectory $folder -PassThru
try {
    $deadline=[datetime]::UtcNow.AddSeconds(75)
    do {
        Start-Sleep -Milliseconds 500
        $p.Refresh()
        if ($p.HasExited){throw "Rufus exited at startup: $($p.ExitCode)"}
        $main=$p.MainWindowHandle
        $device=[NativeInspection]::GetDlgItem($main,$index.IDC_DEVICE)
        $start=[NativeInspection]::GetDlgItem($main,$index.IDC_START)
        $boot=[NativeInspection]::GetDlgItem($main,$index.IDC_BOOT_SELECTION)
    } until ((@($main,$device,$start,$boot) -notcontains [IntPtr]::Zero -and $p.Responding) -or [datetime]::UtcNow -gt $deadline)
    if(@($main,$device,$boot,$start) -contains [IntPtr]::Zero -or !$p.Responding){throw "Rufus unavailable. main=$main device=$device boot=$boot start=$start responding=$($p.Responding) title=$($p.MainWindowTitle)"}
    $count=[NativeInspection]::Count($device)
    $modes=[NativeInspection]::Count($boot)
    $enabled=[NativeInspection]::IsWindowEnabled($start)
    Write-Host "Rufus original x64 responsive. Devices=$count BootModes=$modes StartEnabled=$enabled"
    if ($count -ne $expected -or $modes -lt 4 -or ($count -eq 0 -and $enabled)) {throw 'Unexpected discovery or safety state'}
    if(!$p.CloseMainWindow() -or !$p.WaitForExit(15000)){throw 'Rufus did not exit normally'}
    Write-Host "PASS original Rufus started, device list inspected, closed, exit=$($p.ExitCode)"
} finally {
    if(!$p.HasExited){$p.Kill()}
    $p.Dispose()
}

}
# Compare no media vs one disposable, empty, unpartitioned VHDX. Never start a media operation.
Test-RufusDiscovery 0
$dir = New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
$file = Join-Path $dir.FullName 'blank.vhdx'
if ($file -notmatch '^[A-Za-z]:\\[A-Za-z0-9_. \\-]+$' -or (Test-Path -LiteralPath $file)) { throw 'Unexpected VHD path' }
$script = Join-Path $dir.FullName 'fixture.txt'
@("create vdisk file=`"$file`" maximum=512 type=expandable","select vdisk file=`"$file`"", 'attach vdisk', 'exit') | Set-Content -Encoding ascii $script
try {
    & "$env:SystemRoot/System32/diskpart.exe" /s $script
    if ($LASTEXITCODE) { throw 'VHD attach failed' }
    $image = Get-DiskImage -ImagePath $file
    $disk = @($image | Get-Disk)
    if (!$image.Attached -or $image.ImagePath -ne $file -or $disk.Count -ne 1 -or
        [string]$disk[0].BusType -ne 'File Backed Virtual' -or $disk[0].Size -ne 512MB -or $disk[0].IsBoot -ne $false -or
        $disk[0].IsSystem -ne $false -or $disk[0].PartitionStyle -ne 'RAW') { throw 'Disposable identity not confirmed' }
    Test-RufusDiscovery 1
    if (($image | Get-Disk).PartitionStyle -ne 'RAW') { throw 'Unexpected change to blank VHDX' }
} finally {
    if (Test-Path -LiteralPath $file) { Dismount-DiskImage -ImagePath $file -ErrorAction SilentlyContinue | Out-Null }
}
