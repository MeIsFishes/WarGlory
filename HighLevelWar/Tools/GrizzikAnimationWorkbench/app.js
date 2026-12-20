'use strict';

const { catalog, clips, target, totals, factions, factionRosters, teamColors, bowSounds, bombSounds, anchorSounds } = globalThis.summonCatalog;
const $ = id => document.getElementById(id);
const storageKey = 'crown.grizzik.animation-workbench.v1';
const component = { W: '战士', S: '长矛手', A: '弓箭手', B: '爆破手', P: '野猪', O: '食人魔', R: '游荡者' };
const summonTiers = ['全部', '基础', '双融合', '三融合'];
const factionTiers = ['全部', '一本', '二本', '三本'];
const tabs = ['帧配准', '演出', '单位', '战斗'];
const easeOptions = ['线性', '渐入', '渐出', '渐入渐出', '平滑'];
const directionOptions = ['面向', '反向', '朝向目标', '远离目标', '向右', '向左', '向上', '向下'];
const fields = [
  ['x', '偏移 X', -256, 256, 0.01], ['y', '偏移 Y', -256, 256, 0.01],
  ['scale', '帧缩放', 0.05, 5, 0.001], ['seconds', '帧时长（秒）', 0.005, 30, 0.005],
  ['ground.x', '地面偏移 X', -256, 256, 0.01], ['ground.y', '地面偏移 Y', -256, 256, 0.01],
];
const modelFields = [
  ['size', '地图尺寸', 1, 400, 0.01], ['offset.x', '模型偏移 X', -256, 256, 0.01],
  ['offset.y', '模型偏移 Y', -256, 256, 0.01], ['facingCenter', '镜像中心 X', -256, 256, 0.01],
];
const motionFields = [
  ['Motion.Enabled', '启用位移', 'boolean'], ['Motion.HoldEnd', '保持终点', 'boolean'],
  ['Motion.FromDistance', '起始距离（格）', -12, 12, 0.01], ['Motion.ToDistance', '结束距离（格）', -12, 12, 0.01],
  ['Motion.Delay', '延迟（秒）', 0, 30, 0.01], ['Motion.Duration', '历时（秒）', 0.005, 30, 0.01],
  ['Motion.Direction', '位移方向', directionOptions], ['Motion.Ease', '位移缓动', easeOptions],
];
const echoFields = [
  ['Echo.Enabled', '启用残影', 'boolean'], ['Echo.Delay', '延迟（秒）', 0, 30, 0.01],
  ['Echo.Duration', '历时（秒）', 0.005, 30, 0.01], ['Echo.FromScale', '起始缩放', 0.05, 8, 0.01],
  ['Echo.ToScale', '结束缩放', 0.05, 8, 0.01], ['Echo.FromAlpha', '起始透明度', 0, 1, 0.01],
  ['Echo.ToAlpha', '结束透明度', 0, 1, 0.01], ['Echo.Ease', '缩放缓动', easeOptions],
  ['Echo.AlphaEase', '透明度缓动', easeOptions],
];
const contactFields = [['contact', '出手 / 接触（秒）', 0, 30, 0.005]];
const blastFields = [
  ['blast.delay', '邻格受击延迟（秒）', 0, 3, 0.01],
  ['blast.travel', '基准传播时长（秒）', 0.12, 3, 0.01],
  ['blast.duration', '单次爆炸时长（秒）', 0.1, 1.5, 0.01],
  ['blast.size', '爆炸范围（视觉）', 0.5, 2.5, 0.05],
  ['blast.intensity', '火光强度', 0.1, 1.6, 0.05],
  ['blast.jitter', '爆点随机半径（格）', 0, 0.50, 0.01],
  ['blast.fixedPositions', '固定爆点和时序', 'boolean'],
];
const blastBase = Object.fromEntries(Object.entries(ChainBlast.defaults).map(([key, value]) => ['blast.' + key, value]));
const cannonFields = [
  ['cannon.smokeDuration', '炮口烟雾时长（秒）', 0.1, 2, 0.01],
  ['cannon.smokeSize', '炮口烟雾大小', 0.5, 6.50, 0.05],
  ['cannon.burstDuration', '命中爆炸时长（秒）', 0.1, 2, 0.01],
  ['cannon.burstSize', '命中爆炸大小', 0.5, 3, 0.05],
];
const cannonBase = Object.fromEntries(Object.entries(CannonEffects.defaults).map(([key, value]) => ['cannon.' + key, value]));
const projectileFields = [
  ['launch.x', '发射点 X', -256, 256, 0.01], ['launch.y', '发射点 Y', -256, 256, 0.01],
  ['tetherOrigin.x', '链条挂点 X', -256, 256, 0.01], ['tetherOrigin.y', '链条挂点 Y', -256, 256, 0.01],
  ['Speed', '速度（格 / 秒）', 0.1, 100, 0.01], ['ArcHeight', '弧高（格）', 0, 15, 0.01],
  ['Gravity', '重力（格 / 秒²）', 0, 100, 0.01], ['Size', '弹体尺寸', 1, 300, 0.05],
  ['SpinSpeed', '旋转（度 / 秒）', -3600, 3600, 1], ['variation', '抛射时间取样', 0, 1, 0.01],
];
const sceneFields = [
  ['idleA', '待机间隔下限（秒）', 0.005, 30, 0.005], ['idleB', '待机间隔上限（秒）', 0.005, 30, 0.005],
];

function actionsFor(unit) {
  return [
    ...unit.attacks.map(attack => ({ key: attack.previewKey ?? attack.Id, label: attack.name, clip: attack.clip,
      attack })),
    ...(unit.extraActions ?? []),
    { key: 'move', label: '移动', clip: unit.move },
    { key: 'idle', label: '待机', clip: unit.idle },
    { key: 'fatigue', label: '疲劳', clip: unit.fatigue },
    { key: 'light', label: '轻受击', clip: unit.light },
    { key: 'heavy', label: '重受击', clip: unit.heavy },
    { key: 'death', label: '死亡', clip: unit.death },
    ...(unit.summon ? [
      { key: 'spawn', label: '召唤入场', clip: unit.birth ?? unit.idle, spawn: unit.birth ? 'light' : 'smoke' },
      { key: 'depart', label: '到期撤离', clip: unit.idle, fade: 'out' },
    ] : []),
  ].filter(action => action.clip);
}

const unitById = new Map(catalog.map(unit => [unit.id, unit]));
const formsOf = unit => [unit, ...(unit.forms ?? [])];
// Keep the existing preset keys for default models.
const presetKey = unit => unitById.get(unit.id) === unit ? unit.id : unit.id + '@' + unit.modelId;
const byPresetKey = new Map(catalog.flatMap(formsOf).map(unit => [presetKey(unit), unit]));
const actionById = new Map([...byPresetKey].flatMap(([key, unit]) =>
  actionsFor(unit).map(action => [key + '/' + action.key, action])));
const thumbnailWidth = 172;
const thumbnailHeight = 88;
const allowedFields = new Map([...fields, ...modelFields, ...motionFields, ...echoFields, ...contactFields, ...projectileFields, ...sceneFields, ...blastFields, ...cannonFields]
  .map(field => [field[0], field]));
