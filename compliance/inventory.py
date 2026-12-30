"""Rebuild the reference CycloneDX inventory and optionally index Git objects."""
from pathlib import Path
import csv, json, subprocess, sys

root = Path('docs/compliance')
sources = json.loads((root/'sources.json').read_text())
archives=json.loads((root/'origins.json').read_text())['sha512']
components = []
for key, data in json.loads((root/'nuget.json').read_text()).items():
    name, version = key.split('/')
    lic = data['license']
    info = {'type':'library','name':name,'version':version,'purl':'pkg:nuget/'+key.replace('/','@'),
            'hashes':[{'alg':'SHA-512','content':archives[key]}],
            'properties':[{'name':'nexus:projects','value':','.join(data['projects'])},
                          {'name':'nexus:restore-contentHash','value':data['sha512']}]}
    if lic in ('MIT','MPL-2.0','Apache-2.0'):
        info['licenses']=[{'license':{'id':lic}}]
    for field in ('copyright','authors'):
        if data[field]: info['author' if field=='authors' else field]=data[field]
    components.append(info)
for name,data in sources.items():
    components.append({'type':'library','name':name,'version':data['commit'],
        'licenses':[{'license':{'name':data['license']}}], 'scope':'excluded' if data['role'] in ('external reference','lab','NuGet') else 'required',
        'properties':[{'name':'nexus:source','value':data['url']},{'name':'nexus:role','value':data['role']}]})
for name,data in json.loads((root/'pawn.json').read_text()).items():
    components.append({'type':'file','name':name,'version':'0.2.2','licenses':[{'license':{'id':'LGPL-2.1-or-later'}}],
                       'hashes':[{'alg':'SHA-256','content':data['sha256']}]})
for line in Path('docs/licenses/Nexus-Icons.txt').read_text().splitlines():
    if 'https://cdn.jsdelivr.net/' in line:
        name,source,lic,url=line.split(' · ')
        components.append({'type':'file','name':url.split('/')[-1],'version':url.rsplit('@',1)[1].split('/')[0],
                           'licenses':[{'license':{'name':lic}}],'properties':[{'name':'nexus:source','value':url}]})
for db,version,author,sha in (
    ('pci.ids','2025.11.16','Martin Mares and Albert Pool','a688eb977d4d0c421b4094da456cacb2c6ba29c1b4c9b9fdede263eb86996292'),
    ('usb.ids','2025.09.15','Stephen J. Gowdy (maintainer)','0613c20decbe86bd2682c4a3210c78d956f4b8d1e061d60d755be0c63f9eff44')):
    project=sources['DiskInfoToolkit']
    item={'type':'file','name':db,'version':version,'author':author,
          'hashes':[{'alg':'SHA-256','content':sha}],
          'properties':[{'name':'nexus:source','value':project['url']+'/blob/'+project['commit']+'/DiskInfoToolkit/Resources/'+db}]}
    if db=='pci.ids':item['licenses']=[{'expression':'GPL-2.0-or-later OR BSD-3-Clause'}]
    else:
        # The NuGet assembly contains CRLF. Keep the digest of the LF source separately.
        item['properties'].extend([{'name':'nexus:redistribution','value':'unresolved'},
                                   {'name':'nexus:source-sha256','value':sha}])
        item['hashes'][0]['content']='b37a2efd4421e8704ee68cb1474ff23124e0700f9df443a6fb23e3f47d2768dc'
    components.append(item)
bom={'bomFormat' :'CycloneDX','specVersion':'1.5','version':1,
     'metadata':{'component':{'type':'application','name':'Nexus','version':'1.4.0'}},'components':components}
(root/'sbom.cdx.json').write_text(json.dumps(bom,indent=1)+'\n', encoding='utf-8')
if len(sys.argv)==1: sys.exit()
base=Path(sys.argv[1])
with (root/'files.csv').open('w',newline='',encoding='utf-8') as out:
    writer=csv.writer(out,lineterminator='\n')
    writer.writerow(['origin','commit','path','git-object','screen'])
    reset={}
    for name,source in list(sources.items())+[('Nexus',{'commit':'HEAD'})]:
        repo=Path('.') if name=='Nexus' else Path('vendor',name) if name in ('Rufus','Schneegans') else base/name
        def git(*args):
            return subprocess.check_output(['git','-C',repo,*args]).decode()
        rev=git('rev-parse',source['commit']).strip()
        for row in git('ls-tree','-rz',rev).split('\0')[:-1]:
            metadata,path=row.split('\t',1)
            sha=metadata.split()[-1]
            if name=='ResetExplode': reset[path]=sha
            if name=='Nexus' and path.startswith('docs/compliance/'): continue
            kind='review'
            if metadata.startswith('160000'): kind='gitlink'
            elif path.startswith('Drivers/'): kind='excluded-vendor'
            elif name=='Nexus' and path.startswith('src/Nexus.Wpf/') and path[14:] in reset:
                kind='base-same' if reset[path[14:]]==sha else 'base-name-changed-bytes'
            elif Path(path).suffix.lower() in ('.exe','.dll','.sys','.bin','.efi','.ico','.png','.svg','.ttf','.img','.zip','.cat'): kind='asset-review'
            writer.writerow([name,rev,path,sha,kind])
