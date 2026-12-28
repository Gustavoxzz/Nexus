# Execute only a generated offline fixture on the disposable runner. No driver, power, app install or removal.
$ErrorActionPreference='Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true') {throw 'Hosted only'}
$dir=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
$source=Get-Content src/Nexus.Wpf/FirstLogin.ps1 -Raw
$source=$source.Replace('__APPS__',"@('Valve.Steam','Microsoft.VCRedist.2015+.x86')").Replace('__REMOVE__','@()').Replace('__POWER__','').Replace('__GPU__','').Replace('__NEXUS__','$false')
$source=$source.Replace('[Net.NetworkInformation.NetworkInterface]::GetIsNetworkAvailable()','$false').Replace('Start-Process -FilePath $exe','Forbidden-Process -FilePath $exe')
$source=$source.Replace('$summary=Join-Path $base', '$base=$PSScriptRoot; $report=Join-Path $base "offline.log"; $summary=Join-Path $base')
$target=Join-Path $dir.FullName 'offline.ps1'
Set-Content -LiteralPath $target -Value $source -Encoding UTF8
foreach ($pass in 1..2) {
    & $target
    $results=@(Get-ChildItem -LiteralPath $dir.FullName -Filter '*.json')
    if ($results.Count -ne 1) {throw 'Expected one persistent report'}
    $state=Get-Content -Raw -LiteralPath $results[0].FullName | ConvertFrom-Json
    if ($state.'Valve.Steam' -ne 'offline' -or $state.'Microsoft.VCRedist.2015+.x86' -ne 'offline') {throw 'Package status missing'}
}
