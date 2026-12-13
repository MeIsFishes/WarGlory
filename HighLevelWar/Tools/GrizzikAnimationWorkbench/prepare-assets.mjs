import { convertElementalShader } from '../Shared/elemental-shader.mjs';
import { convertMagicBoltShader } from '../Shared/magic-bolt-shader.mjs';
import { exportAttackTimeline } from '../Shared/crown-attack-timeline.mjs';
import { copyFileSync, existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { extname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const folder = fileURLToPath(new URL('.', import.meta.url));
const resources = join(folder, '../../Assets/Resources');
const crown = join(resources, 'Crown');
const dist = join(folder, 'dist');
const output = join(dist, 'media');
const read = path => readFileSync(join(crown, path), 'utf8');
const attackTimeline = exportAttackTimeline(readFileSync(join(folder,
  '../../Assets/Scripts/HighLevelWar/Ecs/System/CrownProjectileSystem.cs'), 'utf8'));
const scalar = (body, key) => {
  const value = body.match(new RegExp('^ +' + key + ': *([^\\r\\n]*)', 'm'))?.[1]?.trim() ?? '';
  return value.startsWith("'") && value.endsWith("'") ? value.slice(1, -1).replaceAll("''", "'") : value;
};
const point = value => Object.fromEntries([...value.matchAll(/([xy]): ([^,}]+)/g)].map(([, axis, n]) => [axis, +n]));
const parts = value => (value ?? '').split(';').filter(Boolean);
const requireEntry = (map, key) => {
  if (!map.has(key)) throw new Error('找不到配置 ' + key);
  return map.get(key);
};

function csv(path) {
  const lines = read(path).replace(/^\uFEFF/, '').split(/\r?\n/).filter(line => line && !line.startsWith('//'));
  const parse = line => [...line.matchAll(/(?:^|,)(?:"((?:[^"]|"")*)"|([^,]*))/g)]
    .map(([, quoted, plain]) => quoted?.replaceAll('""', '"') ?? plain);
  const keys = parse(lines.shift());
  return new Map(lines.map(line => {
    const fields = parse(line);
    return [fields[0], Object.fromEntries(keys.map((key, i) => [key, fields[i] ?? '']))];
  }));
}

const rawIndex = JSON.parse(readFileSync(join(resources, 'ResourcesDictionary.json'), 'utf8'));
const resourceIndex = new Map(Object.entries(rawIndex).filter(([key]) => key.endsWith(', Key'))
  .map(([key, value]) => [value, rawIndex[key.replace(', Key', ', Value')]]));
const media = new Map();
mkdirSync(output, { recursive: true });

function asset(key, extensions) {
  if (!key) return null;
  if (media.has(key)) return media.get(key);
  const base = join(resources, requireEntry(resourceIndex, key));
  const path = extensions.map(ext => base + ext).find(existsSync);
  if (!path) throw new Error('找不到资源 ' + key + ' (' + base + ')');
  const name = key + extname(path);
  copyFileSync(path, join(output, name));
  const url = 'media/' + encodeURIComponent(name);
  media.set(key, url);
  return url;
}

const image = key => asset(key, ['.png', '.jpg', '.webp']);
// Inline dyeable source pixels so Canvas can read them when the workbench opens from disk.
const dyeFrames = new Map();
function frameImage(key) {
  if (!key.startsWith('Crown_DNM_')) return image(key);
  if (!dyeFrames.has(key)) {
    const path = join(resources, requireEntry(resourceIndex, key) + '.png');
    dyeFrames.set(key, 'data:image/png;base64,' + readFileSync(path).toString('base64'));
  }
  return dyeFrames.get(key);
}
const sound = key => asset(key, ['.wav', '.ogg', '.mp3']);
function taskFields(task, type) {
  const graph = JSON.parse(read('Task/' + task + '.editor.json'));
  return Object.values(graph).flatMap(group => Object.values(group ?? {}))
    .filter(node => node?.TaskType === type)
    .map(node => Object.fromEntries(Object.values(node.Fields).filter(field => field.FieldName)
      .map(field => [field.FieldName, field.Value])));
}
const [audioFields] = taskFields('CrownAnimationSound', 'TaskOnceFrameAnimationSound');
const audioOptions = { maxConcurrent: +audioFields.MaxConcurrent, falloff: +audioFields.ConcurrencyVolumeFalloff };
const rangedFactors = taskFields('CrownAttackRangedPhysical', 'TaskOnceCrownAttackFactor');
const [armorPiercing] = taskFields('CrownAttackArmorPiercing', 'TaskOnceCrownAttackBuild');
const strongProjectileCondition = taskFields('CrownProjectileStyle', 'TaskConditionCompare')
  .find(fields => fields.LeftValue === 'Crown.Projectile.DamageRoll' &&
    fields.RightValue === 'Crown.Projectile.DamageMidpoint');
if (strongProjectileCondition?.CompareType !== 'Greater')
  throw new Error('投射物强弱条件与共享攻击演出解析不兼容');
const hitKinds = new Map(readFileSync(join(folder, '../../Assets/Scripts/HighLevelWar/Config/Csv/CrownAttackCsvData.cs'), 'utf8')
  .match(/enum CrownHitType\s*\{([^}]+)\}/)[1].split(',').map((value, index) => [value.split('=')[0].trim(), index - 1]));
