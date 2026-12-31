"""Run from any directory with Python 3.10+ and Git."""
import gzip
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import tarfile

root = Path(__file__).resolve().parents[1]
pkg = root / 'Packages/com.creaturekit.swim'
manifest = json.loads((pkg/'package.json').read_text(encoding='utf-8'))
assert manifest['name'] == pkg.name and manifest['license'] == 'MIT'
version = manifest['version']
assert re.fullmatch(r'\d+\.\d+\.\d+(-preview\.\d+)?', version)
assert (root/'LICENSE').read_bytes() == (pkg/'LICENSE.md').read_bytes()
assert '#v'+version in (root/'README.md').read_text(encoding='utf-8')
assert (root/'docs/reef.gif').read_bytes()[:3] == b'GIF'
tracked = set(subprocess.check_output(['git','ls-files','-z'],cwd=root).decode().split('\0')) - {''}
assert tracked
guids = set()
for file in sorted(tracked):
    p = root/file
    assert p.is_file() and not p.is_symlink(), file
    assert p.name not in {'OPENAI_APPLICATION.md','.env','credentials.json'}, file
    assert p.suffix.lower() not in {'.key','.pfx','.pem','.dll','.exe','.fbx','.blend','.glb'}, file
    if p.suffix != '.gif':
        text = p.read_text(encoding='utf-8')
        assert not re.search(r'(?i)[a-z]:[\\/]users[\\/]|/h[o]me/[^/]+/|-----BEGIN [A-Z ]*PRIVATE KEY|github_pat_[a-z0-9_]{20,}|gh[pousr]_[a-z0-9]{25,}',text),file
        if p.suffix == '.md':
            for target in re.findall(r'\]\(([^)]+)\)',text):
                if not target.startswith(('https://','#')):
                    assert (p.parent/target.split('#')[0]).is_file(), (file,target)
    if pkg not in p.parents:
        continue
    if p.suffix == '.meta':
        target = p.with_suffix('')
        assert target.exists(),file
        guid = re.search(r'^guid: ([0-9a-f]{32})$',text,re.M)[1]
        assert guid not in guids,file
        guids.add(guid)
    else:
        assert file+'.meta' in tracked,file
        if p.suffix == '.cs':
            assert not re.search(r'\b(Game\.Creatures|UnityEngine\.Networking|System\.Net)\b',text),file
            if 'Runtime' in p.parts:
                assert 'UnityEditor' not in text,file
        if p.suffix == '.asmdef':
            assembly = json.loads(text)
            assert all(ref in {'CreatureKit.Swim','CreatureKit.Swim.Editor'} for ref in assembly.get('references',[]))
for folder in pkg.rglob('*'):
    if folder.is_dir() and not folder.name.endswith('~'):
        assert folder.relative_to(root).as_posix()+'.meta' in tracked
sample = pkg/manifest['samples'][0]['path']
assert {p.name for p in sample.glob('*.unity')} == {'FirstSwim.unity','Compare.unity'}
for scene in sample.glob('*.unity'):
    references = set(re.findall(r'guid: ([a-f0-9]{32})',scene.read_text(encoding='utf-8')))
    assert all(g in guids or g.startswith('0000000000000000') for g in references)
    assert len(references & guids) >= 2
print(f'Validated {len(tracked)} tracked files, {len(guids)} GUIDs and two sample scenes.')
if '--pack' in sys.argv:
    out = root/f'{pkg.name}-{version}.tgz'
    with gzip.GzipFile(str(out),'wb',mtime=0) as zipped, tarfile.open(fileobj=zipped,mode='w') as archive:
        for path in sorted(tracked):
            p = root/path
            if pkg in p.parents:
                entry = archive.gettarinfo(str(p),'package/'+p.relative_to(pkg).as_posix())
                entry.uid = entry.gid = entry.mtime = 0
                entry.uname = entry.gname = ''
                with p.open('rb') as stream:
                    archive.addfile(entry,stream)
    print(out.name,hashlib.sha256(out.read_bytes()).hexdigest())
