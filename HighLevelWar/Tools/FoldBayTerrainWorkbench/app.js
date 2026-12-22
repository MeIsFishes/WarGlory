const $=id=>document.getElementById(id);
const screenCanvas=$('screen'),ctx=screenCanvas.getContext('2d');
const inputs=[...document.querySelectorAll('input[type=range]')];
const options={seed:0},scene=surface();
let terrain,images,mode='river',pos='range',cx=W/2,cy=H/2,zoom=48,active=false;
const descriptions={
  river:'水色随岸距渐变，近岸透出泥沙与砾石。',
  distance:'金线为水边，等值线间隔约 0.25 格。',
  ground:'只看帝国草地与土路，隐藏水层、桥梁和地物。'
};
function group(name,value){
  const root={pos:'spots',mode:'mode',panel:'panels',tool:'tools',shape:'shapes'}[name];
  for(const b of $(root).children)b.classList.toggle('active',b.dataset[name]===value);
}
function render(){
  active=false;
  if(!terrain)return;
  scene.drawImage(terrain.paint(options,mode),0,0);
  if(mode==='river'){
    scene.save();scene.scale(P,P);
    scatter(scene,terrain,options);
    bridgeLayer(scene,images);
    if(mountDirty){refreshMountains(options);mountDirty=false;}
    scenery(scene,images,$('sites').checked);
    scene.restore();
  }
  $('about').textContent=descriptions[mode];
  $('sites').disabled=mode!=='river';
  for(const i of inputs)i.disabled=mode==='ground'||(mode==='distance'&&i.id!=='bend');
  draw();
}
function invalidate(){
  if(active)return;
  active=true;requestAnimationFrame(render);
}
function settings(e){
  if(!e||$('mountains').contains(e.target))mountDirty=true;
  for(const i of inputs){
    options[i.id]=Number(i.value)/100;
    i.previousElementSibling.value=i.id==='shelf'?options[i.id].toFixed(2)+' 格':i.id==='snow'?options.snow.toFixed(2):i.value+'%';
    i.style.setProperty('--val',(i.value-i.min)/(i.max-i.min)*100+'%');
  }
  invalidate();
}
function draw(){
  if(!terrain)return;
  const w=screenCanvas.clientWidth,h=screenCanvas.clientHeight;
  const limit=(x,total,len)=>len>=total*zoom?total/2:clamp(x,len/zoom/2,total-len/zoom/2);
  cx=limit(cx,W,w);cy=limit(cy,H,h);
  ctx.setTransform(screenCanvas.width/w,0,0,screenCanvas.height/h,0,0);
  ctx.clearRect(0,0,w,h);
  ctx.translate(w/2-cx*zoom,h/2-cy*zoom);
  ctx.imageSmoothingQuality='high';
  ctx.drawImage(scene.canvas,0,0,W*zoom,H*zoom);
  if($('grid').checked){
    if(panel==='mountains'){
      ctx.fillStyle='#f2d38d38';
      for(const id of mountainCells)ctx.fillRect(id%W*zoom,Math.floor(id/W)*zoom,zoom,zoom);
    }
    ctx.lineWidth=.8;ctx.strokeStyle='#fdf6d56e';ctx.beginPath();
    for(let x=0;x<=W;x++){ctx.moveTo(x*zoom,0);ctx.lineTo(x*zoom,H*zoom);}
    for(let y=0;y<=H;y++){ctx.moveTo(0,y*zoom);ctx.lineTo(W*zoom,y*zoom);}
    ctx.stroke();
  }
  overlay();
  $('percent').textContent=Math.round(zoom/48*100)+'%';
  $('minus').disabled=zoom<=fit()+.01;
  $('plus').disabled=zoom>=maxZoom();
}
const fit=()=>Math.min(screenCanvas.clientWidth/W,screenCanvas.clientHeight/H);
const maxZoom=()=>Math.max(288,fit());
function locate(name){
  const view={range:shape==='peak'?[19.5,3.65,9.2,7.9]:[19,4.4,11.4,9.8],river:[12,13.45,24,15.4],all:[12,11,24,22],north:[8.4,9,13.5,6],center:[11.5,13.2,9.25,7],port:[13.6,18.4,13.6,6.8]};
  pos=name;group('pos',pos);
  const [x,y,w,h]=view[name];cx=x;cy=y;
  zoom=clamp(Math.min(screenCanvas.clientWidth/w,screenCanvas.clientHeight/h),fit(),maxZoom());
  draw();
}
function resize(){
  const ratio=Math.min(2,window.devicePixelRatio||1);
  screenCanvas.width=Math.round(screenCanvas.clientWidth*ratio);
  screenCanvas.height=Math.round(screenCanvas.clientHeight*ratio);
  if(pos) locate(pos);
  else {zoom=clamp(zoom,fit(),maxZoom());draw();}
}
function scale(value,x=0,y=0){
  const previous=zoom;zoom=clamp(value,fit(),maxZoom());
  cx+=x*(1/previous-1/zoom);cy+=y*(1/previous-1/zoom);
  pos='';group('pos',pos);draw();
}
function point(e){
  const r=screenCanvas.getBoundingClientRect();
  return [e.clientX-r.left-r.width/2,e.clientY-r.top-r.height/2];
}
let grab;
const undoStack=[];
let panel='mountains',tool='brush',shape='peak',mountDirty=true,stroke=null,hover=null;
const editsEnabled=()=>panel==='mountains'&&tool==='brush';
const brushable=(x,y)=>{
  const type=layout.rows[y]?.[x];
  if(type==='M')return true;
  if(type!=='P'&&type!=='F')return false;
  return !layout.sites.some(({rect:[a,b,w,h]})=>
    x+.5>=a-.1&&x+.5<a+w+.1&&y+.5>=b-.1&&y+.5<b+h+.1);
};
function fillRange(name){
  mountainCells.clear();shape=name;
  if(name==='original')for(const id of originalRange)mountainCells.add(id);
  if(name==='peak'||name==='spine')eachCell((x,y)=>{
    if(!brushable(x,y))return;
    const dx=x-19,dy=y-3;
    const select=name==='peak'
      ? (dx*dx+1.45*dy*dy<8.6||Math.abs(dx)===3&&dy===1)
      : x>=14&&x<=23&&Math.abs(y-(x-14)*.74-.1)<1.46;
    if(select)mountainCells.add(y*W+x);
  });
}
function remember(){
  undoStack.push({cells:[...mountainCells],shape});
  if(undoStack.length>40)undoStack.shift();
}
function changeRange(){
  group('shape',shape);
  $('undo').disabled=!undoStack.length;
  $('empty').disabled=!mountainCells.size;
  $('mountCount').textContent=mountainCells.size+' 格';
  $('coords').textContent='';
  mountDirty=true;invalidate();
}
function selectPanel(next){
  panel=next;
  for(const key of ['mountains','water'])$(key).hidden=key!==panel;
  group('panel',panel);
  if(panel==='mountains'){mode='river';group('mode',mode);}
  $('hint').textContent=editsEnabled()?'左键增删山地　·　右键拖动平移　·　滚轮缩放':'拖动平移　·　滚轮缩放　·　双击看全图';
  screenCanvas.classList.toggle('brush',editsEnabled());
  hover=null;invalidate();
}
function overlay(){
  if(!editsEnabled())return;
  if(stroke){
    ctx.fillStyle=stroke.add?'#f5cc7888':'#df694c99';
    for(const id of stroke.cells)ctx.fillRect(id%W*zoom,Math.floor(id/W)*zoom,zoom,zoom);
  }
  if(!hover)return;
  const [x,y]=hover;
  ctx.strokeStyle=brushable(x,y)?'#fff0bd':'#f49972';
  ctx.lineWidth=2;ctx.strokeRect(x*zoom+1,y*zoom+1,zoom-2,zoom-2);
}
function brushCell(x,y){
  if(!brushable(x,y))return;
  if(stroke.add!==isMountain(x,y))stroke.cells.add(y*W+x);
}
function cursor(e){
  const [u,v]=point(e);
  return [Math.floor(cx+u/zoom),Math.floor(cy+v/zoom)];
}
function finishStroke(){
  grab=null;
  if(!stroke)return;
  if(stroke.cells.size){
    remember();
    for(const id of stroke.cells)if(stroke.add)mountainCells.add(id);else mountainCells.delete(id);
    shape='';changeRange();
  }
  stroke=null;hover=null;draw();
}
screenCanvas.oncontextmenu=e=>e.preventDefault();
screenCanvas.onpointerdown=e=>{
  if(!terrain||!e.isPrimary)return;
  screenCanvas.setPointerCapture(e.pointerId);
  if(editsEnabled()&&e.button===0){
    const [x,y]=cursor(e);
    if(!brushable(x,y))return;
    stroke={add:!isMountain(x,y),cells:new Set(),x,y};
    brushCell(x,y);draw();
  }else grab=[e.clientX,e.clientY,cx,cy];
};
screenCanvas.onlostpointercapture=finishStroke;
screenCanvas.onpointercancel=()=>{stroke=null;grab=null;hover=null;draw();};
screenCanvas.onpointerleave=()=>{$('coords').textContent='';hover=null;draw();};
screenCanvas.onpointermove=e=>{
  if(!e.isPrimary)return;
  if(grab){
    cx=grab[2]-(e.clientX-grab[0])/zoom;cy=grab[3]-(e.clientY-grab[1])/zoom;
    pos='';group('pos',pos);draw();
  }
  const [x,y]=cursor(e);
  if(stroke){
    const dx=x-stroke.x,dy=y-stroke.y,steps=Math.max(Math.abs(dx),Math.abs(dy));
    for(let i=1;i<=steps;i++)brushCell(Math.round(stroke.x+dx*i/steps),Math.round(stroke.y+dy*i/steps));
    stroke.x=x;stroke.y=y;
  }
  if(editsEnabled()&&!grab&&(!hover||hover[0]!==x||hover[1]!==y)){hover=[x,y];draw();}
  const id=y*W+x;
  const type=isMountain(x,y)?'M':originalRange.has(id)&&layout.rows[y]?.[x]?'P':layout.rows[y]?.[x];
  const name={P:'平原',F:'林地',M:'山地',R:'道路',B:'桥梁',W:'河道',S:'浅滩'};
  $('coords').textContent=type?name[type]+'　('+x+', '+(H-1-y)+')':'';
};
for(const b of $('panels').children)b.onclick=()=>{
  selectPanel(b.dataset.panel);locate(panel==='mountains'?'range':'river');
};
for(const b of $('tools').children)b.onclick=()=>{
  tool=b.dataset.tool;group('tool',tool);selectPanel(panel);
};
for(const b of $('shapes').children)b.onclick=()=>{
  remember();fillRange(b.dataset.shape);changeRange();locate('range');
};
$('undo').onclick=()=>{
  const saved=undoStack.pop();
  mountainCells.clear();for(const id of saved.cells)mountainCells.add(id);
  shape=saved.shape;changeRange();
};
$('empty').onclick=()=>{remember();fillRange('');changeRange();};
$('seed').onclick=()=>{options.seed++;mountDirty=true;invalidate();};
fillRange('peak');changeRange();selectPanel('mountains');
screenCanvas.onwheel=e=>{e.preventDefault();scale(zoom*Math.exp(-e.deltaY*.0015),...point(e));};
screenCanvas.ondblclick=()=>{if(!editsEnabled())locate('all');};
$('plus').onclick=()=>scale(zoom*1.25);
$('minus').onclick=()=>scale(zoom/1.25);
$('percent').onclick=()=>scale(48);
for(const b of $('spots').children)b.onclick=()=>{
  const dest=b.dataset.pos;
  if(dest!=='all')selectPanel(dest==='range'?'mountains':'water');
  locate(dest);
};
for(const b of $('mode').children)b.onclick=()=>{
  mode=b.dataset.mode;group('mode',mode);invalidate();
};
for(const input of inputs)input.oninput=settings;
$('grid').onchange=draw;$('sites').onchange=invalidate;
$('reset').onclick=()=>{
  options.seed=0;
  for(const i of inputs)i.value=i.defaultValue;
  $('grid').checked=false;$('sites').checked=true;
  mode='river';group('mode',mode);settings();
};
$('save').disabled=true;
$('save').onclick=()=>{
  if(active)render();
  $('save').disabled=true;
  scene.canvas.toBlob(blob=>{
    $('save').disabled=false;
    const a=document.createElement('a');a.href=URL.createObjectURL(blob);
    a.download='FoldBay-'+mode+'.png';a.click();
    setTimeout(()=>URL.revokeObjectURL(a.href),10000);
  });
};
async function start(){
  $('dimensions').textContent=W+' × '+H+' 格　/　'+W*P+' × '+H*P+' px';
  new ResizeObserver(resize).observe($('stage'));
  settings();
  images={};
  await Promise.all(Object.entries(sources).map(async ([key,src])=>{
    const img=new Image();img.src=src;await img.decode();images[key]=img;
  }));
  terrain=makeTerrain(images);resize();render();
  $('wait').hidden=true;$('save').disabled=false;
}
start().catch(e=>{console.error(e);$('wait').textContent='地表加载失败 · '+e.message;});
