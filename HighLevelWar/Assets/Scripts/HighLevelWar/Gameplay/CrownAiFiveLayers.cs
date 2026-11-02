using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Per-battle planning memory, serialized with its owning army snapshot.</summary>
    [Serializable]
    public sealed class CrownAiPlanState
    {
        public int BudgetTurn=-1,DecisionTurn=-1,GoalTier;
        public string Technology,PendingUnit,PendingObjective;
        public int PendingSquadId;
        public string PendingFormationPosition;
        public uint PendingFormationRandom;
        public int PendingTurn=-1;
        public ECrownStrategicTask PendingKind;
        public long ReserveFood,ReserveGold,SavedFood,SavedGold;
        public bool HasGoal,HomeEmergency,Emergency;
        public double Pressure;
        public uint Random;
        public int NextEvaluation;
        public readonly List<CrownAiScoreRecord> Trace=new();
    }

    internal static class CrownAiFiveLayers
    {
        private sealed class Point : PooledObject
        {
            public CrownBuildingDefinition Building;
            public bool Guard,Defend,FriendlyOwned,Neutral,EnemyVillage;
            public double Friendly,LocalFriendly,Enemy,Melee,Ranged,Flying,Cavalry,Value,Weight,AssignedPower,NeutralGuardPower;
            public int Count,Capacity,Distance,FrontDistance,HalberdCount,PriestCount,MeleeCount,HammerCount,BallistaCount,AssignedCount;
            protected override void OnCollect(){Building=null;Guard=Defend=FriendlyOwned=Neutral=EnemyVillage=false;Friendly=LocalFriendly=Enemy=Melee=Ranged=Flying=Cavalry=Value=Weight=AssignedPower=NeutralGuardPower=0;Count=Capacity=Distance=FrontDistance=HalberdCount=PriestCount=MeleeCount=HammerCount=BallistaCount=AssignedCount=0;}
        }
        private static void Fact(TaskContextCrownAi c,string name,double value)=>c.SetBlackBoardDoubleValue("Ai.Fact."+name,value);
        private static CrownAction Action(CrownBattleState s,CrownActionKind kind)=>new(){Kind=kind,Player=s.CurrentPlayer,Revision=s.Revision};
        private static double Power(CrownBattleState s,CrownUnitState u)=>CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(u),u.Hp,u.Shield,CrownCombatRules.Armor(s,u));
        private static int Gap(CrownUnitFootprint f,CrownBuildingDefinition b)
        {int d=f.DistanceTo(b.Anchor);foreach(var cell in b.Members)d=Math.Min(d,f.DistanceTo(cell));return d;}
        private static int Gap(CrownBuildingDefinition a,CrownBuildingDefinition b)
        {int d=Gap(new CrownUnitFootprint(a.Anchor),b);foreach(var cell in a.Members)d=Math.Min(d,Gap(new CrownUnitFootprint(cell),b));return d;}

        internal static void Plan(TaskContextCrownAi c)
        {
            // During an exchange only unit tactics may be proposed. Global planning and
            // economic choices keep their normal once-ready lifecycle and random state.
            if(c.Scheduling!=null && (c.Scheduling.Commands.Count>0 || c.Scheduling.Movements.Count>0 || c.State.Phase==CrownPhase.Presenting))
            {
                CrownAiSystem.BuildUnitActions(c);
                if(CrownAiPlanner.TryBranch(c,CrownAiBranch.Tactical))return;
                if(CrownAiPlanner.TryBranch(c,CrownAiBranch.Movement))return;
                CrownAiPlanner.TryBranch(c,CrownAiBranch.EndTurn);return;
            }
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var p=a.Ai.AiPlan;var role=CrownSetupRules.Role(a.Info.RoleId);
            if(p.Random==0)p.Random=unchecked(s.InitialSeed^(uint)(s.CurrentPlayer+1)*2654435761u);
            var points=SimplePool<List<Point>>.Alloc();points.Clear();
            try
            {
                CollectPoints(c,role,points);
                Development(c,role,points);
                PrepareAssemblyMembers(c,points);
                CrownFrontOperations.Maintain(c);
                var policy=CrownFrontOperations.Policy(s,s.CurrentPlayer);
                while(a.Ai.AiCampaign.PlanningTurn!=a.Info.OwnTurn)
                {
                    if(TaskApi.RunImmediate(policy.PlanningTask,c)!=ETaskRunState.Succeeded)
                        throw new InvalidOperationException("Front operation planning failed");
                }
                AssignReserve(c,role,points);
                if(CrownAiPlanner.TryBranch(c,CrownAiBranch.Deploy))return;
                var recruit=RecruitDefense(c,role,points);
                if(recruit.HasValue){c.Result=recruit.Value;c.HasResult=true;c.SelectedBranch=CrownAiBranch.Construction;return;}
                var development=PayDevelopment(c);
                if(development.HasValue){c.Result=development.Value;c.HasResult=true;c.SelectedBranch=CrownAiBranch.Construction;return;}
                recruit=CrownFrontOperations.Recruit(c);
                if(recruit.HasValue){c.Result=recruit.Value;c.HasResult=true;c.SelectedBranch=CrownAiBranch.Construction;return;}
                CrownAiSystem.BuildUnitActions(c);
                if(CrownAiPlanner.TryBranch(c,CrownAiBranch.Tactical))return;
                if(CrownAiPlanner.TryBranch(c,CrownAiBranch.Movement))return;
                CrownAiPlanner.TryBranch(c,CrownAiBranch.EndTurn);
            }
            finally{foreach(var point in points)point.CollectToPool();points.Clear();points.CollectToPool();}
        }

        private static void Development(TaskContextCrownAi c,CrownAiRoleData role,List<Point> points)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var p=a.Ai.AiPlan;var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            bool wasEmergency=p.Emergency;p.Pressure=0;p.HomeEmergency=false;
            foreach(var point in points)
            {
                if(CrownBoardRules.Building(s,point.Building.Id).Owner!=s.CurrentPlayer || point.Enemy<=point.LocalFriendly)continue;
                double disadvantage=(point.Enemy-point.LocalFriendly)/Math.Max(1,point.Enemy);
                p.Pressure=Math.Max(p.Pressure,Math.Min(1,point.Weight/role.HeadquartersWeight)*disadvantage);
                if(point.Building.Headquarters)p.HomeEmergency=true;
            }
            p.Emergency=p.Pressure>0;Fact(c,"Emergency",p.Emergency?1:0);
            if(wasEmergency && !p.Emergency)p.DecisionTurn=-1;
            if(home==null){p.HasGoal=false;p.Technology=null;p.GoalTier=0;ReserveDevelopment(s);return;}
            if(p.HasGoal)
            {
                bool valid=p.Technology!=null?Array.IndexOf(role.ResearchOrder,p.Technology)>=0 && !CrownTechnologyRules.Completed(a,p.Technology):home.Tier<p.GoalTier;
                if(valid){ReserveDevelopment(s);return;}
                p.HasGoal=false;p.Technology=null;p.GoalTier=0;p.DecisionTurn=-1;
            }
            // A queued military purchase also keeps its funding priority until it is resolved.
            if(p.PendingUnit!=null){p.DecisionTurn=a.Info.OwnTurn;ReserveDevelopment(s);return;}
            if(p.DecisionTurn==a.Info.OwnTurn){ReserveDevelopment(s);return;}
            p.DecisionTurn=a.Info.OwnTurn;p.HasGoal=false;p.Technology=null;p.GoalTier=0;
            var ids=SimplePool<List<string>>.Alloc();ids.Clear();var scores=SimplePool<List<double>>.Alloc();scores.Clear();
            try
            {
                ids.Add("skip-research");scores.Add(CrownAiScoring.Evaluate(c,"AiSkipDevelopmentScore","research",ids[0]));
                foreach(string id in role.ResearchOrder)
                {
                    var tech=DataApi.GetData<CrownTechnologyCsvData>(id);
                    if(tech==null || tech.Placeholder || tech.Faction!=a.Info.Faction || tech.Tier>home.Tier || CrownTechnologyRules.Completed(a,id))continue;
                    DevelopmentFacts(c,tech.Food,tech.Gold,tech);
                    Fact(c,"TechnologyPriority",role.ResearchPriorities.TryGetValue(id,out double priority)?priority:0);
                    ids.Add(id);scores.Add(CrownAiScoring.Evaluate(c,role.ResearchScores[id],"research",id));
                }
                int pick=CrownAiScoring.Choose(c,scores,ids,"research",role.DevelopmentTemperature,ref p.Random);
                if(pick>0){p.HasGoal=true;p.Technology=ids[pick];return;}
                ids.Clear();scores.Clear();
                ids.Add("skip-upgrade");scores.Add(CrownAiScoring.Evaluate(c,"AiSkipDevelopmentScore","upgrade",ids[0]));
                if(home.Tier<role.MaxBaseTier && home.Tier<3)
                {
                    var r=DataApi.GetData<CrownRulesData>();DevelopmentFacts(c,r.UpgradeFood[home.Tier-1],r.UpgradeGold[home.Tier-1],null);
                    int completed=0,currentCompleted=0,currentAvailable=0;
                    foreach(string id in role.ResearchOrder)
                    {
                        var tech=DataApi.GetData<CrownTechnologyCsvData>(id);
                        if(tech==null || tech.Placeholder || tech.Faction!=a.Info.Faction || tech.Tier>home.Tier)continue;
                        bool researched=CrownTechnologyRules.Completed(a,id);
                        if(researched)completed++;
                        if(tech.Tier==home.Tier){currentAvailable++;if(researched)currentCompleted++;}
                    }
                    Fact(c,"NextTier",home.Tier+1);Fact(c,"OwnTurn",a.Info.OwnTurn);Fact(c,"CompletedTechnologies",completed);
                    Fact(c,"CompletedCurrentTierTechnologies",currentCompleted);
                    Fact(c,"RequiredCurrentTierTechnologies",Math.Min(currentAvailable,role.UpgradeTechnologyTargets[home.Tier-1]));
                    bool nearNeutral=false;
                    foreach(var neutral in points)
                    {
                        if(!neutral.Neutral || neutral.Building.Headquarters)continue;
                        foreach(var own in points)if(CrownBoardRules.Building(s,own.Building.Id).Owner==s.CurrentPlayer && Gap(own.Building,neutral.Building)<=6){nearNeutral=true;break;}
                        if(nearNeutral)break;
                    }
                    Fact(c,"NearNeutral",nearNeutral?1:0);
                    ids.Add("tier:"+(home.Tier+1));scores.Add(CrownAiScoring.Evaluate(c,role.UpgradeScoreTask,"upgrade",ids[1]));
                }
                pick=CrownAiScoring.Choose(c,scores,ids,"upgrade",role.DevelopmentTemperature,ref p.Random);
                if(pick>0){p.HasGoal=true;p.GoalTier=home.Tier+1;}
            }
            finally{ids.Clear();ids.CollectToPool();scores.Clear();scores.CollectToPool();ReserveDevelopment(s);}
        }
        private static void DevelopmentFacts(TaskContextCrownAi c,int food,int gold,CrownTechnologyCsvData tech)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var forecast=CrownEconomyRules.PreviewNextTurn(s,s.CurrentPlayer);
            int units=0,villages=0;
            bool villageIncome=tech!=null && tech.Responses.Has(ECrownTaskResponse.VillageIncome);
            bool affectsUnits=tech==null || !villageIncome && Array.Exists(tech.Responses.Targets,response=>response!=ECrownTaskResponse.GlobalIncome && response!=ECrownTaskResponse.VillageIncome);
            if(affectsUnits)foreach(var u in c.Friendly)if(u.Hp>0 && (tech==null || tech.Applies(CrownBoardRules.UnitData(u))))units++;
            if(tech==null || villageIncome)
            {
                var incomeContext=villageIncome?TaskApi.CreateContext<TaskContextCrownVillageIncome>():null;
                try
                {
                    foreach(var b in CrownBoardRules.Map(s).Buildings)
                    {
                        var building=CrownBoardRules.Building(s,b.Id);
                        if(b.Headquarters || building.Owner!=s.CurrentPlayer)continue;
                        if(incomeContext==null){villages++;continue;}
                        incomeContext.State=s;incomeContext.Building=b;incomeContext.Player=s.CurrentPlayer;
                        incomeContext.Prosperity=building.Prosperity;incomeContext.IsPreview=true;
                        incomeContext.FoodMultiplier=incomeContext.GoldMultiplier=1;
                        incomeContext.FoodBonus=incomeContext.GoldBonus=0;
                        tech.Responses.Run(ECrownTaskResponse.VillageIncome,incomeContext);
                        if(incomeContext.FoodMultiplier>1 || incomeContext.GoldMultiplier>1 || incomeContext.FoodBonus>0 || incomeContext.GoldBonus>0)villages++;
                    }
                }
                finally{incomeContext?.CollectToPool();}
            }
            double fi=Math.Max(0,forecast.IncomeFood-forecast.RepairFood),gi=Math.Max(0,forecast.IncomeGold-forecast.RepairGold);
            // Global income affects the army itself even if there are no units or villages.
            int beneficiaries=units+villages+(tech!=null && tech.Responses.Has(ECrownTaskResponse.GlobalIncome)?1:0);
            Fact(c,"Beneficiaries",beneficiaries);Fact(c,"BenefitScale",beneficiaries/(double)(beneficiaries+2));
            Fact(c,"CostEfficiency",1/(1+Math.Max(food/Math.Max(1,fi),gold/Math.Max(1,gi))));
            Fact(c,"AffectedUnits",units);Fact(c,"AffectedVillages",villages);Fact(c,"CostFood",food);Fact(c,"CostGold",gold);
            Fact(c,"IncomeFood",fi);Fact(c,"IncomeGold",gi);Fact(c,"FoodShare",fi/Math.Max(1,fi+gi));
            double foodTurns=food<=0?0:fi>0?Math.Ceiling(food/fi):double.PositiveInfinity;
            double goldTurns=gold<=0?0:gi>0?Math.Ceiling(gold/gi):double.PositiveInfinity;
            double coverageTurns=Math.Max(foodTurns,goldTurns);
            bool incomeCoversCost=!double.IsInfinity(coverageTurns);
            Fact(c,"IncomeCoverageTurns",incomeCoversCost?coverageTurns:-1);
            Fact(c,"IncomeCoverageSpeed",incomeCoversCost?1/Math.Max(1,coverageTurns):0);
            Fact(c,"ElapsedOwnTurns",Math.Max(0,a.Info.OwnTurn-1));
            Fact(c,"CostBurden",Math.Max(food/Math.Max(1,fi),gold/Math.Max(1,gi)));
            Fact(c,"ResourceFit",1-Math.Abs(food/(double)Math.Max(1,food+gold)-fi/Math.Max(1,fi+gi)));
            Fact(c,"Affordable",a.Economy.Food>=food && a.Economy.Gold>=gold?1:0);
        }
        private static void GoalCost(CrownBattleState s,out int food,out int gold)
        {
            var p=s.Armies[s.CurrentPlayer].Ai.AiPlan;food=gold=0;
            if(!p.HasGoal)return;
            var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);if(home==null)return;
            if(p.Technology!=null)
            {if(s.Armies[s.CurrentPlayer].Progression.Research.TechnologyId==p.Technology)return;var t=DataApi.GetData<CrownTechnologyCsvData>(p.Technology);food=t.Food;gold=t.Gold;}
            else if(home.Order!=CrownOrderKind.Upgrade && home.Tier<p.GoalTier)
            {var r=DataApi.GetData<CrownRulesData>();food=r.UpgradeFood[home.Tier-1];gold=r.UpgradeGold[home.Tier-1];}
        }
        internal static void ReserveDevelopment(CrownBattleState s)
        {
            var a=s.Armies[s.CurrentPlayer];if(a.Info.Control!=CrownPlayerControl.RoleAi)return;
            var p=a.Ai.AiPlan;var role=CrownSetupRules.Role(a.Info.RoleId);var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            long previousFood=p.ReserveFood,previousGold=p.ReserveGold;
            bool unfinished=role!=null && home!=null && home.Tier<role.MaxBaseTier;
            if(role!=null && home!=null && !unfinished)foreach(string id in role.ResearchOrder)
            {
                var technology=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(technology!=null && !technology.Placeholder && technology.Faction==a.Info.Faction && technology.Tier<=role.MaxBaseTier && !CrownTechnologyRules.Completed(a,id))
                {unfinished=true;break;}
            }
            p.ReserveFood=Math.Min(Math.Max(0,a.Economy.Food),Math.Max(0,p.ReserveFood));
            p.ReserveGold=Math.Min(Math.Max(0,a.Economy.Gold),Math.Max(0,p.ReserveGold));
            if(!unfinished){p.ReserveFood=p.ReserveGold=0;p.BudgetTurn=a.Info.OwnTurn;}
            else if(p.BudgetTurn!=a.Info.OwnTurn)
            {
                p.ReserveFood+=Math.Min(role.TechnologyFundFoodPerTurn,Math.Max(0,(long)a.Economy.Food-p.ReserveFood));
                p.ReserveGold+=Math.Min(role.TechnologyFundGoldPerTurn,Math.Max(0,(long)a.Economy.Gold-p.ReserveGold));
                p.BudgetTurn=a.Info.OwnTurn;
            }
            p.SavedFood=p.ReserveFood-previousFood;p.SavedGold=p.ReserveGold-previousGold;
        }
        internal static void PaidDevelopment(CrownBattleState s,int player,int food,int gold)
        {
            var a=s.Armies[player];if(a.Info.Control!=CrownPlayerControl.RoleAi)return;
            var p=a.Ai.AiPlan;
            p.SavedFood=-Math.Min(p.ReserveFood,food);p.SavedGold=-Math.Min(p.ReserveGold,gold);
            p.ReserveFood=Math.Max(0,p.ReserveFood-food);p.ReserveGold=Math.Max(0,p.ReserveGold-gold);
        }
        internal static void RecruitResources(CrownBattleState s,int player,out long food,out long gold)
        {
            var a=s.Armies[player];bool ai=a.Info.Control==CrownPlayerControl.RoleAi;
            food=Math.Max(0,(long)a.Economy.Food-(ai?a.Ai.AiPlan.ReserveFood:0));
            gold=Math.Max(0,(long)a.Economy.Gold-(ai?a.Ai.AiPlan.ReserveGold:0));
        }
        private static CrownAction? PayDevelopment(TaskContextCrownAi c)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var p=a.Ai.AiPlan;var home=CrownTechnologyRules.Headquarters(s,s.CurrentPlayer);
            if(!p.HasGoal || p.Emergency || home==null)return null;
            if(p.Technology==null && (home.Order!=CrownOrderKind.None || home.RecruitmentUsedThisTurn))return null;
            GoalCost(s,out int food,out int gold);
            if(a.Economy.Food<food || a.Economy.Gold<gold)return null;
            if(p.Technology!=null && CrownTechnologyRules.Problems(s,s.CurrentPlayer,DataApi.GetData<CrownTechnologyCsvData>(p.Technology)).Count>0)return null;
            if(c.Enemies.Exists(e=>e.Hp>0 && e.Footprint.Intersects(CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==home.Id))))return null;
            var action=Action(s,p.Technology==null?CrownActionKind.Upgrade:CrownActionKind.Research);action.Building=home.Id;action.TechnologyId=p.Technology;return action;
        }

        private static void CollectPoints(TaskContextCrownAi c,CrownAiRoleData role,List<Point> points)
        {
            foreach(var b in CrownBoardRules.Map(c.State).Buildings)
            {var point=ObjectPool<Point>.Alloc();point.Building=b;RefreshPoint(c,role,point);points.Add(point);}
        }
        private static void RefreshPoint(TaskContextCrownAi c,CrownAiRoleData role,Point point)
        {
            var s=c.State;var map=CrownBoardRules.Map(s);var b=point.Building;int owner=s.Intel[s.CurrentPlayer].BuildingOwners[map.Buildings.IndexOf(b)];
            point.FriendlyOwned=CrownTeamRules.SameTeam(s,owner,s.CurrentPlayer);point.Friendly=point.LocalFriendly=point.Enemy=point.Melee=point.Ranged=point.Flying=point.Cavalry=point.AssignedPower=point.NeutralGuardPower=0;point.Count=point.HalberdCount=point.PriestCount=point.MeleeCount=point.HammerCount=point.BallistaCount=point.AssignedCount=0;
            point.Neutral=owner==-1;point.EnemyVillage=owner>=0 && !b.Headquarters && CrownTeamRules.IsEnemy(s,owner,s.CurrentPlayer);
            foreach(var u in c.TeamSupport)
            {
                if(u.Hp<=0 || Gap(CrownBoardRules.Footprint(u),b)>5 && u.Strategy.TargetBuilding!=b.Id)continue;
                double power=Power(s,u);point.Friendly+=power;point.Count++;Tags(CrownBoardRules.UnitData(u),power);
                if(u.Strategy.TargetBuilding==b.Id){point.AssignedPower+=power;point.AssignedCount++;}
                if(Gap(CrownBoardRules.Footprint(u),b)<=5)point.LocalFriendly+=power;
            }
            foreach(var e in c.Enemies)if(e.Hp>0 && Gap(e.Footprint,b)<=5)
            {
                point.Enemy+=e.CombatPower;
                if(e.Owner==-1 && e.Footprint.Intersects(b))point.NeutralGuardPower+=e.CombatPower;
                if((e.Tags&(ECrownUnitTag.LandCavalry|ECrownUnitTag.FlyingCavalry|ECrownUnitTag.Cavalry))!=0)point.Cavalry+=e.CombatPower;
            }
            point.Defend=point.FriendlyOwned && !AbsoluteAdvantage(point.LocalFriendly,point.Enemy,role.DefenseVictoryRatio);
            point.Guard=point.FriendlyOwned && !point.Defend;
            foreach(var producer in s.Buildings)if(producer.Owner==s.CurrentPlayer && producer.Order==CrownOrderKind.Recruit && producer.AiObjective==b.Id)
            {
                var d=CrownAttributeRules.ForPlayer(s,producer.Owner,producer.UnitId);int count=CrownEconomyRules.PendingUnits(producer);
                double power=CrownCombatPowerRules.Evaluate(d,d.Hp,d.Shield,d.Armor)*.5*count;point.Friendly+=power;point.Count+=count;Tags(d,power,count);
                point.AssignedPower+=power;point.AssignedCount+=count;
            }
            var income=CrownEconomyRules.KnownBuildingIncome(s,s.CurrentPlayer,b);
            point.Value=(double)income.Food+income.Gold*2d;point.Weight=b.Headquarters?role.HeadquartersWeight:point.Value+Math.Sqrt(b.Members.Count+1)*5;
            point.FrontDistance=map.Width+map.Height;
            foreach(var other in map.Buildings)
            {
                int known=s.Intel[s.CurrentPlayer].BuildingOwners[map.Buildings.IndexOf(other)];
                if(!CrownTeamRules.SameTeam(s,known,s.CurrentPlayer))point.FrontDistance=Math.Min(point.FrontDistance,Gap(b,other));
            }
            Fact(c,"Cells",b.Members.Count+1);Fact(c,"Value",point.Value);Fact(c,"FrontDistance",point.FrontDistance);
            point.Capacity=Math.Max(1,(int)Math.Ceiling(CrownAiScoring.Evaluate(c,role.GarrisonCapacityTask,"capacity",b.Id)));
            void Tags(ICrownUnitStats d,double power,int count=1)
            {
                bool flying=(d.Tags&ECrownUnitTag.Flying)!=0;
                if(flying)point.Flying+=power;else if(d.MaxRange>1)point.Ranged+=power;else point.Melee+=power;
                if(!flying && d.MaxRange<=1 && !d.Healer)point.MeleeCount+=count;
                if(d.Id=="Republic_Halberdier")point.HalberdCount+=count;
                if(d.Id=="Shared_Priest")point.PriestCount+=count;
                if(d.Id=="Republic_WarhammerInfantry")point.HammerCount+=count;
                if(d.Id=="Republic_Ballista")point.BallistaCount+=count;
            }
        }
        private static void PointFacts(TaskContextCrownAi c,Point p)
        {
            Fact(c,"Defend",p.Defend?1:0);Fact(c,"FriendlyOwned",p.FriendlyOwned?1:0);
            Fact(c,"Neutral",p.Neutral?1:0);Fact(c,"EnemyVillage",p.EnemyVillage?1:0);Fact(c,"HalberdCount",p.HalberdCount);
            Fact(c,"PriestCount",p.PriestCount);Fact(c,"MeleeCount",p.MeleeCount);
            Fact(c,"HammerCount",p.HammerCount);Fact(c,"BallistaCount",p.BallistaCount);
            Fact(c,"MeleeCountShare",p.MeleeCount/(double)Math.Max(1,p.Count));
            Fact(c,"AssignedCount",p.AssignedCount);Fact(c,"AssignedPower",p.AssignedPower);Fact(c,"NeutralGuardPower",p.NeutralGuardPower);
            Fact(c,"AssignedGuardRatio",p.AssignedPower/Math.Max(1,p.NeutralGuardPower));
            Fact(c,"Guard",p.Guard?1:0);Fact(c,"Distance",p.Distance);Fact(c,"Value",p.Value);Fact(c,"Cells",p.Building.Members.Count+1);
            Fact(c,"FrontDistance",p.FrontDistance);Fact(c,"GarrisonCount",p.Count);Fact(c,"GarrisonCapacity",p.Capacity);
            Fact(c,"Full",p.Guard && p.Count>=p.Capacity?1:0);Fact(c,"FriendlyPower",p.Friendly);Fact(c,"EnemyPower",p.Enemy);
            double ratio=p.Enemy>0?p.Friendly/p.Enemy:p.Friendly>0?100:1;
            Fact(c,"Balanced",ratio>=.75 && ratio<=1.33?1:0);Fact(c,"Disadvantage",ratio<.75?1:0);Fact(c,"Advantage",ratio>1.33?1:0);
            Fact(c,"MeleeShare",p.Melee/Math.Max(1,p.Friendly));Fact(c,"RangedShare",p.Ranged/Math.Max(1,p.Friendly));Fact(c,"FlyingShare",p.Flying/Math.Max(1,p.Friendly));
            Fact(c,"EnemyCavalryShare",p.Cavalry/Math.Max(1,p.Enemy));
        }
        private static int[] Field(CrownBattleState s,CrownBuildingDefinition target)
        {
            var goals=SimplePool<List<CrownCell>>.Alloc();goals.Clear();goals.Add(target.Anchor);goals.AddRange(target.Members);
            try{return CrownAiPlanner.Distances(s,goals);}finally{goals.Clear();goals.CollectToPool();}
        }
        private static Point SelectPoint(TaskContextCrownAi c,CrownAiRoleData role,List<Point> points)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var eligible=SimplePool<List<Point>>.Alloc();eligible.Clear();
            var ids=SimplePool<List<string>>.Alloc();ids.Clear();var scores=SimplePool<List<double>>.Alloc();scores.Clear();
            try
            {
                int nearest=int.MaxValue;
                foreach(var point in points)
                {
                    point.Distance=CrownNavigationCache.For(s).NearestBuildingDistance(s,CrownBoardRules.Map(s).Buildings.IndexOf(point.Building),s.CurrentPlayer);
                    if(point.Distance==int.MaxValue)continue;
                    eligible.Add(point);
                    if(point.Neutral || CrownTeamRules.IsEnemy(s,s.Intel[s.CurrentPlayer].BuildingOwners[CrownBoardRules.Map(s).Buildings.IndexOf(point.Building)],s.CurrentPlayer))nearest=Math.Min(nearest,point.Distance);
                }
                foreach(var point in eligible)
                {
                    bool contested=point.Neutral || CrownTeamRules.IsEnemy(s,s.Intel[s.CurrentPlayer].BuildingOwners[CrownBoardRules.Map(s).Buildings.IndexOf(point.Building)],s.CurrentPlayer);
                    Fact(c,"NearestContested",contested && point.Distance==nearest?1:0);
                    PointFacts(c,point);double score=CrownAiScoring.Evaluate(c,role.PointScoreTask,"point",point.Building.Id);
                    if(point.Guard && point.Count>=point.Capacity)score=-1000;
                    ids.Add(point.Building.Id);scores.Add(score);
                }
                int pick=CrownAiScoring.Choose(c,scores,ids,"point",role.PointTemperature,ref a.Ai.AiPlan.Random);
                return pick<0?null:eligible[pick];
            }
            finally{eligible.Clear();eligible.CollectToPool();ids.Clear();ids.CollectToPool();scores.Clear();scores.CollectToPool();}
        }
        private static CrownBuildingState Producer(TaskContextCrownAi c,Point point,ICrownUnitStats d)
        {
            var s=c.State;CrownBuildingState best=null;int minimum=int.MaxValue;
            foreach(var b in s.Buildings)
            {
                if(b.Owner!=s.CurrentPlayer || CrownEconomyRules.RecruitProblems(s,b,d,false).Count>0)continue;
                var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==b.Id);
                if(!CrownAiRecruitment.FullyVisible(s,new CrownUnitFootprint(def.Anchor)) || def.Members.Exists(x=>!CrownBoardRules.CellVisible(s,s.CurrentPlayer,x)))continue;
                int distance=CrownNavigationCache.For(s).BuildingDistance(CrownBoardRules.Map(s).Buildings.IndexOf(def),CrownBoardRules.Map(s).Buildings.IndexOf(point.Building));
                if(distance<minimum || distance==minimum && best!=null && string.CompareOrdinal(b.Id,best.Id)<0){minimum=distance;best=b;}
            }
            return best;
        }
        private static CrownAction? RecruitDefense(TaskContextCrownAi c,CrownAiRoleData role,List<Point> points)
        {
            var s=c.State;var a=s.Armies[s.CurrentPlayer];var p=a.Ai.AiPlan;
            if(a.Economy.Food<=p.ReserveFood && a.Economy.Gold<=p.ReserveGold)return null;
            Fact(c,"BaseTier",CrownTechnologyRules.Headquarters(s,s.CurrentPlayer)?.Tier??1);
            Point point=null;ICrownUnitStats chosen=null;
            RecruitResources(s,s.CurrentPlayer,out long availableFood,out long availableGold);
            long committed=CrownEconomyRules.SupplyUsed(s,s.CurrentPlayer)+CrownFrontOperations.MissingPopulation(s,s.CurrentPlayer);
            long capacity=CrownEconomyRules.SupplyCapacity(s,s.CurrentPlayer);
            var remaining=SimplePool<List<Point>>.Alloc();remaining.Clear();
            foreach(var pointCandidate in points)
                if(pointCandidate.Defend && pointCandidate.Enemy>0 && CrownBoardRules.Building(s,pointCandidate.Building.Id).Owner==s.CurrentPlayer)remaining.Add(pointCandidate);
            var ids=SimplePool<List<string>>.Alloc();ids.Clear();var scores=SimplePool<List<double>>.Alloc();scores.Clear();
            var candidates=SimplePool<List<string>>.Alloc();candidates.Clear();
            try
            {
                while(remaining.Count>0)
                {
                    point=SelectPoint(c,role,remaining);if(point==null)break;remaining.Remove(point);PointFacts(c,point);ids.Clear();scores.Clear();candidates.Clear();
                    for(int i=0;i<role.AllowedUnits.Length;i++)
                    {
                        var d=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,role.AllowedUnits[i]);
                        if(committed+(long)d.Supply*d.ProductionCount>capacity || availableFood<d.Food || availableGold<d.Gold || Producer(c,point,d)==null)continue;
                        ids.Add(d.Id);candidates.Add(point.Building.Id+"/"+d.Id);
                        scores.Add(CrownAiRecruitment.ScoreCandidate(c,role.Roster[i],d,availableGold,"recruit",candidates[candidates.Count-1]));
                    }
                    int pick=CrownAiScoring.Choose(c,scores,candidates,"recruit",role.RecruitTemperature,ref p.Random,minimum:double.MinValue,retention:1);
                    if(pick<0)continue;
                    chosen=CrownAttributeRules.ForPlayer(s,s.CurrentPlayer,ids[pick]);p.PendingUnit=chosen.Id;p.PendingObjective=point.Building.Id;
                    p.PendingKind=ECrownStrategicTask.Defend;p.PendingSquadId=0;p.PendingFormationPosition=null;p.PendingTurn=a.Info.OwnTurn;break;
                }
            }
            finally{remaining.Clear();remaining.CollectToPool();ids.Clear();ids.CollectToPool();scores.Clear();scores.CollectToPool();candidates.Clear();candidates.CollectToPool();}
            if(chosen==null || a.Economy.Food-p.ReserveFood<chosen.Food || a.Economy.Gold-p.ReserveGold<chosen.Gold)return null;
            var producer=Producer(c,point,chosen);if(producer==null)return null;
            var action=Action(s,CrownActionKind.Recruit);action.Building=producer.Id;action.RecruitId=chosen.Id;return action;
        }
        internal static void Paid(CrownBattleState s,CrownBuildingState building,ICrownUnitStats d)
        {
            var a=s.Armies[building.Owner];var p=a.Ai.AiPlan;
            building.AiMobilizationId=p.PendingUnit==d.Id?p.PendingSquadId:0;
            CrownFrontOperations.PaidFormation(s,building,d);p.PendingSquadId=0;
            building.AiObjective=a.Info.Control==CrownPlayerControl.RoleAi && p.PendingUnit==d.Id?p.PendingObjective:null;
            building.AiObjectiveKind=building.AiObjective==null?ECrownStrategicTask.None:p.PendingKind;
            if(building.AiObjective!=null){p.PendingUnit=p.PendingObjective=null;p.PendingTurn=-1;}
        }
        internal static void AttachProduced(CrownBattleState s,CrownBuildingState building,CrownUnitState u)
        {
            if(CrownFrontOperations.AttachProduced(s,building,u))return;
            if(building.AiMobilizationId>0 || building.AiObjective==null)return;
            var target=CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==building.AiObjective);if(target!=null)Assign(s,u,target,building.AiObjectiveKind);
        }
        private static void PrepareAssemblyMembers(TaskContextCrownAi c,List<Point> points)
        {
            var s=c.State;var role=CrownSetupRules.Role(s.Armies[s.CurrentPlayer].Info.RoleId);var policy=role.FrontPolicy;
            c.StrategyRole=role;c.StrategyHome=CrownBoardRules.Map(s).Buildings.Find(b=>b.Headquarters && CrownBoardRules.Building(s,b.Id).Owner==s.CurrentPlayer);
            c.AssemblyProtectedUnits.Clear();c.EmergencyUnitIds.Clear();
            c.GuardUnitIds.Clear();
            // Count committed local forces first, then borrow only the missing response.
            // An unrelated threat must not reserve the entire army or interrupt paid formations.
            points.Sort((a,b)=>b.Building.Headquarters.CompareTo(a.Building.Headquarters));
            foreach(var point in points)
            {
                if(!point.FriendlyOwned || point.Enemy<=0)continue;
                double covered=0;
                foreach(var unit in c.Friendly)
                    if(unit.Hp>0 && Gap(CrownBoardRules.Footprint(unit),point.Building)<=5 &&
                        (CrownAiSquads.Find(s,unit)!=null || c.AssemblyProtectedUnits.Contains(unit.Id)))covered+=Power(s,unit);
                var field=Field(s,point.Building);
                while(covered<point.Enemy*role.DefenseVictoryRatio)
                {
                    CrownUnitState best=null;int minimum=int.MaxValue;var map=CrownBoardRules.Map(s);
                    foreach(var unit in c.Friendly)
                    {
                        if(unit.Hp<=0 || CrownAiSquads.Find(s,unit)!=null || c.AssemblyProtectedUnits.Contains(unit.Id))continue;
                        int distance=field[unit.Cell.Y*map.Width+unit.Cell.X];
                        if(distance>policy.DefenseResponseG*c.GetBlackBoardDoubleValue("Front.Fact.InfantryPlainG"))continue;
                        if(distance<minimum || distance==minimum && (best==null || unit.Id<best.Id)){minimum=distance;best=unit;}
                    }
                    if(best==null)break;
                    c.AssemblyProtectedUnits.Add(best.Id);c.EmergencyUnitIds.Add(best.Id);covered+=Power(s,best);
                    if(best.Strategy.Kind!=ECrownStrategicTask.Defend || best.Strategy.TargetBuilding!=point.Building.Id)Assign(s,best,point.Building,ECrownStrategicTask.Defend);
                }
            }
            foreach(var unit in c.Friendly)
            {
                if(unit.Hp<=0 || CrownAiSquads.Find(s,unit)!=null || c.EmergencyUnitIds.Contains(unit.Id))continue;
                if(unit.Strategy.Kind==ECrownStrategicTask.Defend || unit.Strategy.Kind==ECrownStrategicTask.Guard || unit.Strategy.Kind==ECrownStrategicTask.Reinforce)unit.Strategy.Clear();
            }
        }
        private static void AssignReserve(TaskContextCrownAi c,CrownAiRoleData role,List<Point> points)
        {
            var s=c.State;
            CrownUnitState scout=null;CrownBuildingDefinition destination=null;int bestTurns=int.MaxValue,bestCost=int.MaxValue;
            foreach(var u in c.Friendly)
            {
                if(u.Hp<=0 || CrownAiSquads.Find(s,u)!=null || c.AssemblyProtectedUnits.Contains(u.Id))continue;
                foreach(var front in s.Armies[s.CurrentPlayer].Ai.AiCampaign.ObservedFronts)
                {
                    // Probe unknown ownership and stale neutral memories. Known hostile objectives
                    // already have an attack-planning entry and do not consume the boundary scout.
                    if(!front.Unknown && !front.Neutral)continue;
                    var target=CrownFrontOperations.Building(s,front.Target);
                    bool visible=CrownBoardRules.CellVisible(s,s.CurrentPlayer,target.Anchor);
                    foreach(var cell in target.Members)visible&=CrownBoardRules.CellVisible(s,s.CurrentPlayer,cell);
                    if(visible)continue;
                    int index=CrownBoardRules.Map(s).Buildings.IndexOf(target);
                    var data=CrownBoardRules.UnitData(u);
                    int distance=CrownNavigationCache.For(s).BuildingField(index)[u.Cell.Y*CrownBoardRules.Map(s).Width+u.Cell.X];if(distance==int.MaxValue)continue;
                    int turns=(int)(((long)distance+Math.Max(1,data.Move)-1)/Math.Max(1,data.Move))+(u.Acted || u.Moved?1:0);
                    if(scout==null || turns<bestTurns || turns==bestTurns && (distance<bestCost || distance==bestCost &&
                        (u.Id<scout.Id || u.Id==scout.Id && string.CompareOrdinal(target.Id,destination.Id)<0)))
                    {scout=u;destination=target;bestTurns=turns;bestCost=distance;}
                }
            }
            foreach(var u in c.Friendly)
            {
                if(u.Hp<=0 || CrownAiSquads.Find(s,u)!=null || c.AssemblyProtectedUnits.Contains(u.Id))continue;
                if(u==scout)
                {
                    if(u.Strategy.Kind!=ECrownStrategicTask.Scout || u.Strategy.TargetBuilding!=destination.Id || u.Strategy.Waypoints.Count>0)
                        Assign(s,u,destination,ECrownStrategicTask.Scout);
                }
                else if(u.Strategy.OperationId!=0 || u.Strategy.Kind==ECrownStrategicTask.Defend || u.Strategy.Kind==ECrownStrategicTask.Scout ||
                    u.Strategy.Kind==ECrownStrategicTask.Guard || u.Strategy.Kind==ECrownStrategicTask.Reinforce)u.Strategy.Clear();
            }
        }
        internal static bool AbsoluteAdvantage(double friendly,double enemy,double ratio)=>enemy<=0 || friendly>=enemy*ratio;
        private static void Assign(CrownBattleState s,CrownUnitState u,CrownBuildingDefinition target,ECrownStrategicTask kind)
        {
            var t=u.Strategy;t.Clear();t.Owner=u.Owner;t.TargetBuilding=target.Id;t.Destination=target.Anchor;
            t.Kind=kind;
            t.Stance=ECrownBattleStance.Hurry;t.Priority=t.Kind==ECrownStrategicTask.Guard?50:60;t.Radius=0;
            t.AssignedTurn=t.LastProgressTurn=s.Armies[u.Owner].Info.OwnTurn;
            if(kind==ECrownStrategicTask.Scout)return;
            var field=Field(s,target);var map=CrownBoardRules.Map(s);var cell=u.Cell;
            for(int step=0;step<map.Width*map.Height;step++)
            {
                int current=field[cell.Y*map.Width+cell.X];if(current==0 || current==int.MaxValue)break;
                CrownCell next=cell;int best=current;
                for(int i=0;i<4;i++){var n=CrownBoardRules.Neighbor(cell,i);if(map.InBounds(n) && field[n.Y*map.Width+n.X]<best){best=field[n.Y*map.Width+n.X];next=n;}}
                if(next.Equals(cell))break;cell=next;
                if((step+1)%Math.Max(1,CrownBoardRules.UnitData(u).Move)==0 || best==0)t.Waypoints.Add(cell);
            }
        }
    }
    [TaskComment("Plan development and reserves; choose a strategic point and recruit; otherwise issue one unit action.")]
    public sealed class TaskOnceCrownAiPlan : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute(){CrownAiFiveLayers.Plan((TaskContextCrownAi)TaskContext);return EOnceState.Succeeded;}
    }
}
