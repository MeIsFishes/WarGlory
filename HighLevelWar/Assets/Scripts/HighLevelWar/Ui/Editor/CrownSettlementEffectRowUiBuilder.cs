using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownSettlementEffectRowUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temp=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temp);
                var root=CrownUiEditor.Rect("CrownSettlementEffectRow",null,0,0,242,104);var v=root.gameObject.AddComponent<CrownSettlementEffectRowView>();
                v.Selection=CrownUiEditor.Image("Selection",root,0,0,242,104,Color.white);v.Selection.raycastTarget=true;
                v.Select=v.Selection.gameObject.AddComponent<Button>();v.Select.targetGraphic=v.Selection;
                v.Name=CrownUiEditor.Text("Name",root,"",8,26,142,34,23);v.Name.richText=false;v.Name.color=CrownUiEditor.Ink;v.Name.fontStyle=TMPro.FontStyles.Bold;
                v.Details=CrownUiEditor.Text("Details",root,"",-16,-22,210,46,20);v.Details.richText=false;v.Details.color=CrownUiEditor.Ink;
                v.ResourceIcon=CrownUiEditor.Rect("ResourceIcon",root,-96,26,30,30).gameObject.AddComponent<RawImage>();v.ResourceIcon.raycastTarget=false;
                v.ResourceIcon.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
                v.Delete=CrownEditorSkin.Button("Delete",root,"×",101,27,30);((RectTransform)v.Delete.transform).sizeDelta=new Vector2(30,32);
                CrownUiEditor.Save(v,"CrownSettlementEffectRow",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temp,true);}
        }
    }
}
