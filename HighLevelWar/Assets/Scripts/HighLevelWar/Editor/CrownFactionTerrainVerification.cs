using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Influence, fog, fallback and cached-surface regression using the actual renderer in Edit Mode.</summary>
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
                var winners=new int[16];CrownFactionTerrainRules.Fill(rules,new[]{0},new[]{0},winners);
                Check(winners[7]==0&&winners[8]==-1,"expansion measured from nearest occupied footprint edge");
                rules.Buildings.Clear();foreach(int x in new[]{0,4,8})rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(x,0)});
                CrownFactionTerrainRules.Fill(rules,new[]{0,0,1},new[]{3,3,3},winners);Check(winners[6]==0,"same-faction contributions accumulate");
                rules.Buildings.RemoveAt(2);CrownFactionTerrainRules.Fill(rules,new[]{0,1},new[]{3,0},winners);
                Check(winners[6]==1,"equal contribution resolves to nearest settlement");
                CrownFactionTerrainRules.Fill(rules,new[]{0,1},new[]{0,0},winners);Check(winners[2]==0,"fully equal result uses stable faction order");
                rules.Buildings.Reverse();CrownFactionTerrainRules.Fill(rules,new[]{1,0},new[]{0,0},winners);Check(winners[2]==0,"iteration order does not change exact ties");
                CrownFactionTerrainRules.Fill(rules,new[]{-1,-1},new[]{3,3},winners);Check(Array.TrueForAll(winners,f=>f==-1),"neutral-only influence retains default terrain");
                rules.Buildings.Clear();rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(0,0),Headquarters=true});
                CrownFactionTerrainRules.Fill(rules,new[]{0},new[]{0},winners);
                Check(winners[7]==0&&winners[8]==-1,"headquarters starts with seven-cell influence without prosperity");
                rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(5,0)});
                CrownFactionTerrainRules.Fill(rules,new[]{0,-1},new[]{0,3},winners);
                Check(winners[5]==-1&&winners[7]==-1&&winners[2]==0,"neutral village competes with fixed three-cell influence independently of prosperity");
                CrownFactionTerrainRules.Fill(rules,new[]{0,-2},new[]{0,3},winners);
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
                    Check(material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road].x==1 && material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road].z==1,
                        "other factions retain original road sampling density");
                    Check(layout.Forests.Placements.Count>0,"whole-cell forest templates are assembled into the terrain material");
                    Capture(material,map,"three-factions-1x",48);Capture(material,map,"three-factions-6x",288);
                    layout.PrepareSurface(material);int baked=layout.BakeCount;layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked,"unchanged territory and roads reuse GPU surface");
                    state.Buildings[1].Prosperity=0;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked+1,"prosperity invalidates cached terrain exactly once");
                    state.Buildings[1].Owner=2;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                    Check(layout.Factions.FactionAt(new CrownCell(14,8))==2&&layout.BakeCount==baked+2,"capture updates faction and cached terrain");
                    state.Fog=true;state.Intel=new[]{new CrownIntel{BuildingOwners=new List<int>{0,-2,-2},Prosperity=new List<int>{3,0,0}}};
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);int knownRevision=layout.Factions.Revision;
                    Check(layout.Factions.FactionAt(new CrownCell(24,8))==-1,"unknown settlements do not leak territory through fog");
                    state.Buildings[2].Owner=1;state.Buildings[2].Prosperity=0;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);
                    Check(layout.Factions.Revision==knownRevision,"hidden ownership/prosperity changes do not update observed terrain");
                    state.Intel[0].BuildingOwners[1]=-1;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);knownRevision=layout.Factions.Revision;
                    state.Buildings[1].Owner=0;state.Buildings[1].Prosperity=3;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);
                    Check(layout.Factions.Revision==knownRevision,"last-known neutral village ignores hidden capture and prosperity changes");
                    state.Fog=false;foreach(var building in state.Buildings)building.Owner=-1;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"neutral-default",96);
                    foreach(var building in state.Buildings){building.Owner=2;building.Prosperity=3;}
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"goblin-continuous",96);
                    foreach(var building in state.Buildings)building.Owner=1;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"republic-continuous",96);
                    foreach(var building in state.Buildings)building.Owner=0;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"empire-continuous",96);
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
            float firstWeight=-1,firstDuration=0,step=CrownPresentation.TerritorySecondsPerCell;
            Check(Mathf.Abs(step-.8f)<.0001f,"formal shared configuration is 0.8 seconds per map cell");
            foreach(int prosperity in new[]{0,3})
            {
                var map=new CrownMapDefinition{Id="cell-speed-"+prosperity,Width=24,Height=24};
                map.Buildings.Add(new CrownBuildingDefinition{Id="center",Anchor=new CrownCell(10,10),TemplateId="village-spawn-4"});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false};
                state.Armies[0].Info.Faction=CrownFaction.Empire;state.Armies[1].Info.Faction=CrownFaction.Republic;
                state.Buildings.Add(new CrownBuildingState{Id="center",Owner=0,Prosperity=prosperity});
                using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
                var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);
                    state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                    layout.Factions.Update(state,0,true);
                    float duration=layout.Factions.TransitionRemainingSeconds;
                    var texture=(Texture2D)material.GetTexture("_FactionCells");
                    Color Sample(int x)=>texture.GetPixel(x,map.Height-1-10);
                    layout.Factions.TickTransition(step*.99f);
                    Check(Sample(11).g==0,"one-cell wave has not arrived before one cell-time: prosperity="+prosperity);
                    layout.Factions.TickTransition(step*.51f);
                    float weight=Sample(11).g;
                    Check(Mathf.Abs(weight-.5f)<.01f && Sample(12).g==0,"one-cell point is halfway blended while two-cell point waits: prosperity="+prosperity);
                    if(firstWeight<0){firstWeight=weight;firstDuration=duration;}
                    else Check(Mathf.Abs(weight-firstWeight)<.001f && duration>firstDuration,"larger changed region keeps identical local speed and takes longer overall");
                    layout.Factions.TickTransition(step);
                    Check(Sample(11).g==1 && Mathf.Abs(Sample(12).g-.5f)<.01f,"the same wave front advances exactly one further cell per cell-time: prosperity="+prosperity);
                    battle.State=state;battle.Terrain=layout;battle.ImpactShown=true;
                    battle.AnnouncedTurnPlayer=state.CurrentPlayer;battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                    state.Phase=CrownPhase.Presenting;
                    state.Events.Add(new CrownBattleEvent{Kind="占领完成",SubjectId="center",Cell=map.Buildings[0].Anchor});
                    state.Events.Add(new CrownBattleEvent{Kind="村庄庆典",SubjectId="center",Cell=map.Buildings[0].Anchor});
                    CrownPresentation.Tick(battle,100,1,false);
                    Check(battle.PresentationIndex==0 && battle.PresentationTime<=CrownPresentation.Duration(battle,state.Events[0]),"capture waits for the map wave without accumulating time for later events: prosperity="+prosperity);
                    layout.Factions.TickTransition(layout.Factions.TransitionRemainingSeconds+.001f);
                    CrownPresentation.Tick(battle,0,1,false);
                    Check(battle.PresentationIndex==1 && battle.PresentationEvents[battle.PresentationIndex].Kind=="村庄庆典" && battle.PresentationTime==0,
                        "fireworks start from their first frame only after the actual wave finishes: prosperity="+prosperity);
                }
                finally{battle.Terrain=null;battle.CollectToPool();UnityEngine.Object.DestroyImmediate(material);}
            }
            var captureMap=new CrownMapDefinition{Id="capture-order-proof",Width=16,Height=16};
            captureMap.Buildings.Add(new CrownBuildingDefinition{Id="first",Owner=-1,Anchor=new CrownCell(4,4)});
            captureMap.Buildings.Add(new CrownBuildingDefinition{Id="second",Owner=-1,Anchor=new CrownCell(10,10)});
            var captureState=new CrownBattleState{ActiveMap=captureMap,MapId=captureMap.Id,Fog=false};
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
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,
                Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}},new CrownArmyState{Info={Faction=CrownFaction.Goblin}}},
                Intel=new[]{new CrownIntel{BuildingOwners=new(){0},Prosperity=new(){0}}}};
            state.Buildings.Add(new CrownBuildingState{Id="center",Owner=0});
            using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
            try
            {
                CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0,true);layout.Bind(material);layout.PrepareSurface(material);
                int baked=layout.BakeCount;
                Color Sample(int x,int y)=>((Texture2D)material.GetTexture("_FactionCells")).GetPixel(x,map.Height-1-y);
                var before=Sample(3,3);
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state);
                layout.Factions.Update(state,0,true);layout.PrepareSurface(material);
                Check(layout.Factions.IsTransitioning && Sample(3,3)==before,"changed terrain starts at its displayed old faction");
                Check(layout.BakeCount==baked+1 && material.GetFloat("_UseFactionTransition")==1,"transition bakes its target once and preserves the source cache");
                layout.Factions.TickTransition(CrownPresentation.TerritorySecondsPerCell*.5f);
                var near=Sample(3,3);var far=Sample(6,3);
                Check(near.g>far.g && near.g>0 && near.g<1,"conversion fades outward from the nearest target-faction settlement");
                Check(Mathf.Abs(near.r+near.g+near.b+near.a-1)<.02f,"interpolated faction weights remain normalized");
                state.Buildings[0].Owner=2;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                layout.Factions.Update(state,0,true);layout.PrepareSurface(material);
                Check(Sample(3,3)==near,"interrupted transition continues from displayed colour without jumping");
                layout.Factions.TickTransition(layout.Factions.TransitionRemainingSeconds+.001f);layout.PrepareSurface(material);
                Check(!layout.Factions.IsTransitioning && Sample(3,3).b==1 && layout.BakeCount==baked+2,"interrupted transition bakes one replacement target and reuses it at completion");
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state);layout.Factions.Update(state,0,true);
                layout.Factions.TickTransition(0,true);
                Check(!layout.Factions.IsTransitioning && Sample(3,3).g==1,"skip resolves all outstanding transitions immediately");
                state.Fog=true;layout.Factions.Update(state,0,false);
                Check(Sample(3,3).r==1,"observer snapshot snaps to known faction without exposing actual ownership");
                var config=DataApi.GetData<CrownPresentationData>();
                Check(ResourceApi.LoadAudio(config.CaptureFlagLandSound).GetAwaiter().GetResult()!=null,"configured flag landing sound exists");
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
                        foreach(string key in new[]{"Crown_Village_CaptureFlag_Empire","Crown_Village_CaptureFlag","Crown_Flag_Goblin"})
                        {
                            var flag=ResourceApi.LoadSprite(key);village.ShowCaptureDrop(flag,0x497DCD,0);
                            Check(village.FlagDrawRoot.anchoredPosition.y>40,"faction flag starts in the air: "+key);
                            village.ShowCaptureDrop(flag,0x497DCD,CrownPresentation.CaptureFlagDropSeconds);
                            Check(village.FlagDrawRoot.anchoredPosition==new Vector2(30,40),"flag reaches the settlement ground: "+key);
                            village.ShowCaptureDrop(flag,0x497DCD,0);village.ResetCaptureDrop();
                            Check(village.FlagDrawRoot.anchoredPosition==new Vector2(30,40),"interrupted flag restores its reusable position: "+key);
                        }
                    }
                    finally{village?.Close();UnityEngine.Object.DestroyImmediate(root);}
                }
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines(Output+"transition-verification.txt",records);}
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
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Fog=false,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}}},Intel=Array.Empty<CrownIntel>()};
                state.Buildings.Add(new CrownBuildingState{Id="capture",Owner=0,Prosperity=3});
                using var layout=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
                CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0,true);layout.Bind(material);layout.PrepareSurface(material);
                material.SetMatrix("_WorldToMap",Matrix4x4.identity);material.SetVector("_PreviewCell",Vector4.zero);
                view.MapTerrain.rectTransform.sizeDelta=new Vector2(720,432);view.MapTerrain.texture=layout.Surface;view.MapTerrain.enabled=true;
                foreach(var renderer in view.Board.GetComponentsInChildren<SpriteRenderer>(true))if(renderer!=view.MapTerrain.Renderer)renderer.enabled=false;
                target=new RenderTexture(720,432,24,RenderTextureFormat.ARGB32){name="Native board transition evidence"};target.Create();
                image=new Texture2D(720,432,TextureFormat.RGBA32,false);
                viewport.Camera.enabled=false;viewport.Camera.targetTexture=target;viewport.Camera.orthographicSize=216;viewport.Camera.aspect=720f/432;
                viewport.Camera.transform.SetPositionAndRotation(new Vector3(0,0,-100),Quaternion.identity);viewport.Camera.clearFlags=CameraClearFlags.SolidColor;viewport.Camera.backgroundColor=Color.magenta;
                Color[] Frame(string name)
                {
                    Canvas.ForceUpdateCanvases();view.MapTerrain.Refresh();viewport.Camera.Render();RenderTexture.active=target;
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
                layout.Factions.Update(state,0,true);layout.PrepareSurface(material);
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
                layout.Factions.Update(state,0,true);layout.PrepareSurface(material);layout.Factions.TickTransition(CrownPresentation.TerritorySecondsPerCell*2f);
                var interrupted=Frame("board-transition-interrupted-before");
                state.Buildings[0].Owner=1;CrownTerritoryRules.MarkDirty(state,map.Buildings[0]);CrownTerritoryRules.FlushDirty(state,map.Buildings[0]);
                layout.Factions.Update(state,0,true);layout.PrepareSurface(material);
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
                    layout.Factions.Update(state,0,true);layout.PrepareSurface(material);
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
                RenderTexture.active=previous;board?.Close();board?.Destroy();
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(image!=null)UnityEngine.Object.DestroyImmediate(image);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                File.WriteAllLines(Output+"board-transition-verification.txt",records);
            }
        }
        private static void Capture(Material material,CrownMapDefinition map,string name,int pixelsPerCell)
        {
            int width=map.Width*pixelsPerCell,height=map.Height*pixelsPerCell;
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;
            var image=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                material.SetFloat("_UseBakedSurface",0);material.SetVector("_PreviewCell",new Vector4(0,0,0,2));material.SetColor("_Color",Color.white);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(Texture2D.whiteTexture,target,material);
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}

