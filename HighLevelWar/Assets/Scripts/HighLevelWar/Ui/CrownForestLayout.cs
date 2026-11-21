using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
using UnityEngine.Rendering;

namespace HighLevelWar
{
    [Flags] public enum CrownForestBoundary {None=0,Top=1,Bottom=2,Left=4,Right=8}
    public readonly struct CrownForestTemplatePlacement
    {
        public readonly CrownCell Cell;
        public readonly CrownForestTemplate Template;
        public readonly string AtlasSpriteKey;
        public readonly float OutlinePixels;
        public readonly Rect DrawRect;
        public CrownForestTemplatePlacement(CrownCell cell,CrownForestTemplate template,CrownForestTemplateDocument document,Rect drawRect)
        {Cell=cell;Template=template;AtlasSpriteKey=document.AtlasSpriteKey;OutlinePixels=document.OutlinePixels;DrawRect=drawRect;}
    }

    /// <summary>Authored forest or meadow templates; both layers share selection, composition and ownership lifetime.</summary>
    public sealed class CrownForestLayout : IDisposable
    {
        private struct DrawBatch {public (string Atlas,float Outline) Key;public int Start,Count;}
        private readonly CrownMapDefinition map;
        private readonly CrownFactionTerrainLayout factions;
        private readonly CrownTerrain[] terrain;
        private readonly CrownForestBoundary[] boundaries;
        private readonly CrownForestTemplateDocument neutral;
        private readonly bool meadow;
        private readonly CrownForestTemplateDocument[] documents;
        private readonly int[] forestCells,selected;
        private readonly ulong[] domains,tried;
        private readonly int forestCount;
        private readonly List<CrownForestTemplatePlacement> placements;
        private readonly List<DrawBatch> batches;
        private readonly Dictionary<(string Atlas,float Outline),Material> materials;
        private readonly Dictionary<(string Atlas,float Outline),Material> drawingMaterials;
        private readonly CommandBuffer commands=new(){name="Crown forest template composition"};
        private Mesh mesh;
        private RenderTexture surface;
        private bool disposed;
        private int revision=-1;
        public RenderTexture Surface=>surface;
        public int BakeCount {get;private set;}
        public IReadOnlyList<CrownForestTemplatePlacement> Placements=>placements;
        public Material DrawingMaterial(CrownForestTemplatePlacement placement)
        {
            var key=(placement.AtlasSpriteKey,placement.OutlinePixels);
            if(!drawingMaterials.TryGetValue(key,out var material))
            {
                material=new Material(materials[key]){name="Crown cell grove "+key.AtlasSpriteKey,hideFlags=HideFlags.DontSave};
                material.SetFloat("_SpriteUv",1);drawingMaterials.Add(key,material);
            }
            return material;
        }
        public CrownForestBoundary BoundaryAt(CrownCell cell)=>boundaries[cell.Y*map.Width+cell.X];

