// Port the current Unity material, including silhouette searches in the vertex stage.
export function convertElementalShader(source, { slowFrost = false, configurable = false } = {}) {
  let shader = source.slice(source.indexOf('            float Inside'), source.indexOf('            ENDCG'));
  shader = shader.replace(/            bool IsSettlementFire[\s\S]*?(?=            Varyings vert)/, '')
    .replace(/            void SettlementFireCluster[\s\S]*?(?=            void Icicle)/, '')
    .replace(/            Varyings vert[\s\S]*?(?=            void Over)/, '')
    // These Unity-only paths are composed separately by the web workbenches.
    .replace(/            float WaveGlow\(float2[\s\S]*?(?=            float4 frag)/, '')
    .replace(/^[ \t]*\/\/ Begin Unity spell surfaces\r?\n[\s\S]*?^[ \t]*\/\/ End Unity spell surfaces\r?\n/m, '')
    .replace(/^\s*if\(_Effect\.x>=1\)return FireblastGround\(i\.uv,saturate\(_Effect\.x-1\)\);\r?\n/m, '')
    .replace(/^[ \t]*if\(_CenterFireBurst>\.5\)\r?\n[ \t]*\{[\s\S]*?^[ \t]*\}\r?\n/m, '')
    .replace(/^\s*if\(healing && _HealingWave>\.5\)return HealingWaveHit\(i\.uv,saturate\(progress\)\);\r?\n/m, '')
    .replace('float4 frag(Varyings i) : SV_Target', 'void main()')
    .replaceAll('i.uv', 'uv')
    .replace('float kind=_Reaction.x, progress=_Reaction.z;', 'vec2 uv=(vUv-.5)*uMargin+.5; float kind=_Reaction.x, progress=_Reaction.z;')
    .replace(/i\.(mounts(?:01|23)|edge[0-3])/g, 'v_$1')
    .replace('tex2Dlod(_ReactionTex,float4(FrameUV(uv),0,0))', 'textureLod(_ReactionTex,FrameUV(uv),0.0)')
    .replaceAll('tex2D(', 'texture(').replaceAll('lerp(', 'mix(').replaceAll('frac(', 'fract(')
    .replaceAll('fmod(', 'mod(').replace(/\[loop\]|\[unroll\]/g, '')
    .replace(/\bfloat([234])\b/g, 'vec$1')
    .replace(/\b(vec[234] (?:layer|sparks))=0;/g, (_, decl) => decl + '=' + decl.slice(0, 4) + '(0);')
    .replace('body.a*(flash1+flash2+flash3)*_Flash', 'body.a*(flash1+flash2+flash3)*_Flash*uCoat')
    .replace('if(progress<.48 && body.a>0)', 'if(uDetails && progress<.48 && body.a>0)')
    .replace('LightBody(layer,uv,body,reaction,kind);', 'if(uCoat>0.) LightBody(layer,uv,body,reaction,kind);')
    .replace('if(kind<5)Flecks', 'if(uSparks && kind<5)Flecks')
    .replace('vec2 d=uv-.5-origin-delta;', 'vec2 d=uv-.5-origin-delta*(_Reaction.x==8.?uSpread:1.);')
    .replace('if(kind==2)\n                    {', 'if(uDetails && kind==2)\n                    {')
    .replace('if(kind>=5)\n                {', 'if(uSparks && kind>=5)\n                {')
    .replace('side*2-1,(jitter', 'float(side)*2.-1.,(jitter')
    .replace('index*2+side+_Seed', 'index*2.+float(side)+_Seed')
    .replace('edge.y,side)', 'edge.y,float(side))')
    .replace('float id=i+_Seed', 'float id=float(i)+_Seed')
    .replace('(row+.5)/40', '(float(row)+.5)/40.')
    .replace('(column+.5)/40', '(float(column)+.5)/40.')
    .replace(/\bactive\b/g, 'visibleFleck')
    .replace('vec2(.0065,.014),d)', 'vec2(.0065,.014),vec2(d))')
    .replace('return layer*_Reaction.w;', 'outColor=layer*_Reaction.w;')
    // Cg accepts implicit integer literals in float expressions, GLSL ES does not.
    .replace(/for\([^)]*\)|(?<![\w.])\d+(?![\w.])/g, token => token.startsWith('for') ? token : token + '.0');
  const uniforms = Object.fromEntries(['_FleckShape','_FleckFade','_FleckOuter','_FleckInner','_HolyMix','_HealingMix'].map(name => {
    const match = source.match(new RegExp(name + ' \\(.*\\)\\s*=\\s*\\(([^)]+)\\)'));
    if (!match) throw new Error('Missing elemental shader default for ' + name);
    return [name, match[1].split(',').map(Number)];
  }));
  const prelude = `#version 300 es
  precision highp float;
  uniform sampler2D _ReactionTex, _FlameAtlas, _Icicle;
  uniform vec4 _ReactionRect, _Reaction;
  uniform float _Flash, _Seed;
  const float _SlowFrost=${slowFrost ? '1.0' : '0.0'};
  uniform float uCoat;
  uniform float uMargin, uSpread;
  uniform bool uDetails, uSparks;
  ${Object.entries(uniforms).map(([name, values]) => configurable ? 'uniform vec4 ' + name + ';' :
    'const vec4 ' + name + '=vec4(' + values.map(n => Number.isInteger(n) ? n + '.0' : String(n)).join(',') + ');').join('\n')}
  float saturate(float x){return clamp(x,0.,1.);}
  vec2 saturate(vec2 x){return clamp(x,0.,1.);}
  `;
  const varyings = ['vec4 v_mounts01, v_mounts23', 'vec3 v_edge0, v_edge1, v_edge2, v_edge3'];
  const fragment = prelude + 'in vec2 vUv;\nout vec4 outColor;\n'
    + varyings.map(type => 'flat in ' + type + ';\n').join('') + shader;
  const vertex = prelude + 'out vec2 vUv;\n' + varyings.map(type => 'flat out ' + type + ';\n').join('')
    + shader.slice(0, shader.indexOf('void Over')) + `
  void main(){
    vUv=vec2(float(gl_VertexID & 1),float(gl_VertexID >> 1));
    gl_Position=vec4(vUv*2.0-1.0,0.0,1.0);
    float kind=_Reaction.x;
    v_mounts01=v_mounts23=vec4(-1.);
    v_edge0=v_edge1=v_edge2=v_edge3=vec3(2.,-1.,0.);
    if(uDetails && (kind==2. || kind==4.)){
      v_mounts01=vec4(Attachment(.24,0.,kind==2.),Attachment(.42,1.,kind==2.));
      v_mounts23=vec4(Attachment(.61,2.,kind==2.),Attachment(.78,3.,kind==2.));
    }
    if(uSparks && kind>=5. && kind<=6.){
      v_edge0=OutlineRow(.25);
      v_edge1=OutlineRow(.42);
      v_edge2=OutlineRow(.59);
      v_edge3=OutlineRow(.76);
    }
  }
  `;
  return { shader: fragment, vertex, uniforms };
}

