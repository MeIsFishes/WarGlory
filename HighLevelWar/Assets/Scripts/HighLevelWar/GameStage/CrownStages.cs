using System;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownStages
    {
        private const string StartupKey="CrownBattle.StartupData";
        public static GameStage CreateBaseStage(HighLevelWarGameEngine engine)
        {
            var stage=engine.StageWrapper.CreateStage("CrownBaseStage");stage.AddDataGroup("Crown");stage.AddLateLoadItem<InitializeFrontEnd>();stage.AddLateLoadItem<PrepareShaders>();stage.AddUpdateSystem<CrownAudioSystem>();stage.AddUpdateSystem<CrownPageInputSystem>();return stage;
        }
        public static GameStage CreateMenuStage(HighLevelWarGameEngine engine)
        {
            var stage=engine.StageWrapper.CreateStage("CrownMenuStage");
            stage.SetUiScene(engine.GetOrCreateUiScene<CrownUiScene>(),UnityEngine.Resources.Load<BbxCommon.Ui.UiSceneAsset>("Crown/UI/CrownMenuUI"));return stage;
        }
        public static GameStage CreateMapEditorStage(HighLevelWarGameEngine engine)
        {
            var stage = engine.StageWrapper.CreateStage("CrownMapEditorStage");
            stage.SetUiScene(engine.GetOrCreateUiScene<CrownUiScene>(), UnityEngine.Resources.Load<BbxCommon.Ui.UiSceneAsset>("Crown/UI/CrownMapEditorUI"));
            stage.AddLateLoadItem<InitializeMapEditor>();
            stage.AddLateLoadItem<PrepareMapEditorRendering>();
            return stage;
        }
        public sealed class InitializeMapEditor : IStageLoad
        {
            public void Load(GameStage stage)
            {
                var session = EcsApi.AddSingletonRawComponent<CrownMapEditorComponent>();
                var map = CrownMapEditingRules.CreateMap();
                map.Name = LocApi.GetLocText("CROWN_EDITOR_Untitled");
                CrownMapEditingRules.Open(session, map, false);
                session.SavedSnapshot = null;
            }
            public void Unload(GameStage stage) => EcsApi.RemoveSingletonRawComponent<CrownMapEditorComponent>();
        }
        public sealed class PrepareMapEditorRendering : IStageAsyncLoad
        {
            public async Cysharp.Threading.Tasks.UniTask LoadAsync(GameStage stage)
            {
                Load(stage);
                await BbxCommon.Ui.UiApi.GetUiController<CrownMapEditorController>().PrepareSettlementResourcesForStageLoad();
            }
            public void Load(GameStage stage)
            {
                var editor = BbxCommon.Ui.UiApi.GetUiController<CrownMapEditorController>();
                if (editor == null) throw new InvalidOperationException("Map editor UI is missing");
                editor.PrepareForStageLoad();
            }
            public void Unload(GameStage stage)
                => BbxCommon.Ui.UiApi.GetUiController<CrownMapEditorController>()?.ReleaseRendering();
        }
        public sealed class InitializeFrontEnd : IStageLoad
        {
            public void Load(GameStage stage){CrownLocalization.Initialize();CrownTechnologyRules.ValidateCatalog();CrownHeroRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();CrownSummonRules.ValidateCatalog();EcsApi.AddSingletonRawComponent<CrownFrontEndComponent>();CrownCursor.Initialize();DataApi.GetData<CrownMapCatalogData>().RefreshCustomMaps();}
            public void Unload(GameStage stage){CrownCursor.Shutdown();EcsApi.RemoveSingletonRawComponent<CrownFrontEndComponent>();}
        }
        public sealed class PrepareShaders : IStageAsyncLoad
        {
            // Keep authored materials referenced for the BaseStage lifetime, including hidden UI.
            private UnityEngine.Material[] materials;
            public async Cysharp.Threading.Tasks.UniTask LoadAsync(GameStage stage)
            {
                LoadMaterials();
                int draws=0;
                foreach(int count in CrownBoardRenderPreparation.WarmShaders(materials))
                {
                    draws+=count;
                    await Cysharp.Threading.Tasks.UniTask.Yield();
                }
                UnityEngine.Debug.Log("[CrownFlow] shaders-ready materials="+materials.Length+" draws="+draws);
            }
            public void Load(GameStage stage)
            {
                LoadMaterials();
                foreach(int count in CrownBoardRenderPreparation.WarmShaders(materials)) { }
            }
            public void Unload(GameStage stage) => materials=null;
            private void LoadMaterials()
            {
                var sources=new System.Collections.Generic.HashSet<UnityEngine.Material>(ResourceApi.LoadNativeMaterials("Crown/UI"));
                sources.UnionWith(ResourceApi.LoadNativeMaterials("Crown/Art/UI"));
                sources.UnionWith(ResourceApi.LoadNativeMaterials("Crown/Fonts"));
                materials=new UnityEngine.Material[sources.Count];sources.CopyTo(materials);
            }
        }
        public static GameStage CreateBattleStage(HighLevelWarGameEngine engine,CrownBattleStageStartupData input)
        {
            if(input==null)throw new ArgumentNullException(nameof(input));
            var snapshot=input.CreateSnapshot();snapshot.ValidateStructure();
            var stage=engine.StageWrapper.CreateStage("CrownBattleStage");stage.SetStageData(StartupKey,snapshot);
            stage.SetUiScene(engine.GetOrCreateUiScene<CrownUiScene>(),UnityEngine.Resources.Load<BbxCommon.Ui.UiSceneAsset>("Crown/UI/CrownBattleUI"));
            stage.AddLoadItem<AllocateBattle>();stage.AddStageListener<CrownTerritoryListener>();stage.AddStageListener<CrownPlayerUnitsListener>();
            stage.AddUpdateSystem<CrownProjectileSystem>();stage.AddUpdateSystem<CrownBattleSystem>();stage.AddUpdateSystem<CrownAiSystem>();stage.AddLateLoadItem<InitializeBattle>();stage.AddLateLoadItem<PrepareFrontTopology>();stage.AddLateLoadItem<PrepareBattleRendering>();return stage;
        }
        public sealed class AllocateBattle : IStageLoad
        {
            public void Load(GameStage stage)=>EcsApi.AddSingletonRawComponent<CrownBattleComponent>().State=new CrownBattleState();
            public void Unload(GameStage stage)
            {
                if(EcsApi.GetSingletonRawComponent<CrownBattleComponent>()!=null)EcsApi.RemoveSingletonRawComponent<CrownBattleComponent>();
            }
        }
        public sealed class PrepareFrontTopology : IStageAsyncLoad
        {
            public async Cysharp.Threading.Tasks.UniTask LoadAsync(GameStage stage)
            {
                var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>().State;
                int batch=0;
                try
                {
                    foreach(bool step in CrownFrontTopology.Build(state))
                        if(++batch%4==0)await Cysharp.Threading.Tasks.UniTask.Yield();
                }
                catch{state.FrontTopology=null;throw;}
            }
            public void Load(GameStage stage)=>CrownFrontTopology.Initialize(EcsApi.GetSingletonRawComponent<CrownBattleComponent>().State);
            public void Unload(GameStage stage)
            {var battle=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();if(battle?.State!=null){battle.State.Navigation?.Save();battle.State.FrontTopology=null;}}
        }
        public sealed class PrepareBattleRendering : IStageAsyncLoad
        {
            public async Cysharp.Threading.Tasks.UniTask LoadAsync(GameStage stage)
            {
                Load(stage);
                await BbxCommon.Ui.UiApi.GetUiController<CrownBoardController>().PrepareSettlementResourcesForStageLoad();
            }
            public void Load(GameStage stage)
            {
                var board=BbxCommon.Ui.UiApi.GetUiController<CrownBoardController>();
                if(board==null)throw new InvalidOperationException("Battle board UI is missing");
                if(BbxCommon.Ui.UiApi.GetUiController<CrownTurnBannerController>()==null)
                    throw new InvalidOperationException("Battle turn banner UI is missing");
                board.PrepareForStageLoad();
            }
            // UI-owned materials and items are released by the existing UiScene lifecycle.
            public void Unload(GameStage stage) { }
        }
        public sealed class InitializeBattle : IStageLoad
        {
            public void Load(GameStage stage)
            {
                var input=(CrownBattleStageStartupData)stage.GetStageData(StartupKey);
                var catalog=DataApi.GetData<CrownMapCatalogData>()??throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0452"));
                var map=catalog.Find(input.MapId)??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0453")+input.MapId);catalog.ValidateMap(map);
                var rules=DataApi.GetData<CrownRulesData>()??throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0454"));

                input=input.CreateSnapshot();CrownSetupRules.NormalizeInput(input);
                var errors=CrownSetupRules.Problems(input,map);
                if(errors.Count>0)throw new ArgumentException(string.Join("\n",errors));
                var component=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
                var s=component.State;
                s.MapId=map.Id;s.CurrentPlayer=s.FirstPlayer=input.FirstPlayer;s.HumanPlayer=input.HumanPlayer;
                s.Fog=input.Fog;s.LocalMultiplayer=input.LocalMultiplayer;s.AiEnabled=input.AiEnabled;s.RandomState=s.InitialSeed=input.Seed;
                s.FullTechnology=input.FullTechnology;
                s.Armies=new CrownArmyState[input.Players.Length];s.Intel=new CrownIntel[input.Players.Length];
                for(int p=0;p<input.Players.Length;p++)
                {
                    var row=input.Players[p];
                    s.Armies[p]=new CrownArmyState{Info={Control=row.Control,RoleId=row.RoleId,AiResourceLevel=row.EffectiveAiResourceLevel,LastLocalFaction=row.LastLocalFaction,HasLocalFaction=row.HasLocalFaction,Team=row.Team,Faction=row.Faction,ColorRgb=row.ColorRgb},Economy={Food=row.Enabled?rules.InitialFood:0,Gold=row.Enabled?rules.InitialGold:0}};
                    s.Intel[p]=new CrownIntel();
                }
                s.ActiveMap=CrownSetupRules.ActiveMap(map,s.Armies);map=s.ActiveMap;
                CrownNavigationCache.Prepare(s);
                component.Terrain=CrownTerrainAdapter.Build(map,catalog);
                for(int p=0;p<s.Armies.Length;p++)if(s.Armies[p].Info.Control==CrownPlayerControl.Local){s.HumanPlayer=p;break;}
                foreach(var b in map.Buildings)
                {
                    s.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier,TierTwoStartOwnTurn=b.Headquarters && b.Tier==2 ? 1 : 0});
                }
                InitializeConfiguredPlayers(s,input);
                for(int i=0;i<s.Buildings.Count;i++)
                {
                    var building=s.Buildings[i];
                    building.Defense=building.MaxDefense=CrownSettlementDefenseRules.ConfiguredMaximum(s,map.Buildings[i],building);
                }
                InitializeMapUnits(s,input);
                InitializeConfiguredUnits(s,input);
                CrownEconomyRules.BeginTurn(s);CrownResourceRules.Initialize(s);
                CrownPlayerEntities.Initialize(component);s.TerritoryInitialized.SetValue(1);component.Changed.SetValue(1);
            }
            public static void InitializeConfiguredPlayers(CrownBattleState s,CrownBattleStageStartupData input)
            {
                input.ValidateStructure();
                s.InitialPlayers=input.CreateSnapshot().Players;s.SpawnMapUnits=input.SpawnMapUnits;
                for(int p=0;p<s.Armies.Length;p++)
                {
                    var row=input.Players[p];
                    if(!row.Enabled)continue;
                    s.Armies[p].Info.Identity=CrownSetupRules.CreateIdentity(p,s.Armies[p],CrownPreferences.Current);
                    if(row.InitialFood>=0)s.Armies[p].Economy.Food=row.InitialFood;
                    if(row.InitialGold>=0)s.Armies[p].Economy.Gold=row.InitialGold;
                    if(row.BuildingTier>=0)foreach(var building in s.Buildings)if(building.Owner==p)building.Tier=row.BuildingTier;
                    if(s.FullTechnology)foreach(var technology in CrownTechnologyRules.Catalog(s.Armies[p].Info.Faction))
                        CrownTechnologyRules.InitializeCompletedTechnology(s,p,technology);
                    CrownSetupRules.ApplyAiCheat(s,p);
                }
            }
            public static void InitializeConfiguredUnits(CrownBattleState s,CrownBattleStageStartupData input)
            {
                for(int p=0;p<s.Armies.Length;p++)
                {
                    var units=input.Players[p].Units;
                    if(units==null)continue;
                    for(int i=0;i<units.Count;i++)
                    {
                        var row=units[i];
                        string field=$"Players[{p}].Units[{i}] ({row.UnitId} at {row.X},{row.Y})";
                        var data=DataApi.GetData<CrownUnitCsvData>(row.UnitId)??throw new ArgumentException(field+": unknown UnitId.");
                        var cell=new CrownCell(row.X,row.Y);
                        if(row.X>=s.ActiveMap.Width || row.Y>=s.ActiveMap.Height || CrownBoardRules.FootprintCost(s,data,cell)<0)
                            throw new ArgumentException(field+": outside map or invalid terrain footprint.");
                        var footprint=new CrownUnitFootprint(cell,data);
                        foreach(var existing in s.Units)
                            if(footprint.Overlaps(CrownBoardRules.Footprint(existing)))throw new ArgumentException(field+": overlaps another unit.");
                        foreach(var building in s.ActiveMap.Buildings)
                            if(footprint.Intersects(building))throw new ArgumentException(field+": overlaps a building.");
                        CrownEconomyRules.AddUnit(s,row.UnitId,p,cell,false,row.Hp,row.Shield,row);
                    }
                }
            }
            public static void InitializeMapUnits(CrownBattleState state,CrownBattleStageStartupData input)
            {
                if(!input.SpawnMapUnits)return;
                foreach(var building in state.ActiveMap.Buildings)foreach(var unit in building.Guards)Spawn(state,unit);
                foreach(var unit in state.ActiveMap.Units)Spawn(state,unit);
            }
            private static void Spawn(CrownBattleState s,CrownUnitPlacement p)
            {
                string id=p.UnitId;
                // The map's standard starting infantry adapts to the selected faction; neutral guards retain their explicit roster.
                if(p.Owner>=0 && !DataApi.GetData<CrownUnitCsvData>(id).SupportsFaction(s.Armies[p.Owner].Info.Faction))
                {
                    // An explicit roster key preserves the existing factions' starting infantry.
                    // Picking the first shield unit would incorrectly replace Republic swordsmen with pikemen.
                    id=CrownFactionCsvData.Get(s.Armies[p.Owner].Info.Faction).StartingUnitId;
                }
                int hp=p.Hp,shield=p.Shield;
                if(p.Owner>=0 && s.Armies[p.Owner].Info.Control==CrownPlayerControl.RoleAi && !CrownAiRecruitment.CanControl(s.Armies[p.Owner],id))
                {
                    var old=DataApi.GetData<CrownUnitCsvData>(id);
                    id=CrownAiRecruitment.InitialInfantry(CrownSetupRules.Role(s.Armies[p.Owner].Info.RoleId))??throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0455"));
                    var replacement=DataApi.GetData<CrownUnitCsvData>(id);
                    if(hp>=0)hp=Math.Max(1,Math.Min(replacement.Hp,(hp*replacement.Hp+old.Hp-1)/old.Hp));
                    if(shield>=0)shield=Math.Min(shield,replacement.Shield);
                }
                CrownEconomyRules.AddUnit(s,id,p.Owner,p.Cell,false,hp,shield);
            }
            public void Unload(GameStage stage)
            {
                // AllocateBattle owns the component until listeners and UI have detached.
            }
        }
    }
}
