using UnityEngine;

namespace HighLevelWar
{
    public static class CrownGlobalBonusIconUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownGlobalBonusIcon",null,0,0,56,56);
            var view=root.gameObject.AddComponent<CrownGlobalBonusIconView>();
            view.Icon=CrownUiEditor.Image("Icon",root,0,0,52,52,Color.white);
            view.Icon.preserveAspect=true;
            CrownUiEditor.Save(view,"CrownGlobalBonusIcon",true);
        }
    }
}
