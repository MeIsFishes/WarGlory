using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;

namespace HighLevelWar.Editor
{
    /// <summary>Edit-mode checks against the authoritative production, technology and settlement paths.</summary>
    public static class CrownSupplyVerification
    {
        public static string RunImmediateConstruction()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            var authored=CrownMapEditingRules.Clone(DataApi.GetData<CrownMapCatalogData>().Find("anse-islands"));
            var definition=authored.Buildings.Find(x=>!x.Headquarters && x.SettlementMenu?.Routes.Count>0 && x.SettlementMenu.BonusKind==ECrownUnitBonusKind.None);
            var anchor=definition.Anchor;definition.Anchor=new CrownCell(6,6);
            for(int i=0;i<definition.Members.Count;i++)definition.Members[i]=new CrownCell(definition.Members[i].X-anchor.X+6,definition.Members[i].Y-anchor.Y+6);
            var map=new CrownMapDefinition{Id="immediate-construction",Width=16,Height=16};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=1,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(14,14)});
            map.Buildings.Add(definition);
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false,Phase=CrownPhase.Ready};
            for(int p=0;p<state.Armies.Length;p++)
            {
                var army=state.Armies[p];army.Info.Control=CrownPlayerControl.Local;army.Info.Team=p;
                army.Info.Faction=CrownFaction.Empire;army.Info.OwnTurn=1;army.Economy.Food=army.Economy.Gold=1000000;
            }
            foreach(var def in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=def.Id,Owner=def.Headquarters?def.Owner:0,Tier=1});
            var home=CrownTechnologyRules.Headquarters(state,0);
            var village=CrownBoardRules.Building(state,definition.Id);var stage=definition.SettlementMenu.Routes[0].Stages[0];
            var army0=state.Armies[0];
            try
            {
                CrownBoardRules.UpdateVisibility(state);
                int food=army0.Economy.Food,gold=army0.Economy.Gold;
                var action=new CrownAction{Kind=CrownActionKind.Construction,Player=0,Building=village.Id,ConstructionStageId=stage.Id};
                Check(CrownSettlementConstructionRules.Start(state,village,stage.Id)==LocApi.GetLocText("CROWN_CONSTRUCTION_NoProsperity") &&
                    village.UsedBuilds==0 && village.CompletedConstruction.Count==0 && army0.Economy.Food==food && army0.Economy.Gold==gold,"zero prosperity blocks construction before payment");
                village.Prosperity=1;
                CrownBattleLog.Begin(state,action);
                Check(CrownSettlementConstructionRules.Start(state,village,stage.Id)==null,"construction accepted");
                CrownBattleLog.Commit(state,action);
                Check(village.CompletedConstruction.Exists(x=>x.StageId==stage.Id) && village.UsedBuilds==1 && village.Order==CrownOrderKind.None,"stage and allowance committed immediately without an order");
                Check(state.Events.Count==0 && state.History.Count==1 && state.History[0].ForPlayer(0).Count>0,"completion logged without presentation events");
                Check(army0.Economy.Food==food-stage.Food && army0.Economy.Gold==gold-stage.Gold,"construction charged once");
                string recruitProblem=CrownEconomyRules.Recruit(state,village,"Empire_Spearman");
                Check(village.RecruitmentUsedThisTurn && recruitProblem==null,"construction leaves same-turn recruitment available: "+recruitProblem);
                CrownSettlementConstructionRules.ValidateState(state,village);
                Check(CrownEconomyRules.Recruit(state,home,"Empire_Spearman")==null,"headquarters recruits before upgrade");
                food=army0.Economy.Food;gold=army0.Economy.Gold;int ownTurn=army0.Info.OwnTurn;
                var rules=DataApi.GetData<CrownRulesData>();
                Check(CrownEconomyRules.Upgrade(state,home)==null,"recruitment does not prevent upgrading");
                Check(home.Tier==2 && home.Order==CrownOrderKind.None && home.Remaining==0 && army0.Info.OwnTurn==ownTurn,"headquarters tier advances immediately without an order or turn change");
                Check(army0.Economy.Food==food-rules.UpgradeFood[0] && army0.Economy.Gold==gold-rules.UpgradeGold[0] &&
                    state.Events.Exists(x=>x.Kind=="主城升级" && x.SubjectId==home.Id && x.HpAfter==2),"headquarters upgrade charges once and records its completion");
                home.RecruitmentUsedThisTurn=false;
                state.Units.Find(x=>CrownBoardRules.Footprint(x).Intersects(map.Buildings[0])).Cell=new CrownCell(3,3);
                CrownAttributeRules.SetPermanent(state,0,new CrownAttributeSource{Id="independent-batch",UnitId="Empire_Spearman",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.ProductionCount,Multiplier=3}}});
                int unitCount=state.Units.Count;
                Check(CrownEconomyRules.RecruitProblems(state,home,DataApi.GetData<CrownUnitCsvData>("Empire_Spearman")).Count==0,"upgrade does not lock recruitment preview");
                Check(CrownEconomyRules.Recruit(state,home,"Empire_Spearman")==null,"recruitment accepted during upgrade");
                Check(state.Units.Count==unitCount+3 && !state.Units.Exists(x=>state.Units.Exists(y=>x.Id!=y.Id && CrownBoardRules.Footprint(x).Overlaps(CrownBoardRules.Footprint(y)))),"entire batch deploys to distinct footprints during upgrade");
                Check(home.Tier==2 && home.Order==CrownOrderKind.None && home.Remaining==0,"recruitment preserves the completed upgrade");
                food=army0.Economy.Food;gold=army0.Economy.Gold;
                Check(CrownEconomyRules.Recruit(state,home,"Empire_Spearman")!=null && army0.Economy.Food==food && army0.Economy.Gold==gold,"recruitment quota still enforced without duplicate charges");
                Check(state.Units.TrueForAll(x=>x.Acted),"new recruits remain acted");
                village.RecruitmentUsedThisTurn=false;definition.SupplyCapacity=100000;
                foreach(var unit in state.Units)if(CrownBoardRules.Footprint(unit).Intersects(definition))unit.Cell=new CrownCell(4,4);
                CrownAttributeRules.SetPermanent(state,0,new CrownAttributeSource{Id="independent-batch",UnitId="Empire_Spearman",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.ProductionCount,Flat=1000,Multiplier=1}}});
                unitCount=state.Units.Count;
                Check(CrownEconomyRules.Recruit(state,village,"Empire_Spearman")!=null && !village.RecruitmentUsedThisTurn && army0.Economy.Food==food && army0.Economy.Gold==gold && state.Units.Count==unitCount,"insufficient batch deployment space leaves funds, quota and units unchanged");
            }
            finally
            {
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
                File.WriteAllText("AutoDoc/Temp/2026-11-05-ImmediateConstruction-Verification.txt",string.Join("\n",records));
            }
            return records.Count+" immediate construction and independent recruitment checks passed";
        }

        public static string RunProsperityTurnStart()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            var map=new CrownMapDefinition{Id="prosperity-timing-proof",Width=16,Height=16};
            map.Buildings.Add(new CrownBuildingDefinition{Id="h0",Headquarters=true,Owner=0,Tier=1,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="h1",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(13,13)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="v0",Owner=0,Tier=1,Anchor=new CrownCell(4,4)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="v1",Owner=1,Tier=1,Anchor=new CrownCell(10,10)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Owner=-1,Tier=1,Anchor=new CrownCell(7,7)});
            var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready};
            s.Armies[0].Info.Team=0;s.Armies[1].Info.Team=1;
            s.Armies[0].Info.Control=s.Armies[1].Info.Control=CrownPlayerControl.Local;
            foreach(var a in s.Armies){a.Economy.Food=100000;a.Economy.Gold=100000;}
            foreach(var d in map.Buildings)s.Buildings.Add(new CrownBuildingState{Id=d.Id,Owner=d.Owner,Tier=d.Tier});
            try
            {
                CrownEconomyRules.AddUnit(s,"Empire_Spearman",0,new CrownCell(7,7),false);
                var enemy=CrownEconomyRules.AddUnit(s,"Empire_Spearman",1,new CrownCell(14,14),false);
                CrownEconomyRules.BeginTurn(s);
                Check(s.Buildings[2].Prosperity==1 && s.Buildings[3].Prosperity==0,"first own BeginTurn grows only owned villages");
                Check(s.Buildings[0].Prosperity==0 && s.Buildings[4].Owner==-1 && s.Buildings[4].CapturePoints==1,"headquarters and neutral prosperity unchanged; capture advances at start");
                var error=CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.EndTurn,Player=0,Revision=s.Revision});
                Check(error==null && s.CurrentPlayer==1,"public EndTurn hands over to next player");
                Check(s.Buildings[2].Prosperity==1 && s.Buildings[3].Prosperity==1,"outgoing player's prosperity unchanged; incoming player's prosperity grows once");
                s.CurrentPlayer=0;s.Phase=CrownPhase.Ready;
                CrownEconomyRules.BeginTurn(s);
                Check(s.Buildings[2].Prosperity==2 && s.Buildings[4].CapturePoints==2,"next own BeginTurn advances prosperity and capture once");
                CrownEconomyRules.BeginTurn(s);
                Check(s.Buildings[4].Owner==0 && s.Buildings[4].Prosperity==0,"capture completion keeps new village at zero prosperity");
                CrownEconomyRules.BeginTurn(s);
                Check(s.Buildings[4].Prosperity==1 && s.Buildings[2].Prosperity==3,"captured village grows next own start and existing village respects cap");
                enemy.Cell=new CrownCell(4,4);s.Buildings[2].Prosperity=2;
                CrownEconomyRules.BeginTurn(s);
                Check(s.Buildings[2].Prosperity==1 && s.Buildings[2].Owner==0,"enemy pressure reduces prosperity at own start");
                CrownEconomyRules.BeginTurn(s);
                Check(s.Buildings[2].Prosperity==0 && s.Buildings[2].Owner==-1,"enemy pressure neutralizes exhausted undefended village at own start");
            }
            finally
            {
                foreach(var u in s.Units)u.CollectToPool();s.Units.Clear();
                File.WriteAllLines("AutoDoc/Temp/2026-11-05-ProsperityTurnStart-Verification.txt",records);
            }
            return string.Join("\n",records);
        }

        public static string RunRecruitmentAvailability()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            var map=new CrownMapDefinition{Id="recruitment-availability",Width=12,Height=12};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=3,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="village",Owner=0,Tier=1,Anchor=new CrownCell(5,5),SettlementTemplateId="anse-hospital"});
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready,Fog=false};
            state.Armies[0].Info.Control=CrownPlayerControl.Local;state.Armies[0].Info.Team=0;state.Armies[1].Info.Team=1;
            state.Armies[0].Economy.Food=state.Armies[0].Economy.Gold=1000000;
            foreach(var definition in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=definition.Id,Owner=definition.Owner,Tier=definition.Tier});
            var home=state.Buildings[0];var village=state.Buildings[1];
            try
            {
                var anse=DataApi.GetData<CrownMapCatalogData>().Find("anse-islands");
                Check(anse!=null && anse.Buildings.Count>0,"Anse Islands map exists");
                foreach(var definition in anse.Buildings)
                    Check(CrownEconomyRules.RecruitmentEnabled(definition),"Anse producer enabled: "+definition.Id);
                foreach(var faction in new[]{CrownFaction.Empire,CrownFaction.Republic,CrownFaction.Goblin})
                {
                    state.Armies[0].Info.Faction=faction;
                    foreach(var unit in CrownFactionCsvData.Get(faction).Roster())
                    {
                        for(int formerTier=1;formerTier<=2;formerTier++)
                        {
                            village.Tier=map.Buildings[1].Tier=formerTier;
                            village.RecruitmentUsedThisTurn=false;
                            var problems=CrownEconomyRules.RecruitProblems(state,village,unit);
                            Check(problems.Count==0,"availability independent of settlement tier: "+faction+"/"+unit.Id+"/"+formerTier+" "+string.Join(";",problems));
                            Check(CrownEconomyRules.Recruit(state,village,unit.Id)==null,"authoritative recruitment: "+unit.Id+"/"+formerTier);
                            Check(village.RecruitmentUsedThisTurn && state.Units.Exists(u=>u.UnitId==unit.Id),"immediate deployment and turn quota: "+unit.Id+"/"+formerTier);
                            foreach(var produced in state.Units)produced.CollectToPool();state.Units.Clear();
                        }
                    }
                }
                state.Armies[0].Info.Faction=CrownFaction.Empire;village.RecruitmentUsedThisTurn=false;
                var data=DataApi.GetData<CrownUnitCsvData>("Empire_LongbowGuard");
                var template=DataApi.GetData<CrownSettlementTemplateCsvData>("anse-hospital");
                template.RecruitmentEnabled=false;
                string disabled=LocApi.GetLocText("CROWN_RECRUIT_DISABLED");
                Check(CrownEconomyRules.RecruitProblems(state,village,data).Contains(disabled),"disabled producer rejected by availability");
                int food=state.Armies[0].Economy.Food,gold=state.Armies[0].Economy.Gold;
                Check(CrownEconomyRules.Recruit(state,village,data.Id)==disabled,"disabled producer rejected by command");
                Check(food==state.Armies[0].Economy.Food && gold==state.Armies[0].Economy.Gold && !village.RecruitmentUsedThisTurn,"rejection consumes no resources or quota");
                template.RecruitmentEnabled=true;
                home.Tier=1;
                Check(CrownEconomyRules.RecruitProblems(state,village,data).Count>0 && CrownEconomyRules.Recruit(state,village,data.Id)!=null,"global headquarters unlock remains independent");
                home.Tier=3;state.Armies[0].Economy.Food=state.Armies[0].Economy.Gold=0;
                Check(CrownEconomyRules.RecruitProblems(state,village,data).Count>0 && CrownEconomyRules.Recruit(state,village,data.Id)!=null,"resource requirements remain enforced");
            }
            finally
            {
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
                File.WriteAllText("AutoDoc/Temp/2026-11-01-SettlementProduction-Verification.txt",string.Join("\n",records));
            }
            return records.Count+" recruitment availability checks passed";
        }
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool result,string name)
            {if(!result)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            var map=new CrownMapDefinition{Id="supply-verification",Width=12,Height=12};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=3,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="village",Owner=0,Tier=3,Anchor=new CrownCell(3,3),SupplyCapacity=10});
            map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Anchor=new CrownCell(10,10)});
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready,Fog=false};
            state.Armies[0].Info.Faction=CrownFaction.Republic;state.Armies[0].Info.Control=CrownPlayerControl.Local;
            state.Armies[0].Info.Team=0;state.Armies[1].Info.Team=1;state.Armies[1].Info.Faction=CrownFaction.Empire;
            state.Armies[0].Economy.Food=state.Armies[0].Economy.Gold=10000;
            foreach(var definition in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=definition.Id,Owner=definition.Owner,Tier=definition.Tier});
            var home=state.Buildings[0];var village=state.Buildings[1];
            try
            {
                foreach(var row in DataApi.GetEnumerator<CrownUnitCsvData>())Check(row.IsSummon?row.Supply==0:row.Supply>0,"valid supply: "+row.Id);
                var rules=DataApi.GetData<CrownRulesData>();
                for(int tier=1;tier<=rules.HeadquartersSupply.Length;tier++)
                {home.Tier=tier;Check(CrownEconomyRules.SupplyCapacity(state,0)==rules.HeadquartersSupply[tier-1]+map.Buildings[1].SupplyCapacity,"headquarters tier "+tier+" plus settlement capacity");}
                village.Owner=-1;Check(CrownEconomyRules.SupplyCapacity(state,0)==rules.HeadquartersSupply[home.Tier-1],"neutral settlement grants no capacity");
                village.Owner=0;home.Tier=3;
                Check(CrownEconomyRules.SupplyText(0)=="0" && CrownEconomyRules.SupplyText(5)=="5" && CrownEconomyRules.SupplyText(123)=="123","supply text contains whole population only");
                foreach(var definition in DataApi.GetEnumerator<CrownUnitCsvData>())
                {
                    if((definition.Tags & ECrownUnitTag.Hero)==0)continue;
                    Check(((ICrownUnitStats)definition).Supply==CrownHeroRules.Supply,"hero base supply is fixed: "+definition.Id);
                    var hero=CrownEconomyRules.AddUnit(state,definition.Id,0,new CrownCell(5,5),false);
                    try
                    {
                        Check(CrownEconomyRules.SupplyUsed(state,0)==CrownHeroRules.Supply,"living hero supply agrees with preview");
                        hero.Hp=0;
                        Check(CrownEconomyRules.SupplyUsed(state,0)==0,"dead hero releases fixed supply");
                        home.Order=CrownOrderKind.Recruit;home.UnitId=definition.Id;home.ProductionRemaining=home.ProductionTotal=1;home.Remaining=1;
                        Check(CrownEconomyRules.SupplyUsed(state,0)==CrownHeroRules.Supply,"pending hero reserves fixed supply");
                    }
                    finally
                    {
                        home.Order=CrownOrderKind.None;home.UnitId=null;home.ProductionRemaining=home.ProductionTotal=home.Remaining=0;
                        state.Units.Remove(hero);hero.CollectToPool();
                    }
                }
                var militia=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",0,new CrownCell(3,3),false);
                int baseSupply=DataApi.GetData<CrownUnitCsvData>(militia.UnitId).Supply;
                state.Armies[home.Owner].Progression.Research.TechnologyId="republic-civic-duty";CrownTechnologyRules.Complete(state,home);
                int reduced=CrownAttributeRules.ForPlayer(state,0,militia.UnitId).Supply;
                Check(reduced==baseSupply-1,"civic duty subtracts exactly one population");
                Check(CrownBoardRules.UnitData(militia).Supply==reduced,"civic duty keeps existing militia and configured recruit supply consistent");
                Check(CrownAttributeRules.ForPlayer(state,0,militia.UnitId).Supply==reduced,"civic duty changes future recruits");
                foreach(string id in new[]{"Republic_SwordMilitia","Republic_CrossbowMilitia","Republic_CitizenCavalry"})
                    Check(CrownAttributeRules.ForPlayer(state,0,id).Supply==DataApi.GetData<CrownUnitCsvData>(id).Supply-1,"civic duty flat reduction includes "+id);
                var rounding=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",1,new CrownCell(8,8),false);
                Check(CrownBoardRules.UnitData(rounding).Supply==baseSupply,"other player does not receive civic duty");
                for(int population=1;population<=6;population++)
                {
                    CrownAttributeRules.SetTemporary(rounding,new CrownAttributeSource{Id="supply-rounding-a",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Supply,Flat=population-baseSupply,Multiplier=1.3}}});
                    Check(CrownBoardRules.UnitData(rounding).Supply==(int)decimal.Floor(population*1.3m),"population multiplier floors whole units at base "+population);
                }
                CrownAttributeRules.SetTemporary(rounding,new CrownAttributeSource{Id="supply-rounding-b",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Supply,Multiplier=.8}}});
                Check(CrownBoardRules.UnitData(rounding).Supply==6,"stacked population modifiers floor only once");
                CrownAttributeRules.SetTemporary(rounding,new CrownAttributeSource{Id="supply-rounding-c",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Supply,Flat=-100,Multiplier=1}}});
                Check(CrownBoardRules.UnitData(rounding).Supply==0,"population cannot become negative");
                state.Armies[home.Owner].Progression.Research.TechnologyId="republic-town-garrison";CrownTechnologyRules.Complete(state,home);
                Check(CrownCombatRules.Armor(state,militia)==CrownBoardRules.UnitData(militia).Armor+CrownBoardRules.BuildingArmor(state,militia),"settlement combat armor includes configured building armor");
                Check(CrownCombatRules.Armor(state,militia,new CrownCell(4,3))==CrownBoardRules.UnitData(militia).Armor,"town garrison disappears outside settlement");
                militia.Cell=new CrownCell(1,1);
                Check(CrownBoardRules.BuildingArmor(state,militia)==DataApi.GetData<CrownRulesData>().VillageArmor,"headquarters is excluded from town garrison bonus");
                militia.Cell=new CrownCell(3,3);
                village.Owner=1;
                Check(CrownBoardRules.BuildingArmor(state,militia)==0,"enemy settlement gives no garrison armor");village.Owner=0;
                Check(CrownEconomyRules.SupplyUsed(state,0)==reduced,"living supply includes technology modifiers");
                state.Armies[home.Owner].Progression.Research.TechnologyId="republic-enlistment";CrownTechnologyRules.Complete(state,home);
                Check(CrownBoardRules.UnitData(militia).Supply==reduced,"enlistment excludes militia");
                var heavy=CrownAttributeRules.ForPlayer(state,0,"Republic_Halberdier");
                Check(heavy.Supply==(int)decimal.Floor(DataApi.GetData<CrownUnitCsvData>(heavy.Id).Supply*1.3m),"enlistment recruit preview uses floor");
                string supplyDetails=CrownAttributeRules.Describe(heavy,ECrownAttribute.Supply);
                Check(supplyDetails.Contains("+30%") && !supplyDetails.Contains("1.3"),"population tooltip uses integer result and percentage modifier");
                home.Order=CrownOrderKind.Recruit;home.UnitId=heavy.Id;home.ProductionRemaining=home.ProductionTotal=2;home.Remaining=1;
                Check(CrownEconomyRules.SupplyUsed(state,0)==reduced+2L*heavy.Supply,"pending production reserves each individual");
                Check(CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.CancelOrder,Player=0,Revision=state.Revision,Building=home.Id})==null,"cancel accepted");
                state.Phase=CrownPhase.Ready;
                Check(CrownEconomyRules.SupplyUsed(state,0)==reduced,"cancel releases production supply");
                home.RecruitmentUsedThisTurn=false;
                home.Tier=3;
                CrownAttributeRules.SetPermanent(state,0,new CrownAttributeSource{Id="batch-production",UnitId="Republic_Halberdier",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.ProductionCount,Multiplier=2}}});
                heavy=CrownAttributeRules.ForPlayer(state,0,"Republic_Halberdier");
                long before=CrownEconomyRules.SupplyUsed(state,0);
                Check(CrownEconomyRules.Recruit(state,home,"Republic_Halberdier")==null,"instant production accepted");
                long reserved=CrownEconomyRules.SupplyUsed(state,0);
                Check(reserved==before+(long)heavy.Supply*heavy.ProductionCount,"actual accepted production reserves full batch");
                Check(home.Order==CrownOrderKind.None && CrownEconomyRules.SupplyUsed(state,0)==reserved,"deployment transfers reservation without double counting");
                Check(state.Units.FindAll(u=>u.Owner==0 && u.UnitId==heavy.Id).Count==heavy.ProductionCount,"technology batch count reserves and deploys all members");
                var empireHome=state.Buildings[2];empireHome.Tier=3;
                var swordsman=CrownEconomyRules.AddUnit(state,"Empire_Swordsman",1,new CrownCell(7,7),false);
                var swordsmanBase=DataApi.GetData<CrownUnitCsvData>(swordsman.UnitId);
                state.Armies[empireHome.Owner].Progression.Research.TechnologyId="empire-supplies";CrownTechnologyRules.Complete(state,empireHome);
                var discounted=CrownAttributeRules.ForPlayer(state,1,swordsman.UnitId);
                Check(discounted.Food==(int)Math.Round(swordsmanBase.Food*.85m,MidpointRounding.AwayFromZero) && discounted.Gold==(int)Math.Round(swordsmanBase.Gold*.85m,MidpointRounding.AwayFromZero),"supplies reduces infantry food and gold by fifteen percent");
                Check(discounted.Supply==swordsmanBase.Supply && CrownBoardRules.UnitData(swordsman).Supply==swordsmanBase.Supply,"supplies no longer modifies population");
                Check(CrownBoardRules.UnitData(swordsman).Food==discounted.Food && CrownBoardRules.UnitData(swordsman).Gold==discounted.Gold,"supplies preview and existing unit costs agree");
                var cavalry=DataApi.GetData<CrownUnitCsvData>("Empire_ScoutCavalry");
                Check(CrownAttributeRules.ForPlayer(state,1,cavalry.Id).Food==cavalry.Food && CrownAttributeRules.ForPlayer(state,1,cavalry.Id).Gold==cavalry.Gold,"supplies excludes non-infantry");
                Check(CrownAttributeRules.ForPlayer(state,0,swordsman.UnitId).Food==swordsmanBase.Food,"supplies does not discount another player");
                state.CurrentPlayer=1;state.Armies[1].Economy.Food=state.Armies[1].Economy.Gold=10000;
                Check(CrownEconomyRules.Recruit(state,empireHome,swordsman.UnitId)==null,"discounted infantry recruitment accepted");
                Check(state.Armies[1].Economy.Food==10000-discounted.Food && state.Armies[1].Economy.Gold==10000-discounted.Gold,"actual recruitment charges discounted food and gold");
                state.CurrentPlayer=0;
                village.Owner=0;
                state.Armies[0].Info.OwnTurn=2;
                var forecast=CrownEconomyRules.PreviewNextTurn(state,0);
                CrownEconomyRules.BeginTurn(state);
                Check(state.Armies[0].Economy.Food==forecast.Food && state.Armies[0].Economy.Gold==forecast.Gold,"next-turn settlement matches forecast");
            }
            finally
            {
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
            }
            string report=string.Join("\n",records);
            File.WriteAllText("AutoDoc/Temp/2026-10-31-IntegerSupply-Verification.txt",report);
            return records.Count+" checks passed";
        }
        public static string RunIndependentResearch()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            var map=new CrownMapDefinition{Id="independent-research",Width=12,Height=12};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=2,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=2,Anchor=new CrownCell(10,10)});
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false,Phase=CrownPhase.Ready};
            for(int p=0;p<2;p++)
            {
                var a=state.Armies[p];a.Info.Control=CrownPlayerControl.Local;a.Info.Team=p;a.Info.Faction=CrownFaction.Republic;
                a.Economy.Food=a.Economy.Gold=100000;a.Info.OwnTurn=1;
            }
            foreach(var def in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=def.Id,Owner=def.Owner,Tier=def.Tier});
            var home=state.Buildings[0];var army=state.Armies[0];
            var technology=DataApi.GetData<CrownTechnologyCsvData>("republic-civic-duty");
            var other=DataApi.GetData<CrownTechnologyCsvData>("republic-town-garrison");
            try
            {
                CrownBoardRules.UpdateVisibility(state);
                CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",1,new CrownCell(9,9),false);
                Check(CrownEconomyRules.Recruit(state,home,"Republic_SpearMilitia")==null,"headquarters recruitment accepted");
                Check(home.RecruitmentUsedThisTurn && home.Order==CrownOrderKind.None,"instant recruitment consumes only the turn recruitment quota");
                int food=army.Economy.Food,gold=army.Economy.Gold;
                Check(CrownTechnologyRules.Problems(state,0,technology).Count==0 && CrownTechnologyRules.Start(state,home,technology.Id)==null,"research accepted after headquarters recruitment");
                Check(home.Order==CrownOrderKind.None && home.RecruitmentUsedThisTurn,"research leaves headquarters order and recruitment quota unchanged");
                Check(army.Economy.Food==food-technology.Food && army.Economy.Gold==gold-technology.Gold,"research charges configured cost once");
                food=army.Economy.Food;gold=army.Economy.Gold;
                Check(CrownTechnologyRules.Start(state,home,technology.Id)!=null && CrownTechnologyRules.Start(state,home,other.Id)!=null,"active player research slot rejects duplicate and parallel research");
                Check(army.Economy.Food==food && army.Economy.Gold==gold && army.Progression.Research.TechnologyId==technology.Id,"rejected research preserves funds and pending technology");
                Check(CrownTechnologyRules.StatusLabel(state,0,other)==LocApi.GetLocText("CROWN_RESEARCH_BUSY"),"status reports research slot rather than headquarters occupancy");
                CrownTechnologyRules.Advance(state,0);
                Check(!CrownTechnologyRules.Completed(army,technology.Id) && army.Progression.Research.Remaining==technology.Turns,"research does not advance during submission turn");
                home.RecruitmentUsedThisTurn=false;
                state.Units.Find(u=>u.Owner==0).Cell=new CrownCell(3,3);
                Check(CrownEconomyRules.Recruit(state,home,"Republic_SpearMilitia")==null && army.Progression.Research.TechnologyId==technology.Id,"headquarters recruits while research is active");
                home.RecruitmentUsedThisTurn=false;
                // A saved battle can still contain a paid upgrade order from the old turn-based flow.
                var rules=DataApi.GetData<CrownRulesData>();
                home.Order=CrownOrderKind.Upgrade;home.Remaining=1;home.SubmittedTurn=army.Info.OwnTurn;
                home.PaidFood=rules.UpgradeFood[1];home.PaidGold=rules.UpgradeGold[1];
                army.Economy.Food-=home.PaidFood;army.Economy.Gold-=home.PaidGold;
                int remaining=home.Remaining,submitted=home.SubmittedTurn,paidFood=home.PaidFood,paidGold=home.PaidGold;
                Check(CrownTechnologyRules.Cancel(state,"stale-technology")!=null && army.Progression.Research.TechnologyId==technology.Id,"stale research cancellation cannot remove the active research");
                Check(CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.CancelOrder,Player=0,Revision=state.Revision,Building=home.Id,TechnologyId=technology.Id})==null,"technology cancellation routes through normal commands");
                state.Phase=CrownPhase.Ready;
                Check(army.Progression.Research.TechnologyId==null && home.Order==CrownOrderKind.Upgrade && home.Remaining==remaining && home.SubmittedTurn==submitted && home.PaidFood==paidFood && home.PaidGold==paidGold,"cancelling research preserves headquarters upgrade progress and payments");
                Check(army.Economy.Food==food-DataApi.GetData<CrownUnitCsvData>("Republic_SpearMilitia").Food-paidFood && army.Economy.Gold==gold-DataApi.GetData<CrownUnitCsvData>("Republic_SpearMilitia").Gold-paidGold,"cancelled research does not refund payment");
                Check(CrownTechnologyRules.Start(state,home,technology.Id)==null,"research starts while headquarters upgrade is active");
                Check(home.Order==CrownOrderKind.Upgrade && home.Remaining==remaining && home.PaidFood==paidFood && home.PaidGold==paidGold,"starting research cannot overwrite upgrade order");
                Check(CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.CancelOrder,Player=0,Revision=state.Revision,Building=home.Id})==null,"headquarters order cancellation accepted during research");
                state.Phase=CrownPhase.Ready;
                Check(home.Order==CrownOrderKind.None && army.Progression.Research.TechnologyId==technology.Id,"cancelling headquarters order preserves research");
                var frame=ObjectPool<CrownPresentation.KnowledgeFrame>.Alloc();
                try
                {
                    frame.Read(state,-1);
                    int before=frame.State.Armies[0].Progression.Research.Remaining;
                    army.Progression.Research.Remaining++;
                    Check(frame.State.Armies[0].Progression.Research.TechnologyId==technology.Id && frame.State.Armies[0].Progression.Research.Remaining==before,"presentation research snapshot owns a value copy");
                    army.Progression.Research.Remaining--;
                }
                finally{frame.CollectToPool();}
                Check(CrownEconomyRules.Upgrade(state,home)==null && home.Tier==3 && home.Order==CrownOrderKind.None,
                    "headquarters upgrades immediately with active research");
                state.CurrentPlayer=1;CrownEconomyRules.BeginTurn(state);
                Check(army.Progression.Research.Remaining==technology.Turns && !CrownTechnologyRules.Completed(army,technology.Id),"opponent turn does not advance research");
                state.CurrentPlayer=0;
                var blocker=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",1,new CrownCell(1,1),false);
                CrownEconomyRules.BeginTurn(state);
                Check(army.Progression.Research.TechnologyId==technology.Id && army.Progression.Research.Remaining==technology.Turns && army.Progression.Research.PauseReason!=null,"enemy occupation still pauses research");
                state.Units.Remove(blocker);blocker.CollectToPool();
                CrownEconomyRules.BeginTurn(state);
                Check(CrownTechnologyRules.Completed(army,technology.Id) && army.Progression.Research.TechnologyId==null,"own turn completes and clears independent research");
                Check(home.Tier==3 && home.Order==CrownOrderKind.None,"research completion leaves the upgraded headquarters intact");
                food=army.Economy.Food;gold=army.Economy.Gold;
                Check(CrownTechnologyRules.Start(state,home,technology.Id)!=null && army.Economy.Food==food && army.Economy.Gold==gold,"completed research cannot be paid for again");
                Check(CrownTechnologyRules.Start(state,home,other.Id)==null,"completed research releases the player research slot");
                state.CurrentPlayer=1;
                Check(CrownTechnologyRules.Start(state,state.Buildings[1],other.Id)==null && army.Progression.Research.TechnologyId==other.Id,"players own separate research slots");
                state.CurrentPlayer=0;CrownActionRules.Retire(state,0);
                Check(army.Progression.Research.TechnologyId==null && state.Armies[1].Progression.Research.TechnologyId==other.Id,"defeat clears only the defeated player's research");
            }
            finally
            {
                CrownResourceRules.Release(state);CrownBattleLog.Abort(state);
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
                File.WriteAllText("AutoDoc/Temp/2026-11-01-IndependentResearch-Verification.txt",string.Join("\n",records));
            }
            return records.Count+" independent research checks passed";
        }
        public static string RunResourceEvents()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            var map=new CrownMapDefinition{Id="resource-events-verification",Width=12,Height=12};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=3,Anchor=new CrownCell(1,1)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="village",Owner=0,Tier=3,Anchor=new CrownCell(3,3),SupplyCapacity=100,Food=20,Gold=10});
            map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=3,Anchor=new CrownCell(10,10)});
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready,Fog=false,RandomState=123};
            for(int p=0;p<2;p++){state.Armies[p].Info.Control=CrownPlayerControl.Local;state.Armies[p].Info.Team=p;state.Armies[p].Economy.Food=10000+p;state.Armies[p].Economy.Gold=9000+p;}
            state.Armies[0].Info.Faction=CrownFaction.Republic;state.Armies[1].Info.Faction=CrownFaction.Empire;
            foreach(var def in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=def.Id,Owner=def.Owner,Tier=def.Tier});
            var home=state.Buildings[0];
            var militia=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",0,new CrownCell(3,3),false);
            var enemy=CrownEconomyRules.AddUnit(state,"Empire_Swordsman",1,new CrownCell(4,3),false);
            militia.Shield=0;enemy.Shield=0;
            CrownBoardRules.UpdateVisibility(state);CrownResourceRules.Initialize(state);
            int changes=0,enemyChanges=0,observerChanges=0,invalidations=0;
            var listener=new ListenableItemListener(state.Armies[0].Economy.Resources,(int)EListenableVariableEvent.Dirty,_=>changes++);
            var enemyListener=new ListenableItemListener(state.Armies[1].Economy.Resources,(int)EListenableVariableEvent.Dirty,_=>enemyChanges++);
            var observerListener=new ListenableItemListener(state.ResourceObserver,(int)EListenableVariableEvent.Dirty,_=>observerChanges++);
            var invalidListener=new ListenableItemListener(state.Armies[0].Economy.Resources,(int)EListenableVariableEvent.Invalid,_=>invalidations++);
            listener.AddListener();enemyListener.AddListener();observerListener.AddListener();invalidListener.AddListener();
            var battle=new CrownBattleComponent{State=state};
            try
            {
                var initial=state.Armies[0].Economy.Resources.Value;
                Check(initial.Food==10000 && initial.Gold==9000 && state.Armies[1].Economy.Resources.Value.Food==10001,"each player owns independent saved balances");
                Check(initial.SupplyUsed==CrownBoardRules.UnitData(militia).Supply && initial.SupplyCapacity>0,"initial population stored as integers");
                Check(CrownEconomyRules.SupplyUsed(state,0)==initial.SupplyUsed && CrownEconomyRules.PreviewNextTurn(state,0).Food==initial.Forecast.Food,"runtime resource queries use committed values");
                CrownResourceRules.Changed(state);CrownResourceRules.Changed(state);
                Check(changes==0 && enemyChanges==0,"unchanged totals do not emit dirty notifications");
                for(int i=0;i<10;i++)battle.Changed.SetValue(i+1);
                Check(changes==0 && enemyChanges==0,"board refresh notifications leave resource data unchanged");
                Check(CrownEconomyRules.Recruit(state,home,"Republic_WarhammerInfantry")==null,"recruit order accepted");
                var recruit=state.Units.Find(u=>u.Owner==0 && u.UnitId=="Republic_WarhammerInfantry");
                Check(recruit!=null && home.Order==CrownOrderKind.None,"high-tier recruitment deploys immediately");
                int reserved=state.Armies[0].Economy.Resources.Value.SupplyUsed;
                Check(reserved==initial.SupplyUsed+CrownBoardRules.UnitData(recruit).Supply,"instant production counts deployed population once");
                Check(changes==1 && enemyChanges==0,"recruitment publishes one notification only to affected player");
                CrownCombatRules.ApplyAreaDamage(state,enemy.Id,1,recruit,int.MaxValue,null);
                Check(state.Armies[0].Economy.Resources.Value.SupplyUsed==initial.SupplyUsed && changes==2,"death releases recruited population by notification");
                state.Phase=CrownPhase.Ready;
                int before=changes;
                Check(CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.EndTurn,Player=0,Revision=-1})!=null && changes==before,"rejected command does not publish resources");
                state.Armies[home.Owner].Progression.Research.TechnologyId="republic-civic-duty";
                CrownTechnologyRules.Complete(state,home);
                Check(state.Armies[0].Economy.Resources.Value.SupplyUsed==CrownBoardRules.UnitData(militia).Supply && state.Armies[0].Economy.Resources.Value.SupplyUsed<initial.SupplyUsed,"technology completion updates existing population");
                Check(changes==before+1,"technology and nested attribute changes publish once");
                before=changes;
                int population=state.Armies[0].Economy.Resources.Value.SupplyUsed;
                CrownAttributeRules.SetTemporary(militia,new CrownAttributeSource{Id="resource-events-supply",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Supply,Flat=1,Multiplier=1}}});
                Check(changes==before+1 && state.Armies[0].Economy.Resources.Value.SupplyUsed==population+1,"temporary attribute changes update saved population");
                CrownAttributeRules.RemoveTemporary(militia,"resource-events-supply");
                Check(changes==before+2 && state.Armies[0].Economy.Resources.Value.SupplyUsed==population,"removing attribute source restores saved population");
                var healthy=state.Armies[0].Economy.Resources.Value;
                before=changes;
                CrownCombatRules.ApplyAreaDamage(state,enemy.Id,1,militia,Math.Max(1,militia.Hp/2),null);
                Check(militia.Hp<CrownBoardRules.UnitData(militia).Hp && changes==before+1,"damage publishes resource forecast after settlement");
                var wounded=state.Armies[0].Economy.Resources.Value;
                Check(wounded.Forecast.RepairFood>healthy.Forecast.RepairFood || wounded.Forecast.RepairGold>healthy.Forecast.RepairGold,"injury on own settlement updates repair forecast");
                // Moving a wounded unit off its own settlement changes the saved repair forecast.
                CrownPresentation.Capture(battle);before=changes;
                var moveError=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Wait,Player=0,Revision=state.Revision,Unit=militia.Id,Destination=new CrownCell(3,4),Path=new List<CrownCell>{new CrownCell(3,4)}});
                Check(moveError==null && state.Armies[0].Economy.Resources.Value.Forecast.RepairFood==0 && state.Armies[0].Economy.Resources.Value.Forecast.RepairGold==0 && changes==before+1,"movement off repair settlement updates forecast once");
                CrownPresentation.Tick(battle,0,true);
                CrownPresentation.Capture(battle);before=changes;
                moveError=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Wait,Player=0,Revision=state.Revision,Unit=militia.Id,Destination=new CrownCell(3,3),Path=new List<CrownCell>{new CrownCell(3,3)}});
                Check(moveError==null && changes==before+1 && state.Armies[0].Economy.Resources.Value.Forecast.RepairFood==wounded.Forecast.RepairFood,"returning to repair settlement restores saved forecast");
                CrownPresentation.Tick(battle,0,true);
                CrownHealingRules.ApplyArea(state,militia.Id,militia,int.MaxValue);
                Check(state.Armies[0].Economy.Resources.Value.Forecast.RepairFood==healthy.Forecast.RepairFood && state.Armies[0].Economy.Resources.Value.Forecast.RepairGold==healthy.Forecast.RepairGold,"healing updates repair forecast");
                before=changes;CrownActionRules.SettleVillageProsperity(state,0);
                Check(changes==before+1 && state.Armies[0].Economy.Resources.Value.NetFood>healthy.NetFood,"settlement prosperity updates stored income");
                var beforeTechnology=state.Armies[0].Economy.Resources.Value;
                var incomeTech=new List<CrownTechnologyCsvData>(DataApi.GetEnumerator<CrownTechnologyCsvData>()).Find(t=>t.Faction==CrownFaction.Republic && !t.Placeholder && !state.Armies[0].Progression.CompletedTechnologies.Contains(t.Id) &&
                    (t.Responses.Has(ECrownTaskResponse.GlobalIncome) || t.Responses.Has(ECrownTaskResponse.VillageIncome)));
                Check(incomeTech!=null,"real income technology fixture exists");
                state.Armies[home.Owner].Progression.Research.TechnologyId=incomeTech.Id;
                before=changes;CrownTechnologyRules.Complete(state,home);
                Check(changes==before+1 && (state.Armies[0].Economy.Resources.Value.NetFood!=beforeTechnology.NetFood || state.Armies[0].Economy.Resources.Value.NetGold!=beforeTechnology.NetGold),"income technology updates saved forecast");
                // AI spectators follow the active army, including presentation, without reading knowledge snapshots.
                state.Armies[0].Info.Control=state.Armies[1].Info.Control=CrownPlayerControl.RoleAi;
                state.CurrentPlayer=1;CrownResourceRules.UpdateObserver(state);
                Check(state.ResourceObserver.Value==1 && observerChanges==1,"spectator switches resource subscription to active AI");
                CrownPresentation.Capture(battle);
                enemy.Acted=false;
                var attackError=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Attack,Player=1,Revision=state.Revision,Unit=enemy.Id,Target=militia.Id,Destination=enemy.Cell,Path=new List<CrownCell>()});
                Check(attackError==null,"AI attack commits before presentation: "+attackError);
                Check(state.Phase==CrownPhase.Presenting && battle.VisualKnowledge.State.Units.Count==0,"attack uses a knowledge-only visual snapshot");
                var committed0=state.Armies[0].Economy.Resources.Value;var committed1=state.Armies[1].Economy.Resources.Value;
                int presentationChanges=changes,enemyPresentationChanges=enemyChanges;
                Check(committed1.SupplyUsed>0 && committed1.Food==state.Armies[1].Economy.Food && committed1.Gold==state.Armies[1].Economy.Gold,"AI attack retains authoritative balances and population");
                for(int tick=0;state.Phase==CrownPhase.Presenting && tick<10000;tick++)CrownPresentation.Tick(battle,.1f,false);
                Check(state.Phase!=CrownPhase.Presenting,"normal attack playback completes without skipping");
                Check(changes==presentationChanges && enemyChanges==enemyPresentationChanges && state.Armies[0].Economy.Resources.Value.Equals(committed0) && state.Armies[1].Economy.Resources.Value.Equals(committed1),"playing and completing an attack cannot overwrite committed resources");
                state.CurrentPlayer=0;CrownResourceRules.UpdateObserver(state);
                Check(state.ResourceObserver.Value==0 && observerChanges==2,"spectator can rebind back to the previous army");
                int savedCapacity=state.Armies[1].Economy.Resources.Value.SupplyCapacity;
                CrownActionRules.Retire(state,1);
                Check(savedCapacity>0 && state.Armies[1].Economy.Resources.Value.SupplyUsed==0 && state.Armies[1].Economy.Resources.Value.SupplyCapacity==0,"defeat removes units and building capacity in one commit");
                state.Armies[0].Info.Control=CrownPlayerControl.Local;state.Armies[0].Info.OwnTurn=1;
                var next=state.Armies[0].Economy.Resources.Value.Forecast;
                before=changes;CrownEconomyRules.BeginTurn(state);
                Check(state.Armies[0].Economy.Food==next.Food && state.Armies[0].Economy.Gold==next.Gold,"turn settlement matches saved forecast");
                Check(changes==before+1 && state.Armies[0].Economy.Resources.Value.Food==state.Armies[0].Economy.Food,"turn income and repair publish one final balance");
                CrownResourceRules.Release(state);
                Check(invalidations==1,"battle disposal invalidates resource subscriptions");
                int finalChanges=changes;CrownResourceRules.Initialize(state);
                Check(changes==finalChanges,"released listeners do not survive battle reinitialization");
            }
            finally
            {
                CrownPresentation.ClearSnapshot(battle);CrownResourceRules.Release(state);CrownBattleLog.Abort(state);
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
                listener.TryRemoveListener();listener.ReleaseInfo();enemyListener.TryRemoveListener();enemyListener.ReleaseInfo();
                observerListener.TryRemoveListener();observerListener.ReleaseInfo();invalidListener.TryRemoveListener();invalidListener.ReleaseInfo();
                File.WriteAllText("AutoDoc/Temp/2026-11-01-ResourceEvents-Verification.txt",string.Join("\n",records));
            }
            return records.Count+" resource event checks passed";
        }

    }
}
