"""Read a fixed audit snapshot, never execute binaries or extract untrusted paths."""
import json, os, subprocess, hashlib, zipfile, tempfile
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor

def inspect(item):
    ident, url, digest = item
    with tempfile.TemporaryDirectory() as folder:
        f = Path(folder)/'asset'
        args = ['curl','-fsSL','--retry','2','--max-time','100','--proto','=https','-o',str(f)]
        if ident.startswith('artifact'):
            args.extend(['-H','Authorization: Bearer '+os.environ['GH_TOKEN']])
        if subprocess.call(args+[url], stderr=subprocess.DEVNULL):
            return ident,dict(status='unavailable')
        with f.open('rb') as stream:
            sha = 'sha256:' + hashlib.file_digest(stream,'sha256').hexdigest()
        result = dict(status='verified' if digest==sha else 'review',digest=sha)
        if zipfile.is_zipfile(f):
            with zipfile.ZipFile(f) as z:
                result['entries']=len(z.filelist)
                result['legal']=[n for n in z.namelist() if any(x in n.lower() for x in ('licen','notice','copying','source','third_party'))]
        return ident,result

items=[]
for r in map(json.loads,Path('docs/compliance/releases.jsonl').read_text().splitlines()):
    for asset in r['assets']:
        path=r['tag_name']+'/'+asset['name']
        items.append((path,'https://github.com/Gustavoxzz/Nexus/releases/download/'+path,asset['digest']))
for a in map(json.loads,Path('docs/compliance/artifacts.jsonl').read_text().splitlines()):
    i=str(int(a['id']))
    items.append(('artifact/'+i,'https://api.github.com/repos/Gustavoxzz/Nexus/actions/artifacts/'+i+'/zip',a['digest']))
with ThreadPoolExecutor(3) as pool:
    results=dict(pool.map(inspect,items))
Path('history.json').write_text(json.dumps(results,indent=1))
print('Verified',sum(x['status']=='verified' for x in results.values()),'of',len(items))
