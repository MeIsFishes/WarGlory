import assert from 'node:assert/strict';
import { createReadStream } from 'node:fs';
import { stat } from 'node:fs/promises';
import { createGunzip } from 'node:zlib';
import { createInterface } from 'node:readline';
import { pathToFileURL } from 'node:url';

const BONUS_CAP = 0.3, RANGE_BONUS = 0.2, HEALTH_WEIGHT = 0.7, ALIVE_WEIGHT = 0.3;

function isDeath(event) {
  return event.kind === '死亡' || (event.HpLoss > 0 && event.HpAfter === 0);
}

export class KillRewards {
  constructor(initial) {
    this.unitScores = Object.fromEntries(initial.catalog.map(unit => {
      const scores = unit.attacks.map(({Minimum, Maximum, MaxRange}) => {
        assert.ok(Number.isSafeInteger(Minimum) && Minimum >= 0 && Number.isSafeInteger(Maximum) && Maximum >= Minimum);
        assert.ok(Number.isSafeInteger(MaxRange) && MaxRange >= 0);
        return Math.floor((Minimum + Maximum) / 2) * (1 + RANGE_BONUS * Math.max(0, MaxRange - 1));
      });
      return [unit.id, Math.max(0, ...scores)];
    }));
    this.armyScores = [0, 0];
    this.unclaimed = new Map();
    this.total = [0, 0];
    this.steps = {};
    for (const unit of initial.observation.units) {
      assert.ok(!this.unclaimed.has(unit.id) && Object.hasOwn(this.unitScores, unit.type));
      const score = this.unitScores[unit.type];
      this.armyScores[unit.side] += score;
      this.unclaimed.set(unit.id, {side: unit.side, score});
    }
  }

  record(before, after, events) {
    const rewards = [0, 0];
    if (!events.some(isDeath)) return rewards;
    const living = new Set(after.units.map(unit => unit.id));
    const defeated = new Set(events.filter(isDeath).map(event => event.Target));
    for (const unit of before.units) {
      const opening = this.unclaimed.get(unit.id);
      if (!opening || living.has(unit.id) || !defeated.has(unit.id)) continue;
      this.unclaimed.delete(unit.id);
      if (this.armyScores[opening.side] > 0)
        rewards[1 - opening.side] += BONUS_CAP * opening.score / this.armyScores[opening.side];
    }
    if (rewards[0] || rewards[1]) {
      this.steps[before.revision] = rewards;
      rewards.forEach((reward, side) => { this.total[side] += reward; });
    }
    return rewards;
  }
}

function verifyScores(actual, expected) {
  assert.ok(Array.isArray(actual) && actual.length === expected.length);
  expected.forEach((score, side) => assert.ok(Math.abs(actual[side] - score) < 1e-12 &&
    Number.isFinite(actual[side]), 'incorrect reward or army score'));
}

// Independently validate the original settlement in historical health-weighted replays.
export function scoreArmies(initial, living, winner) {
  const retained = [0, 0];
  const maxHp = new Map(initial.catalog.map(d => [d.id, d.Hp]));
  for (const u of living) {
    assert.ok(Number.isSafeInteger(u.hp) && u.hp > 0 && Number.isSafeInteger(u.maxHp) && u.maxHp > 0);
    assert.equal(u.maxHp, maxHp.get(u.type), 'maximum health differs from the unit definition');
    retained[u.side] += initial.prices[u.type] * (ALIVE_WEIGHT + HEALTH_WEIGHT * Math.min(1, u.hp / u.maxHp));
  }
  if (winner === null) return {retained, rewards: null};
  const bonus = value => BONUS_CAP * Math.max(0, Math.min(1, value / initial.budget));
  const rewards = [0, 0];
  rewards[winner] = 1 + bonus(retained[winner]);
  rewards[1-winner] = -1 + bonus(initial.armyValues[winner] - retained[winner]);
  return {retained, rewards};
}

// Verify the exported data independently of the teacher. Cells use row-major indexes.
function inZone(cell, center, size, zoneSize) {
  const radius = Math.floor(zoneSize / 2);
  return Math.abs(cell % size - center % size) <= radius &&
    Math.abs(Math.floor(cell / size) - Math.floor(center / size)) <= radius;
}

