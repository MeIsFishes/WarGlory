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
            public int TargetShield;
            public ECrownAttackTag CounterTags;
            public bool Survives,InRange,DirectAttack;
        }
        private struct TacticalTarget
        {
            public CrownUnitState Unit;
            public string Attack;
            public int AttackRank;
            public double Score;
        }
        private static readonly string[] EmptyTargetFacts={"Tactics.Fact.TargetShield","Tactics.Fact.TargetFatigued","Tactics.Fact.TargetNearFatigue","Tactics.Fact.KillProbability","Tactics.Fact.KillMargin","Tactics.Fact.ReloadMelee","Tactics.Fact.Damage","Tactics.Fact.Healing","Tactics.Fact.IsHealing","Tactics.Fact.TargetShieldBroken","Tactics.Fact.Kill","Tactics.Fact.CounterDamage","Tactics.Fact.Ranged","Tactics.Fact.Primary","Tactics.Fact.AttackPower","Tactics.Fact.TargetPower","Tactics.Fact.TargetValue","Tactics.Fact.DamageFraction","Tactics.Fact.TargetHp","Tactics.Fact.TargetArmor","Tactics.Fact.Wounded","Tactics.Fact.EffectivePower","Tactics.Fact.CounterBonus","Tactics.Fact.DutyDeviation"};
        private static readonly (ECrownUnitTag tag,string targetKey,string enemyKey)[] TagFacts =
            Array.ConvertAll(CrownAttackRules.BonusTagKinds,tag=>(tag,"Tactics.Fact.TargetTag."+tag,"Mobilization.Fact.EnemyTag."+tag));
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
                    friendly+=CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(u),u.Hp,checked(u.Shield+u.TemporaryShield),CrownCombatRules.Armor(source.State,u));
                foreach(var e in source.Enemies)if(e.Hp>0 && e.Footprint.DistanceTo(center)<=6)
                {enemy+=e.CombatPower;ex+=(e.Footprint.Anchor.X-center.X)*e.CombatPower;ey+=(e.Footprint.Anchor.Y-center.Y)*e.CombatPower;}
                double gx=goal.X-center.X,gy=goal.Y-center.Y,denominator=Math.Sqrt((ex*ex+ey*ey)*(gx*gx+gy*gy));
                c.SetBlackBoardDoubleValue("Tactics.Fact.FriendlyPower",friendly);c.SetBlackBoardDoubleValue("Tactics.Fact.EnemyPower",enemy);c.SetBlackBoardDoubleValue("Tactics.Fact.PowerRatio",enemy>0?friendly/enemy:0);
                c.SetBlackBoardDoubleValue("Tactics.Fact.GoalDistance",center.Distance(goal));c.SetBlackBoardDoubleValue("Tactics.Fact.Opposition",denominator>0?-(gx*ex+gy*ey)/denominator:0);
                c.SetBlackBoardDoubleValue("Tactics.Fact.Command",(int)order);c.SetBlackBoardDoubleValue("Tactics.Fact.Assembling",assembling?1:0);
                c.SetBlackBoardDoubleValue("Tactics.Score.Engage",0);c.SetBlackBoardDoubleValue("Tactics.Score.Avoid",0);c.SetBlackBoardDoubleValue("Tactics.Score.PassiveAvoid",0);
                RunTacticalScore(c,row.ScoreTask);
                scores.Add(c.GetBlackBoardDoubleValue("Tactics.Score.Engage"));
                scores.Add(c.GetBlackBoardDoubleValue("Tactics.Score.Avoid"));
                scores.Add(c.GetBlackBoardDoubleValue("Tactics.Score.PassiveAvoid"));
                uint random=TacticalSeed(source.State,id,0x51u);
                return (ECrownSquadTactics)Softmax(scores,c.GetBlackBoardDoubleValue("Tactics.Config.Temperature"),double.MinValue,ref random);
            }
            finally{scores.Clear();scores.CollectToPool();c.CollectToPool();}
        }
        // Let area attacks and volleys soften a formation before moving melee units into it.
        private static void OrderFieldUnits(TaskContextCrownAi c,List<CrownUnitState> units)
        {
            var priority=SimplePool<List<(CrownUnitState unit,int rank)>>.Alloc();priority.Clear();
            try
            {
                foreach(var u in units)
                {
                    if(u.Hp<=0 || u.Acted){priority.Add((u,0));continue;}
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
                    priority.Add((u,rank));
                }
                priority.Sort((a,b)=>a.rank==b.rank?a.unit.Id.CompareTo(b.unit.Id):b.rank.CompareTo(a.rank));
                for(int i=0;i<priority.Count;i++)units[i]=priority[i].unit;
            }
            finally{priority.Clear();priority.CollectToPool();}
        }

        internal static void BuildUnitActions(TaskContextCrownAi c)
        {
            if(c.CandidatesReady)return;
            var s=c.State;var units=SimplePool<List<CrownUnitState>>.Alloc();units.Clear();units.AddRange(c.Friendly);units.Sort((a,b)=>a.Id.CompareTo(b.Id));
            CrownAction best=new CrownAction{Kind=CrownActionKind.EndTurn,Player=s.CurrentPlayer,Revision=s.Revision};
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
                        var next=uc.Candidates[uc.SelectedIndex];
                        if(c.Scheduling!=null && !CrownActionScheduling.CanStart(c.Scheduling,next.Action))
                        {
                            if(CrownActionScheduling.HasPendingActions(c.Scheduling))c.Scheduling.AiDeferredUnits.Add(u.Id);
                            continue;
                        }
                        best=next.Action;
                        break;
                    }
                    finally{uc.CollectToPool();}
                }
                c.Candidate=best;c.CandidatesReady=true;
            }
            finally{units.Clear();units.CollectToPool();}
        }
        // Skill selection already ran. Only discard a spent move when no direct target
        // is possible. Special targeting and settlements still use full validation.
        private static bool MayActFromHere(TaskContextCrownAi source,CrownUnitState u,ICrownUnitStats data)
        {
            var body=CrownBoardRules.Footprint(u);
            foreach(string id in data.AttackIds)
            {
                var attack=new CrownAttackProfile(data,id);
                if(attack.Definition.IsHealing || attack.Definition.Scatter)return true;
                int min=attack.MinRange,max=attack.MaxRange;
                foreach(var enemy in source.Enemies)
                {
                    if(enemy.Hp<=0)continue;
                    int gap=body.DistanceTo(enemy.Footprint);
                    if(gap>=min && gap<=max)return true;
                }
            }
            return false;
        }

        internal static CrownUnitActionCandidate? PlanUnitTactics(TaskContextCrownAi source,CrownUnitState u)
        {
            var s=source.State;var data=CrownBoardRules.UnitData(u);
            var tacticsDocument=s.PointScenario?.TacticsFor(u.Owner) ?? CrownSetupRules.Role(s.Armies[u.Owner].Info.RoleId).Tactics;
            var row=tacticsDocument.Unit(u.UnitId);
            if(row==null)throw new InvalidOperationException("Missing unit tactics row: "+u.UnitId);
            if(u.Moved && row.CoordinateAttacks && s.PointScenario?.IsExpansion==true &&
                s.ActiveMap.Buildings.Count==0 && !MayActFromHere(source,u,data))return null;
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
            var routes=ObjectPool<CrownTacticalRoutes>.Alloc();
            var validOptions=SimplePool<Dictionary<(string attack,int target,CrownCell cell),TacticalOption>>.Alloc();
            var testedTargets=SimplePool<HashSet<(string attack,int target)>>.Alloc();
            CrownThreatMap threats=null;
            validOptions.Clear();testedTargets.Clear();
            var attackIds=SimplePool<List<string>>.Alloc();attackIds.Clear();var candidates=SimplePool<List<CrownUnitState>>.Alloc();candidates.Clear();
            try
            {
                c.Initialize(s);c.ApplyBlackBoardInjection(row.Blackboard);
                // A completed move commits this turn's destination. Follow-up attacks use the current cell only.
                routes.Reset(CrownBoardRules.Map(s));
                using var reachable=CrownBoardRules.ReachableCells(s,u,movementBudget:u.Moved?0:(int?)null);
                foreach(var cell in reachable.Keys)if(CrownBoardRules.Occupant(s,u,cell)==null)cells.Add(cell);
                cells.Sort((a,b)=>a.Y==b.Y?a.X.CompareTo(b.X):a.Y.CompareTo(b.Y));
                if(duty.Kind!=ECrownStrategicTask.None)CrownFrontOperations.MarchPositions(s,u,cells,routes);
                else foreach(var cell in cells){var path=CrownBoardRules.Path(s,u,cell);if(path!=null && CrownBoardRules.ValidatePath(s,u,path,cell)==null){routes.At(cell).Action=routes.At(cell).March=path;}}
                int kept=0;
                for(int i=0;i<cells.Count;i++)if(routes.At(cells[i]).Action!=null)cells[kept++]=cells[i];
                cells.RemoveRange(kept,cells.Count-kept);
                // The target pass tests every action cell. Store only successes; a missing cell for a tested target is a known failure.
                bool TryPlannedOption(CrownUnitState target,CrownAttackProfile attack,CrownCell cell,out TacticalOption option)
                {
                    var id=attack.Definition.Id;
                    if(validOptions.TryGetValue((id,target.Id,cell),out option))return true;
                    if(testedTargets.Contains((id,target.Id)))return false;
                    return TryTacticalOption(source,u,target,attack,cell,out option);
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
                c.SetBlackBoardDoubleValue("Tactics.Fact.NearObjective",objectiveDistance<=5?1:0);
                // A form change can replace the entire weapon list.
                var primaryId=data.AttackIds.Length==0?null:row.PrimaryAttackId;
                if(row.CoordinateAttacks && data.AttackIds.Length>0 && Array.IndexOf(data.AttackIds,primaryId)<0)
                    primaryId=data.AttackIds[0];
                var primary=primaryId==null?CrownSkillRules.InnateOffense(data):new CrownAttackProfile(data,primaryId);
                c.SetBlackBoardDoubleValue("Tactics.Fact.ActorMelee",primary.HasValue && (primary.Value.Definition.Tags&ECrownAttackTag.Melee)!=0?1:0);
                c.SetBlackBoardDoubleValue("Tactics.Fact.Reloading",CrownBuffRules.CannotAttack(s,u)?1:0);
                int Goal(CrownCell cell)=>distances==null?cell.Distance(u.Cell):Math.Min(map.Width*map.Height,distances[cell.Y*map.Width+cell.X]);
                c.SetBlackBoardDoubleValue("Tactics.Fact.PrimaryRanged",primary?.MaxRange>1?1:0);
                int from=Goal(u.Cell),bestGoal=from;foreach(var cell in cells)bestGoal=Math.Min(bestGoal,Goal(cell));
                c.SetBlackBoardDoubleValue("Tactics.Fact.Tactics",(int)tactics);c.SetBlackBoardDoubleValue("Tactics.Fact.Duty",(int)duty.Kind);c.SetBlackBoardDoubleValue("Tactics.Fact.MemberRole",(int)u.SquadRole);
                c.SetBlackBoardDoubleValue("Tactics.Fact.Retreat",duty.Kind==ECrownStrategicTask.Retreat?1:0);c.SetBlackBoardDoubleValue("Tactics.Fact.Medical",squad!=null && CrownAiSquads.Template(squad).AvoidCombat?1:0);
                bool actorFatigued=CrownBuffRules.IsFatigued(u);
                c.SetBlackBoardDoubleValue("Tactics.Fact.ActorHp",u.Hp);c.SetBlackBoardDoubleValue("Tactics.Fact.ActorPower",CrownCombatPowerRules.Evaluate(data,u.Hp,checked(u.Shield+u.TemporaryShield),CrownCombatRules.Armor(s,u)));
                c.SetBlackBoardDoubleValue("Tactics.Fact.GoalDistance",from);c.SetBlackBoardDoubleValue("Tactics.Fact.Assembling",squad!=null && squad.Phase!=ECrownSquadPhase.Active?1:0);
                c.SetBlackBoardDoubleValue("Tactics.Fact.Capturing",holdingCapture || u.CaptureProgress>0?1:0);
                c.SetBlackBoardDoubleValue("Tactics.Fact.HoldingDuty",duty.Kind==ECrownStrategicTask.Guard && CrownAiStrategy.Arrived(s,u,u.Cell)?1:0);
                if(primaryId!=null)attackIds.Add(primaryId);
                foreach(string id in data.AttackIds)if(id!=primaryId)attackIds.Add(id);
                bool formingAssembly=duty.OperationId>0 && squad?.Phase==ECrownSquadPhase.Assembling;
                bool KeepsAssemblyProgress(CrownCell cell)=>CrownFrontOperations.AssemblyAreaContains(s,u,cell) || Goal(cell)<=bestGoal;
                void TargetFacts(CrownUnitState target,CrownAttackProfile attack,TacticalOption best,bool disruptAssembly,bool leavesCapture)
                {
                    c.SetBlackBoardDoubleValue("Tactics.Fact.ActorMelee",(attack.Definition.Tags&ECrownAttackTag.Melee)!=0?1:0);
                    bool healing=attack.Definition.IsHealing;string attackId=attack.Definition.Id;
                    bool assaultingSettlement=false;var targetFootprint=CrownBoardRules.Footprint(target);
                    for(int index=0;index<map.Buildings.Count;index++)
                    {
                        int owner=s.Buildings[index].Owner;
                        if((owner==-1 || CrownTeamRules.IsEnemy(s,owner,u.Owner)) && targetFootprint.Intersects(map.Buildings[index]))
                        {assaultingSettlement=true;break;}
                    }
                    c.SetBlackBoardDoubleValue("Tactics.Fact.AssaultingSettlement",!healing && assaultingSettlement?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.FatalCounterPenalty",c.GetBlackBoardDoubleValue(!healing && assaultingSettlement?
                        "Tactics.Unit.SettlementFatalCounterPenalty":"Tactics.Unit.FatalCounterPenalty"));
                    var td=CrownBoardRules.UnitData(target);int armor=CrownCombatRules.Armor(s,target);
                    double targetPower=CrownCombatPowerRules.Evaluate(td,target.Hp,best.TargetShield,armor);
                    double targetValue=CrownCombatPowerRules.Evaluate(td);
                    double damageFraction=healing?0:Math.Clamp(best.TargetDamage/Math.Max(1,(double)target.Hp+best.TargetShield),0,1);
                    double nominal=((double)attack.Minimum+attack.Maximum)/2*attack.Strikes;
                    c.SetBlackBoardDoubleValue("Tactics.Fact.FreeAttack",!healing && best.Damage>0 && best.Counter<=0?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.AdvantageAttack",!healing && best.Survives && best.Damage>best.Counter?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.AssemblyDisruption",!healing && disruptAssembly?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetLeavesCaptureSite",!healing && leavesCapture?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.Damage",best.Damage);c.SetBlackBoardDoubleValue("Tactics.Fact.Healing",best.Healing);c.SetBlackBoardDoubleValue("Tactics.Fact.IsHealing",healing?1:0);
                    int rounds=best.DirectAttack?CrownBuffRules.ReceivedAttackRounds(target):0;
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetShield",best.DirectAttack?best.TargetShield:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetShieldBroken",best.DirectAttack && td.Shield>0 && best.TargetShield<=0?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetFatigued",rounds>=CrownBuffRules.FatigueAttackRounds?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetNearFatigue",rounds==CrownBuffRules.FatigueAttackRounds-1 && !CrownBuffRules.IsFatigueImmune(target)?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.ActorFatigued",actorFatigued && best.DirectAttack?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.KillProbability",best.KillProbability);c.SetBlackBoardDoubleValue("Tactics.Fact.ReloadMelee",primary?.Definition.Reload==true && primary.Value.MaxRange>1 && attack.MaxRange==1?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.KillMargin",best.KillProbability-c.GetBlackBoardDoubleValue("Tactics.Unit.FinishThreshold"));
                    c.SetBlackBoardDoubleValue("Tactics.Fact.Kill",best.Kill);c.SetBlackBoardDoubleValue("Tactics.Fact.CounterDamage",best.Counter);c.SetBlackBoardDoubleValue("Tactics.Fact.Survives",best.Survives?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.Ranged",attack.MaxRange>1?1:0);c.SetBlackBoardDoubleValue("Tactics.Fact.Primary",attackId==primaryId?1:0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.AttackPower",nominal);c.SetBlackBoardDoubleValue("Tactics.Fact.TargetPower",targetPower);c.SetBlackBoardDoubleValue("Tactics.Fact.TargetHp",target.Hp);c.SetBlackBoardDoubleValue("Tactics.Fact.TargetArmor",armor);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.Wounded",1-target.Hp/(double)Math.Max(1,td.Hp));
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetValue",targetValue);c.SetBlackBoardDoubleValue("Tactics.Fact.DamageFraction",damageFraction);c.SetBlackBoardDoubleValue("Tactics.Fact.EffectivePower",targetValue*damageFraction);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.CounterBonus",healing?0:CrownAttackRules.Bonus(attack,td));
                    c.SetBlackBoardDoubleValue("Tactics.Fact.DutyDeviation",Math.Max(0,Goal(target.Cell)-from));
                    int targetGoal=Goal(target.Cell);
                    if(targetGoal>=map.Width*map.Height)targetGoal=Goal(best.Cell);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.TargetGoalProgress",healing || duty.Kind==ECrownStrategicTask.None || from>=map.Width*map.Height?0:Math.Clamp((from-targetGoal)/(double)Math.Max(1,data.Move),0,1));
                    foreach(var (tag,targetKey,_) in TagFacts)c.SetBlackBoardDoubleValue(targetKey,tag!=ECrownUnitTag.None && (td.Tags&tag)!=0?1:0);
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
                    else foreach(var enemy in source.Enemies)if(enemy.Hp>0){var target=s.UnitById(enemy.Id);if(target!=null)candidates.Add(target);}
                    candidates.Sort((a,b)=>a.Id.CompareTo(b.Id));
                    int minRange=attack.MinRange,maxRange=attack.MaxRange;
                    foreach(var target in candidates)
                    {
                        options.Clear();
                        double leastRisk=double.MaxValue;
                        // Fortifications, scatter and healing can use a different target footprint.
                        bool checkRange=!healing && !attack.Definition.Scatter && CrownSettlementDefenseRules.ProtectingSite(s,u.Owner,target)==null;
                        var targetBody=CrownBoardRules.Footprint(target);
                        foreach(var cell in cells)
                        {
                            if(checkRange && !CrownAttackRules.InRange(new CrownUnitFootprint(cell,data).DistanceTo(targetBody),minRange,maxRange))continue;
                            if(!TryTacticalOption(source,u,target,attack,cell,out var option))continue;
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
                                    threats=ObjectPool<CrownThreatMap>.Alloc();
                                    threats.Read(s,source.Enemies);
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
                        double value=CrownAiScoring.Evaluate(c,row.TargetTask,"Tactics.Score");
                        if(row.CoordinateAttacks && value>-999)
                        {
                            if(!healing)
                            {
                                value+=FocusFire(source,u,target,best,openFormation)-leastRisk;
                                if(best.Survives && u.UnitId=="Goblin_Bat" && target.Hp*2<CrownBoardRules.UnitData(target).Hp)
                                    value+=100+120*best.KillProbability;
                                if(best.KillProbability<1 && u.Skills.Exists(skill=>skill.Id=="nomad-poison"))
                                {
                                    double remaining=Math.Max(0,target.Hp-best.TargetDamage+best.TargetShield);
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
                void ClearTargetFacts()
                {
                    foreach(string key in EmptyTargetFacts)c.SetBlackBoardDoubleValue(key,0);
                    foreach(var fact in TagFacts)c.SetBlackBoardDoubleValue(fact.targetKey,0);
                    c.SetBlackBoardDoubleValue("Tactics.Fact.ActorFatigued",actorFatigued?1:0);
                }
                ClearTargetFacts();
                double march=CrownAiScoring.Evaluate(c,row.MarchScoreTask,"Tactics.Score");
                targets.Add(new TacticalTarget{Unit=null,Attack=null,Score=march});
                uint targetRandom=TacticalSeed(s,u.Id,0x72u);
                var operation=s.Armies[u.Owner].Ai.AiCampaign?.Operations.Find(b=>b.Id==duty.OperationId);
                bool operationAdvancing=duty.Kind!=ECrownStrategicTask.None && (operation==null || operation.Active) &&
                    !CrownFrontOperations.AssemblyAreaContains(s,u,u.Cell) && !CrownAiStrategy.Arrived(s,u,u.Cell);
                double approachDecay=c.GetBlackBoardDoubleValue("Front.Config.BStarApproachDecay");
                while(true)
                {
                    bool retryingTarget=chosenTarget!=null;
                    int selected=-1;
                    if(targets.Count>0)
                    {
                        scores.Clear();
                        foreach(var target in targets)scores.Add(target.Score);
                        selected=Softmax(scores,c.GetBlackBoardDoubleValue("Tactics.Unit.TargetTemperature"),-999,ref targetRandom,retention:1);
                        if(selected<0){chosenTarget=null;chosenAttack=null;targetScore=0;}
                        if(selected>=0){chosenTarget=targets[selected].Unit;chosenAttack=targets[selected].Attack;targetScore=targets[selected].Score;}
                    }
                    else {chosenTarget=null;chosenAttack=null;targetScore=0;}
                    if(retryingTarget && chosenTarget==null)ClearTargetFacts();
                    options.Clear();scores.Clear();
                    CrownAttackProfile? selectedAttack=chosenAttack==null?null:new CrownAttackProfile(data,chosenAttack);
                    foreach(var cell in cells)
                    {
                        if(chosenTarget!=null)
                        {if(TryPlannedOption(chosenTarget,selectedAttack.Value,cell,out var option)){option.InRange=true;options.Add(option);}else options.Add(new TacticalOption{Cell=cell,InRange=false,Survives=true});}
                        else options.Add(new TacticalOption{Cell=cell,Survives=true,InRange=routes.HasMarch(cell)});
                    }
                    double bestRange=0;foreach(var option in options)bestRange=Math.Max(bestRange,option.Range);
                    for(int i=0;i<options.Count;i++)
                    {
                        var option=options[i];
                        // Keep option indices stable for the seeded choice, including rejected cells.
                        if(!option.InRange){scores.Add(-1000);continue;}
                        int to=Goal(option.Cell);double allies=0;int adjacentAllies=0;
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
                                // Position for next turn. Moving never replenishes the current shield.
                                formationShield=wall.EffectAmount*2;
                            }
                            int dx=Math.Max(0,Math.Max(other.Anchor.X-footprint.Right,footprint.Anchor.X-other.Right));
                            int dy=Math.Max(0,Math.Max(other.Anchor.Y-footprint.Bottom,footprint.Anchor.Y-other.Bottom));
                            if(dx<=1 && dy<=1 && !footprint.Overlaps(other))adjacentAllies++;
                        }
                        foreach(var enemy in source.Enemies)if(enemy.Hp>0 && enemy.Footprint.DistanceTo(footprint)<=1)adjacentEnemies++;
                        c.SetBlackBoardDoubleValue("Tactics.Fact.AdjacentEnemies",adjacentEnemies);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.CaptureObjectiveCell",captureDuty && footprint.Intersects(objective)?1:0);
                        int approachDistance=routes.At(option.Cell).DistancePlusOne-1;
                        c.SetBlackBoardDoubleValue("Tactics.Fact.BStarApproachDistance",approachDistance);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.BStarApproach",approachDistance>=0?Math.Pow(approachDecay,approachDistance):0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.OperationAdvancing",operationAdvancing?1:0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.AssemblyHolding",CrownFrontOperations.AssemblyHolding(s,u,option.Cell)?1:0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.HasTarget",chosenTarget!=null?1:0);c.SetBlackBoardDoubleValue("Tactics.Fact.Current",option.Cell.Equals(u.Cell)?1:0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.PositionGoalDistance",to);c.SetBlackBoardDoubleValue("Tactics.Fact.Progress",from-to);c.SetBlackBoardDoubleValue("Tactics.Fact.BestGoalDistance",bestGoal);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.Arrived",duty.Kind==ECrownStrategicTask.None?option.Cell.Equals(u.Cell)?1:0:CrownAiStrategy.Arrived(s,u,option.Cell)?1:0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.TargetDistance",option.Range);c.SetBlackBoardDoubleValue("Tactics.Fact.BestRange",bestRange);c.SetBlackBoardDoubleValue("Tactics.Fact.MaxRange",selectedAttack?.MaxRange??0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.Ranged",selectedAttack.HasValue && selectedAttack.Value.MaxRange>1?1:0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.Allies",allies);c.SetBlackBoardDoubleValue("Tactics.Fact.CounterDamage",option.Counter);
                        int moveDistance=u.Cell.Distance(option.Cell);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.PositionMoveDistance",moveDistance);c.SetBlackBoardDoubleValue("Tactics.Fact.PositionProximity",1d/(1+moveDistance));
                        c.SetBlackBoardDoubleValue("Tactics.Fact.AdjacentAllies",adjacentAllies);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.Armor",CrownCombatRules.Armor(s,u,option.Cell));c.SetBlackBoardDoubleValue("Tactics.Fact.Damage",option.Damage);c.SetBlackBoardDoubleValue("Tactics.Fact.Healing",option.Healing);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.Survives",option.Survives?1:0);
                        c.SetBlackBoardDoubleValue("Tactics.Fact.InRange",option.InRange?1:0);
                        double positionScore=CrownAiScoring.Evaluate(c,row.PositionTask,"Tactics.Score");
                        if(row.CoordinateAttacks && positionScore>-999)
                        {
                            positionScore+=option.Splash*18-Exposure(source,footprint,u,chosenTarget,option,allies,openFormation,actorFatigued);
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
                        scores.Add(positionScore);
                    }
                    if(options.Count==0 && selected>=0){targets.RemoveAt(selected);continue;}
                    uint positionRandom=TacticalSeed(s,u.Id,0x93u);
                    int choice=options.Count==0?-1:u.Moved?(scores[0]>=-999?0:-1):Softmax(scores,c.GetBlackBoardDoubleValue("Tactics.Unit.PositionTemperature"),-999,ref positionRandom);
                    if(choice<0 && chosenTarget!=null && selected>=0){targets.RemoveAt(selected);continue;}
                    double chosenPositionScore=choice<0?0:scores[choice];
                    var destination=choice<0?u.Cell:options[choice].Cell;
                    bool marchedIntention=chosenTarget==null && choice>=0;
                    // March is a competing intention. Only after its destination is fixed do we consider an opportunistic attack there.
                    if(chosenTarget==null && choice>=0)
                    {
                        // Only a real march can stand alone. At the origin choose an eligible attack or heal.
                        targets.Clear();scores.Clear();scores.Add(destination.Equals(u.Cell)?-1000:0);
                        foreach(string attackId in attackIds)
                        {
                            var attack=new CrownAttackProfile(data,attackId);candidates.Clear();
                            if(attack.Definition.IsHealing){foreach(var ally in source.TeamSupport)if(ally.Hp>0)candidates.Add(ally);}
                            else foreach(var enemy in source.Enemies){var e=s.UnitById(enemy.Id);if(e!=null && e.Hp>0)candidates.Add(e);}
                            foreach(var target in candidates)
                            {
                                if(!TryPlannedOption(target,attack,destination,out var option))continue;
                                TargetFacts(target,attack,option,formingAssembly && !KeepsAssemblyProgress(option.Cell),holdingCapture && !CrownBoardRules.Footprint(u,option.Cell).Intersects(objective));
                                double value=CrownAiScoring.Evaluate(c,row.AfterMarchAttackTask,"Tactics.Score");
                                targets.Add(new TacticalTarget{Unit=target,Attack=attackId,Score=value});scores.Add(value);
                            }
                        }
                        uint afterRandom=TacticalSeed(s,u.Id,0xb4u);
                        int after=Softmax(scores,c.GetBlackBoardDoubleValue("Tactics.Unit.TargetTemperature"),-999,ref afterRandom);
                        if(after>0){chosenTarget=targets[after-1].Unit;chosenAttack=targets[after-1].Attack;selectedAttack=new CrownAttackProfile(data,chosenAttack);}
                    }
                    var action=new CrownAction{Kind=CrownActionKind.Wait,Player=u.Owner,Revision=s.Revision,Unit=u.Id,Destination=destination};
                    if(chosenTarget!=null && choice>=0)
                    {
                        action.AttackId=chosenAttack;
                        action.Kind=selectedAttack.Value.Definition.IsHealing?CrownActionKind.Heal:selectedAttack.Value.Definition.Scatter?CrownActionKind.Scatter:CrownActionKind.Attack;
                        action.Target=action.Kind==CrownActionKind.Scatter?chosenTarget.Cell.Y*map.Width+chosenTarget.Cell.X:chosenTarget.Id;
                    }
                    action.Path=marchedIntention && routes.HasMarch(destination)?routes.At(destination).March:
                        (map.InBounds(destination)?routes.At(destination).Action:null)??CrownBoardRules.Path(s,u,destination);
                    if(action.Kind==CrownActionKind.Wait && tactics!=ECrownSquadTactics.PassiveAvoid &&
                        CrownSettlementDefenseRules.IsTarget(s,u,objective))
                    {
                        int bestCost=int.MaxValue;
                        foreach(var cell in cells)
                        {
                            var path=routes.At(cell).Action;
                            int cost=reachable[cell];
                            if(cost>=bestCost || CrownSettlementDefenseRules.AttackProblem(s,u,cell,objective,null,out var attack)!=null)continue;
                            bestCost=cost;action.Kind=CrownActionKind.AttackSettlementDefense;
                            action.Building=objective.Id;action.AttackId=attack.Value.Definition.Id;
                            action.Destination=cell;action.Path=path;
                        }
                        destination=action.Destination;
                    }
                    if(action.Kind==CrownActionKind.Wait && action.Path is not { Count: >0 })return null;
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
                if(threats!=null)threats.CollectToPool();
                validOptions.CollectToPool();testedTargets.CollectToPool();
                routes.CollectToPool();
                c.CollectToPool();cells.Clear();cells.CollectToPool();options.Clear();options.CollectToPool();targets.Clear();targets.CollectToPool();scores.Clear();scores.CollectToPool();attackIds.Clear();attackIds.CollectToPool();candidates.Clear();candidates.CollectToPool();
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
            TacticalOption option,CrownThreatMap threats)
        {
            var body=CrownBoardRules.Footprint(u,option.Cell);
            var stats=CrownBoardRules.UnitData(u);
            int armor=CrownCombatRules.Armor(c.State,u,option.Cell);
            var incoming=new CrownAiPressure();
            incoming.Add(option.Counter,option.CounterTags);
            for(int row=0;row<c.Enemies.Count;row++)
            {
                var e=c.Enemies[row];
                if(e.Hp<=0 || !threats.Intersects(row,body))continue;
                double damage=CrownAiObservation.ExpectedGroupDamage(e,stats,armor,0,u.Hp,out var tags);
                if(e.Id==target.Id)damage*=1-option.KillProbability;
                incoming.Add(damage*(body.DistanceTo(e.Footprint)<=e.MaxRange?1:.75),tags);
            }
            double pressure=incoming.Total,hp=u.Hp+incoming.Protection(u);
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
            double hp=(double)target.Hp+best.TargetShield;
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
            CrownUnitState target,TacticalOption option,double support,bool openFormation,bool actorFatigued)
        {
            var incoming=new CrownAiPressure();
            double nextAttack=0;
            double contact=0;
            var data=CrownBoardRules.UnitData(u);
            int maxRange=data.MaxRange,move=data.Move;
            bool breath=u.Skills.Exists(skill=>skill.Id=="northern-frost-breath");
            bool simplePressure=openFormation && !breath && !actorFatigued && u.PhysicalBarrier==0 && u.MagicalBarrier==0;
            int armor=CrownCombatRules.Armor(c.State,u,body.Anchor);
            foreach(var enemy in c.Enemies)
            {
                if(enemy.Hp<=0 || enemy.Attack<=0)continue;
                int gap=body.DistanceTo(enemy.Footprint);
                if(gap<=maxRange+move)
                {
                    double opportunity=enemy.MaxRange>1?80:45;
                    if(gap<=maxRange)opportunity+=50;
                    if(target?.Id==enemy.Id)opportunity*=1-option.KillProbability;
                    nextAttack=Math.Max(nextAttack,opportunity);
                }
                int reach=enemy.Move+enemy.MaxRange;
                // Close to effective range and screen friendly shooters against approaching melee.
                if(gap<=maxRange && target?.Id!=enemy.Id)contact+=enemy.MaxRange>1?2:1;
                if(gap>reach)continue;
                double chance=gap<=enemy.MaxRange ? 1 : gap==reach ? .48 : .76;
                if(target?.Id==enemy.Id)chance*=1-option.KillProbability;
                if(simplePressure)
                    incoming.Add(chance*Math.Max(3,enemy.Attack-armor)*Math.Max(1,enemy.Strikes),ECrownAttackTag.None);
                else
                {
                    int damage=CrownAiObservation.ExpectedGroupDamage(enemy,data,armor,0,u.Hp,out var tags);
                    incoming.Add(chance*damage,tags);
                }
            }
            double pressure=incoming.Total,durability=Math.Max(12,u.Hp+incoming.Protection(u));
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
            if(openFormation)return Math.Min(240,(target==null?60:maxRange>1?150:70)*risk)-nextAttack-12*Math.Min(4,support);
            double scale=target==null?60:maxRange>1?160:65;
            return Math.Min(220,scale*risk)-nextAttack-24*Math.Min(4,support)-30*Math.Min(4,contact);
        }

        private static int ShieldAgainst(CrownUnitState target,CrownAttackProfile attack)
            =>checked(target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags));

        private static bool TryTacticalOption(TaskContextCrownAi c,CrownUnitState u,CrownUnitState target,CrownAttackProfile attack,CrownCell cell,out TacticalOption option)
        {
            option=new TacticalOption{Cell=cell,Range=CrownBoardRules.Distance(u,cell,target),Survives=true,
                TargetShield=attack.Definition.IsHealing?target.Shield:ShieldAgainst(target,attack)};
            var s=c.State;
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
                        option.TargetDamage=Math.Min((double)target.Hp+option.TargetShield,CrownAiObservation.ExpectedGroupDamage(CrownBoardRules.UnitData(u),enemy,attack.Definition.Id))*(1-miss);
                        // Scatter samples cells without replacement and hits each unit at most once.
                        option.KillProbability=(1-miss)*CrownCombatRules.KillProbability(s,u,target,attack.Definition.Id,1);
                    }
                }
                return option.Damage>0;
            }
            // Cells already have a validated path. Read the current facts once per option,
            // without moving units, spending buffs, rolling damage or replaying individual hits.
            if(CrownCombatRules.AttackProblem(s,u,cell,target,attack.Definition.Id,out var weapon)!=null)return false;
            var site=CrownSettlementDefenseRules.ProtectingSite(s,u.Owner,target);
            if(site!=null)
            {
                var defense=CrownBoardRules.Building(s,site.Id);
                var siege=ObjectPool<CrownAttackData>.Alloc();
                try
                {
                    siege.BuildForSettlementDefense(weapon.Value,defense.Defense,defense.MaxDefense);
                    option.Damage=Math.Min(defense.Defense,ExpectedGroup(siege,siege.Strikes));
                    return option.Damage>0;
                }
                finally{siege.CollectToPool();}
            }
            option.DirectAttack=true;
            var damage=CrownAttackData.CreateForTarget(s,u,target,attack,origin:cell);
            try
            {
                int strikes=damage.Strikes-(CrownBuffRules.HasMeleeGuard(s,target,attack.EffectiveTags)?1:0);
                double health=(double)target.Hp+option.TargetShield;
                option.TargetDamage=Math.Min(health,ExpectedGroup(damage,strikes));
                option.Kill=option.TargetDamage>=health?1:0;
                option.KillProbability=CrownCombatRules.KillProbability(damage.Minimum,damage.Maximum,strikes,
                    target.Hp,option.TargetShield,damage.Bonus,damage.Armor,0,damage.Reduction,damage.RollInfo.Mode);
            }
            finally{damage.CollectToPool();}
            var chain=CrownCombatRules.MagicAttackChain(s,u,attack);
            if(chain.Enabled)option.Splash=ChainDamage(s,u,target,attack,cell,chain);
            option.Damage=option.TargetDamage+option.Splash;
            if(option.KillProbability<1 && CrownAttackRules.Available(s,target,(int)option.Range,counter:true,scatter:false) is CrownAttackProfile counter)
            {
                var incoming=CrownAttackData.Create(counter,attack.Unit,CrownCombatRules.Armor(s,u,cell),
                    CrownAttackData.TerrainMask(s,u,cell),u.Hp,counter:true);
                try
                {
                    int strikes=incoming.Strikes-(CrownBuffRules.HasMeleeGuard(s,u,counter.EffectiveTags)?1:0);
                    double health=(double)u.Hp+ShieldAgainst(u,counter);
                    int retaliation=ExpectedGroup(incoming,strikes);
                    option.CounterTags=counter.EffectiveTags;
                    option.Counter=Math.Min(health,retaliation)*(1-option.KillProbability);
                    option.Survives=option.KillProbability>=.5 || retaliation<health;
                }
                finally{incoming.CollectToPool();}
            }
            return option.Damage>0;
        }
        private static int ExpectedGroup(CrownAttackData data,int strikes)
            =>CrownCombatRules.ExpectedDamage(data.Minimum,data.Maximum,data.Bonus,data.Armor,
                data.Counter?data.Profile.Unit.CounterDamageReduction:0,data.Reduction,data.RollInfo.Mode,strikes);

        private static double ChainDamage(CrownBattleState state,CrownUnitState actor,CrownUnitState first,
            CrownAttackProfile attack,CrownCell origin,CrownSkillChainSpec chain)
        {
            var visited=SimplePool<HashSet<int>>.Alloc();visited.Clear();
            try
            {
                double total=0;visited.Add(first.Id);
                var source=CrownBoardRules.Footprint(first);
                while(visited.Count<chain.MaxTargets)
                {
                    var next=CrownSkillChainRules.Next(state,actor,chain,source,visited);
                    if(next==null)break;
                    visited.Add(next.Id);source=CrownBoardRules.Footprint(next);
                    if(CrownBuffRules.HasMeleeGuard(state,next,attack.EffectiveTags))continue;
                    var hit=CrownAttackData.CreateForTarget(state,actor,next,attack,origin:origin);
                    try{total+=Math.Min((double)next.Hp+ShieldAgainst(next,attack),hit.ExpectedDamage);}
                    finally{hit.CollectToPool();}
                }
                return total;
            }
            finally{visited.Clear();visited.CollectToPool();}
        }
    }
}
