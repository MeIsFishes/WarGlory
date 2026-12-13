using UnityEngine;
using UnityEditor;
namespace HighLevelWar
{
    public static class CrownVillageUiBuilder
    {
        public static void ConfigureGroundShadow(CrownVillageView view)
        {
            if(view.GroundShadow==null)
                view.GroundShadow=CrownSpriteEditor.GroundShadow(view.Ground.rectTransform,"Crown_Shadow_SettlementCast",CrownSpriteOrder.SettlementShadow);
            view.ShadowBakeShader=AssetDatabase.LoadAssetAtPath<Shader>(CrownSpriteEditor.GroundShadowFolder+"Crown_SettlementShadowBake.shader");
            if(view.ShadowBakeShader==null)throw new System.InvalidOperationException("Missing settlement shadow bake shader");
        }
        public static void Build()
        {
            const string busyAtlas="Assets/Resources/Crown/Art/UI/Crown_BuildingBusyAtlas.png";
            var frames=System.Array.FindAll(AssetDatabase.LoadAllAssetsAtPath(busyAtlas),asset=>asset is Sprite);
            if(frames.Length!=8)
            {
                ImportBusyFrames();
                frames=System.Array.FindAll(AssetDatabase.LoadAllAssetsAtPath(busyAtlas),asset=>asset is Sprite);
            }
            var root=CrownUiEditor.Rect("CrownVillage",null,0,0,96,96);
            var view=root.gameObject.AddComponent<CrownVillageView>();
            view.Order=CrownUiEditor.Text("Order",root,"",0,-42,128,24,12);view.Order.enableWordWrapping=false;view.Order.alignment=TMPro.TextAlignmentOptions.Center;
            view.Ground=CrownSpriteEditor.Image("Ground",root,0,0,96,96,Color.white);
            view.Ground.material=SurfaceMaterial();
            ConfigureGroundShadow(view);
            view.MatteSurface=SurfaceMaterial(true);
            view.Flag=CrownSpriteEditor.Image("Flag",root,0,0,40,60,Color.white);
            view.Flag.Renderer.sortingOrder=CrownSpriteOrder.SettlementMarkers-3;
            view.Flag.preserveAspect=true;view.Flag.enabled=false;
            view.BusyIcon=CrownSpriteEditor.Image("BusyHourglass",root,-26,4,30,30,Color.white);
            view.BusyIcon.Renderer.sortingOrder=CrownSpriteOrder.SettlementMarkers-2;
            view.BusyIcon.DefaultMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_WorldUi.mat");
            view.BusyIcon.preserveAspect=true;view.BusyIcon.FixedArtwork=true;
            view.BusyIcon.gameObject.SetActive(false);
            view.BusyFrames=System.Array.ConvertAll(frames,asset=>(Sprite)asset);
            System.Array.Sort(view.BusyFrames,(a,b)=>string.CompareOrdinal(a.name,b.name));
            if(view.BusyFrames.Length!=8)throw new System.InvalidOperationException("Busy hourglass requires eight imported sand frames");
            view.BusyIcon.sprite=view.BusyFrames[0];
            const string path="Assets/Resources/Crown/Art/UI/Crown_CaptureFlag.mat";
            var shader=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_CaptureFlag.shader");
            var material=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(shader);UnityEditor.AssetDatabase.CreateAsset(material,path);}else material.shader=shader;
            view.CaptureMaterial=material;
            view.FlagFrames=new Sprite[4];
            for(int i=0;i<4;i++)
            {
                view.FlagFrames[i]=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/Buildings/Flags/Crown_VillageFlag_REP_"+(i+1).ToString("00")+".png");
            }
            view.CapturePips=Pips(root,"CapturePoints",0,-35,30,9,false,material);
            view.ProsperityPips=Pips(root,"Prosperity",22,0,10,32,true,material);
            UnityEditor.EditorUtility.SetDirty(material);
            CrownUiEditor.Save(view,"CrownVillage",true);
        }
        private static UiVillagePips Pips(Transform parent,string name,float x,float y,float width,float height,
            bool vertical,Material material)
        {
            var root=CrownUiEditor.Rect(name,parent,x,y,width,height);
            var pips=root.gameObject.AddComponent<UiVillagePips>();
            var drawing=new GameObject("Sprite",typeof(SpriteRenderer)){layer=CrownBattleSpriteViewport.Layer};
            drawing.transform.SetParent(root,false);
            pips.Renderer=drawing.GetComponent<SpriteRenderer>();
            pips.Renderer.sprite=CrownSpriteEditor.SharedQuad();
            pips.Renderer.sharedMaterial=material;
            pips.Renderer.sortingOrder=CrownSpriteOrder.SettlementMarkers-1;
            pips.Vertical=vertical;
            root.gameObject.SetActive(false);
            return pips;
        }
        private static void ImportBusyFrames()
        {
            const string atlas="Assets/Resources/Crown/Art/UI/Crown_BuildingBusyAtlas.png";
            UnityEditor.AssetDatabase.ImportAsset(atlas);
            var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(atlas);
            importer.textureType=UnityEditor.TextureImporterType.Sprite;importer.spriteImportMode=UnityEditor.SpriteImportMode.Multiple;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;
            importer.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
            var settings=new UnityEditor.TextureImporterSettings();importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            // Generated columns are not evenly spaced. Locate each opaque silhouette first,
            // then center it in an identical padded rectangle to avoid drift, clipping or rescaling.
            var sprites=new UnityEditor.SpriteMetaData[8];
            var texture=new Texture2D(2,2);texture.LoadImage(System.IO.File.ReadAllBytes(atlas));
            var pixels=texture.GetPixels32();var bounds=new RectInt[8];int width=0,height=0;
            for(int i=0;i<8;i++)
            {
                int left=Mathf.RoundToInt(i%4*texture.width/4f),right=Mathf.RoundToInt((i%4+1)*texture.width/4f);
                int bottom=Mathf.RoundToInt(texture.height*(i<4?.66f:.35f)),top=Mathf.RoundToInt(texture.height*(i<4?.96f:.65f));
                int minX=right,minY=top,maxX=left,maxY=bottom;
                for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)
                {
                    if(pixels[y*texture.width+x].a<=32)continue;
                    minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);
                }
                if(minX>maxX || minY>maxY)throw new System.InvalidOperationException("Missing hourglass silhouette: "+i);
                bounds[i]=new RectInt(minX,minY,maxX-minX+1,maxY-minY+1);
                width=Mathf.Max(width,bounds[i].width);height=Mathf.Max(height,bounds[i].height);
            }
            width+=16;height+=16;Object.DestroyImmediate(texture);
            for(int i=0;i<8;i++)sprites[i]=new UnityEditor.SpriteMetaData{name="BusySand_"+i.ToString("00"),
                rect=new Rect(Mathf.Round(bounds[i].center.x-width*.5f),Mathf.Round(bounds[i].center.y-height*.5f),width,height),alignment=(int)SpriteAlignment.Center,pivot=Vector2.one*.5f};
            importer.spritesheet=sprites;importer.SaveAndReimport();
        }
        public static Material SurfaceMaterial(bool chroma=false)
        {
            string path="Assets/Resources/Crown/Art/UI/Crown_Village"+(chroma?"MatteSurface":"Surface")+".mat";
            var material=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_VillageForeground.shader");
            if(shader==null)throw new System.InvalidOperationException("缺少村庄材质着色器");
            if(material==null){material=new Material(shader);UnityEditor.AssetDatabase.CreateAsset(material,path);}
            material.SetFloat("_ChromaMatte",chroma?1:0);
            UnityEditor.EditorUtility.SetDirty(material);
            return material;
        }
    }
}
