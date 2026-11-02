"""Delete the explicitly requested document sets, preserving shared media."""
import argparse
import collections
import concurrent.futures
import gzip
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
from urllib.parse import unquote, urlsplit

ROOT=Path(__file__).resolve().parents[3]
OUT=Path(__file__).parent
GOAL=ROOT/'AutoDoc/FinalGoal'
DESIGN=ROOT/'AutoDoc/DesignPlan'
MEDIA={'.png','.jpg','.jpeg','.gif','.webp','.svg','.bmp','.tif','.tiff','.avif'}
PLANNED=OUT/'deletion-plan.json.gz'

def sha(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()

def rel(path):return path.relative_to(ROOT).as_posix()

def walk(folder):
    for base,dirs,files in os.walk(folder,followlinks=False):
        for name in dirs:
            p=Path(base)/name
            if p.is_symlink() or p.is_junction():raise RuntimeError(f'Linked directory: {p}')
        for name in files:yield Path(base)/name

def links(path):
    try:text=path.read_text(encoding='utf-8-sig')
    except (OSError,UnicodeError):return set()
    tokens=[]
    tokens.extend(m.group(1) for m in re.finditer(r'!?\[[^\]\n]*\]\(\s*(<[^>\n]+>|[^)\n]+)\)',text))
    tokens.extend(m.group(1) for m in re.finditer(r'(?:src|href)=["\']([^"\']+)["\']',text))
    tokens.extend(m.group(1) for m in re.finditer(r'(?m)^\s*\[[^\]]+\]:\s*(\S+)',text))
    tokens.extend(m.group(1) for m in re.finditer(r'`([^`\n]+)`',text))
    tokens.extend(m.group(0) for m in re.finditer(r'(?:AutoDoc|Assets)[/\\][^\s`"\'<>|)\]}。；，]+',text))
    result=set()
    for token in tokens:
        token=token.strip().strip('<>').rstrip('.,;:。；，')
        if not token or token.startswith(('#','http:','https:','data:','mailto:')):continue
        token=token.split(' "',1)[0].split(" '",1)[0]
        token=unquote(token.split('#',1)[0].split('?',1)[0]).replace('\\','/')
        try:
            p=(ROOT/token if token.startswith(('AutoDoc/','Assets/')) else path.parent/token).resolve()
            if p.is_relative_to(ROOT) and p.exists():result.add(p)
        except (OSError,ValueError):pass
    return result

def plan():
    completed=[];pending=[]
    for folder in DESIGN.iterdir():
        if not folder.is_dir() or not re.fullmatch(r'\d{4}\.\d{2}\.\d{2}',folder.name):continue
        for p in sorted(folder.glob('*.md')):
            lines=p.read_text(encoding='utf-8-sig').splitlines()
            match=re.fullmatch(r'state:\s*(.*?)\s*',lines[1]) if len(lines)>1 else None
            record={'path':rel(p),'state':match.group(1) if match else 'Unknown','title':lines[0].removeprefix('title:').strip() if lines else ''}
            (completed if record['state']=='Completed' else pending).append(record)
    delete=set()
    reasons={}
    def add(p,reason):
        if p.is_file() and p.suffix.lower()!='.meta':delete.add(p);reasons[rel(p)]=reason
    for p in walk(GOAL):add(p,'goal document or dedicated goal evidence/media')
    completed_paths={ROOT/r['path'] for r in completed}
    pending_paths={ROOT/r['path'] for r in pending}
    for p in completed_paths:add(p,'Completed design-plan body')
    # Resolve companion records by explicit links and stable document names.
    companions=set()
    ids={p.stem for p in completed_paths}
    for directory in [DESIGN/'Plan',DESIGN/'Review']:
        for p in directory.glob('*.md'):
            if any(p.stem.startswith(i+'-') for i in ids):companions.add(p)
    for p in completed_paths:
        for target in links(p):
            if target.parent in {DESIGN/'Plan',DESIGN/'Review'} and target.is_file():companions.add(target)
    pending_dependencies=set()
    for p in pending_paths:pending_dependencies.update(links(p))
    for p in companions-pending_dependencies:add(p,'exclusive Completed plan/review record')
    # Whole per-plan media folders are dedicated to the named completed plan.
    for p in completed_paths:
        folder=DESIGN/'media'/p.parent.name/p.stem
        if folder.is_dir():
            for media in walk(folder):add(media,'dedicated Completed design-plan media')
    # This shared batch covers the Completed consul/mayor/AI-role plans; its
    # Review cites the batch evidence rather than each screenshot individually.
    if {'ai-role-selection','republic-consul','republic-mayor'}.issubset(ids):
        batch=DESIGN/'media/2026.09.23/ai-batch-acceptance'
        if batch.is_dir():
            for media in walk(batch):add(media,'exclusive shared acceptance media of Completed AI/role plans')
    removed_docs={p for p in delete if p.suffix.lower()=='.md'}
    # Pick up shared batch acceptance folders linked by completed companion records.
    for p in list(removed_docs):
        for target in links(p):
            if target.is_relative_to(DESIGN/'media'):
                folder=target if target.is_dir() else target.parent
                for media in walk(folder):add(media,'media referenced by deleted Completed records')
            elif target.suffix.lower() in MEDIA and target.is_relative_to(ROOT/'AutoDoc/media'):
                add(target,'document-specific image linked only by removed documents')

    # Preserve media still used by any retained document, active task or asset
    # source description. Metadata audit logs are not content consumers.
    preserved={}
    retained_doc_links=[]
    search=[ROOT/'AutoDoc',ROOT/'Assets/Scripts',ROOT/'Assets/Resources/Editor/Crown']
    allowed_ext={'.md','.cs','.json','.setting','.html','.py'}
    for directory in search:
        for base,dirs,names in os.walk(directory,followlinks=False):
            bp=Path(base)
            if bp==ROOT/'AutoDoc':dirs[:]=[d for d in dirs if d not in {'Archive','FinalGoal'}]
            for name in names:
                source=bp/name
                if source in delete or source.suffix.lower() not in allowed_ext:continue
                if source.is_relative_to(ROOT/'AutoDoc/Temp') and source.name=='2026-10-24-GoalCompletedPlansCleanup-Checklist.md':continue
                for target in links(source):
                    if target in delete:
                        if target.suffix.lower() in MEDIA:
                            preserved.setdefault(rel(target),[]).append(rel(source))
                        elif source.suffix.lower()=='.md':retained_doc_links.append({'source':rel(source),'target':rel(target)})
    for name in preserved:
        delete.remove(ROOT/name);reasons.pop(name,None)
    # Every final path is explicit and inside the authorized document/media roots.
    allowed=[GOAL.resolve(),DESIGN.resolve(),(ROOT/'AutoDoc/media').resolve()]
    records=[]
    for p in sorted(delete):
        resolved=p.resolve()
        if not any(resolved.is_relative_to(a) for a in allowed):raise RuntimeError(f'Outside cleanup scope: {p}')
        s=p.stat()
        records.append({'path':rel(p),'bytes':s.st_size,'mtime_ns':s.st_mtime_ns,'reason':reasons[rel(p)]})
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        for item,digest in zip(records,pool.map(lambda r:sha(ROOT/r['path']),records)):item['sha256']=digest
    pending_records=[]
    for row in pending:
        p=ROOT/row['path'];pending_records.append(dict(row,sha256=sha(p),linked_files=[rel(t) for t in links(p) if t.is_file()]))
    data={'completed':completed,'pending':pending_records,'delete':records,'preserved_shared_images':preserved,'retained_document_references':retained_doc_links,'free_before':shutil.disk_usage(ROOT).free}
    PLANNED.write_bytes(gzip.compress(json.dumps(data,ensure_ascii=False,separators=(',',':')).encode('utf-8')))
    print(json.dumps({'completed_plans':len(completed),'pending_plans':len(pending),'goal_documents':sum(i['path'].startswith('AutoDoc/FinalGoal/') and i['path'].endswith('.md') for i in records),'deleted_doc_candidates':sum(i['path'].endswith('.md') for i in records),'image_candidates':sum(Path(i['path']).suffix.lower() in MEDIA for i in records),'file_candidates':len(records),'bytes':sum(i['bytes'] for i in records),'shared_images_preserved':preserved,'retained_document_references':retained_doc_links},ensure_ascii=False,indent=1))

def execute():
    data=json.loads(gzip.decompress(PLANNED.read_bytes()))
    for row in data['completed']:
        lines=(ROOT/row['path']).read_text(encoding='utf-8-sig').splitlines()
        if len(lines)<2 or lines[1].strip()!='state: Completed':raise RuntimeError('Plan status changed: '+row['path'])
    # Complete validation before starting deletion, including all protected docs.
    for item in data['delete']:
        p=(ROOT/item['path']).resolve()
        if p.suffix.lower()=='.meta' or not any(p.is_relative_to(a.resolve()) for a in [GOAL,DESIGN,ROOT/'AutoDoc/media']):raise RuntimeError('Deletion boundary violation')
        s=p.stat()
        if s.st_size!=item['bytes'] or s.st_mtime_ns!=item['mtime_ns']:raise RuntimeError('Concurrent change: '+item['path'])
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        for item,current in zip(data['delete'],pool.map(lambda r:sha(ROOT/r['path']),data['delete'])):
            if current!=item['sha256']:raise RuntimeError('Content changed: '+item['path'])
    for item in data['delete']:(ROOT/item['path']).unlink()
    roots_to_keep={GOAL,GOAL/'media',GOAL/'Milestone',GOAL/'Review',DESIGN,DESIGN/'media',DESIGN/'Plan',DESIGN/'Review'}
    for root in [GOAL,DESIGN]:
        for base,dirs,names in os.walk(root,topdown=False):
            p=Path(base)
            if p not in roots_to_keep and not any(p.iterdir()):p.rmdir()
    pending_ok=all((ROOT/r['path']).exists() for r in data['pending'])
    shared_ok=all((ROOT/p).exists() for p in data['preserved_shared_images'])
    missing=[r['path'] for r in data['delete'] if (ROOT/r['path']).exists()]
    result={'completed_plan_bodies_deleted':len(data['completed']),'goal_documents_deleted':sum(r['path'].startswith('AutoDoc/FinalGoal/') and r['path'].endswith('.md') for r in data['delete']),'total_markdown_deleted':sum(r['path'].endswith('.md') for r in data['delete']),'images_deleted':sum(Path(r['path']).suffix.lower() in MEDIA for r in data['delete']),'files_deleted':len(data['delete']),'bytes_deleted':sum(r['bytes'] for r in data['delete']),'free_before':data['free_before'],'free_after':shutil.disk_usage(ROOT).free,'pending_plans_preserved':len(data['pending']),'pending_paths_exist':pending_ok,'shared_image_paths_exist':shared_ok,'deleted_paths_still_present':missing,'remaining_goal_files':[rel(p) for p in walk(GOAL)],'remaining_design_bodies':[rel(p) for p in DESIGN.glob('*/*.md') if re.fullmatch(r'\d{4}\.\d{2}\.\d{2}',p.parent.name)]}
    (OUT/'deletion-result.json').write_text(json.dumps(result,ensure_ascii=False,indent=1),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False,indent=1))
    if not pending_ok or not shared_ok or missing:raise RuntimeError('Post-deletion audit failed')

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--delete',action='store_true');args=parser.parse_args()
    execute() if args.delete else plan()