const initialUnit = catalog.find(unit => unit.recipe === 'Bomber');
const state = {
  unit: initialUnit, actionKey: initialUnit.attacks.find(attack => attack.ranged).Id, category: initialUnit.category, search: '', tier: 0, rangedOnly: false,
  tab: 0, frame: 0, candidate: 0,
  time: 0, playing: false, reaction: 'auto', still: false,
  combat: { seed: Combat.defaultSeed, firstAttack: true, enemies: {} },
  map: 'plain', placement: 'origin', hover: null, board: null, afterMove: false, enemyIndex: 0,
};
let edits = restore();
let scene;
let blastReplay = 0;
let lastTime = 0;
let renderedFrame = -1;
let renderedThumbnails = '';
let holdFrame = false;
let audioCues = [];
const baseAction = () => actionById.get(presetKey(state.unit) + '/' + state.actionKey);
const fieldKey = (group, key) => presetKey(state.unit) + '/' + group + '/' + key;
const heading = (text, className = 'section-title') => element('h3', { textContent: text, className });
const unitTier = unit => unit.components?.length ?? unit.tier;
const unitSubtitle = unit => unit.components?.map(key => component[key]).join(' + ') ??
  (unit.tags.split(';').includes('Hero') ? '英雄' : factionTiers[unitTier(unit)] ?? unit.id);
const unitsIn = category => category === 'summons' ? catalog.filter(unit => unit.summon) :
  factionRosters[category].map(id => unitById.get(id));

function element(tag, props = {}) {
  return Object.assign(document.createElement(tag), props);
}

function button(label, callback, active) {
  const b = element('button', { type: 'button', textContent: label, onclick: callback });
  if (active !== undefined) b.setAttribute('aria-pressed', String(active));
  return b;
}

function notify(text) { $('notice').textContent = text; }

function validValue(field, value) {
  const [, , min, max] = field;
  if (min === 'boolean') return typeof value === 'boolean';
  if (Array.isArray(min)) return Number.isInteger(value) && value >= 0 && value < min.length;
  return typeof value === 'number' && Number.isFinite(value) && value >= min && value <= max;
}

function sanitize(json) {
  if (json?.version !== 1 || !json.edits || typeof json.edits !== 'object' || Array.isArray(json.edits)) {
    throw new Error('预设格式无效');
  }
  const filtered = Object.create(null);
  for (const [key, value] of Object.entries(json.edits)) {
    const [unitId, group, field, extra] = key.split('/');
    const def = allowedFields.get(field);
    if (extra !== undefined || !byPresetKey.has(unitId) || !def || !validValue(def, value)) continue;
    if (group === 'model' && modelFields.includes(def)) filtered[key] = value;
    const [action, index, rest] = group.split(':');
    const reference = actionById.get(unitId + '/' + action);
    if (rest !== undefined || !reference) continue;
    if (cannonFields.includes(def) && !reference.attack?.cannon) continue;
    if (blastFields.includes(def) && !Combat.splashForAttack(byPresetKey.get(unitId), reference.attack)) continue;
    if (index === undefined && !fields.includes(def) && !modelFields.includes(def)) filtered[key] = value;
    if (index !== undefined && /^\d+$/.test(index) && +index < clips[reference.clip].frames.length && fields.includes(def)) filtered[key] = value;
  }
  return filtered;
}

function restore() {
  try { return sanitize(JSON.parse(localStorage.getItem(storageKey))); }
  catch { return Object.create(null); }
}

function persist() {
  try { localStorage.setItem(storageKey, JSON.stringify({ version: 1, edits })); }
  catch { notify('浏览器存储不可用，请导出预设。'); }
  $('edited').textContent = Object.keys(edits).length ? Object.keys(edits).length + ' 项调整' : '项目默认';
}

function setEdit(group, field, value, base) {
  const key = fieldKey(group, field);
  if (value === base) delete edits[key]; else edits[key] = value;
  persist();
}

function getEdit(group, field, fallback, ignore = $('original').checked) {
  return ignore ? fallback : edits[fieldKey(group, field)] ?? fallback;
}

function defaultLayout(unit) {
  return !$('original').checked && unit.previewLayout ? unit.previewLayout : unit;
}

function withLayout(unit) {
  const layout = defaultLayout(unit);
  return { ...unit, teamColor: unit.teamDye ? $('team-dye').value : '', size: getEdit('model', 'size', layout.size),
    facingCenter: getEdit('model', 'facingCenter', layout.facingCenter),
    offset: { x: getEdit('model', 'offset.x', layout.offset.x), y: getEdit('model', 'offset.y', layout.offset.y) } };
}

function withFrames(clip, key) {
  return clip.frames.map((ref, i) => {
    const get = (field, value) => getEdit(key + ':' + i, field, value);
    return { ...ref, x: get('x', ref.x), y: get('y', ref.y), scale: get('scale', ref.scale), seconds: get('seconds', ref.seconds), holdOverride: getEdit(key + ':' + i, 'seconds', null),
      ground: { x: get('ground.x', ref.ground.x ?? 0), y: get('ground.y', ref.ground.y ?? 0) } };
  });
}

function boardPlacement(reset = false, alignAttack = false) {
  const unit = state.unit;
  const enemyCount = 4;
  state.enemyIndex = Math.min(state.enemyIndex, enemyCount - 1);
  const defaults = Board.defaults(unit, target, baseAction().attack, state.map);
  const retained = reset ? null : state.board;
  let origin = retained?.origin ?? defaults.origin;
  if (Board.placementProblem(state.map, origin, unit)) origin = defaults.origin;
  const attack = baseAction().attack;
  const standard = Board.defaults(unit, target, attack, state.map, origin);
  const enemies = Array.from({ length: enemyCount }, (_, i) => retained?.enemies[i] ?? null);
  const chosen = enemies[state.enemyIndex];
  if (alignAttack && attack && chosen) {
    const range = Board.distance(origin, unit, chosen, target);
    if (range < +attack.MinRange || range > +attack.MaxRange) {
      const otherIndex = enemies.findIndex(cell => cell && Board.same(cell, standard.enemy));
      if (otherIndex >= 0) enemies[otherIndex] = chosen;
      enemies[state.enemyIndex] = standard.enemy;
    }
  }
  const occupied = [];
  for (let i = 0; i < enemyCount; i++) {
    const cell = enemies[i];
    if (!cell || Board.placementProblem(state.map, cell, target, [origin], unit) ||
        Board.placementProblem(state.map, cell, target, occupied, target)) {
      enemies[i] = null;
    } else {
      occupied.push(cell);
    }
  }
  const preferred = standard.enemy;
  const walkingRoom = Board.cells(standard.goal, unit);
  const anchor = enemies[state.enemyIndex] ?? preferred;
  for (let i = 0; i < enemyCount; i++) {
    if (enemies[i]) continue;
    const ideal = i === state.enemyIndex ? preferred : anchor;
    const rank = cell => Board.distance(cell, target, ideal, target) +
      (i !== state.enemyIndex && walkingRoom.some(step => Board.same(cell, step)) ? Board.width * Board.height : 0);
    const candidates = Board.tiles.filter(cell => !Board.placementProblem(state.map, cell, target, [origin], unit) &&
      !Board.placementProblem(state.map, cell, target, occupied, target));
    const cell = candidates.sort((a, b) => rank(a) - rank(b))[0];
    enemies[i] = cell;
    occupied.push(cell);
  }
  const reach = Board.reachable(state.map, origin, unit, enemies, target);
  const requested = retained?.goal ?? defaults.goal;
  const goal = reach.get(Board.key(requested))?.cell ??
    [...reach.values()].findLast(entry => entry.cost <= Math.min(unit.stats.Move, 2) && entry.path.length > 0)?.cell ?? origin;
  state.board = { origin, enemies, goal, reach };
}

