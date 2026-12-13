using System;
using System.Collections.Generic;
using System.Globalization;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Gameplay template. Spatial and rendering metadata remain in the referenced model.</summary>
    public sealed class CrownSettlementTemplateCsvData : CsvDataBase<CrownSettlementTemplateCsvData>
    {
        public string Id, DisplayName, ModelId, ShapeTag, SettlementAttackId, TypeLabel;
        public int DefaultFood, DefaultGold, BuildLimit, ConstructionRouteLimit;
        public int MaxDefense;
        public bool Placeable;
        public bool RecruitmentEnabled=true;
        public bool UpgradeWithoutProsperity;
        public string[] ConstructionVisualIds = Array.Empty<string>();
        public string[] VariantModelIds = Array.Empty<string>();
        public IEnumerable<string> ModelIds
        {
            get { yield return ModelId;foreach(string id in VariantModelIds)yield return id; }
        }
        public bool AllowsModel(string id)=>id==ModelId || Array.IndexOf(VariantModelIds,id)>=0;
        public Vector2[] BuildSlots = Array.Empty<Vector2>();
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownSettlementTemplateCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override string UniqueKeyColumn => nameof(Id);
        public string Name => LocApi.GetLocText(DisplayName);
        public CrownBuildingTemplate Model(CrownMapCatalogData catalog) => catalog.Template(ModelId);

        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id)); DisplayName = GetStringFromKey(nameof(DisplayName));
            ModelId = GetStringFromKey(nameof(ModelId)); ShapeTag = GetStringFromKey(nameof(ShapeTag));
            string variants=GetStringFromKey(nameof(VariantModelIds),"");
            VariantModelIds=string.IsNullOrWhiteSpace(variants)?Array.Empty<string>():variants.Split(';');
            var modelIds=new HashSet<string>(StringComparer.Ordinal){ModelId};
            foreach(string id in VariantModelIds)
                if(string.IsNullOrWhiteSpace(id)||!modelIds.Add(id))throw new ArgumentException("Invalid settlement variant: "+Id);
            DefaultFood = ParseIntFromKey(nameof(DefaultFood)); DefaultGold = ParseIntFromKey(nameof(DefaultGold));
            BuildLimit = ParseIntFromKey(nameof(BuildLimit)); Placeable = ParseBoolFromKey(nameof(Placeable));
            ConstructionRouteLimit = ParseIntFromKey(nameof(ConstructionRouteLimit));
            if(!string.IsNullOrWhiteSpace(GetStringFromKey(nameof(MaxDefense),"")))
                MaxDefense = ParseIntFromKey(nameof(MaxDefense));
            SettlementAttackId=GetStringFromKey(nameof(SettlementAttackId),"");
            TypeLabel=GetStringFromKey(nameof(TypeLabel),"");
            string directUpgrade=GetStringFromKey(nameof(UpgradeWithoutProsperity),"");
            UpgradeWithoutProsperity=!string.IsNullOrEmpty(directUpgrade) && bool.Parse(directUpgrade);
            string recruitment=GetStringFromKey(nameof(RecruitmentEnabled));
            RecruitmentEnabled=string.IsNullOrWhiteSpace(recruitment) || bool.Parse(recruitment);
            string visuals = GetStringFromKey(nameof(ConstructionVisualIds));
            ConstructionVisualIds = string.IsNullOrWhiteSpace(visuals) ? Array.Empty<string>() : visuals.Split(';');
            string slots = GetStringFromKey(nameof(BuildSlots));
            if (!string.IsNullOrWhiteSpace(slots))
            {
                var items = slots.Split('|'); BuildSlots = new Vector2[items.Length];
                for (int i = 0; i < items.Length; i++)
                {
                    var xy = items[i].Split(';');
                    if (xy.Length != 2 || !float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                        !float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ||
                        !float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentException("Invalid settlement slot: " + Id);
                    BuildSlots[i] = new Vector2(x, y);
                }
            }
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(ModelId) ||
                DefaultFood < 0 || DefaultGold < 0 || MaxDefense < 0 || BuildLimit < 0 || ConstructionRouteLimit < 0 || ConstructionRouteLimit > BuildLimit)
                throw new ArgumentException("Invalid settlement template: " + Id);
            DataApi.SetData(Id, this);
        }

        public string Problem(CrownMapCatalogData catalog)
        {
            if(!string.IsNullOrEmpty(SettlementAttackId) && DataApi.GetData<CrownAttackCsvData>(SettlementAttackId)==null)
                return LocApi.GetLocText("CROWN_CONSTRUCTION_AttackMissing",SettlementAttackId);
            var model = Model(catalog);
            if (model == null) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingModel", ModelId);
            foreach(string id in VariantModelIds)
            {
                var variant=catalog.Template(id);
                if(variant==null)return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingModel",id);
                try
                {
                    variant.Validate();
                    if(variant.Headquarters!=model.Headquarters)return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_HeadquartersTemplate");
                    if(ResourceApi.LoadSprite(variant.SpriteKey)==null)return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingSprite",variant.SpriteKey);
                    var layout=CrownSettlementLayoutCsvData.Find("*",id);
                    if(layout!=null)CrownWholeSettlementRules.ValidateLayout(layout,variant);
                }
                catch(Exception error){return error.Message;}
            }
            try { model.Validate(); } catch (ArgumentException error) { return error.Message; }
            if (Placeable && model.Headquarters) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_HeadquartersTemplate");
            var wholeLayout=CrownSettlementLayoutCsvData.Find("*",ModelId);
            if(wholeLayout!=null){try{CrownWholeSettlementRules.ValidateLayout(wholeLayout,model);}catch(Exception error){return error.Message;}}
            if (string.IsNullOrEmpty(ResourceApi.GetFile(model.SpriteKey).Path) || ResourceApi.LoadSprite(model.SpriteKey) == null) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingSprite", model.SpriteKey);
            if (BuildLimit == 0)
                return ConstructionVisualIds.Length == 0 && BuildSlots.Length == 0 && ConstructionRouteLimit == 0 ? null : BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_NoConstruction");
            if (ConstructionRouteLimit < 1 || ConstructionRouteLimit > BuildLimit || ConstructionVisualIds.Length == 0) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingConstruction");
            var positions = new HashSet<Vector2>();
            foreach (var slot in BuildSlots)
                if (!float.IsFinite(slot.x) || !float.IsFinite(slot.y) || !positions.Add(slot)) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidSlots");
            var ids = new HashSet<string>();
            var routeLevels = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ConstructionVisualIds)
            {
                if (!ids.Add(id)) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidVisual", id);
                var visual = DataApi.GetData<CrownSettlementVisualCsvData>(id);
                if (visual == null) return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidVisual", id);
                string problem = visual.Problem();
                if (problem != null) return problem;
                if (visual.Level > BuildLimit || !routeLevels.Add(visual.RouteId + ":" + visual.Level))
                    return CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_TemplateRoute", id).Message;
                if (!string.IsNullOrEmpty(visual.UpgradeFromVisualId) && Array.IndexOf(ConstructionVisualIds, visual.UpgradeFromVisualId) < 0)
                    return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidVisual", visual.UpgradeFromVisualId);
            }
            var empty=CrownSettlementModelCsvData.Get(Id,Array.Empty<string>());
            string emptyProblem=empty==null?BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingModel",Id+":empty"):empty.Problem();
            if(emptyProblem!=null)return emptyProblem;
            try
            {
                CrownSettlementModels.ValidateTemplate(this);
                foreach(var whole in DataApi.GetEnumerator<CrownSettlementModelCsvData>())
                    if(whole.TemplateId==Id && whole.Problem() is string problem)return problem;
                foreach(var transition in DataApi.GetEnumerator<CrownSettlementTransitionCsvData>())
                    if(transition.FromModelId.StartsWith(Id+":",StringComparison.Ordinal))transition.Validate();
                return null;
            }
            catch(ArgumentException error){return error.Message;}
            catch(InvalidOperationException error){return BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_MissingConstruction")+": "+error.Message;}
        }


        public static void ValidateInstance(CrownMapCatalogData catalog, CrownBuildingDefinition building, bool checkAttributes = true)
        {
            var template = string.IsNullOrEmpty(building.SettlementTemplateId) ? null : DataApi.GetData<CrownSettlementTemplateCsvData>(building.SettlementTemplateId);
            if (template == null || !template.Placeable || building.Headquarters)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidTemplate", building.Name));
            if (!template.AllowsModel(building.TemplateId)) throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_ModelMismatch", building.Name));
            string problem = template.Problem(catalog);
            if (problem != null) throw new ArgumentException(building.Name + ": " + problem);
            catalog.ValidateTemplateInstance(building);
            if (checkAttributes && (string.IsNullOrWhiteSpace(building.Name) || building.Food < 0 || building.Gold < 0))
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_SETTLEMENT_InvalidAttributes", building.Id));
        }
    }
}
