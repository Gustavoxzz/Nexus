function Invoke-Native([string]$folder,[string]$iso,[int]$expected,[byte]$op=84,[string]$executable="$env:RUNNER_TEMP/probe/Nexus.RufusLab.exe") {
    $si=[Diagnostics.ProcessStartInfo]::new($executable)
    $si.WorkingDirectory=$folder
    $si.UseShellExecute=$false
    $si.RedirectStandardInput=$true
    $si.RedirectStandardOutput=$true
    $si.Environment['NEXUS_LOCAL_IMAGE']=$iso
    $p=[Diagnostics.Process]::Start($si)
    try {
        $p.StandardInput.BaseStream.WriteByte($op)
        $p.StandardInput.Close()
        if (!$p.WaitForExit(120000)) { $p.Kill(); $p.WaitForExit(); throw 'Native timeout' }
        if ($p.ExitCode -ne $expected) { throw "Native operation $op returned $($p.ExitCode), expected $expected" }
    } finally { $p.Dispose() }
}
