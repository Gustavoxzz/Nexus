# Only the new, path-bound VHD on an ephemeral hosted runner. Never select a physical disk by index.
$ErrorActionPreference = 'Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true' -or !$IsWindows) { throw 'Hosted Windows only' }
# A single child with inherited anonymous pipes. Exercise refusal before allowing a fresh disk.
foreach($case in 'wrong-nonce','duplicate','cancel','valid'){
    $info=[Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh.exe'))
    $info.UseShellExecute=$false
    $info.RedirectStandardInput=$true
    $info.RedirectStandardOutput=$true
    $info.RedirectStandardError=$true
    foreach($arg in '-NoProfile','-NonInteractive','-File',(Join-Path $PSScriptRoot 'wpf-vhd-worker.ps1')) { $info.ArgumentList.Add($arg) }
    $proc=[Diagnostics.Process]::Start($info)
    try {
        $errorText=$proc.StandardError.ReadToEndAsync()
        $challenge=$proc.StandardOutput.ReadLine()
        if ($challenge -cnotmatch '^[A-F0-9]{64}$') { throw "Worker handshake failed $($errorText.GetAwaiter().GetResult())" }
        if ($case -eq 'wrong-nonce') { $proc.StandardInput.WriteLine('create-vhdx:bad') }
        if ($case -in 'duplicate','valid') { $proc.StandardInput.WriteLine("create-vhdx:$challenge") }
        if ($case -eq 'duplicate') { $proc.StandardInput.WriteLine("create-vhdx:$challenge") }
        $proc.StandardInput.Close()
        $output=$proc.StandardOutput.ReadToEnd()
        $proc.WaitForExit()
        $reason=$errorText.GetAwaiter().GetResult()
        if ($case -eq 'valid') {
            if ($proc.ExitCode -or $output -notmatch 'MBR FAT32 verified') { throw "Worker failed $reason $output" }
            Write-Host $output
        } elseif (!$proc.ExitCode -or $reason -notmatch 'Invalid approval' -or $output) { throw "Unsafe acceptance $case" }
    } finally { $proc.Dispose() }
}
$layout='GPT'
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
    $part = $disk[0] | Initialize-Disk -PartitionStyle $layout -PassThru | New-Partition -UseMaximumSize
    if ($part.DiskNumber -ne ($image | Get-Disk).Number) { throw 'VHD changed' }
    $volume = Format-Volume -Partition $part -FileSystem FAT32 -NewFileSystemLabel NexusTest -Confirm:$false
    if ($volume.FileSystem -ne 'FAT32' -or !$volume.Path -or $volume.Size -gt 256MB) { throw 'FAT32 missing' }
    if (($image | Get-Disk).PartitionStyle -ne $layout) { throw 'Layout mismatch' }
    $env:NEXUS_TEST_VHD = $volume.Path
    dotnet test tests/Nexus.Wpf.Tests/Nexus.Wpf.Tests.csproj -c Release --filter 'FullyQualifiedName!~PublicReleaseOnline'
    if ($LASTEXITCODE) { throw 'WPF tests failed' }
    if (![IO.File]::Exists($volume.Path + 'autounattend.xml')) { throw 'VHD readback missing' }
    if ((Get-DiskImage -ImagePath $env:NEXUS_TEST_ISO).Attached) { throw 'ISO still mounted' }
    Write-Host 'VHDX descartável GPT FAT32 verificado'
} finally {
    if ((Test-Path -LiteralPath $file) -and (Get-DiskImage -ImagePath $file).Attached) { Dismount-DiskImage -ImagePath $file | Out-Null }
}

$pieces=Get-ChildItem (Join-Path (Split-Path $env:NEXUS_LARGE_WIM) 'parts') -Filter '*.swm'
foreach ($item in $pieces) { Write-Host "$($item.Name) bytes $($item.Length)" }
# Rebuild only our test data in a new directory. Never apply an OS image or use a volume root.
$base = Split-Path -LiteralPath $env:NEXUS_LARGE_WIM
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
