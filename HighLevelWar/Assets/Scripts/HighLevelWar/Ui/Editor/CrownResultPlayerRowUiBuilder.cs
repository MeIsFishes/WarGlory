using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownResultPlayerRowUiBuilder
    {
        public static void Build()
        {
            var root=CrownUiEditor.Rect("CrownResultPlayerRow",null,0,0,840,CrownResultPlayerRowController.RowHeight);
            var view=root.gameObject.AddComponent<CrownResultPlayerRowView>();
            view.Color=CrownUiEditor.Image("Color",root,-416,0,5,54,Color.white);
            view.Flag=CrownUiEditor.Image("Flag",root,-376,0,50,62,Color.white);
            view.Flag.preserveAspect=true;
            view.Identity=Cell("Identity",-229,16,224,24);
            view.Team=Cell("Team",-229,-17,224,18);
            view.Identity.alignment=view.Team.alignment=TextAlignmentOptions.MidlineLeft;
            view.Identity.richText=false;
            view.Recruited=Cell("Recruited",-48,0,108,25);
            view.Lost=Cell("Lost",76,0,108,25);
            view.Captured=Cell("Captured",200,0,108,25);
            view.Result=Cell("Status",338,0,152,22);
            CrownUiEditor.Image("Divider",root,0,-40,840,1,new Color(.32f,.21f,.12f,.32f));
            CrownUiEditor.Save(view,"CrownResultPlayerRow",true);

            TextMeshProUGUI Cell(string name,float x,float y,float width,int size)
            {
                var text=CrownUiEditor.Text(name,root,"",x,y,width,34,size);
                text.color=CrownUiEditor.Ink;text.alignment=TextAlignmentOptions.Center;
                text.enableWordWrapping=false;text.overflowMode=TextOverflowModes.Ellipsis;
                return text;
            }
        }
    }
}
