using System;
using BbxCommon;

namespace HighLevelWar
{
    [TaskComment("技能结算后按本人击杀将本次冷却缩短一次，含关联扩散伤害")]
    public sealed class TaskOnceCrownSkillKillCooldown : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){ }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;
            if(c.Event!=CrownCombatEventKind.SkillCompleted || c.Deaths==null ||
                c.TriggerSkillId!=CrownTaskInputs.Text(c,"RequiredSkill"))return EOnceState.Succeeded;
            foreach(var death in c.Deaths)
            {
                if(!death.IsEnemyKillBy(c.State,c.Unit))continue;
                int reduction=checked((int)c.GetBlackBoardLongValue("Reduction"));
                for(int index=0;index<c.Unit.Skills.Count;index++)
                {
                    var owned=c.Unit.Skills[index];
                    if(owned.Id!=c.TriggerSkillId)continue;
                    owned.ReadyOwnTurn=Math.Max(CrownBuffRules.OwnTurn(c.State,c.Unit.Owner),owned.ReadyOwnTurn-reduction);
                    CrownSkillRules.SetCooldown(c.Unit,index,owned);
                    break;
                }
                break;
            }
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("按击杀者或死亡范围筛选已结算死亡，通过统一路由恢复技能点")]
    public sealed class TaskOnceCrownDeathRecovery : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownBuff)TaskContext;
            if(context.Deaths==null)return EOnceState.Succeeded;
            int radius=checked((int)context.GetBlackBoardLongValue("Radius"));
            int amount=checked((int)context.GetBlackBoardLongValue("Amount"));
            bool ownKills=context.GetBlackBoardLongValue("OwnKills")!=0;
            var origin=CrownBoardRules.Footprint(context.Unit);
            int before=context.Unit.Sp;
            foreach(var death in context.Deaths)
            {
                if(ownKills?death.ActorId!=context.Unit.Id:origin.DistanceTo(death.TargetCell)>radius)continue;
                CrownSkillRules.Restore(context.Unit,amount,context.SkillId);
            }
            // One receipt per passive and death batch, after the SP cap and source rules.
            var unit=context.Unit;
            if(unit.Sp>before)
                CrownBattleLog.Add(context.State,new CrownBattleEvent{Kind=CrownEventKind.SpRestore,SubjectId=context.SkillId,
                    Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,SpChange=unit.Sp-before,SpAfter=unit.Sp});
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("对直接击杀的格位沿受击方向扫描路径，向各单位提交一次固定效果伤害")]
    public sealed class TaskOnceCrownDeathPathDamage : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownBuff)TaskContext;
            if(context.Deaths==null)return EOnceState.Succeeded;
            var state=context.State;
            var actor=context.Unit;
            int length=checked((int)context.GetBlackBoardLongValue("Length"));
            int basis=checked((int)context.GetBlackBoardLongValue("Damage"));
            int maxLifePercent=checked((int)context.GetBlackBoardLongValue("MaximumLifePercent"));
            maxLifePercent+=CrownTechnologyRules.Capability(state,actor.Owner,CrownBoardRules.UnitData(actor),"DeathPathPercent")?.EffectAmount??0;
            if(length<1 || basis<0 || maxLifePercent<0)throw new ArgumentException("Invalid death path damage.");
            int count=context.Deaths.Count;
            for(int i=0;i<count;i++)
            {
                var death=context.Deaths[i];
                if(!death.DirectAttack || death.ActorId!=actor.Id ||
                    !CrownTeamRules.IsEnemy(state,actor.Owner,death.TargetOwner))continue;
                var direction=CrownSkillAreaRules.Cardinal(death.ActorCell,death.TargetCell);
                CrownBattleLog.CompleteFatalFlight(state,death,new CrownCell(direction.X*length,direction.Y*length));
                int amount=(int)Math.Min(int.MaxValue,basis+(long)death.TargetMaxHp*maxLifePercent/100);
                foreach(var target in state.Units)
                {
                    if(target.Hp<=0)continue;
                    var area=CrownBoardRules.Footprint(target);
                    for(int step=1;step<=length;step++)
                    {
                        var cell=new CrownCell(death.TargetCell.X+step*direction.X,death.TargetCell.Y+step*direction.Y);
                        if(!area.Contains(cell))continue;
                        CrownCombatRules.ApplyEffectDamage(state,actor.Id,actor.Owner,target,amount,context.SkillId,ECrownAttackTag.Physical);
                        break;
                    }
                }
            }
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("对范围内友军击杀，为监听者和击杀者登记可叠加且在下一次攻击消耗的属性来源")]
    public sealed class TaskOnceCrownDeathNextAttackBonus : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownBuff)TaskContext;
            if(context.Deaths==null)return EOnceState.Succeeded;
            var listener=context.Unit;
            var state=context.State;
            int radius=checked((int)context.GetBlackBoardLongValue("Radius"));
            int percent=checked((int)context.GetBlackBoardLongValue("Percent"));
            if(radius<0 || percent<=0)throw new ArgumentException("Invalid next-attack reward.");
            string id=CrownBuffRules.SkillStatusPrefix+context.SkillId+":"+listener.Id;
            int sp=CrownTechnologyRules.Capability(state,listener.Owner,CrownBoardRules.UnitData(listener),"KillPairSp")?.EffectAmount??0;
            var origin=CrownBoardRules.Footprint(listener);
            foreach(var death in context.Deaths)
            {
                if(!CrownTeamRules.SameTeam(state,listener.Owner,death.ActorOwner) ||
                    !CrownTeamRules.IsEnemy(state,death.ActorOwner,death.TargetOwner))continue;
                var killer=state.Units.Find(unit=>unit.Id==death.ActorId && unit.Hp>0);
                if(killer==null || origin.DistanceTo(CrownBoardRules.Footprint(killer))>radius)continue;
                Grant(listener);
                if(killer!=listener)Grant(killer);
            }
            return EOnceState.Succeeded;

            void Grant(CrownUnitState unit)
            {
                if(sp>0)
                {
                    int before=unit.Sp;
                    CrownSkillRules.Restore(unit,sp,context.SkillId);
                    if(unit.Sp>before)CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SpRestore,SubjectId=context.SkillId,
                        Actor=listener.Id,Target=unit.Id,Cell=unit.Cell,SpChange=unit.Sp-before,SpAfter=unit.Sp});
                }
                int expires=checked(CrownBuffRules.OwnTurn(state,unit.Owner)+(unit.Owner==state.CurrentPlayer?0:1));
                string prefix=id+":"+expires+":";
                int stack=1;
                foreach(var buff in unit.Buffs)
                    if(buff.ConsumesOnAttack && buff.SourceId.StartsWith(prefix,StringComparison.Ordinal))stack++;
                double multiplier=1+percent/100d;
                var source=new CrownAttributeSource
                {
                    Id=prefix+stack,Layer=ECrownAttributeLayer.Growth,Description=context.SourceName,AttackExcludedTags=ECrownAttackTag.Healing,
                    Duration=LocApi.GetLocText("CROWN_SKILL_UNTIL_OWN_END",expires),
                    Changes=new(){new(){Attribute=ECrownAttribute.DamageMin,Multiplier=multiplier},
                        new(){Attribute=ECrownAttribute.DamageMax,Multiplier=multiplier}}
                };
                CrownBuffRules.SetTimedAttributes(unit,source,listener.Owner,expires,consumesOnAttack:true,sourceActorId:listener.Id);
            }
        }
    }
}
