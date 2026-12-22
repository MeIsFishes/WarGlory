using HighLevelWar;
using BbxCommon;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
{
    ResourceApi.Initialize();
    using var scope=(System.IDisposable)System.Activator.CreateInstance(typeof(HighLevelWar.Editor.CrownFoldBayAssets).Assembly.GetType("HighLevelWar.Editor.CrownVerificationDataScope"),new object[]{false});
    var cat=DataApi.GetData<CrownMapCatalogData>();
    // Never change the map in the catalog. Give all sites one territory for this preview.
    var map=JsonUtility.FromJson<CrownMapDefinition>(JsonUtility.ToJson(cat.Find("fold-bay")));
    foreach(var b in map.Buildings)b.Owner=0;
    using var terrain=CrownTerrainAdapter.Build(map,cat);
    var material=new Material(ResourceApi.LoadGameObject("CrownMapEditor").GetComponent<CrownMapEditorView>().Materials.Terrain);
    try{
        var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}}}};
        foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=0,Tier=b.Tier});
        CrownTerritoryRules.Refresh(state);
        System.Array.Fill(state.Territory.FactionInfluence.Cells,(int)CrownFaction.Empire);
        terrain.Factions.Update(state);
        terrain.Bind(material);
        var rows=Enumerable.Range(0,map.Height).Select(y=>string.Concat(Enumerable.Range(0,map.Width).Select(x=>terrain.At(new CrownCell(x,y)).Terrain.ToString()[0]))).ToArray();
        float[] RectValues(Rect r)=>new[]{r.x,r.y,r.width,r.height};
        var plants=terrain.Meadows.Drawings.Concat(terrain.Meadows.RoadDecorations).Concat(terrain.Forests.Drawings)
            .Select(p=>new {key=p.AtlasSpriteKey,rect=RectValues(p.DrawRect),uv=RectValues(p.SourceUv),angle=p.RotationDegrees,foot=new[]{p.Foot.x,p.Foot.y}}).ToArray();
        var roads=terrain.BuildingRoads.Segments.Select(s=>new[]{s.A.x,s.A.y,s.B.x,s.B.y,s.RadiusA,s.RadiusB}).ToArray();
        var sites=new List<object>();
        foreach(var b in map.Buildings){
            var t=cat.Template(b.TemplateId);
            var layout=CrownSettlementLayoutCsvData.Find(map.Id,b.TemplateId)?.Document;
            var a=CrownWholeSettlementRules.Find(map.Id,t,CrownFaction.Empire,null,t.Tier,true);
            var size=layout?.Size(t,a)??t.ModelSize;
            var offset=layout?.Offset(t,a)??t.ModelOffset;
            var settlement=string.IsNullOrEmpty(b.SettlementTemplateId)?null:DataApi.GetData<CrownSettlementTemplateCsvData>(b.SettlementTemplateId);
            var key=a?.ModelSpriteKey??CrownSettlementModels.BaseSpriteKey(settlement,t);
            sites.Add(new {id=b.Id,key,rect=new[]{b.Anchor.X+.5f+offset.x-size.x/2,b.Anchor.Y+.5f+offset.y-size.y/2,size.x,size.y}});
        }
        var data=Newtonsoft.Json.JsonConvert.SerializeObject(new {rows,plants,roads,sites});
        System.IO.Directory.CreateDirectory("Tools/FoldBayTerrainWorkbench");
        System.IO.File.WriteAllText("Tools/FoldBayTerrainWorkbench/layout.json",data);
        return string.Join("\n",rows)+"\n"+string.Join(",",plants.Select(p=>p.key).Distinct())+"\n"+string.Join("\n",sites)+"\n"+data.Length;
    }finally{UnityEngine.Object.DestroyImmediate(material);}
}
