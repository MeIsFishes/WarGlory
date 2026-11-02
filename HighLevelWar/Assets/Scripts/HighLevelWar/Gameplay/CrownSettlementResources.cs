using System;
using System.Collections.Generic;
using BbxCommon;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Resources required by the authored settlement timelines, prepared by stage load items.</summary>
    public static class CrownSettlementResources
    {
        public static void AddTemplate(CrownSettlementTemplateCsvData template,HashSet<CrownAnimationData> clips,
            HashSet<CrownSettlementModelCsvData> models,HashSet<CrownSettlementTransitionCsvData> transitions)
        {
            if(template==null)return;
            if(template.BuildLimit<=0)return;
            foreach(string id in template.ConstructionVisualIds)
            {
                var visual=DataApi.GetData<CrownSettlementVisualCsvData>(id)
                    ??throw new InvalidOperationException("Missing settlement visual: "+id);
                clips.Add(CrownAnimationRules.Presentation(visual.ConstructionAnimationId));
                clips.Add(CrownAnimationRules.Presentation(visual.DemolitionAnimationId));
            }
            clips.Add(CrownAnimationRules.Presentation(CrownSettlementPresentation.SiteDemolitionId));
            clips.Add(CrownAnimationRules.Presentation("Upgrade-Smoke"));
            clips.Add(CrownAnimationRules.Presentation("Upgrade-Mallet"));
            foreach(var model in DataApi.GetEnumerator<CrownSettlementModelCsvData>())
                if(model.TemplateId==template.Id)
                {
                    string problem=model.Problem();
                    if(problem!=null)throw new ArgumentException(problem);
                    models.Add(model);
                }
            foreach(var transition in DataApi.GetEnumerator<CrownSettlementTransitionCsvData>())
            {
                if(!transition.FromModelId.StartsWith(template.Id+":",StringComparison.Ordinal))continue;
                var from=DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId)
                    ??throw new ArgumentException("Missing complete settlement source: "+transition.FromModelId);
                if(from.TemplateId!=template.Id)continue;
                transition.Validate();transitions.Add(transition);
                clips.Add(transition.BodyAnimation);
                foreach(string id in transition.AnimationIds)clips.Add(CrownAnimationRules.Presentation(id));
            }
        }

        public static async UniTask<FrameAnimationResourceScope> PrepareAsync(IEnumerable<CrownAnimationData> clips)
        {
            var scope=new FrameAnimationResourceScope();
            try
            {
                foreach(var clip in clips)
                {
                    clip.Validate();
                    if(clip.SettlementBody!=null)
                    {
                        string id=clip.SettlementBody.BaseModelId;
                        var foundation=DataApi.GetData<CrownSettlementModelCsvData>(id)
                            ??throw new InvalidOperationException("Missing settlement foundation model: "+id);
                        RequireSprite(foundation.ModelSpriteKey);
                        string upgrade=clip.SettlementBody.UpgradeAnimationId;
                        if(!string.IsNullOrEmpty(upgrade))
                            await scope.PrepareAsync(CrownAnimationRules.Presentation(upgrade));
                    }
                    await scope.PrepareAsync(clip);
                }
                return scope;
            }
            catch{scope.Dispose();throw;}
        }

        private static void RequireSprite(string key)
        {
            if(ResourceApi.LoadSprite(key)==null)throw new InvalidOperationException("Missing settlement sprite: "+key);
        }
    }
}
