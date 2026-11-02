"""Separate source dependencies from output-directory strings in old tooling."""
import collections
import json
from pathlib import Path
from audit_temp import OUT

plan=json.loads((OUT/'preservation-plan.json').read_text(encoding='utf-8'))
all_items={x['source']:x for x in plan['keep']}
selected={s:x for s,x in all_items.items() if x['reason'] not in {'directory referenced by retained source/document','referenced by retained source/document'}}
refs=plan['references']
changed=True
while changed:
    changed=False
    for r in refs:
        origin=r['file']
        external=not origin.startswith('AutoDoc/Temp/')
        if not external and (origin not in selected or Path(origin).suffix.lower() not in {'.json','.md'}):
            continue
        target=r['reference']
        if r.get('directory'):
            # README citations are real evidence contracts; output-root strings
            # embedded in logs or scripts do not require copying entire jobs.
            if not external or Path(origin).name.lower()!='readme.md':
                continue
            targets=[s for s in all_items if s.startswith(target.rstrip('/')+'/')]
        else:
            targets=[target] if target in all_items else []
        for s in targets:
            if s not in selected:
                selected[s]=all_items[s]
                changed=True

plan['keep']=list(selected.values())
plan['directory_reference_policy']='Only current source README directory citations are expanded; archived tool output directories remain historical.'
(OUT/'preservation-plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=1),encoding='utf-8')
groups=collections.Counter(x['reason'] for x in selected.values())
unique={x['sha256']:x['bytes'] for x in selected.values()}
print(json.dumps({'sources':len(selected),'bytes':sum(x['bytes'] for x in selected.values()),'unique_bytes':sum(unique.values()),'reasons':groups},ensure_ascii=False,indent=1))
