namespace HighLevelWar
{
    public static class CrownPauseUiBuilder
    {
        public static void Build()
        {
            var v=CrownUiEditor.Sheet<CrownPauseView>("CrownPause","CROWN_TEXT_0398",out var panel,760,910);
            var paper=CrownUiEditor.Image("ObjectivePaper",panel,0,278,680,140,UnityEngine.Color.white,true);
            paper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            v.Objective=CrownUiEditor.Text("Objective",panel,"",0,278,620,116,22);v.Objective.color=CrownUiEditor.Ink;
            v.Resume=CrownUiEditor.Button("Resume",panel,"CROWN_TEXT_0900",0,150,560);
            v.Settings=CrownUiEditor.Button("Settings",panel,"CROWN_TEXT_0897",0,60,560);
            v.Menu=CrownUiEditor.Button("Menu",panel,"CROWN_TEXT_0903",0,-30,560);
            v.Surrender=CrownUiEditor.Button("Surrender",panel,"CROWN_TEXT_0151",0,-140,560);
            CrownUiEditor.ConfirmationActions(v.Resume,v.Settings);
            foreach(var button in new[]{v.Menu,v.Surrender})
            {
                ((UnityEngine.RectTransform)button.transform).SetSizeWithCurrentAnchors(UnityEngine.RectTransform.Axis.Vertical,64);
                var label=button.GetComponentInChildren<TMPro.TextMeshProUGUI>();label.fontSize=28;label.fontStyle=TMPro.FontStyles.Bold;label.rectTransform.sizeDelta=new UnityEngine.Vector2(528,56);
            }
            v.Surrender.GetComponentInChildren<TMPro.TextMeshProUGUI>().color=new UnityEngine.Color(1,.62f,.52f);
            CrownUiEditor.Save(v,"CrownPause");
        }
    }
}
