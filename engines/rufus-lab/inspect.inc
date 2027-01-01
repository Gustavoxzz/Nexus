// Laboratory adaptation to Rufus bed2c33. SPDX-License-Identifier: GPL-3.0-or-later
// Linked into the original hash.c translation unit. There is no UI or device command.
#include "drive.h"
#include "vhd.h"
extern unsigned NexusAnswers;
extern int NexusCompressed(const char* path);
extern uint32_t NexusPlainIso(const char* path, const char* name, uint8_t** data);
extern int NexusFamilies(HANDLE out);
extern int NexusClusters(HANDLE out);
#ifdef NEXUS_BOOT_SHA
extern int NexusLegacyFixture(void);
static BOOL AnswerDigest(const char* name) {
    BYTE hash[64];
    char text[65];
    if(!HashFile(HASH_SHA256,name,hash))return FALSE;
    for(int i=0;i<32;i++)sprintf_s(text+2*i,3,"%02x",(unsigned)hash[i]);
    return strcmp(text,NEXUS_ANSWER_SHA)==0;
}
#endif
int NexusInspect(void)
{
    static const char hex[] = "0123456789abcdef";
    static const char* names[] = { "/efi/boot/bootx64.efi", "/boot/grub/grub.cfg", "/isolinux/isolinux.cfg", "/bootmgr", "/autounattend.xml", "/unattend.xml", "/sources/unattend.xml", "/sources/autounattend.xml" };
    static const char* upper[] = { "/EFI/BOOT/BOOTX64.EFI", "/BOOT/GRUB/GRUB.CFG", "/ISOLINUX/ISOLINUX.CFG", "/BOOTMGR", "/AUTOUNATTEND.XML", "/UNATTEND.XML", "/SOURCES/UNATTEND.XML", "/SOURCES/AUTOUNATTEND.XML" };
    static const char* keys[] = { "efi", "grub", "isolinux", "bootmgr", "answer", "unattend", "sources_unattend", "sources_auto" };
    HANDLE out = GetStdHandle(STD_OUTPUT_HANDLE);
    HANDLE in = GetStdHandle(STD_INPUT_HANDLE);
    char op[2], path[4096], result[2048];
    wchar_t wide[1024], root[] = L"C:\\";
    uint8_t hash[64], *data = NULL;
    DWORD got, written, attr;
    int p = 0, i, j;
    uint32_t size;
    if (GetFileType(in) != FILE_TYPE_PIPE || GetFileType(out) != FILE_TYPE_PIPE ||
        !ReadFile(in, op, 2, &got, NULL) || got != 1) return 2;
#ifdef NEXUS_FIXTURE_SHA
    if(op[0]=='M')return NexusLegacyFixture();
    BOOL boot=op[0]=='B';
    BOOL extract=op[0]=='T'||boot;
    // CI only. Inspect a disposable disk after Windows detaches it. The
    // upstream VHD path requests READ_ONLY | NO_DRIVE_LETTER and unmounts.
    if(op[0]=='V' || op[0]=='X') {
        const wchar_t* local=op[0]=='X'?L"fixture.vhdx":L"fixture.vhd";
        got=GetFullPathNameW(local,ARRAYSIZE(wide),wide,NULL);
        if(!got || got>=ARRAYSIZE(wide) ||
           (GetFileAttributesW(wide)&(FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT|FILE_ATTRIBUTE_DEVICE)) ||
           !WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,wide,-1,path,sizeof(path),NULL,NULL))return 26;
        int8_t detected=IsBootableImage(path);
        if(!img_report.is_vhd)return 27;
        if(img_report.projected_size!=256ULL*1024*1024)return 28;
        return detected==1?0:29;
    }
    if(op[0]=='W') {
        if(!CreateDirectoryA("parts",NULL))return 23;
        return WimSplitFile("large.wim","parts\\install.swm") ? 0 : 25;
    }
    if(extract)op[0]='I';
