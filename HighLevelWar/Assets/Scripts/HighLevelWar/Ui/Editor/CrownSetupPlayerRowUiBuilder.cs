using UnityEngine;
using BbxCommon.Ui;
using TMPro;
namespace HighLevelWar
{
    public static class CrownSetupPlayerRowUiBuilder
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
            var root=CrownUiEditor.Rect("CrownSetupPlayerRow",null,0,0,1120,48);var v=root.gameObject.AddComponent<CrownSetupPlayerRowView>();
            v.Number=CrownUiEditor.Text("Number",root,"CROWN_TEXT_0940",-504,0,100,36,24);v.Number.color=CrownUiEditor.Ink;
            v.Control=CrownChoiceUiEditor.Choice("Control",root,-338,0,220);
            var identity=CrownUiEditor.Rect("Identity",root,0,0,1120,48);v.Identity=identity.gameObject.AddComponent<CanvasGroup>();
            v.Faction=CrownChoiceUiEditor.Choice("Faction",identity,-47,0,194);v.Color=CrownChoiceUiEditor.Choice("Color",identity,138,0,68);v.Team=CrownChoiceUiEditor.Choice("Team",identity,345,0,170);
            Object.DestroyImmediate(v.Color.Label.gameObject);v.Color.Label=null;
            ((RectTransform)v.Color.transform).sizeDelta=new Vector2(68,48);
            ((UnityEngine.UI.Image)v.Color.Button.targetGraphic).pixelsPerUnitMultiplier=24;
            v.Color.PopupHorizontalInset=6;
            v.Color.Icon.rectTransform.anchoredPosition=new Vector2(-8,0);v.Color.Icon.rectTransform.sizeDelta=new Vector2(16,16);
            v.Color.Arrow.rectTransform.anchorMin=v.Color.Arrow.rectTransform.anchorMax=new Vector2(1,0);
            v.Color.Arrow.rectTransform.anchoredPosition=new Vector2(-24,20.2f);v.Color.Arrow.rectTransform.sizeDelta=new Vector2(8,14);
            v.Color.Arrow.enableAutoSizing=false;v.Color.Arrow.fontSize=8;
            v.Spawn=CrownUiEditor.Text("Spawn",identity,"1",490,0,110,36,22);v.Spawn.alignment=TextAlignmentOptions.Center;v.Spawn.color=CrownUiEditor.Ink;
            v.ResourceLevelGroup=CrownUiEditor.Rect("ResourceLevel",root,-187,0,78,42);
            v.ResourceLevel=CrownUiEditor.Text("Value",v.ResourceLevelGroup,"0",0,0,34,40,24);
            v.ResourceLevel.alignment=TextAlignmentOptions.Center;v.ResourceLevel.color=CrownUiEditor.Ink;
            v.IncreaseLevel=CrownScrollbarSkin.Arrow(v.ResourceLevelGroup,"Increase",false,true);
            v.DecreaseLevel=CrownScrollbarSkin.Arrow(v.ResourceLevelGroup,"Decrease",false,false);
            v.IncreaseLevelHover=v.IncreaseLevel.gameObject.AddComponent<UiEventListener>();
            v.DecreaseLevelHover=v.DecreaseLevel.gameObject.AddComponent<UiEventListener>();
            v.IncreaseLevelHover.ForwardScrollDrag=v.DecreaseLevelHover.ForwardScrollDrag=true;
            v.Error=CrownUiEditor.Text("Error",root,"",-555,0,20,32,24);v.Error.color=new Color(.55f,.12f,.08f);
            CrownUiEditor.Save(v,"CrownSetupPlayerRow",true);
        }
    }
}