function occupancy(observation, center, size, zoneSize) {
  let mask = 0;
  for (const unit of observation.units) {
    assert.ok(unit.hp > 0 && (unit.side === 0 || unit.side === 1));
    if (inZone(unit.cell, center, size, zoneSize)) mask |= 1 << unit.side;
  }
  return mask;
}

// Replay movement cells and deaths in order, including visits that end outside the zone.
// The EndTurn boundary splits outgoing hazards from incoming turn-start effects.
function replayHold(row, before, initial, hold) {
  const inside = cell => inZone(cell, initial.center, initial.size, initial.zoneSize);
  const units = new Map(before.units.map(u => [u.id, { side: u.side, cell: u.cell }]));
  const counts = [0, 0];
  for (const u of units.values()) if (inside(u.cell)) counts[u.side]++;
  const mask = () => Number(counts[0] > 0) + 2 * Number(counts[1] > 0);
  function apply(event) {
    const moved = event.kind === '移动';
    const died = isDeath(event);
    if (!moved && !died) return;
    const unit = units.get(event.Target);
    if (!unit && died) return; // A lethal hit can be followed by a death event.
    assert.ok(unit, 'missing moving unit');
    if (inside(unit.cell)) counts[unit.side]--;
    if (moved) {
      unit.cell = event.cell;
      if (inside(unit.cell)) counts[unit.side]++;
    } else units.delete(event.Target);
    const owner = hold.eligible >= 0 ? hold.eligible : hold.owner;
    if (owner >= 0 && mask() !== (1 << owner)) {
      hold.eligible = -1; hold.owner = -1; hold.count = 0;
    }
  }

  const endTurn = row.action.kind === 'EndTurn';
  const boundary = endTurn ? row.turnEndEventCount : row.events.length;
  if (!endTurn) assert.equal(row.turnEndEventCount, null);
  assert.ok(Number.isSafeInteger(boundary) && boundary >= 0 && boundary <= row.events.length, 'invalid turn boundary');
  for (let i = 0; i < boundary; i++) apply(row.events[i]);
  if (endTurn && hold.eligible >= 0) {
    assert.ok(before.round > initial.protectedRounds && hold.eligible !== row.player);
    hold.owner = hold.eligible;
    hold.count++;
  }
  const won = hold.count === initial.requiredOpponentTurns;
  for (let i = boundary; i < row.events.length; i++) apply(row.events[i]);
  assert.equal(mask(), row.after.occupants, 'event sequence disagrees with final zone occupancy');
  if (endTurn && !won) {
    hold.eligible = row.after.round > initial.protectedRounds && mask() === (1 << row.player) ? row.player : -1;
  }
  assert.equal(row.after.eligible, hold.eligible);
  assert.equal(row.after.holdOwner, hold.owner);
  assert.equal(row.after.heldOpponentTurns, hold.count);
  return won;
}

export function hasAction(legal, action, before, schema) {
  if (action.kind === 'EndTurn') return legal.endTurn;
  if (action.kind === 'Defer') return legal.defer?.includes(action.unit);
  if (action.kind === 'Skill') {
    if (schema >= 11 && action.source != null &&
        before.units.find(u => u.id === action.target)?.cell !== action.source) return false;
    if (schema >= 12) return legal.skills.some(s => s.unit === action.unit && s.id === action.skill &&
      (action.source == null ? s.destinations == null && s.cell === action.cell :
        s.cell === action.source && s.destinations?.includes(action.cell)));
    return legal.skills.some(s => s.unit === action.unit && s.id === action.skill && s.cell === action.cell &&
      (schema >= 11 ? s.source === action.source : s.target === action.target));
  }
  const move = legal.moves.find(m => m.unit === action.unit && m.cell === action.cell);
  return move && (action.kind === 'Wait' || move.attacks.some(a =>
    a.kind === action.kind && a.id === action.attack && a.targets.includes(action.target)));
}

function verifyPath(legal, action, before, size) {
  if (['EndTurn', 'Skill', 'Defer'].includes(action.kind)) return;
  const route = legal.routes.find(r => r.unit === action.unit);
  const actor = before.units.find(u => u.id === action.unit);
  assert.equal(route.start, actor.cell);
  assert.equal(route.budget, actor.remainingMove);
  assert.equal(route.cells.length, route.costs.length);
  const costs = new Map(route.cells.map((cell, i) => [cell, route.costs[i]]));
  const flies = (actor.tags ?? '').split(/,\s*/).includes('Flying');
  let cell = route.start, spent = 0;
  for (const next of action.path) {
    assert.equal(Math.abs(next % size - cell % size) +
      Math.abs(Math.floor(next / size) - Math.floor(cell / size)), 1);
    assert.ok(costs.has(next) && costs.get(next) > 0);
    assert.ok(flies || !before.units.some(u => u.side !== actor.side && u.cell === next));
    spent += costs.get(next);
    cell = next;
  }
  assert.ok(spent <= route.budget);
  assert.equal(cell, action.cell);
  assert.ok(!before.units.some(u => u.id !== actor.id && u.cell === cell));
}

