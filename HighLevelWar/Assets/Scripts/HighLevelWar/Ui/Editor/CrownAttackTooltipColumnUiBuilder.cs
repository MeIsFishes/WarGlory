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
                view.Name=CrownUiEditor.Text("Name",root,"",0,0,400,36,24);
                view.Basic=CrownUiEditor.Text("Basic",root,"",0,-52,400,140,22);
                view.Sources=CrownUiEditor.Text("Sources",root,"",0,-208,400,160,22);
                foreach(var text in new[]{view.Name,view.Basic,view.Sources})
                {
                    text.font=CrownUiEditor.SerifFont();text.fontStyle=FontStyles.Normal;text.alignment=TextAlignmentOptions.TopLeft;
                    text.rectTransform.anchorMin=text.rectTransform.anchorMax=text.rectTransform.pivot=new Vector2(.5f,1);
                }
                view.Name.fontStyle=FontStyles.Bold;view.Name.enableWordWrapping=false;
                view.Name.enableAutoSizing=true;view.Name.fontSizeMin=16;view.Name.fontSizeMax=24;
                view.Sources.color=new Color(.81f,.79f,.70f);
                view.Divider=CrownUiEditor.Image("Divider",root,-216,0,3,400,Color.white);
                view.Divider.sprite=AssetDatabase.LoadAllAssetsAtPath(CrownAttributeTooltipUiBuilder.DividerPath).OfType<Sprite>().Single();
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
