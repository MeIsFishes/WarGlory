using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Influence, fallback and cached-surface regression using the actual renderer in Edit Mode.</summary>
    public static class CrownFactionTerrainVerification
    {
        public const string Output="AutoDoc/Temp/FactionTerrain/Validation/";
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool value,string message){records.Add((value?"PASS ":"FAIL ")+message);if(!value)throw new InvalidOperationException(message);}
            try
            {
                Check(CrownFactionTerrainRules.Radius(0)==3&&CrownFactionTerrainRules.Radius(1)==4&&CrownFactionTerrainRules.Radius(2)==5&&CrownFactionTerrainRules.Radius(3)==7,"prosperity radii including full bonus");
                var rules=new CrownMapDefinition{Width=16,Height=1};
                rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(0,0),Members=new List<CrownCell>{new(1,0),new(2,0),new(3,0),new(4,0)}});
                var winners=new int[16];CrownTerritoryRules.Fill(rules,new[]{0},new[]{0},4,winners);
                Check(winners[7]==0&&winners[8]==-1,"expansion measured from nearest occupied footprint edge");
                rules.Buildings.Clear();foreach(int x in new[]{0,4,8})rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(x,0)});
                CrownTerritoryRules.Fill(rules,new[]{0,0,1},new[]{3,3,3},4,winners);Check(winners[6]==0,"same-player settlement contributions accumulate");
                rules.Buildings.RemoveAt(2);CrownTerritoryRules.Fill(rules,new[]{0,1},new[]{3,0},4,winners);
                Check(winners[6]==1,"equal contribution resolves to nearest settlement");
                CrownTerritoryRules.Fill(rules,new[]{0,1},new[]{0,0},4,winners);Check(winners[2]==0,"fully equal result uses stable player order");
                rules.Buildings.Reverse();CrownTerritoryRules.Fill(rules,new[]{1,0},new[]{0,0},4,winners);Check(winners[2]==0,"iteration order does not change exact ties");
                CrownTerritoryRules.Fill(rules,new[]{-1,-1},new[]{3,3},4,winners);Check(Array.TrueForAll(winners,f=>f==-1),"neutral-only influence retains default terrain");
                rules.Buildings.Clear();rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(0,0),Headquarters=true});
                CrownTerritoryRules.Fill(rules,new[]{0},new[]{0},4,winners);
                Check(winners[7]==0&&winners[8]==-1,"headquarters starts with seven-cell influence without prosperity");
                rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(5,0)});
                CrownTerritoryRules.Fill(rules,new[]{0,-1},new[]{0,3},4,winners);
                Check(winners[5]==-1&&winners[7]==-1&&winners[2]==0,"neutral village competes with fixed three-cell influence independently of prosperity");
                CrownTerritoryRules.Fill(rules,new[]{0,-2},new[]{0,3},4,winners);
                Check(winners[5]==0&&winners[7]==0,"unknown village does not create a neutral influence pocket");
                ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    var document=CrownFactionCsvData.Get(faction).TerrainDocument;document.Validate(faction);
                    foreach(var texture in document.Textures)
                        Check(ResourceApi.LoadSprite(texture.SpriteKey)!=null,"configured faction terrain imports as Sprite: "+texture.SpriteKey);
                }
                var republic=CrownFactionCsvData.Get(CrownFaction.Republic).TerrainDocument;
                Check(Array.Exists(republic.Textures,t=>t.Type==CrownTerrain.Plain && t.SpriteKey=="Crown_Terrain_Faction_Republic_Grass"),"Republic meadow uses dedicated verdant grass");
                var scaleProof=JsonUtility.FromJson<CrownFactionTerrainDocument>("{\"Version\":1,\"Faction\":\"Republic\",\"Textures\":[{\"Terrain\":\"Road\",\"SpriteKey\":\"proof\"}]}");
                scaleProof.Validate(CrownFaction.Republic);
                Check(scaleProof.Textures[0].FieldScale==1,"legacy terrain documents retain original field sampling density");
                foreach(float invalid in new[]{0f,float.NaN,float.PositiveInfinity,5f})
                {
                    scaleProof.Textures[0].FieldScale=invalid;bool rejected=false;
                    try{scaleProof.Validate(CrownFaction.Republic);}catch(ArgumentException){rejected=true;}
                    Check(rejected,"invalid field scale rejected: "+invalid);
                }
                scaleProof.Textures[0].Terrain="Forest";scaleProof.Textures[0].FieldScale=2;
                bool atlasRejected=false;
                try{scaleProof.Validate(CrownFaction.Republic);}catch(ArgumentException){atlasRejected=true;}
                Check(atlasRejected,"field sampling scale cannot change forest atlas coordinates");
                var catalog=DataApi.GetData<CrownMapCatalogData>();
                CheckRoadGeometryTags(catalog,Check);
                var map=new CrownMapDefinition{Id="faction-terrain-proof",Width=30,Height=16};
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    var type=y==8?CrownTerrain.Road:y>=3&&y<=5?CrownTerrain.Forest:y==14?CrownTerrain.Water:CrownTerrain.Plain;
                    if(type!=CrownTerrain.Plain)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=type});
                }
                for(int p=0;p<3;p++)map.Buildings.Add(new CrownBuildingDefinition{Id="proof-"+p,TemplateId="village-spawn-4",Anchor=new CrownCell(4+p*10,8),Owner=p});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}},new CrownArmyState{Info={Faction=CrownFaction.Goblin}}}};
                for(int p=0;p<3;p++)state.Buildings.Add(new CrownBuildingState{Id="proof-"+p,Owner=p,Prosperity=3});
                using var layout=CrownTerrainAdapter.Build(map,catalog);
                var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
                try
                {
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"three-factions",96);
                    Check(material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road].y==Array.Find(republic.Textures,t=>t.Type==CrownTerrain.Road).FieldScale,
                        "Republic road density reaches the actual terrain material");
                    var roadDensity=material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road];
                    foreach(var faction in new[]{CrownFaction.Empire,CrownFaction.Goblin})
                    {
                        var terrain=CrownFactionCsvData.Get(faction).TerrainDocument;
                        Check(roadDensity[(int)faction]==Array.Find(terrain.Textures,t=>t.Type==CrownTerrain.Road).FieldScale,
                            "configured road sampling density reaches the actual terrain material: "+faction);
                    }
                    Check(layout.Forests.Placements.Count>0,"whole-cell forest templates are assembled into the terrain material");
                    Capture(material,map,"three-factions-1x",48);Capture(material,map,"three-factions-6x",288);
                    layout.PrepareSurface(material);int baked=layout.BakeCount;layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked,"unchanged territory and roads reuse GPU surface");
                    state.Buildings[1].Prosperity=0;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked+1,"prosperity invalidates cached terrain exactly once");
                    state.Buildings[1].Owner=2;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                    Check(layout.Factions.FactionAt(new CrownCell(14,8))==2&&layout.BakeCount==baked+2,"capture updates faction and cached terrain");
                    foreach(var building in state.Buildings)building.Owner=-1;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"neutral-default",96);
                    foreach(var building in state.Buildings){building.Owner=2;building.Prosperity=3;}
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"goblin-continuous",96);
                    foreach(var building in state.Buildings)building.Owner=1;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"republic-continuous",96);
                    foreach(var building in state.Buildings)building.Owner=0;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"empire-continuous",96);
                    state.Armies[0].Info.Faction=CrownFaction.Werewolf;
                    state.Armies[2].Info.Faction=CrownFaction.DesertNomads;
                    state.Buildings[2].Owner=2;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    var werewolfCell=new CrownCell(4,5);
                    var desertCell=new CrownCell(24,5);
                    Check(layout.Factions.FactionAt(werewolfCell)==(int)CrownFaction.Werewolf &&
                        layout.Factions.FactionAt(desertCell)==(int)CrownFaction.DesertNomads,"both extra factions retain independent territory");
                    Check(layout.Forests.Drawings.Any(p=>p.Cell.Equals(werewolfCell) && p.AtlasSpriteKey=="Crown_ForestTemplates_Werewolf") &&
                        layout.Forests.Drawings.Any(p=>p.Cell.Equals(desertCell) && p.AtlasSpriteKey=="Crown_ForestTemplates_DesertNomads"),
                        "both extra factions show their own forest atlas");
                    Check(layout.Meadows.Placements.All(p=>layout.Factions.FactionAt(p.Cell)!=(int)CrownFaction.Werewolf),
                        "Werewolf suppresses independent meadow sprites including neutral fallback");
                    var roadStyles=material.GetVectorArray("_FactionRoadStyles");
                    var roadDetails=material.GetVectorArray("_FactionRoadDetails");
                    var roadTextureStyles=material.GetVectorArray("_FactionRoadTextureDirections");
                    Check(roadStyles[(int)CrownFaction.Werewolf].w>0 && material.GetFloatArray("_FactionMeadowSuppression")[(int)CrownFaction.Werewolf]==1,
                        "Werewolf road profile and meadow suppression reach the shader");
                    Check(roadDetails[(int)CrownFaction.Werewolf].y>0 && roadDetails[(int)CrownFaction.DesertNomads].y==0 &&
                        roadDetails[(int)CrownFaction.DesertNomads].x>0,"directional wear and sand verge retain independent faction weights");
                    Check(roadTextureStyles[(int)CrownFaction.Werewolf].w>0 &&
                        roadTextureStyles[(int)CrownFaction.DesertNomads].w>0 &&
                        roadTextureStyles[(int)CrownFaction.Republic].w==0 && roadTextureStyles[(int)CrownFaction.Republic].z>0,
                        "dirt and sand bind center wear while Republic paving binds direction only");
                    Capture(material,map,"werewolf-and-desert-nomads",96);
                    var empire=CrownFactionCsvData.Get(CrownFaction.Empire).TerrainDocument;
                    var originalRoadStyle=empire.RoadStyle;
                    try
                    {
                        empire.RoadStyle=JsonUtility.FromJson<CrownFactionRoadStyle>("{\"EdgeVariation\":0.04}");
                        using(var defaults=CrownTerrainAdapter.Build(map,catalog))
                        {
                            defaults.Bind(material);
                            var optional=material.GetVectorArray("_FactionRoadDetails")[(int)CrownFaction.Empire];
                            Check(optional.y==0 && optional.z==0 && optional.w==0,"omitted road direction, feather and centerline bind as disabled");
                            Check(material.GetVectorArray("_SurfacePaint")[(int)CrownFaction.Empire]==Vector4.zero,
                                "legacy road style leaves center paint and outer slopes disabled");
                        }
                        empire.RoadStyle=JsonUtility.FromJson<CrownFactionRoadStyle>("{\"DirectionalWear\":0.5,\"EdgeFeather\":0.4,\"CenterlineStrength\":0.8}");
                        empire.RoadStyle.SurfacePaint=new CrownTerrainSurfacePaint{CenterStrength=.6f,CenterWidth=.15f,SlopeStrength=.35f};
                        empire.Validate(CrownFaction.Empire);
                        using var optedIn=CrownTerrainAdapter.Build(map,catalog);
                        optedIn.Bind(material);
                        var details=material.GetVectorArray("_FactionRoadDetails")[(int)CrownFaction.Empire];
                        Check(details==new Vector4(0,.5f,.4f,.8f),"Empire uses the same optional road direction, feather and centerline fields");
                        int owner=(int)CrownFaction.Empire;
                        var sources=material.GetVectorArray("_PaintSources")[owner];
                        var layers=material.GetVectorArray("_FactionLayers");
                        Check(material.GetVectorArray("_SurfacePaint")[owner]==new Vector4(.6f,0,0,.35f) &&
                            material.GetVectorArray("_CenterStrip")[owner]==new Vector4(.15f,1,1,0) &&
                            sources.x==layers[(int)CrownTerrain.Road].x && sources.z==layers[(int)CrownTerrain.Plain].x,
                            "optional center strip and slopes bind the requesting faction's own textures without center wear");
                    }
                    finally{empire.RoadStyle=originalRoadStyle;}
                    Check(!ShaderUtil.ShaderHasError(material.shader),"terrain shader compiles with faction texture array");
                }
                finally{UnityEngine.Object.DestroyImmediate(material);}
                records.Add("PASS complete faction terrain Edit Mode verification");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{File.WriteAllLines(Output+"verification.txt",records);}
            return string.Join("\n",records);
        }
        public static string RunCellPropagation()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            float firstWeight=-1,firstDuration=0,step=CrownPresentation.TerritoryStepSeconds;
            Check(Mathf.Abs(step-.4f)<.0001f && CrownPresentation.TerritoryStepCells==.5f,"formal configuration fades each half-cell ring in 0.4 seconds");
            foreach(int prosperity in new[]{0,3})
            {
                var map=new CrownMapDefinition{Id="cell-speed-"+prosperity,Width=24,Height=24};
                map.Buildings.Add(new CrownBuildingDefinition{Id="center",Anchor=new CrownCell(10,10),TemplateId="village-spawn-4"});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id};
                state.Armies[0].Info.Faction=CrownFaction.Empire;state.Armies[1].Info.Faction=CrownFaction.Republic;
                state.Buildings.Add(new CrownBuildingState{Id="center",Owner=0,Prosperity=prosperity});
                using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
                var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                    layout.Factions.Update(state,true);
                    float duration=layout.Factions.TransitionRemainingSeconds;
                    var texture=(Texture2D)material.GetTexture("_FactionCells");
                    Color Sample(int x,int y=10)=>texture.GetPixel(x,map.Height-1-y);
                    layout.Factions.TickTransition(step*.5f);
                    Check(Mathf.Abs(Sample(10).g-.5f)<.01f && Sample(11).g==0,"source ring fades while outer rings wait: prosperity="+prosperity);
                    layout.Factions.TickTransition(step*1.49f);
                    Check(Sample(10).g==1 && Sample(11).g==0,"completed inner ring stays visible before outer ring starts: prosperity="+prosperity);
                    layout.Factions.TickTransition(step*.51f);
                    float weight=Sample(11).g;
                    Check(Mathf.Abs(weight-.5f)<.01f && Mathf.Abs(Sample(11,11).g-weight)<.001f && Sample(12).g==0,"axis and diagonal points in the same half-cell ring fade together while outer rings wait: prosperity="+prosperity);
                    if(firstWeight<0){firstWeight=weight;firstDuration=duration;}
                    else Check(Mathf.Abs(weight-firstWeight)<.001f && duration>firstDuration,"larger changed region keeps identical local speed and takes longer overall");
                    layout.Factions.TickTransition(step*2);
                    Check(Sample(11).g==1 && Mathf.Abs(Sample(12).g-.5f)<.01f,"successive half-cell rings complete before later rings fade: prosperity="+prosperity);
                    battle.State=state;battle.Terrain=layout;battle.ImpactShown=true;
                    battle.AnnouncedTurnPlayer=state.CurrentPlayer;battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                    state.Phase=CrownPhase.Presenting;
                    state.Events.Add(new CrownBattleEvent{Kind="占领完成",SubjectId="center",Cell=map.Buildings[0].Anchor});
                    state.Events.Add(new CrownBattleEvent{Kind="村庄庆典",SubjectId="center",Cell=map.Buildings[0].Anchor});
                    CrownPresentation.Tick(battle,100,false);
                    Check(battle.PresentationIndex==0 && battle.PresentationTime<=CrownPresentation.Duration(battle,state.Events[0]),"capture waits for the map wave without accumulating time for later events: prosperity="+prosperity);
                    layout.Factions.TickTransition(layout.Factions.TransitionRemainingSeconds+.001f);
                    CrownPresentation.Tick(battle,0,false);
                    Check(battle.PresentationIndex==1 && battle.PresentationEvents[battle.PresentationIndex].Kind=="村庄庆典" && battle.PresentationTime==0,
                        "fireworks start from their first frame only after the actual wave finishes: prosperity="+prosperity);
                }
                finally{battle.Terrain=null;battle.CollectToPool();UnityEngine.Object.DestroyImmediate(material);}
            }
            var captureMap=new CrownMapDefinition{Id="capture-order-proof",Width=16,Height=16};
            captureMap.Buildings.Add(new CrownBuildingDefinition{Id="first",Owner=-1,Anchor=new CrownCell(4,4)});
            captureMap.Buildings.Add(new CrownBuildingDefinition{Id="second",Owner=-1,Anchor=new CrownCell(10,10)});
            var captureState=new CrownBattleState{ActiveMap=captureMap,MapId=captureMap.Id};
            foreach(var d in captureMap.Buildings)captureState.Buildings.Add(new CrownBuildingState{Id=d.Id,Owner=-1});
            try
            {
                foreach(var d in captureMap.Buildings)CrownEconomyRules.AddUnit(captureState,"Empire_Spearman",0,d.Anchor,false);
                CrownActionRules.SettleVillageCapture(captureState);CrownActionRules.SettleVillageCapture(captureState);captureState.Events.Clear();
                CrownActionRules.SettleVillageCapture(captureState);
                Check(captureState.Events.Count==4 && captureState.Events[0].Kind=="占领完成" && captureState.Events[1].Kind=="村庄庆典" &&
                    captureState.Events[2].Kind=="占领完成" && captureState.Events[3].Kind=="村庄庆典" &&
                    captureState.Events[0].SubjectId==captureState.Events[1].SubjectId && captureState.Events[2].SubjectId==captureState.Events[3].SubjectId,
                    "authoritative simultaneous captures queue each settlement's flag/wave followed immediately by its fireworks");
            }
            finally{foreach(var u in captureState.Units)u.CollectToPool();captureState.Units.Clear();}
            File.WriteAllLines(Output+"cell-speed-verification.txt",records);return string.Join("\n",records);
        }
        public static string RunTransitions()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool value,string text){if(!value)throw new InvalidOperationException(text);records.Add("PASS "+text);}
            var map=new CrownMapDefinition{Id="transition-proof",Width=14,Height=7};
            map.Buildings.Add(new CrownBuildingDefinition{Id="center",Anchor=new CrownCell(3,3),TemplateId="village-spawn-4"});
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,
                Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}},new CrownArmyState{Info={Faction=CrownFaction.Goblin}}}};
            state.Buildings.Add(new CrownBuildingState{Id="center",Owner=0});
            using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            try
            {
                CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,true);layout.Bind(material);layout.PrepareSurface(material);
                int baked=layout.BakeCount;
                Color Sample(int x,int y)=>((Texture2D)material.GetTexture("_FactionCells")).GetPixel(x,map.Height-1-y);
                var before=Sample(3,3);
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state);
                layout.Factions.Update(state,true);layout.PrepareSurface(material);
                Check(layout.Factions.IsTransitioning && Sample(3,3)==before,"changed terrain starts at its displayed old faction");
                Check(layout.BakeCount==baked+1 && material.GetFloat("_UseFactionTransition")==1,"transition bakes its target once and preserves the source cache");
                layout.Factions.TickTransition(CrownPresentation.TerritoryStepSeconds*.5f);
                var near=Sample(3,3);var far=Sample(6,3);
                Check(near.g>far.g && near.g>0 && near.g<1,"conversion fades outward from the nearest target-faction settlement");
                Check(Mathf.Abs(near.r+near.g+near.b+near.a-1)<.02f,"interpolated faction weights remain normalized");
                state.Buildings[0].Owner=2;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                layout.Factions.Update(state,true);layout.PrepareSurface(material);
                Check(Sample(3,3)==near,"interrupted transition continues from displayed colour without jumping");
                layout.Factions.TickTransition(layout.Factions.TransitionRemainingSeconds+.001f);layout.PrepareSurface(material);
                Check(!layout.Factions.IsTransitioning && Sample(3,3).b==1 && layout.BakeCount==baked+2,"interrupted transition bakes one replacement target and reuses it at completion");
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state);layout.Factions.Update(state,true);
                layout.Factions.TickTransition(0,true);
                Check(!layout.Factions.IsTransitioning && Sample(3,3).g==1,"skip resolves all outstanding transitions immediately");
                var config=DataApi.GetData<CrownPresentationData>();
                Check(TaskApi.PreloadTaskDefinition(config.CaptureFlagLandSoundTask),"configured flag landing sound Task exists");
                Check(!ShaderUtil.ShaderHasError(material.shader),"animated terrain shader has no compilation errors");
                using(var ui=BbxCommon.Ui.UiApi.EditorOperation.BeginPreloadedViewValidationScope())
                {
                    var root=new GameObject("Capture flag verification",typeof(RectTransform));
                    CrownVillageController village=null;
                    try
                    {
                        var prefab=ResourceApi.LoadGameObject("CrownVillage").GetComponent<CrownVillageView>();
                        village=(CrownVillageController)BbxCommon.Ui.UiApi.OpenUiController(prefab,BbxCommon.Ui.UiApi.GetUiControllerTypeId<CrownVillageController>(),root.transform);
                        village.PlaceFlag(new Vector2(30,40),(RectTransform)root.transform);
                        foreach(int color in new[]{0x497DCD,0xCD4949,0x49CD7D})
                        {
                            village.ShowCaptureDrop(color,0);
                            Check(village.FlagDrawRoot.anchoredPosition.y>40,"shared flag starts in the air: "+color);
                            village.ShowCaptureDrop(color,CrownPresentation.CaptureFlagDropSeconds);
                            Check(village.FlagDrawRoot.anchoredPosition==new Vector2(30,40),"flag reaches the settlement ground: "+color);
                            village.ShowCaptureDrop(color,0);village.ResetCaptureDrop();
                            Check(village.FlagDrawRoot.anchoredPosition==new Vector2(30,40),"interrupted flag restores its reusable position: "+color);
                        }
                    }
                    finally{village?.Close();UnityEngine.Object.DestroyImmediate(root);}
                }
                CheckTerrainVariants(material,Check);
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"transition-verification.txt",records);}
        }
        private static void CheckTerrainVariants(Material material,Action<bool,string> check)
        {
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            foreach(int width in new[]{20,48})
            {
                var map=new CrownMapDefinition{Id="terrain-variants",Width=width,Height=12};
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Werewolf}},new CrownArmyState{Info={Faction=CrownFaction.Werewolf}}}};
                foreach(int x in new[]{2,11,18})
                {
                    int owner=x==18?1:0;
                    map.Buildings.Add(new CrownBuildingDefinition{Id="site"+x,Headquarters=x!=11,Owner=owner,
                        TemplateId=x==11?"village-spawn-4":catalog.HeadquartersTemplate(CrownFaction.Werewolf,1).Id,Anchor=new CrownCell(x,5)});
                    state.Buildings.Add(new CrownBuildingState{Id="site"+x,Owner=owner,Prosperity=3});
                }
                using var factions=new CrownFactionTerrainLayout(map,catalog);
                CrownTerritoryRules.Refresh(state);factions.Update(state,true);
                var skills=state.Armies[0].Progression.GlobalSkills;
                skills.Add(new CrownFactionSkillState{Id="full-moon",TerrainState="FullMoon",EndsOwnTurn=4,LockUnitOrdersDuringTransition=true});
                factions.Update(state,true);factions.Bind(material);
                var texture=(Texture2D)material.GetTexture("_TerrainTint");
                float Sample(int dx,int dy=0)=>texture.GetPixel(2+dx,map.Height-6-dy).r;
                float night=CrownFactionCsvData.Get(CrownFaction.Werewolf).TerrainDocument.TerrainTint("FullMoon").r;
                const float cellsPerSecond=2.5f;
                const float fiveCells=5f/cellsPerSecond,halfCell=.5f/cellsPerSecond;
                check(factions.UnitOrdersLocked,"orders locked on expansion, width "+width);
                factions.TickTransition(fiveCells);
                check(Mathf.Abs(Sample(0)-night)<.01f && Sample(5)==1,"moon starts at headquarters");
                factions.Update(state,true);factions.TickTransition(halfCell);
                float half=(1+night)/2;
                check(Mathf.Abs(Sample(5)-half)<.01f && Sample(5)==Sample(3,4) && Sample(10)==1,
                    "fixed 2.5 cells per second, including diagonals and across a friendly settlement");
                factions.TickTransition(fiveCells);
                check(Mathf.Abs(Sample(10)-half)<.01f && Sample(16)==1,"ten-cell arrival and same-faction isolation");
                var owners=state.Territory.FactionInfluence.PlayerCells;
                float edge=Enumerable.Range(0,owners.Length).Where(i=>owners[i]==0)
                    .Max(i=>new Vector2(i%width-2,i/width-5).magnitude)/cellsPerSecond;
                factions.TickTransition(edge-2*fiveCells-halfCell);
                check(factions.UnitOrdersLocked,"last owned tile is still fading");
                factions.TickTransition(2*halfCell+.01f);
                check(!factions.UnitOrdersLocked && Mathf.Abs(Sample(10)-night)<.01f,"unowned map corners do not delay orders");
                skills.Clear();factions.Update(state,true);
                factions.TickTransition(edge-2*fiveCells+halfCell);
                check(factions.UnitOrdersLocked && Mathf.Abs(Sample(10)-half)<.01f && Mathf.Abs(Sample(5)-night)<.01f,
                    "day returns from the current reach after source removal");
                factions.Update(state,true);factions.TickTransition(fiveCells);
                check(Sample(10)==1 && Mathf.Abs(Sample(5)-half)<.01f && Sample(5)==Sample(3,4) &&
                    Mathf.Abs(Sample(0)-night)<.01f,"inward front reaches equal distances together, headquarters last");
                factions.TickTransition(0,true);
                check(Sample(0)==1 && !factions.UnitOrdersLocked,"skip completes terrain and releases orders");
                if(width!=48)continue;

                // A siege unit counts even though it does not change form.
                var moving=new CrownUnitState{UnitId="Werewolf_Trebuchet",Owner=0,Hp=1,Cell=new CrownCell(28,5)};
                var displayed=new List<CrownUnitState>{moving,
                    new(){Owner=0,Hp=0,Cell=new CrownCell(47,5)},
                    new(){Owner=1,Hp=1,Cell=new CrownCell(46,5)}};
                skills.Add(new CrownFactionSkillState{Id="full-moon",TerrainState="FullMoon",EndsOwnTurn=4,LockUnitOrdersDuringTransition=true});
                factions.Update(state,true,displayed);
                factions.TickTransition(27/cellsPerSecond+.01f);
                check(factions.UnitOrdersLocked,"outer cell of an owned siege unit is included");
                factions.TickTransition(1/cellsPerSecond);
                check(!factions.UnitOrdersLocked,"dead and foreign units do not extend the wave");
                moving.Cell=new CrownCell(23,5);
                skills.Clear();factions.Update(state,true,displayed);
                factions.TickTransition((22-10)/cellsPerSecond+halfCell);
                check(Mathf.Abs(Sample(10)-half)<.01f,"return radius uses the new position");
                factions.TickTransition(0,true);

                foreach(var site in state.Buildings)site.Owner=-1;
                CrownTerritoryRules.Refresh(state);
                skills.Add(new CrownFactionSkillState{Id="full-moon",TerrainState="FullMoon",EndsOwnTurn=4,LockUnitOrdersDuringTransition=true});
                factions.Update(state,true);
                check(!factions.UnitOrdersLocked,"no territory or units means no order lock on expansion");
                skills.Clear();factions.Update(state,true);
                check(!factions.UnitOrdersLocked,"no affected cells means no order lock");
            }
        }
        public static string RunBoardTransitions()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var ui=BbxCommon.Ui.UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool value,string text){records.Add((value?"PASS ":"FAIL ")+text);if(!value)throw new InvalidOperationException(text);}
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            CrownBoardController board=null;RenderTexture target=null;Texture2D image=null;var previous=RenderTexture.active;
            const System.Reflection.BindingFlags boardMembers=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var componentField=typeof(CrownBoardController).GetField("component",boardMembers);
            var refreshTrees=typeof(CrownBoardController).GetMethod("RefreshForestDrawings",boardMembers);
            try
            {
                var root=new GameObject("Board terrain transition verification",typeof(RectTransform),typeof(Canvas));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;((RectTransform)root.transform).sizeDelta=new Vector2(720,432);
                var source=ResourceApi.LoadGameObject("CrownBoard").GetComponent<CrownBoardView>();
                board=(CrownBoardController)BbxCommon.Ui.UiApi.OpenUiController(source,BbxCommon.Ui.UiApi.GetUiControllerTypeId<CrownBoardController>(),root.transform,true);
                var view=board.GetComponentInChildren<CrownBoardView>(true);var viewport=view.GetComponent<CrownBattleSpriteViewport>();
                // Detached worlds and cameras are still owned by this preview scene for cleanup.
                foreach(var go in new[]{view.Board.gameObject,viewport.ForegroundWorld.gameObject,viewport.Camera.gameObject,viewport.ForegroundCamera.gameObject})
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go.transform.root.gameObject,scene);
                viewport.Camera.scene=scene;
                var material=view.MapTerrain.Renderer.sharedMaterial;
                Check(view.MapTerrain.material!=null && material==view.MapTerrain.material && material.shader==source.TerrainSurfaceMaterial.shader,
                    "actual board SpriteRenderer is bound to its live terrain material rather than the cached-texture sprite shader");
                var map=new CrownMapDefinition{Id="native-transition-proof",Width=15,Height=9};
                map.Buildings.Add(new CrownBuildingDefinition{Id="capture",TemplateId="village-spawn-4",Anchor=new CrownCell(4,4)});
                for(int y=5;y<=6;y++)for(int x=6;x<=9;x++)
                    map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(0,0),Terrain=CrownTerrain.Forest});
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(map.Width-1,map.Height-1),Terrain=CrownTerrain.Forest});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}}}};
                state.Buildings.Add(new CrownBuildingState{Id="capture",Owner=0,Prosperity=3});
                using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
                CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,true);layout.Bind(material);
                material.SetFloat("_ForestOpacity",0);layout.PrepareSurface(material);
                material.SetMatrix("_WorldToMap",Matrix4x4.identity);material.SetVector("_PreviewCell",Vector4.zero);
                view.MapTerrain.rectTransform.sizeDelta=new Vector2(720,432);view.MapTerrain.texture=layout.Surface;view.MapTerrain.enabled=true;
                foreach(var renderer in view.Board.GetComponentsInChildren<SpriteRenderer>(true))if(renderer!=view.MapTerrain.Renderer)renderer.enabled=false;
                componentField.SetValue(board,new CrownBattleComponent{State=state,Terrain=layout});
                refreshTrees.Invoke(board,new object[]{map});
                // Each plant also owns a sorting group for its shadow. Only direct children are rows.
                var rows=view.Tiles.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>()
                    .Where(group=>group.transform.parent==view.Tiles.transform).ToArray();
                var expectedRows=layout.Forests.Drawings.GroupBy(p=>p.Cell.Y).ToArray();
                Check(rows.Length==expectedRows.Length && view.Tiles.ItemWrapper.Count==layout.Forests.Drawings.Count,
                    "native board binds one pooled renderer per plant, including at map corners");
                foreach(var expectedRow in expectedRows)
                {
                    int y=expectedRow.Key;
                    var row=rows.Single(g=>g.sortingOrder==CrownSpriteOrder.ForestCell(0,y,map.Width));
                    Check((y==0 || CrownSpriteOrder.UnitCell(map.Width-1,y-1,map.Width)<row.sortingOrder) &&
                        row.sortingOrder<CrownSpriteOrder.UnitCell(0,y,map.Width),"native forest row keeps the adjacent unit depths: "+y);
                    var drawn=row.GetComponentsInChildren<CrownTileView>().Select(tile=>tile.Terrain.Renderer).OrderBy(renderer=>renderer.sortingOrder).ToArray();
                    var expected=expectedRow.ToArray();
                    Check(drawn.Length==expected.Length && drawn.Select((renderer,i)=>
                        renderer.sortingOrder==i && Vector2.Distance(
                            ((RectTransform)renderer.GetComponentInParent<CrownTileView>().transform).anchoredPosition,
                            new Vector2((expected[i].DrawRect.center.x-map.Width*.5f)*48,
                                (map.Height*.5f-expected[i].DrawRect.center.y)*48))<.01f).All(valid=>valid),
                        "native row orders individual plants at the authored positions: "+y);
                }
                target=new RenderTexture(720,432,24,RenderTextureFormat.ARGB32){name="Native board transition evidence"};target.Create();
                image=new Texture2D(720,432,TextureFormat.RGBA32,false);
                viewport.Camera.enabled=false;viewport.Camera.targetTexture=target;viewport.Camera.orthographicSize=216;viewport.Camera.aspect=720f/432;
                viewport.Camera.transform.SetPositionAndRotation(new Vector3(0,0,-100),Quaternion.identity);viewport.Camera.clearFlags=CameraClearFlags.SolidColor;viewport.Camera.backgroundColor=Color.magenta;
                Color[] Frame(string name)
                {
                    refreshTrees.Invoke(board,new object[]{map});
                    Canvas.ForceUpdateCanvases();view.MapTerrain.Refresh();
                    UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();viewport.Camera.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,720,432),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());
                    Color Sample(int x,int y)
                    {
                        Color sum=Color.clear;
                        for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++)sum+=image.GetPixel(x*48+24+dx,(map.Height-1-y)*48+24+dy);
                        return sum/25;
                    }
                    return new[]{Sample(4,3),Sample(10,4),Sample(14,0)};
                }
                float Difference(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b);
                var before=Frame("board-transition-before");int bakes=layout.BakeCount;
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                layout.Factions.Update(state,true);layout.PrepareSurface(material);
                var start=Frame("board-transition-start");
                Check(Difference(before[0],start[0])<.003f && Difference(before[1],start[1])<.003f,
                    "transition start preserves the old cached texture: near="+Difference(before[0],start[0])+", far="+Difference(before[1],start[1]));
                layout.Factions.TickTransition(CrownPresentation.TerritorySecondsPerCell*2f);layout.PrepareSurface(material);
                var early=Frame("board-transition-early");
                Check(Difference(before[0],early[0])>.005f,"native camera pixels change near the captured settlement before animation ends");
                Check(Difference(before[1],early[1])<.003f,"native camera pixels farther away retain their old texture before the wave arrives");
                Check(Difference(before[2],early[2])<.003f,"terrain outside the changed region keeps its original texture throughout the fade");
                Check(layout.BakeCount==bakes+1,"visible intermediate frames reuse the target baked at transition start");
                layout.Factions.TickTransition(CrownPresentation.TerritorySecondsPerCell*4f);layout.PrepareSurface(material);Frame("board-transition-late");
                layout.Factions.TickTransition(layout.Factions.TransitionRemainingSeconds+.001f);layout.PrepareSurface(material);
                var final=Frame("board-transition-final");
                Check(Difference(before[1],final[1])>.005f,"native camera pixels eventually convert at the outer wave radius");
                Check(!layout.Factions.IsTransitioning && layout.BakeCount==bakes+1 && material.GetFloat("_UseBakedSurface")==1,"actual renderer returns to the single final terrain cache");
                state.Buildings[0].Owner=0;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                layout.Factions.Update(state,true);layout.PrepareSurface(material);layout.Factions.TickTransition(CrownPresentation.TerritorySecondsPerCell*2f);
                var interrupted=Frame("board-transition-interrupted-before");
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                layout.Factions.Update(state,true);layout.PrepareSurface(material);
                var resumed=Frame("board-transition-interrupted-after");
                Check(Difference(interrupted[0],resumed[0])<.003f && Difference(interrupted[1],resumed[1])<.003f,"retargeting preserves the currently displayed terrain instead of reverting to a base texture");
                int retargetBakes=layout.BakeCount;
                layout.Factions.TickTransition(0,true);layout.PrepareSurface(material);
                Check(layout.BakeCount==retargetBakes && material.GetFloat("_UseFactionTransition")==0 && material.GetTexture("_FactionSourceSurface")==null,"skip returns directly to the prepared target and releases the temporary source cache");
                foreach(float zoom in new[]{.5f,2f,4f})
                {
                    viewport.Camera.orthographicSize=216/zoom;viewport.Camera.transform.position=new Vector3(48,-24,-100);
                    var oldView=Frame("board-continuity-"+zoom+"-before");
                    state.Buildings[0].Owner=1-state.Buildings[0].Owner;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                    layout.Factions.Update(state,true);layout.PrepareSurface(material);
                    var firstView=Frame("board-continuity-"+zoom+"-start");
                    Check(Difference(oldView[0],firstView[0])<.003f && Difference(oldView[1],firstView[1])<.003f,"panned terrain retains its texture at transition start, zoom="+zoom);
                    layout.Factions.TickTransition(0,true);layout.PrepareSurface(material);
                }
                view.MapTerrain.texture=null;
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally
            {
                RenderTexture.active=previous;
                if(board!=null)componentField.SetValue(board,null);
                board?.Close();board?.Destroy();
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(image!=null)UnityEngine.Object.DestroyImmediate(image);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                File.WriteAllLines(Output+"board-transition-verification.txt",records);
            }
        }
        private static void CheckRoadGeometryTags(CrownMapCatalogData catalog,Action<bool,string> check)
        {
            var map=new CrownMapDefinition{Id="extended-road-geometry-proof",Width=26,Height=17};
            void Place(int x,int y,CrownTerrain type)=>map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=type});
            void Road(int x,int y)=>Place(x,y,CrownTerrain.Road);

            for(int x=4;x<=7;x++)Road(x,5);
            Road(4,6);Road(4,7);Road(7,4);Road(7,3);
            for(int y=3;y<=6;y++)Road(12,y);
            Road(11,3);Road(10,3);Road(13,6);Road(14,6);

            for(int x=6;x<=9;x++)Road(x,13);
            for(int y=10;y<=12;y++)Road(6,y);
            Road(17,3);Road(18,3);Road(18,4);Road(19,4);Road(20,4);
            Road(16,7);Road(17,7);Road(18,7);Road(19,7);Road(16,8);

            for(int x=17;x<=20;x++){Road(x,11);Road(x,12);}
            Place(21,11,CrownTerrain.Bridge);Place(22,11,CrownTerrain.Water);
            using var layout=CrownTerrainAdapter.Build(map,catalog);
            var pixels=layout.Topology.GetPixels32();
            Color32 Tag(int x,int y)=>pixels[(map.Height-1-y)*map.Width+x];
            check(Enumerable.Range(0,4).All(step=>Tag(4+step,5).r==34+8*step),
                "opposed horizontal bends share an extended dry span");
            check(Enumerable.Range(0,4).All(step=>Tag(12,3+step).r==36+8*step),
                "opposed vertical bends share an extended dry span");
            check(Tag(6,13).r==68 && Tag(7,13).r==72 && Tag(6,12).r==76 && Tag(8,13).r==0,
                "a broad corner extends only into its first two approach cells");
            check(Tag(16,7).r==78 && Tag(17,7).r==82 && Tag(16,8).r==0,
                "a corner can soften its straight approach while preserving a short connected end");
            check(Tag(18,3).g>>2==4 && Tag(18,4).g>>2==3,
                "compact vertical turn pairs use the shader's south and north links");
            check(Tag(20,11).r==0 && Tag(20,12).r==0 && Tag(21,11).r>=128 && Tag(22,11).r==255,
                "wide roads and bridge landings retain topology, and water keeps the wet flag");
        }
        public static string RunPlayerEdges()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool ok,string label){records.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new InvalidOperationException(label);}
            var map=new CrownMapDefinition{Id="player-edges-proof",Width=16,Height=10};
            for(int x=0;x<16;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,5),Terrain=CrownTerrain.Road});
            for(int x=0;x<16;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,0),Terrain=CrownTerrain.Water});
            for(int p=0;p<2;p++)map.Buildings.Add(new CrownBuildingDefinition{Id="edge-"+p,TemplateId="village-spawn-4",Anchor=new CrownCell(p==0?3:12,5),Owner=p,Headquarters=true});
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id};
            state.Buildings.Clear();
            for(int p=0;p<2;p++)state.Buildings.Add(new CrownBuildingState{Id="edge-"+p,Owner=p,Prosperity=3});
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
            try
            {
                var competitionMap=new CrownMapDefinition{Id="no-faction-merging",Width=12,Height=1};
                var competition=new CrownBattleState{ActiveMap=competitionMap,MapId=competitionMap.Id,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}}}};
                int[] positions={0,3,8};
                for(int p=0;p<3;p++)
                {
                    competitionMap.Buildings.Add(new CrownBuildingDefinition{Id="independent-"+p,Anchor=new CrownCell(positions[p],0),Owner=p,Headquarters=true});
                    competition.Buildings.Add(new CrownBuildingState{Id="independent-"+p,Owner=p});
                }
                CrownTerritoryRules.Refresh(competition);
                Check(competition.Territory.OwnerAt(new CrownCell(6,0))==2 && competition.Territory.FactionInfluence.Cells[6]==(int)CrownFaction.Republic,
                    "two Empire players cannot combine contributions to overrule the independent Republic winner");
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    for(int p=0;p<state.Armies.Length;p++)state.Armies[p].Info.Faction=faction;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    var influence=state.Territory.FactionInfluence;
                    bool consistent=true;
                    for(int i=0;i<influence.Cells.Length;i++)consistent&=influence.PlayerCells[i]==state.Territory.CellOwners[i];
                    Check(consistent,"all displayed player cells match authoritative territory "+faction);
                    Check(influence.PlayerCells[5*16+3]==0 && influence.PlayerCells[5*16+12]==1,"same-faction players retain independent territory "+faction);
                    var edges=(Texture2D)material.GetTexture("_BorderCells");
                    Color leftScores=edges.GetPixel(7,4),rightScores=edges.GetPixel(8,4);
                    Check(leftScores.r>leftScores.g && rightScores.g>rightScores.r,"independent influence fields cross inside the same-faction frontier "+faction);
                    var document=CrownFactionCsvData.Get(faction).TerrainDocument;
                    string expectedBorder=faction==CrownFaction.Werewolf?"Crown_Terrain_Border_Neutral":"Crown_Terrain_Border_"+faction;
                    Check(document.BorderSpriteKey==expectedBorder && ResourceApi.LoadSprite(expectedBorder)!=null,
                        "faction references the intended border texture "+faction);
                    if(faction==CrownFaction.Werewolf)
                    {
                        float neutralLayer=material.GetFloat("_NeutralBorderLayer");
                        Check(neutralLayer>=0 && material.GetVector("_ExtraFactionBorderLayers").y==neutralLayer,
                            "Werewolf uses the neutral border texture while retaining its own frontier");
                    }
                    Capture(material,map,"player-edges-"+faction,96);
                    if(faction==CrownFaction.Northern)
                    {
                        Capture(material,map,"player-edges-Northern-6x",288);
                        Capture(material,map,"northern-border-closeup-6x",288,new Vector2(7.5f,6));
                    }
                }
                var turnMap=new CrownMapDefinition{Id="in-cell-turning-frontier",Width=14,Height=12};
                for(int y=2;y<11;y++)turnMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(7,y),Terrain=CrownTerrain.Road});
                for(int x=2;x<12;x++)if(x!=7)turnMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,6),Terrain=CrownTerrain.Road});
                var turnState=new CrownBattleState{ActiveMap=turnMap,MapId=turnMap.Id,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Northern}},new CrownArmyState{Info={Faction=CrownFaction.Northern}},new CrownArmyState{Info={Faction=CrownFaction.Republic}}}};
                var anchors=new[]{new CrownCell(2,2),new CrownCell(11,4),new CrownCell(5,10)};
                for(int p=0;p<3;p++)
                {
                    turnMap.Buildings.Add(new CrownBuildingDefinition{Id="turn-"+p,TemplateId="village-spawn-4",Anchor=anchors[p],Owner=p,Headquarters=true});
                    turnState.Buildings.Add(new CrownBuildingState{Id="turn-"+p,Owner=p,Prosperity=3});
                }
                using(var turning=CrownTerrainAdapter.Build(turnMap,DataApi.GetData<CrownMapCatalogData>()))
                {
                    CrownTerritoryRules.Refresh(turnState);turning.Factions.Update(turnState);turning.Bind(material);
                    Capture(material,turnMap,"player-edges-turning",96);
                    Capture(material,turnMap,"player-edges-turning-6x",288);
                    var field=(Texture2D)material.GetTexture("_BorderCells");
                    Color a=field.GetPixel(7,9),b=field.GetPixel(8,9);
                    float denominator=(a.r-a.g)-(b.r-b.g);
                    float fraction=denominator==0?-1:(a.r-a.g)/denominator;
                    Check(fraction>0 && fraction<1,"independent player strength produces a fractional boundary inside a grid interval");
                }
                state.Armies[0].Info.Faction=CrownFaction.Empire;state.Armies[1].Info.Faction=CrownFaction.Goblin;
                CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                Capture(material,map,"player-edges-mixed",96);
                layout.PrepareSurface(material);int bakes=layout.BakeCount;layout.PrepareSurface(material);
                Check(layout.BakeCount==bakes,"stable edge data reuses terrain cache");
                state.Armies[1].Info.Faction=CrownFaction.Empire;
                CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                state.Buildings[1].Owner=0;
                CrownTerritoryRules.MarkDirty(state,map.Buildings[1]);CrownTerritoryRules.FlushDirty(state,map.Buildings[1]);
                layout.Factions.Update(state,true);layout.PrepareSurface(material);
                Check(layout.Factions.IsTransitioning,"same-faction capture animates changing borders");
                int transitionBakes=layout.BakeCount;
                layout.Factions.TickTransition(CrownPresentation.TerritorySecondsPerCell*2);layout.PrepareSurface(material);
                Check(layout.BakeCount==transitionBakes,"edge animation reuses target cache");
                layout.Factions.TickTransition(0,true);layout.PrepareSurface(material);
                Check(!layout.Factions.IsTransitioning && material.GetTexture("_FactionSourceSurface")==null,"edge animation skip releases preserved surface");
                var finalEdges=(Texture2D)material.GetTexture("_BorderCells");
                Check(finalEdges.GetPixel(7,4).g==0 && finalEdges.GetPixel(8,4).g==0,"same-owner former frontier disappears");
                Check(!ShaderUtil.ShaderHasError(material.shader),"border and snow shader has no compile errors");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"player-edge-verification.txt",records);}
            return string.Join("\n",records.FindAll(line=>!line.Contains("projection matches")));
        }
        public static string RunTextureFallbacks()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool ok,string message){records.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new InvalidOperationException(message);}
            var neutral=JsonUtility.FromJson<CrownFactionTerrainDocument>(ResourceApi.LoadTextAsset("CrownFactionTerrain_Neutral").text);
            neutral.Validate("Neutral");
            var map=new CrownMapDefinition{Id="texture-fallback-proof",Width=12,Height=8};
            map.Buildings.Add(new CrownBuildingDefinition{Id="hq",TemplateId="village-spawn-4",Anchor=new CrownCell(6,4),Owner=0,Headquarters=true});
            var placement=new CrownTerrainPlacement{Cell=new CrownCell(8,4),Terrain=CrownTerrain.Hill};map.Terrain.Add(placement);
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState()}};
            state.Buildings.Add(new CrownBuildingState{Id="hq",Owner=0});
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            var rock=new Material(material);var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var go=new GameObject("Native rock fallback");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
            var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=ResourceApi.LoadSprite("Crown_Terrain_Plain_Quiet");renderer.sharedMaterial=rock;
            go.transform.position=new Vector3(120,-24,0);
            go.transform.localScale=new Vector3(62.4f/renderer.sprite.bounds.size.x,62.4f/renderer.sprite.bounds.size.y,1);
            var cameraGo=new GameObject("Fallback camera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraGo,scene);
            var camera=cameraGo.AddComponent<Camera>();camera.scene=scene;camera.enabled=false;camera.orthographic=true;
            camera.transform.position=new Vector3(120,-24,-100);camera.orthographicSize=40;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.blue;
            var target=RenderTexture.GetTemporary(400,400,24);camera.targetTexture=target;
            var image=new Texture2D(400,400,TextureFormat.RGBA32,false);var prior=RenderTexture.active;
            var factionNames=Enum.GetNames(typeof(CrownFaction));
            var table=new List<string>{"| 地形 | Neutral | "+string.Join(" | ",factionNames)+" |",
                "| "+string.Join(" | ",Enumerable.Repeat("---",factionNames.Length+2))+" |"};
            try
            {
                var missing=new CrownFactionTerrainDocument{Faction="Neutral"};bool rejected=false;
                try{missing.Validate("Neutral");}catch(ArgumentException){rejected=true;}
                Check(rejected,"incomplete neutral texture table is rejected");
                var invalidForest=new CrownFactionTerrainDocument{Faction="Empire",Textures=new[]{new CrownFactionTerrainTexture{Terrain="Forest",SpriteKey="Invalid_Forest_Atlas"}}};
                rejected=false;try{invalidForest.Validate(CrownFaction.Empire);}catch(ArgumentException){rejected=true;}
                Check(rejected,"forest atlas cannot bypass its authored template and UV layout");
                foreach(CrownTerrain type in Enum.GetValues(typeof(CrownTerrain)))
                {
                    var row=new List<string>{type.ToString(),neutral.ResolveTexture(type).SpriteKey};
                    Check(ResourceApi.LoadSprite(row[1])!=null,"neutral texture exists "+type);
                    foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                    {
                        var document=CrownFactionCsvData.Get(faction).TerrainDocument;
                        var entry=document.ResolveTexture(type,neutral);row.Add(entry.SpriteKey);
                        Check(ResourceApi.LoadSprite(entry.SpriteKey)!=null,"resolved texture exists "+type+"/"+faction);
                        var absent=new CrownFactionTerrainDocument{Faction=faction.ToString()};
                        Check(absent.ResolveTexture(type,neutral).SpriteKey==neutral.ResolveTexture(type).SpriteKey,"absent faction entry falls back to neutral "+type+"/"+faction);
                    }
                    table.Add("| "+string.Join(" | ",row)+" |");
                }
                using(var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>()))
                {
                    layout.Bind(material);var layers=material.GetVectorArray("_FactionLayers");
                    var palette=(Texture2DArray)material.GetTexture("_FactionTextures");
                    foreach(CrownTerrain type in Enum.GetValues(typeof(CrownTerrain)))
                        if(type!=CrownTerrain.Forest)
                            foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                            {
                                var entries=CrownFactionCsvData.Get(faction).TerrainDocument.Textures;
                                bool configured=Array.Exists(entries,entry=>entry.Type==type);
                                int channel=(int)faction;
                                float layer=layers[(int)type+channel/4*8][channel%4];
                                Check(configured ? layer>=0 && layer<palette.depth : layer==-1,"GPU override matches configured terrain "+type+"/"+faction);
                            }
                }
                foreach(CrownTerrain type in new[]{CrownTerrain.Hill,CrownTerrain.Mountain})
                {
                    Color32[] reference=null;
                    for(int f=-1;f<Enum.GetValues(typeof(CrownFaction)).Length;f++)
                    {
                        placement.Terrain=type;state.Buildings[0].Owner=f<0?-1:0;
                        state.Armies[0].Info.Faction=f<0?CrownFaction.Empire:(CrownFaction)f;
                        CrownTerritoryRules.Refresh(state);
                        using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
                        layout.Factions.Update(state);layout.Bind(material);
                        if(type==CrownTerrain.Hill)
                        {
                            layout.BindRocks(rock,material);
                            rock.SetMatrix("_WorldToMap",Matrix4x4.identity);camera.Render();
                        }
                        else
                        {
                            var mountain=material.GetTexture("_RangeTex") as Texture2D;
                            Check(layout.IsRangeCell(placement.Cell) && mountain!=null && mountain.mipmapCount>1 && !mountain.isReadable,
                                "isolated mountain generates a mipmapped surface");
                            layout.Bind(material);
                            Check(material.GetTexture("_RangeTex")==mountain,"unchanged mountain surface is reused");
                            Graphics.Blit(mountain,target);
                        }
                        RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,400,400),0,0);image.Apply();var pixels=image.GetPixels32();
                        string name=f<0?"Neutral":((CrownFaction)f).ToString();int visible=0;long error=0;
                        for(int i=0;i<pixels.Length;i++)
                        {
                            if(pixels[i].r>10 && pixels[i].g>10)visible++;
                            if(reference!=null)error+=Math.Abs(pixels[i].r-reference[i].r)+Math.Abs(pixels[i].g-reference[i].g)+Math.Abs(pixels[i].b-reference[i].b);
                        }
                        Check(visible>1000,"visible terrain relief "+type+"/"+name);
                        if(reference==null)reference=pixels;
                        else Check(error/(pixels.Length*3f*255)<.01f,"relief matches neutral fallback "+type+"/"+name);
                        File.WriteAllBytes(Output+"fallback-"+type+"-"+name+".png",image.EncodeToPNG());
                    }
                }
                var empire=CrownFactionCsvData.Get(CrownFaction.Empire).TerrainDocument;var original=empire.Textures;
                string originalBorder=empire.BorderSpriteKey;
                try
                {
                    empire.BorderSpriteKey=null;
                    using var fallback=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());fallback.Bind(material);
                    Check(material.GetVector("_FactionBorderLayers").x==material.GetFloat("_NeutralBorderLayer") &&
                        material.GetVectorArray("_FactionEdgeStyles")[0]==material.GetVector("_NeutralEdgeStyle"),"absent faction border uses neutral texture and style");
                }
                finally{empire.BorderSpriteKey=originalBorder;}
                try
                {
                    empire.Textures=new[]{new CrownFactionTerrainTexture{Terrain="Plain",SpriteKey="Missing_Terrain_Resource_Proof"}};
                    using var broken=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());bool failed=false;
                    try{broken.Bind(material);}catch(ArgumentException){failed=true;}
                    Check(failed,"configured but missing texture reports an error instead of hiding a broken reference");
                }
                finally{empire.Textures=original;}
                File.WriteAllLines(Output+"terrain-texture-table.md",table);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally
            {
                RenderTexture.active=prior;camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(rock);
                File.WriteAllLines(Output+"texture-fallback-verification.txt",records);
            }
            return string.Join("\n",records);
        }
        public static string RunNeutralEdges()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool ok,string message){records.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new InvalidOperationException(message);}
            var text=ResourceApi.LoadTextAsset("CrownFactionTerrain_Neutral");
            Check(text!=null,"neutral edge document resolves through ResourceApi");
            var document=JsonUtility.FromJson<CrownFactionTerrainDocument>(text.text);document.Validate("Neutral");
            var sprite=ResourceApi.LoadSprite(document.BorderSpriteKey);
            Check(sprite!=null,"dedicated neutral border sprite resolves");
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Check(importer.mipmapEnabled && importer.mipmapFilter==TextureImporterMipFilter.KaiserFilter &&
                importer.filterMode==FilterMode.Trilinear && importer.mipMapBias==0 && !importer.isReadable &&
                importer.sRGBTexture && importer.wrapMode==TextureWrapMode.Clamp,"neutral border uses shared terrain sampling policy");
            var map=new CrownMapDefinition{Id="neutral-border-proof",Width=16,Height=10};
            for(int x=0;x<map.Width;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,7),Terrain=CrownTerrain.Road});
            map.Buildings.Add(new CrownBuildingDefinition{Id="owned",TemplateId="village-spawn-4",Anchor=new CrownCell(3,5),Owner=0,Headquarters=true});
            map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",TemplateId="village-spawn-4",Anchor=new CrownCell(10,5),Owner=-1});
            var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Northern}}}};
            state.Buildings.Add(new CrownBuildingState{Id="owned",Owner=0});state.Buildings.Add(new CrownBuildingState{Id="neutral",Owner=-1});
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
            try
            {
                foreach(var faction in new[]{CrownFaction.Northern,CrownFaction.Empire})
                {
                    state.Armies[0].Info.Faction=faction;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    Check(layout.Factions.FactionAt(new CrownCell(10,5))==-1,"neutral village retains neutral ownership next to "+faction);
                    float neutralLayer=material.GetFloat("_NeutralBorderLayer");
                    Check(neutralLayer>=0 && neutralLayer!=material.GetVector("_FactionBorderLayers").x,"neutral palette layer is distinct from Empire next to "+faction);
                    Check(material.GetVector("_NeutralEdgeStyle")==new Vector4(document.BorderWidth,document.BorderOpacity,0,document.SnowCover),"neutral style reaches terrain material "+faction);
                    Capture(material,map,"neutral-border-"+faction+"-1x",48);
                    Capture(material,map,"neutral-border-"+faction+"-6x",288,new Vector2(8.9f,5));
                    layout.PrepareSurface(material);int baked=layout.BakeCount;layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked,"unchanged neutral border reuses terrain cache "+faction);
                }
                Check(!ShaderUtil.ShaderHasError(material.shader),"neutral border terrain shader has no errors");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"neutral-border-verification.txt",records);}
            return string.Join("\n",records);
        }
        private static void Capture(Material material,CrownMapDefinition map,string name,int pixelsPerCell,Vector2? closeup=null)
        {
            int width=(closeup.HasValue?1:map.Width)*pixelsPerCell,height=(closeup.HasValue?1:map.Height)*pixelsPerCell;
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;
            var image=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                material.SetFloat("_UseBakedSurface",0);
                material.SetVector("_PreviewCell",closeup.HasValue?new Vector4(closeup.Value.x,closeup.Value.y,0,1):new Vector4(0,0,0,2));
                material.SetColor("_Color",Color.white);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(Texture2D.whiteTexture,target,material);
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}

