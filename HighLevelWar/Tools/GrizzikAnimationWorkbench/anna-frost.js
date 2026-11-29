'use strict';
// Deterministic emission lets the preview seek directly to any instant.
const mistCount = 26;
const mistPuffs = new Float32Array(mistCount * 4);
const mistSeeds = Array.from({length:mistCount}, (_,i) => ({
  angle: i*2.39996 + .25*Math.sin(i*3.8),
  birth: (i%7)*.032-.035,
  speed: 1.35+.50*(.5+.5*Math.sin(i*13.7)),
  bend: .38*Math.sin(i*7.13),
  width: .18+.10*(.5+.5*Math.sin(i*11.3))
}));
function sampleMist(progress) {
  for(let i=0;i<mistCount;i++){
    const puff=mistSeeds[i], age=Math.max(0,progress-puff.birth);
    const distance=puff.speed*age/(1+.22*age);
    const angle=puff.angle+puff.bend*Math.sin(age*4.8);
    const j=i*4;
    mistPuffs[j]=Math.cos(angle)*distance;
    mistPuffs[j+1]=Math.sin(angle)*distance;
    mistPuffs[j+2]=puff.width*(.72+.28*Math.min(1,age*4));
    mistPuffs[j+3]=Math.min(1,age*18)*Math.max(0,Math.min(1,(1.10-distance)/.40));
  }
  return mistPuffs;
}
const mistFallback = document.createElement('canvas');
mistFallback.width=mistFallback.height=320;
function drawMistFallback(puffs) {
  const c=mistFallback.getContext('2d'), half=mistFallback.width/2;
  c.setTransform(half,0,0,-half,half,half);
  c.clearRect(-1,-1,2,2);
  for(let i=0;i<puffs.length;i+=4){
    const x=puffs[i],y=puffs[i+1],r=puffs[i+2];
    if(!puffs[i+3])continue;
    const g=c.createRadialGradient(x,y,0,x,y,r);
    g.addColorStop(0,'rgba(202,236,251,.65)');g.addColorStop(1,'rgba(169,215,238,0)');
    c.globalAlpha=puffs[i+3];c.fillStyle=g;c.fillRect(x-r,y-r,2*r,2*r);
  }
  const edge=c.createRadialGradient(0,0,.74,0,0,1);
  edge.addColorStop(0,'white');edge.addColorStop(1,'transparent');
  c.globalAlpha=1;c.globalCompositeOperation='destination-in';
  c.fillStyle=edge;c.fillRect(-1,-1,2,2);c.globalCompositeOperation='source-over';
  return mistFallback;
}
// The same material and target-frame texture as CrownUnitController.ShowElementalHit.
function createFrostLayer(config, redraw) {
  const surface = document.createElement('canvas');
  surface.width = surface.height = 320;
  const gl = surface.getContext('webgl2', { alpha: true, premultipliedAlpha: true, preserveDrawingBuffer: true });
  if (!gl) return null;
  function program(source) {
    const p = gl.createProgram();
    for (const [type, code] of [[gl.VERTEX_SHADER,source.vertex],[gl.FRAGMENT_SHADER,source.shader]]) {
      const shader = gl.createShader(type);
      gl.shaderSource(shader, code); gl.compileShader(shader);
      if (!gl.getShaderParameter(shader,gl.COMPILE_STATUS)) throw Error(gl.getShaderInfoLog(shader));
      gl.attachShader(p,shader); gl.deleteShader(shader);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p,gl.LINK_STATUS)) throw Error(gl.getProgramInfoLog(p));
    return p;
  }
  const programs = [program(config.shader), program(config.frozenShader)];
  const novaProgram = program({
    vertex: `#version 300 es
      out vec2 position;
      void main() {
        position = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0 - 1.0;
        gl_Position = vec4(position, 0.0, 1.0);
      }`,
    shader: `#version 300 es
      precision highp float;
      in vec2 position;
      uniform float progress;
      uniform vec4 puffs[${mistCount}];
      out vec4 color;
      float hash(vec2 p) {
        return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);
      }
      float noise(vec2 p) {
        vec2 i=floor(p), f=fract(p);
        f=f*f*(3.0-2.0*f);
        return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),
                   mix(hash(i+vec2(0,1)),hash(i+vec2(1)),f.x),f.y);
      }
      void main() {
        float mass=0.0;
        for(int i=0;i<${mistCount};i++){
          vec4 puff=puffs[i];
          vec2 local=(position-puff.xy)/puff.z;
          if(puff.w<=0.0 || dot(local,local)>1.44)continue;
          float seed=float(i)*3.73;
          // Roll the density inside each drifting puff around its own curl.
          float spin=(.6+progress*2.3)*(1.0-smoothstep(0.0,1.2,length(local)))*sin(seed+.9);
          vec2 uv=mat2(cos(spin),sin(spin),-sin(spin),cos(spin))*local;
          vec2 drift=vec2(seed+.53*progress,seed*.41-.87*progress);
          float billow=noise(uv*2.3+drift);
          float lace=noise(uv*5.7+drift+billow);
          float envelope=1.0-smoothstep(.16,1.05,length(local)+(.5-billow)*.48);
          mass+=puff.w*envelope*(.25+.92*billow+.34*lace);
        }
        float boundary=length(position)+.075*(noise(position*9.0+progress)-.5);
        float edge=1.0-smoothstep(.74,.99,boundary);
        float alpha=(1.0-exp(-1.45*mass))*edge*(1.0-smoothstep(.9,1.0,progress));
        vec3 tint=mix(vec3(.48,.73,.84),vec3(.91,.98,1.0),1.0-exp(-1.7*mass));
        color = vec4(tint*alpha,alpha);
      }`
  });
  const staffProgram=program({vertex:`#version 300 es
    out vec2 pos;void main(){pos=vec2(gl_VertexID&1,gl_VertexID>>1)*2.-1.;gl_Position=vec4(pos,0,1);}`,
    shader:`#version 300 es
    precision highp float;in vec2 pos;uniform float phase;out vec4 color;
    void main(){
      float r=length(pos),pulse=.82+.18*sin(phase*18.);
      float a=(1.25*exp(-3.5*r)+.85*exp(-16.*r))*pulse*(1.-smoothstep(.68,1.,r))*(1.-smoothstep(.82,1.,phase));
      a=clamp(a,0.,1.);color=vec4(mix(vec3(.08,.48,1.),vec3(.91,.99,1.),exp(-5.*r))*a,a);
    }`});
  const mistShotProgram=program({vertex:`#version 300 es
    out vec2 pos;void main(){pos=vec2(gl_VertexID&1,gl_VertexID>>1)*2.-1.;gl_Position=vec4(pos,0,1);}`,
    shader:`#version 300 es
    precision highp float;in vec2 pos;uniform vec2 flight;out vec4 color;
    float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
    float noise(vec2 p){
      vec2 i=floor(p), f=fract(p);f=f*f*(3.-2.*f);
      return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+1.),f.x),f.y);
    }
    void main(){
      vec2 p=pos-vec2(.44,0.);
      vec2 flow=p*vec2(11.,21.)+vec2(flight.x*4.,-flight.x*1.4);
      float billow=noise(flow), lace=noise(flow*2.25+billow);
      float back=max(0.,-p.x), along=back/max(.001,flight.y*2.);
      float eddy=(billow-.5)*.083+.024*sin(13.*p.x+flight.x*6.);
      vec2 head=vec2((p.x+.02)/.155,(p.y-eddy)/.066);
      float tuft=exp(-dot(head,head));
      float fade=(1.-smoothstep(.12,1.,along))*smoothstep(0.,.09,back);
      float width=.045+.046*min(along,1.);
      float wake=0.;
      for(int i=0;i<3;i++){
        float k=float(i);
        float curl=eddy+(.016+.042*min(along,1.))*sin(10.*p.x+k*2.1+flight.x*5.);
        float strand=(p.y-curl)/width;
        wake+=exp(-strand*strand)*fade*.32;
      }
      float density=(tuft*1.32+wake)*(.32+.91*billow+.47*lace);
      float alpha=1.-exp(-1.8*density);
      vec3 tint=mix(vec3(.40,.76,.92),vec3(.88,.97,1.),clamp(density*.9,0.,1.));
      color=vec4(tint*alpha,alpha);
    }`});
  const flightUniform=gl.getUniformLocation(mistShotProgram,'flight');
  function mistShot(progress,tail){
    gl.useProgram(mistShotProgram);gl.uniform2f(flightUniform,progress,tail);
    gl.drawArrays(gl.TRIANGLE_STRIP,0,4);return surface;
  }
  const wardProgram=program({vertex:`#version 300 es
    out vec2 pos;void main(){pos=vec2(gl_VertexID&1,gl_VertexID>>1)*2.-1.;gl_Position=vec4(pos,0,1);}`,
    shader:`#version 300 es
    precision highp float;in vec2 pos;uniform float phase;out vec4 color;
    void main(){
      float radius=length(pos), angle=atan(pos.y,pos.x);
      float front=.018+.84*phase;
      float ridge=sin(11.*angle+phase*3.)*.55+sin(23.*angle-phase*4.)*.28+sin(37.*angle)*.17;
      float delta=radius-front-.007*ridge*phase;
      if(delta<-.15 || delta>.28){color=vec4(0.);return;}
      float width=mix(.009,.042,smoothstep(0.,.24,phase));
      float across=delta/width;
      float band=exp(-across*across);
      float lip=exp(-abs(delta-.28*width)*115.);
      float fog=0.;
      // Successive wisps detach from the moving crest and outrun it before evaporating.
      for(int j=0;j<32;j++){
        float k=float(j), age=fract(phase*2.8+k*.618);
        float a=k*2.39996+.07*sin(k*3.13+age*2.);
        float spread=front+age*(.095+.035*sin(k*7.1));
        vec2 dir=vec2(cos(a),sin(a)), offset=pos-dir*spread;
        vec2 local=vec2(dot(offset,dir),dot(offset,vec2(-dir.y,dir.x)));
        local/=vec2(.016+.034*age,.016+front*.095);
        float curl=.22*sin(local.y*3.+k+age*5.);
        local.x+=curl;
        fog+=exp(-dot(local,local))*sin(age*3.14159)*(1.-age);
      }
      fog*=smoothstep(.03,.20,phase);
      float a=clamp(.63*band+.40*lip+.85*fog,0.,1.);
      vec3 rgb=mix(vec3(.30,.68,.90),vec3(.89,.98,1.),clamp(.72*lip+.25*band+.32*fog,0.,1.));
      color=vec4(rgb*a,a);
    }`});
  const wardPhase=gl.getUniformLocation(wardProgram,'phase');
  function wardRing(phase){
    gl.useProgram(wardProgram);gl.uniform1f(wardPhase,phase);
    gl.drawArrays(gl.TRIANGLE_STRIP,0,4);return surface;
  }
  const phaseLocation=gl.getUniformLocation(staffProgram,'phase');
  function staff(phase){
    gl.useProgram(staffProgram);gl.uniform1f(phaseLocation,phase);
    gl.drawArrays(gl.TRIANGLE_STRIP,0,4);return surface;
  }
  const progressLocation = gl.getUniformLocation(novaProgram, 'progress');
  const puffsLocation = gl.getUniformLocation(novaProgram, 'puffs[0]');
  function nova(progress, puffs) {
    gl.useProgram(novaProgram);
    gl.uniform1f(progressLocation, progress);
    gl.uniform4fv(puffsLocation, puffs);
    gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    return surface;
  }
  function texture(url) {
    const tex = gl.createTexture(), im = new Image();
    im.onload = () => {
      gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);
      gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,im);
      gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR);
      for (const axis of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D,axis,gl.CLAMP_TO_EDGE);
      redraw();
    };
    im.src = url;
    return tex;
  }
  const frames = Object.fromEntries(Object.entries(config.textures).map(([key,url])=>[key,texture(url)]));
  const ice = texture(config.icicle);
  function hit(frame,kind,age,duration,seed,frozen) {
    const p = programs[Number(frozen)], loc = name => gl.getUniformLocation(p,name);
    gl.useProgram(p);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D,frames[frame.key]);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D,ice);
    gl.uniform1i(loc('_ReactionTex'),0); gl.uniform1i(loc('_Icicle'),1);
    gl.uniform4fv(loc('_ReactionRect'),frame.uv); gl.uniform4f(loc('_Reaction'),kind,age,age/duration,1);
    for(const [name,value] of Object.entries({_Flash:1,_Seed:seed,uMargin:1.6,uSpread:1,uCoat:1})) gl.uniform1f(loc(name),value);
    gl.uniform1i(loc('uDetails'),1); gl.uniform1i(loc('uSparks'),1);
    gl.clearColor(0,0,0,0); gl.clear(gl.COLOR_BUFFER_BIT); gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
    return surface;
  }
  return { hit, nova, staff, wardRing, mistShot };
}
