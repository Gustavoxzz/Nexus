$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Somente em runner descartável do GitHub.' }
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:artifacts/InstallGuard.exe packaging/wpf-guard.cs
if ($LASTEXITCODE) { throw 'InstallGuard' }
& $compiler /Qp packaging/wpf-setup.iss
if ($LASTEXITCODE) { throw 'Inno Setup' }
$setup = (Resolve-Path artifacts/setup/Nexus-Setup-1.1.0-x64.exe).Path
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
Verify-Install '1.1.0'
foreach ($file in Get-ChildItem artifacts/wpf-win-x64 -Recurse -File) {
    $rel = [IO.Path]::GetRelativePath((Resolve-Path artifacts/wpf-win-x64).Path,$file.FullName)
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root $rel)).Hash) { throw "Arquivo divergente $rel" }
}
./packaging/wpf-navigation-smoke.ps1 "$root\Nexus.exe" (Join-Path $env:RUNNER_TEMP 'nexus-wpf.png')
$settings = "$env:APPDATA\Nexus\Wpf\settings.json"
$before = (Get-FileHash $settings).Hash
Invoke-Setup "$root\unins000.exe" remove
if ((Test-Path "$root\Nexus.exe") -or (Test-Path $key) -or (Test-Path $desktop) -or (Test-Path $menu)) { throw 'Desinstalação incompleta' }
# A 1.0 oficial era portátil. Usar seus binários reais em uma instalação de ensaio.
gh release download v1.0.0 --pattern Nexus-Windows-x64.zip --dir artifacts/previous
if ($LASTEXITCODE) { throw 'Release anterior indisponível' }
$zip = 'artifacts/previous/Nexus-Windows-x64.zip'
if ((Get-FileHash $zip).Hash -ne '943022c4c4474ea5292a67c6b3dbb93593de555f29ef6b5f3fe66f683d32e394') { throw 'SHA da versão anterior' }
[IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path $zip).Path, "$PWD\artifacts\baseline")
& $compiler /Qp /DProductVersion=1.0.0 /DPayload=baseline packaging/wpf-setup.iss
if ($LASTEXITCODE) { throw 'Compilação da base' }
Invoke-Setup ./artifacts/setup/Nexus-Setup-1.0.0-x64.exe baseline
Verify-Install '1.0.0'
Set-Content "$root\unrelated.txt" 'preserve'
Invoke-Setup $setup upgrade
Verify-Install '1.1.0'
if ((Get-FileHash "$root\Nexus.dll").Hash -ne (Get-FileHash artifacts/wpf-win-x64/Nexus.dll).Hash) { throw 'Atualização incompleta' }
$p = Start-Process "$root\Nexus.exe" -PassThru
Start-Sleep 10
$p.Refresh()
if ($p.HasExited -or $p.MainWindowTitle -ne 'Nexus' -or !$p.Responding -or !$p.CloseMainWindow() -or !$p.WaitForExit(15000)) { throw 'Reabertura após atualização' }
Invoke-Setup "$root\unins000.exe" uninstall
if ((Get-FileHash $settings).Hash -ne $before -or !(Test-Path "$root\unrelated.txt") -or (Test-Path "$root\Nexus.exe") -or (Test-Path $key) -or (Test-Path $desktop) -or (Test-Path $menu)) { throw 'Falha na preservação ou remoção' }
$hash = (Get-FileHash $setup).Hash.ToLowerInvariant()
"$hash  Nexus-Setup-1.1.0-x64.exe" | Set-Content -Encoding ascii "$setup.sha256"
Write-Host "SHA256 $hash"
"Windows x64 · instalação, ACL, atalhos, navegação, atualização com binários 1.0, reabertura, desinstalação e preservação OK. SHA256 $hash" >> $env:GITHUB_STEP_SUMMARY
