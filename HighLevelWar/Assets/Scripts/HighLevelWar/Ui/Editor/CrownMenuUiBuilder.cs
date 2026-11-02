using UnityEngine;
namespace HighLevelWar
{
    public static class CrownMenuUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownMenu",null,0,0,1920,1080);var v=root.gameObject.AddComponent<CrownMenuView>();v.DefaultShow=true;
            CrownUiEditor.Image("Backdrop",root,0,0,2400,1400,CrownUiEditor.Ink);
            var map=CrownUiEditor.Image("MapTable",root,0,0,1920,1080,Color.white);map.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Menu_Backdrop.png");
            CrownUiEditor.Text("Title",root,"CROWN_TEXT_0678",-400,330,850,152,68);
            CrownUiEditor.Text("Subtitle",root,"CROWN_SUBTITLE",-400,220,850,60,26);
            // Keep the established button column after removing the footer hint.
            v.Skirmish=CrownUiEditor.Button("Skirmish",root,"CROWN_TEXT_0894",-540,75,410);
            v.MapEditor=CrownUiEditor.Button("MapEditor",root,"CROWN_EDITOR_Title",-540,0,410);
            v.Settings=CrownUiEditor.Button("Settings",root,"CROWN_TEXT_0897",-540,-75,410);
            v.Quit=CrownUiEditor.Button("Quit",root,"CROWN_TEXT_0898",-540,-150,410);
            var imp=CrownUiEditor.Image("EmpireFlag",root,245,80,340,410,Color.white);imp.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Flag_Empire.png");imp.preserveAspect=true;
            var rep=CrownUiEditor.Image("RepublicFlag",root,660,20,340,410,Color.white);rep.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Flag_Republic.png");rep.preserveAspect=true;
            v.FactionEmblems=new[]{imp,rep};
            v.Language=CrownUiEditor.Button("Language",root,"CROWN_LANGUAGE",0,0,280);
            var languageRect=(RectTransform)v.Language.transform;
            languageRect.anchorMin=languageRect.anchorMax=new Vector2(1,1);
            languageRect.anchoredPosition=new Vector2(-180,-62);
            CrownUiEditor.Save(v,"CrownMenu");
        }
    }
}
