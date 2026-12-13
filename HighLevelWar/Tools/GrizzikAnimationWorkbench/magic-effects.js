'use strict';

const MagicEffects = (() => {
  const vertex = `#version 300 es
    out vec2 vUv;
    void main() {
      vUv=vec2(gl_VertexID & 1, gl_VertexID >> 1);
      gl_Position=vec4(vUv*2.-1.,0.,1.);
    }`;
  const material = globalThis.summonCatalog.magic;
  const surfaces = new Map();
  const textures = new Map();
  const boltMaterial = /\/MagicBolt\/Crown_(?:Mage|Holy)Bolt$/;

  function surface(name, fragment, vertexSource) {
    if (!surfaces.has(name)) {
      let renderer;
      try { renderer = EffectShader.create(fragment, vertexSource); }
      catch (error) { console.warn('Workbench shader ' + name + ': ' + error.message); }
      if (renderer) {
        const locations = new Map();
        renderer.loc = key => {
          if (!locations.has(key)) locations.set(key, renderer.uniform(key));
          return locations.get(key);
        };
      }
      surfaces.set(name, renderer);
    }
    return surfaces.get(name);
  }

  function uniforms({ gl, loc }, defaults, overrides) {
    const values = { ...defaults, ...overrides };
    for (const [key, value] of Object.entries(values)) {
      if (typeof value === 'number') gl.uniform1f(loc(key), value);
      else gl['uniform' + value.length + 'fv'](loc(key), value);
    }
  }

  function paint(ctx, renderer, x, y, width, height, angle = 0, mirror = false) {
    const { gl, canvas } = renderer;
    gl.clearColor(0, 0, 0, 0);
    gl.clear(gl.COLOR_BUFFER_BIT);
    gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(angle);
    if (mirror) ctx.scale(-1, 1);
    ctx.drawImage(canvas, -width / 2, -height / 2, width, height);
    ctx.restore();
  }

  function settings(profile) {
    return Object.fromEntries((profile.properties ?? []).map(({ name, values }) =>
      [name, values.length === 1 ? values[0] : values]));
  }

  function bolt(ctx, profile, x, y, width, height, age, travel, impact, angle = 0) {
    if (!profile?.material || !boltMaterial.test(profile.material)) return false;
    const renderer = surface('bolt', material.bolt.fragment, vertex);
    if (!renderer) return false;
    uniforms(renderer, material.bolt.uniforms, {
      ...settings(profile), _Playback: [age, travel, profile.opacity ?? 1, 0], _Impact: impact,
    });
    paint(ctx, renderer, x, y, width * (profile.width ?? 1), height * (profile.height ?? 1), angle);
    return true;
  }

  function texture(renderer, url, slot) {
    const { gl } = renderer;
    if (!url) return false;
    if (!textures.has(url)) {
      const record = { image: new Image(), texture: null };
      record.image.src = url;
      textures.set(url, record);
    }
    const record = textures.get(url);
    if (!record.image.complete || !record.image.naturalWidth) return false;
    gl.activeTexture(gl.TEXTURE0 + slot);
    if (!record.texture) {
      record.texture = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, record.texture);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, record.image);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    } else gl.bindTexture(gl.TEXTURE_2D, record.texture);
    return true;
  }

  function reaction(ctx, profile, frame, shape, width, height, kind, age, alpha, seed) {
    if (!profile?.material?.endsWith('/ElementalHit/Crown_ElementalHit') || kind <= 0 ||
        age >= profile.duration || alpha <= 0) return false;
    const renderer = surface('reaction', material.reaction.shader, material.reaction.vertex);
    if (!renderer || !texture(renderer, material.targetFrames[frame.key], 0) ||
        !texture(renderer, material.flames, 1) || !texture(renderer, material.icicle, 2)) return false;
    const { gl, loc } = renderer;
    const margin = profile.width ?? 1.6;
    for (const [unit, name] of ['_ReactionTex', '_FlameAtlas', '_Icicle'].entries()) gl.uniform1i(loc(name), unit);
    uniforms(renderer, material.reaction.uniforms, {
      ...settings(profile), _ReactionRect: frame.uv,
      _Reaction: [kind, age, age / profile.duration, alpha * (profile.opacity ?? 1)],
      _Flash: 1, _Seed: seed, uMargin: margin, uSpread: 1, uCoat: 1,
    });
    gl.uniform1i(loc('uDetails'), 1);
    gl.uniform1i(loc('uSparks'), 1);
    paint(ctx, renderer, shape.x, shape.y, width * margin, height * (profile.height ?? margin), 0, shape.mirror);
    return true;
  }

  return { bolt, reaction, isBolt: profile => boltMaterial.test(profile?.material ?? '') };
})();
