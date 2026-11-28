import assert from 'node:assert/strict';
import test from 'node:test';
import {hasAction} from './verify.mjs';

test('a teleport destination is bound to the first square and its occupant', () => {
  const skill = {unit: 1, id: 'teleport'};
  const legal = {skills: [{...skill, cell: 7, destinations: [4, 8]}, {...skill, cell: 16, destinations: [8, 17]}]};
  const before = {units: [{id: 1, cell: 7}, {id: 2, cell: 16}]};
  const action = {kind: 'Skill', unit: 1, skill: 'teleport', source: 16, cell: 8, target: 2};
  assert.ok(hasAction(legal, action, before, 12));
  for (const invalid of [{cell: 4}, {target: 1}, {source: 7}, {source: undefined}, {cell: 16}])
    assert.ok(!hasAction(legal, {...action, ...invalid}, before, 12));
});

test('a single-point release ends with the first selected square', () => {
  const legal = {skills: [{unit: 1, id: 'charge', cell: 8}]};
  const before = {units: [{id: 1, cell: 7}]};
  const action = {kind: 'Skill', unit: 1, skill: 'charge', cell: 8, target: -1};
  assert.ok(hasAction(legal, action, before, 12));
  assert.ok(!hasAction(legal, {...action, cell: 9}, before, 12));
});
