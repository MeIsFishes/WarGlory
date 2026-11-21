using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownTechnologyUiBuilder
    {
        public static void Build()
        {
            const float tierHeaderFromTop=44;
            const float buildingColumnX=-608;
            const int buildingLabelSize=30;
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownTechnology",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownTechnologyView>();v.DefaultShow=false;
            v.SlideClip=CrownUiEditor.Rect("SlideClip",root,12,-60,1390,850);
            v.SlideClip.anchorMin=v.SlideClip.anchorMax=v.SlideClip.pivot=new Vector2(0,1);
            v.SlideClip.gameObject.AddComponent<RectMask2D>();
            var panel=CrownUiEditor.Image("Panel",v.SlideClip,695,-425,1390,850,Color.white,true);
            panel.rectTransform.anchorMin=panel.rectTransform.anchorMax=new Vector2(0,1);
            panel.pixelsPerUnitMultiplier=12;panel.raycastTarget=true;v.Panel=panel.rectTransform;
            var paper=CrownUiEditor.Image("Paper",v.Panel,0,0,1378,838,Color.white,true);
            v.Paper=paper.rectTransform;
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            v.Paper.anchorMin=Vector2.zero;v.Paper.anchorMax=Vector2.one;
            v.Paper.offsetMin=Vector2.one*6;v.Paper.offsetMax=-Vector2.one*6;
            var title=CrownUiEditor.Text("Title",v.Paper,"CROWN_TEXT_0787",0,0,138,54,buildingLabelSize);
            title.color=CrownUiColors.Ink;title.alignment=TextAlignmentOptions.Center;
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=new Vector2(.5f,1);
            title.rectTransform.anchoredPosition=new Vector2(buildingColumnX,-18-tierHeaderFromTop);
            var viewport=CrownUiEditor.Rect("Viewport",v.Paper,0,0,1366,802);
            viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;
            viewport.offsetMin=new Vector2(6,18);viewport.offsetMax=new Vector2(-6,-18);
            viewport.gameObject.AddComponent<RectMask2D>().softness=new Vector2Int(0,16);
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            v.Content=CrownUiEditor.Rect("Content",viewport,0,0,1390,826);
            v.Content.anchorMin=v.Content.anchorMax=v.Content.pivot=new Vector2(.5f,1);v.Content.anchoredPosition=Vector2.zero;
            v.Scroll=viewport.gameObject.AddComponent<ScrollRect>();v.Scroll.viewport=viewport;v.Scroll.content=v.Content;
            v.Scroll.horizontal=false;v.Scroll.movementType=ScrollRect.MovementType.Clamped;v.Scroll.scrollSensitivity=200;
            var track=CrownUiEditor.Image("Scrollbar",viewport,673,0,8,810,new Color(.8f,.7f,.5f,.15f));track.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",track.transform,0,0,8,32,Color.white);handle.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=Scrollbar.Direction.BottomToTop;
            v.Scroll.verticalScrollbar=bar;v.Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            v.TierLabels=new TextMeshProUGUI[3];v.TierPanels=new Image[3];v.TierHeaders=new Image[3];
            v.ColumnLines=new RectTransform[3];v.RowLines=new RectTransform[3];
            for(int i=0;i<3;i++)
            {
                float x=-335+i*400;
                float y=413-tierHeaderFromTop;
                v.TierHeaders[i]=CrownUiEditor.Image("TierHeader"+(i+1),v.Content,x,y,394,54,new Color(.035f,.105f,.19f));
                v.TierLabels[i]=CrownUiEditor.Text("Tier"+(i+1),v.Content,new[]{"CROWN_TEXT_0958","CROWN_TEXT_0959","CROWN_TEXT_0960"}[i],x,y,390,54,30);
                v.TierLabels[i].alignment=TextAlignmentOptions.Center;
                v.ColumnLines[i]=CrownUiEditor.Image("ColumnLine"+i,v.Content,x-200,-41,1,744,new Color(.42f,.32f,.18f,.38f)).rectTransform;
            }
            v.BuildingLabels=new TextMeshProUGUI[4];
            float[] tops={118,354,590,770,950};
            for(int i=0;i<4;i++)
            {
                float y=425-(tops[i]+tops[i+1])*.5f;
                v.BuildingLabels[i]=CrownUiEditor.Text("Building"+i,v.Content,new[]{"CROWN_TEXT_0779","CROWN_TEXT_0780","CROWN_TEXT_0781","CROWN_TEXT_0782"}[i],buildingColumnX,y,138,tops[i+1]-tops[i],buildingLabelSize);
                v.BuildingLabels[i].color=CrownUiEditor.Ink;v.BuildingLabels[i].alignment=TextAlignmentOptions.Center;
                if(i>0)v.RowLines[i-1]=CrownUiEditor.Image("RowLine"+i,v.Content,0,425-tops[i],1336,3,new Color(.42f,.32f,.18f,.6f)).rectTransform;
            }
            var connections=CrownUiEditor.Rect("Connections",v.Content,0,0,1390,826);
            v.Connections=connections.gameObject.AddComponent<UiList>();v.Connections.ArragementType=UiList.EArrangement.Manual;
            var content=CrownUiEditor.Rect("Technologies",v.Content,0,0,1390,826);
            v.Technologies=content.gameObject.AddComponent<UiList>();v.Technologies.ArragementType=UiList.EArrangement.Manual;
            // Overlays cover cards too, but stop inside the parchment and never intercept hover.
            for(int i=0;i<3;i++)
            {
                float left=i==0?-683:-535+i*400;
                float right=i==2?683:-135+i*400;
                v.TierPanels[i]=CrownUiEditor.Image("TierMask"+(i+1),v.Content,(left+right)*.5f,0,right-left,826,Color.clear);
            }
            foreach(Transform child in v.Content)if(child is RectTransform rect)
            {rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.anchoredPosition-=Vector2.up*413;}
            title.transform.SetAsLastSibling();
            CrownUiEditor.Save(v,"CrownTechnology");
        }
    }
}
