using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable]
    public sealed class CrownMapPreviewMaterials
    {
        public Material Terrain,Village,VillageMatte,Unit;
    }

    /// <summary>On-demand map rendering. The owning UI controller disposes all generated objects.</summary>
    public sealed class CrownMapPreview : IDisposable
    {
        private readonly Material terrain,village,matte,unit;
        private readonly Mesh quad;
        private readonly CrownMountainSurface mountains=new();
        private readonly Vector2[] uv=new Vector2[4];
        private Texture2D pixels;
        private string portraitKey;
        private readonly List<CrownUnitPlacement> placements=new();
        public Sprite Sprite {get;private set;}
        public Rect BuildingBounds {get;private set;}

        public static CrownMapPreview ForSettlement()
        {
            var material=ResourceApi.LoadGameObject("CrownVillage").GetComponent<CrownVillageView>().Ground.material;
            return new CrownMapPreview(new CrownMapPreviewMaterials{Terrain=material,Village=material,VillageMatte=material,Unit=material});
        }

        public CrownMapPreview(CrownMapPreviewMaterials source)
        {
            if(source==null || source.Terrain==null || source.Village==null || source.VillageMatte==null || source.Unit==null)
                throw new InvalidOperationException("Missing map preview materials");
            terrain=new Material(source.Terrain);village=new Material(source.Village);
            matte=new Material(source.VillageMatte);unit=new Material(source.Unit);
            quad=new Mesh{name="Crown preview quad",hideFlags=HideFlags.DontSave};
            quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
            quad.colors=new[]{Color.white,Color.white,Color.white,Color.white};
            quad.triangles=new[]{0,1,2,0,2,3};
        }

        public Sprite Render(CrownMapDefinition map,CrownMapCatalogData catalog,CrownPresentationData presentation,
            Func<string,Sprite> loadSprite=null,int pixelsPerCell=40,int maximumEdge=1024,bool continuousTerrain=true)
        {
            loadSprite??=ResourceApi.LoadSprite;
            portraitKey=null;
            float scale=Mathf.Min(Mathf.Clamp(pixelsPerCell,1,128),Mathf.Clamp(maximumEdge,64,4096)/(float)Mathf.Max(map.Width,map.Height));
            int width=Mathf.Max(1,Mathf.RoundToInt(map.Width*scale)),height=Mathf.Max(1,Mathf.RoundToInt(map.Height*scale));
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;bool previousSrgb=GL.sRGBWrite;
            CrownTerrainLayout layout=null;
            GL.PushMatrix();
            try
            {
                layout=CrownTerrainAdapter.Build(map,catalog);layout.Bind(terrain,mountains);
                terrain.SetMatrix("_WorldToMap",Matrix4x4.TRS(new Vector3(-(map.Width-1)*24,(map.Height-1)*24,0),Quaternion.identity,new Vector3(48,48,1)));
                terrain.SetVector("_PreviewCell",Vector4.zero);
                RenderTexture.active=target;GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                GL.Clear(true,true,new Color(.05f,.08f,.12f));
                GL.LoadPixelMatrix(-.5f,map.Width-.5f,-map.Height+.5f,.5f);
                if(continuousTerrain && !layout.HasAuthoredDecoration)
                    Draw(loadSprite("Crown_Terrain_Plain_Quiet"),terrain,new Vector2((map.Width-1)*.5f,-(map.Height-1)*.5f),new Vector2(map.Width,map.Height));
                else for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    var cell=new CrownCell(x,y);
                    var drawing=layout.At(cell);
                    Draw(loadSprite(drawing.SpriteKey),terrain,new Vector2(x,-y),Vector2.one,drawing.QuarterTurns*90);
                }
                foreach(var building in map.Buildings)
                {
                    var template=catalog.Template(building.TemplateId);
                    if(template==null)throw new InvalidOperationException("Missing building template: "+building.TemplateId);
                    var layoutEntry=CrownSettlementLayoutCsvData.Find(map.Id,building.TemplateId);
                    var faction=template.Headquarters?template.Faction:layout.Factions.PreviewFaction(building.Owner);
                    var appearance=CrownWholeSettlementRules.Find(map.Id,template,faction,null,template.Tier,building.Owner>=0);
                    var material=template.UseChromaMatte?matte:village;
                    material.SetVector("_ArchitectureUv",new Vector4(0,0,1,1));
                    CrownPlayerColors.ConfigureVillage(material,template);
                    CrownTerrainPresentation.ConfigureVillageRoad(material,template,terrain,building.Anchor,map);
                    CrownPlayerColors.ApplyVillage(material,building.Owner>=0?CrownPlayerColors.Presets[building.Owner]:CrownPlayerColors.Neutral,building.Owner>=0);
                    var settlement=string.IsNullOrEmpty(building.SettlementTemplateId)?null:
                        DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
                    if(settlement!=null && settlement.BuildLimit>0)material.SetInt("_GroundCutCount",0);
                    CrownWholeSettlementRules.Configure(material,appearance);
                    var size=layoutEntry?.Document.Size(template,appearance)??template.ModelSize;
                    var offset=layoutEntry?.Document.Offset(template,appearance)??template.ModelOffset;
                    material.SetVector("_MatteFeatherUv",new Vector4(.083f/size.x,.083f/size.y,0,0));
                    Draw(loadSprite(appearance?.ModelSpriteKey??CrownSettlementModels.BaseSpriteKey(settlement,template)),material,new Vector2(building.Anchor.X+offset.x,-building.Anchor.Y-offset.y),size);
                }
                placements.Clear();
                foreach(var building in map.Buildings)placements.AddRange(building.Guards);
                placements.AddRange(map.Units);
                placements.Sort((a,b)=>UnitDepth(a).CompareTo(UnitDepth(b)));
                foreach(var placement in placements)DrawUnit(placement,presentation,loadSprite);
                if(pixels==null || pixels.width!=width || pixels.height!=height)
                {
                    Destroy(Sprite);Destroy(pixels);
                    pixels=new Texture2D(width,height,TextureFormat.RGB24,false){name="Crown live map preview",hideFlags=HideFlags.DontSave};
                    Sprite=UnityEngine.Sprite.Create(pixels,new Rect(0,0,width,height),new Vector2(.5f,.5f));
                    Sprite.name="Crown live map preview";Sprite.hideFlags=HideFlags.DontSave;
                }
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply(false,false);
                return Sprite;
            }
            finally
            {
                GL.PopMatrix();GL.sRGBWrite=previousSrgb;RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);layout?.Dispose();
            }
        }
        private static float UnitDepth(CrownUnitPlacement placement)
            =>placement.Cell.Y+(DataApi.GetData<CrownUnitCsvData>(placement.UnitId).FootprintHeight-1)*.5f;
        /// <summary>One complete faction model, rendered with the same accent shader as the board.</summary>
        public Sprite RenderBuilding(string mapId,CrownBuildingTemplate model,CrownFaction faction,int color,bool owned,
            ICollection<string> visuals=null,int tier=1,string terrainState=null)
        {
            var layout=CrownSettlementLayoutCsvData.Find(mapId,model.Id);
            var appearance=CrownWholeSettlementRules.Find(mapId,model,faction,visuals,tier,owned,terrainState);
            if(appearance==null){BuildingBounds=new Rect(new Vector2(model.ModelOffset.x,-model.ModelOffset.y)-model.ModelSize*.5f,model.ModelSize);return ResourceApi.LoadSprite(CrownHeadquartersCsvData.ModelSprite(model));}
            string key=model.Id+":"+appearance.State+":"+appearance.ModelSpriteKey+":"+appearance.MirrorX+":"+color+":"+owned;
            if(key==portraitKey&&Sprite!=null)return Sprite;
            var size=layout.Document.Size(model,appearance);var offset=layout.Document.Offset(model,appearance);
            BuildingBounds=new Rect(new Vector2(offset.x,-offset.y)-size*.5f,size);
            int width=Mathf.Clamp(Mathf.CeilToInt(size.x*CrownMapZoom.CellPixels*CrownMapZoom.ArtResolutionZoom),64,1024),height=Mathf.Clamp(Mathf.CeilToInt(size.y*CrownMapZoom.CellPixels*CrownMapZoom.ArtResolutionZoom),64,1024);
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;GL.PushMatrix();
            try
            {
                RenderTexture.active=target;GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                GL.Clear(true,true,Color.clear);
                village.SetFloat("_ContactShadow",0);village.SetFloat("_AdaptRoad",0);village.SetFloat("_ChromaMatte",0);
                village.SetInt("_GroundCutCount",0);village.SetFloat("_SettlementTransition",0);village.SetFloat("_VillageStencilOp",0);
                village.SetFloat("_ClothBrightness",model.ClothBrightness);
                CrownWholeSettlementRules.Configure(village,appearance);CrownPlayerColors.ApplyVillage(village,color,owned);
                var sprite=ResourceApi.LoadSprite(appearance.ModelSpriteKey);
                if(sprite==null)throw new InvalidOperationException("Missing settlement portrait: "+appearance.ModelSpriteKey);
                var rect=sprite.textureRect;
                var texture=sprite.texture;
                // The portrait fills its own render target, independent of the current UI camera.
                village.SetVector("_CrownUvRect",new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height));
                Graphics.Blit(texture,target,village,0);
                village.SetVector("_CrownUvRect",new Vector4(0,0,1,1));
                RenderTexture.active=target;
                Destroy(Sprite);Destroy(pixels);
                pixels=new Texture2D(width,height,TextureFormat.RGBA32,false){name="Crown whole settlement portrait",hideFlags=HideFlags.DontSave};
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply(false,false);
                Sprite=UnityEngine.Sprite.Create(pixels,new Rect(0,0,width,height),Vector2.one*.5f);
                Sprite.name=pixels.name;Sprite.hideFlags=HideFlags.DontSave;portraitKey=key;return Sprite;
            }
            finally{GL.PopMatrix();GL.sRGBWrite=srgb;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
        }
        private void DrawUnit(CrownUnitPlacement placement,CrownPresentationData presentation,Func<string,Sprite> load)
        {
            var data=DataApi.GetData<CrownUnitCsvData>(placement.UnitId);
            var layout=presentation.Find(placement.UnitId);
            if(data==null || layout==null)throw new InvalidOperationException("Missing preview unit: "+placement.UnitId);
            bool registered=layout.PreviewRasterPadding>0;
            string key=registered?layout.PreviewSpriteKey:data.PortraitKey;
            var sprite=load(key);
            if(sprite==null)throw new InvalidOperationException("Missing preview sprite: "+key);
            CrownPlayerColors.ConfigureSource(unit,key);
            unit.SetColor("_TeamColor",CrownPlayerColors.Color(placement.Owner<0?CrownPlayerColors.Neutral:CrownPlayerColors.Presets[placement.Owner]));
            float size=layout.MapSize/48*(registered?layout.PreviewScale*layout.PreviewRasterExtent:1);
            var dimensions=sprite.rect.size;dimensions*=size/Mathf.Max(dimensions.x,dimensions.y);
            var center=registered?layout.RegisteredCenter(layout.PreviewOffset,false):layout.MapOffset;
            var position=new Vector2(placement.Cell.X+(data.FootprintWidth-1)*.5f,-placement.Cell.Y+(data.FootprintHeight-1)*.5f)+center/48;
            Draw(sprite,unit,position,dimensions);
        }
        private void Draw(Sprite sprite,Material material,Vector2 position,Vector2 size,float angle=0)
        {
            if(sprite==null)throw new InvalidOperationException("Missing map preview sprite");
            var rect=sprite.textureRect;float w=sprite.texture.width,h=sprite.texture.height;
            uv[0]=new Vector2(rect.xMin/w,rect.yMin/h);uv[1]=new Vector2(rect.xMax/w,rect.yMin/h);
            uv[2]=new Vector2(rect.xMax/w,rect.yMax/h);uv[3]=new Vector2(rect.xMin/w,rect.yMax/h);quad.uv=uv;
            material.SetTexture("_MainTex",sprite.texture);
            if(material.SetPass(0))Graphics.DrawMeshNow(quad,Matrix4x4.TRS(position,Quaternion.Euler(0,0,angle),new Vector3(size.x,size.y,1)));
        }
        public void Dispose()
        {
            Destroy(Sprite);Sprite=null;Destroy(pixels);pixels=null;
            mountains.Dispose();
            Destroy(quad);Destroy(terrain);Destroy(village);Destroy(matte);Destroy(unit);
        }
        private static void Destroy(UnityEngine.Object value)
        {
            if(value==null)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
