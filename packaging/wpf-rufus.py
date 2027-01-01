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
