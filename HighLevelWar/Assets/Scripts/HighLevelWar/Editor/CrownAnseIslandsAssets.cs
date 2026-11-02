using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Authored nine-island map and its registered whole-compound artwork.</summary>
    public static class CrownAnseIslandsAssets
    {
        private const string Art="Assets/Resources/Crown/Art/Buildings/AnseIslands/";
        private const string CatalogPath="Assets/Resources/Crown/Data/CrownMapCatalogData.asset";
        private static readonly string[] Routes={"Farm","Trade","Barracks","Stables","Forge","CavalrySchool"};
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            using(var scope=new CrownVerificationDataScope())
            {
                var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(CatalogPath);
                var draft=UnityEngine.Object.Instantiate(catalog);
                draft.name=catalog.name;
                try
                {
                    if(draft.Template("anse-village-l-3")==null)AddTemplate(draft,"anse-village-l-3","小村庄","Crown_Anse_Village",2);
                    if(draft.Template("anse-military-4")==null)AddTemplate(draft,"anse-military-4","军事据点","Crown_Anse_Military",2);
                    if(draft.Template("anse-military-ew-4")==null)AddTemplate(draft,"anse-military-ew-4","东西军事据点","Crown_Anse_MilitaryEW",2);
                    if(draft.Template("anse-recruitment-4")==null)AddTemplate(draft,"anse-recruitment-4","征募所","Crown_Anse_Recruitment_Frame_01",2);
                    if(draft.Template("anse-blade-4")==null)AddTemplate(draft,"anse-blade-4","铸剑所","Crown_Anse_Blade_Frame_01",2);
                    if(draft.Template("anse-hospital-4")==null)AddTemplate(draft,"anse-hospital-4","医馆","Crown_Anse_Hospital_Frame_01",2);
                    if(draft.Template("anse-armorer-4")==null)AddTemplate(draft,"anse-armorer-4","铸甲匠","Crown_Anse_Armorer_Frame_01",2);
                    if(draft.Template("anse-mercenary-cross-20")==null)AddCampTemplate(draft);
                    // Retain the stable model ID and all artwork settings; complete its logical square.
                    var village=draft.Template("anse-village-l-3");
                    village.Name="CROWN_ANSE_VARIANT_SOUTH";
                    village.SpriteKey="Crown_Anse_Village_South_Empire_Frame_01";
                    foreach(string direction in new[]{"north","west","east"})
                    {
                        string id="anse-village-"+direction+"-4";
                        if(draft.Template(id)==null)AddTemplate(draft,id,direction switch
                        {
                            "north" => "CROWN_ANSE_VARIANT_NORTH",
                            "west" => "CROWN_ANSE_VARIANT_WEST",
                            "east" => "CROWN_ANSE_VARIANT_EAST",
                            _ => throw new ArgumentOutOfRangeException(nameof(direction))
                        },
                            "Crown_Anse_Village_"+(direction=="north"?"North":"West")+"_Empire_Frame_01",2);
                    }
                    if(!village.Footprint.Contains(new CrownCell(1,0)))village.Footprint.Add(new CrownCell(1,0));
                    var map=Map(draft);
                    ValidateLayout(map);
                    draft.Maps.RemoveAll(m=>m.Id==map.Id);draft.Maps.Add(map);
                    foreach(var b in draft.Find("anse-islands").Buildings)
                        try{CrownSettlementMenuRules.ValidateMenu(b,draft);}catch(Exception error){throw new ArgumentException(b.Id+": "+error.Message,error);}
                    CrownMapAuthoringValidation.Validate(draft);
                    Undo.RecordObject(catalog,"Author Anse Islands");EditorUtility.CopySerialized(draft,catalog);
                    EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
                }
                finally{UnityEngine.Object.DestroyImmediate(draft);}
            }
            ResourcesDictionaryBuilder.BuildResourcesDictionary();
            return "安塞列岛：50×50，八座外围岛屿等大，8 个2×2村庄，功能据点贴路并由树林分隔。";
        }

        public static void ImportArtwork()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            foreach(string atlas in new[]{"MilitaryAtlas","VillageAtlas"})
            {
                string path=Art+"Crown_Anse_"+atlas+".png";
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    ImageConversion.LoadImage(texture,File.ReadAllBytes(path));
                    int rows=atlas=="MilitaryAtlas"?8:4;
                    if(rows==8)RemoveFrameSpill(texture);
                    File.WriteAllBytes(path,texture.EncodeToPNG());
                    for(int route=0;route<rows/2;route++)
                    {
                        string name=atlas=="MilitaryAtlas"?Routes[route+2]:Routes[route];
                        Crop(texture,rows,3,route*2+1,"Crown_Anse_"+name);
                    }
                    Crop(texture,rows,0,0,"Crown_Anse_"+(atlas=="MilitaryAtlas"?"Military":"Village"));
                }
                finally{UnityEngine.Object.DestroyImmediate(texture);}
            }
            AssetDatabase.Refresh();
            foreach(string path in Directory.GetFiles(Art,"*.png"))
            {
                CrownAnimationResolutionAssets.ImportSprite(path.Replace('\\','/'));
                var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;
                importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;
                importer.SaveAndReimport();
            }
            ResourcesDictionaryBuilder.BuildResourcesDictionary();
        }
        private static Rect FrameRect(int width,int height,int rows,int col,int topRow)
        {
            int x0=Mathf.RoundToInt(col*width/4f),x1=Mathf.RoundToInt((col+1)*width/4f);
            int y0=Mathf.RoundToInt(height-(topRow+1)*height/(float)rows),y1=Mathf.RoundToInt(height-topRow*height/(float)rows);
            return new Rect(x0,y0,x1-x0,y1-y0);
        }
        // Each route's second row can share top scanlines with the preceding courtyard.
        // Preserve the central tower apex, removing only the neighbouring frame strip.
        private static void RemoveFrameSpill(Texture2D atlas)
        {
            for(int row=1;row<8;row+=2)for(int col=0;col<4;col++)
            {
                var rect=FrameRect(atlas.width,atlas.height,8,col,row);
                int w=(int)rect.width,h=(int)rect.height;
                var pixels=atlas.GetPixels((int)rect.x,(int)rect.y,w,h);
                int strip=Mathf.CeilToInt(h*.045f),seedY=h-strip-1;
                int left=w,right=-1;
                for(int x=0;x<w;x++)if(pixels[seedY*w+x].a>.1f){left=Math.Min(left,x);right=Math.Max(right,x);}
                for(int y=h-strip;y<h;y++)for(int x=0;x<w;x++)
                    if(x<left-1 || x>right+1)pixels[y*w+x]=Color.clear;
                atlas.SetPixels((int)rect.x,(int)rect.y,w,h,pixels);
            }
            atlas.Apply();
        }
        private static void Crop(Texture2D atlas,int rows,int col,int topRow,string key)
        {
            var rect=FrameRect(atlas.width,atlas.height,rows,col,topRow);
            int w=(int)rect.width,h=(int)rect.height;
            var cell=new Texture2D(w,h,TextureFormat.RGBA32,false);
            try
            {
                cell.SetPixels(atlas.GetPixels((int)rect.x,(int)rect.y,w,h));cell.Apply();
                File.WriteAllBytes(Art+key+".png",cell.EncodeToPNG());
            }
            finally{UnityEngine.Object.DestroyImmediate(cell);}
        }
        private static void AddTemplate(CrownMapCatalogData catalog,string id,string name,string sprite,int size)
        {
            var t=new CrownBuildingTemplate{Id=id,Name=name,SpriteKey=sprite,UseMapGround=true,
                ModelSize=Vector2.one*(size==3?3.6f:2.6f),ModelOffset=size==3?new Vector2(1.5f,1.5f):new Vector2(.5f,.2f)};
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                t.Footprint.Add(new CrownCell(x,y));
            // The historical village ID retains its original artwork and alignment.
            if(id=="anse-village-l-3")
            {
                t.OwnershipTintRegions.Add(new Rect(.11f,.54f,.38f,.36f));
                t.OwnershipTintRegions.Add(new Rect(.13f,.18f,.40f,.30f));
                t.OwnershipTintRegions.Add(new Rect(.57f,.22f,.34f,.33f));
            }
            else t.OwnershipTintRegions.Add(new Rect(.05f,.30f,.90f,.65f));
            t.Occluders.Add(new Rect(.08f,.15f,.84f,.8f));
            t.Validate();catalog.BuildingTemplates.RemoveAll(old=>old.Id==id);catalog.BuildingTemplates.Add(t);
        }
        private static void AddCampTemplate(CrownMapCatalogData catalog)
        {
            var t=new CrownBuildingTemplate{Id="anse-mercenary-cross-20",Name="雇佣兵营地 · 双格十字",SpriteKey="Crown_Anse_Mercenary",
                UseMapGround=true,ModelSize=Vector2.one*6.6f,ModelOffset=new Vector2(.5f,2.5f)};
            // Anchor is the west-most cell of the top arm; centre is (.5,2.5).
            for(int y=0;y<6;y++)for(int x=-2;x<4;x++)
                if(x>=0 && x<=1 || y>=2 && y<=3)t.Footprint.Add(new CrownCell(x,y));
            t.OwnershipTintRegions.Add(new Rect(.30f,.46f,.40f,.44f));
            t.Validate();catalog.BuildingTemplates.RemoveAll(old=>old.Id==t.Id);catalog.BuildingTemplates.Add(t);
        }
        public static string ApplyVisualFixes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            // Call after ImportArtwork and its synchronous imports have settled.
            ResourceApi.EditorOperation.RefreshResourcesIndex();
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(CatalogPath);
            Undo.RecordObject(catalog,"Anse visual fixes");
            AddTemplate(catalog,"anse-village-l-3","小村庄","Crown_Anse_Village",2);
            AddTemplate(catalog,"anse-military-ew-4","东西军事据点","Crown_Anse_MilitaryEW",2);
            AddCampTemplate(catalog);
            foreach(var map in catalog.Maps)foreach(var b in map.Buildings)
            {
                if(b.SettlementTemplateId=="anse-military-ew")b.TemplateId="anse-military-ew-4";
                if(b.SettlementTemplateId!="anse-mercenary")continue;
                b.TemplateId="anse-mercenary-cross-20";
                if(map.Id=="anse-islands")b.Anchor=new CrownCell(map.Width/2-1,map.Height/2-3);
                b.Members.Clear();foreach(var c in catalog.Template(b.TemplateId).Footprint)
                    if(c.X!=0 || c.Y!=0)b.Members.Add(new CrownCell(b.Anchor.X+c.X,b.Anchor.Y+c.Y));
            }
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            using(var scope=new CrownVerificationDataScope())
            {
                CrownMapAuthoringValidation.Validate(catalog);
            }
            return "Updated Anse templates, centered 20-cell cross camp and cleaned construction atlas.";
        }
        public static CrownMapDefinition Map(CrownMapCatalogData catalog)
        {
            var map=new CrownMapDefinition{Id="anse-islands",Name="安塞列岛",Width=50,Height=50,MaxPlayers=4,
                DescriptionKey="CROWN_ANSE_BONUS_MapDescription",InitialFood=100,InitialGold=50};
            var terrain=new CrownTerrain[map.Width,map.Height];
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)terrain[x,y]=CrownTerrain.Water;
            foreach(float x in new[]{8.5f,40.5f})foreach(float y in new[]{8.5f,40.5f})Island(terrain,x,y,5f);
            Island(terrain,24.5f,8.5f,5f);Island(terrain,24.5f,40.5f,5f);
            Island(terrain,8.5f,24.5f,5f);Island(terrain,40.5f,24.5f,5f);Island(terrain,24.5f,24.5f,5.5f);
            foreach(int y in new[]{8,40})for(int x=8;x<=41;x++)for(int d=0;d<2;d++)Road(terrain,x,y+d);
            foreach(int x in new[]{8,40})for(int y=8;y<=41;y++)for(int d=0;d<2;d++)Road(terrain,x+d,y);
            for(int x=8;x<=41;x++)for(int d=0;d<2;d++)Road(terrain,x,24+d);
            for(int y=8;y<=41;y++)for(int d=0;d<2;d++)Road(terrain,24+d,y);
            // Two-lane spurs face the authored gates directly. Mirror both axes across the four islands.
            var spurs=new List<CrownCell>{new CrownCell(5,7),new CrownCell(6,7),
                new CrownCell(10,11),new CrownCell(10,12)};
            for(int x=5;x<=7;x++)for(int y=8;y<=9;y++)spurs.Add(new CrownCell(x,y));
            foreach(var seed in spurs)
                foreach(var cell in Mirrors(seed.X,seed.Y))Road(terrain,cell.X,cell.Y);
            // Retain the outward lane and the two-lane central T junction.
            for(int x=22;x<=27;x++)if(x!=24 && x!=25)
                foreach(var cell in Symmetry(x,9))terrain[cell.X,cell.Y]=CrownTerrain.Plain;
            int n=0;
            foreach(int y in new[]{8,40})foreach(int x in new[]{8,40})
            {
                var b=Place(map,catalog,"spawn-"+(++n),"出生村庄 "+n,"village-spawn-4","village-spawn-4",x,y,40,5);b.SpawnPoint=true;b.Owner=n-1;
                // Mirror the two diagonal flanks toward each island's outer and inner villages.
                map.Units.Add(new CrownUnitPlacement{UnitId="Empire_Spearman",Owner=n-1,Cell=new CrownCell(x==8?7:42,y==8?7:42)});
                map.Units.Add(new CrownUnitPlacement{UnitId="Empire_Archer",Owner=n-1,Cell=new CrownCell(x==8?10:39,y==8?10:39)});
            }
            int[,] positions={{5,5},{11,11},{43,5},{37,11},{5,43},{11,37},{43,43},{37,37}};
            string[] villageModels={"anse-village-l-3","anse-village-west-4","anse-village-l-3","anse-village-east-4",
                "anse-village-north-4","anse-village-west-4","anse-village-north-4","anse-village-east-4"};
            for(int i=0;i<8;i++)Village(Place(map,catalog,"village-"+(i+1),"小村庄 "+(i+1),villageModels[i],"anse-village",positions[i,0],positions[i,1],30,15));
            Bonus(Place(map,catalog,"bonus-north-west","CROWN_ANSE_BONUS_NorthWest","anse-recruitment-4","anse-recruitment",21,6,20,10),"recruitment",ECrownUnitBonusKind.Recruitment);
            Bonus(Place(map,catalog,"bonus-north-east","CROWN_ANSE_BONUS_NorthEast","anse-recruitment-4","anse-recruitment",27,6,20,10),"recruitment",ECrownUnitBonusKind.Recruitment);
            Bonus(Place(map,catalog,"bonus-west-north","CROWN_ANSE_BONUS_WestNorth","anse-blade-4","anse-blade",6,21,20,10),"blade",ECrownUnitBonusKind.Attack);
            Bonus(Place(map,catalog,"bonus-west-south","CROWN_ANSE_BONUS_WestSouth","anse-blade-4","anse-blade",6,27,20,10),"blade",ECrownUnitBonusKind.Attack);
            Bonus(Place(map,catalog,"bonus-east-north","CROWN_ANSE_BONUS_EastNorth","anse-hospital-4","anse-hospital",42,21,20,10),"hospital",ECrownUnitBonusKind.Health);
            Bonus(Place(map,catalog,"bonus-east-south","CROWN_ANSE_BONUS_EastSouth","anse-hospital-4","anse-hospital",42,27,20,10),"hospital",ECrownUnitBonusKind.Health);
            Bonus(Place(map,catalog,"bonus-south-west","CROWN_ANSE_BONUS_SouthWest","anse-armorer-4","anse-armorer",21,42,20,10),"armorer",ECrownUnitBonusKind.Armor);
            Bonus(Place(map,catalog,"bonus-south-east","CROWN_ANSE_BONUS_SouthEast","anse-armorer-4","anse-armorer",27,42,20,10),"armorer",ECrownUnitBonusKind.Armor);
            Place(map,catalog,"mercenary-camp","雇佣兵营地","anse-mercenary-cross-20","anse-mercenary",24,22,40,15);
            var source=catalog.Maps.Find(m=>m.Id==map.Id);
            if(source!=null)map=RelocateContent(source,map);
            PaintWoodland(map,terrain);
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=terrain[x,y]});
            return map;
        }
        private static CrownMapDefinition RelocateContent(CrownMapDefinition source,CrownMapDefinition layout)
        {
            var map=CrownMapEditingRules.Clone(source);
            map.Width=layout.Width;map.Height=layout.Height;map.Terrain.Clear();
            foreach(var building in map.Buildings)
            {
                var target=layout.Buildings.Find(b=>b.Id==building.Id);
                if(target==null)throw new ArgumentException("Unexpected Anse settlement: "+building.Id);
                int dx=target.Anchor.X-building.Anchor.X,dy=target.Anchor.Y-building.Anchor.Y;
                building.Anchor=target.Anchor;
                if(building.SettlementTemplateId=="anse-village")building.TemplateId=target.TemplateId;
                building.Members.Clear();building.Members.AddRange(target.Members);
                foreach(var guard in building.Guards)guard.Cell=new CrownCell(guard.Cell.X+dx,guard.Cell.Y+dy);
                foreach(var decoration in building.Decorations)decoration.Cell=new CrownCell(decoration.Cell.X+dx,decoration.Cell.Y+dy);
            }
            for(int owner=0;owner<map.MaxPlayers;owner++)
            {
                var units=map.Units.FindAll(unit=>unit.Owner==owner);
                var targets=layout.Units.FindAll(unit=>unit.Owner==owner);
                if(units.Count!=targets.Count)throw new ArgumentException("Unexpected Anse initial unit count: "+owner);
                // Keep authored unit identities and stats; only apply the new deployment cells.
                for(int i=0;i<units.Count;i++)units[i].Cell=targets[i].Cell;
            }
            return map;
        }
        private static IEnumerable<CrownCell> Symmetry(int x,int y)
        {
            for(int rotation=0;rotation<4;rotation++)
            {
                yield return new CrownCell(x,y);yield return new CrownCell(49-x,y);
                int next=49-y;y=x;x=next;
            }
        }
        private static IEnumerable<CrownCell> Mirrors(int x,int y)
        {
            yield return new CrownCell(x,y);yield return new CrownCell(49-x,y);
            yield return new CrownCell(x,49-y);yield return new CrownCell(49-x,49-y);
        }
        private static void PaintWoodland(CrownMapDefinition map,CrownTerrain[,] terrain)
        {
            var protectedCells=new HashSet<CrownCell>();
            void Protect(CrownCell cell,bool margin)
            {
                protectedCells.Add(cell);
                if(!margin)return;
                protectedCells.Add(new CrownCell(cell.X-1,cell.Y));protectedCells.Add(new CrownCell(cell.X+1,cell.Y));
                protectedCells.Add(new CrownCell(cell.X,cell.Y-1));protectedCells.Add(new CrownCell(cell.X,cell.Y+1));
            }
            foreach(var building in map.Buildings)
            {
                bool margin=!building.Id.StartsWith("bonus-",StringComparison.Ordinal);
                Protect(building.Anchor,margin);foreach(var member in building.Members)Protect(member,margin);
                foreach(var guard in building.Guards)Protect(guard.Cell,true);
            }
            foreach(var unit in map.Units)Protect(unit.Cell,true);
            void Grove(int x,int y)
            {
                var cells=new List<CrownCell>(Symmetry(x,y));
                // Protect the whole orbit, including deployments and model entrance margins.
                foreach(var cell in cells)
                    if(protectedCells.Contains(cell) || terrain[cell.X,cell.Y]!=CrownTerrain.Plain && terrain[cell.X,cell.Y]!=CrownTerrain.Forest)return;
                foreach(var cell in cells)terrain[cell.X,cell.Y]=CrownTerrain.Forest;
            }
            for(int x=22;x<=27;x++)if(x!=24 && x!=25)
                foreach(int y in new[]{6,7,9,10})Grove(x,y);
            // North island compounds remain beside the road, with woodland between them.
            for(int x=23;x<=26;x++)for(int y=6;y<=7;y++)Grove(x,y);
            for(int x=11;x<=12;x++)for(int y=5;y<=6;y++)Grove(x,y);
            for(int x=21;x<=22;x++)for(int y=21;y<=22;y++)Grove(x,y);
        }
        private static void ValidateLayout(CrownMapDefinition map)
        {
            var cells=new CrownTerrain[map.Width,map.Height];
            foreach(var placement in map.Terrain)cells[placement.Cell.X,placement.Cell.Y]=placement.Terrain;
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                foreach(var counterpart in Mirrors(x,y))
                    if(cells[x,y]!=cells[counterpart.X,counterpart.Y])
                        throw new ArgumentException("Asymmetric Anse terrain: "+new CrownCell(x,y));
            foreach(var building in map.Buildings)
            {
                void Check(CrownCell cell)
                {
                    if(!map.InBounds(cell) || cells[cell.X,cell.Y]!=CrownTerrain.Plain && cells[cell.X,cell.Y]!=CrownTerrain.Road)
                        throw new ArgumentException("Anse settlement is not on clear land: "+building.Id+" / "+cell);
                }
                Check(building.Anchor);foreach(var member in building.Members)Check(member);
            }
        }
        public static string VerifyLayout(string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(output);ResourceApi.Initialize();
            using(var scope=new CrownVerificationDataScope())
            {
                var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(CatalogPath);
                var map=catalog.Find("anse-islands");ValidateLayout(map);CrownMapAuthoringValidation.Validate(catalog);
                var connections=new List<string>{"Village,ConnectedFrontages,UnconnectedRoads,StraightApproachSegments"};
                foreach(var building in map.Buildings.FindAll(b=>b.SettlementTemplateId=="anse-village"))
                {
                    var isolated=CrownMapEditingRules.Clone(map);
                    isolated.Buildings.RemoveAll(b=>b.Id!=building.Id);
                    using(var terrain=CrownTerrainAdapter.Build(isolated,catalog))
                    {
                        var roads=terrain.BuildingRoads;
                        if(roads.ConnectedExits!=1 || roads.UnconnectedRoads!=0)
                            throw new ArgumentException("Expected one connected village approach: "+building.Id);
                        bool vertical=building.TemplateId=="anse-village-l-3" || building.TemplateId=="anse-village-north-4";
                        int straight=0;
                        foreach(var line in roads.Segments)
                        {
                            var a=line.A-new Vector2(building.Anchor.X,building.Anchor.Y);
                            var b=line.B-new Vector2(building.Anchor.X,building.Anchor.Y);
                            bool near=a.x>-.8f && a.x<2.8f && a.y>-.8f && a.y<2.8f && b.x>-.8f && b.x<2.8f && b.y>-.8f && b.y<2.8f;
                            bool outside=vertical?(a.y<0 || b.y<0 || a.y>2 || b.y>2):(a.x<0 || b.x<0 || a.x>2 || b.x>2);
                            if(!near || !outside)continue;
                            float deviation=vertical?Mathf.Max(Mathf.Abs(a.x-1),Mathf.Abs(b.x-1)):Mathf.Max(Mathf.Abs(a.y-1),Mathf.Abs(b.y-1));
                            if(deviation>.025f)throw new ArgumentException("Village approach bends away from gate axis: "+building.Id);
                            straight++;
                        }
                        if(straight==0)throw new ArgumentException("Missing straight village approach: "+building.Id);
                        connections.Add(building.Id+","+roads.ConnectedExits+","+roads.UnconnectedRoads+","+straight);
                    }
                }
                File.WriteAllLines(Path.Combine(output,"village-road-connections.csv"),connections);
                // Export actual public navigation costs for independent route/fairness auditing.
                var records=new List<string>{"Profile,X,Y,Cost"};
                foreach(var profile in new[]{("foot",CrownMovement.Foot,1),("mounted",CrownMovement.Mounted,1),("large",CrownMovement.Foot,2)})
                {
                    var unit=new CrownUnitCsvData{Movement=profile.Item2,FootprintWidth=profile.Item3,FootprintHeight=profile.Item3};
                    for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                        records.Add(profile.Item1+","+x+","+y+","+CrownBoardRules.FootprintCost(map,unit,new CrownCell(x,y)));
                }
                var flying=DataApi.GetData<CrownUnitCsvData>("Empire_WyvernKnight");
                if(!CrownBattleSystem.IgnoresTerrain(flying))throw new ArgumentException("Missing flying navigation profile");
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                    records.Add("flying,"+x+","+y+","+CrownBoardRules.FootprintCost(map,flying,new CrownCell(x,y)));
                File.WriteAllLines(Path.Combine(output,"navigation-costs.csv"),records);
                int setups=0;
                for(int mask=1;mask<16;mask++)
                {
                    int count=0;for(int slot=0;slot<4;slot++)if((mask & 1<<slot)!=0)count++;
                    if(count!=2 && count!=4)continue;
                    for(int faction=0;faction<3;faction++)
                    {
                        var armies=new CrownArmyState[4];
                        for(int slot=0;slot<4;slot++)armies[slot]=new CrownArmyState{Info={Control=(mask & 1<<slot)==0?CrownPlayerControl.Closed:CrownPlayerControl.Local,Faction=(CrownFaction)faction}};
                        var active=CrownSetupRules.ActiveMap(map,armies);
                        // Publication validation requires all authored slots; active maps intentionally close some.
                        foreach(var building in active.Buildings)catalog.ValidateTemplateInstance(building);
                        foreach(var unit in active.Units)
                            if(CrownBoardRules.FootprintCost(active,DataApi.GetData<CrownUnitCsvData>(unit.UnitId),unit.Cell)<0)
                                throw new ArgumentException("Invalid Anse active-player deployment: "+mask);
                        if(active.Buildings.FindAll(b=>b.Headquarters).Count!=count || active.Units.Count!=count*2)
                            throw new ArgumentException("Incorrect Anse active-player setup: "+mask);
                        setups++;
                    }
                }
                using(var diagram=new CrownSetupMapPreview())
                    File.WriteAllBytes(Path.Combine(output,"anse-islands-setup.png"),diagram.Render(map).texture.EncodeToPNG());
                using(var preview=new CrownMapPreview(ResourceApi.LoadGameObject("CrownMapEditor").GetComponent<CrownMapEditorView>().Materials))
                {
                    var presentation=DataApi.GetData<CrownPresentationData>();
                    File.WriteAllBytes(Path.Combine(output,"anse-islands-current.png"),preview.Render(map,catalog,presentation,pixelsPerCell:48,maximumEdge:4096).texture.EncodeToPNG());
                    var corner=CrownMapEditingRules.Clone(map);corner.Width=16;corner.Height=16;
                    corner.Terrain.RemoveAll(p=>!corner.InBounds(p.Cell));
                    corner.Buildings.RemoveAll(b=>!corner.InBounds(b.Anchor));
                    corner.Units.RemoveAll(u=>!corner.InBounds(u.Cell));
                    File.WriteAllBytes(Path.Combine(output,"northwest-island-detail.png"),preview.Render(corner,catalog,presentation,pixelsPerCell:128,maximumEdge:4096).texture.EncodeToPNG());
                    var forest=catalog.Find("forest-ridges");
                    if(forest!=null)File.WriteAllBytes(Path.Combine(output,"forest-ridges-current.png"),preview.Render(forest,catalog,presentation,pixelsPerCell:48,maximumEdge:4096).texture.EncodeToPNG());
                    var neutral=CrownMapEditingRules.Clone(map);
                    foreach(var building in neutral.Buildings)building.Owner=-1;
                    neutral.Units.Clear();
                    File.WriteAllBytes(Path.Combine(output,"anse-islands-unoccupied-map.png"),preview.Render(neutral,catalog,presentation,pixelsPerCell:48,maximumEdge:4096).texture.EncodeToPNG());
                    var village=catalog.Template("anse-village-l-3");
                    for(int faction=0;faction<3;faction++)
                    {
                        var states=new[]{Array.Empty<string>(),new[]{"anse-farm"},new[]{"anse-trade"}};
                        for(int state=0;state<states.Length;state++)
                            File.WriteAllBytes(Path.Combine(output,"village-"+faction+"-state-"+state+".png"),
                                preview.RenderBuilding(map.Id,village,(CrownFaction)faction,0x497DCD,true,states[state]).texture.EncodeToPNG());
                        File.WriteAllBytes(Path.Combine(output,"village-"+faction+"-unoccupied.png"),
                            preview.RenderBuilding(map.Id,village,(CrownFaction)faction,0x497DCD,false).texture.EncodeToPNG());
                    }
                }
                return "PASS Anse terrain symmetry, settlement land, catalog validation, "+setups+" faction/player setups; exported navigation costs and Edit Mode previews.";
            }
        }
        private static void Island(CrownTerrain[,] terrain,float cx,float cy,float radius)
        {
            for(int y=0;y<terrain.GetLength(1);y++)for(int x=0;x<terrain.GetLength(0);x++)
                if((x-cx)*(x-cx)+(y-cy)*(y-cy)<=radius*radius)terrain[x,y]=CrownTerrain.Plain;
        }
        private static void Road(CrownTerrain[,] terrain,int x,int y)
            =>terrain[x,y]=terrain[x,y]==CrownTerrain.Water?CrownTerrain.Bridge:CrownTerrain.Road;
        private static CrownBuildingDefinition Place(CrownMapDefinition map,CrownMapCatalogData catalog,string id,string name,string model,string template,int x,int y,int food,int gold)
        {
            var b=new CrownBuildingDefinition{Id=id,Name=name,TemplateId=model,SettlementTemplateId=template,Anchor=new CrownCell(x,y),Food=food,Gold=gold};
            foreach(var offset in catalog.Template(model).Footprint)
                if(offset.X!=0||offset.Y!=0)b.Members.Add(new CrownCell(x+offset.X,y+offset.Y));
            map.Buildings.Add(b);return b;
        }
        private static CrownSettlementStageDefinition Route(CrownBuildingDefinition b,string visual,int food,int gold)
        {
            b.SettlementMenu.MaxRoutes=1;
            var (nameKey,descriptionKey)=visual switch
            {
                "anse-farm" => ("CROWN_ANSE_VISUAL_anse-farm","CROWN_ANSE_DESC_anse-farm"),
                "anse-trade" => ("CROWN_ANSE_VISUAL_anse-trade","CROWN_ANSE_DESC_anse-trade"),
                "anse-barracks" => ("CROWN_ANSE_VISUAL_anse-barracks","CROWN_ANSE_DESC_anse-barracks"),
                "anse-forge" => ("CROWN_ANSE_VISUAL_anse-forge","CROWN_ANSE_DESC_anse-forge"),
                "anse-stables" => ("CROWN_ANSE_VISUAL_anse-stables","CROWN_ANSE_DESC_anse-stables"),
                "anse-cavalry-school" => ("CROWN_ANSE_VISUAL_anse-cavalry-school","CROWN_ANSE_DESC_anse-cavalry-school"),
                _ => throw new ArgumentOutOfRangeException(nameof(visual))
            };
            var stage=new CrownSettlementStageDefinition{Id=visual+"-1",Name=nameKey,Description=descriptionKey,VisualId=visual,Food=food,Gold=gold};
            b.SettlementMenu.Routes.Add(new CrownSettlementRouteDefinition{Id=visual,Stages=new List<CrownSettlementStageDefinition>{stage}});
            return stage;
        }
        private static void Village(CrownBuildingDefinition b)
        {
            Route(b,"anse-farm",0,30).Effects.Add(new CrownSettlementEffectDefinition{Id="farm-income",Kind=ECrownSettlementEffectKind.Resource,Resource=ECrownSettlementResource.Food,Amount=20});
            Route(b,"anse-trade",60,0).Effects.Add(new CrownSettlementEffectDefinition{Id="trade-income",Kind=ECrownSettlementEffectKind.Resource,Resource=ECrownSettlementResource.Gold,Amount=10});
        }
        private static void Military(CrownBuildingDefinition b,bool northSouth)
        {
            var foot=ECrownUnitTag.Infantry|ECrownUnitTag.Archer|ECrownUnitTag.Crossbow|ECrownUnitTag.Firearm;
            var cavalry=ECrownUnitTag.Beast|ECrownUnitTag.LandCavalry|ECrownUnitTag.FlyingCavalry;
            var a=Route(b,northSouth?"anse-barracks":"anse-forge",100,40);
            var c=Route(b,northSouth?"anse-stables":"anse-cavalry-school",100,40);
            if(northSouth){Effect(a,ECrownAttribute.Food,-15,foot,true);Effect(a,ECrownAttribute.Gold,-15,foot,true);Effect(c,ECrownAttribute.Regeneration,2,cavalry);}
            else{Effect(a,ECrownAttribute.Armor,1,foot);Effect(c,ECrownAttribute.DamageMin,1,cavalry);Effect(c,ECrownAttribute.DamageMax,2,cavalry);}
        }
        private static void Bonus(CrownBuildingDefinition building,string type,ECrownUnitBonusKind kind)
        {
            building.SettlementMenu.MaxRoutes=1;
            building.SettlementMenu.BonusKind=kind;
            string routeId="anse-"+type;
            var route=new CrownSettlementRouteDefinition{Id=routeId};
            building.SettlementMenu.Routes.Add(route);
            for(int level=1;level<=2;level++)
            {
                var (nameKey,descriptionKey)=(type,level) switch
                {
                    ("recruitment",1) => ("CROWN_ANSE_BONUS_recruitment_1","CROWN_ANSE_BONUS_recruitment_Description_1"),
                    ("recruitment",2) => ("CROWN_ANSE_BONUS_recruitment_2","CROWN_ANSE_BONUS_recruitment_Description_2"),
                    ("blade",1) => ("CROWN_ANSE_BONUS_blade_1","CROWN_ANSE_BONUS_blade_Description_1"),
                    ("blade",2) => ("CROWN_ANSE_BONUS_blade_2","CROWN_ANSE_BONUS_blade_Description_2"),
                    ("hospital",1) => ("CROWN_ANSE_BONUS_hospital_1","CROWN_ANSE_BONUS_hospital_Description_1"),
                    ("hospital",2) => ("CROWN_ANSE_BONUS_hospital_2","CROWN_ANSE_BONUS_hospital_Description_2"),
                    ("armorer",1) => ("CROWN_ANSE_BONUS_armorer_1","CROWN_ANSE_BONUS_armorer_Description_1"),
                    ("armorer",2) => ("CROWN_ANSE_BONUS_armorer_2","CROWN_ANSE_BONUS_armorer_Description_2"),
                    _ => throw new ArgumentOutOfRangeException(nameof(type))
                };
                var stage=new CrownSettlementStageDefinition{Id=routeId+"-"+level,VisualId=routeId+"-"+level,Level=level,
                    Name=nameKey,Description=descriptionKey,
                    Food=level==1?60:100,Gold=level==1?25:40,
                    PreviousStageId=level==1?null:routeId+"-1",NextStageId=level==1?routeId+"-2":null};
                route.Stages.Add(stage);
                void Add(ECrownAttribute attribute,int amount,bool percent=false)
                    =>stage.Effects.Add(new CrownSettlementEffectDefinition{Id="bonus-"+attribute.ToString().ToLowerInvariant(),
                        Kind=ECrownSettlementEffectKind.Attribute,Attribute=attribute,Amount=amount,
                        Operation=percent?ECrownSettlementEffectOperation.Percent:ECrownSettlementEffectOperation.Flat});
                switch(kind)
                {
                    case ECrownUnitBonusKind.Recruitment:Add(ECrownAttribute.Food,level==1?-8:-12,true);Add(ECrownAttribute.Gold,level==1?-8:-12,true);break;
                    case ECrownUnitBonusKind.Attack:Add(ECrownAttribute.DamageMin,1);Add(ECrownAttribute.DamageMax,level==1?2:4);break;
                    case ECrownUnitBonusKind.Health:Add(ECrownAttribute.Hp,level==1?3:5);break;
                    case ECrownUnitBonusKind.Armor:Add(ECrownAttribute.Armor,level==1?1:2);break;
                    default:throw new ArgumentOutOfRangeException(nameof(kind));
                }
            }
        }
        private static void Effect(CrownSettlementStageDefinition stage,ECrownAttribute attribute,int amount,ECrownUnitTag tags,bool percent=false)
            =>stage.Effects.Add(new CrownSettlementEffectDefinition{Id="bonus-"+attribute.ToString().ToLowerInvariant(),Kind=ECrownSettlementEffectKind.Attribute,
                Attribute=attribute,Amount=amount,Operation=percent?ECrownSettlementEffectOperation.Percent:ECrownSettlementEffectOperation.Flat,
                Filter=new CrownSettlementUnitFilter{AnyTags=tags}});
    }
}
