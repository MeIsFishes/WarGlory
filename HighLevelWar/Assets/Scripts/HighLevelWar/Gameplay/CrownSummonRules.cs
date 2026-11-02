using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownSummonEventSnapshot
    {
        public int Id,Owner,Hp,Shield;
        public string UnitId;
        public CrownCell Cell;
        public CrownSummonState Summon;
        [NonSerialized] public CrownUnitStats Stats;
    }

    public static class CrownSummonRules
    {
        public static void ValidateCatalog()
        {
            foreach(var attack in DataApi.GetEnumerator<CrownAttackCsvData>())
            {
                attack.Validate();
                _=attack.DamageBasis;
                string error=TaskApi.ValidateImmediateDefinition(attack.BuildTask,typeof(TaskContextCrownAttackBuild));
                if(error!=null)throw new InvalidOperationException(attack.Id+": "+error);
            }
            foreach(var definition in DataApi.GetEnumerator<CrownSummonCsvData>())
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(definition.UnitId);
                if(unit==null || !unit.IsSummon)throw new InvalidOperationException("Invalid summon unit: "+definition.Id);
                string problem=TaskApi.ValidateImmediateDefinition(definition.BehaviorTask,typeof(TaskContextCrownSummon));
                if(problem!=null)throw new InvalidOperationException(definition.Id+": "+problem);
                foreach(string id in new[]{definition.AttackId})
                    if(!string.IsNullOrEmpty(id) && DataApi.GetData<CrownAttackCsvData>(id)==null)
                        throw new InvalidOperationException("Missing summon attack: "+definition.Id+" / "+id);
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
                    continue;
                }
                foreach(string key in new[]{skill.CastCellTask,skill.TargetTask,skill.EffectTask,skill.PreviewTargetTask})
                {
                    if(string.IsNullOrEmpty(key))continue;
                    string problem=TaskApi.ValidateImmediateDefinition(key,typeof(TaskContextCrownSkill));
                    if(problem!=null)throw new InvalidOperationException(skill.Id+": "+problem);
                }
                if(skill.SkillType!=ECrownSkillType.Other)
                {
                    var attack=DataApi.GetData<CrownAttackCsvData>(skill.AttackId);
                    if(attack==null || attack.IsHealing!=(skill.SkillType==ECrownSkillType.Heal))throw new InvalidOperationException("Invalid skill attack: "+skill.Id);
                }
                if(!string.IsNullOrEmpty(skill.SummonId) && DataApi.GetData<CrownSummonCsvData>(skill.SummonId)==null)
                    throw new InvalidOperationException("Missing skill summon: "+skill.Id);
            }
        }
        public static void Inherit(CrownBattleState state,CrownUnitState caster,CrownUnitState summon)
        {
            var runtime=summon.Summon;
            if(runtime==null || runtime.SummonerId!=caster.Id)return;
            var definition=DataApi.GetData<CrownSummonCsvData>(runtime.DefinitionId);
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
            int bonus=CrownHeroRules.ModifierAmount(caster,"SummonLifetime");
            if(runtime.Completed)runtime.ExpiresOwnTurn=checked(runtime.ExpiresOwnTurn+bonus-runtime.LifetimeBonus);
            runtime.LifetimeBonus=bonus;
            runtime.AttackId=definition.AttackId;
            for(int i=0;i<definition.AlternateUpgradeIds.Length;i++)
                if(runtime.InheritedUpgrades.Contains(definition.AlternateUpgradeIds[i]))
                {runtime.AttackId=definition.AlternateAttackIds[i];break;}
            summon.AttributesReady=false;
        }
        public static void RefreshOwned(CrownBattleState state,CrownUnitState caster)
        {
            foreach(var unit in state.Units)if(unit.Summon?.SummonerId==caster.Id)Inherit(state,caster,unit);
        }
        public static void RecordSpawn(CrownBattleState state,CrownUnitState unit)
        {
            CrownBattleLog.Add(state,new CrownBattleEvent
            {
                Kind="召唤",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=unit.Owner,
                Spawn=Snapshot(unit)
            });
        }
        private static CrownSummonEventSnapshot Snapshot(CrownUnitState unit)
        {
            var stats=new CrownUnitStats();stats.CopyFrom(CrownBoardRules.UnitData(unit));
            return new CrownSummonEventSnapshot{Id=unit.Id,Owner=unit.Owner,Hp=unit.Hp,Shield=unit.Shield,UnitId=unit.UnitId,
                Cell=unit.Cell,Summon=unit.Summon.Copy(),Stats=stats};
        }
        public static void Remove(CrownBattleState state,CrownUnitState unit,string reason)
        {
            using var resources=CrownResourceRules.Batch(state);
            if(!state.Units.Contains(unit))return;
            // Departure is not a combat death: no kill rewards or experience.
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="撤离",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=unit.Owner});
            UnityEngine.Debug.Log("[CrownFlow] summon-leave unit="+unit.Id+" reason="+reason);
            CrownUnitChanges.Notify(state,CrownUnitChangeKind.Removed,unit);state.Units.Remove(unit);unit.CollectToPool();CrownResourceRules.Changed(state);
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
                    if(runtime.Completed && runtime.ExpiresOwnTurn<=turn){Remove(state,unit,"expired");continue;}
                    if(!runtime.Completed)
                    {
                        if(runtime.ReadyOwnTurn>turn)continue;
                        var caster=state.Units.Find(u=>u.Id==runtime.SummonerId && u.Hp>0);
                        if(caster?.Channel?.TargetUnitId!=unit.Id){Remove(state,unit,"interrupted");continue;}
                        caster.Channel=null;runtime.Completed=true;
                        unit.AttributesReady=false;
                        CrownBattleLog.Add(state,new CrownBattleEvent{Kind="持续施法",Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                            ChannelStateCaptured=true});
                        runtime.ExpiresOwnTurn=checked(turn+definition.Lifetime+runtime.LifetimeBonus);
                        CrownBattleLog.Add(state,new CrownBattleEvent{Kind="召唤完成",Actor=unit.Id,Target=unit.Id,Cell=unit.Cell,Player=player,Spawn=Snapshot(unit)});
                        UnityEngine.Debug.Log("[CrownFlow] summon-complete unit="+unit.Id+" ownTurn="+turn+" expires="+runtime.ExpiresOwnTurn+" hp="+unit.Hp);
                    }
                    if(runtime.LastActedOwnTurn==turn)continue;
                    runtime.LastActedOwnTurn=turn;unit.Acted=true;
                    CrownBoardRules.UpdateVisibility(state);
                    var context=TaskApi.CreateContext<TaskContextCrownSummon>();
                    try
                    {
                        context.State=state;context.Unit=unit;context.AttackId=runtime.AttackId;
                        if(TaskApi.RunImmediate(definition.BehaviorTask,context)!=ETaskRunState.Succeeded)
                            throw new InvalidOperationException("Summon behavior did not finish: "+definition.BehaviorTask);
                        UnityEngine.Debug.Log("[CrownFlow] summon-action unit="+unit.Id+" ownTurn="+turn+" target="+(context.Target?.Id??-1)+" task="+definition.BehaviorTask);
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
    [TaskComment("从当前可见合法射程内敌人等概率选一个；无候选安全完成")]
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
                if(target.Hp<=0 || !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner) || !CrownBoardRules.UnitVisible(c.State,c.Unit.Owner,target))continue;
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
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSummon)TaskContext;
            if(c.Target==null)return EOnceState.Succeeded;
            var attack=DataApi.GetData<CrownAttackCsvData>(c.AttackId);
            CrownCombatRules.Resolve(c.State,c.Unit,c.Target,c.Target.Cell,attack.Scatter,c.AttackId,true);
            return EOnceState.Succeeded;
        }
    }
}
