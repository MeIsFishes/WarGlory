"""Copy a reviewed preservation plan, then repair its explicit path references.

Deletion is deliberately performed separately after the migration audit.
"""
import collections
import json
import re
import shutil
from pathlib import Path
from audit_temp import ROOT, OUT, digest

plan = json.loads((OUT/'preservation-plan.json').read_text(encoding='utf-8'))
inventory = {e['path']: e for e in json.loads((OUT/'inventory.json').read_text(encoding='utf-8'))}
media_ext = {'.png','.jpg','.jpeg','.webp','.gif','.svg','.wav','.mp3','.ogg','.flac','.obj','.mtl','.fbx','.psd','.kra','.blend','.ase','.aseprite','.zip'}
text_ext = {'.md','.json','.txt','.csv','.setting','.html','.tsv','.obj','.mtl'}
items = {e['source']: e for e in plan['keep']}
for source in ['AutoDoc/Temp/wings_flap_large.zip','AutoDoc/Temp/BattleAudio/fireworks.zip','AutoDoc/Temp/UnitReactionAudio/yelling.zip','AutoDoc/Temp/UnitReactionAudio/horse-source-page.html']:
    e=inventory[source]
    items[source]={'source':source,'target':'Assets/Resources/Editor/Crown/AudioSources/RecoveredTemp/'+source.removeprefix('AutoDoc/Temp/'),'bytes':e['bytes'],'sha256':e.get('sha256') or digest(ROOT/source),'reason':'original audio package or attribution page'}

# A globally unique asset name prevents archived originals from shadowing the
# filename-only lookup used by existing authoring tools. Reuse exact copies.
content_targets = {}
for item in items.values():
    source=item['source']
    inv=inventory[source]
    ext=Path(source).suffix.lower()
    item['reused']=False
    if ext in media_ext:
        if inv.get('existing'):
            item['target']=sorted(inv['existing'],key=lambda x:('/Editor/' not in x,len(x)))[0]
            item['reused']=True
        else:
            content_key=(item['sha256'],ext)
            if content_key in content_targets:
                item['target']=content_targets[content_key]
                item['reused']=True
            else:
                dest=Path(item['target'])
                name='TempSource_'+item['sha256'][:16]+'_'+dest.stem[:90]+dest.suffix
                proposed=dest.parent/name
                if len(str(ROOT/proposed))>240 and not (ROOT/proposed).exists():
                    available=239-len(str(ROOT/dest.parent))-len(dest.suffix)
                    if available<30:
                        category=dest.as_posix().split('/RecoveredTemp/')[0]
                        task=source.split('/')[2]
                        dest=Path(category)/'RecoveredTemp'/task/'LongPaths'/dest.name
                        available=239-len(str(ROOT/dest.parent))-len(dest.suffix)
                    name=('TempSource_'+item['sha256'][:16]+'_'+dest.stem)[:available]+dest.suffix
                    proposed=dest.parent/name
                item['target']=proposed.as_posix()
                content_targets[content_key]=item['target']

mapping={s:i['target'] for s,i in items.items()}
if (OUT/'asset-baseline.json').exists():
    baseline=json.loads((OUT/'asset-baseline.json').read_text(encoding='utf-8'))
else:
    baseline={}
    for directory in ['Assets/Resources/Crown','Assets/Resources/Sound','Assets/Resources/BbxCommon','Assets/Resources/Editor/Crown','Assets/Scripts']:
        for p in (ROOT/directory).rglob('*'):
            if p.is_file():
                baseline[p.relative_to(ROOT).as_posix()]={'size':p.stat().st_size,'mtime_ns':p.stat().st_mtime_ns}
    (OUT/'asset-baseline.json').write_text(json.dumps(baseline,ensure_ascii=False),encoding='utf-8')

# Validate all destinations and content before copying any file.
destinations={}
for item in items.values():
    src=(ROOT/item['source']).resolve()
    dst=(ROOT/item['target']).resolve()
    if not src.is_relative_to((ROOT/'AutoDoc/Temp').resolve()) or not dst.is_relative_to((ROOT/'Assets/Resources').resolve()):
        raise RuntimeError('Path outside authorized scope')
    if src.suffix.lower()=='.meta' or dst.suffix.lower()=='.meta':
        raise RuntimeError('Metadata mutation is forbidden')
    destinations.setdefault(item['target'],item)

