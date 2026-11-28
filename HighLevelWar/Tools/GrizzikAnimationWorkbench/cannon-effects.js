'use strict';

const CannonEffects = (() => {
  const defaults = Object.freeze({ smokeDuration: 0.95, smokeSize: 4.70, burstDuration: 0.62, burstSize: 2.05 });
  const recoil = Object.freeze({
    'Motion.Enabled': true, 'Motion.HoldEnd': true, 'Motion.FromDistance': 0, 'Motion.ToDistance': 0.32,
    'Motion.Direction': 1, 'Motion.Delay': 0, 'Motion.Duration': 0.94, 'Motion.Ease': 4,
    'Echo.Enabled': false,
  });

  const fragment = `
    precision mediump float;
    varying vec2 uv;
    uniform float phase;
    uniform int effect;

    float hash(vec2 p) {
      vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1073, 0.0973));
      q += dot(q, q.yzx + 19.19);
      return fract((q.x + q.y) * q.z);
    }

    float noise(vec2 p) {
      vec2 cell = floor(p), f = fract(p);
      f = f * f * (3.0 - 2.0 * f);
      return mix(mix(hash(cell), hash(cell + vec2(1.0, 0.0)), f.x),
                 mix(hash(cell + vec2(0.0, 1.0)), hash(cell + vec2(1.0, 1.0)), f.x), f.y);
    }

    vec4 layer(vec3 color, float opacity) {
      float a = clamp(opacity, 0.0, 1.0);
      return vec4(color * a, a);
    }

    vec4 over(vec4 front, vec4 back) {
      return front + back * (1.0 - front.a);
    }

    vec4 muzzleSmoke(vec2 p, float t) {
      vec4 smoke = vec4(0.0);
      for (int i = 0; i < 5; i++) {
        float k = float(i);
        float age = t - k * 0.055;
        if (age < 0.0) continue;
        float outward = 1.0 - exp(-6.0 * age);
        vec2 center = vec2(0.03 + outward * (0.19 + k * 0.088),
                           outward * (0.05 + 0.057 * k) + age * 0.20);
        vec2 q = (p - center) / (0.08 + outward * (0.105 + k * 0.016));
        float grain = noise(q * 3.4 + vec2(2.7 * k, -age * 2.2));
        grain = 0.72 * grain + 0.28 * noise(q * 7.1 + vec2(k, age));
        float cloud = 1.0 - smoothstep(0.36, 1.18, length(q) + (grain - 0.5) * 0.50);
        float fade = 1.0 - smoothstep(0.28, 1.0, t);
        vec3 color = mix(vec3(0.29, 0.28, 0.27), vec3(0.82, 0.80, 0.75), grain);
        smoke = over(layer(color, cloud * fade * 0.78), smoke);
      }
      return smoke;
    }

    vec4 impactBurst(vec2 p, float t) {
      float shockAge = smoothstep(0.0, 0.44, t);
      float ringDistance = length((p + vec2(0.0, 0.18)) * vec2(1.0, 2.35));
      float ring = 1.0 - smoothstep(0.023, 0.081, abs(ringDistance - (0.12 + 0.80 * shockAge)));
      vec4 burst = layer(vec3(1.0, 0.72, 0.37), ring * (1.0 - smoothstep(0.11, 0.46, t)));

      vec2 q = p + vec2(0.0, 0.12 - 0.34 * t);
      float radius = 0.13 + 0.46 * (1.0 - exp(-5.0 * t));
      float turbulence = 0.65 * noise(q * 8.0 + vec2(8.0, -t * 3.5))
                       + 0.35 * noise(q * 17.0 - vec2(t, 4.0));
      float density = radius - length(q * vec2(1.0, 0.87)) + (turbulence - 0.5) * 0.29;
      float cloud = smoothstep(-0.062, 0.07, density) * (1.0 - smoothstep(0.39, 1.0, t));
      float heat = smoothstep(0.01, 0.23, density + turbulence * 0.11)
                   * (1.0 - smoothstep(0.17, 0.54, t));
      vec3 ash = mix(vec3(0.17, 0.15, 0.15), vec3(0.46, 0.35, 0.30), turbulence);
      vec3 fire = mix(vec3(1.0, 0.27, 0.038), vec3(1.0, 0.94, 0.62), heat);
      burst = over(layer(mix(ash, fire, heat), cloud), burst);

      for (int i = 0; i < 12; i++) {
        float k = float(i);
        float angle = 0.14 + k * 2.39996;
        vec2 direction = vec2(cos(angle), abs(sin(angle)) * 0.85 + 0.1);
        float speed = mix(0.62, 1.28, hash(vec2(k + 0.3, 13.0)));
        vec2 center = direction * (0.07 + speed * t) + vec2(0.0, -0.14 - 0.46 * t * t);
        vec2 delta = p - center;
        float ray = length(vec2(dot(delta, direction) * 0.32, dot(delta, vec2(-direction.y, direction.x))));
        float spark = 1.0 - smoothstep(0.008, 0.027, ray);
        burst = over(layer(vec3(1.0, 0.68, 0.24), spark * (1.0 - smoothstep(0.23, 0.84, t))), burst);
      }

      float flash = 1.0 - smoothstep(0.04, 0.31, length(p + vec2(0.0, 0.08)));
      return over(layer(vec3(1.0, 0.94, 0.73), flash * (1.0 - smoothstep(0.0, 0.24, t))), burst);
    }

    void main() {
      vec4 color = effect == 0 ? muzzleSmoke(uv + vec2(0.34, 0.25), phase) : impactBurst(uv, phase);
      gl_FragColor = color * (1.0 - smoothstep(0.85, 1.0, max(abs(uv.x), abs(uv.y))));
    }
  `;

  let renderer;
  function paint(ctx, scene, time, recoilX, recoilY) {
    const { cannon, launch, end, left, releases, impacts } = scene;
    const smoke = time - releases.findLast(release => release <= time);
    const burst = time - impacts.findLast(impact => impact <= time);
    const smoking = smoke >= 0 && smoke < cannon.smokeDuration;
    const bursting = burst >= 0 && burst < cannon.burstDuration;
    if (!smoking && !bursting) return true;
    if (renderer === undefined) {
      try {
        const shader = EffectShader.create(fragment);
        renderer = shader && { ...shader, phase: shader.uniform('phase'), effect: shader.uniform('effect') };
      } catch (error) {
        console.error('炮击 Shader 初始化失败', error);
        renderer = null;
      }
    }
    if (!renderer || renderer.gl.isContextLost()) return false;
    const { canvas, gl, phase, effect } = renderer;
    if (bursting) {
      gl.uniform1i(effect, 1);
      gl.uniform1f(phase, burst / cannon.burstDuration);
      gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      const size = Board.size * cannon.burstSize;
      ctx.drawImage(canvas, end.x - size / 2, end.y - size / 2, size, size);
    }
    if (smoking) {
      gl.uniform1i(effect, 0);
      gl.uniform1f(phase, smoke / cannon.smokeDuration);
      gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      const size = Board.size * cannon.smokeSize;
      ctx.save();
      ctx.translate(launch.x + recoilX, launch.y + recoilY);
      if (left && scene.unit.canTurn) ctx.scale(-1, 1);
      ctx.drawImage(canvas, -size * 0.33, -size * 0.625, size, size);
      ctx.restore();
    }
    return true;
  }

  return { defaults, recoil, paint };
})();