const table = name => csv('Data/Crown' + name + 'CsvData.csv');
const units = table('Unit');
const models = table('UnitModel');
const attacks = table('Attack');
const skills = table('Skill');
const summons = table('Summon');
const projectiles = table('Projectile');
const recipes = table('SummonRecipe');
const factionRows = table('Faction');
const defaultModels = new Map([...models.values()].filter(model => model.Priority === '0')
  .map(model => [model.UnitId, model]));
const birthFolder = join(folder, 'art', 'birth');
const birthFrames = JSON.parse(readFileSync(join(birthFolder, 'frames.json'), 'utf8'));
const smokeFeet = JSON.parse(readFileSync(join(birthFolder, 'smoke-feet.json'), 'utf8'));
const loc = csv('Localization/Loc_zh_CN.csv');
const translate = key => loc.get(key)?.Text || key;
const presentation = read('Data/CrownPresentationData.asset');
const rawMoveSpeed = scalar(presentation, 'MovementCellsPerSecond');
const rawEndpointSpeed = scalar(presentation, 'MovementEndpointSpeedRatio');
const movement = { cellsPerSecond: Number(rawMoveSpeed), endpointSpeedRatio: Number(rawEndpointSpeed) };
if (!rawMoveSpeed || !Number.isFinite(movement.cellsPerSecond) || movement.cellsPerSecond <= 0 ||
    !rawEndpointSpeed || !Number.isFinite(movement.endpointSpeedRatio) ||
    movement.endpointSpeedRatio < 0 || movement.endpointSpeedRatio > 1) {
  throw new Error('战场表现配置缺少有效的普通移动时序');
}
const layouts = new Map(presentation.split(/^  - UnitId: /m).slice(1)
  .map(block => [block.split(/\r?\n/, 1)[0], block]));
const clips = {};
const groups = new Map();
const registeredPaths = new Set();
const registeredClips = new Map();

function params(value) {
  return Object.fromEntries(parts(value).map(part => {
    const [key, type, ...rest] = part.split(',');
    const text = rest.join(',');
    return [key, type.toLowerCase() === 'bool' ? text === 'true' :
      ['float', 'double', 'int'].includes(type.toLowerCase()) ? +text : text];
  }));
}

const shaderTasks = new Map();
function shaderProfile(task, json) {
  if (json) return JSON.parse(json);
  if (!task) return null;
  if (!shaderTasks.has(task)) {
    const [config] = taskFields(task, 'TaskOnceCrownShader');
    shaderTasks.set(task, config?.Config ? JSON.parse(config.Config) : null);
  }
  return shaderTasks.get(task);
}

function projectilePreview(id, includeStrong = true) {
  const definition = requireEntry(projectiles, id);
  const shader = definition.VisualMode === 'Shader' ? shaderProfile(definition.ShaderTask, definition.ShaderConfig) : null;
  const animation = definition.AnimationId
    ? readClip(requireEntry(registeredClips, definition.AnimationId)) : null;
  const strong = includeStrong && definition.StrongProjectileId
    ? projectilePreview(definition.StrongProjectileId, false) : null;
  return { ...definition, url: image(definition.SpriteKey), tether: image(definition.TetherKey),
    shader, charge: shader?.chargeSeconds ?? (Number(definition.ChargeSeconds) || 0),
    afterglow: shader?.afterglowSeconds ?? (Number(definition.AfterglowSeconds) || 0),
    animation, strong };
}

function registerClip(path) {
  if (registeredPaths.has(path)) return;
  registeredPaths.add(path);
  const body = read(path);
  const group = scalar(body, 'GroupId'), visual = scalar(body, 'VisualId'), id = scalar(body, 'Id');
  if (!group || !visual || !id) return;
  const key = group + '/' + visual;
  if (!groups.has(key)) groups.set(key, []);
  const entry = { path, body, id, condition: scalar(body, 'ConditionTask') };
  groups.get(key).push(entry);
  if (!registeredClips.has(id)) registeredClips.set(id, entry);
}

const registry = readFileSync(join(resources, 'BbxCommon/ScriptableObjectAssets.asset'), 'utf8');
const animationPaths = new Set([...registry.matchAll(/^\s*- Assets\/Resources\/Crown\/(Data\/Animations\/[^\r\n]+\.asset)\s*$/gm)]
  .map(([, path]) => path));
for (const path of [...animationPaths].sort()) {
  if (existsSync(join(crown, path))) registerClip(path);
}

