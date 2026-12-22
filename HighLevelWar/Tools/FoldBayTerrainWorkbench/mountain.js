// Terrain is a height field in board coordinates. We project it from the south,
// keeping a separate depth per screen column so a front ridge can hide a rear face.
const originalRange = new Set();
eachCell((x,y,t)=>{ if(t==='M') originalRange.add(y*W+x); });
const mountainCells = new Set();
const isMountain = (x,y)=>x>=0&&x<W&&y>=0&&y<H&&mountainCells.has(y*W+x);

function mountainGroups(){
  const unvisited=new Set(mountainCells),groups=[];
  while(unvisited.size){
    const first=unvisited.values().next().value;
    const group=[first];unvisited.delete(first);
    for(const i of group){
      for(const j of [i-W,i+W,i-1,i+1]){
        if(Math.abs(i%W-j%W)<=1 && unvisited.delete(j))group.push(j);
      }
    }
    groups.push(group.sort((a,b)=>a-b));
  }
  return groups;
}

// Signed distance from the occupied region, softened at corners. This keeps
// narrow necks connected without making a discrete cone for every cell.
function mountainFootprint(group,left,top,w,h) {
  const res=16,pad=res,n=w*res+pad*2,m=h*res+pad*2;
  const inside=new Uint8Array(n*m);
  for(const id of group){
    const a=(id%W-left)*res+pad,b=(Math.floor(id/W)-top)*res+pad;
    for(let j=b;j<b+res;j++)inside.fill(1,j*n+a,j*n+a+res);
  }
  let field=new Float32Array(n*m).fill(n+m),temp=new Float32Array(n*m);
  for(let i=n;i<field.length-n;i++){
    if(inside[i]!==inside[i-1]||inside[i]!==inside[i+1]||
       inside[i]!==inside[i-n]||inside[i]!==inside[i+n])field[i]=.5;
  }
  for(const step of [1,-1]){
    const row=n*step;
    for(let i=step>0?n+1:field.length-n-2;i>n&&i<field.length-n-1;i+=step){
      field[i]=Math.min(field[i],field[i-step]+1,field[i-row]+1,
        field[i-row-step]+1.4142,field[i-row+step]+1.4142);
    }
  }
  for(let i=0;i<field.length;i++)field[i]*=(inside[i]?1:-1)/res;
  // Keep a compact one-cell footprint legible even when isolated.
  const passes=Math.min(w,h)===1?1:4;
  for(let pass=0;pass<passes;pass++)for(const stride of [1,n]){
    for(let j=3;j<m-3;j++)for(let i=j*n+3;i<(j+1)*n-3;i++){
      let v=0;
      for(let k=-3;k<=3;k++)v+=field[i+stride*k];
      temp[i]=v/7;
    }
    [field,temp]=[temp,field];
  }
  return (x,y)=>{
    const u=x*res+pad-.5,v=y*res+pad-.5;
    const ix=Math.floor(u),iy=Math.floor(v),a=iy*n+ix;
    return mix(mix(field[a],field[a+1],u-ix),mix(field[a+n],field[a+n+1],u-ix),v-iy);
  };
}
function buildMountain(group,s){
  const xs=group.map(id=>id%W),ys=group.map(id=>Math.floor(id/W));
  const left=Math.min(...xs),top=Math.min(...ys);
  const w=Math.max(...xs)-left+1,h=Math.max(...ys)-top+1;
  const dist=mountainFootprint(group,left,top,w,h);
  const seed=s.seed*37;
  // Prefer peaks far from the foot. Wide areas get one high summit,
  // long arms develop secondary summits and the distance field joins their saddles.
  const candidates=group.map((id,i)=>{
    const x=xs[i]-left+.5,y=ys[i]-top+.5;
    return {x,y,d:dist(x,y),rank:dist(x,y)+noise(x+left+seed,y+top)*.23};
  }).sort((a,b)=>b.rank-a.rank);
  const peaks=[];
  for(const p of candidates){
    if(peaks.some(a=>(a.x-p.x)**2+(a.y-p.y)**2 < (1.32+.54*a.d)**2))continue;
    const phase=13*noise(p.x+left+seed,p.y+top);
    const main=peaks.length===0;
    const height=(.77+1.12*p.d)*(main?1:.73+.095*Math.sin(phase));
    const drift=Math.min(.11,p.d*.12);
    peaks.push({x:p.x+Math.sin(phase)*drift,y:p.y+Math.cos(phase)*drift,height,phase});
  }
  const narrow=1-smooth(.46,1.32,candidates[0].d);
  const step=72,n=w*step+1,m=h*step+1;
  const z=new Float32Array(n*m),foot=new Float32Array(n*m),light=new Float32Array(n*m),slope=new Float32Array(n*m);
  for(let j=0;j<m;j++)for(let i=0;i<n;i++){
    const k=j*n+i,x=i/step,y=j/step,X=x+left+seed,Y=y+top;
    const warp=noise(X*1.45,Y*1.31),cross=noise(X*1.27+9,Y*1.6);
    const outline=group.length===1 ? .47-Math.hypot(x-.5,(y-.5)*.99) : dist(x,y);
    const edge=outline-.049+.026*narrow+
      (1-.46*narrow)*(.096*warp+.063*noise(4*X,Y*4)+.032*noise(13*X,Y*13));
    foot[k]=edge;
    if(edge<=0)continue;
    const a=x+.114*warp,b=y+.116*cross;
    const radius=Math.max(0,dist(a,b));
    let summit=0;
    for(const peak of peaks){
      const dx=a-peak.x,dy=(b-peak.y)*1.08;
      const span=Math.sqrt(dx*dx+dy*dy);
      if(span>peak.height+.5)continue;
      const t=Math.atan2(dy,dx)+peak.phase;
      const spur=1+.147*Math.sin(t*5)+.09*Math.sin(t*8)+.057*Math.cos(t*13);
      const value=peak.height-span*(1.17+peak.height*.115)*spur;
      summit=Math.max(summit,value)+.053*clamp(1-Math.abs(value-summit)*4);
    }
    const divide=radius*.56+.075;
    const massif=Math.max(divide,summit)+.075*clamp(1-Math.abs(summit-divide)*3);
    let rock=0,amp=.243;
    for(let f=1.34;f<46;f*=2.12){
      rock+=amp*(.39-Math.abs(noise((a+left+seed)*f+11,(b+top)*f)));
      amp*=.565;
    }
    const flank=smooth(0,.66-.26*narrow,edge);
    const spire=massif*(1-.26*narrow);
    z[k]=s.relief*flank*Math.max(.028,spire+rock*s.crags+.065*warp);
  }
  // Sun from upper left. Combine broad facet normals with fine relief and
  // sample the horizon to cast shadows between neighbouring spurs.
  for(let j=1;j<m-1;j++)for(let i=1;i<n-1;i++){
    const k=j*n+i;
    if(z[k]<=0)continue;
    const gx=(z[k+1]-z[k-1])*step*.5,gy=(z[k+n]-z[k-n])*step*.5;
    const nz=1/Math.sqrt(1+gx*gx+gy*gy);
    slope[k]=nz;
    let shadow=0;
    for(let r=3;r<step*2.7;r*=1.52){
      const u=i-Math.round(.81*r),v=j-Math.round(.59*r);
      if(u<0||v<0)break;
      shadow=Math.max(shadow,(z[v*n+u]-z[k])*step/r-.82);
    }
    light[k]=clamp(.40+(.69*gx+.24*gy+.39)*nz)*(.97-.65*clamp(shadow*1.9));
  }
  // Rasterise front to back. Each pair of samples spans a projected strip.
  const g=surface(w*P,h*P),image=g.createImageData(w*P,h*P),out=image.data;
  for(let i=0;i<w*P;i++){
    const x=(i+.5)/P,u=x*step,a=Math.floor(u),t=u-a;
    const column=(arr,k)=>mix(arr[k],arr[k+1],t);
    let bottom=h*P,limit=bottom;
    for(let j=m-2;j>=0;j--){
      const k=j*n+a,v=column(z,k),base=column(z,k+n);
      const rise=(.50-.26*narrow)*v/(1+.52*Math.max(0,s.relief-1));
      const high=(j/step-rise)*P;
      const end=Math.max(0,Math.ceil(high-.5));
      const start=Math.min(limit,Math.ceil(bottom-.5));
      if((base>0||v>0)&&start>end){
        const nd=column(slope,k),nd2=column(slope,k+n);
        const l=column(light,k),l2=column(light,k+n);
        for(let q=end;q<start;q++){
          const groundY=(q+.5)*step/P,b=Math.floor(groundY)*n+a;
          const e=mix(column(foot,b),column(foot,b+n),groundY%1);
          if(e<=0)continue;
          const blend=clamp((q+.5-high)/(bottom-high));
          const height=mix(v,base,blend),nz=mix(nd,nd2,blend);
          const X=x+left,Y=(q+.5)/P+top;
          const grit=noise(X*25,Y*23),grain=lattice[(i*71+q*131)&65535];
          const strata=noise(X*6+seed,(Y+X*.32+height*.6)*38);
          const lum=mix(l,l2,blend)*(.9+.17*strata)+.091*grain+.11*grit+.103*strata;
          const snow=smooth(s.snow-.28,s.snow+.22,height+.116*grit+.32*nz-.072*strata)
            *smooth(.06,.5,nz+.065*noise(X*7,Y*8));
          const turf=clamp((.61-height-.22*grit+.08*grain-.25*narrow)*1.65)*(.46+.48*nz);
          const p=4*(q*w*P+i);
          out[p]=mix(mix(48+lum*133,150+lum*102,snow),78+lum*85,turf);
          out[p+1]=mix(mix(57+lum*114,171+lum*82,snow),79+lum*85,turf);
          out[p+2]=mix(mix(69+lum*88,191+lum*63,snow),50+lum*48,turf);
          out[p+3]=255*smooth(.009,.147-.045*narrow,e-.044*grit-.027*grain);
        }
      }
      limit=Math.min(limit,end);bottom=high;
    }
  }
  g.putImageData(image,0,0);
  return {canvas:g.canvas,left,top,w,h};
}
let mountainCache=[];
function refreshMountains(s){
  mountainCache=mountainGroups().map(group=>buildMountain(group,s));
}
function drawMountains(g){
  g.save();
  g.shadowColor='#241c197a';g.shadowBlur=.12*P;
  g.shadowOffsetX=.11*P;g.shadowOffsetY=.084*P;
  for(const {canvas,left,top,w,h} of mountainCache)g.drawImage(canvas,left,top,w,h);
  g.restore();
}