function verifyDefer(row, before, pending, limit) {
  const ready = new Set(before.units.filter(u => u.side === row.player && u.deferEligible).map(u => u.id));
  const units = new Map(before.units.map(u => [u.id, u]));
  for (const unit of before.units) {
    assert.equal(typeof unit.deferEligible, 'boolean');
    if (unit.deferEligible) assert.equal(unit.acted, false);
    assert.ok(Number.isInteger(unit.deferCount) && unit.deferCount >= 0 && unit.deferCount <= limit);
  }
  for (const id of pending) if (!ready.has(id)) pending.delete(id);
  if ([...ready].every(id => pending.has(id))) pending.clear();
  const active = [...ready].filter(id => !pending.has(id));
  const available = ready.size > 1 ? active.filter(id => units.get(id).deferCount < limit) : [];
  const ordered = ids => [...ids].sort((a, b) => a - b);
  assert.deepEqual(ordered(row.legal.deferred), ordered(pending), 'deferred pass queue mismatch');
  assert.deepEqual(ordered(row.legal.routes.map(r => r.unit)), ordered(active), 'deferred unit in routes');
  assert.deepEqual(ordered(row.legal.defer), ordered(available), 'defer limit or eligibility differs');
  assert.equal(row.legal.endTurn, pending.size === 0);
  assert.ok([...row.legal.moves, ...row.legal.skills].every(a => !pending.has(a.unit)));
  const action = row.action;
  const deferred = action.kind === 'Defer';
  const endTurn = action.kind === 'EndTurn';
  if (deferred) {
    assert.ok(available.includes(action.unit));
    assert.equal(action.cell, units.get(action.unit).cell);
    assert.deepEqual([action.target, action.path, action.attack, action.skill], [0, null, null, null]);
    assert.deepEqual(row.events, []);
    const unchanged = { ...row.after, revision: before.revision,
      units: row.after.units.map(u => ({ ...u, deferCount: units.get(u.id)?.deferCount })) };
    assert.deepEqual(unchanged, before, 'defer changed the battle state');
    pending.add(action.unit);
  }
  if (endTurn) pending.clear();
  for (const unit of row.after.units)
    assert.equal(unit.deferCount, endTurn ? 0 : (units.get(unit.id)?.deferCount ?? 0) +
      Number(deferred && unit.id === action.unit), 'unit defer count changed unexpectedly');
}

function verifyMirroredOpening({size, orientation, terrain, observation, armyValues}) {
  function reflect(cell) {
    const x = cell % size, y = Math.floor(cell / size);
    return orientation === 'vertical' ? (size - 1 - y) * size + x : y * size + size - 1 - x;
  }
  const ground = new Map(terrain.map(t => [t.cell, t.kind]));
  for (const [cell, kind] of ground) assert.equal(ground.get(reflect(cell)), kind, 'unmatched terrain');
  const units = new Map(observation.units.map(u => [u.cell, u]));
  for (const unit of units.values()) {
    const other = units.get(reflect(unit.cell));
    assert.equal(other?.side, 1 - unit.side, 'unmatched deployment cell');
    assert.equal(other.type, unit.type, 'unmatched deployed unit type');
  }
  assert.equal(armyValues[0], armyValues[1], 'unmatched army cost');
}

