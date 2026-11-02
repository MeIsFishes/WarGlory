using UnityEngine;
namespace HighLevelWar
{
    public static class CrownResultPlayerRowUiBuilder
    {
        public static void Build()
        {
            var root=CrownUiEditor.Rect("CrownResultPlayerRow",null,0,0,448,CrownResultPlayerRowController.RowHeight);var view=root.gameObject.AddComponent<CrownResultPlayerRowView>();
            view.Color=CrownUiEditor.Image("Color",root,-211,0,10,42,Color.white);
            view.Flag=CrownUiEditor.Image("Flag",root,-184,0,26,42,Color.white);view.Flag.preserveAspect=true;
            view.Identity=CrownUiEditor.Text("Identity",root,"",28,18,360,36,22);view.Identity.color=CrownUiEditor.Ink;
            view.Result=CrownUiEditor.Text("Result",root,"",28,-18,360,36,22);view.Result.color=CrownUiEditor.Ink;
            CrownUiEditor.Save(view,"CrownResultPlayerRow",true);
        }
    }
}
