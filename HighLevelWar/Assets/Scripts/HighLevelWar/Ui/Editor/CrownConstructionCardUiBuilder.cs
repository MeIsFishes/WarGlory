using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownConstructionCardUiBuilder
    {
        internal const int IconSize=52;

        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=SceneManager.GetActiveScene();var temp=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(temp);
                var root=CrownUiEditor.Rect("CrownConstructionCard",null,0,0,280,64);var v=root.gameObject.AddComponent<CrownConstructionCardView>();
                v.Surface=root.gameObject.AddComponent<UnityEngine.UI.Image>();v.Action=root.gameObject.AddComponent<UnityEngine.UI.Button>();v.Action.targetGraphic=v.Surface;
                CrownEditorSkin.StyleMenuRow(v.Action);v.Hover=root.gameObject.AddComponent<UiEventListener>();v.Hover.ForwardScrollDrag=true;
                v.Model=CrownUiEditor.Image("Model",root,-110,0,IconSize,IconSize,Color.white);v.Model.preserveAspect=true;v.Model.raycastTarget=false;
                v.LockMask=CrownUiEditor.Image("LockMask",root,-110,0,IconSize,IconSize,new Color(.18f,.18f,.18f,.72f));
                v.LockIcon=CrownUiEditor.Rect("Lock",root,-110,0,16,20).gameObject.AddComponent<RawImage>();
                v.LockIcon.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_Icon_Lock.png");
                v.LockIcon.raycastTarget=v.LockMask.raycastTarget=false;
                v.LockIcon.enabled=v.LockMask.enabled=false;
                v.Title=Label("Title",root,9,28,20,CrownUiEditor.Ink);v.Title.fontStyle=FontStyles.Bold;
                v.Status=Label("Status",root,-16,20,14,new Color(.4f,.39f,.32f));
                v.FoodCost=AddResourceValue("Food",root,0,0,0);
                v.GoldCost=AddResourceValue("Gold",root,0,0,1);
                foreach(var price in new[]{v.FoodCost,v.GoldCost})
                {
                    var row=(RectTransform)price.transform.parent;
                    row.anchorMin=row.anchorMax=new Vector2(1,.5f);
                    row.anchoredPosition=new Vector2(-42,0);
                    row.gameObject.SetActive(false);
                }
                var line=CrownUiEditor.Image("Divider",root,0,0,280,1,new Color(.45f,.36f,.21f,.22f));
                line.rectTransform.anchorMin=line.rectTransform.anchorMax=new Vector2(.5f,0);
                line.rectTransform.anchoredPosition=new Vector2(0,1);
                line.raycastTarget=false;
                CrownUiEditor.Save(v,"CrownConstructionCard",true);
            }
            finally{SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(temp,true);}
        }

        private static TextMeshProUGUI Label(string name,RectTransform root,float y,float height,int size,Color color)
        {
            var label=CrownUiEditor.Text(name,root,"",0,y,210,height,size);
            var rect=label.rectTransform;
            rect.anchorMin=new Vector2(0,.5f);rect.anchorMax=new Vector2(1,.5f);
            rect.offsetMin=new Vector2(60,y-height/2);rect.offsetMax=new Vector2(-6,y+height/2);
            label.color=color;label.richText=false;label.raycastTarget=false;
            label.enableAutoSizing=false;
            label.alignment=TextAlignmentOptions.MidlineLeft;
            return label;
        }

        internal static TextMeshProUGUI AddResourceValue(string name,Transform parent,float x,float y,int cell)
        {
            const string atlasPath="Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png";
            var row=CrownUiEditor.Rect(name,parent,x,y,78,28);
            var icon=CrownUiEditor.Rect("Icon",row,-26,0,26,26).gameObject.AddComponent<RawImage>();
            icon.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
            icon.uvRect=new Rect(cell/3f,0,1f/3f,1);icon.raycastTarget=false;
            var amount=CrownUiEditor.Text("Amount",row,"",14,0,46,28,22);
            amount.color=new Color(.31f,.26f,.19f);
            amount.enableWordWrapping=false;amount.raycastTarget=false;
            amount.alignment=TextAlignmentOptions.MidlineLeft;
            return amount;
        }
    }
}
