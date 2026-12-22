// Distances and all sample positions are in board cells, measured from the upper left.
const W = layout.rows[0].length, H = layout.rows.length, P = 144;
const clamp = (t,a=0,b=1) => Math.min(b,Math.max(a,t));
const mix = (a,b,t) => a+(b-a)*t;
function smooth(a,b,t) { t=clamp((t-a)/(b-a)); return t*t*(3-2*t); }
function dice(seed) {
  return () => {seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;};
}
const random=dice(74181);
const lattice=Float32Array.from({length:65536},()=>random()*2-1);
function noise(x,y) {
  const i=Math.floor(x), j=Math.floor(y);
  const a=(j*256+i)&65535,u=x-i,v=y-j,s=u*u*(3-2*u);
  return mix(mix(lattice[a],lattice[(a+1)&65535],s),
             mix(lattice[(a+256)&65535],lattice[(a+257)&65535],s),v*v*(3-2*v));
}
function surface(w=W*P,h=H*P) {
  const c=document.createElement('canvas'); c.width=w;c.height=h;
  return c.getContext('2d',{willReadFrequently:true});
}
function eachCell(fn) {
  layout.rows.forEach((row,y)=>[...row].forEach((tag,x)=>fn(x,y,tag)));
}
const wet = (x,y) => 'WBS'.includes(layout.rows[clamp(y,0,H-1)][clamp(x,0,W-1)]);
const bridges=[], banks=[], patches=[];
eachCell((x,y,t)=>{
  if(t==='B') bridges.push([x,y]);
  if(wet(x,y)) {
    for(const [u,v] of [[0,1],[0,-1],[1,0],[-1,0]])
      if(!wet(x+u,y+v)) banks.push([x+.5+u*.5,y+.5+v*.5,u,v]);
  }
  for(let i=-1;i<=1;i++)for(let j=-1;j<=1;j++)
    if(wet(x+i,y+j)){patches.push([x,y]);return;}
});

// Draw overlapping, feathered samples from the interior of a material. No per-cell tiling.
function field(g,img,scale,seed) {
  const rand=dice(seed),size=Math.round(P*8/scale),stride=Math.floor(.71*size);
  const patch=surface(size,size), fade=surface(size,size);
  fade.fillStyle='white';fade.fillRect(0,0,size,size);fade.globalCompositeOperation='destination-in';
  for(const [dx,dy] of [[size,0],[0,size]]){
    const ramp=fade.createLinearGradient(0,0,dx,dy);
    ramp.addColorStop(0,'transparent');ramp.addColorStop(.26,'white');
    fade.fillStyle=ramp;fade.fillRect(0,0,size,size);
  }
  for(let y=-stride;y<H*P;y+=stride)for(let x=-stride;x<W*P;x+=stride){
    patch.globalCompositeOperation='copy';
    patch.drawImage(img,rand()*.21*img.width,rand()*.21*img.height,.78*img.width,.78*img.height,0,0,size,size);
    patch.globalCompositeOperation='destination-in';patch.drawImage(fade.canvas,0,0);
    g.drawImage(patch.canvas,x,y);
  }
}
function roadMask(){
  const g=surface();g.scale(P,P);
  g.lineCap='round';g.fillStyle=g.strokeStyle='white';
  const path=(x,y,u,v,r)=>{g.lineWidth=r*2;g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.stroke();};
  eachCell((x,y,t)=>{
    if(t!=='R')return;
    for(const [a,b] of [[1,0],[0,1]]) {
      if(layout.rows[y+b]?.[x+a]==='R')path(x+.5,y+.5,x+a+.5,y+b+.5,.238);
    }
  });
  for(const [x,y,u,v,r,s] of layout.roads)path(x,y,u,v,(r+s)/2);
  const result=surface();
  result.filter='blur('+P*.049+'px)';result.drawImage(g.canvas,0,0);
  return result.getImageData(0,0,W*P,H*P).data;
}

