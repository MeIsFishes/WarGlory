using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownFoldBayVerification
    {
        private const string Output="AutoDoc/Temp/FoldBayRiverChecks/";
        private static void Check(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException(message);
        }

        public static string Run(bool render=true)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var map=catalog.Find("fold-bay");
            Check(map!=null && map.Width==24 && map.Height==22 && map.Buildings.Count==11,"Board dimensions");
            CrownMapAuthoringValidation.Validate(catalog);
            var session=new CrownMapEditorComponent();
            CrownMapEditingRules.Open(session,map,true);
            var storage=new CrownCustomMapStorage(Output+"EditorRoundTrip");
            storage.SaveDraft(session.Draft);
            var reloaded=storage.Load(session.Draft.Id,false);
            var published=CrownCustomMapStorage.BuildPublishedMap(reloaded,catalog);
            Check(published.Buildings.Count==11 && published.Units.Count==9 && published.Buildings.Any(b=>b.Id=="town" &&
                b.Members.Count==11 && b.SettlementMenu.Routes[0].Stages.Count==2),"Editor round trip");
            var portTemplate=DataApi.GetData<CrownSettlementTemplateCsvData>("fold-bay-village");
            Check(portTemplate.BuildLimit==1 && portTemplate.ConstructionRouteLimit==1 &&
                portTemplate.ConstructionVisualIds.Single()=="bay-port" && portTemplate.BuildSlots.Length==1,"Port template");
            foreach(var board in new[]{map,published})
            {
                var menu=board.Buildings.Single(b=>b.Id=="village").SettlementMenu;
                var route=menu.Routes.Single();
                Check(menu.MaxRoutes==1 && route.Id=="bay-port" && route.Stages.Single().VisualId=="bay-port","Port only");
            }
            var setup=CrownSetupRules.CreateDefault();
            CrownSetupRules.ChangeMap(setup,map);
            Check(setup.FirstPlayer==0 && setup.Players.All(p=>p.Enabled) && setup.Players.Select(p=>p.Team).SequenceEqual(new[]{1,2,2}),"Team defaults");
            var errors=CrownSetupRules.Problems(setup,map);
            Check(errors.Count==0,string.Join("\n",errors));
            Check(map.Units.Count==9 && map.Buildings.Count(b=>b.SpawnPoint)==3,"Starts");
            Check(map.Terrain.Count(c=>c.Terrain==CrownTerrain.Mountain)==53,"Mountain range");
            Check(map.Buildings.Single(b=>b.Id=="west").Owner==1 && map.Buildings.Single(b=>b.Id=="pine").Owner==1 &&
                map.Buildings.Single(b=>b.Id=="stone").Owner==2 && map.Buildings.Single(b=>b.Id=="village").Owner==2 &&
                map.Buildings.Count(b=>b.Owner<0)==3,"Village assignments");
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                var terrain=map.BaseTerrain(new CrownCell(x,y));
                bool north=y>=8 && y<=9 && x<=12;
                bool middle=y>=10 && y<=16 && x>=10 && x<=12;
                bool south=y>=17 && y<=18 && x>=10;
                bool bridge=(north && x==4) || (middle && y>=12 && y<=14) || (south && x==18);
                Check((terrain==CrownTerrain.Bridge)==bridge &&
                    (terrain==CrownTerrain.Water)==(!bridge && (north || middle || south)),"River or crossing at "+x+","+y);
            }
            var cross=map.Buildings.Single(b=>b.Id=="farm");
            Check(cross.Members.Count==4 && cross.Contains(new CrownCell(15,6)) &&
                cross.Contains(new CrownCell(15,5)) && cross.Contains(new CrownCell(15,7)) &&
                cross.Contains(new CrownCell(14,6)) && cross.Contains(new CrownCell(16,6)),"Crossroads at (15,15)");
            var town=map.Buildings.Single(b=>b.Id=="town");
            var village=map.Buildings.Single(b=>b.Id=="village");
            Check(town.Owner==0 && town.Members.Count==11 && village.Members.Count==3,"Port footprints");
            for(int y=0;y<4;y++)for(int x=0;x<4;x++)
                Check(town.Contains(new CrownCell(8+x,17+y))==(x<2||y>=2),"Inlet");
            foreach(var b in map.Buildings)CrownSettlementMenuRules.ValidateMenu(b,catalog);
            for(int i=0;i<6;i++)
            {
                var armies=new CrownArmyState[3];
                for(int n=0;n<3;n++)armies[n]=new CrownArmyState{Info={Control=CrownPlayerControl.Local,Faction=(CrownFaction)((i+n)%6)}};
                var active=CrownSetupRules.ActiveMap(map,armies);
                Check(active.Buildings.Count(b=>b.Headquarters)==3 && active.Units.Count==9,"Active map");
                foreach(var b in active.Buildings)catalog.ValidateTemplateInstance(b);
                foreach(var unit in active.Units)
                    Check(CrownBoardRules.FootprintCost(active,DataApi.GetData<CrownUnitCsvData>(unit.UnitId),unit.Cell)>=0,"Blocked deployment");
            }
            using(var terrain=CrownTerrainAdapter.Build(map,catalog))
            {
                Check(terrain.BuildingRoads.UnconnectedRoads==0,"Unconnected roads");
                Check(terrain.BuildingRoads.Segments.All(t=>t.RadiusA<=1.501f && t.RadiusB<=1.501f),"Approach exceeds widest bridge");
            }
            Network(map,town,village);
            Economy(map);
            if(render)Render(catalog,map);
            return "PASS catalog, setup, six factions, port network, construction, settlement forecast"+(render?", previews":"");
        }

        private static void Network(CrownMapDefinition map,CrownBuildingDefinition town,CrownBuildingDefinition village)
        {
            int Count(CrownMapDefinition board,CrownBuildingDefinition site)
                =>CrownPortRules.Connections(new CrownBattleState{ActiveMap=board,MapId=board.Id},site);
            Check(Count(map,town)==1 && Count(map,village)==1,"Two ports are counted once");
            var test=new CrownMapDefinition{Id="port-test",Width=12,Height=10};
            var a=new CrownBuildingDefinition{Id="a",Anchor=new CrownCell(1,2),SettlementTemplateId=town.SettlementTemplateId};
            var b=new CrownBuildingDefinition{Id="b",Anchor=new CrownCell(5,2),SettlementTemplateId=village.SettlementTemplateId};
            var c=new CrownBuildingDefinition{Id="c",Anchor=new CrownCell(3,5),SettlementTemplateId=town.SettlementTemplateId};
            test.Buildings.AddRange(new[]{a,b,c});
            void Set(int x,int y,CrownTerrain type=CrownTerrain.Water)
                =>test.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=type});
            Set(2,2);Set(3,3);Set(4,2);Set(3,4);
            Check(Count(test,a)==0,"Diagonal connection");
            Set(3,2,CrownTerrain.Bridge);
            Check(Count(test,a)==2 && Count(test,b)==2,"Bridge and three ports");
            Set(2,3,CrownTerrain.Shoal);Set(1,3);Set(4,3);Set(5,3);
            Check(Count(test,a)==2,"Cycle and multiple berths");
            test.Terrain.RemoveAll(t=>t.Cell.Equals(new CrownCell(3,2)));
            Check(Count(test,a)==2,"Shoal");
            test.Terrain.RemoveAll(t=>t.Cell.Equals(new CrownCell(2,3)));
            Check(Count(test,a)==0 && Count(test,b)==1,"Disconnected");
            test.Terrain.Clear();
            Set(2,2,CrownTerrain.Bridge);Set(3,2,CrownTerrain.Bridge);Set(4,2,CrownTerrain.Bridge);
            Check(Count(test,a)==0,"Dry bridge deck");
        }

        private static void Economy(CrownMapDefinition map)
        {
            var state=new CrownBattleState{MapId=map.Id,Phase=CrownPhase.Ready,InitialSeed=12345,RandomState=12345,
                Armies=new[]{new CrownArmyState(),new CrownArmyState(),new CrownArmyState()}};
            for(int i=0;i<3;i++)
            {
                var army=state.Armies[i];
                army.Info.Team=i==0?1:2;army.Info.Control=CrownPlayerControl.Local;army.Info.OwnTurn=1;
                army.Info.Faction=CrownFaction.Empire;army.Economy.Food=army.Economy.Gold=10000;
            }
            state.ActiveMap=CrownSetupRules.ActiveMap(map,state.Armies);
            foreach(var b in state.ActiveMap.Buildings)
                state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=1,Prosperity=0});
            var town=CrownBoardRules.Building(state,"town");
            var village=CrownBoardRules.Building(state,"village");
            void Buy(CrownBuildingState site,string stage)
            {
                string error=CrownSettlementConstructionRules.Start(state,site,stage);
                Check(error==null,stage+": "+error);
                CrownSettlementConstructionRules.ValidateState(state,site);
            }
            void Yield(CrownBuildingState site,int food,int gold)
            {
                var definition=state.ActiveMap.Buildings.Find(x=>x.Id==site.Id);
                var value=CrownEconomyRules.BuildingIncome(state,0,definition,1,site.Prosperity,false);
                var display=CrownEconomyRules.DisplayedBuildingIncome(state,0,definition);
                Check(value.Food==food && value.Gold==gold && value.Food==display.Food && value.Gold==display.Gold,
                    $"{site.Id} prosperity {site.Prosperity} got {value.Food}/{value.Gold} expected {food}/{gold}");
            }
            try
            {
                var bank=state.Armies[0];
                bank.Info.OwnTurn=0;
                CrownEconomyRules.BeginTurn(state);
                Check(bank.Economy.Food==10000 && bank.Economy.Gold==10000,"First turn grants no income");
                town.Prosperity=0;
                Yield(town,40,20);
                Check(CrownSettlementConstructionRules.Problems(state,town,"bay-town-2").Count>0,"Level two prerequisite");
                Check(CrownSettlementDefenseRules.ConfiguredMaximum(state,state.ActiveMap.Buildings.Find(b=>b.Id=="town"),town)==30,"Base defense");
                for(int level=1;level<=2;level++)
                {
                    Buy(town,"bay-town-"+level);
                    Check(town.MaxDefense==30+15*level && town.CompletedConstruction.Count==1,"Cumulative walls");
                    for(int p=0;p<=3;p++)
                    {
                        town.Prosperity=p;
                        Yield(town,40+8*p+30*level,20+4*p+(15+2*p)*level);
                    }
                    town.Prosperity=0;
                }
                village.Owner=1;Yield(town,100,50);
                village.Owner=0;village.Prosperity=1;
                village.Order=CrownOrderKind.Construction;village.SubmittedOwner=0;
                village.Remaining=1;village.PaidFood=60;village.PaidGold=30;village.ConstructionStageId="bay-port-1";
                Check(CrownSettlementConstructionRules.Cancel(state,village)==null && village.UsedBuilds==0,"Pending order cancellation");
                Yield(village,36,18);
                Buy(village,"bay-port-1");
                for(int p=0;p<=3;p++)
                {
                    village.Prosperity=p;
                    Yield(village,50+6*p,25+5*p);
                }
                Check(village.UsedBuilds==1 && village.CompletedConstruction.Count==1 &&
                    CrownSettlementConstructionRules.Problems(state,village,"bay-port-1").Count>0,"Only one upgrade");
                Check(CrownSettlementConstructionRules.Clear(state,village,ECrownSettlementClearReason.Captured),"Capture reset");
                Yield(village,48,24);
                CrownSettlementChanges.Set(state,village,1,0);
                CrownSettlementChanges.Set(state,village,0,3);
                Yield(village,48,24);
                Buy(village,"bay-port-1");Yield(village,68,40);
                var forecast=CrownEconomyRules.PreviewNextTurn(state,0);
                CrownEconomyRules.BeginTurn(state);
                var economy=state.Armies[0].Economy;
                Check(economy.IncomeGold==forecast.IncomeGold && economy.IncomeFood==forecast.IncomeFood,"Forecast vs turn settlement");
                var restored=JsonUtility.FromJson<CrownBattleState>(JsonUtility.ToJson(state));
                try
                {
                    var saved=CrownBoardRules.Building(restored,"town");
                    CrownSettlementConstructionRules.ValidateState(restored,saved);
                    var definition=CrownBoardRules.Map(restored).Buildings.Find(b=>b.Id=="town");
                    Check(CrownPortRules.Connections(restored,definition)==1 &&
                        CrownEconomyRules.DisplayedBuildingIncome(restored,0,definition).Gold==50+8*saved.Prosperity,"Restored trade");
                }
                finally{CrownResourceRules.Release(restored);}
            }
            finally{CrownResourceRules.Release(state);CrownBattleLog.Abort(state);}
        }

        // Deterministic editor simulation. No game stage, UI or persistent player data is created.
        public static string Sample(int first,int count,int roundLimit=60,string series="default",Action<CrownMapDefinition> adjust=null)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var map=CrownMapEditingRules.Clone(DataApi.GetData<CrownMapCatalogData>().Find("fold-bay"));
            if(series.Any(ch=>!char.IsLetterOrDigit(ch) && ch!='-'))throw new ArgumentException(nameof(series));
            adjust?.Invoke(map);
            var roles=CrownSetupRules.SelectableRoles().GroupBy(r=>r.Faction).Select(g=>g.First()).ToArray();
            Check(roles.Length>0,"No AI roles");
            Directory.CreateDirectory(Output);
            var results=new List<string>();
            for(int run=first;run<first+count;run++)
            {
                var input=CrownSetupRules.CreateDefault();
                CrownSetupRules.ChangeMap(input,map);
                var seed=(uint)(20261222+run);
                var s=new CrownBattleState{MapId=map.Id,Armies=new CrownArmyState[3],InitialSeed=seed,RandomState=seed,AiEnabled=true};
                var battle=new CrownBattleComponent{State=s};
                try
                {
                    for(int i=0;i<3;i++)
                    {
                        var row=input.Players[i];
                        var role=roles[run%roles.Length];
                        row.Control=CrownPlayerControl.RoleAi;row.RoleId=role.Id;row.Faction=role.Faction;
                        s.Armies[i]=new CrownArmyState{Info={Control=row.Control,RoleId=role.Id,Team=row.Team,
                            Faction=row.Faction,ColorRgb=row.ColorRgb},Economy={Food=map.InitialFood,Gold=map.InitialGold}};
                    }
                    s.ActiveMap=CrownSetupRules.ActiveMap(map,s.Armies);
                    foreach(var b in s.ActiveMap.Buildings)
                    {
                        var site=new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier};
                        s.Buildings.Add(site);
                        site.Defense=site.MaxDefense=CrownSettlementDefenseRules.ConfiguredMaximum(s,b,site);
                    }
                    CrownStages.InitializeBattle.InitializeConfiguredPlayers(s,input);
                    CrownStages.InitializeBattle.InitializeMapUnits(s,input);
                    CrownEconomyRules.BeginTurn(s);
                    CrownResourceRules.Initialize(s);
                    int actions=0;
                    var captures=new string[s.Buildings.Count];
                    string contact="",loss="";
                    while(s.Winner==-2 && s.Round<=roundLimit && actions<12000)
                    {
                        var action=CrownAiPlanner.Next(s);
                        var error=CrownActionRules.Execute(s,action);
                        if(error!=null)
                        {
                            var actor=s.UnitById(action.Unit);
                            string trace="";
                            if(actor!=null && action.Kind==CrownActionKind.Skill)
                            {
                                int dx=Math.Sign(action.Destination.X-actor.Cell.X),dy=Math.Sign(action.Destination.Y-actor.Cell.Y);
                                for(int n=0;n<=5;n++)
                                {
                                    var q=new CrownCell(actor.Cell.X+n*dx,actor.Cell.Y+n*dy);
                                    if(!s.ActiveMap.InBounds(q))break;
                                    var site=CrownBoardRules.BuildingAt(s,q);
                                    if(site!=null)trace+=$" site {site.Id} defense {CrownBoardRules.Building(s,site.Id).Defense}";
                                    trace+=$" [{q.X},{q.Y} {s.ActiveMap.BaseTerrain(q)} {site?.Id} {CrownBoardRules.UnitAt(s,q)?.Id}]";
                                }
                            }
                            throw new InvalidOperationException($"Run {run}, round {s.Round}, player {s.CurrentPlayer}, {action.Kind} {action.SkillId}: {error}{trace}");
                        }
                        actions++;
                        if(contact.Length==0)
                            foreach(var entry in s.Events)if(entry.Kind==CrownEventKind.Attack)
                            {contact=$"{s.Round}@{entry.Cell.X}/{21-entry.Cell.Y}";break;}
                        for(int j=0;j<s.Buildings.Count;j++)
                        {
                            var b=s.Buildings[j];
                            if(b.Id=="town" && b.Owner!=0 && loss.Length==0)loss=s.Round.ToString();
                            if(captures[j]==null && b.Owner>=0)captures[j]=b.Owner+"@"+s.Round;
                        }
                        if(s.Phase==CrownPhase.Presenting)
                        {
                            battle.AnnouncedTurnPlayer=s.CurrentPlayer;
                            battle.AnnouncedOwnTurn=s.Armies[s.CurrentPlayer].Info.OwnTurn;
                            CrownPresentation.Tick(battle,0,true);
                        }
                    }
                    string line=string.Join(",",run,seed,string.Join(",",input.Players.Select(p=>p.Faction.ToString())),s.Winner,s.Round,actions,contact,loss,string.Join(",",captures));
                    results.Add(line);
                    File.WriteAllText(Output+$"rotation-{series}-{run:D2}.csv","run,seed,defender,north,east,winner,round,actions,contact,portLoss,"+string.Join(",",s.Buildings.Select(b=>b.Id))+"\n"+line+"\n");
                }
                finally
                {
                    CrownResourceRules.Release(s);
                    CrownBattleLog.Abort(s);
                    foreach(var unit in s.Units)unit.CollectToPool();
                    foreach(var hero in s.FallenHeroes)hero.CollectToPool();
                }
            }
            return string.Join("\n",results);
        }

        private static void Render(CrownMapCatalogData catalog,CrownMapDefinition map)
        {
            Directory.CreateDirectory(Output);
            using(var diagram=new CrownSetupMapPreview())
                File.WriteAllBytes(Output+"Setup.png",diagram.Render(map).texture.EncodeToPNG());
            using var preview=new CrownMapPreview(ResourceApi.LoadGameObject("CrownMapEditor").GetComponent<CrownMapEditorView>().Materials);
            var presentation=DataApi.GetData<CrownPresentationData>();
            foreach(int pixels in new[]{48,128})
                File.WriteAllBytes(Output+"Board-"+pixels+".png",preview.Render(map,catalog,presentation,pixelsPerCell:pixels,maximumEdge:4096).texture.EncodeToPNG());
            var unique=new HashSet<string>();
            foreach(var building in map.Buildings.Where(b=>b.Id=="town" || b.Id=="village"))
            {
                var model=catalog.Template(building.TemplateId);
                var layout=CrownSettlementLayoutCsvData.Find(map.Id,model.Id).Document;
                foreach(var appearance in layout.Models.Concat(layout.UnoccupiedModels))
                {
                    string key=appearance.ModelSpriteKey;
                    Check(ResourceApi.LoadSprite(key)!=null && unique.Add(key),"Missing or repeated port sprite "+key);
                    var image=preview.RenderBuilding(map.Id,model,appearance.Faction,CrownPlayerColors.Presets[0],
                        !layout.UnoccupiedModels.Contains(appearance),appearance.State=="empty"?Array.Empty<string>():appearance.State.Split('+'),
                        terrainState:appearance.TerrainState);
                    Check(image!=null,key);
                    File.WriteAllBytes(Output+key+".png",image.texture.EncodeToPNG());
                }
            }
            Check(unique.Count==37,"Expected 22 town and 15 village states");
        }
    }
}
