"""Resolve declared rights from actual NuGet metadata, including transitive and test dependencies."""
import hashlib
import json
from pathlib import Path
import xml.etree.ElementTree as ET

packages = {}
for assets in sorted(Path('.').glob('**/obj/project.assets.json')):
    project = assets.parent.parent.as_posix()
    data = json.loads(assets.read_text(encoding='utf-8-sig'))
    roots = list(map(Path, data['packageFolders']))
    for key, lib in data['libraries'].items():
        if lib['type'] != 'package':
            continue
        if key not in packages:
            package = next(p / lib['path'] for p in roots if (p / lib['path']).exists())
            meta = ET.parse(next(package.glob('*.nuspec'))).find('{*}metadata')
            repo = meta.find('{*}repository')
            row = {k: meta.findtext('{*}'+k) or '' for k in ('authors','copyright','license','licenseUrl','projectUrl')}
            row.update(repository=repo.attrib if repo is not None else {}, sha512=lib['sha512'], projects=[],
                       notices=sorted(f.relative_to(package).as_posix() for f in package.rglob('*') if f.is_file()
                                      and f.name.lower().startswith(('license','licence','notice','copying','thirdparty','third-party'))))
            packages[key] = row
        if packages[key]['sha512'] != lib['sha512']:
            raise ValueError(key)
        packages[key]['projects'].append(project)
out = Path('artifacts/legal')
out.mkdir(parents=True, exist_ok=True)
(out/'nuget.json').write_text(json.dumps(packages,sort_keys=True,indent=1),encoding='utf-8')
folder = Path('artifacts/wpf-win-x64')
files = {p.relative_to(folder).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(folder.rglob('*')) if p.is_file()}
assert 'Nexus.exe' in files and len(packages)>15
(out/'payload.json').write_text(json.dumps(files,indent=1),encoding='utf-8')
print(len(packages),len(files))
