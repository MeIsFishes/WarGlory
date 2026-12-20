using BbxCommon.Ui;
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
            var root=CrownUiEditor.Rect("CrownResult",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownResultView>();
            v.DefaultShow=false;
            v.Report=root.gameObject.AddComponent<CanvasGroup>();
            var backdrop=CrownUiEditor.Image("Backdrop",root,0,0,1920,1080,Color.white);
            backdrop.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_ResultBackdrop.png");
            v.Tint=CrownUiEditor.Image("Shade",root,0,0,1920,1080,new Color(.02f,.07f,.14f,.77f));
            v.Tint.raycastTarget=true;
            v.LeftFlag=CrownUiEditor.Image("LeftFlag",root,-427,412,190,284,Color.white);
            v.RightFlag=CrownUiEditor.Image("RightFlag",root,427,412,190,284,Color.white);
            v.LeftFlag.preserveAspect=v.RightFlag.preserveAspect=true;
            v.Laurel=CrownUiEditor.Image("Laurel",root,0,364,521,161,new Color(1,.8f,.45f));
            v.Laurel.gameObject.AddComponent<UiCrownLaurel>();
            v.Meta=Heading("MapRound",462,612,40,25);
            v.Result=Heading("Verdict",362,352,144,106);
            v.Result.fontStyle=FontStyles.Bold;
            v.Result.characterSpacing=8;
            v.Reason=Heading("Reason",258,1420,68,30);
            var frame=CrownUiEditor.Image("ReportFrame",root,0,-71,1608,487,Color.white,true);
            frame.pixelsPerUnitMultiplier=12;
            var map=CrownUiEditor.Image("Map",root,-494,-71,547,415,new Color(.07f,.11f,.17f));
            map.raycastTarget=true;
            v.Map=map.gameObject.AddComponent<Button>();
            v.Map.transition=Selectable.Transition.None;
            v.FinalMapViewport=CrownUiEditor.Rect("FinalMapViewport",map.transform,0,29,543,352);
            v.FinalMapViewport.gameObject.AddComponent<RectMask2D>();
            v.FinalMapViewport.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            var mapTitle=CrownUiEditor.Text("FinalMap",map.transform,"CROWN_REPORT_MAP",0,-177,520,52,25);
            mapTitle.alignment=TextAlignmentOptions.Center;
            var paper=CrownUiEditor.Image("StatisticsPaper",root,294,-71,970,437,Color.white,true);
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            paper.pixelsPerUnitMultiplier=12;
            var title=Ink("Report","CROWN_REPORT_TITLE",-205,148,448,55,42);
            title.fontStyle=FontStyles.Bold;title.alignment=TextAlignmentOptions.MidlineLeft;
            v.Stats=Ink("Stats","",221,148,414,48,23);
            v.Stats.alignment=TextAlignmentOptions.MidlineRight;
            CrownUiEditor.Image("Rule",paper.transform,0,106,850,2,new Color(.40f,.29f,.13f,.72f));
            Ink("Participant","CROWN_REPORT_PLAYER",-266,77,290,44,22);
            Ink("Recruited","CROWN_REPORT_RECRUITED",-48,77,118,44,22);
            Ink("Lost","CROWN_REPORT_LOST",76,77,118,44,22);
            Ink("Captured","CROWN_REPORT_CAPTURED",200,77,118,44,22);
            Ink("Status","CROWN_REPORT_STATUS",338,77,150,44,22);
            CrownUiEditor.Image("RuleBottom",paper.transform,0,49,850,1,new Color(.40f,.29f,.13f,.72f));
            v.PlayerScroll=CrownChoiceUiEditor.Scroll("Players",paper.transform,0,-63,864,218,out var content);
            v.Players=content.gameObject.AddComponent<UiList>();
            v.Players.ArragementType=UiList.EArrangement.Manual;
            v.Menu=Action("Menu","CROWN_TEXT_0903",-689,-414,242,78,26);
            v.Setup=Action("Setup","CROWN_TEXT_0913",-13,-414,288,87,28);
            v.Inspect=Action("Inspect","CROWN_TEXT_0911",292,-414,288,87,28);
            v.Retry=Action("Retry","CROWN_TEXT_0912",631,-414,358,101,31);
            CrownUiEditor.Save(v,"CrownResult");

            TextMeshProUGUI Heading(string name,float y,float width,float height,int size)
            {
                var t=CrownUiEditor.Text(name,root,"",0,y,width,height,size);
                t.alignment=TextAlignmentOptions.Center;
                t.enableAutoSizing=true;t.fontSizeMin=size*.52f;t.fontSizeMax=size;
                return t;
            }
            TextMeshProUGUI Ink(string name,string key,float x,float y,float w,float h,int size)
            {
                var t=CrownUiEditor.Text(name,paper.transform,key,x,y,w,h,size);
                t.color=CrownUiEditor.Ink;t.alignment=TextAlignmentOptions.Center;
                return t;
            }
            Button Action(string name,string key,float x,float y,float w,float h,int size)
            {
                var button=CrownUiEditor.Button(name,root,key,x,y,w);
                ((RectTransform)button.transform).sizeDelta=new Vector2(w,h);
                button.GetComponentInChildren<TextMeshProUGUI>().fontSize=size;
                return button;
            }
        }
    }
}
