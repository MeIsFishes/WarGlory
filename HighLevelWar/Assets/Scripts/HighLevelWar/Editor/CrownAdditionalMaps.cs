using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    public static class CrownAdditionalMaps
    {
        public static string Build()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Undo.RecordObject(catalog,"Keep forest-ridges map");
            if(catalog.Find("forest-ridges")==null)Add(catalog,ForestRidges());
            catalog.Maps.RemoveAll(map=>map.Id!="forest-ridges" && map.Id!="anse-islands" && map.Id!="fold-bay");
            foreach(var map in catalog.Maps)map.Validate(false);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();return "地图目录共 "+catalog.Maps.Count+" 张";
        }
        private static void Add(CrownMapCatalogData catalog,CrownMapDefinition map)
        {
            if(catalog.Find(map.Id)!=null)return;
            CrownHeadquartersAssets.NormalizeHeadquarters(catalog,map);
            if(catalog.VillageIncomeRevision>=1)foreach(var b in map.Buildings)if(!b.Headquarters)
            {b.Food=CrownHeadquartersAssets.IncreasedVillageIncome(b.Food);b.Gold=CrownHeadquartersAssets.IncreasedVillageIncome(b.Gold);}
            if(catalog.VillageIncomeRevision>=2)foreach(var b in map.Buildings)if(!b.Headquarters)
            {b.Food=CrownHeadquartersAssets.ReducedVillageIncome(b.Food);b.Gold=CrownHeadquartersAssets.ReducedVillageIncome(b.Gold);}
            if(catalog.VillageIncomeRevision>=3)foreach(var b in map.Buildings)if(!b.Headquarters)
            {b.Food=CrownHeadquartersAssets.ReducedVillageIncomeRevision3(b.Food);b.Gold=CrownHeadquartersAssets.ReducedVillageIncomeRevision3(b.Gold);}
            catalog.Maps.Add(map);
            CrownBattlePolishAssets.ApplyLayout(catalog,map);
        }
        public static CrownMapDefinition ForestRidges()
        {
            var map=Standard(true);
            ConfigureForestUpgrades(map);
            return map;
        }

        /// <summary>Map-instance economy menus; leaves terrain, units, spawn villages and base yields intact.</summary>
        public static void ConfigureForestUpgrades(CrownMapDefinition map)
        {
            if(map==null || map.Id!="forest-ridges")throw new ArgumentException("Expected forest-ridges map");
            foreach(string id in new[]{"V3","V4","V5","V6"})
            {
                var building=map.Buildings.Find(b=>b.Id==id)??throw new ArgumentException("Missing village: "+id);
                bool side=id=="V3" || id=="V4";
                string model=side?(id=="V3"?"village-rectangle-north-6":"village-rectangle-south-6"):"village-cross-farm-5";
                if(!string.IsNullOrEmpty(building.TemplateId) && building.TemplateId!=model)
                    throw new ArgumentException("Unexpected village model: "+id);
                building.TemplateId=model;
                building.SettlementTemplateId=side?(id=="V3"?"forest-village-north":"forest-village-south"):"forest-farm";
                building.SettlementMenu=new CrownSettlementMenuDefinition{MaxRoutes=1};
                AddIncomeRoute(building.SettlementMenu,side?"granary":"mill",0,side?45:60,
                    ECrownSettlementResource.Food,side?30:40);
                AddIncomeRoute(building.SettlementMenu,side?"market":"post",side?90:120,0,
                    ECrownSettlementResource.Gold,side?15:20);
            }
        }

        private static void AddIncomeRoute(CrownSettlementMenuDefinition menu,string visual,int food,int gold,
            ECrownSettlementResource resource,int amount)
        {
            var (nameKey,descriptionKey)=visual switch
            {
                "granary" => ("CROWN_SETTLEMENT_VISUAL_granary","CROWN_FOREST_UPGRADE_granary"),
                "mill" => ("CROWN_SETTLEMENT_VISUAL_mill","CROWN_FOREST_UPGRADE_mill"),
                "market" => ("CROWN_SETTLEMENT_VISUAL_market","CROWN_FOREST_UPGRADE_market"),
                "post" => ("CROWN_SETTLEMENT_VISUAL_post","CROWN_FOREST_UPGRADE_post"),
                _ => throw new ArgumentOutOfRangeException(nameof(visual))
            };
            var stage=new CrownSettlementStageDefinition{Id=visual+"-1",VisualId=visual,
                Name=nameKey,Description=descriptionKey,Food=food,Gold=gold};
            stage.Effects.Add(new CrownSettlementEffectDefinition{Id=visual+"-income",Kind=ECrownSettlementEffectKind.Resource,
                Resource=resource,Operation=ECrownSettlementEffectOperation.Flat,Amount=amount});
            menu.Routes.Add(new CrownSettlementRouteDefinition{Id=visual,Stages=new List<CrownSettlementStageDefinition>{stage}});
        }
        private static CrownMapDefinition Standard(bool forest)
        {
            var map=CrownFoundationAssets.TwinCrossings();map.Id=forest?"forest-ridges":"open-plains";map.Name=forest?"林岭争途":"平原前线";map.Terrain.Clear();map.DescriptionKey=forest?"CROWN_MAP_FOREST_DESCRIPTION":null;
            foreach(int y in new[]{4,13})for(int x=0;x<24;x++)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=CrownTerrain.Road});
            for(int y=1;y<9;y++)for(int x=1;x<23;x++)
            {
                if(y==4 || (x*3+y*7)%(forest?7:29)!=0)continue;
                var c=new CrownCell(x,y);var mirrored=new CrownCell(23-x,17-y);
                if(map.Buildings.Exists(b=>b.Contains(c)||b.Contains(mirrored)))continue;
                var terrain=forest?(x%4==0?CrownTerrain.Hill:CrownTerrain.Forest):CrownTerrain.Hill;
                map.Terrain.Add(new CrownTerrainPlacement{Cell=c,Terrain=terrain});map.Terrain.Add(new CrownTerrainPlacement{Cell=mirrored,Terrain=terrain});
            }
            if(forest)foreach(var b in map.Buildings)if(b.Owner<0)b.Guards.Add(new CrownUnitPlacement{UnitId="Empire_Spearman",Owner=-1,Cell=b.Anchor});
            if(forest)
            {
                ComposeForestLandscape(map);
            }
            return map;
        }
        public static string RefineForestLandscape()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var map=catalog.Find("forest-ridges");
            if(map==null)throw new InvalidOperationException("Missing forest-ridges");
            var revised=JsonUtility.FromJson<CrownMapDefinition>(JsonUtility.ToJson(map));
            ComposeForestLandscape(revised);revised.Validate(false);
            var previous=map.Terrain;
            Undo.RecordObject(catalog,"Compose Crown forest landscape");
            map.Terrain=revised.Terrain;
            try{catalog.Validate(false);}
            catch{map.Terrain=previous;throw;}
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Saved rotational forest clusters, ridges and two road routes";
        }
        private static void ComposeForestLandscape(CrownMapDefinition map)
        {
            if(map.Width!=24 || map.Height!=18)throw new InvalidOperationException("Forest composition requires 24x18");
            var cells=new Dictionary<CrownCell,CrownTerrain>();
            void Pair(int x,int y,CrownTerrain terrain)
            {
                cells[new CrownCell(x,y)]=terrain;
                cells[new CrownCell(23-x,17-y)]=terrain;
            }
            // Irregular connected groves leave broad clearings between settlements.
            int[,] groves={
                {0,0,2},{1,0,3},{2,0,2},
                {0,6,9},{1,6,10},{2,7,9},
                {0,15,18},{1,14,17},{2,14,16},
                {6,0,2},{7,0,3},{8,1,3},
                {6,10,12},{7,10,13},{8,11,13},
                {6,20,23},{7,20,23},{8,21,23}
            };
            for(int i=0;i<groves.GetLength(0);i++)
                for(int x=groves[i,1];x<=groves[i,2];x++)Pair(x,groves[i,0],CrownTerrain.Forest);
            // Keep the small edge clearings connected for wheeled units as well.
            Pair(0,7,CrownTerrain.Plain);
            Pair(0,6,CrownTerrain.Plain);
            int[,] hills={{3,1},{10,2},{13,2},{18,2},{3,6},{9,6},{19,7},{17,8}};
            for(int i=0;i<hills.GetLength(0);i++)Pair(hills[i,0],hills[i,1],CrownTerrain.Hill);
            void Road(int x,int y)=>Pair(x,y,CrownTerrain.Road);
            // Two independently traversable cross-map roads with gentle bends.
            for(int x=0;x<=6;x++)Road(x,4);
            Road(6,5);for(int x=7;x<=10;x++)Road(x,5);
            for(int x=10;x<=16;x++)Road(x,4);
            for(int x=16;x<=18;x++)Road(x,3);
            for(int x=18;x<24;x++)Road(x,4);
            // A side route joins owned settlements; a short branch reaches each neutral village.
            for(int y=4;y<=13;y++)Road(5,y);
            Road(8,6);Road(8,7);
            var old=map.Terrain;var revised=new List<CrownTerrainPlacement>();
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                var cell=new CrownCell(x,y);
                var terrain=cells.TryGetValue(cell,out var value)?value:CrownTerrain.Plain;
                // Village paving is typed against its existing base terrain.
                if(map.Buildings.Exists(b=>b.Contains(cell)))terrain=map.BaseTerrain(cell);
                if(map.Units.Exists(u=>u.Cell.Equals(cell)) && terrain==CrownTerrain.Forest)terrain=CrownTerrain.Plain;
                if(terrain!=CrownTerrain.Plain)
                    revised.Add(new CrownTerrainPlacement{Cell=cell,Terrain=terrain});
            }
            map.Terrain=revised;
            CrownBattlePolishAssets.AddCentralRocks(map);
        }

    }
}
