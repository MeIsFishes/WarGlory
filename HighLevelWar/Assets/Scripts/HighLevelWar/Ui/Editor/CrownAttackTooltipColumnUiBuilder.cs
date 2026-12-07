using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownAttackTooltipColumnUiBuilder
    {
        public static void Build()
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                var root=CrownUiEditor.Rect("CrownAttackTooltipColumn",null,0,0,400,400);
                var view=root.gameObject.AddComponent<CrownAttackTooltipColumnView>();
                root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;
                root.offsetMin=root.offsetMax=Vector2.zero;
                view.Body=CrownUiEditor.Text("Body",root,"",0,0,400,140,22);
                view.Body.color=CrownUiColors.Ink;
                view.Body.alignment=TextAlignmentOptions.TopLeft;
                var topLeft=new Vector2(0,1);
                view.Body.rectTransform.anchorMin=view.Body.rectTransform.anchorMax=view.Body.rectTransform.pivot=topLeft;
                view.Body.rectTransform.anchoredPosition=Vector2.zero;
                view.Value=CrownUiEditor.Text("Value",root,"",0,0,160,140,22);
                view.Value.color=CrownUiColors.Ink;
                view.Value.alignment=TextAlignmentOptions.MidlineRight;
                var topRight=new Vector2(1,1);
                view.Value.rectTransform.anchorMin=view.Value.rectTransform.anchorMax=view.Value.rectTransform.pivot=topRight;
                view.Value.rectTransform.anchoredPosition=Vector2.zero;
                view.Value.gameObject.SetActive(false);

                view.RollArrow=CrownUiEditor.Image("RollArrow",root,0,0,22,18,Color.white);
                view.RollArrow.gameObject.AddComponent<UiCombatRollIcon>();
                var arrow=view.RollArrow.rectTransform;
                arrow.anchorMin=arrow.anchorMax=topLeft;
                arrow.pivot=new Vector2(0,.5f);
                arrow.anchoredPosition=new Vector2(0,-13);
                arrow.gameObject.SetActive(false);

                view.PageDivider=CrownUiEditor.Image("PageDivider",root,0,0,3,400,Color.white);
                view.PageDivider.sprite=AssetDatabase.LoadAllAssetsAtPath(CrownAttributeTooltipUiBuilder.DividerPath).OfType<Sprite>().Single();
                var vertical=view.PageDivider.rectTransform;
                vertical.anchorMin=vertical.anchorMax=topLeft;vertical.pivot=new Vector2(.5f,1);
                vertical.anchoredPosition=new Vector2(-CrownAttributeTooltipController.PageGap*.5f,0);

                view.SectionDivider=CrownUiEditor.Image("SectionDivider",root,0,0,400,1,new Color(.42f,.32f,.18f,.6f));
                var horizontal=view.SectionDivider.rectTransform;
                horizontal.anchorMin=horizontal.anchorMax=topLeft;horizontal.pivot=new Vector2(0,.5f);
                horizontal.anchoredPosition=new Vector2(0,CrownAttributeTooltipController.SectionGap*.5f);

                var track=CrownUiEditor.Image("GaugeTrack",root,0,0,400,10,CrownBattleInteractionUiLayout.VitalTrackColor);
                track.raycastTarget=false;
                view.GaugeTrack=track.rectTransform;
                view.GaugeTrack.anchorMin=new Vector2(0,.5f);
                view.GaugeTrack.anchorMax=new Vector2(1,.5f);
                view.GaugeTrack.sizeDelta=new Vector2(0,10);

                var fill=CrownUiEditor.Image("GaugeFill",view.GaugeTrack,0,0,0,0,CrownShieldBar.Universal);
                fill.raycastTarget=false;
                view.GaugeFill=fill.rectTransform;
                view.GaugeFill.anchorMin=Vector2.zero;
                view.GaugeFill.anchorMax=Vector2.one;
                view.GaugeFill.offsetMin=Vector2.one;
                view.GaugeFill.offsetMax=-Vector2.one;
                view.GaugeTrack.gameObject.SetActive(false);
                CrownUiEditor.Save(view,"CrownAttackTooltipColumn",true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
    }
}
