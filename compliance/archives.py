"""Inspect hosted archives without using untrusted output paths or executing payloads."""
from pathlib import Path
import subprocess, json, hashlib, tempfile, zipfile

out={}
names=['LibreHardwareMonitorLib.dll','LibreHardwareMonitor-PawnIO-README.txt',
       'LibreHardwareMonitor-PawnIO-COPYING.txt','ResetExplode-MIT.txt','Nexus.dll']
digest=lambda b:hashlib.sha256(b).hexdigest()
modules=json.loads(Path('docs/compliance/pawn.json').read_text())
reference={}
for name,data in modules.items():
    path=Path('lhm/LibreHardwareMonitorLib/Resources/PawnIo',name)
    content=path.read_bytes()
    if digest(content)!=data['sha256']: raise ValueError(name)
    reference[name]=content
for line in Path('docs/compliance/releases.jsonl').read_text().splitlines():
    release=json.loads(line)
    for a in release['assets']:
        if not a['name'].endswith(('.exe','.zip')): continue
        path=release['tag_name']+'/'+a['name']
        with tempfile.TemporaryDirectory() as d:
            f=Path(d)/'archive'
            subprocess.run(['curl','--proto','=https','--retry','2','-fsSL','-o',f,'https://github.com/Gustavoxzz/Nexus/releases/download/'+path],check=True)
            with f.open('rb') as stream:
                if 'sha256:'+hashlib.file_digest(stream,'sha256').hexdigest()!=a['digest']: raise ValueError(path)
            if a['name']=='Nexus-win-x64.exe':
                # Single-file apphost, not an Inno installer. No inference about compressed resources.
                content=f.read_bytes()
                out[path]=dict(apphost=True,incomplete=True,files=[a['name']],
                    matchingModules=[n for n,b in reference.items() if b in content])
                continue
            if path.endswith('.exe'):
                r=subprocess.run([Path('reader/target/debug/examples/list').resolve(),f],cwd=d,capture_output=True,text=True,errors='replace',timeout=120,check=False)
                files=r.stdout.splitlines()
                if r.returncode:
                    print(path, r.stderr[:250])
                    out[path]=dict(files=files, incomplete=True, diagnostic=r.stderr[:500])
                    continue
                slots={n:s.read_bytes() for i,n in enumerate(names) if (s:=Path(d)/f'slot{i}').exists()}
            else:
                with zipfile.ZipFile(f) as z:
                    files=z.namelist()
                    slots={Path(i.filename).name:z.read(i) for i in z.infolist() if Path(i.filename).name in names and i.file_size<33554432}
            matches=[n for n,b in reference.items() if b in slots.get(names[0],b'')]
            out[path]=dict(files=files,sha256={n:digest(b) for n,b in slots.items()},matchingModules=matches,
                mentions016=b'0.1.6' in slots.get(names[1],b''),serialResourceHints=[s for s in ('CH341SER.SYS','silabser.sys','ftdibus.sys','arduino.inf') if s.lower().encode() in slots.get(names[4],b'').lower()])
            print(path,len(files),len(matches))
if len(out)!=19 or any(not row["files"] for row in out.values()): raise ValueError("Incomplete list")
Path('archives.json').write_text(json.dumps(out,indent=1))