function readClip(entry) {
  const { path, body, id, condition } = entry;
  if (clips[id]) return id;
  const frameBlocks = body.split(/^    - SpriteKey: /m).slice(1);
  const frames = frameBlocks.map(raw => {
    const block = raw.split(/^    (?:DefaultFrameSeconds|Events|Dependencies):/m)[0];
    const key = block.split(/\r?\n/, 1)[0];
    const frame = {
      key, url: frameImage(key), ...point(scalar(block, 'Offset')),
      ground: point(scalar(block, 'GroundMotion')), scale: +scalar(block, 'Scale'),
      rasterPadding: +scalar(block, 'RasterPadding') || 0,
      seconds: +scalar(block, 'Seconds') || +scalar(body, 'DefaultFrameSeconds'),
      uv: ['x', 'y', 'width', 'height'].map(axis => +scalar(block.split('SourceUv:')[1] ?? '', axis)),
    };
    if (!(frame.seconds > 0 && frame.scale > 0 && frame.uv[2] > 0 && frame.uv[3] > 0)) {
      throw new Error('无效动画帧 ' + id + '/' + key);
    }
    return frame;
  });
  if (!frames.length) throw new Error('空帧列表 ' + id);
  const events = [...body.matchAll(/^    - Frame: (\d+)\s+TaskKey: ([^\r\n]+)\s+Parameters: *([^\r\n]*)/gm)]
    .map(([, frame, task, injection]) => {
      const values = params(injection);
      return { frame: +frame, task, values, sound: sound(values['Audio.Key']) };
    });
  clips[id] = {
    id, path: 'Assets/Resources/Crown/' + path, frames, condition, events, group: scalar(body, 'GroupId'),
    easeMovementEndpoints: scalar(body, 'EaseMovementEndpoints') === '1',
    kind: +scalar(body, 'Kind'), interval: point(scalar(body, 'IdleFrameInterval')),
    task: scalar(body, 'PresentationTaskKey'), settings: params(scalar(body, 'PresentationTaskParameters')),
    spellFocus: scalar(body, 'SpellFocusPoint') ? point(scalar(body, 'SpellFocusPoint')) : null,
    contact: +scalar(body, 'ContactSeconds'), launch: point(scalar(body, 'LaunchOffset')),
    tetherOrigin: scalar(body, 'OverrideTetherOrigin') === '1' ? point(scalar(body, 'TetherOriginOffset')) : null,
    concurrentPose: +scalar(body, 'ConcurrentPoseSeconds'), projectileId: scalar(body, 'ProjectileId'),
  };
  return id;
}

function clipEntries(group, visual) {
  const direct = groups.get(group + '/' + visual) ?? [];
  return visual === '*' ? direct : [...direct, ...(groups.get(group + '/*') ?? [])];
}

function clip(group, visual, condition) {
  const entries = clipEntries(group, visual).filter(row => !condition || row.condition === condition);
  if (entries.length !== 1) throw new Error('动作路由不唯一 ' + group + '/' + visual + '/' + (condition ?? ''));
  return readClip(entries[0]);
}

function muzzleOverlay(entry, attack, unitSize) {
  const raw = scalar(entry.body, 'OverlayShaderConfig');
  if (!raw || attack.AttackEffectTask !== 'CrownAnimationOverlayPresentation') return null;
  const shader = JSON.parse(raw.startsWith('"') ? JSON.parse(raw) : raw);
  if (!shader.material.endsWith('/Crown_RocketOgre_MuzzleSmoke') ||
      !shader.properties.some(value => value.name === '_Mode' && value.values[0] === 2)) return null;
  const settings = params(attack.AttackEffectBlackboard);
  const animation = requireEntry(registeredClips, settings['Overlay.AnimationKey']);
  const frames = clips[readClip(animation)].frames;
  const origins = entry.body.match(/^    FrameEffectOrigins: *\r?\n((?:    - \{[^\r\n]+\}\r?\n)+)/m)?.[1] ?? '';
  const frameOrigins = [...origins.matchAll(/\{[^}]+\}/g)].map(match => point(match[0]));
  if (frameOrigins.length !== clips[entry.id].frames.length) throw new Error('枪口挂点数量与帧数不一致 ' + entry.id);
  const size = +scalar(animation.body, 'EffectSize') *
    (scalar(animation.body, 'EffectScaleWithModel') === '1' ? unitSize / 46 : 1);
  return {
    frameOrigins, anchor: point(scalar(animation.body, 'GroundAnchor')),
    width: size * (shader.width ?? 1), height: size * (shader.height ?? 1),
    delay: settings['Overlay.Delay'] ?? 0,
    duration: frames.reduce((sum, frame) => sum + frame.seconds, 0) / (settings['Overlay.PlaybackRate'] ?? 1),
    opacity: (settings['Overlay.Opacity'] ?? 1) * (shader.opacity ?? 1),
  };
}

