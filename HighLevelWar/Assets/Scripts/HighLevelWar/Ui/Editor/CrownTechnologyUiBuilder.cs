using BbxCommon.Ui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownTechnologyUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();
            var root=CrownUiEditor.Rect("CrownTechnology",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownTechnologyView>();v.DefaultShow=false;
            v.SlideClip=CrownUiEditor.Rect("SlideClip",root,12,-60,1390,850);
            v.SlideClip.anchorMin=v.SlideClip.anchorMax=v.SlideClip.pivot=new Vector2(0,1);
            v.SlideClip.gameObject.AddComponent<RectMask2D>();
            var panel=CrownUiEditor.Image("Panel",v.SlideClip,695,-425,1390,850,Color.white,true);
            panel.rectTransform.anchorMin=panel.rectTransform.anchorMax=new Vector2(0,1);
            panel.pixelsPerUnitMultiplier=12;panel.raycastTarget=true;v.Panel=panel.rectTransform;
            var paper=CrownUiEditor.Image("Paper",v.Panel,0,0,1366,826,Color.white,true);
            v.Paper=paper.rectTransform;
            paper.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            v.TierLabels=new TextMeshProUGUI[3];v.TierPanels=new Image[3];v.TierHeaders=new Image[3];
            v.ColumnLines=new RectTransform[3];v.RowLines=new RectTransform[3];
            for(int i=0;i<3;i++)
            {
                float x=-335+i*400;
                v.TierHeaders[i]=CrownUiEditor.Image("TierHeader"+(i+1),v.Panel,x,372,394,54,new Color(.035f,.105f,.19f));
                v.TierLabels[i]=CrownUiEditor.Text("Tier"+(i+1),v.Panel,new[]{"CROWN_TEXT_0958","CROWN_TEXT_0959","CROWN_TEXT_0960"}[i],x,372,390,54,30);
                v.TierLabels[i].alignment=TextAlignmentOptions.Center;
                v.ColumnLines[i]=CrownUiEditor.Image("ColumnLine"+i,v.Panel,x-200,-41,1,744,new Color(.42f,.32f,.18f,.38f)).rectTransform;
            }
            v.BuildingLabels=new TextMeshProUGUI[4];
            float[] tops={94,306,518,674,830};
            for(int i=0;i<4;i++)
            {
                float y=425-(tops[i]+tops[i+1])*.5f;
                v.BuildingLabels[i]=CrownUiEditor.Text("Building"+i,v.Panel,new[]{"CROWN_TEXT_0779","CROWN_TEXT_0780","CROWN_TEXT_0781","CROWN_TEXT_0782"}[i],-608,y,138,tops[i+1]-tops[i],30);
                v.BuildingLabels[i].color=CrownUiEditor.Ink;v.BuildingLabels[i].alignment=TextAlignmentOptions.Center;
                if(i>0)v.RowLines[i-1]=CrownUiEditor.Image("RowLine"+i,v.Panel,0,425-tops[i],1336,1,new Color(.42f,.32f,.18f,.38f)).rectTransform;
            }
            var content=CrownUiEditor.Rect("Technologies",v.Panel,0,0,1390,850);
            v.Technologies=content.gameObject.AddComponent<UiList>();v.Technologies.ArragementType=UiList.EArrangement.Manual;
            // Overlays cover cards too, but stop inside the parchment and never intercept hover.
            for(int i=0;i<3;i++)
            {
                float left=i==0?-683:-535+i*400;
                float right=i==2?683:-135+i*400;
                v.TierPanels[i]=CrownUiEditor.Image("TierMask"+(i+1),v.Panel,(left+right)*.5f,0,right-left,826,Color.clear);
            }
            CrownUiEditor.Save(v,"CrownTechnology");
        }
    }
}
