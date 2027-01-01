# Internal, read-only guest boot tests. Called after extraction-test.ps1 has
# detached all disposable disks. No uploaded VM images, host drives or network.
$ErrorActionPreference='Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true') { throw 'Hosted Windows only' }
$work=New-Item -ItemType Directory (Join-Path $env:RUNNER_TEMP 'boot-test')
$archive=Join-Path $work.FullName 'qemu.exe'
$sha='ce9e978ccf715a9cb987c7097ce7e99eb60567af771672eb215895943e89e3e0fa86dafa21394cd4dcfcb9b3f796515c43daa3dd1bef8983917bcc0466a6d2c8'
curl.exe -fsSL --retry 1 --max-time 240 https://qemu.weilnetz.de/w64/qemu-w64-setup-20261218.exe -o $archive
if ($LASTEXITCODE -or (Get-FileHash $archive -Algorithm SHA512).Hash -ne $sha) {throw 'QEMU integrity'}
7z.exe x -y "-o$work/qemu" $archive | Out-Null
if ($LASTEXITCODE) {throw 'QEMU extraction'}
$qemu=Join-Path $work.FullName 'qemu'
# Use a matched 4 MiB OVMF pair. The Windows QEMU archive has no matching
# uncompressed variable store. Verify both images and the whole package.
curl.exe -fsSL --retry 2 --max-time 45 https://deb.debian.org/debian/pool/main/e/edk2/ovmf_2025.02-8+deb13u1_all.deb -o "$work/ovmf.deb"
if ($LASTEXITCODE) {throw 'OVMF download'}
python "$PSScriptRoot/ovmf.py" $work.FullName
if ($LASTEXITCODE) {throw 'OVMF extraction'}
$code=Get-Item "$work/OVMF_CODE_4M.fd"
$vars=Get-Item "$work/OVMF_VARS_4M.fd"
Write-Host "OVMF $($code.Name) $($code.Length) + $($vars.Name) $($vars.Length)"
function Test-Guest([string]$name,[string]$image,[int]$expected,[bool]$uefi) {
    $start=[Diagnostics.ProcessStartInfo]::new("$qemu/qemu-system-x86_64.exe")
    $start.WorkingDirectory=$qemu
    $start.UseShellExecute=$false
    $params=@('-machine','pc,accel=tcg','-smp','1','-m','256','-nodefaults','-display','none','-nic','none',
         '-serial','none','-monitor','none','-no-reboot','-device','isa-debug-exit,iobase=0xf4,iosize=0x04')
    if ($uefi) {
        # EDK II ships separate code and variables. Each VM gets its own fresh
        # store. The firmware image is immutable, and all media use snapshots.
        $store="$image.vars.fd"
        [IO.File]::Copy($vars.FullName,$store,$false)
        $params+=@('-drive',"if=pflash,unit=0,format=raw,readonly=on,file=$($code.FullName)",
            '-drive',"if=pflash,unit=1,format=raw,file=$store",'-device','VGA',
            '-drive',"file=$image,format=raw,if=none,id=stick,snapshot=on",'-device','qemu-xhci',
            '-device','usb-storage,drive=stick,removable=on,bootindex=1')
    } else {
        $params+=@('-drive',"file=$image,format=raw,if=ide,index=0,snapshot=on",'-boot','c')
    }
    foreach ($arg in $params) {$start.ArgumentList.Add($arg)}
    $p=[Diagnostics.Process]::Start($start)
    try {
        if (!$p.WaitForExit(55000)) {$p.Kill($true);$p.WaitForExit();throw "Boot timeout $name"}
        if ($p.ExitCode -ne $expected) {throw "Unexpected guest exit $name $($p.ExitCode), expected $expected"}
        Write-Host "::notice title=$name::PASS actual guest exit $expected"
    } finally {$p.Dispose()}
}

Copy-Item "$env:RUNNER_TEMP/probe/embedded.loc" $work.FullName
Invoke-Native $work.FullName '' 0 77
if ((Get-FileHash "$work/legacy.img").Hash -ne (Get-FileHash "$work/boot.raw").Hash) {throw 'Original WriteDrive mismatch'}
Invoke-Native $work.FullName '' 50 77
Test-Guest 'SeaBIOS + Rufus WriteMBR and WriteDrive' "$work/boot.raw" 85 $false

$failed=@()
foreach ($layout in 'GPT','MBR') {
    $image="$work/$layout.raw"
    & "$qemu/qemu-img.exe" convert -f vhdx -O raw "$env:RUNNER_TEMP/$layout-boot.vhdx" $image
    if ($LASTEXITCODE -or (Get-Item $image).Length -ne 256MB) {throw "Convert $layout"}
    if ($layout -eq 'MBR') {
        # Only the detached raw copy gets a second partition for the exact
        # UEFI:NTFS resource from the pinned Rufus tree. Never a device path.
        $helper=[IO.File]::ReadAllBytes((Resolve-Path "$PSScriptRoot/../../upstream/rufus/res/uefi/uefi-ntfs.img").Path)
        if ($helper.Length -ne 1MB) {throw 'Unexpected helper size'}
        $file=[IO.File]::Open($image,'Open','ReadWrite','None')
        try {
            $sector=[byte[]]::new(512)
            $file.ReadExactly($sector,0,512)
            if ($sector[450] -ne 7 -or ($sector[462..509] | Where-Object {$_ -ne 0})) {throw 'Not a single NTFS partition'}
            $sector[466]=0xef
            [BitConverter]::GetBytes([int](256MB/512)).CopyTo($sector,470)
            [BitConverter]::GetBytes([int]($helper.Length/512)).CopyTo($sector,474)
            $file.Position=256MB
            $file.Write($helper,0,$helper.Length)
            $file.Position=0
            $file.Write($sector,0,512)
        } finally {$file.Dispose()}
    }
    try {Test-Guest "OVMF $layout + exact XML on boot volume" $image 87 $true}
    catch {$failed+=$_.Exception.Message; Write-Warning $_.Exception.Message}
}
if ($failed.Count) {throw ($failed -join " / ")}
