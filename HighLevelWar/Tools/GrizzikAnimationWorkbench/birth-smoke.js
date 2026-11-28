'use strict';

const BirthSmoke = (() => {
  const duration = 1.28;
  const revealStart = 0.4;
  const revealEnd = 0.56;
  const ground = -0.72;
  let renderer;
  const fragment = `
    precision mediump float;
    varying vec2 uv;
    uniform float phase;

    float hash(vec2 p) {
      return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
    }
    float noise(vec2 p) {
      vec2 i = floor(p), f = fract(p);
      f = f*f*(3.0-2.0*f);
      return mix(mix(hash(i), hash(i+vec2(1.,0.)), f.x),
        mix(hash(i+vec2(0.,1.)), hash(i+1.), f.x), f.y);
    }
    vec4 puff(float x, vec2 travel, vec2 shape, float delay, float lifetime, float seed) {
      float t = clamp((phase-delay)/lifetime, 0.0, 1.0);
      float life = smoothstep(0.0, .17, t) * (1.0-smoothstep(.40, 1.0, t));
      vec2 origin = vec2(x, ${ground} + shape.y*.48);
      vec2 center = origin + travel * (1.0-pow(1.0-t, 1.6));
      vec2 p = (uv-center) / (shape*mix(.53, 1.0, smoothstep(0.0, .68, t)));
      vec2 q = 2.4*p + vec2(seed, -t*1.25);
      float grain = .61*noise(q) + .26*noise(q*2.13) + .13*noise(q*4.18);
      float cloud = smoothstep(-.16, .35, 1.0-length(p) + (grain-.52)*.72);
      float alpha = cloud * mix(.74, .97, grain) * life;
      vec3 color = mix(vec3(.30,.35,.37), vec3(.68,.72,.71),
        smoothstep(.16, .82, grain + .10*p.y));
      return vec4(color*alpha, alpha);
    }
    vec4 over(vec4 front, vec4 back) { return front + back*(1.0-front.a); }
    void main() {
      vec4 smoke = puff(-.35,vec2(-.22,.56),vec2(.34,.39),.00,.82,1.5);
      smoke = over(puff(.32,vec2(.22,.60),vec2(.35,.40),.02,.81,7.1), smoke);
      smoke = over(puff(-.03,vec2(-.20,.81),vec2(.37,.38),.09,.88,12.7), smoke);
      smoke = over(puff(.20,vec2(.29,.76),vec2(.35,.37),.16,.82,19.3), smoke);
      smoke = over(puff(-.12,vec2(.11,.40),vec2(.39,.31),.11,.70,25.4), smoke);
      smoke = over(puff(.10,vec2(-.09,.58),vec2(.28,.32),.22,.78,31.8), smoke);
      gl_FragColor = smoke * smoothstep(${ground}, ${ground + 0.06}, uv.y);
    }
  `;

  function paint(ctx, x, y, width, height, seconds) {
    if (seconds < 0 || seconds >= duration) return true;
    if (renderer === undefined) {
      const shader = EffectShader.create(fragment);
      renderer = shader && { ...shader, phase: shader.uniform('phase') };
    }
    if (!renderer) return false;
    const { gl, canvas, phase } = renderer;
    gl.uniform1f(phase, seconds / duration);
    gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    ctx.drawImage(canvas, x - width / 2, y - height * (1 - ground) / 2, width, height);
    return true;
  }

  function unitOpacity(seconds) {
    const t = Math.max(0, Math.min(1, (seconds - revealStart) / (revealEnd - revealStart)));
    return t * t * (3 - 2 * t);
  }

  return { duration, revealStart, unitOpacity, paint };
})();
