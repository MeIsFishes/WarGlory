using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
namespace HighLevelWar
{
    public static class CrownTechnologyTooltipUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownTechnologyTooltip",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownTechnologyTooltipView>();v.DefaultShow=false;
            var panel=CrownUiEditor.Image("Panel",root,0,0,460,560,Color.white,true);panel.pixelsPerUnitMultiplier=12;panel.raycastTarget=true;v.Panel=panel.rectTransform;
            var paper=CrownUiEditor.Image("Paper",v.Panel,0,-60,436,414,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            v.Icon=CrownUiEditor.Image("Icon",v.Panel,-150,205,90,90,Color.white);v.Icon.preserveAspect=true;
            v.Title=CrownUiEditor.Text("Title",v.Panel,"CROWN_TEXT_0787",58,227,258,52,32);
            v.Category=CrownUiEditor.Text("Category",v.Panel,"",58,178,258,40,24);
            var heading=CrownUiEditor.Text("EffectTitle",v.Panel,"CROWN_TEXT_0955",0,97,394,44,28);heading.color=CrownUiEditor.Ink;
            var viewport=CrownUiEditor.Rect("Viewport",v.Panel,0,-10,394,164);viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var content=CrownUiEditor.Rect("Content",viewport,0,0,394,164);content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
            v.Details=CrownUiEditor.Text("Details",content,"",0,0,394,164,26);v.Details.color=CrownUiEditor.Ink;
            v.Details.alignment=TMPro.TextAlignmentOptions.TopLeft;v.Details.rectTransform.anchorMin=v.Details.rectTransform.anchorMax=v.Details.rectTransform.pivot=new Vector2(.5f,1);
            v.Scroll=viewport.gameObject.AddComponent<ScrollRect>();v.Scroll.viewport=viewport;v.Scroll.content=content;v.Scroll.horizontal=false;v.Scroll.movementType=ScrollRect.MovementType.Clamped;
            CrownUiEditor.Image("Rule",v.Panel,0,-92,394,1,new Color(.42f,.32f,.18f,.6f));
            var label=CrownUiEditor.Text("CostTitle",v.Panel,"CROWN_TEXT_0956",0,-124,394,40,28);label.color=CrownUiEditor.Ink;
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
            for(int i=0;i<2;i++)
            {
                float y=-175-i*54;
                var icon=CrownUiEditor.Rect("CostIcon"+i,v.Panel,-170,y,44,44).gameObject.AddComponent<RawImage>();icon.texture=atlas;icon.uvRect=new Rect(i/3f,0,1/3f,1);icon.raycastTarget=false;
                var cost=CrownUiEditor.Text("Cost"+i,v.Panel,"",38,y,322,42,28);cost.color=CrownUiEditor.Ink;
                if(i==0)v.FoodCost=cost;else v.GoldCost=cost;
            }
            CrownUiEditor.Save(v,"CrownTechnologyTooltip");
        }
    }
}
