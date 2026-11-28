using System;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownGeoriVerification
    {
        public static string Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var data = new CrownVerificationDataScope(registeredAnimationsOnly: true);
            var oldLanguage = LocApi.GetCurrentLanguage();
            var loader = LocApi.LoadCsvByNameFunction;
            var state = new CrownBattleState
            {
                MapId = "geori-verification",
                ActiveMap = new CrownMapDefinition { Id = "geori-verification", Width = 24, Height = 24 },
                CurrentPlayer = 0, Phase = CrownPhase.Ready, Fog = false, RandomState = 42
            };
            try
            {
                if (LocApi.GetLanguageList().Count == 0)
                    new LocLanguageCsvData().ReadFromString("LocLanguageList",
                        File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction = ResourceApi.LoadLocKeyTable;
                LocApi.SetCurrentLanguage("zh_CN");
                for (int player = 0; player < 2; player++)
                {
                    state.Armies[player].Info.Faction = CrownFaction.Goblin;
                    state.Armies[player].Info.Team = player;
                    state.Armies[player].Info.Control = CrownPlayerControl.Local;
                    state.Armies[player].Info.OwnTurn = 1;
                }
                CrownHeroRules.ValidateCatalog();
                CrownUnitModelRules.ValidateCatalog();
                var definition = CrownHeroRules.Definition("Goblin_Geori");
                Check(definition != null && definition.UpgradeIds.Length == 8 &&
                    CrownHeroRules.Roster(CrownFaction.Goblin).Contains(definition), "recruitment and upgrades");
                var hero = CrownEconomyRules.AddUnit(state, "Goblin_Geori", 0, new CrownCell(5, 6), false);
                var enemy = CrownEconomyRules.AddUnit(state, "Goblin_OgreWarrior", 1, new CrownCell(8, 6), false);
                var ally = CrownEconomyRules.AddUnit(state, "Goblin_Ogre", 0, new CrownCell(5, 9), false);
                var distant = CrownEconomyRules.AddUnit(state, "Goblin_Ogre", 1, new CrownCell(18, 18), false);
                var stats = CrownBoardRules.UnitData(hero);
                Check(hero.Hp == 80 && stats.Armor == 0 && stats.FootprintWidth == 2 && stats.FootprintHeight == 2 &&
                    hero.Skills.Count == 3, "base stats and innate skills");
                var attack = new CrownAttackProfile(stats, "Goblin_Geori_Club");
                Check(attack.Minimum == 16 && attack.Maximum == 28 && attack.MaxRange == 1, "club attack");
                for (int level = 1; level <= 5; level++)
                {
                    hero.HeroLevel = level;
                    var model = CrownUnitModelRules.Select(hero.UnitId, state.Armies[0], hero);
                    Check(model.VisualId == "Goblin_Geori_L" + level, "model at level " + level);
                    var castPose = AssetDatabase.LoadAssetAtPath<CrownAnimationData>(
                        "Assets/Resources/Crown/Data/Animations/" + model.VisualId + "_Cast.asset");
                    Check(castPose != null && castPose.Frames.Length == 1 &&
                        castPose.Duration > .6f && !string.IsNullOrEmpty(castPose.PresentationTaskKey),
                        "authored single-frame cast and echo overlap at level " + level);
                }
                hero.HeroLevel = 1;
                foreach (var id in definition.UpgradeIds.Take(4)) Buy(state, hero, id);
                var fire = DataApi.GetData<CrownSkillCsvData>("geori-fireblast");
                var ignite = DataApi.GetData<CrownSkillCsvData>("geori-ignite");
                var bloodlust = DataApi.GetData<CrownSkillCsvData>("geori-bloodlust");
                foreach (var skill in new[] { fire, ignite, bloodlust })
                {
                    Check(TaskApi.ValidateImmediateDefinition(skill.EffectTask, typeof(TaskContextCrownSkill)) == null,
                        "immediate graph " + skill.Id);
                    Check(!string.IsNullOrWhiteSpace(skill.Description), "localized skill " + skill.Id);
                }
                Check(CrownSkillRules.MaximumRange(state, hero, fire) == 3 &&
                    CrownSkillRules.MaximumRange(state, hero, ignite) == 4 &&
                    CrownSkillRules.MaximumRange(state, hero, bloodlust) == 4, "spell-only range upgrade");
                uint rng = state.RandomState;
                Check(CrownSkillRules.Error(state, hero, fire, enemy, enemy.Cell) == null &&
                    state.RandomState == rng, "preview consumes no RNG");

                int start = hero.Sp;
                int igniteStart = state.Events.Count;
                Cast(state, hero, ignite, enemy);
                Check(hero.Sp == start - 20 && hero.Acted && CrownBuffRules.IsBurning(enemy), "ignite pays once");
                var igniteBeat = state.Events.Skip(igniteStart).Single(e => e.SpellBeat == 1);
                Check(igniteBeat.SpellEventCount > 0 && igniteBeat.Target == enemy.Id &&
                    igniteBeat.SpellStatus.Kind == CrownBuffKind.Burning &&
                    Mathf.Approximately(CrownPresentation.SpellImpact(igniteBeat), .72f), "ignite flies for .44s after release");
                Check(hero.Skills.Single(s => s.Id == ignite.Id).ReadyOwnTurn == 5, "ignite cooldown");
                int enemyHp = enemy.Hp;
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.OwnTurnStarted, player: 1);
                Check(enemy.Hp == enemyHp - 6 && enemy.Buffs.Single(b => b.Kind == CrownBuffKind.Burning).Stacks == 1, "ignite first tick");
                var tick = state.Events.Last(CrownPresentation.IsDamage);
                Check(tick.HitType == CrownHitType.FireLight && tick.SuppressHitReaction &&
                    (tick.HitPresentation & CrownHitPresentationOptions.BurningTick) != 0, "ignite tick keeps idle pose and light fire audio");
                var preserved = JsonUtility.FromJson<CrownUnitBuff>(JsonUtility.ToJson(enemy.Buffs.Single(b => b.Kind == CrownBuffKind.Burning)));
                Check(preserved.Stacks == 1 && preserved.SourceActorId == hero.Id && preserved.EffectAmount == 6, "ignite persists attribution and remaining ticks");
                CrownHealingRules.ApplyArea(state, enemy.Id, enemy, 1);
                Check(!CrownBuffRules.IsBurning(enemy), "healing dispels ignite");
                state.Armies[0].Info.OwnTurn += 4;
                hero.Acted = false;
                hero.Sp = 50;
                Cast(state, hero, ignite, enemy);
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.OwnTurnStarted, player: 1);
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.OwnTurnStarted, player: 1);
                Check(!CrownBuffRules.IsBurning(enemy) && enemy.Hp == enemyHp - 17, "exactly two burn ticks");

                int move = CrownBoardRules.UnitData(hero).Move;
                int spentMove = CrownBoardRules.UnitData(ally).Move;
                hero.Sp = 50;
                Check(CrownSkillRules.Error(state, hero, bloodlust, ally, ally.Cell) != null, "spent action blocks allied bloodlust");
                Cast(state, hero, bloodlust, hero);
                Check(hero.Acted && hero.Sp == 20 && CrownBoardRules.UnitData(hero).Move == move + 2 &&
                    CrownBoardRules.UnitData(ally).Move == spentMove, "self bloodlust after spending action");
                Check(CrownAttackRollRules.Resolve(new CrownAttackProfile(CrownBoardRules.UnitData(hero), "Goblin_Geori_Club"),
                    CrownBoardRules.UnitData(enemy)).Mode == CrownAttackRollMode.Advantage, "bloodlust grants attack advantage");
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.OwnTurnEnded, player: 0);
                Check(CrownBoardRules.UnitData(hero).Move == move, "bloodlust expires this turn");
                hero.Acted = false;
                hero.Sp = 50;
                state.Armies[0].Info.OwnTurn++;
                Cast(state, hero, bloodlust, hero);
                Check(!hero.Acted, "self cast leaves unspent attack action available");

                foreach (var id in definition.UpgradeIds.Skip(4)) Buy(state, hero, id);
                hero.Sp = 50;
                hero.Hp = 5;
                enemy.Hp = CrownBoardRules.UnitData(enemy).Hp;
                state.RandomState = QuadrupleSeed();
                var expected = new CrownBattleState { RandomState = state.RandomState };
                CrownCombatRules.NextRandom(expected, 100);
                int expectedHp = hero.Hp;
                for (int cast = 0; cast < 4; cast++)
                {
                    CrownCombatRules.RollDamage(expected, 11, 16);
                    if (CrownCombatRules.NextRandom(expected, 100) < 90) expectedHp++;
                    if (CrownCombatRules.NextRandom(expected, 100) < 70) expectedHp += 3;
                    if (CrownCombatRules.NextRandom(expected, 100) < 30) expectedHp += 10;
                    if (CrownCombatRules.NextRandom(expected, 100) < 1) expectedHp += 40;
                }
                int first = state.Events.Count;
                Cast(state, hero, fire, enemy);
                var impacts = state.Events.Skip(first).Where(e => e.Kind == "区域伤害" && e.Actor == hero.Id && e.Target == enemy.Id).ToArray();
                Check(impacts.Length == 4 &&
                    state.RandomState == expected.RandomState &&
                    hero.Hp == Math.Min(CrownBoardRules.UnitData(hero).Hp, expectedHp), "four casts, same target, independent luck and no lower-tier roll");
                Check(impacts.All(e => e.HitType == CrownHitType.FireLight &&
                    (e.HitPresentation & CrownHitPresentationOptions.CenteredFireBurst) != 0),
                    "each fireblast hit requests a light fire burst at the target geometry center");
                Check(hero.Sp == 10 && hero.Acted, "quadruple cast pays a single cost");
                Check(CrownBuffRules.IsStunned(enemy) && CrownAttackRules.Available(state, enemy, 1, counter: true) == null &&
                    CrownAttackRules.Available(state, enemy, 1) != null, "stun blocks only counterattack");
                Check(CrownAttackRollRules.Incoming(ECrownAttackTag.Melee, CrownBoardRules.UnitData(hero).Tags,
                    CrownBoardRules.UnitData(enemy)).Mode == CrownAttackRollMode.Advantage, "attacks against stunned targets gain advantage");
                state.Armies[1].Info.OwnTurn++;
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.OwnTurnEnded, player: 1);
                Check(!CrownBuffRules.IsStunned(enemy), "stun ends after next target turn");

                var nearby = CrownEconomyRules.AddUnit(state, "Goblin_Ogre", 1, new CrownCell(9, 9), false);
                state.Armies[0].Info.OwnTurn += 4;
                hero.Acted = false;
                hero.Sp = 50;
                state.RandomState = QuadrupleSeed();
                expected.RandomState = state.RandomState;
                CrownCombatRules.NextRandom(expected, 100);
                bool selectedNearby = false;
                for (int cast = 0; cast < 4; cast++)
                {
                    if (cast > 0 && CrownCombatRules.NextRandom(expected, 2) == 1) selectedNearby = true;
                    for (int lottery = 0; lottery < 4; lottery++) CrownCombatRules.NextRandom(expected, 100);
                }
                Cast(state, hero, ignite, enemy);
                Check(state.RandomState == expected.RandomState && CrownBuffRules.IsBurning(enemy) &&
                    CrownBuffRules.IsBurning(nearby) == selectedNearby && !CrownBuffRules.IsBurning(distant) &&
                    !CrownBuffRules.IsBurning(ally), "ignite samples only eligible units with replacement");
                Check(enemy.Buffs.Single(buff => buff.Kind == CrownBuffKind.Burning).Stacks == 2, "repeated ignite refreshes duration");
                var shaman = CrownEconomyRules.AddUnit(state, "Goblin_GoblinShaman", 0, new CrownCell(3, 5), false);
                var boy = CrownEconomyRules.AddUnit(state, "Goblin_GoblinBoy", 0, new CrownCell(7, 8), false);
                state.Armies[0].Info.OwnTurn++;
                hero.Acted = false;
                hero.Sp = 50;
                state.RandomState = QuadrupleSeed();
                var battle = new CrownBattleComponent { State = state, AnnouncedTurnPlayer = state.CurrentPlayer,
                    AnnouncedOwnTurn = state.Armies[state.CurrentPlayer].Info.OwnTurn };
                CrownBuffRules.Dispatch(state, CrownCombatEventKind.OwnTurnEnded, player: 0);
                state.Events.Clear();
                CrownPresentation.Capture(battle);
                try
                {
                    Cast(state, hero, bloodlust, hero);
                    Check(new[] { hero, ally, shaman, boy }.All(unit => unit.Buffs.Any(buff => buff.Kind == CrownBuffKind.Bloodlust)) &&
                        !enemy.Buffs.Any(buff => buff.Kind == CrownBuffKind.Bloodlust), "four bloodlust casts cover four distinct eligible allies");
                    var beats = state.Events.Where(e => e.SpellBeat > 0).ToArray();
                    Check(beats.Length == 4 && beats.Select(e => e.Target).Distinct().Count() == 4 &&
                        beats[0].Target == hero.Id && beats[0].SpellEventCount == state.Events.Count, "beat journal target and bounded window");
                    for (int i = 0; i < beats.Length; i++)
                        Check(Mathf.Approximately(CrownPresentation.SpellBeatStart(beats[i]), .6f * i), "multicast beat " + i);
                    CrownActionScheduling.Seal(battle);
                    state.Phase = CrownPhase.Presenting;
                    CrownPresentation.Tick(battle, .27f, false);
                    int AnimatedBuffs() => battle.VisualUnits.Count(u => u.Buffs.Any(buff => buff.Kind == CrownBuffKind.Bloodlust));
                    Check(AnimatedBuffs() == 0, "animation snapshot before release");
                    CrownPresentation.Tick(battle, .02f, false);
                    Check(AnimatedBuffs() == 1, "first visual target lands at release");
                    CrownPresentation.Tick(battle, .6f, false);
                    Check(AnimatedBuffs() == 2, "second target lands while first effect is alive");
                    CrownPresentation.Tick(battle, 1.2f, false);
                    Check(AnimatedBuffs() == 4, "all four visual targets landed");
                    CrownPresentation.Tick(battle, 2f, true);
                    Check(state.Phase != CrownPhase.Presenting, "skip completes multicast track");
                }
                finally { CrownPresentation.ClearAllSnapshots(battle); }
                Check(Resources.Load<AudioClip>("Sound/ElementalHit/Crown_Priest_HolyBurst") != null &&
                    Resources.Load<AudioClip>("Crown/Audio/Crown_Sfx_BombReleaseHeavy") != null, "approved spell cues are present");
                return "格奥里三技能、回合状态、四重选目标、逐重播放窗口、跳过和音效资源验证通过";
            }
            finally
            {
                foreach (var unit in state.Units) unit.CollectToPool();
                foreach (var unit in state.FallenHeroes) unit.CollectToPool();
                LocApi.LoadCsvByNameFunction = loader;
                if (!string.IsNullOrEmpty(oldLanguage)) LocApi.SetCurrentLanguage(oldLanguage);
            }
        }

        private static void Buy(CrownBattleState state, CrownUnitState hero, string id)
        {
            hero.HeroUpgradePoints = 1;
            var error = CrownActionRules.Execute(state, new CrownAction
            {
                Kind = CrownActionKind.BuyHeroUpgrade, Revision = state.Revision,
                Player = hero.Owner, Unit = hero.Id, HeroUpgradeId = id
            });
            Check(error == null && hero.HeroUpgradePoints == 0, "buy " + id + ": " + error);
        }

        private static void Cast(CrownBattleState state, CrownUnitState hero, CrownSkillCsvData skill, CrownUnitState target)
        {
            var error = CrownSkillRules.Execute(state, new CrownAction
            {
                Kind = CrownActionKind.Skill, Revision = state.Revision, Player = hero.Owner,
                Unit = hero.Id, SkillId = skill.Id, Target = target.Id, Destination = target.Cell
            });
            Check(error == null, "cast " + skill.Id + ": " + error);
        }

        private static uint QuadrupleSeed()
        {
            var probe = new CrownBattleState();
            for (uint seed = 1; seed < 10000; seed++)
            {
                probe.RandomState = seed;
                if (CrownCombatRules.NextRandom(probe, 100) < 10) return seed;
            }
            throw new InvalidOperationException("Missing verification seed");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Geori: " + label);
        }
    }
}
