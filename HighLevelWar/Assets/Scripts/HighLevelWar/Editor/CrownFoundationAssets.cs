using System;
using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar.Editor
{
    /// <summary>仅通过显式 Editor 调用生成初始配置；已有权威配置不覆盖。</summary>
    public static class CrownFoundationAssets
    {
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("须在Edit Mode生成配置");
            EnsureFolder("Assets/Resources/Crown/Data");EnsureFolder("Assets/Scenes");
            var rules=AssetDatabase.LoadAssetAtPath<CrownRulesData>("Assets/Resources/Crown/Data/CrownRulesData.asset");
            if(rules==null)
            {
                rules=ScriptableObject.CreateInstance<CrownRulesData>();rules.LoadingType=BbxScriptableObject.ELoadingType.GroupedByName;rules.GroupName="Crown";
                AssetDatabase.CreateAsset(rules,"Assets/Resources/Crown/Data/CrownRulesData.asset");
            }
            BbxScriptableObject.ExportAssetPath(rules,AssetDatabase.GetAssetPath(rules));
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            if(catalog==null)
            {
                catalog=ScriptableObject.CreateInstance<CrownMapCatalogData>();catalog.LoadingType=BbxScriptableObject.ELoadingType.GroupedByName;catalog.GroupName="Crown";
                catalog.Maps.Add(CrownAdditionalMaps.ForestRidges());
                AssetDatabase.CreateAsset(catalog,"Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            }
            BbxScriptableObject.ExportAssetPath(catalog,AssetDatabase.GetAssetPath(catalog));
            if(AssetDatabase.FindAssets("t:CrownBattleStageEntryAsset").Length==0)GameStageWindow.CreateEntryAsset(typeof(CrownBattleStageEntryAsset));
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main.unity")==null)
            {
                var original=SceneManager.GetActiveScene();
                bool useDefault=string.IsNullOrEmpty(original.path) && !original.isDirty;
                if(useDefault)
                {
                    foreach(var root in original.GetRootGameObjects())
                    {
                        bool camera=root.name=="Main Camera" && root.GetComponent<Camera>()!=null && root.GetComponents<Component>().Length==3;
                        bool light=root.name=="Directional Light" && root.GetComponent<Light>()!=null && root.GetComponents<Component>().Length==2;
                        if(!camera && !light)throw new InvalidOperationException("未保存场景包含用户对象，保留现场");
                    }
                }
                var scene=useDefault?original:EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var go=new GameObject("CrownBootstrap");go.AddComponent<HighLevelWarGameEngine>();
                EditorSceneManager.SaveScene(scene,"Assets/Scenes/Main.unity");
                if(!useDefault){SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);}
            }
            var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if(!scenes.Exists(s=>s.path=="Assets/Scenes/Main.unity"))scenes.Insert(0,new EditorBuildSettingsScene("Assets/Scenes/Main.unity",true));
            EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
            CrownPlayerColorAssets.Build();
            ResourcesDictionaryBuilder.BuildResourcesDictionary();AssetDatabase.Refresh();
            return "Created or preserved Crown rules, map catalog, formal Stage entry and Main scene.";
        }
        public static void EnsureFolder(string path)
        {
            var parts=path.Split('/');string current=parts[0];
            for(int i=1;i<parts.Length;i++){string next=current+"/"+parts[i];if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(current,parts[i]);current=next;}
        }
        public static CrownMapDefinition TwinCrossings()
        {
            var map=new CrownMapDefinition{Id="twin-crossings",Name="CROWN_MAP_TEXT_000",Objective="CROWN_MAP_TEXT_001"};
            for(int y=0;y<18;y++)for(int x=11;x<=12;x++)Terrain(map,x,y,CrownTerrain.Water);
            foreach(int y in new[]{4,13})for(int x=0;x<24;x++)Terrain(map,x,y,x==11||x==12?CrownTerrain.Bridge:CrownTerrain.Road);
            Terrain(map,7,4,CrownTerrain.Forest);Terrain(map,7,5,CrownTerrain.Forest);Terrain(map,16,13,CrownTerrain.Forest);Terrain(map,16,12,CrownTerrain.Forest);
            Terrain(map,8,5,CrownTerrain.Hill);Terrain(map,15,12,CrownTerrain.Hill);
            AddBuilding(map,"V1","西岸大本营",3,4,0,true,1,60,20,new[]{1,0,0,1});
            AddBuilding(map,"V2","东岸大本营",20,13,1,true,1,60,20,new[]{-1,0,0,-1});
            AddBuilding(map,"V3","CROWN_MAP_TEXT_004",3,13,0,false,1,100,10,new[]{-1,0,1,0,-1,-1,0,-1,1,-1});
            AddBuilding(map,"V4","CROWN_MAP_TEXT_005",20,4,1,false,1,100,10,new[]{1,0,-1,0,1,1,0,1,-1,1});
            AddBuilding(map,"V5","CROWN_MAP_TEXT_006",8,8,-1,false,3,50,50,new[]{-1,0,1,0,0,-1,0,1});
            AddBuilding(map,"V6","CROWN_MAP_TEXT_007",15,9,-1,false,3,50,50,new[]{1,0,-1,0,0,1,0,-1});
            map.Units.Add(new CrownUnitPlacement{UnitId="Empire_Spearman",Owner=0,Cell=new CrownCell(3,4)});
            map.Units.Add(new CrownUnitPlacement{UnitId="Empire_Spearman",Owner=0,Cell=new CrownCell(3,13)});
            map.Units.Add(new CrownUnitPlacement{UnitId="Republic_SwordMilitia",Owner=1,Cell=new CrownCell(20,13)});
            map.Units.Add(new CrownUnitPlacement{UnitId="Republic_SwordMilitia",Owner=1,Cell=new CrownCell(20,4)});
            CrownHeadquartersAssets.NormalizeHeadquarters(null,map);ComposeCrossingsLandscape(map);map.Validate(false);return map;
        }
        public static string RefineCrossingsLandscape()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            var map=catalog.Find("twin-crossings")??throw new InvalidOperationException("Missing twin-crossings");
            var revised=JsonUtility.FromJson<CrownMapDefinition>(JsonUtility.ToJson(map));
            ComposeCrossingsLandscape(revised);revised.Validate(false);
            var previous=map.Terrain;Undo.RecordObject(catalog,"Compose Crown crossings landscape");
            map.Terrain=revised.Terrain;
            try{catalog.Validate(false);}catch{map.Terrain=previous;throw;}
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return "Saved crossings groves and rocky clearings; settlements and river retained";
        }
        private static void ComposeCrossingsLandscape(CrownMapDefinition map)
        {
            if(map.Width!=24 || map.Height!=18)throw new InvalidOperationException("Crossings composition requires 24x18");
            void Paint(CrownCell cell,CrownTerrain terrain)
            {
                map.Terrain.RemoveAll(t=>t.Cell.Equals(cell));
                map.Terrain.Add(new CrownTerrainPlacement{Cell=cell,Terrain=terrain});
            }
            bool Protected(CrownCell cell)
            {
                // Keep an open cardinal approach around every settlement, including deployment cells.
                foreach(var b in map.Buildings)
                    if(b.Contains(cell)||b.Contains(new CrownCell(cell.X-1,cell.Y))||b.Contains(new CrownCell(cell.X+1,cell.Y))||
                        b.Contains(new CrownCell(cell.X,cell.Y-1))||b.Contains(new CrownCell(cell.X,cell.Y+1)))return true;
                return map.Units.Exists(u=>u.Cell.Equals(cell));
            }
            void Pair(int x,int y,CrownTerrain terrain)
            {
                var a=new CrownCell(x,y);var b=new CrownCell(23-x,17-y);
                if(Protected(a)||Protected(b))return;
                // Do not replace existing authored roads, water or terrain choices.
                if(map.BaseTerrain(a)!=CrownTerrain.Plain || map.BaseTerrain(b)!=CrownTerrain.Plain)return;
                Paint(a,terrain);Paint(b,terrain);
            }
            // Connected, uneven grove silhouettes frame the crossings and leave broad battle clearings.
            int[,] groves={
                {0,0,2},{1,0,3},{2,0,2},
                {0,6,9},{1,6,9},{2,7,9},
                {6,0,2},{7,0,2},{8,0,3},{9,0,2},
                {6,5,6},{7,5,6},{10,5,6},{11,5,6},
                {15,0,2},{16,0,3},{17,0,2},
                {15,6,9},{16,6,9},{17,7,9}
            };
            for(int i=0;i<groves.GetLength(0);i++)
                for(int x=groves[i,1];x<=groves[i,2];x++)Pair(x,groves[i,0],CrownTerrain.Forest);
            int[,] hills={{4,1},{5,2},{9,3},{4,8},{6,9},{6,14},{5,16}};
            for(int i=0;i<hills.GetLength(0);i++)Pair(hills[i,0],hills[i,1],CrownTerrain.Hill);
            // River-edge clearings need a cart-width exit around the grove tips.
            foreach(var c in new[]{new CrownCell(10,1),new CrownCell(10,16),new CrownCell(13,1),new CrownCell(13,16)})
                if(map.BaseTerrain(c)==CrownTerrain.Forest)Paint(c,CrownTerrain.Plain);
            // The original seed placed a forest over each road. Restore both cart crossings.
            foreach(var c in new[]{new CrownCell(7,4),new CrownCell(16,13)})
                if(!Protected(c) && map.BaseTerrain(c)==CrownTerrain.Forest)Paint(c,CrownTerrain.Road);
        }
        private static void Terrain(CrownMapDefinition map,int x,int y,CrownTerrain terrain) => map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=terrain});
        private static void AddBuilding(CrownMapDefinition map,string id,string name,int x,int y,int owner,bool hq,int tier,int food,int gold,int[] offsets)
        {
            var b=new CrownBuildingDefinition{Id=id,Name=name,Anchor=new CrownCell(x,y),Owner=owner,Headquarters=hq,Tier=tier,Food=hq?60:CrownHeadquartersAssets.VillageIncome(food),Gold=hq?15:CrownHeadquartersAssets.VillageIncome(gold)};
            for(int i=0;i<offsets.Length;i+=2)b.Members.Add(new CrownCell(x+offsets[i],y+offsets[i+1]));map.Buildings.Add(b);
        }
    }
}
