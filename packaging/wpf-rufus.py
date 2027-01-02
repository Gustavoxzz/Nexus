"""Create the private file-only fork on a verified reader checkout. GPL-3.0-or-later."""
from pathlib import Path
f=Path("src/hash.c")
raw=f.read_bytes()
marker=b"    if (op[0]=='R') return NexusFamilies(out);"
if raw.count(marker)!=1 or b'#define NEXUS_FIXTURE_SHA' in raw:raise ValueError("Unsafe source")
f.write_bytes(raw.replace(marker,br'''
    if(op[0]=='J') {
        extern int NexusFileCopy(const char*,HANDLE);
        HANDLE target=NULL;
        got=GetEnvironmentVariableW(L"NEXUS_LOCAL_IMAGE",wide,ARRAYSIZE(wide));
        if(got<7 || got>=ARRAYSIZE(wide)||wide[1]!=L':'||wide[2]!=L'\\'||
           wcschr(wide+2,L':')||_wcsicmp(wide+got-4,L".img")||
           !WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,wide,-1,path,sizeof(path),NULL,NULL))return 60;
        root[0]=wide[0];
        if(GetDriveTypeW(root)!=DRIVE_FIXED||GetFileAttributesW(wide)&(FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT|FILE_ATTRIBUTE_DEVICE))return 61;
        if(!WriteFile(out,"!",1,&written,NULL)||written!=1||
           !ReadFile(in,&target,sizeof(target),&got,NULL)||got!=sizeof(target))return 62;
        return NexusFileCopy(path,target);
    }
'''+marker))
with open('src/format.c','ab') as out:
 out.write(br'''
// File handles only, furnished by the parent. No drive number or physical path.
int NexusFileCopy(const char *source,HANDLE destination) {
    BY_HANDLE_FILE_INFORMATION info;
    if(GetFileType(destination)!=FILE_TYPE_DISK||!GetFileInformationByHandle(destination,&info)||
       info.nFileSizeHigh||info.nFileSizeLow||info.nNumberOfLinks!=1||
       info.dwFileAttributes&(FILE_ATTRIBUTE_DEVICE|FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT))return 63;
    image_path=(char*)source;
    SelectedDrive.SectorSize=512;
    if(IsBootableImage(image_path)!=1||img_report.compression_type!=BLED_COMPRESSION_NONE||img_report.image_size<512||img_report.image_size%512)return 64;
    SelectedDrive.DiskSize=img_report.image_size;
    return WriteDrive(destination,FALSE)&&FlushFileBuffers(destination)?0:65;
}
''')

# Keep the test-only commands absent. A distinct operation can extract only the
# exact build input. Run the original two passes, then insert without replacement.
import hashlib, os, sys
if sys.argv[1:]==["--no-extraction"]:
    sys.exit(0)
if sys.argv[1:]:raise ValueError("Unexpected build options")
source=Path(os.environ["NEXUS_MEDIA_ISO"])
if not 0 < source.stat().st_size < 16*1024*1024: raise ValueError("ISO size")
digest=hashlib.sha256(source.read_bytes()).hexdigest()
if digest.upper()!=os.environ["NEXUS_MEDIA_SHA"]:raise ValueError("ISO changed")
raw=f.read_bytes()
def patch(old,new):
    global raw
    if raw.count(old)!=1:raise ValueError(old)
    raw=raw.replace(old,new)
patch(marker,b"    BOOL assemble=op[0]=='K'; if(assemble)op[0]='I';\n"+marker)
patch(b'        // Same first pass',b'        if(assemble && memcmp(result+74,"'+digest.encode()+b'",64))return 66;\n        // Same first pass')
patch(b'        p+=sprintf_s(result+p,sizeof(result)-p,"scan=',br'''
        if(assemble) {
            DWORD len=GetCurrentDirectoryA(sizeof(app_data_dir),app_data_dir);
            if(!len||len>=sizeof(app_data_dir)||img_report.has_symlinks||
                img_report.has_panther_unattend||NexusAnswers||!CreateDirectoryW(L"Media",NULL))return 67;
            StrArrayCreate(&modified_files,8);
            extern BOOL NexusStreaming;
            NexusStreaming=TRUE;
            BOOL ok=ExtractISO(image_path,"Media",FALSE);
            NexusStreaming=FALSE;
            StrArrayDestroy(&modified_files);
            if(!ok)return 68;
            if(!CopyFileW(L"answer.input",L"Media\\autounattend.xml",TRUE))return 69;
            return 0;
        }
        p+=sprintf_s(result+p,sizeof(result)-p,"scan=''')
f.write_bytes(raw)

# Report only completed original writes, with backpressure until the parent
# acknowledges the block. No polling of file sizes, no user-supplied file paths.
f=Path("src/iso.c")
raw=f.read_bytes()
pos=b"unsigned NexusAnswers = 0;"
patch(pos,pos+br'''
BOOL NexusStreaming=FALSE;
static BOOL NexusWritten(DWORD count) {
    DWORD n;
    BYTE ack;
    if(!NexusStreaming)return TRUE;
    return count && WriteFile(GetStdHandle(STD_OUTPUT_HANDLE),&count,sizeof(count),&n,NULL)
        && n==sizeof(count) && ReadFile(GetStdHandle(STD_INPUT_HANDLE),&ack,1,&n,NULL)
        && n==1 && ack==1;
}
''')
line=b"file_length -= wr_size;"
if raw.count(line)!=2:raise ValueError("Rufus writer changed")
f.write_bytes(raw.replace(line,b"if(!NexusWritten(wr_size))goto out; "+line))
