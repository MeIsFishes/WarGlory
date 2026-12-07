using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownSkillCostBadgeUiBuilder
    {
        public static void Build()
        {
            var original=SceneManager.GetActiveScene();
            var temporary=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(temporary);
                var root=CrownUiEditor.Rect("CrownSkillCostBadge",null,0,0,30,30);
                var view=root.gameObject.AddComponent<CrownSkillCostBadgeView>();
                view.Icon=CrownUiEditor.Rect("Icon",root,0,0,30,30).gameObject.AddComponent<RawImage>();
                view.Icon.raycastTarget=false;
                view.Amount=CrownUiEditor.Text("Amount",root,"",0,0,26,26,18);
                view.Amount.font=CrownUiEditor.SerifFont();
                view.Amount.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();
                view.Amount.color=Color.white;
                view.Amount.alignment=TextAlignmentOptions.Center;
                view.Amount.enableWordWrapping=false;
                view.Amount.enableAutoSizing=true;
                view.Amount.fontSizeMin=8;
                view.Amount.fontSizeMax=18;
                view.Amount.raycastTarget=false;
                view.Amount.UpdateMeshPadding();
                CrownUiEditor.Save(view,"CrownSkillCostBadge",true);
            }
            finally
            {
                SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(temporary,true);
            }
        }
    }
}
