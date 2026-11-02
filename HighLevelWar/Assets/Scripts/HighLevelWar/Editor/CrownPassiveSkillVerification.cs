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
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool value,string text){if(!value)throw new InvalidOperationException(text);records.Add("PASS "+text);}
            var states=new List<CrownBattleState>();
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="passive-verification",Width=12,Height=12};
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}},
                    Intel=new[]{new CrownIntel(),new CrownIntel()}};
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
                CrownSkillRules.Grant(hero,passive.Id);CrownSkillRules.Grant(hero,passive.Id);
                Check(hero.Skills.Count(x=>x.Id==passive.Id)==1 && !CrownSkillRules.HasActiveSkill(hero),"duplicate grant preserves one passive and no active SP ability");
                uint random=s.RandomState;int sp=hero.Sp;
                Check(CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId=passive.Id,Destination=hero.Cell})!=null &&
                    !CrownSkillRules.IsInstant(s,hero,passive) && hero.Sp==sp && s.RandomState==random,"forged passive cast is rejected without spending or RNG");
                int before=ally.Hp,farBefore=far.Hp;
                Kill(s,hero);
                Check(ally.Hp==before+5 && far.Hp==farBefore,"innate kill listener heals once with upgrade blackboard modifiers and respects radius");
                Check(ally.Buffs.Count(x=>x.Kind==CrownBuffKind.DelayedDamage)==1 && Math.Abs(ally.Buffs.First(x=>x.Kind==CrownBuffKind.DelayedDamage).DamagePercent-.2)<.00001,"kill listener schedules configured damage reward once");
                string serialized=JsonUtility.ToJson(s);
                var clone=JsonUtility.FromJson<CrownBattleState>(serialized);clone.ActiveMap=s.ActiveMap;states.Add(clone);
                var copied=clone.Units.Find(x=>x.Id==hero.Id);var copiedAlly=clone.Units.Find(x=>x.Id==ally.Id);
                Check(copied.Skills.Any(x=>x.Id==passive.Id),"serialized state retains passive identity");
                int originalHp=ally.Hp;before=copiedAlly.Hp;Kill(clone,copied);
                Check(copiedAlly.Hp==before+5 && ally.Hp==originalHp,"loaded clone reconstructs one listener bound only to copied state");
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
                Check(e.Hp==b.Hp+5 && e.Move==b.Move+1 && e.Regeneration==b.Regeneration,"endurance grants exactly HP +5 and movement +1");
                Check(c.Hp==b.Hp+10 && c.Regeneration==b.Regeneration+5,"constitution grants exactly HP +10 and regeneration +5");
                constitution.Hp-=15;endurance.Hp-=15;int hpC=constitution.Hp,hpE=endurance.Hp;
                CrownEconomyRules.BeginTurn(statsState);
                Check(constitution.Hp==hpC+5 && endurance.Hp==hpE,"only constitution restores five HP at owner turn start");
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
                int clicks=0;item.Bind(passive,0,true,_=>clicks++,()=>"passive",0,null);
                var view=item.GetComponentInChildren<CrownSkillItemView>(true);
                view.Select.onClick.Invoke();
                Check(clicks==0,"passive click callback cannot select it even when invoked directly");
                Check(!view.Select.interactable && !view.Selection.enabled && !view.SpCostIcon.gameObject.activeSelf && view.Icon.material==view.Icon.defaultMaterial,"passive icon uses normal material without selection or SP cost");
                item.Bind(DataApi.GetData<CrownSkillCsvData>("reload"),0,false,null,null,0,null);
                Check(view.Select.interactable && view.Icon.material==view.Grayscale,"pooled entry rebind restores active interaction");
                s.Units.Remove(hero);hero.CollectToPool();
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
