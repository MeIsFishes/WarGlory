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
            var panel=CrownUiEditor.Image("Panel",root,302,-40,1268,952,Color.white,true);panel.raycastTarget=true;
            v.Panel=panel.rectTransform;
            v.BuildingPortrait=CrownUiEditor.Image("BuildingPortrait",panel.transform,-560,418,96,88,Color.white);v.BuildingPortrait.preserveAspect=true;
            v.BuildingPortrait.material=CrownVillageUiBuilder.SurfaceMaterial();
            v.MatteBuildingSurface=CrownVillageUiBuilder.SurfaceMaterial(true);
            v.Title=CrownUiEditor.Text("Title",panel.transform,"CROWN_TEXT_0880",40,424,930,72,36);v.Title.fontStyle=FontStyles.Bold;
            var viewport=CrownUiEditor.Rect("ListViewport",panel.transform,-415,-20,390,744);viewport.gameObject.AddComponent<RectMask2D>();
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
            var paper=CrownUiEditor.Image("DetailPaper",panel.transform,204,-52,840,808,Color.white,true);
            CrownRecruitDetailUiParts.BuildBody(v,paper);
            v.Reasons=CrownUiEditor.Text("Reasons",panel.transform,"",-34,68,334,92,18);
            v.Reasons.rectTransform.anchorMin=v.Reasons.rectTransform.anchorMax=new Vector2(.5f,0);
            v.Reasons.rectTransform.pivot=new Vector2(.5f,.5f);v.Reasons.alignment=TextAlignmentOptions.MidlineRight;v.Reasons.color=new Color(1,.3f,.3f);
            v.Reasons.enableAutoSizing=true;v.Reasons.fontSizeMin=12;v.Reasons.fontSizeMax=18;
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
            CrownRecruitDetailUiParts.StretchHeight(viewport,124,24);
            CrownRecruitDetailUiParts.StretchHeight(paper.rectTransform,124,124);
            foreach(var button in new[]{v.Start,v.Back,v.CancelOrder})
            {
                var rect=(RectTransform)button.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);
                rect.sizeDelta=new Vector2(216,72);rect.anchoredPosition=new Vector2(button==v.Back?492:256,68);
            }
            v.CancelOrder.gameObject.SetActive(false);
            CrownUiEditor.Save(v,"CrownProduction");
        }
    }

    internal static class CrownRecruitDetailUiParts
    {
        internal static void BuildBody(CrownRecruitDetailView v,Image paper)
        {
            v.DetailPaper=paper.rectTransform;
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;paper.raycastTarget=true;
            var body=CrownUiEditor.Rect("DetailViewport",paper.transform,0,86,820,612);body.gameObject.AddComponent<RectMask2D>();
            var scrollTarget=body.gameObject.AddComponent<Image>();scrollTarget.color=Color.clear;scrollTarget.raycastTarget=true;
            v.DetailContent=CrownUiEditor.Rect("DetailContent",body,0,0,820,650);v.DetailContent.anchorMin=v.DetailContent.anchorMax=v.DetailContent.pivot=new Vector2(.5f,1);v.DetailContent.anchoredPosition=Vector2.zero;
            v.DetailScroll=body.gameObject.AddComponent<ScrollRect>();v.DetailScroll.viewport=body;v.DetailScroll.content=v.DetailContent;v.DetailScroll.horizontal=false;v.DetailScroll.movementType=ScrollRect.MovementType.Clamped;
            v.DetailScroll.scrollSensitivity=64;
            // Use the ScrollRect's own auto-hide and handle size to make extra details discoverable.
            var detailTrack=CrownUiEditor.Image("DetailScrollbar",body,400,0,10,0,new Color(.32f,.24f,.14f,.18f));
            var trackRect=detailTrack.rectTransform;trackRect.anchorMin=new Vector2(.5f,0);trackRect.anchorMax=new Vector2(.5f,1);
            trackRect.sizeDelta=new Vector2(10,-48);trackRect.anchoredPosition=new Vector2(400,0);detailTrack.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",trackRect,0,0,8,32,new Color(.47f,.35f,.19f,.7f));handle.raycastTarget=true;
            var detailBar=detailTrack.gameObject.AddComponent<Scrollbar>();detailBar.handleRect=handle.rectTransform;detailBar.targetGraphic=handle;detailBar.direction=Scrollbar.Direction.BottomToTop;
            v.DetailScroll.verticalScrollbar=detailBar;v.DetailScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;

            var ruleColor=new Color(.47f,.35f,.19f,.45f);
            var border=CrownUiEditor.Image("PortraitBorder",v.DetailContent,-241,-180,302,344,new Color(.39f,.26f,.12f));
            border.rectTransform.anchorMin=border.rectTransform.anchorMax=new Vector2(.5f,1);
            v.PortraitBackdrop=CrownUiEditor.Image("PortraitBackdrop",border.transform,0,0,298,340,Color.white);
            v.PortraitBackdrop.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_UnitPortraitBackdrop.png");
            v.PortraitBackdrop.gameObject.AddComponent<RectMask2D>();
            v.Portrait=CrownUiEditor.Image("Portrait",v.PortraitBackdrop.transform,0,0,298,340,Color.white);
            v.Portrait.preserveAspect=true;
            v.FactionFlag=CrownUiEditor.Image("FactionFlag",v.PortraitBackdrop.transform,-123,137,50,66,Color.white);
            v.FactionFlag.preserveAspect=true;
            v.Summary=CrownUiEditor.Rect("Summary",v.DetailContent,164,-10,452,340);
            v.Summary.anchorMin=v.Summary.anchorMax=v.Summary.pivot=new Vector2(.5f,1);
            v.UnitName=BodyText("UnitName",v.Summary,-70,-30,312,60,32);
            v.UnitName.fontStyle=FontStyles.Bold;
            v.Metadata=BodyText("Metadata",v.Summary,156,-32,140,54,17);
            v.Metadata.alignment=TextAlignmentOptions.MidlineRight;
            v.Metadata.color=new Color(.43f,.31f,.17f);
            foreach(int y in new[]{-66,-275})
            {
                var rule=CrownUiEditor.Image("Rule"+y,v.Summary,0,y,452,1,ruleColor);
                rule.rectTransform.anchorMin=rule.rectTransform.anchorMax=new Vector2(.5f,1);
            }
            var attributeAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ProductionAttributeIcons.png");
            var droplet=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_SpDroplet.png");
            var names=new[]{"CROWN_TEXT_0854","CROWN_TEXT_0855","CROWN_TEXT_0904","CROWN_TEXT_0080","CROWN_TEXT_0081","CROWN_TEXT_0905","CROWN_TEXT_0857","CROWN_TEXT_0858","CROWN_PRODUCTION_SP"};
            v.AttributeValues=new TextMeshProUGUI[names.Length];v.AttributeLabels=new TextMeshProUGUI[names.Length];
            v.AttributeIcons=new RawImage[names.Length];v.AttributeHover=new UiEventListener[names.Length];
            int[] order={0,8,1,4,2,3,5,6,7};
            for(int slot=0;slot<order.Length;slot++)
            {
                int i=order[slot];
                bool tags=i==7;
                float x=tags?0:slot%2==0?-123:123,y=tags?-312:-101-(slot/2)*46;
                var cell=CrownUiEditor.Image("Attribute"+i,v.Summary,x,y,tags?452:206,tags?62:44,Color.clear);
                cell.rectTransform.anchorMin=cell.rectTransform.anchorMax=new Vector2(.5f,1);
                cell.raycastTarget=true;
                v.AttributeHover[i]=cell.gameObject.AddComponent<UiEventListener>();
                v.AttributeHover[i].ForwardScrollDrag=true;
                var icon=CrownUiEditor.Rect("Icon",cell.transform,-85,0,i==8?28:36,36).gameObject.AddComponent<RawImage>();
                v.AttributeIcons[i]=icon;
                icon.texture=i==8?droplet:attributeAtlas;
                if(i!=8)icon.uvRect=new Rect((i%4)/4f,i<4?.5f:0,.25f,.5f);
                icon.raycastTarget=false;
                icon.gameObject.SetActive(!tags);
                var label=v.AttributeLabels[i]=CrownUiEditor.Text("Label",cell.transform,names[i],tags?-197:-14,0,tags?58:98,40,20);
                var value=v.AttributeValues[i]=CrownUiEditor.Text("Value",cell.transform,"",tags?33:71,0,tags?386:64,tags?62:40,tags?20:23);
                label.color=value.color=CrownUiEditor.Ink;
                value.alignment=tags?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.MidlineRight;
                value.fontStyle=FontStyles.Bold;
                if(tags){value.fontStyle=FontStyles.Normal;value.enableAutoSizing=false;label.fontStyle=FontStyles.Bold;}
            }
            v.IntroductionRule=CrownUiEditor.Image("IntroductionRule",v.DetailContent,0,-368,780,1,ruleColor).rectTransform;
            v.IntroductionRule.anchorMin=v.IntroductionRule.anchorMax=new Vector2(.5f,1);
            v.Description=Paragraph("Description",v.DetailContent,384);
            v.RitualRules=Paragraph("RitualRules",v.DetailContent,580);
            var entries=CrownUiEditor.Rect("Entries",v.DetailContent,0,-440,780,180);
            entries.anchorMin=entries.anchorMax=entries.pivot=new Vector2(.5f,1);
            v.Entries=entries.gameObject.AddComponent<UiList>();
            v.Entries.ArragementType=UiList.EArrangement.Manual;
            v.SectionTitles=new TextMeshProUGUI[4];
            for(int i=0;i<4;i++)
            {
                var heading=BodyText("Section"+i,v.DetailContent,i==3?0:-337,-460-64*i,i==3?780:106,36,21);
                heading.fontStyle=FontStyles.Bold;
                heading.color=new Color(.39f,.26f,.12f);
                CrownUiEditor.Image("Rule",heading.transform,i==3?0:337,26,780,1,ruleColor);
                v.SectionTitles[i]=heading;
            }
            v.CostFrame=CrownUiEditor.Rect("CostFrame",paper.transform,0,47,780,62);
            v.CostFrame.anchorMin=v.CostFrame.anchorMax=new Vector2(.5f,0);
            CrownUiEditor.Image("Rule",v.CostFrame,0,31,780,1,ruleColor);
            v.ResourceAmounts=new TextMeshProUGUI[4];v.CostIcons=new RawImage[4];
            var resourceAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
            for(int i=0;i<4;i++)
            {
                var icon=CrownUiEditor.Rect("ResourceIcon"+i,v.CostFrame,-364+i*195,0,38,38).gameObject.AddComponent<RawImage>();
                icon.raycastTarget=false;
                v.CostIcons[i]=icon;
                if(i<2){icon.texture=resourceAtlas;icon.uvRect=new Rect(i/3f,0,1/3f,1);}
                else
                {
                    string key=i==2?"Crown_SupplyIcon":"Crown_TributeIcon";
                    icon.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/"+key+".png");
                    icon.rectTransform.sizeDelta=new Vector2(38,38f*icon.texture.height/icon.texture.width);
                }
                var amount=v.ResourceAmounts[i]=CrownUiEditor.Text("ResourceAmount"+i,v.CostFrame,"",-262+i*195,0,148,44,22);
                amount.color=CrownUiEditor.Ink;
            }
            StretchHeight(body,16,78);
        }

        private static TextMeshProUGUI Paragraph(string name,Transform parent,float top)
        {
            var text=BodyText(name,parent,0,-top,780,60,20);
            text.rectTransform.pivot=new Vector2(.5f,1);
            text.alignment=TextAlignmentOptions.TopLeft;
            text.color=new Color(.32f,.23f,.14f);
            return text;
        }
        internal static void StretchHeight(RectTransform rect,float top,float bottom)
        {rect.anchorMin=new Vector2(.5f,0);rect.anchorMax=new Vector2(.5f,1);rect.sizeDelta=new Vector2(rect.sizeDelta.x,-top-bottom);rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,(bottom-top)*.5f);}
        private static TextMeshProUGUI BodyText(string name,Transform parent,float x,float y,float width,float height,int size)
        {
            var text=CrownUiEditor.Text(name,parent,"",x,y,width,height,size);text.color=CrownUiEditor.Ink;
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.5f,1);return text;
        }
    }
}
