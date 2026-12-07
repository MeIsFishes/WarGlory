import { Script } from 'node:vm';

// The game owns the math. Only the marked scalar C# declarations are portable to the offline workbench.
export function exportAttackTimeline(source) {
  const start = '// BEGIN WORKBENCH ATTACK TIMING';
  const end = '// END WORKBENCH ATTACK TIMING';
  const [before, ...blocks] = source.split(start);
  const parts = blocks[0]?.split(end);
  if (!before || blocks.length !== 1 || parts?.length !== 2)
    throw new Error('缺少唯一的游戏攻击时序导出区域');

  const names = [];
  const scalar = '(?:float|double|int|bool|string|CrownHitType)';
  const identifier = '[A-Za-z_][A-Za-z_0-9]*';
  const block = parts[0].replace(/\/\/[^\r\n]*/g, '');
  const script = block
    .replace(new RegExp('\\binternal\\s+const\\s+' + scalar + '\\s+(' + identifier + ')\\s*=', 'g'), (_, name) => {
      names.push(name);
      return 'const ' + name + '=';
    })
    .replace(new RegExp('\\binternal\\s+static\\s+' + scalar + '\\s+(' + identifier + ')\\(([^()]*)\\)', 'g'),
      (_, name, parameters) => {
        const namesOnly = parameters.trim() ? parameters.split(',').map(parameter => {
          const match = parameter.trim().match(new RegExp('^' + scalar + '\\s+(' + identifier + ')$'));
          if (!match) throw new Error('攻击时序只支持标量参数: ' + parameter);
          return match[1];
        }) : [];
        names.push(name);
        return 'function ' + name + '(' + namesOnly.join(', ') + ')';
      })
    .replace(new RegExp('\\b' + scalar + '\\s+(?=' + identifier + '\\s*=)', 'g'), 'let ')
    .replace(/\bMath\.(Max|Min|Abs|Sqrt|Sign|Log)\b/g, (_, name) => 'Math.' + name.toLowerCase())
    .replace(/\bCrownHitType\.([A-Za-z_][A-Za-z_0-9]*)\b/g, (_, name) => JSON.stringify(name))
    .replace(/((?:\b\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)[fFdD]\b/g, '$1');

  const result = "'use strict';\n" +
    'globalThis.AttackTimeline = (() => {' + script +
    '\nreturn Object.freeze({ ' + names.join(', ') + ' });\n})();\n';
  if (!names.length || new Set(names).size !== names.length || /\binternal\b|\bstatic\b|\bMath\.[A-Z]/.test(script))
    throw new Error('攻击时序导出包含未支持的声明');
  // Reject syntax that the offline workbench could not load before publishing the bundle.
  new Script(result, { filename: 'attack-timeline.js' });
  return result;
}
