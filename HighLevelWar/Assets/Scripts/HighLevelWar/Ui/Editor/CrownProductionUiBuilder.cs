using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
namespace HighLevelWar
{
    public static class CrownProductionUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownProduction",null,0,0,1920,1080);var v=root.gameObject.AddComponent<CrownProductionView>();v.DefaultShow=false;
            var panel=CrownUiEditor.Image("Panel",root,352,-40,1168,952,Color.white,true);panel.raycastTarget=true;
            v.Panel=panel.rectTransform;
            v.BuildingPortrait=CrownUiEditor.Image("BuildingPortrait",panel.transform,-510,418,96,88,Color.white);v.BuildingPortrait.preserveAspect=true;
            v.BuildingPortrait.material=CrownVillageUiBuilder.SurfaceMaterial();
            v.MatteBuildingSurface=CrownVillageUiBuilder.SurfaceMaterial(true);
            v.Title=CrownUiEditor.Text("Title",panel.transform,"CROWN_TEXT_0880",40,424,930,72,36);v.Title.fontStyle=FontStyles.Bold;
            var viewport=CrownUiEditor.Rect("ListViewport",panel.transform,-365,-20,390,744);viewport.gameObject.AddComponent<RectMask2D>();
            var rosterTarget=viewport.gameObject.AddComponent<Image>();rosterTarget.color=Color.clear;rosterTarget.raycastTarget=true;
            var list=CrownUiEditor.Rect("UnitList",viewport,0,0,390,744);list.anchorMin=list.anchorMax=list.pivot=new Vector2(.5f,1);list.anchoredPosition=Vector2.zero;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=list;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            v.RosterScroll=scroll;
            scroll.scrollSensitivity=200;
            var rosterTrack=CrownUiEditor.Image("RosterScrollbar",viewport,190,0,8,0,new Color(.8f,.7f,.5f,.15f));
            rosterTrack.rectTransform.anchorMin=new Vector2(.5f,0);rosterTrack.rectTransform.anchorMax=new Vector2(.5f,1);
            rosterTrack.rectTransform.sizeDelta=new Vector2(8,-16);rosterTrack.raycastTarget=true;
            var rosterHandle=CrownUiEditor.Image("Handle",rosterTrack.transform,0,0,8,32,new Color(.8f,.7f,.5f,.8f));rosterHandle.raycastTarget=true;
            var rosterBar=rosterTrack.gameObject.AddComponent<Scrollbar>();rosterBar.handleRect=rosterHandle.rectTransform;rosterBar.targetGraphic=rosterHandle;rosterBar.direction=Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar=rosterBar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            v.Units=list.gameObject.AddComponent<UiList>();v.Units.ArragementType=UiList.EArrangement.Manual;
            v.TierLabels=new TextMeshProUGUI[3];
            for(int tier=1;tier<=3;tier++)
            {
                var heading=CrownUiEditor.Text("Tier"+tier,list,"",0,-16-(tier-1)*272,370,38,24);
                heading.rectTransform.anchorMin=heading.rectTransform.anchorMax=new Vector2(.5f,1);
                v.TierLabels[tier-1]=heading;
            }
            var paper=CrownUiEditor.Image("DetailPaper",panel.transform,204,-52,740,808,Color.white,true);
            v.DetailPaper=paper.rectTransform;
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;paper.raycastTarget=true;
            var body=CrownUiEditor.Rect("DetailViewport",paper.transform,0,86,720,612);body.gameObject.AddComponent<RectMask2D>();
            var scrollTarget=body.gameObject.AddComponent<Image>();scrollTarget.color=Color.clear;scrollTarget.raycastTarget=true;
            v.DetailContent=CrownUiEditor.Rect("DetailContent",body,0,0,720,650);v.DetailContent.anchorMin=v.DetailContent.anchorMax=v.DetailContent.pivot=new Vector2(.5f,1);v.DetailContent.anchoredPosition=Vector2.zero;
            v.DetailScroll=body.gameObject.AddComponent<ScrollRect>();v.DetailScroll.viewport=body;v.DetailScroll.content=v.DetailContent;v.DetailScroll.horizontal=false;v.DetailScroll.movementType=ScrollRect.MovementType.Clamped;
            v.DetailScroll.scrollSensitivity=5;
            // Use the ScrollRect's own auto-hide and handle size to make extra details discoverable.
            var detailTrack=CrownUiEditor.Image("DetailScrollbar",body,350,0,10,0,new Color(.32f,.24f,.14f,.18f));
            var trackRect=detailTrack.rectTransform;trackRect.anchorMin=new Vector2(.5f,0);trackRect.anchorMax=new Vector2(.5f,1);
            trackRect.sizeDelta=new Vector2(10,-48);trackRect.anchoredPosition=new Vector2(350,0);detailTrack.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",trackRect,0,0,8,32,new Color(.47f,.35f,.19f,.7f));handle.raycastTarget=true;
            var detailBar=detailTrack.gameObject.AddComponent<Scrollbar>();detailBar.handleRect=handle.rectTransform;detailBar.targetGraphic=handle;detailBar.direction=Scrollbar.Direction.BottomToTop;
            v.DetailScroll.verticalScrollbar=detailBar;v.DetailScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;

