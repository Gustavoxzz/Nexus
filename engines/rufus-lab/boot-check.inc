// SPDX-License-Identifier: GPL-3.0-or-later
// Only in hosted CI. No device argument or disk number. The entire source
// is a generated 8 MiB regular file with a single diagnostic partition.
int NexusLegacyFixture(void)
{
    BYTE sector[512]={0};
    DWORD count=0;
    LARGE_INTEGER end;
    int status=51;
    HANDLE target;
    HANDLE source=CreateFileW(L"legacy.img",GENERIC_READ|GENERIC_WRITE,0,NULL,CREATE_NEW,
        FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_OPEN_REPARSE_POINT,NULL);
    if(source==INVALID_HANDLE_VALUE)return 50;
    end.QuadPart=8*1024*1024;
    if(!SetFilePointerEx(source,end,NULL,FILE_BEGIN)||!SetEndOfFile(source))goto done;
    sector[446+4]=0x07;
    sector[446+9]=8;    // first LBA 2048
    sector[446+13]=56;  // 14336 sectors
    sector[510]=0x55;sector[511]=0xaa;
    if(SetFilePointer(source,0,NULL,FILE_BEGIN)!=0||
       !WriteFile(source,sector,sizeof(sector),&count,NULL)||count!=sizeof(sector))goto done;
    memset(sector,0,sizeof(sector));
    // mov al,42 / out 0xf4,al / hlt. No system calls. SeaBIOS must first run
    // the original MBR and transfer control to the test partition.
    sector[0]=0xb0;sector[1]=42;sector[2]=0xe6;sector[3]=0xf4;sector[4]=0xf4;
    sector[510]=0x55;sector[511]=0xaa;
    if(SetFilePointer(source,1048576,NULL,FILE_BEGIN)!=1048576||
       !WriteFile(source,sector,sizeof(sector),&count,NULL)||count!=sizeof(sector))goto done;
    SelectedDrive.SectorSize=512;
    SelectedDrive.DiskSize=end.QuadPart;
    partition_type=PARTITION_STYLE_MBR;
    target_type=TT_BIOS;
    boot_type=BT_IMAGE;
    use_rufus_mbr=FALSE;
    if(!WriteMBR(source)||!FlushFileBuffers(source)){status=52;goto done;}
    CloseHandle(source);
    source=INVALID_HANDLE_VALUE;
    image_path="legacy.img";
    if(IsBootableImage(image_path)!=1){status=53;goto done;}
    img_report.image_size=SelectedDrive.DiskSize;
    target=CreateFileW(L"boot.raw",GENERIC_READ|GENERIC_WRITE,0,NULL,CREATE_NEW,
        FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_OPEN_REPARSE_POINT,NULL);
    if(target==INVALID_HANDLE_VALUE){status=54;goto done;}
    status=GetFileType(target)==FILE_TYPE_DISK&&WriteDrive(target,FALSE)&&FlushFileBuffers(target)?0:55;
    CloseHandle(target);
done:
    if(source!=INVALID_HANDLE_VALUE)CloseHandle(source);
    return status;
}
