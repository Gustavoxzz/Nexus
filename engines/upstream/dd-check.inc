// SPDX-License-Identifier: GPL-3.0-or-later
// Test-only bridge, appended to format.c in the disposable CI clone.
// No destination argument or external path. WriteDrive sees only a fresh temporary file.
int NexusCheckDD(unsigned int mode)
{
    static char* const sources[]={"test.img","test.img.gz","test.zip","test.img.bz2","test.img.xz","test.img.lzma"};
    static BYTE result[65536];
    DWORD count;
    int rc=141;
    if(mode>=ARRAYSIZE(sources))return 139;
    image_path=sources[mode];
    SelectedDrive.DiskSize=sizeof(result);
    SelectedDrive.SectorSize=512;
    if(IsBootableImage(image_path)!=1)return 140;
    img_report.image_size=sizeof(result);
    HANDLE output=CreateFileW(L"nexus-dd-readback.tmp",GENERIC_READ|GENERIC_WRITE,0,NULL,CREATE_NEW,
        FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_DELETE_ON_CLOSE|FILE_FLAG_OPEN_REPARSE_POINT,NULL);
    if(output==INVALID_HANDLE_VALUE)return rc;
    if(GetFileType(output)!=FILE_TYPE_DISK || !WriteDrive(output,FALSE)){rc=142;goto done;}
    if(GetFileSize(output,NULL)!=sizeof(result)||SetFilePointer(output,0,NULL,FILE_BEGIN)!=0){rc=143;goto done;}
    if(!ReadFile(output,result,sizeof(result),&count,NULL)||count!=sizeof(result)){rc=144;goto done;}
    for(unsigned int i=0;i<count;i++)
        if(result[i]!=(i==510?0x55:i==511?0xaa:0)){rc=145;goto done;}
    rc=0;
done:
    CloseHandle(output);
    return rc;
}
