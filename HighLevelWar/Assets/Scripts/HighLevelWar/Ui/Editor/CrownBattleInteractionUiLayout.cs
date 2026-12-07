using BbxCommon.Ui;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
namespace HighLevelWar
{
    public static class CrownBattleInteractionUiLayout
    {
        internal static readonly Color VitalTrackColor=new(.38f,.33f,.23f,.25f);

        public static void Add(CrownBoardView v,RectTransform root)
        {
            AddSkillTray(v,root);
            AddCombatPanels(v,root);
        }
        public static void AddSkillTray(CrownBoardView v,RectTransform root)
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
            info.anchoredPosition=CrownBoardController.UnitInfoPosition(v);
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
            var viewport=CrownUiEditor.Rect("Viewport",tray.transform,0,0,CrownSkillItemView.ButtonSize,CrownSkillItemView.ButtonSize);viewport.gameObject.AddComponent<RectMask2D>();v.SkillViewport=viewport;
            var content=CrownUiEditor.Rect("Skills",viewport,0,0,CrownSkillItemView.ButtonSize,CrownSkillItemView.ButtonSize);content.anchorMin=content.anchorMax=new Vector2(0,.5f);content.pivot=new Vector2(0,.5f);
            v.Skills=content.gameObject.AddComponent<UiList>();v.Skills.ArragementType=UiList.EArrangement.Manual;
            AddSkillDivider(v);
            v.SkillPanel.gameObject.SetActive(false);
        }
        public static void AddSkillDivider(CrownBoardView view)
        {
            if(view.SkillDivider!=null)return;
            view.SkillDivider=CrownUiEditor.Image("SkillDivider",view.SkillViewport,0,0,3,CrownSkillItemView.IconSize,Color.white);
            view.SkillDivider.sprite=UnityEditor.AssetDatabase.LoadAllAssetsAtPath(CrownAttributeTooltipUiBuilder.DividerPath).OfType<Sprite>().Single();
            view.SkillDivider.rectTransform.anchorMin=view.SkillDivider.rectTransform.anchorMax=new Vector2(0,.5f);
            view.SkillDivider.gameObject.SetActive(false);
        }
        private static void AddCombatPanels(CrownBoardView v,RectTransform root)
        {
            BuildCombatPanel(v,root);
            v.SelectionBox=CrownUiEditor.Image("SelectionBox",root,0,0,1,1,Color.white).rectTransform;
            var box=v.SelectionBox.GetComponent<Image>();box.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_SelectionFrame.png");box.type=Image.Type.Sliced;box.color=new Color(.25f,.85f,1,.9f);v.SelectionBox.gameObject.SetActive(false);
        }
        public static void BuildCombatPanel(CrownBoardView v,RectTransform root)
        {
            var border=CrownUiEditor.Image("CombatHoverPanel",root,0,0,315,300,new Color(.66f,.55f,.33f));
            v.CombatPanel=border.rectTransform;v.CombatPanel.anchorMin=v.CombatPanel.anchorMax=new Vector2(1,.5f);v.CombatPanel.anchoredPosition=new Vector2(-181.5f,110);
            v.CombatFade=border.gameObject.AddComponent<CanvasGroup>();v.CombatFade.alpha=0;v.CombatFade.blocksRaycasts=false;v.CombatFade.interactable=true;
            var paper=Texture("Parchment",border.transform,"Crown_UI_Parchment",0,0,311,296,CrownUiColors.Parchment);
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;paper.rectTransform.offsetMin=Vector2.one*2;paper.rectTransform.offsetMax=-Vector2.one*2;
            var header=Texture("Identity",border.transform,"Crown_UI_Panel",0,0,311,76,CrownUiColors.Panel);v.CombatHeader=header.rectTransform;
            Top(v.CombatHeader,2);v.CombatHeader.anchoredPosition=new Vector2(0,-2);
            v.CombatActorPortrait=CrownUiEditor.Image("ActorPortrait",header.transform,-78,0,68,68,Color.white);v.CombatActorPortrait.preserveAspect=true;
            v.CombatTargetPortrait=CrownUiEditor.Image("TargetPortrait",header.transform,78,0,68,68,Color.white);v.CombatTargetPortrait.preserveAspect=true;
            BakeCombatPortraitBounds(v);
            var direction=Label("Direction",header.transform,"→",0,0,54,68,42);direction.enableAutoSizing=false;direction.alignment=TextAlignmentOptions.Center;direction.color=CrownUiColors.Text;
            var area=CrownUiEditor.Rect("Viewport",border.transform,0,-88,279,194);Top(area,88);area.gameObject.AddComponent<RectMask2D>();
            var input=area.gameObject.AddComponent<Image>();input.color=Color.clear;input.raycastTarget=true;
            v.CombatScroll=area.gameObject.AddComponent<ScrollRect>();v.CombatScroll.viewport=area;v.CombatScroll.horizontal=false;v.CombatScroll.vertical=true;v.CombatScroll.movementType=ScrollRect.MovementType.Clamped;v.CombatScroll.scrollSensitivity=24;
            var content=CrownUiEditor.Rect("Content",area,0,0,279,194);Top(content,0);v.CombatScroll.content=content;
            v.CombatAmountLabel=Label("AmountLabel",content,"",-91.5f,-22,96,44,24);v.CombatAmountLabel.enableAutoSizing=false;v.CombatAmountLabel.enableWordWrapping=false;
            v.CombatAmount=Label("Amount",content,"",51,-22,177,44,26);v.CombatAmount.alignment=TextAlignmentOptions.MidlineRight;v.CombatAmount.enableAutoSizing=false;AtTop(v.CombatAmountLabel.rectTransform);AtTop(v.CombatAmount.rectTransform);
            v.CombatDetails=CombatLines("Calculation",content);
            v.CombatForecast=CrownUiEditor.Rect("Forecast",content,0,0,279,50);Top(v.CombatForecast,0);
            AddCombatVerticalLayout(v.CombatForecast);
            v.CombatExpected=Label("Expected",v.CombatForecast,"",0,0,279,22,16);v.CombatExpected.enableAutoSizing=false;
            v.CombatKill=Label("KillProbability",v.CombatForecast,"",0,0,279,22,16);v.CombatKill.color=new Color(.60f,.30f,.21f);v.CombatKill.enableAutoSizing=false;
            foreach(var text in new[]{v.CombatExpected,v.CombatKill}){var layout=text.gameObject.AddComponent<LayoutElement>();layout.preferredHeight=22;layout.flexibleHeight=0;}
            v.CombatVitalRows=new RectTransform[2];v.CombatVitalLabels=new TextMeshProUGUI[2];v.CombatVitalValues=new TextMeshProUGUI[2];v.CombatTracks=new Image[2];v.CombatFills=new Image[2];v.CombatGuaranteed=new Image[2];v.CombatPossible=new Image[2];
            for(int row=0;row<2;row++)
            {
                var holder=CrownUiEditor.Rect(row==0?"Health":"Shield",content,0,0,279,54);Top(holder,0);v.CombatVitalRows[row]=holder;
                var caption=Label("Caption",holder,"",-93.5f,-18,92,36,24);caption.enableAutoSizing=false;caption.enableWordWrapping=false;v.CombatVitalLabels[row]=caption;
                v.CombatVitalValues[row]=Label("Values",holder,"",0,-45,279,22,16);v.CombatVitalValues[row].enableAutoSizing=false;v.CombatVitalValues[row].alignment=TextAlignmentOptions.MidlineRight;AtTop(caption.rectTransform);AtTop(v.CombatVitalValues[row].rectTransform);
                var track=CrownUiEditor.Image("Track",holder,50,-18,179,10,VitalTrackColor);v.CombatTracks[row]=track;AtTop(track.rectTransform);
                var fill=CrownUiEditor.Image("Fill",track.transform,0,0,0,8,row==0?new Color(.30f,.52f,.30f):new Color(.29f,.51f,.63f));
                fill.rectTransform.anchorMin=fill.rectTransform.anchorMax=new Vector2(0,.5f);fill.rectTransform.pivot=new Vector2(0,.5f);v.CombatFills[row]=fill;
                var possible=CrownUiEditor.Image("PossibleLoss",track.transform,0,0,0,8,Color.clear);var guaranteed=CrownUiEditor.Image("GuaranteedLoss",track.transform,0,0,0,8,Color.clear);
                foreach(var image in new[]{possible,guaranteed}){image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(0,.5f);image.rectTransform.pivot=new Vector2(0,.5f);image.enabled=false;}
                v.CombatPossible[row]=possible;v.CombatGuaranteed[row]=guaranteed;
            }
            CrownBoardUiBuilder.ConfigureBarriers(v);
            v.CombatJudgment=CrownUiEditor.Rect("Judgment",content,0,0,279,80);Top(v.CombatJudgment,0);
            AtTop(CrownUiEditor.Image("Divider",v.CombatJudgment,0,-1,279,1,new Color(.5f,.4f,.28f,.35f)).rectTransform);
            v.CombatRollGroup=CrownUiEditor.Rect("RollSummary",v.CombatJudgment,0,-26,140,40);AtTop(v.CombatRollGroup);
            v.CombatRollArrow=CrownUiEditor.Image("Arrow",v.CombatRollGroup,-48,0,34,28,new Color(.34f,.48f,.20f));v.CombatRollArrow.gameObject.AddComponent<UiCombatRollIcon>();
            v.CombatRollLabel=Label("Label",v.CombatRollGroup,"",18,0,100,40,26);v.CombatRollLabel.enableAutoSizing=false;v.CombatRollLabel.color=new Color(.34f,.48f,.20f);
            v.CombatFactors=CombatLines("Factors",v.CombatJudgment);
            v.CombatDetails.gameObject.SetActive(false);v.CombatForecast.gameObject.SetActive(false);v.CombatFactors.gameObject.SetActive(false);
        }
        private static UiList CombatLines(string name,Transform parent)
        {
            var rect=CrownUiEditor.Rect(name,parent,0,0,279,22);Top(rect,0);
            var list=rect.gameObject.AddComponent<UiList>();list.ArragementType=UiList.EArrangement.Manual;
            AddCombatVerticalLayout(rect);return list;
        }
        private static void AddCombatVerticalLayout(RectTransform rect)
        {
            var layout=rect.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=12;
            layout.childAlignment=TextAnchor.UpperLeft;layout.childControlWidth=true;layout.childControlHeight=false;
            layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
        }
        private static void BakeCombatPortraitBounds(CrownBoardView view)
        {
            var paths=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Crown/Art/Units/Avatars"})
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path=>path,System.StringComparer.Ordinal).ToArray();
            view.CombatPortraitKeys=paths.Select(System.IO.Path.GetFileNameWithoutExtension).ToArray();
            view.CombatPortraitBounds=paths.Select(ReadCombatPortraitBounds).ToArray();
        }
        public static void RefreshCombatPortraitBounds(string[] paths)
        {
            var refreshed=paths.ToDictionary(System.IO.Path.GetFileNameWithoutExtension,ReadCombatPortraitBounds,System.StringComparer.Ordinal);
            using var scope=new PrefabUtility.EditPrefabContentsScope("Assets/Resources/Crown/UI/CrownBoard.prefab");
            var view=scope.prefabContentsRoot.GetComponent<CrownBoardView>();
            var keys=view.CombatPortraitKeys.ToList();
            var bounds=view.CombatPortraitBounds.ToList();
            foreach(var portrait in refreshed)
            {
                int index=keys.IndexOf(portrait.Key);
                if(index>=0)bounds[index]=portrait.Value;
                else {keys.Add(portrait.Key);bounds.Add(portrait.Value);}
            }
            view.CombatPortraitKeys=keys.ToArray();
            view.CombatPortraitBounds=bounds.ToArray();
        }
        private static Rect ReadCombatPortraitBounds(string path)
        {
            var texture=new Texture2D(2,2);
            try
            {
                if(!texture.LoadImage(System.IO.File.ReadAllBytes(path)))throw new System.IO.IOException("Invalid combat portrait: "+path);
                int left=texture.width,bottom=texture.height,right=-1,top=-1;
                var pixels=texture.GetPixels32();
                for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)if(pixels[y*texture.width+x].a>=26)
                {left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                return right<left?new Rect(0,0,1,1):new Rect((float)left/texture.width,(float)bottom/texture.height,
                    (float)(right-left+1)/texture.width,(float)(top-bottom+1)/texture.height);
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
        private static TextMeshProUGUI Label(string name,Transform parent,string text,float x,float y,float width,float height,int size)
        {
            var value=CrownUiEditor.Text(name,parent,text,x,y,width,height,size);value.color=new Color(.31f,.24f,.15f);return value;
        }
        private static RawImage Texture(string name,Transform parent,string key,float x,float y,float width,float height,Color tint)
        {
            var image=CrownUiEditor.Rect(name,parent,x,y,width,height).gameObject.AddComponent<RawImage>();
            image.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/"+key+".png");image.uvRect=new Rect(.18f,.18f,.64f,.64f);image.color=tint;image.raycastTarget=false;return image;
        }
        private static void AtTop(RectTransform rect) {rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);}
        private static void Top(RectTransform rect,float inset)
        {rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-inset);}
    }
}
