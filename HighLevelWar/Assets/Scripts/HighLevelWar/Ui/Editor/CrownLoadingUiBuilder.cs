using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownLoadingUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownLoading",null,0,0,1920,1080);var v=root.gameObject.AddComponent<CrownLoadingView>();v.DefaultShow=false;
            var shade=CrownUiEditor.Image("Backdrop",root,0,0,2400,1400,CrownUiEditor.Ink);shade.raycastTarget=true;
            var art=CrownUiEditor.Image("MapTable",root,0,0,1920,1080,Color.white);art.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Menu_Backdrop.png");
            v.Title=CrownUiEditor.Text("Title",root,"",-360,310,1000,110,48);v.Objective=CrownUiEditor.Text("Objective",root,"",-360,140,1000,150,28);
            v.PreviewMaterials=new CrownMapPreviewMaterials
            {
                Terrain=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"),
                Village=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_VillageSurface.mat"),
                VillageMatte=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_VillageMatteSurface.mat"),
                Unit=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_UnitDye.mat")
            };
            v.Preview=CrownUiEditor.Image("Preview",root,470,70,740,560,Color.white);v.Preview.preserveAspect=true;v.Preview.enabled=false;
            CrownUiEditor.Image("Border",root,0,-320,1642,31,new Color32(229,187,120,255));
            CrownUiEditor.Image("Track",root,0,-320,1638,27,new Color32(7,17,31,255));
            v.Fill=CrownUiEditor.Image("Fill",root,0,-320,1638,27,Color.white);
            v.Fill.sprite=UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            v.Fill.type=Image.Type.Filled;
            v.Fill.fillMethod=Image.FillMethod.Horizontal;
            v.Fill.gameObject.AddComponent<UiCrownSurface>();
            v.Progress=CrownUiEditor.Text("Progress",root,"",0,-400,1640,70,28);
            v.Retry=CrownUiEditor.Button("Retry",root,"CROWN_TEXT_0888",-250,-420,400);v.Back=CrownUiEditor.Button("Back",root,"CROWN_TEXT_0889",250,-420,400);CrownUiEditor.Save(v,"CrownLoading",true);
        }
    }
}
