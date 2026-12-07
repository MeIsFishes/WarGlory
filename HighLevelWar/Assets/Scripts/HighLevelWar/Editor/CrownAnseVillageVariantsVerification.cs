using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Variant authoring and real-controller animation checks in Edit Mode.</summary>
    public static class CrownAnseVillageVariantsVerification
    {
        public static string Status {get;private set;}="idle";
        public static void Start(string output)
        {
            if(Status=="running")throw new InvalidOperationException("Variant verification is already running");
            Run(output).Forget();
        }
        private static async UniTask Run(string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(output);Status="running";
            var records=new List<string>();var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=default(UnityEngine.SceneManagement.Scene);
            GameObject root=null;CrownVillageController view=null;RenderTexture target=null;Texture2D pixels=null;
            Camera camera=null;
            var previous=RenderTexture.active;
            void Check(bool condition,string message)
            {records.Add((condition?"PASS ":"FAIL ")+message);if(!condition)throw new InvalidOperationException(message);}
            try
            {
                ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
                using var ui=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
                var catalog=DataApi.GetData<CrownMapCatalogData>();
                var gameplay=DataApi.GetData<CrownSettlementTemplateCsvData>("anse-village");
                var ids=gameplay.ModelIds.ToArray();Check(ids.Length==4,"four variants share one gameplay template");
                var session=new CrownMapEditorComponent();CrownMapEditingRules.Open(session,catalog.Find("anse-islands"),true);
                var building=session.Draft.Buildings.Find(b=>b.SettlementTemplateId==gameplay.Id);
                string buildingId=building.Id;
                foreach(string id in ids)
                {
                    string before=session.Draft.Buildings.Find(b=>b.Id==buildingId).TemplateId;
                    CrownMapEditingRules.SetSettlementVariant(session,catalog,buildingId,id);
                    building=session.Draft.Buildings.Find(b=>b.Id==buildingId);
                    CrownSettlementTemplateCsvData.ValidateInstance(catalog,building);
                    Check(CrownMapEditingRules.Clone(session.Draft).Buildings.Find(b=>b.Id==buildingId).TemplateId==id,"clone/save preserves "+id);
                    if(before!=id)
                    {
                        Check(CrownMapEditingRules.Undo(session)&&session.Draft.Buildings.Find(b=>b.Id==buildingId).TemplateId==before,"undo variant "+id);
                        Check(CrownMapEditingRules.Redo(session)&&session.Draft.Buildings.Find(b=>b.Id==buildingId).TemplateId==id,"redo variant "+id);
                    }
                }
                string snapshot=JsonUtility.ToJson(session.Draft);bool rejected=false;
                try{CrownMapEditingRules.SetSettlementVariant(session,catalog,buildingId,"village-cross-5");}catch(ArgumentException){rejected=true;}
                Check(rejected&&snapshot==JsonUtility.ToJson(session.Draft),"unlisted variant rejected without changing map");
                var old=new CrownSettlementTemplateCsvData{ModelId="legacy"};Check(old.AllowsModel("legacy")&&!old.AllowsModel("other"),"legacy single-model configuration remains valid");
                var clips=new HashSet<CrownAnimationData>();
                foreach(string id in ids)
                {
                    var layout=CrownSettlementLayoutCsvData.Find("anse-islands",id);var model=catalog.Template(id);
                    CrownWholeSettlementRules.ValidateLayout(layout,model);
                    Check(layout.Document.RoadNodes.Count(n=>n.ConnectExternal)==1,"one explicit exit for "+id);
                    foreach(var appearance in layout.Document.Models)
                        foreach(string clipId in new[]{appearance.ConstructionAnimationId,appearance.DemolitionAnimationId,appearance.CancelAnimationId})
                            if(!string.IsNullOrEmpty(clipId))clips.Add(CrownAnimationRules.Presentation(clipId));
                }
                Check(clips.Count==72,"four factions, three authored directions, two routes, build/demolish/cancel clips");
                using var resources=await CrownSettlementResources.PrepareAsync(clips);
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                root=new GameObject("Anse variant verification",typeof(RectTransform),typeof(Canvas));
                var layer=(RectTransform)root.transform;layer.sizeDelta=Vector2.one*400;
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                camera=new GameObject("Variant camera",typeof(Camera)).GetComponent<Camera>();camera.transform.SetParent(root.transform,false);
                camera.orthographic=true;camera.orthographicSize=70;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.22f,.26f,.18f);camera.cullingMask=1<<30;camera.allowHDR=false;
                canvas.worldCamera=camera;
                view=(CrownVillageController)UiApi.OpenUiController(ResourceApi.LoadGameObject("CrownVillage").GetComponent<CrownVillageView>(),UiApi.GetUiControllerTypeId<CrownVillageController>(),root.transform);
                Color32[] Capture(string name,int edge=256)
                {
                    if(target==null||target.width!=edge)
                    {
                        camera.targetTexture=null;
                        if(target!=null)
                        {
                            if(RenderTexture.active==target)RenderTexture.active=previous;
                            target.Release();UnityEngine.Object.DestroyImmediate(target);
                        }
                        if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                        target=new RenderTexture(edge,edge,24,RenderTextureFormat.ARGB32);target.Create();pixels=new Texture2D(edge,edge,TextureFormat.RGBA32,false);
                    }
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                    camera.targetTexture=target;camera.transform.position=new Vector3(24,-9.6f,-10);
                    Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();
                    RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,edge,edge),0,0);pixels.Apply();
                    if(name!=null)File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());
                    return pixels.GetPixels32();
                }
                int differences(Color32[] a,Color32[] b)
                {int count=0;for(int i=0;i<a.Length;i++)if(a[i].r!=b[i].r||a[i].g!=b[i].g||a[i].b!=b[i].b)count++;return count;}
                var westImages=new Dictionary<string,Color32[]>();
                foreach(string id in ids)
                {
                    var model=catalog.Template(id);var layout=CrownSettlementLayoutCsvData.Find("anse-islands",id);
                    view.Bind(model,ResourceApi.LoadSprite(model.SpriteKey),Vector2.zero,layer);
                    view.ShowCapture(0x497DCD,0,0,false,false);view.ShowBusy(CrownOrderKind.None,false,false);
                    var neutral=layout.Document.Find(CrownFaction.Empire,"empty",false,id);
                    view.WholeModel(ResourceApi.LoadSprite(neutral.ModelSpriteKey));view.WholeAppearance(layout,model,neutral,Vector2.zero);view.ShowOwnership(null,0x497DCD,false);
                    Capture(id+"-neutral",768);
                    foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                    {
                        var empty=layout.Document.Find(faction,"empty");
                        foreach(string state in new[]{"empty","anse-farm","anse-trade"})
                        {
                            var appearance=layout.Document.Find(faction,state);var sprite=ResourceApi.LoadSprite(appearance.ModelSpriteKey);
                            view.WholeModel(sprite);view.WholeAppearance(layout,model,appearance,Vector2.zero);view.ShowOwnership(null,0x497DCD,true);
                            var blue=Capture(null);view.ShowOwnership(null,0xA83248,true);var red=Capture(null);
                            Check(differences(blue,red)>10,"player accents "+id+" "+faction+" "+state);
                            string comparison=faction+":"+state;
                            if(id=="anse-village-west-4")westImages[comparison]=blue;
                            if(id=="anse-village-east-4")
                            {
                                var west=westImages[comparison];int bad=0;
                                for(int y=0;y<256;y++)for(int x=0;x<256;x++)
                                {
                                    var a=blue[y*256+x];var b=west[y*256+255-x];
                                    if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>12)bad++;
                                }
                                Check(appearance.MirrorX&&bad<500,"actual mirrored rendering "+comparison+" differing pixels="+bad);
                            }
                            view.ShowOwnership(null,0x497DCD,true);Capture(id+"-"+faction+"-"+state,768);
                            if(state=="empty")continue;
                            foreach(var kind in new[]{ECrownSettlementTransitionKind.Build,ECrownSettlementTransitionKind.Demolish,ECrownSettlementTransitionKind.Cancel})
                            {
                                string from=kind==ECrownSettlementTransitionKind.Demolish?"anse-village:"+state:"anse-village:empty";
                                string to=kind==ECrownSettlementTransitionKind.Build?"anse-village:"+state:"anse-village:empty";
                                var transition=DataApi.GetEnumerator<CrownSettlementTransitionCsvData>().First(t=>t.Kind==kind&&t.FromModelId==from&&t.ToModelId==to&&
                                    (kind==ECrownSettlementTransitionKind.Demolish?string.IsNullOrEmpty(t.ActionVisualId):t.ActionVisualId==state));
                                var authoredClipId=kind==ECrownSettlementTransitionKind.Build?appearance.ConstructionAnimationId:
                                    kind==ECrownSettlementTransitionKind.Demolish?appearance.DemolitionAnimationId:appearance.CancelAnimationId;
                                if(string.IsNullOrWhiteSpace(authoredClipId))
                                {
                                    Check(ResourceApi.LoadSprite(empty.ModelSpriteKey)!=null&&sprite!=null,
                                        "static endpoints for shared transition "+id+" "+faction+" "+state+" "+kind);
                                    continue;
                                }
                                var clip=CrownWholeSettlementRules.TransitionClip(layout,faction,transition);
                                Check(clip!=null&&clip.SettlementBody==null,"authored full frames "+id+" "+faction+" "+state+" "+kind);
                                if(kind!=ECrownSettlementTransitionKind.Cancel)
                                    Check(clip.Frames.Length==8 && clip.Frames.Select(f=>f.SpriteKey).Distinct().Count()==8,
                                        "eight distinct construction/demolition frames "+id+" "+faction+" "+state+" "+kind);
                                var start=ResourceApi.LoadSprite(clip.Frames[0].SpriteKey);var end=ResourceApi.LoadSprite(clip.Frames[clip.Frames.Length-1].SpriteKey);
                                view.WholeModel(start);var first=Capture(null);
                                view.WholeConstruction(start,end,clip,0,new Rect(0,0,1,1),true);
                                Check(differences(first,Capture(null))==0,"exact first frame "+id+" "+faction+" "+state+" "+kind);
                                for(int frame=0;frame<clip.Frames.Length;frame++)
                                {
                                    view.WholeConstruction(start,end,clip,clip.PlaybackSequence.TimeAt(frame)+.001f,new Rect(0,0,1,1),true);
                                    var frameBlue=Capture(id+"-"+faction+"-"+state+"-"+kind+"-"+frame);
                                    view.ShowOwnership(null,0xA83248,true);
                                    Check(differences(frameBlue,Capture(null))>10,"construction accents "+id+" "+faction+" "+state+" "+kind+" "+frame);
                                    view.ShowOwnership(null,0x497DCD,true);
                                }
                                view.WholeModel(end);var last=Capture(null);
                                view.WholeConstruction(start,end,clip,clip.Duration,new Rect(0,0,1,1),true);
                                Check(differences(last,Capture(null))==0,"exact last frame "+id+" "+faction+" "+state+" "+kind);
                            }
                        }
                    }
                }
                view.Close();view.Destroy();view=null;
                Status="PASS "+records.Count+" checks";
            }
            catch(Exception error){Status="FAIL "+error.Message;records.Add(error.ToString());Debug.LogException(error);}
            finally
            {
                if(view!=null){view.Close();view.Destroy();}RenderTexture.active=previous;
                if(camera!=null)camera.targetTexture=null;
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                if(original.IsValid())UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                if(scene.IsValid())EditorSceneManager.CloseScene(scene,true);
                File.WriteAllLines(Path.Combine(output,"checks.txt"),records);File.WriteAllText(Path.Combine(output,"status.txt"),Status);
            }
        }
    }
}
