using System;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public struct CrownUnitSkillState
    {
        public string Id;
        public int ReadyOwnTurn;
    }
    public static partial class CrownSkillRules
    {
        public static string Description(CrownSkillCsvData skill,string unitId=null)
            =>CrownTechnologyText.Get(skill.DescriptionKey,skill.IsPassive?skill.PassiveBlackboard:skill.EffectBlackboard,
                skill,string.IsNullOrEmpty(unitId)?null:DataApi.GetData<CrownUnitCsvData>(unitId));
        public static int Cost(CrownUnitState unit,CrownSkillCsvData skill)
            =>skill.IsPassive?0:Math.Max(0,checked(skill.SpCost+CrownHeroRules.ModifierAmount(unit,skill.SpCostModifier)));
        public static void Grant(CrownUnitState unit,string id)
        {
            var skill=DataApi.GetData<CrownSkillCsvData>(id)??throw new ArgumentException("Unknown skill: "+id);
            // Mount before publishing ownership, so failed graphs cannot leave a granted half-skill.
            if(skill.IsPassive)MountPassive(unit,skill);
            if(!unit.Skills.Exists(x=>x.Id==id))unit.Skills.Add(new CrownUnitSkillState{Id=id});
        }
        public static bool HasActiveSkill(CrownUnitState unit)
        {
            foreach(var owned in unit.Skills)
                if(DataApi.GetData<CrownSkillCsvData>(owned.Id)?.IsPassive==false)return true;
            return false;
        }
        public static bool HasSpResource(CrownUnitState unit)
        {
            if(unit==null)return false;
            var definition=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
            return definition!=null && CrownBoardRules.UnitData(unit).SpMax>0 && (!definition.StartWithZeroSp || HasActiveSkill(unit));
        }
        private static void MountPassive(CrownUnitState unit,CrownSkillCsvData skill)
        {
            foreach(var existing in unit.PassiveSkills)if(existing.Skill.Id==skill.Id)return;
            var c=TaskApi.CreateContext<TaskContextCrownPassive>();
            try
            {
                c.Unit=unit;c.Skill=skill;c.ApplyBlackBoardInjection(skill.PassiveBlackboard);
                c.Root=TaskApi.AttachTask(skill.PassiveTask,c,allowCompleted:true);
                unit.PassiveSkills.Add(c);
            }
            catch { c.CollectToPool();throw; }
        }
        internal static void ClearPassives(CrownUnitState unit)
        {
            foreach(var mounted in unit.PassiveSkills)mounted.CollectToPool();
            unit.PassiveSkills.Clear();
        }
        internal static void EnsurePassives(CrownUnitState unit)
        {
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.IsPassive==true)MountPassive(unit,skill);
            }
        }
        internal static CrownAttributeSource DescribePassiveSource(CrownSkillCsvData skill)
        {
            var c=TaskApi.CreateContext<TaskContextCrownPassive>();
            try
            {
                c.Skill=skill;c.Describe=true;c.ApplyBlackBoardInjection(skill.PassiveBlackboard);
                c.Root=TaskApi.AttachTask(skill.PassiveTask,c,allowCompleted:true);
                return c.Source;
            }
            finally { c.CollectToPool(); }
        }
        internal static void DispatchPassives(TaskContextCrownBuff source)
        {
            foreach(var unit in source.State.Units)
            {
                if(unit.Hp<=0 || unit.Owner<0 || (source.Event!=CrownCombatEventKind.DeathsSettled &&
                    (source.Damage!=null?unit!=source.Damage.Actor && unit!=source.Damage.Target:source.Unit!=null?unit!=source.Unit:unit.Owner!=source.Player)))continue;
                // Serialized snapshots carry identities only; rebuild listeners lazily before the first event.
                EnsurePassives(unit);
                foreach(var mounted in unit.PassiveSkills)
                {
                    if(mounted.Root==null)continue;
                    mounted.CurrentEvent=source;
                    try { mounted.Events.Dispatch(source.Event); }
                    finally { mounted.CurrentEvent=null; }
                }
            }
        }
        public static void Restore(CrownUnitState unit,int amount)
        {
            if(unit==null || unit.Hp<=0 || !HasSpResource(unit) || amount<=0)return;
            unit.Sp=(int)Math.Min(CrownBoardRules.UnitData(unit).SpMax,(long)unit.Sp+amount);
        }
        // The caller owns the pooled query result. Each phase receives its own blackboard.
        internal static TaskContextCrownSkill QueryCells(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,CrownCell cell,bool validateCell=true)
        {
            if(skill.IsPassive)throw new InvalidOperationException("Passive skills cannot query cast cells");
            var c=TaskApi.CreateContext<TaskContextCrownSkill>();
            try
            {
                c.State=state;c.Unit=unit;c.Skill=skill;c.Cell=cell;c.CheckTargetCell=validateCell;
                c.ApplyBlackBoardInjection(skill.CastCellBlackboard);
                if(TaskApi.RunImmediate(skill.CastCellTask,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Skill cell task failed: "+skill.Id);
                return c;
            }
            catch{c.CollectToPool();throw;}
        }
        public static bool IsInstant(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
        {
            if(skill.IsPassive)return false;
            var c=QueryCells(state,unit,skill,unit.Cell,false);
            try{return c.TargetType==ECrownSkillTarget.Instant;}finally{c.CollectToPool();}
        }
        public static int MaximumRange(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
        {
            var c=QueryCells(state,unit,skill,unit.Cell,false);
            try{return c.MaximumRange;}finally{c.CollectToPool();}
        }
        public static string AvailabilityProblem(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
        {
            if(unit==null || unit.Hp<=0 || skill==null || unit.Owner!=state.CurrentPlayer)return LocApi.GetLocText("CROWN_SKILL_INVALID");
            if(skill.IsPassive)return LocApi.GetLocText("CROWN_SKILL_PASSIVE_STATUS");
            if(CrownBuffRules.IsFrozen(unit))return LocApi.GetLocText("CROWN_STATUS_FROZEN_DESC");
            if(unit.Summon!=null || unit.Channel!=null && !skill.CancelChannel)return LocApi.GetLocText("CROWN_CHANNEL_BUSY");
            if(skill.CancelChannel && unit.Channel==null)return LocApi.GetLocText("CROWN_CHANNEL_NOT_ACTIVE");
            int ownedIndex=unit.Skills.FindIndex(x=>x.Id==skill.Id);
            if(ownedIndex<0)return LocApi.GetLocText("CROWN_SKILL_UNOWNED");
            if(CrownBuffRules.SkillStatusTurns(state,unit,skill.Id)>0)return LocApi.GetLocText("CROWN_SKILL_ALREADY_ACTIVE");
            var owned=unit.Skills[ownedIndex];
            if(skill.UsesAttackAction && unit.Acted)return LocApi.GetLocText("CROWN_SKILL_ACTION_USED");
            if(unit.Sp<Cost(unit,skill))return LocApi.GetLocText("CROWN_SKILL_SP_LOW");
            if(owned.ReadyOwnTurn>state.Armies[unit.Owner].Info.OwnTurn)return LocApi.GetLocText("CROWN_SKILL_COOLING");
            if(!string.IsNullOrEmpty(skill.RequiredBuff) && !unit.Buffs.Exists(x=>x.Kind==Enum.Parse<CrownBuffKind>(skill.RequiredBuff)))return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
            if(!string.IsNullOrEmpty(skill.SummonId) && !CrownChannelRules.HasPlacement(state,unit,skill.SummonId))return LocApi.GetLocText("CROWN_CHANNEL_NO_SITE");
            var query=QueryCells(state,unit,skill,unit.Cell,false);
            try{return query.Problem;}finally{query.CollectToPool();}
        }
        public static string Error(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,CrownUnitState target,CrownCell cell)
        {
            string problem=AvailabilityProblem(state,unit,skill);if(problem!=null)return problem;
            var c=QueryCells(state,unit,skill,cell);
            try{return TargetProblem(c,target,cell)??PreviewTargetProblem(state,unit,skill,target,cell);}finally{c.CollectToPool();}
        }
        // Explicit preview graphs are pure queries; ordinary random target graphs are never run here.
        public static TaskContextCrownSkill PreviewTargets(CrownBattleState state,CrownUnitState unit,
            CrownSkillCsvData skill,CrownUnitState target,CrownCell cell)
        {
            var c=TaskApi.CreateContext<TaskContextCrownSkill>();
            try
            {
                c.State=state;c.Unit=unit;c.Skill=skill;c.Target=target;c.Cell=cell;
                if(string.IsNullOrEmpty(skill.PreviewTargetTask))return c;
                c.ApplyBlackBoardInjection(skill.PreviewTargetBlackboard);
                if(TaskApi.RunImmediate(skill.PreviewTargetTask,c)!=ETaskRunState.Succeeded && c.Problem==null)
                    c.Problem=LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                return c;
            }
            catch{c.CollectToPool();throw;}
        }
        private static string PreviewTargetProblem(CrownBattleState state,CrownUnitState unit,
            CrownSkillCsvData skill,CrownUnitState target,CrownCell cell)
        {
            if(string.IsNullOrEmpty(skill.PreviewTargetTask))return null;
            var c=PreviewTargets(state,unit,skill,target,cell);
            try{return c.Problem;}finally{c.CollectToPool();}
        }
        private static string TargetProblem(TaskContextCrownSkill c,CrownUnitState target,CrownCell cell)
        {
            if(c.Problem!=null)return c.Problem;
            if(c.TargetType==ECrownSkillTarget.Instant)return null;
            if(c.TargetType is ECrownSkillTarget.Enemy or ECrownSkillTarget.Friendly)
            {
                if(target==null || target.Hp<=0 || !CrownBoardRules.Footprint(target).Contains(cell) || !CrownBoardRules.UnitVisible(c.State,c.Unit.Owner,target))return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                if(c.TargetType==ECrownSkillTarget.Friendly?!CrownTeamRules.SameTeam(c.State,c.Unit.Owner,target.Owner):!CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))
                    return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                if(c.OwnerOnly && target.Owner!=c.Unit.Owner || c.WoundedOnly && target.Hp>=CrownBoardRules.UnitData(target).Hp)
                    return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
            }
            bool inRange=c.Cells.Contains(cell);
            if(!inRange && target!=null && (c.TargetType==ECrownSkillTarget.Enemy || c.TargetType==ECrownSkillTarget.Friendly))
            {
                var footprint=CrownBoardRules.Footprint(target);
                for(int i=0;i<footprint.Width*footprint.Height;i++)if(c.Cells.Contains(footprint.CellAt(i))){inRange=true;break;}
            }
            if(!inRange)return LocApi.GetLocText("CROWN_SKILL_OUT_OF_RANGE");
            if(c.Skill.SkillType==ECrownSkillType.Other)return null;
            var attack=DataApi.GetData<CrownAttackCsvData>(c.Skill.AttackId);
            if(attack==null || attack.IsHealing!=(c.Skill.SkillType==ECrownSkillType.Heal))return LocApi.GetLocText("CROWN_SKILL_INVALID");
            if(c.Skill.SkillType==ECrownSkillType.Heal)return CrownHealingRules.Error(c.State,c.Unit,c.Unit.Cell,target,c.Skill.AttackId,true,c.Skill.ChannelHealing);
            var payload=new CrownAttackProfile(CrownBoardRules.UnitData(c.Unit),c.Skill.AttackId);
            if(!CrownAttackRules.Available(c.State,c.Unit,payload.MinRange,requestedId:c.Skill.AttackId,scatter:attack.Scatter,allowSkill:true).HasValue)
                return LocApi.GetLocText(attack.Reload && CrownBuffRules.CannotAttack(c.State,c.Unit)?"CROWN_TEXT_0169":"CROWN_SKILL_INVALID");
            if(!attack.Scatter)return CrownCombatRules.AttackError(c.State,c.Unit,c.Unit.Cell,target,c.Skill.AttackId,true,true);
            bool enemy=false;
            foreach(var areaCell in c.HintCells)
            {
                if(!CrownBoardRules.CellVisible(c.State,c.Unit.Owner,areaCell))return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                var victim=CrownBoardRules.UnitAt(c.State,areaCell);
                if(victim!=null && victim.Hp>0 && CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,victim.Owner) && CrownBoardRules.UnitVisible(c.State,c.Unit.Owner,victim))enemy=true;
            }
            return enemy?null:LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
        }
        public static string Execute(CrownBattleState state,CrownAction action)
        {
            var unit=state.Units.Find(x=>x.Id==action.Unit);var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            string error=AvailabilityProblem(state,unit,skill);if(error!=null)return error;
            var target=state.Units.Find(x=>x.Id==action.Target);
            if(CrownSkillTossRules.Enabled(skill) && CrownBoardRules.UnitAt(state,action.Destination)!=target)return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
            var selected=QueryCells(state,unit,skill,action.Destination);
            try
            {
                error=TargetProblem(selected,target,action.Destination)??PreviewTargetProblem(state,unit,skill,target,action.Destination);if(error!=null)return error;
                selected.Cell=selected.TargetType==ECrownSkillTarget.Instant?unit.Cell:action.Destination;
                selected.Target=selected.TargetType==ECrownSkillTarget.Instant?null:selected.TargetType==ECrownSkillTarget.Cell?CrownBoardRules.UnitAt(state,selected.Cell):target;
                // Cell-stage parameters never leak into target or effect task blackboards.
                var selection=TaskApi.CreateContext<TaskContextCrownSkill>();
                try
                {
                    selection.State=state;selection.Unit=unit;selection.Target=selected.Target;selection.Cell=selected.Cell;selection.Skill=skill;selection.FacingLeft=action.PresentationFacingLeft;
                    selection.HintCells.AddRange(selected.HintCells);
                    if(skill.SkillType!=ECrownSkillType.Other && !string.IsNullOrEmpty(skill.TargetTask))
                    {
                        selection.ApplyBlackBoardInjection(skill.TargetBlackboard);
                        if(TaskApi.RunImmediate(skill.TargetTask,selection)!=ETaskRunState.Succeeded)return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                    }
                    else if(skill.SkillType!=ECrownSkillType.Other)
                    {
                        if(target==null)return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                        selection.TargetCells.Add(target.Cell);
                    }
                    var context=TaskApi.CreateContext<TaskContextCrownSkill>();
                    try
                    {
                        context.State=state;context.Unit=unit;context.Target=selected.Target;context.Cell=selected.Cell;context.Skill=skill;
                        context.ChainSpec=selection.ChainSpec;context.ChainSteps.AddRange(selection.ChainSteps);
                        context.TargetCells.AddRange(selection.TargetCells);context.PoseSteps.AddRange(selection.PoseSteps);
                        context.Recovery=selection.Recovery;context.FacingLeft=selection.FacingLeft;context.ApplyBlackBoardInjection(skill.EffectBlackboard);
                        context.CombatEvents=TaskApi.CreateContext<TaskContextCrownBuff>();
                        context.CombatEvents.State=state;context.CombatEvents.Unit=unit;context.CombatEvents.Player=unit.Owner;
                        context.CombatEvents.AttackId=skill.AttackId;context.CombatEvents.SkillId=skill.Id;
                        context.CombatEvents.SourceId="skill:"+skill.Id;context.CombatEvents.SourceName=skill.DisplayName;
                        CrownBuffRules.Dispatch(state,CrownCombatEventKind.SkillStarted,unit,target:selected.Target,skillId:skill.Id);
                        context.EffectEventStart=state.Events.Count;
                        if(TaskApi.RunImmediate(skill.EffectTask,context)!=ETaskRunState.Succeeded || !context.Resolved)return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                        unit.Sp-=Cost(unit,skill);int index=unit.Skills.FindIndex(x=>x.Id==skill.Id);var owned=unit.Skills[index];
                        owned.ReadyOwnTurn=checked(state.Armies[unit.Owner].Info.OwnTurn+skill.Cooldown);unit.Skills[index]=owned;
                        if(skill.UsesAttackAction)unit.Acted=true;
                        CrownBuffRules.Dispatch(state,CrownCombatEventKind.SkillCompleted,unit,target:selected.Target,skillId:skill.Id);
                        return null;
                    }
                    finally{context.CollectToPool();}
                }
                finally{selection.CollectToPool();}
            }
            finally{selected.CollectToPool();CrownCombatRules.CollectDead(state);}
        }
        internal static CrownAction? AiAction(CrownBattleState state,CrownUnitState unit)
        {
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill.IsPassive)continue;
                if(IsInstant(state,unit,skill))
                {
                    if(Error(state,unit,skill,null,unit.Cell)!=null)continue;
                    if(string.IsNullOrEmpty(skill.RequiredBuff) && (skill.SkillType!=ECrownSkillType.Other || unit.Acted ||
                        !state.Units.Exists(target=>CrownCombatRules.AttackError(state,unit,unit.Cell,target)==null)))continue;
                    return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Destination=unit.Cell};
                }
                var candidates=QueryCells(state,unit,skill,unit.Cell,false);
                try
                {
                    foreach(var cell in candidates.Cells)
                    {
                        var target=CrownBoardRules.UnitAt(state,cell);
                        if(skill.ChannelHealing && target!=null && target.Hp>=CrownBoardRules.UnitData(target).Hp)continue;
                        if(Error(state,unit,skill,target,cell)!=null)continue;
                        return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Target=target?.Id??-1,Destination=cell};
                    }
                }
                finally{candidates.CollectToPool();}
            }
            return null;
        }
    }
}
