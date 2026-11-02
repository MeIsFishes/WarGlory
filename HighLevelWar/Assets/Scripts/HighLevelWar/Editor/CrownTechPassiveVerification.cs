using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownTechPassiveVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);records.Add("PASS "+text);}
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            var states=new List<CrownBattleState>();
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                CrownSummonRules.ValidateCatalog();
                var cases=new[]{
                    ("empire-sniping","Empire_LongbowGuard","Empire_LongbowGuard_PrimaryAttack",ECrownUnitTag.ShieldBearer,0),
                    ("empire-barbs","Empire_Spearman","Empire_Spearman_PrimaryAttack",ECrownUnitTag.Large,3),
                    ("empire-aerial-combat","Shared_Falcon","Shared_Falcon_Claw",ECrownUnitTag.Flying,3),
                    ("empire-dive","Shared_Falcon","Shared_Falcon_Claw",ECrownUnitTag.ArchersOrMages,3),
                    ("republic-armor-shred","Republic_WarhammerInfantry","Republic_WarhammerInfantry_PrimaryAttack",ECrownUnitTag.Armored,0),
                    ("republic-anti-magic-training","Empire_WyvernKnight","Empire_WyvernKnight_SwordAttack",ECrownUnitTag.Mage,3),
                    ("republic-close-shot","Republic_PistolCavalry","Republic_PistolCavalry_PrimaryAttack",ECrownUnitTag.LandCavalry,0),
                    ("republic-trampling","Republic_PistolCavalry","Republic_PistolCavalry_Sabre",ECrownUnitTag.Infantry,0)};
                foreach(var spec in cases)
                {
                    var tech=DataApi.GetData<CrownTechnologyCsvData>(spec.Item1);string sid="technology-"+tech.Id;
                    var skill=DataApi.GetData<CrownSkillCsvData>(sid);string sourceId="skill:"+sid;
                    var map=new CrownMapDefinition{Id="tech-passive-test",Width=12,Height=12};
                    map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Anchor=new CrownCell(10,10)});
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=9876,
                        Armies=new[]{new CrownArmyState{Info={Faction=tech.Faction,Control=CrownPlayerControl.Local,OwnTurn=1,Team=0}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,OwnTurn=1,Team=1}}},Intel=new[]{new CrownIntel(),new CrownIntel()}};
                    states.Add(state);
                    var actor=CrownEconomyRules.AddUnit(state,spec.Item2,0,new CrownCell(2,2),false);
                    var enemy=CrownEconomyRules.AddUnit(state,spec.Item2,1,new CrownCell(4,2),false);
                    var before=new CrownAttackProfile(CrownBoardRules.UnitData(actor),spec.Item3);
                    int baseBonus=before.BonusForTag(spec.Item4);
                    Check(!actor.Skills.Any(x=>x.Id==sid),tech.Id+" locked before research");
                    uint rng=state.RandomState;int events=state.Events.Count;
                    var source=tech.Source();
                    Check(source.Id==sourceId && actor.Skills.Count==0 && state.RandomState==rng && state.Events.Count==events,tech.Id+" source description is read only");
                    var home=new CrownBuildingState{Id="home",Owner=0};
                    state.Armies[0].Progression.Research.TechnologyId=tech.Id;
                    CrownTechnologyRules.Complete(state,home);
                    Check(actor.Skills.Count(x=>x.Id==sid)==1 && !enemy.Skills.Any(x=>x.Id==sid),tech.Id+" grants existing owner only");
                    Check(actor.AttributeSources.Count(x=>x.Id==sourceId)==1 && !state.Armies[0].Progression.AttributeSources.Any(x=>x.RollRules.Length>0 || x.Changes.Any(c=>c.Attribute.ToString().StartsWith("Anti"))),tech.Id+" owns one instance factor and no global duplicate");
                    var profile=new CrownAttackProfile(CrownBoardRules.UnitData(actor),spec.Item3);
                    Check(profile.BonusForTag(spec.Item4)==baseBonus+spec.Item5,tech.Id+" preserves conditional damage bonus");
                    if(tech.Id=="republic-anti-magic-training")
                        Check(CrownIncomingDamageListeners.Reduction(ECrownAttackTag.Magical,profile.Unit)==50 && CrownIncomingDamageListeners.Reduction(ECrownAttackTag.Physical,profile.Unit)==0,"anti-magic retains its separate magical reduction");
                    if(spec.Item5==0)
                    {
                        var payload=CrownAttackData.Create(profile);
                        try{Check(payload.Factors.Count(f=>f.SourceId==sourceId && f.Kind==ECrownAttackFactorKind.Advantage && f.Amount==1)==1,tech.Id+" registers one conditional advantage factor");}
                        finally{payload.CollectToPool();}
                    }
                    Check(CrownAttributeRules.DescribeAttacks(CrownBoardRules.UnitData(actor)).Contains(skill.DisplayName),tech.Id+" attribute tooltip exposes skill source");
                    var newer=CrownEconomyRules.AddUnit(state,spec.Item2,0,new CrownCell(3,3),false);
                    CrownSkillRules.Grant(actor,sid);CrownTechnologyRules.ApplyOwnedToUnit(state,actor);
                    Check(newer.Skills.Any(x=>x.Id==sid) && actor.AttributeSources.Count(x=>x.Id==sourceId)==1,tech.Id+" new units inherit and repeated grant does not stack");
                    var projected=new CrownAttackProfile(CrownAttributeRules.ForPlayer(state,0,spec.Item2),spec.Item3);
                    var projectedPayload=CrownAttackData.Create(projected);var actualPayload=CrownAttackData.Create(profile);
                    try { Check(projected.BonusForTag(spec.Item4)==profile.BonusForTag(spec.Item4) && projectedPayload.Factors.Count==actualPayload.Factors.Count,tech.Id+" recruit projection matches unit factors"); }
                    finally { projectedPayload.CollectToPool();actualPayload.CollectToPool(); }
                    var clone=JsonUtility.FromJson<CrownBattleState>(JsonUtility.ToJson(state));clone.ActiveMap=map;states.Add(clone);
                    var copied=clone.Units.First(u=>u.Id==actor.Id);CrownAttributeRules.Bind(clone,copied);CrownSkillRules.Grant(copied,sid);
                    Check(copied.AttributeSources.Count(x=>x.Id==sourceId)==1 && new CrownAttackProfile(CrownBoardRules.UnitData(copied),spec.Item3).BonusForTag(spec.Item4)==profile.BonusForTag(spec.Item4),tech.Id+" JSON restore and remount preserve one source");
                    int scoped=0;
                    foreach(var definition in DataApi.GetEnumerator<CrownUnitCsvData>())
                    {
                        var probe=CrownEconomyRules.AddUnit(state,definition.Id,0,new CrownCell(6,6),false);
                        Check(probe.Skills.Any(x=>x.Id==sid)==tech.Applies(definition),tech.Id+" selector "+definition.Id);scoped++;
                    }
                    Check(scoped>0 && state.RandomState==rng,tech.Id+" projection and grants consume no RNG");
                    foreach(var lang in new[]{"zh_CN","en_US"})
                    {
                        LocApi.SetCurrentLanguage(lang);
                        Check(!tech.Description.Contains("{") && !tech.Targets.Contains("{") && !skill.Description.Contains("{") && ResourceApi.LoadSprite(skill.IconKey)!=null,lang+" resolves technology, passive descriptions and icon "+tech.Id);
                    }
                    LocApi.SetCurrentLanguage("zh_CN");
                }
                string result=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/2026-10-19-TechPassiveAdvantages-verification.txt",result);return records.Count+" technology passive checks passed";
            }
            finally
            {
                foreach(var state in states){foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
    }
}
