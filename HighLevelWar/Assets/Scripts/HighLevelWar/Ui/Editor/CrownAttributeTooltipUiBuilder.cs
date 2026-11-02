using UnityEngine;
using UnityEngine.UI;
using System;
using BbxCommon.Ui;
using UnityEditor;
namespace HighLevelWar
{
    public static class CrownAttributeTooltipUiBuilder
    {
        public const string DividerPath="Assets/Resources/Crown/Art/UI/Crown_UI_TooltipDivider.png";
        public static void ConfigureDividerSampling(TextureImporter importer)
        {
            if(importer.assetPath!=DividerPath)return;
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                source.LoadImage(System.IO.File.ReadAllBytes(DividerPath));var pixels=source.GetPixels32();
                int left=source.width,right=-1,bottom=source.height,top=-1;
                for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)
                    if(pixels[y*source.width+x].a>32){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                if(right<left)throw new InvalidOperationException("Empty tooltip divider");
                left=Mathf.Max(0,left-4);right=Mathf.Min(source.width-1,right+4);
                bottom=Mathf.Max(0,bottom-4);top=Mathf.Min(source.height-1,top+4);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                importer.spritesheet=new[]{new SpriteMetaData{name="Crown_UI_TooltipDivider",rect=new Rect(left,bottom,right-left+1,top-bottom+1),alignment=(int)SpriteAlignment.Center,pivot=Vector2.one*.5f}};
                importer.alphaIsTransparency=true;importer.spritePixelsPerUnit=100;
                importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=true;
                importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            }
            finally{UnityEngine.Object.DestroyImmediate(source);}
        }
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            AssetDatabase.ImportAsset(DividerPath);var importer=(TextureImporter)AssetImporter.GetAtPath(DividerPath);
            ConfigureDividerSampling(importer);importer.SaveAndReimport();
            CrownAttackTooltipColumnUiBuilder.Build();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);BuildContents();
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
        private static void BuildContents()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownAttributeTooltip",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownAttributeTooltipView>();v.DefaultShow=false;
            var panel=CrownUiEditor.Image("Panel",root,0,0,480,520,Color.white,true);panel.raycastTarget=true;v.Panel=panel.rectTransform;
            v.Title=CrownUiEditor.Text("Title",v.Panel,"",0,-52,400,64,26);
            v.Title.enableAutoSizing=true;v.Title.fontSizeMin=16;v.Title.fontSizeMax=26;
            v.Title.rectTransform.anchorMin=v.Title.rectTransform.anchorMax=new Vector2(.5f,1);
            var viewport=CrownUiEditor.Rect("Viewport",v.Panel,0,-40,400,-136);
            viewport.anchorMin=new Vector2(.5f,0);viewport.anchorMax=new Vector2(.5f,1);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var content=CrownUiEditor.Rect("Content",viewport,0,0,400,800);
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
            v.Details=CrownUiEditor.Text("Details",content,"",0,0,400,800,22);
            v.Details.alignment=TMPro.TextAlignmentOptions.TopLeft;
            v.Details.rectTransform.anchorMin=v.Details.rectTransform.anchorMax=v.Details.rectTransform.pivot=new Vector2(.5f,1);
            v.Scroll=viewport.gameObject.AddComponent<ScrollRect>();v.Scroll.viewport=viewport;v.Scroll.content=content;
            v.Scroll.horizontal=false;v.Scroll.movementType=ScrollRect.MovementType.Clamped;
            v.Scroll.scrollSensitivity=80;
            var columns=CrownUiEditor.Rect("AttackColumns",content,0,0,400,400);
            columns.anchorMin=columns.anchorMax=columns.pivot=new Vector2(0,1);columns.anchoredPosition=Vector2.zero;
            v.AttackColumns=columns.gameObject.AddComponent<UiList>();v.AttackColumns.ArragementType=UiList.EArrangement.Manual;
            columns.gameObject.SetActive(false);
            AddScrollbar(v,false);AddScrollbar(v,true);
            CrownUiEditor.Save(v,"CrownAttributeTooltip");
        }
        private static void AddScrollbar(CrownAttributeTooltipView view,bool vertical)
        {
            var track=CrownUiEditor.Image(vertical?"VerticalScrollbar":"HorizontalScrollbar",view.Panel,0,0,vertical?20:400,vertical?400:22,Color.white);
            track.raycastTarget=true;
            var rect=track.rectTransform;
            rect.anchorMin=vertical?new Vector2(1,0):new Vector2(0,0);
            rect.anchorMax=vertical?Vector2.one:new Vector2(1,0);
            rect.sizeDelta=vertical?new Vector2(20,-96):new Vector2(-80,22);
            rect.anchoredPosition=vertical?new Vector2(-22,0):new Vector2(0,22);
            var area=CrownUiEditor.Rect("SlidingArea",rect,0,0,0,0);area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;
            var handle=CrownUiEditor.Image("Handle",area,0,0,0,0,Color.white);handle.raycastTarget=true;
            handle.rectTransform.anchorMin=Vector2.zero;handle.rectTransform.anchorMax=Vector2.one;handle.rectTransform.offsetMin=handle.rectTransform.offsetMax=Vector2.zero;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;
            bar.direction=vertical?Scrollbar.Direction.BottomToTop:Scrollbar.Direction.LeftToRight;
            if(vertical){view.Scroll.verticalScrollbar=bar;view.Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;}
            else{view.Scroll.horizontalScrollbar=bar;view.Scroll.horizontalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;}
        }
    }
}
