"""Read the *pinned* Rufus lab FAT12 resource as bytes. No mounting, extraction or execution."""
import hashlib, json, struct, sys
from pathlib import Path

manifest=Path('docs/compliance/uefi.json')
image=Path('vendor/Rufus/res/uefi/uefi-ntfs.img').read_bytes()
def sha(b):return hashlib.sha256(b).hexdigest()
if sha(image)!='72683fa1250eeea772d3399277b434d4e55ba8dd0dc926e52d817e701fc2eb9e':
    raise ValueError('UEFI:NTFS partition changed, review before updating inventory')
if struct.unpack_from('<HBHBHHBH',image,11)!=(512,4,1,2,512,2048,248,2):
    raise ValueError('FAT geometry')
fat=image[512:1536]
if fat!=image[1536:2560]:raise ValueError('FAT mirrors')
seen=set()
def chain(cluster):
    while cluster<0xff8:
        if cluster in seen or not 2<=cluster<504:raise ValueError('Cluster chain')
        seen.add(cluster)
        offset=512*37+(cluster-2)*2048
        yield image[offset:offset+2048]
        word=struct.unpack_from('<H',fat,cluster*3//2)[0]
        cluster=(word>>4 if cluster%2 else word&0xfff)

def walk(directory,prefix):
    fragments=[]
    for pos in range(0,len(directory),32):
        row=directory[pos:pos+32]
        if not row[0]:break
        if row[0]==229:fragments=[];continue
        if row[11]==15:
            fragments.insert(0,(row[1:11]+row[14:26]+row[28:32]).decode('utf-16-le'))
            continue
        label=''.join(fragments).split('\0')[0] if fragments else '.'.join(
            a.decode('ascii').strip() for a in (row[:8],row[8:11]) if a.strip())
        fragments=[]
        if row[11]&8 or label in ('.','..'):continue
        name=prefix+'/'+label.lower()
        cluster,size=struct.unpack_from('<HI',row,26)
        data=b''.join(chain(cluster)) if cluster else b''
        if row[11]&16:yield from walk(data,name)
        else:
            if size>len(data):raise ValueError(name)
            yield name,dict(bytes=size,sha256=sha(data[:size]))

files=dict(walk(image[2560:512*37],''))
if len(sys.argv)==2:
    # Pass a directory of unmodified GitHub Releases API responses, keyed as owner repository.json.
    upstream={}
    for repo,tag,revision in [('uefi-ntfs','v2.8','42de94dce5a0be68aab4e410494bb9d986dbcac4'),
                              ('ntfs-3g','1.9','a2226ecd8344a427a7ad79fbb878f3244c7af393'),
                              ('efifs','v1.12','bfc6ae29ac15516bddb97928eaf1eda187a6d242')]:
        meta=json.loads((Path(sys.argv[1])/('c-'+repo+'.json')).read_text())
        if meta['html_url'].lower()!='https://github.com/pbatard/'+repo+'/releases/tag/'+tag:raise ValueError(repo)
        for a in meta['assets']:
            if a['digest']:upstream[(a['digest'],a['size'])]=dict(release=meta['html_url'],asset=a['name'],commit=revision)
    for name,f in files.items():
        f['match']=upstream.get(('sha256:'+f['sha256'],f['bytes']))
    manifest.write_text(json.dumps(files,indent=1,sort_keys=True)+'\n')
else:
    records=json.loads(manifest.read_text())
    if files!={n:{k:v for k,v in f.items() if k!='match'} for n,f in records.items()}:
        raise ValueError('Inventory mismatch')
    hits=sum(bool(f['match']) for f in records.values())
    if any(not f['match'] for n,f in records.items() if n.endswith('.efi')):raise ValueError('Unresolved EFI provenance')
    print('Verified UEFI file identities against recorded SHA-256 values:',hits,'matches of',len(files),'files')
