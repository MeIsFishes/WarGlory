"""One-task inventory and content comparison. Does not mutate project assets."""
import collections
import concurrent.futures
import hashlib
import json
import os
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[3]
TEMP = ROOT / 'AutoDoc/Temp'
OUT = Path(__file__).parent
MEDIA = {'.png', '.jpg', '.jpeg', '.webp', '.gif', '.svg', '.wav', '.ogg', '.mp3', '.flac', '.zip', '.psd', '.kra', '.blend', '.aseprite', '.ase', '.fbx', '.obj', '.mtl'}

def digest(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()

def files_at(path):
    for base, dirs, files in os.walk(path, followlinks=False):
        for name in dirs:
            p = Path(base) / name
            if p.is_symlink() or p.is_junction():
                raise RuntimeError(f'Linked directory requires separate review: {p}')
        for name in files:
            yield Path(base) / name

def image_info(path):
    if path.suffix.lower() != '.png':
        return None
    with path.open('rb') as f:
        header = f.read(26)
    if header[:8] == b'\x89PNG\r\n\x1a\n':
        w, h = struct.unpack('>II', header[16:24])
        return [w, h, header[25]]

def main():
    paths = list(files_at(TEMP))
    entries = [{'path': p.relative_to(ROOT).as_posix(), 'bytes': p.stat().st_size, 'ext': p.suffix.lower()} for p in paths]
    resource_paths = [p for p in files_at(ROOT / 'Assets/Resources') if p.suffix.lower() in MEDIA]
    resource_by_size = collections.defaultdict(list)
    for p in resource_paths:
        resource_by_size[p.stat().st_size].append(p)
    candidates = [(p, e) for p, e in zip(paths, entries) if e['ext'] in MEDIA and not any(x.lower() in {'site-packages', '.venv', 'venv', 'node_modules', '__pycache__'} for x in p.parts)]
    sizes = {e['bytes'] for p, e in candidates}
    possible = [p for size in sizes for p in resource_by_size.get(size, [])]
    with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
        resource_hash = collections.defaultdict(list)
        for p, sha in zip(possible, pool.map(digest, possible)):
            resource_hash[sha].append(p.relative_to(ROOT).as_posix())
        for (p, entry), sha in zip(candidates, pool.map(digest, (p for p, e in candidates))):
            entry['sha256'] = sha
            entry['existing'] = resource_hash.get(sha, [])
            entry['png'] = image_info(p)
    (OUT / 'inventory.json').write_text(json.dumps(entries, ensure_ascii=False, indent=1), encoding='utf-8')
    unique = [e for e in entries if 'sha256' in e and not e['existing']]
    groups = collections.defaultdict(list)
    for e in unique:
        key = '/'.join(e['path'].split('/')[2:-1])
        groups[key].append(e)
    lines = []
    for key, es in sorted(groups.items(), key=lambda kv: -sum(e['bytes'] for e in kv[1])):
        names = [Path(e['path']).name for e in es]
        lines.append({'directory': key, 'count': len(es), 'bytes': sum(e['bytes'] for e in es), 'extensions': dict(collections.Counter(e['ext'] for e in es)), 'samples': names[:8]})
    (OUT / 'unique-media-groups.json').write_text(json.dumps(lines, ensure_ascii=False, indent=1), encoding='utf-8')
    print(json.dumps({'files': len(entries), 'bytes': sum(e['bytes'] for e in entries), 'media': len(candidates), 'already_preserved': sum(bool(e.get('existing')) for e in entries), 'unique_media': len(unique), 'unique_bytes': sum(e['bytes'] for e in unique), 'meta': sum(e['ext']=='.meta' for e in entries), 'unique_top_groups': lines[:25]}, ensure_ascii=False, indent=1))

if __name__ == '__main__':
    main()
