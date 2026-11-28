using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>Exercise the actual controller on the production overlay Canvas and its batched coordinates.</summary>
    public static class CrownTurnBannerRuntimeVerification
    {
        public static string RunSequence(string output="AutoDoc/Temp/2026-11-01-turn-start-sequence")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(output);
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var records=new List<string>();CrownTurnBannerController controller=null;CrownBoardController board=null;
            var component=new CrownBattleComponent{State=new CrownBattleState{MapId="turn-sequence",Phase=CrownPhase.Presenting,
                PhaseAfterPresentation=CrownPhase.Ready,ActiveMap=new CrownMapDefinition{Id="turn-sequence",Width=12,Height=12}}};
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var battleField=typeof(CrownTurnBannerController).GetField("battle",flags);
            var playingField=typeof(CrownTurnBannerController).GetField("playing",flags);
            var clockField=typeof(CrownTurnBannerController).GetField("highlightTime",flags);
            var highlight=typeof(CrownTurnBannerController).GetMethod("UpdateHighlight",flags);
            var playbackField=typeof(CrownBattleComponent).GetField("CurrentPresentation",flags);
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            void ReleaseBoard()
            {
                if(board==null)return;
                // Runtime materials normally use delayed Destroy; this isolated Editor preview owns them.
                foreach(string name in new[]{"terrainSurface","headquartersRoadMaterial","fogTexture"})
                {
                    var field=typeof(CrownBoardController).GetField(name,flags);
                    var resource=field.GetValue(board) as UnityEngine.Object;field.SetValue(board,null);
                    if(resource!=null)UnityEngine.Object.DestroyImmediate(resource);
                }
                board.Destroy();board=null;
            }
            try
            {
                SceneManager.SetActiveScene(scene);
                var canvas=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Crown/UI/CrownCanvas"));
                var source=Resources.Load<GameObject>("Crown/UI/CrownTurnBanner").GetComponent<CrownTurnBannerView>();
                controller=(CrownTurnBannerController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId(source),UiCanvasViewport.GetContentRoot(canvas),false);
                controller.Show();
                var view=controller.GetComponentInChildren<CrownTurnBannerView>(true);
                component.State.Armies[0].Info.OwnTurn=1;
                component.State.Armies[0].Info.Identity=new CrownPlayerIdentity{Name="Sequence verification",ColorRgb=0x299E91};
                battleField.SetValue(controller,component);
                var capture=ObjectPool<CrownPresentationTrack>.Alloc();capture.Sealed=capture.Exclusive=true;
                capture.Events.Add(new CrownBattleEvent{Kind="占领完成"});
                var upgrade=ObjectPool<CrownPresentationTrack>.Alloc();upgrade.Sealed=upgrade.Exclusive=true;
                upgrade.Events.Add(new CrownBattleEvent{Kind="主城升级"});upgrade.Events.Add(new CrownBattleEvent{Kind="建筑完成"});
                component.Presentations.Add(capture);component.Presentations.Add(upgrade);playbackField.SetValue(component,capture);
                CrownPresentation.Tick(component,.5f,false);
                CrownPresentation.Tick(component,20,true);
                Check(capture.PresentationTime==0 && capture.PresentationIndex==0 && !capture.Started && !upgrade.Started,"normal playback and skip retain the entire queue before the banner");
                Check(!CrownActionScheduling.CanPresent(component,capture),"queued effects are not drawable before the banner starts");
                // Drive the authored timeline in isolation without loading a real GameStageGroup.
                // Completion still runs the actual controller callback and releases the real queue gate.
                typeof(CrownTurnBannerController).GetField("player",flags).SetValue(controller,0);
                typeof(CrownTurnBannerController).GetField("ownTurn",flags).SetValue(controller,1);
                playingField.SetValue(controller,true);view.Content.SetActive(true);
                component.UiBlockers=component.TurnBannerUiBlockers=1;
                view.Animation.Continue();view.Animation.Play();
                Check(component.UiBlockers==1 && component.TurnBannerUiBlockers==1 && !component.MapNavigationBlocked,"banner retains command blocking and allows map navigation");
                Check(Mathf.Approximately(view.Fade.Duration,1f),"total authored animation is 1 second");
                float previous=float.NegativeInfinity;float portraitCross=-1,nameCross=-1;
                foreach(float time in new[]{.1f,.2f,.3f,.4f,.5f,.6f,.75f})
                {
                    clockField.SetValue(controller,time);highlight.Invoke(controller,null);
                    float position=view.Portrait.material.GetFloat("_SweepPosition");
                    Check(position>previous,"sweep advances from portrait toward name at "+time);
                    Check(Mathf.Approximately(position,view.PlayerName.fontSharedMaterial.GetFloat("_SweepPosition")),"portrait and text use the same sweep position at "+time);
                    if(portraitCross<0 && position>=view.Portrait.rectTransform.localPosition.x)portraitCross=time;
                    if(nameCross<0 && position>=view.PlayerName.rectTransform.localPosition.x)nameCross=time;
                    previous=position;
                }
                Check(portraitCross>=0 && nameCross>portraitCross,"light crosses the picture before the name");
                clockField.SetValue(controller,.1f);highlight.Invoke(controller,null);
                float startPosition=view.Portrait.material.GetFloat("_SweepPosition");
                clockField.SetValue(controller,.75f);highlight.Invoke(controller,null);
                float endPosition=view.Portrait.material.GetFloat("_SweepPosition");
                clockField.SetValue(controller,.425f);highlight.Invoke(controller,null);
                Check(Mathf.Approximately(view.Portrait.material.GetFloat("_SweepPosition"),(startPosition+endPosition)*.5f),"sweep lasts 0.65 seconds starting halfway through the authored fade-in");
                view.Fade.ApplyTime(.1f);Check(Mathf.Abs(view.Opacity.alpha-.5f)<.001f,"sweep starts at half-visible fade-in");
                component.UiBlockers++;
                ((IUiUpdate)view.Animation).OnUiUpdate(controller,.2f);
                CrownPresentation.Tick(component,20,true);
                Check(capture.PresentationIndex==0 && upgrade.PresentationIndex==0,"queue remains unchanged throughout banner fade-in");
                ((IUiUpdate)view.Animation).OnUiUpdate(controller,.6f);
                Check(component.TurnBannerPending && capture.PresentationTime==0,"queue remains frozen through the hold");
                ((IUiUpdate)view.Animation).OnUiUpdate(controller,.2f);
                Check(!component.TurnBannerPending && component.UiBlockers==1 && component.TurnBannerUiBlockers==0,"completion announces the turn and only releases the banner blocker");
                CrownPresentation.Tick(component,.4f,false);
                Check(capture.PresentationTime==0,"another modal continues to pause the queued effects after the banner");
                component.UiBlockers=0;
                Check(CrownActionScheduling.CanPresent(component,capture) && !CrownActionScheduling.CanPresent(component,upgrade),"existing queue order releases capture before headquarters upgrade");
                CrownPresentation.Tick(component,.4f,false);
                Check(capture.Started && Mathf.Abs(capture.PresentationTime-.4f)<.0001f && capture.PresentationIndex==0 && upgrade.PresentationIndex==0 && !upgrade.Started,"capture follows its authored clock without advancing the later upgrade track");
                CrownPresentation.Tick(component,20,true);
                Check(component.Presentations.Count==0 && component.State.Phase==CrownPhase.Ready,"all remaining queued entries finish through the original presentation path");
                var boardSource=Resources.Load<GameObject>("Crown/UI/CrownBoard").GetComponent<CrownBoardView>();
                board=(CrownBoardController)UiApi.OpenUiController(boardSource,UiApi.GetUiControllerTypeId(boardSource),UiCanvasViewport.GetContentRoot(canvas),false);
                typeof(CrownBoardController).GetField("component",flags).SetValue(board,component);
                var boardView=board.GetComponentInChildren<CrownBoardView>(true);
                var navigate=typeof(CrownBoardController).GetMethod("CanNavigate",flags);
                component.State.ActiveMap.Width=component.State.ActiveMap.Height=80;
                component.State.Phase=CrownPhase.Presenting;
                foreach(string kind in new[]{"占领完成","主城升级","村庄庆典","建筑完成"})
                {
                    component.State.Events.Clear();component.State.Events.Add(new CrownBattleEvent{Kind=kind});
                    Check((bool)navigate.Invoke(board,null),"camera navigation remains enabled during "+kind);
                }
                component.UiBlockers=1;Check(!(bool)navigate.Invoke(board,null),"ordinary modal still blocks camera navigation");component.UiBlockers=0;
                float beforeZoom=boardView.GetComponent<CrownBattleSpriteViewport>().Zoom;
                var scroll=new PointerEventData(EventSystem.current){
                    position=new Vector2(Screen.width*.5f,Screen.height*.5f),scrollDelta=Vector2.up};
                boardView.MapInput.OnScroll(scroll);
                Check(boardView.GetComponent<CrownBattleSpriteViewport>().Zoom>beforeZoom,"mouse-wheel zoom works while event playback is active");
                var drag=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Middle,
                    position=new Vector2(Screen.width*.5f,Screen.height*.5f),delta=new Vector2(20,0)};
                drag.pressPosition=drag.position-drag.delta;
                var beforeDrag=boardView.GetComponent<CrownBattleSpriteViewport>().Pan;
                typeof(CrownBoardController).GetMethod("DragMap",flags).Invoke(board,new object[]{drag});
                Check(boardView.GetComponent<CrownBattleSpriteViewport>().Pan!=beforeDrag,"actual middle-button drag moves the map during event playback");
                var pan=typeof(CrownBoardController).GetMethod("PanToEvent",flags);
                component.PresentationTime=0;pan.Invoke(board,new object[]{new Vector2(100,-100)});
                var beforePan=boardView.GetComponent<CrownBattleSpriteViewport>().Pan;
                component.PresentationTime=.15f;pan.Invoke(board,new object[]{new Vector2(100,-100)});
                Check(boardView.GetComponent<CrownBattleSpriteViewport>().Pan!=beforePan,"event focusing still pans the map and retains its pull-back behavior");
                ReleaseBoard();component.State.Phase=CrownPhase.Ready;
                Check(!(bool)playingField.GetValue(controller) && !component.TurnBannerPending,"the same turn is not announced twice");
                component.State.Armies[0].Info.OwnTurn++;
                Check(component.TurnBannerPending,"a new own turn waits for a banner even with an empty queue");
                typeof(CrownTurnBannerController).GetField("ownTurn",flags).SetValue(controller,2);
                playingField.SetValue(controller,true);view.Content.SetActive(true);
                component.UiBlockers=component.TurnBannerUiBlockers=1;view.Animation.Play();
                controller.Hide();Check(component.UiBlockers==0 && component.TurnBannerUiBlockers==0 && !component.TurnBannerPending,"hiding a playing banner cleans up its blocker and pending state");
                component.State.Winner=0;component.State.Armies[0].Info.OwnTurn++;
                Check(!component.TurnBannerPending,"finished battles do not wait for another intro");
                return records.Count+" turn sequence checks passed";
            }
            finally
            {
                ReleaseBoard();
                if(controller!=null)controller.Destroy();
                CrownPresentation.ClearAllSnapshots(component);
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
                File.WriteAllText(output+"/verification.txt",string.Join("\n",records));
            }
        }
        public static string Run(string output="AutoDoc/Temp/turn-banner-runtime")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var records=new List<string>();CrownTurnBannerController controller=null;
            var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;
            void Check(bool valid,string message){records.Add((valid?"PASS ":"FAIL ")+message);File.WriteAllText(output+"/runtime-verification.txt",string.Join("\n",records));if(!valid)throw new InvalidOperationException(message);}
            try
            {
                SceneManager.SetActiveScene(scene);Directory.CreateDirectory(output);
                var source=Resources.Load<GameObject>("Crown/UI/CrownCanvas");
                var root=UnityEngine.Object.Instantiate(source);var canvas=root.GetComponent<Canvas>();
                Check(canvas.renderMode==RenderMode.ScreenSpaceOverlay,"production CrownCanvas is ScreenSpaceOverlay");
                var parent=UiCanvasViewport.GetContentRoot(root);
                var probe=CrownUiEditor.Image("MapInputProbe",parent,0,0,1920,1080,Color.white);probe.raycastTarget=true;
                probe.rectTransform.anchorMin=Vector2.zero;probe.rectTransform.anchorMax=Vector2.one;probe.rectTransform.sizeDelta=Vector2.zero;
                var sourceView=Resources.Load<GameObject>("Crown/UI/CrownTurnBanner").GetComponent<CrownTurnBannerView>();
                controller=(CrownTurnBannerController)UiApi.OpenUiController(sourceView,UiApi.GetUiControllerTypeId(sourceView),parent,false);
                var view=controller.GetComponentInChildren<CrownTurnBannerView>(true);
                view.gameObject.SetActive(true);view.Content.SetActive(true);
                view.Portrait.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Role_Mayor.png");view.Portrait.color=Color.white;
                view.PlayerName.text="共和国市长";
                var update=typeof(CrownTurnBannerController).GetMethod("UpdateHighlight",BindingFlags.Instance|BindingFlags.NonPublic);
                Check(update!=null,"verify the real controller material-update method");
                foreach(var graphic in view.GetComponentsInChildren<Graphic>(true))Check(!graphic.raycastTarget,"banner graphic passes pointer rays: "+graphic.name);
                var system=EventSystem.current;
                Color32[] RenderPortrait(string name,float time,bool legacy=false)
                {
                    view.Fade.ApplyTime(time);Canvas.ForceUpdateCanvases();view.PlayerName.ForceMeshUpdate();
                    update.Invoke(controller,null);
                    var graphic=view.Portrait;var originalMesh=graphic.canvasRenderer.GetMesh();
                    if(originalMesh==null)throw new InvalidOperationException("Portrait has no CanvasRenderer mesh");
                    var mesh=UnityEngine.Object.Instantiate(originalMesh);var material=new Material(graphic.materialForRendering);
                    RenderTexture target=null;Texture2D pixels=null;
                    try
                    {
                        // Reproduce the native overlay batch: vertices in root-Canvas space,
                        // unity_ObjectToWorld identity. No test-supplied correction matrices.
                        var vertices=mesh.vertices;var toCanvas=canvas.transform.worldToLocalMatrix*graphic.transform.localToWorldMatrix;
                        for(int i=0;i<vertices.Length;i++)vertices[i]=toCanvas.MultiplyPoint3x4(vertices[i]);mesh.vertices=vertices;mesh.RecalculateBounds();
                        var colors=mesh.colors32;float alpha=graphic.canvasRenderer.GetInheritedAlpha();
                        for(int i=0;i<colors.Length;i++)colors[i].a=(byte)Mathf.RoundToInt(colors[i].a*alpha);mesh.colors32=colors;
                        // Isolate portrait shading; native stencil is covered by the scene-render tests.
                        material.SetFloat("_StencilComp",8);material.SetFloat("_StencilOp",0);material.SetFloat("_StencilWriteMask",0);material.SetFloat("_ColorMask",15);
                        material.mainTexture=graphic.mainTexture;
                        if(legacy)material.SetMatrix("_WorldToPortraitMask",view.PortraitMask.transform.worldToLocalMatrix);
                        target=new RenderTexture(1280,720,24);target.Create();RenderTexture.active=target;
                        GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                        GL.PushMatrix();
                        try
                        {
                            GL.Clear(true,true,Color.clear);var bounds=((RectTransform)canvas.transform).rect;
                            GL.LoadProjectionMatrix(Matrix4x4.Ortho(bounds.xMin,bounds.xMax,bounds.yMin,bounds.yMax,-1000,1000));GL.modelview=Matrix4x4.identity;
                            if(!material.SetPass(0))throw new InvalidOperationException("Portrait shader pass unavailable");
                            Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                        }
                        finally{GL.PopMatrix();}
                        pixels=new Texture2D(1280,720,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();
                        File.WriteAllBytes(output+"/"+name+".png",pixels.EncodeToPNG());return pixels.GetPixels32();
                    }
                    finally
                    {
                        RenderTexture.active=previous;GL.sRGBWrite=srgb;
                        if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                        if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                        UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(material);
                    }
                }
                int Visible(Color32[] pixels){int count=0;foreach(var pixel in pixels)if(pixel.a>8)count++;return count;}
                int heldPixels=Visible(RenderPortrait("overlay-hold",.7f));
                int legacyPixels=Visible(RenderPortrait("overlay-legacy-world-matrix",.7f,true));
                Check(legacyPixels<heldPixels,"old world-space matrix loses overlay portrait pixels: old="+legacyPixels+", current="+heldPixels);
                Check(heldPixels>500,"actual controller renders a visible portrait on production overlay Canvas: "+heldPixels);
                Check(Visible(RenderPortrait("overlay-fade-in",.1f))>100,"actual controller keeps portrait visible during fade-in");
                Check(Visible(RenderPortrait("overlay-fade-out",.9f))>100,"actual controller keeps portrait visible during fade-out");
                Check(Visible(RenderPortrait("overlay-start",0))==0 && Visible(RenderPortrait("overlay-end",1f))==0,"actual overlay portrait respects both hidden endpoints");
                view.Fade.ApplyTime(.7f);Canvas.ForceUpdateCanvases();update.Invoke(controller,null);
                var pointer=new PointerEventData(system){position=RectTransformUtility.WorldToScreenPoint(null,parent.position)};
                // Editor-only overlay canvases have no native render depth until Game-view
                // rendering. Exercise UGUI's real filters without inventing a render depth.
                bool mapAcceptsPointer=RectTransformUtility.RectangleContainsScreenPoint(probe.rectTransform,pointer.position,null) && probe.Raycast(pointer.position,null);
                File.WriteAllText(output+"/raycast-audit.txt","canvas active="+root.activeInHierarchy+"; probe depth="+probe.depth+"; map UGUI filters accept="+mapAcceptsPointer+"; banner raycast targets=0; native EventSystem dispatch requires Game-view validation");
                Check(mapAcceptsPointer,"map UGUI raycast filters remain open beneath the visible non-raycasting banner");
                var component=new CrownBattleComponent();
                Check(!component.MapNavigationBlocked,"camera navigation allowed with no UI blocker");
                component.UiBlockers=1;component.TurnBannerUiBlockers=1;
                Check(!component.MapNavigationBlocked && component.UiBlockers>0,"banner allows camera navigation while retaining command blocker");
                component.UiBlockers=2;
                Check(component.MapNavigationBlocked,"another modal above the banner still blocks camera navigation");
                component.TurnBannerUiBlockers=0;component.UiBlockers=1;
                Check(component.MapNavigationBlocked,"ordinary modal remains blocking after banner finishes");
                component.UiBlockers=0;
                Check(!component.MapNavigationBlocked,"navigation recovers after the last modal closes");
                component.State=new CrownBattleState{Phase=CrownPhase.Ready};component.State.Armies[0].Info.OwnTurn=1;
                Check(component.TurnBannerPending && !component.MapNavigationBlocked,"waiting for the turn banner also leaves camera navigation open");
                component.UiBlockers=2;component.TurnBannerUiBlockers=1;
                typeof(CrownTurnBannerController).GetField("battle",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(controller,component);
                typeof(CrownTurnBannerController).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(controller,true);
                var finish=typeof(CrownTurnBannerController).GetMethod("Finish",BindingFlags.Instance|BindingFlags.NonPublic);
                finish.Invoke(controller,null);
                Check(component.UiBlockers==1 && component.TurnBannerUiBlockers==0 && component.MapNavigationBlocked,"real controller completion removes only its own blocker and preserves another modal");
                finish.Invoke(controller,null);
                Check(component.UiBlockers==1 && component.TurnBannerUiBlockers==0,"repeated completion does not release another modal blocker");
                return string.Join("\n",records);
            }
            finally
            {
                RenderTexture.active=previous;GL.sRGBWrite=srgb;
                if(controller!=null)controller.Destroy();
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
