using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownResultUiBuilder
    {
        public static void Build()
        {
            var v=CrownUiEditor.Sheet<CrownResultView>("CrownResult","CROWN_TEXT_0910",out var panel,1300,900);
            panel.GetComponentInChildren<TextMeshProUGUI>().alignment=TextAlignmentOptions.Center;
            var backdrop=CrownUiEditor.Image("Backdrop",panel,0,0,1220,686,Color.white);
            backdrop.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_ResultBackdrop.png");
            var banner=CrownUiEditor.Image("ResultBanner",panel,0,250,780,170,Color.white,true);
            v.Result=CrownUiEditor.Text("Result",banner.transform,"",0,0,720,104,40);
            v.Result.alignment=TextAlignmentOptions.Center;
            var mapFrame=CrownUiEditor.Image("FinalMapFrame",panel,-290,-70,600,460,Color.white,true);
            v.FinalMapViewport=CrownUiEditor.Rect("FinalMapViewport",mapFrame.transform,0,0,568,428);
            v.FinalMapViewport.gameObject.AddComponent<RectMask2D>();
            var previewInput=v.FinalMapViewport.gameObject.AddComponent<CanvasGroup>();
            previewInput.blocksRaycasts=false; // Preserve terrain button colors; the preview receives no pointer input.
            var paper=CrownUiEditor.Image("StatisticsPaper",panel,325,-70,500,460,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            v.Stats=CrownUiEditor.Text("Stats",paper.transform,"",0,194,440,42,20);v.Stats.color=CrownUiEditor.Ink;
            RectTransform content;v.PlayerScroll=CrownChoiceUiEditor.Scroll("Players",paper.transform,0,-15,448,362,out content);
            v.Players=content.gameObject.AddComponent<BbxCommon.Ui.UiList>();v.Players.ArragementType=BbxCommon.Ui.UiList.EArrangement.Manual;
            v.Inspect=CrownUiEditor.Button("Inspect",panel,"CROWN_TEXT_0911",-430,-365,250);
            v.Retry=CrownUiEditor.Button("Retry",panel,"CROWN_TEXT_0912",-140,-365,250);
            v.Setup=CrownUiEditor.Button("Setup",panel,"CROWN_TEXT_0913",140,-365,250);
            v.Menu=CrownUiEditor.Button("Menu",panel,"CROWN_TEXT_0914",430,-365,250);
            var retryGraphic=(Image)v.Retry.targetGraphic;retryGraphic.sprite=paper.sprite;retryGraphic.color=new Color(1,.83f,.48f);
            v.Retry.GetComponentInChildren<TextMeshProUGUI>().color=CrownUiEditor.Ink;
            foreach(var text in v.GetComponentsInChildren<TextMeshProUGUI>())text.font=CrownUiEditor.SerifFont();
            CrownUiEditor.Save(v,"CrownResult");
        }
    }
}
