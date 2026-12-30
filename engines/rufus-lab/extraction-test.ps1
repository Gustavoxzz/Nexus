# Only a freshly attached data VHDX, never a pre-existing disk or user-supplied image.
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Hosted Windows only' }
function Confirm-Image($path) {
    $image=Get-DiskImage -ImagePath $path
    $disk=@($image | Get-Disk)
    if (!$image.Attached -or $image.ImagePath -ne $path -or $disk.Count -ne 1 -or
        [string]$disk[0].BusType -ne 'File Backed Virtual' -or $disk[0].Size -ne 256MB -or
        $disk[0].IsBoot -ne $false -or $disk[0].IsSystem -ne $false) { throw 'Not our new VHDX' }
    return $disk[0]
}
function Invoke-Native([string]$folder,[string]$iso,[int]$expected,[byte]$op=84) {
    $si=[Diagnostics.ProcessStartInfo]::new("$env:RUNNER_TEMP/probe/Nexus.RufusLab.exe")
    $si.WorkingDirectory=$folder
    $si.UseShellExecute=$false
    $si.RedirectStandardInput=$true
    $si.RedirectStandardOutput=$true
    $si.Environment['NEXUS_LOCAL_IMAGE']=$iso
    $p=[Diagnostics.Process]::Start($si)
    try {
        $p.StandardInput.BaseStream.WriteByte($op)
        $p.StandardInput.Close()
        if (!$p.WaitForExit(120000)) { $p.Kill(); $p.WaitForExit(); throw 'Native timeout' }
        if ($p.ExitCode -ne $expected) { throw "Native operation $op returned $($p.ExitCode), expected $expected" }
    } finally { $p.Dispose() }
}
$fixture=[IO.File]::Open($env:NEXUS_JOLIET,'Open','Read','Read')
try {
foreach ($case in 'GPT.vhdx','MBR.vhdx','MBR.vhd') {
    $layout,$ext=$case.Split('.')
    $fs=if ($layout -eq 'GPT') {'FAT32'} else {'NTFS'}
    $dir=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
    $path=Join-Path $dir.FullName "fixture.$ext"
    if ($path -notmatch '^[A-Za-z]:\\[A-Za-z0-9_. \\-]+$' -or (Test-Path -LiteralPath $path)) {throw 'VHD path'}
    $script=Join-Path $dir.FullName 'create.txt'
    @("create vdisk file=`"$path`" maximum=256 type=expandable","select vdisk file=`"$path`"", 'attach vdisk', 'exit') | Set-Content -Encoding ascii $script
    try {
        & "$env:SystemRoot/System32/diskpart.exe" /s $script
        if ($LASTEXITCODE) {throw 'VHD creation'}
        $disk=Confirm-Image $path
        if ($disk.PartitionStyle -ne 'RAW') {throw 'Not blank'}
        $part=$disk | Initialize-Disk -PartitionStyle $layout -PassThru | New-Partition -UseMaximumSize -AssignDriveLetter
        $current=Confirm-Image $path
        if ($current.Number -ne $part.DiskNumber -or $current.PartitionStyle -ne $layout -or !$part.DriveLetter) {throw 'Partition changed'}
        $vol=Format-Volume -Partition $part -FileSystem $fs -NewFileSystemLabel NXTest -Confirm:$false
        if ($vol.FileSystem -ne $fs -or $vol.Size -gt 256MB -or !$vol.DriveLetter) {throw 'Format mismatch'}
        $root="$($vol.DriveLetter):\"
        if ((Get-Partition -DriveLetter $vol.DriveLetter).DiskNumber -ne (Confirm-Image $path).Number) {throw 'Volume changed'}
        $dest=(New-Item -ItemType Directory -Path (Join-Path $root 'Fresh')).FullName
        Copy-Item "$env:RUNNER_TEMP/probe/embedded.loc" $dest
        Invoke-Native $dest $env:NEXUS_TEST_ISO 20
        if (Test-Path "$dest/Media") {throw 'Unapproved input accepted'}
        Invoke-Native $dest $env:NEXUS_JOLIET 0
        foreach ($name in 'efi/boot/bootx64.efi','boot/grub/grub.cfg') {
            if ((Get-FileHash "$dest/Media/$name").Hash -ne (Get-FileHash "$env:NEXUS_PAYLOAD/$name").Hash) {throw "Readback $name"}
        }
        if (Test-Path "$dest/Media/autounattend.xml") {throw 'Unexpected answer'}
        $answer="$dest/Media/autounattend.xml"
        $source="$env:RUNNER_TEMP/nexus-lab-answer.xml"
        [IO.File]::Copy($source,$answer,$false)
        Invoke-Native $dest $env:NEXUS_JOLIET 21
        if ((Get-FileHash $source).Hash -ne (Get-FileHash $answer).Hash) {throw 'XML digest mismatch'}
        Write-Host "::notice title=$ext $layout $fs::PASS Rufus extraction, EFI, GRUB, no answer, Schneegans answer and replay rejection"
    } finally {
        if ((Test-Path -LiteralPath $path) -and (Get-DiskImage -ImagePath $path).Attached) { Dismount-DiskImage -ImagePath $path }
    }
    if ((Get-DiskImage -ImagePath $path).Attached) { throw 'Still attached before native test' }
    $before=(Get-FileHash -LiteralPath $path).Hash
    Copy-Item "$env:RUNNER_TEMP/probe/embedded.loc" $dir.FullName
    $op=if ($ext -eq 'vhdx') {88} else {86}
    Invoke-Native $dir.FullName '' 0 $op
    if ((Get-DiskImage -ImagePath $path).Attached -or (Get-FileHash -LiteralPath $path).Hash -ne $before) {
        throw 'Native VHD inspection changed the fixture or left an attachment'
    }
    Write-Host "PASS Rufus read-only marker and capacity $case, detached, digest unchanged"
}
} finally { $fixture.Dispose() }

# Same disposable DISM capture as WPF, split by the original Rufus/wimlib path.
$base=Split-Path -LiteralPath $env:NEXUS_LARGE_WIM
if ((Split-Path -Leaf $env:NEXUS_LARGE_WIM) -ne 'large.wim' -or (Get-Item $env:NEXUS_LARGE_WIM).Length -le 4GB) { throw 'Wrong WIM' }
Copy-Item "$env:RUNNER_TEMP/probe/embedded.loc" $base
Invoke-Native $base $env:NEXUS_LARGE_WIM 0 87
Invoke-Native $base $env:NEXUS_LARGE_WIM 23 87
$pieces=@(Get-ChildItem -LiteralPath "$base/parts" -Filter '*.swm' -File)
if ($pieces.Count -lt 2 -or ($pieces | Where-Object { $_.Length -ge 4GB -or !$_.Length })) { throw 'Invalid FAT32 split' }
foreach ($item in $pieces) { Write-Host "$($item.Name) bytes $($item.Length)" }
$checkPath = Join-Path $base 'readback'
if ($pieces.Count -lt 2 -or (Test-Path -LiteralPath $checkPath)) { throw 'Missing pieces or non-empty readback' }
$first = Join-Path $base 'parts\install.swm'
$pattern = Join-Path $base 'parts\install*.swm'
$dest = New-Item -ItemType Directory -Path $checkPath
if ([IO.DriveInfo]::new($dest.Root.Name).AvailableFreeSpace -lt 5GB) { throw 'Insufficient readback space' }
dism.exe /Apply-Image "/ImageFile:$first" "/SWMFile:$pattern" /Index:1 "/ApplyDir:$checkPath" /CheckIntegrity /Verify | Out-Null
if ($LASTEXITCODE) { throw 'Split image readback failed' }
foreach($i in 1..5) {
    $item = Get-Item -LiteralPath (Join-Path $checkPath "data$i.bin")
    if ($item.Length -ne 832MB -or (Get-FileHash -LiteralPath $item.FullName).Hash -ne (Get-Content -LiteralPath (Join-Path $base "digest$i.txt"))) { throw 'Content mismatch' }
}
Write-Host 'SWM readback: 5 SHA-256 verified'
