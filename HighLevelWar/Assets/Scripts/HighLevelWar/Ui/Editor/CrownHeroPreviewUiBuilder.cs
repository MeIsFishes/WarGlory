using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownHeroPreviewUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownHeroPreview",null,0,0,1920,1080);
            var view=root.gameObject.AddComponent<CrownHeroPreviewView>();
            view.DefaultShow=false;
            var frame=CrownUiEditor.Image("Panel",root,0,0,CrownHeroPreviewController.Width,872,Color.white,true);
            frame.pixelsPerUnitMultiplier=12;
            frame.raycastTarget=true;
            view.Panel=frame.rectTransform;
            view.Fade=frame.gameObject.AddComponent<CanvasGroup>();
            var paper=CrownUiEditor.Image("DetailPaper",view.Panel,0,0,840,860,Color.white,true);
            paper.rectTransform.anchorMin=Vector2.zero;
            paper.rectTransform.anchorMax=Vector2.one;
            paper.rectTransform.offsetMin=Vector2.one*6;
            paper.rectTransform.offsetMax=-Vector2.one*6;
            CrownRecruitDetailUiParts.BuildBody(view,paper);
            view.Status=CrownUiEditor.Text("Status",paper.transform,"",0,94,780,32,18);
            view.Status.rectTransform.anchorMin=view.Status.rectTransform.anchorMax=new Vector2(.5f,0);
            view.Status.color=new Color(.55f,.23f,.12f);
            foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))text.font=CrownUiEditor.SerifFont();
            CrownUiEditor.Save(view,"CrownHeroPreview");
        }
    }
}
