from pathlib import Path
import json,cv2,numpy as np,math
root=Path('ArtSources/Animations/Work/KarlRigidSwordBodies20261030')
cfg=json.loads(Path('ArtSources/Animations/FrameBakeSources/karl-rigid-sword-bodies-2026-10-30/composition-registration.json').read_text())
out={};details=[]
for level in range(1,6):
 rows=json.loads((root/f'review-body-level{level}.json').read_text())
 for index,spec in enumerate(cfg['levels'][f'level{level}']):
  r=rows[spec[5] if len(spec)>5 else index]; ss=r['scale']; w=r['width'];h=r['height']
  point=lambda p:np.array([w/2+(p[0]-192)/ss,h/2+(p[1]-192)/ss],dtype=float)
  a,b=map(point,spec[3]);u=(b-a)/np.linalg.norm(b-a);n=np.array([-u[1],u[0]]);length=np.linalg.norm(b-a)
  hands=[point(p) for p in spec[2]];im=cv2.imread(str(root/(r['key']+'.png')),cv2.IMREAD_UNCHANGED)
  edges=cv2.Canny(cv2.cvtColor(im[:,:,:3],cv2.COLOR_BGR2GRAY),50,130)
  yy,xx=np.indices(edges.shape);dx=xx-a[0];dy=yy-a[1];along=dx*u[0]+dy*u[1];across=dx*n[0]+dy*n[1]
  mask=(im[:,:,3]>150)&(along>-6)&(along<length+6)&(np.abs(across)<14/ss)
  for hand in hands:
   ha=np.dot(hand-a,u)
   mask &= np.abs(along-ha)>10/ss
  edges[~mask]=0
  lines=cv2.HoughLinesP(edges,1,np.pi/720,14,minLineLength=18,maxLineGap=8)
  candidates=[]
  for line in [] if lines is None else lines.reshape(-1,4):
   p=np.array(line[:2],float);q=np.array(line[2:],float);v=q-p;size=np.linalg.norm(v)
   if np.dot(v,u)<0:v=-v
   v/=size
   if np.dot(v,u)<math.cos(math.radians(14)):continue
   candidates.append(dict(p=p,q=q,u=v,size=size,mid=(p+q)/2))
  best=None
  for i,x in enumerate(candidates):
   for y in candidates[i+1:]:
    if np.dot(x['u'],y['u'])<math.cos(math.radians(4)):continue
    v=x['u']+y['u'];v/=np.linalg.norm(v);nv=np.array([-v[1],v[0]])
    sep=abs(np.dot(y['mid']-x['mid'],nv))
    if not 10<sep<12/ss:continue
    x0,x1=sorted([np.dot(x['p'],v),np.dot(x['q'],v)]);y0,y1=sorted([np.dot(y['p'],v),np.dot(y['q'],v)])
    overlap=min(x1,y1)-max(x0,y0)
    if overlap<8:continue
    offset=np.dot((x['mid']+y['mid'])/2-a,nv)
    score=overlap*min(x['size'],y['size'])/(1+abs(offset)/(8/ss))/(1+abs(sep-7/ss)/(10/ss))
    if best is None or score>best[0]:best=(score,v,nv,offset,sep)
  key=rows[index]['key']
  record=dict(key=key,source=r['key'],status='manual',endpoints=[a.tolist(),b.tolist()],halfWidth=4.5/ss)
  if best is not None and best[0]>250:
   score,v,nv,offset,sep=best
   origin=a+nv*offset
   aa=origin+v*np.dot(a-origin,v);bb=origin+v*np.dot(b-origin,v)
   record.update(status='fit',endpoints=[aa.tolist(),bb.tolist()],halfWidth=sep/2+3,angleDelta=math.degrees(math.acos(np.clip(np.dot(u,v),-1,1))),offset=float(offset),score=float(score))
  out[key]=record
  details.append({k:record[k] for k in ['key','status']+(['angleDelta','offset','score'] if record['status']=='fit' else [])})
path=Path('ArtSources/Animations/FrameBakeSources/karl-rigid-sword-bodies-2026-10-30/composition-refinement.json');path.write_text(json.dumps(out,indent=2))
print('read-only handle geometry analysis',len(out),'poses;',sum(x['status']=='fit' for x in details),'parallel-edge fits')
print(json.dumps(details[:15]))
