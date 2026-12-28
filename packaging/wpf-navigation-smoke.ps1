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
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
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
    function Capture([string]$path) {
        $rect = [NexusSmokeNative+RECT]::new()
        if (-not [NexusSmokeNative]::GetWindowRect($p.MainWindowHandle, [ref]$rect)) { throw 'Não foi possível medir a janela.' }
        $bmp = [System.Drawing.Bitmap]::new($rect.Right-$rect.Left, $rect.Bottom-$rect.Top)
        $g = [System.Drawing.Graphics]::FromImage($bmp); $dc = $g.GetHdc()
        try { if (-not [NexusSmokeNative]::PrintWindow($p.MainWindowHandle, $dc, 2)) { throw 'Captura da janela falhou.' } }
        finally { $g.ReleaseHdc($dc); $g.Dispose() }
        try { $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png) } finally { $bmp.Dispose() }
    }
    Capture $Screenshot
    if ($p.MainWindowTitle -ne 'Nexus') { throw "Título inesperado: $($p.MainWindowTitle)" }
    (Node 'OpenAbout').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    $nameProperty = [System.Windows.Automation.AutomationElement]::NameProperty
    $title = [System.Windows.Automation.PropertyCondition]::new($nameProperty, 'Sobre o Nexus')
    $credit = [System.Windows.Automation.PropertyCondition]::new($nameProperty, 'Criado e desenvolvido por Gustavo Stelzer')
    $scope = [System.Windows.Automation.TreeScope]::Descendants
    for ($i=0; $i -lt 20; $i++) {
        Start-Sleep -Milliseconds 250
        $about = $window.FindFirst($scope, $title)
        if (!$about) { $about = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, $title) }
        if ($about -and $about.Current.ProcessId -eq $p.Id -and $about.FindFirst($scope, $credit)) { break }
    }
    if (!$about -or $about.Current.ProcessId -ne $p.Id -or !$about.FindFirst($scope, $credit)) { throw 'Crédito ausente em Sobre' }
    $about.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Write-Host 'Sobre OK: Gustavo Stelzer'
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
            if ($expected) {
                Start-Sleep -Milliseconds 1200
                Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-light.png')
            }
            Write-Host "Tema persistido: LightTheme=$expected"
        }
    }
    if ($env:GITHUB_ACTIONS -eq 'true') {
        $pin = (Node 'PinTool').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
        $pin.Invoke()
        [void](Node 'QuickNavDash')
        if ('NavDash' -notin (Get-Content -Raw $settings | ConvertFrom-Json).Favorites) { throw 'Favorito não persistiu' }
        $pin.Invoke()
        Start-Sleep -Milliseconds 500
        if ('NavDash' -in (Get-Content -Raw $settings | ConvertFrom-Json).Favorites) { throw 'Favorito não removido' }
        $search = (Node 'ToolSearch').GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
        $search.SetValue('setores')
        $result = (Node 'QuickNavBench').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
        $result.Invoke()
        Start-Sleep -Milliseconds 600
        if (!(Node 'NavBench').GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected) { throw 'A busca não abriu o benchmark' }
        OpenPage 'NavDash'
        OpenPage 'MetricTemp'
        OpenPage 'MetricLoad'
        Write-Host 'Busca, atalhos, favoritos e seleção de métricas OK'
    }
    OpenPage 'NavWindows'
    foreach ($tab in @('TabDebloat','TabSoftware','TabPrivacy','TabOptimize','TabGaming','TabCustom','TabHistory','TabUpdates','TabDebloat')) {
        for ($i = 0; $i -lt 60 -and !(Node $tab).Current.IsEnabled; $i++) { Start-Sleep -Milliseconds 250 }
        OpenPage $tab
        if ($tab -eq 'TabUpdates') {
            foreach ($control in @('WinCheck','WinDownload','WinRelease','WinForget','WinCopy','WinConnection')) { [void](Node $control) }
            if ((Node 'WinVersion').Current.Name -notlike 'Instalada 1.4.0*') { throw 'Versão instalada divergente' }
            (Node 'WinCheck').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
            for ($i=0; $i -lt 70; $i++) {
                Start-Sleep -Milliseconds 500
                if ((Node 'WinConnection').Current.Name -like '*GitHub acessível*') { break }
            }
            if ($i -ge 70) { throw (Node 'WinConnection').Current.Name }
            Write-Host 'Atualizador público · versão, consulta anônima e controles OK'
        }
        if ($tab -eq 'TabSoftware') {
            for ($i = 0; $i -lt 60 -and !(Node 'WinRefresh').Current.IsEnabled; $i++) { Start-Sleep -Milliseconds 250 }
            if ((Node 'WinStatus').Current.Name -notlike '96 aplicativos*') { throw 'Catálogo não carregado' }
            Start-Sleep -Milliseconds 650
            [void](Node 'StoreRows')
            [void](Node 'BrandLogo.Valve.Steam')
            [void](Node 'BrandLogo.Blizzard.BattleNet')
            Write-Host 'Logos carregados nos cards Steam e Battle.net'
            Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-software.png')
            $theme = (Node 'BtnTheme').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
            $theme.Invoke()
            Start-Sleep -Milliseconds 850
            Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-software-light.png')
            $theme.Invoke()
            Start-Sleep -Milliseconds 750
            foreach ($appid in @('Valve.Steam','GOG.Galaxy')) {
                (Node $appid).GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle()
                Start-Sleep -Milliseconds 350
            }
            Write-Host (Node 'StoreCount').Current.Name
            if ((Node 'StoreCount').Current.Name -notlike '*2 selecionados') { throw 'Seleção em cards' }
            $switch = (Node 'ChangeView').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
            $switch.Invoke()
            Start-Sleep -Milliseconds 400
            if ($env:GITHUB_ACTIONS -eq 'true' -and !(Get-Content -Raw $settings | ConvertFrom-Json).CompactCatalog) { throw 'Lista não persistida' }
            $selection = (Node 'WinPackages').GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern)
            if ($selection.Current.GetSelection().Length -ne 2) { throw 'Seleção perdida na troca de visualização' }
            $find = (Node 'WindowsSearch').GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
            $find.SetValue('Valve.Steam')
            Start-Sleep -Milliseconds 650
            $table = (Node 'WinPackages').GetCurrentPattern([System.Windows.Automation.GridPattern]::Pattern)
            if ($table.Current.RowCount -ne 1) { throw 'Filtro do Software Center' }
            $find.SetValue('')
            Start-Sleep -Milliseconds 500
            $switch.Invoke()
            Start-Sleep -Milliseconds 350
            [void](Node 'StoreRows')
            if ($env:GITHUB_ACTIONS -eq 'true' -and (Get-Content -Raw $settings | ConvertFrom-Json).CompactCatalog) { throw 'Cards não persistidos' }
            Write-Host 'Software Center OK: 96 aplicativos e pesquisa local'
        }
    }
    if ($env:GITHUB_ACTIONS -eq 'true') {
        $refresh = (Node 'WinRefresh').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
        $refresh.Invoke()
        Start-Sleep -Milliseconds 750
        for ($i=0; $i -lt 240 -and !(Node 'WinRefresh').Current.IsEnabled; $i++) { Start-Sleep -Milliseconds 500 }
        $state = (Node 'WinStatus').Current.Name
        if ($state -notmatch '^[1-9][0-9]* itens') { throw "Inventário não confirmado: $state" }
        Write-Host "Inventário real somente leitura: $state"
        $search = (Node 'WindowsSearch').GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
        $search.SetValue('Microsoft')
        $search.SetValue('')
        Start-Sleep -Milliseconds 500
        Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-windows.png')
    }
    OpenGroup 'GrpExplode'
    foreach ($id in @('NavSystem','NavSensors','NavGpu','NavDisks','NavEnergy','NavNet')) { OpenPage $id }
    OpenPage 'NavSensors'
    $filter = (Node 'SensorSearch').GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
    $filter.SetValue('CPU')
    if ($filter.Current.Value -ne 'CPU') { throw 'Busca local não recebeu o texto' }
    $filter.SetValue('')
    OpenGroup 'GrpPerf'
    OpenPage 'NavBench'
    OpenPage 'NavStress'
    (Node 'CheckStress').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    $diagTitle = [System.Windows.Automation.PropertyCondition]::new($nameProperty, 'Diagnóstico da CPU')
    $copyText = [System.Windows.Automation.PropertyCondition]::new($nameProperty, 'Copiar relatório')
    for ($i=0; $i -lt 60; $i++) {
        Start-Sleep -Milliseconds 250
        $diag = $window.FindFirst($scope, $diagTitle)
        if (!$diag) { $diag = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, $diagTitle) }
        if ($diag -and $diag.Current.ProcessId -eq $p.Id -and $diag.FindFirst($scope,$copyText)) { break }
    }
    if (!$diag -or $diag.Current.ProcessId -ne $p.Id -or !$diag.FindFirst($scope,$copyText)) { throw 'Pré-verificação ausente' }
    $diag.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Start-Sleep -Milliseconds 400
    if ((Node 'BtnStress').Current.Name -ne 'INICIAR') { throw 'Estado inesperado após diagnóstico' }
    $log = Join-Path $env:LOCALAPPDATA 'Nexus/Logs/nexus.log'
    if (!(Test-Path $log) -or (Get-Content -Raw $log) -notmatch '\[sensors\]') { throw 'Log de diagnóstico ausente' }
    Write-Host 'Pré-verificação sem carga OK'
    OpenPage 'NavOc'
    OpenGroup 'GrpGames'
    foreach ($id in @('NavLauncher','NavGameBoost','NavOverlay')) {
        OpenPage $id
        if ($id -eq 'NavGameBoost') {
            foreach ($k in 0..4) { [void](Node "Pref$k") }
        }
    }
    OpenGroup 'GrpTools'
    OpenPage 'NavDeployment'
    if ((Node 'SideVersion').Current.Name -ne 'v1.4.0') { throw 'Versão lateral incorreta' }
    Write-Host "Deployment DPI $([NexusSmokeNative]::GetDpiForWindow($p.MainWindowHandle))"
    Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-deploy0.png')
    $names = @('Nexus Gaming','Personalizado')
    foreach ($choice in 0,1) {
        (Node "Preset$choice").GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 400
        if ((Node 'DeployProfile').Current.Name -ne $names[$choice]) { throw "Perfil divergente $choice" }
    }
    (Node 'BtnTheme').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 900
    Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-deploy-light.png')
    (Node 'BtnTheme').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 900
    foreach ($i in 1..7) {
        (Node "Deploy$i").GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 350
        if ($i -in 1,2,3,4,5,6,7) { Capture (Join-Path $env:RUNNER_TEMP "nexus-wpf-deploy$i.png") }
        if ($i -eq 4 -and (Node 'Editor').GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value -notlike '*pt-BR*') { throw 'Prévia ausente' }
        if ($i -eq 5) {
            (Node 'CheckAnswer').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
            Start-Sleep -Milliseconds 400
            if ((Node 'DeployResult').Current.Name -notlike 'XML corresponde*') { throw 'Validação ausente' }
        }
    }
    if ((Node 'WriteButton').Current.IsEnabled) { throw 'Gravação sem plano' }
    OpenPage 'NavBootCreator'
    if ((Node 'WriteButton').Current.IsEnabled) { throw 'Gravação independente sem plano' }
    Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-deploy-boot.png')
    OpenPage 'NavOptimize'
    $null = Node 'BoostTitle'
    Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-boost.png')
    foreach ($i in 0..5) {
        $tab = Node "BoostTab$i"
        $tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 180
    }
    Write-Host 'Nexus Boost · seis seções abertas sem aplicar ajustes'
    foreach ($id in @('NavStartup','NavApps','NavDriver','NavInteg')) { OpenPage $id }
    foreach ($route in @('Startup','Updates','Debloat','Temp','Restore')) {
        OpenPage 'NavDash'
        [void](Node 'DashTemp')
        [void](Node 'DashRestore')
        (Node "Dash$route").GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 700
        $targets = if ($route -eq 'Startup') { 'NavStartup' } elseif ($route -eq 'Temp') { 'NavWindows','TabOptimize' } elseif ($route -eq 'Restore') { 'NavWindows','TabHistory' } else { 'NavWindows', "Tab$route" }
        foreach ($target in $targets) {
            if (!(Node $target).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected) { throw "Destino incorreto: $target" }
        }
        Write-Host "Atalho OK: $route"
    }
    OpenGroup 'GrpMaker'
    foreach ($id in @('NavMakerPorts','NavMakerDrv')) { OpenPage $id }
    OpenPage 'NavDash'
    if ($env:GITHUB_ACTIONS -eq 'true') {
        OpenPage 'NavDeployment'
        $transform = $window.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
        $transform.Resize(980,620)
        Start-Sleep -Milliseconds 1000
        Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-deploy-compact.png')
        OpenPage 'NavDash'
        Capture (Join-Path $env:RUNNER_TEMP 'nexus-wpf-compact.png')
    }
    $p.Refresh()
    if ($p.HasExited -or -not $p.Responding) { throw 'A janela deixou de responder.' }
} finally {
    $p.Refresh()
    if (-not $p.HasExited) { [void]$p.CloseMainWindow(); if (-not $p.WaitForExit(8000)) { Stop-Process -Id $p.Id -Force; throw 'Fechamento não respondeu' } }
}
