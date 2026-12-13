using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownGlobalSkillUiBuilder
    {
        public static void Build()
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root=CrownUiEditor.Rect("CrownGlobalSkill",null,0,0,88,88);
                var view=root.gameObject.AddComponent<CrownGlobalSkillView>();
                var disc=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_AvatarDisc.png");
                if(disc==null)throw new System.InvalidOperationException("Missing global skill mask");
                var ink=new Color32(9,23,44,255);
                var brass=new Color32(160,112,53,255);
                var gold=new Color32(255,215,139,255);
                Image Disk(string name,Transform parent,float size,Color color)
                {
                    var image=CrownUiEditor.Image(name,parent,0,0,size,size,color);
                    image.sprite=disc;
                    return image;
                }
                // Seat the clasp on the visible lower trim, inside the panel sprite's transparent inset.
                CrownUiEditor.Image("Clasp",root,0,48,32,24,brass);
                CrownUiEditor.Image("Inlay",root,0,48,26,20,ink);
                CrownUiEditor.Image("Tongue",root,0,49,6,16,gold);
                CrownUiEditor.Image("Socket",root,0,59,48,6,ink);
                CrownUiEditor.Image("Rail",root,0,59,44,3,gold);
                var mount=CrownUiEditor.Rect("Mount",root,0,0,88,88);
                Disk("Shadow",mount,90,ink);
                Disk("Bezel",mount,86,brass);
                view.Rim=Disk("Rim",mount,83,gold);
                view.Rim.raycastTarget=true;
                view.Select=view.Rim.gameObject.AddComponent<Button>();
                view.Select.targetGraphic=view.Rim;
                view.Select.transition=Selectable.Transition.None;
                view.Hover=view.Rim.gameObject.AddComponent<UiEventListener>();
                Disk("InnerEdge",mount,79,ink);
                var mask=Disk("RoundMask",mount,76,Color.white);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                view.Icon=CrownUiEditor.Image("Icon",mask.transform,0,0,76,76,Color.white);
                view.Shade=Disk("Cooldown",mask.transform,76,new Color(.02f,.04f,.12f,.68f));
                view.Shade.type=Image.Type.Filled;
                view.Shade.fillMethod=Image.FillMethod.Radial360;
                view.Shade.fillOrigin=(int)Image.Origin360.Top;
                view.Shade.fillClockwise=false;
                var stud=CrownUiEditor.Image("Finial",mount,0,-42,12,12,ink);
                stud.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                view.Stud=CrownUiEditor.Image("Jewel",stud.transform,0,0,8,8,gold);
                view.Counter=Disk("Counter",mount,30,ink);
                view.Counter.rectTransform.anchoredPosition=new Vector2(29,-28);
                view.Turns=CrownUiEditor.Text("Turns",view.Counter.transform,"",0,0,28,28,21);
                view.Turns.alignment=TMPro.TextAlignmentOptions.Center;
                view.Turns.enableWordWrapping=false;
                view.Turns.fontStyle=TMPro.FontStyles.Bold;
                CrownUiEditor.Save(view,"CrownGlobalSkill",true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
