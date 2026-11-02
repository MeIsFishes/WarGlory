using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitBonusGroupUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnitBonusGroup",null,0,0,940,288);
            var view=root.gameObject.AddComponent<CrownUnitBonusGroupView>();
            view.Headquarters=CrownUiEditor.Image("Headquarters",root,-350,34,218,164,Color.white);view.Headquarters.preserveAspect=true;
            view.Name=CrownUnitBonusUiParts.Text("Name",root,"",-350,-68,220,42,29,true,true);view.Name.fontStyle=TMPro.FontStyles.Bold;
            var badge=CrownUiEditor.Image("TierBadge",root,-350,-115,132,42,Color.white,true);
            badge.pixelsPerUnitMultiplier=8;
            view.Tier=CrownUnitBonusUiParts.Text("Tier",badge.transform,"",0,0,116,38,23,false,true);
            var rows=CrownUiEditor.Rect("Rows",root,130,0,660,288);view.Rows=rows.gameObject.AddComponent<UiList>();view.Rows.ArragementType=UiList.EArrangement.Manual;
            view.Divider=CrownUiEditor.Image("Divider",root,0,-143,912,2,new Color(.4f,.29f,.12f,.4f)).rectTransform;
            CrownUiEditor.Save(view,"CrownUnitBonusGroup",true);
        }
    }
}
