using System;
using BbxCommon;
namespace HighLevelWar
{
    public static class CrownSkillRecovery
    {
        public static bool ActionSpent(CrownUnitState unit)=>unit.Acted || unit.Moved || unit.MovementSpent>0;
    }
    [TaskComment("恢复自身生命或本回合行动；失败不标记生效，费用与冷却由技能入口统一处理")]
    public sealed class TaskOnceCrownSkillRestore : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(c.Unit.Hp<=0)return EOnceState.Failed;
            if(c.GetBlackBoardLongValue("RestoreAction")!=0)
            {
                if(!CrownSkillRecovery.ActionSpent(c.Unit))return EOnceState.Failed;
                c.Unit.Acted=c.Unit.Moved=false;c.Unit.MovementSpent=0;
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind="技能动画",Actor=c.Unit.Id,Target=c.Unit.Id,Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup});
            }
            else
            {
                if(c.Unit.Hp>=CrownBoardRules.UnitData(c.Unit).Hp)return EOnceState.Failed;
                int min=checked((int)c.GetBlackBoardLongValue("Minimum")),max=checked((int)c.GetBlackBoardLongValue("Maximum"));
                if(min<0 || max<min)throw new ArgumentException("Invalid recovery range");
                int roll=CrownCombatRules.RollDamage(c.State,min,max);
                string attack=CrownTaskInputs.Text(c,"HealingAttackId");
                if(CrownHealingRules.ApplySingle(c.State,c.Unit,c.Unit,roll,attackId:attack.Length==0?null:attack)<=0)return EOnceState.Failed;
            }
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
    [TaskComment("护甲及减伤后对本次伤害独立判定倍率与强化显示；不产生第二次命中")]
    public sealed class TaskOnceCrownDamageCritical : TaskOnceBase
    {
        public double Probability,Multiplier;
        public enum EField { Probability,Multiplier }
        protected override void RegisterFields()
        {
            RegisterField(EField.Probability,Probability,(f,c)=>Probability=ReadDouble(f,c));
            RegisterField(EField.Multiplier,Multiplier,(f,c)=>Multiplier=ReadDouble(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;var damage=c.Damage;
            if(Probability<0 || Probability>1 || double.IsNaN(Probability) || Multiplier<1 || double.IsInfinity(Multiplier) || double.IsNaN(Multiplier))
                throw new ArgumentException("Invalid critical parameters");
            if(c.Event!=CrownCombatEventKind.DamagePreparing || damage==null || damage.Actor!=c.Unit)return EOnceState.Succeeded;
            if(CrownCombatRules.NextRandom(c.State,1000000)<Probability*1000000)
            {damage.Amount*= (decimal)Multiplier;damage.Empowered=true;}
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Probability=Multiplier=0;}
    }
    [TaskComment("合法命中或存活低血受损后给予临时盾；技能实例持有触发冷却")]
    public sealed class TaskOnceCrownDamageShield : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;var damage=c.Damage;var unit=c.Unit;
            if(c.Event!=CrownCombatEventKind.DamageCompleted || damage==null || unit.Hp<=0)return EOnceState.Succeeded;
            double threshold=c.GetBlackBoardDoubleValue("Threshold");
            if(threshold<0 || threshold>1 || double.IsNaN(threshold))throw new ArgumentException("Invalid shield threshold");
            string filter=CrownTaskInputs.Text(c,"AttackIdFilter");
            if(threshold>0)
            {
                if(damage.Target!=unit || damage.Loss.HpLoss+damage.Loss.ShieldLoss+damage.Loss.TemporaryShieldLoss<=0 ||
                    unit.Hp>=(decimal)CrownBoardRules.UnitData(unit).Hp*(decimal)threshold)return EOnceState.Succeeded;
            }
            else if(damage.Actor!=unit || filter.Length>0 && damage.AttackId!=filter)return EOnceState.Succeeded;
            int index=unit.Skills.FindIndex(x=>x.Id==c.SkillId);
            if(index<0)return EOnceState.Succeeded;
            int turn=CrownBuffRules.OwnTurn(c.State,unit.Owner);var owned=unit.Skills[index];
            if(owned.ReadyOwnTurn>turn)return EOnceState.Succeeded;
            int amount=checked((int)c.GetBlackBoardLongValue("Amount")),cooldown=checked((int)c.GetBlackBoardLongValue("TriggerCooldown"));
            if(amount<0 || cooldown<0)throw new ArgumentException("Invalid shield reward");
            CrownTemporaryShieldRules.Add(c.State,unit,amount,c.SkillId);
            owned.ReadyOwnTurn=checked(turn+cooldown);unit.Skills[index]=owned;
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
}
