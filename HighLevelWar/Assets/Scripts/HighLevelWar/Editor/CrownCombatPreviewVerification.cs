using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar.Editor
{
    public static class CrownCombatPreviewVerification
    {
        public static string Run(string output="AutoDoc/Temp/CombatPreviewC")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var dataScope=new CrownVerificationDataScope();
            using var uiScope=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            float originalFlash=CrownPreferences.Current.Flash;
            GameObject root=null;CrownBoardController controller=null;Camera camera=null;RenderTexture render=null;Texture2D pixels=null;
            var active=RenderTexture.active;var battle=ObjectPool<CrownBattleComponent>.Alloc();CrownAttackData payload=null;
            var records=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            string Lines(UiList list)=>string.Join("\n",Enumerable.Range(0,list.ItemWrapper.Count).Select(i=>list.GetItem<CrownCombatLineController>(i).Text));
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            try
            {
                SceneManager.SetActiveScene(scene);Directory.CreateDirectory(output);
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                var map=new CrownMapDefinition{Id="preview-c-verification",Width=12,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Fog=false,RandomState=71231,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}},Intel=new[]{new CrownIntel(),new CrownIntel()}};
                var actor=CrownEconomyRules.AddUnit(battle.State,"Empire_Archer",0,new CrownCell(3,5),false);
                var target=CrownEconomyRules.AddUnit(battle.State,"Empire_Spearman",1,new CrownCell(4,5),false);
                root=new GameObject("C combat preview verification",typeof(RectTransform),typeof(Canvas));((RectTransform)root.transform).sizeDelta=new Vector2(720,850);
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                camera=new GameObject("Evidence camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=425;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.15f,.18f);camera.cullingMask=1<<30;canvas.worldCamera=camera;
                render=new RenderTexture(720,850,24);render.Create();camera.targetTexture=render;pixels=new Texture2D(720,850,TextureFormat.RGBA32,false);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownBoard.prefab").GetComponent<CrownBoardView>();
                controller=(CrownBoardController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId<CrownBoardController>(),root.transform,false);
                var view=controller.GetComponentInChildren<CrownBoardView>(true);
                typeof(CrownBoardController).GetField("component",flags).SetValue(controller,battle);
                foreach(Transform child in view.transform)child.gameObject.SetActive(child==view.CombatPanel);
                view.gameObject.SetActive(true);view.CombatPanel.anchorMin=view.CombatPanel.anchorMax=new Vector2(.5f,.5f);view.CombatPanel.anchoredPosition=Vector2.zero;
                var profile=new CrownAttackProfile(CrownBoardRules.UnitData(actor),"Empire_Archer_PrimaryAttack");
                payload=CrownAttackData.Create(profile,CrownBoardRules.UnitData(target));
                var present=typeof(CrownBoardController).GetMethod("PresentCombatPreview",flags);
                void Show(bool expanded)
                {
                    uint random=battle.State.RandomState;
                    typeof(CrownBoardController).GetField("combatWanted",flags).SetValue(controller,true);
                    present.Invoke(controller,new object[]{actor,target,payload,null,expanded});view.CombatFade.alpha=1;
                    Check(random==battle.State.RandomState,"preview does not consume random state");
                    Canvas.ForceUpdateCanvases();
                }
                void Capture(string name)
                {
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                    Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=render;
                    pixels.ReadPixels(new Rect(0,0,720,850),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());
                }
                void Rolls(CrownAttackRollMode mode)
                {
                    payload.Factors.Clear();payload.Explanations.Clear();
                    if(mode!=CrownAttackRollMode.Normal)payload.Factors.Add(new CrownAttackFactor{Kind=mode==CrownAttackRollMode.Advantage?ECrownAttackFactorKind.Advantage:ECrownAttackFactorKind.Disadvantage,Amount=1,LocKey=mode==CrownAttackRollMode.Advantage?"CROWN_TECH_EMPIRE_SNIPING_NAME":"CROWN_COMBAT_RANGED_SHIELD"});
                }
                target.Hp=6;target.Shield=target.TemporaryShield=0;payload.Minimum=6;payload.Maximum=12;payload.Armor=6;payload.Bonus=payload.Reduction=0;payload.Strikes=1;payload.Healing=false;
                Rolls(CrownAttackRollMode.Advantage);Show(false);
                Check(!view.CombatDetails.gameObject.activeSelf && !view.CombatForecast.gameObject.activeSelf && !view.CombatVitalValues[0].gameObject.activeSelf,"default only summary and bars");
                Check(!view.CombatVitalRows[1].gameObject.activeSelf,"zero shield row hidden");
                Check(view.CombatPanel.rect.width==315 && view.CombatPanel.localScale==Vector3.one && view.CombatScroll.content.rect.width==279,"three-quarter width with rebuilt layout and unit scale");
                Check(view.CombatRollGroup.anchoredPosition.x==0 && view.CombatRollArrow.rectTransform.anchoredPosition.x<0,"summary centered as arrow plus label");Capture("default-advantage");
                Show(true);Check(view.CombatExpected.text.Contains("4") && view.CombatKill.text.Contains("26.5%"),"advantage exact expected and kill chance");
                Check(Lines(view.CombatFactors).Contains("＋") && !Lines(view.CombatDetails).Contains(LocApi.GetLocText("CROWN_COMBAT_DAMAGE_FLOOR")),"factor plus sign and no floor explanation");
                Check(view.CombatActorPortrait.sprite!=null && view.CombatTargetPortrait.sprite!=null,"formal pixel avatars loaded");Capture("expanded-advantage");
                foreach(var mode in new[]{CrownAttackRollMode.Normal,CrownAttackRollMode.Disadvantage})
                {
                    Rolls(mode);Show(true);Check(view.CombatKill.text.Contains(mode==CrownAttackRollMode.Normal?"14.3%":"2%"),"probability mode "+mode);
                }
                target.Hp=5;target.Shield=5;payload.Minimum=14;payload.Maximum=18;Rolls(CrownAttackRollMode.Disadvantage);Show(true);
                Check(view.CombatVitalRows[1].gameObject.activeSelf && view.CombatKill.text.Contains("36%"),"shield included in kill threshold");
                Check(Lines(view.CombatFactors).Contains("−") && view.CombatRollArrow.rectTransform.localScale.y<0,"negative factor and down arrow");Capture("expanded-shield-disadvantage");
                target.TemporaryShield=4;Show(true);
                var temporary=CrownCombatPreviewDisplay.Build(payload,target);
                Check(temporary.TemporaryMinimum==4 && temporary.HpMaximum==3 && !view.CombatKill.gameObject.activeSelf,"temporary shield absorbs before recurring shield and hp");
                target.TemporaryShield=0;Show(true);
                typeof(CrownBoardController).GetField("combatWanted",flags).SetValue(controller,true);
                var pulse=typeof(CrownBoardController).GetMethod("UpdateCombatPulse",flags);pulse.Invoke(controller,new object[]{.10f});var first=view.CombatGuaranteed[0].color.a;pulse.Invoke(controller,new object[]{.37f});
                if(CrownPreferences.Current.Flash>0)Check(Mathf.Abs(first-view.CombatGuaranteed[0].color.a)>.01f,"shared update clock changes loss alpha");
                Check(view.CombatGuaranteed[0].enabled && view.CombatPossible[0].enabled,"non-overlapping guaranteed and possible loss overlays");
                CrownPreferences.Current.Flash=1;
                var clock=typeof(CrownBoardController).GetField("combatPulseTime",flags);
                Color Sample(UnityEngine.UI.Image image)
                {
                    var point=camera.WorldToScreenPoint(image.rectTransform.TransformPoint(image.rectTransform.rect.center));
                    return pixels.GetPixel(Mathf.RoundToInt(point.x),Mathf.RoundToInt(point.y));
                }
                clock.SetValue(controller,0f);pulse.Invoke(controller,new object[]{0f});Capture("flash-bright");
                var bright=Sample(view.CombatGuaranteed[0]);var possibleBright=Sample(view.CombatPossible[0]);var shieldBright=Sample(view.CombatGuaranteed[1]);
                clock.SetValue(controller,1.35f);pulse.Invoke(controller,new object[]{0f});Capture("flash-dim");
                Check(Vector3.Distance(new Vector3(bright.r,bright.g,bright.b),new Vector3(Sample(view.CombatGuaranteed[0]).r,Sample(view.CombatGuaranteed[0]).g,Sample(view.CombatGuaranteed[0]).b))>.15f,"guaranteed loss visibly changes rendered pixels");
                Check(Mathf.Abs(possibleBright.r-Sample(view.CombatPossible[0]).r)>.10f && Mathf.Abs(shieldBright.r-Sample(view.CombatGuaranteed[1]).r)>.10f,"possible hp and guaranteed shield visibly flash");
                float maximumPixel=Sample(view.CombatPossible[0]).r;
                Check(view.CombatGuaranteed[0].color.a<.1f && view.CombatPossible[0].color.a<.1f,"maximum phase flashes the entire upper loss range");
                clock.SetValue(controller,.45f);pulse.Invoke(controller,new object[]{0f});Capture("flash-minimum");
                Check(view.CombatGuaranteed[0].color.a<.1f && view.CombatPossible[0].color.a>.99f,"minimum phase flashes only guaranteed loss");
                Check(Mathf.Abs(Sample(view.CombatPossible[0]).r-maximumPixel)>.10f,"minimum and maximum previews visibly alternate");
                Check(Mathf.Approximately(view.CombatGuaranteed[0].color.a,view.CombatGuaranteed[1].color.a),"health and shield use the same phase");
                clock.SetValue(controller,2.25f);pulse.Invoke(controller,new object[]{0f});Check(view.CombatPossible[0].color.a>.99f,"alternating cycle repeats indefinitely");
                var vital=typeof(CrownBoardController).GetMethod("SetCombatVital",flags);
                vital.Invoke(controller,new object[]{0,10,10,0,6,"−0 ~ 6"});clock.SetValue(controller,.45f);pulse.Invoke(controller,new object[]{0f});
                Check(!view.CombatGuaranteed[0].enabled && view.CombatPossible[0].color.a>.99f,"zero minimum leaves health untouched in minimum phase");
                clock.SetValue(controller,1.35f);pulse.Invoke(controller,new object[]{0f});Check(view.CombatPossible[0].color.a<.1f,"zero minimum still flashes maximum loss in second phase");
                vital.Invoke(controller,new object[]{0,10,10,4,4,"−4"});
                Check(!view.CombatPossible[0].enabled,"equal endpoints never create an extra-loss segment");
                Show(true);
                Check(view.CombatFills[0].rectTransform.rect.width==0 && view.CombatFills[1].rectTransform.rect.width==0,"opaque retained fill does not sit under loss regions");
                CrownPreferences.Current.Flash=0;pulse.Invoke(controller,new object[]{.225f});float staticAlpha=view.CombatGuaranteed[0].color.a;pulse.Invoke(controller,new object[]{.45f});
                Check(staticAlpha==view.CombatGuaranteed[0].color.a && staticAlpha>.9f,"flash disabled keeps static readable loss preview");
                float phase=(float)clock.GetValue(controller);Show(false);Show(true);
                Check((float)clock.GetValue(controller)==phase,"Alt presentation refresh preserves pulse phase");
                CrownPreferences.Current.Flash=originalFlash;
                target.Hp=30;target.Shield=20;Show(true);Check(!view.CombatKill.gameObject.activeSelf && !view.CombatGuaranteed[0].enabled,"full shield absorption hides chance and hp loss");
                target.Hp=6;target.Shield=0;Show(true);Check(view.CombatKill.text.Contains("100%"),"certain kill reports exact 100 percent");
                payload.Healing=true;payload.Minimum=3;payload.Maximum=5;target.Hp=1;Show(true);
                Check(!view.CombatKill.gameObject.activeSelf && !view.CombatJudgment.gameObject.activeSelf && view.CombatAmountLabel.text==LocApi.GetLocText("CROWN_COMBAT_HEAL_LABEL"),"healing distinct from damage and kill");Capture("healing");
                present.Invoke(controller,new object[]{actor,target,null,null,false});Check(!view.CombatForecast.gameObject.activeSelf && !view.CombatJudgment.gameObject.activeSelf,"unavailable clears old detailed values");
                Check(CrownCombatRules.ExpectedDamage(1,2,0,0,0,0,CrownAttackRollMode.Normal,2)==3,"multi-strike expectation floors after aggregation");
                payload.Healing=false;payload.Minimum=11;payload.Maximum=15;payload.Strikes=2;target.Hp=30;Rolls(CrownAttackRollMode.Normal);Show(true);
                var multi=CrownCombatPreviewDisplay.Build(payload,target);
                Check(new[]{view.CombatAmount,view.CombatRollLabel}.All(t=>t.fontSize==26 && !t.enableAutoSizing),"damage value and roll summary retain size 26");
                Check(new[]{view.CombatAmountLabel}.Concat(view.CombatVitalLabels).All(t=>t.fontSize==24 && !t.enableAutoSizing && !t.enableWordWrapping),"primary captions size 24 and single line");
                Check(new[]{view.CombatExpected,view.CombatKill}.Concat(view.CombatVitalValues).All(t=>t.fontSize==16 && !t.enableAutoSizing),"secondary typography fixed at former health size 16");
                bool EqualSpacing(UiList list)
                {
                    for(int i=1;i<list.ItemWrapper.Count;i++)
                    {
                        var previous=(RectTransform)list.GetItem<CrownCombatLineController>(i-1).transform;
                        var next=(RectTransform)list.GetItem<CrownCombatLineController>(i).transform;
                        float gap=previous.anchoredPosition.y-previous.rect.height*previous.pivot.y-next.anchoredPosition.y-next.rect.height*(1-next.pivot.y);
                        if(Mathf.Abs(gap-12)>.01f)return false;
                    }
                    return true;
                }
                Check(view.CombatDetails.ItemWrapper.Count==2 && EqualSpacing(view.CombatDetails),"calculation UiList uses equal 12px row gaps");
                Check(view.CombatDetails.GetComponentsInChildren<TMPro.TextMeshProUGUI>().All(t=>t.fontSize==16 && !t.enableAutoSizing),"pooled detail rows retain uniform secondary size");
                Check(view.CombatAmount.text=="5 ~ 9 × 2" && multi.Minimum==10 && multi.Maximum==18,"multi-strike header per-hit range while losses use total damage");
                Check(view.CombatExpected.text.Contains("14") && multi.HpMinimum==10 && multi.HpMaximum==18,"multi-strike total expected and health bounds retained");Capture("expanded-multistrike");Show(false);Capture("default-multistrike");
                payload.Maximum=11;Show(false);Check(view.CombatAmount.text=="5 × 2","fixed multi-strike damage retains count");payload.Strikes=1;
                present.Invoke(controller,new object[]{actor,target,payload,string.Join("\n",Enumerable.Repeat("Long combat explanation for scrolling",32)),true});
                Check(view.CombatScroll.content.rect.height>view.CombatScroll.viewport.rect.height && view.CombatPanel.rect.height<=((RectTransform)controller.transform).rect.height-180,"long details retain font and scroll within available height");
                Canvas.ForceUpdateCanvases();Check(EqualSpacing(view.CombatDetails),"long wrapped detail list preserves 12px gaps");
                LocApi.SetCurrentLanguage("en_US");payload.Healing=false;target.Hp=6;payload.Minimum=6;payload.Maximum=12;Rolls(CrownAttackRollMode.Advantage);Show(true);Check(view.CombatAmountLabel.text=="Damage","English locale refreshed");Capture("expanded-en");
                Check(view.CombatVitalLabels[0].text=="Health","static vital labels refresh with language");
                LocApi.SetCurrentLanguage("zh_CN");Rolls(CrownAttackRollMode.Normal);
                payload.Minimum=11;payload.Maximum=15;payload.Strikes=2;target.Hp=16;target.Shield=target.TemporaryShield=0;
                Show(false);
                Vector3[] NumberVertices()
                {
                    var result=new List<Vector3>();
                    for(int i=0;i<view.CombatAmount.textInfo.characterCount;i++)
                    {
                        var character=view.CombatAmount.textInfo.characterInfo[i];
                        var vertices=view.CombatAmount.textInfo.meshInfo[character.materialReferenceIndex].vertices;
                        for(int j=0;j<4;j++)result.Add(character.isVisible?vertices[character.vertexIndex+j]:Vector3.zero);
                    }
                    return result.ToArray();
                }
                void TickAt(float seconds){clock.SetValue(controller,seconds);pulse.Invoke(controller,new object[]{0f});}
                void VerifyPulse(string name,bool minimum,bool maximum,int minimumLength,int maximumStart,int maximumLength)
                {
                    TickAt(0);Capture(name+"-base");var baseline=NumberVertices();
                    var size=view.CombatPanel.sizeDelta;var amountRect=view.CombatAmount.rectTransform.rect;
                    TickAt(.45f);Capture(name+"-peak");var peak=NumberVertices();
                    bool selectedChanged=true,othersUnchanged=true;
                    for(int i=0;i<baseline.Length/4;i++)
                    {
                        bool selectedDigit=minimum && i<minimumLength || maximum && i>=maximumStart && i<maximumStart+maximumLength;
                        float distance=0;for(int j=0;j<4;j++)distance+=Vector3.Distance(baseline[i*4+j],peak[i*4+j]);
                        if(selectedDigit)selectedChanged&=distance>.1f;else othersUnchanged&=distance<.0001f;
                    }
                    Check(selectedChanged && othersUnchanged,name+" only lethal numeric glyphs scale; separator and strike suffix stay fixed");
                    TickAt(.45f);Check(NumberVertices().Zip(peak,(a,b)=>Vector3.Distance(a,b)).All(x=>x<.0001f),name+" repeated tick never accumulates scale");
                    Check(view.CombatPanel.sizeDelta==size && view.CombatAmount.rectTransform.rect==amountRect && view.CombatAmount.rectTransform.localScale==Vector3.one,name+" layout and text transform unchanged");
                    TickAt(.9f);Check(NumberVertices().Zip(baseline,(a,b)=>Vector3.Distance(a,b)).All(x=>x<.0001f),name+" cycle returns to base geometry");
                }
                VerifyPulse("upper-only",false,true,1,4,1);
                target.Hp=8;Show(true);VerifyPulse("both-lethal",true,true,1,4,1);
                payload.Minimum=16;payload.Maximum=31;payload.Strikes=1;target.Hp=20;Show(false);VerifyPulse("multi-digit-upper",false,true,2,5,2);
                target.Hp=30;Show(false);VerifyPulse("non-lethal",false,false,2,5,2);
                target.Hp=20;target.TemporaryShield=10;Show(false);VerifyPulse("shield-prevents-lethal",false,false,2,5,2);
                target.TemporaryShield=0;payload.Minimum=payload.Maximum=26;Show(false);VerifyPulse("fixed-lethal",true,false,2,0,0);
                payload.Healing=true;target.Hp=1;Show(true);VerifyPulse("healing-no-lethal",false,false,0,0,0);
                present.Invoke(controller,new object[]{actor,target,null,null,false});VerifyPulse("unavailable-no-lethal",false,false,0,0,0);
                payload.Healing=false;payload.Minimum=11;payload.Maximum=15;payload.Strikes=2;target.Hp=16;Show(false);TickAt(.45f);
                Show(true);Check(Mathf.Approximately((float)clock.GetValue(controller),.45f),"Alt retains lethal pulse phase");
                typeof(CrownBoardController).GetMethod("ResetInteraction",flags).Invoke(controller,null);
                Check(view.CombatFade.alpha==0 && !view.CombatGuaranteed[0].enabled,"reset clears fade and preview overlays");
                var cleared=NumberVertices();view.CombatAmount.ForceMeshUpdate();Check(NumberVertices().Zip(cleared,(a,b)=>Vector3.Distance(a,b)).All(x=>x<.0001f),"reset restores unscaled numeric mesh");
                File.WriteAllLines(Path.Combine(output,"checks.txt"),records);
                return string.Join("\n",records)+"\nEvidence: "+Path.GetFullPath(output);
            }
            finally
            {
                if(payload!=null)payload.CollectToPool();
                if(controller!=null){typeof(CrownBoardController).GetField("component",flags).SetValue(controller,null);controller.Close();}
                battle.CollectToPool();
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=active;
                if(render!=null){render.Release();UnityEngine.Object.DestroyImmediate(render);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(camera!=null)UnityEngine.Object.DestroyImmediate(camera.gameObject);
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
                CrownPreferences.Current.Flash=originalFlash;
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