for item in items.values():
    src=ROOT/item['source']
    dst=ROOT/item['target']
    if dst.exists():
        if digest(dst)!=item['sha256']:
            raise RuntimeError(f'Destination conflict: {dst}')
        if src.exists():
            if digest(src)!=item['sha256']:
                raise RuntimeError(f'Source changed during review: {src}')
            src.unlink()
    else:
        if digest(src)!=item['sha256']:
            raise RuntimeError(f'Source changed during review: {src}')
        dst.parent.mkdir(parents=True,exist_ok=True)
        src.rename(dst)
        if digest(dst)!=item['sha256']:
            raise RuntimeError(f'Move verification failed: {dst}')
print(json.dumps({'copied_or_reused':len(items),'physical_targets':len(destinations),'new_files':sum(t not in baseline for t in destinations)},ensure_ascii=False),flush=True)

# Rewrite explicit original Temp paths in current asset documentation/metadata
# and copied provenance; the mapping also resolves paths cited by old logs.
prefixes=collections.defaultdict(list)
for source,target in mapping.items():
    prefixes[source.split('/')[2]].append((source,target))
changed=[]
unresolved=[]
pattern=re.compile(r'AutoDoc[/\\]+Temp[/\\]+[^\s"\'`<>\)\]\}]+')

def replace_explicit(content):
    def sub(m):
        original=m.group()
        normalized=re.sub(r'[/\\]+','/',original)
        tail=''
        while normalized and normalized[-1] in '.,;:。；，':
            tail=normalized[-1]+tail
            normalized=normalized[:-1]
        if normalized in mapping:
            return mapping[normalized]+tail
        # A directory citation maps to its mirrored archive location.
        prefix=normalized.rstrip('/')+'/'
        candidates=[(s,t) for s,t in mapping.items() if s.startswith(prefix)]
        if candidates:
            roots={t.split('/RecoveredTemp/')[0] for s,t in candidates if '/RecoveredTemp/' in t}
            if len(roots)==1:
                return next(iter(roots))+'/RecoveredTemp/'+normalized.removeprefix('AutoDoc/Temp/')+tail
        return original
    return pattern.sub(sub,content)

existing_docs=[]
for p in (ROOT/'Assets/Resources/Editor/Crown').rglob('*'):
    if p.is_file() and p.suffix.lower() in text_ext and '/RecoveredTemp/' not in p.as_posix():
        existing_docs.append(p)
for p in existing_docs+[ROOT/t for t in destinations if t not in baseline and Path(t).suffix.lower() in text_ext]:
    try:
        original=p.read_text(encoding='utf-8-sig')
    except UnicodeError:
        continue
    updated=replace_explicit(original)
    # Copied OBJ/MTL and local artwork manifests retain relative dependencies.
    if p.relative_to(ROOT).as_posix() not in baseline:
        item=destinations[p.relative_to(ROOT).as_posix()]
        source=item['source']
        source_parent=Path(source).parent
        def local_ref(m):
            name=m.group(1)
            old_sibling=(source_parent/name).as_posix()
            if old_sibling in mapping:
                return '"'+Path(mapping[old_sibling]).name+'"'
            return m.group(0)
        updated=re.sub(r'"([^"\r\n]+\.(?:png|jpg|jpeg|webp|obj|mtl|wav|ogg|mp3))"',local_ref,updated)
        if p.suffix.lower() in {'.obj','.mtl'}:
            def model_ref(m):
                name=m.group(2)
                old_sibling=(source_parent/name).as_posix()
                return m.group(1)+Path(mapping[old_sibling]).name if old_sibling in mapping else m.group(0)
            updated=re.sub(r'(?m)^(mtllib |map_Kd |map_Ka |map_Bump )(.+)$',model_ref,updated)
    if updated!=original:
        p.write_text(updated,encoding='utf-8')
        changed.append(p.relative_to(ROOT).as_posix())

result={'items':list(items.values()),'changed_text':changed,'baseline_count':len(baseline),'new_files':sum(t not in baseline for t in destinations)}
for item in result['items']:
    item['archived_sha256']=digest(ROOT/item['target'])
(OUT/'migration-result.json').write_text(json.dumps(result,ensure_ascii=False,indent=1),encoding='utf-8')
print(json.dumps({'changed_text':len(changed),'mapped_sources':len(items)},ensure_ascii=False),flush=True)
