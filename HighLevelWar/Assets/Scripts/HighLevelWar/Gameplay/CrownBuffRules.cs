using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownBuffKind { AttackBlocked, ArmorShred, SpawnMovement, ConsumeSpawnMovement, DelayedDamage, Arrears, TimedAttributes, Frozen, Fatigue, MeleeCounterRounds, NextAttackMagical, MeleeGuardSpent, LifeDrainProgress, Stunned, Burning, Bloodlust, Bleeding, Poisoned, PendingAttributeSource }
    public enum CrownCombatEventKind { AttackCompleted, OwnTurnStarted, AttackStarted, HealCompleted, UnitSpawned, OwnTurnEnded, MoveCompleted, SkillStarted, SkillCompleted, DeathsSettled, UnitCreating, DamagePreparing, DamageCompleted, LethalDamagePending, SettlementCaptured, ArmyJoined, ArmyLeft }
    public enum CrownBuffOperation { ApplyReload, Expire, ActivateScheduled, ExpireScheduled }
    [Serializable] public struct CrownUnitBuff
    {
        public CrownBuffKind Kind;
        public int ExpiresOnOwnTurn;
        public string SourceId;
        public int StartsOnOwnTurn;
        public double DamagePercent;
        public string DisplayName;
        public int ReceivedAttackRounds;
        public int Stacks;
        public int SourceActorId,SourcePlayer,EffectAmount;
        public bool ExpiresAtSourceTurnStart;
        public bool ConsumesOnAttack;
        public bool BypassesFatigueImmunity;
        public CrownAttributeSource ScheduledSource;
    }

    public static partial class CrownBuffRules
    {
        public const string EventTaskKey="CrownBuffEvents";
        public const string SkillStatusPrefix="skill-status:";
        public const string FrozenSourceId="status:frozen";
        public const string FatigueSourceId="CROWN_STATUS_FATIGUE";
        public const int FatigueAttackRounds=3;
        // Only effects tied to the previous life leave here. Skill cooldowns and lifetime counters
        // (including LifeDrainProgress and consumed first attacks) remain on the retained unit.
        internal static void ClearBattlefieldEffects(CrownUnitState unit)
        {
            for(int i=unit.Buffs.Count-1;i>=0;i--)
            {
                var buff=unit.Buffs[i];
                if(buff.Kind is not (CrownBuffKind.ArmorShred or CrownBuffKind.SpawnMovement or CrownBuffKind.ConsumeSpawnMovement
                    or CrownBuffKind.DelayedDamage or CrownBuffKind.Arrears or CrownBuffKind.TimedAttributes
                    or CrownBuffKind.Frozen or CrownBuffKind.Fatigue or CrownBuffKind.Stunned or CrownBuffKind.Burning or CrownBuffKind.Bloodlust or CrownBuffKind.Bleeding or CrownBuffKind.Poisoned or CrownBuffKind.PendingAttributeSource))continue;
                if(!string.IsNullOrEmpty(buff.SourceId))unit.AttributeSources.RemoveAll(source=>source.Id==buff.SourceId);
                if(buff.Kind==CrownBuffKind.Bloodlust)unit.AttributeSources.RemoveAll(source=>source.Id==BloodlustAttackSource);
                unit.Buffs.RemoveAt(i);
            }
            unit.AttributeSources.RemoveAll(source=>source.Id==CrownFormationRules.SourceId || source.Id==CrownTechnologyEffects.SpawnSource);
        }
        public static bool IsFatigueImmune(CrownUnitState unit)
            =>unit!=null && !string.IsNullOrEmpty(unit.UnitId) && (CrownBoardRules.UnitData(unit).Tags&ECrownUnitTag.Construct)!=0;
        public static int ReceivedAttackRounds(CrownUnitState unit)
        {
            if(unit!=null)foreach(var buff in unit.Buffs)
                if(buff.Kind==CrownBuffKind.Fatigue && (buff.BypassesFatigueImmunity || !IsFatigueImmune(unit)))
                    return buff.ReceivedAttackRounds;
            return 0;
        }
        public static bool IsFatigued(CrownUnitState unit)=>ReceivedAttackRounds(unit)>=FatigueAttackRounds;
        internal static void RecordAttackRound(CrownUnitState unit) => AddFatigueRounds(unit,1);
        internal static void ApplyFatigue(CrownUnitState unit,bool bypassImmunity=false)
            =>AddFatigueRounds(unit,FatigueAttackRounds,bypassImmunity);
        private static void AddFatigueRounds(CrownUnitState unit,int rounds,bool bypassImmunity=false)
        {
            if(unit==null || unit.Hp<=0 || (!bypassImmunity && IsFatigueImmune(unit)) || IsFatigued(unit))return;
            int index=unit.Buffs.FindIndex(b=>b.Kind==CrownBuffKind.Fatigue);
            var buff=index<0?new CrownUnitBuff{Kind=CrownBuffKind.Fatigue,SourceId=FatigueSourceId}:unit.Buffs[index];
            buff.BypassesFatigueImmunity|=bypassImmunity;
            buff.ReceivedAttackRounds=Math.Min(FatigueAttackRounds,buff.ReceivedAttackRounds+rounds);
            if(index<0)unit.Buffs.Add(buff);else unit.Buffs[index]=buff;
            CrownUnitChanges.Detail(unit);
            if(buff.ReceivedAttackRounds==FatigueAttackRounds)
                CrownAttributeRules.SetTemporary(unit,new CrownAttributeSource{Id=FatigueSourceId,
                    Description=LocApi.GetLocText(FatigueSourceId),Duration=LocApi.GetLocText("CROWN_STATUS_FATIGUE_DURATION"),
                    IncomingRollRules=new[]{new CrownAttackRollModifier{Advantage=1}}});
        }
        // Attribute binding also covers late grants and restored snapshots carrying old fatigue.
        internal static void ReconcileFatigue(CrownUnitState unit)
        {
            if(!unit.AttributesReady || unit.Attributes==null || (unit.Attributes.Tags&ECrownUnitTag.Construct)==0)return;
            if(unit.Buffs.Exists(b=>b.Kind==CrownBuffKind.Fatigue && b.BypassesFatigueImmunity))return;
            if(unit.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.Fatigue)>0)CrownUnitChanges.Detail(unit);
            if(unit.AttributeSources.Exists(s=>s.Id==FatigueSourceId))CrownAttributeRules.RemoveTemporary(unit,FatigueSourceId);
        }
        internal static void ArmMagicalAttack(CrownUnitState unit)
        {
            if(unit.Buffs.Exists(buff=>buff.Kind==CrownBuffKind.NextAttackMagical))return;
            unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.NextAttackMagical,SourceId="CROWN_GEORGE_HOLY_LANCE",ExpiresOnOwnTurn=int.MaxValue});
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.AttackProfile);
        }
        internal static void ConsumeNextAttackMagical(CrownUnitState attacker)
        {
            if(attacker.Buffs.RemoveAll(buff=>buff.Kind==CrownBuffKind.NextAttackMagical)>0)
                CrownUnitChanges.Detail(attacker,CrownUnitChangeKind.AttackProfile);
        }
        internal static void CompleteAttackRound(TaskContextCrownAttack context)
        {
            ConsumeNextAttackMagical(context.Attacker);
            var attacker=context.Attacker;
            for(int i=attacker.Buffs.Count-1;i>=0;i--)
            {
                var buff=attacker.Buffs[i];
                if(!buff.ConsumesOnAttack)continue;
                attacker.Buffs.RemoveAt(i);
                CrownAttributeRules.RemoveTemporary(attacker,buff.SourceId);
            }
            if(context.ReceivedAttackTargets.Count==0)return;
            context.State.PointScenario?.CountAttacks(context.ReceivedAttackTargets);
            foreach(var unit in context.State.Units)if(context.ReceivedAttackTargets.Contains(unit.Id))RecordAttackRound(unit);
            context.ReceivedAttackTargets.Clear();
            if(context.Counter && (DataApi.GetData<CrownAttackCsvData>(context.AttackId).Tags&ECrownAttackTag.Melee)!=0)
            {
                var actor=context.Attacker;
                if(!actor.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeCounterRounds))
                    actor.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.MeleeCounterRounds,ReceivedAttackRounds=1});
            }
        }
        internal static int MeleeCounterRounds(CrownUnitState unit)
        {foreach(var buff in unit.Buffs)if(buff.Kind==CrownBuffKind.MeleeCounterRounds)return buff.ReceivedAttackRounds;return 0;}
        internal static bool HasMeleeGuard(CrownBattleState state,CrownUnitState unit,ECrownAttackTag tags)
            =>(tags&ECrownAttackTag.Melee)!=0 && unit.HeroUpgrades.Count>0 &&
                !unit.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeGuardSpent && b.ExpiresOnOwnTurn==state.Round) &&
                CrownHeroRules.ModifierAmount(unit,"MeleeGuard")>0;
        internal static bool TrySpendMeleeGuard(CrownBattleState state,CrownUnitState unit,ECrownAttackTag tags,decimal damage)
        {
            if(damage<1 || !HasMeleeGuard(state,unit,tags))return false;
            Apply(unit,CrownBuffKind.MeleeGuardSpent,state.Round);
            return true;
        }
        private static void ClearFatigue(CrownBattleState state,int player)
        {
            foreach(var unit in state.Units)
            {
                if(unit.Owner!=player)continue;
                if(IsFatigued(unit))CrownAttributeRules.RemoveTemporary(unit,FatigueSourceId);
                if(unit.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.Fatigue || b.Kind==CrownBuffKind.MeleeCounterRounds)>0)CrownUnitChanges.Detail(unit);
            }
            foreach(var hero in state.FallenHeroes)
                if(hero.Owner==player)hero.Buffs.RemoveAll(b=>b.Kind==CrownBuffKind.MeleeCounterRounds);
        }
        public static bool IsFrozen(CrownUnitState unit)=>unit!=null && unit.Buffs.Exists(x=>x.Kind==CrownBuffKind.Frozen);
        public static void ApplyFrozen(CrownBattleState state,CrownUnitState unit)
        {
            if(unit==null || unit.Hp<=0)return;
            if(unit.Channel!=null)CrownChannelRules.Cancel(state,unit,"frozen");
            int expiry=checked(OwnTurn(state,unit.Owner)+1);
            SetFrozenExpiry(unit,expiry);
            CrownAttributeRules.SetTemporary(unit,FrozenSource(expiry));
        }
        internal static void SetFrozenExpiry(CrownUnitState unit,int expiry)
        {
            int index=unit.Buffs.FindIndex(buff=>buff.Kind==CrownBuffKind.Frozen);
            var frozen=new CrownUnitBuff{Kind=CrownBuffKind.Frozen,SourceId=FrozenSourceId,ExpiresOnOwnTurn=expiry};
            if(index<0)unit.Buffs.Add(frozen);
            else unit.Buffs[index]=frozen;
        }
        private static CrownAttributeSource FrozenSource(int expiry)=>new CrownAttributeSource{Id=FrozenSourceId,
                Description=LocApi.GetLocText("CROWN_STATUS_FROZEN"),Duration=LocApi.GetLocText("CROWN_SKILL_UNTIL_OWN_END",expiry)};
        internal static void RebaseFrozen(CrownBattleState state,CrownUnitState unit)
        {
            for(int i=0;i<unit.Buffs.Count;i++)
            {
                var buff=unit.Buffs[i];if(buff.Kind!=CrownBuffKind.Frozen)continue;
                buff.ExpiresOnOwnTurn=checked(OwnTurn(state,unit.Owner)+1);unit.Buffs[i]=buff;
                CrownAttributeRules.SetTemporary(unit,FrozenSource(buff.ExpiresOnOwnTurn));
            }
        }
        public static int SkillStatusTurns(CrownBattleState state,CrownUnitState unit,string skillId)
        {
            string source=SkillStatusPrefix+skillId;
            foreach(var buff in unit.Buffs)
                if(buff.Kind==CrownBuffKind.TimedAttributes && buff.SourceId==source)
                    return Math.Max(0,buff.ExpiresOnOwnTurn-OwnTurn(state,unit.Owner)+1);
            return 0;
        }
        public static int OwnTurn(CrownBattleState state,int player)=>player<0?state.Round:state.Armies[player].Info.OwnTurn;
        public static bool CannotAttack(CrownBattleState state,CrownUnitState unit,int turnsAhead=0)
            =>unit.NextAttackTurn>OwnTurn(state,unit.Owner)+turnsAhead;

        public static int Dispatch(CrownBattleState state,CrownCombatEventKind kind,CrownUnitState unit=null,int player=-1,CrownUnitState target=null,System.Collections.Generic.List<CrownAttackDeath> deaths=null,int healingRoll=0,int primaryHealing=0,string attackId=null,string skillId=null,CrownDamageEvent damage=null,ECrownAttackTag? attackTags=null,CrownBuildingState settlement=null)
        {
            if(kind is CrownCombatEventKind.OwnTurnStarted or CrownCombatEventKind.OwnTurnEnded)
                foreach(var subject in state.Units)
                {
                    for(int i=subject.Buffs.Count-1;i>=0;i--)
                    {
                        var buff=subject.Buffs[i];
                        bool expires=buff.ExpiresAtSourceTurnStart?
                            kind==CrownCombatEventKind.OwnTurnStarted && buff.SourcePlayer==player && buff.ExpiresOnOwnTurn<=OwnTurn(state,player):
                            kind==CrownCombatEventKind.OwnTurnEnded && (buff.Kind==CrownBuffKind.Bloodlust?buff.SourcePlayer==player:
                            subject.Owner==player && (buff.Kind is CrownBuffKind.TimedAttributes or CrownBuffKind.Frozen or CrownBuffKind.Stunned) &&
                            buff.ExpiresOnOwnTurn<=OwnTurn(state,subject.Owner));
                        if(!expires)continue;
                        CrownAttributeRules.RemoveTemporary(subject,buff.SourceId);
                        if(buff.Kind==CrownBuffKind.Bloodlust)CrownAttributeRules.RemoveTemporary(subject,BloodlustAttackSource);
                        subject.Buffs.RemoveAt(i);
                        subject.AttributesReady=false;
                    }
                }
            if(kind==CrownCombatEventKind.OwnTurnStarted)
            {
                foreach(var subject in state.Units)
                {
                    if(subject.Owner!=player || subject.Hp<=0)continue;
                    int turn=OwnTurn(state,player);
                    for(int i=subject.Buffs.Count-1;i>=0;i--)
                    {
                        var scheduled=subject.Buffs[i];
                        if(scheduled.Kind!=CrownBuffKind.PendingAttributeSource || scheduled.StartsOnOwnTurn>turn)continue;
                        subject.Buffs.RemoveAt(i);
                        if(scheduled.ScheduledSource==null)CrownAttributeRules.RemoveTemporary(subject,scheduled.SourceId);
                        else CrownAttributeRules.SetTemporary(subject,scheduled.ScheduledSource);
                        CrownUnitChanges.Detail(subject);
                    }
                }
                int turnOwner=unit?.Owner??player;
                ClearFatigue(state,turnOwner);
                TickBurning(state,turnOwner);
                TickLifeLossLayers(state,turnOwner);
                // Neutral turns have no army. Resolve player effects after old fatigue and before passives.
                if(turnOwner>=0)CrownFactionAbilityRules.OwnTurnStarted(state,turnOwner);
            }
            var context=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                context.State=state;context.Unit=unit;context.Player=unit?.Owner??player;context.Event=kind;context.Target=target;context.Deaths=deaths;
                context.HealingRoll=healingRoll;context.PrimaryHealing=primaryHealing;
                context.AttackId=attackId;context.AttackTags=attackTags;context.SkillId=skillId;context.Damage=damage;context.Settlement=settlement;
                if(TaskApi.RunImmediate(EventTaskKey,context)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Buff event graph failed: "+kind);
                CrownSkillRules.DispatchPassives(context);
                if(kind is CrownCombatEventKind.SkillStarted or CrownCombatEventKind.SkillCompleted or CrownCombatEventKind.SettlementCaptured)
                    CrownTechnologyRules.DispatchEffects(context);
                return context.CompletedCallbacks;
            }
            finally {context.CollectToPool();}
        }

        internal static void SetTimedAttributes(CrownUnitState target,CrownAttributeSource source,int sourcePlayer,int expires,
            bool atSourceTurnStart=false,bool consumesOnAttack=false,int stacks=0)
        {
            CrownAttributeRules.SetTemporary(target,source);
            var buff=new CrownUnitBuff{Kind=CrownBuffKind.TimedAttributes,SourceId=source.Id,DisplayName=source.Description,
                ExpiresOnOwnTurn=expires,SourcePlayer=sourcePlayer,ExpiresAtSourceTurnStart=atSourceTurnStart,
                ConsumesOnAttack=consumesOnAttack,Stacks=stacks};
            int existing=target.Buffs.FindIndex(b=>b.Kind==CrownBuffKind.TimedAttributes && b.SourceId==source.Id);
            if(existing<0)target.Buffs.Add(buff);else target.Buffs[existing]=buff;
        }

        public static void Apply(CrownUnitState unit,CrownBuffKind kind,int expiry)
        {
            CrownUnitChanges.Detail(unit);
            for(int i=0;i<unit.Buffs.Count;i++)
                if(unit.Buffs[i].Kind==kind)
                {
                    var buff=unit.Buffs[i];buff.ExpiresOnOwnTurn=Math.Max(buff.ExpiresOnOwnTurn,expiry);unit.Buffs[i]=buff;return;
                }
            unit.Buffs.Add(new CrownUnitBuff{Kind=kind,ExpiresOnOwnTurn=expiry});
        }

        public static void ScheduleDamage(CrownBattleState state,CrownUnitState unit,string stackKey,string name,double percent)
        {
            if(unit.Hp<=0 || unit.Owner<0)return;
            if(string.IsNullOrWhiteSpace(stackKey) || percent<=0 || double.IsNaN(percent) || double.IsInfinity(percent) || percent>99)
                throw new ArgumentException("Invalid scheduled damage reward");
            int turn=checked(OwnTurn(state,unit.Owner)+1);
            string id="scheduled-damage:"+stackKey+":"+turn;
            for(int i=0;i<unit.Buffs.Count;i++)
            {
                var buff=unit.Buffs[i];
                if(buff.Kind!=CrownBuffKind.DelayedDamage || buff.SourceId!=id)continue;
                buff.DamagePercent=Math.Max(buff.DamagePercent,percent);unit.Buffs[i]=buff;return;
            }
            unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.DelayedDamage,SourceId=id,DisplayName=name,
                StartsOnOwnTurn=turn,ExpiresOnOwnTurn=turn,DamagePercent=percent});
        }

        internal static void UpdateScheduled(CrownBattleState state,int player,bool activate)
        {
            int turn=OwnTurn(state,player);
            foreach(var unit in state.Units)
            {
                if(unit.Owner!=player)continue;
                for(int i=unit.Buffs.Count-1;i>=0;i--)
                {
                    var buff=unit.Buffs[i];if(buff.Kind!=CrownBuffKind.DelayedDamage)continue;
                    if(buff.ExpiresOnOwnTurn<turn || !activate && buff.ExpiresOnOwnTurn<=turn)
                    {CrownAttributeRules.RemoveTemporary(unit,buff.SourceId);unit.Buffs.RemoveAt(i);continue;}
                    if(!activate || buff.StartsOnOwnTurn>turn || unit.Hp<=0)continue;
                    var source=new CrownAttributeSource{Id=buff.SourceId,Description=buff.DisplayName,
                        Duration=BbxCommon.LocApi.GetLocText("CROWN_HERO_BUFF_CURRENT_TURN"),
                        Layer=ECrownAttributeLayer.Growth,AttackExcludedTags=ECrownAttackTag.Healing};
                    source.Changes.Add(new CrownAttributeChange{Attribute=ECrownAttribute.DamageMin,Multiplier=1+buff.DamagePercent});
                    source.Changes.Add(new CrownAttributeChange{Attribute=ECrownAttribute.DamageMax,Multiplier=1+buff.DamagePercent});
                    CrownAttributeRules.SetTemporary(unit,source);
                }
            }
        }

        public static string DescribeScheduled(CrownBattleState state,CrownUnitState unit)
        {
            var text=new System.Text.StringBuilder();
            int turn=OwnTurn(state,unit.Owner);
            int bleedLayers=0,poisonLayers=0;
            foreach(var buff in unit.Buffs)
            {
                if(buff.Kind==CrownBuffKind.Frozen)
                {text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_FROZEN_DESC"));continue;}
                if(buff.Kind==CrownBuffKind.Stunned)
                {text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_STUNNED_DESC"));continue;}
                if(buff.Kind==CrownBuffKind.Burning)
                {text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_BURNING_DESC",buff.EffectAmount,buff.Stacks));continue;}
                if(buff.Kind==CrownBuffKind.Bleeding){bleedLayers++;continue;}
                if(buff.Kind==CrownBuffKind.Poisoned){poisonLayers++;continue;}
                if(buff.Kind==CrownBuffKind.LifeDrainProgress)
                {text.Append('\n').Append(CrownLifeDrainRules.ProgressDescription(buff));continue;}
                if(buff.Kind==CrownBuffKind.Arrears)
                {text.Append('\n').Append(BbxCommon.LocApi.GetLocText("CROWN_UPKEEP_ARREARS_DESC",DataApi.GetData<CrownUnitCsvData>(unit.UnitId).GoldUpkeep));continue;}
                if(buff.Kind!=CrownBuffKind.DelayedDamage || buff.ExpiresOnOwnTurn<turn)continue;
                bool pending=buff.StartsOnOwnTurn>turn;
                text.Append('\n').Append(BbxCommon.LocApi.GetLocText(pending?"CROWN_HERO_BUFF_PENDING":"CROWN_HERO_BUFF_ACTIVE",
                    buff.DisplayName,(buff.DamagePercent*100).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)));
            }
            if(bleedLayers>0)text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_BLEEDING_DESC",bleedLayers));
            if(poisonLayers>0)text.Append('\n').Append(LocApi.GetLocText("CROWN_STATUS_POISONED_DESC",poisonLayers));
            return text.ToString();
        }
    }
}
