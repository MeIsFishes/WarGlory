using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitCardUiBuilder
    {
        public static void Build()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnitCard",null,0,0,380,80);var v=root.gameObject.AddComponent<CrownUnitCardView>();
            var background=CrownUiEditor.Image("Background",root,0,0,380,80,new Color(.46f,.58f,.72f),true);background.raycastTarget=true;
            v.Select=background.gameObject.AddComponent<UnityEngine.UI.Button>();v.Select.targetGraphic=background;
            v.Hover=background.gameObject.AddComponent<BbxCommon.Ui.UiEventListener>();
            v.Hover.ForwardScrollDrag=true;
            v.Selection=background.gameObject.AddComponent<UnityEngine.UI.Outline>();v.Selection.effectColor=new Color(1,.76f,.32f);v.Selection.effectDistance=new Vector2(2,-2);v.Selection.enabled=false;
            var colors=v.Select.colors;colors.selectedColor=Color.white;colors.highlightedColor=new Color(1,.97f,.88f);v.Select.colors=colors;
            var frame=CrownUiEditor.Image("AvatarFrame",root,-145,0,72,72,new Color(.70f,.57f,.32f));frame.sprite=Circle(true);
            var clip=CrownUiEditor.Image("AvatarMask",frame.transform,0,0,68,68,Color.white);clip.sprite=Circle(false);
            clip.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=false;
            v.PortraitBackdrop=CrownUiEditor.Image("PortraitBackdrop",clip.transform,0,0,68,68,new Color(.10f,.15f,.27f));
            v.PortraitBackdrop.sprite=clip.sprite;
            v.Portrait=CrownUiEditor.Image("Portrait",clip.transform,0,0,68,68,Color.white);v.Portrait.preserveAspect=true;
            v.Name=CrownUiEditor.Text("Name",root,"",23,18,232,42,24);v.Name.fontStyle=TMPro.FontStyles.Bold;
            v.LockIcon=CrownUiEditor.Rect("Lock",root,158,14,24,32).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            v.LockIcon.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_Icon_Lock.png");
            if(v.LockIcon.texture==null)throw new System.InvalidOperationException("Missing Crown lock icon");
            v.LockIcon.uvRect=new Rect(.2f,.1f,.6f,.8f);v.LockIcon.raycastTarget=false;v.LockIcon.gameObject.SetActive(false);
            v.Cost=CrownUiEditor.Text("Cost",root,"",42,-19,270,36,18);
            var resources=CrownUiEditor.Rect("ResourceRow",root,0,-19,380,36);v.ResourceRow=resources.gameObject;
            v.ResourceValues=new TMPro.TextMeshProUGUI[3];v.ResourceIcons=new UnityEngine.UI.RawImage[3];
            var atlas=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_ResourceIcons.png");
            if(atlas==null)throw new System.InvalidOperationException("Missing Crown resource icons");
            for(int i=0;i<3;i++)
            {
                var icon=CrownUiEditor.Rect("Icon"+i,resources,-84+i*134,0,24,24).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                icon.texture=atlas;icon.uvRect=new Rect(i/3f,0,1/3f,1);icon.raycastTarget=false;
                v.ResourceIcons[i]=icon;
                if(i==2){icon.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_TributeIcon.png");icon.uvRect=new Rect(0,0,1,1);}
                v.ResourceValues[i]=CrownUiEditor.Text("Value"+i,resources,"",-18+i*134,0,108,30,18);
            }
            foreach(var text in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>())text.font=CrownUiEditor.SerifFont();
            CrownUiEditor.Save(v,"CrownUnitCard",true);
        }

        private static Sprite Circle(bool rim)
        {
            string relative="Crown/Art/UI/Crown_UI_Avatar"+(rim?"Rim":"Disc")+".png";
            string path="Assets/Resources/"+relative;
            var existing=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing!=null)return existing;
            var texture=new Texture2D(72,72,TextureFormat.RGBA32,false);
            try
            {
                var colors=new Color[72*72];
                for(int y=0;y<72;y++)for(int x=0;x<72;x++)
                {
                    float radius=new Vector2(x-35.5f,y-35.5f).magnitude;
                    float alpha=Mathf.Clamp01(35.5f-radius)*(rim?Mathf.Clamp01(radius-32):1);
                    colors[y*72+x]=new Color(1,1,1,alpha);
                }
                texture.SetPixels(colors);texture.Apply();var png=texture.EncodeToPNG();
                string source="ArtSources/General/Originals/"+relative;
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(source));
                System.IO.File.WriteAllBytes(source,png);System.IO.File.WriteAllBytes(path,png);
                UnityEditor.AssetDatabase.ImportAsset(path,UnityEditor.ImportAssetOptions.ForceSynchronousImport);
                var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
                importer.textureType=UnityEditor.TextureImporterType.Sprite;importer.spriteImportMode=UnityEditor.SpriteImportMode.Single;
                var settings=new UnityEditor.TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=UnityEditor.TextureImporterNPOTScale.None;
                importer.maxTextureSize=128;importer.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
