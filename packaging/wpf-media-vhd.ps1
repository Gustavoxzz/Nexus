# The installed-assembly check gets a fresh VHDX on a disposable Windows runner.
# No disk number, path, or pre-existing volume is accepted as input.
$ErrorActionPreference='Stop'
if (!$IsWindows -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true' -or $env:NEXUS_MEDIA_VOLUME) {throw 'Hosted runner only'}
$dir=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
$file=Join-Path $dir.FullName 'media.vhdx'
if ($file -notmatch '^[A-Za-z]:\\[A-Za-z0-9_. \\-]+$' -or (Test-Path -LiteralPath $file)) { throw 'Unexpected VHD path' }
function Confirm-MediaVhd {
    $image=Get-DiskImage -ImagePath $file
    $disks=@($image | Get-Disk)
    if (!$image.Attached -or $image.ImagePath -ne $file -or $disks.Count -ne 1 -or
        [string]$disks[0].BusType -ne 'File Backed Virtual' -or $disks[0].Size -ne 256MB -or
        $disks[0].IsBoot -ne $false -or $disks[0].IsSystem -ne $false) {throw 'Disposable identity not confirmed'}
    return $disks[0]
}
$instructions=Join-Path $dir.FullName 'create.txt'
@("create vdisk file=`"$file`" maximum=256 type=expandable","select vdisk file=`"$file`"", 'attach vdisk', 'exit') | Set-Content -Encoding ascii $instructions
try {
    & "$env:SystemRoot/System32/diskpart.exe" /s $instructions
    if ($LASTEXITCODE) {throw 'VHD creation'}
    $disk=Confirm-MediaVhd
    if ($disk.PartitionStyle -ne 'RAW') {throw 'VHD not empty'}
    $part=$disk | Initialize-Disk -PartitionStyle GPT -PassThru | New-Partition -UseMaximumSize -AssignDriveLetter
    $current=Confirm-MediaVhd
    if ($current.Number -ne $part.DiskNumber -or $current.PartitionStyle -ne 'GPT' -or !$part.DriveLetter) {throw 'VHD changed'}
    $volume=Format-Volume -Partition $part -FileSystem FAT32 -NewFileSystemLabel NXMedia -Confirm:$false
    if ($volume.FileSystem -ne 'FAT32' -or !$volume.DriveLetter -or $volume.Size -gt 256MB -or
        (Get-Partition -DriveLetter $volume.DriveLetter).DiskNumber -ne (Confirm-MediaVhd).Number) {throw 'Unexpected volume'}
    $env:NEXUS_MEDIA_VOLUME="$($volume.DriveLetter):\"
    dotnet run --file "$PSScriptRoot/wpf-installed-engine.cs" -c Release
    if ($LASTEXITCODE) {throw 'Installed engines failed'}
    if ((Get-Partition -DriveLetter $volume.DriveLetter).DiskNumber -ne (Confirm-MediaVhd).Number) {throw 'Volume changed'}
    $outputs=@(Get-ChildItem -LiteralPath $env:NEXUS_MEDIA_VOLUME -Filter 'NexusMedia-*' -Directory)
    if ($outputs.Count -ne 1 -or !(Test-Path -LiteralPath (Join-Path $outputs[0].FullName 'Media/autounattend.xml'))) {throw 'Expected one complete tree'}
    Write-Host 'PASS installed assembly on path-bound GPT FAT32 VHDX'
} finally {
    Remove-Item Env:NEXUS_MEDIA_VOLUME -ErrorAction SilentlyContinue
    if ((Test-Path -LiteralPath $file) -and (Get-DiskImage -ImagePath $file).Attached) {Dismount-DiskImage -ImagePath $file | Out-Null}
}
