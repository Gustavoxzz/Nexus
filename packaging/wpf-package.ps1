$ErrorActionPreference = 'Stop'
$publish = (Resolve-Path 'artifacts/wpf-win-x64').Path
$licenses = Join-Path $publish 'licenses'
New-Item -ItemType Directory $licenses | Out-Null
& ./compliance/inspect.ps1
Copy-Item docs/licenses/* $licenses
foreach ($file in 'LICENSE','THIRD-PARTY-NOTICES.md','docs/THIRD_PARTY_NOTICES.md','docs/LICENSING.md','docs/BUILD.md','docs/compliance/Inno-Setup-6.7.1.txt','docs/compliance/nuget.json','docs/compliance/sbom.cdx.json','docs/compliance/sources.json','docs/compliance/pawn.json') {
    Copy-Item -LiteralPath $file -Destination $licenses
}
Copy-Item src/Nexus.Wpf/LEIA-ME.txt $publish
$assets = Get-Content -Raw src/Nexus.Wpf/obj/project.assets.json | ConvertFrom-Json -AsHashtable
$root = @($assets.packageFolders.Keys)[0]
$inventory = foreach ($entry in $assets.libraries.GetEnumerator()) {
    if ($entry.Value.type -ne 'package') { continue }
    $pkg = Join-Path $root $entry.Value.path
    $spec = Get-ChildItem -LiteralPath $pkg -Filter '*.nuspec' -File | Select-Object -First 1
    [xml]$xml = Get-Content -Raw -LiteralPath $spec.FullName
    $meta = $xml.package.metadata
    $license = $meta.license.InnerText
    $id = $entry.Key
    if ($id -eq 'Mono.Posix.NETStandard/1.0.0' -and $meta.licenseUrl -eq 'https://go.microsoft.com/fwlink/?linkid=869050') {
        # NuSpec antigo. A licença vinculada cobre a biblioteca de classes sob MIT.
        if (!(Test-Path "$licenses/Mono.Posix-MIT.txt")) { throw 'Aviso Mono ausente.' }
        $license = 'MIT'
    }
    Write-Host "NuGet $id $license"
    $dest = Join-Path $licenses ($id -replace '/', '-')
    New-Item -ItemType Directory $dest | Out-Null
    Get-ChildItem -LiteralPath $pkg -File -Recurse | Where-Object {
        $_.Name -match '^(licen[cs]e|copying|third.?party|notice)' -or $_.Extension -eq '.nuspec'
    } | ForEach-Object {
        $out = Join-Path $dest ([IO.Path]::GetRelativePath($pkg, $_.FullName))
        New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $out
    }
    if ($license -eq 'MIT') {
        $notice = @($id, $meta.copyright, $meta.authors, '') + (Get-Content docs/licenses/Dotnet-MIT.txt | Select-Object -Skip 6)
        $notice | Set-Content (Join-Path $dest 'MIT-Notice.txt')
    }
    [pscustomobject]@{ Package=$id; License=$license; Copyright=$meta.copyright; Source=$meta.repository.url; Commit=$meta.repository.commit }
}
$inventory | Export-Csv (Join-Path $licenses 'NuGet.csv') -NoTypeInformation
foreach ($row in $inventory) {
    if ($row.License -in @('MIT','Apache-2.0','MPL-2.0','BSD-2-Clause','BSD-3-Clause')) { continue }
    if ($row.Package -eq 'HidSharp/2.6.4' -and $row.License -eq 'LICENSE.txt') { continue }
    throw "Licença requer revisão: $($row.Package) $($row.License)"
}
$runtime = Get-Content -Raw "$publish/Nexus.runtimeconfig.json" | ConvertFrom-Json
$frameworks = $runtime.runtimeOptions.includedFrameworks
foreach ($name in @('Microsoft.NETCore.App','Microsoft.WindowsDesktop.App')) {
    $version = ($frameworks | Where-Object name -eq $name).version
    if ($version -notlike '10.*') { throw "Runtime integrado ausente: $name" }
    $dir = Join-Path $root "$name.Runtime.win-x64/$version"
    if ($name -eq 'Microsoft.NETCore.App' -and (Test-Path "$publish/createdump.exe")) {
        $tool = Get-ChildItem -LiteralPath $dir -Recurse -File -Filter 'createdump.exe' | Select-Object -First 1
        if (!$tool -or (Get-FileHash $tool.FullName).Hash -ne (Get-FileHash "$publish/createdump.exe").Hash) {
            throw 'createdump.exe não corresponde ao pacote do runtime.'
        }
        Write-Host "createdump.exe verificado contra $name.Runtime.win-x64 $version"
    }
    Get-ChildItem -LiteralPath $dir -File | Where-Object Name -match '^(license|third.?party)' | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $licenses "$name-$version-$($_.Name)")
    }
}
if (Get-ChildItem $publish -Recurse -File | Where-Object { $_.Name -match 'rufus|\.efi$' }) {throw 'Componente de laboratório no pacote'}
$required = @('UnattendGenerator.dll','Newtonsoft.Json.dll','licenses/Schneegans-MIT.txt','Nexus.exe','Nexus.dll','Nexus.deps.json','Nexus.runtimeconfig.json','coreclr.dll','hostfxr.dll','hostpolicy.dll',
              'PresentationFramework.dll','PresentationCore.dll','System.Management.dll','LibreHardwareMonitorLib.dll',
              'Microsoft.Diagnostics.Tracing.TraceEvent.dll','licenses/ResetExplode-MIT.txt','licenses/NuGet.csv','LEIA-ME.txt')
foreach ($file in $required) {
    if ((Get-Item -LiteralPath "$publish/$file").Length -le 0) { throw "Arquivo vazio: $file" }
}
$exe = [IO.File]::ReadAllBytes("$publish/Nexus.exe")
if ([BitConverter]::ToUInt16($exe, [BitConverter]::ToInt32($exe, 60) + 4) -ne 0x8664) { throw 'Nexus.exe não é x64' }
$blocked = Get-ChildItem $publish -Recurse -File | Where-Object {
    $_.Extension -in @('.sys','.inf','.cat','.msi','.so') -or
    $_.Name -match '^(iCUE.*|nvml|dxcompiler|dxil|msdia.*|KernelTraceControl.*|WinRing.*|PawnIO)\.dll$' -or
    ($_.Extension -eq '.exe' -and $_.FullName -notin @("$publish\Nexus.exe","$publish\createdump.exe"))
}
if ($blocked) { throw "Conteúdo não autorizado: $($blocked.FullName -join ', ')" }
python compliance/package_bom.py create $publish
if ($LASTEXITCODE) { throw 'Falha ao gerar SBOM do instalador' }
$zip = Join-Path $PWD 'artifacts/Nexus-Windows-x64.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($publish, $zip)
$extracted = Join-Path $PWD 'artifacts/extracted'
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $extracted)
foreach ($file in Get-ChildItem $publish -File -Recurse) {
    $copy = Join-Path $extracted ([IO.Path]::GetRelativePath($publish, $file.FullName))
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $copy).Hash) {
        throw "Arquivo divergente: $copy"
    }
}
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
Write-Host "Nexus-Windows-x64.zip SHA256 $hash"
"Nexus-Windows-x64.zip · SHA-256 $hash" >> $env:GITHUB_STEP_SUMMARY
