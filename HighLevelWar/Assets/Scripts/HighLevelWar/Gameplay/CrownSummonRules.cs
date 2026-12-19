using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownSummonEventSnapshot
    {
        public int Id,Owner,Hp,Shield,Sp,HeroLevel;
        public bool FacingLeft,Acted;
        public string UnitId;
        public CrownCell Cell;
        public CrownSummonState Summon;
        [NonSerialized] public CrownUnitStats Stats,SeparatedOwner;
        public CrownCell Departure;
        public int OwnerShield;
        public bool IsCompanionRelease=>SeparatedOwner!=null && Summon!=null;
        public bool IsWolfRelease=>IsCompanionRelease;

        public static CrownSummonEventSnapshot Capture(CrownUnitState unit)
        {
            var stats=new CrownUnitStats();stats.CopyFrom(CrownBoardRules.UnitData(unit));
            return new CrownSummonEventSnapshot{Id=unit.Id,Owner=unit.Owner,Hp=unit.Hp,Shield=unit.Shield,Sp=unit.Sp,
                UnitId=unit.UnitId,HeroLevel=unit.HeroLevel,Acted=unit.Acted,Cell=unit.Cell,FacingLeft=unit.FacingLeft,
                Summon=unit.Summon?.Copy(),Stats=stats};
        }
    }

    public static class CrownSummonRules
    {
        public static bool Controlled(CrownUnitState unit)=>unit?.Summon!=null &&
            DataApi.GetData<CrownSummonCsvData>(unit.Summon.DefinitionId)?.ControlMode==CrownSummonControlMode.Controlled;
        public static bool ActionBlocked(CrownUnitState unit)=>unit?.Summon!=null && !Controlled(unit);
        public static string PlacementProblem(CrownBattleState state,CrownUnitState caster,string summonId,CrownCell cell)
        {
            var definition=DataApi.GetData<CrownSummonCsvData>(summonId);
            if(state==null || caster==null || definition==null ||
                definition.ConstructionTurns>0 && (caster.Channel!=null || caster.Summon!=null || caster.Acted))
                return LocApi.GetLocText("CROWN_CHANNEL_INVALID_SITE");
            var unit=DataApi.GetData<CrownUnitCsvData>(definition.UnitId);
            if(unit==null)
                return LocApi.GetLocText("CROWN_CHANNEL_INVALID_SITE");
            var footprint=CrownSkillAreaRules.FromRecordedCell(cell,unit.FootprintWidth,unit.FootprintHeight);
            if(CrownMythicRitualRules.BlocksEntry(state,caster.Owner,footprint))return LocApi.GetLocText(CrownMythicRitualRules.NoEntryKey);
            return CanPlaceUnit(state,caster.Owner,unit,footprint,allowedTerrains:definition.AllowedTerrains)
                ?null:LocApi.GetLocText("CROWN_SUMMON_NO_SPACE");
        }
        internal static bool CanPlaceUnit(CrownBattleState state,int viewer,ICrownUnitStats unit,
            CrownUnitFootprint footprint,CrownUnitState moving=null,CrownTerrain[] allowedTerrains=null)
        {
            var map=CrownBoardRules.Map(state);
            if(!footprint.InBounds(map) || CrownBoardRules.FootprintCost(state,unit,footprint.Anchor)<0)return false;
            for(int i=0;i<footprint.Width*footprint.Height;i++)
            {
                var cell=footprint.CellAt(i);
                if(CrownBoardRules.BuildingAt(state,cell)!=null ||
                    allowedTerrains is { Length: >0 } && Array.IndexOf(allowedTerrains,map.BaseTerrain(cell))<0)
                    return false;
            }
            foreach(var other in state.Units)
                if(other!=moving && other.Hp>0 && footprint.Overlaps(CrownBoardRules.Footprint(other)))return false;
            return true;
        }
        public static bool HasPlacement(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill)
        {
            var query=CrownSkillRules.QueryCells(state,caster,skill,caster.Cell,false);
            try{return query.Problem==null && query.Cells.Count>0;}finally{query.CollectToPool();}
        }
        internal static CrownUnitState Create(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,
            CrownSummonCsvData definition,CrownCell cell)
        {
            var query=CrownSkillRules.QueryCells(state,caster,skill,cell);
            try{if(query.Problem!=null || !query.Cells.Contains(cell))return null;}finally{query.CollectToPool();}
            if(PlacementProblem(state,caster,definition.Id,cell)!=null)return null;
            var area=CrownSkillRules.CastArea(skill,cell);
            int turn=state.Armies[caster.Owner].Info.OwnTurn;
            int ready=checked(turn+definition.ConstructionTurns);
            var unit=CrownEconomyRules.AddUnit(state,definition.UnitId,caster.Owner,area.Anchor,!definition.CanActOnSpawn);
            unit.Summon=new CrownSummonState{DefinitionId=definition.Id,SummonerId=caster.Id,ReadyOwnTurn=ready};
            ApplySummonerUpgrades(caster,unit,definition);
            if(definition.ConstructionTurns==0)Complete(unit,definition,turn);
            return unit;
        }

        public static bool SpawnControlled(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,CrownCell cell)
        {
            var definition=DataApi.GetData<CrownSummonCsvData>(skill.SummonId);
            if(definition==null || definition.ConstructionTurns!=0)return false;
            var unit=Create(state,caster,skill,definition,cell);
            if(unit==null)return false;
            unit.Moved=!definition.CanActOnSpawn;
            bool separated=CrownCompanionRules.Release(caster,unit,definition,skill);
            RecordSpawn(state,unit,separated:separated?caster:null);
            if(!string.IsNullOrEmpty(skill.AnimationGroup))CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,SubjectId=skill.AnimationGroup});
            return true;
        }
        public static void ValidateCatalog()
        {
            CrownHeroSummonRules.ValidateCatalog();
            CrownProjectileCsvData.ValidateCatalog();
            foreach(var attack in DataApi.GetEnumerator<CrownAttackCsvData>())
            {
                attack.Validate();
                if(!string.IsNullOrEmpty(attack.CloseOpeningId) && CrownAttackCsvData.Find(attack.CloseOpeningId)==null ||
                   !string.IsNullOrEmpty(attack.MarkSkillId) && DataApi.GetData<CrownSkillCsvData>(attack.MarkSkillId)?.AttackId!=attack.Id ||
                   !string.IsNullOrEmpty(attack.ConsumeMarkId) && DataApi.GetData<CrownSkillCsvData>(attack.ConsumeMarkId)==null)
                    throw new InvalidOperationException("Invalid linked attack or mark: "+attack.Id);
                _=attack.DamageBasis;
                if(!attack.InheritsProjectile && !string.IsNullOrEmpty(attack.ProjectileId))
                    _=CrownProjectileCsvData.Require(attack.ProjectileId);
                if(!string.IsNullOrEmpty(attack.AttackEffectTask) && attack.AttackEffectTask!="Inherit")
                {
                    string effectError=TaskApi.ValidateImmediateDefinition(attack.AttackEffectTask,typeof(TaskContextCrownAnimationEvent));
                    if(effectError!=null)throw new InvalidOperationException(attack.Id+": "+effectError);
                }
                if(attack.ReactionShader is { Duration: <=0 })
                    throw new InvalidOperationException(attack.Id+": reaction Shader requires a positive duration");
                if(!string.IsNullOrEmpty(attack.ReactionAudioTask))
                {
                    string audioError=TaskApi.ValidateImmediateDefinition(attack.ReactionAudioTask,typeof(TaskContextCrownAnimationEvent));
                    if(audioError!=null)throw new InvalidOperationException(attack.Id+": "+audioError);
                }
                string error=TaskApi.ValidateImmediateDefinition(attack.BuildTask,typeof(TaskContextCrownAttackBuild));
                if(error!=null)throw new InvalidOperationException(attack.Id+": "+error);
            }
            foreach(var definition in DataApi.GetEnumerator<CrownSummonCsvData>())
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(definition.UnitId);
                if(unit==null || !unit.IsSummon)throw new InvalidOperationException("Invalid summon unit: "+definition.Id);
                string problem=definition.ControlMode==CrownSummonControlMode.Controlled?null:TaskApi.ValidateImmediateDefinition(definition.BehaviorTask,typeof(TaskContextCrownSummon));
                if(problem!=null)throw new InvalidOperationException(definition.Id+": "+problem);
                foreach(string id in new[]{definition.AttackId})
                    if(!string.IsNullOrEmpty(id) && DataApi.GetData<CrownAttackCsvData>(id)==null)
                        throw new InvalidOperationException("Missing summon attack: "+definition.Id+" / "+id);
                foreach(string id in definition.SeparatedAttacks)
                    if(CrownAttackCsvData.Find(id)==null)throw new InvalidOperationException("Missing separated attack: "+id);
                foreach(string id in definition.AlternateAttackIds)
                    if(DataApi.GetData<CrownAttackCsvData>(id)==null)throw new InvalidOperationException("Missing alternate summon attack: "+definition.Id+" / "+id);
                foreach(string id in definition.AlternateUpgradeIds)
                    if(DataApi.GetData<CrownHeroUpgradeCsvData>(id)==null)throw new InvalidOperationException("Missing summon upgrade: "+definition.Id+" / "+id);
            }
            foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>())
            {
                skill.Validate();
                if(skill.IsPassive)
                {
                    CrownSkillRules.DescribePassiveSource(skill);
                    if(!string.IsNullOrEmpty(skill.LevelChangedTask))
                    {
                        string levelProblem=TaskApi.ValidateImmediateDefinition(skill.LevelChangedTask,typeof(TaskContextCrownPassive));
                        if(levelProblem!=null)throw new ArgumentException("Invalid passive level callback: "+skill.Id+" / "+levelProblem);
                    }
                    continue;
                }
                foreach(string key in new[]{skill.CastCellTask,skill.CastConditionTask,skill.TargetTask,skill.EffectTask,skill.PreviewTargetTask})
                {
                    if(string.IsNullOrEmpty(key))continue;
                    string problem=TaskApi.ValidateImmediateDefinition(key,typeof(TaskContextCrownSkill));
                    if(problem!=null)throw new InvalidOperationException(skill.Id+": "+problem);
                }
                if(!string.IsNullOrEmpty(skill.PayloadId))
                {
                    var attack=DataApi.GetData<CrownAttackCsvData>(skill.PayloadId);
                    if(attack==null || !attack.SkillOnly || skill.SkillType!=ECrownSkillType.Other && attack.IsHealing!=(skill.SkillType==ECrownSkillType.Heal))
                        throw new InvalidOperationException("Invalid skill attack: "+skill.Id);
                }
                if(!string.IsNullOrEmpty(skill.SummonId) && DataApi.GetData<CrownSummonCsvData>(skill.SummonId)==null)
                    throw new InvalidOperationException("Missing skill summon: "+skill.Id);
                if(!string.IsNullOrEmpty(skill.SummonId) &&
                    (DataApi.GetData<CrownSummonCsvData>(skill.SummonId).ConstructionTurns>0)==string.IsNullOrWhiteSpace(skill.ChannelTask))
                    throw new InvalidOperationException("Summon channel/control mode mismatch: "+skill.Id);
            }
        }
        private static void ApplySummonerUpgrades(CrownUnitState caster,CrownUnitState summon,CrownSummonCsvData definition)
        {
            var runtime=summon.Summon;
            if(runtime.Completed)return;
            foreach(string id in caster.HeroUpgrades)
            {
                if(runtime.InheritedUpgrades.Contains(id))continue;
                var upgrade=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                if(upgrade.Responses.Has(ECrownTaskResponse.SummonAttributes))
                {
                    var context=TaskApi.CreateContext<TaskContextCrownTechnology>();
                    try
                    {
                        context.SourceId=id;context.SourceName=upgrade.DisplayName;context.Mode=ECrownTechnologyMode.Describe;
                        upgrade.Responses.Run(ECrownTaskResponse.SummonAttributes,context);
                        var source=context.Source??throw new InvalidOperationException("Missing summon upgrade source: "+id);
                        source.Id="summon-upgrade:"+id;source.UnitId=summon.UnitId;source.Duration=null;
                        CrownAttributeRules.SetTemporary(summon,source,true);
                    }
                    finally{context.CollectToPool();}
                }
                runtime.InheritedUpgrades.Add(id);
            }
            runtime.LifetimeBonus=CrownHeroRules.ModifierAmount(caster,"SummonLifetime");
            runtime.AttackId=string.IsNullOrEmpty(definition.AttackId)?null:definition.AttackId;
            for(int i=0;i<definition.AlternateUpgradeIds.Length;i++)
                if(runtime.InheritedUpgrades.Contains(definition.AlternateUpgradeIds[i]))
                {runtime.AttackId=definition.AlternateAttackIds[i];break;}
            summon.AttributesReady=false;
        }
        internal static void RefreshConstruction(CrownBattleState state,CrownUnitState caster)
        {
            if(caster.Channel is not { Kind: ECrownChannelKind.Construction } channel)return;
            var unit=state.Units.Find(u=>u.Id==channel.TargetUnitId);
            if(unit?.Summon is not { Completed: false } runtime || runtime.SummonerId!=caster.Id)return;
            var definition=DataApi.GetData<CrownSummonCsvData>(runtime.DefinitionId);
            ApplySummonerUpgrades(caster,unit,definition);
        }

        private static void Complete(CrownUnitState unit,CrownSummonCsvData definition,int turn)
        {
            var runtime=unit.Summon;
            runtime.ExpiresOwnTurn=checked(turn+definition.Lifetime+runtime.LifetimeBonus);
            runtime.Completed=true;
            unit.AttributesReady=false;
        }
        public static void RecordSpawn(CrownBattleState state,CrownUnitState unit,string sourceId=null,CrownUnitState separated=null)
        {
            var snapshot=CrownSummonEventSnapshot.Capture(unit);
            if(separated!=null)
            {
                snapshot.Departure=separated.Cell;
                snapshot.OwnerShield=separated.Shield;
                snapshot.SeparatedOwner=new CrownUnitStats();
                snapshot.SeparatedOwner.CopyFrom(CrownBoardRules.UnitData(separated));
            }
            CrownBattleLog.Add(state,new CrownBattleEvent
            {
                Kind=CrownEventKind.Summon,SubjectId=sourceId,Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=unit.Owner,
                Spawn=snapshot
            });
        }
        public static void Remove(CrownBattleState state,CrownUnitState unit,string reason)
        {
            using var resources=CrownResourceRules.Batch(state);
            if(!state.Units.Contains(unit))return;
            // Departure is not a combat death: no kill rewards or experience.
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Depart,Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=unit.Owner});
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] summon-leave unit="+unit.Id+" reason="+reason);
            CrownUnitChanges.Notify(state,CrownUnitChangeKind.Removed,unit);state.RemoveUnitAt(state.Units.IndexOf(unit));unit.CollectToPool();CrownResourceRules.Changed(state);
        }
        // Instant automatic summons first fire on the next own turn, including the final turn.
        private static bool FiresThroughExpiry(CrownSummonCsvData definition)
            =>definition.ConstructionTurns==0 && definition.ControlMode==CrownSummonControlMode.Automatic;

        internal static void OwnTurnEnded(CrownBattleState state,int player)
        {
            if(player<0)return;
            int turn=state.Armies[player].Info.OwnTurn;
            for(int i=state.Units.Count-1;i>=0;i--)
            {
                var unit=state.Units[i];
                if(unit.Owner==player && unit.Summon is { Completed:true } runtime && runtime.ExpiresOwnTurn<=turn &&
                    FiresThroughExpiry(DataApi.GetData<CrownSummonCsvData>(runtime.DefinitionId)))Remove(state,unit,"expired");
            }
        }

        public static void OwnTurnStarted(CrownBattleState state)
        {
            CrownChannelRules.Validate(state);
            int player=state.CurrentPlayer,turn=state.Armies[player].Info.OwnTurn;
            var summons=SimplePool<List<CrownUnitState>>.Alloc();summons.Clear();
            try
            {
                foreach(var unit in state.Units)if(unit.Owner==player && unit.Summon!=null)summons.Add(unit);
                summons.Sort((a,b)=>a.Id.CompareTo(b.Id));
                foreach(var unit in summons)
                {
                    if(!state.Units.Contains(unit) || unit.Hp<=0)continue;
                    var runtime=unit.Summon;
                    var definition=DataApi.GetData<CrownSummonCsvData>(runtime.DefinitionId);
                    if(runtime.Completed && runtime.ExpiresOwnTurn<=turn && (runtime.ExpiresOwnTurn<turn || !FiresThroughExpiry(definition))){Remove(state,unit,"expired");continue;}
                    if(definition.ControlMode==CrownSummonControlMode.Controlled)continue;
                    if(!runtime.Completed)
                    {
                        if(runtime.ReadyOwnTurn>turn)continue;
                        var caster=state.Units.Find(u=>u.Id==runtime.SummonerId && u.Hp>0);
                        if(caster?.Channel is not { Kind: ECrownChannelKind.Construction } channel || channel.TargetUnitId!=unit.Id)
                        {Remove(state,unit,"interrupted");continue;}
                        Complete(unit,definition,turn);
                        CrownChannelRules.Complete(state,caster);
                        CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.SummonCompleted,Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=player,
                            Spawn=CrownSummonEventSnapshot.Capture(unit)});
                        if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] summon-complete unit="+unit.Id+" ownTurn="+turn+" expires="+runtime.ExpiresOwnTurn+" hp="+unit.Hp);
                    }
                    if(runtime.LastActedOwnTurn==turn)continue;
                    runtime.LastActedOwnTurn=turn;unit.Acted=true;

                    var context=TaskApi.CreateContext<TaskContextCrownSummon>();
                    try
                    {
                        context.State=state;context.Unit=unit;context.AttackId=runtime.AttackId;
                        if(TaskApi.RunImmediate(definition.BehaviorTask,context)!=ETaskRunState.Succeeded)
                            throw new InvalidOperationException("Summon behavior did not finish: "+definition.BehaviorTask);
                        if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] summon-action unit="+unit.Id+" ownTurn="+turn+" target="+(context.Target?.Id??-1)+" task="+definition.BehaviorTask);
                    }
                    finally{context.CollectToPool();}
                    CrownCombatRules.CollectDead(state);
                }
            }
            finally{summons.Clear();summons.CollectToPool();}
        }
    }

    public sealed class TaskContextCrownSummon : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownUnitState Unit,Target;
        internal string AttackId;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect(){State=null;Unit=Target=null;AttackId=null;}
    }
    [TaskComment("从当前合法射程内敌人等概率选一个；无候选安全完成")]
    public sealed class TaskOnceCrownSummonTarget : TaskOnceBase
    {
        public string ExpectedAttackId;
        public enum EField { ExpectedAttackId }
        protected override void RegisterFields()
            =>RegisterField(EField.ExpectedAttackId,ExpectedAttackId,(f,c)=>ExpectedAttackId=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSummon)TaskContext;c.Target=null;int count=0;
            if(!string.IsNullOrEmpty(ExpectedAttackId) && !string.Equals(c.AttackId,ExpectedAttackId,StringComparison.Ordinal))
                return EOnceState.Failed;
            var attack=DataApi.GetData<CrownAttackCsvData>(c.AttackId);
            if(attack==null)return EOnceState.Failed;
            foreach(var target in c.State.Units)
            {
                if(target.Hp<=0 || !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))continue;
                string error=attack.Scatter?CrownCombatRules.ScatterError(c.State,c.Unit,c.Unit.Cell,target.Cell,c.AttackId,true):
                    CrownCombatRules.AttackError(c.State,c.Unit,c.Unit.Cell,target,c.AttackId,true);
                if(error==null && CrownCombatRules.NextRandom(c.State,(uint)++count)==0)c.Target=target;
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>ExpectedAttackId=null;
    }
    [TaskComment("将召唤行为树选定目标交给正式攻击组；不复制伤害或死亡结算")]
    public sealed class TaskOnceCrownSummonAttack : TaskOnceBase
    {
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { HitType }
        protected override void RegisterFields()=>RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        protected override void OnTaskCollect()=>hitType=CrownHitType.Inherit;
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSummon)TaskContext;
            if(c.Target==null)return EOnceState.Succeeded;
            var attack=DataApi.GetData<CrownAttackCsvData>(c.AttackId);
            CrownCombatRules.Resolve(c.State,c.Unit,c.Target,c.Target.Cell,attack.Scatter,c.AttackId,true,hitType:hitType);
            return EOnceState.Succeeded;
        }
    }
}
