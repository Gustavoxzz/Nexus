"""Evaluate a separately licensed USB table in a disposable rebuild, never in the product."""
import hashlib, io, json, os, re, shutil, subprocess, sys, tarfile, urllib.request
from pathlib import Path

url='https://deb.debian.org/debian/pool/main/u/usb.ids/usb.ids_2026.11.25-1_all.deb'
archive='329cd609dc0a2b5520c3905a6fb6956245f96e5256c026cbb29423cdf8b63881'
resource='e4a184286af43c6ba5beb9c3cf3525734e62ab8dc74d8de96f72d5c3c1c9fa66'
source='0613c20decbe86bd2682c4a3210c78d956f4b8d1e061d60d755be0c63f9eff44'
record=Path('docs/compliance/usb-candidate.json')
def digest(b): return hashlib.sha256(b).hexdigest()

def members(data):
    if digest(data)!=archive or data[:8]!=b'!<arch>\n': raise ValueError('Archive digest')
    pos=8
    while pos+60<=len(data):
        size=int(data[pos+48:pos+58])
        if data[pos:pos+16].strip()==b'data.tar.xz':
            with tarfile.open(fileobj=io.BytesIO(data[pos+60:pos+60+size]),mode='r:xz') as tar:
                return tuple(tar.extractfile('./usr/share/'+key).read() for key in
                             ('misc/usb.ids','doc/usb.ids/copyright'))
        pos+=60+size+size%2
    raise ValueError('Missing data archive')

def ids(data):
    keys=set()
    for line in data.splitlines():
        if line.startswith(b'# List of known device classes'):break
        if re.match(rb'^[0-9a-fA-F]{4}  ',line):
            vendor=line[:4].lower()
            keys.add(vendor)
        elif re.match(rb'^\t[0-9a-fA-F]{4}  ',line):
            keys.add(vendor+b':'+line[1:5].lower())
    return keys

def check(data,original):
    table,terms=members(data)
    if digest(table)!=resource or digest(original)!=source:raise ValueError('Table digest')
    if b'Copyright (C) Stephen J. Gowdy <linux.usb.ids@gmail.com>\nLicense: BSD-3-clause or GPL-2+' not in terms:
        raise ValueError('Unexpected attribution')
    old,new=ids(original),ids(table)
    if not old or old-new:raise ValueError('Missing USB IDs')
    report=dict(status='INTERNAL_REBUILD_ONLY',url=url,sha256=archive,resourceSha256=resource,
        sourceSha256=source,copyrightSha256=digest(terms),declared='BSD-3-Clause OR GPL-2.0-or-later',
        originalCounts=[sum(len(k)==4 for k in old),sum(len(k)==9 for k in old)],
        added=sorted(k.decode() for k in new-old),missing=[])
    return table,terms,report

if __name__=='__main__':
    if len(sys.argv)==3:
        _,_,proof=check(Path(sys.argv[1]).read_bytes(),Path(sys.argv[2]).read_bytes())
        record.write_text(json.dumps(proof,indent=2)+'\n')
        sys.exit()
    temp=Path(os.environ['RUNNER_TEMP'])
    src=temp/'source-review/sources/DiskInfoToolkit'
    work=temp/'usb-candidate'
    shutil.copytree(src,work,ignore=shutil.ignore_patterns('bin','obj'))
    target=work/'DiskInfoToolkit/Resources/usb.ids'
    with urllib.request.urlopen(url,timeout=40) as response:
        table,terms,proof=check(response.read(4*1024*1024),target.read_bytes())
    if proof!=json.loads(record.read_text()):raise ValueError('Unreviewed table')
    target.write_bytes(table)
    (work/'USB-COPYRIGHT.txt').write_bytes(terms)
    subprocess.run(['dotnet','build',work/'DiskInfoToolkit/DiskInfoToolkit.csproj','-c','Release',
        '-f','net10.0','-p:TargetFrameworks=net10.0','-p:GeneratePackageOnBuild=false',
        '-p:RuntimeIdentifiers=win-x64','-p:PlatformTarget=x64','-o',work/'out','-v:q'],check=True)
    subprocess.run(['dotnet','run','--project','compliance/usb-check/Check.csproj','-c','Release','--',
        work/'out/DiskInfoToolkit.dll',resource],check=True)
