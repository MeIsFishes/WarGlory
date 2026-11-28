import assert from 'node:assert/strict';
import test from 'node:test';
import {verifyArmyComposition} from './verify.mjs';

const mode = (damageType, MaxRange, SkillOnly = false) => ({damageType, MaxRange, SkillOnly});
const melee = {id: 'melee', attacks: [mode('Physical', 1), mode('Physical', 3)]};
const medic = {id: 'medic', attacks: [mode('Physical', 3, true), mode('Healing', 2)]};
const unit = (side, type) => ({side, type});
function opening(sizes, ranged, targets) {
  const units = sizes.flatMap((size, side) => Array.from({length: size}, (_, i) => unit(side, i < ranged[side] ? 'medic' : 'melee')));
  const extras = Array.from({length: 40}, (_, i) => ({...melee, id: 'extra-' + i}));
  return {catalog: [melee, medic, ...extras], observation: {units}, armyComposition: {
    minRangedPercent: 30, maxRangedPercent: 60, targetRangedPercents: targets}};
}

test('integer quotas stay within both boundaries even with a much larger melee pool', () => {
  assert.deepEqual(verifyArmyComposition(opening([7, 8], [3, 4], [30, 60])).rangedCounts, [3, 4]);
  assert.deepEqual(verifyArmyComposition(opening([10, 10], [3, 6], [30, 60])).rangedCounts, [3, 6]);
  assert.throws(() => verifyArmyComposition(opening([7, 8], [2, 5], [30, 60])));
  assert.throws(() => verifyArmyComposition(opening([10, 10], [4, 6], [30, 60])));
});

test('mirrored openings share the target as well as the roster', () => {
  assert.doesNotThrow(() => verifyArmyComposition(opening([8, 8], [4, 4], [50, 50]), true));
  assert.throws(() => verifyArmyComposition(opening([8, 8], [4, 4], [50, 51]), true));
});
