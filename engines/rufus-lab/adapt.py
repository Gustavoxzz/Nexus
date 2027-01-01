"""In-place patch for the disposable checkout only. Refuse a different upstream."""
import pathlib,subprocess,sys
if not __debug__:
    raise RuntimeError('Integrity checks must be enabled')
def patch(name,before,after,count=1):
 p=pathlib.Path(name)
 raw=p.read_bytes()
 assert raw.count(before)==count, name
 p.write_bytes(raw.replace(before,after))
assert subprocess.check_output(['git','rev-parse','HEAD']).strip()==b'bed2c33669048a432c7135441d8cbcae72fd315f'
assert not subprocess.check_output(['git','status','--porcelain','--untracked-files=no'])
patch('src/rufus.c',b'int WINAPI WinMain(',b'int WINAPI OriginalGuiEntry(',2)
with open('src/rufus.c','ab') as f:
 f.write(b"""
extern int NexusInspect(void);
int WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR s,int n) {
    // ExtractISO calls PrintStatusInfo even in scan mode. Initialize the
    // same catalog as WinMain before accessing the upstream message table.
    hMainInstance=a;
    init_localization();
    if(!get_supported_locales("embedded.loc"))return 13;
    loc_cmd* loc=get_locale_from_name("en-US",TRUE);
    if(!loc || !get_loc_data_file("embedded.loc",loc))return 14;
    SelectedDrive.SectorSize=512;
    UpdateProgressWithInfoInit(NULL,TRUE);
    return NexusInspect();
}
""")
with open('src/hash.c','ab') as f:
 import hashlib,os
 # The test endpoint does not exist in a normal build. Pin the entire synthetic input
 # in the test executable. No arbitrary input or destination is accepted.
 if sys.argv[1:] not in ([],['--reader']): raise ValueError('Invalid adaptation mode')
 if not sys.argv[1:] and os.getenv('RUNNER_ENVIRONMENT')=='github-hosted' and os.getenv('NEXUS_JOLIET'):
    synthetic=pathlib.Path(os.environ['NEXUS_JOLIET'])
    assert synthetic==pathlib.Path(os.environ['RUNNER_TEMP'])/'Joliet Nexus.iso'
    assert 0<synthetic.stat().st_size<16*1024*1024
    sha=hashlib.sha256(synthetic.read_bytes()).hexdigest()
    f.write(('\n#define NEXUS_FIXTURE_SHA "'+sha+'"\n').encode('ascii'))
    # Only this build can assemble the firmware test. It accepts neither external
    # XML nor arbitrary boot media, and cannot open a device for writing.
    for label,filename in [('BOOT','firmware.iso'),('ANSWER','nexus-lab-answer.xml')]:
        path=synthetic.parent/filename
        assert not path.is_symlink() and 0<path.stat().st_size<16*1024*1024
        if label=='ANSWER':
            assert b'Nexus XML transport fixture' in path.read_bytes()
            assert not any(x in path.read_bytes() for x in (b'<Password',b'<ProductKey',b'<AutoLogon',b'<keyMaterial'))
        digest=hashlib.sha256(path.read_bytes()).hexdigest()
        f.write(f'#define NEXUS_{label}_SHA "{digest}"\n'.encode('ascii'))
    with open('src/format.c','ab') as dest:
        dest.write(b'\n'+pathlib.Path(__file__).with_name('boot-check.inc').read_bytes())
 f.write(b'\n'+pathlib.Path(__file__).with_name('inspect.inc').read_bytes())
patch('src/rufus.manifest',b'requireAdministrator',b'asInvoker')
patch('.vs/rufus.vcxproj',b'>RequireAdministrator<',b'>AsInvoker<',6)

# Use Rufus' actual boot-family rules, without the later Win32 dialog and
# without asserting that a particular device or image has passed its checks.
source=pathlib.Path("src/rufus.c")
lines=source.read_bytes().replace(b'\r\n',b'\n')
def rule_body(prefix,selector):
    group=lines.split(prefix,1)[1]
    start=group.index(b'switch ('+selector+b') {')
    end=group.index(b'\n\t}',start)+3
    block=group[start:end]
    if b'case BT_GRUB2:' not in block or b'case BT_UEFI_NTFS:' not in block:
        raise ValueError('upstream rules changed')
    return block
fs=rule_body(b'static void SetAllowedFileSystems(void)\n{',b'selection_default')
pt=rule_body(b'static void SetPartitionSchemeAndTargetSystem(BOOL only_target)\n{',b'boot_type')
with source.open("ab") as f:
    f.write(b"""
int NexusFamilies(HANDLE out) {
    int i, j, n=0, mask;
    BOOL is_windows_to_go_selected=FALSE;
    DWORD written;
    char table[256];
    for(int mode=BT_NON_BOOTABLE;mode<BT_MAX;mode++) {
        BOOL allowed_partition_scheme[3]={TRUE,TRUE,FALSE};
        BOOL allowed_target_system[3]={TRUE,TRUE,FALSE};
        if(mode==BT_IMAGE) continue;
        selection_default=mode;
        boot_type=mode;
        memset(allowed_filesystem,0,sizeof(allowed_filesystem));
    """+fs+b"\n"+pt+b"""
        mask=0;
        for(j=0;j<FS_MAX;j++) if(allowed_filesystem[j]) mask|=1<<j;
        for(j=0;j<3;j++) {
            if(allowed_partition_scheme[j]) mask|=1<<(9+j);
            if(allowed_target_system[j]) mask|=1<<(12+j);
        }
        n+=sprintf_s(table+n,sizeof(table)-n,"%d=%d\\n",mode,mask);
    }
    return WriteFile(out,table,(DWORD)n,&written,NULL)&&written==(DWORD)n ? 0:10;
}
""")

