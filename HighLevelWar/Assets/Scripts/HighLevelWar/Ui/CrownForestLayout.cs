using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
using UnityEngine.Rendering;

namespace HighLevelWar
{
    public readonly struct CrownForestTreePlacement
    {
        public readonly CrownCell Cell;
        public readonly Vector2 Position;
        public readonly float Size,MinSpacing;
        public readonly int Variant,Priority;
        public readonly string ProfileId;
        public readonly Color Weights;
        public readonly CrownForestTreeProfile Profile;
        public readonly bool Boundary;
        public CrownForestTreePlacement(CrownCell cell,Vector2 position,float size,int variant,CrownForestTreeProfile profile,Vector4 weights,bool boundary=false)
        {Cell=cell;Position=position;Size=size;Variant=variant;MinSpacing=profile.MinSpacing;Priority=profile.Priority;ProfileId=profile.Id;Profile=profile;Weights=new Color(weights.x,weights.y,weights.z,weights.w);Boundary=boundary;}
    }

    /// <summary>Deterministic individual trees; generated and composited only when the observed territory changes.</summary>
    public sealed class CrownForestLayout : IDisposable
    {
        public const float TopFootpointInset=.2f;
        public const float BoundaryBandWidth=.32f;
        public const float MaximumBoundaryTreeDistance=.7f;
        private struct Candidate {public bool Valid;public float Rank;public CrownForestTreePlacement Tree;}
        private struct DrawBatch {public string SpriteKey;public int Start,Count;}
        private readonly CrownMapDefinition map;
        private readonly CrownFactionTerrainLayout factions;
        private readonly CrownTerrain[] terrain;
        private readonly Candidate[] candidates;
        private readonly CrownForestProfileDocument neutral;
        private readonly List<CrownForestTreePlacement> trees;
        private readonly List<DrawBatch> batches;
        private readonly Dictionary<string,Material> componentMaterials;
        private bool disposed;
        private Material composition;
        private Mesh mesh;
        private RenderTexture surface;
        private int revision=-1;
        public int BakeCount {get;private set;}
        public int BoundaryTreeCount {get;private set;}
        public IReadOnlyList<CrownForestTreePlacement> Placements=>trees;
        public CrownForestLayout(CrownMapDefinition source,CrownFactionTerrainLayout ownership)
        {
            map=source;factions=ownership;terrain=new CrownTerrain[map.Width*map.Height];
            foreach(var tile in map.Terrain)terrain[tile.Cell.Y*map.Width+tile.Cell.X]=tile.Terrain;
            candidates=new Candidate[terrain.Length*4];
            var text=ResourceApi.LoadTextAsset("CrownForestProfiles_Neutral");
            neutral=text==null?throw new ArgumentException("Missing neutral forest profiles"):JsonUtility.FromJson<CrownForestProfileDocument>(text.text);
            neutral.Validate();
            trees=SimplePool<List<CrownForestTreePlacement>>.Alloc();trees.Clear();
            batches=SimplePool<List<DrawBatch>>.Alloc();batches.Clear();
            componentMaterials=SimplePool<Dictionary<string,Material>>.Alloc();componentMaterials.Clear();
        }
        private CrownTerrain TypeAt(int x,int y)=>terrain[y*map.Width+x];
        private bool Eligible(CrownForestTreeProfile profile,int x,int y)
        {
            foreach(var rule in profile.RequiredCells)
            {
                int nx=x+rule.Offset.x,ny=y+rule.Offset.y;
                if(nx<0 || ny<0 || nx>=map.Width || ny>=map.Height || TypeAt(nx,ny)!=rule.Type)return false;
            }
            return profile.Weight>0;
        }
        // All factions and neutral forests share a piecewise-linear density with a unit-weight centre.
        // This redistributes candidates without clipping crowns or discarding boundary cells.
        private static float WeightedCellPosition(float sample,float lower,float upper)
        {
            float leftArea=(lower+1)*.25f,totalArea=(lower+upper+2)*.25f;
            float area=sample*totalArea;
            bool left=area<leftArea;
            float start=left?lower:1,slope=left?1-lower:upper-1;
            float localArea=(left?area:area-leftArea)*2;
            float fraction=2*localArea/(start+Mathf.Sqrt(start*start+2*slope*localArea));
            return (left?0:.5f)+fraction*.5f;
        }
        private static Vector2 ConstrainFootpoint(Vector2 position)
        {
            float row=Mathf.Floor(position.y);
            position.y=Mathf.Max(position.y,row+TopFootpointInset);
            return position;
        }
        private void Generate()
        {
            trees.Clear();BoundaryTreeCount=0;Array.Clear(candidates,0,candidates.Length);int width=map.Width*2,height=map.Height*2;
            uint salt=(uint)(map.Width+map.Height*257);float maximumSpacing=0;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int cx=x/2,cy=y/2;if(TypeAt(cx,cy)!=CrownTerrain.Forest)continue;
                var cell=new CrownCell(cx,cy);int faction=factions.FactionAt(cell);
                var document=faction<0?null:CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument;
                var profiles=(document?.ForestProfile??neutral).Trees;float total=0;
                foreach(var profile in profiles)if(Eligible(profile,cx,cy))total+=profile.Weight;
                if(total<=0)continue;
                float choice=CrownTerrainAdapter.Hash(x,y,salt+701)*total;int variant=-1;
                for(int i=0;i<profiles.Length;i++)
                    if(Eligible(profiles[i],cx,cy)){choice-=profiles[i].Weight;if(choice<0){variant=i;break;}}
                if(variant<0)continue;
                var selected=profiles[variant];float scale=document?.ForestScale??1;
                float jitterX=CrownTerrainAdapter.Hash(x,y,salt+719),jitterY=CrownTerrainAdapter.Hash(x,y,salt+733);
                float localX=(x%2+.5f+(jitterX-.5f)*.72f)*.5f;
                float localY=(y%2+.5f+(jitterY-.5f)*.72f)*.5f;
                // Mildly favour the horizontal centre; favour lower feet to reduce crowns above the cell.
                var position=ConstrainFootpoint(new Vector2(cx+WeightedCellPosition(localX,.9f,.9f),
                    cy+WeightedCellPosition(localY,.4f,1.1f))+selected.AnchorOffset);
                float size=Mathf.Lerp(selected.MinSize,selected.MaxSize,CrownTerrainAdapter.Hash(x,y,salt+743))*scale;
                candidates[y*width+x]=new Candidate{Valid=true,Rank=CrownTerrainAdapter.Hash(x,y,salt+757),
                    Tree=new CrownForestTreePlacement(cell,position,size,variant,selected,factions.ForestWeightsAt(cell))};
                maximumSpacing=Mathf.Max(maximumSpacing,selected.MaximumSpacing);
            }
            PopulateTrees(maximumSpacing);
            trees.Sort((a,b)=>{int row=a.Position.y.CompareTo(b.Position.y);return row!=0?row:a.Position.x.CompareTo(b.Position.x);});
        }
        private bool IsForest(int x,int y)=>x>=0 && y>=0 && x<map.Width && y<map.Height && TypeAt(x,y)==CrownTerrain.Forest;
        private static bool InBoundaryBand(CrownForestTreePlacement tree,CrownCell cell,int edge)
        {
            if(!tree.Cell.Equals(cell) || !string.IsNullOrEmpty(tree.Profile.SpriteKey))return false;
            float x=tree.Position.x-cell.X,y=tree.Position.y-cell.Y;
            if(x<0 || x>1 || y<0 || y>1)return false;
            float inset=edge==0?y:edge==1?1-y:edge==2?x:1-x;
            return inset<=BoundaryBandWidth;
        }
        private void PopulateTrees(float maximumSpacing)
        {
            var buckets=SimplePool<Dictionary<Vector2Int,List<CrownForestTreePlacement>>>.Alloc();buckets.Clear();
            var ordered=SimplePool<List<Candidate>>.Alloc();ordered.Clear();
            void Index(CrownForestTreePlacement tree)
            {
                var key=Vector2Int.FloorToInt(tree.Position);
                if(!buckets.TryGetValue(key,out var list)){list=SimplePool<List<CrownForestTreePlacement>>.Alloc();list.Clear();buckets.Add(key,list);}
                list.Add(tree);maximumSpacing=Mathf.Max(maximumSpacing,tree.Profile.MaximumSpacing);
            }
            bool Available(CrownForestTreeProfile profile,Vector2 position)
            {
                var centre=Vector2Int.FloorToInt(position);int reach=Mathf.CeilToInt(Mathf.Max(maximumSpacing,profile.MaximumSpacing));
                for(int y=centre.y-reach;y<=centre.y+reach;y++)for(int x=centre.x-reach;x<=centre.x+reach;x++)
                    if(buckets.TryGetValue(new Vector2Int(x,y),out var list))foreach(var tree in list)
                    {
                        float spacing=profile.SpacingTo(tree.Profile);
                        if((tree.Position-position).sqrMagnitude<spacing*spacing)return false;
                    }
                return true;
            }
            void PlaceBoundary(CrownCell cell,int edge,int slot)
            {
                float along=.25f+slot*.5f;
                var probe=new Vector2(cell.X+(edge<2?along:edge==2?0:1),cell.Y+(edge<2?edge:along));
                // A nearby tree in another cell must not count as this cell's visible edge.
                for(int by=cell.Y;by<=cell.Y+1;by++)for(int bx=cell.X;bx<=cell.X+1;bx++)
                    if(buckets.TryGetValue(new Vector2Int(bx,by),out var existing))foreach(var tree in existing)
                        if(InBoundaryBand(tree,cell,edge) && (tree.Position-probe).sqrMagnitude<=MaximumBoundaryTreeDistance*MaximumBoundaryTreeDistance)return;
                int faction=factions.FactionAt(cell);
                var document=faction<0?null:CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument;
                var profiles=(document?.ForestProfile??neutral).Trees;float total=0;
                for(int i=0;i<8;i++)if(Eligible(profiles[i],cell.X,cell.Y))total+=profiles[i].Weight;
                if(total<=0)return;
                uint salt=(uint)(map.Width+map.Height*257+edge*67+slot*19);
                float choice=CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+823)*total;int first=0;
                for(int i=0;i<8;i++)if(Eligible(profiles[i],cell.X,cell.Y)){choice-=profiles[i].Weight;if(choice<0){first=i;break;}}
                for(int order=0;order<8;order++)
                {
                    int variant=(first+order)%8;var profile=profiles[variant];
                    if(!Eligible(profile,cell.X,cell.Y))continue;
                    for(int attempt=0;attempt<64;attempt++)
                    {
                        float tangent=attempt<32?along+(CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+827+(uint)attempt*37)-.5f)*.26f:
                            Mathf.Lerp(.1f,.9f,CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+827+(uint)attempt*37));
                        float inset=Mathf.Lerp(edge==0?TopFootpointInset:.08f,BoundaryBandWidth,
                            CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+829+(uint)attempt*41));
                        var local=edge<2?new Vector2(tangent,edge==0?inset:1-inset):new Vector2(edge==2?inset:1-inset,tangent);
                        // At an exposed corner reserve the intersection of both edge bands together.
                        if(edge<2)
                        {
                            if(slot==0 && !IsForest(cell.X-1,cell.Y))local.x=Mathf.Lerp(.08f,BoundaryBandWidth,CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+853+(uint)attempt*47));
                            if(slot==1 && !IsForest(cell.X+1,cell.Y))local.x=Mathf.Lerp(1-BoundaryBandWidth,.92f,CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+857+(uint)attempt*53));
                        }
                        else
                        {
                            if(slot==0)local.y=Mathf.Lerp(TopFootpointInset,!IsForest(cell.X,cell.Y-1)?BoundaryBandWidth:.38f,CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+859+(uint)attempt*59));
                            if(slot==1 && !IsForest(cell.X,cell.Y+1))local.y=Mathf.Lerp(1-BoundaryBandWidth,.92f,CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+863+(uint)attempt*61));
                        }
                        var position=ConstrainFootpoint(new Vector2(cell.X,cell.Y)+local+profile.AnchorOffset);
                        float size=Mathf.Lerp(profile.MinSize,profile.MaxSize,CrownTerrainAdapter.Hash(cell.X,cell.Y,salt+839+(uint)attempt*43))*(document?.ForestScale??1);
                        var tree=new CrownForestTreePlacement(cell,position,size,variant,profile,factions.ForestWeightsAt(cell),true);
                        if(!InBoundaryBand(tree,cell,edge) || (position-probe).sqrMagnitude>MaximumBoundaryTreeDistance*MaximumBoundaryTreeDistance || !Available(profile,position))continue;
                        trees.Add(tree);Index(tree);return;
                    }
                }
            }
            try
            {
                // Reserve the forest outline before any interior candidate can consume its space.
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    if(!IsForest(x,y))continue;var cell=new CrownCell(x,y);
                    for(int slot=0;slot<2;slot++)
                    {
                        if(!IsForest(x,y-1))PlaceBoundary(cell,0,slot);
                        if(!IsForest(x,y+1))PlaceBoundary(cell,1,slot);
                        if(!IsForest(x-1,y))PlaceBoundary(cell,2,slot);
                        if(!IsForest(x+1,y))PlaceBoundary(cell,3,slot);
                    }
                }
                BoundaryTreeCount=trees.Count;
                foreach(var candidate in candidates)if(candidate.Valid)ordered.Add(candidate);
                ordered.Sort((a,b)=>
                {
                    int priority=b.Tree.Priority.CompareTo(a.Tree.Priority);if(priority!=0)return priority;
                    int rank=a.Rank.CompareTo(b.Rank);if(rank!=0)return rank;
                    int row=a.Tree.Position.y.CompareTo(b.Tree.Position.y);return row!=0?row:a.Tree.Position.x.CompareTo(b.Tree.Position.x);
                });
                foreach(var candidate in ordered)
                {
                    var tree=candidate.Tree;
                    if(!Available(tree.Profile,tree.Position))continue;
                    trees.Add(tree);Index(tree);
                }
            }
            finally
            {
                ordered.Clear();ordered.CollectToPool();
                foreach(var list in buckets.Values){list.Clear();list.CollectToPool();}
                buckets.Clear();buckets.CollectToPool();
            }
        }
        private void BuildMesh()
        {
            var vertices=SimplePool<List<Vector3>>.Alloc();var uvs=SimplePool<List<Vector2>>.Alloc();
            var colors=SimplePool<List<Color>>.Alloc();var indices=SimplePool<List<int>>.Alloc();
            try
            {
                vertices.Clear();uvs.Clear();colors.Clear();indices.Clear();batches.Clear();
                foreach(var tree in trees)
                {
                    string key=string.IsNullOrEmpty(tree.Profile.SpriteKey)?null:tree.Profile.SpriteKey;
                    if(batches.Count==0 || batches[batches.Count-1].SpriteKey!=key)
                        batches.Add(new DrawBatch{SpriteKey=key,Start=indices.Count});
                    int first=vertices.Count;float half=tree.Size*.5f;
                    vertices.Add(new Vector3(tree.Position.x-half,tree.Position.y-tree.Size,0));vertices.Add(new Vector3(tree.Position.x+half,tree.Position.y-tree.Size,0));
                    vertices.Add(new Vector3(tree.Position.x+half,tree.Position.y,0));vertices.Add(new Vector3(tree.Position.x-half,tree.Position.y,0));
                    float left=tree.Variant%4*.25f,right=left+.25f,top=1-tree.Variant/4*.5f,bottom=top-.5f;
                    if(key!=null){Rect rect=tree.Profile.SourceUv;left=rect.xMin;right=rect.xMax;bottom=rect.yMin;top=rect.yMax;}
                    uvs.Add(new Vector2(left,top));uvs.Add(new Vector2(right,top));uvs.Add(new Vector2(right,bottom));uvs.Add(new Vector2(left,bottom));
                    for(int i=0;i<4;i++)colors.Add(tree.Weights);
                    indices.Add(first);indices.Add(first+1);indices.Add(first+2);indices.Add(first);indices.Add(first+2);indices.Add(first+3);
                    var batch=batches[batches.Count-1];batch.Count+=6;batches[batches.Count-1]=batch;
                }
                mesh??=new Mesh{name="Crown deterministic forest",hideFlags=HideFlags.DontSave,indexFormat=IndexFormat.UInt32};
                mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetColors(colors);mesh.subMeshCount=batches.Count;
                for(int i=0;i<batches.Count;i++)mesh.SetTriangles(indices,batches[i].Start,batches[i].Count,i,false,0);
                mesh.RecalculateBounds();
            }
            finally{vertices.CollectToPool();uvs.CollectToPool();colors.CollectToPool();indices.CollectToPool();}
        }
        public void Prepare(Material terrainMaterial)
        {
            if(disposed)throw new ObjectDisposedException(nameof(CrownForestLayout));
            if(surface==null || !surface.IsCreated() || revision!=factions.Revision)
            {
                Generate();BuildMesh();
                if(composition==null)
                {
                    var source=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/UI"),m=>m.name=="Crown_ForestComposition");
                    if(source==null)throw new ArgumentException("Missing forest composition material");
                    composition=new Material(source){hideFlags=HideFlags.DontSave};
                }
                if(surface==null)
                {
                    float pixels=Mathf.Min(CrownMapZoom.CellPixels*CrownMapZoom.ArtResolutionZoom,4096f/Mathf.Max(map.Width,map.Height));
                    surface=new RenderTexture(Mathf.Max(1,Mathf.RoundToInt(map.Width*pixels)),Mathf.Max(1,Mathf.RoundToInt(map.Height*pixels)),0,RenderTextureFormat.ARGB32)
                    {name="Crown cached individual forest",hideFlags=HideFlags.DontSave,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,useMipMap=true,autoGenerateMips=false};
                }
                if(!surface.IsCreated())surface.Create();
                composition.SetTexture("_ForestTex",terrainMaterial.GetTexture("_ForestTex"));factions.Bind(composition);
                composition.SetFloat("_UseFactionTextures",1);
                foreach(var batch in batches)
                    if(batch.SpriteKey!=null)
                    {
                        if(!componentMaterials.TryGetValue(batch.SpriteKey,out var component))
                        {
                            var sprite=ResourceApi.LoadSprite(batch.SpriteKey);
                            if(sprite==null)throw new ArgumentException("Missing forest component sprite: "+batch.SpriteKey);
                            component=new Material(composition){name="Crown forest component "+batch.SpriteKey,hideFlags=HideFlags.DontSave};
                            component.SetTexture("_ForestTex",sprite.texture);component.SetFloat("_UseFactionTextures",0);
                            componentMaterials.Add(batch.SpriteKey,component);
                        }
                    }
                var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;
                GL.PushMatrix();
                try
                {
                    RenderTexture.active=surface;GL.Clear(false,true,Color.clear);GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    GL.LoadPixelMatrix(0,map.Width,map.Height,0);
                    for(int i=0;i<batches.Count;i++)
                    {
                        var draw=batches[i].SpriteKey==null?composition:componentMaterials[batches[i].SpriteKey];
                        draw.SetPass(0);Graphics.DrawMeshNow(mesh,Matrix4x4.identity,i);
                    }
                    surface.GenerateMips();revision=factions.Revision;BakeCount++;
                }
                finally{GL.PopMatrix();RenderTexture.active=previous;GL.sRGBWrite=srgb;}
            }
            terrainMaterial.SetTexture("_ForestSurface",surface);
        }
        private static void Destroy(UnityEngine.Object value)
        {if(value==null)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(surface!=null)surface.Release();Destroy(surface);Destroy(mesh);Destroy(composition);surface=null;mesh=null;composition=null;
            trees.Clear();trees.CollectToPool();
            batches.Clear();batches.CollectToPool();foreach(var material in componentMaterials.Values)Destroy(material);componentMaterials.Clear();componentMaterials.CollectToPool();
        }
    }
}
