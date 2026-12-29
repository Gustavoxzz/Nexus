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
$text+=@'

extern int TestHashes(void);
static int check_read(const char* image, const char* member, uint32_t length, const char* prefix) {
    uint8_t* data = NULL;
    uint32_t size = ReadISOFileToBuffer(image, member, &data);
    int error = size != length || (length && (!data || memcmp(data, prefix, strlen(prefix)) != 0));
    free(data);
    return error;
}
int WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR c,int d) {
    int result = TestHashes();
    if (result != 0) return result;
    if (check_read("windows_to_go.iso", "/readme.txt", 74, "This is a NO")) return 101;
    if (check_read("menu_c32_test.iso", "/isolinux.cfg", 50, "DEFAULT menu")) return 102;
    if (check_read("esp_test.iso", "/efi/boot/bootx64.efi", 23552, "MZ")) return 103;
    if (check_read("casper_test.iso", "/absent.txt", 0, "")) return 104;
    if (check_read("absent.iso", "/readme.txt", 0, "")) return 105;
    return 0;
}
'@
[IO.File]::WriteAllText($main,$text,$encoding)
$text=[IO.File]::ReadAllText($hash,$encoding)
if (!$text.Contains('#if defined(_DEBUG) || defined(TEST) || defined(ALPHA)')) {throw 'TestHashes not available'}
[IO.File]::WriteAllText($hash,"#define TEST 1`n"+$text,$encoding)
& $env:NEXUS_MSBUILD "$src/rufus.sln" /m:2 /v:minimal /p:Platform=x64 /p:Configuration=Release /p:PlatformToolset=$env:NEXUS_TOOLSET /p:ImportDirectoryBuildProps=false /p:ImportDirectoryBuildTargets=false
if ($LASTEXITCODE) {throw 'Hash test build'}
$p=Start-Process "$src/x64/Release/rufus.exe" -WorkingDirectory "$src/res/loc/test" -PassThru -Wait
if ($p.ExitCode -ne 0) {throw "TestHashes (1..16) or ISO fixture (101..105) error $($p.ExitCode)"}
if ((Get-FileHash $first.Path).Hash -ne $first.Hash) {throw 'Pristine output changed'}
Write-Host 'PASS upstream TestHashes: 16 vectors and 5 original ISO reader checks. Pristine binary unchanged.'
