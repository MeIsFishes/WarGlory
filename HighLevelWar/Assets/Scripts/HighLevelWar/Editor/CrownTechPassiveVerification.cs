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
                CrownTechnologyRules.ValidateCatalog();
                foreach(var role in CrownSetupRules.SelectableRoles())
                    Check(CrownAiRecruitment.ResearchProblem(role)==null,"valid research order for "+role.Id);
                var shared=DataApi.GetEnumerator<CrownTechnologyCsvData>().Where(t=>t.Factions.Length>1).ToArray();
                Check(shared.Length>0,"shared research is registered");
                foreach(var tech in shared)
                {
                    foreach(var faction in new[]{CrownFaction.Empire,CrownFaction.Republic,CrownFaction.Northern,CrownFaction.DesertNomads})
                        Check(CrownTechnologyRules.Catalog(faction).Single(t=>t.Id==tech.Id)==tech &&
                            CrownTechnologyController.Buildings(faction).Contains(tech.Building(faction)),tech.Id+" placement for "+faction);
                    Check(!tech.SupportsFaction(CrownFaction.Werewolf),"independent werewolf research for "+tech.Id);
                }
                {
                    var map=new CrownMapDefinition{Id="trade-test",Width=12,Height=12};
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,
                        Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Werewolf,Control=CrownPlayerControl.Local,Team=0}},
                            new CrownArmyState{Info={Faction=CrownFaction.Werewolf,Control=CrownPlayerControl.Local,Team=1}}}};
                    states.Add(state);
                    string[] trades={"Werewolf_Blacksmith","Werewolf_MarketVendor","Werewolf_Cook","Werewolf_Innkeeper"};
                    var skill=DataApi.GetData<CrownSkillCsvData>("werewolf-trade-competition");
                    int extra=(int)skill.PassiveBlackboard.GetLong("Gold");
                    void Prices(int count)
                    {
                        foreach(var id in trades)
                        {
                            var unit=DataApi.GetData<CrownUnitCsvData>(id);
                            Check(unit.Unique && CrownAttributeRules.ForPlayer(state,0,id).Gold==unit.Gold+count*extra &&
                                CrownAttributeRules.ForPlayer(state,1,id).Gold==unit.Gold,id+" owner-only surcharge x"+count);
                        }
                        Check(CrownAttributeRules.ForPlayer(state,0,"Werewolf_Farmer").Gold==DataApi.GetData<CrownUnitCsvData>("Werewolf_Farmer").Gold,
                            "unrelated profession unaffected");
                    }
                    var unaffected=CrownAttributeRules.ForPlayer(state,0,"Werewolf_Farmer");
                    Prices(0);
                    for(int i=0;i<trades.Length;i++)
                    {
                        var worker=CrownEconomyRules.AddUnit(state,trades[i],0,new CrownCell(i+1,1),false);
                        CrownSkillRules.Grant(worker,skill.Id);
                        Prices(i+1);
                    }
                    CrownUnitChanges.ChangeOwner(state,state.Units[0],-1);
                    Prices(3);
                    Check(ReferenceEquals(unaffected,CrownAttributeRules.ForPlayer(state,0,"Werewolf_Farmer")),
                        "trade changes preserve unrelated recruitment projections");
                }
                {
                    var map=new CrownMapDefinition{Id="formation-test",Width=12,Height=12};
                    map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Anchor=new CrownCell(10,10)});
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,
                        Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Republic,Control=CrownPlayerControl.Local,OwnTurn=1,Team=0}},
                            new CrownArmyState{Info={Control=CrownPlayerControl.Local,OwnTurn=1,Team=1}}}};
                    states.Add(state);
                    state.Buildings.Add(new CrownBuildingState{Id="home",Owner=0});
                    const string spear="Republic_SpearMilitia";
                    var first=CrownEconomyRules.AddUnit(state,spear,0,new CrownCell(2,2),false);
                    Check(!CrownTechnologyRules.HasCapability(state,first,"PikeFormation"),"no formation before research");
                    state.Armies[0].Progression.Research.TechnologyId="republic-pike-formation";
                    CrownTechnologyRules.Complete(state,state.Buildings[0]);
                    Check(CrownTechnologyRules.HasCapability(state,first,"PikeFormation") && first.FormationShieldRemaining==0,
                        "existing spear gains capability but still requires an adjacent ally");
                    var second=CrownEconomyRules.AddUnit(state,spear,0,new CrownCell(3,2),false);
                    Check(first.FormationShieldRemaining==0 && second.FormationShieldRemaining==0,"spawn does not grant formation");
                    CrownEconomyRules.AddUnit(state,spear,1,new CrownCell(9,9),false);
                    CrownEconomyRules.BeginTurn(state);
                    int granted=first.FormationShieldRemaining;
                    Check(granted>0 && second.FormationShieldRemaining==granted,"turn start grants adjacent spears formation");
                    var step=new CrownCell(4,2);var end=new CrownCell(5,2);
                    int entered=0;
                    void Enter(MessageData message)
                    {
                        var mover=message.GetData<CrownUnitState>();
                        var expected=entered++==0?step:end;
                        Check(mover==second && mover.Cell.Equals(expected) && CrownBoardRules.UnitAt(state,expected)==second,
                            "cell callback reads committed occupancy "+expected);
                        state.CellEntered.RemoveCallback(expected,Enter);
                    }
                    state.CellEntered.AddCallback(step,Enter);
                    state.CellEntered.AddCallback(end,Enter);
                    string error=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Wait,Revision=state.Revision,
                        Player=0,Unit=second.Id,Path=new List<CrownCell>{step,end},Destination=end,SkipMovementPresentation=true});
                    Check(error==null && entered==2 && !state.CellEntered.HasListeners(step) && !state.CellEntered.HasListeners(end),
                        "one notification per step, unsubscribe while dispatching: "+error);
                    Check(first.FormationShieldRemaining==granted && second.FormationShieldRemaining==granted,"moving apart preserves formation");
                    CrownFormationRules.Validate(state);
                    state.CurrentPlayer=1;CrownEconomyRules.BeginTurn(state);
                    Check(first.FormationShieldRemaining==granted,"opponent turn does not resample formation");
                    state.CurrentPlayer=0;CrownEconomyRules.BeginTurn(state);
                    Check(first.FormationShieldRemaining==0 && second.FormationShieldRemaining==0,"next owner turn expires separated shields");
                    second.Cell=new CrownCell(3,2);CrownUnitChanges.Notify(state,CrownUnitChangeKind.Position,second);
                    CrownEconomyRules.BeginTurn(state);
                    Check(first.FormationShieldRemaining==granted && second.FormationShieldRemaining==granted,"new turn restores formation");
                    CrownUnitChanges.ChangeOwner(state,second,1);
                    Check(!CrownTechnologyRules.HasCapability(state,second,"PikeFormation") &&
                        first.FormationShieldRemaining==granted && second.FormationShieldRemaining==0,"ownership clears only transferred unit");
                    CrownUnitChanges.ChangeOwner(state,second,0);
                    Check(second.FormationShieldRemaining==0,"no grant on re-entry");
                    CrownFormationRules.Validate(state);
                }
                var cases=new[]{
                    ("empire-sniping","Empire_LongbowGuard","Empire_LongbowGuard_PrimaryAttack",ECrownUnitTag.ShieldBearer,0),
                    ("empire-barbs","Empire_Spearman","Empire_Spearman_PrimaryAttack",ECrownUnitTag.CavalryOrFlying,3),
                    ("empire-aerial-combat","Shared_Falcon","Shared_Falcon_Claw",ECrownUnitTag.CavalryOrFlying,6),
                    ("empire-dive","Shared_Falcon","Shared_Falcon_Claw",ECrownUnitTag.ArchersOrMages,6),
                    ("republic-armor-shred","Republic_WarhammerInfantry","Republic_WarhammerInfantry_PrimaryAttack",ECrownUnitTag.Infantry,0),
                    ("republic-anti-magic-training","Empire_WyvernKnight","Empire_WyvernKnight_SwordAttack",ECrownUnitTag.Mage,3),
                    ("republic-close-shot","Republic_PistolCavalry","Republic_PistolCavalry_PrimaryAttack",ECrownUnitTag.Cavalry,0),
                    ("republic-trampling","Republic_PistolCavalry","Republic_PistolCavalry_Sabre",ECrownUnitTag.Infantry,0)};
                foreach(var spec in cases)
                {
                    var tech=DataApi.GetData<CrownTechnologyCsvData>(spec.Item1);string sid="technology-"+tech.Id;
                    var skill=DataApi.GetData<CrownSkillCsvData>(sid);string sourceId="skill:"+sid;
                    var map=new CrownMapDefinition{Id="tech-passive-test",Width=12,Height=12};
                    map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Anchor=new CrownCell(10,10)});
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=9876,
                        Armies=new[]{new CrownArmyState{Info={Faction=tech.Factions[0],Control=CrownPlayerControl.Local,OwnTurn=1,Team=0}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,OwnTurn=1,Team=1}}}};
                    states.Add(state);
                    var actor=CrownEconomyRules.AddUnit(state,spec.Item2,0,new CrownCell(2,2),false);
                    var enemy=CrownEconomyRules.AddUnit(state,spec.Item2,1,new CrownCell(4,2),false);
                    var before=new CrownAttackProfile(CrownBoardRules.UnitData(actor),spec.Item3);
                    int baseBonus=before.BonusForTag(spec.Item4);
                    if(tech.Id=="republic-armor-shred")
                        Check(CrownAttackRollRules.Resolve(before,CrownBoardRules.UnitData(enemy)).Advantage==0,"hammer locked against heavy armor");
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
                    if(tech.Id=="republic-armor-shred")
                    {
                        var light=DataApi.GetData<CrownUnitCsvData>("Empire_Swordsman");
                        var heavy=CrownBoardRules.UnitData(enemy);
                        var view=CrownAttackRollRules.Snapshot(profile);
                        Check(view.Resolve(light.Tags,targetBaseArmor:4).Advantage==0 && view.Resolve(heavy.Tags,targetBaseArmor:5).Advantage==1,
                            "hammer observation uses base armor even without shield tags");
                        var data=CrownAttackData.Create(profile,light,12);
                        try
                        {
                            Check(data.RollInfo.Advantage==0 && !data.Factors.Any(f=>f.SourceId==sourceId),"effective armor 12 does not qualify a shield bearer with base armor 4");
                            data.Build(profile,heavy,1);
                            Check(data.RollInfo.Advantage==1 && data.Factors.Any(f=>f.SourceId==sourceId && data.FactorApplies(f)),"effective armor 1 preserves the bonus against base armor 5");
                        }
                        finally{data.CollectToPool();}
                    }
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
