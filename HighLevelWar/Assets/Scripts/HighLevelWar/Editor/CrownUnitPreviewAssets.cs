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
    public static class CrownUnitPreviewAssets
    {
        private const string Output="Assets/Resources/Crown/Art/Units/Previews/";
        private const string Evidence="AutoDoc/Temp/CombatAnimation20260926/unit-previews/";
        public static string Build(string onlyVisual=null,string[] visuals=null,bool includeStaged=false,
            bool preserveImporterSettings=false,bool preserveRegistration=false)
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            if(includeStaged && onlyVisual==null && (visuals==null || visuals.Length==0))
                throw new ArgumentException("Staged previews require explicit visual IDs");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            Directory.CreateDirectory(Output);Directory.CreateDirectory(Evidence);
            var art=AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset");
            var sourceManifest=CrownAnimationResolutionAssets.ReadManifest();
            if(!File.Exists(Evidence+"presentation-before.json"))File.WriteAllText(Evidence+"presentation-before.json",JsonUtility.ToJson(art,true));
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewPreviewScene();
            var previous=RenderTexture.active;RenderTexture target=null;Texture2D pixels=null;Material material=null;Camera camera=null;
            // Edit Mode has no singleton Awake registration. Instance would create
            // an unconfigured engine beside the scene's authored bootstrap.
            var engine=UnityEngine.Object.FindObjectOfType<HighLevelWarGameEngine>(true);var previousUnitMaterial=engine==null?null:engine.UnitColorMaterial;
            var rows=new List<string>{"visual\tclip\tkey\tscale\toffset\tbytes"};
            CrownUnitController tile=null;
            var sourceSprites=new List<Sprite>();var sourceTextures=new List<Texture2D>();
            try
            {
                if(engine!=null)engine.UnitColorMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_UnitDye.mat");
                camera=new GameObject("Preview camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;camera.allowHDR=false;
                SceneManager.MoveGameObjectToScene(camera.gameObject,scene);camera.scene=scene;
                var light=new GameObject("Directional Light",typeof(Light));SceneManager.MoveGameObjectToScene(light,scene);
                var canvas=new GameObject("Preview canvas",typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                SceneManager.MoveGameObjectToScene(canvas.gameObject,scene);
                canvas.gameObject.layer=30;
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab").GetComponent<CrownUnitView>();
                tile=(CrownUnitController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId(source),canvas.transform,true);tile.Show();var root=tile.gameObject;
                root.transform.SetParent(canvas.transform,false);root.transform.localScale=Vector3.one;
                foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
                var view=root.GetComponentInChildren<CrownUnitView>(true);tile.Bind();tile.UnitStatus(null,false);
                view.OverlayLayer.gameObject.SetActive(false);view.OcclusionLayer.gameObject.SetActive(false);
                
                material=new Material(Shader.Find("Sprites/Default"));
                target=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);target.Create();camera.targetTexture=target;
                pixels=new Texture2D(512,512,TextureFormat.RGBA32,false,true);
                void ResizeCapture(int size)
                {
                    if(target.width==size)return;
                    camera.targetTexture=null;if(RenderTexture.active==target)RenderTexture.active=null;
                    target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);
                    target=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);target.Create();
                    camera.targetTexture=target;pixels=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
                }
                var corners=new Vector3[4];
                var staged=includeStaged?AssetDatabase.FindAssets("t:CrownAnimationData",new[]{CrownAnimationResolutionAssets.AnimationFolder})
                    .Select(AssetDatabase.GUIDToAssetPath).Select(p=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(p))
                    .Where(a=>a!=null && a.Kind==CrownAnimationKind.Idle).ToArray():Array.Empty<CrownAnimationData>();
                foreach(var layout in art.Units)
                {
                    if(onlyVisual!=null && layout.UnitId!=onlyVisual || visuals!=null && Array.IndexOf(visuals,layout.UnitId)<0)continue;
                    if(layout.UnitId=="Republic_Priest")throw new InvalidOperationException("Retire the duplicate priest layout before generating previews");
                    bool stagedPreview=DataApi.GetData<CrownUnitModelCsvData>(layout.UnitId)==null;
                    CrownAnimationData clip;
                    if(!stagedPreview)
                        clip=CrownAnimationRules.Select("Idle",layout.UnitId);
                    else
                    {
                        if(!includeStaged)continue;
                        var candidates=staged.Where(a=>a.VisualId==layout.UnitId && a.GroupId==layout.UnitId+"_Idle").ToArray();
                        if(candidates.Length==0)continue;
                        if(candidates.Length!=1)throw new InvalidOperationException("Ambiguous staged idle preview "+layout.UnitId);
                        clip=candidates[0];clip.Validate();
                    }
                    var frame=clip.Frames[0];
                    ResizeCapture(512);
                    // Preview authoring must use the original, never magnify an already reduced map derivative.
                    var sourceTexture=CrownAnimationResolutionAssets.LoadPreviewSource(frame.SpriteKey,sourceManifest);
                    sourceTextures.Add(sourceTexture);
                    var sprite=Sprite.Create(sourceTexture,new Rect(0,0,sourceTexture.width,sourceTexture.height),Vector2.one*.5f);
                    sprite.name=frame.SpriteKey;sourceSprites.Add(sprite);
                    tile.Paint(sprite,0);tile.Animate(Vector2.zero,1,"",0);tile.Pose(sprite,frame,false);
                    // Board shadows are composed separately. Keep their mask out of the portrait and its crop bounds.
                    view.GroundShadow.enabled=false;
                    view.Unit.material=material;view.HitFlash.enabled=false;
                    Canvas.ForceUpdateCanvases();tile.DrawBounds.GetWorldCorners(corners);
                    Vector3 center=(corners[0]+corners[2])*.5f;float extent=Mathf.Max(corners[2].x-corners[0].x,corners[2].y-corners[0].y)+2;
                    camera.transform.position=new Vector3(center.x,center.y,-10);camera.orthographicSize=extent*.5f;
                    UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,512,512),0,0);pixels.Apply();
                    // Imported weapon canvases may contain wide transparent margins. Fit visible ink,
                    // then retain the world-space crop transform for destination ghosts.
                    var coverage=pixels.GetPixels32();int minX=512,minY=512,maxX=-1,maxY=-1;
                    for(int y=0;y<512;y++)for(int x=0;x<512;x++)if(coverage[y*512+x].a>2)
                    {minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                    if(maxX<0)throw new InvalidOperationException("Empty unit preview "+layout.UnitId);
                    if(preserveRegistration)
                    {
                        var previewCenter=(Vector3)(layout.PreviewOffset+new Vector2(0,3));
                        float pixelSize=extent/512;
                        var low=center+new Vector3(minX-256,minY-256,0)*pixelSize-previewCenter;
                        var high=center+new Vector3(maxX+1-256,maxY+1-256,0)*pixelSize-previewCenter;
                        float edge=Mathf.Max(Mathf.Abs(low.x),Mathf.Abs(low.y),Mathf.Abs(high.x),Mathf.Abs(high.y));
                        float authorExtent=46*layout.PreviewScale;
                        extent=Mathf.Max(authorExtent+2,2*edge+2);
                        layout.PreviewRasterPadding=(extent/authorExtent-1)*.5f;
                        center=previewCenter;
                    }
                    else
                    {
                        center+=new Vector3((minX+maxX+1)*.5f-256,(minY+maxY+1)*.5f-256,0)*(extent/512);
                        extent=Mathf.Max(maxX-minX+1,maxY-minY+1)*(extent/512)+2;
                        layout.PreviewRasterPadding=0;
                    }
                    if(stagedPreview)
                    {
                        int required=Mathf.Max(512,Mathf.CeilToInt(layout.MapSize*extent/46*CrownMapZoom.Maximum/4)*4);
                        int sourceLimit=Mathf.Max(4,Mathf.FloorToInt(Mathf.Max(sourceTexture.width,sourceTexture.height)*extent/(46*frame.Scale)));
                        ResizeCapture(Mathf.Min(required,sourceLimit));
                    }
                    camera.transform.position=new Vector3(center.x,center.y,-10);camera.orthographicSize=extent*.5f;
                    var foot=frame.Foot;
                    layout.PreviewFoot=default;
                    layout.PreviewFootEdgeYOffsets=default;
                    if(foot.w>foot.z)
                    {
                        var bounds=sprite.bounds;
                        var renderer=view.Unit.Renderer.transform;
                        Vector3 ToPreview(Vector2 uv)
                        {
                            var point=(Vector2)bounds.min+Vector2.Scale(uv,bounds.size);
                            return camera.WorldToViewportPoint(renderer.TransformPoint(point));
                        }
                        frame.GetFootSpan(false,out var left,out var right);
                        var sole=ToPreview(new Vector2(foot.x,foot.y));
                        var leftContact=ToPreview(left);
                        var rightContact=ToPreview(right);
                        float supportY=Mathf.Clamp01(sole.y);
                        layout.PreviewFoot=new Vector4(Mathf.Clamp01(sole.x),supportY,
                            Mathf.Clamp01(leftContact.x),Mathf.Clamp01(rightContact.x));
                        layout.PreviewFootEdgeYOffsets=new Vector2(Mathf.Clamp01(leftContact.y)-supportY,
                            Mathf.Clamp01(rightContact.y)-supportY);
                    }
                    UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0);pixels.Apply();
                    // Sprites/Default uses premultiplied output. Store straight-alpha PNG for ordinary UI Images.
                    var colors=pixels.GetPixels();int opaque=0;
                    for(int i=0;i<colors.Length;i++)
                    {
                        var c=colors[i];if(c.a>.001f){c.r/=c.a;c.g/=c.a;c.b/=c.a;opaque++;}else c=Color.clear;
                        colors[i]=c;
                    }
                    if(opaque<1000)throw new InvalidOperationException("Empty unit preview "+layout.UnitId);
                    pixels.SetPixels(colors);pixels.Apply();string key=string.IsNullOrEmpty(layout.PreviewSpriteKey)?layout.UnitId+"_Preview":layout.PreviewSpriteKey;string path=Output+key+".png";
                    if(preserveImporterSettings && AssetImporter.GetAtPath(path) is not TextureImporter)
                        throw new InvalidOperationException("Existing preview importer required: "+path);
                    File.WriteAllBytes(path,pixels.EncodeToPNG());AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                    if(!preserveImporterSettings)
                    {
                        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                        importer.maxTextureSize=stagedPreview?Mathf.NextPowerOfTwo(pixels.width):512;
                        importer.textureCompression=TextureImporterCompression.Uncompressed;
                        importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
                    }
                    layout.PreviewSpriteKey=key;
                    if(!preserveRegistration)
                    {
                        layout.PreviewScale=extent/46;
                        layout.PreviewOffset=new Vector2(center.x,center.y)-new Vector2(0,3);
                    }
                    rows.Add(layout.UnitId+"\t"+clip.Id+"\t"+key+"\t"+layout.PreviewScale+"\t"+layout.PreviewOffset+"\t"+new FileInfo(path).Length);
                }
                EditorUtility.SetDirty(art);AssetDatabase.SaveAssetIfDirty(art);ResourcesDictionaryBuilder.BuildResourcesDictionary();
                ResourceApi.EditorOperation.RefreshResourcesIndex();
                File.WriteAllLines(Evidence+"export.tsv",rows);return (rows.Count-1)+" current idle previews exported with complete weapon layers";
            }
            finally
            {
                if(tile!=null){tile.Close();tile.Destroy();}
                if(engine!=null)engine.UnitColorMaterial=previousUnitMaterial;
                if(camera!=null)camera.targetTexture=null;
                RenderTexture.active=previous;if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(material!=null)UnityEngine.Object.DestroyImmediate(material);
                SceneManager.SetActiveScene(original);EditorSceneManager.ClosePreviewScene(scene);
                foreach(var sprite in sourceSprites)UnityEngine.Object.DestroyImmediate(sprite);
                foreach(var texture in sourceTextures)UnityEngine.Object.DestroyImmediate(texture);
            }
        }
        /// <summary>Fixed-camera contact sheets of actual prepared native poses in two player colors and both directions.</summary>
        public static async System.Threading.Tasks.Task<string> ExportPoseContactsAsync(string[] visuals,string output,int cellPixels=384)
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling || visuals==null || visuals.Length==0)
                throw new InvalidOperationException("Registered visuals and idle Edit Mode required");
            if(cellPixels<128 || cellPixels>2048)throw new ArgumentOutOfRangeException(nameof(cellPixels));
            if(string.IsNullOrWhiteSpace(output) || Path.IsPathRooted(output) || output.Contains("..") ||
                !output.Replace('\\','/').StartsWith("AutoDoc/",StringComparison.Ordinal))
                throw new ArgumentException("Preview output must be inside AutoDoc");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            using var resources=new FrameAnimationResourceScope();Directory.CreateDirectory(output);
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewPreviewScene();
            var engine=UnityEngine.Object.FindObjectOfType<HighLevelWarGameEngine>(true);
            if(engine==null){EditorSceneManager.ClosePreviewScene(scene);throw new InvalidOperationException("Authored game bootstrap required");}
            var priorMaterial=engine.UnitColorMaterial;var previous=RenderTexture.active;
            var front=new CrownFrontEndComponent();var materials=new HashSet<Material>();
            CrownUnitController tile=null;Camera camera=null;RenderTexture target=null;Texture2D read=null;
            int cell=cellPixels;var mapping=new List<string>{"Fixed ortho64 / "+cell+"px cell; rows BlueRight, BlueLeft, RedRight, RedLeft. No fitted per-pose camera."};
            int samples=0;
            try
            {
                engine.UnitColorMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_UnitDye.mat");
                camera=new GameObject("Pose preview camera",typeof(Camera)).GetComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject,scene);camera.scene=scene;
                camera.orthographic=true;camera.orthographicSize=64;camera.transform.position=new Vector3(0,0,-10);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.24f,.26f,.28f,1);
                camera.cullingMask=1<<30;camera.allowHDR=false;
                var canvas=new GameObject("Pose preview canvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
                SceneManager.MoveGameObjectToScene(canvas.gameObject,scene);canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab").GetComponent<CrownUnitView>();
                tile=(CrownUnitController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId(source),canvas.transform,true);tile.Show();
                tile.transform.localScale=Vector3.one;foreach(var child in tile.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
                var view=tile.GetComponentInChildren<CrownUnitView>(true);tile.Bind();tile.UnitStatus(null,false);
                view.OverlayLayer.gameObject.SetActive(false);view.OcclusionLayer.gameObject.SetActive(false);view.HitFlash.enabled=false;
                target=new RenderTexture(cell,cell,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);target.Create();camera.targetTexture=target;
                read=new Texture2D(cell,cell,TextureFormat.RGBA32,false,true);
                var art=AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset");
                var all=AssetDatabase.FindAssets("t:CrownAnimationData",new[]{CrownAnimationResolutionAssets.AnimationFolder})
                    .Select(AssetDatabase.GUIDToAssetPath).Select(p=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(p)).ToArray();
                foreach(string visual in visuals)
                {
                    var layout=art.Units.Find(u=>u.UnitId==visual)??throw new ArgumentException("Missing preview layout: "+visual);
                    int Order(CrownAnimationKind kind)=>kind==CrownAnimationKind.Idle?0:kind==CrownAnimationKind.Move?1:
                        kind==CrownAnimationKind.Action?2:kind==CrownAnimationKind.SkillAction?3:4;
                    var clips=all.Where(c=>c.VisualId==visual && c.Kind!=CrownAnimationKind.Impact && c.Kind!=CrownAnimationKind.Presentation)
                        .OrderBy(c=>Order(c.Kind)).ThenBy(c=>c.Id,StringComparer.Ordinal).ToArray();
                    int count=clips.Sum(c=>c.Sequence.Frames.Length);
                    if(count<1 || count>32)throw new ArgumentException("Preview requires 1 to 32 authored poses per visual: "+visual);
                    if(count>SystemInfo.maxTextureSize/cell || cell>SystemInfo.maxTextureSize/4)
                        throw new ArgumentException("Pose contact sheet exceeds texture limits; reduce cellPixels: "+visual);
                    var poses=new List<(CrownAnimationData Clip,FrameAnimationRuntime Runtime,int Index)>();
                    foreach(var clip in clips)
                    {await resources.PrepareAsync(clip);var runtime=resources.Get(clip);for(int n=0;n<runtime.FrameCount;n++)poses.Add((clip,runtime,n));}
                    var contact=new Texture2D(cell*count,cell*4,TextureFormat.RGBA32,false,true);
                    try
                    {
                        for(int row=0;row<4;row++)for(int column=0;column<count;column++)
                        {
                            var pose=poses[column];var frame=pose.Runtime.Sequence.Frames[pose.Index];var sprite=pose.Runtime.SpriteAt(pose.Index);
                            int rgb=CrownPlayerColors.Presets[row<2?2:0];tile.Paint(sprite,rgb);tile.SetPoseLayout(layout);
                            tile.Animate(Vector2.zero,1,"",0);tile.Pose(sprite,frame,row%2==1);
                            var dye=front.DyeMaterial(sprite.name,rgb,false,CrownDyePass.WorldUnit);materials.Add(dye);view.Unit.material=dye;
                            Canvas.ForceUpdateCanvases();view.Unit.Refresh();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();
                            RenderTexture.active=target;read.ReadPixels(new Rect(0,0,cell,cell),0,0);read.Apply();
                            contact.SetPixels(column*cell,(3-row)*cell,cell,cell,read.GetPixels());samples++;
                            mapping.Add(visual+" row="+row+" col="+column+" clip="+pose.Clip.Id+" frame="+pose.Index+" key="+frame.SpriteKey+" scale="+frame.Scale+" offset="+frame.Offset);
                            await System.Threading.Tasks.Task.Yield();
                        }
                        contact.Apply();File.WriteAllBytes(Path.Combine(output,visual+"-native-poses.png"),contact.EncodeToPNG());
                    }
                    finally{UnityEngine.Object.DestroyImmediate(contact);}
                }
                File.WriteAllLines(Path.Combine(output,"mapping.txt"),mapping);return samples+" native pose/color samples";
            }
            finally
            {
                if(tile!=null){tile.Close();tile.Destroy();}engine.UnitColorMaterial=priorMaterial;
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(read!=null)UnityEngine.Object.DestroyImmediate(read);if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                foreach(var material in materials)UnityEngine.Object.DestroyImmediate(material);
                SceneManager.SetActiveScene(original);EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
