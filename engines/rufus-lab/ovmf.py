"""Extract exactly two digest-pinned OVMF images without installing or executing package scripts."""
import hashlib
import io
import sys
import tarfile
from pathlib import Path


def verify(data, digest):
    if hashlib.sha256(data).hexdigest() != digest:
        raise ValueError("OVMF integrity mismatch")


def extract(directory):
    deb = (directory / "ovmf.deb").read_bytes()
    verify(deb, "78e0d54df11fc77406cb7a0bc9a39e5bca6d1cbe06556b91d9a73491c52decdf")
    # Fixed Debian ar archive, containing control.tar.xz and data.tar.xz.
    pos = 8
    for name in ("debian-binary", "control.tar.xz", "data.tar.xz"):
        if deb[pos:pos+16].decode().strip().rstrip("/") != name:
            raise ValueError("Unexpected package layout")
        length = int(deb[pos+48:pos+58])
        pos += 60
        member = deb[pos:pos+length]
        pos += length + length % 2
    with tarfile.open(mode="r:xz", fileobj=io.BytesIO(member)) as archive:
        for name, digest in (
            ("OVMF_CODE_4M.fd", "624e06de18b4fa535e90db7160d00d3d07d206422b89999bf1e27d920264e4e0"),
            ("OVMF_VARS_4M.fd", "5d2ac383371b408398accee7ec27c8c09ea5b74a0de0ceea6513388b15be5d1e"),
        ):
            data = archive.extractfile("./usr/share/OVMF/" + name).read()
            verify(data, digest)
            with (directory / name).open("xb") as output:
                output.write(data)
            print("Verified", name, digest)


if __name__ == "__main__":
    extract(Path(sys.argv[1]))
