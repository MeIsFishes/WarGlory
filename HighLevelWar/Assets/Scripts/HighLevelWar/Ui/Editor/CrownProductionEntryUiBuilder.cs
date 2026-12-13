using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownProductionEntryUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownProductionEntry",null,0,0,192,52);
            root.anchorMin=Vector2.zero;
            root.anchorMax=Vector2.one;
            root.offsetMin=root.offsetMax=Vector2.zero;
            var view=root.gameObject.AddComponent<CrownProductionEntryView>();
            view.HitArea=root.gameObject.AddComponent<Image>();
            view.HitArea.color=Color.clear;
            view.Hover=root.gameObject.AddComponent<UiEventListener>();
            view.Hover.ForwardScrollDrag=true;
            view.Frame=CrownUiEditor.Image("Frame",root,0,0,50,50,new Color(.39f,.26f,.12f));
            view.Frame.rectTransform.anchorMin=view.Frame.rectTransform.anchorMax=new Vector2(0,1);
            var icon=CrownUiEditor.Rect("Icon",view.Frame.transform,0,0,48,48);
            icon.anchorMin=Vector2.zero;icon.anchorMax=Vector2.one;icon.sizeDelta=new Vector2(-3,-3);
            view.Icon=icon.gameObject.AddComponent<RawImage>();
            view.Icon.raycastTarget=false;
            view.Label=Text(root,"Label",19);
            view.Label.spriteAsset=AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(CrownAttributeTooltipUiBuilder.MapIconsPath);
            view.Description=Text(root,"Description",18);
            view.Description.color=new Color(.32f,.23f,.14f);
            view.SkillRange=CrownUiEditor.SkillRange(root);
            CrownUiEditor.Save(view,"CrownProductionEntry",true);
        }

        private static TextMeshProUGUI Text(Transform parent,string name,int size)
        {
            var text=CrownUiEditor.Text(name,parent,"",0,0,180,40,size);
            text.color=CrownUiEditor.Ink;
            text.enableAutoSizing=false;
            text.alignment=TextAlignmentOptions.TopLeft;
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=text.rectTransform.pivot=new Vector2(0,1);
            return text;
        }
    }
}
