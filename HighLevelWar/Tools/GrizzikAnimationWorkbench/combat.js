'use strict';

const Combat = (() => {
  const feedbackSeconds = AttackTimeline.FeedbackSeconds;
  const flashSeconds = AttackTimeline.FlashSeconds;
  const defaultSeed = 0xA341316C;
  const tagsOf = value => new Set((value ?? '').split(/[;,]/).filter(Boolean));
  const hasAny = (selectors, tags) => [...tagsOf(selectors)].some(tag => tags.has(tag));
  const hasAll = (selectors, tags) => [...tagsOf(selectors)].every(tag => tags.has(tag));
  const bonusAliases = {
    Archer: ['Archer', 'Crossbow'],
    ArchersOrMages: ['Archer', 'Crossbow', 'Mage'],
    CavalryOrFlying: ['Cavalry', 'Flying'],
    Ranged: ['Archer', 'Crossbow', 'Mage', 'Firearm', 'Siege'],
  };

  function random(seed) {
    let state = seed >>> 0 || defaultSeed;
    return bound => {
      const threshold = ((-bound) >>> 0) % bound;
      do {
        state ^= state << 13;
        state ^= state >>> 17;
        state = (state ^ (state << 5)) >>> 0;
      } while (state < threshold);
      return state % bound;
    };
  }

  function startingTarget(target, values = {}) {
    return {
      hp: values.hp ?? target.stats.Hp, maxHp: target.stats.Hp,
      armor: values.armor ?? target.stats.Armor,
      shield: values.shield ?? target.stats.Shield,
      temporary: values.temporary ?? 0,
    };
  }

  function splashForAttack(unit, attack) {
    if (!attack) return null;
    const tags = tagsOf(attack.Tags);
    return unit.skills.map(skill => skill.splash).find(rule => rule &&
      rule.all.every(tag => tags.has(tag)) && (!rule.any.length || rule.any.some(tag => tags.has(tag))) &&
      !rule.excluded.some(tag => tags.has(tag))) ?? null;
  }

  function rollLayers(unit, attack, target, firstAttack) {
    const tags = tagsOf(target.tags);
    const advantageKey = attack.Tags.includes('Melee') ? 'FirstMeleeAdvantage' : 'FirstRangedAdvantage';
    let advantage = firstAttack && unit.skills.some(skill => skill.firstAdvantage.includes(advantageKey)) ? 1 : 0;
    let disadvantage = 0;
    for (const factor of attack.rollFactors) {
      if (!hasAll(factor.TargetAllTags, tags) || hasAny(factor.TargetExcludedTags, tags) ||
          (tagsOf(factor.TargetAnyTags).size && !hasAny(factor.TargetAnyTags, tags))) continue;
      if (factor.Kind === 'Advantage') advantage += +factor.Amount;
      if (factor.Kind === 'Disadvantage') disadvantage += +factor.Amount;
    }
    return { advantage, disadvantage, mode: Math.sign(advantage - disadvantage) };
  }

  function hit(amount, current, armor) {
    const damage = Math.floor(Math.max(1, amount - armor) + 1e-9);
    const temporaryLoss = Math.min(current.temporary, damage);
    const shieldLoss = Math.min(current.shield, damage - temporaryLoss);
    const hpLoss = Math.min(current.hp, damage - temporaryLoss - shieldLoss);
    const after = { ...current, hp: current.hp - hpLoss, shield: current.shield - shieldLoss, temporary: current.temporary - temporaryLoss };
    const reaction = after.hp === 0 ? 'death' : AttackTimeline.HeavyReaction(hpLoss, current.maxHp) ? 'heavy' : 'light';
    return { amount, armor, damage, temporaryLoss, shieldLoss, hpLoss, before: current, after, reaction };
  }

  function resolve(unit, attack, target, board, splash, options) {
    const next = random(options.seed);
    const { enemies, enemyIndex } = board;
    const starting = enemies.map((_, index) => startingTarget(target, options.enemies[index]));
    const current = [...starting];
    const roll = rollLayers(unit, attack, target, options.firstAttack);
    const minimum = +attack.DamageMin, maximum = +attack.DamageMax;
    const targetTags = tagsOf(target.tags);
    const bonusValues = (attack.BonusValues ?? '').split(/[;,]/).map(Number);
    const bonus = (attack.BonusTags ?? '').split(';').reduce((sum, group, index) => {
      const matches = group.split(',').some(name => {
        const tag = name.trim();
        return (bonusAliases[tag] ?? [tag]).some(candidate => targetTags.has(candidate));
      });
      return sum + (matches ? bonusValues[index] : 0);
    }, 0);
    const rolls = [];
    const strikes = [];
    const physicalCombo = +attack.Strikes > 1 && (!attack.HitType || attack.HitType === 'Physical');
    const sample = () => minimum === maximum ? minimum : minimum + next(maximum - minimum + 1);
    const hitTarget = (index, amount) => {
      if (attack.healing) {
        const before = current[index];
        const healing = Math.min(amount, before.maxHp - before.hp);
        const after = { ...before, hp: before.hp + healing };
        current[index] = after;
        return { amount, healing, damage: 0, armor: 0, shieldLoss: 0, temporaryLoss: 0, hpLoss: 0,
          before, after, reaction: 'light', index, cover: 0, manual: false };
      }
      const terrain = Board.terrainAt(board.map, enemies[index]);
      const cover = target.footprint.every(size => size === 1) ? ({ f: 2, h: 1, m: 3 }[terrain] ?? 0) : 0;
      const before = current[index];
      const armor = Math.ceil(Math.max(0, before.armor + cover) * (100 - (attack.ignoreArmorPercent ?? 0)) / 100);
      const result = hit(amount, before, armor);
      current[index] = result.after;
      return { ...result, index, cover, manual: false };
    };
    for (let i = 0; i < +attack.Strikes && current[enemyIndex].hp > 0; i++) {
      const first = sample();
      const raw = roll.mode === 0 || minimum === maximum ? first :
        roll.mode > 0 ? Math.max(first, sample()) : Math.min(first, sample());
      rolls.push(raw);
      const primary = hitTarget(enemyIndex, raw + bonus);
      primary.highRoll = AttackTimeline.HighRoll(primary.damage,
        Math.max(1, Math.floor(minimum + bonus - primary.armor)),
        Math.max(1, Math.floor(maximum + bonus - primary.armor)));
      if (physicalCombo && primary.reaction !== 'death') {
        primary.reaction = i === +attack.Strikes - 1 ? 'heavy' : 'light';
      }
      if (!attack.healing && options.reaction !== 'auto') { primary.reaction = options.reaction; primary.manual = true; }
      const splashHits = (splash?.indices ?? []).filter(index => current[index].hp > 0)
        .map(index => hitTarget(index, (raw + bonus) * splash.multiplier));
      strikes.push([primary, ...splashHits]);
    }
    return { starting, strikes, rolls, layers: roll, bonus };
  }

  return { resolve, startingTarget, splashForAttack, hit, random, feedbackSeconds, flashSeconds, defaultSeed };
})();
