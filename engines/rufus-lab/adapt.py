"""In-place patch for the disposable checkout only. Refuse a different upstream."""
import pathlib,subprocess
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
 f.write(b'\nextern int NexusInspect(void);\nint WINAPI WinMain(HINSTANCE a,HINSTANCE b,LPSTR s,int n){return NexusInspect();}\n')
with open('src/hash.c','ab') as f:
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
