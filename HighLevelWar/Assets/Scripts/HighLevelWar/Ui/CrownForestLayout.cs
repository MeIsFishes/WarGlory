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
        public readonly bool NoShadow;
        public readonly Rect DrawRect;
        public readonly Rect SourceUv;
        public readonly Vector2 Foot;
        public readonly float RotationDegrees;
        public CrownForestTemplatePlacement(CrownCell cell,CrownForestTemplate template,CrownForestTemplateDocument document,Rect drawRect,float rotationDegrees=0)
        {
            Cell=cell;Template=template;AtlasSpriteKey=document.AtlasSpriteKey;OutlinePixels=document.OutlinePixels;
            NoShadow=false;
            DrawRect=drawRect;SourceUv=template.SourceUv;Foot=new Vector2(cell.X+.5f,cell.Y+1);
            RotationDegrees=rotationDegrees;
        }
        public CrownForestTemplatePlacement(CrownForestTemplatePlacement group,CrownForestPlantModel model,Vector2 root)
        {
            Cell=group.Cell;Template=group.Template;AtlasSpriteKey=group.AtlasSpriteKey;OutlinePixels=group.OutlinePixels;
            NoShadow=model.NoShadow;
            SourceUv=model.SourceUv;Foot=new Vector2(Cell.X,Cell.Y)+root;
            DrawRect=new Rect(Foot-Vector2.Scale(model.Root,model.Size),model.Size);
            RotationDegrees=0;
        }
        private CrownForestTemplatePlacement(CrownForestTemplatePlacement source,Rect drawRect)
        {
            Cell=source.Cell;Template=source.Template;AtlasSpriteKey=source.AtlasSpriteKey;OutlinePixels=source.OutlinePixels;
            NoShadow=source.NoShadow;
            DrawRect=drawRect;SourceUv=source.SourceUv;Foot=source.Foot+(drawRect.position-source.DrawRect.position);
            RotationDegrees=source.RotationDegrees;
        }
        internal CrownForestTemplatePlacement InsideMap(Vector2 mapSize)
        {
            var position=new Vector2(
                Mathf.Clamp(DrawRect.x,0,mapSize.x-DrawRect.width),
                Mathf.Clamp(DrawRect.y,0,mapSize.y-DrawRect.height));
            return position.Equals(DrawRect.position)?this:new CrownForestTemplatePlacement(this,new Rect(position,DrawRect.size));
        }
        public static int CompareDepth(CrownForestTemplatePlacement a,CrownForestTemplatePlacement b)
        {
            int order=a.Cell.Y.CompareTo(b.Cell.Y);
            if(order!=0)return order;
            order=a.Foot.y.CompareTo(b.Foot.y);
            return order!=0?order:b.Foot.x.CompareTo(a.Foot.x);
        }
    }

    /// <summary>Authored forest or ground templates with shared selection, composition and ownership lifetime.</summary>
    public sealed class CrownForestLayout : IDisposable
    {
        private const uint MeadowRotationSalt=58439u;
        private const uint RoadDecorationSalt=7319u;
        private const uint RoadShoulderSalt=48149u;
        private const float MaximumMeadowRotation=18f;
        private struct DrawBatch {public (string Atlas,float Outline) Key;public int Start,Count;}
        private readonly CrownMapDefinition map;
        private readonly CrownFactionTerrainLayout factions;
        private readonly CrownTerrain[] terrain;
        private readonly CrownForestBoundary[] boundaries;
        private readonly CrownForestTemplateDocument neutral;
        private readonly bool meadow;
        private readonly bool[] occupied;
        private readonly CrownForestTemplateDocument[] documents;
        private readonly int[] forestCells,selected;
        private readonly ulong[] domains,tried;
        private readonly int forestCount;
        private readonly List<CrownForestTemplatePlacement> placements;
        private readonly List<CrownForestTemplatePlacement> roadDecorations;
        private readonly List<CrownForestTemplatePlacement> trees;
        private readonly List<DrawBatch> batches;
        private readonly Dictionary<(string Atlas,float Outline),Material> materials;
        private readonly Dictionary<(string Atlas,float Outline),Material> drawingMaterials;
        private readonly Dictionary<string,Sprite> drawingSprites;
        private readonly CommandBuffer commands=new(){name="Crown forest template composition"};
        private Mesh mesh;
        private RenderTexture surface;
        private bool disposed;
        private int revision=-1;
        public RenderTexture Surface=>surface;
        public int BakeCount {get;private set;}
        public IReadOnlyList<CrownForestTemplatePlacement> Placements=>placements;
        public IReadOnlyList<CrownForestTemplatePlacement> RoadDecorations=>roadDecorations??(IReadOnlyList<CrownForestTemplatePlacement>)Array.Empty<CrownForestTemplatePlacement>();
        public IReadOnlyList<CrownForestTemplatePlacement> Drawings=>meadow?placements:trees;
        public Material DrawingMaterial(CrownForestTemplatePlacement placement)
        {
            var key=(placement.AtlasSpriteKey,placement.OutlinePixels);
            if(!drawingMaterials.TryGetValue(key,out var material))
            {
                material=new Material(materials[key]){name="Crown cell grove "+key.AtlasSpriteKey,hideFlags=HideFlags.DontSave};
                material.SetFloat("_SpriteUv",1);
                material.SetInt("_StencilWriteMask",CrownSpriteOrder.UnitStencilBit);
                drawingMaterials.Add(key,material);
            }
            return material;
        }
        public Sprite DrawingSprite(CrownForestTemplatePlacement placement)
        {
            if(!drawingSprites.TryGetValue(placement.AtlasSpriteKey,out var sprite))
            {
                var texture=(Texture2D)materials[(placement.AtlasSpriteKey,placement.OutlinePixels)].GetTexture("_ForestTemplateTex");
                sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                sprite.hideFlags=HideFlags.HideAndDontSave;
                drawingSprites.Add(placement.AtlasSpriteKey,sprite);
            }
            return sprite;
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
            {
                occupied=new bool[count];
                foreach(var building in map.Buildings)
                {
                    CoverGround(building.Anchor);
                    foreach(var cell in building.Members)CoverGround(cell);
                }
            }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                int index=y*map.Width+x;
                var type=terrain[index];
                if(!CanDecorate(x,y,type))continue;
                forestCells[forestCount++]=index;
                if(!CanDecorate(x,y-1,type))boundaries[index]|=CrownForestBoundary.Top;
                if(!CanDecorate(x,y+1,type))boundaries[index]|=CrownForestBoundary.Bottom;
                if(!CanDecorate(x-1,y,type))boundaries[index]|=CrownForestBoundary.Left;
                if(!CanDecorate(x+1,y,type))boundaries[index]|=CrownForestBoundary.Right;
            }
            var text=ResourceApi.LoadTextAsset(meadow?"CrownMeadowTemplates_Neutral":"CrownForestTemplates_Neutral");
            neutral=text==null?throw new ArgumentException("Missing neutral forest templates"):JsonUtility.FromJson<CrownForestTemplateDocument>(text.text);
            neutral.Validate();
            if(!meadow)neutral.AtlasSpriteKey=factions.ResolveTexture(CrownTerrain.Forest).SpriteKey;
            placements=SimplePool<List<CrownForestTemplatePlacement>>.Alloc();placements.Clear();
            if(meadow){roadDecorations=SimplePool<List<CrownForestTemplatePlacement>>.Alloc();roadDecorations.Clear();}
            if(!meadow){trees=SimplePool<List<CrownForestTemplatePlacement>>.Alloc();trees.Clear();}
            batches=SimplePool<List<DrawBatch>>.Alloc();batches.Clear();
            materials=SimplePool<Dictionary<(string Atlas,float Outline),Material>>.Alloc();materials.Clear();
            drawingMaterials=SimplePool<Dictionary<(string Atlas,float Outline),Material>>.Alloc();drawingMaterials.Clear();
            drawingSprites=SimplePool<Dictionary<string,Sprite>>.Alloc();drawingSprites.Clear();

            void CoverGround(CrownCell cell)
            {
                int index=cell.Y*map.Width+cell.X;
                terrain[index]=CrownTerrain.Road;occupied[index]=true;
            }
        }
        private bool CanDecorate(int x,int y,CrownTerrain type)
        {
            if(x<0 || y<0 || x>=map.Width || y>=map.Height)return false;
            int index=y*map.Width+x;
            return terrain[index]==type && (meadow?(type==CrownTerrain.Plain || type==CrownTerrain.Road && !occupied[index]):type==CrownTerrain.Forest);
        }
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
            placements.Clear();roadDecorations?.Clear();trees?.Clear();Array.Fill(selected,-1);Array.Clear(tried,0,tried.Length);
            for(int i=0;i<forestCount;i++)
            {
                int index=forestCells[i];int faction=factions.FactionAt(new CrownCell(index%map.Width,index/map.Width));
                var factionDocument=faction<0?null:CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument;
                bool onRoad=meadow && terrain[index]==CrownTerrain.Road;
                var document=onRoad?factionDocument?.RoadDecorationTemplates:(meadow?factionDocument?.MeadowTemplates:factionDocument?.ForestTemplates)??neutral;
                if(document==null || meadow && !onRoad && factionDocument?.SuppressMeadow==true)
                {
                    documents[index]=null;selected[index]=-2;domains[index]=0;continue;
                }
                documents[index]=document;ulong mask=0;
                uint salt=(uint)(map.Width+map.Height*257+5819)+(onRoad?RoadDecorationSalt:0);
                if(CrownTerrainAdapter.Hash(index%map.Width,index/map.Width,salt)<document.EmptyProbability)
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
            var mapSize=new Vector2(map.Width,map.Height);
            for(int i=0;i<forestCount;i++)
            {
                int index=forestCells[i];var document=documents[index];
                if(selected[index]<0)continue;
                var cell=new CrownCell(index%map.Width,index/map.Width);var template=document.Templates[selected[index]];
                if(meadow && terrain[index]==CrownTerrain.Road)
                {
                    roadDecorations.Add(new CrownForestTemplatePlacement(cell,template,document,RoadDecorationRect(cell,template)));
                    continue;
                }
                float angle=meadow?Mathf.Lerp(-MaximumMeadowRotation,MaximumMeadowRotation,
                    CrownTerrainAdapter.Hash(cell.X,cell.Y,MeadowRotationSalt)):0;
                var placement=new CrownForestTemplatePlacement(cell,template,document,DrawingRect(cell,template),angle);
                placements.Add(placement);
                if(meadow)continue;
                if(!document.HasIndividualModels){trees.Add(placement.InsideMap(mapSize));continue;}
                foreach(var plant in template.Plants)
                    trees.Add(new CrownForestTemplatePlacement(placement,document.Models[plant.Model],plant.Root).InsideMap(mapSize));
            }
            trees?.Sort(CrownForestTemplatePlacement.CompareDepth);
        }
        private Rect RoadDecorationRect(CrownCell cell,CrownForestTemplate template)
        {
            var bounds=(Rect)template.ContentBounds;
            var drawing=DrawingRect(cell,template);
            float side=CrownTerrainAdapter.Hash(cell.X,cell.Y,RoadShoulderSalt)<.5f?-1:1;
            int west=Connects(cell.X-1,cell.Y)?1:0,east=Connects(cell.X+1,cell.Y)?1:0;
            int north=Connects(cell.X,cell.Y-1)?1:0,south=Connects(cell.X,cell.Y+1)?1:0;
            var shoulder=west+east==0 && north+south>0?new Vector2(side,0):
                north+south==0?new Vector2(0,side):new Vector2(west-east,north-south);
            if(shoulder==Vector2.zero)
                shoulder=new Vector2(side,CrownTerrainAdapter.Hash(cell.X,cell.Y,RoadShoulderSalt+1)<.5f?-1:1);
            var shift=shoulder.normalized*template.RoadsideOffset;
            if(west+east==1 && north+south==1 && template.RoadsideOffset>0)
            {
                // Place the group beside an approach, where ordinary and eased
                // turns converge towards a connected face. The apex can move
                // far into the tile when several corners form a longer curve.
                const float along=.28f,radius=.5f;
                float across=radius-Mathf.Sqrt(radius*radius-(radius-along)*(radius-along))-template.RoadsideOffset;
                shift=Vector2.Scale(new Vector2(east-west,south-north),
                    side>0?new Vector2(along,across):new Vector2(across,along));
            }
            // Keep painted pixels inside the road cell where its overlay is composited.
            float left=cell.X+.015f-drawing.xMin-bounds.xMin*drawing.width;
            float right=cell.X+.985f-drawing.xMin-bounds.xMax*drawing.width;
            float top=cell.Y+.015f-drawing.yMin-bounds.yMin*drawing.height;
            float bottom=cell.Y+.985f-drawing.yMin-bounds.yMax*drawing.height;
            drawing.position+=new Vector2(Mathf.Clamp(shift.x,left,right),Mathf.Clamp(shift.y,top,bottom));
            return drawing;

            bool Connects(int x,int y)
            {
                if(x<0 || y<0 || x>=map.Width || y>=map.Height)return false;
                int index=y*map.Width+x;
                return !occupied[index] && (terrain[index]==CrownTerrain.Road || terrain[index]==CrownTerrain.Bridge);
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
        private static void AppendQuad(List<Vector3> vertices,CrownForestTemplatePlacement placement)
        {
            Rect rect=placement.DrawRect;
            if(placement.RotationDegrees==0)
            {
                vertices.Add(new Vector3(rect.xMin,rect.yMin,0));vertices.Add(new Vector3(rect.xMax,rect.yMin,0));
                vertices.Add(new Vector3(rect.xMax,rect.yMax,0));vertices.Add(new Vector3(rect.xMin,rect.yMax,0));
                return;
            }

            float angle=placement.RotationDegrees*Mathf.Deg2Rad;
            float sin=Mathf.Sin(angle),cos=Mathf.Cos(angle);
            var right=new Vector2(cos,sin);
            var down=new Vector2(-sin,cos);
            var half=rect.size*.5f;

            // Fit the rotated visible silhouette inside its original drawing area, leaving the transparent UV margins intact.
            Rect content=placement.Template.ContentBounds;
            var offset=Vector2.Scale(content.center-Vector2.one*.5f,rect.size);
            var extent=Vector2.Scale(content.size,half);
            var rotatedOffset=right*offset.x+down*offset.y;
            float expandedX=Mathf.Abs(rotatedOffset.x)+Mathf.Abs(cos)*extent.x+Mathf.Abs(sin)*extent.y;
            float expandedY=Mathf.Abs(rotatedOffset.y)+Mathf.Abs(sin)*extent.x+Mathf.Abs(cos)*extent.y;
            float fit=Mathf.Min(1f,Mathf.Min(half.x/expandedX,half.y/expandedY));
            var x=right*(half.x*fit);
            var y=down*(half.y*fit);
            var center=rect.center;
            vertices.Add(center-x-y);vertices.Add(center+x-y);
            vertices.Add(center+x+y);vertices.Add(center-x+y);
        }

        private void BuildMesh()
        {
            var vertices=SimplePool<List<Vector3>>.Alloc();var uvs=SimplePool<List<Vector2>>.Alloc();var bounds=SimplePool<List<Vector4>>.Alloc();var indices=SimplePool<List<int>>.Alloc();
            try
            {
                vertices.Clear();uvs.Clear();bounds.Clear();indices.Clear();batches.Clear();
                var drawings=Drawings;
                int count=drawings.Count+(roadDecorations?.Count??0);
                for(int drawIndex=0;drawIndex<count;drawIndex++)
                {
                    var placement=drawIndex<drawings.Count?drawings[drawIndex]:roadDecorations[drawIndex-drawings.Count];
                    var key=(placement.AtlasSpriteKey,placement.OutlinePixels);
                    if(batches.Count==0 || batches[batches.Count-1].Key!=key)
                        batches.Add(new DrawBatch{Key=key,Start=indices.Count});
                    int first=vertices.Count;
                    AppendQuad(vertices,placement);
                    Rect uv=placement.SourceUv;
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
            if(roadDecorations!=null){roadDecorations.Clear();roadDecorations.CollectToPool();}
            if(trees!=null){trees.Clear();trees.CollectToPool();}
            foreach(var material in materials.Values)Destroy(material);materials.Clear();materials.CollectToPool();
            foreach(var material in drawingMaterials.Values)Destroy(material);drawingMaterials.Clear();drawingMaterials.CollectToPool();
            foreach(var sprite in drawingSprites.Values)Destroy(sprite);drawingSprites.Clear();drawingSprites.CollectToPool();
        }
    }
}
