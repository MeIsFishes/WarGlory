import assert from 'node:assert/strict';
import test from 'node:test';
import {KillRewards, scoreArmies} from './verify.mjs';

const initial = {prices: {light: 100, heavy: 200}, budget: 400, armyValues: [300, 400],
  catalog: [{id: 'light', Hp: 20}, {id: 'heavy', Hp: 80}]};
const unit = (type, side, hp, maxHp) => ({type, side, hp, maxHp});
const near = (actual, expected) => assert.ok(Math.abs(actual - expected) < 1e-12);

test('take the strongest range-adjusted attack or heal and pay a separate pool for each opposing army', () => {
  const mode = (Minimum, Maximum, MaxRange, damageType) => ({Minimum, Maximum, MaxRange, damageType});
  const light = {id: 'light', attacks: [mode(9, 11, 1, 'Physical'), mode(2, 4, 5, 'Healing')]};
  const medic = {id: 'medic', attacks: [mode(8, 10, 1, 'Magical'), mode(9, 12, 3, 'Healing')]};
  const a = {id: 1, side: 0, type: 'light'}, b = {id: 2, side: 1, type: 'medic'},
    c = {id: 3, side: 1, type: 'light'};
  const board = (revision, ...units) => ({revision, units});
  const death = u => ({kind: '死亡', Target: u.id});
  const score = new KillRewards({catalog: [light, medic], observation: board(3, a, b, c)});
  assert.deepEqual(score.unitScores, {light: 10, medic: 14});
  assert.deepEqual(score.armyScores, [10, 24]);
  assert.deepEqual(score.record(board(2, a, b, c), board(3, a, c), [{kind: '撤离', Target: b.id}]), [0, 0]);
  assert.deepEqual(score.record(board(3, a, b, c), board(4, a, {...b, hp: 1}, c), [{Target: b.id, HpLoss: 2, HpAfter: 1}]), [0, 0]);
  const simultaneous = score.record(board(4, a, b, c), board(5, c), [death(a), {Target: b.id, HpLoss: 1, HpAfter: 0}, death(b)]);
  near(simultaneous[0], 0.3 * 14 / 24);
  near(simultaneous[1], 0.3);
  near(score.record(board(5, c), board(6), [death(c)])[0], 0.3 * 10 / 24);
  score.total.forEach(reward => near(reward, 0.3));
  assert.deepEqual(score.record(board(7, a, {...c, id: 4}), board(8), [death(a), death({id: 4})]), [0, 0]);
  assert.deepEqual(Object.keys(score.steps), ['4', '5']);
});

test('zero-strength armies award zero without dividing by zero', () => {
  const u = {id: 5, side: 1, type: 'zero'};
  const before = {units: [u], revision: 0};
  const score = new KillRewards({catalog: [{id: 'zero', attacks: [{Minimum: 0, Maximum: 0, MaxRange: 1}]}],
    observation: before});
  assert.deepEqual(score.record(before, {units: []}, [{kind: '死亡', Target: u.id}]), [0, 0]);
});

test('half health splits the unit price and unused budget earns neither side a bonus', () => {
  const living = [unit('light', 0, 10, 20), unit('heavy', 0, 80, 80), unit('light', 1, 20, 20)];
  const result = scoreArmies(initial, living, 0);
  assert.deepEqual(result.retained, [265, 100]);
  near(result.rewards[0], 1.19875);
  near(result.rewards[1], -0.97375);
  living[0].shield = 250;
  assert.deepEqual(scoreArmies(initial, living, 0), result);
});

test('dead, full health and overhealed armies respect both caps when side one wins', () => {
  const wiped = scoreArmies(initial, [], 1);
  near(wiped.rewards[0], -0.7);
  near(wiped.rewards[1], 1);
  const survivors = [unit('heavy', 1, 80, 80), unit('heavy', 1, 90, 80)];
  const full = scoreArmies(initial, survivors, 1);
  assert.deepEqual(full.rewards, [-1, 1.3]);
  assert.equal(scoreArmies(initial, survivors, null).rewards, null);
});
