using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Faction artwork resolves against the existing canonical construction state.</summary>
    public static class CrownWholeSettlementRules
    {
        public static string State(IEnumerable<string> visuals)
            =>CrownSettlementModelCsvData.Key("whole",visuals??Array.Empty<string>()).Substring(6);
        public static CrownWholeSettlementAppearance Find(string mapId,CrownBuildingTemplate model,CrownFaction faction,IEnumerable<string> visuals=null,int tier=1,bool occupied=true,string terrainState=null)
        {
            var layout=CrownSettlementLayoutCsvData.Find(mapId,model.Id);
            return layout?.Document.Find(faction,model.Headquarters?"tier-"+Mathf.Clamp(tier,1,3):State(visuals),occupied,model.Id,terrainState);
        }
        public static void AddClips(HashSet<CrownAnimationData> clips)
        {
            foreach(var layout in DataApi.GetEnumerator<CrownSettlementLayoutCsvData>())foreach(var appearance in layout.Document.Models)
                foreach(string id in new[]{appearance.ConstructionAnimationId,appearance.DemolitionAnimationId,appearance.CancelAnimationId})
                    if(!string.IsNullOrWhiteSpace(id))clips.Add(CrownAnimationRules.Presentation(id));
        }
        public static CrownAnimationData TransitionClip(CrownSettlementLayoutCsvData layout,CrownFaction faction,CrownSettlementTransitionCsvData transition)
        {
            if(transition.SwapOnly)return null;
            if(layout==null||layout.Placeholder||layout.Document.UseSharedTransitions||layout.Document.Models.Length==0)return transition.BodyAnimation;
            string id=transition.Kind==ECrownSettlementTransitionKind.Build?transition.ToModelId:transition.FromModelId;
            string state=id.Substring(id.IndexOf(':')+1);
            if(transition.Kind!=ECrownSettlementTransitionKind.Build && state=="empty" && !string.IsNullOrEmpty(transition.ActionVisualId))state=State(new[]{transition.ActionVisualId});
            var appearance=layout.Document.Find(faction,state);
            string clipId=transition.Kind==ECrownSettlementTransitionKind.Build?appearance.ConstructionAnimationId:
                transition.Kind==ECrownSettlementTransitionKind.Cancel?appearance.CancelAnimationId:appearance.DemolitionAnimationId;
            return string.IsNullOrWhiteSpace(clipId)?transition.Kind==ECrownSettlementTransitionKind.Build?null:transition.BodyAnimation:CrownAnimationRules.Presentation(clipId);
        }
        public static float Duration(CrownBattleEvent entry,CrownBuildingDefinition definition,CrownFaction faction=CrownFaction.Empire,string mapId="*")
        {
            if(entry.Settlement==null)return 0;
            var transition=CrownSettlementTransitionCsvData.Require(definition,entry);
            return TransitionClip(CrownSettlementLayoutCsvData.Find(mapId,definition.TemplateId),faction,transition)?.Duration??0;
        }
        public static CrownAnimationData HeadquartersClip(CrownBattleState state,CrownBattleEvent entry)
        {
            var map=CrownBoardRules.Map(state);var definition=map.Buildings.Find(x=>x.Headquarters&&x.Anchor.Equals(entry.Cell));
            if(definition==null)return null;
            var army=state.Armies[CrownBoardRules.Building(state,definition.Id).Owner];
            var appearance=CrownSettlementLayoutCsvData.Find(map.Id,definition.TemplateId)?.Document.Find(army.Info.Faction,"tier-"+entry.HpAfter,
                terrainState:CrownFactionAbilityRules.TerrainState(army));
            return string.IsNullOrWhiteSpace(appearance?.ConstructionAnimationId)?null:CrownAnimationRules.Presentation(appearance.ConstructionAnimationId);
        }
        public static void ValidateLayout(CrownSettlementLayoutCsvData layout,CrownBuildingTemplate model)
        {
            if(model==null)throw new ArgumentException("Missing settlement model: "+layout.TemplateId);
            layout.RoadModel(model);
            foreach(var variant in layout.Document.FactionRoads)layout.RoadModel(model,variant.Faction);
            foreach(var appearance in layout.Document.Models)
            {
                if(appearance.RoadNodes is {Length:>0})layout.RoadModel(model,appearance.Faction,appearance);
                if(ResourceApi.LoadSprite(appearance.ModelSpriteKey)==null)throw new ArgumentException("Missing whole settlement sprite: "+appearance.ModelSpriteKey);
                foreach(string id in new[]{appearance.ConstructionAnimationId,appearance.DemolitionAnimationId,appearance.CancelAnimationId})
                {
                    if(string.IsNullOrWhiteSpace(id))continue;
                    var clip=CrownAnimationRules.Presentation(id);clip.Validate();
                    if(id==appearance.ConstructionAnimationId)
                    {
                        if(clip.SettlementBody!=null || !model.Headquarters && !appearance.ConstructionFullFrame)
                            throw new ArgumentException("Construction must use complete model frames: "+clip.Id);
                        if(model.Headquarters)continue;
                        foreach(var frame in clip.Frames)
                            if(frame.Scale!=1 || frame.Offset!=Vector2.zero)
                                throw new ArgumentException("Complete construction frames require registered full-canvas samples: "+clip.Id);
                    }
                }
            }
            foreach(var appearance in layout.Document.UnoccupiedModels)
                if(ResourceApi.LoadSprite(appearance.ModelSpriteKey)==null)throw new ArgumentException("Missing unoccupied settlement sprite: "+appearance.ModelSpriteKey);
        }
        public static void Configure(Material material,CrownWholeSettlementAppearance appearance)
        {
            material.SetFloat("_ArchitectureMirrorX",appearance?.MirrorX==true?1:0);
            Rect uv=appearance?.EffectiveModelUv??new Rect(0,0,1,1);
            material.SetVector("_ArchitectureUv",new Vector4(uv.x,uv.y,uv.width,uv.height));material.SetFloat("_BannerProfile",0);material.SetFloat("_WholeTint",appearance!=null?1:0);
            material.SetFloat("_WholeAccentSolid",appearance?.SolidAccents==true?1:0);
            material.SetFloat("_WholeAccentPalette",appearance!=null&&appearance.TintPalette>0?appearance.TintPalette:2);
            for(int i=0;i<8;i++)
            {
                Rect r=appearance!=null&&i<appearance.TintRegions.Length?appearance.TintRegions[i]:default;
                material.SetVector("_Roof"+i,new Vector4(r.xMin,r.yMin,r.xMax,r.yMax));
            }
        }
    }
}
