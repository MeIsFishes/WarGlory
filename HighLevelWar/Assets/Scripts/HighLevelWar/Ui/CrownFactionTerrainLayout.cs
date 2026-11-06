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
        private readonly Color[] transitionFrom;
        private readonly float[] transitionTime,transitionDistance;
        private readonly bool[] transitioning;
        private readonly int[] changedCells;
        private readonly List<int> activeTransitions=new();
        private int observerPlayer=int.MinValue;
        private bool liveInitialized;
        private bool fogEnabled;
        public bool IsTransitioning=>activeTransitions.Count>0;
        public float TransitionRemainingSeconds
        {
            get
            {
                float remaining=0,secondsPerCell=CrownPresentation.TerritorySecondsPerCell;
                foreach(int i in activeTransitions)
                    remaining=Mathf.Max(remaining,(transitionDistance[i]+1)*secondsPerCell-transitionTime[i]);
                return remaining;
            }
        }
        private readonly Vector4[] layers=new Vector4[8];
        private readonly Vector4[] fieldScales=new Vector4[8];
        private Vector4 grassDetails=Vector4.one;
        private Texture2D cells;
        private Texture2D fromCells,toCells;
        private Color32[] targetPixels;
        private Texture2DArray textures;
        private bool initialized;
        public int Revision {get;private set;}
        public int FactionAt(CrownCell cell)=>ownership[cell.Y*map.Width+cell.X];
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
            transitionFrom=new Color[ownership.Length];transitionTime=new float[ownership.Length];
            transitionDistance=new float[ownership.Length];transitioning=new bool[ownership.Length];
            changedCells=new int[ownership.Length];
            cells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                {name="Crown faction influence",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            Update(null,-1);
        }
        public void Update(CrownBattleState state,int observer=-1,bool animate=false)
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
                bool observerChanged=state.Fog!=fogEnabled || state.Fog && observerPlayer!=observer;
                bool snap=!animate || !liveInitialized || observerChanged;
                bool changed=!initialized || !liveInitialized || observerChanged || (!animate && IsTransitioning);
                for(int i=0;i<factions.Length;i++)
                    if(factions[i]!=influence.Factions[i] || prosperity[i]!=influence.Prosperity[i])
                    {factions[i]=influence.Factions[i];prosperity[i]=influence.Prosperity[i];changed=true;}
                for(int i=0;i<ownership.Length && !changed;i++)changed=ownership[i]!=influence.Cells[i];
                if(!changed)return;
                int changedCount=0;
                // First mark only the cells whose displayed ownership needs to change.
                for(int i=0;i<ownership.Length;i++)
                {
                    if(!snap && ownership[i]==influence.Cells[i])continue;
                    int pixel=(map.Height-1-i/map.Width)*map.Width+i%map.Width;
                    if(!snap)
                    {
                        transitionFrom[i]=pixels[pixel];transitionTime[i]=0;
                        changedCells[changedCount++]=i;
                        if(!transitioning[i]){transitioning[i]=true;activeTransitions.Add(i);}
                    }
                    else {pixels[pixel]=Weights(influence.Cells[i]);transitioning[i]=false;}
                    ownership[i]=influence.Cells[i];
                }
                // Then choose the source centre and calculate outward arrival distance for this batch.
                for(int n=0;n<changedCount;n++)
                {
                    int i=changedCells[n];
                    transitionDistance[i]=DistanceToSource(i,influence,influence.TransitionBuildingId);
                }
                if(snap){activeTransitions.Clear();Array.Clear(transitioning,0,transitioning.Length);}
                liveInitialized=true;fogEnabled=state.Fog;observerPlayer=observer;initialized=true;Revision++;
                Upload();return;
            }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                int faction=ownership[y*map.Width+x];
                pixels[(map.Height-1-y)*map.Width+x]=Weights(faction);
            }
            cells.SetPixels32(pixels);cells.Apply(false,false);initialized=true;Revision++;
        }
        // Four faction channels; neutral ground is the remaining weight, represented by zero.
        private static Color Weights(int faction)=>faction==0?new Color(1,0,0,0):faction==1?new Color(0,1,0,0):faction==2?new Color(0,0,1,0):faction==3?new Color(0,0,0,1):Color.clear;
        private float DistanceToSource(int index,CrownFactionInfluence influence,string immediate)
        {
            var cell=new CrownCell(index%map.Width,index/map.Width);float nearest=float.MaxValue;
            for(int b=0;b<map.Buildings.Count;b++)
            {
                if(immediate!=null?map.Buildings[b].Id!=immediate:influence.Factions[b]!=influence.Cells[index])continue;
                nearest=Mathf.Min(nearest,Vector2.Distance(new Vector2(cell.X,cell.Y),map.Buildings[b].Centroid));
            }
            // A neutralized cell with no neutral settlement still fades from its nearest settlement.
            if(nearest==float.MaxValue)
                foreach(var building in map.Buildings)nearest=Mathf.Min(nearest,Vector2.Distance(new Vector2(cell.X,cell.Y),building.Centroid));
            return nearest==float.MaxValue?0:nearest;
        }
        public bool TickTransition(float seconds,bool finish=false)
        {
            if(!IsTransitioning)return false;
            float secondsPerCell=CrownPresentation.TerritorySecondsPerCell;
            for(int n=activeTransitions.Count-1;n>=0;n--)
            {
                int i=activeTransitions[n];transitionTime[i]+=Mathf.Max(0,seconds);
                // One cell-wide wave front travels at a fixed map-cell speed, independent of batch extent.
                float t=finish?1:Mathf.Clamp01(transitionTime[i]/secondsPerCell-transitionDistance[i]);
                int pixel=(map.Height-1-i/map.Width)*map.Width+i%map.Width;
                pixels[pixel]=Color.Lerp(transitionFrom[i],Weights(ownership[i]),Mathf.SmoothStep(0,1,t));
                if(t<1)continue;
                transitioning[i]=false;activeTransitions[n]=activeTransitions[activeTransitions.Count-1];activeTransitions.RemoveAt(activeTransitions.Count-1);
            }
            Upload();return true;
        }
        private void Upload(){cells.SetPixels32(pixels);cells.Apply(false,false);}
        public void PrepareCachedTransition(Material material)
        {
            if(fromCells==null)
            {
                fromCells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                    {name="Crown transition source weights",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                toCells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                    {name="Crown transition target weights",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                targetPixels=new Color32[pixels.Length];
            }
            fromCells.SetPixels32(pixels);fromCells.Apply(false,false);
            for(int i=0;i<ownership.Length;i++)targetPixels[(map.Height-1-i/map.Width)*map.Width+i%map.Width]=Weights(ownership[i]);
            toCells.SetPixels32(targetPixels);toCells.Apply(false,false);
            material.SetTexture("_FactionFromCells",fromCells);material.SetTexture("_FactionToCells",toCells);
        }
        public void BindTransitionTarget(Material material)
        {Bind(material);material.SetTexture("_FactionCells",toCells);}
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
                for(int faction=0;faction<Enum.GetValues(typeof(CrownFaction)).Length;faction++)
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
        public void Dispose(){Destroy(cells);Destroy(textures);Destroy(fromCells);Destroy(toCells);cells=fromCells=toCells=null;textures=null;targetPixels=null;}
    }
}

