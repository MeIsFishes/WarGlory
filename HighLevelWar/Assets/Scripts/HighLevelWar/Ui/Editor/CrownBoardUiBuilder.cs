using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static partial class CrownBoardUiBuilder
    {
        private static void DrawToolbarIcon(Transform parent,bool technology)
        {
            var icon=CrownUiEditor.Rect("Icon",parent,0,0,40,44);icon.localScale=Vector3.one*.78f;parent=icon;
            var gold=new Color(.96f,.77f,.4f);
            if(!technology)
            {
                CrownUiEditor.Image("Keep",parent,0,-2,30,28,gold);
                for(int i=0;i<3;i++)CrownUiEditor.Image("Battlement"+i,parent,-11+i*11,15,8,10,gold);
                CrownUiEditor.Image("Gate",parent,0,-10,8,16,new Color(.025f,.09f,.16f));
            }
            else
            {
                var ruler=CrownUiEditor.Image("Ruler",parent,0,-5,36,5,gold);ruler.rectTransform.localRotation=Quaternion.Euler(0,0,-28);
                for(int i=0;i<4;i++)CrownUiEditor.Image("Tick"+i,ruler.transform,-12+i*8,1,1,3,new Color(.025f,.09f,.16f));
                var left=CrownUiEditor.Image("CompassLeft",parent,-7,0,4,38,gold);left.rectTransform.localRotation=Quaternion.Euler(0,0,-23);
                var right=CrownUiEditor.Image("CompassRight",parent,7,0,4,38,gold);right.rectTransform.localRotation=Quaternion.Euler(0,0,23);
                CrownUiEditor.Image("CompassJoint",parent,0,18,8,7,gold);
            }
        }
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                BuildContents();
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
        public static void ConfigureBarriers(CrownBoardView view)
        {
            var fill=view.CombatFills[1];fill.color=CrownShieldBar.Universal;
            if(view.PhysicalBarrierFill==null)view.PhysicalBarrierFill=Clone("PhysicalShield");
            if(view.MagicalBarrierFill==null)view.MagicalBarrierFill=Clone("MagicalShield");
            view.PhysicalBarrierFill.color=CrownShieldBar.Physical;
            view.MagicalBarrierFill.color=CrownShieldBar.Magical;
            Image Clone(string name)
            {
                var part=Object.Instantiate(fill,fill.transform.parent);
                part.transform.SetSiblingIndex(fill.transform.GetSiblingIndex()+1);
                part.name=name;part.enabled=false;
                return part;
            }
        }
        private static void AddCombatEffects(CrownBoardView view)
        {
            if(view.CombatEffects!=null)return;
            var effects=CrownUiEditor.Rect("CombatEffects",view.Board,0,0,0,0);
            view.CombatEffects=effects.gameObject.AddComponent<UiList>();view.CombatEffects.ArragementType=UiList.EArrangement.Manual;
        }
        private static void AddGlobalSkills(CrownBoardView view)
        {
            if(view.GlobalSkills==null)
                view.GlobalSkills=CrownUiEditor.Rect("GlobalSkills",view.ResourcePanel,0,0,0,106).gameObject.AddComponent<UiList>();
            var rect=(RectTransform)view.GlobalSkills.transform;
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);
            rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(0,106);
            rect.anchoredPosition=Vector2.zero;
            view.GlobalSkills.ArragementType=UiList.EArrangement.Manual;
        }

        public static void UpdateGlobalSkills()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                AddGlobalSkills(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }

        public static void UpdateCombatPreview()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                int sibling=view.CombatPanel!=null?view.CombatPanel.GetSiblingIndex():root.transform.childCount;
                if(view.CombatPanel!=null)UnityEngine.Object.DestroyImmediate(view.CombatPanel.gameObject);
                CrownBattleInteractionUiLayout.BuildCombatPanel(view,(RectTransform)root.transform);
                view.CombatPanel.SetSiblingIndex(sibling);
                CrownUiEditor.LocalizeTexts(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        public static void UpdateMapHoverAnchor()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var anchor=root.GetComponent<CrownBoardView>().CellInfo;
                if(anchor.Find("Text") is Transform text)Object.DestroyImmediate(text.gameObject);
                if(anchor.TryGetComponent<Image>(out var image))Object.DestroyImmediate(image);
                if(anchor.TryGetComponent<CanvasRenderer>(out var renderer))Object.DestroyImmediate(renderer);
                anchor.sizeDelta=Vector2.zero;
                Pin(anchor,new Vector2(0,1),new Vector2(24,-92));
                anchor.gameObject.SetActive(true);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        public static void ConfigureRangeLayer(CrownBoardView view)
        {
            if(view.RangeCellTemplate==null)
            {
                var tile=new GameObject("RangeCell",typeof(SpriteRenderer));
                tile.transform.SetParent(view.OverlayLayer,false);
                tile.layer=CrownBattleSpriteViewport.Layer;
                view.RangeCellTemplate=tile.GetComponent<SpriteRenderer>();
            }
            view.RangeCellTemplate.enabled=false;
            view.RangeCellTemplate.sortingOrder=CrownSpriteOrder.Range;
            view.RangeCellTemplate.sharedMaterial=view.MapGrid.DefaultMaterial;
            var hints=view.CellHints.GetComponent<Canvas>();
            if(hints==null)hints=view.CellHints.gameObject.AddComponent<Canvas>();
            hints.gameObject.layer=CrownBattleSpriteViewport.Layer;
            // Chain labels inherit world-canvas sorting above the native hint sprites.
            hints.overrideSorting=false;
            hints.additionalShaderChannels=view.GetComponent<CrownBattleSpriteViewport>().WorldCanvas.additionalShaderChannels;
        }
        public static void UpdateCombatEffects()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try{var view=root.GetComponent<CrownBoardView>();AddCombatEffects(view);UiApi.EditorOperation.PreInitializeView(view);UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        public static void UpdateBattleMessages()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                AddBattleMessages(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        public static void UpdatePlayerNotices()
        {
            const string path=CrownUiEditor.Folder+"CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                AddPlayerNotices(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if(!saved)throw new System.InvalidOperationException("Failed to save CrownBoard player notices.");
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void AddPlayerNotices(CrownBoardView view)
        {
            const float width=460,height=60,topOffset=124;
            if(view.PlayerNoticeCanvas!=null)
            {
                ((RectTransform)view.PlayerNoticeCanvas.transform).anchoredPosition=new Vector2(0,-topOffset);
                return;
            }
            const string art="Assets/Resources/Crown/Art/UI/";
            var brush=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(art+"Crown_UI_TurnBannerBrush.png");
            var paper=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(art+"Crown_Setup_RulesParchment.png");
            if(brush==null || paper==null)throw new System.InvalidOperationException("Missing player notice artwork.");
            var root=CrownUiEditor.Rect("PlayerNotices",view.transform,0,-topOffset,width,height);
            root.anchorMin=root.anchorMax=new Vector2(.5f,1f);
            view.PlayerNoticeCanvas=root.gameObject.AddComponent<Canvas>();
            view.PlayerNotices=new CanvasGroup[2];
            view.PlayerNoticeLabels=new TMPro.TextMeshProUGUI[2];
            for(int i=0;i<view.PlayerNotices.Length;i++)
            {
                var slot=CrownUiEditor.Rect("Notice"+i,root,0,0,width,height);
                var group=slot.gameObject.AddComponent<CanvasGroup>();
                group.alpha=0;group.interactable=false;group.blocksRaycasts=false;
                var mask=CrownUiEditor.Image("TurnBrushMask",slot,0,0,width,height*1.95f,Color.white);
                mask.sprite=brush;mask.useSpriteMesh=true;
                mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                var background=CrownUiEditor.Rect("Parchment",mask.transform,0,0,width,height).gameObject.AddComponent<RawImage>();
                float crop=Mathf.Min(1,height*paper.width/(width*paper.height));
                background.texture=paper;background.uvRect=new Rect(0,(1-crop)*.5f,1,crop);
                background.color=new Color32(201,169,120,255);background.raycastTarget=false;
                var label=CrownUiEditor.Text("Message",slot,"",0,0,width-64,height-16,21);
                label.alignment=TMPro.TextAlignmentOptions.Center;
                label.color=new Color32(36,23,9,255);label.fontStyle=TMPro.FontStyles.Bold;label.richText=false;
                label.fontSharedMaterial=label.font.material;
                view.PlayerNotices[i]=group;view.PlayerNoticeLabels[i]=label;
                slot.gameObject.SetActive(false);
            }
        }
        public static void UpdateHeadquartersMenu()
        {
            const string path=CrownUiEditor.Folder+"CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                int sibling=view.HeadquartersMenu!=null?view.HeadquartersMenu.GetSiblingIndex():root.transform.childCount;
                if(view.HeadquartersMenu!=null)UnityEngine.Object.DestroyImmediate(view.HeadquartersMenu.gameObject);
                AddHeadquartersMenu(view,(RectTransform)root.transform);
                view.HeadquartersMenu.SetSiblingIndex(sibling);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }

        private static void AddHeadquartersMenu(CrownBoardView view,RectTransform root)
        {
            const string art="Assets/Resources/Crown/Art/UI/";
            const int tierCount=3;
            var topCenter=new Vector2(.5f,1);
            var frame=CrownUiEditor.Image("HeadquartersMenu",root,0,0,464,360,CrownUiColors.Panel,true);
            frame.pixelsPerUnitMultiplier=12;frame.raycastTarget=true;
            view.HeadquartersMenu=frame.rectTransform;
            var paper=CrownUiEditor.Image("Paper",frame.transform,0,0,452,348,CrownUiColors.Parchment,true);
            paper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(art+"Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=12;
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;
            paper.rectTransform.offsetMin=Vector2.one*6;paper.rectTransform.offsetMax=-Vector2.one*6;
            var title=CrownUiEditor.Text("Title",frame.transform,"",0,0,410,36,25);
            Pin(title.transform,topCenter,new Vector2(0,-37));
            title.alignment=TMPro.TextAlignmentOptions.MidlineLeft;title.color=CrownUiColors.Ink;
            var titleLoc=title.gameObject.AddComponent<UiLocText>();
            titleLoc.LocKey="CROWN_HEADQUARTERS";titleLoc.TmpText=title;

            view.HeadquartersTierBorders=new Image[tierCount*4];view.HeadquartersTierCards=new Image[tierCount];
            view.HeadquartersTierModels=new Image[tierCount];view.HeadquartersTierChecks=new GameObject[tierCount];
            view.HeadquartersTierNames=new TMPro.TextMeshProUGUI[tierCount];view.HeadquartersTierLevels=new TMPro.TextMeshProUGUI[tierCount];
            for(int i=0;i<tierCount;i++)
            {
                var card=CrownUiEditor.Image("Tier"+(i+1),frame.transform,0,0,130,168,Color.white);
                Pin(card.transform,topCenter,new Vector2((i-1)*140,-147));
                view.HeadquartersTierCards[i]=card;
                view.HeadquartersTierBorders[i*4]=CrownUiEditor.Image("Top",card.transform,0,83.5f,130,1,Color.white);
                view.HeadquartersTierBorders[i*4+1]=CrownUiEditor.Image("Bottom",card.transform,0,-83.5f,130,1,Color.white);
                view.HeadquartersTierBorders[i*4+2]=CrownUiEditor.Image("Left",card.transform,-64.5f,0,1,166,Color.white);
                view.HeadquartersTierBorders[i*4+3]=CrownUiEditor.Image("Right",card.transform,64.5f,0,1,166,Color.white);
                var model=CrownUiEditor.Image("Model",card.transform,0,22,112,104,Color.white);
                model.preserveAspect=true;view.HeadquartersTierModels[i]=model;
                var name=CrownUiEditor.Text("Name",card.transform,"",0,-42,124,32,22);
                name.fontStyle=TMPro.FontStyles.Bold;
                name.alignment=TMPro.TextAlignmentOptions.Center;name.enableWordWrapping=false;name.color=CrownUiColors.Ink;
                view.HeadquartersTierNames[i]=name;
                var level=CrownUiEditor.Text("Level",card.transform,"",0,-66,124,22,15);
                level.alignment=TMPro.TextAlignmentOptions.Center;level.color=new Color(.39f,.30f,.20f);
                view.HeadquartersTierLevels[i]=level;
                var reached=CrownUiEditor.Image("Reached",card.transform,50,68,20,20,new Color(.35f,.38f,.23f));
                var shortStroke=CrownUiEditor.Image("ShortStroke",reached.transform,-3,-1,2.5f,6,CrownUiColors.Text);
                shortStroke.rectTransform.localRotation=Quaternion.Euler(0,0,42);
                var longStroke=CrownUiEditor.Image("LongStroke",reached.transform,1.5f,1,2.5f,11,CrownUiColors.Text);
                longStroke.rectTransform.localRotation=Quaternion.Euler(0,0,-42);
                view.HeadquartersTierChecks[i]=reached.gameObject;reached.gameObject.SetActive(false);
            }
            var divider=CrownUiEditor.Image("Divider",frame.transform,0,0,408,1,new Color(.57f,.43f,.26f,.40f));
            Pin(divider.transform,topCenter,new Vector2(0,-244));
            var action=CrownUiEditor.Button("Upgrade",frame.transform,"",0,0,270);
            Pin(action.transform,topCenter,new Vector2(0,-289));
            var actionRect=(RectTransform)action.transform;actionRect.sizeDelta=new Vector2(270,92);
            view.HeadquartersUpgradeAction=action;
            view.HeadquartersUpgradeHover=action.gameObject.AddComponent<UiEventListener>();
            var label=action.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            label.name="ActionText";label.rectTransform.sizeDelta=new Vector2(226,29);
            label.fontStyle=TMPro.FontStyles.Bold;label.enableWordWrapping=false;
            view.HeadquartersUpgradeLabel=label;
            var cost=CrownUiEditor.Rect("Cost",actionRect,0,-13,200,22);
            view.HeadquartersCost=cost;
            var atlas=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(art+"Crown_ResourceIcons.png");
            view.HeadquartersFoodCost=AddHeadquartersCost(cost,"Food",-42,0,atlas);
            view.HeadquartersGoldCost=AddHeadquartersCost(cost,"Gold",42,1,atlas);
            frame.gameObject.SetActive(false);
        }

        private static TMPro.TextMeshProUGUI AddHeadquartersCost(RectTransform parent,string name,float x,int index,Texture2D atlas)
        {
            var icon=CrownUiEditor.Rect(name+"Icon",parent,x-19,0,27,27).gameObject.AddComponent<RawImage>();
            icon.texture=atlas;icon.uvRect=new Rect(index/3f,0,1/3f,1);icon.raycastTarget=false;
            var count=CrownUiEditor.Text(name+"Count",parent,"",x+17,0,48,22,16);
            count.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            return count;
        }
        private static void AddBattleMessages(CrownBoardView view)
        {
            if(view.BattleMessages==null)
            {
                var list=CrownUiEditor.Rect("BattleMessages",view.transform,0,0,0,0);
                view.BattleMessages=list.gameObject.AddComponent<UiList>();
                view.BattleMessages.ArragementType=UiList.EArrangement.Manual;
            }
            var rect=(RectTransform)view.BattleMessages.transform;
            var topLeft=new Vector2(0,1);
            rect.anchorMin=rect.anchorMax=rect.pivot=topLeft;
            rect.anchoredPosition=new Vector2(12,-104);
            if(rect.GetComponent<Canvas>()==null)rect.gameObject.AddComponent<Canvas>();
        }
        private static void BuildContents()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownBoard",null,0,0,1920,1080);var v=root.gameObject.AddComponent<CrownBoardView>();v.DefaultShow=true;
            CrownUiEditor.Image("Backdrop",root,0,0,1920,1080,CrownUiEditor.Ink);
            var viewport=CrownUiEditor.Rect("MapViewport",root,0,-36,1920,1008);viewport.gameObject.AddComponent<RectMask2D>();
            v.MapViewport=viewport;
            viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=Vector2.zero;viewport.offsetMax=new Vector2(0,-72);
            var surface=viewport.gameObject.AddComponent<Image>();surface.color=Color.clear;surface.raycastTarget=true;
            v.MapInput=viewport.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var outside=CrownUiEditor.Rect("MapOutside",viewport,0,0,1920,1008).gameObject.AddComponent<RawImage>();
            v.MapOutside=outside;
            outside.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_MapOutside_BluePattern.png");
            if(outside.texture==null)throw new System.InvalidOperationException("Missing map outside artwork");
            outside.color=CrownUiColors.MapOutside;outside.raycastTarget=false;
            outside.rectTransform.anchorMin=Vector2.zero;outside.rectTransform.anchorMax=Vector2.one;
            outside.rectTransform.offsetMin=outside.rectTransform.offsetMax=Vector2.zero;
            v.Board=CrownUiEditor.Rect("Board",viewport,0,0,1152,864);
            v.CameraPanDuration=.55f;v.CameraPanCurve=AnimationCurve.EaseInOut(0,0,1,1);
            v.MapBorder=CrownUiEditor.Image("MapBorder",v.Board,0,0,1168,880,Color.white);
            v.MapBorder.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_MapBorder.png");
            if(v.MapBorder.sprite==null)throw new System.InvalidOperationException("Missing map border artwork");
            v.MapBorder.type=Image.Type.Tiled;v.MapBorder.fillCenter=false;v.MapBorder.pixelsPerUnitMultiplier=8;v.MapBorder.raycastTarget=false;
            var ground=CrownUiEditor.Rect("Tiles",v.Board,0,0,1152,864);v.Tiles=ground.gameObject.AddComponent<UiList>();v.Tiles.ArragementType=UiList.EArrangement.Manual;
            v.MapTerrain=CrownUiEditor.Rect("TerrainSurface",ground,0,0,1152,864).gameObject.AddComponent<CrownSpriteVisual>();
            v.MapForest=CrownUiEditor.Rect("ForestSurface",v.Board,0,0,1152,864).gameObject.AddComponent<CrownSpriteVisual>();
            v.MapForest.PremultipliedTexture=true;
            var unitItems=CrownUiEditor.Rect("UnitItems",v.Board,0,0,1152,864);v.Units=unitItems.gameObject.AddComponent<UiList>();v.Units.ArragementType=UiList.EArrangement.Manual;
            v.MapGrid=CrownUiEditor.Rect("MapGrid",v.Board,0,0,1152,864).gameObject.AddComponent<CrownSpriteVisual>();
            v.MapGrid.color=new Color(.12f,.17f,.12f,.6f);
            v.MapGrid.uvRect=new Rect(0,0,24,18);
            const string gridMaterialPath="Assets/Resources/Crown/Art/UI/Crown_MapGrid.mat";
            var gridMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(gridMaterialPath);
            if(gridMaterial==null)
            {
                var shader=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_MapGrid.shader");
                if(shader==null)throw new System.InvalidOperationException("Missing map grid shader");
                gridMaterial=new Material(shader);UnityEditor.AssetDatabase.CreateAsset(gridMaterial,gridMaterialPath);
            }
            v.MapGrid.material=gridMaterial;
            const string surfacePath="Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat";
            var terrainSurface=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(surfacePath);
            if(terrainSurface==null)
            {
                var shader=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.shader");
                if(shader==null)throw new System.InvalidOperationException("Missing continuous terrain shader");
                terrainSurface=new Material(shader);UnityEditor.AssetDatabase.CreateAsset(terrainSurface,surfacePath);
            }
            terrainSurface.SetTexture("_GroundTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Neutral_Grass.png"));
            terrainSurface.SetTexture("_ShoalTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Shoal.png"));
            terrainSurface.SetTexture("_BridgeTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Bridge.png"));
            terrainSurface.SetTexture("_WaterTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Water.png"));
            terrainSurface.SetTexture("_RoadDirtTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Road.png"));
            terrainSurface.SetTexture("_RoadGravelTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Road_Gravel.png"));
            terrainSurface.SetTexture("_RoadCobbleTex",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/Crown_Terrain_Road_Cobble.png"));
            HighLevelWar.Editor.CrownTerrainAssets.ConfigureRockMaterial(terrainSurface);
            UnityEditor.EditorUtility.SetDirty(terrainSurface);v.TerrainSurfaceMaterial=terrainSurface;
            v.GroundEffects=CrownUiEditor.Rect("GroundEffects",v.Board,0,0,1152,864);
            v.UnitLayer=CrownUiEditor.Rect("Units",v.Board,0,0,1152,864);
            v.VillageForeground=CrownUiEditor.Rect("VillageForeground",v.Board,0,0,1152,864);
            v.Villages=v.VillageForeground.gameObject.AddComponent<UiList>();v.Villages.ArragementType=UiList.EArrangement.Manual;
            v.SettlementParts=CrownUiEditor.Rect("SettlementParts",v.Board,0,0,1152,864).gameObject.AddComponent<UiList>();
            v.SettlementParts.ArragementType=UiList.EArrangement.Manual;
            v.OccludedUnits=CrownUiEditor.Rect("OccludedUnits",v.Board,0,0,1152,864);
            v.OverlayLayer=CrownUiEditor.Rect("GridAndStatus",v.Board,0,0,1152,864);
            var hints=CrownUiEditor.Rect("CellHints",v.OverlayLayer,0,0,1152,864);v.CellHints=hints.gameObject.AddComponent<UiList>();v.CellHints.ArragementType=UiList.EArrangement.Manual;
            v.AreaEffects=CrownUiEditor.Rect("AreaEffects",v.OverlayLayer,0,0,1152,864).gameObject.AddComponent<UiList>();
            v.AreaEffects.ArragementType=UiList.EArrangement.Manual;
            v.MapImpact=CrownSpriteEditor.Image("MapImpact",v.OverlayLayer,0,0,48,48,Color.white);v.MapImpact.enabled=false;
            v.MapFeedback=CrownUiEditor.Text("MapFeedback",v.OverlayLayer,"",0,23,128,28,16);v.MapFeedback.alignment=TMPro.TextAlignmentOptions.Center;v.MapFeedback.enabled=false;
            v.MapFeedback.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();v.MapFeedback.UpdateMeshPadding();
            v.ScatterImpacts=new CrownSpriteVisual[CrownSettlementAttributeInfo.MaximumAttackCount];
            for(int i=0;i<v.ScatterImpacts.Length;i++)
            {
                v.ScatterImpacts[i]=CrownSpriteEditor.Image("ScatterImpact"+i,v.OverlayLayer,0,0,48,48,Color.white);v.ScatterImpacts[i].enabled=false;

            }
            v.SettlementOverlay=CrownUiEditor.Rect("SettlementStatus",v.Board,0,0,1152,864);
            v.Projectile=CrownSpriteEditor.Image("Projectile",v.Board,0,0,32,32,Color.white);v.Projectile.preserveAspect=true;v.Projectile.enabled=false;
            v.ScatterProjectiles=new CrownSpriteVisual[CrownSettlementAttributeInfo.MaximumAttackCount];
            for(int i=0;i<v.ScatterProjectiles.Length;i++)
            {var stone=CrownSpriteEditor.Image("ScatterProjectile"+i,v.Board,0,0,16,16,Color.white);stone.preserveAspect=true;stone.enabled=false;v.ScatterProjectiles[i]=stone;}
            v.HeadquartersUpgrade=CrownUiEditor.Rect("HeadquartersUpgrade",v.Board,0,0,144,144).gameObject.AddComponent<CrownSpriteVisual>();
            v.HeadquartersUpgrade.enabled=false;
            v.UpgradeSmoke=CrownUiEditor.Rect("UpgradeSmoke",v.Board,0,0,144,144).gameObject.AddComponent<CrownSpriteVisual>();
            v.UpgradeMallet=CrownUiEditor.Rect("UpgradeMallet",v.Board,0,0,80,80).gameObject.AddComponent<CrownSpriteVisual>();
            v.UpgradeFireworks=CrownUiEditor.Rect("UpgradeFireworks",v.Board,0,0,192,192).gameObject.AddComponent<CrownSpriteVisual>();
            foreach(var overlay in new[]{v.UpgradeSmoke,v.UpgradeMallet,v.UpgradeFireworks}){overlay.enabled=false;}
            var resourcePanel=CrownUiEditor.Image("ResourcesPanel",root,0,504,1920,72,Color.white,true);resourcePanel.raycastTarget=true;
            var resourceRect=resourcePanel.rectTransform;resourceRect.anchorMin=new Vector2(0,1);resourceRect.anchorMax=Vector2.one;resourceRect.sizeDelta=new Vector2(0,72);resourceRect.anchoredPosition=new Vector2(0,-36);
            v.ResourcePanel=resourceRect;
            v.ResourceGroups=new RectTransform[4];v.ResourceValues=new TMPro.TextMeshProUGUI[4];v.ResourceFlows=new TMPro.TextMeshProUGUI[4];v.ResourceHover=new UiEventListener[4];
            var resourceAtlas=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
            if(resourceAtlas==null)throw new System.InvalidOperationException("Missing Crown resource icons");
            for(int i=0;i<4;i++)
            {
                var group=CrownUiEditor.Rect("ResourceGroup"+i,resourcePanel.transform,0,0,288,68);v.ResourceGroups[i]=group;
                var hoverSurface=group.gameObject.AddComponent<Image>();hoverSurface.color=Color.clear;hoverSurface.raycastTarget=true;
                v.ResourceHover[i]=group.gameObject.AddComponent<UiEventListener>();
                var icon=CrownUiEditor.Rect("Icon",group,-92,0,48,48).gameObject.AddComponent<RawImage>();icon.texture=i==2?UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_SupplyIcon.png"):resourceAtlas;icon.uvRect=i==2?new Rect(0,0,1,1):new Rect(i/3f,0,1/3f,1);if(i==2)icon.rectTransform.sizeDelta=new Vector2(48,48f*icon.texture.height/icon.texture.width);icon.raycastTarget=false;
                if(i==3){icon.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_TributeIcon.png");icon.uvRect=new Rect(0,0,1,1);}
                v.ResourceValues[i]=CrownUiEditor.Text("Value",group,"",56,11,232,48,30);
                v.ResourceValues[i].fontStyle=TMPro.FontStyles.Normal;
                v.ResourceValues[i].enableWordWrapping=false;v.ResourceValues[i].enableAutoSizing=true;v.ResourceValues[i].fontSizeMin=18;v.ResourceValues[i].fontSizeMax=30;v.ResourceValues[i].richText=true;
                v.ResourceFlows[i]=CrownUiEditor.Text("Flow",group,"",48,-19,216,26,18);
                v.ResourceFlows[i].color=new Color(.72f,.71f,.64f,1);
                v.ResourceFlows[i].enableWordWrapping=false;v.ResourceFlows[i].enableAutoSizing=true;v.ResourceFlows[i].fontSizeMin=12;v.ResourceFlows[i].fontSizeMax=18;v.ResourceFlows[i].richText=true;
            }
            v.Technology=CrownUiEditor.Button("Technology",resourcePanel.transform,"",-634,0,64);
            v.Headquarters=CrownUiEditor.Button("Headquarters",resourcePanel.transform,"",-714,0,64);
            v.UnitOverview=CrownUiEditor.Button("UnitOverview",resourcePanel.transform,"",-474,0,64);
            ((RectTransform)v.UnitOverview.transform).sizeDelta=new Vector2(64,56);
            var unitInfo=CrownUiEditor.Image("UnitInfoIcon",v.UnitOverview.transform,0,0,40,44,new Color(.96f,.77f,.4f));
            unitInfo.rectTransform.localScale=Vector3.one*.78f;
            unitInfo.gameObject.AddComponent<UiUnitInfoIcon>();
            ((RectTransform)v.Technology.transform).sizeDelta=((RectTransform)v.Headquarters.transform).sizeDelta=new Vector2(64,56);
            v.TechnologyHover=v.Technology.gameObject.AddComponent<UiEventListener>();
            v.HeadquartersHover=v.Headquarters.gameObject.AddComponent<UiEventListener>();
            v.UnitOverviewHover=v.UnitOverview.gameObject.AddComponent<UiEventListener>();
            DrawToolbarIcon(v.Headquarters.transform,false);DrawToolbarIcon(v.Technology.transform,true);
            AddGlobalSkills(v);
            AddUnitInfo(v,root);
            v.EndTurn=CrownUiEditor.Button("EndTurn",root,"CROWN_TEXT_0618",0,0,160);Pin(v.EndTurn.transform,new Vector2(1,0),new Vector2(-104,96));((RectTransform)v.EndTurn.transform).sizeDelta=new Vector2(160,144);
            v.EndLabel=v.EndTurn.GetComponentInChildren<TMPro.TextMeshProUGUI>();v.EndLabel.fontSize=32;v.EndLabel.rectTransform.sizeDelta=new Vector2(136,144);
            var endImage=v.EndTurn.GetComponent<Image>();
            endImage.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");
            if(endImage.sprite==null)throw new System.InvalidOperationException("缺少战场主要按钮底图");
            endImage.pixelsPerUnitMultiplier=12;
            // Keep the navy primary action opaque over terrain in every state.
            var endColors=v.EndTurn.colors;
            endColors.disabledColor=new Color(.48f,.52f,.58f,1);
            v.EndTurn.colors=endColors;
            v.EndLabel.fontStyle=TMPro.FontStyles.Bold;
            v.Tools=CrownUiEditor.Button("Tools",resourcePanel.transform,"",0,0,56);
            ((RectTransform)v.Tools.transform).sizeDelta=new Vector2(56,56);
            var gear=CrownUiEditor.Image("Gear",v.Tools.transform,0,0,30,30,new Color(.82f,.74f,.53f));
            gear.gameObject.AddComponent<UiGearIcon>();
            var toolImage=CrownUiEditor.Image("ToolPanel",root,0,0,380,512,Color.white,true);Pin(toolImage.transform,new Vector2(1,1),new Vector2(-214,-524));toolImage.raycastTarget=true;v.ToolPanel=toolImage.gameObject;
            v.FullMap=CrownUiEditor.Button("FullMap",toolImage.transform,"CROWN_TEXT_0863",0,194,280);
            v.Objective=CrownUiEditor.Button("Objective",toolImage.transform,"CROWN_TEXT_0864",0,130,280);
            v.Threat=CrownUiEditor.Button("Threat",toolImage.transform,"CROWN_TEXT_0865",0,66,280);
            v.ThreatLegend=CrownUiEditor.Text("ThreatLegend",toolImage.transform,"",0,12,280,110,18);
            v.Log=CrownUiEditor.Button("Log",toolImage.transform,"CROWN_TEXT_0866",0,2,280);
            v.ToggleInfo=CrownUiEditor.Button("ToggleInfo",toolImage.transform,"CROWN_TEXT_0867",0,-62,280);
            v.Pause=CrownUiEditor.Button("Pause",toolImage.transform,"CROWN_TEXT_0398",0,-126,280);v.ToolPanel.SetActive(false);
            v.MythicRitual=CrownUiEditor.Button("MythicRitual",toolImage.transform,"CROWN_RITUAL_TITLE",0,-190,280);
            v.MythicRitualHover=v.MythicRitual.gameObject.AddComponent<UiEventListener>();
            foreach(var tool in new[]{v.FullMap,v.Objective,v.Threat,v.Log,v.ToggleInfo,v.Pause,v.MythicRitual})
            {
                ((RectTransform)tool.transform).sizeDelta=new Vector2(300,56);
                var label=tool.GetComponentInChildren<TMPro.TextMeshProUGUI>();label.fontSize=24;label.rectTransform.sizeDelta=new Vector2(276,50);
            }
            v.Tools.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSize=38;
            v.Tools.GetComponentInChildren<TMPro.TextMeshProUGUI>().color=new Color(.82f,.74f,.53f);
            v.ThreatLegend.fontSize=20;
            v.ConfirmPanel=CrownUiEditor.Image("ConfirmShade",root,0,0,1920,1080,Color.clear).gameObject;v.ConfirmPanel.GetComponent<Image>().raycastTarget=true;
            var confirm=CrownUiEditor.Image("ConfirmPanel",v.ConfirmPanel.transform,0,0,860,790,Color.white,true).transform;v.ConfirmationCard=(RectTransform)confirm;
            var previewPaper=CrownUiEditor.Image("PreviewPaper",confirm,0,0,820,662,Color.white,true);
            previewPaper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");previewPaper.pixelsPerUnitMultiplier=12;
            previewPaper.rectTransform.anchorMin=Vector2.zero;previewPaper.rectTransform.anchorMax=Vector2.one;
            previewPaper.rectTransform.offsetMin=new Vector2(20,108);previewPaper.rectTransform.offsetMax=new Vector2(-20,-20);
            v.Preview=CrownUiEditor.Text("Preview",confirm,"",0,30,750,610,23);v.Preview.color=CrownUiEditor.Ink;
            v.Confirm=CrownUiEditor.Button("Confirm",confirm,"CROWN_TEXT_0873",170,-330,250);v.Cancel=CrownUiEditor.Button("Cancel",confirm,"CROWN_TEXT_0874",-170,-330,250);v.ConfirmPanel.SetActive(false);
            CrownUiEditor.ConfirmationActions(v.Confirm,v.Cancel);
            AddVillagePanels(v,root);
            v.CellInfo=CrownUiEditor.Rect("CellInfo",root,0,0,0,0);
            Pin(v.CellInfo,new Vector2(0,1),new Vector2(24,-92));
            var serif=CrownUiEditor.SerifFont();
            foreach(var text in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))text.font=serif;
            CrownBattleInteractionUiLayout.Add(v,root);
            AddHeroProgression(v,root);
            AddHeroRecruitment(v,root);
            AddHeadquartersMenu(v,root);
            v.SettlementOverlay.SetAsLastSibling();
            AddCombatEffects(v);AddBattleMessages(v);AddPlayerNotices(v);CrownSpriteEditor.ConfigureBoard(v);ConfigureRangeLayer(v);CrownUiEditor.Save(v,"CrownBoard");
        }
        public static void UpdateSettlementOverlay()
        {
            const string path=CrownUiEditor.Folder+"CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                CrownSpriteEditor.ConfigureSettlementOverlay(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if(!saved)throw new System.InvalidOperationException("Could not save settlement overlay.");
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        public static void UpdateVillagePanels()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                int actionsIndex=view.VillageActions.GetSiblingIndex(),infoIndex=view.ConstructionInfo.GetSiblingIndex();
                Object.DestroyImmediate(view.VillageActions.gameObject);
                Object.DestroyImmediate(view.ConstructionInfo.gameObject);
                AddVillagePanels(view,(RectTransform)root.transform);
                view.VillageActions.SetSiblingIndex(actionsIndex);
                view.ConstructionInfo.SetSiblingIndex(infoIndex);
                foreach(var panel in new[]{view.VillageActions,view.ConstructionInfo})
                {
                    panel.GetComponent<Image>().color=CrownUiColors.Panel;
                    foreach(var text in panel.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))text.font=CrownUiEditor.SerifFont();
                }
                CrownUiEditor.LocalizeTexts(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if(!saved)throw new System.InvalidOperationException("Could not save settlement panels");
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }

        private static void AddVillagePanels(CrownBoardView view,RectTransform root)
        {
            view.VillageActions=VillageFrame("VillageActions",root,360,280,56);
            view.VillageTitle=VillageLabel("Title",view.VillageActions,-24,280,40,26);
            view.VillageTitle.fontStyle=TMPro.FontStyles.Bold;
            view.VillageProduction=VillageButton("Production",view.VillageActions,"CROWN_BUILD_OPTION_RecruitOption",75);
            view.VillageHeroRecruit=VillageButton("HeroRecruit",view.VillageActions,"CROWN_HERO_RECRUIT",139);
            view.VillageHint=VillageLabel("Empty",view.VillageActions,-75,280,44,18);
            view.VillageHint.color=CrownUiEditor.Ink;
            view.ConstructionScroll=CrownChoiceUiEditor.Scroll("ConstructionScroll",view.VillageActions,0,0,280,192,out var options);
            var scrollRect=(RectTransform)view.ConstructionScroll.transform;
            scrollRect.anchorMin=Vector2.zero;scrollRect.anchorMax=Vector2.one;
            scrollRect.offsetMin=new Vector2(40,40);scrollRect.offsetMax=new Vector2(-40,-139);
            view.ConstructionOptions=options.gameObject.AddComponent<UiList>();
            view.ConstructionOptions.ArragementType=UiList.EArrangement.Manual;

            view.ConstructionInfo=VillageFrame("ConstructionInfo",root,420,330,76);
            view.ConstructionInfoModel=CrownUiEditor.Image("Model",view.ConstructionInfo,-144,-54,CrownConstructionCardUiBuilder.IconSize,CrownConstructionCardUiBuilder.IconSize,Color.white);
            Pin(view.ConstructionInfoModel.transform,new Vector2(.5f,1),new Vector2(-144,-54));
            view.ConstructionInfoModel.preserveAspect=true;
            view.ConstructionInfoTitle=VillageLabel("Title",view.ConstructionInfo,-24,274,60,26);
            view.ConstructionInfoTitle.rectTransform.anchoredPosition=new Vector2(33,-24);
            view.ConstructionInfoTitle.fontStyle=TMPro.FontStyles.Bold;
            view.ConstructionInfoScroll=CrownChoiceUiEditor.Scroll("InfoScroll",view.ConstructionInfo,0,0,340,182,out var content);
            var infoRect=(RectTransform)view.ConstructionInfoScroll.transform;
            infoRect.anchorMin=Vector2.zero;infoRect.anchorMax=Vector2.one;
            infoRect.offsetMin=new Vector2(40,40);infoRect.offsetMax=new Vector2(-40,-108);
            view.ConstructionInfoEffects=VillageLabel("Effects",content,0,340,100,20);
            view.ConstructionInfoReason=VillageLabel("Reason",content,0,340,64,18);
            view.ConstructionInfoEffects.color=CrownUiEditor.Ink;
            view.ConstructionInfoReason.color=new Color(.57f,.18f,.10f);
            view.ConstructionInfoFoodIncome=VillageIncome("FoodIncome",content,0);
            view.ConstructionInfoGoldIncome=VillageIncome("GoldIncome",content,1);
            view.ConstructionInfoCosts=CrownUiEditor.Rect("Costs",content,0,0,340,36);
            var divider=CrownUiEditor.Image("Divider",view.ConstructionInfoCosts,0,18,340,1,new Color(.45f,.36f,.21f,.35f));
            divider.raycastTarget=false;
            view.ConstructionInfoFoodCost=CrownConstructionCardUiBuilder.AddResourceValue("Food",view.ConstructionInfoCosts,-130,-3,0);
            view.ConstructionInfoGoldCost=CrownConstructionCardUiBuilder.AddResourceValue("Gold",view.ConstructionInfoCosts,-43,-3,1);
            view.VillageActions.gameObject.SetActive(false);
            view.ConstructionInfo.gameObject.SetActive(false);
        }

        private static RectTransform VillageFrame(string name,Transform root,float width,float height,float paperTop)
        {
            var frame=CrownUiEditor.Image(name,root,0,0,width,height,Color.white,true);
            frame.raycastTarget=true;
            var paper=CrownUiEditor.Image("Paper",frame.transform,0,0,width-32,height-paperTop-16,CrownUiColors.Parchment,true);
            paper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=12;paper.raycastTarget=false;
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;
            paper.rectTransform.offsetMin=new Vector2(16,16);paper.rectTransform.offsetMax=new Vector2(-16,-paperTop);
            return frame.rectTransform;
        }

        private static Button VillageButton(string name,RectTransform panel,string key,float top)
        {
            var button=CrownUiEditor.Button(name,panel,key,0,0,280);
            var rect=(RectTransform)button.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(280,64);rect.anchoredPosition=new Vector2(0,-top);
            CrownEditorSkin.StyleMenuRow(button);
            var text=button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            ConfigureVillageButtonLabel(text);
            text.color=CrownUiEditor.Ink;text.fontSize=20;text.fontStyle=TMPro.FontStyles.Bold;
            text.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            var line=CrownUiEditor.Image("Divider",rect,0,-31,280,1,new Color(.45f,.36f,.21f,.22f));
            line.raycastTarget=false;
            return button;
        }

        private static void ConfigureVillageButtonLabel(TMPro.TextMeshProUGUI text)
        {
            var labelRect=text.rectTransform;
            labelRect.anchorMin=Vector2.zero;
            labelRect.anchorMax=Vector2.one;
            labelRect.offsetMin=new Vector2(12,0);
            labelRect.offsetMax=new Vector2(-12,0);
            text.enableWordWrapping=false;
            text.overflowMode=TMPro.TextOverflowModes.Ellipsis;
        }

        private static TMPro.TextMeshProUGUI VillageLabel(string name,RectTransform parent,float y,float width,float height,int size,string key="")
        {
            var label=CrownUiEditor.Text(name,parent,key,0,0,width,height,size);
            var rect=label.rectTransform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,y);
            label.richText=false;label.raycastTarget=false;
            label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            return label;
        }

        private static TMPro.TextMeshProUGUI VillageIncome(string name,RectTransform content,int cell)
        {
            var line=CrownUiEditor.Rect(name,content,0,0,340,28);
            var prefix=VillageLabel("Prefix",line,0,80,28,22,"CROWN_BUILD_OPTION_PerTurn");
            prefix.rectTransform.anchoredPosition=new Vector2(-130,0);
            prefix.color=CrownUiEditor.Ink;
            prefix.fontStyle=TMPro.FontStyles.Bold;
            var amount=CrownConstructionCardUiBuilder.AddResourceValue("Resource",line,-48,0,cell);
            amount.fontStyle=TMPro.FontStyles.Bold;
            return amount;
        }

        private static void Pin(Transform target,Vector2 anchor,Vector2 position)
        {
            var rect=(RectTransform)target;rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=position;
        }
    }
}

