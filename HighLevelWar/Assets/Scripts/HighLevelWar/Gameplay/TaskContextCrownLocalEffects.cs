using System;
using BbxCommon;
using UnityEngine.Pool;

namespace HighLevelWar
{
    internal static class CrownLocalEffects
    {
        internal static void ApplyAttributes(CrownBattleState state,CrownUnitState caster,CrownUnitState target,
            TaskContextBase context,string sourceId,string name,int duration)
        {
            var source=CrownTaskInputs.Source(context,sourceId,name);
            if(source.Changes.Count==0)return;
            source.Id=CrownBuffRules.SkillStatusPrefix+sourceId;
            int expires=checked(CrownBuffRules.OwnTurn(state,target.Owner)+duration-(target.Owner==state.CurrentPlayer?1:0));
            source.Duration=LocApi.GetLocText("CROWN_SKILL_UNTIL_OWN_END",expires);
            CrownBuffRules.SetTimedAttributes(target,source,caster.Owner,expires,sourceActorId:caster.Id);
        }
    }

    [TaskComment("通过施法格或移动落点对范围内单位批量结算；大型单位只提交一次")]
    public sealed class TaskOnceCrownSkillAreaEffects : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownSkill)TaskContext;
            var state=context.State;
            var caster=context.Unit;
            bool useLanding=context.GetBlackBoardLongValue("UseRelocationCell")!=0;
            if(useLanding && !context.RelocationCell.HasValue)return EOnceState.Failed;
            var center=useLanding?context.RelocationCell.Value:context.Cell;
            int radius=checked((int)context.GetBlackBoardLongValue(useLanding?"Radius":"AreaRadius"));
            bool square=!useLanding && context.GetBlackBoardLongValue("Shape")== (int)ECrownSkillAreaShape.HoverDistance;
            bool excludeCenter=context.GetBlackBoardLongValue("ExcludeCenter")!=0;
            bool trueDamage=context.GetBlackBoardLongValue("TrueDamage")!=0;
            var origin=new CrownUnitFootprint(center,1,1);
            int damage=checked((int)context.GetBlackBoardLongValue("Damage"));
            int min=checked((int)context.GetBlackBoardLongValue("HealingMin"));
            int max=checked((int)context.GetBlackBoardLongValue("HealingMax"));
            int turns=checked((int)context.GetBlackBoardLongValue("DurationOwnTurns"));
            bool fatigue=context.GetBlackBoardLongValue("Fatigue")!=0;
            bool bypassFatigueImmunity=context.GetBlackBoardLongValue("BypassFatigueImmunity")!=0;
            if(radius<0 || damage<0 || min<0 || max<min || turns<0)
                throw new ArgumentException("Invalid local effect specification.");
            if(!useLanding)CrownSkillUtility.RequestAnimation(context,context.Target);
            using var lease=ListPool<CrownUnitState>.Get(out var recipients);
            foreach(var target in state.Units)
            {
                if(target.Hp<=0)continue;
                var body=CrownBoardRules.Footprint(target);
                if(body.Contains(center)?!excludeCenter:CrownSkillAreaRules.IsNeighbor(origin,body,square,radius))
                    recipients.Add(target);
            }
            foreach(var target in recipients)
            {
                if(damage>0)
                {
                    if(trueDamage)
                        CrownCombatRules.ApplyEffectDamage(state,caster.Id,caster.Owner,target,damage,
                            context.Skill.Id,ECrownAttackTag.None,armor:0,prepareDamage:false);
                    else
                        CrownCombatRules.ApplyEffectDamage(state,caster.Id,caster.Owner,target,damage,
                            context.Skill.Id,ECrownAttackTag.Physical);
                }
                if(max>0 && target.Hp<CrownBoardRules.UnitData(target).Hp)
                    CrownHealingRules.ApplyArea(state,caster.Id,target,CrownCombatRules.RollDamage(state,min,max));
                if(fatigue)CrownBuffRules.ApplyFatigue(target,bypassFatigueImmunity);
                if(turns>0 && target.Hp>0)CrownLocalEffects.ApplyAttributes(state,caster,target,context,
                    context.Skill.Id,context.Skill.DisplayName,turns);
            }
            int first=context.EffectEventStart;
            if(useLanding && first<state.Events.Count && state.Events[first].AreaFlightSeconds>0)
            {
                var flight=state.Events[first];
                int logged=state.PendingLog?.Entries.FindLastIndex(entry=>entry.Event.Equals(flight))??-1;
                CrownBattleLog.CompleteAreaBurst(state,first,logged);
            }
            context.Resolved=true;
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("在己方回合的被动事件中随机选择友军，可优先伤员，随后治疗或施加限时属性")]
    public sealed class TaskOnceCrownPassiveRandomAlly : TaskOnceBase
    {
        public string InputPrefix;
        public enum EField { InputPrefix }
        protected override void RegisterFields()
            =>RegisterField(EField.InputPrefix,InputPrefix,(f,c)=>InputPrefix=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownBuff)TaskContext;
            var source=context.Unit;
            var state=context.State;
            int radius=checked((int)context.GetBlackBoardLongValue(InputPrefix+"Radius"));
            int min=checked((int)context.GetBlackBoardLongValue(InputPrefix+"HealingMin"));
            int max=checked((int)context.GetBlackBoardLongValue(InputPrefix+"HealingMax"));
            int duration=checked((int)context.GetBlackBoardLongValue(InputPrefix+"DurationOwnTurns"));
            bool preferWounded=context.GetBlackBoardLongValue(InputPrefix+"PreferWounded")!=0;
            var bonus=CrownTechnologyRules.Capability(state,source.Owner,CrownBoardRules.UnitData(source),"PairedGifts");
            if(max>0 && bonus.HasValue){min+=bonus.Value.EffectAmount;max+=bonus.Value.SecondaryAmount;}
            if(radius<0 || min<0 || max<min || duration<0)
                throw new ArgumentException("Invalid periodic effect specification.");
            using var lease=ListPool<CrownUnitState>.Get(out var candidates);
            bool pickedWounded=false;
            var origin=CrownBoardRules.Footprint(source);
            foreach(var target in state.Units)
            {
                if(target.Hp<=0 || !CrownTeamRules.SameTeam(state,target.Owner,source.Owner) ||
                    CrownBoardRules.Footprint(target).DistanceTo(origin)>radius)continue;
                bool wounded=target.Hp<CrownBoardRules.UnitData(target).Hp;
                if(preferWounded && wounded && !pickedWounded){candidates.Clear();pickedWounded=true;}
                if(!pickedWounded || wounded)candidates.Add(target);
            }
            if(candidates.Count==0)return EOnceState.Succeeded;
            var ally=candidates[(int)CrownCombatRules.NextRandom(state,(uint)candidates.Count)];
            bool heal=max>0 && ally.Hp<CrownBoardRules.UnitData(ally).Hp;
            var delivery=CrownDeliveryEffects.Read(context,InputPrefix+"Delivery");
            if(delivery!=CrownDelivery.None && (heal || duration>0))
                CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=source.Id,Target=ally.Id,
                    Cell=ally.Cell,Delivery=delivery});
            if(heal)
                CrownHealingRules.ApplyArea(state,source.Id,ally,CrownCombatRules.RollDamage(state,min,max));
            if(duration>0)
            {
                var attributes=CrownTaskInputs.Source(context,context.SkillId,context.SourceName,InputPrefix);
                if(bonus.HasValue)
                    for(int i=0;i<attributes.Changes.Count;i++)
                    {
                        var change=attributes.Changes[i];
                        if(change.Attribute is ECrownAttribute.DamageMin or ECrownAttribute.DamageMax)
                            change.Multiplier+=bonus.Value.EffectMultiplier;
                        attributes.Changes[i]=change;
                    }
                attributes.Id=CrownBuffRules.SkillStatusPrefix+context.SkillId+":"+source.Id+":"+InputPrefix;
                int expires=checked(CrownBuffRules.OwnTurn(state,ally.Owner)+duration-(ally.Owner==state.CurrentPlayer?1:0));
                CrownBuffRules.SetTimedAttributes(ally,attributes,source.Owner,expires,sourceActorId:source.Id);
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>InputPrefix=null;
    }

    [TaskComment("将符合攻击标签的直接受击转换为非递归固定反伤，并沿用战斗护甲")]
    public sealed class TaskOnceCrownFixedRetaliation : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownBuff)TaskContext;
            var hit=context.Damage;
            if(hit==null || hit.Target!=context.Unit || hit.Actor==null || hit.Actor==hit.Target ||
                hit.Loss.HpLoss+hit.Loss.ShieldLoss+hit.Loss.TemporaryShieldLoss<=0 || string.IsNullOrEmpty(hit.AttackId) ||
                !CrownTaskInputs.MatchesAttack(context,hit.AttackId))return EOnceState.Succeeded;
            int amount=checked((int)context.GetBlackBoardLongValue("Amount"));
            int armor=CrownCombatRules.Armor(context.State,hit.Actor);
            CrownCombatRules.ApplyEffectDamage(context.State,context.Unit.Id,context.Unit.Owner,hit.Actor,(decimal)amount,
                context.SkillId,ECrownAttackTag.Physical,armor,prepareDamage:false);
            return EOnceState.Succeeded;
        }
    }
}
