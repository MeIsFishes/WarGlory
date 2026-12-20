'use strict';

const Preview = (() => {
  const canvas = document.getElementById('preview');
  const ctx = canvas.getContext('2d');
  const status = document.getElementById('image-status');
  const images = new Map();
  const silhouettes = new Map();
  const dyedSprites = new Map();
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

  function smoothstep(min, max, value) {
    const t = clamp((value - min) / (max - min));
    return t * t * (3 - 2 * t);
  }

  function dyedSprite(url, img, color) {
    const cached = dyedSprites.get(url);
    if (cached?.color === color) return cached.canvas;
    const canvas = cached?.canvas ?? document.createElement('canvas');
    canvas.width = img.naturalWidth;
    canvas.height = img.naturalHeight;
    const paint = canvas.getContext('2d', { willReadFrequently: true });
    paint.drawImage(img, 0, 0);
    const pixels = paint.getImageData(0, 0, canvas.width, canvas.height);
    const values = pixels.data;
    const team = [1, 3, 5].map(index => parseInt(color.slice(index, index + 2), 16) / 255);
    // Blue source profile and lightness preservation from Crown_UnitDye.shader.
    for (let i = 0; i < values.length; i += 4) {
      if (!values[i + 3]) continue;
      const r = values[i] / 255, g = values[i + 1] / 255, b = values[i + 2] / 255;
      const hi = Math.max(r, g, b), lo = Math.min(r, g, b), scale = Math.max(hi, .03);
      const mask = smoothstep(.16, .38, (b - r) / scale) * smoothstep(.04, .20, (b - g) / scale) *
        smoothstep(.22, .42, (hi - lo) / scale);
      if (!mask) continue;
      for (let channel = 0; channel < 3; channel++) {
        const tinted = clamp(team[channel] * hi / .7 + (1 - team[channel]) * lo * .12);
        values[i + channel] = mix(values[i + channel], 255 * tinted, mask);
      }
    }
    paint.putImageData(pixels, 0, 0);
    dyedSprites.set(url, { color, canvas });
    return canvas;
  }

  function sprite(url, x, y, size,
    { alpha = 1, mirror = false, angle = 0, uv = [0, 0, 1, 1], flash = 0, dye = '' } = {}, paint = ctx) {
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
    const source = dye ? dyedSprite(url, img, dye) : img;
    paint.drawImage(source, img.naturalWidth * uv[0], img.naturalHeight * (1 - uv[1] - uv[3]), sw, sh,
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
      size: unit.size * frame.scale * (1 + 2 * (frame.rasterPadding ?? 0)), mirror };
  }

  function body(unit, frame, x, y, left, alpha = 1, scale = 1, flash = 0, paint = ctx) {
    const layout = bodyLayout(unit, frame, x, y, left);
    sprite(frame.url, layout.x, layout.y, layout.size * scale,
      { alpha, mirror: layout.mirror, uv: frame.uv, flash, dye: unit.teamColor }, paint);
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
    const pixels = Board.size;
    const dx = (end.x - launch.x) / pixels;
    const dy = (launch.y - end.y) / pixels;
    const height = Number(projectile.ArcHeight);
    const gravity = Number(projectile.Gravity);
    // The game solves in cells with positive Y up. Only the browser's drawing coordinates are inverted.
    if (gravity > 0) {
      const scale = mix(+projectile.FlightTimeScaleMin, +projectile.FlightTimeScaleMax, variation);
      const duration = AttackTimeline.BallisticSeconds(0, dy, height, gravity, scale);
      const randomized = +projectile.FlightTimeScaleMin !== 1 || +projectile.FlightTimeScaleMax !== 1;
      const velocity = randomized && duration > 0 ? AttackTimeline.BallisticVelocityY(0, dy, gravity, duration) :
        AttackTimeline.ApexVelocityY(0, dy, height, gravity);
      return { duration, sample: u => u, point(u) {
        const seconds = duration * u;
        return { x: launch.x + dx * pixels * u,
          y: launch.y - pixels * (velocity * seconds - gravity * seconds * seconds / 2) };
      } };
    }
    const length = AttackTimeline.ArcLength(dx, dy, height, 1);
    return { duration: length / Number(projectile.Speed),
      point: u => ({ x: launch.x + dx * pixels * u, y: launch.y - pixels * (dy * u + AttackTimeline.ArcHeightAt(height, u)) }),
      sample: t => t <= 0 || t >= 1 ? clamp(t) : AttackTimeline.ArcProgress(dx, dy, height, t * length) };
  }

  function flightFor(projectile, launch, end, board, unit, variation) {
    if (!projectile) return null;
    let from = launch, to = end;
    const descent = Number(projectile.DescentSeconds) || 0;
    const hold = Number(projectile.HoldSeconds) || 0;
    if (descent > 0) {
      const groundOffset = Number(projectile.GroundOffset) || 0;
      if (projectile.DescendAtTarget === '1') {
        to = { x: to.x, y: to.y - groundOffset };
        from = to;
      } else {
        const aim = board.enemies[board.enemyIndex];
        const { x, y } = board.attackOrigin;
        const edge = { x: clamp(aim.x, x, x + unit.footprint[0] - 1),
          y: clamp(aim.y, y - unit.footprint[1] + 1, y) };
        const dx = aim.x - edge.x, dy = aim.y - edge.y;
        const distance = Math.hypot(dx, dy) || 1;
        from = { x: (edge.x + dx / distance * AttackTimeline.SweepLeadCells) * Board.size,
          y: (edge.y + dy / distance * AttackTimeline.SweepLeadCells) * Board.size - groundOffset };
        to = { x: aim.x * Board.size, y: aim.y * Board.size - groundOffset };
      }
    } else if (Number(projectile.LaunchClearance) > 0) {
      const dx = to.x - from.x, dy = to.y - from.y;
      const distance = Math.hypot(dx, dy);
      const clearance = distance
        ? Math.min(Number(projectile.Size) * Number(projectile.LaunchClearance) / distance, 0.25)
        : 0;
      from = { x: from.x + dx * clearance, y: from.y + dy * clearance };
    }
    const path = trajectory(from, to, projectile, variation);
    const travelDelay = AttackTimeline.TravelDelay(descent, hold);
    return { path, projectile, launch: from, end: to, travelDelay,
      seconds: AttackTimeline.ImpactAt(travelDelay, path.duration),
      returning: projectile.ReturnProjectile === '1',
      beamHold: projectile.Beam === '1' ? Number(projectile.BeamHoldSeconds) : 0 };
  }

  function reactionPose(clips, target, hit, attack) {
    const dedicated = hit.reaction === 'death' && target.dedicatedDeath;
    const type = attack.HitType;
    const elemental = attack.reactionSeconds || AttackTimeline.ElementalReactionSeconds(type);
    const keepIdle = !dedicated && (attack.healing || type === 'FrostHeavy' || type === 'LightningHeavy');
    const reactionClip = clips[keepIdle ? target.idle : target[hit.reaction]];
    const pose = dedicated
      ? reactionClip.frames.reduce((duration, frame) => duration + frame.seconds, 0)
      : reactionClip.frames[0].seconds;
    const motion = ['Motion', 'Echo'].map(key => reactionClip.settings[key + '.Enabled']
      ? (reactionClip.settings[key + '.Delay'] ?? 0) + (reactionClip.settings[key + '.Duration'] ?? 0) : 0);
    const seconds = !dedicated && elemental > 0 ? elemental : Math.max(pose, ...motion);
    return { clip: reactionClip, keepIdle, dedicated, pose,
      seconds: hit.reaction === 'death' ? Math.max(seconds, AttackTimeline.DeathSoundDelay) : seconds };
  }

  function plan(unit, clip, action, candidate, combatOptions, inverted, vary, target, clips, board, still) {
    const { origin, enemies, enemyIndex, goal, route, attackOrigin } = board;
    const enemy = enemies[enemyIndex];
    const strike = !!action.attack;
    const moveClip = action.key === 'move' ? clip : clips[unit.move];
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
    const legalAttack = strike && primaryIsAlly === !!action.attack.healing && range >= +action.attack.MinRange && range <= +action.attack.MaxRange;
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
    const groundStrike = action.attack?.groundImpact;
    const strikes = combat?.strikes.length || 1;
    const configuredInterval = Number(action.attack?.StrikeInterval);
    const strikeStarts = Array.from({ length: strikes }, (_, i) => AttackTimeline.StrikeAt(i, configuredInterval));
    const strikeFrames = strikeStarts.map((_, i) => (candidate + i) % clip.frames.length);
    const releases = strikeStarts.map(time => AttackTimeline.ReleaseAt(time, clip.contact));
    const flights = releases.map((release, index) => {
      const attack = action.attack;
      if (!legalAttack || cannon || !attack.projectile) return null;
      const primary = combat.strikes[index]?.[0];
      const projectile = primary?.highRoll && attack.projectile.strong ? attack.projectile.strong : attack.projectile;
      const reaction = primary && attack.ImpactAtTargetCenter === '1' ? reactionPose(clips, target, primary, attack) : null;
      let endpoint = end;
      if (reaction) {
        const targetLeft = start.x < destination.x;
        const frame = reaction.clip.frames[0];
        const center = bodyLayout(target, frame, destination.x, destination.y, targetLeft);
        const direction = heading ? [-dx / heading, -dy / heading] : [0, 0];
        const [rx, ry] = motionAt(reaction.clip.settings, 0, targetLeft ? -1 : 1, true, direction);
        endpoint = { x: center.x + rx, y: center.y + ry };
      }
      const flight = flightFor(projectile, launch, endpoint, board, unit, vary);
      const impactAt = AttackTimeline.ImpactAt(release, flight.seconds);
      const returnAt = flight.returning ? AttackTimeline.ImpactAt(impactAt, flight.seconds) : null;
      return { ...flight, release, impactAt, returnAt };
    });
    const path = flights[0]?.path ?? null;
    const impacts = releases.map((time, index) => flights[index]?.impactAt ?? AttackTimeline.ImpactAt(time, 0));
    const impact = impacts[0];
    const blastWaves = blast ? combat.strikes.map((_, strike) => {
      const occupied = Board.cells(attackOrigin, unit);
      const branches = splash.radius > 0 ? Board.cardinalNeighbors(anchor).map(cell => ({
        cell,
        blocked: !Board.inBounds(cell) || occupied.some(ownCell => Board.same(cell, ownCell)),
      })) : [];
      return ChainBlast.schedule(blast, anchor, branches, impacts[strike], combatOptions.seed, strike, combatOptions.blastReplay);
    }) : [];
    const firstReactions = new Map();
    const hitTimes = combat?.strikes.map((hits, strike) => hits.map(hit => {
      const time = AttackTimeline.ReactionAt(impacts[strike], blast && hit.index !== enemyIndex ? blast.delay : 0);
      const reaction = reactionPose(clips, target, hit, action.attack);
      if (!firstReactions.has(hit.index)) firstReactions.set(hit.index, time);
      const elemental = AttackTimeline.ElementalReactionSeconds(action.attack.HitType);
      const effect = Math.max(action.attack.impactSeconds ?? 0, action.attack.reactionEffectSeconds ||
        AttackTimeline.ElementalEffectSeconds(action.attack.HitType));
      const pose = strikes > 1 && !reaction.dedicated && !elemental
        ? AttackTimeline.RemainingReaction(reaction.pose, reaction.seconds, firstReactions.get(hit.index), time)
        : reaction.seconds;
      return { ...hit, time, reactionClip: reaction.clip.id, reactionPoseSeconds: reaction.seconds,
        keepIdle: reaction.keepIdle, dedicated: reaction.dedicated, feedbackSeconds: AttackTimeline.ReactionSpan(pose, effect) };
    })) ?? [];
    const pose = clip.frames[candidate]?.seconds ?? clip.frames[0].seconds;
    const moveDuration = route.length / Board.moveSpeed;
    let frameTime = clip.frames.map(frame => clip.kind === 3 ? frame.holdOverride ?? (clip.interval.x + clip.interval.y) / 2 : frame.seconds);
    if (strike && !clip.playSequence) frameTime = [pose];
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
    const recoilEnd = cannon && clip.settings['Motion.Enabled'] ? releases.at(-1) + clip.settings['Motion.Delay'] +
      clip.settings['Motion.Duration'] : 0;
    const smokeEnd = cannon ? releases.at(-1) + cannon.smokeDuration : 0;
    const muzzle = action.attack?.muzzle;
    const muzzleEnd = muzzle ? releases.at(-1) + muzzle.delay + muzzle.duration : 0;
    const lastStrikeStart = strikeStarts.at(-1);
    const poseEnd = Math.max(lastStrikeStart + span(clip, clip.playSequence ? cycle : clip.frames[strikeFrames.at(-1)].seconds), recoilEnd, smokeEnd, muzzleEnd,
      ...flights.map(flight => flight?.returnAt ?? 0));
    // Like the game, the combo shares one body movement while each pose and echo has its own clock.
    const motionSettings = lastStrikeStart && clip.settings['Motion.Enabled'] ? {
      ...clip.settings,
      'Motion.Duration': (clip.settings['Motion.Duration'] ?? 1) + lastStrikeStart,
      'Motion.HoldEnd': true,
    } : clip.settings;
    const preparation = legalAttack && board.afterMove ? moveDuration : 0;
    const hitEnd = Math.max(AttackTimeline.ReactionAt(impacts.at(-1), cannon?.burstDuration ?? groundStrike?.seconds ?? 0),
      ...hitTimes.flat().map(hit => AttackTimeline.ActionEnd(0, hit.time, hit.feedbackSeconds)),
      ...flights.map(flight => flight ? AttackTimeline.ReactionAt(flight.impactAt,
        Math.max(flight.beamHold, flight.projectile.afterglow ?? 0)) : 0));
    const waves = blastWaves.flat().sort((a, b) => a.time - b.time);
    const blastEnd = blast
      ? AttackTimeline.ReactionAt(impacts.at(-1), AttackTimeline.BlastVisualSpan(blast.travel, blast.duration))
      : 0;
    const duration = transit || (legalAttack
      ? preparation + AttackTimeline.ActionEnd(poseEnd, 0, Math.max(hitEnd, blastEnd))
      : action.key === 'move' ? still || !moveDuration ? cycle : moveDuration
      : clip.kind === 1 ? span(clip) : cycle);
    return { unit, clip, moveClip, action, combat, startingTargets, target, clips, sign, left, interaction, start,
      destination, path, flights, groundStrike, cannon, launch: flights[0]?.launch ?? launch, end: flights[0]?.end ?? end,
      board, range, legalAttack, splashRule, splash, still, impact, impacts, releases, duration,
      frameTime, starts, cycle, moveDuration, poseEnd, spawnPoseEnd, preparation, strikeStarts, strikeFrames, motionSettings,
      hitTimes, blast, blastWaves: waves, allies, primaryIsAlly };
  }

  function strikeAt(scene, actionTime) {
    return Math.max(0, scene.strikeStarts.findLastIndex(start => start <= actionTime + 1e-9));
  }

  function frameAt(scene, t) {
    if (scene.action.attack) {
      t -= scene.preparation;
      if (!scene.clip.playSequence) return scene.strikeFrames[strikeAt(scene, t)];
    }
    const local = scene.action.key === 'move' && !scene.still && t < scene.moveDuration ? t % scene.cycle : Math.min(t, scene.cycle - 0.000001);
    return Math.max(0, scene.starts.findLastIndex(start => start <= local));
  }

  function timedFrame(frames, time, loop = false) {
    let phase = loop ? time % frames.reduce((sum, frame) => sum + frame.seconds, 0) : time;
    return frames.find(frame => (phase -= frame.seconds) < 0) ?? frames.at(-1);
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
    const text = hit.healing != null ? '+' + hit.healing : [shields ? '盾 −' + shields : '', hit.hpLoss ? '−' + hit.hpLoss : ''].filter(Boolean).join('  ') || '0';
    ctx.save();
    ctx.font = 'bold 16px system-ui';
    ctx.textAlign = 'center';
    ctx.lineWidth = 2.5;
    ctx.strokeStyle = '#1a1714';
    ctx.fillStyle = hit.healing != null ? '#9cecab' : '#ffe699';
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
      releases, flights, path, launch, end, legalAttack, board, interaction } = scene;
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
    const position = moving
      ? Board.movementAt(board.origin, board.route, unit, time, approaching ? false : left, scene.moveClip?.easeMovementEndpoints)
      : { ...start, left };
    const { x, y } = position;
    const actionTime = time - scene.preparation;
    const activeStrike = strikeAt(scene, actionTime);
    const canMove = action.key !== 'move' || scene.still || board.route.length > 0;
    const idle = clips[unit.idle].frames[0];
    const frameIndex = options.frame ?? frameAt(scene, time);
    const frame = clip.frames[frameIndex];
    const showingIdle = (action.attack && (!legalAttack || actionTime >= scene.poseEnd) || !canMove ||
      action.spawn === 'light' && time >= scene.spawnPoseEnd ||
      action.key === 'move' && moving && time >= scene.moveDuration) && options.frame == null;
    const walkFrame = approaching ? timedFrame(scene.moveClip.frames, time, true) : null;
    const pose = walkFrame ?? (showingIdle ? idle : frame);
    const activeMotion = !approaching && (action.attack || clip.kind === 1);
    const allowMotion = !action.attack?.ranged && !action.attack?.projectile;
    const [mx, my] = cannon && legalAttack && !approaching
      ? motionAt(clip.settings, actionTime - releases[activeStrike], sign, false, interaction)
      : activeMotion && allowMotion && !showingIdle
        ? motionAt(scene.motionSettings, actionTime, sign, clip.kind === 1, action.attack ? interaction : undefined) : [0, 0];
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
    const echo = activeMotion && !showingIdle && action.key !== 'death'
      ? echoAt(clip.settings, actionTime - scene.strikeStarts[activeStrike]) : null;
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
        const hitClip = hit ? clips[hit.reactionClip] : null;
        const posed = hitClip && !hit.keepIdle && local < hit.reactionPoseSeconds;
        const fatal = hit?.reaction === 'death';
        const point = Board.center(enemy, target);
        const distance = Math.hypot(x - point.x, y - point.y);
        const towardActor = distance ? [(x - point.x) / distance, (y - point.y) / distance] : [-sign, 0];
        const facing = towardActor[0] < 0;
        const frame = hit?.dedicated ? timedFrame(hitClip.frames, local) :
          posed || fatal ? hitClip.frames[0] : clips[target.idle].frames[0];
        const [tx, ty] = posed ? motionAt(hitClip.settings, local, facing ? -1 : 1, true, towardActor) : [0, 0];
        const alpha = fatal && !hit.dedicated ? 1 - clamp(local / hit.reactionPoseSeconds) : 1;
        const echo = posed && !fatal ? echoAt(hitClip.settings, local) : null;
        const flash = hit && hit.healing == null && local < Combat.flashSeconds;
        const shake = flash ? Math.sin(local / Combat.feedbackSeconds * 60) * 2 : 0;
        layers.push({
          priority: combatForeground && (primary || hit) ? 4 : 0,
          depth: cellDepth(target, point.x, point.y),
          paint() {
            if (echo) body(target, frame, point.x + tx + shake, point.y + ty, facing, echo.alpha, echo.scale);
            const bodyX = point.x + tx + shake, bodyY = point.y + ty;
            body(target, frame, bodyX, bodyY, facing, alpha, 1, flash ? 0.8 : 0);
            const attack = action.attack;
            if (!hit || !attack || options.frame != null) return;
            const shape = bodyLayout(target, frame, bodyX, bodyY, facing);
            const targetImage = texture(frame.url);
            const sw = targetImage.naturalWidth * frame.uv[2];
            const sh = targetImage.naturalHeight * frame.uv[3];
            if (sw && sh) {
              const size = shape.size / Math.max(sw, sh);
              MagicEffects.reaction(ctx, attack.reactionShader, frame, shape, sw * size, sh * size,
                attack.hitKind, local, alpha, index);
            }
            const effects = attack.impactEffects.filter(effect => MagicEffects.isBolt(effect.shader));
            const effect = effects.find(effect => effect.heavy === (hit.reaction !== 'light')) ?? effects[0];
            if (!effect || local >= effect.seconds) return;
            const size = effect.size * (effect.scaleWithModel ? target.size / 46 : 1);
            if (!MagicEffects.bolt(ctx, effect.shader, shape.x, shape.y, size, size, local, 1, local / effect.seconds)) {
              const fallback = timedFrame(effect.frames, local);
              expected.push(fallback.url);
              sprite(fallback.url, shape.x, shape.y, size * fallback.scale, { alpha, uv: fallback.uv });
            }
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
      }
      if (legalAttack) {
        for (const flight of flights) {
          if (!flight) continue;
          const { projectile, path: segment, release, travelDelay, impactAt, returning, returnAt, beamHold } = flight;
          const animated = projectile.animation && clips[projectile.animation];
          const visibleUntil = returnAt ?? AttackTimeline.ReactionAt(impactAt, Math.max(beamHold, projectile.afterglow ?? 0));
          if (actionTime < release - projectile.charge || actionTime >= visibleUntil) continue;
          const elapsed = actionTime - release;
          const f = segment.duration > 0 ? clamp((elapsed - travelDelay) / segment.duration) : 1;
          const u = returning && actionTime > impactAt ? 1 - clamp((actionTime - impactAt) / flight.seconds) : segment.sample(f);
          const point = segment.point(u), a = segment.point(clamp(u - 0.001)), b = segment.point(clamp(u + 0.001));
          if (projectile.tether) {
            expected.push(projectile.tether);
            const offset = clip.tetherOrigin;
            const origin = offset ? { x: start.x + (left ? 2 * unit.facingCenter - offset.x : offset.x), y: start.y - offset.y } : flight.launch;
            tether(projectile.tether, origin, point);
          }
          const spin = +projectile.SpinSpeed;
          const angle = returning ? Math.round(spin * 2 * flight.seconds / 360) * 2 * Math.PI *
            ease(elapsed / (2 * flight.seconds), 4) * sign :
            Math.atan2(b.y - a.y, b.x - a.x) + spin * Math.max(0, elapsed) * Math.PI / 180;
          const age = elapsed < 0 && projectile.charge > 0 ? clamp(1 + elapsed / projectile.charge) : f;
          const phase = elapsed >= impactAt - release && projectile.afterglow > 0
            ? clamp((actionTime - impactAt) / projectile.afterglow) : -1;
          if (MagicEffects.bolt(ctx, projectile.shader, point.x, point.y, +projectile.Size,
            +projectile.SurfaceHeight || +projectile.Size, elapsed, age, phase, angle)) continue;
          const projectileImage = animated ? timedFrame(animated.frames, Math.max(0, elapsed), true).url : projectile.url;
          if (projectileImage) {
            expected.push(projectileImage);
            sprite(projectileImage, point.x, point.y, +projectile.Size, { angle, mirror: returning && left });
          }
        }
      }
    }
    const blastReady = !scene.blast || ChainBlast.paint(ctx, scene, actionTime);
    const cannonReady = !cannon || !legalAttack || CannonEffects.paint(ctx, scene, actionTime, mx, my);
    const muzzle = action.attack?.muzzle;
    let muzzleReady = true;
    if (muzzle && legalAttack && options.frame == null && !showingIdle && !approaching) {
      const origin = muzzle.frameOrigins[frameIndex];
      const mirror = left && unit.canTurn;
      const muzzleX = mirror ? 2 * unit.facingCenter - origin.x : origin.x;
      muzzleReady = CannonEffects.paintMuzzle(ctx, muzzle, actionTime - releases[activeStrike],
        x + mx + muzzleX, y + my - origin.y, mirror);
    }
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
        !blastReady || !cannonReady || !muzzleReady ? '当前浏览器无法显示武器特效 Shader' : '';
  }

  return { plan, frameAt, draw, thumbnail, clamp, cellAt };
})();