export function verifyArmyComposition(initial, mirrored = false) {
  const {minRangedPercent, maxRangedPercent, targetRangedPercents} = initial.armyComposition;
  assert.equal(minRangedPercent, 30);
  assert.equal(maxRangedPercent, 60);
  assert.ok(Array.isArray(targetRangedPercents) && targetRangedPercents.length === 2);
  if (mirrored) assert.equal(targetRangedPercents[0], targetRangedPercents[1]);
  const ranged = new Set();
  for (const unit of initial.catalog) {
    const ordinary = unit.attacks.filter(a => !a.SkillOnly);
    const main = ordinary.find(a => a.damageType !== 'Healing') ?? ordinary.find(a => a.damageType === 'Healing');
    if (main?.MaxRange > 1) ranged.add(unit.id);
  }
  const unitCounts = [0, 0], rangedCounts = [0, 0];
  for (const u of initial.observation.units) {
    unitCounts[u.side]++;
    if (ranged.has(u.type)) rangedCounts[u.side]++;
  }
  targetRangedPercents.forEach((target, side) => {
    const n = unitCounts[side];
    assert.ok(Number.isInteger(target) && target >= minRangedPercent && target <= maxRangedPercent);
    const min = Math.ceil(n * minRangedPercent / 100), max = Math.floor(n * maxRangedPercent / 100);
    assert.ok(n > 0 && min <= max, 'army size cannot meet the ranged proportion');
    assert.equal(rangedCounts[side], Math.max(min, Math.min(max, Math.round(n * target / 100))),
      'ranged headcount differs from the opening target');
  });
  return {targetRangedPercents, unitCounts, rangedCounts};
}

function verifyForecasts(legal, before) {
  const units = new Map(before.units.map(unit => [unit.id, unit]));
  function check(forecast) {
    const target = units.get(forecast.target);
    assert.ok(target, 'unknown forecast target');
    const {hpMin, hpMax, shieldMin, shieldMax, healing, roll, expected, chance} = forecast;
    assert.equal(typeof healing, 'boolean');
    assert.ok([hpMin, hpMax, shieldMin, shieldMax, expected].every(n => Number.isSafeInteger(n) && n >= 0));
    assert.ok(hpMin <= hpMax && hpMax <= (healing ? target.maxHp - target.hp : target.hp));
    assert.ok(shieldMin <= shieldMax && shieldMax <= (healing ? 0 : target.shield + target.TemporaryShield));
    assert.ok([-1, 0, 1].includes(roll) && chance > 0 && chance <= 1);
  }
  for (const move of legal.moves) {
    for (const attack of move.attacks) {
      const aims = new Set(attack.targets);
      assert.ok(units.get(move.unit).attacks.some(a => a.id === attack.id));
      const pairs = new Set();
      for (const f of attack.forecasts) {
        check(f);
        assert.ok(aims.has(f.aim), 'forecast outside legal target set');
        const pair = f.aim + '/' + f.target;
        assert.ok(!pairs.has(pair), 'duplicate aim and victim');
        pairs.add(pair);
        if (attack.kind !== 'Scatter') {
          assert.equal(f.aim, f.target);
          assert.equal(f.healing, attack.kind === 'Heal');
          assert.equal(f.chance, 1);
        }
      }
      if (attack.kind !== 'Scatter') assert.equal(pairs.size, aims.size, 'missing targeted forecast');
    }
  }
  for (const skill of legal.skills) {
    for (const f of skill.forecasts ?? []) {
      check(f);
      assert.equal(f.aim, skill.cell);
      assert.ok(units.get(skill.unit).attacks.some(a => a.id === skill.attack));
    }
  }
}

