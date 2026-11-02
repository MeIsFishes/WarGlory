import collections
import concurrent.futures
import json
import re
from pathlib import Path
from PIL import Image
from audit_temp import ROOT, OUT, TEMP, digest

entries = json.loads((OUT/'inventory.json').read_text(encoding='utf-8'))
by_path = {e['path']: e for e in entries}
keep = {}
references = []
missing = []
pattern = re.compile(r'AutoDoc[/\\]+Temp[/\\]+[^\s"\'`<>\)\]\}]+')
text_ext = {'.md', '.json', '.txt', '.csv', '.setting', '.html', '.tsv', '.obj', '.mtl'}
excluded_parts = {'__pycache__', '.venv', 'venv', 'site-packages', 'node_modules', 'backup', 'backups', 'before', 'pre-texture-fix'}

def resource_target(path, kind='ArtSources'):
    rel = path.removeprefix('AutoDoc/Temp/')
    return 'Assets/Resources/Editor/Crown/' + kind + '/RecoveredTemp/' + rel

def preserve(path, reason, target=None):
    if path not in by_path or Path(path).suffix.lower() == '.meta':
        return
    e = by_path[path]
    keep.setdefault(path, {'source': path, 'target': target or resource_target(path), 'reason': reason, 'bytes': e['bytes']})

def collect_refs(path, original=None):
    if path.suffix.lower() not in text_ext:
        return
    try:
        content = path.read_text(encoding='utf-8-sig')
    except (UnicodeError, OSError):
        return
    for m in pattern.finditer(content):
        ref = re.sub(r'[/\\]+', '/', m.group()).rstrip('.,;:。；，')
        absref = ROOT / ref
        if absref.is_file():
            preserve(ref, 'referenced by retained source/document', resource_target(ref, 'ReferenceEvidence'))
            references.append({'file': original or path.relative_to(ROOT).as_posix(), 'reference': ref})
        elif absref.is_dir() and ref != 'AutoDoc/Temp/':
            references.append({'file': original or path.relative_to(ROOT).as_posix(), 'reference': ref, 'directory': True})
            for e in entries:
                if e['path'].startswith(ref.rstrip('/')+'/') and not any(p.lower() in excluded_parts for p in Path(e['path']).parts) and Path(e['path']).suffix.lower() not in {'.py', '.pyc', '.ps1', '.cs', '.exe', '.dll', '.pyd'}:
                    preserve(e['path'], 'directory referenced by retained source/document', resource_target(e['path'], 'ReferenceEvidence'))
        else:
            missing.append({'file': original or path.relative_to(ROOT).as_posix(), 'reference': ref})

# Only current source/document trees; historical audits and future design documents are excluded.
for directory in ['Assets/Resources/Editor/Crown', 'AutoDoc/Art', 'AutoDoc/Design', 'AutoDoc/Program', 'AutoDoc/Project']:
    for path in (ROOT/directory).rglob('*'):
        if path.is_file() and path.suffix.lower() in text_ext:
            collect_refs(path)

# Unique reusable media: retain actual alpha artwork and original source formats;
# reject recognized screenshots, derived diagnostics, and retired/baseline revisions.
discard_dir = re.compile(r'(?i)(?:^|/)(?:[^/]*(?:backup|baseline|before|rejected|retired|archivedoutputs|native|controller|clock|diagnostic|review|acceptance|playback)[^/]*)(?:/|$)')
discard_name = re.compile(r'(?i)(?:^|[-_])(?:actual|native|before|baseline|review|contact|montage|comparison|compare|overview|diagnostic|audit|preview|timeline|palette|zoom|grid|sheet-review|checker|diff|overlay|proof|after|mask|matte)(?:[-_.]|$)')
source_name = re.compile(r'(?i)(?:^|[-_])(?:generated|raw|source|original|painted|redraw|concept|model|texture)(?:[-_.]|$)|^exec-')
audio_ext = {'.wav', '.mp3', '.ogg', '.flac'}
original_ext = {'.psd', '.kra', '.blend', '.aseprite', '.ase', '.fbx', '.obj', '.mtl', '.svg'}

def consider(e):
    if 'sha256' not in e or e['existing']:
        return None
    rel = e['path'].removeprefix('AutoDoc/Temp/')
    p = ROOT/e['path']
    if any(x.lower() in excluded_parts for x in p.parts) or discard_dir.search(rel):
        return None
    if e['ext'] in audio_ext:
        return (e['path'], 'unique original audio', 'AudioSources')
    if e['ext'] in original_ext:
        return (e['path'], 'unique editable/vector/model source', 'ArtSources')
    if e['ext'] not in {'.png', '.jpg', '.jpeg', '.webp'} or discard_name.search(p.name):
        return None
    if source_name.search(p.name):
        return (e['path'], 'unique named original/generation input', 'ArtSources')
    if e['ext'] in {'.png', '.webp'}:
        try:
            with Image.open(p) as im:
                if 'A' in im.getbands() and im.getchannel('A').getextrema()[0] < 255:
                    return (e['path'], 'unique transparent artwork retained conservatively', 'ArtSources')
        except OSError:
            pass
    return None

with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
    for result in pool.map(consider, entries):
        if result:
            path, reason, kind = result
            preserve(path, reason, resource_target(path, kind))

# Preserve provenance/registration and source license alongside retained artwork.
source_dirs = {str(Path(p).parent).replace('\\','/') for p in keep}
for e in entries:
    p = Path(e['path'])
    if str(p.parent).replace('\\','/') in source_dirs and p.suffix.lower() in text_ext and re.search(r'(?i)prompt|generat|selection|registration|source|manifest|license|licence|attribution|copyright|readme|storyboard|correction', p.name):
        preserve(e['path'], 'artwork provenance/registration/license')

# Close transitive Temp references before any deletion.
checked = set()
while True:
    todo = set(keep)-checked
    if not todo:
        break
    for path in todo:
        checked.add(path)
        collect_refs(ROOT/path, path)

for item in keep.values():
    item['sha256'] = by_path[item['source']].get('sha256') or digest(ROOT/item['source'])

plan = {'keep': list(keep.values()), 'references': references, 'preexisting_missing_references': missing}
(OUT/'preservation-plan.json').write_text(json.dumps(plan, ensure_ascii=False, indent=1), encoding='utf-8')
groups = collections.defaultdict(lambda: [0,0])
for k in keep.values():
    g = k['target'].split('/RecoveredTemp/')[0]
    groups[g][0] += 1
    groups[g][1] += k['bytes']
print(json.dumps({'keep':len(keep),'bytes':sum(k['bytes'] for k in keep.values()),'groups':groups,'references':len(references),'preexisting_missing':len(missing)},ensure_ascii=False,indent=1))
