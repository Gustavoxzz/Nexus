$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Somente em runner descartável do GitHub.' }
# Keep the toolchain independent of changes to the preinstalled runner image.
$tools = (New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid()))).FullName
$archive = Join-Path $tools 'innosetup-6.7.1.exe'
$expected = '4d11e8050b6185e0d49bd9e8cc661a7a59f44959a621d31d11033124c4e8a7b0'
Invoke-WebRequest -Uri 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_1/innosetup-6.7.1.exe' -OutFile $archive -MaximumRetryCount 2
if ((Get-FileHash -LiteralPath $archive).Hash -ne $expected) { throw 'Unexpected Inno Setup archive' }
$portable = Join-Path $tools 'portable'
$run = Start-Process -FilePath $archive -Wait -PassThru -ArgumentList @('/PORTABLE=1','/CURRENTUSER','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOICONS',"/DIR=`"$portable`"")
if ($run.ExitCode) { throw "Inno extraction failed $($run.ExitCode)" }
$terms = [IO.File]::ReadAllText("$portable/license.txt").Replace("`r`n","`n").TrimEnd()
if ($terms -cne [IO.File]::ReadAllText((Resolve-Path 'docs/compliance/Inno-Setup-6.7.1.txt').Path).Replace("`r`n","`n").TrimEnd()) { throw 'Review Inno Setup license' }
$compiler = Join-Path $portable 'ISCC.exe'
Write-Host "::notice title=Inno Setup 6.7.1::Archive $expected, license matched, ISCC SHA256 $((Get-FileHash $compiler).Hash)"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:artifacts\InstallGuard.exe packaging\wpf-guard.cs
if ($LASTEXITCODE) { throw 'InstallGuard' }
& $compiler /Qp packaging\wpf-setup.iss
if ($LASTEXITCODE) { throw 'Inno Setup' }
$setup = (Resolve-Path artifacts/setup/Nexus-Setup-1.4.0-x64.exe).Path
Write-Host "Installer signature $((Get-AuthenticodeSignature $setup).Status) / $((Get-Item $setup).Length) bytes"
$root = 'C:\Nexus'
$key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Nexus.Windows.x64_is1'
$desktop = Join-Path ([Environment]::GetFolderPath('CommonDesktopDirectory')) 'Nexus.lnk'
$menu = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Nexus.lnk'
function Invoke-Setup($file, $name) {
    $log = "$env:RUNNER_TEMP\$name.log"
    $extra = if ($name -eq "upgrade") { "/NEXUSREOPEN=1" } else { "" }
    # Only the upgrade leaves a child process running (Nexus). Wait for the full uninstaller tree.
    $p = Start-Process $file -Wait:($name -ne "upgrade") -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART $extra /LOG=`"$log`"" -PassThru
    if ($name -eq "upgrade" -and !$p.WaitForExit(150000)) { throw "Tempo de instalação excedido" }
    if ($p.ExitCode) { Get-Content $log -Tail 28; throw "$name falhou $($p.ExitCode)" }
}
function Verify-Install($version) {
    if ($version -eq '1.4.0') {
        $src = (Resolve-Path 'artifacts/wpf-win-x64/licenses').Path
        $files = @(Get-ChildItem -File -Recurse $src)
        if (!$files.Count) { throw 'Missing notices' }
        foreach ($file in $files) {
            $dest = Join-Path "$root\licenses" ([IO.Path]::GetRelativePath($src,$file.FullName))
            if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $dest).Hash) { throw "Notice mismatch: $dest" }
        }
        python compliance/package_bom.py verify $root
        if ($LASTEXITCODE) { throw 'Dados instalados divergentes do SBOM' }
        Write-Host "Verified $($files.Count) installed notices and metadata files"
    }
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
Verify-Install '1.4.0'
if ($env:RUFUS_SHA) {
    dotnet run --file "$PSScriptRoot/wpf-installed-engine.cs" -c Release
    if ($LASTEXITCODE) {throw 'Installed engines failed'}
}
foreach ($file in Get-ChildItem artifacts/wpf-win-x64 -Recurse -File) {
    $rel = [IO.Path]::GetRelativePath((Resolve-Path artifacts/wpf-win-x64).Path,$file.FullName)
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root $rel)).Hash) { throw "Arquivo divergente $rel" }
}
./packaging/wpf-navigation-smoke.ps1 "$root\Nexus.exe" (Join-Path $env:RUNNER_TEMP 'nexus-wpf.png')
$settings = "$env:APPDATA\Nexus\Wpf\settings.json"
$before = (Get-FileHash $settings).Hash
Invoke-Setup "$root\unins000.exe" remove
for ($i = 0; $i -lt 40 -and (Test-Path $root); $i++) {
    if (!(Get-ChildItem -LiteralPath $root -Force)) { break }
    Start-Sleep -Milliseconds 250
}
if ((Test-Path $root) -and (Get-ChildItem -LiteralPath $root -Force)) { throw 'Pasta ainda ocupada após desinstalação' }
if ((Test-Path "$root\Nexus.exe") -or (Test-Path $key) -or (Test-Path $desktop) -or (Test-Path $menu)) { throw 'Desinstalação incompleta' }
$previous = 'artifacts/previous/Nexus-Setup-1.3.0-x64.exe'
if ((Get-FileHash $previous).Hash -ne 'fc5e307fc5a4a3677d9693ca0e5c8bf583fd17e02598ee032cf81c806963b2ad') { throw 'SHA da versão anterior' }
Invoke-Setup (Resolve-Path $previous).Path baseline
Verify-Install '1.3.0'
Set-Content "$root\unrelated.txt" 'preserve'
$profileRoot = Split-Path $settings
$historyTest = Join-Path $profileRoot 'Operations/preservation.test'
New-Item -ItemType Directory -Force (Split-Path $historyTest) | Out-Null
Set-Content -LiteralPath $historyTest -Value 'preserve'
$historyHash = (Get-FileHash $historyTest).Hash
Invoke-Setup $setup upgrade
Verify-Install '1.4.0'
if ($env:RUFUS_SHA) {
    dotnet run --file "$PSScriptRoot/wpf-installed-engine.cs" -c Release
    if ($LASTEXITCODE) {throw 'Installed engines failed'}
}
if ((Get-FileHash "$root\Nexus.dll").Hash -ne (Get-FileHash artifacts/wpf-win-x64/Nexus.dll).Hash) { throw 'Atualização incompleta' }
Start-Sleep 12
$p = Get-Process Nexus -ErrorAction Stop
if ($p.Path -ne "$root\Nexus.exe") { throw "Reabertura automática incorreta" }
$p.Refresh()
if ($p.HasExited -or $p.MainWindowTitle -ne 'Nexus' -or !$p.Responding -or !$p.CloseMainWindow() -or !$p.WaitForExit(15000)) { throw 'Reabertura após atualização' }
Invoke-Setup "$root\unins000.exe" uninstall
if ((Get-FileHash $historyTest).Hash -ne $historyHash -or (Get-FileHash $settings).Hash -ne $before -or !(Test-Path "$root\unrelated.txt") -or (Test-Path "$root\Nexus.exe") -or (Test-Path $key) -or (Test-Path $desktop) -or (Test-Path $menu)) { throw 'Falha na preservação ou remoção' }
$hash = (Get-FileHash $setup).Hash.ToLowerInvariant()
"$hash  Nexus-Setup-1.4.0-x64.exe" | Set-Content -Encoding ascii "$setup.sha256"
Write-Host "SHA256 $hash"
Write-Host "::notice title=Internal Inno x64::$hash $((Get-Item $setup).Length) bytes $((Get-AuthenticodeSignature $setup).Status)"
"Windows x64 · instalação, ACL, atalhos, navegação, atualização com instalador oficial 1.3.0, reabertura, desinstalação e preservação OK. SHA256 $hash" >> $env:GITHUB_STEP_SUMMARY
