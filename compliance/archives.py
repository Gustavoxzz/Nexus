"""List historical Inno Setup packages in a hosted Linux runner. Never launch them."""
from pathlib import Path
import subprocess, json, hashlib, tempfile
out={}
for line in Path('docs/compliance/releases.jsonl').read_text().splitlines():
    release=json.loads(line)
    for a in release['assets']:
        if 'setup' not in a['name'].lower() or not a['name'].endswith('.exe'): continue
        path=release['tag_name']+'/'+a['name']
        with tempfile.TemporaryDirectory() as d:
            f=Path(d)/'archive.exe'
            subprocess.run(['curl','--proto','=https','--retry','2','-fsSL','-o',f,'https://github.com/Gustavoxzz/Nexus/releases/download/'+path],check=True)
            with f.open('rb') as stream:
                if 'sha256:'+hashlib.file_digest(stream,'sha256').hexdigest()!=a['digest']: raise ValueError(path)
            r=subprocess.run(['reader/target/debug/examples/list',f],capture_output=True,text=True,errors='replace',timeout=90)
            out[path]=dict(exit=r.returncode,diagnostic=r.stderr[:500],files=r.stdout.splitlines())
            print(path,r.returncode,len(r.stdout.splitlines()),r.stderr[:120])
Path('archives.json').write_text(json.dumps(out,indent=1))
