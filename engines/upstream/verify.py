"""Check the tracked Git trees, including the index, modes and local modifications."""
from pathlib import Path
import json
import subprocess

root = Path(__file__).resolve().parents[2]


def git(path, *args):
    return subprocess.check_output(['git', '-C', path, *args], text=True, encoding='utf-8').strip()


def verify():
    manifest = json.loads(Path(__file__).with_name('lock.json').read_text())
    for name, pin in manifest.items():
        directory = root / 'vendor' / name
        rel = directory.relative_to(root).as_posix()
        tree = git(directory, 'rev-parse', 'HEAD^{tree}')
        commit = git(directory, 'rev-parse', 'HEAD')
        url = git(root, 'config', '--file', '.gitmodules', 'submodule.' + rel + '.url')
        files = git(directory, 'ls-files').splitlines()
        if (commit != pin['commit'] or tree != pin['tree'] or len(files) != pin['files']
                or url != pin['url'] or git(root, 'ls-files', '-s', rel).split()[:2] != ['160000', commit]
                or git(directory, 'status', '--porcelain', '--untracked-files=all')
                or git(directory, 'submodule', 'status', '--recursive')
                or any(not (directory / item).is_file() for item in files)):
            raise RuntimeError(f'Invalid or modified upstream: {name}')
        print(f'{name} commit={commit} tree={tree} files={len(files)}')


if __name__ == '__main__':
    verify()
