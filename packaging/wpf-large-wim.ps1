# Synthetic, non-bootable DISM image. Held only in the GitHub-hosted runner's scratch area.
$ErrorActionPreference='Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true' -or !$IsWindows) { throw 'Hosted Windows only' }
$dir=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
if ([IO.DriveInfo]::new($dir.Root.Name).AvailableFreeSpace -lt 15GB) {throw 'Not enough space for the image fixture'}
$src=New-Item -ItemType Directory -Path (Join-Path $dir.FullName 'source')
$wim=Join-Path $dir.FullName 'large.wim'
foreach($i in 1..5) {
    $stream=[IO.File]::Open((Join-Path $src.FullName "data$i.bin"),[IO.FileMode]::CreateNew)
    try { $stream.SetLength(832MB); $stream.WriteByte($i) } finally { $stream.Dispose() }
    (Get-FileHash -LiteralPath (Join-Path $src.FullName "data$i.bin")).Hash | Set-Content -LiteralPath (Join-Path $dir.FullName "digest$i.txt")
}
dism.exe /Capture-Image "/ImageFile:$wim" "/CaptureDir:$($src.FullName)" /Name:DataFixture /Compress:none /CheckIntegrity | Out-Null
if($LASTEXITCODE -or (Get-Item $wim).Length -le 4GB) {throw 'Large WIM capture failed'}
foreach($i in 1..5) { [IO.File]::Delete((Join-Path $src.FullName "data$i.bin")) }
Write-Host "Large WIM bytes $((Get-Item $wim).Length)"
"NEXUS_LARGE_WIM=$wim" >> $env:GITHUB_ENV
