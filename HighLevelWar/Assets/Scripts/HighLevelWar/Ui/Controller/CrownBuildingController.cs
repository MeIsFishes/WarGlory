using BbxCommon;
using BbxCommon.Ui;
using System.Text;
namespace HighLevelWar
{
    public sealed class CrownBuildingController : CrownUiControllerBase<CrownBuildingView>
    {
        // Display the selected battle or playback state.
        public static string DescribeBuilding(CrownBattleState s,int index,int observer,out bool manageable)
        {
            var map=CrownBoardRules.Map(s);var def=map.Buildings[index];var site=s.Buildings[index];
            int owner=site.Owner,tier=def.Headquarters?site.Tier:def.Tier;
            manageable=owner==observer;
            int prosperity=site.Prosperity;
            var income=CrownEconomyRules.DisplayedBuildingIncome(s,observer,def);
            string typeLabel=CrownSettlementConstructionRules.Template(def)?.TypeLabel;
            if(string.IsNullOrEmpty(typeLabel))typeLabel=def.Headquarters?"CROWN_HEADQUARTERS":"CROWN_TEXT_0876";
            string text=LocApi.GetLocText("CROWN_TEXT_0978",LocApi.GetLocText(def.Name),LocApi.GetLocText(typeLabel),LocApi.GetLocText(CrownEconomyRules.RecruitmentEnabled(def)?"CROWN_RECRUIT_ENABLED":"CROWN_RECRUIT_DISABLED"),def.Members.Count+1,CrownTeamRules.RelationLabel(s,observer,owner),income.Food,income.Gold,DataApi.GetData<CrownRulesData>().VillageArmor,DataApi.GetData<CrownRulesData>().VillageRegeneration);
            bool tribute=owner>=0 && CrownFactionCsvData.Get(s.Armies[owner].Info.Faction).UsesTribute;
            if(tribute)text+=LocApi.GetLocText("CROWN_TRIBUTE_BUILDING",prosperity,income.Tribute);
            else if(!def.Headquarters)text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0630")+prosperity+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0631")+(prosperity*DataApi.GetData<CrownRulesData>().ProsperityIncomePercent)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0632");
            if(def.Headquarters)text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0633")+(owner>=0?CrownUiText.BaseName(s.Armies[owner].Info.Faction,tier):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0634"));
            int enemies=0,guards=0;
            foreach(var u in s.Units)
                if(u.Hp>0 && CrownTeamRules.IsEnemy(s,u.Owner,observer) && CrownBoardRules.Footprint(u).Intersects(def))
                {if(u.Owner<0)guards++;else enemies++;}
            text+=enemies+guards>0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0635" ,enemies,guards):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0636");
            if(owner>=0 && owner!=observer && CrownTeamRules.SameTeam(s,owner,observer))text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0640");
            if(site.CapturePoints>0 && site.CaptureOwner>=0)
                text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0641")+(site.CaptureOwner+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0642")+site.CapturePoints;
            if(manageable)
            {
                var b=s.Buildings[index];
                string order=CrownTechnologyRules.OrderLabel(b);
                int headquartersTier=0;
                for(int i=0;i<map.Buildings.Count;i++)if(map.Buildings[i].Headquarters && s.Buildings[i].Owner==observer)headquartersTier=System.Math.Max(headquartersTier,s.Buildings[i].Tier);
                text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0643")+(headquartersTier>0?headquartersTier.ToString():BbxCommon.LocApi.GetLocText("CROWN_TEXT_0244"))+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0646")+order;
            }
            return text+DescribeConstruction(s,def,site);
        }
        internal static string PortIncome(CrownBattleState state,CrownBuildingDefinition definition,int rate,int prosperity)
        {
            int count=CrownPortRules.Connections(state,definition);
            return LocApi.GetLocText("CROWN_PORT_LINKS",count,rate,CrownPortRules.Bonus(rate,count,prosperity));
        }

        private static string DescribeConstruction(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState site)
        {
            if(definition.Headquarters || definition.SettlementMenu==null)return "";
            var result=SimplePool<StringBuilder>.Alloc();
            try
            {
                result.Append("\n\n").Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Title"));
                var template=string.IsNullOrEmpty(definition.SettlementTemplateId)?null:DataApi.GetData<CrownSettlementTemplateCsvData>(definition.SettlementTemplateId);
                result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_OPTION_Limit",site.CompletedConstruction.Count,
                    definition.SettlementMenu.MaxRoutes,site.UsedBuilds,string.IsNullOrEmpty(site.ConstructionStageId)?0:1,template?.BuildLimit??0));
                if(site.CompletedConstruction.Count==0)result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Empty"));
                foreach(var built in site.CompletedConstruction)
                {
                    var stage=CrownSettlementConstructionRules.Stage(definition,built.StageId,out var route);
                    if(stage==null || route.Id!=built.RouteId)continue;
                    result.Append("\n\n").Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Source",LocApi.GetLocText(definition.Name),stage.DisplayName,stage.Level));
                    int rate=CrownPortRules.Rate(stage);
                    if(rate>0)result.Append('\n').Append(PortIncome(state,definition,rate,site.Prosperity));
                    if(stage.Effects.Count==0)result.Append('\n').Append(LocApi.GetLocText("CROWN_BUILD_OPTION_NoEffects"));
                    else foreach(var effect in stage.Effects)result.Append('\n').Append(CrownSettlementEffectText.Description(effect));
                }
                if(!string.IsNullOrEmpty(site.ConstructionStageId))
                {
                    var pending=CrownSettlementConstructionRules.Stage(definition,site.ConstructionStageId,out _);
                    if(pending!=null)result.Append("\n\n").Append(LocApi.GetLocText("CROWN_BUILD_DETAILS_Pending",pending.Name));
                }
                return result.ToString();
            }
            finally{result.CollectToPool();}
        }
    }
}
