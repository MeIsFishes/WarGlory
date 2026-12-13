using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Map/template index only. The referenced JSON is the sole spatial authoring source.</summary>
    public sealed class CrownSettlementLayoutCsvData : CsvDataBase<CrownSettlementLayoutCsvData>
    {
        public string Id,MapId,TemplateId,JsonKey;
        private CrownSettlementLayoutDocument m_Document;
        private readonly Dictionary<(string,CrownSettlementRoadNode[]),CrownBuildingTemplate> m_RoadModels=new();
        public CrownSettlementLayoutDocument Document
        {
            get
            {
                if(m_Document!=null)return m_Document;
                var source=ResourceApi.LoadTextAsset(JsonKey);
                if(source==null)throw new ArgumentException("Missing settlement layout JSON: "+JsonKey);
                var document=JsonUtility.FromJson<CrownSettlementLayoutDocument>(source.text);
                if(document==null)throw new ArgumentException("Invalid settlement layout JSON: "+JsonKey);
                document.Validate(JsonKey);m_Document=document;return document;
            }
        }
        public string LayoutId=>Document.LayoutId;
        public bool Placeholder=>Document.Placeholder;
        public float RoadWidth=>Document.RoadWidth;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownSettlementLayoutCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override string UniqueKeyColumn=>nameof(Id);
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));MapId=GetStringFromKey(nameof(MapId));TemplateId=GetStringFromKey(nameof(TemplateId));JsonKey=GetStringFromKey(nameof(JsonKey));
            if(Id!=MapId+":"+TemplateId || string.IsNullOrWhiteSpace(MapId)||string.IsNullOrWhiteSpace(TemplateId)||string.IsNullOrWhiteSpace(JsonKey))throw new ArgumentException("Invalid settlement layout index: "+Id);
            DataApi.SetData(Id,this);
        }
        public static CrownSettlementLayoutCsvData Find(string mapId,string templateId)
            =>DataApi.GetData<CrownSettlementLayoutCsvData>(mapId+":"+templateId)??DataApi.GetData<CrownSettlementLayoutCsvData>("*:"+templateId);
        public static bool HasTemplate(string templateId)
        {foreach(var row in DataApi.GetEnumerator<CrownSettlementLayoutCsvData>())if(row.TemplateId==templateId)return true;return false;}
        public CrownBuildingTemplate RoadModel(CrownBuildingTemplate model,CrownFaction? faction=null,CrownWholeSettlementAppearance appearance=null)
        {
            var nodes=appearance?.RoadNodes;
            if(nodes is not {Length:>0} && faction.HasValue)
                foreach(var item in Document.FactionRoads)
                    if(item.Faction==faction.Value){nodes=item.Nodes;break;}
            var key=(model.Id,nodes);
            if(m_RoadModels.TryGetValue(key,out var result))return result;
            var roads=new CrownBuildingRoadProfile{Width=appearance?.RoadWidth>0?appearance.RoadWidth:RoadWidth};
            Vector2 Uv(Vector2 p)=>new(.5f+(p.x-model.ModelOffset.x)/model.ModelSize.x,.5f-(p.y-model.ModelOffset.y)/model.ModelSize.y);
            var ids=new Dictionary<string,int>(StringComparer.Ordinal);
            foreach(var node in Document.RoadNodes)
            {
                var position=node.Position;
                if(nodes!=null)
                    foreach(var point in nodes)
                        if(point.NodeId==node.NodeId){position=point.Position;break;}
                ids.Add(node.NodeId,roads.Points.Count);roads.Points.Add(Uv(position));
                if(node.ConnectExternal)roads.Exits.Add(roads.Points.Count-1);
            }
            foreach(var edge in Document.RoadLinks)
            {
                if(!ids.TryGetValue(edge.FromNodeId,out int a)||!ids.TryGetValue(edge.ToNodeId,out int b))throw new ArgumentException("Unknown road node: "+edge.Id);
                roads.Links.Add(new CrownRoadLink{From=a,To=b});
            }
            foreach(var path in Document.RoadPaths)
            {
                var stroke=new CrownRoadStroke{Width=path.Width};
                foreach(var point in path.Sample())stroke.Points.Add(Uv(point));
                roads.Strokes.Add(stroke);
            }
            result=new CrownBuildingTemplate{Id=model.Id,Name=model.Name,SpriteKey=model.SpriteKey,Headquarters=model.Headquarters,
                Faction=model.Faction,Tier=model.Tier,Footprint=model.Footprint,ModelSize=model.ModelSize,ModelOffset=model.ModelOffset,
                UseMapGround=true,Occluders=model.Occluders,OwnershipTintRegions=model.OwnershipTintRegions,Roads=roads};
            roads.Validate(Id);m_RoadModels.Add(key,result);return result;
        }
    }
}
