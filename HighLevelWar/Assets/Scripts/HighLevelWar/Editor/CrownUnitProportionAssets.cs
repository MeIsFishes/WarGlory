using System;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace HighLevelWar.Editor
{
    public static class CrownUnitProportionAssets
    {
        private const string Evidence="Assets/Resources/Editor/Crown/ReferencedTemp/CombatAnimation20260926/unit-proportions/";
        public static string EnlargeKnight()
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle editor required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();Directory.CreateDirectory(Evidence);
            var art=AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset");
            var knight=art.Find("Empire_Knight");string snapshot=Evidence+"knight-before.json";
            if(!File.Exists(snapshot))File.WriteAllText(snapshot,JsonUtility.ToJson(knight,true));
            var baseline=JsonUtility.FromJson<CrownUnitPoses>(File.ReadAllText(snapshot));const float factor=1.12f;
            var before=Measure(baseline);
            if(!File.Exists(Evidence+"knight-before.png"))Capture(art,"knight-before.png");
            knight.MapSize=baseline.MapSize*factor;
            knight.MapOffset=new Vector2(baseline.FacingCenterX+(baseline.MapOffset.x-baseline.FacingCenterX)*factor,before.foot+(baseline.MapOffset.y-before.foot)*factor);
            var after=Measure(knight);
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssetIfDirty(art);Capture(art,"knight-after.png");
            string result="Knight MapSize "+baseline.MapSize+" -> "+knight.MapSize+"; body height "+before.height+" -> "+after.height+"; foot "+before.foot+" -> "+after.foot;
            File.WriteAllText(Evidence+"knight-verification.txt",result);return result;
        }
        private static (float height,float foot) Measure(CrownUnitPoses layout)
        {
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                image.LoadImage(File.ReadAllBytes("Assets/Resources/Crown/Art/Units/Previews/"+layout.PreviewSpriteKey+".png"));var pixels=image.GetPixels32();
                int bottom=image.height,bodyBottom=image.height,bodyTop=-1;
                for(int y=0;y<image.height;y++)
                {
                    int row=0;for(int x=0;x<image.width;x++)if(pixels[y*image.width+x].a>128){row++;bottom=Math.Min(bottom,y);}
                    // Exclude the narrow lance/sword tip when measuring rider-and-horse stature.
                    if(row>30){bodyBottom=Math.Min(bodyBottom,y);bodyTop=Math.Max(bodyTop,y);}
                }
                float extent=layout.MapSize*layout.PreviewScale;
                return ((bodyTop-bodyBottom+1)*extent/image.height,layout.MapOffset.y+layout.PreviewOffset.y*layout.MapSize/46+(bottom/(float)image.height-.5f)*extent);
            }
            finally{UnityEngine.Object.DestroyImmediate(image);}
        }
        private static void Capture(CrownPresentationData art,string name,string[] ids=null,string evidence=Evidence)
        {
            var oldArt=DataApi.GetData<CrownPresentationData>();DataApi.SetData(art);
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var previous=RenderTexture.active;Camera camera=null;RenderTexture target=null;Texture2D pixels=null;
            try
            {
                bool flyingComparison=ids!=null;
                SceneManager.SetActiveScene(scene);camera=new GameObject("Stature camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=flyingComparison?135:70;camera.transform.position=new Vector3(0,flyingComparison?45:20,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.2f,.22f);camera.cullingMask=1<<30;
                new GameObject("Directional Light",typeof(Light));var canvas=new GameObject("Canvas",typeof(Canvas)).GetComponent<Canvas>();canvas.gameObject.layer=30;canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                ids??=new[]{"Empire_Knight","Empire_ScoutCavalry"};
                for(int i=0;i<ids.Length;i++)
                {
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownCellHint.prefab"),scene);root.transform.SetParent(canvas.transform,false);foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                    var view=root.GetComponent<CrownCellHintView>();var tile=root.AddComponent<CrownCellHintController>();tile.SetView(view);tile.Bind(new Vector2((i-(ids.Length-1)*.5f)*(ids.Length==2?90:180),0),false,false,0,Color.clear);
                    tile.Preview(ResourceApi.LoadSprite(art.Find(ids[i]).PreviewSpriteKey),0,0,ids[i],ids[i]);foreach(var g in root.GetComponentsInChildren<Graphic>(true))g.enabled=g==view.Ghost;view.Ghost.color=Color.white;
                }
                int width=flyingComparison?1800:1024,height=flyingComparison?900:768;
                target=new RenderTexture(width,height,24);target.Create();camera.targetTexture=target;pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();File.WriteAllBytes(evidence+name,pixels.EncodeToPNG());
            }
            finally
            {
                DataApi.SetData(oldArt);if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
