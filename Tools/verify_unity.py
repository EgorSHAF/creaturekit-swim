"""Run a release smoke test in a disposable editor project. Requires a licensed editor."""
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
git_install = sys.argv[2:] == ['--git']
if len(sys.argv) != 2 and not git_install:
    raise SystemExit('Usage: python Tools/verify_unity.py PATH_TO_UNITY [--git]')
editor = Path(sys.argv[1]).resolve(strict=True)
if not git_install:
    subprocess.run([sys.executable, str(root/'Tools/check.py'), '--pack'], check=True)
pkg = root/'Packages/com.creaturekit.swim'
version = json.loads((pkg/'package.json').read_text(encoding='utf-8'))['version']
archive = root/f'{pkg.name}-{version}.tgz'

with tempfile.TemporaryDirectory(prefix='swim-preview-') as tmp:
    project = Path(tmp)/'Project'
    for folder in ('Assets/Editor','ProjectSettings','Packages'):
        (project/folder).mkdir(parents=True)
    dependency = 'file:../../local.tgz'
    if git_install:
        tag = 'v' + version
        dependency = f'https://github.com/EgorSHAF/creaturekit-swim.git?path=/Packages/{pkg.name}#{tag}'
        if dependency not in (root/'README.md').read_text(encoding='utf-8').splitlines():
            raise SystemExit('Expected tagged URL missing from README.')
        expected = subprocess.check_output(
            ['git', 'rev-parse', '--verify', f'refs/tags/{tag}^{{commit}}'],
            cwd=root, text=True).strip()
    else:
        shutil.copyfile(archive, Path(tmp)/'local.tgz')
    shutil.copyfile(root/'Tools/Trial.cs.txt', project/'Assets/Editor/Trial.cs')
    (project/'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 6000.6.7f1\n')
    manifest = {'dependencies': {
        pkg.name: dependency,
        'com.unity.test-framework': '1.8.0',
        'com.unity.modules.imgui': '1.0.0',
        'com.unity.modules.animation': '1.0.0',
        'com.unity.modules.imageconversion': '1.0.0'
    }, 'testables': [pkg.name]}
    (project/'Packages/manifest.json').write_text(json.dumps(manifest),encoding='utf-8')
    results = Path(tmp)/'results.xml'

    def run(name, *args):
        path = Path(tmp)/(name+'.log')
        cmd = [str(editor),'-projectPath',str(project),'-batchmode','-logFile',str(path),*args]
        print('Running',name,flush=True)
        status = subprocess.run(cmd,timeout=600)
        log = path.read_text(encoding='utf-8',errors='replace')
        if name == 'tests' and status.returncode and results.exists():
            for case in ET.parse(results).iter('test-case'):
                if case.get('result') == 'Failed':
                    print(case.get('name'), case.findtext('failure/message'))
        if status.returncode or 'Exception:' in log or 'error CS' in log:
            print('\n'.join(line for line in log.splitlines()
                            if 'Exception:' in line or 'error CS' in line)[-1600:])
            raise RuntimeError(f'{name} failed, exit code {status.returncode}')
        return log

    imported = run('import','-nographics','-executeMethod','Trial.Import','-quit')
    assert 'KIT_IMPORT ' in imported
    if git_install:
        lock = json.loads((project/'Packages/packages-lock.json').read_text(encoding='utf-8-sig'))
        item = lock['dependencies'][pkg.name]
        if (item['source'], item['version'], item['hash']) != ('git', dependency, expected):
            raise RuntimeError('Resolved package differs from the tagged README install.')
        print('Verified Git install:', tag, expected, flush=True)
    run('tests','-nographics','-runTests','-testPlatform','EditMode','-testResults',str(results))
    result = ET.parse(results).getroot()
    if result.get('result') != 'Passed' or int(result.get('passed')) < 22:
        for case in result.iter('test-case'):
            if case.get('result') == 'Failed':
                print(case.get('name'), case.findtext('failure/message'))
        raise RuntimeError('Expected the complete preview suite to pass.')
    print('Edit Mode passes:',result.get('passed'))
    log = run('play','-executeMethod','Trial.Play')
    for count in (1,2):
        assert f'KIT_PLAY rigs={count} ' in log
    print('Verified both sample scenes in Play Mode.')
