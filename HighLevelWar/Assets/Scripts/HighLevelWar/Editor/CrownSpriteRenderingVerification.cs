using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighLevelWar.Editor
{
    /// <summary>Real Edit Mode render checks; deliberately does not enter a game Stage.</summary>
    public static class CrownSpriteRenderingVerification
    {
        public static string RunShaderWarmup(string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            Directory.CreateDirectory(output);
            var rows=new List<string>();
            var materials=new HashSet<Material>(ResourceApi.LoadNativeMaterials("Crown/UI"));
            materials.UnionWith(ResourceApi.LoadNativeMaterials("Crown/Art/UI"));
            materials.UnionWith(ResourceApi.LoadNativeMaterials("Crown/Fonts"));
            var snapshots=new Dictionary<Material,string>();var shaders=new HashSet<Shader>();
            foreach(var material in materials){snapshots.Add(material,EditorJsonUtility.ToJson(material));shaders.Add(material.shader);}
            var original=SceneManager.GetActiveScene();bool originalDirty=original.isDirty;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var previous=RenderTexture.active;bool asynchronous=ShaderUtil.allowAsyncCompilation;
            void Check(bool condition,string label){rows.Add((condition?"PASS ":"FAIL ")+label);if(!condition)throw new InvalidOperationException(label);}
            void CheckClean()
            {
                bool rootClean=true,materialClean=true,spriteClean=true;
                foreach(var item in Resources.FindObjectsOfTypeAll<GameObject>())
                    rootClean&=item.name!="Crown shader preparation";
                foreach(var item in Resources.FindObjectsOfTypeAll<Material>())
                    materialClean&=!item.name.StartsWith("CrownShaderWarmup:",StringComparison.Ordinal);
                foreach(var item in Resources.FindObjectsOfTypeAll<Sprite>())
                    spriteClean&=item.name!="Crown shader preparation sprite";
                Check(rootClean,"probe root released");Check(materialClean,"temporary material released");Check(spriteClean,"probe sprite released");
                Check(RenderTexture.active==previous && ShaderUtil.allowAsyncCompilation==asynchronous,"render target and compilation mode restored");
            }
            IEnumerable<Material> FailingSource()
            {
                yield return Graphic.defaultGraphicMaterial;
                throw new InvalidOperationException("warmup verification fault");
            }
            try
            {
                SceneManager.SetActiveScene(scene);
                new GameObject("Verification light",typeof(Light)).GetComponent<Light>().type=LightType.Directional;
                foreach(string guid in AssetDatabase.FindAssets("t:Shader",new[]{"Assets/Resources/Crown"}))
                {
                    var shader=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                    Check(shaders.Contains(shader),"authored material covers "+shader.name);
                }
                foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Resources/Crown"}))
                    Check(materials.Contains(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid))),"material catalog covers "+AssetDatabase.GUIDToAssetPath(guid));
                int draws=0;
                foreach(int count in CrownBoardRenderPreparation.WarmShaders(materials)){draws+=count;rows.Add("DRAW "+count);File.WriteAllLines(Path.Combine(output,"verification.txt"),rows);}
                Check(draws>materials.Count,"Canvas layouts, SpriteRenderer and shader variants submitted");CheckClean();
                foreach(var snapshot in snapshots)Check(EditorJsonUtility.ToJson(snapshot.Key)==snapshot.Value,"shared material unchanged: "+snapshot.Key.name);
                using(var iterator=CrownBoardRenderPreparation.WarmShaders(materials).GetEnumerator())Check(iterator.MoveNext(),"warmup iterator can be cancelled after a loading frame");
                CheckClean();bool fault=false;
                try{foreach(int count in CrownBoardRenderPreparation.WarmShaders(FailingSource())) { }}
                catch(InvalidOperationException e){if(e.Message!="warmup verification fault")throw;fault=true;}
                Check(fault,"loading error propagates");CheckClean();
                Check(original.isDirty==originalDirty,"user scene dirty state preserved");
                return "PASS shader warmup materials="+materials.Count+" shaders="+shaders.Count+" draws="+draws;
            }
            finally
            {
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
                File.WriteAllLines(Path.Combine(output,"verification.txt"),rows);
            }
        }

        public static string Run(string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            Directory.CreateDirectory(output);ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var rows=new List<string>();var owned=new List<UnityEngine.Object>();var units=new List<CrownUnitController>();var villages=new List<CrownVillageController>();var parts=new List<CrownSettlementPartController>();
            CrownBoardController board=null;var previous=RenderTexture.active;
            void Check(bool condition,string label){rows.Add((condition?"PASS ":"FAIL ")+label);if(!condition)throw new InvalidOperationException(label);}
            try
            {
                SceneManager.SetActiveScene(scene);
                var root=new GameObject("Sprite verification",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                ((RectTransform)root.transform).sizeDelta=new Vector2(512,512);
                var camera=new GameObject("Sprite verification camera",typeof(Camera)).GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;
                camera.orthographicSize=64;camera.aspect=1;camera.transform.position=Vector3.back*100;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;camera.allowHDR=false;camera.allowMSAA=false;canvas.worldCamera=camera;
                new GameObject("Verification light",typeof(Light)).GetComponent<Light>().type=LightType.Directional;
                var target=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);owned.Add(target);target.Create();camera.targetTexture=target;
                var pixels=new Texture2D(256,256,TextureFormat.RGBA32,false,true);owned.Add(pixels);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab").GetComponent<CrownUnitView>();
                var tex=new Texture2D(4,2,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point};owned.Add(tex);
                tex.SetPixels(new[]{Color.red,Color.red,Color.green,Color.green,Color.red,Color.red,Color.green,Color.green});tex.Apply();
                var sprite=Sprite.Create(tex,new Rect(0,0,4,2),new Vector2(.25f,.5f),100,0,SpriteMeshType.FullRect);owned.Add(sprite);
                var quadObject=new GameObject("Native quad",typeof(RectTransform),typeof(CrownSpriteVisual));quadObject.transform.SetParent(root.transform,false);
                var quad=quadObject.GetComponent<CrownSpriteVisual>();var renderer=new GameObject("Sprite",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                renderer.transform.SetParent(quad.transform,false);renderer.gameObject.layer=30;quad.Renderer=renderer;quad.DefaultMaterial=source.Unit.DefaultMaterial;
                quad.rectTransform.sizeDelta=new Vector2(80,80);quad.sprite=sprite;quad.preserveAspect=true;
                Check(Vector3.Distance(renderer.bounds.center,Vector3.zero)<.001f && Mathf.Abs(renderer.bounds.size.x-80)<.001f && Mathf.Abs(renderer.bounds.size.y-40)<.001f,"sprite pivot, pixels-per-unit and preserve-aspect map to the authored rectangle");
                Color Capture(string name)
                {
                    Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,256,256),0,0);pixels.Apply();
                    if(name!=null)File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());return pixels.GetPixel(128,128);
                }
                quad.texture=tex;quad.preserveAspect=false;quad.uvRect=new Rect(.5f,0,.5f,1);quad.color=new Color(1,.25f,1,.5f);
                var tint=Capture("raw-uv-alpha");
                Check(tint.r<.01f && Mathf.Abs(tint.g-.125f)<.03f && Mathf.Abs(tint.a-.5f)<.02f,"native raw UV cropping, SpriteRenderer tint and separate alpha blend");
                quad.SetTextureFrame(sprite);
                Check(quad.Renderer.sprite==sprite,"raw animation reuses the resource-owned sprite without allocating a new sprite");
                var frameTint=Capture("raw-frame-alpha");Check(Mathf.Abs(frameTint.g-.125f)<.03f && Mathf.Abs(frameTint.a-.5f)<.02f,"resource-owned raw frame preserves UV and tint");
                quad.sprite=sprite;quad.color=Color.white;var standard=Capture("sprite-frame");
                Check(standard.a>.99f && standard.g>.9f,"switching raw UV to a sprite frame restores the sprite texture coordinates");
                var rawTarget=new RenderTexture(32,16,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){filterMode=FilterMode.Point};owned.Add(rawTarget);
                rawTarget.Create();Graphics.Blit(tex,rawTarget);
                quad.DefaultSprite=source.Unit.DefaultSprite;quad.uvRect=new Rect(0,0,1,1);quad.texture=rawTarget;
                Check(renderer.sprite==quad.DefaultSprite,"RenderTexture reuses the shared carrier sprite");
                quad.preserveAspect=true;
                Check(Mathf.Abs(renderer.bounds.size.x-80)<.001f && Mathf.Abs(renderer.bounds.size.y-40)<.001f,"RenderTexture preserve-aspect uses the target dimensions");
                quad.preserveAspect=false;
                var rawSurface=Capture("raw-render-texture");
                Check(rawSurface.g>.9f && rawSurface.r<.01f && rawSurface.b<.01f,"full-UV RenderTexture displays GPU content rather than the white carrier sprite");
                // SpriteRenderer refreshes its own _MainTex between player frames.
                var nativeProperties=new MaterialPropertyBlock();renderer.GetPropertyBlock(nativeProperties);
                nativeProperties.SetTexture("_MainTex",quad.DefaultSprite.texture);renderer.SetPropertyBlock(nativeProperties);
                var nativeRefresh=Capture("raw-after-native-texture-refresh");
                Check(nativeRefresh.g>.9f && nativeRefresh.r<.01f && nativeRefresh.b<.01f,"raw GPU binding survives the native sprite texture being restored");
                quad.uvRect=new Rect(0,0,.5f,1);
                var croppedSurface=Capture("raw-render-texture-crop");
                Check(croppedSurface.r>.9f && croppedSurface.g<.01f,"RenderTexture UV cropping retains the GPU texture binding");
                quad.texture=tex;quad.uvRect=new Rect(0,0,1,1);
                var ordinaryTexture=Capture("raw-texture-restored");
                Check(ordinaryTexture.g>.9f && ordinaryTexture.r<.01f && renderer.sprite.texture==tex,"switching RenderTexture back to Texture2D restores native sprite binding");
                var terrainMaterial=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));owned.Add(terrainMaterial);
                using(var terrain=CrownTerrainAdapter.Build(new CrownMapDefinition{Width=8,Height=4},DataApi.GetData<CrownMapCatalogData>()))
                {
                    terrain.Bind(terrainMaterial);terrain.PrepareSurface(terrainMaterial);quad.texture=terrain.Surface;
                    var ground=Capture("cached-terrain");
                    Check(ground.a>.99f && ground.g>.05f && ground.r<.9f && ground.g<.9f && ground.b<.9f,"actual cached terrain reaches the SpriteRenderer camera with visible ground color");
                    quad.texture=null;
                }
                Check(quad.GetComponent<Graphic>()==null && quad.GetComponent<CanvasRenderer>()==null,"native quad has no hidden Graphic or CanvasRenderer");
                quad.texture=rawTarget;quad.uvRect=new Rect(.5f,0,.5f,1);quad.OnUiClose(null);
                Check(!quad.Renderer.HasPropertyBlock() && quad.Renderer.sprite==null && quad.texture==null,"close clears texture references in both native and managed property blocks");
                quadObject.SetActive(false);
                CrownUnitView Make(Color color,int order)
                {
                    var unit=(CrownUnitController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId(source),root.transform,true);units.Add(unit);
                    unit.Bind();unit.Show();unit.UnitStatus(null,false);unit.Paint(sprite,0);unit.SetDrawOrder(order);
                    var view=unit.GetComponentInChildren<CrownUnitView>(true);view.Unit.sprite=sprite;view.Unit.color=color;view.OverlayLayer.gameObject.SetActive(false);
                    foreach(var transform in view.GetComponentsInChildren<Transform>(true))transform.gameObject.layer=30;
                    return view;
                }
                var back=Make(Color.red,100);var front=Make(Color.green,101);
                var white=DataApi.GetData<CrownAnimationData>("Shared_Effects_WhiteColumn");
                var whiteSprite=AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(white.Frames[0].SpriteKey));
                back.OverlayLayer.gameObject.SetActive(true);
                foreach(var layout in new CrownUnitPoses[]{null,DataApi.GetData<CrownPresentationData>().Units.Find(u=>u.UnitId=="Empire_Karl_Level5")})
                {
                    units[0].SetPoseLayout(layout);units[0].AnimationEffect(whiteSprite,white,0,.18f);
                    Canvas.ForceUpdateCanvases();
                    var expected=back.Effect.rectTransform.rect.size;var actual=back.Effect.Renderer.bounds.size;
                    Check(Mathf.Abs(expected.x-actual.x)<.01f && Mathf.Abs(expected.y-actual.y)<.01f,
                        "native effect geometry follows its authored rectangle after binding and after model layout changes");
                }
                units[0].ClearAnimationEffect();units[0].SetPoseLayout(null);back.OverlayLayer.gameObject.SetActive(false);
                back.Unit.sprite=front.Unit.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1);owned.Add(back.Unit.sprite);
                var higher=Capture("cell-sort");Check(higher.g>.9f && higher.r<.01f,"cached cell order wins independently of sibling order");
                units[0].SetForeground((RectTransform)root.transform,(RectTransform)root.transform,(RectTransform)root.transform,true,5);
                Check(back.DrawingGroup.sortingOrder==CrownSpriteOrder.Foreground+5,"foreground changes the unit SortingGroup");
                var raised=Capture("foreground");Check(raised.r>.9f && raised.g<.01f,"foreground applies a native sorting order once");
                units[0].SetDrawOrder(99);Check(back.DrawingGroup.sortingOrder==CrownSpriteOrder.Foreground+5,"cell changes preserve active foreground sorting");
                units[0].SetForeground((RectTransform)root.transform,(RectTransform)root.transform,(RectTransform)root.transform,false);
                var restored=Capture("restored");Check(restored.g>.9f && back.DrawingGroup.sortingOrder==99,"ending foreground restores the latest cached cell order");
                units[0].Hide();Check(!back.Unit.Renderer.gameObject.activeInHierarchy,"hidden detached unit body stops rendering");units[0].Show();
                Check(back.Unit.Renderer.gameObject.activeInHierarchy,"show restores the native unit hierarchy");
                units[0].Close();Check(back.Unit.sprite==null && back.Unit.Renderer.sprite==null && back.UnitLayer.parent==back.transform,"close clears native frames and returns detached roots to their owner");
                // Undo the isolated preview's layer override before reusing this pooled unit in the real board.
                foreach(var graphic in back.GetComponentsInChildren<Graphic>(true))graphic.gameObject.layer=CrownBattleSpriteViewport.Layer;
                foreach(var spriteRenderer in back.GetComponentsInChildren<SpriteRenderer>(true))spriteRenderer.gameObject.layer=CrownBattleSpriteViewport.Layer;
                using(var batch=new CrownBoardRenderPreparation.Batch())Check(batch.Render(front.Unit)>0,"loading preparation submits real native sprite geometry");
                var boardSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownBoard.prefab").GetComponent<CrownBoardView>();
                board=(CrownBoardController)UiApi.OpenUiController(boardSource,UiApi.GetUiControllerTypeId(boardSource),root.transform,true);
                board.Show();var boardView=board.GetComponentInChildren<CrownBoardView>(true);var world=boardView.GetComponent<CrownBattleSpriteViewport>();world.Synchronize(true);
                Check(world.Camera.enabled && world.Camera.targetTexture!=null && world.Surface.texture==world.Camera.targetTexture,"board show owns a live native camera and composite target");
                using(var boardTerrain=CrownTerrainAdapter.Build(new CrownMapDefinition{Width=24,Height=18},DataApi.GetData<CrownMapCatalogData>()))
                {
                    var boardMaterial=boardView.MapTerrain.material;
                    boardTerrain.Bind(boardMaterial);boardTerrain.PrepareSurface(boardMaterial);
                    // No battle has initialized the other full-map texture carriers in this fixture.
                    var boardRenderers=boardView.Board.GetComponentsInChildren<SpriteRenderer>(true);
                    var boardVisibility=Array.ConvertAll(boardRenderers,r=>r.enabled);
                    foreach(var r in boardRenderers)if(r!=boardView.MapTerrain.Renderer)r.enabled=false;
                    boardView.MapTerrain.texture=boardTerrain.Surface;world.Zoom=1;world.Pan=Vector2.zero;
                    Canvas.ForceUpdateCanvases();world.Camera.Render();Graphics.Blit(world.Camera.targetTexture,target);
                    RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,256,256),0,0);pixels.Apply();
                    File.WriteAllBytes(Path.Combine(output,"prefab-board-terrain.png"),pixels.EncodeToPNG());
                    var boardGround=pixels.GetPixel(137,133);
                    Check(boardGround.a>.99f && boardGround.r<.9f && boardGround.g<.9f && boardGround.b<.9f,"official board prefab renders its cached ground: "+boardGround);
                    boardView.MapTerrain.texture=null;
                    for(int i=0;i<boardRenderers.Length;i++)boardRenderers[i].enabled=boardVisibility[i];
                }
                Check(!world.ForegroundCamera.enabled && !world.ForegroundSurface.enabled && world.ForegroundCamera.targetTexture==null,"no foreground request allocates or renders a second target");
                world.SetForegroundVisible(true);
                Check(world.ForegroundCamera.enabled && world.ForegroundSurface.enabled && world.ForegroundCamera.targetTexture!=null,"foreground request enables its native render channel");
                Check(world.ForegroundSurface.transform.GetSiblingIndex()>world.Surface.transform.GetSiblingIndex() && boardView.ForegroundStatus.parent==world.ForegroundWorld,"foreground status shares the foreground channel above ordinary status");
                Check(world.WorldCanvas.renderMode==RenderMode.WorldSpace && world.ForegroundCanvas.renderMode==RenderMode.WorldSpace && boardView.Board.parent==null && world.ForegroundWorld.parent==null,"both world canvases detach from the screen UI");
                var corners=new Vector3[4];var fixedWorld=boardView.Board.localToWorldMatrix;var fixedForeground=world.ForegroundWorld.localToWorldMatrix;
                foreach(float zoom in new[]{.1f,1f,2.4f,8f})
                {
                    world.Zoom=zoom;world.Pan=new Vector2(73,-91);
                    foreach(var logical in new[]{Vector2.zero,new Vector2(24,-48),new Vector2(-100,80)})
                    {
                        var point=boardView.Board.TransformPoint(logical);var uv=world.Camera.WorldToViewportPoint(point);
                        var expected=(world.MapToViewport(logical)-world.Viewport.rect.min)/world.Viewport.rect.size;
                        Check(Vector2.Distance(uv,expected)<.001f,"sprite/UI projection agrees at zoom "+zoom+" map "+logical);
                        Check(Vector2.Distance(world.ViewportToMap(world.MapToViewport(logical)),logical)<.001f,"map/viewport round trip "+zoom);
                        var screen=world.MapToScreen(logical);world.ScreenToMap(screen,camera,out var hit);
                        Check(Vector2.Distance(logical,hit)<.01f,"map/screen hit round trip "+zoom);
                    }
                    var aligned=world.ForegroundCamera.WorldToViewportPoint(boardView.Board.TransformPoint(world.ViewportToMap(world.Viewport.rect.max)));
                    Check(Vector2.Distance(aligned,Vector2.one)<.001f,"foreground channel stays aligned at zoom "+zoom);
                    Check(boardView.Board.localToWorldMatrix==fixedWorld && world.ForegroundWorld.localToWorldMatrix==fixedForeground,"pan and zoom preserve both content transforms "+zoom);
                }
                var resident=boardView.Units.AddItem<CrownUnitController>();resident.Bind();resident.Show();
                resident.UnitStatus(new CrownUnitState{Id=1,Owner=0,UnitId="Empire_Swordsman",Hp=5},false);
                resident.Paint(source.Unit.DefaultSprite,0);resident.AttachLayers(boardView.UnitLayer,boardView.OverlayLayer,Vector2.zero,boardView.OccludedUnits,boardView.ForegroundStatus);
                var residentView=resident.GetComponentInChildren<CrownUnitView>(true);
                foreach(var graphic in residentView.OverlayLayer.GetComponentsInChildren<Graphic>(true))
                    Check(graphic.gameObject.layer==CrownBattleSpriteViewport.Layer,"unit status uses normal world channel "+graphic.name);
                Check(residentView.HealthTrack.Renderer.sharedMaterial==residentView.HealthTrack.DefaultMaterial &&
                    residentView.HealthTrack.Renderer.sharedMaterial.shader.name=="Crown/SpriteSurface","unit bar draws with its authored native sprite material");
                resident.SetForeground(boardView.UnitLayer,boardView.OverlayLayer,boardView.ForegroundStatus,true);
                Check(residentView.OverlayLayer.parent==boardView.OverlayLayer && residentView.StatusTextLayer.parent==residentView.OverlayLayer,
                    "raising a unit with hidden text keeps its sprite and text roots in place");
                resident.Animate(Vector2.zero,1,"99",.5f);
                Check(residentView.StatusTextLayer.parent==boardView.ForegroundStatus && residentView.OverlayLayer.parent==boardView.OverlayLayer &&
                    residentView.StatusTextLayer.GetComponentsInChildren<SpriteRenderer>(true).Length==0,"visible feedback alone moves to the foreground canvas");
                var movingOffset=new Vector2(48,-48);
                resident.AttachLayers(boardView.UnitLayer,boardView.OverlayLayer,movingOffset,boardView.OccludedUnits,boardView.ForegroundStatus);
                Check(residentView.StatusTextLayer.anchoredPosition==movingOffset,"raised feedback follows a moving unit");
                resident.AttachLayers(boardView.UnitLayer,boardView.OverlayLayer,Vector2.zero,boardView.OccludedUnits,boardView.ForegroundStatus);
                foreach(var graphic in residentView.StatusTextLayer.GetComponentsInChildren<Graphic>(true))
                    Check(graphic.gameObject.layer==CrownBattleSpriteViewport.ForegroundLayer,"raised unit status uses foreground world channel "+graphic.name);
                resident.Animate(Vector2.zero,1,"",0);
                Check(residentView.StatusTextLayer.parent==residentView.OverlayLayer,"ending the last visible caption returns its text while the unit is still raised");
                resident.SetForeground(boardView.UnitLayer,boardView.OverlayLayer,boardView.ForegroundStatus,false);
                foreach(var graphic in residentView.StatusTextLayer.GetComponentsInChildren<Graphic>(true))
                    Check(graphic.gameObject.layer==CrownBattleSpriteViewport.Layer,"ending foreground restores unit status channel "+graphic.name);
                var feedbackSafe=world.Viewport.rect;feedbackSafe.min+=Vector2.one*16;feedbackSafe.max-=Vector2.one*16;
                resident.SetFeedbackRegion(world,feedbackSafe);
                foreach(float feedbackZoom in new[]{1f,2.4f})
                {
                    world.Zoom=feedbackZoom;world.Pan=new Vector2(1000,-800);resident.Animate(Vector2.zero,1,"99",.5f);
                    residentView.Feedback.rectTransform.GetWorldCorners(corners);
                    var low=world.MapToViewport(world.Board.InverseTransformPoint(corners[0]));var high=world.MapToViewport(world.Board.InverseTransformPoint(corners[2]));
                    Check(low.x>=feedbackSafe.xMin-.01f && low.y>=feedbackSafe.yMin-.01f && high.x<=feedbackSafe.xMax+.01f && high.y<=feedbackSafe.yMax+.01f,"feedback stays in safe viewport after camera changes "+feedbackZoom);
                }
                resident.Animate(Vector2.zero,1,"",0);
                resident.SetForeground(boardView.UnitLayer,boardView.OverlayLayer,boardView.ForegroundStatus,true);resident.Animate(Vector2.zero,1,"99",.5f);resident.Hide();resident.Show();
                Check(residentView.StatusTextLayer.parent==residentView.OverlayLayer && residentView.OverlayLayer.parent==boardView.OverlayLayer && residentView.HealthTrack.Renderer.gameObject.layer==CrownBattleSpriteViewport.Layer,"independent unit Hide/Show restores its normal world canvas");resident.Hide();
                units[1].Hide();world.Zoom=1;world.Pan=Vector2.zero;
                quad.transform.SetParent(boardView.UnitLayer,false);quad.rectTransform.anchoredPosition=Vector2.zero;quad.rectTransform.sizeDelta=Vector2.one*80;
                quad.sprite=source.Unit.DefaultSprite;quad.color=Color.red;quadObject.SetActive(true);quad.Renderer.gameObject.layer=CrownBattleSpriteViewport.ForegroundLayer;
                var ordinary=new GameObject("Ordinary unit status control",typeof(RectTransform),typeof(Image)).GetComponent<Image>();ordinary.transform.SetParent(boardView.OverlayLayer,false);
                ordinary.rectTransform.sizeDelta=Vector2.one*80;ordinary.color=Color.blue;ordinary.gameObject.layer=CrownBattleSpriteViewport.Layer;ordinary.material=boardView.Board.GetComponent<CrownWorldCanvas>().DefaultMaterial;
                foreach(var transform in root.GetComponentsInChildren<Transform>(true))if(transform.GetComponent<Renderer>()==null)transform.gameObject.layer=29;
                camera.cullingMask=1<<29;boardView.MapViewport.GetWorldCorners(corners);var viewCenter=(corners[0]+corners[2])*.5f;
                camera.transform.position=viewCenter+Vector3.back*100;camera.orthographicSize=Vector3.Distance(corners[0],corners[1])*.5f;
                camera.aspect=Vector3.Distance(corners[0],corners[3])/Vector3.Distance(corners[0],corners[1]);
                world.Synchronize(true);Canvas.ForceUpdateCanvases();world.Camera.Render();world.ForegroundCamera.Render();
                var composed=Capture("foreground-over-status");Check(composed.r>.9f && composed.b<.01f,"actual camera/composite foreground pixels cover the ordinary unit UI status");
                world.SetForegroundVisible(false);world.Camera.Render();var normalStatus=Capture("ordinary-status");
                Check(normalStatus.b>.9f && !world.ForegroundCamera.enabled && !world.ForegroundSurface.enabled,"ending foreground restores ordinary UI status without rendering the extra channel");
                ordinary.color=new Color(0,0,1,.5f);ordinary.rectTransform.anchoredPosition=new Vector2(10000,-10000);world.Pan=-ordinary.rectTransform.anchoredPosition;world.Camera.Render();
                var alphaPixels=new Texture2D(1,1,TextureFormat.RGBA32,false,true);owned.Add(alphaPixels);RenderTexture.active=world.Camera.targetTexture;
                alphaPixels.ReadPixels(new Rect(world.Camera.targetTexture.width/2,world.Camera.targetTexture.height/2,1,1),0,0);alphaPixels.Apply();
                Check(Mathf.Abs(alphaPixels.GetPixel(0,0).a-.5f)<.02f,"translucent world UI preserves coverage alpha in its render target");
                ordinary.color=Color.blue;ordinary.rectTransform.anchoredPosition=Vector2.zero;world.Pan=Vector2.zero;
                var markerLayer=boardView.SettlementOverlay.GetComponent<Canvas>();
                Check(boardView.SettlementOverlay.parent==world.Board && markerLayer.renderMode==RenderMode.WorldSpace &&
                    markerLayer.overrideSorting && markerLayer.sortingOrder==CrownSpriteOrder.SettlementMarkers,
                    "settlement annotations share the battlefield stencil and draw below unit status");
                var settlement=boardView.Villages.AddItem<CrownVillageController>();
                settlement.PlaceFlag(Vector2.zero,boardView.SettlementOverlay,hideBehindUnits:true);
                settlement.ShowCapture(CrownPlayerColors.Neutral,1,1,false,true);
                settlement.ShowBusy(CrownOrderKind.None,true,false,true);
                settlement.ShowOrder("Order",Vector2.zero,boardView.SettlementOverlay);
                var settlementView=settlement.GetComponentInChildren<CrownVillageView>(true);
                var markers=new[]{settlementView.Flag.rectTransform,settlementView.BusyIcon.rectTransform,
                    settlementView.CapturePips.rectTransform,settlementView.ProsperityPips.rectTransform,settlementView.Order.rectTransform};
                foreach(var icon in markers.Take(4))
                {
                    var drawing=icon.GetComponentInChildren<SpriteRenderer>(true);
                    Check(drawing!=null && drawing.sprite!=null && drawing.sortingOrder<markerLayer.sortingOrder &&
                        icon.GetComponentInChildren<Graphic>(true)==null && icon.GetComponentInChildren<CanvasRenderer>(true)==null,
                        "settlement icon uses only a native sprite: "+icon.name);
                }
                foreach(var marker in markers)
                {
                    marker.anchoredPosition=Vector2.zero;
                    marker.gameObject.SetActive(false);
                }
                ordinary.enabled=false;
                quad.Renderer.gameObject.layer=CrownBattleSpriteViewport.Layer;
                quad.rectTransform.sizeDelta=Vector2.one*240;
                // This Edit Mode fixture has no front-end singleton. Use the same
                // dye material factory as the battle rather than the preview fallback.
                var unitDye=new CrownFrontEndComponent().DyeMaterial(quad.sprite.name,0,false,CrownDyePass.WorldUnit);
                owned.Add(unitDye);quad.material=unitDye;
                var markerPixels=new Texture2D(96,96,TextureFormat.RGBA32,false,true);owned.Add(markerPixels);
                Color32[] RenderMarkerArea()
                {
                    Canvas.ForceUpdateCanvases();world.Camera.Render();var surface=world.Camera.targetTexture;
                    RenderTexture.active=surface;markerPixels.ReadPixels(new Rect(surface.width/2-48,surface.height/2-48,96,96),0,0);
                    markerPixels.Apply();return markerPixels.GetPixels32();
                }
                quadObject.SetActive(true);
                var unitPixels=RenderMarkerArea();
                Check(markerPixels.GetPixel(48,48).r>.9f,"ordinary unit draws in the marker probe");
                quadObject.SetActive(false);
                var emptyPixels=RenderMarkerArea();
                foreach(var marker in markers)
                {
                    marker.gameObject.SetActive(true);
                    var pips=marker.GetComponent<UiVillagePips>();
                    if(pips!=null)
                    {
                        pips.Set(1,Color.red);
                        RenderMarkerArea();
                        Color SamplePip(Vector2 mapPosition)
                        {
                            var mapped=world.Camera.WorldToScreenPoint(marker.TransformPoint(mapPosition));
                            var surface=world.Camera.targetTexture;
                            return markerPixels.GetPixel(Mathf.FloorToInt(mapped.x)-surface.width/2+48,
                                Mathf.FloorToInt(mapped.y)-surface.height/2+48);
                        }
                        var first=pips.Vertical?Vector2.up*marker.rect.height/3:Vector2.left*marker.rect.width/3;
                        var filled=SamplePip(first);
                        var empty=SamplePip(Vector2.zero);
                        Check(filled.r>.75f && filled.g<.15f && empty.r<.65f,"pip fill starts at the authored end: "+marker.name);
                        pips.Set(2,Color.green);
                        RenderMarkerArea();
                        var updated=SamplePip(Vector2.zero);
                        Check(updated.g>.75f && updated.r<.15f,"pip fill count and tint update on the same SpriteRenderer: "+marker.name);
                    }
                    Check(!System.Linq.Enumerable.SequenceEqual(emptyPixels,RenderMarkerArea()),"visible marker without unit: "+marker.name);
                    quadObject.SetActive(true);
                    Check(System.Linq.Enumerable.SequenceEqual(unitPixels,RenderMarkerArea()),"ordinary unit covers marker: "+marker.name);
                    quadObject.SetActive(false);
                    marker.gameObject.SetActive(false);
                }
                boardView.Villages.ClearItems();
                using(var batch=new CrownBoardRenderPreparation.Batch())Check(batch.Render(world.ForegroundWorld,false)==0,"loading preparation accepts an empty foreground world");
                var battleField=typeof(CrownBoardController).GetField("component",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                var finalMap=new CrownMapDefinition{Width=16,Height=12};battleField.SetValue(board,new CrownBattleComponent{State=new CrownBattleState{ActiveMap=finalMap,Phase=CrownPhase.Finished}});
                var result=(RectTransform)new GameObject("Result viewport",typeof(RectTransform)).transform;result.SetParent(root.transform,false);result.sizeDelta=new Vector2(320,180);
                RenderTexture.active=world.Camera.targetTexture;
                board.ShowFinalMap(result);Check(world.Viewport==result && world.Surface.transform.parent==result && boardView.Board.parent==null && boardView.Board.localToWorldMatrix==fixedWorld,"result map transfers the viewport without moving content");
                Check(RenderTexture.active==null,"replacing the active battlefield target clears its binding before release");
                RenderTexture.active=target;
                board.RestoreFinalMap();Check(world.Viewport==boardView.MapViewport && world.Surface.transform.parent==boardView.MapViewport,"returning from results restores the normal sprite viewport");
                Check(RenderTexture.active==target,"replacing battlefield targets preserves an unrelated active render target");
                board.Hide();Check(!world.Camera.enabled && !world.Surface.enabled,"hidden board does not render its sprite camera");
                RenderTexture.active=world.ForegroundCamera.targetTexture;
                board.Close();Check(boardView.Board.parent==boardView.MapViewport && world.ForegroundWorld.parent==boardView.transform,"close restores ownership of both world roots");Check(world.Camera.targetTexture==null && world.Surface.texture==null && world.ForegroundCamera.targetTexture==null && world.ForegroundSurface.texture==null,"close releases both board render targets");
                Check(RenderTexture.active==null,"closing the active foreground target clears its binding before release");
                world.SetForegroundVisible(true);Check(world.ForegroundCamera.targetTexture==null && !world.ForegroundCamera.enabled,"hidden foreground requests do not allocate or render a target");world.SetForegroundVisible(false);
                board=(CrownBoardController)UiApi.OpenUiController(boardSource,UiApi.GetUiControllerTypeId(boardSource),root.transform,true);board.Show();
                var reused=board.GetComponentInChildren<CrownBoardView>(true);
                Check(reused.MapGrid.Renderer.sprite!=null && reused.GetComponent<CrownBattleSpriteViewport>().Camera.targetTexture!=null,"pooled reopen restores raw sprite geometry and the board target");
                var reusedWorld=reused.GetComponent<CrownBattleSpriteViewport>();var ownedBoard=reusedWorld.Board;var ownedForeground=reusedWorld.ForegroundWorld;board.Destroy();board=null;
                Check(ownedBoard==null && ownedForeground==null,"destroy while shown releases both detached roots");
                var villageSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownVillage.prefab").GetComponent<CrownVillageView>();
                var villageTemplate=DataApi.GetData<CrownMapCatalogData>().Template("village-spawn-4");
                var villageGround=(RectTransform)new GameObject("Village ground owner",typeof(RectTransform)).transform;villageGround.SetParent(root.transform,false);
                var villageStatus=(RectTransform)new GameObject("Village status owner",typeof(RectTransform)).transform;villageStatus.SetParent(root.transform,false);
                CrownVillageController MakeVillage()
                {
                    var village=(CrownVillageController)UiApi.OpenUiController(villageSource,UiApi.GetUiControllerTypeId(villageSource),root.transform,true);villages.Add(village);
                    village.Bind(villageTemplate,ResourceApi.LoadSprite(CrownHeadquartersCsvData.ModelSprite(villageTemplate)),Vector2.zero,villageGround);
                    village.PlaceFlag(Vector2.zero,villageStatus);village.ShowOrder("test order",Vector2.zero,villageStatus);
                    village.ShowCapture(CrownPlayerColors.Neutral,1,0,false,true);
                    return village;
                }
                var pooledVillage=MakeVillage();var pooledVillageView=pooledVillage.GetComponentInChildren<CrownVillageView>(true);
                var detachedVillageItems=new Component[]{pooledVillageView.Ground,pooledVillageView.Flag,pooledVillageView.BusyIcon,pooledVillageView.Order,pooledVillageView.CapturePips,pooledVillageView.ProsperityPips};
                var pooledGroundMaterial=pooledVillageView.Ground.material;var pooledCaptureMaterial=pooledVillageView.Flag.material;
                pooledVillage.RenderingChanged=_=>throw new InvalidOperationException("Stale village rendering callback");
                pooledVillage.Close();
                foreach(var item in detachedVillageItems)Check(item.transform.parent==pooledVillageView.transform,"village close returns detached "+item.name+" before pooling");
                Check(pooledVillage.RenderingChanged==null,"village close clears the map rendering callback");
                Check(pooledGroundMaterial==null && pooledCaptureMaterial==null,"village close releases its owned materials before pooling");
                var reopenedVillage=MakeVillage();Check(reopenedVillage==pooledVillage,"village reopens from the existing controller pool");
                reopenedVillage.Destroy();
                foreach(var item in detachedVillageItems)Check(item==null,"destroying an open village releases its detached owned item");
                var orphanedVillage=MakeVillage();var orphanedView=orphanedVillage.GetComponentInChildren<CrownVillageView>(true);
                var orphanedGroundMaterial=orphanedView.Ground.material;var orphanedCaptureMaterial=orphanedView.Flag.material;
                UnityEngine.Object.DestroyImmediate(villageStatus.gameObject);UnityEngine.Object.DestroyImmediate(villageGround.gameObject);
                Check(orphanedView.Order==null && orphanedView.Ground==null,"board teardown can destroy detached village views before their controller");
                orphanedVillage.Destroy();
                Check(orphanedVillage==null,"village controller cleanup tolerates previously destroyed display nodes");
                Check(orphanedGroundMaterial==null && orphanedCaptureMaterial==null,"destroyed display nodes do not prevent village material cleanup");
                var partSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownSettlementPart.prefab").GetComponent<CrownSettlementPartView>();
                var partLayer=(RectTransform)new GameObject("Construction effect owner",typeof(RectTransform)).transform;partLayer.SetParent(root.transform,false);
                var partFrame=new FrameAnimationFrame{SpriteKey="verification-frame"};
                CrownSettlementPartController MakePart()
                {
                    var part=(CrownSettlementPartController)UiApi.OpenUiController(partSource,UiApi.GetUiControllerTypeId(partSource),root.transform,true);parts.Add(part);
                    part.Bind(partLayer,Vector2.zero);part.Pose(partFrame,Vector2.one*48,_=>sprite);return part;
                }
                var pooledPart=MakePart();var partView=pooledPart.GetComponentInChildren<CrownSettlementPartView>(true);var partDrawing=pooledPart.DrawRoot;
                pooledPart.Hide();Check(!partDrawing.gameObject.activeSelf,"construction effect Hide conceals its detached drawing");
                pooledPart.Show();pooledPart.Pose(partFrame,Vector2.one*48,_=>sprite);
                Check(partDrawing.gameObject.activeSelf,"construction effect can display another pose after Show");
                pooledPart.Close();
                Check(partDrawing.parent==partView.transform && !partDrawing.gameObject.activeSelf,"construction effect Close restores drawing ownership for pooling");
                Check(partView.Body.texture==null && partView.Smoke.texture==null && partView.Mallet.texture==null,"construction effect Close clears all displayed texture references");
                var reopenedPart=MakePart();Check(reopenedPart==pooledPart,"construction effect reopens from the existing pool");reopenedPart.Destroy();
                Check(partDrawing==null,"destroying an open construction effect releases its detached drawing");
                var orphanedPart=MakePart();var orphanedPartView=orphanedPart.GetComponentInChildren<CrownSettlementPartView>(true);
                UnityEngine.Object.DestroyImmediate(partLayer.gameObject);
                Check(orphanedPartView.Drawing==null && orphanedPartView.Body==null,"board teardown may destroy construction drawing before its controller");
                orphanedPart.Destroy();Check(orphanedPart==null,"construction effect cleanup tolerates an already destroyed drawing");
                foreach(var name in new[]{"CrownUnit","CrownVillage","CrownSettlementPart","CrownBoard","CrownAreaEffect","CrownCombatEffects","CrownTile"})
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/"+name+".prefab");
                    foreach(var visual in prefab.GetComponentsInChildren<CrownSpriteVisual>(true))
                        Check(visual.Renderer!=null && visual.DefaultMaterial!=null && visual.DefaultSprite!=null && visual.GetComponent<Graphic>()==null && visual.GetComponent<CanvasRenderer>()==null,name+" native drawing "+visual.name);
                }
                return "PASS "+rows.Count+" native render/lifecycle checks";
            }
            finally
            {
                if(board!=null)board.Destroy();foreach(var unit in units)if(unit!=null)unit.Destroy();foreach(var village in villages)if(village!=null)village.Destroy();foreach(var part in parts)if(part!=null)part.Destroy();
                RenderTexture.active=previous;foreach(var resource in owned)if(resource!=null)UnityEngine.Object.DestroyImmediate(resource);
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);File.WriteAllLines(Path.Combine(output,"verification.txt"),rows);
            }
        }
    }
}
