"""Internal inventory checks. Public distribution stays closed until reviewed."""
from pathlib import Path
import hashlib, json, sys

def read(file):
    return json.loads(Path(file).read_text(encoding='utf-8-sig'))

def check(folder, release):
    issues=[]
    for path,expected in read('compliance/notices.json').items():
        if hashlib.sha256(Path(path).read_bytes().replace(b'\r\n',b'\n')).hexdigest()!=expected:
            issues.append('Notice mismatch: '+path)
    packages=read('docs/compliance/nuget.json')
    if read(folder/'nuget.json')!=packages:
        issues.append('Dependency inventory or attribution changed')
    actual=read(folder/'payload.json')
    reference=read('docs/compliance/payload.json')
    if set(actual)!=set(reference):
        issues.append('Unexpected payload delta: '+str(sorted(set(actual)^set(reference))))
    for name in sorted(set(reference) & set(actual) - {'Nexus.exe','Nexus.dll'}):
        if reference[name]!=actual[name]:
            issues.append('Unexpected dependency digest: '+name)
    if release:
        issues.extend(read('compliance/blockers.json').values())
        # Removing an issue from the register or adding an empty archive must never unlock a release.
        if not Path('artifacts/corresponding-source.tar').is_file():
            issues.append('Missing corresponding source')
        issues.append('No approved source, final installer and license attestation for this revision')
    return issues

if __name__=='__main__':
    if sys.argv[1:] not in (['--audit'],['--release']): sys.exit('Specify --audit or --release')
    errors=check(Path('artifacts/legal'),sys.argv[1]=='--release')
    if errors: sys.exit('\n'.join(errors))
    print('Internal inventory only. No distribution authorized.')
