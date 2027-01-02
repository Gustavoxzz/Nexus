#requires -Version 7.4
# Run with pwsh -NoProfile -File. Builds for personal review only. Never distributes or installs Nexus.
[CmdletBinding()]
param(
    [string]$Nexus,
    [string]$UpstreamRoot='C:\Nexus-Upstream',
    [string]$OutputParent=(Join-Path $env:LOCALAPPDATA 'NexusBuilds'),
    [string]$InnoDirectory,
    [switch]$OwnerCopy,
    [switch]$PortableInno
)
$ErrorActionPreference='Stop'
if (!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture -ne 'X64') {throw 'Windows x64 and x64 PowerShell required'}
if ($env:GITHUB_ACTIONS -and ($env:NEXUS_PRIVATE_REHEARSAL -ne 'build-only' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted')) {throw 'Private builds only'}
foreach ($tool in 'git','python','dotnet') {Get-Command $tool -CommandType Application -ErrorAction Stop | Out-Null}
function Assert-Succeeded([string]$step) {if ($LASTEXITCODE -ne 0) {throw "$step failed ($LASTEXITCODE)"}}
python -c 'import sys; assert sys.version_info >= (3,11)'
Assert-Succeeded 'Python 3.11+'
$revision='e0b2030307de477143ed77e5ecf4434feb127e69'
$repoUrl='https://github.com/Gustavoxzz/Nexus.git'
$parent=[IO.Path]::GetFullPath($OutputParent)
if ($parent -notmatch '^[A-Za-z]:\\' -or [IO.DriveInfo]::new($parent.Substring(0,3)).DriveType -ne 'Fixed') {throw 'Use a local build folder'}
$base='Nexus-Setup-1.4.0-preview-x64'
if ($OwnerCopy) {
    $folder='C:\Nexus-Builds'
    $null=[IO.Directory]::CreateDirectory($folder)
    if ((Get-Item -LiteralPath $folder -Force).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {throw 'Linked output folder'}
    $dest=Join-Path $folder "$base.exe"
    foreach ($f in $dest,"$dest.sha256") {
        if (Test-Path -LiteralPath $f) {throw "Preserve existing file before rebuilding: $f"}
    }
}
$root=(New-Item -ItemType Directory -Path (Join-Path $parent ('preview-'+[guid]::NewGuid().ToString('N').Substring(0,10)))).FullName
Write-Host "Private build folder $root"
$work=Join-Path $root 'src'
function Get-PinnedTree($cache,$url,$pin,$target) {
    $origin=$url
    if ($cache -and (Test-Path -LiteralPath (Join-Path $cache '.git'))) {
        git -C $cache cat-file -e "$pin^{commit}" 2>$null
        if (!$LASTEXITCODE) {$origin=$cache}
    }
    git clone -q -c core.autocrlf=false -c core.longpaths=true --no-hardlinks --no-checkout -- $origin $target
    Assert-Succeeded "clone $url"
    git -C $target checkout -q --detach $pin
    Assert-Succeeded "checkout $pin"
    if ((git -C $target rev-parse HEAD) -cne $pin) {throw 'Unexpected Git revision'}
}
if (!$Nexus) {$Nexus=Split-Path -Parent $PSScriptRoot}
Get-PinnedTree $Nexus $repoUrl $revision $work
$oldSha=$env:GITHUB_SHA
$oldSummary=$env:GITHUB_STEP_SUMMARY
Push-Location $work
try {
    $pins=Get-Content -Raw engines/upstream/lock.json | ConvertFrom-Json
    foreach ($name in 'Rufus','Schneegans') {
        $pin=$pins.$name
        $leaf=if ($name -eq 'Rufus') {'rufus'} else {'unattend-generator'}
        $cache=Join-Path $UpstreamRoot $leaf
        if (!(Test-Path -LiteralPath (Join-Path $cache '.git'))) {$cache=Join-Path $Nexus "vendor/$name"}
        Get-PinnedTree $cache $pin.url $pin.commit (Join-Path $work "vendor/$name")
    }
    python engines/upstream/verify.py
    Assert-Succeeded 'pinned engines'
    python compliance/evidence.py
    Assert-Succeeded 'notices and binary restrictions'
    python compliance/test_gate.py
    Assert-Succeeded 'licensing guard tests'
    $sdk=dotnet --version
    if ($sdk -ne '10.0.405') {throw "Use .NET SDK 10.0.405 (found $sdk)"}
    if ($PortableInno) {
        if ($InnoDirectory) {throw 'Choose one Inno source'}
        $archive=Join-Path $root 'innosetup-6.7.1.exe'
        Invoke-WebRequest 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_1/innosetup-6.7.1.exe' -OutFile $archive -MaximumRetryCount 2
        if ((Get-FileHash $archive).Hash -ne '4d11e8050b6185e0d49bd9e8cc661a7a59f44959a621d31d11033124c4e8a7b0') {throw 'Inno archive mismatch'}
        $InnoDirectory=Join-Path $root 'Inno'
        $run=Start-Process $archive -Wait -PassThru -ArgumentList @('/PORTABLE=1','/CURRENTUSER','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOICONS',"/DIR=`"$InnoDirectory`"")
        if ($run.ExitCode) {throw 'Portable Inno extraction failed'}
    }
    if (!$InnoDirectory) {$InnoDirectory=Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6'}
    $iscc=Join-Path $InnoDirectory 'ISCC.exe'
    if ((Get-FileHash -LiteralPath $iscc).Hash -ne 'EB6F4410C8DB367A5F74127E8025AD2CCACC0AFABBE783959D237DF3050F97FB') {throw 'Inno Setup 6.7.1 required'}
    $license=(Get-Content -Raw -LiteralPath (Join-Path $InnoDirectory 'license.txt')).Replace("`r`n","`n").Trim()
    if ($license -cne (Get-Content -Raw docs/compliance/Inno-Setup-6.7.1.txt).Replace("`r`n","`n").Trim()) {throw 'Inno terms changed'}
    $out=(New-Item -ItemType Directory (Join-Path $root 'private')).FullName
    & ./packaging/wpf-engine.ps1 -PrivateBuildDirectory $out
    $engine=Join-Path $out 'Nexus Engines/Rufus-4.16.2445'
    $exeHash=(Get-FileHash "$engine/Nexus.Rufus.exe").Hash
    $locHash=(Get-FileHash "$engine/embedded.loc").Hash
    $project='src/Nexus.Wpf/Nexus.Wpf.csproj'
    dotnet restore $project --locked-mode -r win-x64 -p:SelfContained=true
    Assert-Succeeded 'restore'
    dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -p:DebugType=none -p:PrivatePreview=true -p:RufusSHA=$exeHash -p:RufusLoc=$locHash -warnaserror -o artifacts/wpf-win-x64
    Assert-Succeeded 'publish'
    $env:GITHUB_SHA=$revision
    $env:GITHUB_STEP_SUMMARY=Join-Path $root 'package-check.txt'
    & ./packaging/wpf-package.ps1
    python compliance/package_bom.py verify artifacts/wpf-win-x64
    Assert-Succeeded 'SBOM'
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:artifacts\InstallGuard.exe packaging\wpf-guard.cs
    Assert-Succeeded 'InstallGuard'
    & $iscc /Qp '/DProductVersion=1.4.0-preview' "/F$base" packaging/wpf-setup.iss
    Assert-Succeeded 'Inno Setup'
    $installer=Join-Path $out "$base.exe"
    [IO.File]::Copy((Resolve-Path "artifacts/setup/$base.exe").Path,$installer,$false)
    $sha=(Get-FileHash $installer).Hash.ToLowerInvariant()
    "$sha  $base.exe" | Set-Content -Encoding ascii "$installer.sha256"
    Copy-Item artifacts/wpf-win-x64/licenses/sbom.cdx.json $out
    [ordered]@{distribution='HOLD';nexus=$revision;rufus=$pins.Rufus.commit;schneegans=$pins.Schneegans.commit;dotnet=$sdk;installer=$sha;engine=$exeHash;locale=$locHash;signature=[string](Get-AuthenticodeSignature $installer).Status} |
        ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $out 'build.json')
    if ($OwnerCopy) {
        [IO.File]::Copy($installer,$dest,$false)
        [IO.File]::Copy("$installer.sha256","$dest.sha256",$false)
        $actual=(Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash
        if ($actual -ne $sha -or (Get-Content -LiteralPath "$dest.sha256" -Raw).Trim() -cne "$sha  $base.exe") {throw 'Owner copy mismatch'}
        Write-Host "Verified private copy $dest | $((Get-Item -LiteralPath $dest).Length) bytes | SHA256 $sha"
        Write-Host "Separate native component and build.json: $out"
    }
    Write-Host "PRIVATE ONLY | $installer | SHA256 $sha"
} finally {
    Pop-Location
    $env:GITHUB_SHA=$oldSha
    $env:GITHUB_STEP_SUMMARY=$oldSummary
}
