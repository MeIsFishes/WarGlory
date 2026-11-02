from pathlib import Path
import json,cv2,numpy as np,math
base=Path('ArtSources/Animations/FrameBakeSources/karl-rigid-sword-bodies-2026-10-30');root=Path('ArtSources/Animations/Work/KarlRigidSwordBodies20261030')
cfg=json.loads((base/'composition-registration.json').read_text());data=json.loads((base/'composition-refinement.json').read_text());changed=[]
for level in range(1,6):
 rows=json.loads((root/f'review-body-level{level}.json').read_text())
 for i,spec in enumerate(cfg['levels'][f'level{level}']):
  key=rows[i]['key'];entry=data[key]
  if entry['status']!='manual':continue
  row=rows[spec[5]];ss=row['scale'];w=row['width'];h=row['height'];im=cv2.imread(str(root/(row['key']+'.png')),cv2.IMREAD_UNCHANGED).astype(float)
  r,g,b=im[:,:,2],im[:,:,1],im[:,:,0];brown=((r>g*1.10)&(g>b*1.14)&(g>28)&(r>50)&(im[:,:,3]>160)).astype(np.uint8);brown=cv2.morphologyEx(brown,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8))
  point=lambda p:np.array([w/2+(p[0]-192)/ss,h/2+(p[1]-192)/ss]);hands=[point(p) for p in spec[2]]
  a,bp=np.array(entry['endpoints']);u=(bp-a)/np.linalg.norm(bp-a);n=np.array([-u[1],u[0]]);length=np.linalg.norm(bp-a);span=np.arange(-int(18/ss),int(18/ss)+1);points=[]
  for t in range(0,int(length)+1):
   p=a+u*t
   if any((np.dot(p-hand,u)/(11/ss))**2+(np.dot(p-hand,n)/(16/ss))**2<1 for hand in hands):continue
   coords=np.rint(p[None,:]+span[:,None]*n[None,:]).astype(int);valid=(coords[:,0]>=0)&(coords[:,0]<w)&(coords[:,1]>=0)&(coords[:,1]<h);bits=np.zeros(len(span),bool);bits[valid]=brown[coords[valid,1],coords[valid,0]]>0
   near=np.where(bits&(abs(span)<7/ss))[0]
   if not len(near):continue
   center=near[np.argmin(abs(span[near]))];left=right=center
   while left>0 and bits[left-1]:left-=1
   while right+1<len(bits) and bits[right+1]:right+=1
   if 7<right-left+1<12/ss:points.append(p+n*(span[left]+span[right])/2)
  if len(points)<8:continue
  pts=np.array(points)
  if np.ptp((pts-a)@u)<length*.35:continue
  mean=pts.mean(0);vals,vecs=np.linalg.eigh(np.cov(pts.T));v=vecs[:,np.argmax(vals)]
  if np.dot(v,u)<0:v=-v
  nv=np.array([-v[1],v[0]]);angle=math.degrees(math.acos(np.clip(np.dot(v,u),-1,1)));error=float(np.median(abs((pts-mean)@nv)));offset=float(np.dot(mean-a,nv))
  if angle>6 or abs(offset)>10/ss or error>3:continue
  aa=mean+v*np.dot(a-mean,v);bb=mean+v*np.dot(bp-mean,v)
  entry['endpoints']=[aa.tolist(),bb.tolist()];entry['status']='color-fit';entry['colorFitError']=error;entry['colorFitOffset']=offset;entry['colorFitAngle']=angle
  changed.append(dict(level=level,index=i,key=key,offset=offset,angle=angle,error=error))
(base/'composition-refinement.json').write_text(json.dumps(data,indent=2));Path('AutoDoc/Temp/2026-10-30-KarlHandleFineAlignment.json').write_text(json.dumps(changed,indent=2))
print(json.dumps(changed))
