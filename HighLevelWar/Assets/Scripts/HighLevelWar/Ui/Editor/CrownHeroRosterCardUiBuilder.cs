using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public static class CrownHeroRosterCardUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownHeroRosterCard",null,0,0,392,88);
            var view=root.gameObject.AddComponent<CrownHeroRosterCardView>();
            view.Select=CrownUiEditor.Button("Select",root,"",0,0,392);((RectTransform)view.Select.transform).sizeDelta=new Vector2(392,88);
            view.Portrait=CrownUiEditor.Image("Portrait",root,-148,0,76,76,Color.white);view.Portrait.preserveAspect=true;
            var check=CrownUiEditor.Image("RecruitedCheck",root,-123,-24,26,26,new Color(.08f,.23f,.17f));view.RecruitedCheck=check.gameObject;
            var shortStroke=CrownUiEditor.Image("ShortStroke",check.transform,-5,-1,5,12,new Color(.65f,1,.69f));shortStroke.rectTransform.localRotation=Quaternion.Euler(0,0,40);
            var longStroke=CrownUiEditor.Image("LongStroke",check.transform,3,2,5,20,new Color(.65f,1,.69f));longStroke.rectTransform.localRotation=Quaternion.Euler(0,0,-40);
            view.Name=CrownUiEditor.Text("Name",root,"",-7,18,170,32,26);
            view.Title=CrownUiEditor.Text("Title",root,"",134,18,100,32,22);
            view.Status=CrownUiEditor.Text("Status",root,"",48,-20,280,28,18);
            foreach(var text in new[]{view.Name,view.Title,view.Status}){text.enableAutoSizing=true;text.fontSizeMin=12;text.fontSizeMax=text.fontSize;text.enableWordWrapping=false;text.overflowMode=TMPro.TextOverflowModes.Ellipsis;text.raycastTarget=false;}
            view.Hover=root.gameObject.AddComponent<UiEventListener>();CrownUiEditor.Save(view,"CrownHeroRosterCard",true);
        }
    }
}
