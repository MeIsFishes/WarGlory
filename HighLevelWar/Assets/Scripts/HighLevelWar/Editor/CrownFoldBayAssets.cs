using System;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownFoldBayAssets
    {
        private const string CatalogPath="Assets/Resources/Crown/Data/CrownMapCatalogData.asset";
        // Rows run from the north bank down to the southern alley, in board coordinates.
        private static readonly string[] Rows=
        {
            ".FF...F.......^^^^^^^^^^",
            "FF...FF........^^^^^^^^^",
            "F......+++++++++^^^^^^^^",
            "...22..+..FF...+^^^^^^^^",
            "...22+++...FF..+..^^^^^^",
            "....+..+BB..FF.X...^^^^^",
            "....+.F.BB...FXXX+..^^^^",
            "....+.FF.......X.+.F..^^",
            "~~~~N~~~~~~~~F...+F....^",
            "~~~~N~~~~~~~~.F..+F.....",
            "....+.FFHH~~~RR.F+++CC..",
            "....+.F.HH~~~RR.F++.CC..",
            ".WW+++++++MMM++..+33....",
            ".WW.+...++MMM+++++33....",
            "....+..+++MMM++...+...FF",
            "FF..+..+.+~~~..FF.+...FF",
            "F..11+++.+~~~F....+.....",
            "...11...TP~~~~~~~~E~~~~~",
            "....+...TP~~~~~~~~E~~~~~",
            "....++++TTPP++.QQ.+.....",
            "F....FF.TTTT.++SS++.F.FF",
            "FF.................F..F.",
        };

        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourcesDictionaryBuilder.BuildResourcesDictionary();
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>(CatalogPath);
            var draft=UnityEngine.Object.Instantiate(catalog);
            try
            {
                draft.name=catalog.name;
                AddModel(draft,true);
                AddModel(draft,false);
                var map=Create(draft);
                int index=draft.Maps.FindIndex(old=>old.Id==map.Id);
                if(index<0)draft.Maps.Add(map);else draft.Maps[index]=map;
                foreach(var building in map.Buildings)
                {
                    CrownSettlementTemplateCsvData.ValidateInstance(draft,building);
                    CrownSettlementMenuRules.ValidateMenu(building,draft);
                }
                CrownMapAuthoringValidation.Validate(draft);
                Undo.RecordObject(catalog,"Author Foldbay Harbor");
                EditorUtility.CopySerialized(draft,catalog);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
                return $"{map.Id} {map.Width}x{map.Height}, {map.Buildings.Count} sites, {map.Units.Count} units";
            }
            finally{UnityEngine.Object.DestroyImmediate(draft);}
        }

        private static void AddModel(CrownMapCatalogData catalog,bool town)
        {
            var type=DataApi.GetData<CrownSettlementTemplateCsvData>(town?"fold-bay-town":"fold-bay-village");
            var layout=CrownSettlementLayoutCsvData.Find("fold-bay",type.ModelId).Document;
            var t=new CrownBuildingTemplate{Id=type.ModelId,Name=type.DisplayName,UseMapGround=true,
                ModelSize=layout.DrawSize,ModelOffset=layout.DrawOffset,SpriteKey=layout.Find(CrownFaction.Empire,"empty").ModelSpriteKey};
            int size=town?4:2;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                if(y>=2 || x<2)t.Footprint.Add(new CrownCell(x,y));
            t.OwnershipTintRegions.Add(new Rect(0,0,1,1));
            t.Occluders.Add(new Rect(.05f,.08f,town?.4f:.9f,.84f));
            if(town)t.Occluders.Add(new Rect(.45f,.08f,.5f,.36f));
            t.Validate();
            catalog.BuildingTemplates.RemoveAll(old=>old.Id==t.Id);
            catalog.BuildingTemplates.Add(t);
        }

        private static CrownMapDefinition Create(CrownMapCatalogData catalog)
        {
            var map=new CrownMapDefinition{Id="fold-bay",Name="CROWN_BAY_MAP",DescriptionKey="CROWN_BAY_DESC",
                Width=24,Height=22,MaxPlayers=3,DefaultTeams=new[]{1,2,2},InitialFood=200,InitialGold=50};
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                var terrain=Rows[y][x] switch
                {
                    '^'=>CrownTerrain.Mountain,'F'=>CrownTerrain.Forest,'+'=>CrownTerrain.Road,
                    '~'=>CrownTerrain.Water,'N' or 'M' or 'E'=>CrownTerrain.Bridge,_=>CrownTerrain.Plain
                };
                if(terrain!=CrownTerrain.Plain)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=terrain});
            }
            void Fort(int owner,int x,int y)
            {
                var fort=Place("spawn"+(owner+1),"village-spawn-4",x,y);
                fort.Owner=owner;fort.SpawnPoint=true;
            }
            Fort(0,3,16);Fort(1,3,3);Fort(2,18,12);
            var town=Place("town","fold-bay-town",8,17);
            town.Owner=0;
            var route=new CrownSettlementRouteDefinition{Id="bay-town"};
            town.SettlementMenu=new CrownSettlementMenuDefinition{MaxRoutes=1,Routes=new(){route}};
            for(int level=1;level<=2;level++)
            {
                string id="bay-town-"+level;
                route.Stages.Add(new CrownSettlementStageDefinition{Id=id,VisualId=id,Name="CROWN_ANSE_TOWN_UPGRADE_"+level,
                    Description="CROWN_BAY_LEVEL_"+level,Level=level,PreviousStageId=level==2?"bay-town-1":"",
                    NextStageId=level==1?"bay-town-2":"",Effects=new()
                    {
                        Resource(id,ECrownSettlementResource.Food,30*level),
                        Resource(id,ECrownSettlementResource.Gold,5*level)
                    }});
            }
            Place("heal","anse-hospital",8,10);
            Place("recruit","anse-recruitment",13,10);
            Place("west","anse-village",1,12,"anse-village-east-4").Owner=1;
            Place("pine","anse-village",8,5,"anse-village-west-4").Owner=1;
            Place("stone","anse-village",20,10,"anse-village-west-4").Owner=2;
            var farm=Place("farm","forest-farm",15,6);
            farm.Food=farm.Gold=farm.SupplyCapacity=5;
            var fish=Place("village","fold-bay-village",15,19);
            fish.Owner=2;
            var port=DataApi.GetData<CrownSettlementVisualCsvData>("bay-port");
            var upgrade=new CrownSettlementStageDefinition
            {
                Id="bay-port-1",VisualId=port.Id,Name=port.DisplayName,Description="CROWN_BAY_PORT_DESC",
                Food=60,Gold=30,Effects=new(){Resource(port.Id,ECrownSettlementResource.Food,20)}
            };
            fish.SettlementMenu.MaxRoutes=1;
            fish.SettlementMenu.Routes.Add(new CrownSettlementRouteDefinition{Id=port.RouteId,Stages=new(){upgrade}});
            void Unit(int owner,int x,int y,bool archer=false)=>map.Units.Add(new CrownUnitPlacement
                {Owner=owner,UnitId=archer?"Empire_Archer":"Empire_Spearman",Cell=new CrownCell(x,21-y)});
            Unit(0,4,6);Unit(0,8,8);Unit(0,9,6);Unit(0,5,5,true);Unit(0,12,2,true);
            Unit(1,4,16);Unit(1,5,17,true);Unit(2,15,8);Unit(2,19,7,true);
            return map;

            CrownBuildingDefinition Place(string id,string template,int x,int y,string variant=null)
            {
                var type=DataApi.GetData<CrownSettlementTemplateCsvData>(template);
                var b=new CrownBuildingDefinition{Id=id,Name="CROWN_BAY_"+id.ToUpperInvariant(),TemplateId=variant??type.ModelId,
                    SettlementTemplateId=template,Food=type.DefaultFood,Gold=type.DefaultGold,Anchor=new CrownCell(x,y)};
                foreach(var offset in catalog.Template(b.TemplateId).Footprint)
                    if(offset.X!=0 || offset.Y!=0)b.Members.Add(new CrownCell(x+offset.X,y+offset.Y));
                if(template.StartsWith("anse-",StringComparison.Ordinal) || template=="forest-farm")
                {
                    var source=catalog.Find(template=="forest-farm"?"forest-ridges":"anse-islands").Buildings.Find(site=>site.SettlementTemplateId==template);
                    b.SettlementMenu=JsonUtility.FromJson<CrownSettlementMenuDefinition>(JsonUtility.ToJson(source.SettlementMenu));
                }
                map.Buildings.Add(b);
                return b;
            }
        }

        private static CrownSettlementEffectDefinition Resource(string key,ECrownSettlementResource resource,int value)
            =>new(){Id=key+"-"+resource,Kind=ECrownSettlementEffectKind.Resource,Resource=resource,Amount=value};
    }
}