function placementProblem(cell) {
  const { origin, enemies, reach } = state.board;
  if (state.placement === 'origin') return Board.placementProblem(state.map, cell, state.unit, enemies, target);
  if (state.placement === 'enemy') return Board.placementProblem(state.map, cell, target, [origin], state.unit);
  return Board.placementProblem(state.map, cell, state.unit, enemies, target) ||
    (!reach.has(Board.key(cell)) ? '移动力不足或路径被阻挡。' : '');
}

const coordinates = ({ x, y }) => '(' + x + ', ' + y + ')';
const targetLabel = index => ((state.combat.allies ?? []).includes(index) ? '友军 ' : '敌军 ') + (index + 1);
const placementLabels = { origin: '单位', enemy: '目标', goal: '移动落点' };
const placementCell = mode => mode === 'enemy' ? state.board.enemies[state.enemyIndex] : state.board[mode];

function renderPlacement() {
  $('placement').replaceChildren(...Object.entries(placementLabels).filter(([mode]) => mode !== 'goal' || state.unit.move).map(([mode, label]) =>
    button((mode === 'origin' && state.unit.summon ? '召唤物' : label) + ' ' + coordinates(placementCell(mode)), () => {
      state.placement = mode;
      state.hover = null;
      renderPlacement();
      showBoardStatus();
    }, state.placement === mode)));
  const menu = $('enemy-choice');
  menu.replaceChildren(...state.board.enemies.map((cell, index) =>
    element('option', { value: index, textContent: targetLabel(index) + ' ' + coordinates(cell) })));
  menu.value = String(state.enemyIndex);
}

function showBoardStatus() {
  const { route, goal, reach } = scene.board;
  if (state.hover) {
    const problem = placementProblem(state.hover);
    const entry = reach.get(Board.key(state.hover));
    $('scene').textContent = coordinates(state.hover) + ' ' + Board.terrainName(state.map, state.hover) +
      (problem ? ' · ' + problem : state.placement === 'goal' ? ' · 消耗 ' + entry.cost + ' 移动力'
        : state.placement === 'enemy' && state.board.enemies.some(cell => Board.same(cell, state.hover))
          ? ' · 选择单位' : ' · 可放置');
    return;
  }
  $('scene').textContent = scene.action.attack
    ? '占地距离 ' + scene.range + ' 格 · ' + (scene.legalAttack
      ? '射程内' + (scene.splash ? ' · 溅射 ' + scene.splash.indices.length + ' 个' : '')
      : scene.action.attack.healing && !scene.primaryIsAlly ? '选择友军作为治疗目标'
        : !scene.action.attack.healing && scene.primaryIsAlly ? '选择敌军作为主目标' : '超出当前作用距离')
    : scene.action.key === 'move' && !state.still
      ? '路径 ' + route.length + ' 步 · 移动力 ' + reach.get(Board.key(goal)).cost + '/' + state.unit.stats.Move
      : '点击棋格设置' + placementLabels[state.placement];
}

function resetSceneTime() {
  setPlaying(false);
  state.time = state.frame = 0;
  holdFrame = false;
}

function placeOnBoard(cell) {
  const problem = placementProblem(cell);
  if (problem) { notify(problem); return; }
  resetSceneTime();
  if (state.placement === 'enemy') {
    const index = state.board.enemies.findIndex(enemy => Board.same(enemy, cell));
    if (index >= 0) state.enemyIndex = index;
    else state.board.enemies[state.enemyIndex] = cell;
  } else {
    state.board[state.placement] = cell;
  }
  boardPlacement();
  recalculate();
  refreshCurrentFrame();
  renderPlacement();
  renderInspector();
  notify(placementLabels[state.placement] + '已设为 ' + coordinates(cell));
}

function settingsFor(clip, cannon) {
  const defaults = {
    'Motion.Enabled': false, 'Motion.HoldEnd': false, 'Motion.FromDistance': 0, 'Motion.ToDistance': 0,
    'Motion.Delay': 0, 'Motion.Duration': 1, 'Motion.Direction': clip.kind === 1 ? 3 : 2, 'Motion.Ease': 2,
    'Echo.Enabled': false, 'Echo.Delay': 0, 'Echo.Duration': 1, 'Echo.FromScale': 1, 'Echo.ToScale': 1,
    'Echo.FromAlpha': 0, 'Echo.ToAlpha': 0, 'Echo.Ease': 2, 'Echo.AlphaEase': 0,
  };
  return { ...defaults, ...clip.settings, ...(cannon ? CannonEffects.recoil : {}) };
}

function recalculate() {
  const selected = baseAction(), key = selected.key, base = clips[selected.clip], unit = withLayout(state.unit);
  const get = (id, value) => getEdit(key, id, value);
  const settings = Object.fromEntries(Object.entries(settingsFor(base, selected.attack?.cannon)).map(([id, value]) => [id, get(id, value)]));
  const low = get('idleA', base.interval.x), high = get('idleB', base.interval.y);
  const tether = base.tetherOrigin ?? base.launch;
  const frames = selected.spawn === 'smoke' ? withFrames(base, 'idle').slice(0, 1) : withFrames(base, key);
  const clip = { ...base, frames, settings, contact: get('contact', base.contact),
    interval: { x: Math.min(low, high), y: Math.max(low, high) },
    launch: { x: get('launch.x', base.launch.x), y: get('launch.y', base.launch.y) },
    tetherOrigin: base.tetherOrigin || get('tetherOrigin.x', null) !== null || get('tetherOrigin.y', null) !== null
      ? { x: get('tetherOrigin.x', tether.x), y: get('tetherOrigin.y', tether.y) } : null };
  const action = { ...selected };
  if (action.attack?.cannon) {
    action.cannon = { ...action.attack.cannon,
      ...Object.fromEntries(Object.entries(CannonEffects.defaults).map(([id, value]) => [id, get('cannon.' + id, value)])) };
  }
  if (Combat.splashForAttack(unit, action.attack)) {
    action.blast = Object.fromEntries(Object.entries(ChainBlast.defaults).map(([key, value]) => [key, get('blast.' + key, value)]));
  }
  if (action.attack?.projectile) {
    const values = { ...action.attack.projectile };
    for (const name of ['Speed', 'ArcHeight', 'Gravity', 'Size', 'SpinSpeed']) values[name] = get(name, +values[name]);
    action.attack = { ...action.attack, projectile: values };
  }
  const idle = clips[unit.idle];
  const move = clips[unit.move];
  const sceneClips = { ...clips, [unit.idle]: { ...idle, frames: withFrames(idle, 'idle') },
    ...(move ? { [unit.move]: { ...move, frames: withFrames(move, 'move') } } : {}) };
  const { origin, enemies, goal, reach } = state.board;
  const route = reach.get(Board.key(goal)).path;
  const attackOrigin = state.afterMove ? goal : origin;
  scene = Preview.plan(unit, clip, action, state.candidate, { ...state.combat, reaction: state.reaction, blastReplay },
    $('mirror').checked, get('variation', 0.5),
    target, sceneClips, { origin, enemies, enemyIndex: state.enemyIndex, goal, reach, route, attackOrigin,
      map: state.map, afterMove: state.afterMove }, state.still);
  refreshAudioCues();
  state.time = Preview.clamp(state.time, 0, scene.duration);
  $('scrub').max = scene.duration;
  $('play').disabled = !!action.attack && !scene.legalAttack || action.key === 'move' && !state.still && !route.length;
  $('restart').disabled = $('play').disabled;
  showBoardStatus();
  renderMarkers();
  updateTimeline();
  renderFrames();
}

