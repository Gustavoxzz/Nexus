$ErrorActionPreference='Stop'
$kits=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
$dxc=Get-ChildItem "$kits\10.*\x64\dxc.exe" -File | Sort-Object FullName -Descending | Select-Object -First 1
if (!$dxc) { throw 'Instale o Windows SDK com DXC x64 na máquina de build.' }
$dir=Join-Path $PSScriptRoot '..\src\Nexus.Wpf'
New-Item -ItemType Directory -Force "$dir\obj" | Out-Null
& $dxc.FullName -E Main -T cs_6_5 -O3 -Fo "$dir\obj\NexusRay.dxil" "$dir\NexusRay.hlsl"
if ($LASTEXITCODE) { throw 'Falha ao compilar DXR 1.1 / Shader Model 6.5' }
Write-Host "DXR compilado pelo Windows SDK · $($dxc.VersionInfo.FileVersion)"
