using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownPassiveSkillVerification
    {
        public static string RunHeroGrowth()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();var states=new List<CrownBattleState>();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add(label);}
            void Invoke(Type type,string method,CrownUnitState unit,params object[] rest)
            {
                var args=new object[rest.Length+1];args[0]=unit;Array.Copy(rest,0,args,1,rest.Length);
                type.GetMethod(method,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,args);
            }
            object[] Mounts(CrownUnitState unit)=>(typeof(CrownUnitState).GetField("PassiveSkills",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(unit) as System.Collections.IEnumerable).Cast<object>().ToArray();
            int Round(double value)=>(int)Math.Round(value,MidpointRounding.AwayFromZero);
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="hero-growth-passives",Width=12,Height=12};
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(state);return state;
            }
            void Verify(CrownUnitState unit,int level)
            {
                var baseline=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);var stats=CrownBoardRules.UnitData(unit);
                int steps=level-1;bool proficiency=baseline.SkillIds.Contains("morgan-proficiency");
                Check(stats.Hp==Round(baseline.Hp*(1+.1*steps)),unit.UnitId+" health at level "+level);
                Check(stats.Shield==Round(baseline.Shield*(1+.05*steps)),unit.UnitId+" shield at level "+level);
                Check(stats.SpMax==baseline.SpMax+(proficiency?10:0)+steps*5,unit.UnitId+" SP maximum at level "+level);
                Check(stats.SpRecovery==baseline.SpRecovery+(proficiency?steps:level/2),unit.UnitId+" SP recovery at level "+level);
                Check(stats.Regeneration==(level>=3?3:2),unit.UnitId+" regeneration at level "+level);
                var attack=DataApi.GetData<CrownAttackCsvData>(baseline.AttackIds[0]);var profile=new CrownAttackProfile(stats,attack.Id);
                Check(profile.Minimum==Round(attack.DamageMin*(1+.1*steps)) && profile.Maximum==Round(attack.DamageMax*(1+.1*steps)),unit.UnitId+" attack growth at level "+level);
                Check(unit.AttributeSources.All(x=>!x.Id.StartsWith("hero:level")),unit.UnitId+" contains no old growth source");
            }
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;
                CrownSummonRules.ValidateCatalog();CrownHeroRules.ValidateCatalog();
                foreach(var hero in DataApi.GetEnumerator<CrownHeroCsvData>())
                {
                    var definition=DataApi.GetData<CrownUnitCsvData>(hero.UnitId);
                    if(hero.Id=="GEORGE")
                    {
                        Check(!definition.SkillIds.Any(x=>x=="hero-road" || x=="morgan-proficiency"),"George has no growth passive");
                        continue;
                    }
                    bool proficiency=hero.Id is "GRIZZIK" or "GEORI" or "MARTIN" or "MORGAN" or "ANNA" or "MUSA";
                    string road=proficiency?"morgan-proficiency":"hero-road";
                    Check(definition.SkillIds.Count(x=>x==road)==1 && definition.SkillIds.Count(x=>x=="hero-tenacity")==1,hero.Id+" owns both innate passives");
                    Check(!definition.SkillIds.Contains(road=="hero-road"?"morgan-proficiency":"hero-road"),hero.Id+" owns one growth variant");
                    for(int level=1;level<=5;level++)
                    {
                        var state=State();var unit=CrownEconomyRules.AddUnit(state,hero.UnitId,0,new CrownCell(2,2),false,startup:new CrownUnitStartupData{HeroLevel=level});
                        Check(unit.Sp==CrownBoardRules.UnitData(unit).SpMax,hero.Id+" starts at full SP at level "+level);
                        Verify(unit,level);int sourceCount=unit.AttributeSources.Count;
                        CrownSkillRules.Grant(unit,road);CrownSkillRules.Grant(unit,"hero-tenacity");Invoke(typeof(CrownSkillRules),"LevelChanged",unit);
                        Check(unit.AttributeSources.Count==sourceCount,hero.Id+" repeated callback replaces sources at level "+level);Verify(unit,level);
                        var restored=JsonUtility.FromJson<CrownUnitState>(JsonUtility.ToJson(unit));
                        try
                        {
                            // JsonUtility serializes null arrays as empty arrays, which would disable all attacks.
                            for(int i=0;i<unit.AttributeSources.Count;i++)
                                if(unit.AttributeSources[i].AttackIdsOverride==null)restored.AttributeSources[i].AttackIdsOverride=null;
                            restored.AttributesReady=false;Invoke(typeof(CrownSkillRules),"EnsurePassives",restored);Verify(restored,level);
                        }
                        finally{restored.CollectToPool();}
                    }
                    var live=State();var leveling=CrownEconomyRules.AddUnit(live,hero.UnitId,0,new CrownCell(2,2),false);
                    leveling.Hp-=10;int oldHp=leveling.Hp,oldSp=leveling.Sp;leveling.Acted=true;leveling.Moved=true;
                    var roots=Mounts(leveling);
                    Invoke(typeof(CrownHeroRules),"GrantExperience",leveling,300L);
                    Check(leveling.HeroLevel==3 && leveling.HeroExperience==0 && leveling.HeroUpgradePoints==3,hero.Id+" multilevel XP and points");Verify(leveling,3);
                    Check(leveling.Hp==oldHp+Round(definition.Hp*1.2)-definition.Hp && leveling.Sp==oldSp && leveling.Acted && leveling.Moved,hero.Id+" level fills only added limits and preserves actions/SP");
                    Check(roots.SequenceEqual(Mounts(leveling)),hero.Id+" level change preserves other passive listeners");
                    leveling.Hp=CrownBoardRules.UnitData(leveling).Hp-10;
                    int damaged=leveling.Hp;CrownEconomyRules.BeginTurn(live);
                    Check(leveling.Hp==damaged+3,hero.Id+" own turn heals through regeneration");
                    int once=leveling.Hp;live.CurrentPlayer=1;CrownEconomyRules.BeginTurn(live);
                    Check(leveling.Hp==once,hero.Id+" opponent turn does not regenerate");
                    Invoke(typeof(CrownHeroRules),"GrantExperience",leveling,700L);Verify(leveling,5);
                    int points=leveling.HeroUpgradePoints;Invoke(typeof(CrownHeroRules),"GrantExperience",leveling,9999L);
                    Check(leveling.HeroLevel==5 && leveling.HeroExperience==0 && leveling.HeroUpgradePoints==points,hero.Id+" capped XP has no repeated growth");
                }
                var shieldState=State();var will=CrownEconomyRules.AddUnit(shieldState,"Republic_Will",0,new CrownCell(2,2),false,
                    startup:new CrownUnitStartupData{HeroLevel=3,HeroUpgradeIds=new[]{"WILL-TOUGH"}});
                Check(CrownBoardRules.UnitData(will).Shield==11 && will.Shield==11,"shield growth includes fixed shield upgrades");
                CrownAttributeRules.SetTemporary(will,new CrownAttributeSource{Id="verification:shared-growth",Layer=ECrownAttributeLayer.Growth,
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Multiplier=1.1}}});
                int baseHp=DataApi.GetData<CrownUnitCsvData>(will.UnitId).Hp;
                Check(CrownBoardRules.UnitData(will).Hp==Round(baseHp*1.3),"growth percentages add in one bucket rather than compounding");
                CrownAttributeRules.SetTemporary(will,new CrownAttributeSource{Id="verification:fixed",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=10,Multiplier=1.5}}});
                CrownAttributeRules.SetTemporary(will,new CrownAttributeSource{Id="verification:settlement",Layer=ECrownAttributeLayer.Settlement,
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=5,Multiplier=1.2}}});
                Check(CrownBoardRules.UnitData(will).Hp==Round((baseHp+10+5)*1.3*1.5*1.2),"all fixed sources precede every percentage bucket with one final rounding");
                var ordinary=CrownEconomyRules.AddUnit(shieldState,"Empire_Spearman",0,new CrownCell(3,2),false);
                Check(!ordinary.Skills.Any(x=>x.Id.StartsWith("hero-") || x.Id=="morgan-proficiency") && CrownBoardRules.UnitData(ordinary).Regeneration==0,"ordinary units receive no hero passives");
                CrownAttributeRules.SetTemporary(ordinary,new CrownAttributeSource{Id="verification:supply-flat",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Supply,Flat=1,Multiplier=1.5}}});
                CrownAttributeRules.SetTemporary(ordinary,new CrownAttributeSource{Id="verification:supply-settlement",Layer=ECrownAttributeLayer.Settlement,
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Supply,Flat=1,Multiplier=1.2}}});
                Check(CrownBoardRules.UnitData(ordinary).Attribute(ECrownAttribute.Supply).Value(0,baseValue:3,floorOnly:true)==9,"supply applies all percentages to base plus every fixed source before one floor");
                var karl=CrownEconomyRules.AddUnit(shieldState,"Empire_Karl",0,new CrownCell(4,2),false);
                Invoke(typeof(CrownHeroRules),"GrantExperience",karl,300L);
                Check(CrownBoardRules.UnitData(karl).Armor==7,"existing per-level armored passive uses level callback");
                var authored=DataApi.GetData<CrownMapCatalogData>().Find("anse-islands");
                var building=authored.Buildings.First(x=>x.SettlementMenu?.Routes.Count>0);
                CrownBuildingDefinition WithEffects(string id,params CrownSettlementEffectDefinition[] effects)
                {
                    var copy=JsonUtility.FromJson<CrownBuildingDefinition>(JsonUtility.ToJson(building));copy.Id=id;
                    foreach(var route in copy.SettlementMenu.Routes)foreach(var stage in route.Stages)stage.Effects=new List<CrownSettlementEffectDefinition>(effects);
                    return copy;
                }
                CrownSettlementEffectDefinition Effect(string id,ECrownAttribute attribute,ECrownSettlementEffectOperation operation,double amount)
                    =>new CrownSettlementEffectDefinition{Id=id,Kind=ECrownSettlementEffectKind.Attribute,Attribute=attribute,Operation=operation,Amount=amount};
                var peasant=CrownEconomyRules.AddUnit(shieldState,"Empire_PeasantLevy",0,new CrownCell(6,2),false);
                var intervalMethod=typeof(CrownSettlementCombinationRules).GetMethod("ValidateIntervals",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
                var cross=new List<CrownBuildingDefinition>{WithEffects("flat",Effect("flat",ECrownAttribute.DamageMin,ECrownSettlementEffectOperation.Flat,2)),
                    WithEffects("percent",Effect("percent",ECrownAttribute.DamageMin,ECrownSettlementEffectOperation.Percent,40))};
                bool rejected=false;try{intervalMethod.Invoke(null,new object[]{CrownBoardRules.UnitData(peasant),CrownFaction.Empire,cross});}
                catch(System.Reflection.TargetInvocationException e){rejected=e.InnerException is ArgumentException;}
                Check(rejected,"publication catches cross-building flat-times-percent interval reversal");
                cross[0]=WithEffects("flat",Effect("flat-low",ECrownAttribute.DamageMin,ECrownSettlementEffectOperation.Flat,2),Effect("flat-high",ECrownAttribute.DamageMax,ECrownSettlementEffectOperation.Flat,2));
                cross[1]=WithEffects("percent",Effect("percent-low",ECrownAttribute.DamageMin,ECrownSettlementEffectOperation.Percent,40),Effect("percent-high",ECrownAttribute.DamageMax,ECrownSettlementEffectOperation.Percent,40));
                intervalMethod.Invoke(null,new object[]{CrownBoardRules.UnitData(peasant),CrownFaction.Empire,cross});
                Check(true,"paired safe flat and percent building choices remain publishable");
                foreach(string lang in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(lang);
                    foreach(string id in new[]{"hero-road","morgan-proficiency","hero-tenacity"})
                    {
                        var skill=DataApi.GetData<CrownSkillCsvData>(id);
                        Check(!skill.Description.Contains("{") && skill.Description!=skill.DescriptionKey,lang+" description "+id);
                        Check(ResourceApi.LoadSprite(skill.IconKey)!=null,lang+" icon "+id);
                    }
                }
                var report=JsonUtility.ToJson(new HeroGrowthVerificationResult{checks=checks.Count,passed=checks.ToArray()},true);
                File.WriteAllText("AutoDoc/Temp/2026-11-17-HeroGrowth-Verification.json",report);
                return "PASS "+checks.Count+" hero growth checks";
            }
            finally
            {
                foreach(var state in states){foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
        [Serializable] private sealed class HeroGrowthVerificationResult { public int checks;public string[] passed; }

        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            using var ui=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var records=new List<string>();
            void Check(bool value,string text){if(!value)throw new InvalidOperationException(text);records.Add("PASS "+text);}
            var states=new List<CrownBattleState>();
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="passive-verification",Width=12,Height=12};
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(state);return state;
            }
            void Kill(CrownBattleState state,CrownUnitState actor)
            {
                var victim=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(actor.Cell.X,actor.Cell.Y+1),false,hp:1,shield:0);
                actor.Acted=false;CrownCombatRules.Resolve(state,actor,victim,victim.Cell,false);
                Check(!state.Units.Contains(victim),"real attack settles and removes killed target");
            }
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            GameObject root=null;CrownSkillItemController item=null;
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                CrownSummonRules.ValidateCatalog();CrownHeroRules.ValidateCatalog();
                var passive=DataApi.GetData<CrownSkillCsvData>("elliott-battle-example");
                Check(passive.IsPassive && passive.PassiveBlackboard.Count==6 && !string.IsNullOrEmpty(passive.PassiveTask),"passive has one mount entry with typed inputs");
                Check(!DataApi.GetData<CrownHeroCsvData>("ELLIOTT").UpgradeIds.Contains("ELLIOTT-BATTLE_EXAMPLE"),"battle example is absent from purchasable options");
                var s=State();var hero=CrownEconomyRules.AddUnit(s,"Republic_Elliott",0,new CrownCell(2,2),false,
                    startup:new CrownUnitStartupData{HeroUpgradeIds=new[]{"ELLIOTT-INSPIRE"}});
                var ally=CrownEconomyRules.AddUnit(s,"Empire_Spearman",0,new CrownCell(3,2),false);ally.Hp-=20;
                var far=CrownEconomyRules.AddUnit(s,"Empire_Spearman",0,new CrownCell(8,8),false);far.Hp-=20;
                Check(hero.Skills.Count(x=>x.Id==passive.Id)==1,"innate passive granted without buying the removed upgrade");
                var activeBefore=hero.Skills.Where(x=>!DataApi.GetData<CrownSkillCsvData>(x.Id).IsPassive).Select(x=>x.Id).ToArray();
                CrownSkillRules.Grant(hero,passive.Id);CrownSkillRules.Grant(hero,passive.Id);
                Check(hero.Skills.Count(x=>x.Id==passive.Id)==1 && activeBefore.Contains("elliott-power-strike") &&
                    CrownSkillRules.HasActiveSkill(hero) && activeBefore.SequenceEqual(hero.Skills.Where(x=>!DataApi.GetData<CrownSkillCsvData>(x.Id).IsPassive).Select(x=>x.Id)),
                    "duplicate grant preserves one passive and the original active skills");
                uint random=s.RandomState;int sp=hero.Sp;
                Check(CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId=passive.Id,Destination=hero.Cell})!=null &&
                    !CrownSkillRules.IsInstant(s,hero,passive) && hero.Sp==sp && s.RandomState==random,"forged passive cast is rejected without spending or RNG");
                int before=ally.Hp,farBefore=far.Hp;
                Kill(s,hero);
                Check(ally.Hp==before+5 && far.Hp==farBefore,"innate kill listener heals once with upgrade blackboard modifiers and respects radius");
                Check(ally.Buffs.Count(x=>x.Kind==CrownBuffKind.DelayedDamage)==1 && Math.Abs(ally.Buffs.First(x=>x.Kind==CrownBuffKind.DelayedDamage).DamagePercent-.2)<.00001,"kill listener schedules configured damage reward once");
                var vigorState=State();
                var vigor=CrownEconomyRules.AddUnit(vigorState,"Republic_Elliott",0,new CrownCell(2,2),false,
                    startup:new CrownUnitStartupData{HeroUpgradeIds=new[]{"ELLIOTT-BATTLE_VIGOR"}});
                vigor.Hp-=20;int vigorHp=vigor.Hp;Kill(vigorState,vigor);
                Check(vigor.Hp==vigorHp+10,"legacy personal kill recovery still resolves once beside innate passive");
                var statsState=State();
                var basis=CrownEconomyRules.AddUnit(statsState,"Republic_Elliott",0,new CrownCell(1,1),false,startup:new CrownUnitStartupData{HeroLevel=5});
                var endurance=CrownEconomyRules.AddUnit(statsState,"Republic_Elliott",0,new CrownCell(4,1),false,startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"ELLIOTT-ENDURANCE"}});
                var constitution=CrownEconomyRules.AddUnit(statsState,"Republic_Elliott",0,new CrownCell(7,1),false,startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"ELLIOTT-CONSTITUTION"}});
                var b=CrownBoardRules.UnitData(basis);var e=CrownBoardRules.UnitData(endurance);var c=CrownBoardRules.UnitData(constitution);
                Check(e.Hp==b.Hp+7 && e.Move==b.Move+1 && e.Regeneration==b.Regeneration,"endurance fixed health participates in growth and movement is added");
                Check(c.Hp==b.Hp+14 && c.Regeneration==b.Regeneration+5,"constitution fixed health participates in growth and regeneration is added");
                constitution.Hp-=15;endurance.Hp-=15;int hpC=constitution.Hp,hpE=endurance.Hp;
                CrownEconomyRules.BeginTurn(statsState);
                Check(constitution.Hp==hpC+8 && endurance.Hp==hpE+3,"innate tenacity and constitution regeneration combine at owner turn start");
                foreach(string lang in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(lang);
                    foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>())Check(!skill.Description.Contains("{") && skill.Description!=skill.DescriptionKey,lang+" skill description "+skill.Id);
                    foreach(var id in new[]{"ELLIOTT-ENDURANCE","ELLIOTT-CONSTITUTION"})
                        Check(!DataApi.GetData<CrownHeroUpgradeCsvData>(id).Description.Contains("{"),lang+" upgrade description "+id);
                }
                root=new GameObject("Passive UI verification",typeof(RectTransform));
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownSkillItem.prefab").GetComponent<CrownSkillItemView>();
                item=(CrownSkillItemController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownSkillItemController>(),root.transform,true);
                int clicks=0;item.Bind(passive,0,true,_=>clicks++,()=>"passive",true,null);
                var view=item.GetComponentInChildren<CrownSkillItemView>(true);
                view.Select.onClick.Invoke();
                Check(clicks==0,"passive click callback cannot select it even when invoked directly");
                Check(!view.Select.interactable && !view.Selection.enabled && view.Costs.VisibleCount==0 && view.Icon.material==view.Icon.defaultMaterial,"passive icon uses normal material without selection or SP cost");
                var construct=DataApi.GetData<CrownSkillCsvData>("construct");
                item.Bind(construct,0,true,_=>clicks++,()=>"passive",true,null);
                view.Select.onClick.Invoke();
                Check(clicks==0 && !view.Select.interactable && !view.Selection.enabled && view.Costs.VisibleCount==0,"construct passive cannot be selected or cast");
                Check(view.Icon.texture==ResourceApi.LoadSprite("Crown_Skill_Construct").texture && view.Icon.texture.width==76 && view.Icon.texture.height==76,"construct shows the measured wrench and gear icon");
                var reload=DataApi.GetData<CrownSkillCsvData>("reload");
                item.Bind(reload,0,false,null,null,true,null);
                Check(view.Select.interactable && view.Icon.material==view.Grayscale,"pooled entry rebind restores active interaction");
                item.Bind(reload,0,false,null,null,false,null);
                Check(view.Icon.material==view.Icon.defaultMaterial,"available active skill restores its original colors");
                s.RemoveUnitAt(s.Units.IndexOf(hero));hero.CollectToPool();
                Check(hero.Skills.Count==0,"unit recycling clears stored ownership");
                string result=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/2026-10-19-PassiveSkills-verification.txt",result);return result;
            }
            finally
            {
                item?.Close();if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                foreach(var state in states){foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
    }
}
