"""Rebuild the Windows x64 offline runtime from independently pinned upstream archives."""
import hashlib
import pathlib
import shutil
import subprocess
import sys
import tempfile
import urllib.request
import zipfile

root = pathlib.Path(__file__).resolve().parent
target = root / 'runtime'
requirements = ('ctranslate2==4.6.0', 'sentencepiece==0.2.1', 'numpy==1.26.4',
                'pyyaml==6.0.2', 'setuptools==75.8.0', 'msvc-runtime==14.44.35112')
lock = {}
for line in (root / 'checksums.txt').read_text(encoding='utf-8').splitlines():
    if line.strip():
        digest, name = line.split()
        lock[name.casefold()] = digest

def verify(path, digest):
    with path.open('rb') as file:
        actual = hashlib.file_digest(file, 'sha256').hexdigest()
    if actual != digest:
        raise ValueError('Hash mismatch: ' + path.name)

with tempfile.TemporaryDirectory(prefix='.runtime-', dir=root) as area:
    area = pathlib.Path(area)
    downloads = area / 'downloads'
    downloads.mkdir()
    stage = area / 'ready'
    stage.mkdir()
    urllib.request.urlretrieve(
        'https://www.python.org/ftp/python/3.11.9/python-3.11.9-embed-amd64.zip',
        downloads / 'python.zip')
    subprocess.run([sys.executable, '-m', 'pip', '--isolated', 'download',
                    '--index-url', 'https://pypi.org/simple', '--disable-pip-version-check',
                    '-d', str(downloads), '--platform', 'win_amd64', '--python-version', '311',
                    '--implementation', 'cp', '--abi', 'cp311', '--no-deps',
                    '--only-binary=:all:', *requirements], check=True)
    files = {p.name.casefold(): p for p in downloads.iterdir() if p.is_file()}
    if files.keys() != lock.keys():
        raise ValueError(f'Unexpected archive names: {files.keys() ^ lock.keys()}')
    for name, digest in lock.items():
        verify(files[name], digest)
    for name in lock:
        file = files[name]
        with zipfile.ZipFile(file) as archive:
            if name.startswith('msvc_runtime'):
                dll = next(n for n in archive.namelist() if n.endswith('/data/msvcp140.dll'))
                (stage / 'msvcp140.dll').write_bytes(archive.read(dll))
            else:
                # Pinned upstream archives, plus reject traversal in every member.
                for member in archive.namelist():
                    path = pathlib.PurePosixPath(member.replace('\\', '/'))
                    if path.is_absolute() or '..' in path.parts or ':' in member:
                        raise ValueError('Unsafe archive path')
                archive.extractall(stage)
    if not (stage / 'python.exe').exists():
        raise ValueError('Embedded runtime incomplete')
    old = area / 'previous'
    if target.exists():
        target.rename(old)
    try:
        stage.rename(target)
    except Exception:
        if old.exists():
            old.rename(target)
        raise
    print('Verified and rebuilt Windows x64 runtime from pinned upstream files.')
