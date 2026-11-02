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
    public static class CrownSettlementEffectsUiBuilder
    {
        private static readonly Color Print=new(.17f,.14f,.10f);
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();var temp=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try{SceneManager.SetActiveScene(temp);BuildContents();}
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(temp,true);}
        }
        private static void BuildContents()
        {
            var root=CrownUiEditor.Rect("CrownSettlementEffects",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownSettlementEffectsView>();v.DefaultShow=false;
            var shade=CrownUiEditor.Image("Shade",root,0,0,1920,1080,Color.clear);shade.raycastTarget=true;
            var panel=CrownEditorSkin.Surface("Panel",root,0,-35,980,970,false);panel.raycastTarget=true;v.Panel=panel.rectTransform;
            CrownEditorSkin.Surface("Header",panel.transform,0,439,974,86,true);
            v.Title=CrownUiEditor.Text("Title",panel.transform,"",-57,439,786,64,30);v.Title.richText=false;v.Title.color=new Color(1,.83f,.40f);v.Title.fontStyle=FontStyles.Bold;
            v.Model=CrownUiEditor.Image("Model",panel.transform,420,441,108,88,Color.white);v.Model.preserveAspect=true;
            Label("EffectsCaption",panel.transform,"CROWN_EFFECT_Effects",-326,365,262,34,24);
            var list=CrownEditorSkin.Surface("EffectList",panel.transform,-326,220,284,246,false);
            v.EffectScroll=Scroll("EffectScroll",list.transform,0,0,270,224,out var content);
            v.Effects=content.gameObject.AddComponent<UiList>();v.Effects.ArragementType=UiList.EArrangement.Manual;
            v.Empty=Label("Empty",list.transform,"CROWN_EFFECT_Empty",0,0,238,170,23);
            v.Add=Button("Add","CROWN_EFFECT_Add",panel.transform,-407,58,106);v.Copy=Button("Copy","CROWN_EFFECT_Copy",panel.transform,-292,58,106);v.Delete=Button("Delete","CROWN_EFFECT_Delete",panel.transform,-177,58,106);
            foreach(var button in new[]{v.Add,v.Copy,v.Delete})((RectTransform)button.transform).sizeDelta=new Vector2(106,44);
            var fields=CrownUiEditor.Rect("Fields",panel.transform,0,0,980,970);v.Fields=fields.gameObject;
            Label("KindCaption",fields,"CROWN_EFFECT_Kind",-8,365,270,34);
            v.Kind=Choice("Kind",fields,-8,314,270);
            Label("PropertyCaption",fields,"CROWN_EFFECT_Property",298,365,270,34);
            v.Property=Choice("Property",fields,298,314,270);
            Label("OperationCaption",fields,"CROWN_EFFECT_Operation",-8,248,270,34);
            v.Operation=Choice("Operation",fields,-8,197,270);
            Label("AmountCaption",fields,"CROWN_EFFECT_Amount",298,248,270,34);
            v.Amount=Input("Amount",fields,298,197,270,54);
            v.AmountHelp=Label("AmountHelp",fields,"",146,112,578,92,19);
            var filters=CrownUiEditor.Rect("Filters",fields,-237,-174,440,370);v.Filters=filters.gameObject;
            CrownEditorSkin.Surface("FilterPaper",filters,0,0,440,370,false);
            CrownEditorSkin.Surface("FilterHeader",filters,0,181,440,48,true);
            v.TargetCaption=CrownUiEditor.Text("TargetCaption",filters,"CROWN_EFFECT_Target",-63,181,278,38,24);v.TargetCaption.color=new Color(1,.83f,.40f);
            v.ResetFilter=Button("ResetFilter","CROWN_EFFECT_ResetFilter",filters,151,181,122);((RectTransform)v.ResetFilter.transform).sizeDelta=new Vector2(122,36);
            v.FilterMode=Choice("FilterMode",filters,0,120,402);
            v.TagScroll=Scroll("TagScroll",filters,0,-32,400,246,out var tags);
            v.Tags=tags.gameObject.AddComponent<UiList>();v.Tags.ArragementType=UiList.EArrangement.Manual;
            var preview=CrownEditorSkin.Surface("PreviewPaper",fields,237,-174,440,370,false);
            CrownEditorSkin.Surface("PreviewHeader",preview.transform,0,181,440,48,true);
            var heading=CrownUiEditor.Text("SummaryCaption",preview.transform,"CROWN_EFFECT_Summary",0,181,402,38,24);heading.color=new Color(1,.83f,.40f);
            Label("DescriptionCaption",preview.transform,"CROWN_EFFECT_Description",0,124,394,32,18);
            v.DescriptionScroll=Scroll("DescriptionScroll",preview.transform,0,56,400,96,out var description);
            v.Description=Label("Description",description,"",0,-48,370,96,22);v.Description.fontStyle=FontStyles.Bold;v.Description.alignment=TextAlignmentOptions.TopLeft;
            v.Description.rectTransform.anchorMin=v.Description.rectTransform.anchorMax=new Vector2(.5f,1);
            CrownUiEditor.Image("Divider",preview.transform,0,-4,394,1,new Color(.55f,.43f,.27f,.5f));
            v.SummaryScroll=Scroll("SummaryScroll",preview.transform,0,-91,400,158,out var summary);
            v.Summary=Label("Summary",summary,"",0,-79,370,158,19);v.Summary.alignment=TextAlignmentOptions.TopLeft;
            v.Summary.rectTransform.anchorMin=v.Summary.rectTransform.anchorMax=new Vector2(.5f,1);
            v.Problem=Label("Problem",panel.transform,"",0,-396,916,66,18);
            v.Back=Button("Back","CROWN_EFFECT_Back",panel.transform,100,-452,212);v.Apply=Button("Apply","CROWN_EFFECT_Apply",panel.transform,346,-452,228);
            ((RectTransform)v.Back.transform).sizeDelta=new Vector2(212,54);((RectTransform)v.Apply.transform).sizeDelta=new Vector2(228,54);
            BuildPopup(v,root);
            CrownUiEditor.Save(v,"CrownSettlementEffects");
        }
        private static void BuildPopup(CrownSettlementEffectsView v,RectTransform root)
        {
            var overlay=CrownUiEditor.Rect("ChoicePopup",root,0,0,1920,1080);Stretch(overlay,0,0,0,0);
            v.Popup=overlay.gameObject.AddComponent<UiChoicePopup>();v.Popup.Overlay=overlay.gameObject;v.Popup.Bounds=overlay;
            v.Popup.MinimumWidth=460;v.Popup.MaximumHeight=540;
            var shade=CrownUiEditor.Image("Dismiss",overlay,0,0,1920,1080,Color.clear);Stretch(shade.rectTransform,0,0,0,0);shade.raycastTarget=true;
            v.Popup.Dismiss=shade.gameObject.AddComponent<Button>();v.Popup.Dismiss.targetGraphic=shade;v.Popup.Dismiss.transition=Selectable.Transition.None;
            var panel=CrownEditorSkin.Surface("Panel",overlay,0,0,460,540,true);panel.raycastTarget=true;panel.pixelsPerUnitMultiplier=24;v.Popup.Panel=panel.rectTransform;
            v.Popup.Scroll=CrownChoiceUiEditor.Scroll("Scroll",panel.transform,0,0,436,524,out var content);
            Stretch((RectTransform)v.Popup.Scroll.transform,12,8,12,8);
            v.Popup.Options=content.gameObject.AddComponent<UiList>();v.Popup.Options.ArragementType=UiList.EArrangement.Manual;
            overlay.gameObject.SetActive(false);
        }
        private static void Stretch(RectTransform rect,float left,float bottom,float right,float top)
        {rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(left,bottom);rect.offsetMax=new Vector2(-right,-top);}
        private static ScrollRect Scroll(string name,Transform parent,float x,float y,float width,float height,out RectTransform content)
        {
            var scroll=CrownChoiceUiEditor.Scroll(name,parent,x,y,width,height,out content);
            scroll.viewport.offsetMax=new Vector2(-14,0);
            var track=CrownUiEditor.Image("ScrollTrack",scroll.transform,width*.5f-5,0,8,height,new Color(.54f,.48f,.37f,.22f));track.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();var handle=CrownUiEditor.Image("Handle",track.transform,0,0,0,0,new Color(.40f,.38f,.32f));handle.raycastTarget=true;
            bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }
        private static UiChoiceButton Choice(string name,Transform parent,float x,float y,float w)
        {
            var button=CrownChoiceUiEditor.Choice(name,parent,x,y,w);CrownEditorSkin.StyleChoice(button);return button;
        }
        private static TextMeshProUGUI Label(string name,Transform parent,string text,float x,float y,float w,float h,int size=22)
        {var label=CrownUiEditor.Text(name,parent,text,x,y,w,h,size);label.color=Print;label.richText=false;return label;}
        private static Button Button(string key,string locKey,Transform parent,float x,float y,float w)=>CrownEditorSkin.Button(key,parent,locKey,x,y,w);
        private static TMP_InputField Input(string name,Transform parent,float x,float y,float w,float h,bool multiline=false)
        {
            var image=CrownEditorSkin.Surface(name,parent,x,y,w,h,false);image.raycastTarget=true;
            var field=image.gameObject.AddComponent<TMP_InputField>();field.targetGraphic=image;
            var area=CrownUiEditor.Rect("TextArea",image.transform,0,0,w-20,h-12);area.gameObject.AddComponent<RectMask2D>();
            var text=Label("Text",area,"",0,0,w-20,h-12,22);text.font=CrownUiEditor.Font();text.enableAutoSizing=false;
            text.alignment=multiline?TextAlignmentOptions.TopLeft:TextAlignmentOptions.MidlineLeft;
            field.textViewport=area;field.textComponent=text;field.richText=false;field.characterLimit=multiline?1000:80;
            field.lineType=multiline?TMP_InputField.LineType.MultiLineNewline:TMP_InputField.LineType.SingleLine;return field;
        }
    }
}
