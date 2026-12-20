using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownTechnologyCardUiBuilder
    {
        public static void Build()
        {
            var root=CrownUiEditor.Rect("CrownTechnologyCard",null,0,0,124,104);
            var v=root.gameObject.AddComponent<CrownTechnologyCardView>();
            var background=CrownUiEditor.Image("HitArea",root,0,0,124,104,Color.clear);background.raycastTarget=true;
            v.Select=background.gameObject.AddComponent<Button>();v.Select.targetGraphic=background;
            var frame=CrownUiEditor.Image("Frame",root,0,12,80,80,new Color(.58f,.43f,.22f));
            v.Selection=frame.gameObject.AddComponent<Outline>();v.Selection.effectColor=new Color(1,.76f,.32f);v.Selection.effectDistance=new Vector2(2,-2);v.Selection.enabled=false;
            CrownUiEditor.Image("IconBackground",root,0,12,76,76,new Color(.043f,.129f,.251f));
            v.Icon=CrownUiEditor.Image("Icon",root,0,12,76,76,Color.white);v.Icon.preserveAspect=true;
            v.Hover=background.gameObject.AddComponent<UiEventListener>();
            v.Hover.ForwardScrollDrag=true;
            v.LockMask=CrownUiEditor.Image("LockMask",root,0,12,80,80,new Color(.18f,.18f,.18f,.7f));
            v.Lock=CrownUiEditor.Rect("Lock",root,0,12,30,36).gameObject.AddComponent<RawImage>();
            v.Lock.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_Icon_Lock.png");v.Lock.raycastTarget=false;
            v.Hourglass=CrownUiEditor.Rect("Hourglass",root,34,44,22,26).gameObject.AddComponent<RawImage>();
            v.Hourglass.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_Icon_Hourglass.png");v.Hourglass.raycastTarget=false;
            v.CompletedMark=CrownUiEditor.Rect("Completed",root,34,44,28,28);
            var shortStroke=CrownUiEditor.Image("Short",v.CompletedMark,-7,-4,6,17,new Color(.3f,.9f,.4f));shortStroke.rectTransform.localRotation=Quaternion.Euler(0,0,42);
            var longStroke=CrownUiEditor.Image("Long",v.CompletedMark,4,0,6,30,new Color(.3f,.9f,.4f));longStroke.rectTransform.localRotation=Quaternion.Euler(0,0,-38);
            v.Name=CrownUiEditor.Text("Name",root,"",0,-40,116,28,20);v.Name.fontStyle=FontStyles.Bold;v.Name.alignment=TextAlignmentOptions.Center;v.Name.color=CrownUiEditor.Ink;
            foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>()){text.font=CrownUiEditor.SerifFont();text.raycastTarget=false;}
            const string materialPath="Assets/Resources/Crown/UI/CrownTechnologyGrayscale.mat";
            v.Grayscale=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(v.Grayscale==null){v.Grayscale=new Material(Shader.Find("Crown/UI Grayscale"));AssetDatabase.CreateAsset(v.Grayscale,materialPath);}
            v.Select.transition=Selectable.Transition.None;
            v.Focus=v.Select.gameObject.AddComponent<UiPreviewFocus>();
            CrownUiEditor.Save(v,"CrownTechnologyCard",true);
        }
    }
}
