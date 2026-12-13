export function convertMagicBoltShader(source) {
  const uniforms = {};
  const properties = source.split('SubShader', 1)[0];
  for (const [, name, raw] of properties.matchAll(/(_\w+)\s*\("[^"]+",\s*\w+\)\s*=\s*(\([^)]+\)|[\d.\-]+)/g)) {
    uniforms[name] = raw.startsWith('(') ? raw.slice(1, -1).split(',').map(Number) : Number(raw);
  }
  const start = source.indexOf('float hash(');
  const end = source.indexOf('ENDCG', start);
  if (start < 0 || end < 0 || !('_Holy' in uniforms) || !('_Playback' in uniforms))
    throw new Error('Magic bolt shader source or properties are missing');
  const body = source.slice(start, end)
    .replace('float4 frag(v2f_img input):SV_Target', 'vec4 paintBolt()')
    .replaceAll('input.uv', 'vUv')
    .replace(/\bfloat([234])\b/g, 'vec$1')
    .replace(/\b(lerp|frac|fmod|atan2)\(/g, (_, name) =>
      ({ lerp: 'mix', frac: 'fract', fmod: 'mod', atan2: 'atan' })[name] + '(')
    .replace(/\[(?:loop|unroll)\]/g, '')
    .replace(/\(int\)clamp\(([^)]+)\)/g, 'int(clamp($1))')
    .replaceAll('/count', '/float(count)')
    .replace(/max\(\.01,(_CoreScale\.xy|vec2\(wake,1\.\)\*_WakeScale\.xy)\)/g, 'max(vec2(.01), $1)')
    .replace(/for\s*\([^)]*\)|(?<![\w.])\d+(?![\w.])/g, token =>
      token.startsWith('for') ? token : token + '.0');
  const declarations = Object.entries(uniforms).map(([name, value]) =>
    'uniform ' + (Array.isArray(value) ? 'vec' + value.length : 'float') + ' ' + name + ';').join('\n');
  return { uniforms, fragment: `#version 300 es
precision highp float;
in vec2 vUv;
out vec4 outColor;
${declarations}
float saturate(float value) { return clamp(value, 0., 1.); }
${body}
void main() { outColor=paintBolt(); }
` };
}