function buildUnit(id, includeActions = true) {
  const unit = requireEntry(units, id);
  const model = requireEntry(defaultModels, id);
  const layout = requireEntry(layouts, model.VisualId);
  const visual = model.VisualId;
  const actionGroups = new Map(parts(model.ActionGroups).map(entry => entry.split('=')));
  const hit = weight => {
    const condition = 'CrownAnimation' + weight + 'Hit';
    const configured = clipEntries(model.HitGroup, visual).find(entry => entry.condition === condition);
    if (configured) return readClip(configured);
    const candidates = [...groups.values()].flat().filter(entry =>
      scalar(entry.body, 'VisualId') === visual && entry.condition === condition);
    if (candidates.length !== 1) throw new Error('找不到受击帧 ' + visual + '/' + weight);
    return readClip(candidates[0]);
  };
  const result = {
    id, name: translate(unit.DisplayName), description: translate(unit.DescriptionKey), tier: +unit.Tier,
    portrait: image(unit.AvatarKey), size: +scalar(layout, 'MapSize'),
    offset: point(scalar(layout, 'MapOffset')), facingCenter: +scalar(layout, 'FacingCenterX'),
    canTurn: scalar(layout, 'CanTurn') === '1', footprint: [+unit.FootprintWidth || 1, +unit.FootprintHeight || 1],
    stats: Object.fromEntries(['Hp', 'Shield', 'Armor', 'Move', 'Supply', 'SpMax', 'SpRecovery'].map(key => [key, +unit[key]])),
    movement: unit.Movement, tags: unit.Tags,
    idle: clip(model.IdleGroup, visual), light: hit('Light'), heavy: hit('Heavy'),
    death: model.DeathGroup ? clip(model.DeathGroup, visual) : hit('Heavy'),
    dedicatedDeath: Boolean(model.DeathGroup),
    deathSounds: parts(model.DeathSoundKeys).map(key => ({ key, sound: sound(key) })), hitGroup: model.HitGroup,
  };
  if (!includeActions) return result;
  Object.assign(result, {
    move: model.MoveGroup ? clip(model.MoveGroup, model.MoveVisualId || visual) : null,
    fatigue: actionGroups.has('Fatigue') ? clip(actionGroups.get('Fatigue'), visual) : null,
    skills: parts(unit.SkillIds).map(key => {
      const skill = requireEntry(skills, key);
      const effect = params(skill.PassiveBlackboard);
      const splash = effect.EffectTask === 'CrownDamageSplash' && effect.ChainBlast ? {
        radius: effect.Radius, multiplier: effect.Multiplier,
        all: (effect.AttackAllTags ?? '').split('|').filter(Boolean),
        any: (effect.AttackAnyTags ?? '').split('|').filter(Boolean),
        excluded: (effect.AttackExcludedTags ?? '').split('|').filter(Boolean),
      } : null;
      const firstAdvantage = (effect.Changes ?? '').split('|').filter(change => /^First(Melee|Ranged)Advantage:/.test(change))
        .map(change => change.split(':')).filter(([, flat]) => +flat > 0).map(([key]) => key);
      const description = translate(skill.DescriptionKey);
      return { ...skill, name: translate(skill.NameKey), description: splash ? description
        .replace('{Radius}', String(splash.radius)).replace('{Multiplier:0%}', Math.round(splash.multiplier * 100) + '%') : description,
        splash, firstAdvantage };
    }),
    attacks: parts(unit.AttackIds).flatMap(key => {
      const row = requireEntry(attacks, key);
      const weapon = row.AnimationGroupId === '@melee'
        ? parts(unit.AttackIds).map(id => requireEntry(attacks, id))
          .find(attack => attack.SkillOnly !== '1' && attack.DamageType !== 'Healing' && parts(attack.Tags).includes('Melee'))
        : row;
      if (!weapon) throw new Error('找不到用于动作的近战武器 ' + unit.Id + '/' + key);
      const group = requireEntry(actionGroups, weapon.AnimationGroupId);
      const entries = clipEntries(group, visual);
      if (!entries.length) throw new Error('找不到攻击动画 ' + key + '/' + group + '/' + visual);
      return entries.map((entry, index) => ({ row, entry, clipId: readClip(entry), index, count: entries.length }));
    }).map(({ row, entry, clipId: id, index, count }) => {
      const projectileId = row.ProjectileId === undefined || row.ProjectileId === 'Inherit' ? clips[id].projectileId : row.ProjectileId;
      const cannon = row.Id === 'Goblin_GrizzikFusion_RocketOgre_Ranged' ? { sound: sound('CannonFire') } : null;
      if (cannon) {
        const name = 'rocket-ogre-level-ranged.png';
        copyFileSync(join(folder, 'art', name), join(output, name));
        const firing = clips[id];
        const frame = firing.frames[0];
        frame.url = 'media/' + name;
        // The web pose keeps the same full canvas and stance. Measure the new muzzle on that canvas.
        const pixelsToMap = result.size * frame.scale / 1536;
        firing.launch = {
          x: result.offset.x + frame.x * result.size / 46 + (1308 - 768) * pixelsToMap,
          y: result.offset.y + frame.y * result.size / 46 + (512 - 465) * pixelsToMap,
        };
      }
      const projectile = !cannon && projectileId ? projectilePreview(projectileId) : null;
      let groundImpact;
      const impactGroup = row.ImpactAnimationGroupId;
      const effects = [...(groups.get(impactGroup + '/' + visual) ?? []), ...(groups.get(impactGroup + '/*') ?? [])];
      const impactEffects = effects.map(entry => {
        const effect = clips[readClip(entry)];
        const shader = shaderProfile(scalar(entry.body, 'ImpactShaderTask'), scalar(entry.body, 'ImpactShaderConfig'));
        return {
          shader, frames: effect.frames, heavy: effect.id.endsWith('_Heavy'),
          seconds: shader?.duration || effect.frames.reduce((time, frame) => time + frame.seconds, 0),
          size: +scalar(entry.body, 'EffectSize'),
          scaleWithModel: scalar(entry.body, 'EffectScaleWithModel') === '1',
        };
      });
      const impactSeconds = Math.max(0, ...impactEffects.map(effect => effect.seconds));
      const reactionShader = shaderProfile(row.ReactionShaderTask, row.ReactionShaderConfig);
      const ground = effects.find(entry => scalar(entry.body, 'PresentationTaskKey') === 'CrownGroundImpactPlacement');
      if (ground) {
        const effect = clips[readClip(ground)];
        const [placement] = taskFields('CrownGroundImpactPlacement', 'TaskOnceCrownGroundImpactPlacement');
        groundImpact = { ...effect.frames[0], events: effect.events, anchor: point(scalar(ground.body, 'GroundAnchor')),
          tether: image(scalar(ground.body, 'GroundTetherSpriteKey')),
          attachment: point(scalar(ground.body, 'GroundTetherAttachment')),
          linkSize: { x: 8, y: 5, ...point(scalar(ground.body, 'GroundTetherLinkSize')) },
          size: +scalar(ground.body, 'EffectSize') / (result.size * clips[id].frames[0].scale),
          xCells: +placement.HorizontalCells, yCells: +placement.DownCells };
      }
      const ranged = parts(row.Tags).includes('Ranged');
      const healing = row.DamageType === 'Healing';
      const label = unit.IsSummon === '1' ? (ranged ? '远程攻击' : '近战攻击') :
        (translate(row.DisplayName) || (healing ? '治疗' : ranged ? '远程攻击' : '近战攻击'));
      return { ...row, clip: id, previewKey: index ? row.Id + '@' + id : row.Id, ranged, healing,
        name: count > 1 ? label + ' · ' + (index + 1) : label, projectile, groundImpact, cannon, impactSeconds,
        muzzle: muzzleOverlay(entry, row, result.size),
        impactEffects, reactionShader, hitKind: hitKinds.get(row.HitType) ?? 0,
        reactionSeconds: reactionShader?.reactionSeconds ?? 0, reactionEffectSeconds: reactionShader?.duration ?? 0,
        ignoreArmorPercent: row.BuildTask === 'CrownAttackArmorPiercing' ? +armorPiercing.IgnoreArmorPercent : 0,
        rollFactors: row.BuildTask === 'CrownAttackRangedPhysical' ? rangedFactors : [] };
    }),
  });
  return result;
}

