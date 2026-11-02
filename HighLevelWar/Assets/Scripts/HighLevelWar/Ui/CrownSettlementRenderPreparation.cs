using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownSettlementRenderPreparation
    {
        public static int RenderWhole(RectTransform parent,CrownMapCatalogData catalog,
            IEnumerable<CrownSettlementModelCsvData> models,IEnumerable<CrownSettlementTransitionCsvData> transitions)
        {
            CrownVillageController village=null;
            int draws=0;
            using(var batch=new CrownBoardRenderPreparation.Batch())
            {
                try
                {
                    village=UiApi.OpenUiController<CrownVillageController>(parent);
                    foreach(var model in models)
                    {
                        var template=DataApi.GetData<CrownSettlementTemplateCsvData>(model.TemplateId).Model(catalog);
                        village.Bind(template,ResourceApi.LoadSprite(model.ModelSpriteKey),Vector2.zero,parent);
                        village.PlaceFlag(Vector2.zero,parent);
                        village.WholeModel(ResourceApi.LoadSprite(model.ModelSpriteKey));
                        draws+=batch.Render(village.DrawRoot);
                    }
                    foreach(var transition in transitions)
                    {
                        var from=DataApi.GetData<CrownSettlementModelCsvData>(transition.FromModelId);
                        var to=DataApi.GetData<CrownSettlementModelCsvData>(transition.ToModelId);
                        var template=DataApi.GetData<CrownSettlementTemplateCsvData>(from.TemplateId).Model(catalog);
                        var source=ResourceApi.LoadSprite(from.ModelSpriteKey);var target=ResourceApi.LoadSprite(to.ModelSpriteKey);
                        village.Bind(template,source,Vector2.zero,parent);
                        foreach(float fraction in new[]{.25f,.5f,.75f})
                        {
                            village.WholeTransition(source,target,transition.BodyAnimation,transition.BodyAnimation.Duration*fraction);
                            draws+=batch.Render(village.DrawRoot);
                        }
                    }
                    return draws;
                }
                finally{village?.Close();}
            }
        }
        // Real pooled part prefab and material, rendered offscreen underneath the loading overlay.
        public static int Render(RectTransform parent,IEnumerable<CrownAnimationData> clips)
        {
            var seen=SimplePool<HashSet<string>>.Alloc();
            CrownSettlementPartController part=null;
            int draws=0;
            using(var batch=new CrownBoardRenderPreparation.Batch())
            {
                try
                {
                    foreach(var clip in clips)
                        foreach(var frame in clip.Frames)
                        {
                            bool fresh=seen.Add(frame.SpriteKey);
                            if(!fresh)continue;
                            if(part==null)
                            {
                                part=UiApi.OpenUiController<CrownSettlementPartController>(parent);
                                part.Bind(parent,Vector2.zero);
                            }
                            part.Pose(frame,Vector2.one*64,PreparedSprite);
                            // Warm only the supplied clips; independent architecture has no
                            // implicit dependency on legacy smoke or mallet animations.
                            draws+=batch.Render(part.DrawRoot);
                        }
                    return draws;
                }
                finally
                {
                    part?.Close();
                    seen.CollectToPool();
                }
            }
        }
        private static Sprite PreparedSprite(string key)
            =>ResourceApi.TryGetPreparedAnimationSprite(key,out var sprite)?sprite:null;
    }
}
