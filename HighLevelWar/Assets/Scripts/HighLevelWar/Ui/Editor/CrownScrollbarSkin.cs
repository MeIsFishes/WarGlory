using System;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>Shared Editor-only skin for the native scrollbars saved by individual page builders.</summary>
    public static class CrownScrollbarSkin
    {
        public const string ArtFolder="Assets/Resources/Crown/Art/UI/";

        public static void ConfigureSampling(TextureImporter importer)
        {
            if(!importer.assetPath.StartsWith(ArtFolder+"Crown_UI_Scroll",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=2048;
            importer.spriteBorder=importer.assetPath.EndsWith("Arrow.png",StringComparison.Ordinal)?Vector4.zero:new Vector4(160,160,160,160);
        }

        public static void Apply(UiViewBase view)
        {
            foreach(var scroll in view.GetComponentsInChildren<ScrollRect>(true))
            {
                if(scroll.horizontalScrollbar!=null)Style(scroll,scroll.horizontalScrollbar,false);
                if(scroll.verticalScrollbar!=null)Style(scroll,scroll.verticalScrollbar,true);
            }
        }

        private static Sprite Sprite(string name)
            =>AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder+name+".png")
              ??throw new InvalidOperationException("Missing shared scrollbar sprite: "+name);

        private static void Style(ScrollRect scroll,Scrollbar bar,bool vertical)
        {
            var rect=(RectTransform)bar.transform;
            var track=bar.GetComponent<Image>();
            track.sprite=Sprite("Crown_UI_ScrollTrack");track.type=Image.Type.Sliced;
            track.pixelsPerUnitMultiplier=32;track.color=new Color(.78f,.82f,.88f);track.raycastTarget=true;
            if(vertical && (rect.parent==scroll.viewport || rect.parent==scroll.transform))
            {
                // Reserve the existing right margin, keeping the complete bar inside any viewport mask.
                rect.anchorMin=new Vector2(1,0);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(20,-8);rect.anchoredPosition=new Vector2(-10,0);
            }
            else rect.SetSizeWithCurrentAnchors(vertical?RectTransform.Axis.Horizontal:RectTransform.Axis.Vertical,vertical?20:22);

            var handle=bar.handleRect.GetComponent<Image>();
            handle.sprite=Sprite("Crown_UI_ScrollHandle");handle.type=Image.Type.Sliced;
            handle.pixelsPerUnitMultiplier=32;handle.color=Color.white;handle.raycastTarget=true;
            var area=bar.handleRect.parent==bar.transform?CrownUiEditor.Rect("SlidingArea",bar.transform,0,0,0,0):(RectTransform)bar.handleRect.parent;
            area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;area.pivot=new Vector2(.5f,.5f);
            area.offsetMin=vertical?new Vector2(2,20):new Vector2(20,2);
            area.offsetMax=vertical?new Vector2(-2,-20):new Vector2(-20,-2);
            bar.handleRect.SetParent(area,false);bar.handleRect.offsetMin=bar.handleRect.offsetMax=Vector2.zero;
            bar.targetGraphic=handle;
            var colors=bar.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.95f,.78f);
            colors.pressedColor=new Color(.75f,.78f,.82f);colors.disabledColor=new Color(.48f,.5f,.54f);bar.colors=colors;
            var arrows=bar.GetComponent<UiScrollbarArrows>()??bar.gameObject.AddComponent<UiScrollbarArrows>();
            arrows.Scrollbar=bar;
            arrows.Decrease=Arrow(rect,"Decrease",vertical,false);
            arrows.Increase=Arrow(rect,"Increase",vertical,true);
            // Rotations and signs follow the native scrollbar direction, including reversed axes.
            bool reversed=bar.direction==Scrollbar.Direction.RightToLeft || bar.direction==Scrollbar.Direction.TopToBottom;
            if(reversed){var swap=arrows.Decrease;arrows.Decrease=arrows.Increase;arrows.Increase=swap;}
        }

        internal static Button Arrow(RectTransform parent,string name,bool vertical,bool increase)
        {
            var existing=parent.Find(name);
            var image=existing!=null?existing.GetComponent<Image>():CrownUiEditor.Image(name,parent,0,0,20,20,Color.white);
            var rect=image.rectTransform;
            rect.anchorMin=rect.anchorMax=vertical?new Vector2(.5f,increase?1:0):new Vector2(increase?1:0,.5f);
            rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(20,20);
            rect.anchoredPosition=vertical?new Vector2(0,increase?-11:11):new Vector2(increase?-11:11,0);
            rect.localRotation=Quaternion.Euler(0,0,vertical?(increase?90:-90):(increase?0:180));
            image.sprite=Sprite("Crown_UI_ScrollArrow");image.preserveAspect=true;
            image.color=new Color(.94f,.79f,.49f);image.raycastTarget=true;
            var button=image.GetComponent<Button>()??image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.95f,.75f);
            colors.pressedColor=new Color(.6f,.68f,.78f);colors.disabledColor=new Color(.42f,.44f,.48f,.55f);button.colors=colors;
            var navigation=button.navigation;navigation.mode=Navigation.Mode.None;button.navigation=navigation;
            return button;
        }
    }
}