const summonCatalog = [...recipes.values()].map(recipe => {
  const summonSkill = requireEntry(skills, recipe.SkillId);
  const summon = requireEntry(summons, summonSkill.SummonId);
  const unit = buildUnit(summon.UnitId);
  const components = parts(recipe.Components);
  const wanderer = components.includes('R');
  const birth = wanderer ? null : addBirthClip(recipe.Id, unit);
  const smokeFoot = wanderer ? smokeFeet[recipe.Id] : null;
  if (wanderer && (smokeFoot?.spriteKey !== clips[unit.idle].frames[0].key ||
      ![smokeFoot.x, smokeFoot.y].every(value => Number.isFinite(value) && Math.abs(value) <= 0.5)))
    throw new Error('缺少有效待机脚底配准 ' + recipe.Id);
  return { ...unit, category: 'summons', recipe: recipe.Id, components, summonSkill, summon, birth, smokeFoot };
});
function addBirthClip(recipe, unit) {
  const data = birthFrames[recipe];
  if (!data || ![data.x, data.y, data.scale].every(Number.isFinite) || data.scale <= 0)
    throw new Error('缺少有效出生帧 ' + recipe);
  const filename = 'Birth_' + recipe + '.png';
  const id = unit.id + '_WebBirth';
  copyFileSync(join(birthFolder, filename), join(output, filename));
  const frame = { key: 'Birth_' + recipe, url: 'media/' + filename, ...data, seconds: 0.85, ground: { x: 0, y: 0 }, uv: [0, 0, 1, 1] };
  clips[id] = { id, path: 'Tools/GrizzikAnimationWorkbench/art/birth/' + filename,
    frames: [frame], events: [], kind: 0, interval: { x: 0, y: 0 }, contact: 0,
    launch: { x: 0, y: 0 }, settings: {} };
  return id;
}
const recruitmentPath = 'Data/Animations/CrownAnimation_Knighthood.asset';
const recruitmentBody = read(recruitmentPath);
const recruitment = clips[readClip({ path: recruitmentPath, body: recruitmentBody, id: 'Knighthood' })];
const recruitmentSettings = recruitment.settings;
const beamId = recruitmentSettings['Overlay.AnimationKey'];
const beamPath = 'Data/Animations/' + beamId + '.asset';
const beamBody = read(beamPath);
const beam = {
  clip: readClip({ path: beamPath, body: beamBody, id: beamId }),
  size: +scalar(beamBody, 'EffectSize'), scaleWithModel: scalar(beamBody, 'EffectScaleWithModel') === '1',
  anchor: point(scalar(beamBody, 'GroundAnchor')), opacity: recruitmentSettings['Overlay.Opacity'],
  delay: recruitmentSettings['Overlay.Delay'], rate: recruitmentSettings['Overlay.PlaybackRate'],
};
const smokeSound = 'birth-smoke-puff.wav';
copyFileSync(join(folder, 'audio', smokeSound), join(output, smokeSound));
const birthSounds = {
  light: recruitment.events[0],
  smoke: { key: 'BirthSmokePuff', sound: 'media/' + smokeSound, values: { 'Audio.Volume': 0.78 } },
};
const target = buildUnit('Empire_Spearman', false);
const factionRosters = Object.fromEntries([...factionRows.values()].map(faction => [faction.Id, parts(faction.UnitIds)]));
const factionCatalog = [...new Set(Object.values(factionRosters).flat())].map(id => {
  const unit = buildUnit(id);
  // Calibrate the workbench view without changing the exported game values.
  // Scale around the shared support line so the scorpion's feet stay planted.
  const scale = id === 'DesertNomads_Scorpion' ? .60 : 1;
  const atPrecision = value => Number(value.toFixed(4));
  const previewLayout = scale === 1 ? null : {
    size: atPrecision(unit.size * scale), facingCenter: atPrecision(unit.facingCenter * scale),
    offset: { x: atPrecision(unit.offset.x * scale), y: atPrecision(-19 + (unit.offset.y + 19) * scale) },
  };
  return { ...unit, teamDye: clips[unit.idle].frames[0].key.startsWith('Crown_DNM_'), previewLayout };
});
const catalog = [...summonCatalog, ...factionCatalog];
const factions = { summons: '铁冠王召唤物',
  ...Object.fromEntries([...factionRows.values()].map(faction => [faction.Id, translate(faction.DisplayName)])) };
