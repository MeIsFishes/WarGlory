using System;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownUnitModelRules
    {
        public static void ValidateCatalog()
        {
            foreach(var row in DataApi.GetEnumerator<CrownUnitModelCsvData>())
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(row.UnitId);
                if(unit==null)
                    throw new InvalidOperationException("Invalid model unit: "+row.Id);
                var layout=DataApi.GetData<CrownPresentationData>()?.Find(row.VisualId);
                if(layout==null)throw new InvalidOperationException("Missing unit model layout: "+row.Id);
                if(row.Modules.Length>0)ValidateModules(row,unit);
                foreach(string key in row.DeathSoundKeys)
                    if(ResourceApi.GetAllFile(key)?.Count is not >0)
                        throw new InvalidOperationException("Missing model death audio: "+row.Id+" / "+key);
                if(row.AttackIdsOverride!=null)
                    foreach(string id in row.AttackIdsOverride)
                        if(DataApi.GetData<CrownAttackCsvData>(id) is not { SkillOnly:false })
                            throw new InvalidOperationException("Invalid ordinary model attack: "+row.Id+" / "+id);
                if(!string.IsNullOrEmpty(row.ConditionTask))
                {
                    string error=TaskApi.ValidateImmediateDefinition(row.ConditionTask,typeof(TaskContextCrownUnitModel));
                    if(error!=null)throw new InvalidOperationException(row.Id+": "+error);
                }
                RequireGroup(row,row.IdleGroup);
                if(!string.IsNullOrEmpty(row.HitGroup))RequireGroup(row,row.HitGroup);
                if(!string.IsNullOrEmpty(row.DeathGroup))RequireGroup(row,row.DeathGroup,death:true);
                if(!string.IsNullOrEmpty(row.MoveVisualId) && DataApi.GetData<CrownPresentationData>().Find(row.MoveVisualId)==null)
                    throw new InvalidOperationException("Missing movement model layout: "+row.Id);
                if(!string.IsNullOrEmpty(row.MoveGroup))RequireGroup(row,row.MoveGroup,true);
                else if(!string.IsNullOrEmpty(row.MoveVisualId))
                    throw new InvalidOperationException("Movement model requires a movement group: "+row.Id);
                else if((row.MoveOverride>=0?row.MoveOverride:unit.Move)>0)
                    throw new InvalidOperationException("Mobile model requires a movement group: "+row.Id);
                foreach(var mapping in row.ActionGroups)RequireGroup(row,mapping.Value,fatigue:mapping.Key=="Fatigue");
            }
            foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
            {
                foreach(string id in unit.AttackIds)
                    if(DataApi.GetData<CrownAttackCsvData>(id) is not { SkillOnly:false })
                        throw new InvalidOperationException("Invalid ordinary unit attack: "+unit.Id+" / "+id);
                int defaults=0;
                foreach(var row in DataApi.GetEnumerator<CrownUnitModelCsvData>())if(row.UnitId==unit.Id && row.Priority==0)defaults++;
                if(defaults!=1)throw new InvalidOperationException("Exactly one default unit model required: "+unit.Id);
            }
        }
        private static void ValidateModules(CrownUnitModelCsvData model,CrownUnitCsvData unit)
        {
            if(model.Id!=model.VisualId || !string.IsNullOrEmpty(model.MoveVisualId))
                throw new InvalidOperationException("Module clips require a dedicated model visual: "+model.Id);
            var members=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var weapons=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(var module in model.Modules)
            {
                if(!members.Add(module.Id))throw new InvalidOperationException("Duplicate module: "+model.Id+"/"+module.Id);
                foreach(string id in module.AttackIds)
                {
                    var attack=CrownAttackCsvData.Find(id);
                    if(!weapons.Add(id) || attack==null)
                        throw new InvalidOperationException("Duplicate or unknown module attack: "+model.Id+"/"+id);
                    model.Group(attack.AnimationGroupId);
                }
            }
            foreach(var module in model.Modules)
                if(module.RespondTo!=null && (module.RespondTo==module.Id || !members.Contains(module.RespondTo)))
                    throw new InvalidOperationException("Invalid responding module: "+model.Id+"/"+module.Id);
            foreach(string id in model.AttackIdsOverride??unit.AttackIds)
            {
                string opening=CrownAttackCsvData.Find(id)?.CloseOpeningId;
                if(!weapons.Contains(id) || !string.IsNullOrEmpty(opening) && !weapons.Contains(opening))
                    throw new InvalidOperationException("Missing module attack or opening: "+model.Id+"/"+id);
            }
            foreach(string id in unit.SkillIds)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(id);
                if(!string.IsNullOrEmpty(skill?.AttackId) && (skill.ModelIds.Length==0 || Array.IndexOf(skill.ModelIds,model.Id)>=0)
                    && !weapons.Contains(skill.AttackId))
                    throw new InvalidOperationException("Missing module for skill: "+model.Id+"/"+id);
            }
            foreach(var clip in DataApi.GetEnumerator<CrownAnimationData>())
                if(clip.VisualId==model.Id)
                    foreach(var part in clip.ModuleSprites())
                        if(ResourceApi.GetAllFile(part.Key)?.Count is not >0)
                            throw new InvalidOperationException("Missing module frame: "+model.Id+"/"+part.Key);
        }

        internal static void CaptureModule(ref CrownBattleEvent hit,ICrownUnitStats stats)
        {
            var model=DataApi.GetData<CrownUnitModelCsvData>(stats.VisualId);
            if(model==null || model.Modules.Length==0)return;
            int index=model.ModuleIndex(hit.AttackId);
            if(index<0)throw new InvalidOperationException("Unassigned module attack: "+model.Id+"/"+hit.AttackId);
            hit.ActorModelId=model.Id;
            hit.ActorModuleId=model.Modules[index].Id;
        }

        private static void RequireGroup(CrownUnitModelCsvData model,string group,bool moving=false,bool fatigue=false,bool death=false)
        {
            string visual=moving && !string.IsNullOrEmpty(model.MoveVisualId)?model.MoveVisualId:model.VisualId;
            bool found=false;
            foreach(var clip in DataApi.GetEnumerator<CrownAnimationData>())
                if(clip.GroupId==group && (clip.VisualId==visual || clip.VisualId=="*"))
                {
                    if(death && clip.Kind!=CrownAnimationKind.Death)
                        throw new InvalidOperationException("Death group requires Death animations: "+model.Id+" / "+group);
                    if(moving && clip.Kind!=CrownAnimationKind.Move)
                        throw new InvalidOperationException("Movement group requires Move animations: "+model.Id+" / "+group);
                    if(fatigue && (clip.Kind!=CrownAnimationKind.Idle || clip.Frames.Length!=2 || clip.Frames[0].SpriteKey==clip.Frames[1].SpriteKey))
                        throw new InvalidOperationException("Fatigue group requires two distinct idle frames: "+model.Id+" / "+group);
                    found=true;
                }
            if(!found)throw new InvalidOperationException("Missing configured animation group: "+model.Id+" / "+group);
        }

        public static CrownUnitModelCsvData Select(string unitId,CrownArmyState army=null,CrownUnitState unit=null)
        {
            CrownUnitModelCsvData selected=null;
            bool ambiguous=false;
            foreach(var row in DataApi.GetEnumerator<CrownUnitModelCsvData>())
            {
                if(row.UnitId!=unitId)continue;
                var context=TaskApi.CreateContext<TaskContextCrownUnitModel>();
                try
                {
                    context.Unit=unit; context.Army=army;
                    context.ApplyBlackBoardInjection(row.Blackboard);
                    if(!string.IsNullOrEmpty(row.ConditionTask))
                    {
                        var result=TaskApi.RunImmediate(row.ConditionTask,context);
                        if(result==ETaskRunState.Failed)continue;
                        if(result!=ETaskRunState.Succeeded)throw new InvalidOperationException("Model condition must finish immediately: "+row.Id);
                    }
                    if(selected==null || row.Priority>selected.Priority){selected=row;ambiguous=false;}
                    else if(row.Priority==selected.Priority)ambiguous=true;
                }
                finally{context.CollectToPool();}
            }
            if(ambiguous)throw new InvalidOperationException("Ambiguous highest priority unit model: "+unitId);
            return selected??throw new InvalidOperationException("Missing default unit model: "+unitId);
        }

        public static CrownUnitModelCsvData ForVisual(string visual)
        {
            return DataApi.GetData<CrownUnitModelCsvData>(visual)??throw new InvalidOperationException("Unregistered unit model ID: "+visual);
        }
        public static CrownUnitPoses Poses(string modelId,bool moving=false)
        {
            var model=ForVisual(modelId);
            return DataApi.GetData<CrownPresentationData>().Find(moving && !string.IsNullOrEmpty(model.MoveVisualId)?model.MoveVisualId:model.VisualId);
        }
        public static CrownUnitPoses MovementPoses(CrownUnitState unit)
            =>Poses(CrownBoardRules.UnitData(unit).VisualId,CrownMovementPresentation.UsesMovementModel(unit));
    }

    public sealed class TaskContextCrownUnitModel : TaskContextBase
    {
        internal CrownUnitState Unit;
        internal CrownArmyState Army;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect(){Unit=null;Army=null;}
    }

    [TaskComment("读取单位模型条件的等级、科技和升级事实；不修改游戏状态")]
    public sealed class TaskOnceCrownModelFacts : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownUnitModel)TaskContext;
            string technology=CrownTaskInputs.Text(c,"Technology"),upgrade=CrownTaskInputs.Text(c,"Upgrade");
            c.SetBlackBoardDoubleValue("Crown.Model.Level",c.Unit?.HeroLevel??1);
            c.SetBlackBoardDoubleValue("Crown.Model.HasTechnology",technology.Length==0 || c.Army?.Progression.CompletedTechnologies.Contains(technology)==true?1:0);
            bool Has(string id)=>c.Unit?.HeroUpgrades.Contains(id)==true || c.Unit?.Summon?.InheritedUpgrades.Contains(id)==true;
            bool matches=true;
            string status=CrownTaskInputs.Text(c,"RequiredStatusSkillId");
            if(status.Length>0 && c.Unit?.Buffs.Exists(b=>b.Kind==CrownBuffKind.TimedAttributes && b.SourceId==CrownBuffRules.SkillStatusPrefix+status)!=true)matches=false;
            foreach(string id in upgrade.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries))if(!Has(id))matches=false;
            foreach(string id in CrownTaskInputs.Text(c,"ExcludedUpgrade").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries))if(Has(id))matches=false;
            string source=CrownTaskInputs.Text(c,"RequiredAttributeSourceId");
            if(source.Length>0 && c.Unit?.AttributeSources.Exists(entry=>entry.Id==source)!=true)matches=false;
            string state=CrownTaskInputs.Text(c,"State");
            if(state=="Completed" && c.Unit?.Summon?.Completed!=true || state=="Constructing" && c.Unit?.Summon?.Completed!=false)matches=false;
            string ownerState=CrownTaskInputs.Text(c,"OwnerAbilityState");
            if(ownerState.Length>0 && c.Army?.Progression.AbilityModelState!=ownerState)matches=false;
            c.SetBlackBoardDoubleValue("Crown.Model.HasUpgrade",matches?1:0);
            return EOnceState.Succeeded;
        }
    }
}
