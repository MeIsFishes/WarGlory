using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using BbxCommon;
using BbxCommon.Editor;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    public static class CrownHeadquartersAssets
    {
        private const string Data="Assets/Resources/Crown/Data/";
        private static Hash128 headquartersHash,factionHash;
        private static Dictionary<(CrownFaction,int),CrownHeadquartersCsvData.Level> configuration;

        // Editor tools use the same CSV parser and references without retaining changes in the live DataApi.
        public static IReadOnlyDictionary<(CrownFaction,int),CrownHeadquartersCsvData.Level> ReadConfiguration()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var h=AssetDatabase.GetAssetDependencyHash(Data+"CrownHeadquartersCsvData.csv");
            var f=AssetDatabase.GetAssetDependencyHash(Data+"CrownFactionCsvData.csv");
            if(configuration!=null && h==headquartersHash && f==factionHash)return configuration;
            var previousHeadquarters=new List<CrownHeadquartersCsvData>(DataApi.GetEnumerator<CrownHeadquartersCsvData>());
            var previousFactions=new List<CrownFactionCsvData>(DataApi.GetEnumerator<CrownFactionCsvData>());
            var result=new Dictionary<(CrownFaction,int),CrownHeadquartersCsvData.Level>();
            try
            {
                DataApi.ReleaseAllData<CrownHeadquartersCsvData>();DataApi.ReleaseAllData<CrownFactionCsvData>();
                new CrownHeadquartersCsvData().ReadFromString("CrownHeadquartersCsvData",File.ReadAllText(Data+"CrownHeadquartersCsvData.csv",Encoding.UTF8));
                new CrownFactionCsvData().ReadFromString("CrownFactionCsvData",File.ReadAllText(Data+"CrownFactionCsvData.csv",Encoding.UTF8));
                foreach(var faction in DataApi.GetEnumerator<CrownFactionCsvData>())
                {
                    var row=CrownHeadquartersCsvData.Get(faction.Id);
                    for(int tier=1;tier<=row.LevelCount;tier++)result.Add((faction.Id,tier),row.GetLevel(tier));
                }
            }
            finally
            {
                DataApi.ReleaseAllData<CrownHeadquartersCsvData>();foreach(var row in previousHeadquarters)DataApi.SetData(row.Id,row);
                DataApi.ReleaseAllData<CrownFactionCsvData>();foreach(var row in previousFactions)DataApi.SetData((int)row.Id,row);
            }
            configuration=result;headquartersHash=h;factionHash=f;return configuration;
        }
        public static string ModelKey(CrownBuildingTemplate template)=>!template.Headquarters?template.SpriteKey:
            (EditorApplication.isPlaying?CrownHeadquartersCsvData.Get(template.Faction,template.Tier):ReadConfiguration()[(template.Faction,template.Tier)]).ModelKey;

        /// <summary>Installs only the new faction's authored assets, preserving existing maps and economy.</summary>
        public static string BuildGoblin()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(Data+"CrownMapCatalogData.asset");
            if(catalog==null)throw new InvalidOperationException("Missing map catalog");
            var headquarters=ReadConfiguration();
            for(int tier=1;tier<=3;tier++)
                if(!File.Exists(CrownAnimationResolutionAssets.RuntimePath(headquarters[(CrownFaction.Goblin,tier)].ModelKey)))
                    throw new FileNotFoundException("Missing Goblin headquarters source");
            var draft=UnityEngine.Object.Instantiate(catalog);
            try
            {
                for(int tier=1;tier<=3;tier++)
                {
                    var level=headquarters[(CrownFaction.Goblin,tier)];string key=level.ModelKey,id=level.TemplateId;
                    Import(key,true);
                    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(CrownAnimationResolutionAssets.RuntimePath(key));
                    var model=new CrownBuildingTemplate
                    {
                        Id=id,Name=level.DisplayNameKey,SpriteKey=key,
                        Headquarters=true,Faction=CrownFaction.Goblin,Tier=tier,UseMapGround=true,
                        Footprint=new List<CrownCell>{new(0,0),new(1,0),new(0,1),new(1,1)},
                        ModelSize=new Vector2(2.6f,2.6f*texture.height/texture.width),ModelOffset=new Vector2(.5f,.2f),
                        Occluders=new List<Rect>{new(.1f,.3f,.8f,.68f)},
                        // Chroma selection inside the complete architecture selects only green flag cloth.
                        OwnershipTintRegions=new List<Rect>{new(0,0,1,1)}
                    };
                    model.Validate();draft.BuildingTemplates.RemoveAll(old=>old.Id==id);draft.BuildingTemplates.Add(model);
                }
                // This incremental operation authors templates only. Existing maps' settlement menus
                // require the complete gameplay data scope, which is not loaded by this importer.
                draft.Validate(false,false);
                if(draft.Maps.Count!=catalog.Maps.Count)throw new InvalidOperationException("Headquarters import changed map count");
                for(int i=0;i<catalog.Maps.Count;i++)
                    if(JsonUtility.ToJson(draft.Maps[i])!=JsonUtility.ToJson(catalog.Maps[i]))
                        throw new InvalidOperationException("Headquarters import changed existing map: "+catalog.Maps[i].Id);
                Undo.RecordObject(catalog,"Install Goblin headquarters");EditorUtility.CopySerialized(draft,catalog);
                EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
                ResourcesDictionaryBuilder.BuildResourcesDictionary();ResourceApi.EditorOperation.RefreshResourcesIndex();
                return "Installed 3 Goblin headquarters; existing maps and rules preserved";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        public static int VillageIncome(int value)=>(int)Math.Round(value*.4/5,MidpointRounding.AwayFromZero)*5;
        public static int IncreasedVillageIncome(int value)=>(int)Math.Round(value*1.5/5,MidpointRounding.AwayFromZero)*5;
        public static int ReducedVillageIncome(int value)=>(int)Math.Round(value*.85m/5,MidpointRounding.AwayFromZero)*5;
        public static int ReducedVillageIncomeRevision3(int value)=>(int)Math.Round(value*.9m/5,MidpointRounding.AwayFromZero)*5;
        public static void ApplyVillageRevision(CrownMapCatalogData catalog)
        {
            var spawn=catalog.Template("village-spawn-4");
            if(spawn==null || spawn.SpriteKey=="Crown_Village_CornerNW")
            {
                var village=JsonUtility.FromJson<CrownBuildingTemplate>(JsonUtility.ToJson(catalog.Template("village-square-2")));
                village.Id="village-spawn-4";village.Name="出生村庄 · 2×2";
                catalog.BuildingTemplates.RemoveAll(t=>t.Id==village.Id);catalog.BuildingTemplates.Add(village);
            }
            if(catalog.VillageIncomeRevision<1)
            {
                foreach(var map in catalog.Maps)foreach(var b in map.Buildings)if(!b.Headquarters)
                {b.Food=IncreasedVillageIncome(b.Food);b.Gold=IncreasedVillageIncome(b.Gold);}
                catalog.VillageIncomeRevision=1;
            }
            ApplyVillageIncomeReduction(catalog);
        }
        public static void ApplyVillageIncomeReduction(CrownMapCatalogData catalog)
        {
            if(catalog.VillageIncomeRevision>=3)return;
            if(catalog.VillageIncomeRevision<1)throw new InvalidOperationException("Village income revision 1 required");
            if(catalog.VillageIncomeRevision==1)
            {
                foreach(var map in catalog.Maps)foreach(var b in map.Buildings)if(!b.Headquarters)
                {b.Food=ReducedVillageIncome(b.Food);b.Gold=ReducedVillageIncome(b.Gold);}
                catalog.VillageIncomeRevision=2;
            }
            foreach(var map in catalog.Maps)foreach(var b in map.Buildings)if(!b.Headquarters)
            {b.Food=ReducedVillageIncomeRevision3(b.Food);b.Gold=ReducedVillageIncomeRevision3(b.Gold);}
            catalog.VillageIncomeRevision=3;
        }
        public static string UpdateVillageAndIncome()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(Data+"CrownMapCatalogData.asset");
            var rules=AssetDatabase.LoadAssetAtPath<CrownRulesData>(Data+"CrownRulesData.asset");
            var draft=UnityEngine.Object.Instantiate(catalog);
            try
            {
                ApplyVillageRevision(draft);CrownMapAuthoringValidation.Validate(draft);
                Undo.RecordObjects(new UnityEngine.Object[]{catalog,rules},"Spawn village model and income");
                EditorUtility.CopySerialized(draft,catalog);
                rules.HeadquartersFood=100;rules.HeadquartersGold=40;rules.HeadquartersFoodPerTier=25;rules.HeadquartersGoldPerTier=10;
                EditorUtility.SetDirty(catalog);EditorUtility.SetDirty(rules);AssetDatabase.SaveAssets();
                return "Spawn model corrected; village income revision "+catalog.VillageIncomeRevision+"; HQ 100/40, 125/50, 150/60";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        public static void NormalizeHeadquarters(CrownMapCatalogData catalog,CrownMapDefinition map)
        {
            map.InitialFood=100;map.InitialGold=50;
            foreach(var b in map.Buildings)
            {
                if(!b.Headquarters && !b.SpawnPoint)continue;
                var original=b.Anchor;int minX=original.X,minY=original.Y;
                foreach(var c in b.Members){minX=Math.Min(minX,c.X);minY=Math.Min(minY,c.Y);}
                var desired=new CrownCell(minX,minY);CrownCell? best=null;int distance=int.MaxValue;
                for(int y=0;y<map.Height-1;y++)for(int x=0;x<map.Width-1;x++)
                {
                    var candidate=new CrownCell(x,y);int d=candidate.Distance(desired);if(d>=distance)continue;
                    bool valid=true;
                    for(int oy=0;oy<2;oy++)for(int ox=0;ox<2;ox++)
                    {
                        var c=new CrownCell(x+ox,y+oy);var terrain=map.BaseTerrain(c);
                        if((terrain!=CrownTerrain.Plain && terrain!=CrownTerrain.Road) || map.Buildings.Exists(other=>other!=b && other.Contains(c)))valid=false;
                    }
                    if(valid){best=candidate;distance=d;}
                }
                if(!best.HasValue)throw new InvalidOperationException(map.Id+" lacks a legal 2x2 headquarters");
                b.Anchor=best.Value;b.Members=new List<CrownCell>{new(b.Anchor.X+1,b.Anchor.Y),new(b.Anchor.X,b.Anchor.Y+1),new(b.Anchor.X+1,b.Anchor.Y+1)};
                foreach(var guard in b.Guards)if(!b.Contains(guard.Cell))map.Units.Add(guard);
                b.Guards.RemoveAll(g=>!b.Contains(g.Cell));
                if(b.Headquarters){b.Decorations.Clear();b.Food=40;b.Gold=5;b.Name=b.Name.Replace("大本营","村庄");}
                b.Headquarters=false;b.SpawnPoint=true;
                b.Name=b.Name?.Replace("大本营","村庄");
                if(catalog!=null)b.TemplateId="village-spawn-4";
            }
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var headquarters=ReadConfiguration();
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(Data+"CrownMapCatalogData.asset");
            var draft=UnityEngine.Object.Instantiate(catalog);var log=new StringBuilder();
            try
            {
                if(draft.Template("village-spawn-4")==null)
                {
                    var village=JsonUtility.FromJson<CrownBuildingTemplate>(JsonUtility.ToJson(draft.Template("village-square-2")));
                    village.Id="village-spawn-4";village.Name="出生村庄 · 2×2";village.Footprint=new List<CrownCell>{new(0,0),new(1,0),new(0,1),new(1,1)};draft.BuildingTemplates.Add(village);
                }
                foreach(CrownFaction faction in new[]{CrownFaction.Empire,CrownFaction.Republic})for(int tier=1;tier<=3;tier++)
                {
                    var level=headquarters[(faction,tier)];string key=level.ModelKey;
                    Import(key,true);
                    string id=level.TemplateId;
                    var t=new CrownBuildingTemplate{Id=id,Name=level.DisplayNameKey,SpriteKey=key,Headquarters=true,Faction=faction,Tier=tier,UseMapGround=true,
                        Footprint=new List<CrownCell>{new(0,0),new(1,0),new(0,1),new(1,1)},ModelSize=new Vector2(2.6f,2.6f),ModelOffset=new Vector2(.5f,.2f),Occluders=new List<Rect>{new(.10f,.3f,.8f,.68f)}};
                    draft.BuildingTemplates.RemoveAll(old=>old.Id==id);draft.BuildingTemplates.Add(t);
                }
                foreach(var map in draft.Maps)
                {
                    if(draft.HeadquartersSchema<1)foreach(var b in map.Buildings)if(!b.Headquarters && !b.SpawnPoint)
                    {int food=b.Food,gold=b.Gold;b.Food=VillageIncome(food);b.Gold=VillageIncome(gold);log.AppendLine(map.Id+"/"+b.Id+" income "+food+"/"+gold+" -> "+b.Food+"/"+b.Gold);}
                    NormalizeHeadquarters(draft,map);
                }
                draft.HeadquartersSchema=2;ApplyVillageRevision(draft);CrownMapAuthoringValidation.Validate(draft);
                Undo.RecordObject(catalog,"Install headquarters");
                EditorUtility.CopySerialized(draft,catalog);
                var rules=AssetDatabase.LoadAssetAtPath<CrownRulesData>(Data+"CrownRulesData.asset");
                Undo.RecordObject(rules,"Headquarters economy");rules.InitialFood=100;rules.InitialGold=50;rules.HeadquartersFood=100;rules.HeadquartersGold=40;rules.HeadquartersFoodPerTier=25;rules.HeadquartersGoldPerTier=10;
                EditorUtility.SetDirty(catalog);EditorUtility.SetDirty(rules);AssetDatabase.SaveAssets();ResourcesDictionaryBuilder.BuildResourcesDictionary();
                return log+"Installed 6 headquarters models / "+catalog.Maps.Count+" maps";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }
        private static void Import(string key,bool sprite)
        {
            string path=CrownAnimationResolutionAssets.RuntimePath(key);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new InvalidOperationException("Missing headquarters art: "+key);
            importer.textureType=sprite?TextureImporterType.Sprite:TextureImporterType.Default;
            if(sprite){importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;}
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
        }
    }
}
