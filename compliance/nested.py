"""Review inner packages for the historical Actions snapshot. No installer execution."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import hashlib, json, os, shutil, subprocess, tempfile, zipfile

data=Path('docs/compliance')
history=json.loads((data/'history.json').read_text())
prior=json.loads((data/'archives.json').read_text())
known=next(iter(prior.values()))['sha256']
targets=set(known)-{'Nexus.dll'}
token=os.environ.pop('READ_ARTIFACTS')
reader=Path('reader/target/debug/examples/list').resolve()

def inspect(row):
    key='artifact/'+str(int(row['id']))
    baseline=history[key]
    if not (row['name'].endswith(('.exe','.zip')) or 'candidate' in row['name']):
        return key,dict(status='metadata',entries=baseline.get('entries',1))
    with tempfile.TemporaryDirectory() as folder:
        d=Path(folder)
        url='https://api.github.com/repos/Gustavoxzz/Nexus/actions/artifacts/'+str(int(row['id']))+'/zip'
        r=subprocess.run(['curl','-fsSL','--proto','=https','--max-time','100','--retry','2','-H','@-','-o',d/'wrapper',url],
            input=('Authorization: Bearer '+token+'\n').encode(),stderr=subprocess.DEVNULL)
        if r.returncode:return key,dict(status='unavailable')
        with (d/'wrapper').open('rb') as f:
            if 'sha256:'+hashlib.file_digest(f,'sha256').hexdigest()!=baseline['digest']:raise ValueError(key)
        # The v7 artifact API returns raw files for unwrapped uploads.
        if row['name'].endswith(('.exe','.zip')):
            (d/'wrapper').replace(d/'inner')
        else:
            with zipfile.ZipFile(d/'wrapper') as outer:
                items=[i for i in outer.infolist() if i.filename.lower().endswith('.zip')]
                if len(items)!=1 or items[0].file_size>=400*1024*1024:
                    return key,dict(status='candidate needs review',entries=outer.namelist())
                with outer.open(items[0]) as f, (d/'inner').open('wb') as g:
                    shutil.copyfileobj(f,g)
        if zipfile.is_zipfile(d/'inner'):
            with zipfile.ZipFile(d/'inner') as z:
                files=z.namelist()
                hashes={Path(i.filename).name:hashlib.sha256(z.read(i)).hexdigest() for i in z.infolist()
                    if Path(i.filename).name in targets and i.file_size<33554432}
        else:
            r=subprocess.run([reader,d/'inner'],cwd=d,text=True,capture_output=True,timeout=120)
            if r.returncode:return key,dict(status='parser failed')
            files=r.stdout.splitlines()
            hashes={name:hashlib.sha256((d/f'slot{i}').read_bytes()).hexdigest()
                    for i,name in enumerate(['LibreHardwareMonitorLib.dll', 'LibreHardwareMonitor-PawnIO-README.txt', 'LibreHardwareMonitor-PawnIO-COPYING.txt', 'ResetExplode-MIT.txt']) if (d/f'slot{i}').exists()}
        return key,dict(status='inspected',entries=len(files),sha256=hashes,
            matched=sorted(k for k,v in hashes.items() if known[k]==v),
            driverFiles=[p for p in files if p.lower().endswith(('.sys','.inf','.cat'))])
with ThreadPoolExecutor(3) as pool:
    results=dict(pool.map(inspect,map(json.loads,(data/'artifacts.jsonl').read_text().splitlines())))
Path('archives.json').write_text(json.dumps(results,indent=1))
print('Inspected packages',sum(r['status']=='inspected' for r in results.values()))
