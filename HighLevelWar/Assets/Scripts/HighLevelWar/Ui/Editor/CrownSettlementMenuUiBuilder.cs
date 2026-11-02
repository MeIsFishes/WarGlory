using System;
using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownSettlementMenuUiBuilder
    {
        private static readonly Color Print=new(.17f,.14f,.10f);
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();
            var temp=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try{SceneManager.SetActiveScene(temp);BuildContents();}
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(temp,true);}
        }
        private static void BuildContents()
        {
            var root=CrownUiEditor.Rect("CrownSettlementMenu",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownSettlementMenuView>();v.DefaultShow=false;v.Visibility=root.gameObject.AddComponent<CanvasGroup>();
            var shade=CrownUiEditor.Image("Shade",root,0,0,1920,1080,new Color(0,0,0,.30f));shade.raycastTarget=true;
            var panel=CrownUiEditor.Image("Panel",root,140,0,1440,970,Color.white,true);panel.raycastTarget=true;v.Panel=panel.rectTransform;
            var paper=CrownUiEditor.Image("Paper",panel.transform,0,-25,1396,862,Color.white);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.type=Image.Type.Sliced;paper.pixelsPerUnitMultiplier=4;
            v.Title=CrownUiEditor.Text("Title",panel.transform,"",0,422,1320,64,32);v.Title.richText=false;
            v.Capacity=Label("Capacity",panel.transform,"",-68,350,1152,54,23);
            Label("MaxRoutesCaption",panel.transform,"CROWN_MENU_MaxRoutes",416,350,210,48);
            v.MaxRoutes=Input("MaxRoutes",panel.transform,584,350,112,44);
            Label("FixedRoutes",panel.transform,"CROWN_MENU_FixedRoutes",-488,303,342,28,20);
            var list=CrownUiEditor.Image("Routes",panel.transform,-488,0,364,552,new Color(.07f,.11f,.16f,.96f));
            v.StageScroll=CrownChoiceUiEditor.Scroll("StageScroll",list.transform,0,0,352,536,out var content);
            var track=CrownUiEditor.Image("ScrollTrack",list.transform,178,0,8,536,new Color(.04f,.07f,.10f));track.raycastTarget=true;
            var scrollbar=track.gameObject.AddComponent<Scrollbar>();var handle=CrownUiEditor.Image("Handle",track.transform,0,0,8,80,new Color(.74f,.59f,.31f));
            handle.raycastTarget=true;handle.rectTransform.sizeDelta=Vector2.zero;
            scrollbar.handleRect=handle.rectTransform;scrollbar.targetGraphic=handle;scrollbar.direction=Scrollbar.Direction.BottomToTop;
            v.StageScroll.verticalScrollbar=scrollbar;v.StageScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
            v.Stages=content.gameObject.AddComponent<UiList>();v.Stages.ArragementType=UiList.EArrangement.Manual;
            v.Empty=CrownUiEditor.Text("Empty",list.transform,"CROWN_MENU_Empty",0,0,298,140,23);
            Label("FixedRouteHelp",panel.transform,"CROWN_MENU_FixedRouteHelp",-488,-325,342,80,19);
            var fields=CrownUiEditor.Rect("StageFields",panel.transform,200,22,900,590);v.StageFields=fields.gameObject;
            Label("NameCaption",fields,"CROWN_MENU_Name",-246,270,340,32);
            v.StageName=Input("Name",fields,-246,226,370,48);
            Label("DescriptionCaption",fields,"CROWN_MENU_Description",-246,180,370,32);
            v.Description=Input("Description",fields,-246,100,370,110,true);
            Label("FoodCaption",fields,"CROWN_MENU_FoodCost",-346,18,170,30);
            Label("GoldCaption",fields,"CROWN_MENU_GoldCost",-146,18,170,30);
            v.Food=Input("Food",fields,-346,-22,170,44);v.Gold=Input("Gold",fields,-146,-22,170,44);
            Label("MutexCaption",fields,"CROWN_MENU_FixedMutex",-246,-70,370,32);
            v.Mutex=Input("Mutex",fields,-246,-112,370,44);
            Label("MutexHelp",fields,"CROWN_MENU_MutexHelp",-246,-166,370,54,18);
            v.Model=CrownUiEditor.Image("Model",fields,213,162,298,220,Color.white);v.Model.preserveAspect=true;
            v.VisualName=Label("VisualName",fields,"",213,28,354,46,24);v.VisualName.alignment=TextAlignmentOptions.Center;
            v.Links=Label("Links",fields,"",213,-86,374,60,18);
            v.Effects=Label("Effects",fields,"",213,-142,374,36,18);
            v.EditEffects=CrownUiEditor.Button("EditEffects",fields,"CROWN_EFFECT_Edit",213,-187,354);
            ((RectTransform)v.EditEffects.transform).sizeDelta=new Vector2(354,44);
            v.DeleteStage=CrownUiEditor.Button("DeleteStage",fields,"CROWN_MENU_CloseNode",213,-236,354);
            v.SimulationScroll=CrownChoiceUiEditor.Scroll("SimulationScroll",panel.transform,38,-326,654,106,out var simulation);
            v.SimulationScroll.viewport.offsetMax=new Vector2(-14,0);
            var simulationTrack=CrownUiEditor.Image("ScrollTrack",v.SimulationScroll.transform,322,0,8,106,new Color(.54f,.48f,.37f,.22f));simulationTrack.raycastTarget=true;
            var simulationBar=simulationTrack.gameObject.AddComponent<Scrollbar>();
            var simulationHandle=CrownUiEditor.Image("Handle",simulationTrack.transform,0,0,0,0,new Color(.40f,.38f,.32f));simulationHandle.raycastTarget=true;
            simulationBar.handleRect=simulationHandle.rectTransform;simulationBar.targetGraphic=simulationHandle;simulationBar.direction=Scrollbar.Direction.BottomToTop;
            v.SimulationScroll.verticalScrollbar=simulationBar;v.SimulationScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            v.Simulation=Label("Simulation",simulation,"",0,-53,630,106,18);
            v.Simulation.alignment=TextAlignmentOptions.TopLeft;v.Simulation.rectTransform.anchorMin=v.Simulation.rectTransform.anchorMax=new Vector2(.5f,1);
            v.Simulate=Button("Simulate","CROWN_MENU_Simulate",panel.transform,536,-292,220);v.ResetSimulation=Button("ResetSimulation","CROWN_MENU_ResetSimulation",panel.transform,536,-354,220);
            v.Problem=Label("Problem",panel.transform,"",-196,-403,914,58,19);
            v.Back=Button("Back","CROWN_MENU_Back",panel.transform,357,-423,176);v.Apply=Button("Apply","CROWN_MENU_Apply",panel.transform,555,-423,176);
            CrownUiEditor.Save(v,"CrownSettlementMenu");
        }
        private static Button Button(string key,string locKey,Transform parent,float x,float y,float w)
            =>CrownUiEditor.Button(key,parent,locKey,x,y,w);
        private static TextMeshProUGUI Label(string name,Transform parent,string text,float x,float y,float w,float h,int size=22)
        {var label=CrownUiEditor.Text(name,parent,text,x,y,w,h,size);label.color=Print;label.richText=false;return label;}
        private static TMP_InputField Input(string name,Transform parent,float x,float y,float w,float h,bool multiline=false)
        {
            var image=CrownUiEditor.Image(name,parent,x,y,w,h,new Color(.96f,.91f,.80f));image.raycastTarget=true;
            var outline=image.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.39f,.30f,.17f,.6f);outline.effectDistance=new Vector2(1,-1);
            var input=image.gameObject.AddComponent<TMP_InputField>();input.targetGraphic=image;
            var area=CrownUiEditor.Rect("TextArea",image.transform,0,0,w-20,h-12);area.gameObject.AddComponent<RectMask2D>();
            var text=CrownUiEditor.Text("Text",area,"",0,0,w-20,h-12,22);text.font=CrownUiEditor.Font();text.color=Print;text.richText=false;
            text.enableAutoSizing=false;text.alignment=multiline?TextAlignmentOptions.TopLeft:TextAlignmentOptions.MidlineLeft;
            input.textViewport=area;input.textComponent=text;input.richText=false;
            input.lineType=multiline?TMP_InputField.LineType.MultiLineNewline:TMP_InputField.LineType.SingleLine;
            input.characterLimit=multiline?1000:160;return input;
        }
    }
}
