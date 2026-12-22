param([Parameter(Mandatory)] [string] $Executable, [Parameter(Mandatory)] [string] $Screenshot)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class NexusSmokeNative {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
}
"@
$exe = (Resolve-Path -LiteralPath $Executable).Path
$p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -PassThru
try {
    for ($i=0; $i -lt 60; $i++) { Start-Sleep -Seconds 1; $p.Refresh(); if ($p.HasExited) { throw "Nexus encerrou com código $($p.ExitCode)" }; if ($p.MainWindowHandle -ne [IntPtr]::Zero) { break } }
    if ($p.MainWindowHandle -eq [IntPtr]::Zero) { throw 'Janela principal não abriu.' }
    Start-Sleep -Seconds 8
    $window = [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
    if ($null -eq $window) { throw 'Janela não acessível pela automação do Windows.' }
    function Node([string] $id) {
        $condition = [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
        for ($i=0; $i -lt 30; $i++) {
            $element = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
            if ($null -ne $element) { return $element }
            Start-Sleep -Milliseconds 500
        }
        throw "Controle de navegação não encontrado: $id"
    }
    function OpenGroup([string] $id) {
        $pattern = (Node $id).GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
        if ($pattern.Current.ToggleState -ne [System.Windows.Automation.ToggleState]::On) { $pattern.Toggle(); Start-Sleep -Milliseconds 400 }
    }
    function OpenPage([string] $id) {
        $pattern = (Node $id).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
        $pattern.Select(); Start-Sleep -Milliseconds 500
        if (-not $pattern.Current.IsSelected) { throw "Página não selecionada: $id" }
        Write-Host "Navegação OK: $id"
    }
    $rect = [NexusSmokeNative+RECT]::new()
    if (-not [NexusSmokeNative]::GetWindowRect($p.MainWindowHandle, [ref]$rect)) { throw 'Não foi possível medir a janela.' }
    $bmp = [System.Drawing.Bitmap]::new($rect.Right-$rect.Left, $rect.Bottom-$rect.Top)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $dc = $g.GetHdc()
    try { if (-not [NexusSmokeNative]::PrintWindow($p.MainWindowHandle, $dc, 2)) { throw 'Captura da janela falhou.' } }
    finally { $g.ReleaseHdc($dc); $g.Dispose() }
    try { $bmp.Save($Screenshot, [System.Drawing.Imaging.ImageFormat]::Png) } finally { $bmp.Dispose() }
    if ($p.MainWindowTitle -ne 'Nexus') { throw "Título inesperado: $($p.MainWindowTitle)" }
    OpenPage 'NavDash'
    # Exercitar a gravação de preferências apenas no perfil descartável do CI.
    if ($env:GITHUB_ACTIONS -eq 'true') {
        $settings = Join-Path $env:APPDATA 'Nexus/Wpf/settings.json'
        if (Test-Path $settings) { throw 'Perfil de teste não está limpo.' }
        foreach ($expected in @($true, $false)) {
            $theme = (Node 'BtnTheme').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
            $theme.Invoke()
            for ($i=0; $i -lt 30; $i++) {
                Start-Sleep -Milliseconds 200
                if ((Test-Path $settings) -and (Get-Content -Raw $settings | ConvertFrom-Json).LightTheme -eq $expected) { break }
            }
            if ($i -eq 30) { throw "Preferência de tema não persistida: $expected" }
            Write-Host "Tema persistido: LightTheme=$expected"
        }
    }
    OpenGroup 'GrpExplode'
    foreach ($id in @('NavSystem','NavSensors','NavGpu','NavDisks','NavEnergy','NavNet')) { OpenPage $id }
    OpenGroup 'GrpPerf'
    foreach ($id in @('NavBench','NavStress','NavOc')) { OpenPage $id }
    OpenGroup 'GrpGames'
    foreach ($id in @('NavLauncher','NavGames','NavBottleneck','NavOverlay')) { OpenPage $id }
    OpenGroup 'GrpTools'
    foreach ($id in @('NavOptimize','NavStartup','NavApps','NavDriver','NavInteg')) { OpenPage $id }
    OpenGroup 'GrpMaker'
    foreach ($id in @('NavMakerPorts','NavMakerDrv')) { OpenPage $id }
    OpenPage 'NavDash'
    $p.Refresh()
    if ($p.HasExited -or -not $p.Responding) { throw 'A janela deixou de responder.' }
} finally {
    $p.Refresh()
    if (-not $p.HasExited) { [void]$p.CloseMainWindow(); if (-not $p.WaitForExit(8000)) { Stop-Process -Id $p.Id -Force } }
}
