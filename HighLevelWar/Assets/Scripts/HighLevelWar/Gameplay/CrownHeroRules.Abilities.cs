using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownHeroRules
    {
        internal static void SettleKillRewards(CrownBattleState state)
        {
            if(state.PendingAttackDeaths.Count==0)return;
            foreach(var unit in state.Units)
            {
                if(unit.Hp<=0 || unit.Owner<0 || !IsHero(CrownBoardRules.UnitData(unit)))continue;
                foreach(var id in unit.HeroUpgrades)
                {
                    var upgrade=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                    if(upgrade==null || !upgrade.Responses.Has(ECrownTaskResponse.DeathsSettled))continue;
                    var context=TaskApi.CreateContext<TaskContextCrownBuff>();
                    try
                    {
                        context.State=state;context.Unit=unit;context.Player=unit.Owner;
                        context.Event=CrownCombatEventKind.DeathsSettled;context.Deaths=state.PendingAttackDeaths;
                        context.SourceId="hero-upgrade:"+upgrade.Id;context.SourceName=upgrade.DisplayName;
                        upgrade.Responses.Run(ECrownTaskResponse.DeathsSettled,context);
                    }
                    finally{context.CollectToPool();}
                }
            }
        }

        internal static int ModifierAmount(CrownUnitState hero,string kind)
            =>ModifierValue(hero,kind,false);

        internal static int ModifierRange(CrownUnitState hero,string kind)
            =>ModifierValue(hero,kind,true);

        private static int ModifierValue(CrownUnitState hero,string kind,bool range)
        {
            if(string.IsNullOrEmpty(kind))return 0;
            int result=0;
            foreach(var id in hero.HeroUpgrades)
            {
                var upgrade=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                if(upgrade==null || !upgrade.Responses.Has(ECrownTaskResponse.UnitModifiers))continue;
                var context=TaskApi.CreateContext<TaskContextCrownModifier>();
                try
                {
                    context.Unit=CrownBoardRules.UnitData(hero);context.Requested=kind;context.DisplayName=upgrade.DisplayName;
                    upgrade.Responses.Run(ECrownTaskResponse.UnitModifiers,context);
                    if(context.Result.HasValue)
                        result=checked(result+(range?context.Result.Value.EffectRange:context.Result.Value.EffectAmount));
                }
                finally{context.CollectToPool();}
            }
            return result;
        }
    }

    public enum CrownKillRewardOperation { SelfHeal, AllyAura }

    [TaskComment("整体死亡确定后按本人击杀归属发放参数化奖励；不持有跨回合状态")]
    public sealed class TaskOnceCrownKillReward : TaskOnceBase
    {
        public CrownKillRewardOperation Operation;
        public int SelfHeal,AllyRadius,AllyHeal,SelfRestoreSp;
        public double DamageBonus;
        public string StackKey,RadiusModifier,HealModifier;
        public enum EField { Operation,SelfHeal,AllyRadius,AllyHeal,DamageBonus,StackKey,RadiusModifier,HealModifier,SelfRestoreSp }
        protected override void RegisterFields()
        {
            RegisterField(EField.Operation,Operation,(f,c)=>Operation=ReadEnum<CrownKillRewardOperation>(f,c));
            RegisterField(EField.SelfHeal,SelfHeal,(f,c)=>SelfHeal=ReadInt(f,c));
            RegisterField(EField.SelfRestoreSp,SelfRestoreSp,(f,c)=>SelfRestoreSp=ReadInt(f,c));
            RegisterField(EField.AllyRadius,AllyRadius,(f,c)=>AllyRadius=ReadInt(f,c));
            RegisterField(EField.AllyHeal,AllyHeal,(f,c)=>AllyHeal=ReadInt(f,c));
            RegisterField(EField.DamageBonus,DamageBonus,(f,c)=>DamageBonus=ReadDouble(f,c));
            RegisterField(EField.StackKey,StackKey,(f,c)=>StackKey=ReadString(f,c));
            RegisterField(EField.RadiusModifier,RadiusModifier,(f,c)=>RadiusModifier=ReadString(f,c));
            RegisterField(EField.HealModifier,HealModifier,(f,c)=>HealModifier=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(SelfHeal<0 || SelfRestoreSp<0 || AllyRadius<0 || AllyHeal<0 || DamageBonus<0 || DamageBonus>99 ||
                double.IsNaN(DamageBonus) || double.IsInfinity(DamageBonus) || !Enum.IsDefined(typeof(CrownKillRewardOperation),Operation) ||
                Operation==CrownKillRewardOperation.AllyAura && DamageBonus>0 && string.IsNullOrWhiteSpace(StackKey))
                throw new ArgumentException("Invalid kill reward configuration");
            var context=(TaskContextCrownBuff)TaskContext;
            var hero=context.Unit;
            if(context.Event!=CrownCombatEventKind.DeathsSettled)throw new InvalidOperationException("Kill rewards require settled deaths");
            if(hero==null || hero.Hp<=0 || hero.Owner<0 || context.Deaths==null)return EOnceState.Succeeded;
            var seen=SimplePool<HashSet<int>>.Alloc();seen.Clear();
            var recipients=SimplePool<List<CrownUnitState>>.Alloc();recipients.Clear();
            try
            {
                foreach(var death in context.Deaths)
                {
                    if(death.ActorId!=hero.Id || death.ActorOwner!=hero.Owner || death.TargetOwner<0 ||
                        !CrownTeamRules.IsEnemy(context.State,hero.Owner,death.TargetOwner) || !seen.Add(death.TargetId))continue;
                    if(Operation==CrownKillRewardOperation.SelfHeal)
                    {
                        int beforeSp=hero.Sp;
                        CrownSkillRules.Restore(hero,SelfRestoreSp);
                        if(hero.Sp!=beforeSp)CrownBattleLog.Add(context.State,new CrownBattleEvent{Kind="SP恢复",Actor=hero.Id,Target=hero.Id,Cell=hero.Cell,SpChange=hero.Sp-beforeSp,SpAfter=hero.Sp});
                        int healed=SelfHeal>0?CrownHealingRules.ApplySingle(context.State,hero,hero,SelfHeal,regeneration:true):0;
                        UnityEngine.Debug.Log("[CrownFlow] kill-reward source="+context.SourceId+" hero="+hero.Id+" death="+death.TargetId+" healed="+healed);
                        continue;
                    }
                    int radius=checked(AllyRadius+CrownHeroRules.ModifierAmount(hero,RadiusModifier));
                    int heal=checked(AllyHeal+CrownHeroRules.ModifierAmount(hero,HealModifier));
                    if(radius<0 || heal<0)throw new ArgumentException("Invalid kill reward modifier");
                    recipients.Clear();
                    foreach(var unit in context.State.Units)
                        if(unit!=hero && unit.Hp>0 && unit.Owner>=0 && CrownTeamRules.SameTeam(context.State,hero.Owner,unit.Owner) &&
                            CrownBoardRules.Distance(hero,hero.Cell,unit)<=radius)recipients.Add(unit);
                    foreach(var unit in recipients)
                    {
                        int healed=heal>0?CrownHealingRules.ApplySingle(context.State,hero,unit,heal,regeneration:true):0;
                        if(DamageBonus>0)CrownBuffRules.ScheduleDamage(context.State,unit,StackKey,context.SourceName,DamageBonus);
                        UnityEngine.Debug.Log("[CrownFlow] kill-aura source="+context.SourceId+" hero="+hero.Id+" death="+death.TargetId+
                            " target="+unit.Id+" radius="+radius+" healed="+healed+" damage="+DamageBonus+" own-turn="+(CrownBuffRules.OwnTurn(context.State,unit.Owner)+1));
                    }
                }
                return EOnceState.Succeeded;
            }
            finally{seen.Clear();seen.CollectToPool();recipients.Clear();recipients.CollectToPool();}
        }
        protected override void OnTaskCollect()
        {
            Operation=default;SelfHeal=AllyRadius=AllyHeal=SelfRestoreSp=0;DamageBonus=0;
            StackKey=RadiusModifier=HealModifier=null;
        }
    }
}
