# Internal combined WPF build. Never install, upload or use the fixture-enabled helper here.
$ErrorActionPreference='Stop'
if (!$IsWindows -or ![Environment]::Is64BitProcess) {throw 'Use PowerShell 7 x64 on Windows'}
$root=(Resolve-Path "$PSScriptRoot/../..").Path
Push-Location $root
try {
    python engines/upstream/verify.py
    if ($LASTEXITCODE) {throw 'Unexpected upstream tree'}
    $pin=(Get-Content engines/upstream/lock.json -Raw|ConvertFrom-Json).Rufus
    $temp=New-Item -ItemType Directory (Join-Path $env:TEMP ("nexus-internal-"+[guid]::NewGuid().ToString('N')))
    $out=New-Item -ItemType Directory (Join-Path $temp.FullName 'Windows-x64')
    $work=Join-Path $temp.FullName 'Rufus'
    git clone -q --local --no-hardlinks --no-checkout vendor/Rufus $work
    if ($LASTEXITCODE) {throw 'Private checkout failed'}
    git -C $work checkout -q --detach $pin.commit
    if ($LASTEXITCODE -or (git -C $work rev-parse 'HEAD^{tree}') -ne $pin.tree) {throw 'Private tree differs'}
    Push-Location $work
    try {
        python "$PSScriptRoot/adapt.py" --reader
        if ($LASTEXITCODE -or (Select-String src/hash.c -Pattern '^#define NEXUS_(FIXTURE|ANSWER|BOOT)_SHA') -or
            (Select-String src/format.c -Pattern 'NexusLegacyFixture')) {throw 'Unexpected native access'}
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
    dotnet build src/Nexus.Wpf/Nexus.Wpf.csproj -c Release -r win-x64 -p:RufusLab=true -o $out.FullName
    if ($LASTEXITCODE) {throw 'WPF build failed'}
    Copy-Item "$work/x64/Release/rufus.exe" "$out/Nexus.RufusLab.exe"
    Copy-Item "$work/res/loc/embedded.loc" $out.FullName
    Copy-Item "$work/LICENSE.txt" "$out/Rufus-GPL.txt"
    Copy-Item docs/licenses/Schneegans-MIT.txt,docs/UPSTREAM_LICENSES.md,THIRD-PARTY-NOTICES.md $out.FullName
    $files=foreach ($file in 'Nexus.dll','Nexus.RufusLab.exe','embedded.loc','UnattendGenerator.dll') {
        [ordered]@{file=$file;sha256=(Get-FileHash (Join-Path $out.FullName $file)).Hash}
    }
    $record=[ordered]@{distribution='HOLD';nexus=(git rev-parse HEAD);rufus=$pin.commit;schneegans=(git -C vendor/Schneegans rev-parse HEAD)
        patch=(Get-FileHash "$temp/rufus.patch").Hash;files=$files}
    $record|ConvertTo-Json -Depth 4|Set-Content "$out/BUILD-HOLD.json" -Encoding utf8NoBOM
    Write-Host "Internal reader and WPF: $out"
    if ($env:GITHUB_ACTIONS -eq 'true') {"NEXUS_READER=$out" >> $env:GITHUB_ENV}
} finally {Pop-Location}
