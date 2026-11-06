using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static partial class CrownBonusConstructionVerification
    {
        public static string RunUi()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            CrownUnitBonusAssignmentController controller=null;Camera camera=null;RenderTexture target=null;Texture2D capture=null;
            var previous=RenderTexture.active;var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root=new GameObject("Bonus selection verification",typeof(RectTransform),typeof(Canvas));
                ((RectTransform)root.transform).sizeDelta=new Vector2(1920,1080);
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                camera=new GameObject("UI evidence camera",typeof(Camera)).GetComponent<Camera>();
                camera.orthographic=true;camera.orthographicSize=540;camera.transform.position=new Vector3(0,0,-10);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.04f,.06f,.08f);camera.cullingMask=1<<30;canvas.worldCamera=camera;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnitBonusAssignment.prefab").GetComponent<CrownUnitBonusAssignmentView>();
                controller=(CrownUnitBonusAssignmentController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownUnitBonusAssignmentController>(),root.transform,false);
                var view=controller.GetComponentInChildren<CrownUnitBonusAssignmentView>(true);
                void InspectAndCapture(string name,int width,int height)
                {
                    if(target!=null){camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(capture);}
                    target=new RenderTexture(width,height,24);target.Create();camera.targetTexture=target;
                    capture=new Texture2D(width,height,TextureFormat.RGBA32,false);
                    foreach(var item in root.GetComponentsInChildren<Transform>(true))item.gameObject.layer=30;
                    Canvas.ForceUpdateCanvases();
                    foreach(var text in view.GetComponentsInChildren<TextMeshProUGUI>())
                    {
                        if(string.IsNullOrEmpty(text.text))continue;
                        text.ForceMeshUpdate();
                        Check(!text.isTextOverflowing,name+": text fits "+text.name);
                        Check(!text.text.StartsWith("CROWN_"),name+": localized "+text.name);
                    }
                    var paper=view.Panel;
                    var reason=view.Reason.rectTransform;var reasonCorners=new Vector3[4];reason.GetWorldCorners(reasonCorners);
                    foreach(var corner in reasonCorners)Check(paper.rect.Contains(paper.InverseTransformPoint(corner)),name+": reason contained in footer");
                    // Submit TMP's freshly rebuilt meshes before the first isolated-camera render.
                    Canvas.ForceUpdateCanvases();camera.Render();Canvas.ForceUpdateCanvases();camera.Render();
                    RenderTexture.active=target;capture.ReadPixels(new Rect(0,0,width,height),0,0);capture.Apply();RenderTexture.active=previous;
                    Directory.CreateDirectory("AutoDoc/Temp/2026-11-06-BonusConstruction-UI");
                    File.WriteAllBytes("AutoDoc/Temp/2026-11-06-BonusConstruction-UI/"+name+".png",capture.EncodeToPNG());
                }
                foreach(string locale in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(locale);
                    var state=Fixture(ECrownUnitBonusKind.Health);var battle=new CrownBattleComponent{State=state};
                    var building=state.Buildings.Find(x=>x.Id=="bonus-0");var stage=state.ActiveMap.Buildings.Find(x=>x.Id==building.Id).SettlementMenu.Routes[0].Stages[0];
                    int food=state.Armies[0].Economy.Food,gold=state.Armies[0].Economy.Gold;
                    try
                    {
                        controller.OpenConstruction(battle,building.Id,stage.Id);
                        Check(controller.IsShown() && controller.IsPlanningConstruction && battle.UiBlockers==1,locale+": planning modal opens through framework");
                        Check(!view.Confirm.interactable,locale+": no target disables confirmation");
                        InspectAndCapture(locale+"-unselected",1920,1080);
                        view.Cancel.onClick.Invoke();
                        Check(!controller.IsShown() && battle.UiBlockers==0 && battle.Commands.Count==0 && building.CompletedConstruction.Count==0 && state.Armies[0].Economy.Food==food && state.Armies[0].Economy.Gold==gold,locale+": cancel has no gameplay side effects");
                        controller.OpenConstruction(battle,building.Id,stage.Id);
                        var first=view.Rows.GetItem<CrownUnitBonusRowController>(0).GetComponentInChildren<CrownUnitBonusRowView>(true);
                        first.Select.onClick.Invoke();
                        Check(view.Confirm.interactable && !string.IsNullOrEmpty(view.UnitName.text),locale+": candidate selection enables construction");
                        InspectAndCapture(locale+"-selected",1280,720);
                        var roster=new List<CrownUnitCsvData>();CrownUnitBonusRules.FillRoster(state.Armies[0].Info.Faction,roster);
                        var selectedUnit=roster.Find(unit=>unit.DisplayName==view.UnitName.text);
                        var capacity=state.Armies[0].Progression.BonusCapacities.Find(item=>item.UnitId==selectedUnit.Id);
                        int originalCapacity=capacity.Capacity;capacity.Capacity=0;battle.Changed.SetValue(10);
                        Check(!view.Confirm.interactable,locale+": full candidate cannot confirm");
                        InspectAndCapture(locale+"-full",1280,720);capacity.Capacity=originalCapacity;
                        var home=CrownTechnologyRules.Headquarters(state,0);home.Tier=1;battle.Changed.SetValue(11);
                        for(int row=0;row<view.Rows.ItemWrapper.Count;row++)
                            if(view.Rows.GetItem<CrownUnitBonusRowController>(row).Tier>1)
                            {view.Rows.GetItem<CrownUnitBonusRowController>(row).GetComponentInChildren<CrownUnitBonusRowView>(true).Select.onClick.Invoke();break;}
                        Check(!view.Confirm.interactable,locale+": locked candidate cannot confirm");
                        view.RosterScroll.verticalNormalizedPosition=.4f;InspectAndCapture(locale+"-locked",1280,720);
                        home.Tier=3;battle.Changed.SetValue(12);
                        first=view.Rows.GetItem<CrownUnitBonusRowController>(0).GetComponentInChildren<CrownUnitBonusRowView>(true);first.Select.onClick.Invoke();view.RosterScroll.verticalNormalizedPosition=1;
                        // Revalidate while the page remains open: costs and target capacity may change.
                        state.Armies[0].Economy.Food=0;battle.Changed.SetValue(1);
                        Check(!view.Confirm.interactable,locale+": changed resources disable confirm");
                        InspectAndCapture(locale+"-unaffordable",1280,720);
                        state.Armies[0].Economy.Food=food;battle.Changed.SetValue(2);
                        view.Confirm.onClick.Invoke();view.Confirm.onClick.Invoke();
                        Check(battle.Commands.Count==1 && !view.Confirm.interactable,locale+": double confirmation queues one command");
                        var action=battle.Commands.Dequeue();
                        Check(action.Kind==CrownActionKind.Construction && action.ConstructionStageId==stage.Id && !string.IsNullOrEmpty(action.RecruitId),locale+": target and stage share one construction command");
                        Check(CrownActionRules.Execute(state,action)==null,locale+": UI command accepted by rules");battle.Changed.SetValue(3);
                        Check(!controller.IsShown() && battle.UiBlockers==0 && building.AssignedBonusUnitId==action.RecruitId && CrownUnitBonusRules.Pending(state,0)==null,locale+": completed selection closes without reopening mandatory assignment");
                        controller.OpenConstruction(battle,"bonus-1",stage.Id);
                        first=view.Rows.GetItem<CrownUnitBonusRowController>(0).GetComponentInChildren<CrownUnitBonusRowView>(true);first.Select.onClick.Invoke();
                        Check(!view.Confirm.interactable,locale+": duplicate-kind candidate has a reason and remains disabled");
                        InspectAndCapture(locale+"-unavailable",1280,720);
                        controller.Hide();Check(battle.UiBlockers==0,locale+": repeated show/hide balances modal blockers");
                        var legacy=state.Buildings.Find(item=>item.Id=="bonus-1");
                        var route=state.ActiveMap.Buildings.Find(item=>item.Id==legacy.Id).SettlementMenu.Routes[0];
                        legacy.CompletedConstruction.Add(new CrownSettlementBuiltStage{RouteId=route.Id,StageId=route.Stages[0].Id,SlotIndex=0});legacy.UsedBuilds=1;
                        controller.Open(battle);
                        Check(controller.IsShown() && !controller.IsPlanningConstruction && !view.Cancel.gameObject.activeSelf,locale+": existing completed source retains mandatory recovery mode");
                        view.Rows.GetItem<CrownUnitBonusRowController>(1).GetComponentInChildren<CrownUnitBonusRowView>(true).Select.onClick.Invoke();view.Confirm.onClick.Invoke();
                        Check(battle.Commands.Count==1 && battle.Commands.Peek().Kind==CrownActionKind.AssignUnitBonus,locale+": recovery uses original assignment command");
                        Check(CrownActionRules.Execute(state,battle.Commands.Dequeue())==null,locale+": recovery assignment remains valid");battle.Changed.SetValue(20);
                        Check(!controller.IsShown() && battle.UiBlockers==0,locale+": recovery releases the modal once assigned");
                    }
                    finally{controller.Hide();CrownResourceRules.Release(state);CrownBattleLog.Abort(state);foreach(var unit in state.Units)unit.CollectToPool();}
                }
                File.WriteAllLines("AutoDoc/Temp/2026-11-06-BonusConstruction-UI.txt",records);
                return records.Count+" UI, localization, fit and interaction checks passed";
            }
            finally
            {
                if(controller!=null)controller.Destroy();
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(capture!=null)UnityEngine.Object.DestroyImmediate(capture);
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
                LocApi.SetCurrentLanguage(language);LocApi.LoadCsvByNameFunction=loader;
            }
        }
    }
}
