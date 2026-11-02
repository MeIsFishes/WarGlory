using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace HighLevelWar
{
    public static class CrownSetupMapRowUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try{UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);BuildContents();}
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);}
        }
        private static void BuildContents()
        {
            var root=CrownUiEditor.Rect("CrownSetupMapRow",null,0,0,560,44);var v=root.gameObject.AddComponent<CrownSetupMapRowView>();
            v.Selection=CrownUiEditor.Image("Selection",root,0,0,560,44,Color.clear);
            v.Button=CrownUiEditor.Button("Select",root,"",0,0,560);((RectTransform)v.Button.transform).sizeDelta=new Vector2(560,44);
            var hit=(Image)v.Button.targetGraphic;hit.sprite=null;hit.color=Color.white;
            var colors=v.Button.colors;colors.normalColor=Color.clear;colors.highlightedColor=new Color(.3f,.5f,.75f,.18f);colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color(.3f,.5f,.75f,.3f);v.Button.colors=colors;
            v.Name=v.Button.GetComponentInChildren<TextMeshProUGUI>();v.Name.fontSize=22;v.Name.alignment=TextAlignmentOptions.MidlineLeft;
            v.Name.rectTransform.anchorMin=Vector2.zero;v.Name.rectTransform.anchorMax=Vector2.one;v.Name.rectTransform.offsetMin=new Vector2(20,6);v.Name.rectTransform.offsetMax=new Vector2(-128,-6);
            v.Capacity=CrownUiEditor.Text("Capacity",root,"CROWN_TEXT_0939",205,0,118,34,22);v.Capacity.alignment=TextAlignmentOptions.MidlineRight;
            CrownUiEditor.Save(v,"CrownSetupMapRow",true);
        }
    }
}
