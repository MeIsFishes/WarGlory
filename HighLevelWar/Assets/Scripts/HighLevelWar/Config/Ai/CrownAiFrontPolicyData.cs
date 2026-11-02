using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownAiFrontPolicyData
    {
        public string Id,PlanningTask,ValueTask,TargetTask,SourceTask,ProductionSupportTask,RouteCountTask,TemplateTask,DepartureTask;
        public bool UseArmyAverageCosts=true,GradientPollution=true;
        public int ArmyBlockedCostMultiplier=2;
        public int CorridorWidth,ContactRadius,PollutionRadius,PollutionCost,EndpointSharedRadius,MaxRoutes,RouteSearches;
        public int WaypointSpacing,WaypointArrivalRadius,AssemblyRadius,MinimumReserveSupply,MaximumReserveSupply;
        public double MaxDetourRatio,MaxOverlap,ReserveRatio,DepartureRatio,NeutralPowerRatio;
        public double TargetTemperature,SourceTemperature,ProductionSupportTemperature,RouteCountTemperature,TemplateTemperature;
        public double CandidateRetention,MinimumScore;
        public int DefenseResponseG=8;
        public TaskBlackboardInjection Blackboard;
        public CrownAiBlackboard Parameters;
        public void Validate()
        {
            bool Ratio(double n)=>double.IsFinite(n) && n>=0 && n<=1;
            bool Positive(double n)=>double.IsFinite(n) && n>0;
            if(string.IsNullOrWhiteSpace(Id) ||
                ArmyBlockedCostMultiplier<1 || CorridorWidth<0 || ContactRadius<0 || PollutionRadius<0 || PollutionCost<0 || EndpointSharedRadius<0 || MaxRoutes<1 || RouteSearches<MaxRoutes ||
                WaypointSpacing<1 || WaypointArrivalRadius<0 || AssemblyRadius<0 || MinimumReserveSupply<0 || MaximumReserveSupply<MinimumReserveSupply ||
                !Positive(MaxDetourRatio) || MaxDetourRatio<1 || !Ratio(MaxOverlap) || !Ratio(ReserveRatio) || !Ratio(DepartureRatio) || !Positive(NeutralPowerRatio) ||
                !Positive(TargetTemperature) || !Positive(SourceTemperature) || !Positive(ProductionSupportTemperature) || !Positive(RouteCountTemperature) || !Positive(TemplateTemperature) ||
                !double.IsFinite(MinimumScore) || !Positive(CandidateRetention) || CandidateRetention>1 ||
                DefenseResponseG<0)
                throw new ArgumentException("Invalid front policy: "+Id);
            foreach(var key in new[]{PlanningTask,ValueTask,TargetTask,SourceTask,ProductionSupportTask,RouteCountTask,TemplateTask,DepartureTask})
                if(string.IsNullOrWhiteSpace(key))throw new ArgumentException("Missing front policy tree: "+Id);
            if(Parameters?.Double==null || !Parameters.Double.TryGetValue("Front.Config.BStarApproachBonus",out double approachBonus) || !Positive(approachBonus) ||
                !Parameters.Double.TryGetValue("Front.Config.BStarApproachDecay",out double approachDecay) || !Positive(approachDecay) || approachDecay>=1)
                throw new ArgumentException("Invalid march approach parameters: "+Id);
            foreach(string key in new[]{"NeutralDistanceBonus","NeutralDistanceDecay"})
                if(!Parameters.Double.TryGetValue("Front.Config."+key,out double value) || !double.IsFinite(value) || value<0)
                    throw new ArgumentException("Invalid neutral distance parameter: "+Id+"/"+key);
            if(!Parameters.Double.TryGetValue("Front.Config.NeutralCommittedPowerRatio",out double committedRatio) || !Positive(committedRatio) ||
                !Parameters.Double.TryGetValue("Front.Config.NeutralSufficientPenalty",out double sufficientPenalty) || !double.IsFinite(sufficientPenalty) || sufficientPenalty>=0)
                throw new ArgumentException("Invalid neutral commitment parameters: "+Id);
            foreach(string key in new[]{"SourceDistanceWeight","SourceAssemblyWeight","SourceFarDistanceRatio","SourceFarMinimumG","SourceFarScore","SupportSkipBase","SupportDistanceMinimum","SupportDistanceRange","SupportFrontPenalty","SupportAssignedPenalty"})
                if(!Parameters.Double.TryGetValue("Front.Config."+key,out double value) || !double.IsFinite(value))throw new ArgumentException("Missing front allocation parameter: "+key);
            if(Parameters.Double["Front.Config.SourceDistanceWeight"]>=0 || Parameters.Double["Front.Config.SupportDistanceMinimum"]<0 ||
                Parameters.Double["Front.Config.SupportDistanceRange"]<0 || Parameters.Double["Front.Config.SupportFrontPenalty"]>0 || Parameters.Double["Front.Config.SupportAssignedPenalty"]>=0 ||
                Parameters.Double["Front.Config.SourceFarDistanceRatio"]<=1 || Parameters.Double["Front.Config.SourceFarMinimumG"]<0 || Parameters.Double["Front.Config.SourceFarScore"]>=0)
                throw new ArgumentException("Invalid front allocation parameters: "+Id);
        }
    }
}
