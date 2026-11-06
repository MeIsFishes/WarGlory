using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using BbxCommon.Ui;
namespace HighLevelWar
{
    public static class CrownSetupUiBuilder
    {
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try{UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);BuildContents();}
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);}
        }
        private static void Header(string name,Transform parent,string title,float x,float y,float width)
        {
            var image=CrownUiEditor.Image(name,parent,x,y,width,58,Color.white,true);
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");image.pixelsPerUnitMultiplier=24;
            var text=CrownUiEditor.Text("Title",image.transform,title,0,0,width-40,40,28);text.alignment=TextAlignmentOptions.MidlineLeft;
        }
        private static void BuildContents()
        {
            const string rulesPath="Assets/Resources/Crown/Art/UI/Crown_Setup_RulesParchment.png";
            var rulesImporter=(TextureImporter)AssetImporter.GetAtPath(rulesPath);
            CrownUiEditor.ConfigureSetupRulesSampling(rulesImporter);
            rulesImporter.SaveAndReimport();
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownSetup",null,0,0,1920,1080);var v=root.gameObject.AddComponent<CrownSetupView>();v.DefaultShow=false;
            var backdrop=CrownUiEditor.Image("RoleBackground",root,0,0,1920,1920f*941/1672,Color.white);backdrop.raycastTarget=true;
            backdrop.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Skirmish_Background.png");
            var title=CrownUiEditor.Text("Title",root,"CROWN_TEXT_0894",0,485,1760,70,42);title.alignment=TextAlignmentOptions.Center;
            title.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();
            var paper=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");
            var left=CrownUiEditor.Image("PlayerPaper",root,-340,0,1184,856,Color.white,true);left.sprite=paper;left.pixelsPerUnitMultiplier=8;
            var right=CrownUiEditor.Image("MapPaper",root,596,0,660,856,Color.white,true);right.sprite=paper;right.pixelsPerUnitMultiplier=8;
            Header("PlayersHeader",left.transform,"CROWN_TEXT_0941",0,386,1136);
            var labels=new[]{"CROWN_TEXT_0024","CROWN_TEXT_0943","CROWN_TEXT_0944","CROWN_TEXT_0945","CROWN_TEXT_0774","CROWN_TEXT_0946"};var columns=new[]{-504f,-338,-100,138,345,490};
            for(int i=0;i<labels.Length;i++){var text=CrownUiEditor.Text("Column"+i,left.transform,labels[i],columns[i],324,i==0?100:150,38,24);text.color=CrownUiEditor.Ink;text.alignment=i==0?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center;}
            RectTransform players;v.PlayerScroll=CrownChoiceUiEditor.Scroll("Players",left.transform,0,62,1120,464,out players);v.Players=players.gameObject.AddComponent<UiList>();v.Players.ArragementType=UiList.EArrangement.Manual;
            var rules=CrownUiEditor.Image("RulesPaper",left.transform,0,-300,1144,224,new Color(.80f,.78f,.72f));
            rules.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(rulesPath);
            rules.type=Image.Type.Sliced;rules.pixelsPerUnitMultiplier=4;
            Header("RulesHeader",left.transform,"CROWN_TEXT_0947",0,-224,1116);
            var fogLabel=CrownUiEditor.Text("FogLabel",left.transform,"CROWN_TEXT_0948",-410,-280,130,38,22);fogLabel.color=CrownUiEditor.Ink;
            v.Fog=CrownChoiceUiEditor.Choice("Fog",left.transform,-188,-280,260);
            var firstLabel=CrownUiEditor.Text("FirstLabel",left.transform,"CROWN_TEXT_0949",142,-280,90,38,22);firstLabel.color=CrownUiEditor.Ink;
            v.First=CrownChoiceUiEditor.Choice("First",left.transform,360,-280,260);
            RectTransform errors;v.ErrorScroll=CrownChoiceUiEditor.Scroll("Validation",left.transform,0,-365,1100,84,out errors);
            v.Error=CrownUiEditor.Text("Error",errors,"",0,-42,1100,84,22);v.Error.color=CrownUiEditor.Ink;
            v.Error.rectTransform.anchorMin=v.Error.rectTransform.anchorMax=new Vector2(.5f,1);
            Header("PreviewHeader",right.transform,"CROWN_TEXT_0951",0,386,612);
            var previewFrame=CrownUiEditor.Image("PreviewFrame",right.transform,0,144,600,360,new Color(.72f,.73f,.72f));
            var previewPaper=CrownUiEditor.Rect("PreviewPaper",previewFrame.transform,0,0,596,356).gameObject.AddComponent<RawImage>();
            previewPaper.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(rulesPath);
            previewPaper.uvRect=new Rect(.3f,.3f,.4f,.4f);previewPaper.color=new Color(.81f,.88f,1f);previewPaper.raycastTarget=false;
            v.Preview=CrownUiEditor.Image("Preview",previewPaper.transform,0,0,596,356,Color.white);v.Preview.preserveAspect=true;
            v.PreviewStatus=CrownUiEditor.Text("PreviewStatus",previewPaper.transform,"",0,0,550,70,28);v.PreviewStatus.alignment=TextAlignmentOptions.Center;v.PreviewStatus.color=CrownUiEditor.Ink;
            v.SpawnRoots=new RectTransform[8];v.SpawnColors=new Image[8];v.SpawnPortraits=new Image[8];v.SpawnNumbers=new TextMeshProUGUI[8];v.SpawnTeams=new TextMeshProUGUI[8];
            for(int i=0;i<8;i++)
            {
                var marker=CrownUiEditor.Rect("Spawn"+(i+1),v.Preview.transform,0,0,38,38);v.SpawnRoots[i]=marker;
                v.SpawnColors[i]=CrownUiEditor.Image("Circle",marker,0,0,36,36,Color.white);v.SpawnColors[i].sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                var outline=v.SpawnColors[i].gameObject.AddComponent<Outline>();outline.effectColor=new Color(.05f,.06f,.08f);outline.effectDistance=new Vector2(1,-1);
                var portraitMask=CrownUiEditor.Image("PortraitMask",marker,0,0,30,30,Color.white);
                portraitMask.sprite=v.SpawnColors[i].sprite;
                portraitMask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                v.SpawnPortraits[i]=CrownUiEditor.Image("Portrait",portraitMask.transform,0,0,30,30,Color.white);
                v.SpawnPortraits[i].preserveAspect=true;v.SpawnPortraits[i].enabled=false;
                v.SpawnNumbers[i]=CrownUiEditor.Text("Number",marker,(i+1).ToString(),0,0,30,34,23);v.SpawnNumbers[i].alignment=TextAlignmentOptions.Center;v.SpawnNumbers[i].fontStyle=FontStyles.Bold;
                var tag=CrownUiEditor.Image("Tag",marker,0,-28,64,22,new Color(.04f,.07f,.1f,.9f));
                v.SpawnTeams[i]=CrownUiEditor.Text("Team",tag.transform,"CROWN_TEXT_0952",0,0,62,22,16);v.SpawnTeams[i].alignment=TextAlignmentOptions.Center;marker.gameObject.SetActive(false);
            }
            RectTransform details;v.DetailScroll=CrownChoiceUiEditor.Scroll("MapDetails",right.transform,0,-96,598,108,out details);
            v.Details=CrownUiEditor.Text("Details",details,"",0,-54,580,108,22);v.Details.color=CrownUiEditor.Ink;v.Details.alignment=TextAlignmentOptions.TopLeft;
            v.Details.rectTransform.anchorMin=v.Details.rectTransform.anchorMax=new Vector2(.5f,1);
            var gold=new Color(.66f,.49f,.22f);
            var mapFrame=CrownUiEditor.Image("MapsFrame",right.transform,0,-279,596,248,gold);
            CrownUiEditor.Image("Blue",mapFrame.transform,0,0,592,244,new Color(.035f,.16f,.32f));
            CrownUiEditor.Text("MapsHeader",mapFrame.transform,"CROWN_TEXT_0953",0,94,556,40,28);
            CrownUiEditor.Image("HeaderDivider",mapFrame.transform,0,65,592,2,gold);
            RectTransform maps;v.MapScroll=CrownChoiceUiEditor.Scroll("Maps",mapFrame.transform,-8,-30,560,173,out maps);v.Maps=maps.gameObject.AddComponent<UiList>();v.Maps.ArragementType=UiList.EArrangement.Manual;
            var track=CrownUiEditor.Image("Scrollbar",mapFrame.transform,282,-30,12,173,new Color(.025f,.075f,.13f));track.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;
            var handle=CrownUiEditor.Image("Handle",track.transform,0,0,10,180,gold);handle.raycastTarget=true;
            handle.rectTransform.anchorMin=Vector2.zero;handle.rectTransform.anchorMax=Vector2.one;handle.rectTransform.sizeDelta=new Vector2(-2,-4);
            bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.size=1;
            v.MapScroll.verticalScrollbar=bar;v.MapScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
            v.EmptyMaps=CrownUiEditor.Text("EmptyMaps",mapFrame.transform,"",-8,-30,560,65,24);v.EmptyMaps.alignment=TextAlignmentOptions.Center;
            v.Start=CrownUiEditor.Button("Start",root,"CROWN_TEXT_0954",784,-484,272);v.Back=CrownUiEditor.Button("Back",root,"CROWN_TEXT_0874",-784,-484,272);
            foreach(var button in new[]{v.Start,v.Back})((RectTransform)button.transform).sizeDelta=new Vector2(272,64);
            var overlay=CrownUiEditor.Rect("ChoiceOverlay",root,0,0,1920,1080);overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.sizeDelta=Vector2.zero;
            v.Popup=overlay.gameObject.AddComponent<UiChoicePopup>();v.Popup.Overlay=overlay.gameObject;v.Popup.Bounds=overlay;
            var shade=CrownUiEditor.Image("Dismiss",overlay,0,0,1920,1080,Color.clear);shade.raycastTarget=true;shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;shade.rectTransform.sizeDelta=Vector2.zero;
            v.Popup.Dismiss=shade.gameObject.AddComponent<Button>();v.Popup.Dismiss.targetGraphic=shade;v.Popup.Dismiss.transition=Selectable.Transition.None;
            var dropdown=CrownUiEditor.Image("Panel",overlay,0,0,330,330,gold);dropdown.raycastTarget=true;v.Popup.Panel=dropdown.rectTransform;
            var dropdownInset=CrownUiEditor.Image("Inset",dropdown.transform,0,0,328,328,CrownUiColors.ChoiceBackground);
            dropdownInset.rectTransform.anchorMin=Vector2.zero;dropdownInset.rectTransform.anchorMax=Vector2.one;dropdownInset.rectTransform.offsetMin=Vector2.one;dropdownInset.rectTransform.offsetMax=-Vector2.one;
            RectTransform options;v.Popup.Scroll=CrownChoiceUiEditor.Scroll("Scroll",dropdown.transform,0,0,306,314,out options);
            var scrollRect=(RectTransform)v.Popup.Scroll.transform;scrollRect.anchorMin=Vector2.zero;scrollRect.anchorMax=Vector2.one;scrollRect.offsetMin=new Vector2(12,8);scrollRect.offsetMax=new Vector2(-12,-8);
            v.Popup.Options=options.gameObject.AddComponent<UiList>();v.Popup.Options.ArragementType=UiList.EArrangement.Manual;
            v.Popup.PreviewBounds=v.PlayerScroll.viewport;
            var preview=CrownUiEditor.Image("RolePreview",overlay,0,0,620,380,Color.white,true);preview.sprite=paper;preview.pixelsPerUnitMultiplier=8;preview.raycastTarget=true;
            v.Popup.PreviewPanel=preview.rectTransform;
            var previewHeader=CrownUiEditor.Image("Header",preview.transform,0,0,572,48,Color.white,true);
            previewHeader.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_PrimaryButton.png");previewHeader.pixelsPerUnitMultiplier=24;
            previewHeader.rectTransform.anchorMin=new Vector2(0,1);previewHeader.rectTransform.anchorMax=new Vector2(1,1);previewHeader.rectTransform.offsetMin=new Vector2(20,-68);previewHeader.rectTransform.offsetMax=new Vector2(-20,-20);
            v.Popup.PreviewTitle=CrownUiEditor.Text("Title",previewHeader.transform,"",0,0,550,40,28);v.Popup.PreviewTitle.alignment=TextAlignmentOptions.Center;
            v.Popup.PreviewTitle.rectTransform.anchorMin=Vector2.zero;v.Popup.PreviewTitle.rectTransform.anchorMax=Vector2.one;v.Popup.PreviewTitle.rectTransform.offsetMin=new Vector2(12,4);v.Popup.PreviewTitle.rectTransform.offsetMax=new Vector2(-12,-4);
            var portraitFrame=CrownUiEditor.Image("PortraitFrame",preview.transform,0,0,158,158,Color.white,true);
            v.Popup.PreviewPortraitFrame=portraitFrame.rectTransform;
            portraitFrame.gameObject.AddComponent<RectMask2D>();
            portraitFrame.rectTransform.anchorMin=portraitFrame.rectTransform.anchorMax=new Vector2(0,1);portraitFrame.rectTransform.anchoredPosition=new Vector2(101,-163);
            v.Popup.PreviewIcon=CrownUiEditor.Image("Portrait",portraitFrame.transform,0,0,150,150,Color.white);v.Popup.PreviewIcon.preserveAspect=true;
            RectTransform description;v.Popup.PreviewScroll=CrownChoiceUiEditor.Scroll("Description",preview.transform,0,0,414,290,out description);
            var descriptionRect=(RectTransform)v.Popup.PreviewScroll.transform;descriptionRect.anchorMin=Vector2.zero;descriptionRect.anchorMax=Vector2.one;descriptionRect.offsetMin=new Vector2(186,22);descriptionRect.offsetMax=new Vector2(-20,-82);
            v.Popup.PreviewBody=CrownUiEditor.Text("Body",description,"",0,-145,414,290,22);v.Popup.PreviewBody.color=CrownUiEditor.Ink;v.Popup.PreviewBody.alignment=TextAlignmentOptions.TopLeft;
            v.Popup.PreviewBody.rectTransform.anchorMin=v.Popup.PreviewBody.rectTransform.anchorMax=new Vector2(.5f,1);
            preview.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);CrownUiEditor.Save(v,"CrownSetup");
        }
    }
}
