import json
import re
from pathlib import Path
from audit_temp import ROOT,OUT,digest

path=OUT/'migration-result.json'
r=json.loads(path.read_text(encoding='utf-8'))
plan=json.loads((OUT/'preservation-plan.json').read_text(encoding='utf-8'))
mapping={i['source']:i['target'] for i in r['items']}
removed=[]
for item in list(r['items']):
    p=ROOT/item['target']
    if p.name=='SecondWind-source-actual.json' and p.stat().st_size==0:
        if Path(str(p)+'.meta').exists():
            raise RuntimeError('Unity metadata already exists; use AssetDatabase instead')
        p.unlink()
        removed.append(item)
        r['items'].remove(item)
        r['new_files']-=1

for action in ['Light','Heavy']:
    p=ROOT/f'Assets/Resources/Editor/Crown/ArtMedia/combat-animation/IMP-SWD-Primary-{action}/README.md'
    text=p.read_text(encoding='utf-8-sig')
    text=text.replace('AutoDoc/Temp/2026-10-24-IMP-SWD-WholeBody/','Assets/Resources/Editor/Crown/ReferenceEvidence/RecoveredTemp/2026-10-24-IMP-SWD-WholeBody/')
    p.write_text(text,encoding='utf-8')

# Source descriptors are fingerprinted against prepared sourceJson snapshots.
# Preserve their historical provenance strings and resolve those strings via
# the external migration map instead of changing the descriptors' identity.
snapshots={}
for p in (ROOT/'Assets/Resources/Editor/Crown/ArtSources/Crown/Heroes/Will').rglob('*.json'):
    try:
        data=json.loads(p.read_bytes())
        if isinstance(data,dict) and isinstance(data.get('sourceJson'),str):
            source=json.loads(data['sourceJson'])
            if isinstance(source,dict) and 'Id' in source:
                snapshots.setdefault(source['Id'],[]).append(source)
    except (ValueError,UnicodeError):
        pass
restored=[]
unresolved=[]
def normalized(s):
    return re.sub(r'[/\\]+','/',s)
for name in r['changed_text']:
    if '/RecoveredTemp/' in name or not name.endswith('.json'):
        continue
    p=ROOT/name
    try: data=json.loads(p.read_bytes())
    except ValueError: continue
    if not isinstance(data,dict) or 'Id' not in data or 'Sequence' not in data:
        continue
    originals=[x['reference'] for x in plan['references'] if x['file']==name and x['reference'] in mapping]
    text=p.read_text(encoding='utf-8-sig')
    count=0
    for old in set(originals):
        new=mapping[old]
        if new not in text:
            continue
        candidates=[]
        def find_strings(o):
            if isinstance(o,dict):
                for v in o.values(): find_strings(v)
            elif isinstance(o,list):
                for v in o: find_strings(v)
            elif isinstance(o,str) and normalized(o)==old: candidates.append(o)
        for snap in snapshots.get(data['Id'],[]): find_strings(snap)
        if not candidates:
            unresolved.append({'file':name,'original':old})
            continue
        text=text.replace(json.dumps(new,ensure_ascii=False),json.dumps(candidates[0],ensure_ascii=False))
        count+=1
    if count:
        p.write_text(text,encoding='utf-8')
        restored.append({'file':name,'restored_provenance_fields':count})

for item in r['items']:
    if item['target'] in r['changed_text']:
        item['archived_sha256']=digest(ROOT/item['target'])
r['discarded_empty_snapshots']=removed
r['source_descriptor_provenance_restoration']=restored
r['source_descriptor_unresolved_restoration']=unresolved
path.write_text(json.dumps(r,ensure_ascii=False,indent=1),encoding='utf-8')
print(json.dumps({'discarded_empty_snapshots':len(removed),'restored_descriptors':len(restored),'unresolved':unresolved},ensure_ascii=False,indent=1))
