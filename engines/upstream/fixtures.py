"""Generate inert, synthetic file inputs. The boot signature alone contains no executable code."""
import bz2
import gzip
import lzma
from pathlib import Path
import sys
import zipfile

root = Path(sys.argv[1])
plain = root / 'plain'
plain.mkdir()
(plain / 'readme.txt').write_text('Nexus data fixture')
empty = bytes(65536)
image = empty[:510] + bytes([0x55, 0xaa]) + empty[512:]
for name, data in {
    'empty.img': empty, 'test.img': image, 'test.img.gz': gzip.compress(image),
    'test.img.bz2': bz2.compress(image), 'test.img.xz': lzma.compress(image),
    'test.img.lzma': lzma.compress(image, format=lzma.FORMAT_ALONE),
}.items():
    with (root / name).open('xb') as f:
        f.write(data)
with zipfile.ZipFile(root / 'test.zip', 'x', compression=zipfile.ZIP_DEFLATED) as archive:
    archive.writestr('test.img', image)
