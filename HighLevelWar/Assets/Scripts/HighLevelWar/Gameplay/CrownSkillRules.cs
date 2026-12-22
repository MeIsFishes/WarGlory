using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public struct CrownUnitSkillState
    {
        public string Id;
        public string SlotKey;
        public int SlotOrder;
        public int ReadyOwnTurn;
    }
    public static partial class CrownSkillRules
    {
        // The same graph can be used by any number of skills. Only graph-specific constraints belong here.
        private static readonly Dictionary<string,Func<CrownSkillCsvData,bool>> InputChecks=new(StringComparer.Ordinal)
        {
            ["CrownSkillCrossCells"]=CrownSkillAreaRules.ValidCross,
            ["CrownSkillDirectionalCells"]=CrownSkillAreaRules.ValidDirection,
            ["CrownSkillLocalAreaEffects"]=CrownSkillAreaRules.MatchesCastArea,
            ["CrownSkillAreaBarrier"]=CrownSkillAreaRules.MatchesCastArea,
            ["CrownSkillFrostBreath"]=CrownBuffRules.ValidFreeze,
            ["CrownSkillFrostfall"]=CrownBuffRules.ValidFreeze,
            ["CrownSkillPrayer"]=CrownChannelRules.ValidDelay,
            ["CrownSkillBaptism"]=CrownBaptismRules.ValidInputs,
            ["CrownSkillHornToss"]=CrownSkillTossRules.ValidArea,
            ["CrownSkillFireblast"]=TaskOnceCrownRollSpellCount.ValidRepeat,
            ["CrownSkillIgnite"]=TaskOnceCrownRollSpellCount.ValidRepeat,
            ["CrownSkillBloodlust"]=TaskOnceCrownRollSpellCount.ValidBloodlust,
            ["CrownSkillReload"]=s=>!string.IsNullOrEmpty(s.RequiredBuff),
            ["CrownSkillBuildWatchtower"]=s=>!string.IsNullOrEmpty(s.SummonId)
        };

        internal static void ValidateInputs(CrownSkillCsvData skill)
        {
            if(InputChecks.TryGetValue(skill.CastCellTask,out var cells) && !cells(skill))
                throw new ArgumentException("Invalid skill geometry: "+skill.Id+" / "+skill.CastCellTask);
            if(InputChecks.TryGetValue(skill.EffectTask,out var effect) && !effect(skill))
                throw new ArgumentException("Invalid skill parameters: "+skill.Id+" / "+skill.EffectTask);
            if(!string.IsNullOrEmpty(skill.EffectBlackboard.GetString("GrowthKey")))CrownKillGrowth.Validate(skill);
        }

        private static readonly Unity.Profiling.ProfilerMarker executeMarker=new("HighLevelWar.Logic.Skill");
        public static string Description(CrownSkillCsvData skill,string unitId=null)
            =>DescriptionFor(skill,string.IsNullOrEmpty(unitId)?null:DataApi.GetData<CrownUnitCsvData>(unitId));
        internal static string DescriptionFor(CrownSkillCsvData skill,ICrownUnitStats stats,CrownBattleState state=null,int owner=-1)
        {
            var data=skill.IsPassive?skill.PassiveBlackboard:skill.EffectBlackboard;
            string effect=skill.IsPassive?data.GetString("EffectTask"):skill.EffectTask;
            string capability=effect switch
            {
                "CrownPassiveRandomPairedEffects"=>"PairedGifts",
                "CrownSkillWeaponLoadout"=>"LoadoutDuration",
                "CrownDeathPathDamage"=>"DeathPathPercent",
                "CrownDeathNextAttackBonus"=>"KillPairSp",
                "CrownSkillAreaBarrier"=>"BarrierDispelFatigue",
                _=>null
            };
            var entry=state!=null && owner>=0 && capability!=null?CrownTechnologyIndex.For(state.Armies[owner]).Find(stats,capability):null;
            var text=CrownTechnologyText.FormatForUnit(LocApi.GetLocText(skill.DescriptionKey),data,skill,stats,entry?.Value);
            if(entry.HasValue && capability is "KillPairSp" or "BarrierDispelFatigue")
                return text+"\n"+entry.Value.Source.Description;
            return text;
        }

        // Explicit skill targets replace ordinary scatter selection. Apply the same modifiers
        // once, using the skill's own base count and leaving the shared injection untouched.
        internal static int? ScatterTargets(ICrownUnitStats stats,CrownSkillCsvData skill,TaskBlackboardInjection inputs)
        {
            if(stats==null || skill.SkillType!=ECrownSkillType.Attack || inputs.GetLong("Count")<1 ||
                DataApi.GetData<CrownAttackCsvData>(skill.AttackId)?.Scatter!=true)return null;
            return new CrownAttackProfile(stats,skill.AttackId).ScatterCountFrom(checked((int)inputs.GetLong("Count")));
        }
        private static void ApplyTargetInputs(TaskContextCrownSkill context,TaskBlackboardInjection inputs)
        {
            context.ApplyBlackBoardInjection(inputs);
            if(inputs.GetLong("Count")>0 && ScatterTargets(CrownBoardRules.UnitData(context.Unit),context.Skill,inputs) is int count)
                context.SetBlackBoardLongValue("Count",count);
        }
        internal static bool OwnsPayload(CrownUnitState unit,string attackId)
        {
            if(string.IsNullOrEmpty(attackId))return false;
            if(unit.Summon?.AttackId==attackId)return true;
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.PayloadId==attackId && MatchesModel(unit,skill))return true;
            }
            return false;
        }

        // Siege units without a basic attack still have an offensive skill for AI scoring.
        internal static CrownAttackProfile? InnateOffense(ICrownUnitStats stats)
        {
            var unit=DataApi.GetData<CrownUnitCsvData>(stats.Id);
            if(unit!=null)foreach(string id in unit.SkillIds)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(id);
                if(skill is { IsPassive:false, SkillType:ECrownSkillType.Attack } &&
                    (skill.ModelIds.Length==0 || Array.IndexOf(skill.ModelIds,stats.VisualId)>=0))
                    return new CrownAttackProfile(stats,skill.AttackId);
            }
            return null;
        }

        public static int Cost(CrownUnitState unit,CrownSkillCsvData skill)
            =>skill.IsPassive?0:Math.Max(0,checked(skill.SpCost+CrownHeroRules.ModifierAmount(unit,skill.SpCostModifier)));
        public static void Grant(CrownUnitState unit,string id)
        {
            var skill=DataApi.GetData<CrownSkillCsvData>(id)??throw new ArgumentException("Unknown skill: "+id);
            // Mount before publishing ownership, so failed graphs cannot leave a granted half-skill.
            if(skill.IsPassive)MountPassive(unit,skill);
            if(unit.Skills.Exists(x=>x.Id==id))return;
            unit.Skills.Add(new CrownUnitSkillState{Id=id});
            if(skill.IsPassive)unit.RestoredInnateSkills=null;
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.SkillSet);
        }
        public static void SetActiveSlot(CrownUnitState unit,string slotKey,string skillId,int slotOrder=0)
        {
            var skill=DataApi.GetData<CrownSkillCsvData>(skillId);
            if(string.IsNullOrWhiteSpace(slotKey) || skill==null || skill.IsPassive)
                throw new ArgumentException("Active skill slot requires a valid active skill.");
            int index=unit.Skills.FindIndex(s=>s.SlotKey==slotKey);
            var owned=index<0?new CrownUnitSkillState():unit.Skills[index];
            owned.Id=skillId;owned.SlotKey=slotKey;owned.SlotOrder=slotOrder;
            if(index>=0)unit.Skills.RemoveAt(index);
            int insert=unit.Skills.FindIndex(s=>!string.IsNullOrEmpty(s.SlotKey) && s.SlotOrder>slotOrder);
            unit.Skills.Insert(insert<0?unit.Skills.Count:insert,owned);
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.SkillSet);
        }
        internal static void SetCooldown(CrownUnitState unit,int index,CrownUnitSkillState skill)
        {
            unit.Skills[index]=skill;
            CrownUnitChanges.Detail(unit,CrownUnitChangeKind.SkillCooldown,skill.Id);
        }
        public static bool HasActiveSkill(CrownUnitState unit)
        {
            foreach(var owned in unit.Skills)
                if(DataApi.GetData<CrownSkillCsvData>(owned.Id) is {IsPassive:false} skill && MatchesModel(unit,skill))return true;
            return false;
        }
        internal static bool MatchesModel(CrownUnitState unit,CrownSkillCsvData skill)
            =>skill!=null && (skill.ModelIds.Length==0 || Array.IndexOf(skill.ModelIds,CrownBoardRules.UnitData(unit).VisualId)>=0);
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
            unit.RestoredInnateSkills=null;
        }
        internal static void EnsurePassives(CrownUnitState unit)
        {
            var definition=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
            var innate=definition?.SkillIds ?? Array.Empty<string>();
            if(!ReferenceEquals(unit.RestoredInnateSkills,innate))
            {
                CrownBattleMigration.RestorePassiveLoadout(unit,definition);
                unit.RestoredInnateSkills=innate;
            }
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
        // Level callbacks recompute one owned passive source without dismantling other listeners.
        internal static void LevelChanged(CrownUnitState unit)
        {
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.IsPassive!=true || string.IsNullOrEmpty(skill.LevelChangedTask))continue;
                var c=TaskApi.CreateContext<TaskContextCrownPassive>();
                try
                {
                    c.Unit=unit;c.Skill=skill;c.FillAddedLimits=true;
                    c.ApplyBlackBoardInjection(skill.PassiveBlackboard);
                    if(TaskApi.RunImmediate(skill.LevelChangedTask,c)!=ETaskRunState.Succeeded)
                        throw new InvalidOperationException("Passive level callback failed: "+skill.Id);
                }
                finally{c.CollectToPool();}
            }
        }
        internal static void DispatchPassives(TaskContextCrownBuff source)
        {
            if(source.Event is CrownCombatEventKind.ArmyJoined or CrownCombatEventKind.ArmyLeft)
            {
                var subject=source.Unit;
                if(subject==null || subject.Owner<0)return;
                EnsurePassives(subject);
                foreach(var mounted in subject.PassiveSkills)DispatchMounted(mounted,source);
                return;
            }
            foreach(var unit in source.State.Units)
            {
                bool defeatedHitTarget=source.Event==CrownCombatEventKind.DamageCompleted && source.Damage?.Target==unit;
                if(unit.Hp<=0 && !defeatedHitTarget || unit.Owner<0 || (source.Event!=CrownCombatEventKind.DeathsSettled &&
                    (source.Damage!=null?unit!=source.Damage.Actor && unit!=source.Damage.Target:source.Unit!=null?unit!=source.Unit:unit.Owner!=source.Player)))continue;
                // Serialized snapshots carry identities only; rebuild listeners lazily before the first event.
                EnsurePassives(unit);
                foreach(var mounted in unit.PassiveSkills)DispatchMounted(mounted,source);
                if(source.Event==CrownCombatEventKind.DeathsSettled && source.Deaths!=null)
                    CrownKillGrowth.Settle(unit,source);
            }
        }
        private static void DispatchMounted(TaskContextCrownPassive mount,TaskContextCrownBuff source)
        {
            if(mount.Root==null || !mount.Events.HasListeners(source.Event) || !MatchesModel(mount.Unit,mount.Skill))return;
            var previous=mount.CurrentEvent;
            mount.CurrentEvent=source;
            try { mount.Events.Dispatch(source.Event); }
            finally { mount.CurrentEvent=previous; }
        }

        internal static void DispatchIncomingHit(TaskContextCrownBuff source)
        {
            var unit=source.Target;
            if(source.Damage.ForecastSkills==null)EnsurePassives(unit);
            foreach(var mount in unit.PassiveSkills)DispatchMounted(mount,source);
            if(source.Damage.ForecastSkills==null)return;
            // A restored unit may not have mounted its listeners yet. Probe its graph in
            // description mode without installing attributes or listeners on the live unit.
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.IsPassive!=true || unit.PassiveSkills.Exists(m=>m.Skill==skill))continue;
                var probe=TaskApi.CreateContext<TaskContextCrownPassive>();
                try
                {
                    probe.Unit=unit;probe.Skill=skill;probe.Describe=true;probe.CurrentEvent=source;
                    probe.ApplyBlackBoardInjection(skill.PassiveBlackboard);
                    probe.Root=TaskApi.AttachTask(skill.PassiveTask,probe,allowCompleted:true);
                    DispatchMounted(probe,source);
                }
                finally { probe.CollectToPool(); }
            }
        }
        public static void Restore(CrownUnitState unit,int amount,string source=null)
        {
            if(unit==null || unit.Hp<=0 || !HasSpResource(unit) || amount<=0)return;
            var allowed=DataApi.GetData<CrownUnitCsvData>(unit.UnitId).AllowedSpRecoverySources;
            if(allowed.Length>0 && Array.IndexOf(allowed,source)<0)return;
            unit.Sp=(int)Math.Min(CrownBoardRules.UnitData(unit).SpMax,(long)unit.Sp+amount);
            CrownUnitChanges.Detail(unit);
        }
        // The caller owns the pooled query result. Each phase receives its own blackboard.
        public static CrownUnitFootprint CastArea(CrownSkillCsvData skill,CrownCell cell)
        {
            var summon=string.IsNullOrEmpty(skill?.SummonId)?null:DataApi.GetData<CrownSummonCsvData>(skill.SummonId);
            var unit=summon==null?null:DataApi.GetData<CrownUnitCsvData>(summon.UnitId);
            return CrownSkillAreaRules.FromRecordedCell(cell,unit?.FootprintWidth??1,unit?.FootprintHeight??1);
        }
        public static CrownCell SnapCastCell(CrownSkillCsvData skill,UnityEngine.Vector2 pointer)
        {
            var area=CastArea(skill,default);
            return CrownSkillAreaRules.SnapCell(pointer,area.Width,area.Height);
        }
        internal static TaskContextCrownSkill QueryCells(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,CrownCell cell,
            bool validateCell=true,TaskContextCrownSkill range=null,bool cacheGrid=false)
        {
            if(skill.IsPassive)throw new InvalidOperationException("Passive skills cannot query cast cells");
            var c=TaskApi.CreateContext<TaskContextCrownSkill>();
            try
            {
                c.State=state;c.Unit=unit;c.Skill=skill;c.Cell=cell;c.CheckTargetCell=validateCell;
                c.GridSource=cacheGrid?c:range;
                c.ApplyBlackBoardInjection(skill.CastCellBlackboard);
                if(TaskApi.RunImmediate(skill.CastCellTask,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Skill cell task failed: "+skill.Id);
                c.GridSource=null;
                if(skill.SkillType==ECrownSkillType.Attack)c.GridColor=DataApi.GetData<CrownAttackCsvData>(skill.AttackId).GridColor;
                return c;
            }
            catch{c.CollectToPool();throw;}
        }
        public static bool IsInstant(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
        {
            if(skill.IsPassive)return false;
            if(skill.CastMode!=ECrownSkillCastMode.Default)return true;
            var c=QueryCells(state,unit,skill,unit.Cell,false);
            try{return c.TargetType==ECrownSkillTarget.Instant;}finally{c.CollectToPool();}
        }
        internal static (int min,int max) AdjustedRange(CrownUnitState unit,CrownSkillCsvData skill,int min,int max,string modifier)
        {
            if(!string.IsNullOrEmpty(skill.AttackId))
            {
                var attack=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
                min=Math.Max(0,checked(min+attack.MinRange-attack.Definition.MinRange));
                max=Math.Max(min,checked(max+attack.MaxRange-attack.Definition.MaxRange));
            }
            return (min,Math.Max(min,checked(max+CrownHeroRules.ModifierAmount(unit,modifier))));
        }
        public static int MaximumRange(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
        {
            var c=QueryCells(state,unit,skill,unit.Cell,false);
            try{return c.MaximumRange;}finally{c.CollectToPool();}
        }
        public static string AvailabilityProblem(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill)
            =>AvailabilityProblem(state,unit,skill,out _);
        internal static string AvailabilityProblem(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,out string key)
        {
            string problem=AvailableCells(state,unit,skill,out var range,out key,cacheGrid:false);
            range?.CollectToPool();
            return problem;
        }
        internal static string AvailableCells(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,out TaskContextCrownSkill range,bool cacheGrid=true)
            =>AvailableCells(state,unit,skill,out range,out _,cacheGrid);
        private static string AvailableCells(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,
            out TaskContextCrownSkill range,out string key,bool cacheGrid=true)
        {
            range=null;key=null;
            if(unit==null || unit.Hp<=0 || skill==null || unit.Owner!=state.CurrentPlayer)return LocApi.GetLocText("CROWN_SKILL_INVALID");
            if(skill.IsPassive)return LocApi.GetLocText("CROWN_SKILL_PASSIVE_STATUS");
            if(!MatchesModel(unit,skill))return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
            if(CrownBuffRules.IsFrozen(unit))return LocApi.GetLocText("CROWN_STATUS_FROZEN_DESC");
            if(CrownSummonRules.ActionBlocked(unit) || CrownChannelRules.BlocksActions(unit) && !skill.CancelChannel)return LocApi.GetLocText("CROWN_CHANNEL_BUSY");
            if(skill.CancelChannel && unit.Channel==null)return LocApi.GetLocText("CROWN_CHANNEL_NOT_ACTIVE");
            int ownedIndex=unit.Skills.FindIndex(x=>x.Id==skill.Id);
            if(ownedIndex<0)return LocApi.GetLocText("CROWN_SKILL_UNOWNED");
            if(CrownBuffRules.SkillStatusTurns(state,unit,skill.Id)>0)return LocApi.GetLocText("CROWN_SKILL_ALREADY_ACTIVE");
            var owned=unit.Skills[ownedIndex];
            if(skill.UsesAttackAction && unit.Acted && !skill.FreeAttackActionOnSelf)return LocApi.GetLocText(key="CROWN_SKILL_ACTION_USED");
            if(unit.Sp<Cost(unit,skill))return LocApi.GetLocText(key="CROWN_SKILL_SP_LOW");
            var economy=state.Armies[unit.Owner].Economy;
            if(skill.GoldCost>0 && economy.Gold<skill.GoldCost)return LocApi.GetLocText("CROWN_SKILL_GOLD_LOW");
            if(skill.FoodCost>0 && economy.Food<skill.FoodCost)return LocApi.GetLocText("CROWN_SKILL_FOOD_LOW");
            if(owned.ReadyOwnTurn>state.Armies[unit.Owner].Info.OwnTurn)return LocApi.GetLocText(key="CROWN_SKILL_COOLING");
            if(!string.IsNullOrEmpty(skill.RequiredBuff) && !unit.Buffs.Exists(x=>x.Kind==Enum.Parse<CrownBuffKind>(skill.RequiredBuff)))return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
            TaskContextCrownSkill query=null;
            try
            {
                if(!string.IsNullOrEmpty(skill.SummonId))
                {
                    query=QueryCells(state,unit,skill,unit.Cell,false,cacheGrid:cacheGrid);
                    if(query.Problem!=null || query.Cells.Count==0)return LocApi.GetLocText("CROWN_CHANNEL_NO_SITE");
                }
                if(!string.IsNullOrEmpty(skill.CastConditionTask))
                {
                    var condition=TaskApi.CreateContext<TaskContextCrownSkill>();
                    try
                    {
                        condition.State=state;condition.Unit=unit;condition.Skill=skill;condition.Cell=unit.Cell;condition.ScanPreview=true;
                        condition.ApplyBlackBoardInjection(skill.CastConditionBlackboard);
                        if(TaskApi.RunImmediate(skill.CastConditionTask,condition)!=ETaskRunState.Succeeded)
                            return condition.Problem??LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                    }
                    finally{condition.CollectToPool();}
                }
                query??=QueryCells(state,unit,skill,unit.Cell,false,cacheGrid:cacheGrid);
                if(query.Problem!=null)return query.Problem;
                range=query;query=null;
                return null;
            }
            finally{query?.CollectToPool();}
        }
        public static string Error(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,CrownUnitState target,CrownCell cell)
            =>Error(state,unit,skill,target,cell,out _);
        internal static string Error(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,CrownUnitState target,CrownCell cell,out string key)
        {
            string problem=AvailableCells(state,unit,skill,out var range,out key);if(problem!=null)return problem;
            try
            {
                ResolveCastMode(unit,skill,ref target,ref cell);
                var c=QueryCells(state,unit,skill,cell,range:range);
                try{string error=TargetError(c,target);key=c.ProblemKey;return error;}finally{c.CollectToPool();}
            }
            finally{range.CollectToPool();}
        }
        private static void ResolveCastMode(CrownUnitState caster,CrownSkillCsvData skill,ref CrownUnitState target,ref CrownCell cell)
        {
            if(skill.CastMode==ECrownSkillCastMode.Default)return;
            cell=caster.Cell;
            target=skill.CastMode==ECrownSkillCastMode.Self?caster:null;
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
                ApplyTargetInputs(c,skill.PreviewTargetBlackboard);
                if(TaskApi.RunImmediate(skill.PreviewTargetTask,c)!=ETaskRunState.Succeeded && c.Problem==null)
                    c.Problem=LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                return c;
            }
            catch{c.CollectToPool();throw;}
        }
        private static string TargetProblem(TaskContextCrownSkill c,CrownUnitState target,CrownCell cell)
        {
            if(c.Problem!=null)return c.Problem;
            if(c.Unit.Acted && c.Skill.FreeAttackActionOnSelf && c.Unit!=target)return LocApi.GetLocText(c.ProblemKey="CROWN_SKILL_ACTION_USED");
            if(c.Skill.CastMode!=ECrownSkillCastMode.Default || c.TargetType==ECrownSkillTarget.Instant)return null;
            if(c.TargetType is ECrownSkillTarget.Enemy or ECrownSkillTarget.Friendly)
            {
                if(!c.MatchesTargetUnit(target) || !CrownBoardRules.Footprint(target).Contains(cell))return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                if(c.TargetType==ECrownSkillTarget.Friendly?!CrownTeamRules.SameTeam(c.State,c.Unit.Owner,target.Owner):!CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))
                    return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                if(c.OwnerOnly && target.Owner!=c.Unit.Owner || c.WoundedOnly && target.Hp>=CrownBoardRules.UnitData(target).Hp &&
                    !(c.Skill.SkillType==ECrownSkillType.Heal && CrownBuffRules.IsBurning(target)))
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
            if(c.Skill.SkillType==ECrownSkillType.Heal)
                return CrownHealingRules.Error(c.State,c.Unit,c.Unit.Cell,target,c.Skill.AttackId,true,
                    c.Skill.ChannelHealing || c.GetBlackBoardLongValue("AllowFullHealing")!=0);
            var payload=new CrownAttackProfile(CrownBoardRules.UnitData(c.Unit),c.Skill.AttackId);
            if(!CrownAttackRules.Available(c.State,c.Unit,payload.MinRange,requestedId:c.Skill.AttackId,scatter:attack.Scatter,allowSkill:true).HasValue)
                return LocApi.GetLocText(attack.Reload && CrownBuffRules.CannotAttack(c.State,c.Unit)?"CROWN_TEXT_0169":"CROWN_SKILL_INVALID");
            if(!attack.Scatter)
            {
                string problem=CrownBoardRules.UnitData(c.Unit).Strikes<=0?"CROWN_TEXT_0164":CrownCombatRules.AttackTargetProblem(c.State,c.Unit,target);
                return problem==null?null:LocApi.GetLocText(problem);
            }
            bool enemy=false;
            foreach(var areaCell in c.HintCells)
            {
                var victim=CrownBoardRules.UnitAt(c.State,areaCell);
                if(victim!=null && victim.Hp>0 && CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,victim.Owner))enemy=true;
            }
            return c.TargetType==ECrownSkillTarget.Cell || enemy?null:LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
        }
        internal readonly struct CastTarget
        {
            internal readonly ECrownSkillTarget TargetType;
            internal readonly CrownCell Cell;
            internal readonly CrownUnitState Target;
            internal readonly CrownUnitFootprint? AimArea;
            internal readonly IReadOnlyList<CrownCell> HintCells;

            internal CastTarget(TaskContextCrownSkill query,CrownUnitState target,bool retain)
            {
                TargetType=query.TargetType;
                Cell=TargetType==ECrownSkillTarget.Instant?query.Unit.Cell:query.Cell;
                Target=query.Skill.CastMode!=ECrownSkillCastMode.Default?target:
                    TargetType==ECrownSkillTarget.Instant?null:TargetType==ECrownSkillTarget.Cell?CrownBoardRules.UnitAt(query.State,Cell):target;
                AimArea=query.AimArea;
                HintCells=retain?query.HintCells.ToArray():query.HintCells;
            }
        }
        internal static string TargetError(TaskContextCrownSkill query,CrownUnitState target)
        {
            string error=TargetProblem(query,target,query.Cell);
            if(error!=null || string.IsNullOrEmpty(query.Skill.PreviewTargetTask))return error;
            var preview=PreviewTargets(query.State,query.Unit,query.Skill,target,query.Cell);
            try{query.ProblemKey=preview.ProblemKey;return preview.Problem;}finally{preview.CollectToPool();}
        }

        public static string Execute(CrownBattleState state,CrownAction action)
            =>Execute(state,action,null,out _);
        internal static string Execute(CrownBattleState state,CrownAction action,CastTarget? supplied,out string failureKey)
        {
            failureKey=null;
            using var profile=executeMarker.Auto();
            var unit=state.Units.Find(x=>x.Id==action.Unit);var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            var target=state.Units.Find(x=>x.Id==action.Target);
            int relocationRange=CrownSkillRelocationRules.Range(skill);
            TaskContextCrownSkill query=null;
            if(!supplied.HasValue)
            {
                string error=AvailableCells(state,unit,skill,out var range,out failureKey);if(error!=null)return error;
                try
                {
                    ResolveCastMode(unit,skill,ref target,ref action.Destination);
                    if(CrownSkillTossRules.Enabled(skill) && CrownBoardRules.UnitAt(state,action.Destination)!=target)return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                    if(relocationRange>0 && !CrownSkillRelocationRules.IsDestination(state,unit,target,action.Destination,relocationRange,skill))
                        return LocApi.GetLocText("CROWN_SKILL_RELOCATION_INVALID");
                    query=QueryCells(state,unit,skill,relocationRange>0?target.Cell:action.Destination,range:range);
                }
                finally{range.CollectToPool();}
            }
            try
            {
                if(query!=null)
                {
                    string error=TargetError(query,target);if(error!=null){failureKey=query.ProblemKey;return error;}
                }
                var selected=supplied??new CastTarget(query,target,false);
                // Only explicitly shared CSV inputs recur across stages, never runtime writes.
                var selection=TaskApi.CreateContext<TaskContextCrownSkill>();
                bool facingBefore=unit.FacingLeft,committed=false;
                try
                {
                    var footprint=CrownBoardRules.Footprint(unit);
                    if(selected.TargetType!=ECrownSkillTarget.Instant && (selected.Cell.X<footprint.Anchor.X || selected.Cell.X>footprint.Right))
                        CrownBoardRules.FaceHorizontally(unit,selected.Cell.X-footprint.Center.x);
                    selection.State=state;selection.Unit=unit;selection.Target=selected.Target;selection.Cell=selected.Cell;selection.Skill=skill;selection.FacingLeft=unit.FacingLeft;
                    selection.HintCells.AddRange(selected.HintCells);
                    if(skill.SkillType!=ECrownSkillType.Other && !string.IsNullOrEmpty(skill.TargetTask))
                    {
                        ApplyTargetInputs(selection,skill.TargetBlackboard);
                        if(TaskApi.RunImmediate(skill.TargetTask,selection)!=ETaskRunState.Succeeded)return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                    }
                    else if(skill.SkillType!=ECrownSkillType.Other)
                    {
                        if(target==null && skill.CastMode!=ECrownSkillCastMode.SelfCell)return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                        selection.TargetCells.Add(target?.Cell??selected.Cell);
                    }
                    var context=TaskApi.CreateContext<TaskContextCrownSkill>();
                    try
                    {
                        context.State=state;context.Unit=unit;context.Target=selected.Target;context.Cell=selected.Cell;context.Skill=skill;
                        if(relocationRange>0)context.RelocationCell=action.Destination;
                        context.ChainSpec=selection.ChainSpec;context.ChainSteps.AddRange(selection.ChainSteps);
                        context.TargetCells.AddRange(selection.TargetCells);context.PoseSteps.AddRange(selection.PoseSteps);
                        context.Recovery=selection.Recovery;context.FacingLeft=selection.FacingLeft;context.ApplyBlackBoardInjection(skill.EffectBlackboard);
                        string impact=skill.EffectBlackboard.GetString("ImpactAttackId");
                        if(impact==CrownAttackCsvData.OwnMeleeDamageSource)
                            context.SetBlackBoardObjectValue("ImpactAttackId",CrownAttackProfile.ResolveAttackId(CrownBoardRules.UnitData(unit),impact));
                        if(!string.IsNullOrEmpty(skill.SummonId))context.SetBlackBoardObjectValue("SummonId",skill.SummonId);
                        if(!string.IsNullOrEmpty(skill.RequiredBuff))context.SetBlackBoardLongValue("RequiredBuff",(int)Enum.Parse<CrownBuffKind>(skill.RequiredBuff));
                        context.CombatEvents=TaskApi.CreateContext<TaskContextCrownBuff>();
                        context.CombatEvents.State=state;context.CombatEvents.Unit=unit;context.CombatEvents.Player=unit.Owner;
                        context.CombatEvents.AttackId=skill.AttackId;context.CombatEvents.SkillId=skill.Id;
                        context.CombatEvents.SourceId="skill:"+skill.Id;context.CombatEvents.SourceName=skill.DisplayName;
                        var previousChannel=unit.Channel;
                        bool interrupts=previousChannel?.Policy.InterruptOnAction==true && !skill.CancelChannel;
                        int interruptionEvent=state.Events.Count;
                        int interruptionLog=state.PendingLog?.Entries.Count??-1;
                        if(interrupts)CrownChannelRules.Cancel(state,unit,"skill");
                        CrownBuffRules.Dispatch(state,CrownCombatEventKind.SkillStarted,unit,target:selected.Target,skillId:skill.Id);
                        context.EffectEventStart=state.Events.Count;
                        if(TaskApi.RunImmediate(skill.EffectTask,context)!=ETaskRunState.Succeeded || !context.Resolved)
                        {
                            if(interrupts)
                            {
                                previousChannel.Policy.Restore(state,unit,previousChannel);
                                state.Events.RemoveAt(interruptionEvent);
                                if(interruptionLog>=0)state.PendingLog.Entries.RemoveAt(interruptionLog);
                            }
                            return LocApi.GetLocText("CROWN_SKILL_NO_EFFECT");
                        }
                        bool individualFreeze=context.EffectEventStart<state.Events.Count && state.Events[context.EffectEventStart].SpellEffect==ECrownSpellEffect.Frostfall;
                        for(int i=context.EffectEventStart;!individualFreeze && i<state.Events.Count;i++)
                        {
                            var hit=state.Events[i];
                            if(hit.Actor!=unit.Id || hit.AttackId!=skill.AttackId || hit.HitType!=CrownHitType.FrostHeavy ||
                                !CrownPresentation.IsDamage(hit) || hit.HpAfter<=0)continue;
                            var victim=state.Units.Find(candidate=>candidate.Id==hit.Target);
                            if(victim==null || !CrownTeamRules.IsEnemy(state,unit.Owner,victim.Owner))continue;
                            var frozen=victim.Buffs.Find(buff=>buff.Kind==CrownBuffKind.Frozen);
                            if(frozen.ExpiresOnOwnTurn>0)CrownBattleLog.CaptureFrozenHit(state,i,frozen.ExpiresOnOwnTurn);
                        }
                        CrownPresentation.SealSpellBeats(state.Events,context.EffectEventStart);
                        if(selected.AimArea.HasValue)
                        {
                            var area=selected.AimArea.Value;
                            for(int i=context.EffectEventStart;i<state.Events.Count;i++)
                            {
                                var entry=state.Events[i];
                                if(entry.Actor!=unit.Id || entry.AttackId!=skill.AttackId)continue;
                                entry.AimArea=new UnityEngine.RectInt(area.Anchor.X,area.Top,area.Width,area.Height);
                                state.Events[i]=entry;
                            }
                        }
                        if(skill.GoldCost>0 || skill.FoodCost>0)
                        {
                            var economy=state.Armies[unit.Owner].Economy;
                            economy.Gold-=skill.GoldCost;
                            economy.Food-=skill.FoodCost;
                            CrownResourceRules.Changed(state);
                        }
                        unit.Sp-=Cost(unit,skill);int index=unit.Skills.FindIndex(x=>x.Id==skill.Id);var owned=unit.Skills[index];
                        owned.ReadyOwnTurn=checked(state.Armies[unit.Owner].Info.OwnTurn+skill.Cooldown);SetCooldown(unit,index,owned);
                        bool deferred=unit.Channel?.Policy.DeferAttackCost==true && unit.Channel.SkillId==skill.Id;
                        if(skill.UsesAttackAction && !deferred && !(skill.FreeAttackActionOnSelf && selected.Target==unit))unit.Acted=true;
                        CrownBuffRules.Dispatch(state,CrownCombatEventKind.SkillCompleted,unit,target:selected.Target,skillId:skill.Id,deaths:state.PendingAttackDeaths);
                        if(unit.Hp>0 && selected.Target!=null && context.GetBlackBoardLongValue("RefreshActionOnKill")!=0)
                            foreach(var death in state.PendingAttackDeaths)
                                if(death.TargetId==selected.Target.Id && death.IsEnemyKillBy(state,unit))
                                {
                                    CrownSkillRecovery.RefreshAction(unit);
                                    break;
                                }
                        committed=true;
                        return null;
                    }
                    finally{context.CollectToPool();}
                }
                finally
                {
                    if(!committed)unit.FacingLeft=facingBefore;
                    selection.CollectToPool();
                }
            }
            finally{query?.CollectToPool();CrownCombatRules.CollectDead(state);}
        }
        private static CrownAiUnitTacticsData UnitTactics(CrownBattleState state,CrownUnitState unit)
            =>(state.PointScenario?.TacticsFor(unit.Owner) ?? CrownSetupRules.Role(state.Armies[unit.Owner].Info.RoleId)?.Tactics)?.Unit(unit.UnitId);

        private static bool GeneralCandidate(CrownSkillCsvData skill,CrownAiUnitTacticsData row)
            =>!skill.IsPassive && skill.Id!=row?.StandoffSkill && row?.ChainSkillWeights?.ContainsKey(skill.Id)!=true;

        internal static CrownSkillCsvData FindPolicy(CrownUnitState unit,ECrownSkillAiPolicy policy)
        {
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill?.AiPolicy==policy)return skill;
            }
            return null;
        }

        internal static CrownAction? AiAction(CrownBattleState state,CrownUnitState unit)
        {
            var tactics=UnitTactics(state,unit);
            if(tactics?.StandoffSkill!=null)
            {
                var shot=PlanBombardment(state,unit,DataApi.GetData<CrownSkillCsvData>(tactics.StandoffSkill));
                if(shot.HasValue)return shot;
            }
            if(tactics?.ChainSkillWeights!=null)
            {
                var chain=PlanChainSpell(state,unit,tactics.ChainSkillWeights);
                if(chain.HasValue)return chain;
            }
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(!GeneralCandidate(skill,tactics) || AvailableCells(state,unit,skill,out var candidates)!=null)continue;
                try
                {
                    int relocationRange=CrownSkillRelocationRules.Range(skill);
                    if(skill.CastMode!=ECrownSkillCastMode.Default || candidates.TargetType==ECrownSkillTarget.Instant)
                    {
                        var self=skill.CastMode==ECrownSkillCastMode.Self?unit:null;
                        var aimed=QueryCells(state,unit,skill,unit.Cell,range:candidates);
                        try{if(TargetError(aimed,self)!=null)continue;}finally{aimed.CollectToPool();}
                        if(string.IsNullOrEmpty(skill.RequiredBuff) && (skill.SkillType!=ECrownSkillType.Other || unit.Acted ||
                            !state.Units.Exists(target=>CrownCombatRules.AttackProblem(state,unit,unit.Cell,target,null,out _)==null)))continue;
                        return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,
                            Target=self?.Id??-1,Destination=unit.Cell};
                    }
                    foreach(var cell in candidates.Cells)
                    {
                        if(candidates.FilterAiCells && !candidates.AiCells.Contains(cell))continue;
                        var target=CrownBoardRules.UnitAt(state,cell);
                        if(skill.ChannelHealing && target!=null && target.Hp>=CrownBoardRules.UnitData(target).Hp)continue;
                        var area=QueryCells(state,unit,skill,cell,range:candidates);
                        try
                        {
                            if(candidates.TargetType==ECrownSkillTarget.Cell && !string.IsNullOrEmpty(skill.AttackId) &&
                                DataApi.GetData<CrownAttackCsvData>(skill.AttackId)?.Scatter==true)
                            {
                                bool enemyInArea=false;
                                foreach(var areaCell in area.HintCells)
                                {
                                    var victim=CrownBoardRules.UnitAt(state,areaCell);
                                    if(victim==null || victim.Hp<=0 || !CrownTeamRules.IsEnemy(state,unit.Owner,victim.Owner))continue;
                                    enemyInArea=true;break;
                                }
                                if(!enemyInArea)continue;
                            }
                            if(TargetError(area,target)!=null)continue;
                            if(skill.AiPolicy==ECrownSkillAiPolicy.Charge && !ChargeLandingAllowed(area))continue;
                        }
                        finally{area.CollectToPool();}
                        if(skill.SkillType==ECrownSkillType.Heal && target!=null &&
                            candidates.GetBlackBoardLongValue("AllowFullHealing")!=0 &&
                            !HasWoundedHealingTarget(state,unit,skill,target,cell))continue;
                        if(target!=null && target.Sp==0 && skill.EffectBlackboard?.GetLong("DrainSp")>0)continue;
                        var destination=cell;
                        if(relocationRange>0)
                        {
                            var placement=CrownSkillRelocationRules.AiHealingDestination(state,unit,target,skill,relocationRange);
                            if(!placement.HasValue)continue;
                            destination=placement.Value;
                        }
                        return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Target=target?.Id??-1,Destination=destination};
                    }
                }
                finally{candidates.CollectToPool();}
            }
            return null;
        }

        private static bool HasWoundedHealingTarget(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,
            CrownUnitState target,CrownCell cell)
        {
            if(target.Hp<CrownBoardRules.UnitData(target).Hp)return true;
            var preview=PreviewTargets(state,unit,skill,target,cell);
            try
            {
                foreach(var step in preview.ChainSteps)
                {
                    var recipient=state.Units.Find(candidate=>candidate.Id==step.TargetId);
                    if(recipient!=null && recipient.Hp<CrownBoardRules.UnitData(recipient).Hp)return true;
                }
                return false;
            }
            finally{preview.CollectToPool();}
        }
    }
}
