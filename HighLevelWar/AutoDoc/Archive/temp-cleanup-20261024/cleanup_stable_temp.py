import json
import os
import stat
from pathlib import Path
from audit_temp import ROOT,OUT,TEMP

assert TEMP.resolve()==(ROOT/'AutoDoc/Temp').resolve()
assert TEMP.resolve().is_relative_to(ROOT.resolve())
pending=(TEMP/'KarlWindmill20261024').resolve()
old={e['path']:e for e in json.loads((OUT/'remaining-before-cleanup.json').read_text(encoding='utf-8'))}
audit_names={'2026-10-24-TempCleanup-Checklist.md','2026-10-24-TempCleanup-Report.md'}
validation=json.loads((OUT/'validation.json').read_text(encoding='utf-8'))
if validation['errors'] or validation['missing_existing'] or validation['unexpected_existing_changes']:
    raise RuntimeError('Migration audit must pass before deletion')
delete=[]
directories=[]
concurrent=[]
for base,dirs,files in os.walk(TEMP,topdown=True,followlinks=False):
    bp=Path(base)
    for d in list(dirs):
        p=bp/d
        if p.is_symlink() or p.is_junction():
            raise RuntimeError(f'Linked directory: {p}')
        if p.resolve()==pending:
            dirs.remove(d)
    directories.append(bp)
    for name in files:
        p=bp/name
        resolved=p.resolve()
        if not resolved.is_relative_to(TEMP.resolve()) or resolved.is_relative_to(pending):
            raise RuntimeError(f'Deletion boundary violation: {p}')
        if p.suffix.lower()=='.meta':
            raise RuntimeError(f'Metadata must not be deleted: {p}')
        key=p.relative_to(ROOT).as_posix()
        s=p.stat()
        if name not in audit_names:
            if key not in old or s.st_size!=old[key]['bytes'] or s.st_mtime_ns!=old[key]['mtime_ns']:
                concurrent.append(key)
                continue
        delete.append({'path':key,'bytes':s.st_size,'mtime_ns':s.st_mtime_ns})
protected_top={Path(p).parts[2] for p in concurrent if len(Path(p).parts)>3}
delete=[e for e in delete if Path(e['path']).parts[2] not in protected_top]
(OUT/'deletion-manifest.json').write_text(json.dumps(delete,ensure_ascii=False,indent=1),encoding='utf-8')
count=0
size=0
for e in delete:
    p=ROOT/e['path']
    current=p.stat()
    if current.st_size!=e['bytes'] or current.st_mtime_ns!=e['mtime_ns']:
        concurrent.append(e['path'])
        continue
    try:
        p.unlink()
    except PermissionError:
        p.chmod(stat.S_IWRITE)
        p.unlink()
    count+=1
    size+=e['bytes']
for p in sorted(directories,key=lambda p:len(p.parts),reverse=True):
    if p!=TEMP:
        try:
            p.rmdir()
        except OSError:
            if not any(p.iterdir()):
                raise
remaining=[]
for base,dirs,files in os.walk(TEMP):
    for name in files:
        p=Path(base)/name
        remaining.append({'path':p.relative_to(ROOT).as_posix(),'bytes':p.stat().st_size})
result={'deleted_files':count,'deleted_bytes':size,'remaining_files':len(remaining),'remaining_bytes':sum(e['bytes'] for e in remaining),'remaining_top_level':[p.name for p in TEMP.iterdir()],'pending_directory':'AutoDoc/Temp/KarlWindmill20261024/','concurrent_changes_preserved':concurrent,'remaining_outside_pending':[e['path'] for e in remaining if not e['path'].startswith('AutoDoc/Temp/KarlWindmill20261024/')],'remaining':remaining}
(OUT/'cleanup-result.json').write_text(json.dumps(result,ensure_ascii=False,indent=1),encoding='utf-8')
print(json.dumps({k:v for k,v in result.items() if k!='remaining'},ensure_ascii=False,indent=1))
