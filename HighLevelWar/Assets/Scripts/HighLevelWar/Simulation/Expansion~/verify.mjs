import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';

const root = fileURLToPath(new URL('../../../../../', import.meta.url));
const out = path.resolve(process.argv[2]);
const read = name => fs.readFileSync(path.join(out,name),'utf8');
const {first,total,manifest,matchup} = JSON.parse(read('batch.json'));
const crown=path.join(root,'Assets/Resources/Crown');
function csv(name){
    const [header,...lines]=fs.readFileSync(path.join(crown,'Data',name+'CsvData.csv'),'utf8')
        .trim().split(/\r?\n/).filter(l=>l && !l.startsWith('//'));
    const keys=header.split(',');
    return lines.map(l=>{
        const values=l.split(/,(?=(?:[^"]*"[^"]*")*[^"]*$)/);
        return Object.fromEntries(keys.map((key,i)=>[key,values[i]?.replace(/^"|"$/g,'').replaceAll('""','"')]));
    });
}
const roster=JSON.parse(fs.readFileSync(path.join(crown,'AI/shared/CrownAi_expansion.json'),'utf8'));
const classes=[new Map(roster.Units.map(u=>[u.UnitId,u.Class])),
    new Map([...roster.Melee.map(id=>[id,'M']),...roster.Ranged.map(id=>[id,'R'])])];
const units=new Map(csv('CrownUnit').filter(u=>+u.IsSummon===0 && !/Hero|Summon/.test(u.Tags)).map(u=>[u.Id,u]));
const mythic=new Set(csv('CrownMythicRitual').map(r=>r.UnitId));
const heals=new Set(csv('CrownAttack').filter(a=>a.DamageType==='Healing' && !+a.SkillOnly).map(a=>a.Id));
const healer=id=>units.get(id).AttackIds.split(';').some(a=>heals.has(a));
const factions=new Map(csv('CrownFaction').map(f=>[f.Id,new Set(f.UnitIds.split(';'))]));
for(const id of mythic) factions.get('Northern').add(id);
const skillRows=csv('CrownSkill');
const tradeSkills=new Set(skillRows.filter(s=>s.PassiveBlackboard.includes('EffectTask,string,CrownRecruitmentPriceSource')).map(s=>s.Id));
const trades=new Set([...units.values()].filter(u=>factions.get('Werewolf').has(u.Id) &&
    u.SkillIds.split(';').some(id=>tradeSkills.has(id))).map(u=>u.Id));
assert.deepEqual(trades,new Set(['Werewolf_Blacksmith','Werewolf_MarketVendor','Werewolf_Cook','Werewolf_Innkeeper']));
const allyHeals=new Set(skillRows.filter(s=>s.SkillType==='Heal' && s.Activation!=='Passive' &&
    (!s.CastMode || s.CastMode==='Default')).map(s=>s.Id));
const techs=csv('CrownTechnology').filter(t=>!+t.Placeholder);
const nobility=techs.find(t=>t.Id==='northern-military-nobility').TaskBlackboard;
const reducedWages=new Set(nobility.match(/AnyUnitIds,String,([^;]+)/)[1].split('|'));
const wageMultiplier=Number(nobility.match(/Multiplier,Double,([^;]+)/)[1]);
const moon=csv('CrownFactionSkill').find(skill=>skill.Id==='full-moon');
const moonInterval=Math.max(+moon.Duration,+moon.Cooldown);
assert(Number.isSafeInteger(moonInterval) && moonInterval>0);
const tech=Object.fromEntries([...factions.keys()].map(id=>[id,techs.filter(t=>t.Factions.split(';').includes(id)).map(t=>t.Id).sort()]));
assert.equal(classes[1].size,13);
assert.equal(classes[0].size,roster.Units.length);
assert.deepEqual(new Set(units.keys()),new Set(classes[0].keys()));
for(const [id,tag] of classes[1])assert.equal(classes[0].get(id),tag,id);
assert.equal(manifest.target,'CrownExpansion');
// Match CrownPointPlayerBuild.HashTree (including the final newline and uppercase per-file hash).
function fingerprint(directory,include){
    const files=fs.readdirSync(path.join(root,directory),{recursive:true,withFileTypes:true})
        .filter(entry=>entry.isFile())
        .map(entry=>path.relative(root,path.join(entry.parentPath,entry.name)).replaceAll('\\','/'))
        .filter(include).sort();
    const result=createHash('sha256');
    for(const file of files){
        const hash=createHash('sha256').update(fs.readFileSync(path.join(root,file))).digest('hex');
        result.update(file+'\t'+hash.toUpperCase()+'\n');
    }
    return result.digest('hex');
}
assert.equal(fingerprint('Assets/Scripts',f=>f.endsWith('.cs') && !f.includes('/Editor/') && !f.includes('~/')),manifest.sourcesSha256);
assert.equal(fingerprint('Assets/Resources/Crown',f=>/\/(Data|AI|Task)\//.test(f) &&
    /\.(asset|csv|json)$/.test(f) && !f.endsWith('.editor.json')),manifest.dataSha256);
const digest=createHash('sha256');
const stats={}, skills=[{},{}], deployments={}, deploymentsBySide=[{},{}], reasons={}, costs=[0,0];
const mythicCounts={}, categories={}, turnCounts=[];
const ritualFood={}, mythicArmor={}, recruitment={}, byFaction=[{},{}], healerCounts=[{},{}];
const inc=(map,k,n=1)=>map[k]=(map[k]??0)+n;
assert.equal(fs.readdirSync(out).filter(x=>/^match-.*json$/.test(x)).length,total);
for(let i=first;i<first+total;i++){
    const raw=read(`match-${i}.json`);
    digest.update(raw+'\n');
    const m=JSON.parse(raw);
    assert.equal(m.Seed,i);
    assert.equal(m.size,21);
    assert.equal(m.Budget,8500);
    assert.deepEqual(m.budgets,m.factions.map(f=>f==='DesertNomads'?8000:8500));
    assert.equal(m.first,i%2);
    assert.equal(m.factions.length,2);
    if(matchup)assert.deepEqual(m.factions,matchup);
    assert.equal(m.technologies.length,2);
    assert.equal(m.recruitment.length,2);
    const northern=m.factions.includes('Northern');
    assert.deepEqual(new Set(Object.keys(m.ritualFood)),northern?mythic:new Set());
    assert.deepEqual(new Set(Object.keys(m.mythicArmor)),northern?mythic:new Set());
    if(northern)for(const id of mythic){
        assert.equal(m.ritualFood[id],+units.get(id).Food,'unmodified ritual food before field pricing');
        assert(Number.isInteger(m.mythicArmor[id]) && m.mythicArmor[id]>=0);
        ritualFood[id]??=m.ritualFood[id];
        mythicArmor[id]??=m.mythicArmor[id];
        assert.equal(m.mythicArmor[id],mythicArmor[id]);
    }
    assert(['MRF','MMR','MRR','MF','RF'].includes(m.template));
    assert(m.actions>0 && [0,1,-2].includes(m.winner));
    assert([0,1].includes(m.LowSide) && typeof m.Vertical==='boolean');
    turnCounts.push(m.turns);
    assert(m.winner<0?['round_limit','empty'].includes(m.reason):m.reason==='uncontested_opponent_turns');
    assert(Number.isInteger(m.survivors) && m.survivors>=0);
    if(m.reason==='empty')assert.equal(m.survivors,0);
    // A round limit can stop the loop just after the next side's turn was opened.
    const expectedMoon=[];
    for(const p of [0,1]){
        const played=Math.floor((m.turns+Number(p===m.first))/2);
        const opened=played+Number(m.winner<0 && p===(m.first+m.turns)%2);
        assert.equal(m.ownTurns[p],opened,`turns ${i} ${p}`);
        assert.equal(m.initialGold[p],m.factions[p]==='Northern'?1000:m.factions[p]==='DesertNomads'?300:0,`initial gold ${i} ${p}`);
        if(m.factions[p]==='DesertNomads'){
            const spent=skillRows.reduce((sum,skill)=>sum+(m.casts[p][skill.Id]??0)*Number(skill.GoldCost||0),0);
            assert.equal(m.remainingGold[p],m.initialGold[p]-spent,'desert gold balance');
            assert(m.remainingGold[p]>=0);
        }
        if(m.factions[p]==='Werewolf')
            for(let turn=3;turn<=played;turn+=moonInterval)expectedMoon.push(turn);
    }
    assert.deepEqual(m.moonTurns,expectedMoon,`moon timing ${i}`);
    const castCount=id=>m.casts.reduce((n,tally)=>n+(tally[id]??0),0);
    assert.equal(castCount('full-moon'),expectedMoon.length);
    assert(Number.isInteger(m.huntRefreshes) && m.huntRefreshes>=0 && m.huntRefreshes<=castCount('empire-hunt'));
    for(const count of [m.huntFollowUps,m.huntRearAttacks,m.huntDoubleKills])
        assert(Number.isInteger(count) && count>=0 && count<=m.huntRefreshes);
    assert(m.huntRearAttacks<=m.huntFollowUps && m.huntDoubleKills<=m.huntFollowUps);
    assert(m.terrain.every(t=>Number.isInteger(t.cell) && t.cell>=0 && t.cell<441 && ['Forest','Mountain'].includes(t.kind)));
    assert.equal(new Set(m.terrain.map(t=>t.cell)).size,m.terrain.length);
    const taken=new Set(m.terrain.filter(t=>t.kind==='Mountain').map(t=>t.cell));
    assert.equal(taken.size,30);
    assert(!taken.has(220));
    const connected=new Set([220]);
    for(const cell of connected){
        for(const n of [cell-21,cell+21,cell-1,cell+1]){
            if(n>=0 && n<441 && Math.abs(n%21-cell%21)<=1 && !taken.has(n))connected.add(n);
        }
    }
    const trees=m.terrain.filter(t=>t.kind==='Forest').length;
    assert.equal(trees,120);
    for(const p of [0,1]){
        const recipe=m.template;
        assert.equal(m.positions[p].length,m.armies[p].length);
        assert(m.armies[p].filter(id=>mythic.has(id)).length<=1);
        const faction=m.factions[p];
        if(faction==='Werewolf')assert(m.armies[p].filter(id=>trades.has(id)).length<=2,`trade cap ${i} ${p}`);
        assert(factions.has(faction));
        assert.deepEqual([...m.technologies[p]].sort(),tech[faction],`technology mismatch ${i} ${p}`);
        const sideClasses=classes[matchup?0:p];
        const pool=new Set([...sideClasses.keys()].filter(id=>factions.get(faction).has(id)));
        const prices=m.recruitment[p];
        assert.deepEqual(new Set(Object.keys(prices)),pool);
        const cached=recruitment[faction]??={};
        for(const [id,quote] of Object.entries(prices)){
            const {Food,Gold,Tribute,ProductionCount,Supply,Value}=quote;
            assert([Food,Gold,Tribute].every(v=>Number.isSafeInteger(v)&&v>=0));
            assert(Number.isSafeInteger(ProductionCount)&&ProductionCount>0);
            assert.equal(Tribute,mythic.has(id)?0:Number(units.get(id).Tribute||0));
            assert(Number.isSafeInteger(Supply)&&Supply>=0);
            assert(Value>0);
            const resources=mythic.has(id)?Math.ceil(Food*11/10):Math.ceil((Food+2*(Gold+Tribute))/ProductionCount);
            const wage=faction==='Northern'?Math.ceil(Number(units.get(id).GoldUpkeep||0)*(reducedWages.has(id)?wageMultiplier:1)):0;
            assert.equal(quote.GoldUpkeep,wage,id);
            assert.equal(Value,resources+80*Supply+wage*6*2,id);
            if(mythic.has(id))assert.deepEqual([Food,Gold,Tribute,ProductionCount],[m.ritualFood[id],0,0,1],id);
            cached[id]??=quote;
            assert.deepEqual(quote,cached[id],`inconsistent price for ${faction} / ${id}`);
        }
        let support=[...pool].filter(healer);
        if(!support.length)support=[...pool].filter(id=>units.get(id).SkillIds.split(';').some(x=>allyHeals.has(x)));
        const group=m.armies[p].filter(id=>!support.includes(id)).map(id=>sideClasses.get(id));
        const count=m.armies[p].length-group.length;
        assert.equal(count,support.length?2:0,'reserved healers');
        inc(healerCounts[p],count);
        const record=byFaction[p][faction]??={games:0,wins:0,draws:0};
        record.games++;record.wins+=Number(m.winner===p);record.draws+=Number(m.winner<0);
        assert(group.length>0);
        for(const tag of 'MRF'){
            const expected=[...recipe].reduce((sum,slot)=>sum+
                (!matchup && p===1 && slot==='F' ? (tag==='F'?0:0.5) : Number(slot===tag)),0);
            assert.equal(group.filter(c=>c===tag).length*recipe.length,expected*group.length);
        }
        let spent=0;
        for(const [j,id] of m.armies[p].entries()){
            const u=units.get(id);
            assert(u && pool.has(id),`illegal roster ${i} ${p} ${faction} ${id}`);
            if(+u.Unique) assert.equal(m.armies[p].indexOf(id),j);
            spent+=prices[id].Value;
            inc(deployments,id);
            inc(deploymentsBySide[p],id);
            if(mythic.has(id))inc(mythicCounts,id);
            if(p===0)inc(categories,classes[0].get(id));
            const anchor=m.positions[p][j];
            for(let y=0;y<u.FootprintHeight;y++)for(let x=0;x<u.FootprintWidth;x++){
                const col=anchor%21+x,row=Math.floor(anchor/21)-y,cell=row*21+col;
                assert(col>=0 && col<21 && row>=0 && row<21 && !taken.has(cell) && connected.has(cell));
                taken.add(cell);
                const axis=m.Vertical?row:col;
                assert(p===m.LowSide?axis<3:axis>=18);
            }
        }
        assert.equal(m.InitialValues[p],spent);
        assert(spent>=m.budgets[p]-50 && spent<=m.budgets[p]);
        costs[p]+=spent;
        for(const [id,n] of Object.entries(m.casts[p]))inc(skills[p],id,n);
    }
    inc(reasons,m.reason);
    for(const key of ['all',m.template,m.first===0?'first':'second',m.Vertical?'vertical':'horizontal']){
        const stat=stats[key]??={games:0,wins:0,losses:0,draws:0};
        stat.games++;
        stat[m.winner===0?'wins':m.winner===1?'losses':'draws']++;
        stat.winRate=stat.wins/stat.games;
    }
}
if(total===1000 && !matchup){
    for(const side of deploymentsBySide)assert([...classes[1].keys()].every(id=>side[id]>0));
    assert.equal(Object.keys(stats).length,10);
    assert.equal(stats.first.games,500);
    assert.deepEqual(new Set(Object.keys(mythicCounts)),mythic);
    assert(Object.keys(skills[0]).length>0);
}
const summary={first,total,manifest,matchup,sha256:digest.digest('hex'),tech,stats,reasons,
    meanSpend:costs.map(c=>c/total),recruitment,ritualFood,mythicArmor,mythicCounts,categories,byFaction,healerCounts,
    meanTurns:turnCounts.reduce((a,b)=>a+b,0)/total,skills,deployments,deploymentsBySide};
fs.writeFileSync(path.join(out,'summary.json'),JSON.stringify(summary,null,2)+'\n');
console.table(stats);
console.log('Units deployed',Object.keys(deployments).length,'Skills',skills);