# Call the upstream bounded header decoder, never the VHD/FFU branches.
with open("src/vhd.c","ab") as f:
    f.write(b"""
int NexusCompressed(const char* path) {
    const char* ext=strrchr(path,'.');
    if(ext==NULL) return -1;
    for(int index=0;index<ARRAYSIZE(file_assoc);index++)
        if(file_assoc[index].type<BLED_COMPRESSION_MAX&&
            safe_stricmp(ext,file_assoc[index].ext)==0)
            return IsCompressedBootableImage(path);
    return -1;
}
""")

# For a non-Joliet fallback use Rufus' own extension mask and restore it
# immediately. Only constant file names from inspect.inc can reach this call.
with open("src/iso.c","ab") as f:
    f.write(b"""
uint32_t NexusPlainIso(const char* path, const char* name, uint8_t** data) {
    const iso_extension_mask_t saved=iso_extension_mask;
    iso_extension_mask=ISO_EXTENSION_NONE;
    uint32_t size=ReadISOFileToBuffer(path,name,data);
    iso_extension_mask=saved;
    return size;
}
""")

# Slice the pure size calculations and sector filtering before the Win32 label/list calls.
# No identifiers, disk numbers, drive letters or handles ever cross this interface.
geometry=lines.split(b'static BOOL SetFileSystemAndClusterSize(char* fs_name)\n{',1)[1]
calc=geometry[geometry.index(b'// FAT 16\n'):geometry.index(b'// Only add the filesystems we can service')]
sector=geometry[geometry.index(b'// Remove all cluster sizes that are below the sector size'):geometry.index(b'if (SelectedDrive.ClusterSize[fs_index].Allowed != 0)')]
assert b'IsRefsAvailable(' in calc and b'MIN_EXT_SIZE' in calc and b'SelectedDrive.SectorSize' in sector
with source.open('ab') as f:
    f.write(br"""
int NexusClusters(HANDLE out) {
    WCHAR bytes[24], sector[8];
    LONGLONG i;
    int fs_index, n=0;
    DWORD written, len;
    char table[512];
    len=GetEnvironmentVariableW(L"NEXUS_BYTES",bytes,ARRAYSIZE(bytes));
    if(!len || len>15 || wcsspn(bytes,L"0123456789")!=len)return 12;
    len=GetEnvironmentVariableW(L"NEXUS_SECTOR",sector,ARRAYSIZE(sector));
    if(!len || len>4 || wcsspn(sector,L"0123456789")!=len)return 12;
    SelectedDrive.DiskSize=_wcstoui64(bytes,NULL,10);
    SelectedDrive.SectorSize=(DWORD)_wtoi(sector);
    if(SelectedDrive.DiskSize < 8*MB || SelectedDrive.DiskSize >= 256*TB ||
       (SelectedDrive.SectorSize!=512 && SelectedDrive.SectorSize!=4096) ||
       SelectedDrive.DiskSize%SelectedDrive.SectorSize!=0)return 12;
    SelectedDrive.MediaType=RemovableMedia;
    advanced_mode_format=TRUE;
    memset(&SelectedDrive.ClusterSize,0,sizeof(SelectedDrive.ClusterSize));
""" + calc + br"""
    for(fs_index=0;fs_index<FS_MAX;fs_index++){
""" + sector + br"""
        n+=sprintf_s(table+n,sizeof(table)-n,"%d=%lu,%lu\n",fs_index,
            SelectedDrive.ClusterSize[fs_index].Allowed,SelectedDrive.ClusterSize[fs_index].Default);
    }
    return WriteFile(out,table,(DWORD)n,&written,NULL)&&written==(DWORD)n ? 0:10;
}
""")

# File lookup cannot distinguish a missing answer from a zero-byte file.
# Collect path presence in both the UDF and ISO9660/Joliet enumeration pass.
needle=b'static BOOL check_iso_props('
patch('src/iso.c',needle,b'unsigned NexusAnswers = 0;\n'+needle)
needle=b'// Check for an isolinux/syslinux config file anywhere'
patch('src/iso.c',needle,b'''if (scan_only && psz_dirname && psz_basename) {
        unsigned bit = 0;
        if (!psz_dirname[0] || safe_stricmp(psz_dirname,"/sources")==0) {
            if (safe_stricmp(psz_basename,"autounattend.xml")==0) bit=psz_dirname[0]?8:1;
            if (safe_stricmp(psz_basename,"unattend.xml")==0) bit=psz_dirname[0]?4:2;
        }
        if (bit) {
            if (file_length<=0 || file_length>524288 || (NexusAnswers & bit)) NexusAnswers|=16;
            NexusAnswers|=bit;
        }
    }
    '''+needle)
