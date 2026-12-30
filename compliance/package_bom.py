"""Measure the actual self-contained distribution and check the installed files."""
from pathlib import Path
import json, hashlib, sys, os

def digest(f):
    with f.open('rb') as src:
        return hashlib.file_digest(src, 'sha256').hexdigest()

def create(root):
    bom=json.loads(Path('docs/compliance/sbom.cdx.json').read_text())
    proof=json.loads(Path('docs/compliance/origins.json').read_text())
    runtime=json.loads((root/'Nexus.runtimeconfig.json').read_text(encoding='utf-8-sig'))
    bom['metadata']['component']['properties']=[{'name':'nexus:commit','value':os.environ['GITHUB_SHA']}]
    for framework in runtime['runtimeOptions']['includedFrameworks']:
        name=framework['name']+'.Runtime.win-x64'
        version=framework['version']
        bom['components'].append({'type':'framework','name':name,'version':version,
            'hashes':[{'alg':'SHA-512','content':proof['sha512'][name+'/'+version]}],
            'purl':f'pkg:nuget/{name}@{version}','licenses':[{'license':{'id':'MIT'}}]})
    approved=json.loads(Path('docs/compliance/payload.json').read_text())
    for f in sorted(root.rglob('*')):
        rel=f.relative_to(root)
        if not f.is_file() or rel.parts[0]=='licenses': continue
        sources=proof['origins'].get(rel.as_posix(),[])
        if sources and digest(f)!=approved[rel.as_posix()]:raise ValueError('Unknown bytes: '+rel.as_posix())
        bom['components'].append({'properties':[{'name':'nexus:archive-member','value':s} for s in sources],'type':'file','name':rel.as_posix(),'bom-ref':'payload:'+rel.as_posix(),
            'hashes':[{'alg':'SHA-256','content':digest(f)}]})
    (root/'licenses/sbom.cdx.json').write_text(json.dumps(bom,indent=1)+'\n',encoding='utf-8')

def verify(root):
    bom=json.loads((root/'licenses/sbom.cdx.json').read_text())
    payload={x['name']:x['hashes'][0]['content'] for x in bom['components'] if x.get('bom-ref','').startswith('payload:')}
    expected={f.relative_to(root).as_posix() for f in root.rglob('*') if f.is_file()
        and f.relative_to(root).parts[0]!='licenses' and f.relative_to(root).as_posix() not in
        ('unins000.exe','unins000.dat','unins000.msg','unrelated.txt')}
    if set(payload)!=expected or 'Nexus.exe' not in expected:
        raise ValueError('Installer file set changed: '+str(sorted(set(payload)^expected)))
    for name,h in payload.items():
        if digest(root/name)!=h: raise ValueError('Installed digest mismatch: '+name)
    print('Verified',len(payload),'installed files against CycloneDX, excluding notices and uninstaller')

if __name__=='__main__':
    {'create':create,'verify':verify}[sys.argv[1]](Path(sys.argv[2]))
