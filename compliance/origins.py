"""Index installed DLLs against restored NuGet archives, including both self-contained runtimes."""
from pathlib import Path
import hashlib, json, zipfile
import xml.etree.ElementTree as ET

out=Path('artifacts/legal')
payload=json.loads((out/'payload.json').read_text())
installed={p:h for p,h in payload.items() if p not in {
    'Nexus.exe','Nexus.dll','UnattendGenerator.dll','Nexus.runtimeconfig.json','Nexus.deps.json'}}
records={}
archives={}
roots=set()
for path in sorted(Path('.').glob('**/obj/project.assets.json')):
    assets=json.loads(path.read_text(encoding='utf-8-sig'))
    roots.update(map(Path,assets['packageFolders']))
    for key,lib in assets['libraries'].items():
        if lib['type']=='package':
            records[key]=lib['path']
runtime=json.loads(Path('artifacts/wpf-win-x64/Nexus.runtimeconfig.json').read_text(encoding='utf-8-sig'))
for fx in runtime['runtimeOptions']['includedFrameworks']:
    key=fx['name']+'.Runtime.win-x64/'+fx['version']
    records[key]=key.lower()
for key,rel in sorted(records.items()):
    pkg=next(p/rel for p in sorted(roots) if (p/rel).is_dir())
    path=next(pkg.glob('*.nupkg'))
    with path.open('rb') as fd:
        digest=hashlib.file_digest(fd,'sha512').hexdigest()
    with zipfile.ZipFile(path) as z:
        meta=ET.fromstring(z.read(next(n for n in z.namelist() if n.endswith('.nuspec')))).find('{*}metadata')
        if meta.findtext('{*}id').lower()!=key.split('/')[0].lower():raise ValueError(key)
        matches={}
        for item in z.infolist():
            if item.filename.lower().endswith(('.dll','.exe')):
                with z.open(item) as stream:
                    h=hashlib.file_digest(stream,'sha256').hexdigest()
                if h in installed.values():
                    matches.setdefault(h,[]).append(item.filename)
        archives[key]=dict(sha512=digest,files=matches)
mapping={}
for name,h in sorted(installed.items()):
    mapping[name]=[key+'!/'+entry for key,r in archives.items() for entry in r['files'].get(h,[])]
    if not mapping[name]:raise ValueError('External file without byte match: '+name)
result={'sha512':{k:r['sha512'] for k,r in archives.items()},'origins':mapping}
print('PASS',len(mapping),'external files traced,',len(records),'NuGet archive SHA-512 hashes')
(out/'origins.json').write_text(json.dumps(result,sort_keys=True,indent=1)+'\n',encoding='utf-8')
reference=Path('docs/compliance/origins.json')
if reference.is_file() and json.loads(reference.read_text())!=result:
    raise ValueError('Package archive or file provenance changed')
# Make the reviewed package inventory independently comparable from a check run.
# Only public package IDs, member names and digests. Never output runner locations.
if not reference.exists():
    import zlib,base64
    raw=json.dumps(result,sort_keys=True,indent=1).encode('utf8')
    print('::notice title=Public dependency evidence::SHA256 '+hashlib.sha256(raw).hexdigest())
    # Compact, fixed chunks keep the machine-readable manifest within check annotation limits.
    data=base64.b64encode(zlib.compress(raw,9)).decode('ascii')
    for i in range(0,len(data),6000):
        print('::notice title=Package inventory '+str(i//6000)+'::'+data[i:i+6000])
