using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownBattleInteractionUiLayout
    {
        public static void Add(CrownBoardView v,RectTransform root)
        {
            float traySize=CrownSkillItemView.ButtonSize+CrownSkillItemView.Padding*2;
            var tray=CrownUiEditor.Image("SkillPanel",root,0,0,traySize,traySize,Color.white,true);v.SkillPanel=tray.rectTransform;tray.raycastTarget=true;
            tray.pixelsPerUnitMultiplier=12;
            var sourceTexture=new Texture2D(2,2);
            try
            {
                sourceTexture.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(tray.sprite)));
                int x=sourceTexture.width/2,y=0;
                while(y<sourceTexture.height && sourceTexture.GetPixel(x,y).a<.5f)y++;
                v.PanelVisibleBottomPadding=y*tray.sprite.rect.height/sourceTexture.height;
            }
            finally{UnityEngine.Object.DestroyImmediate(sourceTexture);}
            var info=(RectTransform)v.UnitPanel.transform;var infoSurface=info.GetComponent<Image>();
            float infoInset=v.PanelVisibleBottomPadding/(infoSurface.pixelsPerUnit*infoSurface.pixelsPerUnitMultiplier);
            float trayInset=v.PanelVisibleBottomPadding/(tray.pixelsPerUnit*tray.pixelsPerUnitMultiplier);
            float bottom=info.anchoredPosition.y-info.rect.height*info.pivot.y+infoInset-trayInset;
            v.SkillPanel.anchorMin=v.SkillPanel.anchorMax=Vector2.zero;
            var sidebar=CrownUiEditor.Image("SkillSidebar",tray.transform,0,0,36,traySize-trayInset*2,Color.white);
            sidebar.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_SideTab.png");
            sidebar.raycastTarget=true;
            if(sidebar.sprite==null)throw new System.InvalidOperationException("Missing shared UI side tab sprite");
            v.SkillSidebar=sidebar.rectTransform;v.SkillSidebar.anchorMin=v.SkillSidebar.anchorMax=new Vector2(0,.5f);
            v.SkillSidebar.pivot=new Vector2(1,.5f);v.SkillSidebar.anchoredPosition=new Vector2(trayInset,0);
            float right=info.anchoredPosition.x+info.rect.width*(1-info.pivot.x);
            float trayLeft=right-infoInset+8+v.SkillSidebar.rect.width-trayInset;
            v.SkillPanel.anchoredPosition=new Vector2(trayLeft+traySize*.5f,bottom+traySize*.5f);
            var title=CrownUiEditor.Text("Title",sidebar.transform,"CROWN_SKILL_SIDEBAR_TITLE",-1,0,28,108,20);
            title.alignment=TextAlignmentOptions.Center;title.lineSpacing=-10;title.enableWordWrapping=false;
            var viewport=CrownUiEditor.Rect("Viewport",tray.transform,0,0,88,88);viewport.gameObject.AddComponent<RectMask2D>();
            var content=CrownUiEditor.Rect("Skills",viewport,0,0,88,88);content.anchorMin=content.anchorMax=new Vector2(0,.5f);content.pivot=new Vector2(0,.5f);
            v.Skills=content.gameObject.AddComponent<UiList>();v.Skills.ArragementType=UiList.EArrangement.Manual;
            v.SkillScroll=viewport.gameObject.AddComponent<ScrollRect>();v.SkillScroll.viewport=viewport;v.SkillScroll.content=content;v.SkillScroll.horizontal=true;v.SkillScroll.vertical=false;v.SkillScroll.movementType=ScrollRect.MovementType.Clamped;
            v.SkillPanel.gameObject.SetActive(false);
            var card=CrownUiEditor.Image("CombatHoverPanel",root,0,0,420,450,Color.white,true);v.CombatPanel=card.rectTransform;v.CombatPanel.anchorMin=v.CombatPanel.anchorMax=new Vector2(1,.5f);v.CombatPanel.anchoredPosition=new Vector2(-234,110);
            v.CombatFade=card.gameObject.AddComponent<CanvasGroup>();v.CombatFade.alpha=0;v.CombatFade.blocksRaycasts=false;v.CombatFade.interactable=false;
            v.CombatTitle=CrownUiEditor.Text("Title",card.transform,"",0,179,354,64,29);v.CombatTitle.fontStyle=FontStyles.Bold;v.CombatTitle.alignment=TextAlignmentOptions.Center;v.CombatTitle.enableAutoSizing=true;v.CombatTitle.fontSizeMin=18;v.CombatTitle.fontSizeMax=29;
            var area=CrownUiEditor.Rect("Viewport",card.transform,0,-30,354,330);area.gameObject.AddComponent<RectMask2D>();
            v.CombatScroll=area.gameObject.AddComponent<ScrollRect>();v.CombatScroll.viewport=area;v.CombatScroll.horizontal=false;v.CombatScroll.vertical=true;v.CombatScroll.movementType=ScrollRect.MovementType.Clamped;
            var body=CrownUiEditor.Rect("Content",area,0,0,354,330);body.anchorMin=body.anchorMax=new Vector2(.5f,1);body.pivot=new Vector2(.5f,1);v.CombatScroll.content=body;
            v.CombatVitals=new TextMeshProUGUI[8];v.CombatLethalPulse=new UiTweenScale[2];
            for(int row=0;row<2;row++)for(int part=0;part<4;part++)
            {
                int index=row*4+part;
                var text=CrownUiEditor.Text("Vital"+index,body,"",0,-20-row*38,80,40,23);
                text.font=CrownUiEditor.SerifFont();text.alignment=TextAlignmentOptions.MidlineLeft;
                text.enableWordWrapping=false;text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(0,1);
                text.rectTransform.pivot=new Vector2(0,.5f);text.color=part==0?new Color(.94f,.91f,.8f):new Color(.91f,.36f,.32f);
                v.CombatVitals[index]=text;
                if(row==0 && (part==1 || part==3))
                {
                    var tween=text.gameObject.AddComponent<UiTweenScale>();tween.AutoSearch=false;tween.TweenTargets.Add(text.rectTransform);
                    tween.ScaleType=UiTweenScale.EScaleType.AbsoluteScale;tween.MinValue=Vector3.one;tween.MaxValue=Vector3.one*1.14f;
                    tween.Duration=.9f;tween.Curve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.5f,1),new Keyframe(1,0));
                    for(int key=0;key<3;key++)tween.Curve.SmoothTangents(key,0);
                    v.CombatLethalPulse[part==1?0:1]=tween;
                }
            }
            v.CombatDetails=CrownUiEditor.Text("Details",body,"",0,-82,354,330,23);v.CombatDetails.rectTransform.anchorMin=v.CombatDetails.rectTransform.anchorMax=new Vector2(.5f,1);v.CombatDetails.rectTransform.pivot=new Vector2(.5f,1);v.CombatDetails.alignment=TextAlignmentOptions.TopLeft;v.CombatDetails.lineSpacing=10;
            v.SelectionBox=CrownUiEditor.Image("SelectionBox",root,0,0,1,1,Color.white).rectTransform;
            var box=v.SelectionBox.GetComponent<Image>();box.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_SelectionFrame.png");box.type=Image.Type.Sliced;box.color=new Color(.25f,.85f,1,.9f);v.SelectionBox.gameObject.SetActive(false);
            foreach(var text in new[]{v.CombatTitle,v.CombatDetails})text.font=CrownUiEditor.SerifFont();
        }
    }
}