function verifyInitial(row, schema, zoneSize, dense) {
  const { size, center, terrain, prices, observation } = row;
  assert.equal(size, 16);
  assert.equal(row.fog, false);
  assert.ok(['vertical', 'horizontal'].includes(row.orientation));
  assert.ok([7, 8].includes(center % size) && [7, 8].includes(Math.floor(center / size)));
  assert.equal(new Set(terrain.map(t => t.cell)).size, terrain.length);
  assert.ok(terrain.every(t => Number.isInteger(t.cell) && t.cell >= 0 && t.cell < size * size));
  const rocks = new Set(terrain.filter(t => t.kind === 'Mountain').map(t => t.cell));
  const trees = terrain.filter(t => t.kind === 'Forest').length;
  assert.ok(rocks.size >= 3 && rocks.size <= 5 && trees >= 30 && trees <= 50);
  assert.equal(rocks.size + trees, terrain.length);
  assert.ok(!rocks.has(center));
  const reachable = new Set([center]);
  for (const cell of reachable) {
    const x = cell % size, y = Math.floor(cell / size);
    for (const [nx, ny] of [[x-1,y],[x+1,y],[x,y-1],[x,y+1]]) {
      const next = ny * size + nx;
      if (nx >= 0 && nx < size && ny >= 0 && ny < size && !rocks.has(next)) reachable.add(next);
    }
  }
  assert.deepEqual(row.roleIds, [null, null]);
  if (row.armyComposition === undefined) assert.equal(Object.keys(prices).length, 13);
  else assert.ok(Object.keys(prices).length >= 2);
  assert.deepEqual(row.catalog.map(d => d.id).sort(), Object.keys(prices).sort());
  for (const definition of row.catalog) {
    assert.equal(definition.Food + 2 * definition.Gold, prices[definition.id]);
    assert.ok(definition.attacks.length > 0);
  }
  // Schema 1 used a fixed distribution and did not store its range.
  const limits = schema === 1 ? { min: 1000, max: 1500, maxDifference: 100 } : row.armyBudgetRange;
  assert.ok(limits, 'missing armyBudgetRange');
  const { min, max, maxDifference } = limits;
  assert.ok(Number.isSafeInteger(min) && min > 0);
  assert.ok(Number.isSafeInteger(max) && max >= min);
  assert.ok(Number.isSafeInteger(maxDifference) && maxDifference >= 0);
  assert.ok(Number.isSafeInteger(row.budget) && row.budget >= min && row.budget <= max);
  const army = [0, 0];
  const occupied = new Set();
  for (const u of observation.units) {
    if (schema >= 10) assert.equal(u.attacksReceivedThisTurn, 0);
    assert.ok(!occupied.has(u.cell) && reachable.has(u.cell));
    occupied.add(u.cell);
    const axis = row.orientation === 'vertical' ? Math.floor(u.cell / size) : u.cell % size;
    assert.ok(u.side === row.lowSide ? axis < 3 : axis >= size-3);
    assert.ok(prices[u.type] > 0);
    army[u.side] += prices[u.type];
  }
  assert.deepEqual(army, row.armyValues);
  assert.ok(army.every(value => value >= min && value <= row.budget));
  assert.ok(Math.abs(army[0] - army[1]) <= maxDifference);
  assert.equal(observation.player, row.first);
  assert.equal(observation.occupants, 0);
  assert.equal(observation.eligible, -1);
  if (schema >= 5) {
    assert.equal(row.requiredOpponentTurns, 2);
    if (dense) {
      assert.equal(row.killRewardCap, BONUS_CAP);
      assert.equal(row.rangeBonus, RANGE_BONUS);
    } else {
      const cap = schema >= 6 ? BONUS_CAP : 0.2;
      assert.equal(row.survivorWeight, cap);
      assert.equal(row.casualtyBonusCap, cap);
      if (schema >= 6) {
        assert.equal(row.healthWeight, HEALTH_WEIGHT);
        assert.equal(row.aliveWeight, ALIVE_WEIGHT);
      }
    }
    assert.equal(observation.holdOwner, -1);
    assert.equal(observation.heldOpponentTurns, 0);
  }
  assert.equal(occupancy(observation, center, size, zoneSize), observation.occupants);
}

