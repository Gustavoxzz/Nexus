"""Source and relink laboratory. No device API, module execution or distribution."""
import json, subprocess, sys, struct, hashlib, os
from pathlib import Path

base=Path.cwd()
docs=base/'docs/compliance'
sources=json.loads((docs/'sources.json').read_text())
root=Path(os.environ['RUNNER_TEMP'])/'nexus-sources'
root.mkdir(exist_ok=True)
def run(*args,cwd=root):
    subprocess.run(args,cwd=cwd,check=True)
def checkout(key):
    src=sources[key]
    path=root/key
    run('git','init','-q',path)
    run('git','-c','core.autocrlf=false','fetch','--depth=1',src['url'],src['commit'],cwd=path)
    run('git','-c','core.autocrlf=false','checkout','--detach',src['commit'],cwd=path)
    return path

lhm=checkout('LibreHardwareMonitorLib')
folder=lhm/'LibreHardwareMonitorLib/Resources/PawnIo'
expected=json.loads((docs/'pawn.json').read_text())
for name,record in expected.items():
    if hashlib.sha256((folder/name).read_bytes()).hexdigest()!=record['sha256']:raise ValueError(name)

if sys.argv[1]=='modules':
    modules=checkout('PawnIO.Modules')
    sources['compiler']=dict(url='https://github.com/compuphase/pawn',commit='e0cba25c92ea5990df46c87c85b4f2da9a6f23e7')
    compiler=checkout('compiler')
    # The source tag lacks the icon and generated SVN metadata for its Windows version resource.
    cmake=compiler/'compiler/CMakeLists.txt'
    cmake.write_text(cmake.read_text().replace(' pawncc.rc)',')'))
    run('cmake','-S',compiler/'compiler','-B','build','-A','x64','-DCMAKE_POLICY_VERSION_MINIMUM=3.5')
    run('cmake','--build','build','--config','Release','--target','pawncc')
    mismatch=[]
    for name in expected:
        source=Path(name).with_suffix('.p')
        run(root/'build/Release/pawncc.exe',source,'-iinclude','-C64','-;+','-(+','-p',cwd=modules)
        payload=(folder/name).read_bytes()
        size=struct.unpack_from('<I',payload)[0]
        compiled=(modules/source.with_suffix('.amx')).read_bytes()
        if not compiled or size!=512 or compiled!=payload[4+size:]:
            mismatch.append(name)
        print(name,len(compiled),len(payload)-size-4,hashlib.sha256(compiled).hexdigest())
    if mismatch: raise ValueError('Different AMX files: '+str(mismatch))
    print('PASS 12 upstream AMX payloads identical, signatures excluded')
elif sys.argv[1]=='libraries':
    checkout('PawnIO.Modules')  # Include only module sources and headers in the offline review kit.
    for key in ('BlackSharp.Core','DiskInfoToolkit','RAMSPDToolkit-NDD','LibreHardwareMonitorLib'):
        repo=lhm if key=='LibreHardwareMonitorLib' else checkout(key)
        project=key.removesuffix('-NDD')
        if key=='DiskInfoToolkit':
            helper=repo/'Tools/GZipSingleFile/GZipSingleFile.csproj'
            helper.write_text(helper.read_text(encoding='utf-8-sig').replace('net8.0','net10.0'))
        run('dotnet','build',repo/project/(project+'.csproj'),'-c','Release_NDD' if key.endswith('-NDD') else 'Release',
            '-f','net10.0','-p:TargetFrameworks=net10.0','-p:GeneratePackageOnBuild=false','-p:RuntimeIdentifiers=win-x64',
            '-p:PlatformTarget=x64','-o',root/'out'/key,'-v:q')
        if not (root/'out'/key/(key+'.dll')).is_file():raise ValueError(key)
        print('PASS build',key)
else: raise ValueError('Unknown operation')