function renderUnits() {
  const group = unitsIn(state.category);
  const hasRanged = unit => formsOf(unit).some(form => form.attacks.some(attack => attack.ranged));
  const shown = group.filter(unit => (!state.tier || unitTier(unit) === state.tier) &&
    (!state.rangedOnly || hasRanged(unit)) &&
    [unit.name, unit.id, unitSubtitle(unit), ...formsOf(unit).map(form => form.modelId)].some(value => value.toLowerCase().includes(state.search)));
  $('count').textContent = shown.length + ' / ' + group.length;
  const rows = shown.map(unit => {
    const b = button('', () => {
      const forms = formsOf(unit);
      const match = state.search && forms.find(form => form.modelId.toLowerCase() === state.search);
      const ranged = state.rangedOnly && forms.find(form => form.attacks.some(attack => attack.ranged));
      chooseUnit(match || ranged || (unit.id === state.unit.id ? state.unit : unit));
    }, state.unit.id === unit.id);
    b.className = 'unit-row';
    const names = element('span');
    names.append(element('strong', { textContent: unit.name }), element('small', {
      textContent: unitSubtitle(unit) + (hasRanged(unit) ? ' · 远程' : ''),
    }));
    b.append(element('img', { src: unit.portrait, alt: '', loading: 'lazy' }), names);
    return b;
  });
  $('units').replaceChildren(...(rows.length ? rows : [element('p', { textContent: '没有匹配的单位。', className: 'empty' })]));
}

function chooseUnit(unit) {
  const switching = unit.id === state.unit.id && unit.modelId !== state.unit.modelId;
  state.unit = unit;
  if (!unit.move) {
    state.afterMove = false;
    if (state.placement === 'goal') state.placement = 'origin';
  }
  const actions = actionsFor(unit);
  const previousLabel = scene.action.label;
  const ranged = actions.find(action => action.attack?.ranged);
  const sameAction = actions.find(action => action.key === state.actionKey);
  const sameLabel = actions.find(action => action.label === previousLabel);
  const next = switching ? sameAction ?? sameLabel ?? actions.find(action => action.key === 'idle')
    : (state.rangedOnly ? ranged : sameLabel) ?? ranged;
  selectAction(next ?? actions[0], true);
  renderUnits();
}

function selectAction(action, unitChanged = false) {
  setPlaying(false);
  state.actionKey = action.key;
  state.frame = state.candidate = state.time = 0;
  if (action.key === 'move') state.placement = 'goal';
  else if (action.attack) state.placement = 'enemy';
  state.hover = null;
  holdFrame = false;
  renderedFrame = -1;
  if (unitChanged) renderUnitHeader();
  renderActions();
  boardPlacement(false, !!action.attack);
  recalculate();
  renderPlacement();
  renderInspector();
}

function renderUnitHeader() {
  const forms = formsOf(unitById.get(state.unit.id));
  const selector = $('unit-form');
  $('form-control').hidden = forms.length < 2;
  selector.replaceChildren(...forms.map(form => element('option', {
    value: form.modelId, textContent: form.form, title: form.modelId,
  })));
  selector.value = state.unit.modelId;
  selector.onchange = () => chooseUnit(forms[selector.selectedIndex]);
  $('recipe').textContent = state.unit.summon
    ? summonTiers[unitTier(state.unit)] + ' / ' + unitSubtitle(state.unit)
    : factions[state.category] + ' / ' + unitSubtitle(state.unit);
  $('team-dye-control').hidden = !state.unit.teamDye;
  $('unit-name').textContent = state.unit.name;
  $('footprint').textContent = state.unit.footprint.join(' × ') + ' 格';
  $('brand-icon').src = catalog[0].portrait;
}

function renderActions() {
  $('actions').replaceChildren(...actionsFor(state.unit).map(action =>
    button(action.label, () => selectAction(action), action.key === state.actionKey)));
}

function renderFrames() {
  const { clip, action, unit, left } = scene;
  const signature = JSON.stringify([unit.modelId, unit.size, unit.offset, unit.facingCenter, action.key, left, unit.teamColor,
    clip.frames.map(frame => [frame.key, frame.scale, frame.rasterPadding, frame.x, frame.y, frame.uv])]);
  if (signature === renderedThumbnails) return;
  renderedThumbnails = signature;

  // Use one camera for the unit across all actions, including when adjusting a frame.
  const base = { ...state.unit, ...defaultLayout(state.unit) };
  const cameraHeight = actionsFor(base).reduce((height, entry) => {
    for (const frame of clips[entry.clip].frames) {
      const x = base.offset.x + frame.x * base.size / 46;
      const y = base.offset.y + frame.y * base.size / 46;
      const edge = base.size * frame.scale * (1 + 2 * (frame.rasterPadding ?? 0));
      const reachX = Math.max(Math.abs(x), Math.abs(2 * base.facingCenter - x));
      height = Math.max(height, edge + 2 * Math.abs(y), (edge + 2 * reachX) * thumbnailHeight / thumbnailWidth);
    }
    return height;
  }, 46) * 1.05;
  const candidates = action.attack && !clip.playSequence;
  $('frame-heading').textContent = candidates ? '候选姿态' : action.spawn === 'smoke' ? '待机引用' : '动作帧';
  $('frame-count').textContent = clip.frames.length + ' 帧';
  $('frames').replaceChildren(...clip.frames.map((frame, index) => {
    const b = button('', () => jumpToFrame(index), state.frame === index);
    b.className = 'frame';
    b.title = frame.key;
    b.setAttribute('aria-label', (candidates ? '候选姿态 ' : '帧 ') + (index + 1));
    const thumbnail = element('canvas', { width: thumbnailWidth, height: thumbnailHeight });
    thumbnail.setAttribute('aria-hidden', 'true');
    b.append(thumbnail, element('span', { textContent: action.spawn === 'smoke' ? '待机 A' : '帧 ' + (index + 1) }));
    Preview.thumbnail(thumbnail, unit, frame, left, cameraHeight);
    return b;
  }));
  $('prev').disabled = clip.frames.length < 2;
  $('next').disabled = clip.frames.length < 2;
}

function jumpToFrame(index) {
  const selected = (index + scene.clip.frames.length) % scene.clip.frames.length;
  setPlaying(false);
  state.frame = selected;
  const candidates = scene.action.attack && !scene.clip.playSequence;
  if (candidates) { state.candidate = selected; recalculate(); }
  state.time = Math.min(scene.duration, scene.preparation + scene.starts[candidates ? 0 : selected]);
  holdFrame = true;
  refreshCurrentFrame();
  updateTimeline();
}

