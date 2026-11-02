using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>Edit Mode checks of the authored timeline, noise dissolve and actual stencil clipping.</summary>
    public static class CrownTurnBannerVerification
    {
        public static string Run(string output="AutoDoc/Temp/turn-banner-noise")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var records=new List<string>();var previous=RenderTexture.active;
            RenderTexture target=null;Texture2D pixels=null,brushPixels=null;
            Material brushMaterial=null,borderMaterial=null,portraitMaterial=null,nameMaterial=null;
            void Check(bool valid,string message){if(!valid)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            try
            {
                SceneManager.SetActiveScene(scene);Directory.CreateDirectory(output);
                var root=new GameObject("Turn banner verification",typeof(RectTransform),typeof(Canvas));
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                ((RectTransform)root.transform).sizeDelta=new Vector2(1920,1080);
                CrownUiEditor.Image("PreviewBackground",root.transform,0,0,1920,1080,new Color(.18f,.22f,.26f));
                var camera=new GameObject("Preview camera",typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(root.transform,false);camera.transform.localPosition=new Vector3(0,0,-10);
                camera.orthographic=true;camera.orthographicSize=540;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.black;camera.cullingMask=1<<30;canvas.worldCamera=camera;
                var source=Resources.Load<GameObject>("Crown/UI/CrownTurnBanner");
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);instance.transform.SetParent(root.transform,false);
                var view=instance.GetComponent<CrownTurnBannerView>();view.Content.SetActive(true);
                brushMaterial=new Material(view.Brush.material);portraitMaterial=new Material(view.Portrait.material);
                borderMaterial=new Material(view.PlayerColor.material);
                nameMaterial=new Material(view.PlayerName.fontSharedMaterial);
                view.Brush.material=brushMaterial;view.PlayerColor.material=borderMaterial;
                view.Portrait.material=portraitMaterial;view.PlayerName.fontSharedMaterial=nameMaterial;
                view.PlayerColor.color=Color.Lerp(CrownUiEditor.Ink,CrownPlayerColors.Color(0x299E91),.65f);
                view.PlayerName.text="共和国市长";
                view.Portrait.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Role_Mayor.png");view.Portrait.color=Color.white;
                foreach(var item in root.GetComponentsInChildren<Transform>(true))item.gameObject.layer=30;
                Check(view.Animation.Tweens.Count==1 && view.Animation.Tweens[0]==view.Fade && Mathf.Approximately(view.Fade.Duration,1.4f),"single authored fade timeline lasts 1.4 seconds");
                Check(view.GetComponentsInChildren<UiTweenPos>(true).Length==0,"no banner slide or name drift tweens remain");
                Check(view.Brush.sprite==view.PlayerColor.sprite && view.Brush.sprite!=null,"navy body and muted player edge reuse brush");
                Check(brushMaterial.GetTexture("_NoiseTex")!=null && brushMaterial.GetTexture("_NoiseTex")==nameMaterial.GetTexture("_NoiseTex"),"images and text share the generated noise texture");
                Check(view.PortraitMask!=null && !view.PortraitMask.showMaskGraphic && view.IdentityRoot.parent==view.PortraitMask.transform,"native invisible brush mask contains the identity");
                Check(view.PlayerColor.transform.parent==view.Banner && view.PlayerColor.transform.GetSiblingIndex()>view.PortraitMask.transform.GetSiblingIndex(),"player-color border draws above the masked portrait");
                Check(borderMaterial.GetFloat("_BorderInnerScale")>0 && brushMaterial.GetFloat("_BorderInnerScale")==0,"foreground border subtracts the inner silhouette, leaving its center transparent");
                Check(view.PortraitMask.GetComponent<Image>().sprite==view.Brush.sprite,"portrait is clipped by the actual banner brush silhouette");
                Check(portraitMaterial.GetFloat("_PortraitMaskEnabled")==1 && portraitMaterial.GetTexture("_PortraitMaskTex")==view.Brush.sprite.texture,"portrait has the additional solid-interior brush clip");
                float maskHeight=((RectTransform)view.PortraitMask.transform).rect.height;
                Check(view.Portrait.rectTransform.rect.height>maskHeight && view.Portrait.rectTransform.rect.height<maskHeight*1.25f,"portrait slightly exceeds banner height");
                Check(view.IdentityRoot.childCount==2,"identity has only portrait and name; no portrait frame");
                var bannerPosition=view.Banner.localPosition;var identityPosition=view.IdentityRoot.localPosition;
                foreach(var sample in new[]{new Vector2(0,0),new Vector2(.15f,.5f),new Vector2(.3f,1),new Vector2(.7f,1),new Vector2(1.1f,1),new Vector2(1.25f,.5f),new Vector2(1.4f,0)})
                {
                    view.Fade.ApplyTime(sample.x);
                    Check(Mathf.Abs(view.Opacity.alpha-sample.y)<.001f,"opacity at "+sample.x+"s is "+sample.y);
                    Check(view.Banner.localPosition==bannerPosition && view.IdentityRoot.localPosition==identityPosition,"positions remain fixed at "+sample.x+"s");
                }
                bool completed=false;view.Animation.OnPlayingFinishes=()=>completed=true;
                view.Animation.Play();
                ((IUiUpdate)view.Animation).OnUiUpdate(null,.3f);
                Check(!completed && Mathf.Approximately(view.Opacity.alpha,1),"real tween group finishes fade-in after 0.3 seconds");
                ((IUiUpdate)view.Animation).OnUiUpdate(null,.8f);
                Check(!completed && Mathf.Approximately(view.Opacity.alpha,1),"real tween group holds for another 0.8 seconds");
                ((IUiUpdate)view.Animation).OnUiUpdate(null,.3f);
                Check(completed && view.Animation.Finished && view.Opacity.alpha<.001f,"real tween group finishes and invokes completion after final 0.3 seconds");
                view.Animation.Play();
                Check(Mathf.Approximately(view.Opacity.alpha,0),"replay resets the fade before displaying");
                ((IUiUpdate)view.Animation).OnUiUpdate(null,.6f);view.Animation.Stop();
                Check(Mathf.Approximately(view.Opacity.alpha,0),"interrupting the tween group resets opacity");
                view.Animation.OnPlayingFinishes=null;
                Color32[] Capture(string file,int width,int height,float time,float position=-700)
                {
                    target=new RenderTexture(width,height,24);target.Create();camera.targetTexture=target;
                    camera.aspect=(float)width/height;
                    pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);view.Fade.ApplyTime(time);
                    Canvas.ForceUpdateCanvases();view.PlayerName.ForceMeshUpdate();
                    void Apply(Material material){material.SetMatrix("_WorldToSweep",view.IdentityRoot.worldToLocalMatrix);material.SetFloat("_SweepPosition",position);}
                    Apply(brushMaterial);Apply(borderMaterial);Apply(portraitMaterial);Apply(nameMaterial);
                    Apply(view.Portrait.materialForRendering);Apply(view.PlayerName.materialForRendering);
                    void ApplyPortraitClip(Material material)
                    {
                        var rect=((RectTransform)view.PortraitMask.transform).rect;
                        material.SetMatrix("_WorldToPortraitMask",view.PortraitMask.transform.worldToLocalMatrix);
                        material.SetVector("_PortraitMaskRect",new Vector4(rect.x,rect.y,rect.width,rect.height));
                        material.SetFloat("_PortraitMaskEnabled",portraitMaterial.GetFloat("_PortraitMaskEnabled"));
                    }
                    ApplyPortraitClip(portraitMaterial);ApplyPortraitClip(view.Portrait.materialForRendering);
                    foreach(var mesh in view.PlayerName.GetComponentsInChildren<TMPro.TMP_SubMeshUI>(true))Apply(mesh.materialForRendering);
                    camera.Render();RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();File.WriteAllBytes(output+"/"+file+".png",pixels.EncodeToPNG());
                    var result=pixels.GetPixels32();UnityEngine.Object.DestroyImmediate(pixels);pixels=null;
                    camera.targetTexture=null;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);target=null;
                    return result;
                }
                long Difference(Color32[] a,Color32[] b)
                {
                    long total=0;for(int i=0;i<a.Length;i++)total+=Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b);return total;
                }
                var hidden=Capture("fade-start",1280,720,0);
                var early=Capture("fade-in-early",1280,720,.075f);
                var middle=Capture("fade-in",1280,720,.15f);
                var late=Capture("fade-in-late",1280,720,.225f);
                var full=Capture("hold-start",1280,720,.3f);
                var holdEnd=Capture("hold-end",1280,720,1.1f);
                var fadeOut=Capture("fade-out",1280,720,1.25f);
                var end=Capture("fade-end",1280,720,1.4f);
                Check(Difference(hidden,end)==0,"both endpoints render completely hidden");
                Check(Difference(full,holdEnd)==0,"full-opacity 0.8 second hold has no movement");
                Check(Difference(hidden,early)<Difference(hidden,middle) && Difference(hidden,middle)<Difference(hidden,late) && Difference(hidden,late)<Difference(hidden,full),"rendered reveal progressively increases across 0.3 seconds");
                Check(Difference(middle,fadeOut)==0,"fade-out reverses the same noise transition");
                var noise=brushMaterial.GetTexture("_NoiseTex");brushMaterial.SetTexture("_NoiseTex",Texture2D.grayTexture);
                var uniform=Capture("uniform-fade-control",1280,720,.15f);brushMaterial.SetTexture("_NoiseTex",noise);
                Check(Difference(middle,uniform)>10000,"generated noise visibly shapes the partial reveal");
                view.PortraitMask.enabled=false;portraitMaterial.SetFloat("_PortraitMaskEnabled",0);
                var unmasked=Capture("unmasked-control",1280,720,.3f);
                view.PortraitMask.enabled=true;portraitMaterial.SetFloat("_PortraitMaskEnabled",1);
                var remasked=Capture("masked-portrait",1280,720,.3f);
                int cropped=0;for(int i=0;i<full.Length;i++)
                {
                    int y=i/1280;if((y<272 || y>448) && !full[i].Equals(unmasked[i]))cropped++;
                }
                Check(cropped>100,"brush clipping removes portrait overflow pixels: "+cropped);
                Check(Difference(full,remasked)==0,"reenabling brush mask restores identical cropped portrait");
                view.PlayerColor.transform.SetAsFirstSibling();
                var borderBehind=Capture("border-behind-control",1280,720,.3f);
                view.PlayerColor.transform.SetAsLastSibling();
                var borderAbove=Capture("border-above-portrait",1280,720,.3f);
                long centerDifference=0;
                for(int y=0;y<720;y++)for(int x=304;x<510;x++)
                {
                    int i=y*1280+x;
                    int difference=Math.Abs(borderAbove[i].r-borderBehind[i].r)+Math.Abs(borderAbove[i].g-borderBehind[i].g)+Math.Abs(borderAbove[i].b-borderBehind[i].b);
                    if(y>=330 && y<390)centerDifference+=difference;
                }
                Check(centerDifference==0,"foreground rim leaves portrait center completely unobscured");
                Check(Difference(full,borderAbove)==0,"restoring foreground layer restores identical rendered banner");
                // Read back the actual imported alpha once, independently of the portrait shader.
                var brushTexture=view.Brush.sprite.texture;
                var alphaTarget=RenderTexture.GetTemporary(brushTexture.width,brushTexture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                try
                {
                    Graphics.Blit(brushTexture,alphaTarget);RenderTexture.active=alphaTarget;
                    brushPixels=new Texture2D(brushTexture.width,brushTexture.height,TextureFormat.RGBA32,false,true);
                    brushPixels.ReadPixels(new Rect(0,0,brushTexture.width,brushTexture.height),0,0);brushPixels.Apply();
                }
                finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(alphaTarget);}
                int OutsidePixels(Color32[] frame,Color32[] withoutPortrait,int width,int height)
                {
                    var mask=(RectTransform)view.PortraitMask.transform;var maskRect=mask.rect;
                    var frameTransform=view.PlayerColor.rectTransform;var frameRect=frameTransform.rect;
                    var maskToFrame=frameTransform.worldToLocalMatrix*mask.localToWorldMatrix;
                    var uv=view.Brush.sprite.textureRect;
                    var origin=mask.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(0,0,10)));
                    var dx=mask.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(1,0,10)))-origin;
                    var dy=mask.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(0,1,10)))-origin;
                    int outside=0;
                    for(int i=0;i<frame.Length;i++)
                    {
                        var a=frame[i];var b=withoutPortrait[i];
                        if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)<=6)continue;
                        var local=origin+dx*((i%width+.5f)/width)+dy*((i/width+.5f)/height);
                        float u=(local.x-maskRect.x)/maskRect.width,v=(local.y-maskRect.y)/maskRect.height;
                        float alpha=u<0 || u>1 || v<0 || v>1?0:brushPixels.GetPixelBilinear((uv.x+u*uv.width)/brushTexture.width,(uv.y+v*uv.height)/brushTexture.height).a;
                        var frameLocal=maskToFrame.MultiplyPoint3x4(local);
                        float frameU=(frameLocal.x-frameRect.x)/frameRect.width,frameV=(frameLocal.y-frameRect.y)/frameRect.height;
                        float frameAlpha=frameU<0 || frameU>1 || frameV<0 || frameV>1?0:brushPixels.GetPixelBilinear((uv.x+frameU*uv.width)/brushTexture.width,(uv.y+frameV*uv.height)/brushTexture.height).a;
                        if(Mathf.Min(alpha,frameAlpha)<.25f)outside++;
                    }
                    return outside;
                }
                var originalPortrait=view.Portrait.sprite;var originalTint=view.Portrait.color;
                view.Portrait.sprite=null;view.Portrait.color=Color.magenta;
                foreach(var sample in new[]{new Vector3(1280,720,.15f),new Vector3(1280,720,.3f),new Vector3(1280,720,1.25f),new Vector3(1366,768,.3f),new Vector3(1920,1080,.3f),new Vector3(2560,1440,.3f)})
                {
                    int width=(int)sample.x,height=(int)sample.y;
                    view.Portrait.enabled=false;var withoutPortrait=Capture("clip-empty-"+width+"-"+sample.z,width,height,sample.z);
                    view.Portrait.enabled=true;
                    if(width==1280 && Mathf.Approximately(sample.z,.3f))
                    {
                        portraitMaterial.SetFloat("_PortraitMaskEnabled",0);
                        var legacy=Capture("clip-legacy-leaks",width,height,sample.z);
                        int leaks=OutsidePixels(legacy,withoutPortrait,width,height);
                        Check(leaks>0,"legacy binary stencil reproduces portrait pixels in faint brush fragments: "+leaks);
                        portraitMaterial.SetFloat("_PortraitMaskEnabled",1);
                    }
                    var clipped=Capture("clip-fixed-"+width+"-"+sample.z,width,height,sample.z);
                    int remainingLeaks=OutsidePixels(clipped,withoutPortrait,width,height);
                    Check(remainingLeaks==0,"no portrait leaks at "+width+"x"+height+" t="+sample.z+": "+remainingLeaks);
                }
                view.Portrait.sprite=originalPortrait;view.Portrait.color=originalTint;
                var portrait=Capture("sweep-portrait",1280,720,.5f,-350);
                var name=Capture("sweep-name",1280,720,.5f,-50);
                var sweepAfter=Capture("sweep-after",1280,720,.5f,820);
                Check(Difference(full,portrait)>10000 && Difference(full,name)>1000,"single sweep still lights portrait and SDF text");
                Check(Difference(full,sweepAfter)==0,"sweep ends with original colors");
                Capture("banner-1920",1920,1080,.8f);
                Capture("ai-banner-1280",1280,720,.8f);
                view.Portrait.sprite=null;view.Portrait.color=Color.black;
                var empty=Capture("empty-before",1280,720,.5f);
                var emptyLit=Capture("empty-during",1280,720,.5f,-350);
                Check(Difference(empty,emptyLit)==0,"unset black portrait does not flash a white rectangle");
                view.PlayerName.text=new string('名',60);Capture("long-name-2560",2560,1440,.8f);
                Check(!view.PlayerName.enableWordWrapping && !view.PlayerName.richText && view.PlayerName.enableAutoSizing,"long names stay one line with auto sizing");
                var asset=Resources.Load<UiSceneAsset>("Crown/UI/CrownBattleUI");Check(asset!=null,"stage UI export resolves");
                foreach(var data in asset.UiObjectDatas)Check(Resources.Load<GameObject>(data.PrefabPath)!=null,"exported view resolves "+data.PrefabPath);
                File.WriteAllText(output+"/verification.txt",string.Join("\n",records));return string.Join("\n",records);
            }
            finally
            {
                RenderTexture.active=previous;if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                if(brushPixels!=null)UnityEngine.Object.DestroyImmediate(brushPixels);
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
                if(brushMaterial!=null)UnityEngine.Object.DestroyImmediate(brushMaterial);
                if(borderMaterial!=null)UnityEngine.Object.DestroyImmediate(borderMaterial);
                if(portraitMaterial!=null)UnityEngine.Object.DestroyImmediate(portraitMaterial);
                if(nameMaterial!=null)UnityEngine.Object.DestroyImmediate(nameMaterial);
            }
        }
    }
}
