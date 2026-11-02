using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Map-owned derived influence texture and GPU palette; authoritative owners stay in battle/intel.</summary>
    public sealed class CrownFactionTerrainLayout : IDisposable
    {
        private readonly CrownMapDefinition map;
        private readonly CrownMapCatalogData catalog;
        private readonly int[] factions,prosperity,ownership;
        private readonly Color32[] pixels;
        private readonly Vector4[] layers=new Vector4[8];
        private readonly Vector4[] fieldScales=new Vector4[8];
        private Vector4 grassDetails=Vector4.one;
        private Texture2D cells;
        private Texture2DArray textures;
        private bool initialized;
        public int Revision {get;private set;}
        public int FactionAt(CrownCell cell)=>ownership[cell.Y*map.Width+cell.X];
        public Vector4 ForestWeightsAt(CrownCell cell)
        {
            var weights=Vector4.zero;
            void Add(int x,int y,float amount)
            {
                int faction=x<0 || y<0 || x>=map.Width || y>=map.Height?FactionAt(cell):ownership[y*map.Width+x];
                weights[faction<0?3:faction]+=amount;
            }
            Add(cell.X,cell.Y,.5f);Add(cell.X-1,cell.Y,.125f);Add(cell.X+1,cell.Y,.125f);
            Add(cell.X,cell.Y-1,.125f);Add(cell.X,cell.Y+1,.125f);return weights;
        }
        public CrownFaction PreviewFaction(int owner)
        {
            var headquarters=map.Buildings.Find(b=>b.Headquarters&&b.Owner==owner);
            return headquarters==null?CrownFaction.Empire:catalog.Template(headquarters.TemplateId).Faction;
        }
        public CrownFactionTerrainLayout(CrownMapDefinition source,CrownMapCatalogData definitions)
        {
            map=source;catalog=definitions;factions=new int[map.Buildings.Count];prosperity=new int[factions.Length];
            Array.Fill(factions,int.MinValue);Array.Fill(prosperity,int.MinValue);
            ownership=new int[map.Width*map.Height];pixels=new Color32[ownership.Length];
            cells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                {name="Crown faction influence",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            Update(null,-1);
        }
        public void Update(CrownBattleState state,int observer=-1)
        {
            CrownFactionInfluence influence;
            if(state==null)
            {
                // Static map preview is built once; live territory comes from the Stage listener.
                if(initialized)return;
                for(int i=0;i<factions.Length;i++)
                {
                    int owner=map.Buildings[i].Owner;
                    factions[i]=owner<0?-1:(int)PreviewFaction(owner);prosperity[i]=0;
                }
                CrownFactionTerrainRules.Fill(map,factions,prosperity,ownership);
            }
            else
            {
                if(state.Territory==null)throw new InvalidOperationException("Territory must be prepared before rendering");
                influence=state.Territory.InfluenceFor(observer,state.Fog);
                bool changed=!initialized;
                for(int i=0;i<factions.Length;i++)
                    if(factions[i]!=influence.Factions[i] || prosperity[i]!=influence.Prosperity[i])
                    {factions[i]=influence.Factions[i];prosperity[i]=influence.Prosperity[i];changed=true;}
                if(!changed)return;
                Array.Copy(influence.Cells,ownership,ownership.Length);
            }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                int faction=ownership[y*map.Width+x];
                pixels[(map.Height-1-y)*map.Width+x]=faction==0?new Color32(255,0,0,0):faction==1?new Color32(0,255,0,0):
                    faction==2?new Color32(0,0,255,0):new Color32(0,0,0,255);
            }
            cells.SetPixels32(pixels);cells.Apply(false,false);initialized=true;Revision++;
        }
        public void Bind(Material material)
        {
            if(textures==null)BuildPalette();
            material.SetTexture("_FactionCells",cells);material.SetTexture("_FactionTextures",textures);
            material.SetVectorArray("_FactionLayers",layers);
            material.SetVectorArray("_FactionFieldScales",fieldScales);
            material.SetVector("_FactionGrassDetails",grassDetails);
            material.SetFloat("_FactionTextureEdge",textures.width);
        }
        private void BuildPalette()
        {
            var keys=SimplePool<List<string>>.Alloc();var sources=SimplePool<List<Texture2D>>.Alloc();
            try
            {
                keys.Clear();sources.Clear();for(int i=0;i<layers.Length;i++)
                {layers[i]=new Vector4(-1,-1,-1,-1);fieldScales[i]=Vector4.one;}
                for(int faction=0;faction<3;faction++)
                {
                    grassDetails[faction]=CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument.GrassDetailOpacity;
                    foreach(var replacement in CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument.Textures)
                    {
                        int layer=keys.IndexOf(replacement.SpriteKey);
                        if(layer<0)
                        {
                            var sprite=ResourceApi.LoadSprite(replacement.SpriteKey);
                            if(sprite==null)throw new ArgumentException("Missing faction terrain texture: "+replacement.SpriteKey);
                            layer=keys.Count;keys.Add(replacement.SpriteKey);sources.Add(sprite.texture);
                        }
                        var mapping=layers[(int)replacement.Type];mapping[faction]=layer;layers[(int)replacement.Type]=mapping;
                        var scale=fieldScales[(int)replacement.Type];scale[faction]=replacement.FieldScale;fieldScales[(int)replacement.Type]=scale;
                    }
                }
                // One shared sampler for all overrides keeps the existing terrain shader within its sampler budget.
                int edge=4;foreach(var source in sources)edge=Math.Max(edge,Math.Max(source.width,source.height));
                textures=new Texture2DArray(edge,edge,Math.Max(1,sources.Count),TextureFormat.RGBA32,true,false)
                    {name="Crown faction terrain palette",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                textures.Apply(false,true);
                var descriptor=new RenderTextureDescriptor(edge,edge){graphicsFormat=textures.graphicsFormat,depthBufferBits=0,useMipMap=true,autoGenerateMips=false,msaaSamples=1};
                var target=RenderTexture.GetTemporary(descriptor);var active=RenderTexture.active;bool srgb=GL.sRGBWrite;
                try
                {
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    for(int layer=0;layer<sources.Count;layer++)
                    {
                        Graphics.Blit(sources[layer],target);target.GenerateMips();
                        for(int mip=0;mip<textures.mipmapCount;mip++)Graphics.CopyTexture(target,0,mip,textures,layer,mip);
                    }
                }
                finally{RenderTexture.active=active;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);}
            }
            catch{Destroy(textures);textures=null;throw;}
            finally{keys.CollectToPool();sources.CollectToPool();}
        }
        private static void Destroy(UnityEngine.Object value)
        {if(value==null)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){Destroy(cells);Destroy(textures);cells=null;textures=null;}
    }
}
