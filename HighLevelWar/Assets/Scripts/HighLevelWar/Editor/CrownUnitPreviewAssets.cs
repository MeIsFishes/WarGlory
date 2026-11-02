using System;
using System.Collections.Generic;
using System.IO;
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
        public static string Build(string onlyVisual=null,string[] visuals=null)
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            Directory.CreateDirectory(Output);Directory.CreateDirectory(Evidence);
            var art=AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset");
            if(!File.Exists(Evidence+"presentation-before.json"))File.WriteAllText(Evidence+"presentation-before.json",JsonUtility.ToJson(art,true));
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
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
                SceneManager.SetActiveScene(scene);
                camera=new GameObject("Preview camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;camera.allowHDR=false;
                new GameObject("Directional Light",typeof(Light));
                var canvas=new GameObject("Preview canvas",typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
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
                var corners=new Vector3[4];
                foreach(var layout in art.Units)
                {
                    if(onlyVisual!=null && layout.UnitId!=onlyVisual || visuals!=null && Array.IndexOf(visuals,layout.UnitId)<0)continue;
                    if(layout.UnitId=="Republic_Priest")throw new InvalidOperationException("Retire the duplicate priest layout before generating previews");
                    // Layouts may be staged before a model is registered. Select requires a
                    // model ID; movement-only and unmounted art layouts have no idle preview.
                    if(DataApi.GetData<CrownUnitModelCsvData>(layout.UnitId)==null)continue;
                    var clip=CrownAnimationRules.Select("Idle",layout.UnitId);var frame=clip.Frames[0];
                    // Preview authoring must use the original, never magnify an already reduced map derivative.
                    var sourceTexture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    sourceTextures.Add(sourceTexture);
                    if(!sourceTexture.LoadImage(File.ReadAllBytes(CrownAnimationResolutionAssets.SourcePath(frame.SpriteKey))))
                        throw new IOException("Invalid preview source "+frame.SpriteKey);
                    var sprite=Sprite.Create(sourceTexture,new Rect(0,0,sourceTexture.width,sourceTexture.height),Vector2.one*.5f);
                    sprite.name=frame.SpriteKey;sourceSprites.Add(sprite);
                    tile.Paint(sprite,0);tile.Animate(Vector2.zero,1,"",0);tile.Pose(sprite,frame,false);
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
                    center+=new Vector3((minX+maxX+1)*.5f-256,(minY+maxY+1)*.5f-256,0)*(extent/512);
                    extent=Mathf.Max(maxX-minX+1,maxY-minY+1)*(extent/512)+2;
                    camera.transform.position=new Vector3(center.x,center.y,-10);camera.orthographicSize=extent*.5f;
                    UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,512,512),0,0);pixels.Apply();
                    // Sprites/Default uses premultiplied output. Store straight-alpha PNG for ordinary UI Images.
                    var colors=pixels.GetPixels();int opaque=0;
                    for(int i=0;i<colors.Length;i++)
                    {
                        var c=colors[i];if(c.a>.001f){c.r/=c.a;c.g/=c.a;c.b/=c.a;opaque++;}else c=Color.clear;
                        colors[i]=c;
                    }
                    if(opaque<1000)throw new InvalidOperationException("Empty unit preview "+layout.UnitId);
                    pixels.SetPixels(colors);pixels.Apply();string key=string.IsNullOrEmpty(layout.PreviewSpriteKey)?layout.UnitId+"_Preview":layout.PreviewSpriteKey;string path=Output+key+".png";
                    File.WriteAllBytes(path,pixels.EncodeToPNG());AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
                    layout.PreviewSpriteKey=key;layout.PreviewScale=extent/46;layout.PreviewOffset=new Vector2(center.x,center.y)-new Vector2(0,3);
                    rows.Add(layout.UnitId+"\t"+clip.Id+"\t"+key+"\t"+layout.PreviewScale+"\t"+layout.PreviewOffset+"\t"+new FileInfo(path).Length);
                }
                EditorUtility.SetDirty(art);AssetDatabase.SaveAssetIfDirty(art);ResourcesDictionaryBuilder.BuildResourcesDictionary();
                File.WriteAllLines(Evidence+"export.tsv",rows);return (rows.Count-1)+" current idle previews exported with complete weapon layers";
            }
            finally
            {
                if(tile!=null){tile.Close();tile.Destroy();}
                if(engine!=null)engine.UnitColorMaterial=previousUnitMaterial;
                if(camera!=null)camera.targetTexture=null;
                RenderTexture.active=previous;if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(material!=null)UnityEngine.Object.DestroyImmediate(material);
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
                foreach(var sprite in sourceSprites)UnityEngine.Object.DestroyImmediate(sprite);
                foreach(var texture in sourceTextures)UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
