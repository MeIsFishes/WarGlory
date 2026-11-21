using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownHeroSummonRules
    {
        public static void ValidateCatalog()
        {
            var signatures=new HashSet<string>(StringComparer.Ordinal);
            foreach(var recipe in DataApi.GetEnumerator<CrownSummonRecipeCsvData>())
            {
                var tokens=(string[])recipe.Components.Clone();Array.Sort(tokens,StringComparer.Ordinal);
                if(!signatures.Add(string.Join(";",tokens)))throw new InvalidOperationException("Duplicate summon recipe: "+recipe.Id);
                var skill=DataApi.GetData<CrownSkillCsvData>(recipe.SkillId);
                var summon=skill==null?null:DataApi.GetData<CrownSummonCsvData>(skill.SummonId);
                if(skill==null || skill.IsPassive || summon?.ControlMode!=CrownSummonControlMode.Controlled)
                    throw new InvalidOperationException("Invalid summon recipe skill: "+recipe.Id);
            }
            foreach(var hero in DataApi.GetEnumerator<CrownHeroCsvData>())foreach(var id in hero.UpgradeIds)
            {
                var option=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                if(string.IsNullOrEmpty(option.ComponentId))continue;
                if(string.IsNullOrEmpty(option.GroupId))throw new InvalidOperationException("Summon component requires an upgrade group: "+id);
                bool found=false;foreach(var recipe in DataApi.GetEnumerator<CrownSummonRecipeCsvData>())
                    if(recipe.Components.Length==1 && recipe.Components[0]==option.ComponentId)found=true;
                if(!found)throw new InvalidOperationException("Missing component recipe: "+id);
            }
        }
        public static void Synchronize(CrownUnitState unit)
        {
            var hero=CrownHeroRules.Definition(unit.UnitId);if(hero==null)return;
            var groups=SimplePool<List<string>>.Alloc();groups.Clear();
            var components=SimplePool<HashSet<string>>.Alloc();components.Clear();
            try
            {
                foreach(var id in hero.UpgradeIds)
                {
                    var option=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                    if(!string.IsNullOrEmpty(option.ComponentId) && !groups.Contains(option.GroupId))groups.Add(option.GroupId);
                }
                foreach(var group in groups)
                {
                    components.Clear();
                    foreach(var id in unit.HeroUpgrades)
                    {
                        var option=DataApi.GetData<CrownHeroUpgradeCsvData>(id);
                        if(option.GroupId==group && !string.IsNullOrEmpty(option.ComponentId))components.Add(option.ComponentId);
                    }
                    if(components.Count==0)continue;
                    CrownSummonRecipeCsvData recipe=null;
                    foreach(var candidate in DataApi.GetEnumerator<CrownSummonRecipeCsvData>())
                    {
                        if(candidate.Components.Length!=components.Count)continue;
                        bool matches=true;foreach(var token in candidate.Components)if(!components.Contains(token)){matches=false;break;}
                        if(!matches)continue;
                        if(recipe!=null)throw new InvalidOperationException("Ambiguous summon recipe: "+group);
                        recipe=candidate;
                    }
                    if(recipe==null)throw new InvalidOperationException("Missing summon recipe: "+group);
                    CrownSkillRules.SetActiveSlot(unit,group,recipe.SkillId,groups.IndexOf(group));
                }
            }
            finally{components.Clear();components.CollectToPool();groups.Clear();groups.CollectToPool();}
        }
    }

    [TaskComment("升级提交后按配置配方同步各召唤技能槽；Describe只读，替换保留槽冷却")]
    public sealed class TaskOnceCrownHeroSummonSkills : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){ }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownTechnology)TaskContext;
            if(c.Mode==ECrownTechnologyMode.Describe)return EOnceState.Succeeded;
            if(c.Mode!=ECrownTechnologyMode.Spawn || c.Unit==null)return EOnceState.Failed;
            CrownHeroSummonRules.Synchronize(c.Unit);return EOnceState.Succeeded;
        }
    }

    [TaskComment("即时生成配置的可控召唤兵；完整占地复验，费用冷却由统一技能入口提交")]
    public sealed class TaskOnceCrownSummonUnit : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){ }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(!CrownSummonRules.SpawnControlled(c.State,c.Unit,c.Skill,c.Cell))return EOnceState.Failed;
            c.Resolved=true;return EOnceState.Succeeded;
        }
    }
}
