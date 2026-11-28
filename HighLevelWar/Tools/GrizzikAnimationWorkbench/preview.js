'use strict';

const Preview = (() => {
  const canvas = document.getElementById('preview');
  const ctx = canvas.getContext('2d');
  const status = document.getElementById('image-status');
  const images = new Map();
  const silhouettes = new Map();
  const clamp = (n, min = 0, max = 1) => Math.max(min, Math.min(max, n));
  const mix = (a, b, t) => a + (b - a) * t;
  const beam = globalThis.summonCatalog.beam;

  function texture(url) {
    if (!images.has(url)) {
      const img = new Image();
      img.src = url;
      images.set(url, img);
    }
    return images.get(url);
  }

  function silhouette(url, image) {
    if (!silhouettes.has(url)) {
      const mask = document.createElement('canvas');
      mask.width = image.naturalWidth;
      mask.height = image.naturalHeight;
      const paint = mask.getContext('2d');
      paint.drawImage(image, 0, 0);
      paint.globalCompositeOperation = 'source-in';
      paint.fillStyle = '#fff';
      paint.fillRect(0, 0, mask.width, mask.height);
      silhouettes.set(url, mask);
    }
    return silhouettes.get(url);
  }

  function sprite(url, x, y, size, { alpha = 1, mirror = false, angle = 0, uv = [0, 0, 1, 1], flash = 0 } = {}, paint = ctx) {
    const img = texture(url);
    if (!img.complete || !img.naturalWidth) return;
    const sw = img.naturalWidth * uv[2];
    const sh = img.naturalHeight * uv[3];
    const scale = size / Math.max(sw, sh);
    paint.save();
    paint.globalAlpha = clamp(alpha);
    paint.translate(x, y);
    paint.rotate(angle);
    if (mirror) paint.scale(-1, 1);
    paint.drawImage(img, img.naturalWidth * uv[0], img.naturalHeight * (1 - uv[1] - uv[3]), sw, sh,
      -sw * scale / 2, -sh * scale / 2, sw * scale, sh * scale);
    if (flash > 0) {
      paint.globalAlpha = clamp(alpha * flash);
      paint.drawImage(silhouette(url, img), img.naturalWidth * uv[0], img.naturalHeight * (1 - uv[1] - uv[3]), sw, sh,
        -sw * scale / 2, -sh * scale / 2, sw * scale, sh * scale);
    }
    paint.restore();
  }

  function bodyLayout(unit, frame, x, y, left) {
    const mirror = unit.canTurn && left;
    const rx = unit.offset.x + frame.x * unit.size / 46;
    const ry = unit.offset.y + frame.y * unit.size / 46;
    return { x: x + (mirror ? 2 * unit.facingCenter - rx : rx), y: y - ry,
      size: unit.size * frame.scale, mirror };
  }

  function body(unit, frame, x, y, left, alpha = 1, scale = 1, flash = 0, paint = ctx) {
    const layout = bodyLayout(unit, frame, x, y, left);
    sprite(frame.url, layout.x, layout.y, layout.size * scale,
      { alpha, mirror: layout.mirror, uv: frame.uv, flash }, paint);
  }

  function tether(url, origin, end, size = { x: 8, y: 5 }) {
    const img = texture(url);
    if (!img.complete || !img.naturalWidth) return;
    const dx = end.x - origin.x;
    const dy = end.y - origin.y;
    const distance = Math.hypot(dx, dy);
    const count = Math.max(1, Math.ceil(distance / size.x));
    const linkLength = distance / count;
    ctx.save();
    ctx.translate(origin.x, origin.y);
    ctx.rotate(Math.atan2(dy, dx));
    for (let i = 0; i < count; i++) ctx.drawImage(img, i * linkLength - 1, -size.y / 2, linkLength + 2, size.y);
    ctx.restore();
  }

  function thumbnail(canvas, unit, frame, left, worldHeight) {
    const paint = canvas.getContext('2d');
    const image = texture(frame.url);
    const draw = () => {
      const scale = canvas.height / worldHeight;
      paint.setTransform(scale, 0, 0, scale, canvas.width / 2, canvas.height / 2);
      body(unit, frame, 0, 0, left, 1, 1, 0, paint);
    };
    if (image.complete && image.naturalWidth) draw();
    else image.decode().then(draw, () => {});
  }

  function ease(t, kind) {
    t = clamp(t);
    if (kind === 1) return t ** 3;
    if (kind === 2) return 1 - (1 - t) ** 3;
    if (kind === 3) return t < 0.5 ? 4 * t ** 3 : 1 - (-2 * t + 2) ** 3 / 2;
    return kind === 4 ? t * t * (3 - 2 * t) : t;
  }

  function motionAt(settings, time, sign, reaction, interaction = [sign, 0]) {
    const delay = settings['Motion.Delay'] ?? 0;
    const duration = settings['Motion.Duration'] ?? 1;
    if (!settings['Motion.Enabled'] || time < delay || (!settings['Motion.HoldEnd'] && time >= delay + duration)) return [0, 0];
    const amount = mix(settings['Motion.FromDistance'] ?? 0, settings['Motion.ToDistance'] ?? 0,
      ease((time - delay) / duration, settings['Motion.Ease'])) * 48;
    const direction = settings['Motion.Direction'] ?? (reaction ? 3 : 0);
    const vector = [[sign, 0], [-sign, 0], interaction, interaction.map(value => -value),
      [1, 0], [-1, 0], [0, -1], [0, 1]][direction];
    return vector.map(value => value * amount);
  }

  function echoAt(settings, time) {
    const delay = settings['Echo.Delay'] ?? 0;
    const duration = settings['Echo.Duration'] ?? 1;
    const t = (time - delay) / duration;
    if (!settings['Echo.Enabled'] || t < 0 || t >= 1) return null;
    return {
      scale: mix(settings['Echo.FromScale'] ?? 1, settings['Echo.ToScale'] ?? 1, ease(t, settings['Echo.Ease'])),
      alpha: mix(settings['Echo.FromAlpha'] ?? 0, settings['Echo.ToAlpha'] ?? 0, ease(t, settings['Echo.AlphaEase'])),
    };
  }

  function trajectory(launch, end, projectile, variation) {
    if (!projectile) return null;
    const dx = end.x - launch.x, dy = end.y - launch.y;
    const height = +projectile.ArcHeight * 48;
    let point = u => ({ x: launch.x + dx * u, y: launch.y + dy * u - 4 * height * u * (1 - u) });
    let duration;
    let sample = u => u;
    if (+projectile.Gravity > 0) {
      const gravity = +projectile.Gravity * 48;
      const top = Math.min(launch.y, end.y) - height;
      duration = (Math.sqrt(2 * (launch.y - top) / gravity) + Math.sqrt(2 * (end.y - top) / gravity)) *
        mix(+projectile.FlightTimeScaleMin, +projectile.FlightTimeScaleMax, variation);
      duration = Math.max(0.001, duration);
      const velocity = dy / duration - gravity * duration / 2;
      point = u => ({ x: launch.x + dx * u, y: launch.y + velocity * duration * u + gravity * (duration * u) ** 2 / 2 });
    } else {
      const segments = 48;
      const lengths = [0];
      let last = point(0);
      for (let i = 1; i <= segments; i++) {
        const p = point(i / segments);
        lengths.push(lengths[i - 1] + Math.hypot(p.x - last.x, p.y - last.y));
        last = p;
      }
      const total = lengths[segments];
      duration = total / Math.max(1, +projectile.Speed * 48);
      sample = t => {
        const distance = clamp(t) * total;
        const index = lengths.findIndex(value => value >= distance);
        if (index <= 0) return 0;
        return (index - 1 + (distance - lengths[index - 1]) / (lengths[index] - lengths[index - 1])) / segments;
      };
    }
    return { duration: Math.max(0.001, duration), point, sample };
  }

  function plan(unit, clip, action, candidate, combatOptions, inverted, vary, target, clips, board, still) {
    const { origin, enemies, enemyIndex, goal, route, attackOrigin } = board;
    const enemy = enemies[enemyIndex];
    const strike = !!action.attack;
    const start = Board.center(strike ? attackOrigin : origin, unit);
    const destination = Board.center(enemy, target);
    const dx = destination.x - start.x, dy = destination.y - start.y;
    const opposite = Board.movementAt(origin, route, unit, route.length / Board.moveSpeed, false).left;
    const left = Boolean(strike
      ? (dx ? dx < 0 : (Board.same(attackOrigin, goal) && opposite)) !== inverted
      : inverted);
    const sign = left ? -1 : 1;
    const heading = Math.hypot(dx, dy);
    const interaction = heading ? [dx / heading, dy / heading] : [sign, 0];
    const range = Board.distance(attackOrigin, unit, enemy, target);
    const allies = combatOptions.allies ?? [];
    const primaryIsAlly = allies.includes(enemyIndex);
    const legalAttack = strike && !primaryIsAlly && range >= +action.attack.MinRange && range <= +action.attack.MaxRange;
    const splashRule = Combat.splashForAttack(unit, action.attack);
    const anchor = legalAttack && splashRule ? Board.splashCenter(attackOrigin, unit, enemy, target) : null;
    const blast = anchor ? (action.blast ?? ChainBlast.defaults) : null;
    const splash = anchor ? { ...splashRule, anchor,
      indices: Board.splashTargets(anchor, enemyIndex, enemies, target, splashRule.radius) } : null;
    const combat = legalAttack ? Combat.resolve(unit, action.attack, target, board, splash, combatOptions) : null;
    const startingTargets = combat?.starting ?? enemies.map((_, index) => Combat.startingTarget(target, combatOptions.enemies[index]));
    const launchX = left && unit.canTurn ? 2 * unit.facingCenter - clip.launch.x : clip.launch.x;
    const launch = { x: start.x + launchX, y: start.y - clip.launch.y };
    const end = { x: destination.x + target.offset.x, y: destination.y - target.offset.y };
    const cannon = action.cannon;
    const projectile = action.attack?.projectile;
    const groundStrike = action.attack?.groundImpact;
    const path = legalAttack && !cannon && groundStrike === undefined ? trajectory(launch, end, projectile, vary) : null;
    const returning = projectile?.ReturnProjectile === '1';
    const strikes = combat?.strikes.length || 1;
    const interval = strike ? +action.attack.StrikeInterval || 0.6 : 0;
    const releases = Array.from({ length: strikes }, (_, i) => clip.contact + i * interval);
    const impact = releases[0] + (path?.duration ?? 0);
    const impacts = releases.map(t => t + (path?.duration ?? 0));
    const blastWaves = blast ? combat.strikes.map((_, strike) => {
      const occupied = Board.cells(attackOrigin, unit);
      const branches = splash.radius > 0 ? Board.cardinalNeighbors(anchor).map(cell => ({
        cell,
        blocked: !Board.inBounds(cell) || occupied.some(ownCell => Board.same(cell, ownCell)),
      })) : [];
      return ChainBlast.schedule(blast, anchor, branches, impacts[strike], combatOptions.seed, strike, combatOptions.blastReplay);
    }) : [];
    const hitTimes = combat?.strikes.map((hits, strike) => hits.map(hit => ({
      ...hit, time: impacts[strike] + (blast && hit.index !== enemyIndex ? blast.delay : 0),
    }))) ?? [];
    const pose = clip.frames[candidate]?.seconds ?? clip.frames[0].seconds;
    const moveDuration = route.length / Board.moveSpeed;
    let frameTime = clip.frames.map(frame => clip.kind === 3 ? frame.holdOverride ?? (clip.interval.x + clip.interval.y) / 2 : frame.seconds);
    if (strike) frameTime = [pose];
    const starts = frameTime.map((_, i) => frameTime.slice(0, i).reduce((sum, n) => sum + n, 0));
    const cycle = starts.at(-1) + frameTime.at(-1);
    const span = (c, seconds = c.frames[0].seconds) => Math.max(seconds, ...['Motion', 'Echo'].map(key =>
      c.settings[key + '.Enabled'] ? (c.settings[key + '.Delay'] ?? 0) + (c.settings[key + '.Duration'] ?? 0) : 0));
    const spawnPoseEnd = action.spawn === 'light' ? pose : BirthSmoke.duration;
    let beamEnd = 0;
    if (action.spawn === 'light') {
      const frames = clips[beam.clip].frames;
      frames.forEach(frame => texture(frame.url));
      beamEnd = beam.delay + frames.reduce((total, frame) => total + frame.seconds, 0) / beam.rate;
    }
    const transit = action.spawn === 'light' ? Math.max(spawnPoseEnd, beamEnd) :
      action.spawn === 'smoke' ? BirthSmoke.duration : action.fade ? 0.38 : 0;
    const recoilEnd = cannon && clip.settings['Motion.Enabled'] ? releases[0] + clip.settings['Motion.Delay'] +
      clip.settings['Motion.Duration'] : 0;
    const smokeEnd = cannon ? releases.at(-1) + cannon.smokeDuration : 0;
    const poseEnd = Math.max(span(clip, pose), recoilEnd, smokeEnd, returning && path ? impact + path.duration : 0);
    const preparation = legalAttack && board.afterMove ? moveDuration : 0;
    const hitEnd = Math.max(impacts.at(-1) + (cannon?.burstDuration ?? groundStrike?.seconds ?? 0), ...hitTimes.flat().map(hit =>
      hit.time + Math.max(Combat.feedbackSeconds, span(clips[target[hit.reaction]]))));
    const waves = blastWaves.flat().sort((a, b) => a.time - b.time);
    const blastEnd = Math.max(0, ...waves.map(pulse => pulse.time + pulse.duration));
    const duration = transit || (legalAttack
      ? preparation + Math.max(poseEnd, hitEnd, blastEnd, releases.at(-1) + (returning && path ? 2 * path.duration : 0))
      : action.key === 'move' ? still || !moveDuration ? cycle : moveDuration
      : clip.kind === 1 ? span(clip) : cycle);
    return { unit, clip, action, candidate, combat, startingTargets, target, clips, sign, left, interaction, start,
      destination, path, groundStrike, cannon, launch, end, board, range, legalAttack, splashRule, splash, still, impact, impacts, releases, returning, duration,
      frameTime, starts, cycle, moveDuration, poseEnd, spawnPoseEnd, preparation, hitTimes, blast, blastWaves: waves, allies, primaryIsAlly };
  }

  function frameAt(scene, t) {
    if (scene.action.attack) return scene.candidate;
    const local = scene.action.key === 'move' && !scene.still && t < scene.moveDuration ? t % scene.cycle : Math.min(t, scene.cycle - 0.000001);
    return Math.max(0, scene.starts.findLastIndex(start => start <= local));
  }

  function walkingFrame(frames, time) {
    let phase = time % frames.reduce((sum, frame) => sum + frame.seconds, 0);
    return frames.find(frame => (phase -= frame.seconds) < 0) ?? frames[0];
  }

  function guides(unit, x, y) {
    const [w, h] = unit.footprint;
    ctx.strokeStyle = '#73877a';
    ctx.lineWidth = 0.55;
    ctx.setLineDash([3, 3]);
    ctx.strokeRect(x - w * 24, y - h * 24, w * 48, h * 48);
    ctx.strokeStyle = '#c7e97b';
    ctx.beginPath();
    ctx.moveTo(x - w * 24 - 10, y + h * 24 - 5);
    ctx.lineTo(x + w * 24 + 10, y + h * 24 - 5);
    ctx.moveTo(x + unit.facingCenter, y - h * 24 - 8);
    ctx.lineTo(x + unit.facingCenter, y + h * 24 + 6);
    ctx.stroke();
    ctx.setLineDash([]);
  }

  function view(zoom) {
    const width = canvas.clientWidth, height = canvas.clientHeight;
    const overhead = Math.min(98, height * 0.23);
    const bottom = 26;
    const scale = Math.max(0.1, Math.min((width - 22) / (Board.width * Board.size),
      (height - overhead - bottom) / (Board.height * Board.size))) * zoom;
    return { scale, x: width / 2 - (Board.width - 1) * Board.size * scale / 2,
      y: (height + overhead - bottom) / 2 - (Board.height - 1) * Board.size * scale / 2 };
  }

  function cellAt(x, y, zoom) {
    const camera = view(zoom);
    const cell = { x: Math.round((x - camera.x) / camera.scale / Board.size),
      y: Math.round((y - camera.y) / camera.scale / Board.size) };
    return Board.inBounds(cell) ? cell : null;
  }

  function paintCell(cell, fill, outline) {
    const x = cell.x * Board.size - Board.size / 2;
    const y = cell.y * Board.size - Board.size / 2;
    ctx.fillStyle = fill;
    ctx.fillRect(x + 1, y + 1, Board.size - 2, Board.size - 2);
    if (outline) {
      ctx.strokeStyle = outline;
      ctx.lineWidth = 1.6;
      ctx.strokeRect(x + 1, y + 1, Board.size - 2, Board.size - 2);
    }
  }

  function cellDepth(unit, x, y) {
    const col = clamp(Math.round(x / Board.size - (unit.footprint[0] - 1) / 2), 0, Board.width - 1);
    const row = clamp(Math.round(y / Board.size + (unit.footprint[1] - 1) / 2), 0, Board.height - 1);
    return row * (Board.width + 1) + col;
  }

  function targetHealth(point, target, stats, allied) {
    const y = point.y + target.footprint[1] * Board.size / 2 - 6;
    if (stats.hp > 0) {
      const width = Math.min(36, target.footprint[0] * Board.size - 6);
      const left = point.x - width / 2;
      ctx.fillStyle = '#15191d';
      ctx.fillRect(left - 1, y - 1, width + 2, 5);
      ctx.fillStyle = allied ? '#7fb9da' : '#d86e63';
      ctx.fillRect(left, y, width * clamp(stats.hp / stats.maxHp), 3);
      if (stats.shield + stats.temporary > 0) {
        ctx.fillStyle = '#9ed0f7';
        ctx.fillRect(left, y - 3, width * clamp((stats.shield + stats.temporary) / stats.maxHp), 2);
      }
    }
  }

  function targetFeedback(point, hit, elapsed) {
    if (!hit || elapsed < 0 || elapsed > Combat.feedbackSeconds) return;
    const shields = hit.shieldLoss + hit.temporaryLoss;
    const text = [shields ? '盾 −' + shields : '', hit.hpLoss ? '−' + hit.hpLoss : ''].filter(Boolean).join('  ') || '0';
    ctx.save();
    ctx.font = 'bold 16px system-ui';
    ctx.textAlign = 'center';
    ctx.lineWidth = 2.5;
    ctx.strokeStyle = '#1a1714';
    ctx.fillStyle = '#ffe699';
    const textY = point.y - 23 - 10 * clamp(elapsed / Combat.feedbackSeconds);
    ctx.strokeText(text, point.x, textY);
    ctx.fillText(text, point.x, textY);
    ctx.restore();
  }

  function paintBoard(scene, options) {
    const { board, unit, target, action, legalAttack } = scene;
    const colors = { '.': '#3e4d37', f: '#2d4e37', w: '#284954', h: '#696449', s: '#56685e' };
    const ranged = action.attack;
    const one = { footprint: [1, 1] };
    for (const cell of Board.tiles) {
      const terrain = Board.terrainAt(board.map, cell);
      paintCell(cell, colors[terrain]);
      const url = globalThis.summonCatalog.terrain[terrain];
      if (url) sprite(url, cell.x * Board.size, cell.y * Board.size, Board.size - 2, { alpha: 0.38 });
      if (ranged && options.grid) {
        const range = Board.distance(board.attackOrigin, unit, cell, one);
        if (range >= +ranged.MinRange && range <= +ranged.MaxRange) paintCell(cell, '#da624530');
      } else if ((action.key === 'move' || options.mode === 'goal') && board.reach.has(Board.key(cell)) && options.grid) {
        paintCell(cell, '#7fc5e32b');
      }
    }
    if (action.key === 'move' || options.mode === 'goal' || board.afterMove && ranged) {
      for (const step of board.route) paintCell(step, '#a1d4ef50');
      for (const cell of Board.cells(board.goal, unit)) paintCell(cell, '#75b9e44a', '#87c9f3');
    }
    const anchor = ranged ? board.attackOrigin : board.origin;
    for (const cell of Board.cells(anchor, unit)) paintCell(cell, '#c4eb5d36', '#c6e976');
    board.enemies.forEach((enemy, index) => {
      const primary = index === board.enemyIndex;
      const splash = scene.splash?.indices.includes(index);
      const allied = scene.allies.includes(index);
      const outline = allied ? '#93c5e1' : primary ? (legalAttack ? '#ffd184' : '#ec9275') : splash ? '#e8a86e' : '#a9867f';
      const fill = allied ? (splash ? '#93c5e164' : '#93c5e138') : splash ? '#f5a75a64' : '#f1865938';
      for (const cell of Board.cells(enemy, target)) paintCell(cell, fill, outline);
      ctx.fillStyle = outline;
      ctx.font = 'bold 9px system-ui';
      ctx.fillText(String(index + 1), enemy.x * Board.size - 18, enemy.y * Board.size - 12);
    });
    if (options.hover) {
      const placing = options.mode === 'enemy' ? target : unit;
      for (const cell of Board.cells(options.hover, placing)) if (Board.inBounds(cell)) {
        paintCell(cell, options.invalid ? '#f5665a52' : '#f5f5d13d', options.invalid ? '#ff9284' : '#ebf4c8');
      }
    }
  }

  function draw(scene, time, options) {
    const { unit, clip, action, target, clips, startingTargets, sign, left, start, destination, impacts, groundStrike, cannon,
      releases, returning, path, launch, end, legalAttack, board, interaction } = scene;
    const dpr = window.devicePixelRatio || 1;
    const width = Math.round(canvas.clientWidth * dpr), height = Math.round(canvas.clientHeight * dpr);
    if (!width || !height) return;
    if (canvas.width !== width || canvas.height !== height) { canvas.width = width; canvas.height = height; }
    const camera = view(options.zoom);
    const scale = camera.scale * dpr;
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.fillStyle = '#13181d';
    ctx.fillRect(0, 0, width, height);
    ctx.setTransform(scale, 0, 0, scale, camera.x * dpr, camera.y * dpr);
    paintBoard(scene, options);
    const approaching = time < scene.preparation;
    const moving = approaching || action.key === 'move' && !scene.still && board.route.length > 0;
    const position = moving ? Board.movementAt(board.origin, board.route, unit, time, approaching ? false : left) : { ...start, left };
    const { x, y } = position;
    const actionTime = time - scene.preparation;
    const canMove = action.key !== 'move' || scene.still || board.route.length > 0;
    const idle = clips[unit.idle].frames[0];
    const frame = options.frame == null ? clip.frames[frameAt(scene, time)] : clip.frames[options.frame];
    const showingIdle = (action.attack && (!legalAttack || actionTime >= scene.poseEnd) || !canMove ||
      action.spawn === 'light' && time >= scene.spawnPoseEnd ||
      action.key === 'move' && moving && time >= scene.moveDuration) && options.frame == null;
    const walkFrame = approaching ? walkingFrame(clips[unit.move].frames, time) : null;
    const pose = walkFrame ?? (showingIdle ? idle : frame);
    const activeMotion = !approaching && (action.attack || clip.kind === 1);
    const allowMotion = !action.attack?.Tags.includes('Ranged');
    const [mx, my] = cannon && legalAttack && !approaching
      ? motionAt(clip.settings, actionTime - releases[0], sign, false, interaction)
      : activeMotion && allowMotion && !showingIdle
        ? motionAt(clip.settings, actionTime, sign, clip.kind === 1, action.attack ? interaction : undefined) : [0, 0];
    const moveFrame = approaching || action.key === 'move' && !showingIdle;
    const gx = moveFrame ? (pose.ground.x ?? 0) * unit.size / 46 * (position.left ? -1 : 1) : 0;
    const gy = moveFrame ? -(pose.ground.y ?? 0) * unit.size / 46 : 0;
    if (options.grid) {
      guides(unit, x, y);
      guides(target, destination.x, destination.y);
      if (path) {
        ctx.strokeStyle = '#9fad72';
        ctx.lineWidth = 0.65;
        ctx.setLineDash([2, 3]);
        ctx.beginPath();
        for (let i = 0; i <= 40; i++) {
          const p = path.point(i / 40);
          if (i) ctx.lineTo(p.x, p.y); else ctx.moveTo(p.x, p.y);
        }
        ctx.stroke();
        ctx.setLineDash([]);
        for (const p of [launch, end]) {
          ctx.beginPath(); ctx.arc(p.x, p.y, 2, 0, 2 * Math.PI); ctx.stroke();
        }
      }
    }
    const spawnAlpha = action.spawn === 'smoke' && options.frame == null ? BirthSmoke.unitOpacity(time) : 1;
    if (options.ghost) body(unit, idle, x, y, position.left, 0.28 * spawnAlpha);
    if (moving && options.ghost) {
      const end = Board.movementAt(board.origin, board.route, unit, scene.moveDuration, left);
      body(unit, idle, end.x, end.y, end.left, 0.38);
    }
    const alpha = action.fade === 'out' || action.key === 'death' ? 1 - clamp(time / scene.duration) : spawnAlpha;
    const echo = activeMotion && !showingIdle && action.key !== 'death' ? echoAt(clip.settings, actionTime) : null;
    const combatForeground = legalAttack && !approaching && time < scene.duration;
    const movingForeground = moving && time < scene.moveDuration;
    const layers = [{
      priority: combatForeground ? 5 : movingForeground ? 1 : 0,
      depth: cellDepth(unit, x, y),
      paint() {
        if (echo) body(unit, pose, x + mx, y + my, position.left, echo.alpha, echo.scale);
        const flash = clip.kind === 1 && actionTime < Combat.flashSeconds && options.frame == null;
        body(unit, pose, x + mx + gx, y + my + gy, position.left, alpha, 1, flash ? 0.8 : 0);
      },
    }];
    const expected = [pose.url];
    const statuses = [];
    {
      const latestImpact = legalAttack ? impacts.findLastIndex(t => t <= actionTime + 1e-9) : -1;
      board.enemies.forEach((enemy, index) => {
        const primary = index === board.enemyIndex;
        let hit, local;
        for (let i = latestImpact; i >= 0 && !hit; i--) {
          hit = scene.hitTimes[i].find(result => result.index === index && result.time <= actionTime + 1e-9);
          if (hit) local = Math.max(0, actionTime - hit.time);
        }
        const hitClip = hit ? clips[target[hit.reaction]] : null;
        const posed = hitClip && local < hitClip.frames[0].seconds;
        const fatal = hit?.reaction === 'death';
        const point = Board.center(enemy, target);
        const distance = Math.hypot(x - point.x, y - point.y);
        const towardActor = distance ? [(x - point.x) / distance, (y - point.y) / distance] : [-sign, 0];
        const facing = towardActor[0] < 0;
        const frame = posed || fatal ? hitClip.frames[0] : clips[target.idle].frames[0];
        const [tx, ty] = posed ? motionAt(hitClip.settings, local, facing ? -1 : 1, true, towardActor) : [0, 0];
        const alpha = fatal ? 1 - clamp(local / hitClip.frames[0].seconds) : 1;
        const echo = posed && !fatal ? echoAt(hitClip.settings, local) : null;
        const flash = hit && local < Combat.flashSeconds;
        const shake = flash ? Math.sin(local / Combat.feedbackSeconds * 60) * 2 : 0;
        layers.push({
          priority: combatForeground && (primary || hit) ? 4 : 0,
          depth: cellDepth(target, point.x, point.y),
          paint() {
            if (echo) body(target, frame, point.x + tx + shake, point.y + ty, facing, echo.alpha, echo.scale);
            body(target, frame, point.x + tx + shake, point.y + ty, facing, alpha, 1, flash ? 0.8 : 0);
          },
        });
        statuses.push({ point, stats: hit?.after ?? startingTargets[index], hit, local, allied: scene.allies.includes(index) });
        expected.push(frame.url);
      });
      layers.sort((a, b) => a.priority - b.priority || a.depth - b.depth);
      for (const layer of layers) layer.paint();
      if (legalAttack && groundStrike) {
        expected.push(groundStrike.url);
        if (groundStrike.tether) expected.push(groundStrike.tether);
        const local = actionTime - impacts.findLast(time => time <= actionTime);
        if (local >= 0 && local < groundStrike.seconds) {
          const size = unit.size * clip.frames[0].scale * groundStrike.size;
          const cell = board.enemies[board.enemyIndex];
          const groundX = cell.x * Board.size + sign * Board.size * groundStrike.xCells;
          const groundY = cell.y * Board.size + Board.size * groundStrike.yCells;
          const offset = groundStrike.anchor;
          if (groundStrike.tether && clip.tetherOrigin && !showingIdle) {
            const hand = clip.tetherOrigin;
            const attachment = groundStrike.attachment;
            tether(groundStrike.tether, {
              x: x + mx + (left ? 2 * unit.facingCenter - hand.x : hand.x),
              y: y + my - hand.y,
            }, {
              x: groundX + sign * (attachment.x - offset.x) * size,
              y: groundY - (attachment.y - offset.y) * size,
            }, groundStrike.linkSize);
          }
          sprite(groundStrike.url, groundX + sign * (0.5 - offset.x) * size,
            groundY + (offset.y - 0.5) * size, size, { mirror: left, uv: groundStrike.uv });
        }
      } else if (path) {
        const projectile = action.attack.projectile;
        expected.push(projectile.url);
        for (const release of releases) {
          const f = (actionTime - release) / path.duration;
          if (f < 0 || f >= (returning ? 2 : 1)) continue;
          const u = f > 1 ? 2 - f : path.sample(f);
          const point = path.point(u), a = path.point(clamp(u - 0.001)), b = path.point(clamp(u + 0.001));
          if (projectile.tether) {
            expected.push(projectile.tether);
            const offset = clip.tetherOrigin;
            const origin = offset ? { x: start.x + (left ? 2 * unit.facingCenter - offset.x : offset.x), y: start.y - offset.y } : launch;
            tether(projectile.tether, origin, point);
          }
          const spin = +projectile.SpinSpeed;
          const angle = returning ? Math.round(spin * 2 * path.duration / 360) * 2 * Math.PI * ease(f / 2, 4) * sign :
            Math.atan2(b.y - a.y, b.x - a.x) + spin * (actionTime - release) * Math.PI / 180;
          sprite(projectile.url, point.x, point.y, +projectile.Size, { angle, mirror: returning && left });
        }
      }
    }
    const blastReady = !scene.blast || ChainBlast.paint(ctx, scene, actionTime);
    const cannonReady = !cannon || !legalAttack || CannonEffects.paint(ctx, scene, actionTime, mx, my);
    let spawnReady = true;
    if (options.frame == null && action.spawn === 'light') {
      const frames = clips[beam.clip].frames;
      const local = (time - beam.delay) * beam.rate;
      if (local >= 0) {
        let elapsed = local;
        for (const [index, frame] of frames.entries()) {
          if (elapsed < frame.seconds) {
            const scale = beam.size * (beam.scaleWithModel ? unit.size / 46 : 1);
            const size = scale * frame.scale;
            const fade = index === frames.length - 1 ? 1 - elapsed / frame.seconds : 1;
            expected.push(frame.url);
            sprite(frame.url, x + (.5 - beam.anchor.x) * size + frame.x * scale / 46,
              y + 19 + (beam.anchor.y - .5) * size - frame.y * scale / 46,
              size, { alpha: beam.opacity * fade, uv: frame.uv });
            break;
          }
          elapsed -= frame.seconds;
        }
      }
    } else if (options.frame == null && action.spawn === 'smoke') {
      const layout = bodyLayout(unit, pose, x, y, position.left);
      const foot = unit.smokeFoot;
      const footX = layout.x + foot.x * layout.size * (layout.mirror ? -1 : 1);
      const footY = layout.y + foot.y * layout.size;
      spawnReady = BirthSmoke.paint(ctx, footX, footY,
        Math.max(55, layout.size * 1.43), Math.max(58, layout.size * 1.28), time);
    }
    for (const { point, stats, allied } of statuses) targetHealth(point, target, stats, allied);
    for (const { point, hit, local } of statuses) targetFeedback(point, hit, local);
    const active = expected.map(texture);
    status.textContent = active.some(img => img.complete && !img.naturalWidth) ? '图片读取失败' :
      active.some(img => !img.complete) ? '载入素材…' : !spawnReady ? '当前浏览器无法显示入场烟雾 Shader' :
        !blastReady || !cannonReady ? '当前浏览器无法显示炮击或爆炸 Shader' : '';
  }

  return { plan, frameAt, draw, thumbnail, clamp, cellAt };
})();
