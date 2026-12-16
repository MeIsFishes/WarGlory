using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;

namespace HighLevelWar.Editor
{
    internal sealed class CrownVerificationDataScope : IDisposable
    {
        private readonly List<CrownSummonRecipeCsvData> oldRecipes=new(DataApi.GetEnumerator<CrownSummonRecipeCsvData>());
        private readonly List<CrownAnimationData> oldAssets=new(DataApi.GetEnumerator<CrownAnimationData>());
        private readonly List<FrameAnimationAsset> oldFrameAssets=new(DataApi.GetEnumerator<FrameAnimationAsset>());
        private readonly CrownRulesData oldRules=DataApi.GetData<CrownRulesData>();
        private readonly CrownMapCatalogData oldMaps=DataApi.GetData<CrownMapCatalogData>();
        private readonly CrownPresentationData oldPresentation=DataApi.GetData<CrownPresentationData>();
        private readonly List<CrownAiRoleData> oldRoles=new(DataApi.GetEnumerator<CrownAiRoleData>());
        private readonly List<CrownAiRoleCsvData> oldRoleIndex=new(DataApi.GetEnumerator<CrownAiRoleCsvData>());
        private readonly List<CrownAiFrontPolicyData> oldPolicies=new(DataApi.GetEnumerator<CrownAiFrontPolicyData>());
        private readonly List<CrownSettlementTemplateCsvData> oldSettlementTemplates=new(DataApi.GetEnumerator<CrownSettlementTemplateCsvData>());
        private readonly List<CrownSettlementVisualCsvData> oldSettlementVisuals=new(DataApi.GetEnumerator<CrownSettlementVisualCsvData>());
        private readonly List<CrownSettlementModelCsvData> oldSettlementModels=new(DataApi.GetEnumerator<CrownSettlementModelCsvData>());
        private readonly List<CrownSettlementTransitionCsvData> oldSettlementTransitions=new(DataApi.GetEnumerator<CrownSettlementTransitionCsvData>());
        private readonly List<CrownSkillCsvData> oldSkills=new(DataApi.GetEnumerator<CrownSkillCsvData>());
        private readonly List<CrownUnitCsvData> oldUnits=new(DataApi.GetEnumerator<CrownUnitCsvData>());
        private readonly List<CrownUnitModelCsvData> oldModels=new(DataApi.GetEnumerator<CrownUnitModelCsvData>());
        private readonly List<CrownSummonCsvData> oldSummons=new(DataApi.GetEnumerator<CrownSummonCsvData>());
        private readonly List<CrownHeroCsvData> oldHeroes=new(DataApi.GetEnumerator<CrownHeroCsvData>());
        private readonly List<CrownHeroUpgradeCsvData> oldHeroUpgrades=new(DataApi.GetEnumerator<CrownHeroUpgradeCsvData>());
        private readonly CrownHeroProgressionData oldHeroProgression=DataApi.GetData<CrownHeroProgressionData>();
        private readonly List<CrownAttackCsvData> old0=new(DataApi.GetEnumerator<CrownAttackCsvData>());
        private readonly List<CrownTagEffectCsvData> old1=new(DataApi.GetEnumerator<CrownTagEffectCsvData>());
        private readonly List<CrownTechnologyCsvData> oldTechnologies=new(DataApi.GetEnumerator<CrownTechnologyCsvData>());
        private readonly List<CrownHeadquartersCsvData> oldHeadquarters=new(DataApi.GetEnumerator<CrownHeadquartersCsvData>());
        private readonly List<CrownFactionCsvData> oldFactions=new(DataApi.GetEnumerator<CrownFactionCsvData>());
        private readonly List<CrownAiSquadData> oldSquads=new(DataApi.GetEnumerator<CrownAiSquadData>());
        private readonly List<IDisposable> architectureTables=new();
        private sealed class SavedCsv<T> : IDisposable where T : CsvDataBase<T>,new()
        {
            private readonly List<T> rows=new(DataApi.GetEnumerator<T>());
            private readonly Func<T,string> key;
            public SavedCsv(Func<T,string> key){this.key=key;}
            public void Dispose(){DataApi.ReleaseAllData<T>();foreach(var row in rows)DataApi.SetData(key(row),row);}
        }
        private void LoadArchitecture<T>(Func<T,string> key) where T : CsvDataBase<T>,new()
        {
            architectureTables.Add(new SavedCsv<T>(key));
            string name=typeof(T).Name;DataApi.ReleaseAllData<T>();new T().ReadFromString(name,File.ReadAllText("Assets/Resources/Crown/Data/"+name+".csv"));
        }
        public CrownVerificationDataScope(bool registeredAnimationsOnly=false)
        {
            try
            {
                DataApi.SetData(AssetDatabase.LoadAssetAtPath<CrownRulesData>("Assets/Resources/Crown/Data/CrownRulesData.asset"));
                DataApi.SetData(AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset"));
                DataApi.SetData(AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset"));
                LoadArchitecture<CrownSettlementLayoutCsvData>(x=>x.Id);
                LoadArchitecture<CrownProjectileCsvData>(x=>x.Id);
                LoadArchitecture<CrownFactionSkillCsvData>(x=>x.Id);
                LoadArchitecture<CrownMythicRitualCsvData>(x=>x.Id);
                DataApi.ReleaseAllData<CrownAiRoleData>();DataApi.ReleaseAllData<CrownAiRoleCsvData>();DataApi.ReleaseAllData<CrownAiSquadData>();DataApi.ReleaseAllData<CrownAiFrontPolicyData>();
                new CrownAiRoleCsvData().ReadFromString("CrownAiRoleCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownAiRoleCsvData.csv"));
                new CrownSettlementTemplateCsvData().ReadFromString("CrownSettlementTemplateCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSettlementTemplateCsvData.csv"));
                new CrownSettlementVisualCsvData().ReadFromString("CrownSettlementVisualCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSettlementVisualCsvData.csv"));
                new CrownSettlementModelCsvData().ReadFromString("CrownSettlementModelCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSettlementModelCsvData.csv"));
                new CrownSettlementTransitionCsvData().ReadFromString("CrownSettlementTransitionCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSettlementTransitionCsvData.csv"));
                DataApi.ReleaseAllData<CrownAnimationData>();
                if(registeredAnimationsOnly)
                {
                    var registry=UnityEngine.Resources.Load<ScriptableObjectAssets>(BbxVar.ExportScriptableObjectPathInResource)
                        ??throw new InvalidOperationException("Missing startup ScriptableObject registry");
                    foreach(var group in new[]{"GameEngineDefault","Crown"})
                        if(registry.Assets.TryGetValue(group,out var paths))
                            foreach(var path in paths)
                                if(UnityEngine.Resources.Load(ResourceApi.EditorOperation.RelativePathToResourcesPath(path)) is CrownAnimationData animation)
                                    animation.Load();
                }
                else
                    foreach(var guid in AssetDatabase.FindAssets("t:CrownAnimationData",new[]{CrownAnimationResolutionAssets.AnimationFolder.TrimEnd('/')}))
                        AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(guid)).Load();
                new CrownHeadquartersCsvData().ReadFromString("CrownHeadquartersCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownHeadquartersCsvData.csv"));
                new CrownFactionCsvData().ReadFromString("CrownFactionCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownFactionCsvData.csv"));
                new CrownAttackCsvData().ReadFromString("CrownAttackCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownAttackCsvData.csv"));
                DataApi.ReleaseAllData<CrownSkillCsvData>();
                new CrownSkillCsvData().ReadFromString("CrownSkillCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSkillCsvData.csv"));
                new CrownUnitCsvData().ReadFromString("CrownUnitCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownUnitCsvData.csv"));
                DataApi.ReleaseAllData<CrownUnitModelCsvData>();
                new CrownUnitModelCsvData().ReadFromString("CrownUnitModelCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv"));
                DataApi.ReleaseAllData<CrownSummonCsvData>();
                new CrownSummonCsvData().ReadFromString("CrownSummonCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSummonCsvData.csv"));
                DataApi.ReleaseAllData<CrownSummonRecipeCsvData>();
                new CrownSummonRecipeCsvData().ReadFromString("CrownSummonRecipeCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSummonRecipeCsvData.csv"));
                DataApi.ReleaseAllData<CrownHeroCsvData>();
                new CrownHeroCsvData().ReadFromString("CrownHeroCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownHeroCsvData.csv"));
                DataApi.ReleaseAllData<CrownHeroUpgradeCsvData>();
                new CrownHeroUpgradeCsvData().ReadFromString("CrownHeroUpgradeCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv"));
                DataApi.SetData(AssetDatabase.LoadAssetAtPath<CrownHeroProgressionData>("Assets/Resources/Crown/Data/CrownHeroProgression.asset"));
                new CrownTagEffectCsvData().ReadFromString("CrownTagEffectCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownTagEffectCsvData.csv"));
                DataApi.ReleaseAllData<CrownTechnologyCsvData>();
                new CrownTechnologyCsvData().ReadFromString("CrownTechnologyCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv"));
            }
            catch { Dispose(); throw; }
        }
        public void Dispose()
        {
            foreach(var saved in architectureTables)saved.Dispose();architectureTables.Clear();
            if(oldRules!=null)DataApi.SetData(oldRules);else DataApi.ReleaseData<CrownRulesData>(false);
            if(oldMaps!=null)DataApi.SetData(oldMaps);else DataApi.ReleaseData<CrownMapCatalogData>(false);
            if(oldPresentation!=null)DataApi.SetData(oldPresentation);else DataApi.ReleaseData<CrownPresentationData>(false);
            DataApi.ReleaseAllData<CrownAiRoleData>();foreach(var row in oldRoles)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownAiRoleCsvData>();foreach(var row in oldRoleIndex)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownAiFrontPolicyData>();foreach(var row in oldPolicies)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownSettlementTemplateCsvData>();foreach(var row in oldSettlementTemplates)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownSettlementVisualCsvData>();foreach(var row in oldSettlementVisuals)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownSettlementModelCsvData>();foreach(var row in oldSettlementModels)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownSettlementTransitionCsvData>();foreach(var row in oldSettlementTransitions)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownAnimationData>();
            foreach(var asset in oldAssets){DataApi.SetData(asset.Id,asset);DataApi.SetData(asset.ResourceKey,asset);}
            foreach(var asset in DataApi.GetEnumerator<FrameAnimationAsset>())
                if(!oldFrameAssets.Contains(asset))ResourceApi.RetireAnimation(asset.ResourceKey);
            DataApi.ReleaseAllData<FrameAnimationAsset>();
            foreach(var asset in oldFrameAssets){DataApi.SetData<FrameAnimationAsset>(asset.Id,asset);ResourceApi.RegisterAnimationDefinition(asset);}
            DataApi.ReleaseAllData<CrownSkillCsvData>();foreach(var row in oldSkills)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownUnitCsvData>();foreach(var row in oldUnits)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownUnitModelCsvData>();foreach(var row in oldModels)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownSummonCsvData>();foreach(var row in oldSummons)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownSummonRecipeCsvData>();foreach(var row in oldRecipes)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownHeroCsvData>();foreach(var row in oldHeroes)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownHeroUpgradeCsvData>();foreach(var row in oldHeroUpgrades)DataApi.SetData(row.Id,row);
            if(oldHeroProgression!=null)DataApi.SetData(oldHeroProgression);else DataApi.ReleaseData<CrownHeroProgressionData>(false);
            DataApi.ReleaseAllData<CrownAiSquadData>();foreach(var row in oldSquads)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownHeadquartersCsvData>();foreach(var row in oldHeadquarters)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownFactionCsvData>();foreach(var row in oldFactions)DataApi.SetData((int)row.Id,row);
            DataApi.ReleaseAllData<CrownAttackCsvData>();foreach(var row in old0)DataApi.SetData(row.Id,row);
            DataApi.ReleaseAllData<CrownTagEffectCsvData>();foreach(var row in old1)DataApi.SetData((int)row.Tag,row);
            DataApi.ReleaseAllData<CrownTechnologyCsvData>();foreach(var row in oldTechnologies)DataApi.SetData(row.Id,row);
        }
    }
}
