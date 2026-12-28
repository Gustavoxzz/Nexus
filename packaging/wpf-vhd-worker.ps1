# Only the new, path-bound VHD on an ephemeral hosted runner. Never select a physical disk by index.
$ErrorActionPreference = 'Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true' -or !$IsWindows) { throw 'Hosted Windows only' }
# Laboratory worker only. No elevation, no network endpoint, no selectable path or existing target.
if ($args.Count -or ![Console]::IsInputRedirected -or ![Console]::IsOutputRedirected) { throw 'Private pipes required' }
$nonce = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
[Console]::WriteLine($nonce)
$approval = [Console]::ReadLine()
if ($approval -cne "create-vhdx:$nonce" -or $null -ne [Console]::ReadLine()) { throw 'Invalid approval' }
$mutex = [Threading.Mutex]::new($false,'Local\Nexus-VHDX-Lab')
if (!$mutex.WaitOne(0)) { throw 'Concurrent worker' }
try {
    $layout='MBR'
$dir = New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
$file = Join-Path $dir.FullName 'scratch.vhdx'
if ($file -notmatch '^[A-Za-z]:\\[A-Za-z0-9_. \\-]+$' -or (Test-Path -LiteralPath $file)) { throw 'Unexpected VHD path' }
$script = Join-Path $dir.FullName 'fixture.txt'
@("create vdisk file=`"$file`" maximum=256 type=expandable","select vdisk file=`"$file`"", 'attach vdisk', 'exit') | Set-Content -Encoding ascii $script
try {
    & "$env:SystemRoot\System32\diskpart.exe" /s $script
    if ($LASTEXITCODE) { throw 'VHD attach failed' }
    $image = Get-DiskImage -ImagePath $file
    $disk = @($image | Get-Disk)
    if (!$image.Attached -or $image.ImagePath -ne $file -or $disk.Count -ne 1 -or
        [string]$disk[0].BusType -ne 'File Backed Virtual' -or $disk[0].Size -ne 256MB -or $disk[0].IsBoot -ne $false -or
        $disk[0].IsSystem -ne $false -or $disk[0].PartitionStyle -ne 'RAW') { throw 'Disposable identity not confirmed' }
    if ((Get-Item -LiteralPath $file).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or
        $dir.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {throw 'Unexpected redirect'}
    $fresh = Get-DiskImage -ImagePath $file | Get-Disk
    if ($fresh.Path -ne $disk[0].Path -or $fresh.Number -ne $disk[0].Number -or $fresh.IsBoot -ne $false -or
        $fresh.IsSystem -ne $false -or $fresh.PartitionStyle -ne 'RAW') {throw 'Identity changed'}
    $part = $fresh | Initialize-Disk -PartitionStyle $layout -PassThru | New-Partition -UseMaximumSize
    if ($part.DiskNumber -ne ($image | Get-Disk).Number) { throw 'VHD changed' }
    $volume = Format-Volume -Partition $part -FileSystem FAT32 -NewFileSystemLabel NexusTest -Confirm:$false
    if ($volume.FileSystem -ne 'FAT32' -or !$volume.Path -or $volume.Size -gt 256MB) { throw 'FAT32 missing' }
    if (($image | Get-Disk).PartitionStyle -ne $layout) { throw 'Layout mismatch' }
    if ($layout -eq 'MBR') {
        $proof = $volume.Path + 'test.txt'
        $outFile = [IO.File]::Open($proof,[IO.FileMode]::CreateNew)
        try { $outFile.WriteByte(42); $outFile.Flush($true) } finally { $outFile.Dispose() }
        if ([IO.File]::ReadAllBytes($proof)[0] -ne 42) { throw 'MBR readback' }
        Write-Host 'MBR FAT32 verified on disposable VHDX'
    }
} finally {
    if ((Test-Path -LiteralPath $file) -and (Get-DiskImage -ImagePath $file).Attached) { Dismount-DiskImage -ImagePath $file | Out-Null }
}
} finally {
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}
