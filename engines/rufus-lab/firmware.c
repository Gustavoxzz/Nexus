// x64 UEFI lab application. No OS, storage writes or guest networking.
// The only success signal requires reading the exact XML on the boot filesystem.
void __outbyte(unsigned short, unsigned char);
#pragma intrinsic(__outbyte)
#include "answer.h"
typedef unsigned long long U;
typedef struct {unsigned int a; unsigned short b,c; unsigned char d[8];} Guid;
typedef U (*HandleProtocol)(void *, Guid *, void **);
typedef struct { U header[3], functions[16]; HandleProtocol handle; } Services;
typedef struct { U headerAndConsole[12]; Services *boot; } SystemTable;
typedef struct { U header[3]; void *device; } Image;
typedef struct File File;
struct File {
    U revision;
    U (*open)(File *,File **,unsigned short *,U,U);
    U (*close)(File *);
    U remove;
    U (*read)(File *,U *,void *);
};
typedef struct FS FS;
struct FS {U revision; U (*openVolume)(FS *,File **);};
static Guid imageId={0x5b1b31a1,0x9562,0x11d2,{0x8e,0x3f,0x00,0xa0,0xc9,0x69,0x72,0x3b}};
static Guid fsId={0x964e5b22,0x6459,0x11d2,{0x8e,0x39,0x00,0xa0,0xc9,0x69,0x72,0x3b}};
static unsigned char readback[sizeof(expected)+1];
// Retain a base relocation so the PE loader can place us in low guest RAM.
static unsigned char *volatile buffer=readback;
U entry(void *handle, SystemTable *table) {
    Image *image=0;
    FS *fs=0;
    File *root=0,*file=0;
    U n=sizeof(readback);
    HandleProtocol protocol=table->boot->handle;
    if(protocol(handle,&imageId,(void**)&image)||protocol(image->device,&fsId,(void**)&fs)||
       fs->openVolume(fs,&root)||root->open(root,&file,L"\\autounattend.xml",1,0)||
       file->read(file,&n,buffer)||n!=sizeof(expected)) {
        __outbyte(0xf4,44);
        return 1;
    }
    file->close(file);
    root->close(root);
    for(U i=0;i<n;i++) if(readback[i]!=expected[i]) {
        __outbyte(0xf4,45);
        return 1;
    }
    __outbyte(0xf4,43);
    return 0;
}