function refreshCurrentFrame() {
  if (renderedFrame === state.frame) return;
  renderedFrame = state.frame;
  [...$('frames').children].forEach((b, i) => b.setAttribute('aria-pressed', String(i === state.frame)));
  if (state.tab === 0 && !$('inspector-body').contains(document.activeElement)) renderInspector();
}

function setTime(seconds) {
  setPlaying(false);
  holdFrame = false;
  state.time = Preview.clamp(seconds, 0, scene.duration);
  state.frame = Preview.frameAt(scene, state.time);
  refreshCurrentFrame();
  updateTimeline();
}

function renderMarkers() {
  const firstPath = scene.blastWaves.find(pulse => pulse.step === ChainBlast.steps);
  const pathPulses = firstPath ? scene.blastWaves.filter(pulse => pulse.step > 0 && Board.same(pulse.cell, firstPath.cell))
    .slice(0, ChainBlast.steps) : [];
  const secondary = scene.blast && scene.hitTimes[0]?.find(hit => hit.index !== scene.board.enemyIndex);
  const lastPrimary = scene.hitTimes.at(-1)?.find(hit => hit.index === scene.board.enemyIndex);
  const multiStrike = +scene.action.attack?.Strikes > 1;
  const markers = scene.action.attack ? scene.legalAttack ? [
    ...(scene.preparation ? [['移动起点', 0], ['移动终点', scene.preparation]] : []),
    ...(multiStrike ? scene.impacts.flatMap((impact, i) => {
      const label = '第 ' + (i + 1) + ' 击';
      return [
        ...(scene.flights[i] ? [[label + '出手', scene.preparation + scene.releases[i]]] : []),
        [label + '命中', scene.preparation + impact],
      ];
    }) : [
      ...(!scene.cannon && scene.groundStrike === undefined && (!scene.blast || scene.path)
        ? [[scene.path ? '出手' : '接触', scene.preparation + scene.releases[0]]] : []),
      [scene.cannon ? '开炮 / 即时命中' : scene.groundStrike !== undefined ? '插地命中' : scene.blast ? '主击 / 中心起爆'
        : scene.splash?.indices.length ? '命中 + 溅射' : scene.action.attack.healing ? '治疗生效' : '首次命中', scene.preparation + scene.impact],
    ]),
    ...(scene.blast ? [
      ...pathPulses.map(pulse => [
        pulse.step === ChainBlast.steps ? '传播抵达邻格' : '传播第 ' + pulse.step + ' 段',
        scene.preparation + pulse.time,
      ]),
      ...(secondary ? [['邻格受击', scene.preparation + secondary.time]] : []),
    ] : []),
    ...(lastPrimary ? [[scene.action.attack.healing ? '治疗效果结束' : '主目标受击结束', scene.preparation +
      AttackTimeline.ReactionAt(lastPrimary.time, lastPrimary.feedbackSeconds)]] : []),
    ...scene.flights.filter(flight => flight?.returnAt != null)
      .map(flight => ['回收', scene.preparation + flight.returnAt]),
  ] : [] : scene.action.spawn === 'light' ? [['征召白光', 0], ['回到待机', scene.spawnPoseEnd]] :
    scene.action.spawn === 'smoke' ? [['烟雾展开', 0], ['开始现身', BirthSmoke.revealStart], ['烟雾消散', scene.duration]] :
    scene.action.fade ? [['开始撤离', 0]] :
    scene.action.key === 'move' && !scene.still && scene.moveDuration > 0 ? [['移动起点', 0], ['移动终点', scene.moveDuration]] : [];
  $('markers').replaceChildren(...markers.sort((a, b) => a[1] - b[1]).map(([name, time]) =>
    button(name + ' ' + time.toFixed(2) + ' s', () => setTime(time))));
}

function inputFor(field, group, base) {
  const [key, title, min, max, step] = field;
  const value = getEdit(group, key, base);
  const label = element('label', { textContent: title });
  const input = Array.isArray(min)
    ? element('select')
    : element('input', { type: min === 'boolean' ? 'checkbox' : 'number', min, max, step });
  if (Array.isArray(min)) input.append(...min.map((text, i) => element('option', { textContent: text, value: i })));
  if (min === 'boolean') input.checked = value; else input.value = value;
  input.disabled = $('original').checked;
  input.addEventListener('focus', () => { if (state.playing) setPlaying(false); });
  const change = (event) => {
    const next = min === 'boolean' ? input.checked : input.value === '' ? NaN : Number(input.value);
    if (!validValue(field, next)) {
      if (event.type === 'input') return;
      input.value = getEdit(group, key, base);
      notify('此项数值超出范围。');
      return;
    }
    setEdit(group, key, next, base);
    recalculate();
  };
  input.addEventListener('input', change);
  input.addEventListener('change', change);
  label.append(input);
  return label;
}

function fieldGrid(group, definitions, values) {
  const grid = element('div', { className: 'field-grid' });
  grid.append(...definitions.map(def => inputFor(def, group, values[def[0]])));
  return grid;
}

function dataList(data) {
  const list = element('dl', { className: 'data-list' });
  list.append(...data.flatMap(([key, value]) => [element('dt', { textContent: key }), element('dd', { textContent: value })]));
  return list;
}

function localToggle(text, checked, onChange) {
  const label = element('label', { textContent: text });
  label.prepend(element('input', { type: 'checkbox', checked, onchange: event => onChange(event.target.checked) }));
  return label;
}

