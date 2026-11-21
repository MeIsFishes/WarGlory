const fs=require('fs'),path=require('path'),crypto=require('crypto');
const project=path.resolve(__dirname,'../../..'),manifestPath=path.join(__dirname,'manifest.json');
const manifest=JSON.parse(fs.readFileSync(manifestPath,'utf8')),hash=b=>crypto.createHash('sha256').update(b).digest('hex');
for(const c of manifest.records){const input=fs.readFileSync(path.join(project,c.selectedInput));if(hash(input)!==c.selectedHash)throw Error('Selected input changed '+c.key);const b=Buffer.from(input);let pos=12,start=-1,size=0;while(pos+8<=b.length){const n=b.readUInt32LE(pos+4);if(b.toString('ascii',pos,pos+4)==='data'){start=pos+8;size=n;break;}pos+=8+n+n%2;}if(start<0)throw Error('Missing PCM data');
 let beforePeak=0,afterPeak=0,energy=0,maxError=0;
 for(let i=start;i<start+size;i+=2){const source=input.readInt16LE(i),target=Math.round(source*c.gain);if(target>32767||target< -32768)throw Error('Gain would clip '+c.key);b.writeInt16LE(target,i);beforePeak=Math.max(beforePeak,Math.abs(source)/32768);afterPeak=Math.max(afterPeak,Math.abs(target)/32768);energy+=(target/32768)**2;maxError=Math.max(maxError,Math.abs(target-source*c.gain));}
 const destination=path.resolve(project,c.runtime),expected=path.join(project,'Assets/Resources/Sound/RubberduckWaterSlime/ChaosOrb');if(path.dirname(destination)!==expected)throw Error('Unexpected output directory');fs.writeFileSync(destination,b);
 Object.assign(c,{outputHash:hash(b),inputPeak:beforePeak,outputPeak:afterPeak,outputRms:Math.sqrt(energy/(size/2)),maximumPcmRoundingError:maxError,volumeVerified:maxError<=.5});
 console.log(c.key+': gain='+c.gain+' peak='+afterPeak.toFixed(6)+' max-rounding-error='+maxError);
}
fs.writeFileSync(manifestPath,JSON.stringify(manifest,null,2));
