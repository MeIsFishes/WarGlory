using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static partial class CrownBoardUiBuilder
    {
        private static void AddHeroProgression(CrownBoardView v,RectTransform root)
        {
            AddHeroUpgradeTray(v,root);
            v.HeroFeedback=CrownUiEditor.Text("HeroFeedback",root,"",350,444,640,52,22);
            v.HeroFeedback.rectTransform.anchorMin=v.HeroFeedback.rectTransform.anchorMax=Vector2.zero;
            v.HeroFeedback.alignment=TextAlignmentOptions.MidlineLeft;v.HeroFeedback.color=new Color(.95f,.82f,.48f);
            v.HeroFeedback.font=CrownUiEditor.SerifFont();v.HeroFeedback.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();
            v.HeroFeedback.UpdateMeshPadding();v.HeroFeedback.raycastTarget=false;
            v.HeroFeedback.gameObject.SetActive(false);
        }
        public static void UpdateAbilityTrays()
        {
            const string path="Assets/Resources/Crown/UI/CrownBoard.prefab";
            var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CrownBoardView>();
                int skillIndex=view.SkillPanel.GetSiblingIndex(),upgradeIndex=view.HeroUpgradePanel.GetSiblingIndex();
                Object.DestroyImmediate(view.SkillPanel.gameObject);
                Object.DestroyImmediate(view.HeroUpgradePanel.gameObject);
                CrownBattleInteractionUiLayout.AddSkillTray(view,(RectTransform)root.transform);
                view.SkillPanel.SetSiblingIndex(skillIndex);
                AddHeroUpgradeTray(view,(RectTransform)root.transform);
                view.HeroUpgradePanel.SetSiblingIndex(upgradeIndex);
                view.SkillPanel.GetComponent<Image>().color*=CrownUiColors.Panel;
                view.HeroUpgradePanel.GetComponent<Image>().color*=CrownUiColors.Panel;
                CrownUiEditor.LocalizeTexts(view);
                UiApi.EditorOperation.PreInitializeView(view);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void AddHeroUpgradeTray(CrownBoardView v,RectTransform root)
        {
            float contentWidth=CrownHeroUpgradeChoiceView.Columns*CrownHeroUpgradeChoiceView.Width+
                (CrownHeroUpgradeChoiceView.Columns-1)*CrownHeroUpgradeChoiceView.Spacing;
            float contentHeight=CrownHeroUpgradeChoiceView.Height;
            float height=contentHeight+36;
            var panel=CrownUiEditor.Image("HeroUpgradePanel",root,0,0,contentWidth+40,height,Color.white,true);
            panel.raycastTarget=true;panel.pixelsPerUnitMultiplier=12;
            v.HeroUpgradePanel=panel.rectTransform;
            v.HeroUpgradePanel.anchorMin=v.HeroUpgradePanel.anchorMax=Vector2.zero;
            var sidebar=CrownUiEditor.Image("HeroUpgradeSidebar",panel.transform,0,0,36,height-16,Color.white);
            sidebar.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_SideTab.png");
            if(sidebar.sprite==null)throw new System.InvalidOperationException("Missing upgrade sidebar sprite.");
            sidebar.raycastTarget=true;v.HeroUpgradeSidebar=sidebar.rectTransform;
            v.HeroUpgradeSidebar.anchorMin=v.HeroUpgradeSidebar.anchorMax=new Vector2(0,.5f);
            v.HeroUpgradeSidebar.pivot=new Vector2(1,.5f);
            var title=CrownUiEditor.Text("Title",sidebar.transform,"CROWN_HERO_UPGRADE_TITLE",-1,0,28,100,20);
            title.alignment=TextAlignmentOptions.Center;title.enableWordWrapping=false;title.lineSpacing=-10;
            v.HeroUpgradePoints=CrownUiEditor.Text("Points",panel.transform,"",0,height*.5f-17,contentWidth,20,19);
            v.HeroUpgradePoints.color=new Color(.95f,.82f,.48f);
            v.HeroUpgradePoints.alignment=TextAlignmentOptions.MidlineRight;
            var viewport=CrownUiEditor.Rect("Viewport",panel.transform,0,-10,contentWidth,contentHeight);v.HeroUpgradeViewport=viewport;
            viewport.gameObject.AddComponent<RectMask2D>();
            var input=viewport.gameObject.AddComponent<Image>();input.color=Color.clear;input.raycastTarget=true;
            var content=CrownUiEditor.Rect("HeroUpgrades",viewport,0,0,contentWidth,contentHeight);
            content.anchorMin=content.anchorMax=new Vector2(0,.5f);content.pivot=new Vector2(0,.5f);
            v.HeroUpgrades=content.gameObject.AddComponent<UiList>();v.HeroUpgrades.ArragementType=UiList.EArrangement.Manual;
            v.HeroUpgradePanel.gameObject.SetActive(false);
        }
    }
}