            v.UnitName=BodyText("UnitName",v.DetailContent,130,-28,360,56,36);v.UnitName.fontStyle=FontStyles.Bold;
            v.Metadata=BodyText("Metadata",v.DetailContent,130,-76,360,40,22);
            var portraitBackdrop=CrownUiEditor.Image("PortraitBackdrop",v.DetailContent,-215,-198,264,330,Color.white);
            v.PortraitBackdrop=portraitBackdrop;
            portraitBackdrop.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_UnitPortraitBackdrop.png");
            ((RectTransform)portraitBackdrop.transform).anchorMin=((RectTransform)portraitBackdrop.transform).anchorMax=new Vector2(.5f,1);
            portraitBackdrop.gameObject.AddComponent<RectMask2D>();
            v.Portrait=CrownUiEditor.Image("Portrait",portraitBackdrop.transform,0,0,264,330,Color.white);v.Portrait.preserveAspect=true;
            var attributeAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ProductionAttributeIcons.png");
            if(attributeAtlas==null)throw new System.InvalidOperationException("Missing Crown production attribute icons");
            v.AttributeValues=new TextMeshProUGUI[8];v.AttributeLabels=new TextMeshProUGUI[8];v.AttributeIcons=new RawImage[8];v.CostIcons=new RawImage[4];
            v.AttributeHover=new BbxCommon.Ui.UiEventListener[8];
            var attributeNames=new[]{"CROWN_TEXT_0854","CROWN_TEXT_0855","CROWN_TEXT_0904","CROWN_TEXT_0080","CROWN_TEXT_0081","CROWN_TEXT_0905","CROWN_TEXT_0857","CROWN_TEXT_0858"};
            for(int i=0;i<8;i++)
            {
                float y=-124-i*34;
                var icon=CrownUiEditor.Rect("AttributeIcon"+i,v.DetailContent,-36,y,36,36).gameObject.AddComponent<RawImage>();
                icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(.5f,1);v.AttributeIcons[i]=icon;icon.texture=attributeAtlas;icon.uvRect=new Rect((i%4)/4f,i<4?.5f:0,.25f,.5f);icon.raycastTarget=false;
                v.AttributeLabels[i]=BodyText("AttributeLabel"+i,v.DetailContent,70,y,146,34,22);v.AttributeLabels[i].text=attributeNames[i];
                v.AttributeValues[i]=BodyText("AttributeValue"+i,v.DetailContent,240,y,144,36,24);
                v.AttributeValues[i].raycastTarget=false;v.AttributeLabels[i].raycastTarget=true;
                v.AttributeHover[i]=v.AttributeLabels[i].gameObject.AddComponent<BbxCommon.Ui.UiEventListener>();
            }
            v.AttributeIcons[7].gameObject.SetActive(false);
            v.AttributeLabels[7].rectTransform.anchoredPosition=new Vector2(-250,-392);
            v.AttributeLabels[7].rectTransform.sizeDelta=new Vector2(180,34);
            v.AttributeLabels[7].alignment=TextAlignmentOptions.MidlineLeft;
            v.AttributeValues[7].rectTransform.anchoredPosition=new Vector2(0,-436);
            v.AttributeValues[7].rectTransform.sizeDelta=new Vector2(680,36);
            v.AttributeValues[7].alignment=TextAlignmentOptions.TopLeft;
            v.CostFrame=CrownUiEditor.Rect("CostFrame",v.DetailContent,0,-526,680,144);
            v.CostFrame.anchorMin=v.CostFrame.anchorMax=new Vector2(.5f,1);
            var ruleColor=new Color(.47f,.35f,.19f,.45f);
            CrownUiEditor.Image("Top",v.CostFrame,0,72,680,1,ruleColor);
            CrownUiEditor.Image("Bottom",v.CostFrame,0,-72,680,1,ruleColor);
            CrownUiEditor.Image("Left",v.CostFrame,-340,0,1,144,ruleColor);
            CrownUiEditor.Image("Right",v.CostFrame,340,0,1,144,ruleColor);
            CrownUiEditor.Image("Middle",v.CostFrame,0,0,656,1,ruleColor);
            v.Cost=BodyText("Cost",v.DetailContent,-230,-498,190,38,24);v.Cost.text="CROWN_TEXT_0906";
            v.Supply=BodyText("Supply",v.DetailContent,-230,-554,190,38,24);v.Supply.text="CROWN_SUPPLY";
            v.ResourceAmounts=new TextMeshProUGUI[4];
            var resourceAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
            if(resourceAtlas==null)throw new System.InvalidOperationException("Missing Crown resource icons");
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-76:146,y=-498-(i/2)*56;
                var icon=CrownUiEditor.Rect("ResourceIcon"+i,v.DetailContent,x,y,40,40).gameObject.AddComponent<RawImage>();
                icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(.5f,1);v.CostIcons[i]=icon;icon.texture=i==2?AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_SupplyIcon.png"):resourceAtlas;icon.uvRect=i==2?new Rect(0,0,1,1):new Rect(i/3f,0,1/3f,1);if(i==2)icon.rectTransform.sizeDelta=new Vector2(40,40f*icon.texture.height/icon.texture.width);icon.raycastTarget=false;
                if(i==3){icon.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_TributeIcon.png");icon.uvRect=new Rect(0,0,1,1);}
                v.ResourceAmounts[i]=BodyText("ResourceAmount"+i,v.DetailContent,x+100,y,150,40,26);
            }
            v.Description=BodyText("Description",v.DetailContent,0,-612,680,80,20);v.Description.rectTransform.pivot=new Vector2(.5f,1);v.Description.alignment=TextAlignmentOptions.TopLeft;
            v.Reasons=CrownUiEditor.Text("Reasons",panel.transform,"",-106,68,120,88,18);
            v.Reasons.rectTransform.anchorMin=v.Reasons.rectTransform.anchorMax=new Vector2(.5f,0);
            v.Reasons.rectTransform.pivot=new Vector2(.5f,.5f);v.Reasons.alignment=TextAlignmentOptions.MidlineRight;v.Reasons.color=new Color(1,.3f,.3f);
            v.Reasons.enableAutoSizing=true;v.Reasons.fontSizeMin=12;v.Reasons.fontSizeMax=18;
            v.DetailContent.sizeDelta=new Vector2(720,800);
            v.Start=CrownUiEditor.Button("Start",panel.transform,"CROWN_TEXT_0909",104,68,280);
            v.Back=CrownUiEditor.Button("Back",panel.transform,"CROWN_TEXT_0874",410,68,280);
            v.CancelOrder=CrownUiEditor.Button("CancelOrder",panel.transform,"CROWN_TEXT_0149",104,68,280);
            foreach(var button in new[]{v.Start})
            {
                var graphic=(Image)button.targetGraphic;graphic.sprite=paper.sprite;graphic.color=new Color(1,.83f,.48f);
                button.GetComponentInChildren<TextMeshProUGUI>().color=CrownUiEditor.Ink;
            }
            foreach(var button in new[]{v.Start,v.Back,v.CancelOrder})
            {
                var graphic=(Image)button.targetGraphic;graphic.pixelsPerUnitMultiplier=button==v.Start?12:8;
                var rect=(RectTransform)button.transform;rect.sizeDelta=new Vector2(rect.sizeDelta.x,88);
                var label=button.GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize=button==v.Start?32:28;label.fontStyle=FontStyles.Bold;
                label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
                label.rectTransform.sizeDelta=new Vector2(-24,-16);label.rectTransform.anchoredPosition=Vector2.zero;
            }
            foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>())text.font=CrownUiEditor.SerifFont();
            foreach(var header in new RectTransform[]{v.BuildingPortrait.rectTransform,v.Title.rectTransform})
            {header.anchorMin=header.anchorMax=new Vector2(.5f,1);header.anchoredPosition-=new Vector2(0,476);}
            StretchHeight(viewport,124,24);StretchHeight(paper.rectTransform,124,124);StretchHeight(body,16,16);
            foreach(var button in new[]{v.Start,v.Back,v.CancelOrder})
            {
                var rect=(RectTransform)button.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);
                rect.sizeDelta=new Vector2(280,72);rect.anchoredPosition=new Vector2(button==v.Back?410:104,68);
            }
            v.CancelOrder.gameObject.SetActive(false);
            CrownUiEditor.Save(v,"CrownProduction");
        }
        private static void StretchHeight(RectTransform rect,float top,float bottom)
        {rect.anchorMin=new Vector2(.5f,0);rect.anchorMax=new Vector2(.5f,1);rect.sizeDelta=new Vector2(rect.sizeDelta.x,-top-bottom);rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,(bottom-top)*.5f);}
        private static TextMeshProUGUI BodyText(string name,Transform parent,float x,float y,float width,float height,int size)
        {
            var text=CrownUiEditor.Text(name,parent,"",x,y,width,height,size);text.color=CrownUiEditor.Ink;
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.5f,1);return text;
        }
    }
}
