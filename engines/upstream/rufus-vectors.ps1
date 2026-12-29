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
// Only accept a brand new, automatically deleted regular file in the disposable fixture folder.
static int write_check(void) {
    DWORD n = 0;
    unsigned char readback[512], block[512] = { 0x5a, 0x73 };
    HANDLE f = CreateFileW(L"nexus-check.tmp", GENERIC_WRITE | GENERIC_READ, 0, NULL,
        CREATE_NEW, FILE_ATTRIBUTE_TEMPORARY | FILE_FLAG_DELETE_ON_CLOSE, NULL);
    if (f == INVALID_HANDLE_VALUE) return 106;
    int result = 107;
    if (GetFileType(f) != FILE_TYPE_DISK) goto done;
    if (!WriteFileWithRetry(f, block, sizeof(block), &n, 1) || n != sizeof(block)) goto done;
    if (SetFilePointer(f, 0, NULL, FILE_BEGIN) != 0) goto done;
    if (!ReadFile(f, readback, sizeof(readback), &n, NULL) || n != sizeof(block) || memcmp(block, readback, n)) goto done;
    ErrorStatus = RUFUS_ERROR(ERROR_CANCELLED);
    if (WriteFileWithRetry(f, block, sizeof(block), &n, 1) || GetFileSize(f, NULL) != sizeof(block)) goto done;
    ErrorStatus = 0;
    if (WriteFileWithRetry(INVALID_HANDLE_VALUE, block, sizeof(block), &n, 1)) goto done;
    result = 0;
done:
    CloseHandle(f);
    return result;
}
int WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR c,int d) {
    int result = TestHashes();
    if (result != 0) return result;
    if (check_read("windows_to_go.iso", "/readme.txt", 74, "This is a NO")) return 101;
    if (check_read("menu_c32_test.iso", "/ISOLINUX.CFG", 50, "DEFAULT menu")) return 102;
    if (check_read("esp_test.iso", "/EFI/Boot/bootx64.efi", 23552, "MZ")) return 103;
    if (check_read("casper_test.iso", "/absent.txt", 0, "")) return 104;
    if (check_read("absent.iso", "/readme.txt", 0, "")) return 105;
    return write_check();
}
'@
[IO.File]::WriteAllText($main,$text,$encoding)
$text=[IO.File]::ReadAllText($hash,$encoding)
if (!$text.Contains('#if defined(_DEBUG) || defined(TEST) || defined(ALPHA)')) {throw 'TestHashes not available'}
[IO.File]::WriteAllText($hash,"#define TEST 1`n"+$text,$encoding)
& $env:NEXUS_MSBUILD "$src/rufus.sln" /m:2 /v:minimal /p:Platform=x64 /p:Configuration=Release /p:PlatformToolset=$env:NEXUS_TOOLSET /p:ImportDirectoryBuildProps=false /p:ImportDirectoryBuildTargets=false
if ($LASTEXITCODE) {throw 'Hash test build'}
$p=Start-Process "$src/x64/Release/rufus.exe" -WorkingDirectory "$src/res/loc/test" -PassThru -Wait
if ($p.ExitCode -ne 0) {throw "TestHashes (1..16) or fixture (101..105 ISO, 106..107 file) error $($p.ExitCode)"}
if ((Get-FileHash $first.Path).Hash -ne $first.Hash) {throw 'Pristine output changed'}
Write-Host 'PASS upstream TestHashes: 16 vectors, 5 original ISO reader checks, file write/readback, cancellation and invalid handle. Pristine binary unchanged.'
