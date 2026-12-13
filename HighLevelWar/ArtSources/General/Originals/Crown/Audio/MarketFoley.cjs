// Deterministic mono Foley, 48 kHz PCM. Run with node from the project root.
const fs=require('node:fs');
const rate=48000,pi=Math.PI*2;
let seed=6823;
function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;}
function sound(name,duration,design){
  const data=new Float64Array(Math.ceil(duration*rate));
  function strike(at,level,decay,hz,sweep=0,noise=0){
    let filtered=0;
    for(let i=Math.round(rate*at),j=0;i<data.length;i++,j++){
      const t=j/rate;
      filtered+=(rand()*2-1-filtered)*noise;
      let tone=noise?filtered:Math.sin(pi*(hz*t+sweep*.026*(1-Math.exp(-t/.026))));
      data[i]+=level*tone*Math.min(1,j/18)*Math.exp(-t/decay);
    }
  }
  design(strike);
  const out=Buffer.alloc(44+data.length*2);
  out.write('RIFF');out.writeUInt32LE(out.length-8,4);out.write('WAVEfmt ',8);
  out.writeUInt32LE(16,16);out.writeUInt16LE(1,20);out.writeUInt16LE(1,22);
  out.writeUInt32LE(rate,24);out.writeUInt32LE(rate*2,28);out.writeUInt16LE(2,32);
  out.writeUInt16LE(16,34);out.write('data',36);out.writeUInt32LE(data.length*2,40);
  const peak=data.reduce((v,x)=>Math.max(v,Math.abs(x)),0);
  data.forEach((x,i)=>out.writeInt16LE(30000*Math.tanh(1.68*x/peak)*Math.min(1,(data.length-1-i)/900),44+2*i));
  fs.writeFileSync('Assets/Resources/Crown/Audio/Crown_Market_'+name+'.wav',out);
}
sound('StallDrop',.54,s=>{
  s(0,.98,.104,54,90);s(.003,.67,.065,94,40);s(.01,2.1,.079,0,0,.078);
  for(const [t,a] of [[0,1],[.026,.65],[.117,.34],[.165,.15]]){
    s(t,a,.018,0,0,.75);s(t,.68*a,.056,168,38);s(t,.44*a,.03,350,40);
    s(t,.27*a,.032,626);s(t,.22*a,.016,927);
  }
  for(let i=0;i<9;i++)s(.045+rand()*.158,.065,.056,1530+rand()*1620);
});
sound('Glass',.83,s=>{
  s(0,.82,.019,0,0,1);s(0,.42,.041,268,260);s(.012,.87,.09,0,0,.23);
  for(const [f,a] of [[1144,.27],[1903,.31],[3140,.16],[4285,.15],[6551,.09]])s(0,a,.046,f);
  for(let i=0;i<42;i++){
    const t=.015+.43*rand()**2,f=1170+rand()*5100,a=(.06+rand()*.09)*Math.exp(-3*t);
    s(t,a,.022+rand()*.046,f);s(t,a*.44,.025,1.49*f);s(t,a,.012,0,0,1);
    s(t+.046+rand()*.075,.49*a,.026,f);
  }
  for(let i=0;i<23;i++)s(.05+rand()*.31,.058,.024,390+rand()*756,-280);
});