function renderInspector() {
  const { action, clip, unit } = scene;
  const base = clips[action.clip], ref = base.frames[state.frame] ?? base.frames[0];
  $('inspector-tabs').replaceChildren(...tabs.map((name, i) => button(name, () => {
    state.tab = i;
    renderInspector();
  }, i === state.tab)));
  const pane = $('inspector-body');
  pane.replaceChildren();
  $('reset').disabled = state.tab === 2 || (state.tab !== 3 && $('original').checked);
  $('reset').textContent = ['恢复当前帧与模型', '恢复当前演出', '恢复当前演出', '重置战斗参数'][state.tab];
  if (state.tab === 3) {
    renderCombat(pane);
    return;
  }
  if (state.tab === 0) {
    pane.append(heading('帧 ' + (state.frame + 1)), element('p', { className: 'meta-line', textContent: ref.key }),
      fieldGrid(action.key + ':' + state.frame, action.key === 'move' ? fields : fields.slice(0, 4), {
        ...ref, seconds: base.kind === 3 ? (base.interval.x + base.interval.y) / 2 : ref.seconds, 'ground.x': ref.ground.x ?? 0, 'ground.y': ref.ground.y ?? 0,
      }),
      heading('模型配准'), fieldGrid('model', modelFields, {
        size: defaultLayout(state.unit).size, 'offset.x': defaultLayout(state.unit).offset.x,
        'offset.y': defaultLayout(state.unit).offset.y, facingCenter: defaultLayout(state.unit).facingCenter,
      }),
      heading('正式动画资源'), element('p', { className: 'meta-line', textContent: base.path }));
    if (action.key === 'light' && base.group !== unit.hitGroup) {
      pane.append(element('p', { textContent: '该轻受击素材单独登记，正式模型的受击组没有引用它。' }));
    }
    if (action.key === 'death' && state.unit.death === state.unit.heavy) pane.append(element('p', { textContent: '死亡复用重受击姿态，并随演出淡出。' }));
    return;
  }
  if (state.tab === 1) {
    pane.append(heading('场景'));
    if (action.attack) {
      const select = element('select', { onchange: event => {
        resetSceneTime(); state.reaction = event.target.value; recalculate();
      } });
      for (const [value, text] of [['auto', '按伤害结算'], ['light', '预演轻受击'], ['heavy', '预演重受击'], ['death', '预演致死']]) {
        select.append(element('option', { value, textContent: text }));
      }
      select.value = state.reaction;
      const type = element('label', { textContent: '目标反应' });
      type.append(select);
      const grid = element('div', { className: 'field-grid' });
      grid.append(type);
      pane.append(grid);
      if (unit.move) pane.append(localToggle('移动后攻击', state.afterMove, value => {
        setPlaying(false);
        state.time = 0;
        holdFrame = false;
        state.afterMove = value;
        recalculate();
        renderInspector();
      }));
      pane.append(dataList([['正式射程', action.attack.MinRange + '–' + action.attack.MaxRange + ' 格'],
        ['占地距离', scene.range + ' 格'],
        [action.attack.healing ? '治疗量' : '攻击伤害', action.attack.DamageMin + '–' + action.attack.DamageMax], ['攻击次数', action.attack.Strikes],
        ['装填', action.attack.ReloadTurns + ' 回合']]),
        heading('出手'), fieldGrid(action.key, contactFields, base));
      const splash = scene.splashRule;
      if (splash) pane.append(dataList([
        ['溅射范围', splash.radius + ' 格'],
        ['溅射倍率', Math.round(splash.multiplier * 100) + '%'],
        ['溅射对象', scene.splash?.indices.map(targetLabel).join('、') || '无'],
      ]));
      if (splash)
        pane.append(heading('连环爆炸'), fieldGrid(action.key, blastFields, blastBase));
    }
    if (action.key === 'move') {
      pane.append(dataList([['可用移动力', unit.stats.Move],
        ['路径移动力', scene.board.reach.get(Board.key(scene.board.goal)).cost],
        ['路径步数', scene.board.route.length]]),
      localToggle('原地查看步态', state.still, value => {
        setPlaying(false);
        state.time = 0;
        holdFrame = false;
        state.still = value;
        recalculate();
      }));
    }
    if (clip.kind === 3 && !action.fade && !action.spawn) {
      pane.append(fieldGrid(action.key, sceneFields, { idleA: base.interval.x, idleB: base.interval.y }),
        element('p', { textContent: '待机默认用项目间隔的中值回放。帧配准页可为单帧设置独立时长。' }));
    }
    if (action.fade) pane.append(element('p', { textContent: '使用待机姿态，沿召唤事件时钟渐变透明度。' }));
    if (action.spawn) pane.append(dataList([['入场效果', action.spawn === 'light' ? '征召白光' : '游荡者烟团'],
      ['入场姿态', action.spawn === 'light' ? '欢呼' : '待机']]));
    if (action.attack || clip.kind === 1) {
      const defaults = settingsFor(base, scene.cannon);
      pane.append(heading('动作位移'), fieldGrid(action.key, motionFields, defaults),
        heading('姿态残影'), fieldGrid(action.key, echoFields, defaults));
    }
    if (scene.cannon) {
      pane.append(heading('炮口与命中'), fieldGrid(action.key, projectileFields.slice(0, 2), {
        'launch.x': base.launch.x, 'launch.y': base.launch.y,
      }), fieldGrid(action.key, cannonFields, cannonBase));
    } else if (scene.groundStrike !== undefined) {
      pane.append(heading('插地投射物'), element('p', { textContent: '箭身大小随模型和攻击帧缩放。' }));
    } else if (action.attack?.projectile) {
      const projectile = action.attack.projectile;
      const tether = base.tetherOrigin ?? base.launch;
      const defs = projectileFields.filter(([key]) => !key.startsWith('tetherOrigin') || projectile.tether)
        .filter(([key]) => key !== 'variation' || +projectile.Gravity > 0);
      pane.append(heading('投射物 · ' + projectile.Id), fieldGrid(action.key, defs, {
        ...Object.fromEntries(['Speed', 'ArcHeight', 'Gravity', 'Size', 'SpinSpeed'].map(key => [key, +baseAction().attack.projectile[key]])),
        'launch.x': base.launch.x, 'launch.y': base.launch.y, 'tetherOrigin.x': tether.x, 'tetherOrigin.y': tether.y, variation: 0.5,
      }));
    }
    return;
  }
  pane.append(heading(unit.name), element('p', { textContent: unit.description }),
    dataList([['生命', unit.stats.Hp], ['护盾', unit.stats.Shield], ['护甲', unit.stats.Armor], ['移动力', unit.stats.Move],
      ['人口占用', unit.stats.Supply], ['占地', unit.footprint.join(' × ')],
      ...(unit.summon ? [['召唤 SP', unit.summonSkill.SpCost], ['冷却', unit.summonSkill.Cooldown + ' 回合'],
        ['基础寿命', unit.summon.Lifetime + ' 回合']] : [])]), heading(unit.summon ? '被动技能' : '技能'));
  if (!unit.skills.length) pane.append(element('p', { textContent: '无' }));
  for (const skill of unit.skills) {
    pane.append(element('strong', { textContent: skill.name }), element('p', { textContent: skill.description }));
  }
  pane.append(heading('单位 ID'), element('p', { className: 'meta-line', textContent: unit.id }));
  pane.append(heading('模型 ID'), element('p', { className: 'meta-line', textContent: unit.modelId }));
}

function renderCombat(pane) {
  const index = state.enemyIndex;
  const initial = Combat.startingTarget(target, state.combat.enemies[index]);
  const results = element('div');
  const change = update => {
    resetSceneTime();
    update();
    recalculate();
    renderCombatResult(results, index);
  };
  const numberField = (label, value, min, max, assign) => {
    const wrapper = element('label', { textContent: label });
    const input = element('input', { type: 'number', value, min, max, step: 1 });
    let committed = value;
    input.oninput = () => {
      const next = Number(input.value);
      if (!input.value || !Number.isInteger(next) || next < min || next > max || next === committed) return;
      committed = next;
      change(() => assign(next));
    };
    input.onchange = () => { input.value = committed; };
    wrapper.append(input);
    return wrapper;
  };
  const editTarget = key => value => {
    (state.combat.enemies[index] ??= {})[key] = value;
  };
  const settings = element('div', { className: 'field-grid' });
  settings.append(
    numberField('生命', initial.hp, 1, initial.maxHp, editTarget('hp')),
    numberField('护甲', initial.armor, 0, 999, editTarget('armor')),
    numberField('护盾', initial.shield, 0, 999, editTarget('shield')),
    numberField('临时护盾', initial.temporary, 0, 999, editTarget('temporary')),
  );
  const rollPane = element('div', { className: 'field-grid' });
  rollPane.append(numberField('随机种子', state.combat.seed, 0, 0xFFFFFFFF, value => { state.combat.seed = value; }),
    button('换一组掷骰', () => {
      change(() => { state.combat.seed = (state.combat.seed + 1) >>> 0; });
      renderInspector();
    }));
  const allied = scene.allies.includes(index);
  pane.append(heading(targetLabel(index) + ' · ' + target.name),
    localToggle('设为友军', allied, value => {
      change(() => {
        const allies = (state.combat.allies ?? []).filter(slot => slot !== index);
        if (value) allies.push(index);
        state.combat.allies = allies;
      });
      renderPlacement();
      renderInspector();
    }), settings,
    heading('攻击掷骰'), rollPane,
    localToggle('本类攻击首次使用', state.combat.firstAttack, value => change(() => { state.combat.firstAttack = value; })), results);
  renderCombatResult(results, index);
}

