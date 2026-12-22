param([Parameter(Mandatory)] [string] $Executable)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Executable).Path
$process = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -PassThru
try {
    Start-Sleep -Seconds 15
    $process.Refresh()
    if ($process.HasExited) { throw "Application terminated during startup with exit code $($process.ExitCode): $exe" }
    if ($process.MainWindowHandle -eq [IntPtr]::Zero) { throw "Application has no main window after startup: $exe" }
    Write-Host "Application process remained running: $exe (PID $($process.Id))"
} finally {
    if (-not $process.HasExited) {
        [void]$process.CloseMainWindow()
        if (-not $process.WaitForExit(5000)) { Stop-Process -Id $process.Id -Force }
    }
}