const colorsSource = readFileSync(join(resources, '../Scripts/HighLevelWar/Gameplay/CrownPlayerColors.cs'), 'utf8');
const teamColors = [...(colorsSource.match(/Presets\s*=\s*\{([^}]+)\}/)?.[1] ?? '').matchAll(/0x([a-f\d]{6})/gi)]
  .map(([, rgb]) => '#' + rgb.toLowerCase());
const blastSample = sound('Crown_Sfx_ChainBlast');
const bowSounds = {
  original: { label: '旧版脱手声', url: sound('Crown_Sfx_Arrow') },
};
for (const [id, label, name] of [
  ['ali', 'Ali · 实录放箭', 'bow-release-ali.mp3'],
  ['lydmakeren', 'Lydmakeren · 短音效', 'bow-release-lydmakeren.mp3'],
]) {
  copyFileSync(join(folder, 'audio', name), join(output, name));
  bowSounds[id] = { label, url: 'media/' + name };
}
bowSounds.joedines = { label: 'Joe Dines · 英式长弓第一声', url: sound('Crown_Sfx_BowRelease') };
const bombSounds = {};
for (const [id, label, formalKey] of [
  ['lasso', '甩绳 · Lasso fast whip'],
  ['wind', '重投破空 · Throw hard wind woosh'],
  ['short', '短促挥动 · Woosh 4', 'Crown_Sfx_BombRelease'],
  ['cartoon', '卡通弹射 · Slingshot 1'],
]) {
  if (formalKey) {
    bombSounds[id] = { label, url: sound(formalKey) };
    continue;
  }
  const name = 'bomb-release-' + id + '.mp3';
  copyFileSync(join(folder, 'audio', name), join(output, name));
  bombSounds[id] = { label, url: 'media/' + name };
}
const frameCount = ids => ids.reduce((count, id) => count + clips[id].frames.length, 0);
const anchorSounds = {
  'heavy-metal-thud': { label: '重铁砸泥地 · 游戏正式音效', url: sound('Crown_Sfx_AnchorImpact'), formal: true },
  original: { label: '旧受击声 · 对照' },
};
for (const [id, label, extension] of [
  ['iron-clang', '重铁件撞地 · Iron Clang', 'mp3'],
  ['metal-drop', '单次金属落地 · Metal Object Dropping 03', 'wav'],
  ['brick-soil', '砖块砸土 · Brick on soil', 'wav'],
  ['chain-drop', '金属件带链落地 · metal_chain_drop2', 'mp3'],
]) {
  const name = 'anchor-' + id + '.' + extension;
  copyFileSync(join(folder, 'audio', name), join(output, name));
  anchorSounds[id] = { label, url: 'media/' + name };
}
const unitClips = [...new Set(catalog.flatMap(unit =>
  [unit.idle, unit.move, unit.fatigue, unit.light, unit.heavy, unit.death, ...unit.attacks.map(row => row.clip),
    ...(unit.birth ? [unit.birth] : [])].filter(Boolean)))];