function renderCombatResult(pane, index) {
  pane.replaceChildren();
  if (!scene.combat) return;
  const { layers, rolls } = scene.combat;
  pane.append(heading('本次结算'), dataList([
    ['优势 / 劣势层数', layers.advantage + ' / ' + layers.disadvantage],
    ['伤害掷骰', rolls.join('、')],
  ]));
  const reactionText = { light: '轻受击', heavy: '重受击', death: '致死' };
  for (const hit of scene.hitTimes.flat()) {
    pane.append(heading(targetLabel(hit.index) + (hit.index === index ? ' · 主目标' : scene.allies.includes(hit.index) ? ' · 友伤' : ' · 溅射')),
      dataList([['受击时间', (scene.preparation + hit.time).toFixed(3) + ' s'],
        ['减伤前伤害', Number(hit.amount.toFixed(2))], ['总护甲', hit.armor],
        ['临时护盾 / 护盾损失', hit.temporaryLoss + ' / ' + hit.shieldLoss],
        [hit.healing != null ? '生命恢复 / 剩余' : '生命损失 / 剩余', (hit.healing ?? hit.hpLoss) + ' / ' + hit.after.hp],
        ['演出', reactionText[hit.reaction] + (hit.manual ? '（手动）' : '')]]));
  }
}

function updateTimeline() {
  $('scrub').value = state.time;
  $('clock').textContent = state.time.toFixed(2) + ' / ' + scene.duration.toFixed(2) + ' s';
  $('zoom-value').textContent = Number($('zoom').value).toFixed(2) + '×';
}

function setPlaying(value) {
  if (value && $('play').disabled) return;
  if (value && state.time >= scene.duration - 0.000001) state.time = 0;
  if (value) {
    holdFrame = false;
    $('audio-status').textContent = '';
    if (state.time === 0) {
      resampleBlast();
      playCues(-1, 0);
    }
  } else {
    WorkbenchAudio.stop();
  }
  state.playing = value;
  $('play').textContent = value ? '暂停' : '播放';
}

function resampleBlast() {
  if (!scene.blastWaves.length || scene.blast.fixedPositions) return;
  blastReplay++;
  recalculate();
}

function refreshAudioCues() {
  const isWarfireThrow = scene.action.attack?.Id === 'Goblin_GrizzikFusion_WarfireRanger_Ranged';
  const isAnchorThrow = scene.action.attack?.Id === 'Goblin_GrizzikFusion_OgreBattleAnchor_Ranged';
  $('bow-release-controls').hidden = !state.unit.summon && !scene.action.attack?.ranged;
  $('bomb-release-controls').hidden = !isWarfireThrow;
  $('anchor-impact-controls').hidden = !isAnchorThrow;
  const bombSound = isWarfireThrow ? bombSounds[$('bomb-sound').value] : undefined;
  const anchorSound = isAnchorThrow ? anchorSounds[$('anchor-sound').value] : undefined;
  audioCues = WorkbenchAudio.schedule(scene, bowSounds[$('bow-sound').value], bombSound, anchorSound);
  WorkbenchAudio.prime(audioCues);
  refreshAudioControls();
}

function refreshAudioControls() {
  const volume = Number($('audio-volume').value);
  const enabled = $('audio-enabled').checked;
  WorkbenchAudio.configure(enabled, volume / 100);
  $('audio-meter').textContent = volume + '%';
  $('audition').disabled = !enabled || volume === 0 || audioCues.length === 0;
  $('audition-bow').disabled = !enabled || volume === 0;
  $('audition-bomb').disabled = !enabled || volume === 0;
  $('audition-anchor').disabled = !enabled || volume === 0 ||
    ($('anchor-sound').value === 'original' && !audioCues.some(cue => cue.label === '主目标受击'));
  $('audition').title = audioCues.length ? '试听距播放头最近的一组音效' : '当前动作没有可播放的正式音效';
  $('audio-status').textContent = '';
}

function audioError(error) {
  $('audio-status').textContent = error.name === 'NotAllowedError' ? '浏览器限制音频播放，请点「试听音效」' : '音频文件无法播放';
}

function playCues(from, to) {
  WorkbenchAudio.play(audioCues.filter(cue => cue.time > from && cue.time <= to), audioError);
}

function audition() {
  if (!audioCues.length) return;
  const nearest = audioCues.reduce((a, b) => Math.abs(a.time - state.time) <= Math.abs(b.time - state.time) ? a : b);
  const group = audioCues.filter(cue => Math.abs(cue.time - nearest.time) < 0.000001);
  setTime(nearest.time);
  $('audio-status').textContent = nearest.label + (group.length > 1 ? '等 ' + group.length + ' 个音效' : '');
  WorkbenchAudio.play(group, audioError);
}

function auditionSample(sample) {
  setPlaying(false);
  WorkbenchAudio.stop();
  $('audio-status').textContent = sample.label;
  WorkbenchAudio.play([{ url: sample.url, time: 0, gain: sample.gain ?? 0.65 }], audioError);
}

function tick(now) {
  const delta = Math.min(0.1, (now - lastTime) / 1000);
  lastTime = now;
  if (state.playing) {
    const previous = state.time;
    state.time += delta * Number($('speed').value);
    if (state.time >= scene.duration) {
      playCues(previous, scene.duration);
      if ($('loop').checked) {
        state.time %= scene.duration;
        resampleBlast();
        playCues(-1, state.time);
      }
      else { state.time = scene.duration; state.playing = false; $('play').textContent = '播放'; }
    } else playCues(previous, state.time);
    state.frame = Preview.frameAt(scene, state.time);
    refreshCurrentFrame();
    updateTimeline();
  }
  Preview.draw(scene, state.time, {
    grid: $('grid').checked, ghost: $('ghost').checked, zoom: Number($('zoom').value),
    mode: state.placement, hover: state.hover, invalid: state.hover && !!placementProblem(state.hover),
    frame: holdFrame ? state.frame : null,
  });
  requestAnimationFrame(tick);
}

function renderFilters() {
  const labels = state.category === 'summons' ? summonTiers : factionTiers;
  $('filters').replaceChildren(...labels.map((name, index) => button(name, () => {
    state.tier = index;
    renderFilters();
    renderUnits();
  }, state.tier === index)));
}

