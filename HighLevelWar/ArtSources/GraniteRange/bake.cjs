// Node.js + sharp. Coordinates in cells, Z up. Export a continuous shared ridge surface split into three editable relief meshes.
const fs=require('fs'), path=require('path'), sharp=require('sharp')
const {abs,min,max,sin,cos,sqrt,hypot,floor,pow}=Math
const clamp=t=>min(1,max(0,t)),smooth=t=>clamp(t)**2*(3-2*clamp(t)),mix=(a,b,t)=>a+(b-a)*t
const root=__dirname,dist=path.resolve(root,'../../Assets/Resources/Crown/Art/Terrain')
const widths=[10,9,8,8,6,5,4,2,1],step=42,cols=10*step,rows=9*step,scale=192,w=scale*10,h=scale*9
function hash(x,y){let v=Math.imul(x,73856093)^Math.imul(y,19349663);v=Math.imul(v^v>>>15,0x2c1b3c6d);return ((v^v>>>13)>>>0)/4294967296}
function noise(x,y){let i=floor(x),j=floor(y),a=smooth(x-i),b=smooth(y-j);return mix(mix(hash(i,j),hash(i+1,j),a),mix(hash(i,j+1),hash(i+1,j+1),a),b)}
function edge(x,y){
 let d=min(x,y,10-x,9-y)
 if(d<=0||x<10-widths[floor(y)])return 0
 for(let r=0;r<9;r++)d=min(d,hypot(max(0,x+widths[r]-10),max(0,r-y,y-r-1)))
 return d
}
// Irregular radial spurs radiating from the main and secondary divides
let peaks=[[1.23,.58,.69],[2.58,1.32,1.53],[3.45,1.74,1.62],[4.15,2.61,1.35],[4.72,.75,1.45],[5.57,1.57,2.1],[6.32,2.97,3.35],[7.23,3.72,2.56],[8.47,4.08,2.27],[8.62,5.86,1.92],[9.37,6.99,1.35],[7.86,1.47,2.02],[9.19,2.52,1.54],[3.35,3.23,.78],[5.67,4.51,1.05],[6.74,5.44,1.02],[7.65,6.25,.84]]
function height(x,y){
 let e=edge(x,y);if(e<=0)return 0
 let a=x+.21*(noise(x*1.7,y*1.4)-.5),b=y+.18*(noise(x*1.4+2,y*1.6)-.5),z=0
 for(let i=0;i<peaks.length;i++){let [px,py,p]=peaks[i],dx=a-px,dy=b-py,t=Math.atan2(dy,dx)+i*5,dist=hypot(dx,dy*1.07)*(1+.14*sin(t*5)+.10*sin(t*8)+.05*cos(t*13));let k=p-dist*(.94+p*.18);z=max(k,z)+.075*clamp(1-abs(k-z)*3)}
 let r=0
 for(let f=1.5;f<54;f*=2.08){r+=(.30-abs(noise(a*f+30,b*f)-.5))*.89/pow(f,.74)}
 return smooth(e/.57)*max(.02,.13+z+r+.16*noise(5*x,5*y))
}
const grid=[],objects=Array.from({length:3},()=>({faces:[],vertices:new Map()}))
for(let j=0;j<=rows;j++)for(let i=0;i<=cols;i++){
 let x=i/step,y=j/step,z=height(x,y)
 grid.push([x,y,z,x*scale,(y-z*.59)*scale,edge(x,y)])
}
const pixels=Buffer.alloc(w*h*4),depth=new Float32Array(w*h).fill(-1)
function triangle(u,v,t){
 let a=grid[u],b=grid[v],c=grid[t]
 if(a[2]+b[2]+c[2]<=0)return
 let obj=objects[(a[5]+b[5]+c[5])<1.8?2:a[0]>=4.75&&a[0]<8.25&&a[1]>1.5&&a[1]<5.5?0:1]
 for(let n of [u,v,t])if(!obj.vertices.has(n))obj.vertices.set(n,1+obj.vertices.size)
 obj.faces.push('f '+[u,v,t].map(n=>obj.vertices.get(n)).join(' '))
 let sx=b[3]-a[3],sy=b[4]-a[4],tx=c[3]-a[3],ty=c[4]-a[4],det=sx*ty-tx*sy
 if(det==0)return
 let nx=((b[2]-a[2])*ty-(c[2]-a[2])*sy)/scale,ny=((c[2]-a[2])*sx-(b[2]-a[2])*tx)/scale,nz=-det/(scale*scale)-ny*.59
 if(nz<0){nx=-nx;ny=-ny;nz=-nz}
 let length=hypot(nx,ny,nz);nx/=length;ny/=length;nz/=length
 let lit=clamp(.39-.65*nx-.44*ny+.48*nz)
 let shadow=0
 for(let k=.08;k<2;k*=1.66){
 let j=Math.round((a[1]-.58*k)*step),i=Math.round((a[0]-.81*k)*step)
 if(i>=0&&j>=0)shadow=max(shadow,clamp((grid[j*(cols+1)+i][2]-a[2]-k*.89)/(k*.55)))
 }
 lit*=1-shadow*.63
 for(let j=max(0,floor(min(a[4],b[4],c[4])));j<=min(h-1,max(a[4],b[4],c[4]));j++)
 for(let i=max(0,floor(min(a[3],b[3],c[3])));i<=min(w-1,max(a[3],b[3],c[3]));i++){
 let dx=i+.5-a[3],dy=j+.5-a[4],s=(dx*ty-dy*tx)/det,t=(dy*sx-dx*sy)/det,r=1-s-t
 if(s<0||t<0||r<0)continue
 let z=r*a[2]+s*b[2]+t*c[2],n=j*w+i
 if(depth[n]>=z)continue
 depth[n]=z
 let x=(i+.5)/scale,y=(j+.5)/scale,edgeD=edge(x,y)
 if(edgeD<=.02)continue
 let grain=hash(i,j),crag=noise(x*22,y*21),strata=noise(x*6+3,(y+x*.31+z*.67)*36)
 let cap=smooth((z-1.78+.4*crag+.42*nz-.23*strata)/.35)*smooth((nz-.14)*2.9)
 let turf=clamp((.65-z+.15*grain-.38*crag)*1.8)*(.48+.5*nz)
 let value=lit*(.85+.2*strata)+.11*(grain-.5)+.135*(crag-.5)+.13*(strata-.5)
 let stone=[53+value*123,60+value*106,69+value*83],snow=[147+value*97,170+value*77,185+value*61],moss=[71+value*90,78+value*97,51+value*61]
 for(let q=0;q<3;q++)pixels[n*4+q]=max(0,min(255,mix(mix(stone[q],snow[q],cap),moss[q],turf)))
 pixels[n*4+3]=255*smooth((edgeD-.035-(crag*.065+grain*.025))/.17)
 }
}
for(let j=0;j<rows;j++)for(let i=0;i<cols;i++){
 let u=j*(cols+1)+i,d=u+cols+1
 if(hash(i,j)>.5){triangle(u,u+1,d);triangle(u+1,d+1,d)}else{triangle(u,u+1,d+1);triangle(u,d+1,d)}
}
for(let [i,o] of objects.entries()){
 let k=['Summit','Divide','Foothills'][i]
 let out=['o '+k,...Array.from(o.vertices.keys(),n=>'v '+grid[n].slice(0,3).map(z=>z.toFixed(5)).join(' ')),...o.faces]
 fs.writeFileSync(path.join(root,k+'.obj'),out.join('\n')+'\n')
 console.log(k,o.vertices.size,o.faces.length)
}
const raster=sharp(pixels,{raw:{width:w,height:h,channels:4}})
Promise.all([raster.clone().png().toFile(path.join(root,'GraniteRange.png')),raster.clone().resize(1440).png().toFile(path.join(dist,'Crown_Terrain_GraniteRange.png')),raster.clone().resize(660).flatten({background:'#849256'}).png().toFile('AutoDoc/Temp/FoldBayMountains.png')])