// The edge field is shared by the river bed, grass lip, shadows and anchored props.
// Filter signed distance at the two turns before applying world-space erosion.
function edgeField(){
  const n=20, w=W*n+1,h=H*n+1;
  let d=new Float32Array(w*h),next=d.slice();
  for(let j=0;j<h;j++)for(let i=0;i<w;i++){
    const x=i/n,y=j/n;
    let best=4;
    for(const [bx,by,u,v] of banks){
      const a=Math.max(0,Math.abs(x-bx)-Math.abs(v)*.5);
      const b=Math.max(0,Math.abs(y-by)-Math.abs(u)*.5);
      best=Math.min(best,a*a+b*b);
    }
    d[j*w+i]=Math.sqrt(best)*(wet(Math.floor(x),Math.floor(y))?1:-1);
  }
  for(let k=0;k<10;k++){
    const step=k%2?w:1;
    for(let j=0;j<h;j++)for(let i=0;i<w;i++){
      const a=j*w+i;
      let total=0;
      for(let t=-4;t<=4;t++)total+=d[a+step*(step===1?clamp(t,-i,w-1-i):clamp(t,-j,h-1-j))];
      next[a]=total/9;
    }
    [d,next]=[next,d];
  }
  return (x,y)=>{
    const u=clamp(x*n,0,w-1.001),v=clamp(y*n,0,h-1.001);
    const i=Math.floor(u),j=Math.floor(v),a=j*w+i;
    return mix(mix(d[a],d[a+1],u-i),mix(d[a+w],d[a+w+1],u-i),v-j);
  };
}
function deckGap(x,y){
  let best=4;
  for(const [u,v] of bridges){
    const a=Math.max(0,Math.abs(x-u-.5)-.5),b=Math.max(0,Math.abs(y-v-.5)-.5);
    best=Math.min(best,a*a+b*b);
  }
  return Math.sqrt(best);
}
const site=id=>layout.sites.find(o=>o.id===id).rect;
// Mouths of the three wooden piers, in local settlement coordinates.
const [townX,townY,tw,th]=site('town'),[fishX,fishY,fw,fh]=site('village');
const piers=[[townX+tw*.54,townY+th*.37],[townX+tw*.726,townY+th*.39],[fishX+fw*.205,fishY+fh*.145]];
function pierGap(x,y){
  let best=4;
  for(const [u,v] of piers)best=Math.min(best,(x-u)**2+(y-v)**2);
  return Math.sqrt(best);
}
function makeTerrain(images){
  const land=surface(), bed=surface(),chippings=surface();
  field(land,images.grass,layout.scale[0],11);
  field(bed,images.earth,layout.scale[1],57);
  field(chippings,images.gravel,2.5,17);
  const n=W*P,m=H*P,base=land.getImageData(0,0,n,m),rgb=base.data;
  const dirt=bed.getImageData(0,0,n,m).data,stone=chippings.getImageData(0,0,n,m).data;
  const mask=roadMask();
  for(let i=0;i<rgb.length;i+=4) {
    if(!mask[i+3]) continue;
    const x=i/4%n/P,y=Math.floor(i/4/n)/P;
    const coarse=noise(x*2.1,y*2.1);
    const a=smooth(0,1,mask[i+3]/255+.2*coarse+.24*noise(x*8,y*8)+.16*noise(x*23,y*23));
    for(let c=i;c<i+3;c++)rgb[c]=mix(rgb[c],dirt[c]*.86+stone[c]*.14,a);
  }
  land.putImageData(base,0,0);
  const distance=edgeField();
  // Give the roots of bank-side trees a small dry shelf, including on inside bends.
  const roots=layout.plants.filter(p=>p.key.includes('Forest')&&distance(...p.foot)>-.65);
  // Pack only the strips near water. Slider changes reuse all invariant samples.
  const count=patches.length*P*P;
  const channel=()=>new Float32Array(count);
  const edge=channel(),warp=channel(),depth=channel(),glint=channel(),tone=channel(),shade=channel();
  const offset=new Uint32Array(count), lookup=new Int32Array(n*m);
  let total=0;
  for(const [col,row] of patches)for(let j=row*P;j<(row+1)*P;j++)for(let i=col*P;i<(col+1)*P;i++){
    const x=(i+.5)/P,y=(j+.5)/P,b=distance(x,y);
    if(b<-.73)continue;
    const k=total++,p=offset[k]=(j*n+i)*4;
    lookup[j*n+i]=k+1;
    const bridge=deckGap(x,y),port=pierGap(x,y);
    const fine=(rgb[p+1]-100)*.00052+(stone[p]-173)*.00064;
    const cut=smooth(.02,.56,bridge)*smooth(.06,.54,port);
    const low=noise(x*.94+3,y*.94),mid=noise(x*2.38,y*2.38+2);
    const grit=noise(x*11,y*11),chips=noise(x*33,y*33);
    // Make space for the jetty without moving its building's footprint.
    edge[k]=b+.57*smooth(.78,0,port);
    warp[k]=cut*(.258*low+.074*mid+.033*noise(5*x,5*y)+.014*grit+.007*chips+fine);
    if(b<.86)for(const {foot} of roots){
      const gap=(x-foot[0])**2+(y-foot[1])**2;
      if(gap>.81)continue;
      const radius=Math.sqrt(gap),shelf=radius-.2;
      const blend=smooth(.9,.32,radius)*smooth(.86,.28,b);
      // Smooth union of dry ground and the tree base at both ends of the slider.
      const limit=d=>mix(d,Math.min(d,shelf)-.055*clamp(1-Math.abs(d-shelf)/.22)**2,blend);
      const peak=limit(edge[k]+1.5*warp[k]);
      edge[k]=limit(edge[k]);
      warp[k]=(peak-edge[k])/1.5;
    }
    depth[k]=1+.21*mid+.22*noise(x*1.37,y*1.37)+.06*grit;
    shade[k]=smooth(0,.19,bridge);
    const phase=y+.026*noise(x*1.9,y*2.2);
    const grain=noise(x*8,phase*52);
    tone[k]=4*noise(x*1.5,y*2)+2.7*noise(x*3.5,y*8)+1.3*grain+(dirt[p]-150)*.105;
    glint[k]=smooth(.31,.78,noise(x*1.56+1,y*2.38))*
      (smooth(.5,.91,noise(4.1*x,phase*51))+.19*smooth(.36,.96,grain));
  }
  const view=surface(),pixels=view.createImageData(n,m),out=pixels.data;
  let wasDebug;
  function paint(s,mode){
    if(mode==='ground')return land.canvas;
    const debug=mode==='distance';
    if(wasDebug!==debug){
      out.set(rgb);
      if(debug)for(let i=0;i<out.length;i+=4){
        out[i]=93;out[i+1]=79;out[i+2]=53;
      }
      wasDebug=debug;
    }
    for(let k=0;k<total;k++){
      const p=offset[k],d=edge[k]+warp[k]*s.bend;
      if(debug){
        const light=1-.42*smooth(.012,0,Math.abs(d-.25*Math.round(d*4)));
        const fade=smooth(-.54,-.19,d);
        out[p]=Math.abs(d)<.016?255:d>0?34:mix(93,134*light,fade);
        out[p+1]=Math.abs(d)<.016?220:d>0?154*light:mix(79,113*light,fade);
        out[p+2]=Math.abs(d)<.016?130:d>0?190*light:mix(53,75*light,fade);
        continue;
      }
      const r=depth[k],cut=s.bank*r;
      if(d<-.17*cut){out[p]=rgb[p];out[p+1]=rgb[p+1];out[p+2]=rgb[p+2];continue;}
      const sub=smooth(-.009,.009,d);
      const shallows=smooth(s.shelf*r,0,d);
      const bedLight=(stone[p]-178)*.48+(dirt[p]-149)*.26+(rgb[p+1]-103)*.17;
      const glimmer=glint[k]*s.ripple*(1-shallows*.61);
      const gleam=tone[k]+glimmer*62;
      const waterShade=(.54+.46*shade[k])*(1-.31*smooth(.102,.003,d));
      const sand=shallows**3;
      const wr=(27+gleam+shallows*30+sand*(42+bedLight))*waterShade;
      const wg=(66+gleam+shallows*36+sand*(4+bedLight)+glimmer*14)*waterShade;
      const wb=(81+gleam+shallows*24+sand*(-26+bedLight)+glimmer*19)*waterShade;
      if(sub===1){out[p]=wr;out[p+1]=wg;out[p+2]=wb;continue;}
      const z=-d/cut;
      const soil=smooth(.16,.068,z)*shade[k];
      const lip=smooth(.064,.093,z)*smooth(.158,.095,z);
      const fleck=stone[p]*.0025+(.5+.11*r);
      const face=(.42+.32*smooth(.002,.072,z)+.1*depth[k])*fleck;
      const light=lip*(.06+.18*clamp(2.6*r-2))*shade[k];
      out[p]=mix(mix(rgb[p],dirt[p]*face,soil)+stone[p]*light,wr,sub);
      out[p+1]=mix(mix(rgb[p+1],dirt[p+1]*face,soil)+stone[p+1]*light,wg,sub);
      out[p+2]=mix(mix(rgb[p+2],dirt[p+2]*face,soil)+stone[p+2]*light*.67,wb,sub);
    }
    view.putImageData(pixels,0,0);
    return view.canvas;
  }
  return {paint, at(x,y,bend) {
    const k=lookup[clamp(Math.floor(y*P),0,m-1)*n+clamp(Math.floor(x*P),0,n-1)]-1;
    return k>=0?edge[k]+warp[k]*bend:-1;
  }};
}
// Reproject each seeded cluster onto the changed waterline. Its size stays stable while dragging.
function scatter(g,terrain,s) {
  let rand;
  function rock(x,y,size,under) {
    g.save();g.translate(x,y);g.scale(size,size*.63);g.rotate(rand()*.5-.25);
    g.globalAlpha=under ? .48 : 1;
    const shape=(color,points)=>{
      g.fillStyle=color;g.beginPath();
      for(let i=0;i<points.length;i+=2)g.lineTo(points[i],points[i+1]);
      g.closePath();g.fill();
    };
    g.fillStyle='#112a2e80';g.beginPath();g.ellipse(.08,.52,1.23,.78,0,0,7);g.fill();
    const q=.19*rand();
    shape(under?'#293f3b':'#493d32',[-1,.31,-.83,-.6,.29,-.98,.96,-.36,1,.37,.34,.92,-.57,.82]);
    shape(under?'#657668':'#8f806b',[-.97,.14,-.8,-.54,.27,-.96,.95,-.32,.57,.22+q,-.54,.48]);
    shape(under?'#869284':'#c9b99a',[-.83,-.29,-.68,-.56,.22,-.89,.64,-.5,-.17,-.28,-.63,.13]);
    shape('#ffffff42',[-.63,-.56,.03,-.82,.39,-.66,-.45,-.44]);
    g.restore();
  }
  function rushes(x,y,h) {
    g.save();g.translate(x,y);g.scale(h,h);
    g.fillStyle='#30280e88';g.beginPath();g.ellipse(.04,0,.51,.103,0,0,7);g.fill();
    for(let i=0;i<17;i++){
      const a=rand()-.5,b=a*1.21+rand()*.48-.18,c=-.26-rand()*.89;
      g.beginPath();g.moveTo(a*.59,.034);g.quadraticCurveTo(b*.69,c*.78,b,c);
      g.quadraticCurveTo(b*.72-.05,c*.62,a*.59-.065,0);
      g.fillStyle=['#473e1e','#635c26','#8b8336','#b4a251','#d1b465'][i%5];g.fill();
      g.strokeStyle='#3a301caa';g.lineWidth=.015;g.stroke();
      if(i%6===0){g.beginPath();g.moveTo(b,c);g.lineTo(b*.94,c+.14);g.strokeStyle='#724624';g.lineWidth=.049;g.stroke();}
    }
    g.restore();
  }
  for(const [cx,cy,u,v] of banks) {
    rand=dice(Math.imul((cx*2+cy*1536+u*143+v*635)|0,2720273));
    const pos=rand()-.5,weight=rand(),type=rand(),scale=.72+.55*rand();
    if(weight>s.props)continue;
    const bx=cx+v*pos,by=cy-u*pos;
    let x=bx,y=by;
    for(let i=0;i<4;i++){
      const e=clamp(terrain.at(x,y,s.bend),-.18,.18);x+=u*e;y+=v*e;
    }
    if(deckGap(x,y)<.45 || pierGap(x,y)<.49 || Math.abs(terrain.at(x,y,s.bend))>.08)continue;
    if(type>.51)rushes(x+.048*u,y+.048*v,.35*scale);
    if(type<.78){
      for(let j=0;j<6;j++){
        const l=(rand()-.5)*.55,h=.04+rand()*.23;
        rock(x+v*l-u*h,y-u*l-v*h,(.023+rand()*.053)*scale,h>.17);
      }
      if(type<.53)rock(x-.073*u,y-.073*v,.122*scale,false);
    }
  }
}
function bridgeLayer(g,images) {
  const deck=images.deck;
  for(const [x,y] of bridges){
    const across=layout.rows[y][x-1]==='B'||layout.rows[y][x+1]==='B';
    g.save();g.translate(x+.5,y+.5);
    if(!across)g.rotate(Math.PI/2);
    const a=across?x:y;
    g.drawImage(deck,(a%3)*deck.width/3,deck.height*.423,deck.width/3,deck.height*.153,-.503,-.503,1.006,1.006);
    for(const side of [-1,1]){
      if(layout.rows[y+(across?side:0)]?.[x+(across?0:-side)]==='B')continue;
      g.save();g.scale(1,side);
      g.fillStyle='#381f15';g.fillRect(-.501,.433,1.002,.067);
      g.fillStyle='#a17b51';g.fillRect(-.501,.434,1.002,.032);
      g.fillStyle='#dab783';g.fillRect(-.501,.431,1.002,.011);
      for(const u of [-.454,0,.454]){
        g.fillStyle='#392316';g.fillRect(u-.045,.406,.09,.098);
        g.fillStyle='#c29766';g.fillRect(u-.031,.41,.062,.061);
        g.fillStyle='#755032';g.fillRect(u-.019,.42,.038,.035);
      }
      g.restore();
    }
    g.restore();
  }
}
function scenery(g,images,sites){
  drawMountains(g);
  for(const {key,rect,uv,angle,foot} of layout.plants){
    if(isMountain(Math.floor(foot[0]),Math.floor(foot[1]-.001)))continue;
    const [x,y,w,h]=rect,[u,v,a,b]=uv,img=images[key];
    g.save();g.translate(x+w/2,y+h/2);g.rotate(angle*Math.PI/180);
    g.drawImage(img,u*img.width,(1-v-b)*img.height,a*img.width,b*img.height,-w/2,-h/2,w,h);
    g.restore();
  }
  if(sites)for(const {key,rect} of layout.sites)g.drawImage(images[key],...rect);
}

