'use strict';

const WorkbenchAudio = (() => {
  const { maxConcurrent, falloff } = globalThis.summonCatalog.audioOptions;
  const blastSound = globalThis.summonCatalog.blastSound;
  const birthSounds = globalThis.summonCatalog.birthSounds;
  const deathDelay = AttackTimeline.DeathSoundDelay;
  const bank = document.getElementById('audio-bank');
  const sources = new Map();
  const active = new Map();
  let master = 0.85;
  let enabled = true;
  let generation = 0;

  function schedule(scene, bowSound, bombSound, anchorSound) {
    const cues = [];
    const add = (event, time, label) => {
      if (!event.sound || time > scene.duration + 0.000001) return;
      cues.push({ url: event.sound, key: event.key ?? event.values['Audio.Key'], time, label,
        gain: event.values?.['Audio.Volume'] ?? 1 });
    };
    const addDeath = (unit, time, label) => {
      for (const event of unit.deathSounds) add(event, time + deathDelay, label);
    };
    const addLoop = (clip, limit, label, offset = 0) => {
      const starts = [0];
      for (const frame of clip.frames) starts.push(starts.at(-1) + frame.seconds);
      const cycle = starts.at(-1);
      if (!clip.events.length || !(cycle > 0)) return;
      for (let start = 0; start < limit; start += cycle) {
        for (const event of clip.events) {
          const time = start + starts[event.frame];
          if (time < limit) add(event, time + offset, label);
        }
      }
    };
    if (scene.action.attack) {
      if (!scene.legalAttack) return cues;
      addLoop(scene.clips[scene.unit.move], scene.preparation, '移动');
      for (const pulse of scene.blastWaves) {
        const variation = Math.abs(pulse.cell.x * 13 + pulse.cell.y * 7 + pulse.step * 5) % 9;
        cues.push({ url: blastSound, key: 'hammer-blast', time: scene.preparation + pulse.time, blast: true,
          label: pulse.step === 0 ? '中心爆炸' : '传播第 ' + pulse.step + ' 段爆炸',
          gain: 0.52 * (0.65 + 0.35 * pulse.size), rate: 0.95 + 0.0125 * variation });
      }
      // Keep projectile launches. Melee impact audio is supplied by the center blast.
      const poseEvents = scene.cannon || (scene.blast && !scene.path) ? [] : scene.clip.events;
      const deaths = new Set();
      for (const [index, hits] of scene.hitTimes.entries()) {
        const releaseAt = scene.preparation + scene.releases[index];
        const poseAt = scene.preparation + scene.strikeStarts[index];
        const flight = scene.flights[index];
        if (flight?.projectile.animation)
          addLoop(scene.clips[flight.projectile.animation], flight.seconds + flight.beamHold, '弹道', releaseAt);
        if (scene.cannon) {
          add({ sound: scene.cannon.sound, key: 'CannonFire', values: { 'Audio.Volume': 0.95 } }, releaseAt, '炮声');
        }
        if (!anchorSound) {
          for (const event of scene.groundStrike?.events ?? []) add(event, releaseAt, '弓箭脱手');
        }
        for (const event of poseEvents) {
          if (event.frame !== scene.strikeFrames[index]) continue;
          const audioKey = event.values?.['Audio.Key'];
          if (scene.path && (audioKey === 'Crown_Sfx_BombRelease' || audioKey === 'Crown_Sfx_BombReleaseHeavy')) {
            add({ ...event, sound: bombSound?.url ?? event.sound }, releaseAt, '炸弹脱手');
          } else if (bowSound && audioKey === 'Crown_Sfx_BowRelease') {
            add({ ...event, sound: bowSound.url }, releaseAt, '弓箭脱手');
          } else add(event, poseAt, '攻击姿态');
        }
        for (const hit of hits) {
          const hitAt = scene.preparation + hit.time;
          const primary = hit.index === scene.board.enemyIndex;
          const label = (scene.allies.includes(hit.index) ? '友军 ' : '敌军 ') + (hit.index + 1);
          if (primary && anchorSound?.formal) {
            for (const event of scene.groundStrike?.events ?? []) add(event, hitAt, '战锚落地');
          } else if (primary && anchorSound?.url) {
            add({ sound: anchorSound.url, key: anchorSound.url, values: { 'Audio.Volume': 0.65 } }, hitAt, '战锚落地');
          } else if (!scene.blast && (scene.action.attack.MuteHitSound !== '1' || (primary && anchorSound))) {
            for (const event of hit.keepIdle ? [] : scene.clips[hit.reactionClip].events) {
              add(event, hitAt, primary ? '主目标受击' : label + ' 溅射受击');
            }
          }
          if (hit.reaction === 'death' && !deaths.has(hit.index)) {
            addDeath(scene.target, hitAt, label + ' 死亡');
            deaths.add(hit.index);
          }
        }
      }
    } else if (scene.action.spawn) {
      const light = scene.action.spawn === 'light';
      add(birthSounds[scene.action.spawn], light ? globalThis.summonCatalog.beam.delay : 0, light ? '征召白光' : '入场烟雾');
    } else if (scene.action.key === 'move') {
      addLoop(scene.clip, scene.still ? scene.duration : scene.moveDuration, '移动');
    } else if (!scene.action.fade) {
      for (const event of scene.clip.events) add(event, scene.starts[event.frame] ?? 0, '动作帧音效');
      if (scene.action.key === 'death') addDeath(scene.unit, 0, '死亡');
    }
    return cues.sort((a, b) => a.time - b.time);
  }

  function source(url) {
    if (!sources.has(url)) {
      const sound = new Audio();
      sound.preload = 'auto';
      sound.src = url;
      bank.append(sound);
      sources.set(url, sound);
    }
    return sources.get(url);
  }

  function prime(cues) {
    for (const cue of cues) source(cue.url);
  }

  function play(cues, onError) {
    if (!enabled || master === 0) return;
    const samples = new Map();
    const blasts = [];
    const activeBlasts = [...active.values()].filter(voice => voice.blast).length;
    let concurrent = active.size - activeBlasts;
    for (const cue of cues) {
      if (cue.blast) {
        blasts.push(cue);
        continue;
      }
      if (concurrent >= maxConcurrent) continue;
      const identity = cue.url + '|' + cue.time;
      const gain = cue.gain * falloff ** concurrent++;
      const sample = samples.get(identity);
      if (sample) sample.gain += gain;
      else samples.set(identity, { url: cue.url, gain });
    }
    for (const sample of samples.values()) playVoice(sample, onError);
    // A pulse always gets its own voice, even when several pulses share a frame.
    const blastScale = 1 / Math.sqrt(Math.max(1, activeBlasts + blasts.length));
    for (const cue of blasts) playVoice({ ...cue, gain: cue.gain * blastScale }, onError);
  }

  function playVoice({ url, gain, rate = 1, blast = false }, onError) {
    const current = generation;
    const original = source(url);
    const voice = active.has(original) ? new Audio(url) : original;
    if (voice !== original) bank.append(voice);
    const release = () => {
      if (active.get(voice)?.release === release) active.delete(voice);
      voice.removeEventListener('ended', release);
      voice.removeEventListener('error', release);
      if (voice !== original) voice.remove();
    };
    active.set(voice, { gain, release, blast });
    voice.addEventListener('ended', release, { once: true });
    voice.addEventListener('error', release, { once: true });
    voice.currentTime = 0;
    voice.playbackRate = rate;
    if (blast) voice.preservesPitch = false;
    voice.volume = Math.max(0, Math.min(1, master * gain));
    voice.play().catch(error => {
      release();
      if (generation === current && error.name !== 'AbortError') onError(error);
    });
  }

  function stop() {
    generation++;
    for (const [voice, { release }] of active) {
      voice.pause();
      release();
    }
  }

  function configure(useAudio, volume) {
    enabled = useAudio;
    master = volume;
    if (!enabled || master === 0) stop();
    else for (const [voice, { gain }] of active) voice.volume = Math.max(0, Math.min(1, master * gain));
  }

  return { schedule, prime, play, stop, configure };
})();
