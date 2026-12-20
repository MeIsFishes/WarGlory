using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownSettingsUiBuilder
    {
        public static void Build()
        {
            var v=CrownUiEditor.Sheet<CrownSettingsView>("CrownSettings","CROWN_TEXT_0897",out var panel,1700,1000);
            panel.GetComponentInChildren<TextMeshProUGUI>().alignment=TextAlignmentOptions.Center;
            var backdrop=CrownUiEditor.Image("Landscape",panel,0,-28,1600,780,Color.white);
            backdrop.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_ResultBackdrop.png");
            v.FactionEmblems=new Image[2];
            for(int i=0;i<2;i++)
            {
                var flag=CrownUiEditor.Image("FactionFlag"+i,panel,i==0?-745:745,420,80,105,Color.white);
                flag.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Flag_"+(i==0?"Empire":"Republic")+".png");flag.preserveAspect=true;
                v.FactionEmblems[i]=flag;
            }
            v.Options=new Button[11];v.Keys=new Button[8];v.Values=new Slider[10];v.ValueLabels=new TextMeshProUGUI[10];
            v.Tabs=new Button[4];v.Pages=new GameObject[4];
            string[] tabs={"CROWN_TEXT_0918","CROWN_TEXT_0919","CROWN_TEXT_0920","CROWN_TEXT_0921"};
            for(int i=0;i<4;i++)
            {
                v.Tabs[i]=CrownUiEditor.Button("Tab"+i,panel,tabs[i],-650+i*245,325,225);
                v.Pages[i]=CrownUiEditor.Rect("Page"+i,panel,0,-10,1560,600).gameObject;
                CrownUiEditor.Image("CurrentTab",v.Pages[i].transform,-650+i*245,313,145,3,new Color32(250,213,138,255));
                var paper=CrownUiEditor.Image("Paper",v.Pages[i].transform,i==2?0:-270,-10,i==2?1540:1000,600,Color.white,true);
                paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;paper.raycastTarget=true;
            }
            AddValue(v,0,1,210,"CROWN_TEXT_0922",0,1,false);AddValue(v,1,1,105,"CROWN_TEXT_0923",0,1,false);AddValue(v,2,1,0,"CROWN_TEXT_0924",0,1,false);
            AddValue(v,4,2,190,"CROWN_TEXT_0925",350,1100,true);AddValue(v,5,2,85,"CROWN_TEXT_0926",.5f,2,false);
            AddValue(v,9,3,95,"CROWN_TEXT_0927",0,1,false);
            AddOption(v,6,0,210,"CROWN_TEXT_0928");AddOption(v,7,0,105,"CROWN_TEXT_0929");AddOption(v,8,3,200,"CROWN_TEXT_0931");
            AddOption(v,10,3,-10,"CROWN_UI_REDUCE_MOTION");
            var hint=CrownUiEditor.Text("DisplayHint",v.Pages[0].transform,"CROWN_TEXT_0932",-270,-95,870,90,22);hint.color=CrownUiEditor.Ink;
            for(int i=0;i<8;i++)v.Keys[i]=CrownUiEditor.Button("Key"+i,v.Pages[2].transform,"",415,240-i*59,650);
            var statusPaper=CrownUiEditor.Image("StatusPaper",panel,-265,-358,1030,86,Color.white,true);
            statusPaper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");statusPaper.pixelsPerUnitMultiplier=12;
            v.Status=CrownUiEditor.Text("Status",panel,"",-265,-358,982,62,20);v.Status.color=CrownUiEditor.Ink;
            v.Back=CrownUiEditor.Button("Back",panel,"CROWN_TEXT_0933",600,-440,270);v.Reset=CrownUiEditor.Button("Reset",panel,"CROWN_TEXT_0934",-600,-440,270);
            v.Replace=CrownUiEditor.Button("Replace",panel,"CROWN_TEXT_0935",-150,-440,270);v.CancelRebind=CrownUiEditor.Button("CancelRebind",panel,"CROWN_TEXT_0936",150,-440,270);
            var preview=CrownUiEditor.Image("DisplayPreview",v.transform,0,0,1920,1080,new Color(0,0,0,.65f));preview.raycastTarget=true;
            preview.rectTransform.anchorMin=Vector2.zero;preview.rectTransform.anchorMax=Vector2.one;preview.rectTransform.sizeDelta=Vector2.zero;
            v.DisplayPreview=preview.gameObject;
            var confirmation=CrownUiEditor.Image("DisplayConfirmation",preview.transform,0,0,820,380,Color.white,true);
            v.DisplayMessage=CrownUiEditor.Text("Message",confirmation.transform,"",0,50,740,200,28);v.DisplayMessage.alignment=TextAlignmentOptions.Center;
            v.KeepDisplay=CrownUiEditor.Button("Keep",confirmation.transform,"CROWN_TEXT_0937",200,-120,300);
            v.RevertDisplay=CrownUiEditor.Button("Revert",confirmation.transform,"CROWN_TEXT_0938",-200,-120,300);
            var keepNavigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnLeft=v.RevertDisplay,selectOnRight=v.RevertDisplay};
            var revertNavigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnLeft=v.KeepDisplay,selectOnRight=v.KeepDisplay};
            v.KeepDisplay.navigation=keepNavigation;v.RevertDisplay.navigation=revertNavigation;
            foreach(var text in preview.GetComponentsInChildren<TextMeshProUGUI>())text.font=CrownUiEditor.SerifFont();
            v.DisplayPreview.SetActive(false);
            foreach(var text in panel.GetComponentsInChildren<TextMeshProUGUI>(true))text.font=CrownUiEditor.SerifFont();
            CrownUiEditor.Save(v,"CrownSettings");
        }
        private static void AddOption(CrownSettingsView v,int index,int page,float y,string label)
        {
            var title=CrownUiEditor.Text("OptionTitle"+index,v.Pages[page].transform,label,-545,y,300,56,24);title.color=CrownUiEditor.Ink;
            v.Options[index]=CrownUiEditor.Button("Option"+index,v.Pages[page].transform,"",-110,y,530);
        }
        private static void AddValue(CrownSettingsView v,int index,int page,float y,string label,float min,float max,bool whole)
        {
            float x=page==2?-410:-270;
            var row=CrownUiEditor.Rect("Value"+index,v.Pages[page].transform,x,y,page==2?680:900,72);
            var title=CrownUiEditor.Text("Name",row,label,page==2?-235:-315,0,page==2?180:230,56,24);title.color=CrownUiEditor.Ink;
            v.ValueLabels[index]=CrownUiEditor.Text("Value",row,"",page==2?255:355,0,125,56,24);v.ValueLabels[index].color=CrownUiEditor.Ink;v.ValueLabels[index].alignment=TextAlignmentOptions.Center;
            float width=page==2?260:390;
            var root=CrownUiEditor.Rect("Slider",row,page==2?0:25,0,width,56);
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            CrownUiEditor.Image("Track",root,0,0,width,12,Color.white,true);
            var fillArea=CrownUiEditor.Rect("FillArea",root,0,0,width,8);
            var handleArea=CrownUiEditor.Rect("HandleArea",root,0,0,width,44);
            var fill=CrownUiEditor.Image("Fill",fillArea,0,0,width,8,new Color(.13f,.43f,.56f));
            var handle=CrownUiEditor.Image("Handle",handleArea,0,0,32,44,new Color(1,.86f,.56f),true);handle.raycastTarget=true;
            handle.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");handle.pixelsPerUnitMultiplier=48;
            var slider=root.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=whole;
            slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.direction=Slider.Direction.LeftToRight;
            fill.rectTransform.sizeDelta=Vector2.zero;handle.rectTransform.sizeDelta=new Vector2(32,0);
            v.Values[index]=slider;
        }
    }
}