const targetFrames = [...new Set([target.idle, target.light, target.heavy, target.death])]
  .flatMap(id => clips[id]?.frames ?? []);
const magic = {
  bolt: convertMagicBoltShader(read('Art/Effects/MagicBolt/Crown_MagicBoltSurface.shader')),
  reaction: convertElementalShader(read('Art/Effects/ElementalHit/Crown_ElementalHitSurface.shader'), { configurable: true }),
  targetFrames: Object.fromEntries(targetFrames.map(frame => [frame.key, textureData(frame.url)])),
  flames: textureData(image('Crown_ElementalHit_Flames')),
  icicle: textureData(image('Crown_ElementalHit_Icicle')),
};
const manifest = {
  magic,
  catalog, clips, target, beam, birthSounds, factions, factionRosters, teamColors, movement,
  audioOptions, bowSounds, bombSounds, anchorSounds, blastSound: blastSample,
  terrain: {
    '.': image('Crown_Terrain_Plain_Quiet'), f: image('Crown_Terrain_Forest'),
    w: image('Crown_Terrain_Water_Calm'), h: image('Crown_Terrain_Hill'),
    s: image('Crown_Terrain_Shoal'),
  },
  totals: { units: catalog.length, clips: unitClips.length, frames: frameCount(unitClips), attacks: catalog.reduce((n, unit) => n + unit.attacks.length, 0) },
};
for (const file of ['index.html', 'style.css', 'app.js', 'board.js', 'combat.js', 'effect-shader.js', 'magic-effects.js', 'chain-blast.js', 'cannon-effects.js', 'birth-smoke.js', 'preview.js', 'sound.js']) copyFileSync(join(folder, file), join(dist, file));
writeFileSync(join(dist, 'attack-timeline.js'), attackTimeline);
writeFileSync(join(dist, 'catalog.js'), 'globalThis.summonCatalog = ' + JSON.stringify(manifest) + ';\n');
console.log(JSON.stringify({ ...manifest.totals, assets: media.size + dyeFrames.size }));


for (const file of readdirSync(join(crown, 'Data/Animations/Northern_IceWitch'))) {
  if (file.includes('_Anna_Level') && file.endsWith('.asset')) registerClip('Data/Animations/Northern_IceWitch/' + file);
}
registerClip('Data/Animations/Northern_FrostBreath_Impact.asset');
const resolveClip = (group, visual) => clips[clip(group, visual)];
const anna = requireEntry(table('Hero'), 'ANNA');
const screenFocus = clip => [clip.spellFocus.x, -clip.spellFocus.y];
const annaLevels = Array.from({ length: 5 }, (_, index) => {
  const model = requireEntry(models, 'Anna_Level' + (index + 1));
  const actions = Object.fromEntries(parts(model.ActionGroups).map(item => item.split('=')));
  const cast = resolveClip(actions.Primary, model.VisualId);
  const ward = resolveClip(actions.WardCast, model.VisualId);
  const melee = resolveClip(actions.Melee, model.VisualId);
  return { idle: resolveClip(model.IdleGroup, model.VisualId), cast, palm: screenFocus(cast),
    prison: {...melee, frames: [melee.frames[0]], settings: {}, tip: screenFocus(melee)},
    ward: {...ward, tip: screenFocus(ward), contact: .18} };
});
const upgradeTable = table('HeroUpgrade');
const upgrades = parts(anna.UpgradeIds).map(id => {
  const row = requireEntry(upgradeTable, id);
  return { id, name: translate(row.NameKey), icon: image(row.IconKey), requires: parts(row.PrerequisiteIds), values: params(row.TaskBlackboard) };
});
const spells = [...new Set(upgrades.map(item => item.values.SkillId).filter(Boolean))].map(id => {
  const row = requireEntry(skills, id);
  return { id, name: translate(row.NameKey), icon: image(row.IconKey), sp: +row.SpCost, cooldown: +row.Cooldown,
    cast: params(row.CastCellBlackboard), effect: params(row.EffectBlackboard), passive: params(row.PassiveBlackboard),
    attack: row.AttackId ? requireEntry(attacks, row.AttackId) : null };
});
const ice = requireEntry(projectiles, annaLevels[0].cast.projectileId);
const basicAttack=requireEntry(attacks,'Northern_IceWitch_IceSpear');
spells.push({id:basicAttack.Id,name:'普通攻击 · '+translate(basicAttack.DisplayName),icon:image(ice.SpriteKey),
  basic:true,attack:basicAttack,cast:{MinRange:+basicAttack.MinRange,Range:+basicAttack.MaxRange}});
