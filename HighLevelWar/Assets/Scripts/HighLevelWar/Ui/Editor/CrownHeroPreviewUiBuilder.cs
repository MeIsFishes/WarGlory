using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownHeroPreviewUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownHeroPreview",null,0,0,1920,1080);
            var view=root.gameObject.AddComponent<CrownHeroPreviewView>();view.DefaultShow=false;
            view.Panel=CrownUiEditor.Image("Panel",root,0,0,760,700,Color.white,true).rectTransform;
            view.Panel.GetComponent<Image>().raycastTarget=true;
            var sky=CrownUiEditor.Rect("PortraitBackdrop",view.Panel,-226,152,232,232).gameObject.AddComponent<RawImage>();
            sky.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_UI_UnitPortraitBackdrop.png");
            sky.uvRect=new Rect(.18f,.08f,.3f,.3f);sky.raycastTarget=false;sky.gameObject.AddComponent<RectMask2D>();
            view.Portrait=CrownUiEditor.Image("Portrait",sky.transform,0,0,232,232,Color.white);view.Portrait.preserveAspect=true;
            view.Title=CrownUiEditor.Text("Title",view.Panel,"",136,282,410,52,30);view.Title.fontStyle=FontStyles.Bold;view.Title.enableAutoSizing=true;view.Title.fontSizeMin=19;view.Title.fontSizeMax=30;
            view.Metadata=CrownUiEditor.Text("Metadata",view.Panel,"",136,236,410,36,20);view.Metadata.enableAutoSizing=true;view.Metadata.fontSizeMin=14;view.Metadata.fontSizeMax=20;
            view.AttributeLabels=new TextMeshProUGUI[8];view.AttributeValues=new TextMeshProUGUI[8];view.AttributeIcons=new RawImage[8];
            string[] labels={"CROWN_TEXT_0854","CROWN_TEXT_0855","CROWN_TEXT_0112","CROWN_TEXT_0081","CROWN_TEXT_0018","CROWN_TEXT_0857","CROWN_HERO_VISION","CROWN_TEXT_0856"};
            int[] slots={0,1,2,3,4,2,5,2};
            var atlas=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_AttributeIcons.png");
            for(int i=0;i<8;i++)
            {
                int column=i%2,row=i/2,slot=slots[i];float y=177-row*38;
                var icon=CrownUiEditor.Rect("AttributeIcon"+i,view.Panel,-86+column*220,y,28,28).gameObject.AddComponent<RawImage>();
                icon.texture=atlas;icon.uvRect=new Rect(slot%3/3f,slot<3?.5f:0,1f/3f,.5f);icon.raycastTarget=false;view.AttributeIcons[i]=icon;
                view.AttributeLabels[i]=CrownUiEditor.Text("AttributeLabel"+i,view.Panel,labels[i],-36+column*220,y,70,32,20);
                view.AttributeLabels[i].enableAutoSizing=true;view.AttributeLabels[i].fontSizeMin=13;view.AttributeLabels[i].fontSizeMax=20;
                view.AttributeValues[i]=CrownUiEditor.Text("AttributeValue"+i,view.Panel,"",61+column*220,y,120,36,23);
                view.AttributeValues[i].enableAutoSizing=true;view.AttributeValues[i].fontSizeMin=17;view.AttributeValues[i].fontSizeMax=23;
            }
            view.Tags=CrownUiEditor.Text("Tags",view.Panel,"",136,24,410,36,19);view.Tags.enableAutoSizing=true;view.Tags.fontSizeMin=13;view.Tags.fontSizeMax=19;
            CrownUiEditor.Image("Divider",view.Panel,0,-9,684,1,new Color(.82f,.64f,.3f));
            view.Cost=CrownUiEditor.Text("Cost",view.Panel,"",-103,-38,478,36,24);view.Cost.enableAutoSizing=true;view.Cost.fontSizeMin=16;view.Cost.fontSizeMax=24;
            view.Points=CrownUiEditor.Text("Points",view.Panel,"",254,-38,176,36,20);view.Points.enableAutoSizing=true;view.Points.fontSizeMin=13;view.Points.fontSizeMax=20;
            view.Status=CrownUiEditor.Text("Status",view.Panel,"",0,-70,684,24,18);view.Status.color=new Color(1,.82f,.5f);view.Status.overflowMode=TextOverflowModes.Ellipsis;
            var currentViewport=CrownUiEditor.Rect("CurrentAbilityViewport",view.Panel,0,-112,684,48);currentViewport.gameObject.AddComponent<RectMask2D>();
            var currentInput=currentViewport.gameObject.AddComponent<Image>();currentInput.color=Color.clear;currentInput.raycastTarget=true;
            view.CurrentAbility=CrownUiEditor.Text("CurrentAbility",currentViewport,"",0,0,684,48,17);
            var currentRect=view.CurrentAbility.rectTransform;currentRect.anchorMin=currentRect.anchorMax=currentRect.pivot=new Vector2(.5f,1);currentRect.anchoredPosition=Vector2.zero;view.CurrentAbility.alignment=TextAlignmentOptions.TopLeft;
            view.CurrentAbilityScroll=currentViewport.gameObject.AddComponent<ScrollRect>();view.CurrentAbilityScroll.viewport=currentViewport;view.CurrentAbilityScroll.content=currentRect;view.CurrentAbilityScroll.horizontal=false;view.CurrentAbilityScroll.scrollSensitivity=100;view.CurrentAbilityScroll.movementType=ScrollRect.MovementType.Clamped;
            CrownUiEditor.Text("OptionsCaption",view.Panel,"CROWN_HERO_OPTIONS",0,-160,684,38,24).alignment=TextAlignmentOptions.MidlineLeft;
            var viewport=CrownUiEditor.Rect("OptionsViewport",view.Panel,0,-239,684,140);viewport.gameObject.AddComponent<RectMask2D>();
            var input=viewport.gameObject.AddComponent<Image>();input.color=Color.clear;input.raycastTarget=true;
            var content=CrownUiEditor.Rect("Options",viewport,0,0,864,140);content.anchorMin=content.anchorMax=new Vector2(0,.5f);content.pivot=new Vector2(0,.5f);content.anchoredPosition=Vector2.zero;
            view.Options=content.gameObject.AddComponent<UiList>();
            view.Options.ArragementType=UiList.EArrangement.Manual;
            view.OptionScroll=viewport.gameObject.AddComponent<ScrollRect>();view.OptionScroll.content=content;view.OptionScroll.viewport=viewport;view.OptionScroll.horizontal=true;view.OptionScroll.vertical=false;view.OptionScroll.scrollSensitivity=120;view.OptionScroll.movementType=ScrollRect.MovementType.Clamped;
            // Keep the existing content aligned to the top as the lower edge extends.
            foreach(RectTransform child in view.Panel)child.anchoredPosition+=new Vector2(0,20);
            var track=CrownUiEditor.Image("OptionsScrollbar",view.Panel,0,-304,684,22,new Color(.04f,.08f,.13f,.8f));track.raycastTarget=true;
            var sliding=CrownUiEditor.Rect("SlidingArea",track.transform,0,0,664,18);
            var handle=CrownUiEditor.Image("Handle",sliding,0,0,0,0,new Color(.82f,.64f,.3f));handle.raycastTarget=true;
            handle.rectTransform.anchorMin=Vector2.zero;handle.rectTransform.anchorMax=Vector2.one;handle.rectTransform.offsetMin=handle.rectTransform.offsetMax=Vector2.zero;
            var scrollbar=track.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle.rectTransform;scrollbar.targetGraphic=handle;scrollbar.direction=Scrollbar.Direction.LeftToRight;
            view.OptionScroll.horizontalScrollbar=scrollbar;view.OptionScroll.horizontalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
            view.AbilityTooltip=CrownUiEditor.Image("AbilityTooltip",root,0,0,420,320,Color.white,true).rectTransform;view.AbilityTooltip.GetComponent<Image>().raycastTarget=true;
            view.AbilityTitle=CrownUiEditor.Text("Title",view.AbilityTooltip,"",0,112,344,38,26);view.AbilityTitle.enableAutoSizing=true;view.AbilityTitle.fontSizeMin=18;view.AbilityTitle.fontSizeMax=26;
            var body=CrownUiEditor.Rect("AbilityViewport",view.AbilityTooltip,0,-14,344,232);body.gameObject.AddComponent<RectMask2D>();var bodyInput=body.gameObject.AddComponent<Image>();bodyInput.color=Color.clear;bodyInput.raycastTarget=true;
            view.AbilityDescription=CrownUiEditor.Text("Description",body,"",0,0,344,240,22);var textRect=view.AbilityDescription.rectTransform;textRect.anchorMin=textRect.anchorMax=textRect.pivot=new Vector2(.5f,1);textRect.anchoredPosition=Vector2.zero;view.AbilityDescription.alignment=TextAlignmentOptions.TopLeft;
            view.AbilityScroll=body.gameObject.AddComponent<ScrollRect>();view.AbilityScroll.viewport=body;view.AbilityScroll.content=textRect;view.AbilityScroll.horizontal=false;view.AbilityScroll.scrollSensitivity=100;view.AbilityScroll.movementType=ScrollRect.MovementType.Clamped;
            view.AbilityTooltip.gameObject.SetActive(false);
            CrownUiEditor.Save(view,"CrownHeroPreview");
        }
    }
}

