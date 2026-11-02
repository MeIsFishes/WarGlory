from pathlib import Path
import json,cv2,numpy as np
root=Path('ArtSources/Animations/Work/KarlRigidSwordBodies20261030');base=Path('ArtSources/Animations/FrameBakeSources/karl-rigid-sword-bodies-2026-10-30')
cfg=json.loads((base/'composition-registration.json').read_text());data=json.loads((base/'composition-refinement.json').read_text())
counts=[]
for level in range(1,6):
 rows=json.loads((root/f'review-body-level{level}.json').read_text())
 for index,spec in enumerate(cfg['levels'][f'level{level}']):
  row=rows[spec[5]];entry=data[rows[index]['key']];ss=row['scale']
  im=cv2.imread(str(root/(row['key']+'.png')),cv2.IMREAD_UNCHANGED).astype(float);r,g,b=im[:,:,2],im[:,:,1],im[:,:,0]
  brown=((r>g*1.10)&(g>b*1.14)&(g>28)&(r>50)&(im[:,:,3]>160)).astype(np.uint8)
  brown=cv2.morphologyEx(brown,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8))
  a,bp=np.array(entry['endpoints']);u=(bp-a)/np.linalg.norm(bp-a);n=np.array([-u[1],u[0]]);length=np.linalg.norm(bp-a)
  samples=[];span=np.arange(-int(22/ss),int(22/ss)+1)
  for t in range(-8,int(length)+9):
   p=a+u*t;points=np.rint(p[None,:]+span[:,None]*n[None,:]).astype(int)
   valid=(points[:,0]>=0)&(points[:,0]<row['width'])&(points[:,1]>=0)&(points[:,1]<row['height'])
   bits=np.zeros(len(span),bool);bits[valid]=brown[points[valid,1],points[valid,0]]>0
   near=np.where(bits&(abs(span)<6/ss))[0]
   if not len(near):continue
   center=near[np.argmin(abs(span[near]))];left=right=center
   while left>0 and bits[left-1]:left-=1
   while right+1<len(bits) and bits[right+1]:right+=1
   width=right-left+1
   if 6<width<12/ss:
    safe=True
    for side in [span[left]-10,span[right]+10]:
     for along in [-3,0,3]:
      q=np.rint(p+n*side+u*along).astype(int)
      if 0<=q[0]<row['width'] and 0<=q[1]<row['height'] and im[q[1],q[0],3]>=64:safe=False
    samples.append([t,float(span[left]-4),float(span[right]+4),safe])
  def polygons_for(selected):
   groups=[]
   for sample in selected:
    if not groups or sample[0]-groups[-1][-1][0]>5:groups.append([])
    groups[-1].append(sample)
   polygons=[]
   for group in groups:
    if len(group)<4:continue
    start=group[0][0]-3;end=group[-1][0]+3
    low=min(x[1] for x in group);high=max(x[2] for x in group)
    polygons.append([(a+u*start+n*low).tolist(),(a+u*end+n*low).tolist(),(a+u*end+n*high).tolist(),(a+u*start+n*high).tolist()])
   return polygons
  polygons=polygons_for(samples)
  entry['cutouts']=polygons
  entry['bodyCutouts']=polygons_for([sample for sample in samples if sample[3]])
  counts.append((rows[index]['key'],len(polygons)))
(base/'composition-refinement.json').write_text(json.dumps(data,indent=2))
print('Read-only thin placeholder segmentation:',len(counts),'poses;',sum(x[1] for x in counts),'source polygons')
print('Empty masks:',[k for k,c in counts if not c])
