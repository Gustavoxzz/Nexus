$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Somente em runner descartável do GitHub.' }
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:artifacts\InstallGuard.exe packaging\wpf-guard.cs
if ($LASTEXITCODE) { throw 'InstallGuard' }
& $compiler /Qp packaging\wpf-setup.iss
if ($LASTEXITCODE) { throw 'Inno Setup' }
$setup = (Resolve-Path artifacts/setup/Nexus-Setup-1.2.1-x64.exe).Path
$root = 'C:\Nexus'
$key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Nexus.Windows.x64_is1'
$desktop = Join-Path ([Environment]::GetFolderPath('CommonDesktopDirectory')) 'Nexus.lnk'
$menu = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Nexus.lnk'
function Invoke-Setup($file, $name) {
    $log = "$env:RUNNER_TEMP\$name.log"
    $p = Start-Process $file -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$log`"" -PassThru -Wait
    if ($p.ExitCode) { Get-Content $log -Tail 28; throw "$name falhou $($p.ExitCode)" }
}
function Verify-Install($version) {
    if ((Get-ItemProperty $key).DisplayVersion -ne $version) { throw 'Registro de versão incorreto' }
    foreach ($link in $desktop,$menu) {
        if (!(Test-Path $link) -or (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -ne "$root\Nexus.exe") { throw "Atalho inválido $link" }
    }
    if (!(Get-Acl $root).AreAccessRulesProtected) { throw 'Permissões herdadas' }
    & ./artifacts/InstallGuard.exe $root
    if ($LASTEXITCODE) { throw "Falha ACL $LASTEXITCODE" }
    Write-Host "Instalação $version, ACL e atalhos OK"
}
if (Test-Path $root) { throw 'Destino já existe' }
Invoke-Setup $setup clean
Verify-Install '1.2.1'
foreach ($file in Get-ChildItem artifacts/wpf-win-x64 -Recurse -File) {
    $rel = [IO.Path]::GetRelativePath((Resolve-Path artifacts/wpf-win-x64).Path,$file.FullName)
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root $rel)).Hash) { throw "Arquivo divergente $rel" }
}
./packaging/wpf-navigation-smoke.ps1 "$root\Nexus.exe" (Join-Path $env:RUNNER_TEMP 'nexus-wpf.png')
$settings = "$env:APPDATA\Nexus\Wpf\settings.json"
$before = (Get-FileHash $settings).Hash
Invoke-Setup "$root\unins000.exe" remove
if ((Test-Path "$root\Nexus.exe") -or (Test-Path $key) -or (Test-Path $desktop) -or (Test-Path $menu)) { throw 'Desinstalação incompleta' }
$previous = 'artifacts/previous/Nexus-Setup-1.2.0-x64.exe'
if ((Get-FileHash $previous).Hash -ne '5515c5623089319ed460cb911cbc7cef905200feb13cec31c87fd7ec92c031a8') { throw 'SHA da versão anterior' }
Invoke-Setup (Resolve-Path $previous).Path baseline
Verify-Install '1.2.0'
Set-Content "$root\unrelated.txt" 'preserve'
$profileRoot = Split-Path $settings
$historyTest = Join-Path $profileRoot 'Operations/preservation.test'
New-Item -ItemType Directory -Force (Split-Path $historyTest) | Out-Null
Set-Content -LiteralPath $historyTest -Value 'preserve'
$historyHash = (Get-FileHash $historyTest).Hash
Invoke-Setup $setup upgrade
Verify-Install '1.2.1'
if ((Get-FileHash "$root\Nexus.dll").Hash -ne (Get-FileHash artifacts/wpf-win-x64/Nexus.dll).Hash) { throw 'Atualização incompleta' }
$p = Start-Process "$root\Nexus.exe" -PassThru
Start-Sleep 10
$p.Refresh()
if ($p.HasExited -or $p.MainWindowTitle -ne 'Nexus' -or !$p.Responding -or !$p.CloseMainWindow() -or !$p.WaitForExit(15000)) { throw 'Reabertura após atualização' }
Invoke-Setup "$root\unins000.exe" uninstall
if ((Get-FileHash $historyTest).Hash -ne $historyHash -or (Get-FileHash $settings).Hash -ne $before -or !(Test-Path "$root\unrelated.txt") -or (Test-Path "$root\Nexus.exe") -or (Test-Path $key) -or (Test-Path $desktop) -or (Test-Path $menu)) { throw 'Falha na preservação ou remoção' }
$hash = (Get-FileHash $setup).Hash.ToLowerInvariant()
"$hash  Nexus-Setup-1.2.1-x64.exe" | Set-Content -Encoding ascii "$setup.sha256"
Write-Host "SHA256 $hash"
"Windows x64 · instalação, ACL, atalhos, navegação, atualização com instalador oficial 1.2.0, reabertura, desinstalação e preservação OK. SHA256 $hash" >> $env:GITHUB_STEP_SUMMARY
