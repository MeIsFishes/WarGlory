using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon;

namespace HighLevelWar
{
    // Shared by configuration callers, not tied to a particular technology ID.
    public enum ECrownTaskResponse { Attributes, GlobalIncome, UnitModifiers, VillageIncome, AttackStarted, AttackCompleted, HealCompleted, UnitSpawned, MoveCompleted, IncomingDamage, SkillStarted, SkillCompleted, DeathsSettled, SummonAttributes, UnitCreating, SettlementCaptured }

    public sealed class CrownTaskResponseBinding
    {
        public ECrownTaskResponse[] Targets;
        public string[] Keys;
        public TaskBlackboardInjection Blackboard;
        public static CrownTaskResponseBinding Parse(string targets,string keys,string values)
        {
            var names=targets.Split(';');var taskKeys=keys.Split(';');
            if(names.Length!=taskKeys.Length || names.Length==0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0343"));
            var result=new CrownTaskResponseBinding{Targets=new ECrownTaskResponse[names.Length],Keys=taskKeys};
            for(int i=0;i<names.Length;i++)
            {
                if(!Enum.TryParse(names[i],out result.Targets[i]) || !Enum.IsDefined(typeof(ECrownTaskResponse),result.Targets[i]) || string.IsNullOrWhiteSpace(taskKeys[i]))
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0344"));
                for(int j=0;j<i;j++)if(result.Targets[j]==result.Targets[i])throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0345"));
            }
            if(!TaskBlackboardInjection.TryParse(values,out result.Blackboard,out var error))throw new ArgumentException(error);
            return result;
        }
        public bool Has(ECrownTaskResponse target)=>Array.IndexOf(Targets,target)>=0;
        public void Run(ECrownTaskResponse target,TaskContextBase context)
        {
            int i=Array.IndexOf(Targets,target);if(i<0)return;
            context.ApplyBlackBoardInjection(Blackboard);
            if(TaskApi.RunImmediate(Keys[i],context)!=ETaskRunState.Succeeded)throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0346")+Keys[i]);
        }
        public string Validate()
        {
            for(int i=0;i<Keys.Length;i++)
            {
                Type context=Targets[i] is ECrownTaskResponse.Attributes or ECrownTaskResponse.SummonAttributes?typeof(TaskContextCrownTechnology):
                    Targets[i]==ECrownTaskResponse.GlobalIncome?typeof(TaskContextCrownGlobalIncome):
                    Targets[i]==ECrownTaskResponse.UnitModifiers?typeof(TaskContextCrownModifier):
                    Targets[i]==ECrownTaskResponse.VillageIncome?typeof(TaskContextCrownVillageIncome):
                    Targets[i]==ECrownTaskResponse.IncomingDamage?typeof(TaskContextCrownIncomingDamage):typeof(TaskContextCrownBuff);
                var problem=TaskApi.ValidateImmediateDefinition(Keys[i],context);
                if(problem!=null)return problem;
            }
            return null;
        }
    }