const frost = resolveClip('Northern_FrostBreath_Impact', '*');
const annaLayout = requireEntry(layouts, requireEntry(models, 'Anna_Level1').VisualId);
const annaPose = { size: +scalar(annaLayout, 'MapSize'), offset: point(scalar(annaLayout, 'MapOffset')),
  facingCenter: +scalar(annaLayout, 'FacingCenterX'), canTurn: scalar(annaLayout, 'CanTurn') === '1' };
const giant = requireEntry(new Map(catalog.map(u=>[u.id,u])), 'Goblin_GrizzikFusion_Ogre');
function previewTarget(unit, soles) {
  return {size:unit.size,offset:unit.offset,facingCenter:unit.facingCenter,canTurn:unit.canTurn,footprint:unit.footprint,
    idle:clips[unit.idle],light:clips[unit.light],soles};
}
const targets = {normal:previewTarget(target,[(166-178)/356,(279-158)/356]),
  giant:previewTarget(giant,[(329-350)/700,(678-350)/700])};
// A file:// workbench cannot upload sibling file textures to WebGL; keep shader inputs origin-clean.
function textureData(url) { return 'data:image/png;base64,' + readFileSync(join(dist, decodeURIComponent(url))).toString('base64'); }
const reactionTextures = Object.fromEntries(Object.values(targets).flatMap(u=>[...u.idle.frames,...u.light.frames])
  .map(f => [f.key, textureData(f.url)]));
const frostShader = read('Art/Effects/ElementalHit/Crown_ElementalHitSurface.shader');
const soundKeys = new Set(['Crown_Sfx_IceWind','Crown_ElementalHit_FrostLight','impactGlass_medium_002','impactGlass_light_001']);
for(const key of ['Crown_Sfx_ChainBlast','explosionCrunch_002','lowFrequency_explosion_000','Crown_Sfx_AnchorImpact'])soundKeys.add(key);
for(const skill of spells)if(skill.attack?.ReactionAudioKey)soundKeys.add(skill.attack.ReactionAudioKey);
const hitSounds = Object.fromEntries([...soundKeys].map(key=>[key,sound(key)]));
for(const file of ['sophia-magic-shield.wav','anna-shard-soft-soil.wav','anchor-brick-soil.wav','anna-coldsnap-burst.wav','anna-crystal-pierce.wav','anna-flare-freeze.ogg','anna-flare-icebolt.ogg']){
  copyFileSync(join(folder,'audio',file),join(output,file));
  hitSounds[file.slice(0,-extname(file).length)]='media/'+file;
}
copyFileSync(join(folder,'audio','SOURCES.md'),join(dist,'audio-sources.txt'));
const haloSize=point(scalar(presentation,'HeroHaloSize'));
const ellipse=read('Art/UI/Crown_HeroHalo.mat').match(/_FootEllipse: \{[^}]*?b: ([\d.]+), a: ([\d.]+)/);
const wardAspect=Number(ellipse?.[2])*haloSize.y/(Number(ellipse?.[1])*haloSize.x);
if(!(wardAspect>0 && wardAspect<=1))throw new Error('英雄脚底光环比例无效');
const annaCatalog = { hitSounds, wardAspect, levels: annaLevels, upgrades, spells, portrait: image(anna.PortraitKey),
  actor: annaPose, target: targets.normal, giantTarget: targets.giant,
  reaction: { shader: convertElementalShader(frostShader), frozenShader: convertElementalShader(frostShader, { slowFrost: true }),
    textures: reactionTextures, icicle: textureData(image('Crown_ElementalHit_Icicle')) }, terrain: manifest.terrain['.'], impact: frost,
  impactSize: +scalar(read(frost.path.replace('Assets/Resources/Crown/', '')), 'EffectSize'),
  projectile: { url: image(ice.SpriteKey), speed: +ice.Speed, size: +ice.Size } };
for (const file of ['anna.html', 'anna.css', 'anna.js', 'anna-frost.js']) copyFileSync(join(folder, file), join(dist, file));
writeFileSync(join(dist, 'anna-catalog.js'), 'globalThis.annaCatalog = ' + JSON.stringify(annaCatalog) + ';\n');
