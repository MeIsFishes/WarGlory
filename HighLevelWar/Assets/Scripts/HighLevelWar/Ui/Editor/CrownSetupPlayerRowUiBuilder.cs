using UnityEngine;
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
            v.Faction=CrownChoiceUiEditor.Choice("Faction",identity,-100,0,220);v.Color=CrownChoiceUiEditor.Choice("Color",identity,138,0,220);v.Team=CrownChoiceUiEditor.Choice("Team",identity,345,0,170);
            Object.DestroyImmediate(v.Color.Label.gameObject);v.Color.Label=null;
            v.Spawn=CrownUiEditor.Text("Spawn",identity,"1",490,0,110,36,22);v.Spawn.alignment=TextAlignmentOptions.Center;v.Spawn.color=CrownUiEditor.Ink;
            v.Error=CrownUiEditor.Text("Error",root,"",-555,0,20,32,24);v.Error.color=new Color(.55f,.12f,.08f);
            CrownUiEditor.Save(v,"CrownSetupPlayerRow",true);
        }
    }
}
