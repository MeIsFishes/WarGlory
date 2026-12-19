using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownSkillRelocationRules
    {
        public static int Range(CrownSkillCsvData skill)
        {
            if(skill==null || skill.SkillType!=ECrownSkillType.Other || skill.EffectBlackboard==null)return 0;
            foreach(var entry in skill.EffectBlackboard.Entries)
                if(entry.Key=="RelocationRange")return checked((int)entry.LongValue);
            return 0;
        }

        public static CrownUnitFootprint Destination(CrownUnitState target,CrownCell cell)
        {
            var origin=CrownBoardRules.Footprint(target);
            return CrownSkillAreaRules.FromRecordedCell(cell,origin.Width,origin.Height);
        }

        public static bool IsDestination(CrownBattleState state,CrownUnitState caster,CrownUnitState target,
            CrownCell cell,int range,CrownSkillCsvData skill=null)
        {
            if(range<=0 || target==null || target.Hp<=0 ||
                !CrownTeamRules.SameTeam(state,caster.Owner,target.Owner))return false;
            var from=CrownBoardRules.Footprint(target);
            var to=Destination(target,cell);
            var spec=skill?.EffectBlackboard;
            if(skill?.AllowsRelocationModel(CrownBoardRules.UnitData(target).VisualId)==false)return false;
            int minimum=checked((int)(spec?.GetLong("RelocationMinimumRange")??0));
            var rangeOrigin=(spec?.GetLong("RelocationFromCaster")??0)!=0?CrownBoardRules.Footprint(caster):from;
            return !from.Anchor.Equals(to.Anchor) && CrownSkillAreaRules.InCastRange(rangeOrigin,to,minimum,range) &&
                CrownSummonRules.CanPlaceUnit(state,caster.Owner,CrownBoardRules.UnitData(target),to,target);
        }

        public static IEnumerable<CrownCell> Destinations(CrownBattleState state,CrownUnitState caster,
            CrownUnitState target,int range,CrownSkillCsvData skill=null)
        {
            if(target==null || target.Hp<=0)yield break;
            var map=CrownBoardRules.Map(state);
            var from=CrownBoardRules.Footprint(target);
            var rangeOrigin=(skill?.EffectBlackboard.GetLong("RelocationFromCaster")??0)!=0?CrownBoardRules.Footprint(caster):from;
            for(int y=Math.Max(0,rangeOrigin.Top-range-from.Height+1);y<=Math.Min(map.Height-1,rangeOrigin.Bottom+range+from.Height-1);y++)
            for(int x=Math.Max(0,rangeOrigin.Anchor.X-range-from.Width+1);x<=Math.Min(map.Width-1,rangeOrigin.Right+range+from.Width-1);x++)
            {
                var cell=new CrownCell(x,y);
                if(IsDestination(state,caster,target,cell,range,skill))yield return cell;
            }
        }

        internal static CrownCell? AiHealingDestination(CrownBattleState state,CrownUnitState caster,CrownUnitState target,
            CrownSkillCsvData skill,int range)
        {
            if(target==null || target.Hp>=CrownBoardRules.UnitData(target).Hp)return null;
            foreach(var entry in skill.EffectBlackboard.Entries)
            {
                if(entry.Key!="RelocationHealModifier" || CrownHeroRules.ModifierRange(caster,entry.StringValue)<=0)continue;
                CrownCell? best=null;
                int nearest=int.MaxValue;
                var origin=CrownBoardRules.Footprint(target);
                foreach(var cell in Destinations(state,caster,target,range,skill))
                {
                    var moved=Destination(target,cell);
                    int distance=Math.Abs(moved.Anchor.X-origin.Anchor.X)+Math.Abs(moved.Anchor.Y-origin.Anchor.Y);
                    if(distance>=nearest)continue;
                    best=cell;nearest=distance;
                }
                return best;
            }
            return null;
        }
    }

    [TaskComment("将已经验证的友军移动到权威命令中的落点，可在抵达后恢复生命")]
    public sealed class TaskOnceCrownSkillRelocate : TaskOnceBase
    {
        protected override void RegisterFields(){}
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            int range=checked((int)c.GetBlackBoardLongValue("RelocationRange"));
            if(!c.RelocationCell.HasValue || !CrownSkillRelocationRules.IsDestination(c.State,c.Unit,c.Target,c.RelocationCell.Value,range,c.Skill))
                return EOnceState.Failed;
            int min=CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"RelocationHealModifier"));
            int max=CrownHeroRules.ModifierRange(c.Unit,CrownTaskInputs.Text(c,"RelocationHealModifier"));
            if(min<0 || max<min)throw new ArgumentException("Invalid relocation healing range");
            var landing=CrownSkillRelocationRules.Destination(c.Target,c.RelocationCell.Value).Anchor;
            bool flight=c.GetBlackBoardLongValue("UseRelocationCell")!=0;
            if(flight)
            {
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=c.Unit.Id,Target=c.Unit.Id,
                    Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup,AreaFlightSeconds=CrownSkillTossRules.FlightSeconds});
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownSkillTossRules.FlightKind,Actor=c.Unit.Id,
                    Target=c.Target.Id,Cell=landing,HasDisplacement=true,DisplacementOrigin=c.Target.Cell});
            }
            if(c.Target.Channel!=null)CrownChannelRules.Cancel(c.State,c.Target,"relocated");
            var previous=c.Target.Cell;
            c.Target.Cell=landing;
            CrownUnitChanges.Notify(c.State,CrownUnitChangeKind.Position,c.Target);
            c.State.NotifyEntry(c.Target,previous);

            if(!flight && (max<=0 || c.Target.Hp>=CrownBoardRules.UnitData(c.Target).Hp ||
                CrownHealingRules.ApplySingle(c.State,c.Unit,c.Target,CrownCombatRules.RollDamage(c.State,min,max),
                    attackId:CrownTaskInputs.Text(c,"RelocationHealAttackId"))==0))
                CrownSkillUtility.RequestAnimation(c);
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){}
    }

    internal static class CrownSkillUtility
    {
        internal static void TargetOverlay(TaskContextCrownSkill c,CrownUnitState target,string input)
        {
            string id=CrownTaskInputs.Text(c,input);
            if(string.IsNullOrEmpty(id))return;
            CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownPresentation.UnitOverlayEventKind,
                Actor=target.Id,Target=target.Id,Cell=target.Cell,Player=target.Owner,SubjectId=id});
        }
        internal static void RequestAnimation(TaskContextCrownSkill c, CrownUnitState target=null, int spellBeat=0,
            ECrownSpellEffect spellEffect=default,CrownSummonEventSnapshot impactSnapshot=null,
            CrownHitPresentationOptions presentation=default)
        {
            if(string.IsNullOrEmpty(c.Skill.AnimationGroup))return;
            var delivery=CrownDeliveryEffects.Read(c,"Delivery");
            bool hasAim=(presentation&CrownHitPresentationOptions.DewBlessing)!=0;
            CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=c.Unit.Id,Target=target?.Id??c.Unit.Id,
                    Cell=delivery==CrownDelivery.None ? target?.Cell??c.Unit.Cell : c.Cell,Delivery=delivery,
                    HitPresentation=presentation,HasAimCell=hasAim,AimCell=hasAim?c.Cell:default,
                    SubjectId=c.Skill.AnimationGroup,SpellBeat=spellBeat,SpellEffect=spellEffect,Spawn=impactSnapshot});
        }
    }
}
