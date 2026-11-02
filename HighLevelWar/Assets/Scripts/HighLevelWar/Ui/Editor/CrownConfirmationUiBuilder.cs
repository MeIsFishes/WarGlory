using UnityEngine;
namespace HighLevelWar
{
    public static class CrownConfirmationUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownConfirmation",null,0,0,1920,1080);var v=root.gameObject.AddComponent<CrownConfirmationView>();v.DefaultShow=false;
            var shade=CrownUiEditor.Image("Shade",root,0,0,2400,1400,new Color(0,0,0,.6f));shade.raycastTarget=true;
            var panel=CrownUiEditor.Image("Panel",root,0,0,780,410,Color.white,true);
            var paper=CrownUiEditor.Image("Paper",panel.transform,0,50,740,250,Color.white,true);
            paper.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png");paper.pixelsPerUnitMultiplier=12;
            v.Message=CrownUiEditor.Text("Message",panel.transform,"",0,60,660,200,28);
            v.Message.color=CrownUiEditor.Ink;
            v.Confirm=CrownUiEditor.Button("Confirm",panel.transform,"CROWN_TEXT_0885",170,-140,230);
            v.Back=CrownUiEditor.Button("Back",panel.transform,"CROWN_TEXT_0874",-170,-140,230);
            CrownUiEditor.ConfirmationActions(v.Confirm,v.Back);
            CrownUiEditor.Save(v,"CrownConfirmation");
        }
    }
}
