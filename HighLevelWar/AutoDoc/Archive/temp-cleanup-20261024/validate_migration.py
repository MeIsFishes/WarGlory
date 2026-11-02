import collections
import concurrent.futures
import json
import re
from pathlib import Path
from audit_temp import ROOT, OUT, digest

result=json.loads((OUT/'migration-result.json').read_text(encoding='utf-8'))
baseline=json.loads((OUT/'asset-baseline.json').read_text(encoding='utf-8'))
unique={i['target']:i for i in result['items']}
errors=[]
with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
    def verify(pair):
        target,item=pair
        p=ROOT/target
        if not p.is_file():
            return ['missing',target]
        if p.suffix.lower() not in {'.json','.md','.txt','.csv','.setting','.html','.tsv','.obj','.mtl'} and item['archived_sha256']!=item['sha256']:
            return ['media changed during migration',target]
        if p.suffix.lower()=='.json' and target not in baseline:
            try: json.loads(p.read_bytes())
            except Exception as ex: return ['invalid json',target,str(ex)]
        return None
    errors.extend(e for e in pool.map(verify,unique.items()) if e)

# Verify unique media filenames against all original assets and other recovered
# files, independently of directory-based runtime exclusions.
media_ext={'.png','.jpg','.jpeg','.webp','.gif','.wav','.ogg','.mp3','.flac','.obj','.fbx','.svg'}
names=collections.defaultdict(list)
for directory in ['Assets/Resources','Assets/Scenes','Assets/Editor']:
    for p in (ROOT/directory).rglob('*'):
        if p.is_file() and p.suffix.lower() in media_ext:
            names[p.stem].append(p.relative_to(ROOT).as_posix())
for target in unique:
    if target not in baseline and Path(target).suffix.lower() in media_ext and len(names[Path(target).stem])!=1:
        errors.append(['name collision',target,names[Path(target).stem]])

changed_existing=[]
missing_existing=[]
for name,entry in baseline.items():
    p=ROOT/name
    if not p.exists(): missing_existing.append(name)
    elif p.stat().st_size!=entry['size'] or p.stat().st_mtime_ns!=entry['mtime_ns']:
        changed_existing.append(name)
unexpected=[p for p in changed_existing if p not in result['changed_text']]

readme_targets=[]
for action in ['Light','Heavy']:
    p=ROOT/f'Assets/Resources/Editor/Crown/ArtMedia/combat-animation/IMP-SWD-Primary-{action}/README.md'
    text=p.read_text(encoding='utf-8-sig')
    for match in re.finditer(r'`(Assets/Resources/Editor/Crown/[^`]+/)`',text):
        target=match.group(1)
        readme_targets.append({'path':target,'exists':(ROOT/target).is_dir()})
        if not (ROOT/target).is_dir(): errors.append(['README directory missing',target])

stats={'mapped_sources':len(result['items']),'physical_targets':len(unique),'new_files':result['new_files'],'new_bytes':sum((ROOT/t).stat().st_size for t in unique if t not in baseline),'reused_mappings':sum(i['reused'] for i in result['items']),'changed_existing':changed_existing,'unexpected_existing_changes':unexpected,'missing_existing':missing_existing,'readme_targets':readme_targets,'errors':errors}
(OUT/'validation.json').write_text(json.dumps(stats,ensure_ascii=False,indent=1),encoding='utf-8')
print(json.dumps(stats,ensure_ascii=False,indent=1))
if errors or missing_existing:
    raise SystemExit(1)