    public static class CrownTaskInputs
    {
        public static string Text(TaskContextBase c,string key)=>c.GetBlackBoardObjectValue(key) as string??"";
        public static void ValidateUnitTags(ECrownUnitTag tags)
        {
            ECrownUnitTag known=0;
            foreach(ECrownUnitTag tag in Enum.GetValues(typeof(ECrownUnitTag)))known|=tag;
            if((tags&~known)!=0)throw new ArgumentException("Unknown unit identity tags: "+tags);
        }
        public static ECrownUnitTag Tags(string value)
        {
            var result=ECrownUnitTag.None;
            foreach(var part in value.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries))
            {
                if(!Enum.TryParse(part,out ECrownUnitTag tag) || !Enum.IsDefined(typeof(ECrownUnitTag),tag))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0347")+part);
                result|=tag;
            }
            return result;
        }
        public static void ValidateAttackTags(ECrownAttackTag tags)
        {
            const ECrownAttackTag known=ECrownAttackTag.Melee|ECrownAttackTag.Ranged|ECrownAttackTag.Physical|ECrownAttackTag.Magical|
                ECrownAttackTag.Healing|ECrownAttackTag.Skill|ECrownAttackTag.Fire|ECrownAttackTag.Lightning|ECrownAttackTag.SingleTargetSpell|ECrownAttackTag.AreaSpell|ECrownAttackTag.Scimitar|ECrownAttackTag.WeaponUpgrade;
            if((tags&~known)!=0)throw new ArgumentException("Unknown attack tags: "+tags);
        }
        public static ECrownAttackTag AttackTags(string value)
        {
            ECrownAttackTag result=0;
            foreach(var part in (value??"").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries))
            {
                if(!Enum.TryParse(part,out ECrownAttackTag tag) || !Enum.IsDefined(typeof(ECrownAttackTag),tag))
                    throw new ArgumentException("Unknown attack tag: "+part);
                result|=tag;
            }
            return result;
        }
        public static bool MatchesAttack(ECrownAttackTag tags,ECrownAttackTag all,ECrownAttackTag any,ECrownAttackTag excluded)
            =>(tags&all)==all && (any==0 || (tags&any)!=0) && (tags&excluded)==0;
        public static bool HasMatchingAttack(ICrownUnitStats unit,ECrownAttackTag all,ECrownAttackTag any,ECrownAttackTag excluded)
        {
            if((all|any|excluded)==0)return true;
            foreach(var id in unit.AttackIds)
            {
                var attack=DataApi.GetData<CrownAttackCsvData>(id);
                if(attack!=null && MatchesAttack(attack.EffectiveTags,all,any,excluded))return true;
            }
            // A weapon upgrade can also match a skill payload outside the basic attack list.
            if(((all|any)&(ECrownAttackTag.Skill|ECrownAttackTag.WeaponUpgrade))==0 || (excluded&ECrownAttackTag.Skill)!=0)return false;
            var skills=(unit as CrownUnitStats)?.SpawnSkillIds ?? DataApi.GetData<CrownUnitCsvData>(unit.Id)?.SkillIds;
            if(skills==null)return false;
            foreach(var id in skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(id);
                if(skill==null || skill.IsPassive || string.IsNullOrEmpty(skill.PayloadId) ||
                   skill.ModelIds.Length>0 && Array.IndexOf(skill.ModelIds,unit.VisualId)<0)continue;
                var payload=DataApi.GetData<CrownAttackCsvData>(skill.PayloadId);
                if(payload!=null && MatchesAttack(payload.EffectiveTags|ECrownAttackTag.Skill,all,any,excluded))return true;
            }
            return false;
        }
        public static bool MatchesAttack(TaskContextBase c,string attackId,ECrownAttackTag? effectiveTags=null)
        {
            var all=AttackTags(Text(c,"AttackAllTags"));var any=AttackTags(Text(c,"AttackAnyTags"));var excluded=AttackTags(Text(c,"AttackExcludedTags"));
            if((all|any|excluded)==0)return true;
            if(effectiveTags.HasValue)return MatchesAttack(effectiveTags.Value,all,any,excluded);
            var attack=DataApi.GetData<CrownAttackCsvData>(attackId);
            return attack!=null && MatchesAttack(attack.EffectiveTags,all,any,excluded);
        }
        public static bool IsAttackAttribute(ECrownAttribute key)
            =>key is ECrownAttribute.DamageMin or ECrownAttribute.DamageMax or ECrownAttribute.Strikes or
                ECrownAttribute.MinRange or ECrownAttribute.MaxRange or ECrownAttribute.ScatterCount or ECrownAttribute.ReloadTurns or
                ECrownAttribute.HealMin or ECrownAttribute.HealMax or ECrownAttribute.HealRange or
                ECrownAttribute.AntiInfantry or ECrownAttribute.ArmorPenetration or ECrownAttribute.AntiCavalryOrFlying or
                ECrownAttribute.AntiArcher or ECrownAttribute.AntiArcherOrMage or ECrownAttribute.AntiMage or
                ECrownAttribute.AntiRanged or ECrownAttribute.AntiCavalryOrGiant or
                ECrownAttribute.TargetHealthDamagePercent or ECrownAttribute.AdvantageDamage or ECrownAttribute.FirstMeleeCounterDamage;
        public static bool Matches(TaskContextBase c,ICrownUnitStats unit,string prefix="")
        {
            if(unit==null)return true;
            var all=Tags(Text(c,prefix+"AllTags"));var any=Tags(Text(c,prefix+"AnyTags"));var excluded=Tags(Text(c,prefix+"ExcludedTags"));
            string id=Text(c,prefix+"UnitId"),except=Text(c,prefix+"ExcludedUnitId"),ids=Text(c,prefix+"AnyUnitIds");
            return (id.Length==0 || id==unit.Id) && except!=unit.Id && (unit.Tags&all)==all && (unit.Tags&excluded)==0 &&
                (any==0 && ids.Length==0 || (unit.Tags&any)!=0 || Array.IndexOf(ids.Split('|'),unit.Id)>=0) &&
                HasMatchingAttack(unit,AttackTags(Text(c,prefix+"AttackAllTags")),AttackTags(Text(c,prefix+"AttackAnyTags")),AttackTags(Text(c,prefix+"AttackExcludedTags")));
        }
        public static CrownAttributeSource Source(TaskContextBase c,string id,string name,string prefix="")
        {
            var source=new CrownAttributeSource{Id="technology:"+id,Description=name,Duration=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0348"),
                UnitId=Text(c,prefix+"UnitId"),ExcludedUnitId=Text(c,prefix+"ExcludedUnitId"),AllTags=Tags(Text(c,prefix+"AllTags")),
                AnyTags=Tags(Text(c,prefix+"AnyTags")),ExcludedTags=Tags(Text(c,prefix+"ExcludedTags")),AddedTags=Tags(Text(c,prefix+"AddedTags")),
                AttackAllTags=AttackTags(Text(c,prefix+"AttackAllTags")),AttackAnyTags=AttackTags(Text(c,prefix+"AttackAnyTags")),AttackExcludedTags=AttackTags(Text(c,prefix+"AttackExcludedTags")),
                MinimumBaseMove=checked((int)c.GetBlackBoardLongValue(prefix+"MinimumBaseMove")),
                MinimumBaseArmor=checked((int)c.GetBlackBoardLongValue(prefix+"MinimumBaseArmor")),
                IncludedModelIds=Text(c,prefix+"IncludedModelIds").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries),
                ExcludedModelIds=Text(c,prefix+"ExcludedModelIds").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries),
                AnyUnitIds=Text(c,prefix+"AnyUnitIds").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries),
                Changes=new List<CrownAttributeChange>(),
                RollRules=CrownAttackRollRules.Parse(Text(c,prefix+"RollRules")),
                IncomingRollRules=CrownAttackRollRules.Parse(Text(c,prefix+"IncomingRollRules"))};
            AddChanges(source.Changes,Text(c,prefix+"Changes"));
            source.Validate();return source;
        }
        internal static void AddChanges(List<CrownAttributeChange> changes,string input,bool accumulate=false)
        {
            if(string.IsNullOrEmpty(input))return;
            foreach(var change in input.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries))
            {
                var parts=change.Split(':');if(parts.Length!=3)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0349"));
                var item=new CrownAttributeChange{Attribute=(ECrownAttribute)Enum.Parse(typeof(ECrownAttribute),parts[0]),
                    Flat=int.Parse(parts[1],CultureInfo.InvariantCulture),Multiplier=double.Parse(parts[2],CultureInfo.InvariantCulture)};
                int index=-1;
                if(accumulate)
                    for(int i=0;i<changes.Count;i++)
                        if(changes[i].Attribute==item.Attribute){index=i;break;}
                if(index<0)changes.Add(item);
                else
                {
                    var original=changes[index];
                    original.Flat=checked(original.Flat+item.Flat);
                    original.Multiplier+=item.Multiplier-1;
                    changes[index]=original;
                }
            }
        }
    }

    public struct CrownTechnologyModifier
    {
        public string DisplayName,AttackId;
        public int EffectAmount,SecondaryAmount,EffectTurns,EffectRange,ProductionCount;
        public double EffectMultiplier;
    }
    public sealed class TaskContextCrownModifier : TaskContextBase
    {
        public ICrownUnitStats Unit;
        public string Requested,DisplayName;
        public CrownTechnologyModifier? Result;
        public enum EField {}
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields(){}
        protected override void OnContextCollect(){Unit=null;Requested=DisplayName=null;Result=null;}
    }
    [TaskComment("读取黑板目标筛选与修正参数，返回只读修正结果；不修改战局")]
    public sealed class TaskOnceCrownModifier : TaskOnceBase
    {
        public enum EField {}
        protected override void RegisterFields(){}
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownModifier)TaskContext;
            if(c.Requested!=CrownTaskInputs.Text(c,"Kind") || !CrownTaskInputs.Matches(c,c.Unit))return EOnceState.Succeeded;
            c.Result=new CrownTechnologyModifier{DisplayName=c.DisplayName,AttackId=CrownTaskInputs.Text(c,"AttackId"),
                EffectAmount=(int)c.GetBlackBoardLongValue("Amount"),SecondaryAmount=(int)c.GetBlackBoardLongValue("SecondaryAmount"),EffectTurns=(int)c.GetBlackBoardLongValue("EffectTurns"),
                EffectRange=(int)c.GetBlackBoardLongValue("Range"),ProductionCount=(int)c.GetBlackBoardLongValue("Count"),
                EffectMultiplier=c.GetBlackBoardDoubleValue("Multiplier")};
            return EOnceState.Succeeded;
        }
    }
    public sealed class TaskContextCrownGlobalIncome : TaskContextBase
    {
        public int Player,Food,Gold;
        public bool IsPreview;
        public enum EField {}
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields(){}
        protected override void OnContextCollect(){Player=Food=Gold=0;IsPreview=false;}
    }
    [TaskComment("从黑板读取玩家全局收入增量，加入本次预览或结算；不直接发放库存")]
    public sealed class TaskOnceCrownGlobalIncome : TaskOnceBase
    {
        public int Food,Gold;
        public enum EField {Food,Gold}
        protected override void RegisterFields()
        {RegisterField(EField.Food,Food,(f,c)=>Food=ReadInt(f,c));RegisterField(EField.Gold,Gold,(f,c)=>Gold=ReadInt(f,c));}
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownGlobalIncome)TaskContext;if(Food<0 || Gold<0)return EOnceState.Failed;
            c.Food=checked(c.Food+Food);c.Gold=checked(c.Gold+Gold);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Food=Gold=0;}
    }
}
