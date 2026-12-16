import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = fileURLToPath(new URL('../../../../../', import.meta.url));
const build = path.join(root, 'Builds/CrownExpansion');
const [folder, start='100000', count='1000', workers='10', pair] = process.argv.slice(2);
const matchup=pair?.split(',');
if(matchup)assert(matchup.length===2 && new Set(matchup).size===2 && matchup.every(x=>/^[A-Za-z]+$/.test(x)),
    'Use two distinct faction names, e.g. Empire,Republic');
const first = Number(start), total = Number(count), threads = Number(workers);
assert(folder && [first,total,threads].every(Number.isSafeInteger) && first >= 0 &&
    total > 0 && first+total <= 2147483648 && threads > 0, 'run.mjs output [seed count workers factionA,factionB]');
const output = path.resolve(folder);
const manifest = JSON.parse(fs.readFileSync(path.join(build,'simulation-build.json')));
assert.equal(manifest.target,'CrownExpansion');
fs.mkdirSync(output,{recursive:true});
const batch = {first,total,manifest};
if(matchup)batch.matchup=matchup;
const checkpoint = path.join(output,'batch.json');
if (fs.existsSync(checkpoint)) assert.deepEqual(JSON.parse(fs.readFileSync(checkpoint)), batch);
else {
    assert.equal(fs.readdirSync(output).length,0,'Output must be empty for a new batch');
    fs.writeFileSync(checkpoint,JSON.stringify(batch,null,2),{flag:'wx'});
}
const done = seed => fs.existsSync(path.join(output,`match-${seed}.json`));
let next=first, failed=false;
async function worker(){
    while (!failed && next < first+total) {
        if (done(next)) { next++; continue; }
        const seed=next++;
        while(next<first+total && next-seed<Math.min(20,Math.ceil(total/threads)) && !done(next)) next++;
        const length=next-seed;
        const log=path.join(output,`seeds-${seed}-${next-1}.log`);
        const args=['-batchmode','-nographics','-job-worker-count','1','-logFile',log,
            '--seed',String(seed),'--episodes',String(length),'--output',output];
        if(matchup)args.push('--matchup',pair);
        const child=spawn(path.join(build,'CrownSimulator.exe'),args,{cwd:build,windowsHide:true,stdio:'ignore'});
        const result=await new Promise((resolve,reject)=>{child.once('error',reject);child.once('exit',resolve);});
        if (result!==0 || !done(seed+length-1)){
            failed=true;
            console.error('Simulator failed',seed,result,log);
            process.exitCode=1;
        } else console.log('Completed', seed, length);
    }
}
await Promise.all(Array.from({length:Math.min(threads,total)},worker));
if(!failed) await import('./verify.mjs');
