using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar.Editor
{
    public static class CrownTowerDeathVerification
    {
        public static async Task<string> Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            using var resources=new FrameAnimationResourceScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            CrownUnitModelRules.ValidateCatalog();
            Check(TaskApi.ValidateImmediateDefinition("CrownAnimationEchoHitPresentation",typeof(TaskContextCrownAnimationEvent))==null,"fallback Task validates");
            var models=DataApi.GetEnumerator<CrownUnitModelCsvData>().Where(m=>m.UnitId=="Republic_Will_Watchtower").ToArray();
            Check(models.Length==26,"all 26 tower models");
            var scene=EditorSceneManager.NewPreviewScene();
            GameObject root=null,boardRoot=null;CrownProductionController production=null;
            Camera camera=null;RenderTexture rt=null;Texture2D read=null,contact=null;
            var previous=RenderTexture.active;var art=DataApi.GetData<CrownPresentationData>();
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            var actor=ObjectPool<CrownUnitState>.Alloc();actor.Id=1;actor.UnitId="Empire_Archer";actor.Hp=100;actor.Cell=new CrownCell(4,5);
            battle.State=new CrownBattleState{ActiveMap=new CrownMapDefinition{Width=12,Height=12}};
            CrownPresentation.SetResourcesEnabled(battle,false);battle.VisualUnits.Add(actor);
            const int cell=192;
            try
            {
                root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                var view=root.GetComponent<CrownUnitView>();var renderer=root.AddComponent<CrownUnitController>();renderer.SetView(view);renderer.Bind();renderer.UnitStatus(null,false);
                view.OverlayLayer.gameObject.SetActive(false);view.OcclusionLayer.gameObject.SetActive(false);
                var productionView=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownProduction.prefab").GetComponent<CrownProductionView>();
                production=(CrownProductionController)UiApi.OpenUiController(productionView,UiApi.GetUiControllerTypeId(productionView),root.transform,false);
                boardRoot=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownBoard.prefab"),scene);
                var board=boardRoot.AddComponent<CrownBoardController>();board.SetView(boardRoot.GetComponent<CrownBoardView>());
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(CrownBoardController);
                type.GetField("component",flags).SetValue(board,battle);
                var drawings=(Dictionary<int,CrownUnitController>)type.GetField("unitDrawings",flags).GetValue(board);
                var draw=type.GetMethod("DrawEventTarget",flags);
                camera=new GameObject("Tower verification camera",typeof(Camera)).GetComponent<Camera>();SceneManager.MoveGameObjectToScene(camera.gameObject,scene);camera.scene=scene;
                camera.orthographic=true;camera.orthographicSize=64;camera.transform.position=new Vector3(0,0,-10);camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.17f,.2f,.23f);camera.allowHDR=false;
                rt=new RenderTexture(cell,cell,24,RenderTextureFormat.ARGB32);rt.Create();camera.targetTexture=rt;
                read=new Texture2D(cell,cell,TextureFormat.RGBA32,false);contact=new Texture2D(cell*7,cell*26,TextureFormat.RGBA32,false);
                int row=0;
                foreach(var model in models)
                {
                    var target=ObjectPool<CrownUnitState>.Alloc();target.Id=2;target.UnitId=model.UnitId;target.Hp=100;target.Cell=new CrownCell(5,5);
                    target.Summon=new CrownSummonState{Completed=!model.Id.EndsWith("Site")&&!model.Id.EndsWith("SiteStone"),AttackId="Republic_Will_Watchtower_ArrowShot"};
                    var csv=File.ReadAllLines("Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv").First(l=>l.StartsWith(model.Id+",",StringComparison.Ordinal));
                    foreach(string upgrade in new[]{"WILL-LOOKOUT","WILL-PORTS","WILL-REINFORCE","WILL-MUSKET","WILL-GREEK-FIRE"})
                    {
                        int start=csv.IndexOf("Upgrade,string,",StringComparison.Ordinal);
                        if(start>=0 && (start<8 || csv.Substring(start-8,8)!="Excluded"))
                        {
                            string list=csv.Substring(start+15).Split(';','"')[0];
                            if(list.Split('|').Contains(upgrade))target.Summon.InheritedUpgrades.Add(upgrade);
                        }
                    }
                    battle.VisualUnits.Add(target);drawings[2]=renderer;battle.Animations.Clear();
                    try
                    {
                        Check(CrownBoardRules.UnitData(target).VisualId==model.Id,"select exact model "+model.Id);
                        Check(string.IsNullOrEmpty(model.HitGroup)&&model.DeathGroup==model.Id+"_Death","optional hit and dedicated death "+model.Id);
                        var clip=DataApi.GetData<CrownAnimationData>(model.DeathGroup);clip.Validate();
                        Check(clip.Kind==CrownAnimationKind.Death&&clip.Frames.Length==6&&clip.Frames.Select(f=>f.SpriteKey).Distinct().Count()==6&&Mathf.Abs(clip.Duration-1.2f)<.00001f&&clip.Frames.All(f=>f.Seconds==.2f),"six distinct frames at 0.2 seconds "+model.Id);
                        await resources.PrepareAsync(clip);
                        var idle=DataApi.GetData<CrownAnimationData>(model.Id+"_Idle");await resources.PrepareAsync(idle);
                        renderer.SetPoseLayout(art.Find(model.VisualId));renderer.Paint(resources.Get(idle).SpriteAt(0),0);renderer.Pose(resources.Get(idle).SpriteAt(0),idle.Frames[0],false);
                        void Capture(int column)
                        {
                            Canvas.ForceUpdateCanvases();view.Unit.Refresh();view.PoseEcho.Refresh();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=rt;read.ReadPixels(new Rect(0,0,cell,cell),0,0);read.Apply();contact.SetPixels(column*cell,(25-row)*cell,cell,cell,read.GetPixels());
                        }
                        Capture(0);
                        var hit=new CrownBattleEvent{Kind="区域伤害",Actor=1,Target=2,Cell=target.Cell,HpLoss=10,HpAfter=90,AttackId="Empire_Archer_PrimaryAttack"};
                        void Draw(float seconds)
                        {
                            try{draw.Invoke(board,new object[]{hit,actor,target,seconds,0f,seconds/1.2f,art,battle.State.ActiveMap,-1,(CrownBattleEvent?)null});}
                            catch(TargetInvocationException error){throw new InvalidOperationException(model.Id+" at "+seconds+": "+error.InnerException,error.InnerException);}
                        }
                        Draw(0);var body=view.Unit.rectTransform.anchoredPosition;Draw(.6f);
                        Check(view.Unit.rectTransform.anchoredPosition==body&&view.PoseEcho.enabled&&view.PoseEcho.sprite==view.Unit.sprite&&Vector2.Distance(view.PoseEcho.rectTransform.anchoredPosition,body)>1,"actual board keeps body fixed and retreats idle echo "+model.Id);
                        Draw(1.2f);Check(!view.PoseEcho.enabled&&view.PoseEcho.sprite==null,"echo releases at reaction end "+model.Id);
                        var environment=hit;environment.Kind="疆域伤害";environment.Actor=-1;
                        var environmentalReaction=CrownPresentation.ResolveHitReaction(battle,environment,target,null);
                        renderer.Present(environmentalReaction.Style,.6f,target,null,echoOnly:true);
                        Check(environmentalReaction.EchoOnly&&view.Unit.rectTransform.anchoredPosition==body&&view.PoseEcho.enabled,"environment damage needs no attacker and keeps body fixed "+model.Id);
                        hit.HpAfter=0;
                        foreach(string kind in new[]{"攻击","反击","散射","区域伤害","疆域伤害"})
                        {
                            var e=hit;e.Kind=kind;e.SuppressHitReaction=true;
                            var reaction=CrownPresentation.ResolveHitReaction(battle,e,target,kind=="疆域伤害"?null:actor);
                            Check(reaction.DedicatedDeath&&!reaction.EchoOnly&&reaction.Animation==clip&&reaction.OpacityAt(.6f)==1&&reaction.Duration>=1.2f,"fatal source routes dedicated death "+kind+" "+model.Id);
                        }
                        for(int frame=0;frame<6;frame++)
                        {
                            float seconds=frame*.2f+.001f;Draw(seconds);
                            Check(view.Unit.sprite==resources.Get(clip).SpriteAt(frame)&&view.Unit.color.a==1&&!view.PoseEcho.enabled,"actual board displays death frame "+frame+" without original or fade "+model.Id);
                            Capture(frame+1);
                        }
                        Draw(2);Check(view.Unit.sprite==resources.Get(clip).SpriteAt(5),"jump over final frame clamps "+model.Id);
                        string saved=model.DeathGroup;model.DeathGroup="";
                        try{var fallback=CrownPresentation.ResolveHitReaction(battle,hit,target,actor);Check(fallback.EchoOnly&&!fallback.DedicatedDeath&&Mathf.Abs(fallback.OpacityAt(.6f)-.5f)<.001f,"missing hit and death preserves fatal fallback "+model.Id);}
                        finally{model.DeathGroup=saved;}
                    }
                    finally{battle.VisualUnits.Remove(target);drawings.Remove(2);target.CollectToPool();}
                    row++;await Task.Yield();
                }
                contact.Apply();File.WriteAllBytes("AutoDoc/Temp/TowerDeathAnimation-20261116/production-contact.png",contact.EncodeToPNG());
                File.WriteAllLines("AutoDoc/Temp/TowerDeathAnimation-20261116/verification.txt",checks);
                return checks.Count+" tower checks passed; 182 production Controller renders saved";
            }
            finally
            {
                battle.VisualUnits.Clear();battle.Animations.Clear();battle.State=null;battle.CollectToPool();actor.CollectToPool();
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(read!=null)UnityEngine.Object.DestroyImmediate(read);if(contact!=null)UnityEngine.Object.DestroyImmediate(contact);if(rt!=null){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
                if(production!=null)production.Destroy();if(boardRoot!=null)UnityEngine.Object.DestroyImmediate(boardRoot);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
