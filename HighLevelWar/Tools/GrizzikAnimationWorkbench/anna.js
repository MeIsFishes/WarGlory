'use strict';
const data = globalThis.annaCatalog;
const $ = id => document.getElementById(id);
const key = 'crown.anna.skill-workbench.v1';
const mistExpansionFraction = .6;
const cell = 48, side = 5, boardSize = side * cell;
const source = { x: 1, y: 2 }, target = { x: 3, y: 2 };
const xy = p => ({ x: (p.x + .5) * cell, y: (p.y + .5) * cell });
const friends=[source,{x:2,y:2},{x:1,y:4},{x:4,y:3}];
const upgrades = Object.fromEntries(data.upgrades.map(u => [u.id, u]));
const pass = data.spells.find(s => s.id === 'morgan-barrier');
const images = new Map();
let spell = data.spells[0], level = 3, tab = 'rules', time = 0, running = false, previous = 0;
let preset = { version: 1, values: {}, bought: [] };
const ctx = $('stage').getContext('2d');
const numeric = (label, value, max = 999, min = 0, step = 1) => ({ label, value: Number(value), min, max, step });
const mod = id => upgrades['ANNA-' + id].values;
function changes(id) { return mod(id).Changes.split('|').map(part => Number(part.split(':')[1])); }
const shared = { barrierBase: numeric('施法后基础魔法盾', pass.passive.Amount), barrierLevel: numeric('每级额外魔法盾', pass.passive.AmountPerHeroLevel) };
function rulesFor(s) {
  if (s === pass) return shared;
  if (s.basic) return {range:numeric('攻击射程',s.cast.Range,16,s.cast.MinRange),
    low:numeric('伤害下限',s.attack.DamageMin),high:numeric('伤害上限',s.attack.DamageMax)};
  const fields = { sp: numeric('基础 SP', s.sp), cooldown: numeric('冷却（回合）', s.cooldown, 99) };
  if (s.attack) Object.assign(fields, {
    range: numeric('施法射程', s.cast.Range, 16, 1), low: numeric('伤害下限', s.attack.DamageMin), high: numeric('伤害上限', s.attack.DamageMax),
  });
  if (s.id === 'anna-nova') return { ...fields, slow: numeric('基础移动惩罚', s.effect.BaseMovePenalty), turns: numeric('减速持续（回合）', s.effect.DurationOwnTurns, 10, 1),
    plusLow: numeric('碎冰击 · 下限增量', changes('SHATTER')[0]), plusHigh: numeric('碎冰击 · 上限增量', changes('SHATTER')[1]),
    damageCost: numeric('碎冰击 · 额外 SP', mod('SHATTER').Amount), slowPlus: numeric('绝对零度 · 额外减速', mod('ZERO').Amount), areaCost: numeric('寒冰扩散 · 额外 SP', mod('SPREAD').Amount) };
  if (s.id === 'anna-prison') return {sp:fields.sp,cooldown:fields.cooldown,range:fields.range,
    damage:numeric('每根基础伤害',s.attack.DamageMin), chance:numeric('冰冻概率（%）',s.effect.FreezeChance,100), bonus:numeric('触发时额外伤害',s.effect.FreezeBonus),
    minCount:numeric('基础数量下限',s.effect.CountMin,20,1), maxCount:numeric('基础数量上限',s.effect.CountMax,20,1),
    minExtra:numeric('刺骨严寒 · 额外数量下限',s.effect.ExtraMin,20), maxExtra:numeric('刺骨严寒 · 额外数量上限',s.effect.ExtraMax,20),
    damageCost:numeric('刺骨严寒 · 额外 SP',mod('COLD').Amount) };
  return { ...fields, radius: numeric('施盾半径', s.effect.Radius, 12), shield: numeric('基础魔法盾', s.effect.Amount), heal: numeric('冬眠 · 治疗', mod('SLEEP').Amount), shieldPlus: numeric('不可侵犯 · 额外护盾', mod('AEGIS').Range), shieldCost: numeric('不可侵犯 · 额外 SP', mod('AEGIS').Amount) };
}
function visualFor(s, lv) {
  const model = data.levels[lv - 1], offensive = !!s.attack, clip = s.id==='anna-prison'?model.prison:offensive?model.cast:model.ward;
  const f = clip.frames[0];
  const fields = { pose: numeric('施法姿态（秒）', f.seconds, 10, .05, .01), scale: numeric('施法帧缩放', f.scale, 4, .1, .01),
    x: numeric('施法帧偏移 X', f.x, 128, -128, .1), y: numeric('施法帧偏移 Y', f.y, 128, -128, .1), contact: numeric('出手延迟（秒）', clip.contact, 10, 0, .01) };
  if (offensive) Object.assign(fields, { launchX: numeric('发射点 X', clip.launch.x, 128, -128, .1), launchY: numeric('发射点 Y', clip.launch.y, 128, -128, .1),
    speed: numeric('弹速（格/秒）', data.projectile.speed, 100, .1, .1), size: numeric('弹体尺寸', data.projectile.size, 240, 1),
    effectSize: numeric('命中特效尺寸', data.impactSize, 300, 1), rate: numeric('命中序列播放倍率', 1, 8, .1, .05) });
  else fields.hold = numeric('护盾反馈预览（秒）', .75, 10, .05, .01);
  if (s.id === 'anna-prison') {
    fields.interval=numeric('落棱间隔（秒）',.25,3,.05,.01);
    fields.size=numeric('冰棱高度',38,100,8);
    fields.contact=numeric('首根下落延迟（秒）',.18,5,0,.01);
  }
  if(s.basic){
    fields.palmX=numeric('掌心微调 X',0,32,-32,.1);
    fields.palmY=numeric('掌心微调 Y',0,32,-32,.1);
    delete fields.launchX;delete fields.launchY;
  }
  if (s.id === 'anna-ward') {
    fields.waveSeconds=numeric('光圈扩散（秒）',.82,4,.1,.01);
    fields.glowSeconds=numeric('友军蓝光（秒）',.58,4,.1,.01);
  }
  if (s.id === 'anna-nova') fields.mistSeconds = numeric('冰雾持续时间（秒）', 1, 10, .1, .05);
  return fields;
}
const schema = {};
for (const s of data.spells) {
  schema[s.id] = rulesFor(s);
  data.levels.forEach((_, index) => { schema[s.id + '/' + (index + 1)] = visualFor(s, index + 1); });
}
function validate(raw) {
  if (!raw || raw.version !== 1 || !raw.values || Array.isArray(raw.values) || typeof raw.values !== 'object' || !Array.isArray(raw.bought)) throw Error('预设格式不正确');
  const values = {};
  for (const [group, attrs] of Object.entries(raw.values)) {
    if (!Object.hasOwn(schema, group) || !attrs || typeof attrs !== 'object' || Array.isArray(attrs)) throw Error('未知参数组');
    values[group] = {};
    for (const [k, v] of Object.entries(attrs)) {
      if(group.startsWith('Northern_IceWitch_IceSpear/') && ['launchX','launchY'].includes(k)){
        const clip=data.levels[Number(group.split('/')[1])-1].cast;
        if(!Number.isFinite(v) || Math.abs(v)>128)throw Error('无效发射点');
        values[group][k==='launchX'?'palmX':'palmY']=Math.max(-32,Math.min(32,v-clip.launch[k==='launchX'?'x':'y']));
        continue;
      }
      if(group==='anna-prison' && ['low','high','plusLow','plusHigh'].includes(k))continue;
      const f = Object.hasOwn(schema[group], k) && schema[group][k];
      if (!f || !Number.isFinite(v) || v < f.min || v > f.max || (f.step === 1 && !Number.isInteger(v))) throw Error('无效参数 ' + k);
      values[group][k] = v;
    }
    if (group.startsWith('anna-nova/') && values[group].speed !== undefined) {
      values[group].mistSeconds ??= Math.max(.1,Math.min(10,1.45*1.45/values[group].speed));
      delete values[group].speed;
    }
    const resolved = { ...Object.fromEntries(Object.entries(schema[group]).map(([k, f]) => [k, f.value])), ...values[group] };
    if(resolved.minCount>resolved.maxCount || resolved.minExtra>resolved.maxExtra)throw Error('冰棱数量下限超过上限');
    if (resolved.low > resolved.high || resolved.low + resolved.plusLow > resolved.high + resolved.plusHigh) throw Error('伤害下限超过上限');
  }
  if (raw.bought.some(id => !Object.hasOwn(upgrades, id))) throw Error('未知升级');
  const audio={};
  for(const [id,key] of Object.entries(raw.audio ?? {})){
    if(!data.spells.some(s=>s.id===id && (s.attack || s.id==='anna-ward')) || !Object.hasOwn(data.hitSounds,key))throw Error('未知技能音效');
    audio[id]=key;
  }
  return { version: 1, values, bought: [...new Set(raw.bought)],audio };
}
try { const raw = localStorage.getItem(key); if (raw) preset = validate(JSON.parse(raw)); } catch { $('status').textContent = '已加载项目默认值。'; }
function persist() { try { localStorage.setItem(key, JSON.stringify(preset)); } catch { $('status').textContent = '浏览器无法保存，请导出预设。'; } }
let castSeed=Math.floor(Math.random()*0x100000000);
function castRandom(index){
  let value=(castSeed+Math.imul(index,0x9e3779b9))|0;
  value=Math.imul(value^(value>>>16),0x21f0aaad);
  value=Math.imul(value^(value>>>15),0x735a2d97);
  return ((value^(value>>>15))>>>0)/0x100000000;
}
function newCast(){castSeed=Math.floor(Math.random()*0x100000000);}
const group = () => tab === 'rules' ? spell.id : spell.id + '/' + level;
const values = g => Object.fromEntries(Object.entries(schema[g]).map(([k, f]) => [k, preset.values[g]?.[k] ?? f.value]));
const has = id => preset.bought.includes(id);
const bought = id => has('ANNA-' + id);
const dist = (a, b) => Math.abs(a.x - b.x) + Math.abs(a.y - b.y);
const inside = p => p.x >= 0 && p.x < side && p.y >= 0 && p.y < side;
function scene() {
  const r = values(spell.id), v = values(spell.id + '/' + level), b = values(pass.id);
  const nova = spell.id === 'anna-nova', prison = spell.id === 'anna-prison', ward = spell.id === 'anna-ward', attack = !!spell.attack;
  const square = nova && bought('SPREAD'), stronger = nova && bought('SHATTER') || prison && bought('COLD'), aegis = ward && bought('AEGIS');
  const chosen = attack ? target : source;
  const area = p => nova ? (square ? Math.max(Math.abs(p.x-target.x),Math.abs(p.y-target.y)) : dist(p,target)) <= 1 : dist(p,chosen) <= (ward ? r.radius : 0);
  const kind = $('kind').value;
  const reason = attack && (dist(source,target) < spell.cast.MinRange || dist(source,target) > r.range) ? '目标格超出射程' :
    '';
  const targetModel=prison && kind==='giant'?data.giantTarget:data.target;
  const [width,height]=targetModel.footprint;
  const footprintScale=Math.sqrt(width*height);
  // Anchor a multi-cell target inside the board, including at the last row or column.
  const centerOffset={x:(Math.min(chosen.x,side-width)-chosen.x+(width-1)/2)*cell,
    y:(Math.min(chosen.y,side-height)-chosen.y+(height-1)/2)*cell};
  const canFreeze=kind==='unit' || kind==='hero' && bought('HERO') || kind==='giant' && bought('GIANT');
  const barrier = b.barrierBase + level*b.barrierLevel;
  const sp = (r.sp || 0) + (stronger ? r.damageCost : 0) + (square ? r.areaCost : 0) + (aegis ? r.shieldCost : 0);
  const damage = nova ? (r.low+(stronger?r.plusLow:0))+'～'+(r.high+(stronger?r.plusHigh:0))+' 点魔法伤害' : '';
  const outcome = spell.basic ? r.low+'～'+r.high+' 点魔法伤害 · 冰轻受击' : nova ? damage+'，移动力 −'+(r.slow+(bought('ZERO')?r.slowPlus:0))+'，持续 '+r.turns+' 回合' :
    prison ? (r.minCount+(stronger?r.minExtra:0))+'～'+(r.maxCount+(stronger?r.maxExtra:0))+' 根冰棱，每根 '+r.damage+' 点伤害；'+(canFreeze?'每根 '+r.chance+'% 概率冰冻 1 回合并追加 '+r.bonus+' 点伤害':'该靶位仅承受基础伤害') : ward ? (r.shield+(aegis?r.shieldPlus:0))+' 点'+(aegis?'全伤害盾':'魔法盾')+(bought('SLEEP') && $('territory').checked?'，疆域内恢复 '+r.heal+' 生命':'') :
    '成功施放法术后，自身获得 '+barrier+' 点魔法盾';
  const row = target.y + (target.y < side-1 ? 1 : -1);
  const column = target.x + (target.x >= side/2 ? -1 : 1);
  const enemies = [target, {x:target.x,y:row}, {x:column,y:row}].filter(p => inside(p) && dist(p,source)>0);
  const left = attack && target.x < source.x && data.actor.canTurn;
  const origin = xy(source);
  const launch = !attack ? origin : {x:origin.x+(left?2*data.actor.facingCenter-v.launchX:v.launchX), y:origin.y-v.launchY};
  const novaRadius = square ? 1.9 : 1.45;
  const flights = [];
  if(spell.basic){
    const end=unitBody(targetModel,targetModel.idle.frames[0],chosen,chosen.x>source.x && targetModel.canTurn);
    const model=data.levels[level-1],body=unitBody(data.actor,{x:v.x,y:v.y,scale:v.scale},source,left);
    launch.x=body.x+(left?-1:1)*(model.palm[0]*body.size+v.palmX);
    launch.y=body.y+model.palm[1]*body.size-v.palmY;
    const dx=end.x-launch.x,dy=end.y-launch.y,length=Math.hypot(dx,dy);
    const clearance=Math.min(v.size*.105,length*.25);
    if(length>0){launch.x+=dx/length*clearance;launch.y+=dy/length*clearance;}
    const release=v.contact, hit=release+Math.hypot(end.x-launch.x,end.y-launch.y)/(cell*v.speed);
    flights.push({p:chosen,end,release,hit});
  }
  if(prison){
    const roll=(key,min,max)=>min+Math.floor(castRandom(key)*(max-min+1));
    const count=roll(1,r.minCount,r.maxCount)+(stronger?roll(2,r.minExtra,r.maxExtra):0);
    const limit=48*Math.PI/180, gap=18*Math.PI/180;
    // Midpoint of the boot soles in the 356×316 reference idle frame (alpha > 110).
    const idle=targetModel.idle.frames[0], model=targetModel, unitSize=model.size*idle.scale;
    const facing=chosen.x>source.x && model.canTurn;
    const bootX=model.offset.x+idle.x*model.size/46+model.soles[0]*unitSize;
    const feet=xy(chosen);
    feet.x+=centerOffset.x+(facing?2*model.facingCenter-bootX:bootX);
    feet.y+=centerOffset.y-model.offset.y-idle.y*model.size/46+model.soles[1]*unitSize;
    for(let i=0;i<count;i++){
      const key=10+i*4, u=castRandom(key);
      let angle=(2*u-1)*limit;
      if(i){
        const previous=flights[i-1].angle;
        const lower=Math.max(-limit,previous-gap), upper=Math.min(limit,previous+gap);
        const available=u*(2*limit-(upper-lower));
        angle=available<lower+limit ? -limit+available : upper+available-(lower+limit);
      }
      const end={x:feet.x-(angle/limit)*cell*.115*width,y:feet.y};
      const release=v.contact+i*v.interval,hit=release+2/v.speed;
      const freeze=canFreeze && castRandom(key+3)*100<r.chance;
      flights.push({p:chosen,end,release,hit,angle,shape:castRandom(300+i*2),facet:castRandom(301+i*2),freeze,damage:r.damage+(freeze?r.bonus:0)});
    }
  }
  if (nova) for (let y=0;y<side;y++) for (let x=0;x<side;x++) {
    const p={x,y};
    if (!area(p) || !dist(p,source)) continue;
    const victim=enemies.find(e=>!dist(e,p)), end=xy(p);
    if (victim) {end.x+=data.target.offset.x;end.y-=data.target.offset.y;}
    flights.push({p,end,release:0,hit:0});
  }
  const hit = nova || spell === pass ? 0 : flights.find(f=>!dist(f.p,chosen))?.hit ?? v.contact;
  const last = Math.max(hit,...flights.map(f=>f.hit));
  const burstEnd = nova ? v.mistSeconds : ward ? hit+v.waveSeconds+v.glowSeconds : 0;
  const duration = attack ? (prison?2:1.2)/v.rate : v.hold;
  let wave;
  if(ward){
    const model=data.levels[level-1].ward, raised=unitBody(data.actor,{...model.frames[0],x:v.x,y:v.y,scale:v.scale},source,false);
    const tip={x:raised.x+model.tip[0]*raised.size,y:raised.y+model.tip[1]*raised.size};
    const center=xy(source), settle=hit+v.waveSeconds*.18, expand=v.waveSeconds*.82;
    // Reach the outer tile edges just before the last traces of mist disappear.
    const edgePhase=.88, nearEnd=.018+.84*edgePhase;
    const radius=(Math.min(r.radius,Math.max(source.x,side-1-source.x))+.5)*cell/.858;
    const depth=(Math.min(r.radius,Math.max(source.y,side-1-source.y))+.5)*cell/nearEnd;
    function axes(phase){
      const spread=Math.min(1,phase/edgePhase);
      const aspect=data.wardAspect;
      const initialDepth=Math.min(depth,radius*aspect);
      const y=initialDepth+(depth-initialDepth)*spread*(2-spread);
      return {x:Math.max(radius,y*1.15),y};
    }
    const contacts=friends.filter(area).map(p=>{
      const dx=(p.x-source.x)*cell,dy=(p.y-source.y)*cell;
      let lo=0,hi=dist(source,p)===0?0:1;
      for(let i=0;i<16 && hi>0;i++){
        const mid=(lo+hi)/2,a=axes(mid);
        if(Math.hypot(dx/a.x,dy/a.y)<=.018+.84*mid)hi=mid;else lo=mid;
      }
      return {p,at:settle+hi*expand};
    });
    wave={tip,center,axes,settle,expand,contacts};
  }
  return { r,v,targetModel,centerOffset,footprintScale,nova,novaRadius,prison,ward,wave,attack,area,reason,outcome,sp,barrier,hit,chosen,left,launch,flights,enemies,end:Math.max(spell === pass ? 0 : v.pose,last+duration,burstEnd)+.2 };
}
function btn(label, action, selected) {
  const el = document.createElement('button'); el.textContent = label; el.onclick = action;
  if (selected !== undefined) el.setAttribute('aria-pressed', String(selected)); return el;
}
function icon(url) { const im=document.createElement('img');im.src=url;im.alt='';return im; }
const soundChoices={
  'anna-ward':[['sophia-magic-shield','霜盾展开'],['anna-flare-freeze','Flare 原声 · Freeze']],
  'anna-nova':[['anna-coldsnap-burst','寒潮爆裂 · 冰裂与爆破'],['anna-flare-freeze','Flare 原声 · Freeze'],['Crown_Sfx_ChainBlast','短促爆破'],['explosionCrunch_002','碎裂爆炸'],['lowFrequency_explosion_000','低频轰爆']],
  'anna-prison':[['anna-crystal-pierce','冰晶扎地 · 短击'],['anna-flare-icebolt','Flare 原声 · Ice Bolt'],['anna-shard-soft-soil','扎进软土 · 实录'],['anchor-brick-soil','实土闷击'],['Crown_Sfx_AnchorImpact','重物砸泥']]
};
const oldSoundNames={Crown_Sfx_IceWind:'冰风',Crown_ElementalHit_FrostLight:'轻冰裂',impactGlass_medium_002:'清脆撞击',impactGlass_light_001:'轻脆撞击'};
function selectedSound(id){return preset.audio?.[id]??soundChoices[id][0][0];}
function update() {
  const s = scene();
  $('spells').replaceChildren(...data.spells.map(skill => { const b=btn(skill.name,()=>{spell=skill;stop();update();},spell===skill); b.prepend(icon(skill.icon));return b; }));
  $('levels').replaceChildren(...data.levels.map((_,i)=>btn(String(i+1),()=>{level=i+1;stop();update();},level===i+1)));
  const base = data.upgrades.find(u=>u.values.SkillId===spell.id);
  const available = spell.basic?[]:data.upgrades.filter(u=>u.requires.includes(base.id) || u.values.SkillId===pass.id && spell!==pass);
  $('upgrades').replaceChildren(...available.map(u=>{ const l=document.createElement('label'),c=document.createElement('input');c.type='checkbox';c.checked=has(u.id);c.onchange=()=>{preset.bought=c.checked?[...preset.bought,u.id]:preset.bought.filter(id=>id!==u.id);persist();stop();update();};l.append(c,icon(u.icon),u.name);return l; }));
  if (!available.length) $('upgrades').textContent=spell.basic?'普通攻击无技能升级项。':'与摩根共用，随成功施法触发。';
  $('title').textContent=spell.name; $('stats').textContent=spell.basic?'射程 '+spell.cast.MinRange+'～'+s.r.range+' 格':s.attack||s.ward?s.sp+' SP　·　冷却 '+s.r.cooldown+' 回合':'施法完成被动';
  $('kind').disabled=!s.prison;$('territory').disabled=!s.ward;
  $('result').textContent=s.reason || s.outcome+(!spell.basic&&spell!==pass&&has('MORGAN-BARRIER')?'；施法者另获 '+s.barrier+' 点魔法盾':'');
  $('rules').setAttribute('aria-pressed',tab==='rules');$('visual').setAttribute('aria-pressed',tab==='visual');
  const g=group();$('fields').replaceChildren(...Object.entries(schema[g]).filter(([k])=>spell!==pass || tab!=='visual' || k==='hold').filter(([k])=>!s.prison || !['launchX','launchY'].includes(k)).filter(([k])=>!s.nova || !['contact','launchX','launchY','size','speed'].includes(k)).map(([k,f])=>{const label=document.createElement('label'),inp=document.createElement('input');inp.type='number';inp.min=f.min;inp.max=f.max;inp.step=f.step;inp.value=values(g)[k];inp.onchange=()=>{const copy=structuredClone(preset);(copy.values[g]??={})[k]=inp.valueAsNumber;try {preset=validate(copy);persist();$('status').textContent='已保存到本机浏览器';}catch(e){$('status').textContent=e.message;}stop();update();};label.append(f.label,inp);return label;}));
  if(!spell.basic && (spell.attack || s.ward)){
    const label=document.createElement('label'),select=document.createElement('select');
    label.append(s.ward?'霜环展开音效':s.prison?'冰棱落地音效':'新星起爆音效',select);
    const choices=new Map(soundChoices[spell.id]);
    for(const key of [selectedSound(spell.id)]){
      if(!choices.has(key))choices.set(key,oldSoundNames[key]??key);
    }
    for(const [key,name] of choices)select.add(new Option(name,key));
    select.value=selectedSound(spell.id);
    function audition(){running=false;silenceHits();hitSound(spell.id);draw();}
    select.onchange=()=>{(preset.audio??={})[spell.id]=select.value;persist();audition();};
    const playSample=btn('试听一声',audition);playSample.type='button';
    $('fields').prepend(label,playSample);
  }
  $('beats').replaceChildren(...[...(s.nova?[['起爆 · 范围命中',0],['扩散完成',s.v.mistSeconds*mistExpansionFraction]]:s.ward?[['霜环出手',s.hit],...s.wave.contacts.map(c=>[c.p===source?'自身获盾':dist(source,c.p)+' 格友军获盾',c.at])]:[...(spell===pass?[]:[['出手',s.v.contact]]),[s.attack?'命中':'护盾生效',s.hit]]),...(s.prison?s.flights.slice(1).map((f,i)=>['第 '+(i+2)+' 根',f.hit]):[]),['结束',s.end]].map(([label,t])=>btn(label+' '+t.toFixed(2)+'s',()=>{silenceHits();running=false;time=t;soundBetween(s,t-1e-7,t);draw();})));
  $('time').max=s.end;$('play').disabled=$('restart').disabled=!!s.reason;draw();
}
function getImage(url) { if(!images.has(url)){const im=new Image();images.set(url,im);im.onload=draw;im.src=url;}return images.get(url); }
function pic(url,x,y,w,h=w) {const im=getImage(url);if(im.complete && im.naturalWidth)ctx.drawImage(im,x-w/2,y-h/2,w,h);}
function drawStaffMotes(c,x,y,size,mirror,phase){
  c.save();c.translate(x,y);c.scale(mirror?-size:size,size);
  for(let i=0;i<18;i++){
    const t=(phase-i*.037)/.36;
    if(t<=0 || t>=1)continue;
    const drift=.21*Math.sin(i*2.4)+.08;
    const px=t*(drift+.035*Math.sin(t*5+i)),py=-t*(.23+.12*(i%4)/3);
    const h=(.020+.006*(i%3))*Math.sin(Math.PI*t);
    c.globalAlpha=.9*Math.sin(Math.PI*t);c.fillStyle=i%3?'#b4ebff':'#f3fdff';
    c.beginPath();c.moveTo(px,py-h);c.lineTo(px+h*.55,py);c.lineTo(px,py+h);c.lineTo(px-h*.55,py);c.fill();
  }
  c.restore();
}
let frost;
function paintFrame(frame, x, y, size, mirror=false, alpha=1) {
  const im=getImage(frame.url);
  if (!im.complete || !im.naturalWidth) return;
  const [u,v,w,h]=frame.uv, sw=w*im.naturalWidth, sh=h*im.naturalHeight;
  const factor=size/Math.max(sw,sh);
  ctx.save(); ctx.translate(x,y); ctx.scale(mirror?-1:1,1);ctx.globalAlpha=alpha;
  ctx.drawImage(im,u*im.naturalWidth,(1-v-h)*im.naturalHeight,sw,sh,-sw*factor/2,-sh*factor/2,sw*factor,sh*factor);
  ctx.restore();
}
function unitBody(model,frame,p,mirror,dx=0,dy=0) {
  const pos=xy(p), offset=model.offset.x+frame.x*model.size/46;
  const x=pos.x+(mirror?2*model.facingCenter-offset:offset)+dx;
  const y=pos.y-model.offset.y-frame.y*model.size/46+dy, size=model.size*frame.scale*(1+2*(frame.rasterPadding??0));
  return {x,y,size};
}
function unitDraw(model,frame,p,mirror,age,style={},dx=0,dy=0) {
  const {x,y,size}=unitBody(model,frame,p,mirror,dx,dy);
  if (style['Echo.Enabled']) {
    const t=(age-style['Echo.Delay'])/style['Echo.Duration'];
    if (t>=0 && t<=1) {
      const lerp=k=>style['Echo.From'+k]+(style['Echo.To'+k]-style['Echo.From'+k])*(k==='Scale'?1-(1-t)**3:t);
      paintFrame(frame,x,y,size*lerp('Scale'),mirror,lerp('Alpha'));
    }
  }
  paintFrame(frame,x,y,size,mirror);
  return {x,y,size};
}
function idleFrame(clip, seconds) {
  const duration=clip.frames.reduce((sum,f)=>sum+f.seconds,0);
  let phase=seconds%duration;
  return clip.frames.find(f=>(phase-=f.seconds)<0) || clip.frames[0];
}
// A long two-pointed crystal with offset shoulders and a narrow central ridge.
function drawPrisonCrystal(c,shape,cut){
  const top=[0,-1], tip=[0,0];
  const left=[-.049-.049*cut,-.37-.23*shape], right=[.048+.049*shape,-.49-.25*cut];
  const ridge=[-.031+.055*shape,-.47-.18*cut];
  function facet(points, color){
    c.fillStyle=color;c.beginPath();c.moveTo(...points[0]);
    for(let i=1;i<points.length;i++)c.lineTo(...points[i]);
    c.closePath();c.fill();
  }
  facet([top,right,tip,left],'#658eae');
  facet([top,left,ridge],'#e8fbff');
  facet([top,ridge,right],'#a7dbf0');
  facet([ridge,left,tip],'#a2cfe3');
  facet([ridge,tip,right],'#639ebc');
  facet([top,[.001,-.61],ridge],'#f6ffff');
}
function drawShardLanding(c,hit,age,scale){
  if(age<0)return;
  // Low wisps keep drifting from this particular insertion point after the chips settle.
  c.save();c.translate(hit.end.x,hit.end.y);c.scale(scale,scale*.37);
  const onset=Math.min(1,age/.18);
  for(let i=0;i<4;i++){
    const phase=(age*.84+i*.25+hit.facet)%1, radius=3+8*phase;
    const x=(i%2?1:-1)*phase*(6+5*hit.shape),y=-phase*4;
    const fog=c.createRadialGradient(x,y,0,x,y,radius);
    fog.addColorStop(0,'#c9f1ff');fog.addColorStop(1,'transparent');
    c.globalAlpha=.43*onset*Math.sin(Math.PI*phase);
    c.fillStyle=fog;c.fillRect(x-radius,y-radius,2*radius,2*radius);
  }
  c.restore();
  if(age>=.42)return;
  const t=age/.42, fade=1-t, drift=-Math.sin(hit.angle);
  c.save();c.translate(hit.end.x,hit.end.y);
  // A shallow ground-level puff and hard chips share the exact impact origin.
  c.save();c.scale(1,.42);
  const radius=6+19*t, fog=c.createRadialGradient(0,0,0,0,0,radius);
  fog.addColorStop(0,'#dbfaff');fog.addColorStop(.48,'#93cfe5');fog.addColorStop(1,'transparent');
  c.globalAlpha=.92*fade;c.fillStyle=fog;c.fillRect(-radius,-radius,2*radius,2*radius);c.restore();
  for(let i=0;i<11;i++){
    const side=i%2?1:-1, pitch=.35+.65*((hit.facet+i*.382)%1);
    const x=t*(side*(8+16*pitch)+5*drift);
    const y=-Math.max(0,t*(33*pitch+9)-24*t*t);
    c.save();c.translate(x,y);c.rotate(side*(.45+t*3+hit.shape));
    c.globalAlpha=fade;c.fillStyle=i%3?'#c6efff':'#80bfd9';
    c.beginPath();c.moveTo(0,-2.4*pitch);c.lineTo(1.05,0);c.lineTo(0,2.6*pitch);c.lineTo(-.85,0);c.closePath();c.fill();c.restore();
  }
  c.restore();
}
const wardTint=document.createElement('canvas');
wardTint.width=wardTint.height=192;
function wardReceiver(frame,body,mirror,age,duration){
  if(age<=0 || age>=duration)return;
  const im=getImage(frame.url);
  if(!im.complete || !im.naturalWidth)return;
  const [u,v,w,h]=frame.uv,sw=w*im.naturalWidth,sh=h*im.naturalHeight;
  const k=180/Math.max(sw,sh),mask=wardTint.getContext('2d');
  mask.clearRect(0,0,192,192);
  mask.drawImage(im,u*im.naturalWidth,(1-v-h)*im.naturalHeight,sw,sh,96-sw*k/2,96-sh*k/2,sw*k,sh*k);
  mask.globalCompositeOperation='source-atop';mask.globalAlpha=.63;
  const grad=mask.createLinearGradient(0,0,0,192);
  grad.addColorStop(0,'#efffff');grad.addColorStop(.48,'#79e2ff');grad.addColorStop(1,'#227fff');
  mask.fillStyle=grad;mask.fillRect(0,0,192,192);mask.globalCompositeOperation='source-over';mask.globalAlpha=1;
  const t=age/duration,size=body.size*192/180;
  ctx.save();ctx.translate(body.x,body.y);ctx.scale(mirror?-1:1,1);
  ctx.shadowColor='#279dff';ctx.shadowBlur=16;
  ctx.globalAlpha=.94*Math.min(1,t/.11)*(1-t*t*t);
  ctx.drawImage(wardTint,-size/2,-size/2,size,size);
  ctx.globalCompositeOperation='screen';ctx.globalAlpha*=.43;ctx.shadowBlur=4;
  ctx.drawImage(wardTint,-size/2,-size/2,size,size);ctx.restore();
}
function draw(){
  const s=scene(),c=ctx,model=data.levels[level-1],casting=spell!==pass && (s.nova || spell.basic || time>0) && time<=s.v.pose && !s.reason;
  const pose=casting?(s.ward?model.ward:s.prison?model.prison:model.cast):model.idle;
  c.setTransform($('stage').width/boardSize,0,0,$('stage').height/boardSize,0,0);
  c.clearRect(0,0,boardSize,boardSize);
  for(let y=0;y<side;y++)for(let x=0;x<side;x++){
    const p={x,y},cx=x*cell,cy=y*cell;pic(data.terrain,cx+cell/2,cy+cell/2,cell);
    c.fillStyle=s.area(p)?(s.reason?'#b14b4b96':'#5ca9d59c'):s.attack&&dist(source,p)<=s.r.range?'#29466072':'#19252fc6';
    c.fillRect(cx,cy,cell,cell);c.strokeStyle='#bacbd54a';c.lineWidth=.5;c.strokeRect(cx,cy,cell,cell);
  }
  const friend=friends,enemies=s.enemies;
  const dest=xy(s.chosen);c.strokeStyle=s.reason?'#ffab9c':'#d8f5ff';c.lineWidth=1.4;
  c.strokeRect(dest.x-cell/2+1,dest.y-cell/2+1,cell-2,cell-2);
  const visible=s.prison || spell.basic?[s.chosen]:s.attack?enemies:friend.slice(1);
  const actors=[source,...visible].sort((a,b)=>a.y-b.y||a.x-b.x);
  function illuminate(p,frame,body,mirror){
    const contact=s.wave?.contacts.find(item=>item.p===p);
    if(contact)wardReceiver(frame,body,mirror,time-contact.at,s.v.glowSeconds);
  }
  for(const p of actors){
    if(p===source){
      const frame={...(casting ? pose.frames[0] : idleFrame(pose,time))};
      if(casting)Object.assign(frame,{x:s.v.x,y:s.v.y,scale:s.v.scale});
      const body=unitDraw(data.actor,frame,p,s.left,time,casting?pose.settings:{});
      illuminate(p,frame,body,s.left);
      if(casting && s.prison){
        const [u,v]=pose.tip, x=body.x+(s.left?-1:1)*u*body.size, y=body.y+v*body.size;
        const phase=Math.min(1,time/s.v.pose),size=body.size*.59;
        const glow=frost?.staff(phase);
        if(glow)c.drawImage(glow,x-size/2,y-size/2,size,size);
        else {const g=c.createRadialGradient(x,y,0,x,y,size/2);g.addColorStop(0,'#ddfaff');g.addColorStop(.25,'#54bbff');g.addColorStop(1,'transparent');c.fillStyle=g;c.fillRect(x-size/2,y-size/2,size,size);}
        drawStaffMotes(c,x,y,body.size,s.left,phase);
      }
      continue;
    }
    const landed=s.flights.filter(f=>!dist(f.p,p) && time>=f.hit);
    const firstFreeze=s.prison && landed.find(f=>f.freeze);
    const arrival=landed.at(-1);
    const age=(time-(arrival?.hit ?? Infinity))*s.v.rate;
    const reacting=!s.reason && age>=0 && s.attack;
    const light=reacting && (s.nova || spell.basic) && age<1.2;
    const clip=light?s.targetModel.light:s.targetModel.idle,frame=light ? clip.frames[0] : idleFrame(clip,firstFreeze ? firstFreeze.hit : time);
    const mirror=p.x>source.x && s.targetModel.canTurn;
    const style=light?clip.settings:{};
    const dx=p.x-source.x, dy=p.y-source.y;
    const t=Math.min(1,Math.max(0,(age-style['Motion.Delay'])/style['Motion.Duration']));
    const retreat=light && style['Motion.Enabled']
      ? cell*(style['Motion.FromDistance']+(style['Motion.ToDistance']-style['Motion.FromDistance'])*(1-(1-t)**3))/Math.hypot(dx,dy) : 0;
    const body=unitDraw(s.targetModel,frame,p,mirror,age,style,retreat*dx+s.centerOffset.x,retreat*dy+s.centerOffset.y);
    illuminate(p,frame,body,mirror);
    const duration=s.prison?2:1.12;
    if(reacting && (firstFreeze || age<duration)){
      // The status owns a fully formed ice surface and the pose it attached to.
      const surfaceAge=firstFreeze?1.4:age;
      const layer=frost?.hit(frame,s.prison?4:3,surfaceAge,duration,1+p.x+p.y*side,Boolean(firstFreeze));
      const size=body.size*1.6*s.v.effectSize/data.impactSize;
      const im=getImage(frame.url), w=im.naturalWidth*frame.uv[2], h=im.naturalHeight*frame.uv[3];
      const factor=size/Math.max(1,w,h);
      if(layer){c.save();c.translate(body.x,body.y);c.scale(mirror?-1:1,1);c.drawImage(layer,-w*factor/2,-h*factor/2,w*factor,h*factor);c.restore();}
      else {const frames=data.impact.frames;const limit=firstFreeze?Math.floor((frames.length-1)/2):frames.length-1;const f=frames[Math.min(limit,Math.floor(surfaceAge/.09))];paintFrame(f,body.x,body.y,s.v.effectSize);}
    }
  }
  if((s.nova || spell.basic || time>0) && !s.reason){
    if(spell.basic){
      const f=s.flights[0];
      if(time>=f.release && time<f.hit){
        const t=(time-f.release)/(f.hit-f.release),dx=f.end.x-s.launch.x,dy=f.end.y-s.launch.y;
          const size=s.v.size, tail=Math.min(t*Math.hypot(dx,dy),size*.48), bolt=frost?.mistShot(t,tail/size);
        c.save();c.translate(s.launch.x+dx*t,s.launch.y+dy*t);c.rotate(Math.atan2(dy,dx));
        if(bolt)c.drawImage(bolt,-.72*size,-size/2,size,size);
        else {
            for(let i=0;i<10;i++){
              const u=i/9,px=-tail*u,py=size*.021*Math.sin(u*9+t*5)*u;
              const r=size*(.105-.055*u);
              c.save();c.translate(px,py);c.scale(1,.48+.24*u);
              const puff=c.createRadialGradient(0,0,0,0,0,r);
              puff.addColorStop(0,'rgba(200,241,255,'+(.64*(1-u))+')');
              puff.addColorStop(1,'rgba(102,196,235,0)');
              c.fillStyle=puff;c.globalAlpha=i===0?1:Math.min(1,tail/(size*.20));
              c.fillRect(-r,-r,2*r,2*r);c.restore();
            }
        }
        c.restore();
      }
    }
    if(s.ward && time>=s.hit && time<s.hit+s.v.waveSeconds){
      const {tip,center,axes,settle,expand}=s.wave;
      if(time<settle){
        const charge=(time-s.hit)/(settle-s.hit), size=cell*.32;
        const glow=c.createRadialGradient(tip.x,tip.y,0,tip.x,tip.y,size);
        glow.addColorStop(0,'#e7fcff');glow.addColorStop(.30,'#80dfffaa');glow.addColorStop(1,'#74ccff00');
        c.save();c.globalAlpha=.72*Math.sin(Math.PI*charge);c.fillStyle=glow;
        c.fillRect(tip.x-size,tip.y-size,size*2,size*2);c.restore();
      }else{
        const {x,y}=center;
        const phase=Math.max(0,(time-settle)/expand);
        const {x:r,y:ry}=axes(phase);
        c.save();c.beginPath();
        for(let row=0;row<side;row++)for(let col=0;col<side;col++)
          if(s.area({x:col,y:row}))c.rect(col*cell,row*cell,cell,cell);
        c.clip();
        const fade=Math.max(0,Math.min(1,(phase-.38)/.62));
        c.globalAlpha=1-fade*fade*(3-2*fade);
        const ring=frost?.wardRing(phase);
        if(ring)c.drawImage(ring,x-r,y-ry,2*r,2*ry);
        else {
          c.save();c.translate(x,y);c.scale(r,ry);
          const front=.018+.84*phase;
          c.shadowColor='#9ceaff';c.shadowBlur=8;
          c.strokeStyle='#7acbedd9';c.lineWidth=Math.min(.066,front*.4);
          c.beginPath();c.arc(0,0,front,0,2*Math.PI);c.stroke();
          c.lineWidth=.012;c.strokeStyle='#d8f8ff';c.stroke();
          for(let i=0;i<32;i++){
            const age=(phase*2.8+i*.618)%1, a=i*2.39996+.07*Math.sin(i*3.13+age*2);
            const d=front+age*(.095+.035*Math.sin(i*7.1)), w=.018+.045*age;
            const px=d*Math.cos(a),py=d*Math.sin(a);
            const mist=c.createRadialGradient(px,py,0,px,py,w);
            mist.addColorStop(0,'rgba(174,225,251,'+(.56*Math.sin(Math.PI*age)*(1-age)*Math.min(1,phase*5))+')');
            mist.addColorStop(1,'transparent');c.fillStyle=mist;c.fillRect(px-w,py-w,w*2,w*2);
          }
          c.restore();
        }
        c.restore();
      }
    }
    if(s.nova){
      const radius=s.novaRadius*cell;
      const progress=time/s.v.mistSeconds;
      if(progress<1){
        const puffs=sampleMist(progress);
        const layer=frost?.nova(progress,puffs) ?? drawMistFallback(puffs);
        c.drawImage(layer,dest.x-radius,dest.y-radius,2*radius,2*radius);
      }
    }
    if(s.prison) for(const f of s.flights){
      if(time<f.release)continue;
      const t=Math.min(1,(time-f.release)/(f.hit-f.release));
      const remaining=2*cell*(1-t*t);
      const age=time-f.hit, height=s.v.size*s.footprintScale*(.82+.36*f.shape);
      const penetration=height*.065*Math.min(1,Math.max(0,age/.05));
      c.save();
      // Clip in board space so tilted crystals enter the same horizontal ground plane.
      c.beginPath();c.rect(0,0,boardSize,f.end.y);c.clip();
      c.translate(f.end.x+Math.sin(f.angle)*(remaining-penetration),f.end.y-Math.cos(f.angle)*(remaining-penetration));
      c.rotate(f.angle);c.scale(height,height);
      drawPrisonCrystal(c,f.shape,f.facet);c.restore();
      drawShardLanding(c,f,age,s.footprintScale);
    }
    {
      function badge(p, text, color, offset) {
        const point = xy(p);
        c.font = 'bold 7px "Microsoft YaHei UI",sans-serif';
        const width = c.measureText(text).width + 4;
        c.fillStyle = '#15202bed';
        c.fillRect(point.x - width / 2, point.y + offset - 6, width, 9);
        c.textAlign = 'center'; c.fillStyle = color;
        c.fillText(text, point.x, point.y + offset + 1);
        c.textAlign = 'start';
      }
      if(s.prison){
        const landed=s.flights.filter(f=>time>=f.hit),last=landed.at(-1);
        if(last)badge(s.chosen,'第 '+landed.length+' 根 −'+last.damage+' / 累计 '+landed.reduce((n,f)=>n+f.damage,0)+(landed.some(f=>f.freeze)?' · 冰冻':''),'#d3efff',-19);
      }
      if (s.nova) {
        for (const p of enemies.filter(p=>s.flights.some(f=>!dist(f.p,p)&&time>=f.hit))) badge(p, '减速 −' + (s.r.slow + (bought('ZERO') ? s.r.slowPlus : 0)), '#b6e8ff', 16);
      }
      const receivers = s.ward ? friend.filter(s.area) : spell === pass || !spell.basic && has('MORGAN-BARRIER') ? [source] : [];
      for (const p of time >= s.hit ? receivers : []) {
        const pos = xy(p);
        const contact=s.wave?.contacts.find(item=>item.p===p);
        const wardApplied=contact && time>=contact.at;
        const all = wardApplied && bought('AEGIS') ? s.r.shield + s.r.shieldPlus : 0;
        const magic = (wardApplied && !bought('AEGIS') ? s.r.shield : 0) +
          (p === source && (spell === pass || has('MORGAN-BARRIER')) ? s.barrier : 0);
        const total = all + magic;
        if (total) {
          // CrownUnit.prefab places the shield last in its bottom-aligned status list.
          const top=pos.y+22.5-2, left=pos.x-16;
          const magicWidth=30*magic/total;
          c.fillStyle='#305c7a'; c.fillRect(left,top,32,2);
          c.fillStyle='#499de8'; c.fillRect(left+1,top+.5,magicWidth,1);
          c.fillStyle='#efbf40'; c.fillRect(left+1+magicWidth,top+.5,30-magicWidth,1);
        }
        if(!total && !wardApplied)continue;
        const healing = wardApplied && bought('SLEEP') && $('territory').checked;
        badge(p, '盾 ' + total + (healing ? '　治疗 +' + s.r.heal : ''), '#d6edff', 16);
      }
    }
  }
  $('clock').textContent=time.toFixed(2)+' / '+s.end.toFixed(2)+' s';$('time').value=time;$('play').textContent=running?'暂停':'播放';
}
const voices=new Map(Object.entries(data.hitSounds).map(([kind,url])=>[kind,[new Audio(url)]]));
function silenceHits(){
  for(const pool of voices.values())for(const voice of pool)voice.pause();
}
function hitSound(id){
  const kind=spell.basic && id===spell.id?'Crown_ElementalHit_FrostLight':selectedSound(id);
  const pool=voices.get(kind);
  let voice=pool.find(a=>a.paused || a.ended);
  if(!voice){voice=new Audio(data.hitSounds[kind]);pool.push(voice);}
  voice.currentTime=0;voice.volume=.75;
  voice.play().catch(err=>{if(err.name!=='AbortError')$('status').textContent='受击音效播放失败：'+err.message;});
}
function soundBetween(s,from,to){
  if(s.reason)return;
  if(s.nova && from<0 && to>=0)hitSound(spell.id);
  if((spell.basic || s.ward) && from<s.hit && to>=s.hit)hitSound(spell.id);
  if(s.prison)for(const f of s.flights)if(from<f.hit && f.hit<=to)hitSound(spell.id);
}
function stop(){silenceHits();running=false;time=0;}
function tick(now){
  if(running){
    const s=scene(), before=time;
    time=Math.min(s.end,time+Math.min((now-previous)/1000,.1));
    soundBetween(s,before,time);
    if(time>=s.end){
      running=$('loop').checked;
      if(running){newCast();time=0;soundBetween(scene(),-1,0);}
    }
    draw();
  }
  previous=now;requestAnimationFrame(tick);
}
function setTarget(x,y){if(!scene().attack)return;Object.assign(target,{x:Math.max(0,Math.min(side-1,x)),y:Math.max(0,Math.min(side-1,y))});stop();update();}
$('stage').onclick=e=>{const r=$('stage').getBoundingClientRect(),scale=Math.min(r.width/boardSize,r.height/boardSize),x=(e.clientX-r.left-(r.width-boardSize*scale)/2)/scale,y=(e.clientY-r.top-(r.height-boardSize*scale)/2)/scale;if(x>=0&&x<boardSize&&y>=0&&y<boardSize)setTarget(Math.floor(x/cell),Math.floor(y/cell));};
$('stage').onkeydown=e=>{const v={ArrowLeft:[-1,0],ArrowRight:[1,0],ArrowUp:[0,-1],ArrowDown:[0,1]}[e.key];if(v){e.preventDefault();setTarget(target.x+v[0],target.y+v[1]);}};
$('play').onclick=()=>{
  if(time>=scene().end){time=0;newCast();}
  running=!running;
  if(!running)silenceHits();else if(time===0)soundBetween(scene(),-1,0);
  draw();
};
$('restart').onclick=()=>{silenceHits();newCast();time=0;running=true;soundBetween(scene(),-1,0);draw();};
$('step').onclick=()=>{
  running=false;const s=scene(),before=time;
  time=Math.min(s.end,time+.05);soundBetween(s,before===0?-1:before,time);draw();
};
$('time').oninput=e=>{silenceHits();running=false;time=Number(e.target.value);draw();};
for(const id of ['rules','visual'])$(id).onclick=()=>{tab=id;update();};
for(const id of ['territory','kind'])$(id).onchange=()=>{stop();update();};
$('reset').onclick=()=>{delete preset.values[group()];if(tab==='visual' && preset.audio)delete preset.audio[spell.id];persist();stop();update();$('status').textContent='本页已恢复项目默认值';};
$('save').onclick=()=>{const url=URL.createObjectURL(new Blob([JSON.stringify(preset,null,2)],{type:'application/json'})),a=document.createElement('a');a.href=url;a.download='anna-skills.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);};
$('load').onclick=()=>$('file').click();$('file').onchange=async e=>{try{const file=e.target.files[0];if(!file)return;preset=validate(JSON.parse(await file.text()));persist();stop();update();$('status').textContent='已导入索菲亚预设';}catch(err){$('status').textContent='导入失败：'+err.message;}finally{e.target.value='';}};
try { frost=createFrostLayer(data.reaction,draw); } catch (err) { console.warn('冰霜材质不可用',err); }
if (!frost) $('status').textContent='WebGL 2 不可用，当前显示冰霜备用帧。';
$('portrait').src=data.portrait;$('fields').onsubmit=e=>e.preventDefault();update();requestAnimationFrame(tick);
