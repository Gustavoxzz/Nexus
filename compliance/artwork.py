"""Recheck the original SVG bytes without installing packages or running npm scripts."""
import base64, hashlib, json, tarfile, sys
from pathlib import Path

assets=Path('src/Nexus.Wpf/BrandAssets')
record=Path('docs/compliance/artwork.json')
terms=Path('docs/licenses/Nexus-Icons.txt').read_text(encoding='utf-8')
archives={
    'simple-icons@16.41.0':'29nOUWjDlGmcPn2IOPbYRsvDDPnQgtI3WHv2Fm/BD4eVe8rtdf+h07v4rAEco0B/jx9H3vsFjPbKZzrbzs/xbQ==',
    '@fortawesome/fontawesome-free@6.7.2':'JUOtgFW6k9u4Y+xeIaEiLr3+cjoUPiAuLXoyKOJSia6Duzb7pq+A76P9ZdPDoAoxHdHzq6gE9/jKBGXlZT8FbA=='
}

def digest(data):
    return hashlib.sha256(data).hexdigest()

def inspect(folder):
    result={}
    for key,pin in archives.items():
        name,version=key.rsplit('@',1)
        archive=folder/(version+'.tgz')
        if hashlib.sha512(archive.read_bytes()).digest()!=base64.b64decode(pin):
            raise ValueError(key)
        with tarfile.open(archive,'r:gz') as tar:
            def read(path):
                return tar.extractfile('package/'+path).read()
            if name=='simple-icons':
                entries={item['slug']:item for item in json.loads(read('data/simple-icons.json')) if 'slug' in item}
            elif b'Icons: CC BY 4.0 License' not in read('LICENSE.txt'):
                raise ValueError('Missing Font Awesome icon terms')
            for line in terms.splitlines():
                prefix='https://cdn.jsdelivr.net/npm/'+key+'/'
                if prefix not in line: continue
                app,_,license_name,url=line.split(' · ')
                path=url.removeprefix(prefix)
                svg=Path(path)
                data=read(path)
                if svg.name in result or (assets/svg.name).read_bytes()!=data:
                    raise ValueError(path)
                if name=='simple-icons':
                    entry=entries[svg.stem]
                    license_id=entry['license']['type']
                    source=entry['source']
                    if source not in terms: raise ValueError(source)
                else:
                    license_id='CC-BY-4.0'
                    source='https://fontawesome.com/license/free'
                if license_name.replace('CC BY ','CC-BY-')!=license_id:
                    raise ValueError(app)
                result[svg.name]=dict(app=app,archive=key,member=path,sha256=digest(data),license=license_id,source=source)
    return dict(sha512Base64=archives,icons=result)

if __name__=='__main__':
    data=inspect(Path(sys.argv[1])) if len(sys.argv)==2 else json.loads(record.read_text(encoding='utf-8'))
    if data['sha512Base64']!=archives or set(data['icons'])!={x.name for x in assets.iterdir()}:
        raise ValueError('Archive or icon inventory changed')
    for name,info in data['icons'].items():
        if digest((assets/name).read_bytes())!=info['sha256'] or info['archive']+'/'+info['member'] not in terms:
            raise ValueError(name)
    if len(sys.argv)==2:
        record.write_text(json.dumps(data,indent=1,sort_keys=True)+'\n',encoding='utf-8')
    print('Verified',len(data['icons']),'SVG against', 'archives' if len(sys.argv)==2 else 'pinned evidence')
