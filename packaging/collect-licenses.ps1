$ErrorActionPreference = 'Stop'
$target = Join-Path $PWD 'artifacts/licenses'
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item 'docs/licenses/*' $target
Copy-Item 'docs/DEPENDENCY_LICENSES.md' $target
# Preserve package-supplied copyright/license/notice files and nuspec metadata.
$assets = Get-Content 'src/Nexus.App/obj/project.assets.json' -Raw | ConvertFrom-Json -AsHashtable
$root = Join-Path $env:USERPROFILE '.nuget/packages'
foreach ($entry in $assets.libraries.GetEnumerator()) {
    if ($entry.Value.type -ne 'package') { continue }
    $packageRoot = Join-Path $root $entry.Key.ToLowerInvariant()
    if (-not (Test-Path -LiteralPath $packageRoot)) { throw "Package missing: $($entry.Key)" }
    $files = Get-ChildItem -LiteralPath $packageRoot -File -Recurse | Where-Object { $_.Name -match '(?i)^(license|licence|copying|third.party|notice)(\.|$|[-_])' -or $_.Extension -eq '.nuspec' }
    if ($files) {
        $dest = Join-Path $target ($entry.Key -replace '/', '-')
        New-Item -ItemType Directory -Force $dest | Out-Null
        foreach ($file in $files) {
            $relative = [IO.Path]::GetRelativePath($packageRoot, $file.FullName)
            $out = Join-Path $dest $relative
            New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $out
        }
    }
}
# Include notices from the exact .NET runtime distributed in the app.
$dotnetRoot = Split-Path (Get-Command dotnet).Source
Get-ChildItem -Path (Join-Path $dotnetRoot 'shared/Microsoft.NETCore.App') -Directory | ForEach-Object {
    foreach ($name in @('LICENSE.TXT', 'ThirdPartyNotices.txt')) {
        $file = Join-Path $_.FullName $name
        if (Test-Path $file) { Copy-Item $file (Join-Path $target ('dotnet-' + $_.Name + '-' + $name)) }
    }
}
