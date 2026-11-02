using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    // Editor-only skin shared by the independently built editor pages and rows.
    public static class CrownEditorSkin
    {
        private const string Root="Assets/Resources/Crown/Art/UI/";
        public static void Import()
        {
            foreach(string name in new[]{"Crown_Editor_Field","Crown_Editor_Button"})
            {
                string path=Root+name+".png";AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                ConfigureSampling(importer);importer.SaveAndReimport();
            }
        }
        public static void ConfigureSampling(TextureImporter importer)
        {
            if(!importer.assetPath.EndsWith("/Crown_Editor_Field.png") && !importer.assetPath.EndsWith("/Crown_Editor_Button.png"))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spriteBorder=new Vector4(160,160,160,160);importer.spritePixelsPerUnit=100;
            importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;
            importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;
        }
        public static Image Surface(string name,Transform parent,float x,float y,float width,float height,bool navy)
        {
            var image=CrownUiEditor.Image(name,parent,x,y,width,height,Color.white);
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+(navy?"Crown_Editor_Button":"Crown_Editor_Field")+".png");
            image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=12;return image;
        }
        public static Button Button(string name,Transform parent,string label,float x,float y,float width)
        {
            var button=CrownUiEditor.Button(name,parent,label,x,y,width);
            var image=(Image)button.targetGraphic;
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Crown_Editor_Button.png");image.pixelsPerUnitMultiplier=12;
            var text=button.GetComponentInChildren<TextMeshProUGUI>();text.fontStyle=FontStyles.Bold;return button;
        }
        public static void StyleMenuRow(Button button)
        {
            var image=(Image)button.targetGraphic;image.sprite=null;image.type=Image.Type.Simple;image.color=Color.white;
            var colors=button.colors;colors.normalColor=new Color(1,1,1,0);colors.highlightedColor=new Color(.65f,.49f,.25f,.17f);
            colors.pressedColor=new Color(.65f,.49f,.25f,.28f);colors.selectedColor=colors.highlightedColor;colors.disabledColor=new Color(.45f,.38f,.25f,.03f);button.colors=colors;
        }
        public static void StyleChoice(UiChoiceButton choice)
        {
            var image=(Image)choice.Button.targetGraphic;
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Crown_Editor_Field.png");image.pixelsPerUnitMultiplier=12;
            choice.Label.richText=false;choice.Label.color=CrownUiEditor.Ink;choice.Label.fontStyle=FontStyles.Bold;
            choice.Label.rectTransform.offsetMin=new Vector2(16,6);choice.Arrow.color=CrownUiEditor.Ink;
        }
    }
}
