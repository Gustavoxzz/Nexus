"""Compare official signed module bytes without loading them."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import hashlib, zipfile, io, json, sys, urllib.request
root=Path('docs/compliance')
def read(line):
    version,url,digest=line.split('\t')
    if not digest: return version,{}  # No published digest for 0.1.0/0.1.1
    assert url.startswith('https://github.com/namazso/PawnIO.Modules/releases/download/')
    raw=urllib.request.urlopen(url,timeout=40).read()
    assert 'sha256:'+hashlib.sha256(raw).hexdigest()==digest
    archive=zipfile.ZipFile(io.BytesIO(raw))
    return version,{hashlib.sha256(archive.read(n)).hexdigest():n for n in archive.namelist() if n.endswith('.bin')}
with ThreadPoolExecutor(3) as pool:
    data=dict(pool.map(read,(root/'pawn-releases.tsv').read_text().splitlines()))
result={}
for p in sorted((Path(sys.argv[1])/'LibreHardwareMonitorLib/Resources/PawnIo').glob('*.bin')):
    h=hashlib.sha256(p.read_bytes()).hexdigest()
    matches={v:a[h] for v,a in data.items() if h in a}
    print(p.name,list(matches))
    result[p.name]={'sha256':h,'matches':matches}
assert len(result)==12
(root/'pawn.json').write_text(json.dumps(result,indent=2))
