using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public partial class CrownAiSystem
    {
        private struct TacticalOption
        {
            public CrownCell Cell;
            public double Damage,TargetDamage,Counter,Kill,Range,Healing,KillProbability,Splash,LandingRisk;
            public bool Survives,InRange;
        }
        private struct TacticalTarget
        {
            public CrownUnitState Unit;
            public string Attack;
            public int AttackRank;
            public double Score;
        }
        private static void TacticalFact(TaskContextCrownAi c,string key,double value)=>c.SetBlackBoardDoubleValue("Tactics.Fact."+key,value);
        private static uint TacticalSeed(CrownBattleState s,int id,uint stage)
        {
            uint result=s.InitialSeed;
            result=unchecked((result^(uint)s.CurrentPlayer)*16777619u);
            result=unchecked((result^(uint)s.Armies[s.CurrentPlayer].Info.OwnTurn)*16777619u);
            return unchecked((result^(uint)id)*16777619u^stage);
        }
        private static void RunTacticalScore(TaskContextCrownAi c,string task)
        {
            c.SetBlackBoardDoubleValue("Tactics.Score",0);c.SetBlackBoardDoubleValue("Tactics.KeepCurrent",0);c.SetBlackBoardDoubleValue("Tactics.Scratch",0);c.SetBlackBoardDoubleValue("Tactics.Allowed",1);
            if(TaskApi.RunImmediate(task,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Tactical score tree failed: "+task);
        }
        internal static void PlanSquadTactics(TaskContextCrownAi c)
        {
            var s=c.State;int turn=s.Armies[s.CurrentPlayer].Info.OwnTurn;
            foreach(var q in s.Armies[s.CurrentPlayer].Ai.Squads)
            {
                if(q.TacticsTurn==turn)continue;
                long x=0,y=0;int count=0;
                foreach(var u in c.Friendly)if(u.Hp>0 && q.Members.Contains(u.Id)){x+=u.Cell.X;y+=u.Cell.Y;count++;}
                var center=count==0?q.Rally:new CrownCell((int)(x/count),(int)(y/count));
                q.Tactics=SelectTactics(c,q.Order,center,q.AssemblyObjective!=null?CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==q.AssemblyObjective).Anchor:q.Phase==ECrownSquadPhase.Active?q.Destination:q.Rally,q.MobilizationId,q.Phase!=ECrownSquadPhase.Active);
                q.TacticsTurn=turn;
            }
        }
        private static ECrownSquadTactics SelectTactics(TaskContextCrownAi source,ECrownSquadOrder order,CrownCell center,CrownCell goal,int id,bool assembling)
        {
            var row=CrownSetupRules.Role(source.State.Armies[source.State.CurrentPlayer].Info.RoleId).Tactics.Order(order);var c=TaskApi.CreateContext<TaskContextCrownAi>();
            var scores=SimplePool<List<double>>.Alloc();scores.Clear();
            try
            {
                c.Initialize(source.State);c.ApplyBlackBoardInjection(row.Blackboard);
                double friendly=0,enemy=0,ex=0,ey=0;
                foreach(var u in source.TeamSupport)if(u.Hp>0 && CrownBoardRules.Footprint(u).DistanceTo(center)<=6)
                    friendly+=CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(u),u.Hp,u.Shield,CrownCombatRules.Armor(source.State,u));
                foreach(var e in source.Enemies)if(e.Hp>0 && e.Footprint.DistanceTo(center)<=6)
                {enemy+=e.CombatPower;ex+=(e.Footprint.Anchor.X-center.X)*e.CombatPower;ey+=(e.Footprint.Anchor.Y-center.Y)*e.CombatPower;}
                double gx=goal.X-center.X,gy=goal.Y-center.Y,denominator=Math.Sqrt((ex*ex+ey*ey)*(gx*gx+gy*gy));
                TacticalFact(c,"FriendlyPower",friendly);TacticalFact(c,"EnemyPower",enemy);TacticalFact(c,"PowerRatio",enemy>0?friendly/enemy:0);
                TacticalFact(c,"GoalDistance",center.Distance(goal));TacticalFact(c,"Opposition",denominator>0?-(gx*ex+gy*ey)/denominator:0);
                TacticalFact(c,"Command",(int)order);TacticalFact(c,"Assembling",assembling?1:0);
                c.SetBlackBoardDoubleValue("Tactics.Score.Engage",0);c.SetBlackBoardDoubleValue("Tactics.Score.Avoid",0);c.SetBlackBoardDoubleValue("Tactics.Score.PassiveAvoid",0);
                RunTacticalScore(c,row.ScoreTask);
                foreach(string key in new[]{"Engage","Avoid","PassiveAvoid"})scores.Add(c.GetBlackBoardDoubleValue("Tactics.Score."+key));
                uint random=TacticalSeed(source.State,id,0x51u);
                return (ECrownSquadTactics)Softmax(scores,c.GetBlackBoardDoubleValue("Tactics.Config.Temperature"),double.MinValue,ref random);
            }
            finally{scores.Clear();scores.CollectToPool();c.CollectToPool();}
        }
        // Let area attacks and volleys soften a formation before moving melee units into it.
        private static void OrderFieldUnits(TaskContextCrownAi c,List<CrownUnitState> units)
        {
            var priority=SimplePool<Dictionary<int,int>>.Alloc();priority.Clear();
            try
            {
                foreach(var u in units)
                {
                    if(u.Hp<=0 || u.Acted)continue;
                    var data=CrownBoardRules.UnitData(u);
                    int range=data.MaxRange;
                    var body=CrownBoardRules.Footprint(u);
                    int gap=int.MaxValue;
                    foreach(var enemy in c.Enemies)if(enemy.Hp>0)gap=Math.Min(gap,body.DistanceTo(enemy.Footprint));
                    int move=u.Moved?0:CrownBoardRules.MovementRemaining(u);
                    int rank=data.Armor+Math.Min(10,u.Hp/5);
                    if(data.AttackIds.Length==0 || (data.Tags&ECrownUnitTag.Mage)!=0)rank+=100;
                    // Use fatigue potions before allied attacks and give thrown allies a chance to follow up.
                    if(u.UnitId=="Werewolf_MarketVendor" && gap<=5 &&
                        (data.VisualId is "Werewolf_MarketVendor_Wolf" or "Werewolf_MarketVendor_Stall"))rank+=850;
                    if(data.VisualId=="Werewolf_Trebuchet_Assembled" && gap<=7)rank+=670;
                    // Give a smith a chance to equip an uncommitted sergeant before it moves away.
                    if(u.UnitId=="Werewolf_Blacksmith")
                    {
                        var forge=DataApi.GetData<CrownSkillCsvData>("werewolf-fine-weapons");
                        if(CrownSkillRules.MatchesModel(u,forge) && u.Sp>=CrownSkillRules.Cost(u,forge))
                            foreach(var ally in c.Friendly)
                                if(!ally.Acted && ally.Hp>0 && ally.UnitId.EndsWith("Sergeant",StringComparison.Ordinal) &&
                                    !ally.AttributeSources.Exists(x=>x.Id=="weapon:werewolf-fine-weapons") &&
                                    body.DistanceTo(CrownBoardRules.Footprint(ally))<=forge.CastCellBlackboard.GetLong("Range"))
                                {rank+=650;break;}
                    }
                    if(gap<=move+range)
                    {
                        if(u.Skills.Exists(skill=>skill.Id=="northern-frost-breath") && u.Sp>=CrownSkillRules.Cost(u,DataApi.GetData<CrownSkillCsvData>("northern-frost-breath")))rank+=450;
                        // Use temporary weapon forms before other melee units occupy the flanking cells.
                        if(CrownSkillRules.SergeantSplash(u)!=null)rank+=240;
                        // Displace enemies before allies spend their attacks.
                        if(u.Skills.Exists(skill=>skill.Id=="northern-horn-toss") && u.Sp>=CrownSkillRules.Cost(u,DataApi.GetData<CrownSkillCsvData>("northern-horn-toss")))rank+=380;
                        rank+=150;
                        int best=0,choices=0;
                        foreach(var enemy in c.Enemies)
                        {
                            if(enemy.Hp<=0)continue;
                            int distance=body.DistanceTo(enemy.Footprint);
                            if(distance>move+range)continue;
                            choices++;
                            int margin=Math.Max(1,data.Attack-enemy.EffectiveArmor)*data.Strikes-enemy.Hp-enemy.Shield;
                            // Take a clean finish with a limited attacker before spending a flexible one.
                            int finish=margin>=0?200-Math.Min(80,margin):Math.Max(0,60+margin);
                            if(range>enemy.MaxRange || range<enemy.MinRange)finish+=65;
                            best=Math.Max(best,finish);
                        }
                        rank+=best-12*Math.Min(5,choices);
                    }
                    // Let less mobile allies soften targets first, but take a probable
                    // refresh before another unit spends its attack on that target.
                    if(u.Skills.Exists(skill=>skill.Id=="empire-hunt"))
                    {
                        var hunt=DataApi.GetData<CrownSkillCsvData>("empire-hunt");
                        if(u.Sp>=CrownSkillRules.Cost(u,hunt))
                        {
                            double reach=move+hunt.CastCellBlackboard.GetLong("Range");
                            bool finishable=false;
                            foreach(var enemy in c.Enemies)
                                if(enemy.Hp>0 && body.DistanceTo(enemy.Footprint)<=reach &&
                                    enemy.Hp+enemy.Shield<=Math.Max(1,data.Attack-enemy.EffectiveArmor))
                                {finishable=true;break;}
                            rank+=finishable?420:-120;
                        }
                    }
                    // Let the recipient take its final position before a priest starts channeling.
                    if(u.UnitId=="Northern_OrthodoxPriest" && !u.Moved)rank-=300;
                    if(u.UnitId=="Goblin_Bat")
                    {
                        bool ambush=false;
                        foreach(var enemy in c.Enemies)
                            if(enemy.Hp>0 && enemy.Hp*2<enemy.MaxHp && body.DistanceTo(enemy.Footprint)<=move+range)
                            {ambush=true;break;}
                        // Let volleys wound the front line, then attack before allies block the landing.
                        rank+=ambush?290:-90;
                    }
                    if(gap<=range)rank+=30;
                    if(range>1)rank+=20;
                    if(u.Moved)rank+=650;
                    if(c.State.PointScenario.RefreshedHunters?.Contains(u.Id)==true)rank+=1500;
                    priority[u.Id]=rank;
                }
                units.Sort((a,b)=>{
                    priority.TryGetValue(a.Id,out int x);priority.TryGetValue(b.Id,out int y);
                    return x==y?a.Id.CompareTo(b.Id):y.CompareTo(x);
                });
            }
            finally{priority.Clear();priority.CollectToPool();}
        }

        internal static void BuildUnitActions(TaskContextCrownAi c,Action<CrownAction,float> trace=null)
        {
            if(c.CandidatesReady)return;
            var s=c.State;var units=SimplePool<List<CrownUnitState>>.Alloc();units.Clear();units.AddRange(c.Friendly);units.Sort((a,b)=>a.Id.CompareTo(b.Id));
            CrownAction best=new CrownAction{Kind=CrownActionKind.EndTurn,Player=s.CurrentPlayer,Revision=s.Revision};
            CrownAction? idleFallback=null;
            try
            {
                bool expansion=s.PointScenario?.IsExpansion==true;
                bool coordinated=expansion && units.Exists(unit=>s.PointScenario.TacticsFor(unit.Owner).Unit(unit.UnitId)?.CoordinateAttacks==true);
                if(coordinated)OrderFieldUnits(c,units);
                foreach(var u in units)
                {
                    if(u.Hp<=0 || u.Acted)continue;
                    if(coordinated && (CrownChannelRules.BlocksActions(u) || CrownSummonRules.ActionBlocked(u)))continue;
                    if(expansion && DataApi.GetData<CrownUnitCsvData>(u.UnitId).IsSummon)continue;
                    if(c.Scheduling!=null && (c.Scheduling.UnitQueued(u.Id) || c.Scheduling.AiDeferredUnits.Contains(u.Id)))continue;
                    var uc=TaskApi.CreateContext<TaskContextCrownUnit>();uc.Planner=c;uc.Unit=u;
                    try
                    {
                        CrownAiUnitBehavior.Choose(uc);if(uc.SelectedIndex<0)continue;
                        var next=uc.Candidates[uc.SelectedIndex];trace?.Invoke(next.Action,next.Score);
                        bool idle=next.Action.Kind==CrownActionKind.Wait && (next.Action.Path==null || next.Action.Path.Count==0);
                        if(c.Scheduling!=null)
                        {
                            bool pending=CrownActionScheduling.HasPendingActions(c.Scheduling);
                            // Discard the decision, not the unit's action. Do not reroll
                            // this unit into a march/wait while the current wave settles.
                            if(!CrownActionScheduling.CanStart(c.Scheduling,next.Action) || pending && idle)
                            {
                                if(pending)c.Scheduling.AiDeferredUnits.Add(u.Id);
                                continue;
                            }
                        }
                        // A stationary Wait consumes the unit's remaining action. Keep
                        // it only as a fallback until every other unit was considered.
                        if(idle){idleFallback??=next.Action;continue;}
                        if(best.Kind==CrownActionKind.EndTurn)best=next.Action;
                        if(trace==null)break;
                    }
                    finally{uc.CollectToPool();}
                }
                c.Candidate=best.Kind==CrownActionKind.EndTurn && idleFallback.HasValue?idleFallback.Value:best;c.CandidatesReady=true;
            }
            finally{units.Clear();units.CollectToPool();}
        }
        internal static CrownUnitActionCandidate PlanUnitTactics(TaskContextCrownAi source,CrownUnitState u)
        {
            var s=source.State;var data=CrownBoardRules.UnitData(u);
            var tacticsDocument=s.PointScenario?.TacticsFor(u.Owner) ?? CrownSetupRules.Role(s.Armies[u.Owner].Info.RoleId).Tactics;
            var row=tacticsDocument.Unit(u.UnitId);
            if(row==null)throw new InvalidOperationException("Missing unit tactics row: "+u.UnitId);
            // Keep landing lanes open around a large aerial attacker instead of forming a tight screen.
            bool openFormation=row.CoordinateAttacks && source.Friendly.Exists(ally=>ally.Hp>0 &&
                CrownBoardRules.Footprint(ally).IsMultiCell && (CrownBoardRules.UnitData(ally).Tags&ECrownUnitTag.Flying)!=0);
            bool wyvern=row.CoordinateAttacks && u.UnitId=="Empire_WyvernKnight";
            bool followHunt=wyvern && s.PointScenario?.RefreshedHunters?.Contains(u.Id)==true;
            var squad=CrownAiSquads.Find(s,u);var duty=u.Strategy;
            // Leave space for a friendly area caster to line up its breath before committing.
            var front=openFormation && !u.Moved && !source.Friendly.Exists(ally=>ally.Hp>0 &&
                ally.Skills.Exists(skill=>skill.Id=="northern-frost-breath"))?FindFront(source,u):null;
            var order=squad?.Order??(duty.Kind==ECrownStrategicTask.Retreat?ECrownSquadOrder.Retreat:duty.Kind==ECrownStrategicTask.Guard?ECrownSquadOrder.Guard:ECrownSquadOrder.Advance);
            var tactics=squad!=null?squad.Tactics:order==ECrownSquadOrder.Retreat?ECrownSquadTactics.PassiveAvoid:ECrownSquadTactics.Engage;
            var c=TaskApi.CreateContext<TaskContextCrownAi>();
            var cells=SimplePool<List<CrownCell>>.Alloc();cells.Clear();var options=SimplePool<List<TacticalOption>>.Alloc();options.Clear();
            var targets=SimplePool<List<TacticalTarget>>.Alloc();targets.Clear();var scores=SimplePool<List<double>>.Alloc();scores.Clear();
            var optionIds=SimplePool<List<string>>.Alloc();optionIds.Clear();
            var approachDistances=SimplePool<Dictionary<CrownCell,int>>.Alloc();approachDistances.Clear();
            var actionPaths=SimplePool<Dictionary<CrownCell,List<CrownCell>>>.Alloc();actionPaths.Clear();
            var marchPaths=SimplePool<Dictionary<CrownCell,List<CrownCell>>>.Alloc();marchPaths.Clear();
            var validOptions=SimplePool<Dictionary<(string attack,int target,CrownCell cell),TacticalOption>>.Alloc();
            var testedTargets=SimplePool<HashSet<(string attack,int target)>>.Alloc();
            Dictionary<int,HashSet<CrownCell>> threats=null;
            validOptions.Clear();testedTargets.Clear();
            var attackIds=SimplePool<List<string>>.Alloc();attackIds.Clear();var candidates=SimplePool<List<CrownUnitState>>.Alloc();candidates.Clear();
            try
            {
                c.Initialize(s);c.ApplyBlackBoardInjection(row.Blackboard);
                // A completed move commits this turn's destination. Follow-up attacks use the current cell only.
                var reachable=CrownBoardRules.Reachable(s,u,out var parents,movementBudget:u.Moved?0:(int?)null);
                foreach(var cell in reachable.Keys)if(CrownBoardRules.Occupant(s,u,cell)==null)cells.Add(cell);
                cells.Sort((a,b)=>a.Y==b.Y?a.X.CompareTo(b.X):a.Y.CompareTo(b.Y));
                if(duty.Kind!=ECrownStrategicTask.None)CrownFrontOperations.MarchPositions(s,u,cells,approachDistances,actionPaths,marchPaths);
                else foreach(var cell in cells){var path=CrownBoardRules.Path(s,u,cell);if(path!=null && CrownBoardRules.ValidatePath(s,u,path,cell)==null){actionPaths[cell]=path;marchPaths[cell]=path;}}
                cells.RemoveAll(cell=>!actionPaths.ContainsKey(cell));
                // The target pass tests every action cell. Store only successes; a missing cell for a tested target is a known failure.
                bool TryPlannedOption(CrownUnitState target,CrownAttackProfile attack,CrownCell cell,out TacticalOption option)
                {
                    var id=attack.Definition.Id;
                    if(validOptions.TryGetValue((id,target.Id,cell),out option))return true;
                    if(testedTargets.Contains((id,target.Id)))return false;
                    return TryTacticalOption(source,u,target,attack,cell,actionPaths[cell],out option);
                }
                var map=CrownBoardRules.Map(s);var distances=duty.Kind==ECrownStrategicTask.None?null:CrownAiStrategy.DistanceField(s,u);
                var objective=map.Buildings.Find(b=>b.Id==duty.TargetBuilding);var originFootprint=CrownBoardRules.Footprint(u);
                bool captureDuty=duty.Kind==ECrownStrategicTask.Capture && objective!=null &&
                    CrownBoardRules.Building(s,objective.Id).Owner==-1;
                bool holdingCapture=captureDuty && originFootprint.Intersects(objective);
                int objectiveDistance=duty.Kind==ECrownStrategicTask.None?int.MaxValue:originFootprint.DistanceTo(duty.Destination);
                if(objective!=null)
                {
                    objectiveDistance=originFootprint.DistanceTo(objective.Anchor);
                    foreach(var member in objective.Members)objectiveDistance=Math.Min(objectiveDistance,originFootprint.DistanceTo(member));
                }
                TacticalFact(c,"NearObjective",objectiveDistance<=5?1:0);
                // A form change can replace the entire weapon list.
                var primaryId=data.AttackIds.Length==0?null:row.PrimaryAttackId;
                if(row.CoordinateAttacks && data.AttackIds.Length>0 && Array.IndexOf(data.AttackIds,primaryId)<0)
                    primaryId=data.AttackIds[0];
                var primary=primaryId==null?CrownSkillRules.InnateOffense(data):new CrownAttackProfile(data,primaryId);
                TacticalFact(c,"ActorMelee",primary.HasValue && (primary.Value.Definition.Tags&ECrownAttackTag.Melee)!=0?1:0);
                TacticalFact(c,"Reloading",CrownBuffRules.CannotAttack(s,u)?1:0);
                int Goal(CrownCell cell)=>distances==null?cell.Distance(u.Cell):Math.Min(map.Width*map.Height,distances[cell.Y*map.Width+cell.X]);
                TacticalFact(c,"PrimaryRanged",primary?.MaxRange>1?1:0);
                int from=Goal(u.Cell),bestGoal=from;foreach(var cell in cells)bestGoal=Math.Min(bestGoal,Goal(cell));
                TacticalFact(c,"Tactics",(int)tactics);TacticalFact(c,"Duty",(int)duty.Kind);TacticalFact(c,"MemberRole",(int)u.SquadRole);
                TacticalFact(c,"Retreat",duty.Kind==ECrownStrategicTask.Retreat?1:0);TacticalFact(c,"Medical",squad!=null && CrownAiSquads.Template(squad).AvoidCombat?1:0);
                TacticalFact(c,"ActorHp",u.Hp);TacticalFact(c,"ActorPower",CrownCombatPowerRules.Evaluate(data,u.Hp,u.Shield,CrownCombatRules.Armor(s,u)));
                TacticalFact(c,"GoalDistance",from);TacticalFact(c,"Assembling",squad!=null && squad.Phase!=ECrownSquadPhase.Active?1:0);
                TacticalFact(c,"Capturing",holdingCapture || u.CaptureProgress>0?1:0);
                TacticalFact(c,"HoldingDuty",duty.Kind==ECrownStrategicTask.Guard && CrownAiStrategy.Arrived(s,u,u.Cell)?1:0);
                if(primaryId!=null)attackIds.Add(primaryId);
                foreach(string id in data.AttackIds)if(id!=primaryId)attackIds.Add(id);
                bool formingAssembly=duty.OperationId>0 && squad?.Phase==ECrownSquadPhase.Assembling;
                bool KeepsAssemblyProgress(CrownCell cell)=>CrownFrontOperations.AssemblyAreaContains(s,u,cell) || Goal(cell)<=bestGoal;
                void TargetFacts(CrownUnitState target,CrownAttackProfile attack,TacticalOption best,bool disruptAssembly,bool leavesCapture)
                {
                    TacticalFact(c,"ActorMelee",(attack.Definition.Tags&ECrownAttackTag.Melee)!=0?1:0);
                    bool healing=attack.Definition.IsHealing;string attackId=attack.Definition.Id;
                    bool assaultingSettlement=false;var targetFootprint=CrownBoardRules.Footprint(target);
                    for(int index=0;index<map.Buildings.Count;index++)
                    {
                        int owner=s.Buildings[index].Owner;
                        if((owner==-1 || CrownTeamRules.IsEnemy(s,owner,u.Owner)) && targetFootprint.Intersects(map.Buildings[index]))
                        {assaultingSettlement=true;break;}
                    }
                    TacticalFact(c,"AssaultingSettlement",!healing && assaultingSettlement?1:0);
                    TacticalFact(c,"FatalCounterPenalty",c.GetBlackBoardDoubleValue(!healing && assaultingSettlement?
                        "Tactics.Unit.SettlementFatalCounterPenalty":"Tactics.Unit.FatalCounterPenalty"));
                    var td=CrownBoardRules.UnitData(target);double targetPower=CrownCombatPowerRules.Evaluate(td,target.Hp,target.Shield,CrownCombatRules.Armor(s,target));
                    double targetValue=CrownCombatPowerRules.Evaluate(td);
                    double damageFraction=healing?0:Math.Clamp(best.TargetDamage/Math.Max(1,(double)target.Hp+target.Shield+target.TemporaryShield),0,1);
                    double nominal=((double)attack.Minimum+attack.Maximum)/2*attack.Strikes;
                    TacticalFact(c,"FreeAttack",!healing && best.Damage>0 && best.Counter<=0?1:0);
                    TacticalFact(c,"AdvantageAttack",!healing && best.Survives && best.Damage>best.Counter?1:0);
                    TacticalFact(c,"AssemblyDisruption",!healing && disruptAssembly?1:0);
                    TacticalFact(c,"TargetLeavesCaptureSite",!healing && leavesCapture?1:0);
                    TacticalFact(c,"Damage",best.Damage);TacticalFact(c,"Healing",best.Healing);TacticalFact(c,"IsHealing",healing?1:0);
                    TacticalFact(c,"TargetShieldBroken",td.Shield>0 && target.Shield<=0?1:0);
                    TacticalFact(c,"KillProbability",best.KillProbability);TacticalFact(c,"ReloadMelee",primary?.Definition.Reload==true && primary.Value.MaxRange>1 && attack.MaxRange==1?1:0);
                    TacticalFact(c,"KillMargin",best.KillProbability-c.GetBlackBoardDoubleValue("Tactics.Unit.FinishThreshold"));
                    TacticalFact(c,"Kill",best.Kill);TacticalFact(c,"CounterDamage",best.Counter);TacticalFact(c,"Survives",best.Survives?1:0);
                    TacticalFact(c,"Ranged",attack.MaxRange>1?1:0);TacticalFact(c,"Primary",attackId==primaryId?1:0);
                    TacticalFact(c,"AttackPower",nominal);TacticalFact(c,"TargetPower",targetPower);TacticalFact(c,"TargetHp",target.Hp);TacticalFact(c,"TargetArmor",CrownCombatRules.Armor(s,target));
                    TacticalFact(c,"Wounded",1-target.Hp/(double)Math.Max(1,td.Hp));
                    TacticalFact(c,"TargetValue",targetValue);TacticalFact(c,"DamageFraction",damageFraction);TacticalFact(c,"EffectivePower",targetValue*damageFraction);
                    TacticalFact(c,"CounterBonus",healing?0:CrownAttackRules.Bonus(attack,td));
                    TacticalFact(c,"DutyDeviation",Math.Max(0,Goal(target.Cell)-from));
                    int targetGoal=Goal(target.Cell);
                    if(targetGoal>=map.Width*map.Height)targetGoal=Goal(best.Cell);
                    TacticalFact(c,"TargetGoalProgress",healing || duty.Kind==ECrownStrategicTask.None || from>=map.Width*map.Height?0:Math.Clamp((from-targetGoal)/(double)Math.Max(1,data.Move),0,1));
                    foreach(var tag in CrownAttackRules.BonusTagKinds)TacticalFact(c,"TargetTag."+tag,tag!=ECrownUnitTag.None && (td.Tags&tag)!=0?1:0);
                }
                var formation=row.CoordinateAttacks && (data.Tags&ECrownUnitTag.Polearm)!=0
                    ?CrownTechnologyRules.Capability(s,u.Owner,data,"PikeFormation"):null;
                var splash=row.CoordinateAttacks?CrownSkillRules.SergeantSplash(u):null;
                string chosenAttack=null;CrownUnitState chosenTarget=null;double targetScore=0;
                foreach(string attackId in attackIds)
                {
                    var attack=new CrownAttackProfile(data,attackId);bool healing=attack.Definition.IsHealing;
                    var healSplash=row.CoordinateAttacks && healing
                        ?CrownTechnologyRules.Capability(s,u.Owner,data,"HealingSplash"):null;
                    CrownDirectionalAttack sweep=default;
                    if(splash?.Id=="mammoth-splash")
                    {
                        var payload=CrownAttackData.Create(attack);
                        try{sweep=payload.Directional;}
                        finally{payload.CollectToPool();}
                    }
                    candidates.Clear();
                    if(healing){foreach(var ally in source.TeamSupport)if(ally.Hp>0)candidates.Add(ally);}
                    else foreach(var enemy in source.Enemies)if(enemy.Hp>0){var target=s.Units.Find(a=>a.Id==enemy.Id);if(target!=null)candidates.Add(target);}
                    candidates.Sort((a,b)=>a.Id.CompareTo(b.Id));
                    foreach(var target in candidates)
                    {
                        options.Clear();
                        double leastRisk=double.MaxValue;
                        foreach(var cell in cells)
                        {
                            if(!TryTacticalOption(source,u,target,attack,cell,actionPaths[cell],out var option))continue;
                            if(healSplash is { } radiusHeal)
                            {
                                // HealCompleted shares the roll. Self-healing moves the splash center with the caster.
                                var center=CrownBoardRules.Footprint(target,target==u?cell:target.Cell);
                                int amount=(int)Math.Round((attack.Minimum+(double)attack.Maximum)*.5*radiusHeal.EffectMultiplier,
                                    MidpointRounding.AwayFromZero);
                                foreach(var ally in source.TeamSupport)
                                {
                                    if(ally==target || ally.Hp<=0 || center.DistanceTo(CrownBoardRules.Footprint(ally,ally==u?cell:ally.Cell))>radiusHeal.EffectRange)continue;
                                    option.Healing+=Math.Min(CrownBoardRules.UnitData(ally).Hp-ally.Hp,CrownHealingRules.ReceivedHealing(ally,amount));
                                }
                            }
                            if(splash?.Id=="werewolf-pierce")
                            {
                                var body=CrownBoardRules.Footprint(u,cell);
                                var primaryBody=CrownBoardRules.Footprint(target);
                                var behind=CrownSkillAreaRules.BehindPrimary(cell,primaryBody,CrownSkillAreaRules.NearestCell(body,primaryBody),false);
                                option.Splash=CrownSkillRules.SecondaryDamage(source,attack,target,behind,splash);
                                option.Damage+=option.Splash;
                            }
                            else if(sweep.Enabled && sweep.TryResolve(CrownBoardRules.Footprint(u,cell),CrownBoardRules.Footprint(target),out var area,out _,out _))
                            {
                                option.Splash=CrownSkillRules.SecondaryDamage(source,attack,target,area,splash);
                                option.Damage+=option.Splash;
                            }
                            if(row.CoordinateAttacks && !healing && !u.Moved && (data.Tags&ECrownUnitTag.Flying)!=0)
                            {
                                if(threats==null)
                                {
                                    threats=SimplePool<Dictionary<int,HashSet<CrownCell>>>.Alloc();
                                    threats.Clear();
                                    CrownAiObservation.ReadNextTurnThreats(s,source.Enemies,threats);
                                }
                                option.LandingRisk=Math.Min(800,LandingRisk(source,u,target,option,threats));
                                leastRisk=Math.Min(leastRisk,option.LandingRisk);
                            }
                            else leastRisk=0;
                            validOptions[(attackId,target.Id,cell)]=option;
                            options.Add(option);
                        }
                        testedTargets.Add((attackId,target.Id));
                        if(options.Count==0)continue;
                        TacticalOption best=options[0];foreach(var option in options)
                            if(option.Survives && !best.Survives || option.Survives==best.Survives &&
                                (option.Counter<best.Counter || option.Counter==best.Counter && option.Damage+option.Healing>best.Damage+best.Healing))best=option;
                        // Target selection precedes position selection. An attack can also lose
                        // assembly progress before the member has reached the source area.
                        bool disruptAssembly=formingAssembly;
                        if(disruptAssembly)foreach(var option in options)
                            if(KeepsAssemblyProgress(option.Cell)){disruptAssembly=false;break;}
                        bool leavesCapture=holdingCapture && !options.Exists(option=>CrownBoardRules.Footprint(u,option.Cell).Intersects(objective));
                        TargetFacts(target,attack,best,disruptAssembly,leavesCapture);
                        double value=CrownAiScoring.Evaluate(c,row.TargetTask,"target",u.Id+"/"+attackId+"/"+target.Id,"Tactics.Score");
                        if(row.CoordinateAttacks && value>-999)
                        {
                            if(!healing)
                            {
                                value+=FocusFire(source,u,target,best,openFormation)-leastRisk;
                                if(best.Survives && u.UnitId=="Goblin_Bat" && target.Hp*2<CrownBoardRules.UnitData(target).Hp)
                                    value+=100+120*best.KillProbability;
                                if(best.KillProbability<1 && u.Skills.Exists(skill=>skill.Id=="nomad-poison"))
                                {
                                    double remaining=Math.Max(0,target.Hp-best.TargetDamage+target.Shield+target.TemporaryShield);
                                    value+=10*(1-best.KillProbability)*Math.Min(remaining,CrownSkillRules.PoisonValue(u,target));
                                }
                                if(splash!=null && best.Survives)value+=best.Splash*18;
                                if(wyvern && best.Survives)
                                {
                                    var victim=CrownBoardRules.UnitData(target);
                                    if(victim.MaxRange>1)value+=160+120*best.KillProbability;
                                    if(followHunt)value+=850*best.KillProbability;
                                }
                            }
                            else if(data.Healer)
                            {
                                // Prioritize effective healing of low-health allies over chip damage.
                                double missing=1-target.Hp/(double)Math.Max(1,CrownBoardRules.UnitData(target).Hp);
                                value+=best.Healing*(9+16*missing);
                            }
                        }
                        if(value>-999){targets.Add(new TacticalTarget{Unit=target,Attack=attackId,AttackRank=attackIds.IndexOf(attackId),Score=value});}
                    }
                }
                double march=CrownAiScoring.Evaluate(c,row.MarchScoreTask,"target",u.Id+"/march","Tactics.Score");
                targets.Add(new TacticalTarget{Unit=null,Attack=null,Score=march});
                uint targetRandom=TacticalSeed(s,u.Id,0x72u);
                var operation=s.Armies[u.Owner].Ai.AiCampaign?.Operations.Find(b=>b.Id==duty.OperationId);
                bool operationAdvancing=duty.Kind!=ECrownStrategicTask.None && (operation==null || operation.Active) &&
                    !CrownFrontOperations.AssemblyAreaContains(s,u,u.Cell) && !CrownAiStrategy.Arrived(s,u,u.Cell);
                double approachDecay=c.GetBlackBoardDoubleValue("Front.Config.BStarApproachDecay");
                while(true)
                {
                    int selected=-1;
                    if(targets.Count>0)
                    {
                        scores.Clear();optionIds.Clear();
                        foreach(var target in targets){scores.Add(target.Score);optionIds.Add(u.Id+"/"+(target.Unit==null?"march":target.Attack+"/"+target.Unit.Id));}
                        selected=CrownAiScoring.Choose(c,scores,optionIds,"target",c.GetBlackBoardDoubleValue("Tactics.Unit.TargetTemperature"),ref targetRandom,retention:1);
                        if(selected<0){chosenTarget=null;chosenAttack=null;targetScore=0;}
                        if(selected>=0){chosenTarget=targets[selected].Unit;chosenAttack=targets[selected].Attack;targetScore=targets[selected].Score;}
                    }
                    else
                    {
                        chosenTarget=null;chosenAttack=null;targetScore=0;
                        foreach(string key in new[]{"KillProbability","KillMargin","ReloadMelee","Damage","Healing","IsHealing","TargetShieldBroken","Kill","CounterDamage","Ranged","Primary","AttackPower","TargetPower","TargetValue","DamageFraction","TargetHp","TargetArmor","Wounded","EffectivePower","CounterBonus","DutyDeviation"})TacticalFact(c,key,0);
                        foreach(var tag in CrownAttackRules.BonusTagKinds)TacticalFact(c,"TargetTag."+tag,0);
                    }
                    options.Clear();scores.Clear();
                    CrownAttackProfile? selectedAttack=chosenAttack==null?null:new CrownAttackProfile(data,chosenAttack);
                    foreach(var cell in cells)
                    {
                        if(chosenTarget!=null)
                        {if(TryPlannedOption(chosenTarget,selectedAttack.Value,cell,out var option)){option.InRange=true;options.Add(option);}else options.Add(new TacticalOption{Cell=cell,InRange=false,Survives=true});}
                        else options.Add(new TacticalOption{Cell=cell,Survives=true,InRange=marchPaths.ContainsKey(cell)});
                    }
                    double bestRange=0;foreach(var option in options)bestRange=Math.Max(bestRange,option.Range);
                    optionIds.Clear();
                    for(int i=0;i<options.Count;i++)
                    {
                        var option=options[i];int to=Goal(option.Cell);double allies=0;int adjacentAllies=0;
                        if(chosenTarget!=null)TargetFacts(chosenTarget,selectedAttack.Value,option,
                            formingAssembly && !KeepsAssemblyProgress(option.Cell),holdingCapture && !CrownBoardRules.Footprint(u,option.Cell).Intersects(objective));
                        int formationShield=0;
                        int adjacentEnemies=0;var footprint=CrownBoardRules.Footprint(u,option.Cell);
                        foreach(var ally in source.TeamSupport)
                        {
                            if(ally.Id==u.Id || ally.Hp<=0)continue;
                            var other=CrownBoardRules.Footprint(ally);
                            if(other.DistanceTo(option.Cell)<=2)allies++;
                            if(formation is { } wall && ally.Owner==u.Owner && footprint.DistanceTo(other)==1 &&
                                (CrownBoardRules.UnitData(ally).Tags&ECrownUnitTag.Polearm)!=0)
                            {
                                int Protected(CrownUnitState unit)=>unit.FormationShieldGrantedTurn==s.Armies[u.Owner].Info.OwnTurn
                                    ?unit.FormationShieldRemaining:wall.EffectAmount;
                                formationShield=Math.Max(formationShield,Protected(u)+Protected(ally));
                            }
                            int dx=Math.Max(0,Math.Max(other.Anchor.X-footprint.Right,footprint.Anchor.X-other.Right));
                            int dy=Math.Max(0,Math.Max(other.Anchor.Y-footprint.Bottom,footprint.Anchor.Y-other.Bottom));
                            if(dx<=1 && dy<=1 && !footprint.Overlaps(other))adjacentAllies++;
                        }
                        foreach(var enemy in source.Enemies)if(enemy.Hp>0 && enemy.Footprint.DistanceTo(footprint)<=1)adjacentEnemies++;
                        TacticalFact(c,"AdjacentEnemies",adjacentEnemies);
                        TacticalFact(c,"CaptureObjectiveCell",captureDuty && footprint.Intersects(objective)?1:0);
                        int approachDistance=approachDistances.TryGetValue(option.Cell,out int distance)?distance:-1;
                        TacticalFact(c,"BStarApproachDistance",approachDistance);
                        TacticalFact(c,"BStarApproach",approachDistance>=0?Math.Pow(approachDecay,approachDistance):0);
                        TacticalFact(c,"OperationAdvancing",operationAdvancing?1:0);
                        TacticalFact(c,"AssemblyHolding",CrownFrontOperations.AssemblyHolding(s,u,option.Cell)?1:0);
                        TacticalFact(c,"HasTarget",chosenTarget!=null?1:0);TacticalFact(c,"Current",option.Cell.Equals(u.Cell)?1:0);
                        TacticalFact(c,"PositionGoalDistance",to);TacticalFact(c,"Progress",from-to);TacticalFact(c,"BestGoalDistance",bestGoal);
                        TacticalFact(c,"Arrived",duty.Kind==ECrownStrategicTask.None?option.Cell.Equals(u.Cell)?1:0:CrownAiStrategy.Arrived(s,u,option.Cell)?1:0);
                        TacticalFact(c,"TargetDistance",option.Range);TacticalFact(c,"BestRange",bestRange);TacticalFact(c,"MaxRange",selectedAttack?.MaxRange??0);
                        TacticalFact(c,"Ranged",selectedAttack.HasValue && selectedAttack.Value.MaxRange>1?1:0);
                        TacticalFact(c,"Allies",allies);TacticalFact(c,"CounterDamage",option.Counter);
                        int moveDistance=u.Cell.Distance(option.Cell);
                        TacticalFact(c,"PositionMoveDistance",moveDistance);TacticalFact(c,"PositionProximity",1d/(1+moveDistance));
                        TacticalFact(c,"AdjacentAllies",adjacentAllies);
                        TacticalFact(c,"Armor",CrownCombatRules.Armor(s,u,option.Cell));TacticalFact(c,"Damage",option.Damage);TacticalFact(c,"Healing",option.Healing);
                        TacticalFact(c,"Survives",option.Survives?1:0);
                        TacticalFact(c,"InRange",option.InRange?1:0);
                        double positionScore=CrownAiScoring.Evaluate(c,row.PositionTask,"position",u.Id+"/"+option.Cell.X+","+option.Cell.Y,"Tactics.Score");
                        if(row.CoordinateAttacks && positionScore>-999 && option.InRange)
                        {
                            positionScore+=option.Splash*18-Exposure(source,footprint,u,chosenTarget,option,allies,openFormation);
                            positionScore+=formationShield*12-option.LandingRisk;
                            if(wyvern && chosenTarget!=null && option.Survives && CrownAttackRollRules.FromBehind(footprint,chosenTarget))
                                positionScore+=55+35*option.KillProbability;
                            if(chosenTarget!=null && option.Survives && u.UnitId=="Republic_Assassin" &&
                                CrownAttackRollRules.FromBehind(footprint,chosenTarget))
                                positionScore+=70+6*option.Damage;
                            if(chosenTarget==null && front.HasValue)
                            {
                                int reach=data.Move+data.MaxRange;
                                int before=originFootprint.DistanceTo(front.Value);
                                int after=footprint.DistanceTo(front.Value);
                                int desired=Math.Max(data.MaxRange+1,reach-1);
                                positionScore+=110*Math.Clamp(before-Math.Max(desired,after),-4,6);
                            }
                        }
                        scores.Add(option.InRange?positionScore:-1000);optionIds.Add(u.Id+"/"+option.Cell.X+","+option.Cell.Y);
                    }
                    if(options.Count==0 && selected>=0){targets.RemoveAt(selected);continue;}
                    uint positionRandom=TacticalSeed(s,u.Id,0x93u);
                    int choice=options.Count==0?-1:u.Moved?(scores[0]>=-999?0:-1):CrownAiScoring.Choose(c,scores,optionIds,"position",c.GetBlackBoardDoubleValue("Tactics.Unit.PositionTemperature"),ref positionRandom);
                    if(choice<0 && chosenTarget!=null && selected>=0){targets.RemoveAt(selected);continue;}
                    double chosenPositionScore=choice<0?0:scores[choice];
                    var destination=choice<0?u.Cell:options[choice].Cell;
                    bool marchedIntention=chosenTarget==null && choice>=0;
                    // March is a competing intention. Only after its destination is fixed do we consider an opportunistic attack there.
                    if(chosenTarget==null && choice>=0)
                    {
                        targets.Clear();scores.Clear();optionIds.Clear();scores.Add(0);optionIds.Add(u.Id+"/no-attack");
                        foreach(string attackId in attackIds)
                        {
                            var attack=new CrownAttackProfile(data,attackId);candidates.Clear();
                            if(attack.Definition.IsHealing){foreach(var ally in source.TeamSupport)if(ally.Hp>0)candidates.Add(ally);}
                            else foreach(var enemy in source.Enemies){var e=s.Units.Find(x=>x.Id==enemy.Id && x.Hp>0);if(e!=null)candidates.Add(e);}
                            foreach(var target in candidates)
                            {
                                if(!TryPlannedOption(target,attack,destination,out var option))continue;
                                TargetFacts(target,attack,option,formingAssembly && !KeepsAssemblyProgress(option.Cell),holdingCapture && !CrownBoardRules.Footprint(u,option.Cell).Intersects(objective));
                                double value=CrownAiScoring.Evaluate(c,row.AfterMarchAttackTask,"after-march",u.Id+"/"+attackId+"/"+target.Id,"Tactics.Score");
                                targets.Add(new TacticalTarget{Unit=target,Attack=attackId,Score=value});scores.Add(value);optionIds.Add(u.Id+"/"+attackId+"/"+target.Id);
                            }
                        }
                        uint afterRandom=TacticalSeed(s,u.Id,0xb4u);
                        int after=CrownAiScoring.Choose(c,scores,optionIds,"after-march",c.GetBlackBoardDoubleValue("Tactics.Unit.TargetTemperature"),ref afterRandom);
                        if(after>0){chosenTarget=targets[after-1].Unit;chosenAttack=targets[after-1].Attack;selectedAttack=new CrownAttackProfile(data,chosenAttack);}
                    }
                    var action=new CrownAction{Kind=CrownActionKind.Wait,Player=u.Owner,Revision=s.Revision,Unit=u.Id,Destination=destination};
                    if(chosenTarget!=null && choice>=0)
                    {
                        action.AttackId=chosenAttack;
                        action.Kind=selectedAttack.Value.Definition.IsHealing?CrownActionKind.Heal:selectedAttack.Value.Definition.Scatter?CrownActionKind.Scatter:CrownActionKind.Attack;
                        action.Target=action.Kind==CrownActionKind.Scatter?chosenTarget.Cell.Y*map.Width+chosenTarget.Cell.X:chosenTarget.Id;
                    }
                    action.Path=marchedIntention && marchPaths.TryGetValue(destination,out var marchPath)?marchPath:
                        actionPaths.TryGetValue(destination,out var finalPath)?finalPath:CrownBoardRules.Path(s,u,destination);
                    if(action.Kind==CrownActionKind.Wait && tactics!=ECrownSquadTactics.PassiveAvoid &&
                        CrownSettlementDefenseRules.IsTarget(s,u,objective))
                    {
                        int bestCost=int.MaxValue;
                        foreach(var cell in cells)
                        {
                            var path=actionPaths[cell];
                            int cost=reachable[cell];
                            if(cost>=bestCost || CrownSettlementDefenseRules.AttackProblem(s,u,cell,objective,null,out var attack)!=null)continue;
                            bestCost=cost;action.Kind=CrownActionKind.AttackSettlementDefense;
                            action.Building=objective.Id;action.AttackId=attack.Value.Definition.Id;
                            action.Destination=cell;action.Path=path;
                        }
                        destination=action.Destination;
                    }
                    if(action.Path==null || CrownBoardRules.ValidatePath(s,u,action.Path,destination)!=null)
                        throw new InvalidOperationException("B* candidate lost its validated action path");
                    // A move preserves the attack. Let the tree recheck newly reachable spells on arrival.
                    if(row.CoordinateAttacks && action.Kind==CrownActionKind.Attack && action.Path.Count>0 &&
                        !u.Moved && ((data.Tags&ECrownUnitTag.Mage)!=0 || row.ChainSkillWeights!=null ||
                            s.Armies[u.Owner].Info.Faction==CrownFaction.Werewolf) && CrownSkillRules.HasActiveSkill(u))
                        action=new CrownAction{Kind=CrownActionKind.Wait,Player=u.Owner,Revision=s.Revision,
                            Unit=u.Id,Destination=destination,Path=action.Path};
                    return new CrownUnitActionCandidate{Action=action,Priority=duty.Priority,Score=(float)(targetScore+chosenPositionScore),
                        UsefulAttack=action.Kind is CrownActionKind.Attack or CrownActionKind.Scatter or CrownActionKind.AttackSettlementDefense};
                }
            }
            finally
            {
                if(threats!=null)CrownAiObservation.CollectThreats(threats);
                validOptions.CollectToPool();testedTargets.CollectToPool();
                approachDistances.Clear();approachDistances.CollectToPool();actionPaths.Clear();actionPaths.CollectToPool();marchPaths.Clear();marchPaths.CollectToPool();
                c.CollectToPool();cells.Clear();cells.CollectToPool();options.Clear();options.CollectToPool();targets.Clear();targets.CollectToPool();scores.Clear();scores.CollectToPool();optionIds.Clear();optionIds.CollectToPool();attackIds.Clear();attackIds.CollectToPool();candidates.Clear();candidates.CollectToPool();
            }
        }
        // Form a broad front against the nearest concentration of enemy units. Track the
        // formation again after each action instead of following a single isolated scout.
        private static CrownUnitFootprint? FindFront(TaskContextCrownAi c,CrownUnitState actor)
        {
            var origin=CrownBoardRules.Footprint(actor);
            int best=int.MinValue;
            CrownUnitFootprint? front=null;
            foreach(var enemy in c.Enemies)
            {
                if(enemy.Hp<=0)continue;
                int gap=origin.DistanceTo(enemy.Footprint);
                int score=-4*gap;
                foreach(var near in c.Enemies)
                    if(near.Hp>0)score+=Math.Max(0,5-enemy.Footprint.DistanceTo(near.Footprint));
                if(score<=best)continue;
                best=score;
                front=enemy.Footprint;
            }
            return front;
        }

        // Price a shot at its safest legal landing, then use the same forecast for the actual cell.
        // Check the entire footprint. A frozen enemy cannot retaliate on the next turn.
        private static double LandingRisk(TaskContextCrownAi c,CrownUnitState u,CrownUnitState target,
            TacticalOption option,Dictionary<int,HashSet<CrownCell>> threats)
        {
            var body=CrownBoardRules.Footprint(u,option.Cell);
            var stats=CrownBoardRules.UnitData(u);
            int armor=CrownCombatRules.Armor(c.State,u,option.Cell);
            double pressure=option.Counter;
            foreach(var e in c.Enemies)
            {
                if(e.Hp<=0 || !body.Intersects(threats[e.Id]))continue;
                double damage=CrownAiObservation.ExpectedGroupDamage(e,stats,armor,0,u.Hp);
                if(e.Id==target.Id)damage*=1-option.KillProbability;
                pressure+=damage*(body.DistanceTo(e.Footprint)<=e.MaxRange?1:.75);
            }
            double hp=u.Hp+u.Shield+u.TemporaryShield;
            if(stats.MaxRange<=1)
                return Math.Min(230,1.4*pressure+2*option.Counter);
            return 6*pressure+4*Math.Max(0,pressure-hp*.65);
        }

        // Deny a damaging volley by concentrating on vulnerable attackers.
        private static double FocusFire(TaskContextCrownAi c,CrownUnitState actor,CrownUnitState target,TacticalOption best,bool openFormation)
        {
            // Disabled opponents cannot act or counter. Concentrate on active threats first.
            if(CrownBuffRules.IsFrozen(target))return -240;
            var stats=CrownBoardRules.UnitData(target);
            double hp=target.Hp+target.Shield+target.TemporaryShield;
            double fraction=Math.Min(1,best.TargetDamage/Math.Max(1,hp));
            // Ground support covers the formation. Flyers use actual anti-air damage
            // against their own armor so a dangerous ground attacker is not overlooked.
            if(openFormation && (CrownBoardRules.UnitData(actor).Tags&ECrownUnitTag.Flying)==0)
            {
                double priority=Math.Min(45,stats.Attack*stats.Strikes*(1+.4*Math.Max(0,stats.MaxRange-1)));
                return priority*(5*best.KillProbability+6*fraction)-5*best.Counter;
            }
            double threat=0;
            foreach(var enemy in c.Enemies)
            {
                if(enemy.Id!=target.Id)continue;
                int damage=CrownAiObservation.ExpectedGroupDamage(enemy,CrownBoardRules.UnitData(actor),
                    CrownCombatRules.Armor(c.State,actor,best.Cell),0,actor.Hp);
                threat=Math.Min(80,Math.Max(10,damage)*(1+.25*Math.Max(0,stats.MaxRange-1)));
                break;
            }
            return threat*(9*best.KillProbability+7*fraction)-8*best.Counter;
        }

        // Estimate next-turn pressure from visible attack envelopes. Penalize unsupported advances
        // more than attacks. A likely kill removes the corresponding threat.
        private static double Exposure(TaskContextCrownAi c,CrownUnitFootprint body,CrownUnitState u,
            CrownUnitState target,TacticalOption option,double support,bool openFormation)
        {
            double pressure=0,nextAttack=0;
            double contact=0;
            var data=CrownBoardRules.UnitData(u);
            bool breath=u.Skills.Exists(skill=>skill.Id=="northern-frost-breath");
            int armor=CrownCombatRules.Armor(c.State,u,body.Anchor);
            foreach(var enemy in c.Enemies)
            {
                if(enemy.Hp<=0 || enemy.Attack<=0)continue;
                int gap=body.DistanceTo(enemy.Footprint);
                if(gap<=data.MaxRange+data.Move)
                {
                    double opportunity=enemy.MaxRange>1?80:45;
                    if(gap<=data.MaxRange)opportunity+=50;
                    if(target?.Id==enemy.Id)opportunity*=1-option.KillProbability;
                    nextAttack=Math.Max(nextAttack,opportunity);
                }
                int reach=enemy.Move+enemy.MaxRange;
                // Close to effective range and screen friendly shooters against approaching melee.
                if(gap<=data.MaxRange && target?.Id!=enemy.Id)contact+=enemy.MaxRange>1?2:1;
                if(gap>reach)continue;
                double chance=gap<=enemy.MaxRange ? 1 : gap==reach ? .48 : .76;
                if(target?.Id==enemy.Id)chance*=1-option.KillProbability;
                pressure+=chance*(openFormation && !breath?Math.Max(3,enemy.Attack-armor)*Math.Max(1,enemy.Strikes):
                    CrownAiObservation.ExpectedGroupDamage(enemy,data,armor,0,u.Hp));
            }
            double durability=Math.Max(12,u.Hp+u.Shield+u.TemporaryShield);
            // Keep durable units within striking distance. Fragile ranged units prefer cover.
            double risk=pressure/(durability+6*Math.Min(4,support));
            // Frail units should stage just outside the enemy's first strike, within reach
            // of their own next attack. Committed strikes keep their normal landing score.
            if(target==null && data.Hp<=25)
            {
                double danger=pressure/durability;
                double staging=Math.Min(320,155*danger+80*Math.Max(0,danger-1));
                return staging-.65*nextAttack-12*Math.Min(3,support);
            }
            if(breath)return Math.Min(480,(target==null?180:350)*risk)-nextAttack*.5-18*Math.Min(4,support);
            if(openFormation)return Math.Min(240,(target==null?60:data.MaxRange>1?150:70)*risk)-nextAttack-12*Math.Min(4,support);
            double scale=target==null?60:data.MaxRange>1?160:65;
            return Math.Min(220,scale*risk)-nextAttack-24*Math.Min(4,support)-30*Math.Min(4,contact);
        }

        private static bool TryTacticalOption(TaskContextCrownAi c,CrownUnitState u,CrownUnitState target,CrownAttackProfile attack,CrownCell cell,List<CrownCell> actionPath,out TacticalOption option)
        {
            option=new TacticalOption{Cell=cell,Range=CrownBoardRules.Distance(u,cell,target),Survives=true};var s=c.State;
            if(attack.Definition.IsHealing)
            {
                if(CrownHealingRules.Error(s,u,cell,target,attack.Definition.Id)!=null)return false;
                option.Healing=CrownHealingRules.Expected(u,target,attack.Definition.Id);return option.Healing>0;
            }
            if(attack.Definition.Scatter)
            {
                if(CrownCombatRules.ScatterError(s,u,cell,target.Cell,attack.Definition.Id)!=null)return false;
                var area=CrownCombatRules.ScatterArea(s,target.Cell);
                foreach(var enemy in c.Enemies)
                {
                    int covered=0;foreach(var at in area)if(enemy.Footprint.Contains(at))covered++;
                    double miss=1;for(int i=0;i<Math.Min(attack.ScatterCount,area.Count);i++)miss*=Math.Max(0,area.Count-covered-i)/(double)(area.Count-i);
                    option.Damage+=Math.Min((long)enemy.Hp+enemy.Shield,CrownAiObservation.ExpectedGroupDamage(CrownBoardRules.UnitData(u),enemy,attack.Definition.Id))*(1-miss);
                    if(enemy.Id==target.Id)
                    {
                        option.TargetDamage=Math.Min((double)target.Hp+target.Shield+target.TemporaryShield,CrownAiObservation.ExpectedGroupDamage(CrownBoardRules.UnitData(u),enemy,attack.Definition.Id))*(1-miss);
                        // Scatter samples cells without replacement and hits each unit at most once.
                        option.KillProbability=(1-miss)*CrownCombatRules.KillProbability(s,u,target,attack.Definition.Id,1);
                    }
                }
                return option.Damage>0;
            }
            var preview=CrownAiObservation.AttackPreview(s,u,cell,target.Id,-1,attack.Definition.Id,actionPath);
            if(preview==null || preview.Error!=null)return false;
            option.Damage=preview.FortificationLoss+Math.Max(0,target.Hp-preview.TargetHp)+Math.Max(0,target.Shield-preview.TargetShield)+Math.Max(0,target.TemporaryShield-preview.TargetTemporaryShield);
            option.TargetDamage=option.Damage;
            if(c.State.PointScenario?.IsExpansion==true && attack.DamageType==CrownDamageType.Magical)
                foreach(var hit in preview.Hits)
                    if(hit.ChainIndex>1 && hit.Actor==u.Id && hit.Target!=target.Id)
                        option.Splash+=hit.HpLoss+hit.ShieldLoss+hit.TemporaryShieldLoss;
            option.Damage+=option.Splash;
            option.Counter=Math.Max(0,u.Hp-preview.AttackerHp)+Math.Max(0,u.Shield-preview.AttackerShield)+Math.Max(0,u.TemporaryShield-preview.AttackerTemporaryShield);
            option.KillProbability=CrownCombatRules.KillProbability(s,u,target,attack.Definition.Id,attack.Strikes);
            option.Kill=preview.TargetHp<=0?1:0;option.Survives=preview.AttackerHp>0;
            return option.Damage>0;
        }
    }
}