        public CrownForestLayout(CrownMapDefinition source,CrownFactionTerrainLayout ownership,bool meadow=false)
        {
            map=source;factions=ownership;this.meadow=meadow;int count=checked(map.Width*map.Height);
            terrain=new CrownTerrain[count];boundaries=new CrownForestBoundary[count];
            documents=new CrownForestTemplateDocument[count];selected=new int[count];
            domains=new ulong[count];tried=new ulong[count];forestCells=new int[count];
            foreach(var tile in map.Terrain)terrain[tile.Cell.Y*map.Width+tile.Cell.X]=tile.Terrain;
            if(meadow)
                foreach(var building in map.Buildings)
                {
                    terrain[building.Anchor.Y*map.Width+building.Anchor.X]=CrownTerrain.Road;
                    foreach(var cell in building.Members)terrain[cell.Y*map.Width+cell.X]=CrownTerrain.Road;
                }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                if(!IsForest(x,y))continue;
                int index=y*map.Width+x;forestCells[forestCount++]=index;
                if(!IsForest(x,y-1))boundaries[index]|=CrownForestBoundary.Top;
                if(!IsForest(x,y+1))boundaries[index]|=CrownForestBoundary.Bottom;
                if(!IsForest(x-1,y))boundaries[index]|=CrownForestBoundary.Left;
                if(!IsForest(x+1,y))boundaries[index]|=CrownForestBoundary.Right;
            }
            var text=ResourceApi.LoadTextAsset(meadow?"CrownMeadowTemplates_Neutral":"CrownForestTemplates_Neutral");
            neutral=text==null?throw new ArgumentException("Missing neutral forest templates"):JsonUtility.FromJson<CrownForestTemplateDocument>(text.text);
            neutral.Validate();
            if(!meadow)neutral.AtlasSpriteKey=factions.ResolveTexture(CrownTerrain.Forest).SpriteKey;
            placements=SimplePool<List<CrownForestTemplatePlacement>>.Alloc();placements.Clear();
            batches=SimplePool<List<DrawBatch>>.Alloc();batches.Clear();
            materials=SimplePool<Dictionary<(string Atlas,float Outline),Material>>.Alloc();materials.Clear();
            drawingMaterials=SimplePool<Dictionary<(string Atlas,float Outline),Material>>.Alloc();drawingMaterials.Clear();
        }
        private bool IsForest(int x,int y)=>x>=0 && y>=0 && x<map.Width && y<map.Height && terrain[y*map.Width+x]==(meadow?CrownTerrain.Plain:CrownTerrain.Forest);
        private bool Eligible(CrownForestTemplate template,int index)
        {
            if(template.Weight<=0 || !template.AllowBoundary && boundaries[index]!=CrownForestBoundary.None)return false;
            int x=index%map.Width,y=index/map.Width;
            foreach(var requirement in template.RequiredCells)
            {
                int nx=x+requirement.Offset.x,ny=y+requirement.Offset.y;
                if(nx<0 || ny<0 || nx>=map.Width || ny>=map.Height || terrain[ny*map.Width+nx]!=requirement.Type)return false;
            }
            return true;
        }
        private bool Matches(int neighbour,string id)=>selected[neighbour]>=0 && documents[neighbour].Templates[selected[neighbour]].Id==id;
        private void Generate()
        {
            placements.Clear();Array.Fill(selected,-1);Array.Clear(tried,0,tried.Length);
            for(int i=0;i<forestCount;i++)
            {
                int index=forestCells[i];int faction=factions.FactionAt(new CrownCell(index%map.Width,index/map.Width));
                var factionDocument=faction<0?null:CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument;
                var document=(meadow?factionDocument?.MeadowTemplates:factionDocument?.ForestTemplates)??neutral;
                documents[index]=document;ulong mask=0;
                if(CrownTerrainAdapter.Hash(index%map.Width,index/map.Width,(uint)(map.Width+map.Height*257+5819))<document.EmptyProbability)
                {selected[index]=-2;domains[index]=0;continue;}
                for(int t=0;t<document.Templates.Length;t++)if(Eligible(document.Templates[t],index))mask|=1UL<<t;
                domains[index]=mask;
                if(mask==0)throw new InvalidOperationException("No eligible forest template at "+index%map.Width+","+index/map.Width);
            }
            // Iterative backtracking also handles custom terrain conditions without breaking adjacency.
            // The authored palettes have seven unrestricted options, so normally this is a single linear pass.
            int cursor=0,attempts=0;
            while(cursor<forestCount)
            {
                if(cursor<0 || ++attempts>1000000)throw new InvalidOperationException("Forest template conditions cannot satisfy shared-edge uniqueness");
                int index=forestCells[cursor],x=index%map.Width,y=index/map.Width,best=-1;
                if(selected[index]==-2){cursor++;continue;}
                float rank=float.PositiveInfinity;var options=documents[index].Templates;ulong available=domains[index]&~tried[index];
                for(int t=0;t<options.Length;t++)
                {
                    if((available&(1UL<<t))==0)continue;
                    var option=options[t];
                    if(x>0 && Matches(index-1,option.Id) || y>0 && Matches(index-map.Width,option.Id))continue;
                    float hash=Mathf.Max(.000001f,CrownTerrainAdapter.Hash(x,y,(uint)(map.Width+map.Height*257+t*131+913)));
                    float score=-Mathf.Log(hash)/option.Weight;
                    if(score<rank){rank=score;best=t;}
                }
                if(best<0)
                {
                    selected[index]=-1;tried[index]=0;
                    do{cursor--;}while(cursor>=0 && selected[forestCells[cursor]]==-2);
                    continue;
                }
                selected[index]=best;tried[index]|=1UL<<best;cursor++;
            }
            for(int i=0;i<forestCount;i++)
            {
                int index=forestCells[i];var document=documents[index];
                if(selected[index]<0)continue;
                var cell=new CrownCell(index%map.Width,index/map.Width);var template=document.Templates[selected[index]];
                placements.Add(new CrownForestTemplatePlacement(cell,template,document,DrawingRect(cell,template)));
            }
        }
        private Rect DrawingRect(CrownCell cell,CrownForestTemplate template)
        {
            if(meadow)return new Rect(cell.X+template.DrawOffset.x,cell.Y+template.DrawOffset.y,template.DrawSize.x,template.DrawSize.y);
            Rect content=template.ContentBounds;var edges=BoundaryAt(cell);
            var size=template.DrawSize;var offset=template.DrawOffset;
            // Fit the complete painted group, never crop individual crowns or generate trees.
            float scale=Mathf.Min(1,1.17f/(content.height*size.y));
            if((edges&(CrownForestBoundary.Left|CrownForestBoundary.Right))==(CrownForestBoundary.Left|CrownForestBoundary.Right))
                scale=Mathf.Min(scale,1.16f/(content.width*size.x));
            offset+=size*(1-scale)*.5f;size*=scale;
            float bottom=offset.y+content.yMax*size.y;
            if(bottom>.99f)offset.y-=bottom-.99f;
            float top=offset.y+content.yMin*size.y;
            if(top<-.18f)offset.y+=-.18f-top;
            if((edges&CrownForestBoundary.Left)!=0)
                offset.x+=Mathf.Max(0,-.08f-(offset.x+content.xMin*size.x));
            if((edges&CrownForestBoundary.Right)!=0)
                offset.x-=Mathf.Max(0,offset.x+content.xMax*size.x-1.08f);
            return new Rect(cell.X+offset.x,cell.Y+offset.y,size.x,size.y);
        }
        private void BuildMesh()
        {
            var vertices=SimplePool<List<Vector3>>.Alloc();var uvs=SimplePool<List<Vector2>>.Alloc();var bounds=SimplePool<List<Vector4>>.Alloc();var indices=SimplePool<List<int>>.Alloc();
            try
            {
                vertices.Clear();uvs.Clear();bounds.Clear();indices.Clear();batches.Clear();
                foreach(var placement in placements)
                {
                    var key=(placement.AtlasSpriteKey,placement.OutlinePixels);
                    if(batches.Count==0 || batches[batches.Count-1].Key!=key)
                        batches.Add(new DrawBatch{Key=key,Start=indices.Count});
                    var template=placement.Template;var rect=placement.DrawRect;var size=rect.size;
                    float left=rect.x,top=rect.y;
                    int first=vertices.Count;
                    vertices.Add(new Vector3(left,top,0));vertices.Add(new Vector3(left+size.x,top,0));
                    vertices.Add(new Vector3(left+size.x,top+size.y,0));vertices.Add(new Vector3(left,top+size.y,0));
                    Rect uv=template.SourceUv;
                    uvs.Add(new Vector2(uv.xMin,uv.yMax));uvs.Add(new Vector2(uv.xMax,uv.yMax));
                    uvs.Add(new Vector2(uv.xMax,uv.yMin));uvs.Add(new Vector2(uv.xMin,uv.yMin));
                    for(int i=0;i<4;i++)bounds.Add(new Vector4(uv.xMin,uv.yMin,uv.xMax,uv.yMax));
                    indices.Add(first);indices.Add(first+1);indices.Add(first+2);indices.Add(first);indices.Add(first+2);indices.Add(first+3);
                    var batch=batches[batches.Count-1];batch.Count+=6;batches[batches.Count-1]=batch;
                }
                mesh??=new Mesh{name="Crown whole-cell forest templates",hideFlags=HideFlags.DontSave,indexFormat=IndexFormat.UInt32};
                mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetUVs(1,bounds);mesh.subMeshCount=batches.Count;
                for(int i=0;i<batches.Count;i++)mesh.SetTriangles(indices,batches[i].Start,batches[i].Count,i,false,0);
                mesh.RecalculateBounds();
            }
            finally{vertices.CollectToPool();uvs.CollectToPool();bounds.CollectToPool();indices.CollectToPool();}
        }
        public void Prepare(Material terrainMaterial)
        {
            if(disposed)throw new ObjectDisposedException(nameof(CrownForestLayout));
            if(surface==null || !surface.IsCreated() || revision!=factions.Revision)
            {
                Generate();BuildMesh();
                foreach(var batch in batches)
                    if(!materials.ContainsKey(batch.Key))
                    {
                        var sprite=ResourceApi.LoadSprite(batch.Key.Atlas);
                        if(sprite==null)throw new ArgumentException("Missing forest template atlas: "+batch.Key.Atlas);
                        var source=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/UI"),m=>m.name=="Crown_ForestComposition");
                        if(source==null)throw new ArgumentException("Missing forest composition material");
                        var material=new Material(source){name="Crown grove atlas "+batch.Key.Atlas,hideFlags=HideFlags.DontSave};
                        material.SetTexture("_ForestTemplateTex",sprite.texture);material.SetFloat("_OutlinePixels",batch.Key.Outline);materials.Add(batch.Key,material);
                    }
                if(surface==null)
                {
                    float pixels=Mathf.Min(CrownMapZoom.CellPixels*CrownMapZoom.ArtResolutionZoom,4096f/Mathf.Max(map.Width,map.Height));
                    surface=new RenderTexture(Mathf.Max(1,Mathf.RoundToInt(map.Width*pixels)),Mathf.Max(1,Mathf.RoundToInt(map.Height*pixels)),0,RenderTextureFormat.ARGB32)
                    {name="Crown cached forest templates",hideFlags=HideFlags.DontSave,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,useMipMap=true,autoGenerateMips=false};
                }
                if(!surface.IsCreated())surface.Create();
                var previous=RenderTexture.active;commands.Clear();
                try
                {
                    commands.SetRenderTarget(surface);commands.SetViewport(new Rect(0,0,surface.width,surface.height));
                    commands.ClearRenderTarget(false,true,Color.clear);
                    commands.SetViewProjectionMatrices(Matrix4x4.identity,Matrix4x4.Ortho(0,map.Width,map.Height,0,-1,1));
                    for(int i=0;i<batches.Count;i++)commands.DrawMesh(mesh,Matrix4x4.identity,materials[batches[i].Key],i,0);
                    commands.GenerateMips(surface);Graphics.ExecuteCommandBuffer(commands);
                    revision=factions.Revision;BakeCount++;
                }
                finally{RenderTexture.active=previous;commands.Clear();}
            }
            terrainMaterial.SetTexture(meadow?"_MeadowSurface":"_ForestSurface",surface);
        }
        private static void Destroy(UnityEngine.Object value)
        {if(value==null)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose()
        {
            if(disposed)return;disposed=true;commands.Release();
            if(surface!=null)surface.Release();Destroy(surface);Destroy(mesh);surface=null;mesh=null;
            placements.Clear();placements.CollectToPool();batches.Clear();batches.CollectToPool();
            foreach(var material in materials.Values)Destroy(material);materials.Clear();materials.CollectToPool();
            foreach(var material in drawingMaterials.Values)Destroy(material);drawingMaterials.Clear();drawingMaterials.CollectToPool();
        }
    }
}
