param([string]$PrivateBuildDirectory)
# Internal combined WPF build. Never install, upload or use the fixture-enabled helper here.
$FileEngine=$true
if ($PrivateBuildDirectory) {
    if ($env:GITHUB_ACTIONS -and ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:NEXUS_PRIVATE_REHEARSAL -ne 'build-only')) {
        throw 'Use an isolated hosted build rehearsal'
    }
    if ($env:NEXUS_MEDIA_ISO -or $env:NEXUS_MEDIA_SHA) {throw 'Never include runner fixtures in private builds'}
    $PrivateBuildDirectory=(Resolve-Path -LiteralPath $PrivateBuildDirectory -ErrorAction Stop).Path
}
$ErrorActionPreference='Stop'
if (!$IsWindows -or ![Environment]::Is64BitProcess) {throw 'Use PowerShell 7 x64 on Windows'}
$root=(Resolve-Path "$PSScriptRoot/..").Path
Push-Location $root
try {
    python engines/upstream/verify.py
    if ($LASTEXITCODE) {throw 'Unexpected upstream tree'}
    $pin=(Get-Content engines/upstream/lock.json -Raw|ConvertFrom-Json).Rufus
    $temp=New-Item -ItemType Directory (Join-Path $env:TEMP ("nexus-internal-"+[guid]::NewGuid().ToString('N')))
    $work=Join-Path $temp.FullName 'Rufus'
    git clone -q --local --no-hardlinks --no-checkout vendor/Rufus $work
    if ($LASTEXITCODE) {throw 'Private checkout failed'}
    git -C $work checkout -q --detach $pin.commit
    if ($LASTEXITCODE -or (git -C $work rev-parse 'HEAD^{tree}') -ne $pin.tree) {throw 'Private tree differs'}
    Push-Location $work
    try {
        python "$root/engines/rufus-lab/adapt.py" --reader
        if ($LASTEXITCODE -or (Select-String src/hash.c -Pattern '^#define NEXUS_(FIXTURE|ANSWER|BOOT)_SHA') -or
            (Select-String src/format.c -Pattern 'NexusLegacyFixture')) {throw 'Unexpected native access'}
        if ($FileEngine) {
            if ($PrivateBuildDirectory) {python "$root/packaging/wpf-rufus.py" --no-extraction}
            else {python "$root/packaging/wpf-rufus.py"}
            if ($LASTEXITCODE) {throw 'Invalid file engine patch'}
        }
        # Keep original tree and a replayable, byte-preserving record of all changes outside the app.
        git diff --binary --output=../rufus.patch
        if ($LASTEXITCODE) {throw 'Patch not recorded'}
        git apply --reverse --check ../rufus.patch
        if ($LASTEXITCODE) {throw 'Patch does not describe this checkout'}
    } finally {Pop-Location}
    $vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    $toolset=if (Test-Path "$vs\MSBuild\Microsoft\VC\v180\Platforms\x64\PlatformToolsets\v145") {'v145'} else {'v143'}
    & "$vs\MSBuild\Current\Bin\amd64\MSBuild.exe" "$work/rufus.sln" /m:2 /v:minimal /p:Platform=x64 /p:Configuration=Release /p:PlatformToolset=$toolset /p:ImportDirectoryBuildProps=false /p:ImportDirectoryBuildTargets=false
    if ($LASTEXITCODE) {throw 'Native reader build failed'}
    if ($FileEngine) {
        if (!$PrivateBuildDirectory -and $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {throw 'Private runner build only'}
        $base=if ($PrivateBuildDirectory) {$PrivateBuildDirectory} else {$env:ProgramFiles}
        $engine=New-Item -ItemType Directory (Join-Path $base 'Nexus Engines/Rufus-4.16.2445')
        Copy-Item "$work/x64/Release/rufus.exe" "$engine/Nexus.Rufus.exe"
        Copy-Item "$work/res/loc/embedded.loc","$work/LICENSE.txt","$temp/rufus.patch" $engine.FullName
        if ($PrivateBuildDirectory) {return}
        "RUFUS_SHA=$((Get-FileHash "$engine/Nexus.Rufus.exe").Hash)" >> $env:GITHUB_ENV
        "RUFUS_LOC=$((Get-FileHash "$engine/embedded.loc").Hash)" >> $env:GITHUB_ENV
        return
    }
} finally {Pop-Location}