#endif
    if (op[0]=='R') return NexusFamilies(out);
    if (op[0]=='G') return NexusClusters(out);
    if (op[0]!='I' && op[0]!='D' && op[0]!='C') return 2;
    got = GetEnvironmentVariableW(L"NEXUS_LOCAL_IMAGE", wide, ARRAYSIZE(wide));
    root[0] = got > 0 && got < ARRAYSIZE(wide) ? wide[0] : 0;
    if (got < 7 || got >= ARRAYSIZE(wide) || wide[1] != L':' || wide[2] != L'\\' ||
        wcschr(wide+2, L':') != NULL || GetDriveTypeW(root) != DRIVE_FIXED ||
        (op[0]!='C' && _wcsicmp(wide+got-4, op[0]=='I' ? L".iso" : L".img") != 0)) return 3;
    if (op[0]=='C') {
        const wchar_t* ext=wcsrchr(wide,L'.');
        if (!ext || (_wcsicmp(ext,L".gz") && _wcsicmp(ext,L".bz2") && _wcsicmp(ext,L".zip") &&
            _wcsicmp(ext,L".xz") && _wcsicmp(ext,L".lzma") && _wcsicmp(ext,L".zst") &&
            _wcsicmp(ext,L".Z") && _wcsicmp(ext,L".vtsi"))) return 3;
    }
    attr = GetFileAttributesW(wide);
    if ((attr & (FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT|FILE_ATTRIBUTE_DEVICE)) != 0) return 4;
    if (!WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, wide, -1, path, sizeof(path), NULL, NULL)) return 5;
    for (i=HASH_MD5; i<=HASH_SHA512; ++i) {
        if (!HashFile(i, path, hash)) return 6;
        for (j=0; j<(int)hash_count[i]; ++j) {
            result[p++]=hex[hash[j]>>4];
            result[p++]=hex[hash[j]&15];
        }
        result[p++]='\n';
    }
    if (op[0]=='C') {
        int marker=NexusCompressed(path);
        if(marker!=1)return 11;
        p+=sprintf_s(result+p,sizeof(result)-p,"marker=1\n");
    } else if (op[0]=='D') {
        HANDLE file=CreateFileW(wide, GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, NULL);
        if(file==INVALID_HANDLE_VALUE) return 9;
        SelectedDrive.SectorSize=512;
        p+=sprintf_s(result+p,sizeof(result)-p,"marker=%d\n",AnalyzeMBR(file,"IMG",TRUE)?1:0);
        CloseHandle(file);
    } else {
#ifdef NEXUS_FIXTURE_SHA
        // Four newline-delimited hashes, SHA-256 begins at offset 33+41.
        if(extract && memcmp(result+74,boot?NEXUS_BOOT_SHA:NEXUS_FIXTURE_SHA,64)!=0)return 20;
#endif
        // Same first pass as Rufus' ISO selection thread. No extraction destination.
        image_path=path;
        memset(&img_report,0,sizeof(img_report));
        img_report.is_iso=(BOOLEAN)ExtractISO(image_path,"",TRUE);
        if(!img_report.is_iso)return 12;
        if(NexusAnswers & 16)return 30;
        // Same pairing as the original selection thread. Only the .iso branch
        // reaches here, so FFU/VHD attachment is never attempted.
        img_report.is_bootable_img=IsBootableImage(image_path);
        if(img_report.is_bootable_img<0 || img_report.image_size==0)return 12;
#ifdef NEXUS_FIXTURE_SHA
        if(extract) {
            DWORD len=GetCurrentDirectoryA(sizeof(app_data_dir),app_data_dir);
            if(!len || len>=sizeof(app_data_dir) || img_report.has_symlinks || img_report.has_panther_unattend || NexusAnswers ||
               !CreateDirectoryA("Media",NULL))return 21;
            StrArrayCreate(&modified_files,8);
            BOOL ok=ExtractISO(image_path,"Media",FALSE);
            StrArrayDestroy(&modified_files);
            if(!ok)return 22;
            if(!boot)return 0;
            // Fail closed even after a clean enumeration. CopyFile's final
            // parameter rejects a pre-existing answer, including alternate case.
            if(!AnswerDigest("answer.input")||
               !CopyFileW(L"answer.input",L"Media\\autounattend.xml",TRUE)||
               !AnswerDigest("Media\\autounattend.xml"))return 31;
            return 0;
        }
#endif
        p+=sprintf_s(result+p,sizeof(result)-p,"scan=%llu,%u,%u,%u,%u,%u,%u,%u,%u,%u,%u,%u,%u,%u\n",
            (unsigned long long)img_report.projected_size,(unsigned)img_report.has_efi,
            (unsigned)img_report.has_symlinks,(unsigned)img_report.has_md5sum,(unsigned)img_report.has_4GB_file,
            (unsigned)img_report.has_panther_unattend,(unsigned)img_report.sl_version,
            (unsigned)(img_report.grub2_version[0]!=0),(unsigned)img_report.has_bootmgr,
            (unsigned)img_report.wininst_index,(unsigned)img_report.needs_ntfs,
            (unsigned)img_report.uses_casper,(unsigned)img_report.has_long_filename,
            (unsigned)IS_DD_BOOTABLE(img_report));
        for(i=0;i<ARRAYSIZE(names);i++) {
            data=NULL;
            size=ReadISOFileToBuffer(path,names[i],&data);
            if (!size) size=ReadISOFileToBuffer(path,names[i]+1,&data);
            if (!size) size=ReadISOFileToBuffer(path,upper[i],&data);
            if (!size) size=NexusPlainIso(path,names[i],&data);
            if(i>=4 && (NexusAnswers & (1u<<(i-4))) && (!size || !data)) {
                free(data);
                return 30;
            }
            if (size && data) {
                if (!HashBuffer(HASH_SHA256,data,size,hash)) {free(data);return 7;}
                p+=sprintf_s(result+p,sizeof(result)-p,"%s=",keys[i]);
                for(j=0;j<32;j++) {
                    result[p++]=hex[hash[j]>>4];
                    result[p++]=hex[hash[j]&15];
                }
                result[p++]='\n';
            }
            free(data);
        }
    }
    return (WriteFile(out,result,(DWORD)p,&written,NULL) && written==(DWORD)p) ? 0 : 8;
}