async function verify(file) {
  const gz = createReadStream(file);
  const raw = createGunzip();
  gz.on('error', error => raw.destroy(error));
  gz.pipe(raw);
  let rawBytes = 0;
  raw.on('data', bytes => { rawBytes += bytes.length; });
  const lines = createInterface({ input: raw, crlfDelay: Infinity });
  let header, initial, before, end, zoneSize, protectedRounds;
  let steps = 0, turns = 0, round = 0, eligible = -1;
  let decided = false;
  let kills, armyComposition, dense = false;
  const deferred = new Set();
  const hold = { eligible: -1, owner: -1, count: 0 };
  for await (const line of lines) {
    const row = JSON.parse(line);
    assert.ok(!end, 'data after end');
    if (!header) {
      assert.equal(row.type, 'header');
      assert.ok(Number.isSafeInteger(row.schema) && row.schema >= 1 && row.schema <= 12, 'unsupported episode schema');
      assert.match(row.build.sourcesSha256, /^[a-f0-9]{64}$/);
      assert.match(row.build.dataSha256, /^[a-f0-9]{64}$/);
      if (row.deferLimit !== undefined) { assert.ok(row.schema < 8); assert.equal(row.deferLimit, 3); }
      if (row.trainingRewardVersion !== undefined) {
        assert.equal(row.trainingRewardVersion, 3, 'unsupported recorded reward version');
        dense = true;
      }
      header = row;
    } else if (!initial) {
      assert.equal(row.type, 'initial');
      zoneSize = header.schema >= 3 ? row.zoneSize : 3;
      assert.ok([3, 5, 7].includes(zoneSize), 'invalid or missing zoneSize');
      protectedRounds = header.schema >= 4 ? row.protectedRounds : 0;
      assert.ok(Number.isSafeInteger(protectedRounds) && protectedRounds >= 0, 'invalid or missing protectedRounds');
      verifyInitial(row, header.schema, zoneSize, dense);
      if (row.armyComposition !== undefined) armyComposition = verifyArmyComposition(row, header.mirroredOpening);
      if (header.schema >= 5) kills = new KillRewards(row);
      if (dense) {
        assert.deepEqual(row.unitScores, kills.unitScores);
        verifyScores(row.armyScores, kills.armyScores);
      }
      if (header.mirroredOpening !== undefined) {
        assert.equal(header.mirroredOpening, true);
        verifyMirroredOpening(row);
      }
      initial = row; before = row.observation;
      if (header.deferLimit !== undefined) assert.ok(before.units.every(u => u.deferCount === 0));
    } else if (row.type === 'step') {
      assert.ok(!decided, 'decision after terminal boundary');
      assert.equal(row.before, before.revision);
      assert.equal(row.player, before.player);
      assert.equal(before.round, Math.floor(turns / 2) + 1);
      assert.equal(row.after.revision, row.before + 1);
      assert.ok(hasAction(row.legal, row.action, before, header.schema), 'unlisted action at '+row.before);
      if (header.schema >= 11) {
        const actors = new Set([...row.legal.moves, ...row.legal.skills].map(candidate => candidate.unit));
        assert.deepEqual(new Set(row.legal.actors), actors);
        const firstPoints = new Set();
        for (const skill of row.legal.skills) {
          let points = [skill.cell];
          let fields = ['cell','id','unit'];
          if (header.schema >= 12) {
            const key = JSON.stringify([skill.unit, skill.id, skill.cell]);
            assert.ok(!firstPoints.has(key), 'duplicate first skill point');
            firstPoints.add(key);
            if (skill.destinations != null) {
              assert.ok(Array.isArray(skill.destinations) && skill.destinations.length > 0);
              assert.equal(new Set(skill.destinations).size, skill.destinations.length);
              points = [skill.cell, ...skill.destinations];
              fields = ['cell','destinations','id','unit'];
            }
          } else if (skill.source != null) {
            points.push(skill.source);
            fields = ['cell','id','source','unit'];
          }
          assert.deepEqual(Object.keys(skill).sort(), fields);
          for (const point of points)
            assert.ok(Number.isSafeInteger(point) && point >= 0 && point < initial.size ** 2);
        }
      }
      if (header.schema >= 10) {
        verifyForecasts(row.legal, before);
        assert.ok(row.after.units.every(u => Number.isSafeInteger(u.attacksReceivedThisTurn) && u.attacksReceivedThisTurn >= 0));
      }
      if (header.deferLimit !== undefined) verifyDefer(row, before, deferred, header.deferLimit);
      else assert.notEqual(row.action.kind, 'Defer');
      verifyPath(row.legal, row.action, before, initial.size);
      assert.equal(before.eligible, eligible);
      const mask = occupancy(row.after, initial.center, initial.size, zoneSize);
      assert.equal(row.after.occupants, mask);
      if (header.schema >= 5) {
        decided = replayHold(row, before, initial, hold);
        eligible = hold.eligible;
        const advances = row.action.kind === 'EndTurn' && !decided;
        if (row.action.kind === 'EndTurn') turns++;
        assert.equal(row.after.player, advances ? 1 - row.player : row.player);
        assert.equal(row.after.round, advances ? Math.floor(turns / 2) + 1 : before.round);
      } else {
        if (eligible >= 0 && mask !== (1 << eligible)) eligible = -1;
        if (row.action.kind === 'EndTurn') {
          turns++;
          if (row.after.player === row.player) {
            assert.ok(before.round > protectedRounds, 'victory during a protected round');
            assert.equal(row.after.round, before.round);
            assert.ok(eligible >= 0 && eligible !== row.player, 'invalid terminal hold');
            decided = true;
          } else {
            assert.equal(eligible, -1, 'turn advanced after a full uncontested hold');
            assert.equal(row.after.player, 1 - row.player);
            assert.equal(row.after.round, Math.floor(turns / 2) + 1);
            eligible = row.after.round > protectedRounds && mask === (1 << row.player) ? row.player : -1;
          }
        } else assert.equal(row.after.player, row.player);
      }
      assert.equal(row.after.eligible, eligible);
      if (kills) {
        const rewards = kills.record(before, row.after, row.events);
        if (dense) verifyScores(row.rewards, rewards);
      }
      steps++; round = before.round; before = row.after;
    } else {
      assert.equal(row.type, 'end'); end = row;
    }
  }
  assert.ok(header && initial && end, 'incomplete episode');
  assert.equal(end.revision, before.revision);
  assert.equal(end.actions, steps);
  assert.equal(end.playerTurns, turns);
  assert.equal(end.completedRounds, Math.floor(turns / 2));
  assert.equal(end.roundsStarted, round);
  const survivors = [0, 0];
  for (const u of before.units) survivors[u.side] += initial.prices[u.type];
  assert.deepEqual(survivors, end.survivingValues);
  let legacyScore;
  const lost = [0, 0];
  if (header.schema >= 5) {
    const remaining = new Set(before.units.map(u => u.id));
    for (const u of initial.observation.units) if (!remaining.has(u.id)) lost[u.side] += initial.prices[u.type];
    assert.deepEqual(lost, end.lostValues);
    assert.deepEqual(lost.map((value, side) => value + survivors[side]), initial.armyValues);
    if (!dense) legacyScore = scoreArmies(initial, before.units, end.winner);
    if (!dense && header.schema >= 6) {
      assert.ok(Array.isArray(end.healthAdjustedValues) && end.healthAdjustedValues.length === 2 && end.healthAdjustedValues.every(Number.isFinite));
      legacyScore.retained.forEach((v, side) => assert.ok(Math.abs(v - end.healthAdjustedValues[side]) < 1e-9, 'invalid retained army value'));
    }
  }
  assert.deepEqual(end.survivors.map(u => [u.Id,u.UnitId,u.Owner,u.Hp,u.price]),
    before.units.map(u => [u.id,u.type,u.side,u.hp,initial.prices[u.type]]));
  const terminalRewards = end.winner === null ? null : [0, 1].map(side => side === end.winner ? 1 : -1);
  if (end.status === 'completed') {
    assert.ok(decided);
    assert.equal(end.reason, header.schema >= 5 ? 'uncontested_opponent_turns' : 'uncontested_opponent_turn');
    assert.equal(end.winner, eligible);
    if (dense) {
      assert.deepEqual(end.rewards, terminalRewards);
    } else if (header.schema >= 6) {
      verifyScores(end.rewards, legacyScore.rewards);
    } else {
      const bonus = header.schema >= 5 ? Math.min(initial.casualtyBonusCap, initial.survivorWeight * lost[end.winner] / initial.budget) : 0;
      assert.ok(Math.abs(end.rewards[1 - end.winner] - (-1 + bonus)) < 1e-12, 'incorrect losing reward');
      assert.ok(Math.abs(end.rewards[end.winner] -
        (1 + initial.survivorWeight * survivors[end.winner] / initial.budget)) < 1e-12);
    }
  } else {
    assert.equal(end.status, 'truncated');
    assert.equal(end.winner, null);
    assert.equal(end.rewards, null);
    assert.equal(decided, false);
  }
  return {seed: header.seed, ...(header.mirroredOpening ? {mirroredOpening: true} : {}),
    status: end.status, reason: end.reason, orientation: initial.orientation, zoneSize, protectedRounds,
    first: initial.first, budget: initial.budget, armyValues: initial.armyValues, ...(armyComposition ? {armyComposition} : {}), winner: end.winner,
    schema: header.schema, requiredOpponentTurns: initial.requiredOpponentTurns ?? 1, lostValues: end.lostValues,
    survivingValues: survivors, rewards: end.rewards, ...(kills ? {trainingRewardVersion: 3, terminalRewards,
      stepRewards: kills.steps, trainingRewards: kills.total.map((v, side) => v + (terminalRewards?.[side] ?? 0))} : {}),
    roundsStarted: round, completedRounds: end.completedRounds,
    playerTurns: turns, actions: steps, rawBytes, gzipBytes: (await stat(file)).size};
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  if (process.argv.length < 3) throw new Error('Usage: node verify.mjs <episode.jsonl.gz> [...]');
  for (const file of process.argv.slice(2)) console.log(JSON.stringify(await verify(file)));
}
