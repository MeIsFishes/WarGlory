'use strict';

// CrownUnitFootprint uses the lower-left cell as anchor, with rows increasing down.
const Board = (() => {
  const width = 4;
  const height = 4;
  const size = 48;
  const { cellsPerSecond: moveSpeed, endpointSpeedRatio } = globalThis.summonCatalog.movement;
  const cardinal = [[1, 0], [0, -1], [-1, 0], [0, 1]];
  const terrainMap = [
    '...f',
    '...s',
    '....',
    '..f.',
  ];
  const terrainTypes = { '.': '平原', f: '树林', w: '水域', h: '丘陵', s: '浅滩' };
  const key = cell => cell.y * width + cell.x;
  const same = (a, b) => a.x === b.x && a.y === b.y;
  const inBounds = ({ x, y }) => x >= 0 && x < width && y >= 0 && y < height;
  const cardinalNeighbors = ({ x, y }) => cardinal.map(([dx, dy]) => ({ x: x + dx, y: y + dy }));
  const tiles = Array.from({ length: width * height }, (_, i) => ({ x: i % width, y: Math.floor(i / width) }));
  const terrainAt = (map, cell) => map === 'terrain' ? terrainMap[cell.y][cell.x] : '.';
  const terrainName = (map, cell) => terrainTypes[terrainAt(map, cell)];
  const cells = (anchor, unit) => {
    const [w, h] = unit.footprint;
    return Array.from({ length: w * h }, (_, i) => ({ x: anchor.x + i % w, y: anchor.y - Math.floor(i / w) }));
  };
  const center = (anchor, unit) => ({
    x: (anchor.x + (unit.footprint[0] - 1) / 2) * size,
    y: (anchor.y - (unit.footprint[1] - 1) / 2) * size,
  });
  const extent = (anchor, unit) => ({
    left: anchor.x, right: anchor.x + unit.footprint[0] - 1,
    top: anchor.y - unit.footprint[1] + 1, bottom: anchor.y,
  });

  function distance(a, aUnit, b, bUnit) {
    const p = extent(a, aUnit);
    const q = extent(b, bUnit);
    return Math.max(0, p.left - q.right, q.left - p.right) + Math.max(0, p.top - q.bottom, q.top - p.bottom);
  }

  function cost(map, anchor, unit) {
    let max = 1;
    for (const cell of cells(anchor, unit)) {
      if (!inBounds(cell)) return -1;
      if (unit.ignoreTerrain) continue;
      const type = terrainAt(map, cell);
      if (type === 'w' || type === 'h') return -1;
      if (type === 's' || type === 'f') max = unit.movement === 'Mounted' ? 3 : 2;
    }
    return max;
  }

  function overlaps(anchor, unit, others, otherUnit) {
    return others.some(other => distance(anchor, unit, other, otherUnit) === 0);
  }

  function placementProblem(map, anchor, unit, others = [], otherUnit) {
    if (cells(anchor, unit).some(cell => !inBounds(cell))) return '完整占地超出棋盘。';
    if (cost(map, anchor, unit) < 0) return '完整占地包含不可通行的地形。';
    if (overlaps(anchor, unit, others, otherUnit)) return '占地与另一单位重叠。';
    return '';
  }

  // Small-board Dijkstra. A footprint pays its most expensive tile once per step.
  function reachable(map, origin, unit, enemies, enemyUnit) {
    const start = key(origin);
    const best = new Map([[start, { cell: origin, cost: 0, path: [] }]]);
    const pending = [best.get(start)];
    while (pending.length) {
      pending.sort((a, b) => a.cost - b.cost);
      const current = pending.shift();
      if (best.get(key(current.cell)) !== current) continue;
      for (const [dx, dy] of cardinal) {
        const cell = { x: current.cell.x + dx, y: current.cell.y + dy };
        const step = cost(map, cell, unit);
        if (step < 0 || overlaps(cell, unit, enemies, enemyUnit)) continue;
        const price = current.cost + step;
        const id = key(cell);
        if (price > unit.stats.Move || price >= (best.get(id)?.cost ?? Infinity)) continue;
        const entry = { cell, cost: price, path: [...current.path, cell] };
        best.set(id, entry);
        pending.push(entry);
      }
    }
    return best;
  }

  function movementAt(origin, route, unit, time, left, easeEndpoints = false) {
    if (route.length === 0) return { ...center(origin, unit), left };
    const distance = Math.min(Math.max(0, time * moveSpeed), route.length);
    const step = Math.min(Math.floor(distance), route.length - 1);
    const source = [origin, ...route];
    for (let i = 0; i <= step; i++) {
      const dx = source[i + 1].x - source[i].x;
      if (dx) left = dx < 0;
    }
    const a = center(source[Math.max(0, step)], unit);
    const b = center(source[step + 1], unit);
    const t = distance - step;
    const startSlope = easeEndpoints && step === 0 ? endpointSpeedRatio : 1;
    const endSlope = easeEndpoints && step === route.length - 1 ? endpointSpeedRatio : 1;
    // Cubic Hermite interpolation preserves unit slope where adjacent cell segments meet.
    const progress = t + t * (1 - t) * ((startSlope - 1) * (1 - t) + (1 - endSlope) * t);
    return { x: a.x + (b.x - a.x) * progress, y: a.y + (b.y - a.y) * progress, left };
  }

  function defaults(unit, enemyUnit, attack, map, origin = { x: 0, y: 2 }) {
    const preferred = { x: origin.x + unit.footprint[0] - 1 + (+attack?.MinRange || 1), y: origin.y };
    const score = cell => Math.abs(cell.x - preferred.x) + Math.abs(cell.y - preferred.y);
    const candidates = tiles.filter(cell => !placementProblem(map, cell, enemyUnit, [origin], unit));
    const exact = candidates.filter(cell => distance(origin, unit, cell, enemyUnit) === (+attack?.MinRange || 1));
    const enemy = [...(exact.length ? exact : candidates)].sort((a, b) => score(a) - score(b))[0];
    const goal = { x: origin.x, y: origin.y < height - 1 ? origin.y + 1 : origin.y - 1 };
    return { origin, enemy, goal };
  }

  function splashCenter(origin, unit, primary, enemyUnit) {
    const tile = { footprint: [1, 1] };
    return cells(primary, enemyUnit).reduce((nearest, cell) =>
      distance(origin, unit, cell, tile) < distance(origin, unit, nearest, tile) ? cell : nearest);
  }

  function splashTargets(anchor, primaryIndex, enemies, enemyUnit, radius) {
    const tile = { footprint: [1, 1] };
    return enemies.flatMap((enemy, index) =>
      index !== primaryIndex && distance(anchor, tile, enemy, enemyUnit) <= radius ? [index] : []);
  }

  return { width, height, size, moveSpeed, tiles, key, same, inBounds, cardinalNeighbors, terrainAt, terrainName, cells, center,
    distance, cost, placementProblem, reachable, movementAt, defaults, splashCenter, splashTargets };
})();
