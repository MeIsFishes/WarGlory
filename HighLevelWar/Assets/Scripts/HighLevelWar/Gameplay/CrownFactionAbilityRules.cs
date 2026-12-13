using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownFactionAbilityRules
    {
        public static string TerrainState(CrownArmyState army)=>TerrainSource(army).TerrainState;

        internal static CrownFactionSkillState TerrainSource(CrownArmyState army)
        {
            var skills=army.Progression.GlobalSkills;
            for(int i=skills.Count-1;i>=0;i--)
                if(!string.IsNullOrEmpty(skills[i].TerrainState))return skills[i];
            return default;
        }

        internal static bool SuppressesSettlementIncome(CrownArmyState army)
        {
            foreach(var skill in army.Progression.GlobalSkills)
                if(skill.SuppressesIncome && army.Info.OwnTurn<skill.EndsOwnTurn)return true;
            return false;
        }

        public static CrownFactionSkillState Status(CrownArmyState army,string id)
        {
            foreach(var skill in army.Progression.GlobalSkills)
                if(skill.Id==id)return skill;
            return default;
        }

        public static string Problem(CrownArmyState army,string id)
        {
            if(string.IsNullOrEmpty(id) || Array.IndexOf(CrownFactionCsvData.Get(army.Info.Faction).GlobalSkillIds,id)<0)
                return LocApi.GetLocText("CROWN_FACTION_ABILITY_UNAVAILABLE");
            var status=Status(army,id);
            if(status.EndsOwnTurn>0)return LocApi.GetLocText("CROWN_FACTION_ABILITY_ACTIVE");
            int remaining=status.ReadyOwnTurn-army.Info.OwnTurn;
            return remaining>0?LocApi.GetLocText("CROWN_FACTION_ABILITY_COOLDOWN",remaining):null;
        }

        // Only a cell under consideration is needed for map-wide ground targeting.
        public static ECrownSkillTarget QueryCells(CrownBattleState state,int player,CrownFactionSkillCsvData skill,
            List<CrownCell> cells,CrownCell? aim=null)
        {
            cells.Clear();
            var query=TaskApi.CreateContext<TaskContextCrownFactionCells>();
            try
            {
                query.State=state;query.Player=player;query.Cells=cells;query.Aim=aim;
                query.ApplyBlackBoardInjection(skill.CastCellBlackboard);
                if(TaskApi.RunImmediate(skill.CastCellTask,query)!=ETaskRunState.Succeeded || !query.TargetType.HasValue)
                    throw new InvalidOperationException("Invalid global skill query: "+skill.Id);
                return query.TargetType.Value;
            }
            finally {query.CollectToPool();}
        }

        internal static string Cast(CrownBattleState state,CrownAction action)
        {
            int player=action.Player;
            var army=state.Armies[player];
            string problem=Problem(army,action.SkillId);
            if(problem!=null)return problem;
            var skill=DataApi.GetData<CrownFactionSkillCsvData>(action.SkillId);
            var cast=new CrownFactionSkillState{Id=skill.Id,TargetId=-1,
                EndsOwnTurn=skill.Duration==0?0:checked(army.Info.OwnTurn+skill.Duration),
                ReadyOwnTurn=checked(army.Info.OwnTurn+skill.Cooldown)};
            var cells=SimplePool<List<CrownCell>>.Alloc();
            try
            {
                cast.TargetType=QueryCells(state,player,skill,cells,action.Destination);
                if(cast.TargetType!=ECrownSkillTarget.Instant)
                {
                    if(!cells.Contains(action.Destination))return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                    cast.Cell=action.Destination;
                    if(cast.TargetType!=ECrownSkillTarget.Cell)
                    {
                        var target=CrownBoardRules.UnitAt(state,cast.Cell);
                        if(target==null || target.Id!=action.Target)return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
                        cast.TargetId=target.Id;
                    }
                }
            }
            finally {cells.CollectToPool();}

            var slots=army.Progression.GlobalSkills;
            slots.Add(cast);
            int index=slots.Count-1;
            try {Run(state,player,index,skill.EffectTask,skill.EffectBlackboard);}
            catch {slots.RemoveAt(index);throw;}
            if(skill.Cooldown==0)slots.RemoveAt(index);
            CrownResourceRules.Changed(state);
            return null;
        }

        internal static void OwnTurnStarted(CrownBattleState state,int player)
        {
            var army=state.Armies[player];
            var slots=army.Progression.GlobalSkills;
            for(int i=slots.Count-1;i>=0;i--)
            {
                var cast=slots[i];
                if(cast.EndsOwnTurn>army.Info.OwnTurn)continue;
                if(cast.EndsOwnTurn>0)
                {
                    var skill=DataApi.GetData<CrownFactionSkillCsvData>(cast.Id);
                    Run(state,player,i,skill.EndTask,skill.EndBlackboard);
                    slots[i]=new CrownFactionSkillState{Id=cast.Id,ReadyOwnTurn=cast.ReadyOwnTurn};
                    CrownResourceRules.Changed(state);
                }
                if(cast.ReadyOwnTurn<=army.Info.OwnTurn)slots.RemoveAt(i);
            }
        }

        internal static void Validate(CrownFactionCsvData faction)
        {
            foreach(string id in faction.GlobalSkillIds)
            {
                var skill=DataApi.GetData<CrownFactionSkillCsvData>(id)
                    ??throw new InvalidOperationException("Unknown global skill: "+faction.Id+"/"+id);
                ValidateTask(skill.CastCellTask,typeof(TaskContextCrownFactionCells));
                if(skill.CastCellTask=="CrownFactionCastCells")
                {
                    long mode=skill.CastCellBlackboard.GetLong("TargetType",-1);
                    if(mode<0 || mode>int.MaxValue || !Enum.IsDefined(typeof(ECrownSkillTarget),(int)mode))
                        throw new InvalidOperationException("Invalid global target type: "+id);
                }
                ValidateTask(skill.EffectTask,typeof(TaskContextCrownFactionAbility));
                if(!string.IsNullOrEmpty(skill.CastSoundTask))ValidateTask(skill.CastSoundTask,typeof(TaskContextCrownAnimationEvent));
                if(skill.Duration>0)ValidateTask(skill.EndTask,typeof(TaskContextCrownFactionAbility));
            }
        }

        private static void ValidateTask(string key,Type context)
        {
            string error=TaskApi.ValidateImmediateDefinition(key,context);
            if(error!=null)throw new InvalidOperationException(key+": "+error);
        }

        private static void Run(CrownBattleState state,int player,int index,string key,TaskBlackboardInjection parameters)
        {
            var context=TaskApi.CreateContext<TaskContextCrownFactionAbility>();
            try
            {
                context.State=state;context.Player=player;context.Index=index;
                context.ApplyBlackBoardInjection(parameters);
                if(TaskApi.RunImmediate(key,context)!=ETaskRunState.Succeeded)
                    throw new InvalidOperationException("Faction ability graph failed: "+key);
            }
            finally {context.CollectToPool();}
        }
    }

    public sealed class TaskContextCrownFactionCells : TaskContextBase
    {
        internal CrownBattleState State;
        internal int Player;
        internal CrownCell? Aim;
        internal List<CrownCell> Cells;
        internal ECrownSkillTarget? TargetType;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect(){State=null;Player=-1;Aim=null;Cells=null;TargetType=null;}
    }

    [TaskComment("全局技能只读选格，按阵营关系筛选存活单位或检查落点")]
    public sealed class TaskOnceCrownFactionCells : TaskOnceBase
    {
        private ECrownSkillTarget targetType;
        public enum EField { TargetType }
        protected override void RegisterFields()
            =>RegisterField(EField.TargetType,targetType,(f,c)=>targetType=ReadEnum<ECrownSkillTarget>(f,c));
        protected override EOnceState OnExecute()
        {
            var query=(TaskContextCrownFactionCells)TaskContext;
            query.TargetType=targetType;
            if(targetType==ECrownSkillTarget.Instant)return EOnceState.Succeeded;
            var map=CrownBoardRules.Map(query.State);
            if(targetType==ECrownSkillTarget.Cell)
            {
                if(query.Aim is CrownCell cell && map.InBounds(cell))query.Cells.Add(cell);
                return EOnceState.Succeeded;
            }
            if(targetType!=ECrownSkillTarget.Enemy && targetType!=ECrownSkillTarget.Friendly)return EOnceState.Failed;
            foreach(var unit in query.State.Units)
            {
                if(unit.Hp<=0)continue;
                if(targetType==ECrownSkillTarget.Enemy?!CrownTeamRules.IsEnemy(query.State,query.Player,unit.Owner)
                    :!CrownTeamRules.SameTeam(query.State,query.Player,unit.Owner))continue;
                var area=CrownBoardRules.Footprint(unit);
                for(int i=0;i<area.Width*area.Height;i++)
                {
                    var point=area.CellAt(i);
                    if(map.InBounds(point))query.Cells.Add(point);
                }
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>targetType=default;
    }

    public sealed class TaskContextCrownFactionAbility : TaskContextBase
    {
        internal CrownBattleState State;
        internal int Player,Index;
        internal CrownFactionSkillState Cast
        {
            get=>State.Armies[Player].Progression.GlobalSkills[Index];
            set=>State.Armies[Player].Progression.GlobalSkills[Index]=value;
        }
        public enum EField { Player,TargetId,CellX,CellY }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields()
        {
            var cast=State==null?default:Cast;
            RegisterInt(EField.Player,Player);
            RegisterInt(EField.TargetId,cast.TargetId);
            RegisterInt(EField.CellX,cast.Cell.X);
            RegisterInt(EField.CellY,cast.Cell.Y);
        }
        protected override void OnContextCollect(){State=null;Player=Index=-1;}
    }

    [TaskComment("切换玩家的模型条件状态并刷新己方存活单位；选用保留已损生命的投影")]
    public sealed class TaskOnceCrownFactionModelState : TaskOnceBase
    {
        private string stateKey;
        protected override void OnTaskCollect()=>stateKey=null;
        public enum EField { StateKey }
        protected override void RegisterFields()
            =>RegisterField(EField.StateKey,stateKey,(field,context)=>stateKey=ReadString(field,context));
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownFactionAbility)TaskContext;
            var state=context.State;
            var progression=state.Armies[context.Player].Progression;
            var cast=context.Cast;
            if(cast.EndsOwnTurn==0 && !string.IsNullOrWhiteSpace(stateKey))
                throw new InvalidOperationException("A global form requires a duration: "+cast.Id);
            var updates=SimplePool<List<(CrownUnitState Unit,int HitPoints,int MaxHitPoints)>>.Alloc();
            try
            {
                foreach(var unit in state.Units)
                    if(unit.Owner==context.Player && unit.Hp>0)
                        updates.Add((unit,unit.Hp,CrownBoardRules.UnitData(unit).Hp));
                cast.ModelState=string.IsNullOrWhiteSpace(stateKey)?null:stateKey;
                context.Cast=cast;
                progression.AttributeCache?.Clear();
                foreach(var entry in updates)
                {
                    var unit=entry.Unit;
                    unit.AttributesReady=false;
                    var stats=CrownBoardRules.UnitData(unit);
                    unit.Hp=(int)Math.Clamp((long)entry.HitPoints+stats.Hp-entry.MaxHitPoints,1L,stats.Hp);
                    CrownUnitChanges.Detail(unit);
                }
            }
            finally {updates.CollectToPool();}
            CrownFormationRules.Refresh(state);
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("切换施放玩家的阵营地形变体，空键解除本技能的地形效果")]
    public sealed class TaskOnceCrownFactionTerrain : TaskOnceBase
    {
        private string stateKey;
        private bool lockOrders;
        public enum EField { StateKey,LockUnitOrdersDuringTransition }
        protected override void RegisterFields()
        {
            RegisterField(EField.StateKey,stateKey,(field,context)=>stateKey=ReadString(field,context));
            RegisterField(EField.LockUnitOrdersDuringTransition,lockOrders,(field,context)=>lockOrders=ReadBool(field,context));
        }
        protected override void OnTaskCollect(){stateKey=null;lockOrders=false;}
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownFactionAbility)TaskContext;
            var cast=context.Cast;
            if(!string.IsNullOrEmpty(stateKey))
            {
                if(cast.EndsOwnTurn==0)throw new InvalidOperationException("Terrain variant requires a duration: "+cast.Id);
                CrownFactionCsvData.Get(context.State.Armies[context.Player].Info.Faction).TerrainDocument.TerrainTint(stateKey);
            }
            cast.TerrainState=stateKey;
            cast.LockUnitOrdersDuringTransition=lockOrders;
            context.Cast=cast;
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("设置玩家据点产出抑制状态；预算预览和实际产出共用")]
    public sealed class TaskOnceCrownFactionSettlementIncome : TaskOnceBase
    {
        private bool suppressed;
        protected override void OnTaskCollect()=>suppressed=false;
        public enum EField { Suppressed }
        protected override void RegisterFields()
            =>RegisterField(EField.Suppressed,suppressed,(field,context)=>suppressed=ReadBool(field,context));
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownFactionAbility)TaskContext;
            var cast=context.Cast;
            if(suppressed && cast.EndsOwnTurn==0)
                throw new InvalidOperationException("Income suppression requires a duration: "+cast.Id);
            cast.SuppressesIncome=suppressed;
            context.Cast=cast;
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("复用战斗疲劳规则，对指定目标或无目标施放时的己方全军施加疲劳")]
    public sealed class TaskOnceCrownFactionFatigue : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownFactionAbility)TaskContext;
            bool bypassImmunity=context.GetBlackBoardLongValue("BypassFatigueImmunity")!=0;
            var cast=context.Cast;
            var occupant=cast.TargetType==ECrownSkillTarget.Cell?CrownBoardRules.UnitAt(context.State,cast.Cell):null;
            foreach(var unit in context.State.Units)
            {
                if(unit.Hp<=0)continue;
                bool affected=cast.TargetType==ECrownSkillTarget.Instant?unit.Owner==context.Player:
                    cast.TargetType==ECrownSkillTarget.Cell?unit==occupant:unit.Id==cast.TargetId;
                if(affected)CrownBuffRules.ApplyFatigue(unit,bypassImmunity);
            }
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("从己方单位撤销配置中列出的属性来源和同名状态")]
    public sealed class TaskOnceCrownFactionCleanUnitSources : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownFactionAbility)TaskContext;
            var ids=CrownTaskInputs.Text(context,"CleanupSourceIds").Split('|',StringSplitOptions.RemoveEmptyEntries);
            foreach(var unit in context.State.Units)
            {
                if(unit.Owner!=context.Player || unit.Hp<=0)continue;
                foreach(string id in ids)
                {
                    int removed=unit.Buffs.RemoveAll(buff=>buff.SourceId==id);
                    if(removed==0 && !unit.AttributeSources.Exists(source=>source.Id==id))continue;
                    CrownAttributeRules.RemoveTemporary(unit,id);
                    CrownUnitChanges.Detail(unit);
                }
            }
            return EOnceState.Succeeded;
        }
    }
}

