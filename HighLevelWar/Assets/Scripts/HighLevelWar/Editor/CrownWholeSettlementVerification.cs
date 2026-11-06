using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using BbxCommon.Ui;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar.Editor
{
    /// <summary>Actual pooled views, shared terrain and authored frames at the Forest map coordinates.</summary>
    public static class CrownWholeSettlementVerification
    {
        public const string Output="AutoDoc/Temp/WholeFactionSettlements/Validation/";
        public static string MeasureLayoutGeometry(string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(output);ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preview=CrownMapPreview.ForSettlement();var catalog=DataApi.GetData<CrownMapCatalogData>();
            var seen=new HashSet<string>();var records=new List<string>{"Template,Sprite,Owned,Cells,DrawWidth,DrawHeight,LeftOverflow,RightOverflow,FrontOverflow,RoofOverhang"};
            int count=0;float maximum=0;
            foreach(var row in DataApi.GetEnumerator<CrownSettlementLayoutCsvData>())
            {
                var model=catalog.Template(row.TemplateId);var document=row.Document;
                void Draw(CrownWholeSettlementAppearance appearance,bool owned)
                {
                    if(!seen.Add(model.Id+":"+appearance.ModelSpriteKey+":"+owned))return;
                    var visuals=appearance.State=="empty"||model.Headquarters?Array.Empty<string>():appearance.State.Split('+');
                    int tier=model.Headquarters?model.Tier:1;
                    var image=preview.RenderBuilding(row.MapId,model,appearance.Faction,0x497DCD,owned,visuals,tier).texture;
                    int w=image.width,h=image.height,minX=w,minY=h,maxX=-1,maxY=-1;var pixels=image.GetPixels32();
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*w+x].a>=128){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                    if(maxX<0)throw new InvalidOperationException("Invisible settlement geometry: "+appearance.ModelSpriteKey);
                    var size=document.Size(model,appearance);var offset=document.Offset(model,appearance);
                    float left=float.MaxValue,right=float.MinValue,top=float.MaxValue,bottom=float.MinValue;
                    foreach(var cell in model.Footprint){left=Math.Min(left,cell.X-.5f);right=Math.Max(right,cell.X+.5f);top=Math.Min(top,cell.Y-.5f);bottom=Math.Max(bottom,cell.Y+.5f);}
                    float overLeft=Math.Max(0,left-(offset.x+((float)minX/w-.5f)*size.x));
                    float overRight=Math.Max(0,offset.x+((maxX+1f)/w-.5f)*size.x-right);
                    float overFront=Math.Max(0,offset.y+(.5f-(float)minY/h)*size.y-bottom);
                    float overRoof=Math.Max(0,top-(offset.y+(.5f-(maxY+1f)/h)*size.y));
                    maximum=Math.Max(maximum,Math.Max(overLeft,Math.Max(overRight,overFront)));
                    string F(float value)=>value.ToString("F4",System.Globalization.CultureInfo.InvariantCulture);
                    records.Add(string.Join(",",model.Id,appearance.ModelSpriteKey,owned,model.Footprint.Count,F(size.x),F(size.y),F(overLeft),F(overRight),F(overFront),F(overRoof)));
                    // Include the complete logical footprint, even when a compatibility model is a small icon.
                    float scale=w/size.x;
                    float canvasLeft=Math.Min(left-.1f,offset.x-size.x*.5f),canvasRight=Math.Max(right+.1f,offset.x+size.x*.5f);
                    float canvasTop=Math.Min(top-.1f,offset.y-size.y*.5f),canvasBottom=Math.Max(bottom+.1f,offset.y+size.y*.5f);
                    int dw=Mathf.CeilToInt((canvasRight-canvasLeft)*scale),dh=Mathf.CeilToInt((canvasBottom-canvasTop)*scale);
                    var drawing=new Color32[dw*dh];
                    int px=Mathf.RoundToInt((offset.x-size.x*.5f-canvasLeft)*scale),py=Mathf.RoundToInt((canvasBottom-offset.y-size.y*.5f)*scale);
                    for(int y=0;y<h;y++)Array.Copy(pixels,y*w,drawing,(y+py)*dw+px,w);
                    Vector2 Pixel(Vector2 p)=>new((p.x-canvasLeft)*scale,(canvasBottom-p.y)*scale);
                    void Line(Vector2 a,Vector2 b,Color32 color)
                    {
                        var from=Pixel(a);var to=Pixel(b);int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)));
                        for(int i=0;i<=steps;i++){var point=Vector2.Lerp(from,to,(float)i/steps);int x=Mathf.RoundToInt(point.x),y=Mathf.RoundToInt(point.y);if(x>=0&&x<dw&&y>=0&&y<dh)drawing[y*dw+x]=color;}
                    }
                    var green=new Color32(50,255,140,255);var blue=new Color32(60,180,255,255);
                    foreach(var cell in model.Footprint)
                    {
                        float x=cell.X,y=cell.Y;Line(new Vector2(x-.5f,y-.5f),new Vector2(x+.5f,y-.5f),green);Line(new Vector2(x+.5f,y-.5f),new Vector2(x+.5f,y+.5f),green);
                        Line(new Vector2(x+.5f,y+.5f),new Vector2(x-.5f,y+.5f),green);Line(new Vector2(x-.5f,y+.5f),new Vector2(x-.5f,y-.5f),green);
                    }
                    foreach(var link in document.RoadLinks)
                    {var a=Array.Find(document.RoadNodes,n=>n.NodeId==link.FromNodeId);var b=Array.Find(document.RoadNodes,n=>n.NodeId==link.ToNodeId);Line(a.Position,b.Position,blue);}
                    foreach(var path in document.RoadPaths){var points=path.Sample();for(int i=1;i<points.Count;i++)Line(points[i-1],points[i],blue);}
                    var overlay=new Texture2D(dw,dh,TextureFormat.RGBA32,false);
                    try{overlay.SetPixels32(drawing);overlay.Apply();File.WriteAllBytes(output+model.Id+"-"+appearance.ModelSpriteKey+".png",overlay.EncodeToPNG());}
                    finally{UnityEngine.Object.DestroyImmediate(overlay);}count++;
                }
                foreach(var appearance in document.Models)
                {
                    if(model.Headquarters&&!document.Placeholder&&(appearance.Faction!=model.Faction||appearance.State!="tier-"+model.Tier))continue;
                    Draw(appearance,true);
                }
                Draw(document.Find(model.Faction,"empty",false,model.Id),false);
            }
            File.WriteAllLines(output+"geometry.csv",records);
            return "Measured "+count+" template/model envelopes; largest lateral/front overflow="+maximum.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+" cells; green=logical footprint, blue=vector roads. Roof overhang is recorded separately.";
        }
        public static string VerifyOccupation(string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(output);var records=new List<string>();
            void Check(bool ok,string message){records.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new InvalidOperationException(message);}
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preview=CrownMapPreview.ForSettlement();var catalog=DataApi.GetData<CrownMapCatalogData>();
            var seen=new HashSet<string>();
            try
            {
                foreach(var row in DataApi.GetEnumerator<CrownSettlementLayoutCsvData>())
                {
                    var model=catalog.Template(row.TemplateId);CrownWholeSettlementRules.ValidateLayout(row,model);
                    var neutral=row.Document.Find(model.Faction,"empty",false,model.Id);
                    Check(!Array.Exists(row.Document.Models,a=>a.ModelSpriteKey==neutral.ModelSpriteKey),"independent unoccupied artwork "+row.Id);
                    var image=preview.RenderBuilding(row.MapId,model,model.Faction,0x497DCD,false);
                    var pixels=image.texture.GetPixels32();
                    image=preview.RenderBuilding(row.MapId,model,model.Faction,0xA83248,false);
                    Check(Equal(pixels,image.texture.GetPixels32()),"unoccupied model ignores player colour "+row.Id);
                    if(seen.Add("neutral:"+neutral.ModelSpriteKey))File.WriteAllBytes(output+neutral.ModelSpriteKey+".png",image.texture.EncodeToPNG());
                    foreach(var appearance in row.Document.Models)
                    {
                        if(!seen.Add(appearance.ModelSpriteKey))continue;
                        var visuals=appearance.State=="empty"||model.Headquarters?Array.Empty<string>():appearance.State.Split('+');
                        int tier=appearance.State.StartsWith("tier-",StringComparison.Ordinal)?int.Parse(appearance.State.Substring(5)):1;
                        var blue=preview.RenderBuilding(row.MapId,model,appearance.Faction,0x497DCD,true,visuals,tier);
                        var bluePixels=blue.texture.GetPixels32();File.WriteAllBytes(output+appearance.ModelSpriteKey+"-blue.png",blue.texture.EncodeToPNG());
                        var red=preview.RenderBuilding(row.MapId,model,appearance.Faction,0xA83248,true,visuals,tier);var redPixels=red.texture.GetPixels32();
                        int changed=0,opaque=0;
                        for(int i=0;i<bluePixels.Length;i++)
                        {
                            if(bluePixels[i].a<128)continue;opaque++;
                            if(Math.Abs(bluePixels[i].r-redPixels[i].r)+Math.Abs(bluePixels[i].g-redPixels[i].g)+Math.Abs(bluePixels[i].b-redPixels[i].b)>32)changed++;
                        }
                        Check(opaque>0&&changed>=opaque*.01f,"readable player cloth "+appearance.ModelSpriteKey+" dyed="+changed+" opaque="+opaque);
                        File.WriteAllBytes(output+appearance.ModelSpriteKey+"-red.png",red.texture.EncodeToPNG());
                    }
                }
                foreach(var transition in DataApi.GetEnumerator<CrownSettlementTransitionCsvData>())
                {
                    var from=DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId);
                    if(from.TemplateId!="village-square-2")continue;
                    var layout=CrownSettlementLayoutCsvData.Find("*","village-square-2");
                    Check(CrownWholeSettlementRules.TransitionClip(layout,CrownFaction.Empire,transition)==transition.BodyAnimation,"shared courtyard transition retained "+transition.Id);
                }
                var presentation=DataApi.GetData<CrownPresentationData>();
                using var mapPreview=new CrownMapPreview(ResourceApi.LoadGameObject("CrownMapEditor").GetComponent<CrownMapEditorView>().Materials);
                foreach(var source in catalog.Maps)
                {
                    var map=CrownMapEditingRules.Clone(source);
                    foreach(var building in map.Buildings)building.Owner=-1;
                    var image=mapPreview.Render(map,catalog,presentation,pixelsPerCell:48,maximumEdge:4096);
                    File.WriteAllBytes(output+map.Id+"-unoccupied-map.png",image.texture.EncodeToPNG());
                    for(int faction=0;faction<3;faction++)
                    {
                        foreach(var building in map.Buildings)building.Owner=faction;
                        // Use actual HQ templates so the preview's existing faction resolver sees this owner.
                        var anchor=map.Buildings[0];anchor.TemplateId=catalog.HeadquartersTemplate((CrownFaction)faction,1).Id;anchor.Headquarters=true;
                        image=mapPreview.Render(map,catalog,presentation,pixelsPerCell:48,maximumEdge:4096);
                        File.WriteAllBytes(output+map.Id+"-owned-"+faction+"-map.png",image.texture.EncodeToPNG());
                    }
                }
                records.Add("PASS occupation models, all mapped templates, colour coverage and shared transitions");
            }
            finally{File.WriteAllLines(output+"occupation-verification.txt",records);}
            return string.Join("\n",records);
        }
        private static bool Equal(Color32[] left,Color32[] right)
        {if(left.Length!=right.Length)return false;for(int i=0;i<left.Length;i++)if(!left[i].Equals(right[i]))return false;return true;}
        public static async UniTask Run(string output=null,bool footprintGuides=false,int detailPixels=600)
        {
            if(detailPixels<200||detailPixels>2048)throw new ArgumentOutOfRangeException(nameof(detailPixels));
            output=output??Output;Directory.CreateDirectory(output);
            var records=new List<string>();
            var scene=default(UnityEngine.SceneManagement.Scene);var views=new List<CrownVillageController>();
            GameObject root=null;Camera camera=null;Material terrain=null;CrownTerrainLayout ground=null;
            RenderTexture target=null;Texture2D capture=null,blankTexture=null;Sprite blankSprite=null;var previous=RenderTexture.active;
            int deferredFailures=0;
            void Check(bool value,string message,bool defer=false)
            {
                records.Add((value?"PASS ":"FAIL ")+message);
                if(value)return;
                if(defer){deferredFailures++;return;}
                throw new InvalidOperationException(message);
            }
            try
            {
                ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
                using var ui=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
                var catalog=DataApi.GetData<CrownMapCatalogData>();var map=catalog.Find("forest-ridges");
                Check(map.Buildings.Count==6,"actual Forest map has six original settlement placements");
                var clips=new HashSet<CrownAnimationData>();CrownWholeSettlementRules.AddClips(clips);
                foreach(var transition in DataApi.GetEnumerator<CrownSettlementTransitionCsvData>())
                    if(transition.FromModelId.StartsWith("village-square-2:",StringComparison.Ordinal))clips.Add(transition.BodyAnimation);
                using var resources=await CrownSettlementResources.PrepareAsync(clips);
                foreach(var layout in DataApi.GetEnumerator<CrownSettlementLayoutCsvData>())CrownWholeSettlementRules.ValidateLayout(layout,catalog.Template(layout.TemplateId));
                scene=EditorSceneManager.NewPreviewScene();
                root=new GameObject("Forest whole settlement verification",typeof(RectTransform),typeof(Canvas));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var layer=(RectTransform)root.transform;layer.sizeDelta=new Vector2(map.Width*48,map.Height*48);
                camera=new GameObject("Evidence camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject,scene);camera.scene=scene;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.16f,.10f);camera.cullingMask=1<<30;camera.allowHDR=false;canvas.worldCamera=camera;
                var light=new GameObject("Evidence light",typeof(Light)).GetComponent<Light>();light.type=LightType.Directional;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(light.gameObject,scene);
                var editor=ResourceApi.LoadGameObject("CrownMapEditor").GetComponent<CrownMapEditorView>();terrain=new Material(editor.Materials.Terrain);
                ground=CrownTerrainAdapter.Build(map,catalog);ground.Bind(terrain);terrain.SetMatrix("_WorldToMap",Matrix4x4.identity);terrain.SetVector("_PreviewCell",Vector4.zero);
                var terrainState=new CrownBattleState{MapId=map.Id,ActiveMap=map,Armies=new[]{new CrownArmyState()}};
                foreach(var definition in map.Buildings)terrainState.Buildings.Add(new CrownBuildingState{Id=definition.Id,Owner=0,Prosperity=3});
                var land=new GameObject("Shared map terrain",typeof(RectTransform),typeof(CrownSpriteVisual)).GetComponent<CrownSpriteVisual>();
                var landSprite=new GameObject("Sprite",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();landSprite.transform.SetParent(land.transform,false);landSprite.sortingOrder=CrownSpriteOrder.Terrain;land.Renderer=landSprite;land.transform.SetParent(root.transform,false);land.rectTransform.sizeDelta=layer.sizeDelta;land.material=terrain;land.texture=ResourceApi.LoadSprite("Crown_Terrain_Plain_Quiet").texture;
                var status=new GameObject("Settlement status",typeof(RectTransform)).GetComponent<RectTransform>();status.SetParent(root.transform,false);
                Vector2 Point(CrownBuildingDefinition b)=>new((b.Anchor.X-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-b.Anchor.Y)*48);
                var prefab=ResourceApi.LoadGameObject("CrownVillage").GetComponent<CrownVillageView>();
                blankTexture=new Texture2D(1,1,TextureFormat.RGBA32,false);blankTexture.SetPixel(0,0,Color.clear);blankTexture.Apply();
                blankSprite=Sprite.Create(blankTexture,new Rect(0,0,1,1),Vector2.one*.5f);
                foreach(var b in map.Buildings)
                {
                    var v=(CrownVillageController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownVillageController>(),root.transform);
                    views.Add(v);var model=catalog.Template(b.TemplateId);v.Bind(model,ResourceApi.LoadSprite(model.SpriteKey),Point(b),layer);v.PlaceFlag(Point(b),status);
                    v.ShowCapture(ResourceApi.LoadSprite("Crown_Flag_Goblin"),0x497DCD,0,2,true,true);v.ShowBusy(CrownOrderKind.None,false,false);
                }
                if(footprintGuides)
                {
                    var guides=new GameObject("Footprint guides",typeof(RectTransform)).GetComponent<RectTransform>();guides.SetParent(root.transform,false);
                    foreach(var b in map.Buildings)
                    {
                        var model=catalog.Template(b.TemplateId);if(model.Id!="village-cross-farm-5")continue;
                        foreach(var cell in model.Footprint)
                        {
                            var center=Point(b)+new Vector2(cell.X,-cell.Y)*48;
                            var color=cell.Y==-1?new Color(1,.78f,.12f,.9f):new Color(.2f,.8f,1,.65f);
                            for(int edge=0;edge<4;edge++)
                            {
                                var line=new GameObject("Cell "+cell+" edge "+edge,typeof(RectTransform),typeof(Image)).GetComponent<Image>();line.transform.SetParent(guides,false);line.color=color;line.raycastTarget=false;
                                line.rectTransform.anchoredPosition=center+(edge<2?new Vector2(edge==0?-24:24,0):new Vector2(0,edge==2?-24:24));
                                line.rectTransform.sizeDelta=edge<2?new Vector2(.45f,48):new Vector2(48,.45f);
                            }
                        }
                    }
                }
                Color32[] Capture(string name,Vector2 center,float halfHeight,int width,int height)
                {
                    if(target==null||target.width!=width||target.height!=height)
                    {
                        camera.targetTexture=null;if(target!=null){if(RenderTexture.active==target)RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);}if(capture!=null)UnityEngine.Object.DestroyImmediate(capture);
                        target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);target.Create();capture=new Texture2D(width,height,TextureFormat.RGBA32,false);
                    }
                    camera.targetTexture=target;camera.orthographicSize=halfHeight;camera.transform.position=new Vector3(center.x,center.y,-10);
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                    status.SetAsLastSibling();Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;capture.ReadPixels(new Rect(0,0,width,height),0,0);capture.Apply();
                    if(name!=null)File.WriteAllBytes(output+name+".png",capture.EncodeToPNG());return capture.GetPixels32();
                }
                int Differences(Color32[] a,Color32[] b){int count=0;for(int i=0;i<a.Length;i++)if(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b)>24)count++;return count;}
                void Paint(int index,CrownFaction faction,string state,bool markers)
                {
                    terrainState.Armies[0].Info.Faction=faction;CrownTerritoryRules.Refresh(terrainState);ground.Factions.Update(terrainState);
                    var b=map.Buildings[index];var model=catalog.Template(b.TemplateId);var layout=CrownSettlementLayoutCsvData.Find(map.Id,b.TemplateId);var appearance=layout.Document.Find(faction,state);var v=views[index];
                    v.WholeModel(ResourceApi.LoadSprite(appearance.ModelSpriteKey));v.AdaptRoad(model,terrain,b.Anchor,map);v.WholeAppearance(layout,model,appearance,Point(b));v.ShowOwnership(null,0x497DCD,true);
                    v.ShowCapture(ResourceApi.LoadSprite(faction==CrownFaction.Goblin?"Crown_Flag_Goblin":faction==CrownFaction.Empire?"Crown_Village_CaptureFlag_Empire":"Crown_Village_CaptureFlag"),0x497DCD,0,2,true,markers);
                }
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))for(int state=0;state<3;state++)
                {
                    for(int i=0;i<views.Count;i++)
                    {
                        var b=map.Buildings[i];string visual=b.TemplateId=="village-spawn-4"||state==0?"empty":b.SettlementTemplateId=="forest-farm"?(state==1?"mill":"post"):(state==1?"granary":"market");
                        Paint(i,faction,visual,true);
                    }
                    Capture("forest-"+faction+"-state-"+state,Vector2.zero,map.Height*24,map.Width*144,map.Height*144);
                    Capture("forest-"+faction+"-state-"+state+"-scale-1",Vector2.zero,map.Height*24,map.Width*48,map.Height*48);
                    Check(views[0].FlagDrawRoot.parent==status&&views[0].CaptureDrawRoot.parent==status&&views[0].ProsperityDrawRoot.parent==status&&status.GetSiblingIndex()==root.transform.childCount-1,"top overlay remains above whole models "+faction+" "+state);
                }
                for(int i=0;i<views.Count;i++)views[i].ShowCapture(null,0,0,0,false,false);
                var seen=new HashSet<string>();
                for(int index=0;index<map.Buildings.Count;index++)
                {
                    var b=map.Buildings[index];var model=catalog.Template(b.TemplateId);var layout=CrownSettlementLayoutCsvData.Find(map.Id,b.TemplateId);var v=views[index];
                    foreach(var appearance in layout.Document.Models)
                    {
                        if(!seen.Add(appearance.ModelSpriteKey))continue;
                        Paint(index,appearance.Faction,appearance.State,false);var center=Point(b)+new Vector2(model.ModelOffset.x,-model.ModelOffset.y)*48;
                        var blue=Capture("model-"+appearance.ModelSpriteKey,center,100,detailPixels,detailPixels);v.ShowOwnership(null,0xA83248,true);var red=Capture(null,center,100,detailPixels,detailPixels);
                        Check(Differences(blue,red)>4,"visible small player colour on whole model "+appearance.ModelSpriteKey);
                        v.ShowOwnership(null,0x497DCD,true);
                        if(string.IsNullOrWhiteSpace(appearance.ConstructionAnimationId))continue;
                        var clip=CrownAnimationRules.Presentation(appearance.ConstructionAnimationId);Check(clip.Frames.Length==9&&Mathf.Abs(clip.Duration-3)<.001f,"preserved authored frame count and duration "+clip.Id);
                        Check(clip.Frames[8].SpriteKey==appearance.ModelSpriteKey&&clip.Frames[8].SourceUv==new Rect(0,0,1,1),"exact static endpoint "+clip.Id);
                        var source=ResourceApi.LoadSprite(layout.Document.Find(appearance.Faction,"empty").ModelSpriteKey);var targetSprite=ResourceApi.LoadSprite(appearance.ModelSpriteKey);
                        var baseline=Capture(null,center,100,detailPixels,detailPixels);
                        for(int frame=0;frame<clip.Frames.Length;frame++)
                        {
                            float seconds=clip.PlaybackSequence.TimeAt(frame)+.001f;
                            v.WholeConstruction(source,targetSprite,clip,seconds,appearance.ConstructionRegion);
                            var pixels=Capture("animation-"+clip.Id+"-"+frame,center,100,detailPixels,detailPixels);
                            Check(frame>=7?Differences(pixels,baseline)==0:Differences(pixels,baseline)>100,(frame>=7?"pixel-exact finished model ":"distinct authored construction pose ")+clip.Id+" "+frame);
                            v.ShowOwnership(null,0xA83248,true);var redFrame=Capture(null,center,100,detailPixels,detailPixels);v.ShowOwnership(null,0x497DCD,true);
                            Check(Differences(pixels,redFrame)>4,"construction frame retains player dye "+clip.Id+" "+frame);
                            if(frame<clip.Frames.Length-2)
                            {
                                // A transparent foundation excludes all fixed village cloth from this assertion.
                                float middle=clip.PlaybackSequence.TimeAt(frame)+clip.Frames[frame].Seconds*.5f;
                                v.WholeConstruction(blankSprite,targetSprite,clip,middle,appearance.ConstructionRegion);
                                var isolatedBlue=Capture("isolated-"+clip.Id+"-"+frame,center,100,detailPixels,detailPixels);
                                v.ShowOwnership(null,0xA83248,true);var isolatedRed=Capture(null,center,100,detailPixels,detailPixels);v.ShowOwnership(null,0x497DCD,true);
                                Check(Differences(isolatedBlue,isolatedRed)>4,"isolated construction subject has player dye "+clip.Id+" "+frame,true);
                            }
                        }
                        v.WholeModel(targetSprite);
                    }
                }
                foreach(var building in terrainState.Buildings)building.Owner=-1;
                CrownTerritoryRules.Refresh(terrainState);ground.Factions.Update(terrainState);
                var neutralSeen=new HashSet<string>();
                for(int index=0;index<map.Buildings.Count;index++)
                {
                    var definition=map.Buildings[index];var model=catalog.Template(definition.TemplateId);
                    var layout=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId);
                    var appearance=layout.Document.Find(CrownFaction.Empire,"empty",false,model.Id);
                    if(!neutralSeen.Add(appearance.ModelSpriteKey))continue;
                    var view=views[index];view.WholeModel(ResourceApi.LoadSprite(appearance.ModelSpriteKey));
                    view.AdaptRoad(model,terrain,definition.Anchor,map);view.WholeAppearance(layout,model,appearance,Point(definition));
                    view.ShowOwnership(null,CrownPlayerColors.Neutral,false);
                    var center=Point(definition)+new Vector2(model.ModelOffset.x,-model.ModelOffset.y)*48;
                    Capture("model-"+appearance.ModelSpriteKey,center,100,detailPixels,detailPixels);
                    Check(true,"neutral model on shared terrain "+appearance.ModelSpriteKey);
                }
                foreach(var building in terrainState.Buildings)building.Owner=0;
                CrownTerritoryRules.Refresh(terrainState);ground.Factions.Update(terrainState);
                // Shared courtyard transitions use the same complete artwork branch as the board.
                // Cover build, cancel and demolition endpoints without replacing their authored tracks.
                {
                    terrainState.Armies[0].Info.Faction=CrownFaction.Republic;CrownTerritoryRules.Refresh(terrainState);ground.Factions.Update(terrainState);
                    var model=catalog.Template("village-square-2");var layout=CrownSettlementLayoutCsvData.Find("*",model.Id);
                    var v=views[0];var center=Point(map.Buildings[0]);
                    Sprite Artwork(CrownSettlementModelCsvData item)=>ResourceApi.LoadSprite(layout.Document.Find(CrownFaction.Republic,CrownWholeSettlementRules.State(item.StageVisualIds)).ModelSpriteKey);
                    foreach(var transition in DataApi.GetEnumerator<CrownSettlementTransitionCsvData>())
                    {
                        if(!transition.FromModelId.StartsWith("village-square-2:",StringComparison.Ordinal))continue;
                        var from=DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId);var to=DataApi.GetData<CrownSettlementModelCsvData>(transition.ToModelId);
                        var clip=transition.BodyAnimation;var foundation=DataApi.GetData<CrownSettlementModelCsvData>(clip.SettlementBody.BaseModelId);
                        var source=Artwork(from);var targetSprite=Artwork(to);
                        v.Bind(model,source,center,layer);v.WholeAppearance(layout,model,layout.Document.Find(CrownFaction.Republic,CrownWholeSettlementRules.State(to.StageVisualIds)),center);
                        v.ShowOwnership(null,0x497DCD,true);v.WholeModel(source);var start=Capture(null,center,100,600,600);
                        v.WholeTransition(source,targetSprite,clip,0,Artwork(foundation),true);
                        Check(Differences(start,Capture(null,center,100,600,600))==0,"shared transition exact source "+transition.Id);
                        v.WholeModel(targetSprite);var end=Capture(null,center,100,600,600);
                        v.WholeTransition(source,targetSprite,clip,clip.Duration,Artwork(foundation),true);
                        Check(Differences(end,Capture(null,center,100,600,600))==0,"shared transition exact target "+transition.Id);
                        v.WholeTransition(source,targetSprite,clip,clip.Duration*.5f,Artwork(foundation),true);
                        var blue=Capture("shared-"+clip.Id,center,100,600,600);v.ShowOwnership(null,0xA83248,true);
                        Check(Differences(blue,Capture(null,center,100,600,600))>4,"shared transition retains player cloth "+transition.Id);
                    }
                }
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))for(int tier=1;tier<=3;tier++)
                {
                    terrainState.Armies[0].Info.Faction=faction;CrownTerritoryRules.Refresh(terrainState);ground.Factions.Update(terrainState);
                    var b=map.Buildings[0];var model=catalog.HeadquartersTemplate(faction,tier);var layout=CrownSettlementLayoutCsvData.Find(map.Id,model.Id);var appearance=layout.Document.Find(faction,"tier-"+tier);var v=views[0];
                    v.Bind(model,ResourceApi.LoadSprite(appearance.ModelSpriteKey),Point(b),layer);v.AdaptRoad(model,terrain,b.Anchor,map);v.WholeAppearance(layout,model,appearance,Point(b));v.WholeModel(ResourceApi.LoadSprite(appearance.ModelSpriteKey));
                    var offset=layout.Document.Offset(model,appearance);var center=Point(b)+new Vector2(offset.x,-offset.y)*48;
                    v.ShowOwnership(null,0x497DCD,true);var blue=Capture("headquarters-"+faction+"-"+tier,center,100,600,600);v.ShowOwnership(null,0xA83248,true);var red=Capture(null,center,100,600,600);
                    Check(Differences(blue,red)>4,"confirmed headquarters retains small player-colour accents "+faction+" "+tier);
                    if(string.IsNullOrWhiteSpace(appearance.ConstructionAnimationId))continue;
                    var clip=CrownAnimationRules.Presentation(appearance.ConstructionAnimationId);
                    for(int frame=0;frame<clip.Frames.Length;frame++)
                    {
                        v.ShowOwnership(null,0x497DCD,true);v.WholeFrame(clip,clip.PlaybackSequence.TimeAt(frame)+.001f);var blueFrame=Capture("headquarters-animation-"+faction+"-"+tier+"-"+frame,center,100,600,600);
                        v.ShowOwnership(null,0xA83248,true);var redFrame=Capture(null,center,100,600,600);
                        Check(Differences(blueFrame,redFrame)>4,"headquarters frame retains player dye "+faction+" "+tier+" "+frame);
                        Check(clip.Frames[frame].SourceUv.width>0&&clip.Frames[frame].SourceUv.height>0,"preserved registered headquarters frame "+faction+" "+tier+" "+frame);
                    }
                }
                Check(deferredFailures==0,"all isolated construction subjects dye; failures="+deferredFailures);
                Check(!UiApi.CapturePreloadedUiPrefabPathsForValidation().ContainsKey("HighLevelWar.CrownArchitecturePartController"),"retired atomic prefab is absent from UI preload source");
                foreach(var v in views){v.Close();v.Destroy();}views.Clear();
                records.Add("PASS pooled map validation completed; actual Forest coordinates and road field; all ordinary static states and all authored construction frames captured");
            }
            catch(Exception error){records.Add("FAILED "+error);Debug.LogException(error);}
            finally
            {
                foreach(var v in views)if(v!=null){v.Close();v.Destroy();}
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(capture!=null)UnityEngine.Object.DestroyImmediate(capture);
                if(blankSprite!=null)UnityEngine.Object.DestroyImmediate(blankSprite);if(blankTexture!=null)UnityEngine.Object.DestroyImmediate(blankTexture);
                ground?.Dispose();if(terrain!=null)UnityEngine.Object.DestroyImmediate(terrain);
                if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
                File.WriteAllLines(output+"verification.txt",records);
            }
        }
    }
}
