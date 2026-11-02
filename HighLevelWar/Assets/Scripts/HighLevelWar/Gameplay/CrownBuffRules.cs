using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownBuffKind { AttackBlocked, ArmorShred, SpawnMovement, ConsumeSpawnMovement, DelayedDamage }
    public enum CrownCombatEventKind { AttackCompleted, OwnTurnStarted, AttackStarted, HealCompleted, UnitSpawned, OwnTurnEnded, MoveCompleted, SkillStarted, SkillCompleted, DeathsSettled, UnitCreating, DamagePreparing, DamageCompleted }
    public enum CrownBuffOperation { ApplyReload, Expire, ActivateScheduled, ExpireScheduled }
    [Serializable] public struct CrownUnitBuff
    {
        public CrownBuffKind Kind;
        public int ExpiresOnOwnTurn;
        public string SourceId;
        public int StartsOnOwnTurn;
        public double DamagePercent;
        public string DisplayName;
    }

    public static class CrownBuffRules
    {
        public const string EventTaskKey="CrownBuffEvents";
        public static int OwnTurn(CrownBattleState state,int player)=>player<0?state.Round:state.Armies[player].Info.OwnTurn;
        public static bool CannotAttack(CrownBattleState state,CrownUnitState unit,int turnsAhead=0)
            =>unit.NextAttackTurn>OwnTurn(state,unit.Owner)+turnsAhead;

        public static int Dispatch(CrownBattleState state,CrownCombatEventKind kind,CrownUnitState unit=null,int player=-1,CrownUnitState target=null,System.Collections.Generic.List<CrownAttackDeath> deaths=null,int healingRoll=0,int primaryHealing=0,string attackId=null,string skillId=null,CrownDamageEvent damage=null)
        {
            var context=TaskApi.CreateContext<TaskContextCrownBuff>();
            try
            {
                context.State=state;context.Unit=unit;context.Player=unit?.Owner??player;context.Event=kind;context.Target=target;context.Deaths=deaths;
                context.HealingRoll=healingRoll;context.PrimaryHealing=primaryHealing;
                context.AttackId=attackId;context.SkillId=skillId;context.Damage=damage;
                if(TaskApi.RunImmediate(EventTaskKey,context)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Buff event graph failed: "+kind);
                CrownSkillRules.DispatchPassives(context);
                if(kind is CrownCombatEventKind.SkillStarted or CrownCombatEventKind.SkillCompleted)CrownTechnologyRules.DispatchEffects(context);
                return context.CompletedCallbacks;
            }
            finally {context.CollectToPool();}
        }

        public static void Apply(CrownUnitState unit,CrownBuffKind kind,int expiry)
        {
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
                        Layer=ECrownAttributeLayer.HeroBase,AttackExcludedTags=ECrownAttackTag.Healing};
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
            foreach(var buff in unit.Buffs)
            {
                if(buff.Kind!=CrownBuffKind.DelayedDamage || buff.ExpiresOnOwnTurn<turn)continue;
                bool pending=buff.StartsOnOwnTurn>turn;
                text.Append('\n').Append(BbxCommon.LocApi.GetLocText(pending?"CROWN_HERO_BUFF_PENDING":"CROWN_HERO_BUFF_ACTIVE",
                    buff.DisplayName,(buff.DamagePercent*100).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)));
            }
            return text.ToString();
        }
    }
}
