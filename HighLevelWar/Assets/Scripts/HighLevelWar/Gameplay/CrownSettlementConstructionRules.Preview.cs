using System;
using System.Collections.Generic;
namespace HighLevelWar
{
    public sealed class CrownSettlementRoutePreview
    {
        public int UsedBuilds,SelectedRoutes,FailedStep=-1;
        public long Food,Gold;
        public string Problem;
        public readonly List<string> FinalStages=new();
    }
    public static partial class CrownSettlementConstructionRules
    {
        public static CrownSettlementRoutePreview PreviewRoute(CrownBuildingDefinition definition,IReadOnlyList<string> stages)
        {
            var result=new CrownSettlementRoutePreview();
            try
            {
                if(definition==null)throw new ArgumentNullException(nameof(definition));
                CrownSettlementMenuRules.ValidateStructure(definition.SettlementMenu,Template(definition));
                if(stages==null)throw new ArgumentNullException(nameof(stages));
                // Borrow the production eligibility rules with temporary selection data, never a second battle.
                var selection=new CrownBuildingState{Id=definition.Id};
                for(int i=0;i<stages.Count;i++)
                {
                    var stage=Stage(definition,stages[i],out var route);
                    string problem=Eligibility(definition,selection,stage,route);
                    if(problem!=null){result.Problem=problem;result.FailedStep=i;break;}
                    var built=selection.CompletedConstruction.Find(b=>b.RouteId==route.Id);
                    if(built==null){built=new CrownSettlementBuiltStage{RouteId=route.Id};selection.CompletedConstruction.Add(built);}
                    built.StageId=stage.Id;selection.UsedBuilds++;
                    result.Food=checked(result.Food+stage.Food);result.Gold=checked(result.Gold+stage.Gold);
                }
                result.UsedBuilds=selection.UsedBuilds;result.SelectedRoutes=selection.CompletedConstruction.Count;
                foreach(var built in selection.CompletedConstruction)result.FinalStages.Add(built.StageId);
            }
            catch(ArgumentException error){result.Problem=error.Message;}
            catch(OverflowException){result.Problem=BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_CombinedIncome",definition?.Id);}
            return result;
        }
    }
}
