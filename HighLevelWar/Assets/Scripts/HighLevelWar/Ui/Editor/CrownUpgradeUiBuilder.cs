using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
namespace HighLevelWar
{
    public static class CrownUpgradeUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownUpgrade",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownUpgradeView>();v.DefaultShow=false;
            v.SlideClip=CrownUiEditor.Rect("SlideClip",root,12,-60,1380,790);
            v.SlideClip.anchorMin=v.SlideClip.anchorMax=v.SlideClip.pivot=new Vector2(0,1);
            v.SlideClip.gameObject.AddComponent<RectMask2D>();
            v.Panel=CrownUiEditor.Image("Panel",v.SlideClip,690,-395,1380,790,Color.white,true).rectTransform;
            v.Panel.anchorMin=v.Panel.anchorMax=new Vector2(0,1);
            v.Panel.GetComponent<Image>().raycastTarget=true;
            v.Panel.GetComponent<Image>().pixelsPerUnitMultiplier=12;
            var paper=CrownUiEditor.Image("Paper",v.Panel,0,0,1340,604,Color.white,true);
            v.Paper=paper.rectTransform;
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;paper.raycastTarget=true;
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;
            paper.rectTransform.offsetMin=new Vector2(20,96);paper.rectTransform.offsetMax=new Vector2(-20,-84);
            v.Title=CrownUiEditor.Text("Title",v.Panel,"",0,345,1280,64,36);v.Title.fontStyle=FontStyles.Bold;v.Title.alignment=TextAlignmentOptions.Center;
            var viewport=CrownUiEditor.Rect("BodyViewport",v.Panel,0,0,1308,606);viewport.gameObject.AddComponent<RectMask2D>();
            viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(36,108);viewport.offsetMax=new Vector2(-36,-108);
            var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;target.raycastTarget=true;
            v.BodyContent=CrownUiEditor.Rect("BodyContent",viewport,0,0,1308,600);v.BodyContent.anchorMin=v.BodyContent.anchorMax=v.BodyContent.pivot=new Vector2(.5f,1);
            v.BodyScroll=viewport.gameObject.AddComponent<ScrollRect>();v.BodyScroll.viewport=viewport;v.BodyScroll.content=v.BodyContent;v.BodyScroll.horizontal=false;v.BodyScroll.movementType=ScrollRect.MovementType.Clamped;
            var track=CrownUiEditor.Image("BodyScrollbar",viewport,644,0,8,0,new Color(.32f,.24f,.14f,.18f));
            track.rectTransform.anchorMin=new Vector2(.5f,0);track.rectTransform.anchorMax=new Vector2(.5f,1);
            track.rectTransform.sizeDelta=new Vector2(8,-16);track.rectTransform.anchoredPosition=new Vector2(644,0);track.raycastTarget=true;
            var handle=CrownUiEditor.Image("Handle",track.transform,0,0,8,32,new Color(.47f,.35f,.19f,.7f));handle.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=Scrollbar.Direction.BottomToTop;
            v.BodyScroll.verticalScrollbar=bar;v.BodyScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            v.Tiers=new Image[3];v.TierBadges=new Image[3];v.TierLabels=new TextMeshProUGUI[3];v.TierStates=new TextMeshProUGUI[3];
            var tierKeys=new[]{"CROWN_TIER_1","CROWN_TIER_2","CROWN_TIER_3"};
            var headquarters=HighLevelWar.Editor.CrownHeadquartersAssets.ReadConfiguration();
            for(int i=0;i<3;i++)
            {
                float x=-430+i*430;
                v.Tiers[i]=CrownUiEditor.Image("Tier"+i,v.BodyContent,x,-96,300,192,Color.white);Top(v.Tiers[i].rectTransform);
                var level=headquarters[(CrownFaction.Empire,i+1)];
                v.Tiers[i].sprite=AssetDatabase.LoadAssetAtPath<Sprite>(HighLevelWar.Editor.CrownAnimationResolutionAssets.RuntimePath(level.ModelKey));v.Tiers[i].preserveAspect=true;
                v.TierBadges[i]=CrownUiEditor.Image("TierBadge"+i,v.BodyContent,x,-212,240,48,Color.white,true);Top(v.TierBadges[i].rectTransform);
                v.TierLabels[i]=CrownUiEditor.Text("TierLabel"+i,v.TierBadges[i].transform,tierKeys[i],0,0,220,44,26);v.TierLabels[i].alignment=TextAlignmentOptions.Center;v.TierLabels[i].fontStyle=FontStyles.Bold;
                v.TierStates[i]=Text("TierState"+i,v.BodyContent,x,-254,380,36,20);v.TierStates[i].alignment=TextAlignmentOptions.Center;
            }
            for(int i=0;i<2;i++)
            {
                var arrow=Text("TierArrow"+i,v.BodyContent,-215+i*430,-96,80,70,52);
                arrow.text="→";arrow.alignment=TextAlignmentOptions.Center;arrow.color=new Color(.46f,.34f,.19f,.8f);
            }
            v.Cost=Text("Cost",v.BodyContent,-328,-306,600,48,26);v.Cost.fontStyle=FontStyles.Bold;
            v.Unlocks=Text("Unlocks",v.BodyContent,328,-306,600,48,26);v.Unlocks.fontStyle=FontStyles.Bold;
            var fees=CrownUiEditor.Rect("Fees",v.BodyContent,0,0,1308,600);Top(fees);fees.pivot=new Vector2(.5f,1);v.FeeGroup=fees.gameObject;
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
            if(atlas==null)throw new System.InvalidOperationException("Missing Crown resource icons");
            v.ResourceValues=new TextMeshProUGUI[4];v.ResourceIcons=new RawImage[4];
            for(int i=0;i<4;i++)
            {
                bool fee=i<2;float x=fee?-328:-470+(i-2)*270,y=fee?-358-i*44:-476;
                var icon=CrownUiEditor.Rect("ResourceIcon"+i,fee?fees:v.BodyContent,x-(fee?254:108),y,36,36).gameObject.AddComponent<RawImage>();Top(icon.rectTransform);
                icon.texture=atlas;icon.uvRect=new Rect((i%2)/3f,0,1/3f,1);icon.raycastTarget=false;v.ResourceIcons[i]=icon;
                v.ResourceValues[i]=Text("ResourceValue"+i,fee?fees:v.BodyContent,x+(fee?34:26),y,fee?500:220,44,fee?26:22);
            }
            v.BalanceCaption=Text("BalanceCaption",v.BodyContent,-328,-438,600,36,22);
            v.UnlockPortraits=new Image[3];v.UnlockNames=new TextMeshProUGUI[3];v.UnlockFrames=new Image[3];
            for(int i=0;i<3;i++)
            {
                float x=130+i*190;
                var frame=CrownUiEditor.Image("UnlockFrame"+i,v.BodyContent,x,-390,166,136,Color.white,true);Top(frame.rectTransform);v.UnlockFrames[i]=frame;
                v.UnlockPortraits[i]=CrownUiEditor.Image("UnlockPortrait"+i,frame.transform,0,0,150,124,Color.white);v.UnlockPortraits[i].preserveAspect=true;
                v.UnlockNames[i]=Text("UnlockName"+i,v.BodyContent,x,-478,180,44,22);v.UnlockNames[i].alignment=TextAlignmentOptions.Center;
            }
            var dividerColor=new Color(.46f,.34f,.19f,.4f);
            var divider=CrownUiEditor.Image("TierDivider",v.BodyContent,0,-278,1272,1,dividerColor);Top(divider.rectTransform);
            var middle=CrownUiEditor.Image("CostUnlockDivider",v.BodyContent,0,-404,1,232,dividerColor);Top(middle.rectTransform);
            var bottom=CrownUiEditor.Image("DetailDivider",v.BodyContent,0,-510,1272,1,dividerColor);Top(bottom.rectTransform);
            v.Progress=Text("Progress",v.BodyContent,0,-541,1260,38,22);
            v.Reasons=CrownUiEditor.Text("Reasons",v.Panel,"",0,-266,1260,42,20);v.Reasons.color=CrownUiEditor.Ink;v.Reasons.alignment=TextAlignmentOptions.TopLeft;
            v.Back=CrownUiEditor.Button("Back",v.Panel,"CROWN_TEXT_0874",410,-339,220);
            v.CancelOrder=CrownUiEditor.Button("CancelOrder",v.Panel,"CROWN_TEXT_0975",-410,-339,250);
            v.Upgrade=CrownUiEditor.Button("Upgrade",v.Panel,"CROWN_TEXT_0878",80,-339,300);
            foreach(var button in new[]{v.Back,v.CancelOrder,v.Upgrade})
            {
                ((RectTransform)button.transform).sizeDelta=new Vector2(((RectTransform)button.transform).sizeDelta.x,64);
                var graphic=(Image)button.targetGraphic;graphic.pixelsPerUnitMultiplier=button==v.Upgrade?12:8;
                var label=button.GetComponentInChildren<TextMeshProUGUI>();label.fontSize=button==v.Upgrade?32:28;label.fontStyle=FontStyles.Bold;
                label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.sizeDelta=new Vector2(-32,-16);label.rectTransform.anchoredPosition=Vector2.zero;
            }
            ((Image)v.Upgrade.targetGraphic).sprite=paper.sprite;((Image)v.Upgrade.targetGraphic).color=new Color(1,.83f,.48f);
            v.Upgrade.GetComponentInChildren<TextMeshProUGUI>().color=CrownUiEditor.Ink;
            v.Back.gameObject.SetActive(false);
            CrownUiEditor.Save(v,"CrownUpgrade");
        }
        private static void Top(RectTransform rect){rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);}
        private static TextMeshProUGUI Text(string name,Transform parent,float x,float y,float width,float height,int size)
        {var text=CrownUiEditor.Text(name,parent,"",x,y,width,height,size);text.color=CrownUiEditor.Ink;Top(text.rectTransform);return text;}
    }
}

