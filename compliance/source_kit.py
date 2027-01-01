"""Build a deterministic INTERNAL review copy. No upload or authorization to redistribute."""
from pathlib import Path, PurePosixPath
import hashlib, io, json, subprocess, sys, tarfile

sources=json.loads(Path('docs/compliance/sources.json').read_text())
modules=json.loads(Path('docs/compliance/pawn.json').read_text())
libraries=('BlackSharp.Core','DiskInfoToolkit','RAMSPDToolkit-NDD','LibreHardwareMonitorLib','PawnIO.Modules')

def sha(data):
    return hashlib.sha256(data).hexdigest()

def put(tar,name,data,mode=0o644):
    entry=tarfile.TarInfo(name)
    entry.size=len(data)
    entry.mode=mode
    tar.addfile(entry,io.BytesIO(data))

def snapshot(tar,repo,name,prefix,index):
    def git(*args):
        return subprocess.check_output(['git','-C',repo,*args])
    commit=git('rev-parse','HEAD').decode().strip()
    if name!='Nexus' and commit!=sources[name]['commit']:
        raise ValueError('Revision mismatch '+name)
    index['revisions'][name]=commit
    # Use Git blobs, never bin/obj, untracked or local files, CRLF checkout or a zip of a branch.
    records=git('ls-tree','-rz',commit).split(b'\0')[:-1]
    with subprocess.Popen(['git','-C',repo,'cat-file','--batch'],stdin=subprocess.PIPE,stdout=subprocess.PIPE) as cat:
        for record in records:
            info,filename=record.split(b'\t',1)
            mode,kind,oid=info.split(b' ')
            filename=filename.decode()
            path=PurePosixPath(filename)
            if path.is_absolute() or '..' in path.parts or ':' in filename or '\\' in filename:
                raise ValueError(filename)
            if name=='Nexus' and filename in ('vendor/Schneegans','vendor/Rufus'):
                if kind!=b'commit' or oid.decode()!=sources[path.name]['commit']:raise ValueError(filename)
                continue
            if mode not in (b'100644',b'100755') or kind!=b'blob':raise ValueError(filename)
            cat.stdin.write(oid+b'\n')
            cat.stdin.flush()
            head,typ,length=cat.stdout.readline().split()
            if head!=oid or typ!=b'blob':raise ValueError(filename)
            data=cat.stdout.read(int(length))
            if len(data)!=int(length) or cat.stdout.read(1)!=b'\n':raise ValueError(filename)
            full=prefix+'/'+filename
            if name=='Rufus':
                # Include unmodified sources and licenses, never bootstrap payloads.
                # All exclusions remain individually addressable at the pinned gitlink.
                if path.suffix.lower() in {
                    '.png','.ico','.efi','.efiauth2','.img','.iso','.bin','.exe','.com',
                    '.cpx','.sys','.bss','.mbr','.c32'}:
                    index['excluded'][full]=sha(data)
                    continue
                if b'\0' in data:raise ValueError('Non-text Rufus input '+full)
                data.decode('latin1' if filename in ('res/mbr/msg.txt','src/rufus.rc','res/setup/setup.rc') else 'utf8')
            if ((name=='PawnIO.Modules' and filename.startswith('_pawn/')) or
                (name=='RAMSPDToolkit-NDD' and filename.startswith('RAMSPDToolkit/Resources/') and path.suffix in {'.dll','.sys','.bin','.gz'}) or
                (name=='LibreHardwareMonitorLib' and filename=='LibreHardwareMonitor/Resources/PawnIO_setup.exe') or
                (name=='LibreHardwareMonitorLib' and filename=='LibreHardwareMonitorLib/Resources/PawnIo/'+path.name and
                 path.name in modules and modules[path.name]['sha256']==sha(data))):
                index['excluded'][full]=sha(data)
                continue
            if data.startswith((b'MZ',b'\x7fELF')) or path.suffix.lower() in {
                    '.exe','.sys','.dll','.rpm','.bin','.gz','.zip','.pfx','.cab','.efi','.msi','.iso','.lib','.nupkg'}:
                raise ValueError('Unexpected binary '+full)
            if full in index['files']:raise ValueError(full)
            index['files'][full]=sha(data)
            put(tar,full,data,int(mode,8)&0o777)
        cat.stdin.close()
        if cat.wait()!=0:raise ValueError(name)

def create(folder,out):
    index={'distribution':'HOLD','revisions':{},'files':{},'excluded':{}}
    with tarfile.open(out,'x',format=tarfile.PAX_FORMAT) as tar:
        snapshot(tar,Path('.'),'Nexus','Nexus',index)
        snapshot(tar,Path('vendor/Schneegans'),'Schneegans','Nexus/vendor/Schneegans',index)
        snapshot(tar,Path('vendor/Rufus'),'Rufus','Nexus/vendor/Rufus',index)
        native='Nexus/vendor/Rufus/'
        required=('LICENSE.txt','res/icons/license.txt','src/ext2fs/LICENSE.txt',
                  'src/hash.c','src/format.c','src/iso.c','src/rufus.c','rufus.sln','res/loc/rufus.loc')
        if any(native+item not in index['files'] for item in required):
            raise ValueError('Missing Rufus sources or attribution')
        if native+'res/uefi/uefi-ntfs.img' not in index['excluded']:
            raise ValueError('Unexpected UEFI packaging')
        for script in ('engines/rufus-lab/adapt.py','engines/rufus-lab/inspect.inc',
                       'packaging/wpf-rufus.py','packaging/wpf-engine.ps1','packaging/wpf-iso-test.ps1'):
            if 'Nexus/'+script not in index['files']:raise ValueError('Missing adaptation '+script)
        for key in libraries:
            snapshot(tar,folder/key,key,'sources/'+key,index)
        put(tar,'SOURCE-INDEX.json',json.dumps(index,sort_keys=True,indent=1).encode())
    with tarfile.open(out,'r') as tar:
        files=[x for x in tar if x.isfile()]
        if len(files)!=len(index['files'])+1 or json.load(tar.extractfile('SOURCE-INDEX.json'))!=index:
            raise ValueError('Source manifest')
        for filename,digest in index['files'].items():
            if sha(tar.extractfile(filename).read())!=digest:raise ValueError(filename)
    print('Verified source rehearsal',index['revisions']['Nexus'],len(index['files']),'files,',
          len(index['excluded']),'exclusions, SHA256',sha(out.read_bytes()))

if __name__=='__main__':
    create(Path(sys.argv[1]),Path(sys.argv[2]))