function start() {
  $('coverage').textContent = totals.units + ' 个单位 · ' + totals.appearances + ' 种形态 · ' + totals.clips + ' 个动画配置 · ' + totals.frames + ' 个帧条目';
  const group = $('unit-category');
  group.replaceChildren(...Object.entries(factions).map(([value, name]) => element('option', { value, textContent: name })));
  group.value = state.category;
  group.onchange = () => {
    state.category = group.value;
    state.tier = 0;
    state.search = $('search').value = '';
    state.rangedOnly = false;
    $('ranged-filter').setAttribute('aria-pressed', 'false');
    state.unit = state.category === initialUnit.category ? initialUnit : unitsIn(state.category)[0];
    selectAction(actionsFor(state.unit).find(action => action.key === 'idle'), true);
    renderFilters();
    renderUnits();
  };
  const colorNames = ['绯红', '青绿', '蓝色', '紫色', '金色', '橙色', '银灰', '石板灰'];
  const dye = $('team-dye');
  dye.replaceChildren(element('option', { value: '', textContent: '原色' }),
    ...teamColors.map((value, index) => element('option', { value, textContent: colorNames[index] ?? value })));
  dye.onchange = recalculate;
  $('loop').checked = false;
  $('audio-enabled').checked = true;
  $('audio-enabled').onchange = refreshAudioControls;
  $('audio-volume').oninput = refreshAudioControls;
  $('audition').onclick = audition;
  $('bow-sound').replaceChildren(...Object.entries(bowSounds).map(([value, sample]) =>
    element('option', { value, textContent: sample.label })));
  $('bow-sound').value = 'joedines';
  $('bow-sound').onchange = () => {
    WorkbenchAudio.stop();
    refreshAudioCues();
  };
  $('audition-bow').onclick = () => auditionSample(bowSounds[$('bow-sound').value]);
  $('bomb-sound').replaceChildren(...Object.entries(bombSounds).map(([value, sample]) =>
    element('option', { value, textContent: sample.label })));
  $('bomb-sound').value = 'short';
  $('bomb-sound').onchange = () => {
    WorkbenchAudio.stop();
    refreshAudioCues();
  };
  $('audition-bomb').onclick = () => auditionSample(bombSounds[$('bomb-sound').value]);
  $('anchor-sound').replaceChildren(...Object.entries(anchorSounds).map(([value, sample]) =>
    element('option', { value, textContent: sample.label })));
  $('anchor-sound').value = 'heavy-metal-thud';
  $('anchor-sound').onchange = () => {
    WorkbenchAudio.stop();
    refreshAudioCues();
  };
  $('audition-anchor').onclick = () => {
    const sample = anchorSounds[$('anchor-sound').value];
    const cue = sample.url ? sample : audioCues.find(entry => entry.label === '主目标受击');
    if (cue) auditionSample(cue);
  };
  $('ranged-filter').onclick = () => {
    state.rangedOnly = !state.rangedOnly;
    $('ranged-filter').setAttribute('aria-pressed', String(state.rangedOnly));
    renderUnits();
  };
  boardPlacement(true);
  const canvas = $('preview');
  const pointerCell = event => {
    const bounds = canvas.getBoundingClientRect();
    return Preview.cellAt(event.clientX - bounds.left, event.clientY - bounds.top, Number($('zoom').value));
  };
  canvas.onpointermove = event => {
    const cell = pointerCell(event);
    if (!cell && !state.hover || cell && state.hover && Board.same(cell, state.hover)) return;
    state.hover = cell;
    showBoardStatus();
  };
  canvas.onpointerleave = () => { state.hover = null; showBoardStatus(); };
  canvas.onclick = event => {
    const cell = pointerCell(event);
    if (cell) placeOnBoard(cell);
  };
  canvas.onkeydown = event => {
    const delta = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] }[event.key];
    if (delta) {
      const cell = state.hover ?? placementCell(state.placement);
      const next = { x: cell.x + delta[0], y: cell.y + delta[1] };
      if (Board.inBounds(next)) state.hover = next;
      event.preventDefault();
      event.stopPropagation();
      showBoardStatus();
    } else if (event.key === 'Enter' && state.hover) {
      event.preventDefault();
      placeOnBoard(state.hover);
    }
  };
  const resetBoard = reset => {
    setPlaying(false);
    state.time = state.frame = 0;
    state.hover = null;
    holdFrame = false;
    if (reset) { state.afterMove = false; state.enemyIndex = 0; }
    boardPlacement(reset);
    recalculate();
    renderPlacement();
    refreshCurrentFrame();
    renderInspector();
  };
  $('board-map').onchange = event => { state.map = event.target.value; resetBoard(false); };
  $('reset-board').onclick = () => resetBoard(true);
  $('enemy-choice').onchange = event => {
    state.enemyIndex = Number(event.target.value);
    state.placement = 'enemy';
    state.hover = null;
    resetSceneTime();
    recalculate();
    renderPlacement();
    renderInspector();
  };
  $('search').oninput = event => { state.search = event.target.value.trim().toLowerCase(); renderUnits(); };
  $('play').onclick = () => setPlaying(!state.playing);
  $('restart').onclick = () => {
    setTime(0);
    setPlaying(true);
  };
  $('prev').onclick = () => jumpToFrame(state.frame - 1);
  $('next').onclick = () => jumpToFrame(state.frame + 1);
  $('scrub').oninput = event => setTime(Number(event.target.value));
  $('mirror').onchange = recalculate;
  $('zoom').oninput = updateTimeline;
  $('original').onchange = () => { recalculate(); renderInspector(); };
  $('reset').onclick = () => {
    if (state.tab === 3) {
      resetSceneTime();
      state.combat = { seed: Combat.defaultSeed, firstAttack: true, enemies: {} };
      state.reaction = 'auto';
      recalculate();
      renderInspector();
      notify('已重置战斗参数。');
      return;
    }
    const key = state.tab === 0 ? state.actionKey + ':' + state.frame : state.actionKey;
    const prefix = fieldKey(key, '');
    const model = fieldKey('model', '');
    for (const entry of Object.keys(edits)) {
      if (entry.startsWith(prefix) || state.tab === 0 && entry.startsWith(model)) delete edits[entry];
    }
    persist(); recalculate(); renderInspector(); notify('已恢复默认值。');
  };
  $('import').onclick = () => $('file').click();
  $('file').onchange = async event => {
    try {
      const file = event.target.files[0];
      if (!file) return;
      if (file.size > 5_000_000) throw new Error('预设文件过大');
      const incoming = sanitize(JSON.parse(await file.text()));
      edits = Object.assign(Object.create(null), edits, incoming);
      persist(); recalculate(); renderInspector(); notify('已导入 ' + Object.keys(incoming).length + ' 项预设。');
    } catch (error) { notify('导入失败 · ' + error.message); }
    finally { event.target.value = ''; }
  };
  $('export').onclick = () => {
    const url = URL.createObjectURL(new Blob([JSON.stringify({ version: 1, edits }, null, 2)], { type: 'application/json' }));
    element('a', { href: url, download: 'grizzik-animation-preset.json' }).click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
    notify('已导出动画预设。');
  };
  document.addEventListener('keydown', event => {
    if (event.target.closest('input, button, select, textarea') || event.altKey || event.ctrlKey || event.metaKey) return;
    if (event.code === 'Space') { event.preventDefault(); setPlaying(!state.playing); }
    if (['ArrowLeft', 'ArrowRight'].includes(event.key)) { event.preventDefault(); jumpToFrame(state.frame + (event.key === 'ArrowRight' ? 1 : -1)); }
  });
  renderFilters(); renderUnits(); renderUnitHeader(); renderActions(); recalculate(); renderPlacement(); renderInspector(); persist();
  requestAnimationFrame(tick);
}

start();
