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
$text+="`nextern int TestHashes(void);`nint WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR c,int d){return TestHashes();}`n"
[IO.File]::WriteAllText($main,$text,$encoding)
$text=[IO.File]::ReadAllText($hash,$encoding)
if (!$text.Contains('#if defined(_DEBUG) || defined(TEST) || defined(ALPHA)')) {throw 'TestHashes not available'}
[IO.File]::WriteAllText($hash,"#define TEST 1`n"+$text,$encoding)
& $env:NEXUS_MSBUILD "$src/rufus.sln" /m:2 /v:minimal /p:Platform=x64 /p:Configuration=Release /p:PlatformToolset=$env:NEXUS_TOOLSET /p:ImportDirectoryBuildProps=false /p:ImportDirectoryBuildTargets=false
if ($LASTEXITCODE) {throw 'Hash test build'}
$p=Start-Process "$src/x64/Release/rufus.exe" -PassThru -Wait
if ($p.ExitCode -ne 0) {throw "TestHashes error count $($p.ExitCode)"}
if ((Get-FileHash $first.Path).Hash -ne $first.Hash) {throw 'Pristine output changed'}
Write-Host 'PASS upstream TestHashes: 16 vectors. Pristine binary unchanged.'
