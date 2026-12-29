# Build into a private working folder. Never run, publish or install from here.
param([ValidateSet('Rufus','Schneegans','Both')] [string]$Engine='Both')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
Push-Location $root
try {
    python engines/upstream/verify.py
    if ($LASTEXITCODE) {throw 'Source verification failed'}
    if ($Engine -in 'Rufus','Both') {
        $vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
        if (!$vs) {throw 'MSVC x64 missing'}
        $msbuild="$vs\MSBuild\Current\Bin\amd64\MSBuild.exe"
        $toolset=if (Test-Path "$vs\MSBuild\Microsoft\VC\v180\Platforms\x64\PlatformToolsets\v145") {'v145'} else {'v143'}
        $out=New-Item -ItemType Directory -Path 'artifacts/engines/Rufus' -Force
        # Work from a clean export to keep generated localization and compiler output out of vendor.
        $work=Join-Path $env:TEMP ("Nexus-Rufus-"+[guid]::NewGuid().ToString("N"))
        git clone -q --local --no-hardlinks --no-checkout vendor/Rufus $work
        if ($LASTEXITCODE) {throw 'Local export failed'}
        $pin=(Get-Content engines/upstream/lock.json -Raw|ConvertFrom-Json).Rufus.commit
        git -C $work checkout -q --detach $pin
        if ($LASTEXITCODE -or (git -C $work rev-parse HEAD) -ne $pin) {throw 'Unexpected checkout'}
        & $msbuild "$work/rufus.sln" /m:2 /v:minimal /p:Platform=x64 /p:Configuration=Release /p:PlatformToolset=$toolset /p:ImportDirectoryBuildProps=false /p:ImportDirectoryBuildTargets=false
        if ($LASTEXITCODE) {throw 'Original Rufus failed to build'}
        Copy-Item "$work/x64/Release/rufus.exe" $out.FullName -Force
        Get-FileHash "$out/rufus.exe" | Format-List
        if ($env:GITHUB_ACTIONS -eq 'true' -and $env:RUNNER_ENVIRONMENT -eq 'github-hosted') {
            "NEXUS_NATIVE_BUILD=$work" >> $env:GITHUB_ENV
            "NEXUS_MSBUILD=$msbuild" >> $env:GITHUB_ENV
            "NEXUS_TOOLSET=$toolset" >> $env:GITHUB_ENV
        }
    }
    if ($Engine -in 'Schneegans','Both') {
        dotnet build vendor/Schneegans/UnattendGenerator.csproj -f net10.0 -c Release -p:CopyLocalLockFileAssemblies=true -o artifacts/engines/Schneegans
        if ($LASTEXITCODE) {throw 'Original Schneegans failed to build'}
        foreach ($item in 'UnattendGenerator.dll','UnattendGenerator.deps.json','Newtonsoft.Json.dll') {
            Get-FileHash "artifacts/engines/Schneegans/$item" | Format-List
        }
    }
} finally {Pop-Location}
