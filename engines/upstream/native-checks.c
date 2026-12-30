// Compiled only in the disposable test copy, at the end of src/rufus.c.
#include "br.h"
#include "file.h"
#include "fat16.h"
#include "fat32.h"
#include "ntfs.h"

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
    // Use the same FILE wrapper as format.c, exclusively over this newly created file.
    FAKE_FD fd = {0};
    fd._handle = f;
    FILE* image = (FILE*)&fd;
    set_bytes_per_sector(512);
    if (is_br(image)) goto done;
    if (SetFilePointer(f, 65536, NULL, FILE_BEGIN) != 65536 || !SetEndOfFile(f)) goto done;
    result = 108;
    if (!write_rufus_mbr(image) || !is_rufus_mbr(image)) goto done;
    result = 109;
    if (!write_win7_mbr(image) || !is_win7_mbr(image)) goto done;
    result = 110;
    if (!write_reactos_mbr(image) || !is_reactos_mbr(image)) goto done;
    result = 111;
    if (!write_syslinux_mbr(image) || !is_syslinux_mbr(image)) goto done;
    result = 112;
    if (!write_syslinux_gpt_mbr(image) || !is_syslinux_gpt_mbr(image)) goto done;
    result = 113;
    if (!write_grub4dos_mbr(image) || !is_grub4dos_mbr(image)) goto done;
    result = 114;
    if (!write_grub2_mbr(image) || !is_grub2_mbr(image)) goto done;
    result = 115;
    if (!write_fat_16_fd_br(image, 0) || !entire_fat_16_fd_br_matches(image)) goto done;
    result = 116;
    if (!write_fat_32_fd_br(image, 0) || !entire_fat_32_fd_br_matches(image)) goto done;
    result = 117;
    if (!write_fat_32_pe_br(image, 0) || !entire_fat_32_pe_br_matches(image)) goto done;
    result = 118;
    if (!write_ntfs_br(image) || !entire_ntfs_br_matches(image)) goto done;
    result = 0;
done:
    CloseHandle(f);
    return result;
}
int WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR c,int d) {
    if (strcmp(c, "vectors") == 0) {
        int result = TestHashes();
        if (result != 0) return result;
        if (check_read("windows_to_go.iso", "/readme.txt", 74, "This is a NO")) return 101;
        if (check_read("menu_c32_test.iso", "/ISOLINUX.CFG", 50, "DEFAULT menu")) return 102;
        if (check_read("esp_test.iso", "/EFI/Boot/bootx64.efi", 23552, "MZ")) return 103;
        if (check_read("casper_test.iso", "/absent.txt", 0, "")) return 104;
        if (check_read("absent.iso", "/readme.txt", 0, "")) return 105;
        return 0;
}
    SelectedDrive.SectorSize = 512;
    if (strcmp(c, "records") == 0) return write_check();
    if (strcmp(c, "wim") == 0 || (strlen(c)==3 && c[0]=='d' && c[1]=='d' && c[2]>='0' && c[2]<='5')) {
        // The upstream WIM progress callback formats localized strings.
        hMainInstance = a;
        init_localization();
        if (!get_supported_locales("embedded.loc")) return 128;
        loc_cmd* locale = get_locale_from_name("en-US", TRUE);
        if (!locale || !get_loc_data_file("embedded.loc", locale)) return 129;
        UpdateProgressWithInfoInit(NULL, TRUE);
        if (c[0]=='d') {
            extern int NexusCheckDD(unsigned int);
            return NexusCheckDD((unsigned int)(c[2]-'0'));
        }
        if (IsBootableImage("fixture.wim") < 0 || !img_report.is_windows_img) return 126;
        if (!WimSplitFile("fixture.wim", "part.swm")) return 127;
        return 0;
    }
    if (strcmp(c, "images") != 0) return 130;
    if (IsBootableImage("empty.img") != 0) return 119;
    const char* images[] = {"test.img", "test.img.gz", "test.zip", "test.img.bz2", "test.img.xz", "test.img.lzma"};
    for (int i = 0; i < ARRAYSIZE(images); i++)
        if (IsBootableImage(images[i]) != 1) return 120 + i;
    return 0;
}
