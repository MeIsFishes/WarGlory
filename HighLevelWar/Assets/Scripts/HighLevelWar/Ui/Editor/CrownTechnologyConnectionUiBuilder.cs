using UnityEngine;
namespace HighLevelWar
{
    public static class CrownTechnologyConnectionUiBuilder
    {
        public static void Build()
        {
            var image=CrownUiEditor.Image("CrownTechnologyConnection",null,0,0,1,2,new Color(.42f,.32f,.18f));
            var view=image.gameObject.AddComponent<CrownTechnologyConnectionView>();view.Line=image;
            CrownUiEditor.Save(view,"CrownTechnologyConnection",true);
        }
    }
}
