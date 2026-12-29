"""Offline checks for attribution, binary evidence and common credential patterns. No content logging."""
from pathlib import Path
import hashlib, json, re, subprocess

data=Path('docs/compliance')
def digest(b):
    return hashlib.sha256(b).hexdigest()

def require(ok, label):
    if not ok: raise ValueError(label)

# Match actual packaged assets to both the code index and the licensed upstream locations.
assets=Path('src/Nexus.Wpf/BrandAssets')
icons=re.findall(r'new\("([^"]+)","([^"]+)","([A-F0-9]+)"\)',(assets.parent/'BrandIndex.cs').read_text(encoding='utf-8'))
text=Path('docs/licenses/Nexus-Icons.txt').read_text(encoding='utf-8')
require(len(icons)==21 and {f.name for f in assets.iterdir()}=={f for f,_,_ in icons},'Icon set')
for f,url,sha in icons:
    require(url in text and digest((assets/f).read_bytes())==sha.lower(),f)
require({p.name for p in Path('src/Nexus.Wpf/Drivers').iterdir()}=={'LEIA-ME.md'},'Serial driver bundle')
modules=json.loads((data/'pawn.json').read_text())
require(len(modules)==12 and set.intersection(*(set(v['matches']) for v in modules.values()))=={'0.2.2'},'Pawn versions')
history=json.loads((data/'history.json').read_text())
require(len(history)==130 and all(r['status']=='verified' for r in history.values()),'Historical digests')
archives=json.loads((data/'archives.json').read_text())
require(len(archives)==19,'Archive count')
for path,r in archives.items():
    require(path in history and r.get('files'),path)
    if not path.endswith('licenses.zip'):
        require(set(r['matchingModules'])==set(modules),path)
    if r.get('apphost'):continue
    for source,installed in [('ResetExplode-MIT','ResetExplode-MIT'),('LibreHardwareMonitor-PawnIO-COPYING','LibreHardwareMonitor-PawnIO-COPYING'),('PawnIO-Upstream-README','LibreHardwareMonitor-PawnIO-README')]:
        b=Path('docs/licenses',source+'.txt').read_bytes().replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
        require(r['sha256'][installed+'.txt']==digest(b),path)
# Scope is the tracked working tree. Gitlinks, old commits and compressed data require separate review.
pattern=re.compile(rb'gh[pousr]_[a-zA-Z0-9]{36,}|github_pat_[A-Za-z0-9_]{78,}|-----BEGIN (?:RSA |OPENSSH |EC )?PRIVATE KEY-----|AKIA[0-9A-Z]{16}')
for path in subprocess.check_output(['git','ls-files','-z']).decode().split('\0')[:-1]:
    file=Path(path)
    if file.is_file(): require(not pattern.search(file.read_bytes()),'Review credential pattern in '+path)
print('Verified icon and archive attribution, driver exclusion and credential pattern checks')
