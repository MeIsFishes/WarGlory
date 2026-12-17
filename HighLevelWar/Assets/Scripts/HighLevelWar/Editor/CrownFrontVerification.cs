#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownFrontVerification
    {
        public static string RunImmediateReuse()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            const string key="CrownVerifyImmediateReuse",child="CrownVerifyImmediateChild";
            TaskGroupInfo Tree(TaskValueInfo leaf)
            {
                var tree=TaskApi.CreateTaskInfo<TaskContextCrownAi>(0);
                var root=new TaskValueInfo{FullTypeName=typeof(TaskBtRoot).FullName};
                root.AddFieldInfo(TaskBtRoot.EField.Tasks,new List<int>{1});
                tree.TaskInfos.Add(0,root);tree.TaskInfos.Add(1,leaf);
                return tree;
            }
            TaskGroupInfo Numeric(double scale)
            {
                var leaf=new TaskValueInfo{FullTypeName=typeof(TaskOnceBlackboardNumber).FullName};
                leaf.AddFieldInfo(TaskOnceBlackboardNumber.EField.Key,"out");
                leaf.AddFieldInfo(TaskOnceBlackboardNumber.EField.Value,ETaskFieldValueSource.Blackboard,"input");
                leaf.AddFieldInfo(TaskOnceBlackboardNumber.EField.Scale,scale);
                return Tree(leaf);
            }
            var nested=new TaskValueInfo{FullTypeName=typeof(TaskOnceRunImmediate).FullName};
            nested.AddFieldInfo(TaskOnceRunImmediate.EField.TaskKey,child);
            var a=TaskApi.CreateContext<TaskContextCrownAi>();var b=TaskApi.CreateContext<TaskContextCrownAi>();
            void Check(TaskContextCrownAi c,double input,double expected)
            {
                c.SetBlackBoardDoubleValue("input",input);
                if(TaskApi.RunImmediate(key,c)!=ETaskRunState.Succeeded || c.GetBlackBoardDoubleValue("out")!=expected)
                    throw new InvalidOperationException("Stale immediate graph, context or slot");
            }
            try
            {
                b.SetBlackBoardDoubleValue("padding",99);
                TaskApi.RegisterTask(key,Tree(nested));TaskApi.RegisterTask(child,Numeric(2));
                Check(a,3,6);Check(b,4,8);Check(a,5,10);
                TaskApi.RegisterTask(child,Numeric(3));Check(b,5,15);
                var ordinary=TaskApi.CreateTask(key,a);
                try{Check(b,6,18);}
                finally{ordinary.CollectToPool();}
                TaskApi.RegisterTask(child,Tree(nested));
                bool recursion=false;
                try{TaskApi.RunImmediate(key,a);}
                catch(InvalidOperationException e) when(e.Message.Contains("Recursive immediate")){recursion=true;}
                if(!recursion)throw new InvalidOperationException("Recursive immediate execution was accepted");
                TaskApi.RegisterTask(child,Tree(new TaskValueInfo{FullTypeName=typeof(TaskTimeline).FullName}));
                bool rejected=false;
                try{TaskApi.RunImmediate(key,b);}
                catch(InvalidOperationException e) when(e.Message.Contains("Non-immediate node")){rejected=true;}
                if(!rejected)throw new InvalidOperationException("Validation survived incompatible re-registration");
                TaskApi.RegisterTask(child,Numeric(4));Check(a,7,28);
                var dynamicLeaf=new TaskValueInfo{FullTypeName=typeof(TaskOnceRunImmediate).FullName};
                dynamicLeaf.AddFieldInfo(TaskOnceRunImmediate.EField.TaskKey,ETaskFieldValueSource.Blackboard,"child");
                TaskApi.RegisterTask(key,Tree(dynamicLeaf));
                a.SetBlackBoardObjectValue("child",child);
                Check(a,3,12);
                if(TaskApi.RunImmediate(key,b)!=ETaskRunState.Failed)throw new InvalidOperationException("Leaked dynamic key");
                b.SetBlackBoardObjectValue("child",key);
                recursion=false;
                try{TaskApi.RunImmediate(key,b);}
                catch(InvalidOperationException e) when(e.Message.Contains("Recursive immediate")){recursion=true;}
                if(!recursion)throw new InvalidOperationException("Recursive direct leaf was accepted");
                b.SetBlackBoardObjectValue("child",child);Check(b,5,20);
                VerifyEventDispatch();
                return "PASS immediate contexts, graph replacement, ordinary task isolation, recursion, recovery and event dispatch";
            }
            finally{a.CollectToPool();b.CollectToPool();}
        }

        private static void VerifyEventDispatch()
        {
            const string key="CrownVerifyEvents",ok="CrownVerifyEventsOk",fail="CrownVerifyEventsFail";
            TaskGroupInfo Effect(bool succeeds)
            {
                var tree=TaskApi.CreateTaskInfo<TaskContextCrownBuff>(9);
                tree.CreateTaskValueInfo<TaskBtRoot>(9).AddFieldInfo(TaskBtRoot.EField.Tasks,new List<int>{4});
                if(succeeds)tree.CreateTaskValueInfo<TaskNodeSequence>(4);
                else tree.CreateTaskValueInfo<TaskOnceRunImmediate>(4);
                return tree;
            }
            TaskGroupInfo Events(CrownCombatEventKind kind,bool dynamic)
            {
                var tree=TaskApi.CreateTaskInfo<TaskContextCrownBuff>(7);
                tree.CreateTaskValueInfo<TaskOnceCrownDispatchCombatEvent>(3);
                var listener=tree.CreateTaskValueInfo<TaskOnceCrownListenCombatEvent>(8);
                listener.AddFieldInfo(TaskOnceCrownListenCombatEvent.EField.Event,ETaskFieldValueSource.Value,kind.ToString());
                listener.AddFieldInfo(TaskOnceCrownListenCombatEvent.EField.EffectTask,
                    dynamic?ETaskFieldValueSource.Blackboard:ETaskFieldValueSource.Value,dynamic?"effect":ok);
                tree.CreateTaskValueInfo<TaskNodeSequence>(2).AddFieldInfo(TaskNodeSequence.EField.Tasks,new List<int>{8,3});
                tree.CreateTaskValueInfo<TaskBtRoot>(7).AddFieldInfo(TaskBtRoot.EField.Tasks,new List<int>{2});
                return tree;
            }
            void Run(string effect,bool shouldFail)
            {
                var c=TaskApi.CreateContext<TaskContextCrownBuff>();
                try
                {
                    c.SetBlackBoardObjectValue("effect",effect);
                    if(TaskApi.RunImmediate(key,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Event sequence failed");
                    if(shouldFail)throw new InvalidOperationException("Expected failing event response");
                }
                catch(InvalidOperationException e) when(shouldFail && e.Message.StartsWith("Buff effect graph failed: ",StringComparison.Ordinal)){}
                finally{c.CollectToPool();}
            }
            // A fresh buff context defaults to AttackCompleted. Change definitions after warm-up.
            TaskApi.RegisterTask(ok,Effect(true));TaskApi.RegisterTask(fail,Effect(false));
            TaskApi.RegisterTask(key,Events(CrownCombatEventKind.AttackCompleted,false));
            Run(ok,false);Run(ok,false);
            TaskApi.RegisterTask(ok,Effect(false));Run(ok,true);
            TaskApi.RegisterTask(key,Events(CrownCombatEventKind.AttackStarted,false));
            Run(ok,false);Run(ok,false);
            TaskApi.RegisterTask(ok,Effect(true));
            TaskApi.RegisterTask(key,Events(CrownCombatEventKind.AttackCompleted,true));
            Run(ok,false);Run(fail,true);Run(ok,false);
        }

        public static string RunProjectedFrontMaps()
        {
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();var rows=new List<string>();
            void Check(bool ok,string name){rows.Add((ok?"PASS ":"FAIL ")+name);if(!ok)throw new InvalidOperationException(name);}
            var method=typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers").GetMethod("FrontNeutral",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            bool Front(CrownBattleState s,CrownBuildingDefinition b)=>(bool)method.Invoke(null,new object[]{s,b});
            try
            {
                foreach(string id in new[]{"forest-ridges","anse-islands"})
                {
                    var battle=ObjectPool<CrownBattleComponent>.Alloc();
                    try
                    {
                        battle.State=CrownRulesVerification.CreateBattle(StandardInput(id,"empire-baron","republic-consul",20261105));
                        var s=battle.State;int fronts=0,rears=0;
                        for(int player=0;player<2;player++)
                        {
                            s.CurrentPlayer=player;
                            for(int i=0;i<s.ActiveMap.Buildings.Count;i++)
                            {
                                if(s.Buildings[i].Owner!=-1)continue;
                                var site=s.ActiveMap.Buildings[i];bool front=Front(s,site);
                                if(front)fronts++;else rears++;
                                if(id=="forest-ridges")Check(front,id+" player="+player+" neutral="+site.Id+" is a projected frontline");
                            }
                        }
                        Check(fronts>0,id+" identifies projected frontline neutral sites");
                        Check(id=="forest-ridges"?rears==0:rears>0,id+" expected rear/front map distinction");
                    }
                    finally{battle.CollectToPool();}
                }
                var state=new CrownBattleState{Armies=new[]{new CrownArmyState(),new CrownArmyState(),new CrownArmyState()},
                    ActiveMap=new CrownMapDefinition{Id="all-ai-front-projection",Width=32,Height=9},MapId="all-ai-front-projection"};
                for(int p=0;p<3;p++){state.Armies[p].Info.Control=CrownPlayerControl.RoleAi;state.Armies[p].Info.RoleId="empire-baron";state.Armies[p].Info.Team=p;}
                foreach(var b in new[]{new CrownBuildingDefinition{Id="home",Owner=0,Anchor=new CrownCell(2,4)},new CrownBuildingDefinition{Id="rear",Anchor=new CrownCell(5,4)},new CrownBuildingDefinition{Id="buffer",Owner=0,Anchor=new CrownCell(9,4)},new CrownBuildingDefinition{Id="front",Anchor=new CrownCell(14,4)},new CrownBuildingDefinition{Id="enemy",Owner=1,Anchor=new CrownCell(24,4)},new CrownBuildingDefinition{Id="third",Owner=2,Anchor=new CrownCell(29,4)}})
                {state.ActiveMap.Buildings.Add(b);state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner});}
                var rear=state.ActiveMap.Buildings[1];
                Check(!Front(state,rear),"rear starts behind friendly merged routes");
                var unit=ObjectPool<CrownUnitState>.Alloc();
                try
                {
                    unit.Id=1;unit.Owner=2;unit.UnitId="Empire_PeasantLevy";unit.Hp=18;unit.Strategy.Kind=ECrownStrategicTask.Capture;unit.Strategy.TargetBuilding="rear";state.Units.Add(unit);
                    Check(Front(state,rear),"third AI's dispatched force participates in the global projection");
                    state.Armies[2].Info.Team=0;
                    Check(!Front(state,rear),"allied third AI does not create an opposing frontier");
                    state.Armies[2].Info.Team=2;unit.Hp=0;
                    Check(!Front(state,rear),"dead dispatched force no longer projects ownership");
                }
                finally{state.Units.Clear();unit.CollectToPool();}
                return "PASS "+rows.Count+" global projected front checks";
            }
            finally{File.WriteAllLines("AutoDoc/Temp/2026-11-05-FrontNeutral-Projection.txt",rows);}
        }

        public static string RunFrontNeutralCommitment()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){records.Add((ok?"PASS ":"FAIL ")+name);if(!ok)throw new InvalidOperationException(name);}
            var type=typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers");
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            object Call(string name,params object[] args)=>type.GetMethod(name,flags).Invoke(null,args);
            try
            {
                foreach(string role in new[]{"republic-mayor","republic-consul","empire-baron"})
                {
                    var battle=ObjectPool<CrownBattleComponent>.Alloc();
                    try
                    {
                        var map=new CrownMapDefinition{Id="front-neutral-"+role,Width=30,Height=12};
                        map.Buildings.Add(new CrownBuildingDefinition{Id="home",Owner=0,Headquarters=true,Anchor=new CrownCell(2,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="rear",Anchor=new CrownCell(5,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="front",Anchor=new CrownCell(14,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="screen",Anchor=new CrownCell(18,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Owner=1,Headquarters=true,Anchor=new CrownCell(24,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="buffer",Owner=0,Anchor=new CrownCell(9,4)});
                        var s=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,InitialSeed=20261105};battle.State=s;
                        s.Armies[0].Info.RoleId=role;s.Armies[0].Info.Faction=CrownSetupRules.Role(role).Faction;s.Armies[0].Info.Control=CrownPlayerControl.RoleAi;s.Armies[0].Info.Team=0;s.Armies[0].Info.OwnTurn=1;
                        s.Armies[1].Info.Team=1;
                        foreach(var b in map.Buildings)s.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=1});
                        CrownResourceRules.Initialize(s);
                        CrownUnitState Unit(CrownCell cell)
                        {var u=ObjectPool<CrownUnitState>.Alloc();u.Id=s.NextUnitId++;u.Owner=0;u.UnitId="Empire_PeasantLevy";u.Cell=cell;u.Hp=CrownBoardRules.UnitData(u).Hp;s.Units.Add(u);return u;}
                        var guard=Unit(new CrownCell(2,4));Unit(new CrownCell(5,3));Unit(new CrownCell(12,4));Unit(new CrownCell(13,5));Unit(new CrownCell(10,8));
                        bool Front(string target)=>(bool)Call("FrontNeutral",s,map.Buildings.Find(b=>b.Id==target));
                        Check(!Front("rear") && Front("front"),role+" distinguishes interior and frontier on merged settlement routes");
                        var br=s.Armies[0].Ai.AiPlan.Points;
                        Call("PlanPoints",s,br);
                        var rear=br.Points.Find(pt=>pt.Id=="N:rear");var front=br.Points.Find(pt=>pt.Id=="N:front");
                        Check(rear!=null && !rear.Front && rear.Desired==0,role+" rear has no minimum power requirement");
                        Check(front!=null && front.Front && front.Desired>=175,role+" frontier retains minimum power");
                        var rearArmy=s.Units.FindAll(u=>u.Strategy.Kind==ECrownStrategicTask.Capture && u.Strategy.TargetBuilding=="rear");
                        var frontArmy=s.Units.FindAll(u=>u.Strategy.Kind==ECrownStrategicTask.Capture && u.Strategy.TargetBuilding=="front");
                        Check(rearArmy.Count==1,role+" sends only one unit to the rear objective");
                        Check(frontArmy.Count>=2,role+" reinforces the front objective beyond one levy");
                        Check(!(bool)Call("NeutralNeedsReinforcement",s,rear),role+" occupied rear commitment does not recruit extra units");
                        var spare=Unit(new CrownCell(9,8));
                        Call("Assign",s,br,spare,new CrownAiStrategicPoint{Id="route:rear",Target="rear",Cell=rear.Cell,Front=true,Desired=1000});
                        Check(spare.Strategy.TargetBuilding!="rear",role+" island-route assignment cannot add a second rear capturer");

                        var produced=Unit(new CrownCell(3,8));Call("Assign",s,br,produced,front);
                        Check(br.Members.Find(m=>m.Unit==produced.Id).Neutral=="front",role+" produced capture unit is registered in neutral memory");
                        var legacy=frontArmy[0];br.Members.Find(m=>m.Unit==legacy.Id).Neutral=null;
                        guard.Hp=0;
                        for(int i=0;i<5;i++)
                        {
                            s.Armies[0].Info.OwnTurn++;Call("PlanPoints",s,br);
                            Check(produced.Strategy.Kind==ECrownStrategicTask.Capture && produced.Strategy.TargetBuilding=="front" &&
                                legacy.Strategy.Kind==ECrownStrategicTask.Capture && legacy.Strategy.TargetBuilding=="front",role+" keeps en-route capture troops across turn "+i);
                        }
                        Check(br.Members.Find(m=>m.Unit==legacy.Id).Neutral=="front",role+" restores legacy strategy-only capture memory");
                        s.Buildings[3].Owner=0;
                        Check(!Front("front"),role+" advancing friendly ownership moves the old objective into the rear");
                        s.Armies[0].Info.OwnTurn++;Call("PlanPoints",s,br);
                        Check(produced.Strategy.TargetBuilding=="front",role+" frontier changes do not withdraw an active capture force");
                        s.Buildings[2].Owner=0;s.Armies[0].Info.OwnTurn++;Call("PlanPoints",s,br);
                        Check(br.Members.Find(m=>m.Unit==produced.Id).Neutral==null,role+" captured objective releases its commitment normally");
                    }
                    finally{battle.CollectToPool();}
                }
                return "PASS "+records.Count+" front neutral commitment checks";
            }
            finally{File.WriteAllLines("AutoDoc/Temp/2026-11-05-FrontNeutral-Verification.txt",records);}
        }

        public static string RunCaptureCommitment()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){records.Add((ok?"PASS ":"FAIL ")+name);if(!ok)throw new InvalidOperationException(name);}
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var planner=typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers");
            try
            {
                var map=new CrownMapDefinition{Id="capture-commitment",Width=22,Height=12};
                map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Anchor=new CrownCell(2,4)});
                var site=new CrownBuildingDefinition{Id="neutral",Anchor=new CrownCell(6,4)};
                site.Members.AddRange(new[]{new CrownCell(7,4),new CrownCell(6,5),new CrownCell(7,5)});map.Buildings.Add(site);
                map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Anchor=new CrownCell(10,4)});
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready,InitialSeed=20261105,RandomState=20261105};battle.State=s;
                for(int p=0;p<2;p++)
                {var a=s.Armies[p];a.Info.Team=p;a.Info.RoleId="empire-baron";a.Info.Faction=CrownFaction.Empire;a.Info.Control=CrownPlayerControl.RoleAi;a.Info.OwnTurn=1;}
                foreach(var b in map.Buildings)s.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=1});
                CrownResourceRules.Initialize(s);
                CrownUnitState Unit(int owner,CrownCell cell)
                {var u=ObjectPool<CrownUnitState>.Alloc();u.Id=s.NextUnitId++;u.Owner=owner;u.Cell=cell;u.UnitId="Empire_PeasantLevy";u.Hp=CrownBoardRules.UnitData(u).Hp;s.Units.Add(u);return u;}
                var home=Unit(0,new CrownCell(2,4));var first=Unit(0,site.Anchor);var second=Unit(0,new CrownCell(7,5));
                var enemy=Unit(1,new CrownCell(10,4));var neutral=Unit(-1,new CrownCell(15,8));
                var lookup=new CrownBattleState();
                lookup.Units.AddRange(new[]{first,second});
                Check(lookup.UnitById(first.Id)==first && lookup.UnitById(home.Id)==null,"unit ID lookup with gap");
                lookup.Units.Reverse();
                Check(lookup.UnitById(second.Id)==second && lookup.UnitById(first.Id)==first,"unit ID lookup after reorder");
                lookup.Units[0]=home;
                Check(lookup.UnitById(home.Id)==home && lookup.UnitById(second.Id)==null,"same-size roster replacement");
                lookup.Units.RemoveAt(0);
                Check(lookup.UnitById(first.Id)==first && lookup.UnitById(home.Id)==null,"unit ID removal");
                var sparse=ObjectPool<CrownUnitState>.Alloc();
                try
                {
                    sparse.Id=int.MaxValue;lookup.Units.Add(sparse);
                    Check(lookup.UnitById(sparse.Id)==sparse,"sparse ID does not allocate an ID-sized array");
                }
                finally{lookup.Units.Clear();sparse.CollectToPool();}
                var building=s.Buildings[1];
                CrownActionRules.SettleVillageCapture(s);
                Check(building.CapturePoints==1 && building.CaptureOwner==0,"turn start advances once with friendly residents");
                first.Cell=new CrownCell(6,5);CrownActionRules.RefreshVillagePresence(s);
                Check(building.CapturePoints==1,"moving between settlement cells preserves progress");
                Check(second.CaptureProgress==1,"all friendly residents share building progress");
                first.Cell=new CrownCell(4,5);second.Cell=new CrownCell(4,6);CrownActionRules.RefreshVillagePresence(s);
                Check(building.CapturePoints==1,"mid-turn empty settlement preserves progress");
                first.Cell=site.Anchor;second.Cell=new CrownCell(7,5);CrownActionRules.SettleVillageCapture(s);
                Check(building.CapturePoints==2,"leaving then returning before turn start continues progress");
                enemy.Cell=new CrownCell(7,4);CrownActionRules.RefreshVillagePresence(s);CrownActionRules.SettleVillageCapture(s);
                Check(building.CapturePoints==2 && building.CaptureOwner==0,"enemy and friendly coexistence freezes progress");
                enemy.Cell=new CrownCell(10,4);neutral.Cell=new CrownCell(7,4);CrownActionRules.SettleVillageCapture(s);
                Check(building.CapturePoints==2,"neutral guards also freeze progress");
                neutral.Cell=new CrownCell(15,8);first.Hp=0;CrownActionRules.RefreshVillagePresence(s);
                Check(building.CapturePoints==2 && second.CaptureProgress==2,"replacement resident retains progress after first capturer dies");
                CrownActionRules.SettleVillageCapture(s);
                Check(building.Owner==0 && building.CapturePoints==0,"remaining resident completes capture through official settlement");
                building.Owner=-1;building.CaptureOwner=0;building.CapturePoints=2;second.Cell=new CrownCell(4,6);s.CurrentPlayer=1;
                CrownActionRules.RefreshVillagePresence(s);Check(building.CapturePoints==2,"presence refresh never clears empty building progress");
                CrownActionRules.SettleVillageCapture(s);Check(building.CapturePoints==0 && building.CaptureOwner==-1,"turn start clears an empty settlement");s.CurrentPlayer=0;
                first.Hp=CrownBoardRules.UnitData(first).Hp;first.Cell=site.Anchor;
                first.Strategy.Kind=ECrownStrategicTask.Capture;first.Strategy.TargetBuilding=site.Id;
                second.Cell=new CrownCell(5,6);second.Strategy.Clear();
                var br=s.Armies[0].Ai.AiPlan.Points;
                planner.GetMethod("PlanPoints",flags).Invoke(null,new object[]{s,br});
                var point=br.Points.Find(pt=>pt.Id=="N:neutral");
                Check(point!=null && point.Desired==175,"neutral objective uses the fixed minimum capture commitment");
                Check(first.Strategy.TargetBuilding==site.Id && second.Strategy.TargetBuilding==site.Id,"two levy-strength units remain committed to the same objective");
                second.Cell=new CrownCell(7,5);CrownActionRules.RefreshVillagePresence(s);
                Check(CrownBoardRules.Footprint(first).Intersects(site) && CrownBoardRules.Footprint(second).Intersects(site),"committed units can occupy settlement cells simultaneously");

                var context=TaskApi.CreateContext<TaskContextCrownAi>();
                try
                {
                    context.Initialize(s);
                    var row=CrownSetupRules.Role(s.Armies[0].Info.RoleId).Tactics.Unit(first.UnitId);
                    context.ApplyBlackBoardInjection(row.Blackboard);
                    double Evaluate(string task,string fact,double value)
                    {
                        context.SetBlackBoardDoubleValue("Tactics.Score",0);
                        context.SetBlackBoardDoubleValue(fact,value);
                        if(TaskApi.RunImmediate(task,context)!=ETaskRunState.Succeeded)throw new InvalidOperationException(task);
                        return context.GetBlackBoardDoubleValue("Tactics.Score");
                    }
                    const string direction="AiStrategicTargetDirectionScore",leave="Tactics.Fact.TargetLeavesCaptureSite";
                    Check(Evaluate(direction,leave,1)-Evaluate(direction,leave,0)==-120,"leaving capture site penalizes the target");
                    const string shield="Tactics.Fact.TargetShield",tired="Tactics.Fact.TargetFatigued",near="Tactics.Fact.TargetNearFatigue";
                    double baseScore=Evaluate(direction,shield,0);
                    Check(Evaluate(direction,shield,8)==baseScore-4 && Evaluate(direction,shield,50)==baseScore-10,
                        "remaining effective shield reduces target priority with a cap");
                    Evaluate(direction,shield,0);
                    Check(Evaluate(direction,near,1)==baseScore+4,"a target one round from fatigue gets focus priority");
                    Evaluate(direction,near,0);
                    Check(Evaluate(direction,tired,1)==baseScore+8,"an exhausted target gets higher priority");
                    Evaluate(direction,tired,0);
                    const string fatigue="Tactics.Fact.ActorFatigued";
                    context.SetBlackBoardDoubleValue("Tactics.Fact.AdjacentEnemies",2);
                    Check(Evaluate("AiFrontPositionFactors",fatigue,1)-Evaluate("AiFrontPositionFactors",fatigue,0)==-16,
                        "fatigue discourages landing next to multiple enemies");
                    context.SetBlackBoardDoubleValue("Tactics.Fact.AdjacentEnemies",0);
                    const string capture="Tactics.Fact.CaptureObjectiveCell";
                    context.SetBlackBoardDoubleValue("Tactics.Fact.InRange",1);
                    Check(Evaluate(row.PositionTask,capture,1)-Evaluate(row.PositionTask,capture,0)==120,"capture cell receives the position bonus");
                }
                finally{context.CollectToPool();}
                var next=typeof(CrownAiPlanner).GetMethod("NextPointAction",flags);
                CrownAction Decide()=>(CrownAction)next.Invoke(null,new object[]{s});
                home.Moved=first.Moved=second.Moved=true;
                Check(Decide().Kind==CrownActionKind.EndTurn && !first.Acted && !second.Acted,
                    "units without actions leave their action flags alone and end the turn");
                enemy.Cell=new CrownCell(8,5);s.Revision++;
                var attack=Decide();
                Check(attack.Kind==CrownActionKind.Attack && attack.Unit==second.Id && attack.Target==enemy.Id,
                    "a later unit can attack from its cell after earlier units have no action");
                var wait=new CrownAction{Kind=CrownActionKind.Wait,Player=0,Unit=first.Id,Revision=s.Revision,
                    Destination=first.Cell,Path=new List<CrownCell>()};
                Check(CrownActionRules.Execute(s,wait)==null && first.Acted,"explicit stationary wait remains a legal command");
                return "PASS "+records.Count+" capture commitment checks";
            }
            finally{battle.CollectToPool();File.WriteAllLines("AutoDoc/Temp/2026-11-05-CaptureCommitment-Verification.txt",records);}
        }

        public static string RunNeutralUpgradePriority()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){records.Add((ok?"PASS ":"FAIL ")+name);if(!ok)throw new InvalidOperationException(name);}
            var type=typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers");
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            object Call(string name,params object[] args)=>type.GetMethod(name,flags).Invoke(null,args);
            try
            {
                foreach(string id in new[]{"republic-mayor","republic-consul","empire-baron"})
                {
                    var battle=ObjectPool<CrownBattleComponent>.Alloc();
                    var context=TaskApi.CreateContext<TaskContextCrownAi>();
                    try
                    {
                        var role=CrownSetupRules.Role(id);
                        var map=new CrownMapDefinition{Id="neutral-upgrade-"+id,Width=22,Height=12};
                        map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Anchor=new CrownCell(2,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Anchor=new CrownCell(6,4)});
                        map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Anchor=new CrownCell(20,4)});
                        var s=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,InitialSeed=20261105};battle.State=s;
                        var army=s.Armies[0];army.Info.RoleId=id;army.Info.Faction=role.Faction;army.Info.Control=CrownPlayerControl.RoleAi;army.Info.Team=0;army.Info.OwnTurn=1;
                        s.Armies[1].Info.Team=1;
                        foreach(var b in map.Buildings)s.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=1});
                        CrownResourceRules.Initialize(s);context.Initialize(s);
                        CrownUnitState Unit(int owner,int hp,CrownCell cell)
                        {
                            var u=ObjectPool<CrownUnitState>.Alloc();u.Id=s.NextUnitId++;u.Owner=owner;u.Hp=hp;u.UnitId="Empire_Spearman";u.Cell=cell;s.Units.Add(u);return u;
                        }
                        var guard=Unit(-1,4,new CrownCell(7,4));
                        var sent=Unit(0,8,new CrownCell(5,4));
                        sent.Strategy.Kind=ECrownStrategicTask.Capture;sent.Strategy.TargetBuilding="neutral";
                        double Shortage()=>(double)Call("NeutralCaptureShortage",s);
                        Check(Shortage()>0,id+" below guard ratio has a deficit");
                        sent.Hp=9;Check(Shortage()<1e-12,id+" exact guard ratio has no deficit");
                        sent.Hp=16;Check(Shortage()==0,id+" above guard ratio has no deficit");
                        sent.Hp=8;sent.Strategy.TargetBuilding="other";Check(Shortage()==1,id+" unrelated assignments do not count");
                        sent.Hp=0;Check(Shortage()==1,id+" dead units do not count");sent.Hp=8;
                        int radius=role.StrategicPoints.LocalRadius;role.StrategicPoints.LocalRadius=1;
                        try{Check(Shortage()==0,id+" distant settlements do not qualify");}finally{role.StrategicPoints.LocalRadius=radius;}
                        guard.Hp=0;Check(Shortage()==0,id+" unguarded settlements do not penalize upgrades");guard.Hp=4;

                        foreach(string fact in new[]{"CompletedTechnologies","CompletedCurrentTierTechnologies","RequiredCurrentTierTechnologies","Affordable","IncomeGold","OwnTurn","Emergency","NeutralCaptureShortage"})context.SetBlackBoardDoubleValue("Ai.Fact."+fact,0);
                        double Score()=>(double)typeof(CrownAiScoring).GetMethod("Evaluate",flags).Invoke(null,new object[]{context,role.UpgradeScoreTask,"Ai.Score",0d});
                        double baseline=Score();context.SetBlackBoardDoubleValue("Ai.Fact.NeutralCaptureShortage",1);
                        Check(Math.Abs(Score()-baseline+35)<1e-8,id+" old graph applies the neutral shortage penalty");
                        context.SetBlackBoardDoubleValue("Ai.Fact.NeutralCaptureShortage",.5);
                        Check(Math.Abs(Score()-baseline+17.5)<1e-8,id+" penalty scales with deficit");
                        context.SetBlackBoardDoubleValue("Ai.Fact.Emergency",1);Check(Score()<=-999,id+" emergency exclusion remains final");

                        var br=army.Ai.AiPlan.Points;br.Turn=1;br.Random=1;
                        var invader=Unit(1,10,new CrownCell(3,4));
                        Call("Economy",context,br);
                        Check(!army.Ai.AiPlan.HasGoal && army.Ai.AiPlan.ReserveFood==0,id+" graph rejection creates no savings goal");
                        army.Ai.AiPlan.HasGoal=true;army.Ai.AiPlan.GoalTier=2;
                        Call("ReserveDevelopment",s);var rules=DataApi.GetData<CrownRulesData>();
                        Check(army.Ai.AiPlan.ReserveFood==rules.UpgradeFood[0] && army.Ai.AiPlan.ReserveGold==rules.UpgradeGold[0],id+" accepted goal protects full cost despite deficit");
                        br.Turn++;Call("Economy",context,br);
                        Check(army.Ai.AiPlan.HasGoal,id+" accepted goal survives subsequent emergency judgement");
                        invader.Hp=0;army.Ai.AiPlan.HasGoal=false;Call("ReserveDevelopment",s);
                        var homeGuard=Unit(0,10,new CrownCell(2,4));var reinforce=Unit(0,10,new CrownCell(4,4));
                        Unit(1,10,new CrownCell(9,4)); // Visible opposing army makes this a front objective.
                        sent.Strategy.Clear();guard.Hp=1000000;br.Turn=-1;
                        Call("PlanPoints",s,br);
                        Check(homeGuard.Strategy.Kind==ECrownStrategicTask.Guard,id+" headquarters guard remains reserved");
                        Check(sent.Strategy.TargetBuilding=="neutral" && reinforce.Strategy.TargetBuilding=="neutral",id+" neutral reinforcement precedes ordinary point allocation");
                        Check(reinforce.Strategy.Priority>35,id+" neutral task priority exceeds point task priority");
                        Check(br.Points.Any(pt=>pt.Id=="N:neutral"),id+" nearby neutral creates a production objective");
                        Check((bool)Call("NeutralNeedsReinforcement",s,br.Points.Find(pt=>pt.Id=="N:neutral")),id+" remaining neutral force deficit is recruitable");
                        foreach(var t in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                            if(t.SupportsFaction(army.Info.Faction) && !t.Placeholder)army.Progression.CompletedTechnologies.Add(t.Id);
                        army.Info.OwnTurn=1000;br.Turn=1000;br.DevelopedTurn=-1;br.Random=1;
                        Call("Economy",context,br);
                        Check(army.Ai.AiPlan.HasGoal && army.Ai.AiPlan.GoalTier==2,id+" accepted old graph starts saving before funds exist");
                        Check(army.Ai.AiPlan.ReserveFood==rules.UpgradeFood[0],id+" accepted old graph reserves full official cost");
                        uint previousRandom=br.Random;
                        Call("Economy",context,br);
                        Check(br.Random==previousRandom,id+" same turn does not redraw the upgrade decision");
                        army.Economy.Food=rules.UpgradeFood[0];army.Economy.Gold=rules.UpgradeGold[0];CrownResourceRules.Changed(s);
                        army.Info.OwnTurn++;br.Turn++;
                        var action=Call("Economy",context,br);
                        Check(action is CrownAction a && a.Kind==CrownActionKind.Upgrade,id+" saved exact cost submits upgrade next turn");
                        Check(br.Random==previousRandom,id+" saving goal does not draw again");
                    }
                    finally{context.CollectToPool();battle.CollectToPool();}
                }
                return "PASS "+records.Count+" neutral upgrade and priority checks";
            }
            finally{File.WriteAllLines("AutoDoc/Temp/2026-11-05-AiNeutralPriority-Verification.txt",records);}
        }

        public static string RunResourceConstruction()
        {
            ResourceApi.Initialize();
            using var scope = new CrownVerificationDataScope();
            var ai = typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers");
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var score = ai.GetMethod("ResourceConstructionScore", flags);
            var next = ai.GetMethod("NextConstruction", flags);
            foreach (var id in new[]{"republic-mayor","republic-consul","empire-baron"})
            {
                var role = CrownSetupRules.Role(id);
                double Score(int food,int gold,int extraFood,int extraGold) => (double)score.Invoke(null,new object[]{
                    role,new CrownEconomyRules.SettlementPreview{IncomeFood=food,IncomeGold=gold},extraFood,extraGold});
                bool mayor = id=="republic-mayor";
                if (Math.Abs(Score(75,25,30,0)-(mayor?80:30))>1e-8 ||
                    Math.Abs(Score(75,25,0,15)-(mayor?15:id=="republic-consul"?90:60))>1e-8 ||
                    Math.Abs(Score(role.TargetFoodParts,role.TargetGoldParts,4,6)-10)>1e-8 ||
                    Math.Abs(Score(0,0,4,6)-Score(50,50,4,6))>1e-8)
                    throw new InvalidOperationException(id+" resource construction weights");
            }

            var battle = ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                battle.State=CrownRulesVerification.CreateBattle(StandardInput(left:"republic-consul"));
                var s=battle.State;
                var site=s.ActiveMap.Buildings.First(d=>d.SettlementMenu?.Routes?.Any(r=>r.Stages.Any(t=>t.Id=="granary-1"))==true &&
                    d.SettlementMenu.Routes.Any(r=>r.Stages.Any(t=>t.Id=="market-1")));
                foreach(var b in s.Buildings)
                    if(b.Owner==0 && !s.ActiveMap.Buildings.Find(d=>d.Id==b.Id).Headquarters) b.Owner=-1;
                CrownBoardRules.Building(s,site.Id).Owner=0;
                CrownBoardRules.Building(s,site.Id).Prosperity=1;

                CrownResourceRules.Changed(s);
                var points=s.Armies[0].Ai.AiPlan.Points;
                CrownAction? Draw(uint seed,long food,long gold)
                {
                    points.Random=seed;
                    return (CrownAction?)next.Invoke(null,new object[]{s,0,food,gold});
                }
                var outcomes=new HashSet<string>();
                for(uint i=1;i<=128 && outcomes.Count<2;i++)
                {
                    uint seed=unchecked(i*2654435761u);
                    var chosen=Draw(seed,100000,100000);
                    if(!chosen.HasValue)throw new InvalidOperationException("Missing resource construction draw");
                    string stage=chosen.Value.ConstructionStageId;
                    outcomes.Add(stage);
                    // With the same seed, leave enough of the opposite currency for the other candidate.
                    if(Draw(seed,stage=="granary-1"?100000:0,stage=="market-1"?100000:0).HasValue)
                        throw new InvalidOperationException("Unaffordable draw substituted a cheaper project");
                }
                if(!outcomes.SetEquals(new[]{"granary-1","market-1"}))throw new InvalidOperationException("Expected both softmax outcomes");
                var army=s.Armies[0];var memory=army.Ai.AiPlan;
                army.Economy.Food=army.Economy.Gold=10000;
                memory.SavedFood=memory.SavedGold=1000;
                army.Info.OwnTurn=points.Turn=3;
                points.DevelopedTurn=-1;points.Random=1;
                var context=TaskApi.CreateContext<TaskContextCrownAi>();
                try
                {
                    context.Initialize(s);
                    var economy=ai.GetMethod("Economy",flags);
                    memory.HasGoal=true;
                    memory.GoalTier=CrownTechnologyRules.Headquarters(s,0).Tier+1;
                    battle.AnnouncedTurnPlayer=s.CurrentPlayer; battle.AnnouncedOwnTurn=army.Info.OwnTurn;
                    foreach(var expected in new[]{CrownActionKind.Upgrade,CrownActionKind.Research,CrownActionKind.Construction})
                    {
                        var nextAction=(CrownAction?)economy.Invoke(null,new object[]{context,points});
                        if(nextAction?.Kind!=expected)throw new InvalidOperationException("Expected same-turn "+expected+", got "+nextAction?.Kind+" phase="+s.Phase);
                        string error=CrownActionRules.Execute(s,nextAction.Value);
                        if(error!=null)throw new InvalidOperationException(error);
                        if(s.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                    }
                    uint previousRandom=points.Random;
                    var repeat=(CrownAction?)economy.Invoke(null,new object[]{context,points});
                    if(repeat?.Kind is CrownActionKind.Upgrade or CrownActionKind.Research or CrownActionKind.Construction ||
                        points.Random!=previousRandom)throw new InvalidOperationException("Repeated development decision");
                }
                finally{context.CollectToPool();}
                return "PASS resource weights, resource stage draw, payment gate and independent upgrade, research and construction orders on turn three";
            }
            finally { battle.CollectToPool(); }
        }

        public static string RunDevelopmentIncome()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope = new CrownVerificationDataScope();
            int checks = 0;
            void Check(bool ok, string label) { if (!ok) throw new InvalidOperationException(label); checks++; }
            foreach (var id in new[] { "republic-mayor", "republic-consul", "empire-baron" })
            {
                var battle = ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    battle.State = CrownRulesVerification.CreateBattle(StandardInput(left:id));
                    var s = battle.State;
                    var army = s.Armies[0];
                    var role = CrownSetupRules.Role(id);
                    var plan = army.Ai.AiPlan;
                    int percent = id == "republic-consul" ? 25 : id == "empire-baron" ? 10 : 0;
                    Check(role.DevelopmentIncomePercent == percent && role.MaxBaseTier == 3, id+" configuration");

                    army.Economy.Food = army.Economy.Gold = 1000;
                    long savedFood = plan.SavedFood, savedGold = plan.SavedGold;
                    CrownResourceRules.Changed(s);
                    var forecast = CrownEconomyRules.PreviewNextTurn(s,0);
                    Check(forecast.DevelopmentFood == (forecast.IncomeFood-forecast.DevelopmentFood)*percent/100 &&
                          forecast.DevelopmentGold == (forecast.IncomeGold-forecast.DevelopmentGold)*percent/100, id+" income percentage");
                    Check(plan.SavedFood == savedFood && plan.SavedGold == savedGold, id+" forecast leaves fund unchanged");
                    CrownEconomyRules.BeginTurn(s);
                    Check(army.Economy.Food == forecast.Food && army.Economy.Gold == forecast.Gold, id+" forecast matches stock");
                    Check(plan.SavedFood == savedFood + role.DevelopmentFundFoodPerTurn + forecast.DevelopmentFood &&
                          plan.SavedGold == savedGold + role.DevelopmentFundGoldPerTurn + forecast.DevelopmentGold, id+" credits both reserves");
                    var home = CrownTechnologyRules.Headquarters(s,0);
                    home.Tier = role.MaxBaseTier;
                    foreach (var tech in role.ResearchOrder)
                        if (!CrownTechnologyRules.Completed(army,tech)) army.Progression.CompletedTechnologies.Add(tech);
                    foreach (var site in s.Buildings)
                        if (site.Owner == 0 && site != home) site.Owner = -1;
                    CrownEconomyRules.BeginTurn(s);
                    Check(plan.SavedFood == 0 && plan.SavedGold == 0 && !plan.HasGoal, id+" all development complete releases fund");
                    var definition = s.ActiveMap.Buildings.Find(b=>!b.Headquarters && b.SettlementMenu?.Routes?.Count>0);
                    Check(definition != null,id+" map contains buildable settlement");
                    CrownBoardRules.Building(s,definition.Id).Owner = 0;
                    CrownBoardRules.Building(s,definition.Id).Prosperity = 1;
                    CrownEconomyRules.BeginTurn(s);
                    Check(plan.SavedFood > 0 && plan.SavedGold > 0, id+" newly owned construction restores reserve");
                    var next = typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers")
                        .GetMethod("NextConstruction",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                    army.Economy.Food = army.Economy.Gold = 100000;
                    plan.SavedFood = plan.SavedGold = 100000;
                    int built = 0;
                    while (next.Invoke(null,new object[]{s,0,plan.SavedFood,plan.SavedGold}) is CrownAction action)
                    {
                        var site = CrownBoardRules.Building(s,action.Building);
                        var stage = CrownSettlementConstructionRules.Stage(definition,action.ConstructionStageId,out _);
                        var cost = CrownSettlementConstructionRules.Cost(s,0,stage);
                        long beforeFood = plan.SavedFood, beforeGold = plan.SavedGold;
                        Check(CrownSettlementConstructionRules.Start(s,site,stage.Id)==null,id+" AI construction accepted");
                        built++;
                        if (plan.SavedFood==0 && plan.SavedGold==0) break;
                        Check(plan.SavedFood==beforeFood-cost.Food && plan.SavedGold==beforeGold-cost.Gold,id+" construction uses development balance");
                    }
                    Check(built>0 && plan.SavedFood==0 && plan.SavedGold==0,id+" final legal construction releases balance immediately");
                }
                finally { battle.CollectToPool(); }
            }
            return checks+" development income checks passed";
        }

        public static string RunUpgradeSaving()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            var fiveLayers=typeof(CrownAiPlanner).Assembly.GetType("HighLevelWar.CrownAiFiveLayers");
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var resources=fiveLayers.GetMethod("RecruitResources",flags);
            var reserve=fiveLayers.GetMethod("ReserveDevelopment",flags);
            void Available(CrownBattleState state,out long food,out long gold)
            {var args=new object[]{state,0,0L,0L};resources.Invoke(null,args);food=(long)args[2];gold=(long)args[3];}
            void Check(bool value,string name){if(!value)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            foreach(var id in new[]{"republic-mayor","republic-consul","empire-baron"})
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    battle.State=CrownRulesVerification.CreateBattle(StandardInput(left:id));
                    var s=battle.State;var army=s.Armies[0];var plan=army.Ai.AiPlan;
                    var home=CrownTechnologyRules.Headquarters(s,0);var rules=DataApi.GetData<CrownRulesData>();
                    army.Economy.Food=army.Economy.Gold=0;CrownResourceRules.Changed(s);
                    CrownAiPlanner.Next(s);
                    var role=CrownSetupRules.Role(id);
                    int turn=army.Info.OwnTurn;
                    army.Economy.Food=army.Economy.Gold=100;
                    army.Info.OwnTurn++;
                    reserve.Invoke(null,new object[]{s});
                    reserve.Invoke(null,new object[]{s});
                    Check(plan.SavedFood==role.DevelopmentFundFoodPerTurn && plan.SavedGold==role.DevelopmentFundGoldPerTurn,id+" credits role fund once per turn");
                    army.Info.OwnTurn++;
                    reserve.Invoke(null,new object[]{s});
                    Available(s,out long freeFood,out long freeGold);
                    Check(freeFood==100-2*role.DevelopmentFundFoodPerTurn && freeGold==100-2*role.DevelopmentFundGoldPerTurn,id+" recruitment excludes accumulated fund");
                    army.Info.OwnTurn=turn;
                    army.Economy.Food=army.Economy.Gold=0;
                    // This fixture verifies savings after commitment; graph selection has its own checks.
                    plan.HasGoal=true;plan.GoalTier=home.Tier+1;reserve.Invoke(null,new object[]{s});
                    Check(plan.HasGoal && plan.GoalTier==home.Tier+1,id+" accepted goal survives without funds");
                    Check(plan.ReserveFood==rules.UpgradeFood[home.Tier-1] && plan.ReserveGold==rules.UpgradeGold[home.Tier-1],id+" protects official upgrade cost");
                    int firstDecision=plan.DecisionTurn;
                    army.Economy.Food=(int)plan.ReserveFood+1;army.Economy.Gold=(int)plan.ReserveGold+1;CrownResourceRules.Changed(s);
                    Available(s,out long food,out long gold);
                    Check(food==1 && gold==1,id+" recruitment only sees surplus");
                    Check(CrownAiPlanner.Next(s).Kind!=CrownActionKind.Upgrade && plan.DecisionTurn==firstDecision,id+" does not evaluate upgrade twice in one turn");

                    var technology=CrownSetupRules.Role(id).ResearchOrder.Select(key=>DataApi.GetData<CrownTechnologyCsvData>(key))
                        .FirstOrDefault(t=>t!=null && t.Tier<=home.Tier && !t.Placeholder && !CrownTechnologyRules.Completed(army,t.Id));
                    Check(technology!=null,id+" has authored research fixture");
                    army.Economy.Food=(int)plan.ReserveFood+technology.Food;army.Economy.Gold=(int)plan.ReserveGold+technology.Gold;CrownResourceRules.Changed(s);
                    plan.SavedFood=technology.Food+1;plan.SavedGold=technology.Gold+1;
                    Check(CrownTechnologyRules.Start(s,home,technology.Id)==null && plan.HasGoal && plan.ReserveFood==rules.UpgradeFood[0],id+" research payment preserves upgrade goal");
                    Check(plan.SavedFood==1 && plan.SavedGold==1,id+" research consumes the fund first");

                    CrownEconomyRules.BeginTurn(s);
                    army.Economy.Food=rules.UpgradeFood[0];army.Economy.Gold=rules.UpgradeGold[0];CrownResourceRules.Changed(s);
                    home.RecruitmentUsedThisTurn=true;
                    Check(CrownEconomyRules.UpgradeProblem(s,home)==null && plan.HasGoal,id+" recruitment quota does not block headquarters upgrade");
                    Available(s,out food,out gold);
                    Check(food==0 && gold==0,id+" upgrade goal retains reserved funds");
                    home.RecruitmentUsedThisTurn=false;
                    CrownEconomyRules.BeginTurn(s);
                    army.Economy.Food=rules.UpgradeFood[0];army.Economy.Gold=rules.UpgradeGold[0];CrownResourceRules.Changed(s);
                    var action=CrownAiPlanner.Next(s);
                    Check(army.Info.OwnTurn%5!=0 && action.Kind==CrownActionKind.Upgrade,id+" next ordinary turn upgrades at exact cost");
                    int upgradeTurn=army.Info.OwnTurn;
                    Check(CrownActionRules.Execute(s,action)==null && home.Tier==2 && home.Order==CrownOrderKind.None &&
                        army.Info.OwnTurn==upgradeTurn,id+" upgrades immediately through the real action");
                    Check(!plan.HasGoal && plan.ReserveFood==0 && plan.ReserveGold==0,id+" paid upgrade releases reserve");
                    Check(plan.SavedFood==0 && plan.SavedGold==0,id+" upgrade consumes the accumulated fund");
                    battle.AnnouncedTurnPlayer=s.CurrentPlayer;battle.AnnouncedOwnTurn=army.Info.OwnTurn;
                    if(s.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                    CrownEconomyRules.BeginTurn(s);
                    army.Economy.Food=army.Economy.Gold=0;CrownResourceRules.Changed(s);
                    CrownAiPlanner.Next(s);
                    Check(home.Tier==2,id+" real turn retains the completed upgrade");
                    if(CrownSetupRules.Role(id).MaxBaseTier==2)
                        Check(!plan.HasGoal && plan.ReserveFood==0,id+" role maximum releases savings");
                    else
                    {
                        Check(plan.HasGoal?plan.GoalTier==3 && plan.ReserveFood==rules.UpgradeFood[1]:plan.ReserveFood==0,id+" next tier only reserves after graph acceptance");
                        plan.HasGoal=true;plan.GoalTier=3;reserve.Invoke(null,new object[]{s});
                        home.Owner=-1;reserve.Invoke(null,new object[]{s});
                        Check(!plan.HasGoal && plan.ReserveFood==0,id+" lost headquarters releases savings");
                        home.Owner=0;
                    }
                    plan.HasGoal=true;plan.GoalTier=home.Tier+1;army.Info.Control=CrownPlayerControl.Local;
                    reserve.Invoke(null,new object[]{s});
                    army.Economy.Food=37;army.Economy.Gold=19;
                    Available(s,out food,out gold);
                    Check(!plan.HasGoal && food==37 && gold==19,id+" local player uses full inventory");
                }
                finally{battle.CollectToPool();}
            }
            string result=string.Join("\n",records);
            Directory.CreateDirectory("AutoDoc/Temp/2026-11-04-AiUpgradeSaving");
            File.WriteAllText("AutoDoc/Temp/2026-11-04-AiUpgradeSaving/rules.txt",result);
            return records.Count+" upgrade saving checks passed\n"+result;
        }

        public static string RunNeutralDistanceReward()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();int checks=0;
            const string output="AutoDoc/Temp/2026-11-01-AiNeutralDistance-Verification.txt";
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks++;}
            var optionType=typeof(CrownFrontOperations).GetNestedType("TargetOption",System.Reflection.BindingFlags.NonPublic);
            var listType=typeof(List<>).MakeGenericType(optionType);
            var scoreMethod=typeof(CrownFrontOperations).GetMethod("TargetScore",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            try
            {
                foreach(string id in new[]{"republic-mayor","republic-consul","empire-baron"})
                {
                    var role=CrownSetupRules.Role(id);var front=role.FrontPolicy;front.Validate();
                    Check(front.Parameters.Double["Front.Config.NeutralDistanceBonus"]==100 &&
                        front.Parameters.Double["Front.Config.NeutralDistanceDecay"]==10,id+" reward configuration");
                    Check(front.Parameters.Double["Front.Config.NeutralCommittedPowerRatio"]==1.5 &&
                        front.Parameters.Double["Front.Config.NeutralSufficientPenalty"]==-1000,id+" saturation configuration");
                    var state=new CrownBattleState{MapId="neutral-distance",ActiveMap=new CrownMapDefinition{Id="neutral-distance",Width=30,Height=4}};
                    state.ActiveMap.Buildings.Add(new CrownBuildingDefinition{Id="target",Owner=-1,Anchor=new CrownCell(1,1)});
                    state.ActiveMap.Buildings.Add(new CrownBuildingDefinition{Id="other",Owner=-1,Anchor=new CrownCell(2,1)});
                    foreach(var site in state.ActiveMap.Buildings)state.Buildings.Add(new CrownBuildingState{Id=site.Id,Owner=site.Owner,Tier=1});
                    state.Armies[0].Info.RoleId=id;state.Armies[0].Ai.AiCampaign=new CrownAiCampaignState();
                    var context=TaskApi.CreateContext<TaskContextCrownAi>();
                    try
                    {
                        context.Initialize(state);var options=(System.Collections.IList)Activator.CreateInstance(listType);
                        var friendly=(List<CrownUnitState>)typeof(TaskContextCrownAi).GetField("Friendly",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(context);
                        var enemies=(List<CrownAiUnitInfo>)typeof(TaskContextCrownAi).GetField("Enemies",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(context);
                        object Add(string target,double distance)
                        {
                            var option=Activator.CreateInstance(optionType,true);
                            optionType.GetField("Target").SetValue(option,target);optionType.GetField("Distance").SetValue(option,distance);
                            options.Add(option);return option;
                        }
                        var target=Add("target",0);var other=Add("other",0);
                        double Evaluate()=>(double)scoreMethod.Invoke(null,new object[]{context,"target",options,new CrownOperationProposal{AvailablePopulation=100}});
                        var expected=new Dictionary<int,double>{{0,100},{1,90},{2,80},{5,50},{9,10},{10,0},{11,0},{20,0}};
                        foreach(int turn in new[]{1,6,7,50})
                        {
                            state.Armies[0].Info.OwnTurn=turn;
                            foreach(var sample in expected)
                            {
                                optionType.GetField("Distance").SetValue(target,sample.Key*context.GetBlackBoardDoubleValue("Front.Fact.InfantryPlainG"));
                                double score=Evaluate();
                                Check(Math.Abs(score-front.Parameters.Double["Front.Config.NeutralBonus"]-sample.Value)<1e-8,
                                    id+" distance="+sample.Key+" turn="+turn);
                                Check(context.GetBlackBoardDoubleValue("Front.Fact.NeutralDistanceReward")==sample.Value,id+" reward fact");
                            }
                        }
                        optionType.GetField("Distance").SetValue(target,5d);
                        double withCloser=Evaluate();optionType.GetField("Distance").SetValue(other,20d);
                        Check(withCloser==Evaluate(),id+" reward independent of nearest-neutral identity");
                        CrownSettlementChanges.Set(state,state.Buildings[0],1,state.Buildings[0].Prosperity);
                        Check(Evaluate()==5*front.Parameters.Double["Front.Config.DistanceWeight"],id+" enemy distance unchanged");
                        Check(context.GetBlackBoardDoubleValue("Front.Fact.NeutralDistanceReward")==0,id+" clears neutral fact for enemy");
                        CrownSettlementChanges.Set(state,state.Buildings[0],-1,state.Buildings[0].Prosperity);
                        Check(Evaluate()==front.Parameters.Double["Front.Config.NeutralBonus"]+50,id+" neutral/enemy context reuse");
                        double baseline=Evaluate();
                        var unit=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",0,new CrownCell(3,1),false);friendly.Add(unit);
                        var squad=new CrownSquadState{MobilizationId=1};squad.Members.Add(unit.Id);state.Armies[0].Ai.Squads.Add(squad);
                        var batch=new CrownFrontOperation{Target="target"};
                        batch.Routes.Add(new CrownOperationRoute{SquadId=1});state.Armies[0].Ai.AiCampaign.Operations.Add(batch);
                        Check(Evaluate()==baseline && context.GetBlackBoardDoubleValue("Front.Fact.NeutralCommittedPower")==0,id+" preparation is not departed power");
                        batch.Phase=ECrownOperationPhase.Attacking;
                        state.Armies[0].Info.Team=0;state.Armies[1].Info.Team=1;
                        var guard=CrownEconomyRules.AddUnit(state,"Republic_SpearMilitia",1,new CrownCell(1,1),false);
                        CrownAiObservation.ReadEnemies(state,enemies);
                        Check(Evaluate()==baseline,id+" insufficient departed power has no saturation penalty");
                        guard.Hp=0;CrownAiObservation.ReadEnemies(state,enemies);
                        Check(Evaluate()==baseline+front.Parameters.Double["Front.Config.NeutralSufficientPenalty"],id+" sufficient departed power penalized");
                        int hp=unit.Hp;unit.Hp=0;Check(Evaluate()==baseline,id+" dead departed member excluded");unit.Hp=hp;
                        state.Armies[0].Ai.AiCampaign.Operations.Clear();state.Armies[0].Ai.Squads.Clear();friendly.Clear();
                        foreach(string parameter in new[]{"Front.Config.NeutralDistanceBonus","Front.Config.NeutralDistanceDecay"})
                        {
                            double saved=front.Parameters.Double[parameter];bool rejected=false;
                            try{front.Parameters.Double[parameter]=-1;try{front.Validate();}catch(ArgumentException){rejected=true;}}
                            finally{front.Parameters.Double[parameter]=saved;}
                            Check(rejected,id+" rejects negative "+parameter);
                        }
                        records.Add("PASS "+id+": actual TargetScore and Task graph; distance rewards, zero floor, turns, competitors, enemy scoring, context reuse, departed power, current guard power and casualties, parameter validation");
                    }
                    finally{context.CollectToPool();}
                }
                records.Add("PASS total assertions="+checks);return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllLines(output,records);}
        }
        public static string RunContinuousProductionAndDefense()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            const string output="AutoDoc/Temp/2026-11-01-AI-continuous-production/rules-verification.txt";
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            CrownBattleComponent Fixture()
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="continuous-production",Width=32,Height=10};
                map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=2,Anchor=new CrownCell(1,1)});
                var source=new CrownBuildingDefinition{Id="source",Owner=0,Tier=2,Anchor=new CrownCell(10,4),SupplyCapacity=60};
                source.Members.AddRange(new[]{new CrownCell(10,3),new CrownCell(11,3),new CrownCell(11,4)});map.Buildings.Add(source);
                map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Owner=-1,Tier=1,Anchor=new CrownCell(19,4),Food=20,Gold=10});
                map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=2,Anchor=new CrownCell(30,4)});
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready,InitialSeed=2026110101,RandomState=2026110101};battle.State=s;
                for(int player=0;player<2;player++)
                {
                    var army=s.Armies[player];army.Info.Faction=player==0?CrownFaction.Republic:CrownFaction.Empire;
                    army.Info.Team=player;army.Info.OwnTurn=10;army.Economy.Food=army.Economy.Gold=10000;
                    army.Info.Control=player==0?CrownPlayerControl.RoleAi:CrownPlayerControl.Local;army.Info.RoleId=player==0?"republic-mayor":null;
                    army.Ai.AiCampaign=new CrownAiCampaignState();army.Ai.AiPlan.DecisionTurn=army.Info.OwnTurn;
                }
                foreach(var def in map.Buildings)s.Buildings.Add(new CrownBuildingState{Id=def.Id,Owner=def.Owner,Tier=def.Tier});
                CrownEconomyRules.AddUnit(s,"Empire_PeasantLevy",1,new CrownCell(30,4),false);
                CrownFrontTopology.Initialize(s);CrownResourceRules.Initialize(s);return battle;
            }
            CrownSquadState AddFormation(CrownBattleState s,int id,int members,bool attacking=false)
            {
                var army=s.Armies[0];var role=CrownSetupRules.Role(army.Info.RoleId);var template=role.Squads.Single(t=>t.Id=="mayor-spear");
                string position=template.Base.Keys.First();
                var squad=new CrownSquadState{MobilizationId=id,OperationId=id,TemplateId=template.Id,BehaviorTask=template.BehaviorTask,
                    CommandTask=template.CommandTask,ProductionBuilding="source",TargetBuilding="neutral",FrontId="neutral",
                    Rally=new CrownCell(10,4),Destination=new CrownCell(19,4),FormationSlots=new List<CrownFormationSlot>(),
                    ExpansionClosed=true,FormationRandom=(uint)id+1,Phase=attacking?ECrownSquadPhase.Active:ECrownSquadPhase.Assembling};
                for(int n=0;n<Math.Max(2,members);n++)
                {
                    var slot=new CrownFormationSlot{Position=position,Optional=n>=2};squad.FormationSlots.Add(slot);
                    if(n>=members)continue;
                    var unit=CrownEconomyRules.AddUnit(s,"Republic_SpearMilitia",0,
                        attacking?new CrownCell(14+n,6):new CrownCell(2+n+(id-1)*3,7),true);
                    slot.MemberId=unit.Id;slot.UnitId=unit.UnitId;squad.Members.Add(unit.Id);
                }
                var route=new CrownOperationRoute{SquadId=id};
                for(int x=10;x<=19;x++)route.Cells.Add(new CrownCell(x,4));route.Waypoints.Add(new CrownCell(19,4));
                var batch=new CrownFrontOperation{Id=id,Source="source",Target="neutral",Phase=attacking?ECrownOperationPhase.Attacking:ECrownOperationPhase.Assembling,
                    FrontRevision=army.Ai.AiCampaign.FrontRevision,ProductionAssigned=!attacking};
                if(!attacking)batch.ProductionBuildings.Add("source");batch.Routes.Add(route);
                army.Ai.Squads.Add(squad);army.Ai.AiCampaign.Operations.Add(batch);army.Ai.AiCampaign.NextOperationId=id+1;army.Ai.AiNextMobilizationId=id+1;
                return squad;
            }
            void Settle(CrownBattleComponent battle,CrownAction action)
            {
                string error=CrownActionRules.Execute(battle.State,action);Check(error==null,"ordinary action accepted: "+action.Kind);
                if(battle.State.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
            }
            long UnpaidPopulation(CrownBattleState s)
            {
                var army=s.Armies[0];var roster=CrownSetupRules.Role(army.Info.RoleId).UnitRoster;long total=0;
                foreach(var batch in army.Ai.AiCampaign.Operations.Where(b=>b.Phase==ECrownOperationPhase.Assembling))
                foreach(var route in batch.Routes)
                foreach(var slot in army.Ai.Squads.Single(q=>q.MobilizationId==route.SquadId).FormationSlots)
                    if(slot.MemberId==0 && slot.ProducerId==null)
                        total+=roster.Units.Where(u=>u.Positions.Contains(slot.Position)).Min(u=>CrownAttributeRules.ForPlayer(s,0,u.UnitId).Supply);
                return total;
            }
            try
            {
                var battle=Fixture();
                try
                {
                    var s=battle.State;var army=s.Armies[0];AddFormation(s,1,2);AddFormation(s,2,2);
                    army.Ai.AiCampaign.PlanningTurn=army.Info.OwnTurn;
                    var action=CrownAiPlanner.Next(s);
                    Check(army.Ai.AiCampaign.Operations.Take(2).All(o=>o.Phase==ECrownOperationPhase.Assembling && o.ProductionBuildings.Count==0),
                        "filled formations release producers before physically reaching rally");
                    Check(army.Ai.AiCampaign.Operations.Any(o=>o.Id>2 && o.Source=="source" && o.Target=="neutral"),
                        "same source and route accept a successor in the same own turn despite multiple existing formations");
                    Check(action.Kind==CrownActionKind.Recruit && army.Ai.AiPlan.PendingSquadId>2,"successor submits scored ordinary recruitment");
                    Settle(battle,action);string producer=action.Building;
                    var next=CrownAiPlanner.Next(s);
                    Check(next.Kind!=CrownActionKind.Recruit || next.Building!=producer,"successor loop preserves each producer's once-per-turn allowance");
                    Check(CrownEconomyRules.SupplyUsed(s,0)+UnpaidPopulation(s)<=
                        CrownEconomyRules.SupplyCapacity(s,0)-CrownFrontOperations.DefenseReserve(s,0),"offensive commitments preserve defense population");
                    var memberIds=army.Ai.Squads.SelectMany(q=>q.Members).ToArray();
                    Check(memberIds.Distinct().Count()==memberIds.Length,"successor planning never assigns a member twice");
                }
                finally{battle.CollectToPool();}
                battle=Fixture();
                try
                {
                    var s=battle.State;var army=s.Armies[0];s.ActiveMap.Buildings[1].SupplyCapacity=0;CrownResourceRules.Changed(s);
                    AddFormation(s,1,0);AddFormation(s,2,4,true);army.Ai.AiCampaign.PlanningTurn=army.Info.OwnTurn;
                    CrownEconomyRules.AddUnit(s,"Empire_Knight",1,new CrownCell(3,2),false);
                    long limit=CrownEconomyRules.SupplyCapacity(s,0),reserve=CrownFrontOperations.DefenseReserve(s,0);
                    Check(CrownEconomyRules.SupplyUsed(s,0)+UnpaidPopulation(s)<=limit-reserve,"fixture leaves defense reserve behind offensive commitments");
                    var action=CrownAiPlanner.Next(s);
                    Check(action.Kind==CrownActionKind.Recruit && army.Ai.AiPlan.PendingKind==ECrownStrategicTask.Defend && army.Ai.AiPlan.PendingSquadId==0,
                        "threat recruits an independent defender while an offensive formation is assembling");
                    Check(CrownSetupRules.Role(army.Info.RoleId).UnitRoster.Unit(action.RecruitId)!=null,"defender is in the role roster");
                    int nextUnit=s.NextUnitId;Settle(battle,action);var defender=s.Units.Find(u=>u.Id==nextUnit);
                    Check(defender!=null && defender.Strategy.Kind==ECrownStrategicTask.Defend && defender.Strategy.OperationId==0 &&
                        army.Ai.Squads.All(q=>!q.Members.Contains(defender.Id)),"spawned defender has a defense duty and no formation");
                    long committed=CrownEconomyRules.SupplyUsed(s,0)+UnpaidPopulation(s);
                    Check(committed>limit-reserve && committed<=limit,"defense can consume reserved population without displacing planned formations or exceeding capacity");
                    string producer=action.Building;var next=CrownAiPlanner.Next(s);
                    Check(next.Kind!=CrownActionKind.Recruit || next.Building!=producer,"defense and offense share the same per-turn producer limit");
                }
                finally{battle.CollectToPool();}
                return string.Join("\n",records);
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,string.Join("\n",records));}
        }
        public static string RunBaronScoutUpgrade()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            const string output="AutoDoc/Temp/2026-11-02-BaronScoutUpgrade-Verification.txt";
            const string scout="Empire_ScoutCavalry";
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            try
            {
                var role=CrownSetupRules.Role("empire-baron");var entry=role.UnitRoster.Unit(scout);
                Check(entry!=null && entry.MaxRecruitTier==2 && role.UnitRoster.Fits(scout,"前排"),"scout is an early-era frontline roster member");
                Check(role.Tactics.Unit(scout)!=null && role.AllowedUnits.Contains(scout),"scout retains shared tactics and role membership");
                foreach(int invalid in new[]{0,4})
                {
                    bool rejected=false;
                    try{entry.MaxRecruitTier=invalid;role.UnitRoster.Validate(role.Id);}catch(ArgumentException){rejected=true;}
                    finally{entry.MaxRecruitTier=2;}
                    Check(rejected,"invalid recruitment tier rejected: "+invalid);
                }
                CrownBattleState last=null;
                for(int tier=1;tier<=3;tier++)
                {
                    var map=new CrownMapDefinition{Id="baron-scout-tier-"+tier,Width=12,Height=9};
                    map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=tier,Anchor=new CrownCell(1,3)});
                    map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(9,3)});
                    var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready};last=state;
                    var army=state.Armies[0];army.Info.Faction=CrownFaction.Empire;army.Info.Control=CrownPlayerControl.RoleAi;
                    army.Info.RoleId=role.Id;army.Info.Team=0;army.Economy.Food=army.Economy.Gold=10000;army.Info.OwnTurn=1;
                    state.Armies[1].Info.Faction=CrownFaction.Empire;state.Armies[1].Info.Team=1;
                    foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier});
                    CrownResourceRules.Initialize(state);
                    var home=state.Buildings[0];var stats=CrownAttributeRules.ForPlayer(state,0,scout);
                    Check(CrownAiRecruitment.CanRecruit(state,0,scout)==(tier<3),"recruitment eligibility at tier "+tier);
                    Check((CrownEconomyRules.RecruitProblems(state,home,stats).Count==0)==(tier<3),"ordinary and emergency producer legality at tier "+tier);
                    int food=army.Economy.Food,gold=army.Economy.Gold;string error=CrownEconomyRules.Recruit(state,home,scout);
                    Check((error==null)==(tier<3),"authoritative recruitment command at tier "+tier);
                    if(tier==2)
                    {
                        home.Tier=3;home.Remaining=0;CrownEconomyRules.DeployCompleted(state);
                        Check(state.Units.Any(u=>u.Owner==0 && u.UnitId==scout),"paid scout order can deploy after advancement");
                    }
                    if(tier==3)
                    {
                        Check(home.Order==CrownOrderKind.None && army.Economy.Food==food && army.Economy.Gold==gold,"rejected scout order spends no resources");
                        Check(CrownAiRecruitment.Allowed(army,scout) && role.UnitRoster.Fits(scout,"前排"),"existing scouts remain valid members after advancement");
                        Check(CrownAiRecruitment.CanRecruit(state,0,"Empire_Knight"),"knights remain recruitable at tier three");
                    }
                }
                var context=TaskApi.CreateContext<TaskContextCrownAi>();
                try
                {
                    context.Initialize(last);double previous=0;int previousTurn=0;
                    foreach(string fact in new[]{"CompletedTechnologies","CompletedCurrentTierTechnologies","RequiredCurrentTierTechnologies","Affordable","IncomeGold","Emergency","NeutralCaptureShortage"})
                        context.SetBlackBoardDoubleValue("Ai.Fact."+fact,0);
                    var evaluate=typeof(CrownAiScoring).GetMethod("Evaluate",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                    double Score()=>(double)evaluate.Invoke(null,new object[]{context,role.UpgradeScoreTask,"Ai.Score",0d});
                    double scale=role.Parameters.Double["Personality.UpgradeTurnScale"];
                    Check(double.IsFinite(scale) && scale>0,"positive finite upgrade turn scale");
                    foreach(int turn in new[]{1,10,50})
                    {
                        last.Armies[0].Info.OwnTurn=turn;context.SetBlackBoardDoubleValue("Ai.Fact.OwnTurn",turn);
                        context.SetBlackBoardDoubleValue("Ai.Fact.Emergency",0);
                        double score=Score();
                        if(previousTurn>0)Check(Math.Abs(score-previous-(turn-previousTurn)*scale)<.000001,"upgrade score grows linearly through turn "+turn);
                        previous=score;previousTurn=turn;
                    }
                    context.SetBlackBoardDoubleValue("Ai.Fact.Emergency",1);
                    double emergency=Score();
                    Check(emergency<=-999,"late turn bonus does not override emergency exclusion");
                }
                finally{context.CollectToPool();}
                return "PASS "+records.Count+" baron scout and upgrade checks";
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{File.WriteAllLines(output,records);}
        }
        public static string RunBaronSoloCapture()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            var role=CrownSetupRules.Role("empire-baron");
            var front=role.Squads.Single(q=>q.Id=="baron-neutral-patrol");
            var rear=role.Squads.Single(q=>q.Id=="baron-neutral-archer");
            Check(role.Squads.Count(q=>q.Enabled && q.NeutralOnly)==2,"baron has two enabled neutral capture templates");
            foreach(var template in new[]{front,rear})
                Check(template.Base.Values.Sum()==1 && template.Optional.Count==0 && template.AssemblyPolicy==ECrownAssemblyPolicy.ImmediateWhenFull,
                    template.Id+" confirms one member with no optional expansion");
            Check(role.UnitRoster.Fits("Empire_PeasantLevy",front.Base.Keys.Single()) && role.UnitRoster.Fits("Empire_Knight",front.Base.Keys.Single()) &&
                role.UnitRoster.Fits("Empire_Archer",rear.Base.Keys.Single()),"solo templates use the configured frontline and rear positions");
            Check(role.Squads.Where(q=>!q.NeutralOnly).All(q=>q.ScoreBias==0),"ordinary baron templates retain neutral score bias");
            foreach(var other in new[]{"republic-mayor","republic-consul"})
            {
                var templates=CrownSetupRules.Role(other).Squads;
                var captures=templates.Where(q=>q.Enabled && q.NeutralOnly).ToArray();
                Check(captures.Length==2 && captures.All(q=>q.Base.Values.Sum()==1 && q.Optional.Count==0 &&
                    q.AssemblyPolicy==ECrownAssemblyPolicy.ImmediateWhenFull),other+" has two solo capture templates without expansion");
                Check(captures.Single(q=>q.Base.ContainsKey("前排")).ScoreBias==front.ScoreBias &&
                    captures.Single(q=>q.Base.ContainsKey("后排")).ScoreBias==rear.ScoreBias &&
                    templates.Where(q=>!q.NeutralOnly).All(q=>q.ScoreBias==0),other+" follows baron solo preferences and retains ordinary preferences");
            }
            double baseline=1/(1+Math.Exp((rear.ScoreBias-front.ScoreBias)/role.FrontPolicy.TemplateTemperature));
            Check(baseline>.69 && baseline<.71,"equal-context frontline probability is approximately seventy percent");
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                var map=new CrownMapDefinition{Id="baron-solo-capture",Width=18,Height=9};
                map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=1,Anchor=new CrownCell(1,4)});
                map.Buildings.Add(new CrownBuildingDefinition{Id="neutral",Owner=-1,Tier=1,Anchor=new CrownCell(7,4),Food=20,Gold=10});
                map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(16,4)});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,InitialSeed=20261101,RandomState=20261101};
                battle.State=state;
                for(int p=0;p<2;p++)
                {
                    var army=state.Armies[p];army.Info.Faction=CrownFaction.Empire;army.Info.Team=p;army.Info.OwnTurn=1;army.Economy.Food=army.Economy.Gold=10000;
                    army.Info.Control=p==0?CrownPlayerControl.RoleAi:CrownPlayerControl.Local;army.Info.RoleId=p==0?role.Id:null;
                    army.Ai.AiCampaign=new CrownAiCampaignState();army.Ai.AiPlan.DecisionTurn=army.Info.OwnTurn;
                }
                foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier});
                CrownEconomyRules.AddUnit(state,"Empire_PeasantLevy",1,new CrownCell(16,4),false);
                CrownFrontTopology.Initialize(state);CrownResourceRules.Initialize(state);
                var action=CrownAiPlanner.Next(state);
                var context=TaskApi.CreateContext<TaskContextCrownAi>();
                try
                {
                    context.Initialize(state);
                    context.SetBlackBoardDoubleValue("Front.Fact.IsNeutral",1);
                    context.SetBlackBoardDoubleValue("Front.Fact.TemplateNeutralOnly",1);
                    double TemplateScore(double bias)
                    {
                        context.SetBlackBoardDoubleValue("Front.Score",0);
                        context.SetBlackBoardDoubleValue("Front.Fact.TemplateScoreBias",bias);
                        if(TaskApi.RunImmediate(role.FrontPolicy.TemplateTask,context)!=ETaskRunState.Succeeded)
                            throw new InvalidOperationException("Template score failed");
                        return context.GetBlackBoardDoubleValue("Front.Score");
                    }
                    double difference=TemplateScore(rear.ScoreBias)-TemplateScore(front.ScoreBias);
                    Check(Math.Abs(difference-(rear.ScoreBias-front.ScoreBias))<.000001,"template graph applies each bias independently");
                    Check(Math.Abs(1/(1+Math.Exp(difference/role.FrontPolicy.TemplateTemperature))-baseline)<.000001,
                        "template scores preserve configured relative probability");
                }
                finally{context.CollectToPool();}
                Check(action.Kind==CrownActionKind.Recruit,"solo operation submits a normal recruitment command");
                Check(state.Armies[0].Ai.Squads.Count>0 && state.Armies[0].Ai.Squads.All(q=>q.FormationSlots.Count==1 && !q.FormationSlots[0].Optional),
                    "committed neutral squads contain exactly one confirmed slot");
                Check(CrownActionRules.Execute(state,action)==null,"solo recruitment is accepted by ordinary action rules");
                if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                var filledIds=state.Armies[0].Ai.Squads.Where(q=>q.FormationSlots.All(slot=>slot.MemberId>0)).Select(q=>q.MobilizationId).ToArray();
                Check(filledIds.Length>0,"solo recruitment fills its original formation");
                CrownAiPlanner.Next(state);
                Check(state.Armies[0].Ai.Squads.Where(q=>filledIds.Contains(q.MobilizationId)).All(q=>q.FormationSlots.Count==1 && q.ExpansionClosed),
                    "filled neutral squads close expansion without requesting companions while successor formations may still be empty");
                Check(state.Armies[0].Ai.AiCampaign.Operations.Any(b=>b.Target=="neutral" && b.Phase==ECrownOperationPhase.Attacking),
                    "single-member neutral operation leaves assembly without waiting for another role");
            }
            finally
            {
                battle.CollectToPool();
                File.WriteAllText("AutoDoc/Temp/2026-11-01-BaronSoloCapture-Verification.txt",string.Join("\n",records));
            }
            return records.Count(r=>r.StartsWith("PASS "))+" solo capture checks passed\n"+string.Join("\n",records.Where(r=>!r.StartsWith("PASS ")));
        }
        public static CrownBattleStageStartupData StandardInput(string mapId="forest-ridges",string left="republic-mayor",string right="republic-consul",uint seed=20261029,int first=0)
        {
            var map=DataApi.GetData<CrownMapCatalogData>()?.Find(mapId);
            var players=new CrownPlayerSetup[Math.Max(2,map?.MaxPlayers??2)];
            for(int p=0;p<players.Length;p++)
            {players[p]=CrownSetupRules.DefaultPlayer(p);if(p>=2)players[p].Control=CrownPlayerControl.Closed;}
            for(int p=0;p<2;p++)
            {
                players[p].Control=CrownPlayerControl.RoleAi;players[p].RoleId=p==0?left:right;
                players[p].Faction=CrownSetupRules.Role(players[p].RoleId).Faction;
            }
            return new CrownBattleStageStartupData{MapId=mapId,Players=players,Seed=seed,FirstPlayer=first,AiEnabled=true,FullTechnology=false};
        }
        public static string BenchmarkTurnSnapshot(string statePath,string mapPath,string output)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var battle=ObjectPool<CrownBattleComponent>.Alloc();var records=new List<string>{"decision,revision,kind,think_ms,march_searches,march_builds"};
            double total=0,first=0,maximum=0;int calls=0,searches=0;
            try
            {
                var state=JsonUtility.FromJson<CrownBattleState>(File.ReadAllText(statePath));battle.State=state;
                state.ActiveMap=JsonUtility.FromJson<CrownMapDefinition>(File.ReadAllText(mapPath));
                foreach(var site in state.Buildings)
                {
                    var definition=state.ActiveMap.Buildings.Find(item=>item.Id==site.Id);
                    if(site.Owner>=0 && site.CompletedConstruction.Count>0 &&
                        definition?.SettlementMenu is { BonusKind: not ECrownUnitBonusKind.None })
                        CrownSettlementEffectRules.ReplaceBuildingSources(state,site,definition,site.CompletedConstruction);
                }
                CrownFrontTopology.Initialize(state);
                int player=state.CurrentPlayer,turn=state.Armies[player].Info.OwnTurn;
                while(state.Winner==-2 && state.CurrentPlayer==player && state.Armies[player].Info.OwnTurn==turn)
                {
                    if(calls>=512)throw new InvalidOperationException("Snapshot turn did not finish");
                    int revision=state.Revision,before=state.FrontTopology.MarchSearchCount,builds=state.FrontTopology.MarchBuildCount;
                    var timer=System.Diagnostics.Stopwatch.StartNew();var action=CrownAiPlanner.Next(state);timer.Stop();
                    double ms=timer.Elapsed.TotalMilliseconds;total+=ms;maximum=Math.Max(maximum,ms);if(calls++==0)first=ms;
                    searches+=state.FrontTopology.MarchSearchCount-before;
                    records.Add(calls+","+revision+","+action.Kind+","+ms.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+","+
                        (state.FrontTopology.MarchSearchCount-before)+","+(state.FrontTopology.MarchBuildCount-builds));
                    string error=CrownActionRules.Execute(state,action);if(error!=null)throw new InvalidOperationException(error);
                    if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                }
                string result="decisions="+calls+" totalMs="+total.ToString("F3")+" coldFirstMs="+first.ToString("F3")+
                    " warmRemainderMs="+(total-first).ToString("F3")+" maxMs="+maximum.ToString("F3")+" marchSearches="+searches;
                File.WriteAllLines(output+".csv",records);File.WriteAllText(output+".txt",result);return result;
            }
            finally{battle.CollectToPool();}
        }
        public static string RunShortMatch(int rounds=30,uint seed=20261029,string left="republic-mayor",string right="republic-consul",string run="iter01")
        {
            Directory.CreateDirectory("AutoDoc/Temp/2026-10-29-front-rework/"+run);ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var input=StandardInput(left:left,right:right,seed:seed);
            return CrownRulesVerification.RunAiMatch(input,"AutoDoc/Temp/2026-10-29-front-rework/"+run+"/short-"+seed,recordPurchases:true,recordFronts:true,sampleRounds:rounds);
        }
    }
}
#endif
