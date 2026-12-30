# Execute the upstream TestHashes unit tests in a disposable clone only.
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or !$IsWindows) {throw 'Hosted Windows only'}
$src=(Resolve-Path $env:NEXUS_NATIVE_BUILD).Path
if ((Split-Path $src) -ne (Resolve-Path $env:TEMP).Path -or (Split-Path $src -Leaf) -notmatch '^Nexus-Rufus-[0-9a-f]{32}$') {throw 'Untrusted path'}
if ((git -C $src rev-parse HEAD) -ne 'bed2c33669048a432c7135441d8cbcae72fd315f') {throw 'Version mismatch'}
$first=Get-FileHash artifacts/engines/Rufus/rufus.exe
# Compile the original vectors without keyboard automation. No change to the original output above.
$main="$src/src/rufus.c"
$hash="$src/src/hash.c"
$encoding=[Text.Encoding]::Latin1
$text=[IO.File]::ReadAllText($main,$encoding)
if ([regex]::Matches($text,'int WINAPI WinMain\(').Count -ne 2) {throw 'Unexpected upstream entry point'}
$text=$text.Replace('int WINAPI WinMain(','int WINAPI UntouchedGuiEntry(')
$text+="`n"+[IO.File]::ReadAllText("$PSScriptRoot/native-checks.c")
[IO.File]::WriteAllText($main,$text,$encoding)
[IO.File]::AppendAllText("$src/src/format.c","`n"+[IO.File]::ReadAllText("$PSScriptRoot/dd-check.inc"),$encoding)
$text=[IO.File]::ReadAllText($hash,$encoding)
if (!$text.Contains('#if defined(_DEBUG) || defined(TEST) || defined(ALPHA)')) {throw 'TestHashes not available'}
[IO.File]::WriteAllText($hash,"#define TEST 1`n"+$text,$encoding)
& $env:NEXUS_MSBUILD "$src/rufus.sln" /m:2 /v:minimal /p:Platform=x64 /p:Configuration=Release /p:PlatformToolset=$env:NEXUS_TOOLSET /p:ImportDirectoryBuildProps=false /p:ImportDirectoryBuildTargets=false
if ($LASTEXITCODE) {throw 'Hash test build'}
# Give the original engine file fixtures only. No connected device is passed to the test harness.
$fixtures=New-Item -ItemType Directory -Path "$src/testdata"
Copy-Item "$src/res/loc/test/*.iso" $fixtures.FullName
python "$PSScriptRoot/fixtures.py" $fixtures.FullName
if ($LASTEXITCODE) {throw 'Compressed image fixtures'}
& "$env:SystemRoot/System32/dism.exe" /Capture-Image "/ImageFile:$fixtures/fixture.wim" "/CaptureDir:$fixtures/plain" /Name:NexusFixture /Compress:none
if ($LASTEXITCODE) {throw 'WIM data fixture'}
Copy-Item "$src/res/loc/embedded.loc" $fixtures.FullName
$failed=@()
foreach ($case in 'vectors','records','images','wim','dd0','dd1','dd2','dd3','dd4','dd5') {
    $p=Start-Process "$src/x64/Release/rufus.exe" -WorkingDirectory $fixtures.FullName -ArgumentList $case -PassThru -Wait
    if ($p.ExitCode -ne 0) {
        Write-Host "::error title=Native $case::Exit $($p.ExitCode)"
        $failed+=$case
    } else {Write-Host "PASS native $case"}
    $p.Dispose()
}
if ($failed.Count) {throw "Native failures $failed"}
& "$env:SystemRoot/System32/dism.exe" /Get-ImageInfo "/ImageFile:$fixtures/part.swm" /Index:1
if ($LASTEXITCODE) {throw 'Rufus SWM output unreadable'}
Write-Host 'PASS 11 boot records written and compared on file, 7 raw/compressed image checks and WIM to single SWM verified'
if ((Get-FileHash $first.Path).Hash -ne $first.Hash) {throw 'Pristine output changed'}
Write-Host 'PASS upstream TestHashes: 16 vectors, 5 original ISO reader checks, file write/readback, cancellation and invalid handle. Pristine binary unchanged.'
