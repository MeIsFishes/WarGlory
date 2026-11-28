'use strict';

const ChainBlast = (() => {
  const defaults = Object.freeze({ delay: 0.6, travel: 1, duration: 0.42, size: 1.55, intensity: 1,
    jitter: 0.5, fixedPositions: false });
  const steps = 5;
  const timeScatter = 0.2;

  function schedule(blast, anchor, branches, impact, seed, strike, replay = 0) {
    // Spatial offsets use a different stream from the propagation clock and damage rolls.
    const variation = blast.fixedPositions ? 0 : Math.imul(replay, 0x6D2B79F5);
    const clock = Combat.random((seed ^ 0x9E3779B9 ^ strike ^ variation) >>> 0);
    const position = Combat.random((seed ^ 0xA511E9B3 ^ strike ^ variation) >>> 0);
    const scatter = (blast.jitter ?? defaults.jitter) * Board.size;
    const scatterAround = (x, y) => {
      const angle = position(65536) / 65536 * Math.PI * 2;
      const radius = Math.sqrt(position(65536) / 65536) * scatter;
      return { x: x + Math.cos(angle) * radius, y: y + Math.sin(angle) * radius };
    };
    const stepDuration = blast.travel / steps;
    const baseTimes = Array.from({ length: steps }, (_, i) => impact + (i + 1) * stepDuration);
    const start = { x: anchor.x * Board.size, y: anchor.y * Board.size };
    const primary = { cell: anchor, step: 0, time: impact, origin: scatterAround(start.x, start.y),
      size: 1, duration: blast.duration };
    const neighbors = branches.flatMap(({ cell, blocked }) => {
      // End slightly past the neighbor's center along the propagation direction.
      const dx = (cell.x - anchor.x) * Board.size * 1.14;
      const dy = (cell.y - anchor.y) * Board.size * 1.14;
      // Order the sampled times along the path. Both time bounds increase with each step.
      const times = baseTimes.slice(0, blocked ? 1 : steps).map(baseTime => {
        const earliest = Math.max(impact, baseTime - timeScatter);
        const latest = baseTime + timeScatter;
        return earliest + (latest - earliest) * (clock(65536) + 0.5) / 65536;
      }).sort((a, b) => a - b);
      return times.map((time, i) => {
        const step = i + 1;
        const progress = step / steps;
        const arrives = step === steps;
        return {
          cell, step, time,
          origin: scatterAround(start.x + dx * progress, start.y + dy * progress),
          size: arrives ? 0.90 : 0.48 + progress * 0.28,
          duration: blast.duration * (arrives ? 1 : 0.65),
        };
      });
    });
    return [primary, ...neighbors];
  }
  const fragment = `
    precision mediump float;
    varying vec2 uv;
    uniform vec2 timing; // local seconds, burst lifetime
    uniform vec2 seed;
    uniform float intensity;

    float hash(vec2 seed) {
      return fract(sin(dot(seed, vec2(13.41, 29.63))) * 713.9);
    }

    vec4 over(vec4 front, vec4 back) {
      return front + back * (1.0 - front.a);
    }

    vec4 layer(vec3 color, float alpha) {
      float a = clamp(alpha, 0.0, 1.0);
      return vec4(color * a, a);
    }

    vec4 explosion(vec2 point, float elapsed, vec2 seed, float power) {
      if (elapsed < 0.0 || elapsed >= timing.y) return vec4(0.0);
      float t = elapsed / timing.y;
      float fade = 1.0 - smoothstep(0.32, 1.0, t);
      float growth = 1.0 - pow(1.0 - t, 2.5);
      vec2 ground = point * vec2(1.0, 1.85);
      float radius = length(ground);
      float shock = 1.0 - smoothstep(0.018, 0.088, abs(radius - mix(0.11, 0.94, growth)));
      vec4 result = layer(vec3(1.0, 0.58, 0.24), shock * fade * 0.60 * power);

      for (int i = 0; i < 7; i++) {
        float n = float(i);
        float noise = hash(seed + vec2(n, n * 0.73));
        float angle = n * 0.898 + noise * 0.55;
        vec2 direction = vec2(cos(angle), sin(angle));
        vec2 drift = direction * (0.08 + growth * (0.12 + noise * 0.16));
        drift.y += 0.08 + t * 0.30;
        vec2 p = (point - drift) / (0.10 + growth * (0.18 + noise * 0.09));
        float edge = length(p) + 0.13 * sin(atan(p.y, p.x + 0.001) * 5.0 + noise * 5.0);
        float puff = (1.0 - smoothstep(0.80, 1.06, edge)) * fade;
        vec3 ember = mix(vec3(0.98, 0.31, 0.065), vec3(1.0, 0.76, 0.28), 1.0 - smoothstep(0.13, 0.82, edge));
        vec3 smoke = mix(vec3(0.14, 0.11, 0.105), vec3(0.40, 0.24, 0.17), noise);
        result = over(layer(mix(ember, smoke, smoothstep(0.18, 0.65, t)), puff * power), result);

        float speed = 0.48 + noise * 0.20;
        vec2 spark = point - direction * (0.12 + speed * t) - vec2(0.0, t * (0.22 - t * 0.26));
        float dash = length(vec2(dot(spark, direction) * 0.37, dot(spark, vec2(-direction.y, direction.x))));
        result = over(layer(vec3(1.0, 0.72, 0.31), (1.0 - smoothstep(0.009, 0.026, dash)) * fade * power), result);
      }

      float core = 1.0 - smoothstep(0.06, 0.36, length(point - vec2(0.0, 0.08)));
      result = over(layer(vec3(1.0, 0.91, 0.65), core * (1.0 - smoothstep(0.0, 0.28, t)) * power), result);
      return result;
    }

    void main() {
      vec2 baseline = uv + vec2(0.0, 0.24);
      vec4 color = explosion(baseline, timing.x, seed, intensity);
      gl_FragColor = color * (1.0 - smoothstep(0.87, 1.0, max(abs(uv.x), abs(uv.y))));
    }
  `;

  let renderer;
  function createRenderer() {
    const shader = EffectShader.create(fragment);
    if (!shader) return null;
    const { uniform } = shader;
    return { ...shader, timing: uniform('timing'), seed: uniform('seed'), intensity: uniform('intensity') };
  }

  function paint(ctx, scene, time) {
    const { blast, blastWaves } = scene;
    for (const pulse of blastWaves) {
      const { cell, time: start, step, origin, duration } = pulse;
      if (time + 1e-9 < start || time >= start + duration) continue;
      if (renderer === undefined) {
        try { renderer = createRenderer(); }
        catch (error) { console.error('爆炸 Shader 初始化失败', error); renderer = null; }
      }
      if (!renderer || renderer.gl.isContextLost()) return false;
      const { canvas, gl, timing, seed, intensity } = renderer;
      gl.uniform2f(timing, Math.max(0, time - start), duration);
      gl.uniform2f(seed, cell.x + step * 0.71, cell.y + step * 0.37);
      gl.uniform1f(intensity, blast.intensity);
      gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      // Match the shader's baseline origin at 62% of the texture height.
      const size = Board.size * blast.size * pulse.size;
      ctx.drawImage(canvas, origin.x - size / 2, origin.y - size * 0.62, size, size);
    }
    return true;
  }

  return { defaults, steps, schedule, paint };
})();
