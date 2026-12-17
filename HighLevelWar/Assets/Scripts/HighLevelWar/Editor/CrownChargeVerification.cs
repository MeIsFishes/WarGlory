using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownChargeVerification
    {
        public static string RunScan()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var state=new CrownBattleState{ActiveMap=new CrownMapDefinition{Width=20,Height=20},RandomState=12345,
                Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1}}}};
            var caster=CrownEconomyRules.AddUnit(state,"Empire_Knight",0,new CrownCell(5,5),false);
            var friend=CrownEconomyRules.AddUnit(state,"Empire_Archer",0,new CrownCell(6,5),false);
            var enemy=CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(8,5),false);enemy.Hp=1000;
            var c=TaskApi.CreateContext<TaskContextCrownSkill>();
            var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            void Context(string name,object value)=>typeof(TaskContextCrownSkill).GetField(name,fields).SetValue(c,value);
            bool ContextFlag(string name)=>(bool)typeof(TaskContextCrownSkill).GetField(name,fields).GetValue(c);
            var skill=DataApi.GetData<CrownSkillCsvData>("empire-charge");
            Context("State",state);Context("Unit",caster);Context("Cell",new CrownCell(6,5));Context("Skill",skill);
            double Fact(string name)=>c.GetBlackBoardDoubleValue("Charge."+name);
            TaskGroupInfo Graph()=>JsonApi.DeserializeFromString<TaskGroupInfo>(File.ReadAllText("Assets/Resources/Crown/Task/CrownSkillChargeScan.json"));
            void Set(TaskGroupInfo graph,string field,string value)
            {
                var node=graph.TaskInfos.Values.Single(n=>n.FullTypeName==typeof(TaskOnceCrownScan).FullName);
                int index=node.FieldInfos.FindIndex(f=>f.FieldName==field);
                var info=new TaskFieldInfo{FieldName=field,Value=value,ValueSource=ETaskFieldValueSource.Value};
                if(index<0)node.FieldInfos.Add(info);else node.FieldInfos[index]=info;
            }
            void Run(TaskGroupInfo graph)
            {
                TaskApi.RegisterTask("CrownScanVerification",graph);
                Check(TaskApi.ValidateImmediateDefinition("CrownScanVerification",typeof(TaskContextCrownSkill))==null,"scan graph remains synchronous after configurable changes");
                Check(TaskApi.RunImmediate("CrownScanVerification",c)==ETaskRunState.Succeeded,"configured scan executes");
            }
            try
            {
                c.ApplyBlackBoardInjection(skill.EffectBlackboard);
                // Direct graph execution bypasses the normal skill entry point's damage source binding.
                var impact=skill.EffectBlackboard.GetString("ImpactAttackId");
                if(impact==CrownAttackCsvData.OwnMeleeDamageSource)
                {
                    var resolve=typeof(CrownAttackProfile).GetMethod("ResolveAttackId",
                        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
                    c.SetBlackBoardObjectValue("ImpactAttackId",resolve.Invoke(null,new object[]{CrownBoardRules.UnitData(caster),impact}));
                }
                uint random=state.RandomState;int events=state.Events.Count;
                Run(Graph());Check(Fact("Distance")==1 && Fact("TravelDistance")==0 && Fact("HitId")==friend.Id,"distance includes first occupied collision cell");
                var tags=Graph();Set(tags,"StopUnitTags","Polearm");Run(tags);
                Check(Fact("Distance")==3 && Fact("TravelDistance")==2 && Fact("HitId")==enemy.Id && Fact("HitMatchesTags")==1,"tag filter passes nonmatching unit and reports matching polearm");
                var relation=Graph();Set(relation,"UnitRelation","Enemy");Run(relation);
                Check(Fact("HitId")==enemy.Id && Fact("HitEnemy")==1,"team filter selects first enemy");
                relation=Graph();Set(relation,"UnitRelation","Friendly");Run(relation);
                Check(Fact("HitId")==friend.Id && Fact("HitEnemy")==0,"team filter selects friendly unit");
                var all=Graph();Set(all,"StopUnitTags","Polearm, Mage");Set(all,"TagMatch","All");Run(all);
                Check(Fact("HitId")==-1 && Fact("Distance")==5 && Fact("HitMatchesTags")==0,"all-tags filter rejects partial matches and overwrites previous hit facts");
                state.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(7,5),Terrain=CrownTerrain.Hill});
                var terrain=Graph();Set(terrain,"StopOnUnits","False");Set(terrain,"AllowedTerrains","");Set(terrain,"StopTerrains","Hill%||%");Run(terrain);
                Check(Fact("Distance")==2 && Fact("TerrainHit")==1 && Fact("Terrain")== (int)CrownTerrain.Hill && Fact("EndX")==6,"stop terrain is configured independently of traversal terrain");
                Run(Graph());Check(Fact("HitId")==friend.Id,"default scan stops on unit before later terrain");
                var noUnits=Graph();Set(noUnits,"StopOnUnits","False");Run(noUnits);
                Check(Fact("Distance")==1 && Fact("TerrainHit")==0 && Fact("StopReason")== (int)ECrownScanStop.BlockedTerrain,"non-traversable terrain does not count as an impact");
                Context("Cell",new CrownCell(6,6));Run(Graph());Check(Fact("Valid")==0 && Fact("Distance")==0 && Fact("HitId")==-1,"invalid direction clears prior results");
                Context("Cell",new CrownCell(6,5));var zero=Graph();Set(zero,"Range","0");Run(zero);
                Check(Fact("Valid")==1 && Fact("Distance")==0 && Fact("EndX")==5,"zero-range scan preserves origin without stale collision");
                Check(state.RandomState==random && state.Events.Count==events && caster.Cell.Equals(new CrownCell(5,5)) && enemy.Hp==1000,"all scan variations preserve RNG, events, HP and positions");
                Check(!ContextFlag("Resolved"),"scanning never resolves a skill effect");
                Check(TaskApi.RunImmediate(skill.CastCellTask,c)==ETaskRunState.Succeeded,"direction query calls the same scan subgraph");
                var aiCells=(List<CrownCell>)typeof(TaskContextCrownSkill).GetField("AiCells",fields).GetValue(c);
                var cells=(List<CrownCell>)typeof(TaskContextCrownSkill).GetField("Cells",fields).GetValue(c);
                Check(ContextFlag("FilterAiCells") && !aiCells.Contains(new CrownCell(6,5)) && cells.Contains(new CrownCell(6,5)),
                    "AI uses configured enemy-only candidates while player can choose friendly collision");
                Check(!ContextFlag("ScanPreview") && Fact("HitId")==friend.Id,"query restores preview scope and leaves selected scan facts");
                state.ActiveMap.Terrain.Clear();friend.Cell=new CrownCell(5,8);CrownUnitChanges.Notify(state,CrownUnitChangeKind.Position,friend);
                c.SetBlackBoardDoubleValue("DamagePerCell",.5);c.SetBlackBoardDoubleValue("PushDistance",0);c.SetBlackBoardDoubleValue("Reflection",0);
                Check(TaskApi.RunImmediate("CrownSkillCharge",c)==ETaskRunState.Succeeded,"effect graph composes scanning, arithmetic, movement and damage");
                Check(Fact("Distance")==3 && c.GetBlackBoardDoubleValue("Damage.Scale")==2.5 && c.GetBlackBoardDoubleValue("Push.Range")==0,
                    "downstream arithmetic reads scan distance and configurable multipliers");
                Check(ContextFlag("Resolved") && caster.Cell.X==7 && enemy.Cell.X==8 && c.GetBlackBoardDoubleValue("Impact.Damage")>0,"zero configured push preserves collision damage and exposes resolved amount");
                int afterEvents=state.Events.Count,afterHp=enemy.Hp;var afterCell=caster.Cell;
                Context("ScanPreview",true);Context("Cell",new CrownCell(8,5));bool blocked=false;
                try{TaskApi.RunImmediate("CrownSkillCharge",c);}catch(InvalidOperationException){blocked=true;}
                Check(blocked && state.Events.Count==afterEvents && enemy.Hp==afterHp && caster.Cell.Equals(afterCell),
                    "preview context rejects effect submission before mutation");
                Context("ScanPreview",false);
                TaskGroupInfo MoveGraph(string valueKey)
                {
                    var graph=JsonApi.DeserializeFromString<TaskGroupInfo>(File.ReadAllText("Assets/Resources/Crown/Task/CrownSkillCharge.json"));
                    var move=graph.TaskInfos.First(x=>x.Value.FullTypeName==typeof(TaskOnceCrownSkillMove).FullName);
                    var root=graph.TaskInfos[graph.RootTaskId];
                    int tasksIndex=root.FieldInfos.FindIndex(f=>f.FieldName=="Tasks");
                    var tasks=root.FieldInfos[tasksIndex];tasks.Value=move.Key+"%||%";root.FieldInfos[tasksIndex]=tasks;
                    move.Value.FieldInfos.Clear();
                    foreach(var pair in new[]{("UnitId","-1"),("X",caster.Cell.X.ToString()),("Y",caster.Cell.Y.ToString()),("AnimationGroup","Charge"),("PresentationValueKey",valueKey)})
                        move.Value.FieldInfos.Add(new TaskFieldInfo{FieldName=pair.Item1,ValueSource=ETaskFieldValueSource.Value,Value=pair.Item2});
                    graph.TaskInfos.Clear();graph.TaskInfos.Add(graph.RootTaskId,root);graph.TaskInfos.Add(move.Key,move.Value);return graph;
                }
                TaskApi.RegisterTask("CrownMoveValueVerification",MoveGraph("Snapshot.Input"));
                c.SetBlackBoardDoubleValue("Snapshot.Input",0);
                Check(TaskApi.RunImmediate("CrownMoveValueVerification",c)==ETaskRunState.Succeeded,"optional presentation value can capture zero");
                var captured=state.Events[state.Events.Count-1];c.SetBlackBoardDoubleValue("Snapshot.Input",5);
                Check(captured.HasPresentationValue && captured.PresentationValue==0,"event retains value snapshot after the source blackboard changes");
                afterEvents=state.Events.Count;afterCell=caster.Cell;
                TaskApi.RegisterTask("CrownMoveMissingValueVerification",MoveGraph("Snapshot.Missing"));blocked=false;
                try{TaskApi.RunImmediate("CrownMoveMissingValueVerification",c);}catch(KeyNotFoundException){blocked=true;}
                Check(blocked && state.Events.Count==afterEvents && caster.Cell.Equals(afterCell),"missing presentation value is rejected before move or journal changes");
                c.SetBlackBoardDoubleValue("Snapshot.Input",double.NaN);blocked=false;
                try{TaskApi.RunImmediate("CrownMoveValueVerification",c);}catch(ArgumentException){blocked=true;}
                Check(blocked && state.Events.Count==afterEvents && caster.Cell.Equals(afterCell),"non-finite presentation value is rejected before move or journal changes");
                File.WriteAllLines("AutoDoc/Temp/2026-11-15-ConfigurableScan-Verification.txt",checks);
                return checks.Count+" configurable scan checks passed";
            }
            finally{c.CollectToPool();foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
        }
        public static string RunUnifiedHit()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var state=new CrownBattleState{ActiveMap=new CrownMapDefinition{Width=12,Height=12}};
            var battle=ObjectPool<CrownBattleComponent>.Alloc();battle.State=state;
            var actor=new CrownUnitState{Id=1,UnitId="Empire_Knight",Hp=100,Cell=new CrownCell(5,5)};
            var target=new CrownUnitState{Id=2,UnitId="Empire_Archer",Hp=100,Cell=new CrownCell(6,5)};
            battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
            try
            {
                foreach(string kind in new[]{"攻击","反击","散射","区域伤害","疆域伤害"})
                foreach(bool fatal in new[]{false,true})foreach(bool suppressed in new[]{false,true})
                {
                    var e=new CrownBattleEvent{Kind=kind,Actor=kind=="疆域伤害"?-1:actor.Id,Target=target.Id,Cell=target.Cell,
                        HpLoss=1,HpAfter=fatal?0:99,AttackId=kind=="疆域伤害"?null:"Empire_Knight_PrimaryAttack",SuppressHitReaction=suppressed};
                    var reaction=CrownPresentation.ResolveHitReaction(battle,e,target,kind=="疆域伤害"?null:actor);
                    Check(reaction.Enabled==(fatal || !suppressed),kind+" shared entry respects survival suppression and always finishes fatal reaction");
                    if(!reaction.Enabled)continue;
                    Check(reaction.Fatal==fatal && reaction.Duration>0,kind+" branches only on resolved survival");
                    Check(Mathf.Abs(reaction.OpacityAt(reaction.Duration*.5f)-(fatal?.5f:1))<.0001f,kind+" shared clock fades only fatal outcome");
                    if(fatal)Check(reaction.Animation.Id=="Empire_Archer_HitReaction_Heavy",kind+" lethal one-HP loss chooses existing heavy pose");
                }
                var marker=new CrownBattleEvent{Kind="死亡",Actor=actor.Id,Target=target.Id,Cell=target.Cell};
                Check(!CrownPresentation.ResolveHitReaction(battle,marker,target,actor).Enabled && CrownPresentation.Duration(battle,marker)==0,
                    "death journal never selects a reaction or starts a separate animation clock");
                foreach(bool skip in new[]{false,true})
                {
                    state.Phase=CrownPhase.Presenting;state.PhaseAfterPresentation=CrownPhase.Ready;
                    battle.AnnouncedTurnPlayer=state.CurrentPlayer;battle.AnnouncedOwnTurn=state.Armies[0].Info.OwnTurn;
                    // Environmental loss suppresses normal hit reactions but lethal loss still owns its fade and cleanup.
                    battle.PresentationEvents.Clear();battle.PresentationIndex=0;battle.PresentationTime=0;
                    battle.VisualUnits.Clear();
                    var visual=new CrownUnitState{Id=3,UnitId="Empire_Archer",Hp=1,Cell=new CrownCell(7,7)};
                    battle.VisualUnits.Add(visual);
                    var hit=new CrownBattleEvent{Kind="疆域伤害",Actor=-1,Target=visual.Id,Cell=visual.Cell,HpLoss=1,HpAfter=0,SuppressHitReaction=true};
                    battle.PresentationEvents.Add(hit);battle.PresentationEvents.Add(new CrownBattleEvent{Kind="死亡",Actor=-1,Target=visual.Id,Cell=visual.Cell});
                    CrownPresentation.SetResourcesEnabled(battle,false);
                    float duration=CrownPresentation.Duration(battle,hit);
                    CrownPresentation.Tick(battle,skip?100:duration*.5f,skip);
                    if(!skip)
                    {
                        Check(battle.VisualUnits.Exists(x=>x.Id==3) && battle.PresentationIndex==0,
                            "environmental lethal victim remains during the shared reaction");
                        CrownPresentation.Tick(battle,duration*.5f+.001f,false);
                    }
                    Check(!battle.VisualUnits.Exists(x=>x.Id==3) && battle.PresentationIndex>=2,
                        "environmental damage completes cleanup and consumes death marker once, skip="+skip);
                }
                File.WriteAllLines("AutoDoc/Temp/2026-11-15-UnifiedHit-Verification.txt",checks);
                return checks.Count+" unified hit checks passed";
            }
            finally
            {
                battle.VisualUnits.Clear();battle.Animations.Clear();battle.State=null;battle.CollectToPool();
                actor.CollectToPool();target.CollectToPool();
            }
        }
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();var states=new List<CrownBattleState>();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="charge-verification",Width=20,Height=20};
                map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Anchor=new CrownCell(18,18)});
                map.Buildings.Add(new CrownBuildingDefinition{Id="enemy-home",Headquarters=true,Anchor=new CrownCell(1,18)});
                var s=new CrownBattleState{ActiveMap=map,MapId=map.Id,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire,Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},
                        new CrownArmyState{Info={Faction=CrownFaction.Empire,Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                s.Buildings.Add(new CrownBuildingState{Id="home",Owner=0,Tier=3});
                s.Buildings.Add(new CrownBuildingState{Id="enemy-home",Owner=1,Tier=3});
                states.Add(s);return s;
            }
            CrownUnitState Knight(CrownBattleState s)
            {var u=CrownEconomyRules.AddUnit(s,"Empire_Knight",0,new CrownCell(7,7),false);CrownSkillRules.Grant(u,"empire-charge");return u;}
            string Cast(CrownBattleState s,CrownUnitState u,CrownCell d)=>CrownSkillRules.Execute(s,new CrownAction{Kind=CrownActionKind.Skill,Unit=u.Id,SkillId="empire-charge",Destination=new CrownCell(u.Cell.X+d.X,u.Cell.Y+d.Y)});
            try
            {
                var tech=DataApi.GetData<CrownTechnologyCsvData>("empire-charge");tech.Validate();
                Check(tech.Tier==3 && tech.Food>0 && tech.Gold>0 && !tech.Placeholder,"technology tier, price and release state");
                Check(tech.Source()!=null,"technology Describe validates active skill grant");
                var grant=State();var existing=CrownEconomyRules.AddUnit(grant,"Empire_Knight",0,new CrownCell(2,2),false);
                var other=CrownEconomyRules.AddUnit(grant,"Empire_Knight",1,new CrownCell(3,2),false);
                var spear=CrownEconomyRules.AddUnit(grant,"Empire_Spearman",0,new CrownCell(4,2),false);
                Check(!existing.Skills.Any(x=>x.Id==tech.Id),"knight locked before research");
                grant.Armies[0].Economy.Food=grant.Armies[0].Economy.Gold=1000;
                var headquarters=grant.Buildings[0];headquarters.Tier=2;
                Check(CrownTechnologyRules.Problems(grant,0,tech).Count>0,"research requires tier three headquarters");headquarters.Tier=3;
                Check(CrownTechnologyRules.Start(grant,headquarters,tech.Id)==null && grant.Armies[0].Economy.Food==1000-tech.Food && grant.Armies[0].Economy.Gold==1000-tech.Gold,"research pays the configured cost once");
                CrownTechnologyRules.Complete(grant,headquarters);
                Check(existing.Skills.Count(x=>x.Id==tech.Id)==1 && other.Skills.Count==0 && spear.Skills.Count==0,"completion grants only owner's knights");
                var born=CrownEconomyRules.AddUnit(grant,"Empire_Knight",0,new CrownCell(5,2),false);
                CrownTechnologyRules.ApplyOwnedToUnit(grant,existing);
                Check(born.Skills.Any(x=>x.Id==tech.Id) && existing.Skills.Count(x=>x.Id==tech.Id)==1,"spawn inherits and repeated grant deduplicates");
                var skill=DataApi.GetData<CrownSkillCsvData>(tech.Id);
                Check(TaskApi.ValidateImmediateDefinition(skill.CastCellTask,typeof(TaskContextCrownSkill))==null &&
                    TaskApi.ValidateImmediateDefinition(skill.EffectTask,typeof(TaskContextCrownSkill))==null,"charge graphs meet synchronous skill contract: "+TaskApi.ValidateImmediateDefinition(skill.EffectTask,typeof(TaskContextCrownSkill)));
                foreach(var d in new[]{new CrownCell(0,-1),new CrownCell(1,0),new CrownCell(0,1),new CrownCell(-1,0)})
                {
                    var s=State();var u=Knight(s);uint rng=s.RandomState;int count=s.Events.Count;
                    Check(CrownSkillRules.Error(s,u,skill,null,new CrownCell(7+d.X,7+d.Y))==null && s.RandomState==rng && s.Events.Count==count,"direction preview is pure "+d);
                    Check(Cast(s,u,d)==null && u.Cell.Equals(new CrownCell(7+d.X*5,7+d.Y*5)) && u.Acted,"empty charge moves five cells and spends attack "+d);
                    Check(Cast(s,u,d)!=null,"second charge rejected after attack action "+d);
                }
                {
                    var s=State();
                    var george=CrownEconomyRules.AddUnit(s,"Empire_George",0,new CrownCell(7,7),false,
                        startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"GEORGE-CHARGE"}});
                    var target=CrownEconomyRules.AddUnit(s,"Empire_Archer",1,new CrownCell(9,7),false);
                    Check(george.Skills.Count(x=>x.Id==skill.Id)==1 && Cast(s,george,new CrownCell(1,0))==null,"George learns and casts the shared charge");
                    Check(s.Events.Any(x=>x.Kind=="区域伤害" && x.Target==target.Id && x.AttackId=="Empire_George_PrimaryAttack"),
                        "George resolves his own attack without changing the knight's skill");
                }
                for(int distance=1;distance<=5;distance++)
                {
                    var s=State();var u=Knight(s);var target=CrownEconomyRules.AddUnit(s,"Empire_Archer",1,new CrownCell(7+distance,7),false);
                    target.Hp=1000;int original=target.Hp;
                    uint seed=s.RandomState;var profile=new CrownAttackProfile(CrownBoardRules.UnitData(u),"Empire_Knight_PrimaryAttack");
                    int roll=CrownCombatRules.RollDamage(s,profile.Minimum,profile.Maximum);s.RandomState=seed;
                    int armor=CrownCombatRules.Armor(s,target);
                    Check(Cast(s,u,new CrownCell(1,0))==null,"enemy collision resolves at distance "+distance);
                    Check(u.Cell.X==7+distance-1 && target.Cell.X==7+distance*2,"stop before first victim and push by charge distance "+distance);
                    var hit=s.Events.First(x=>x.Kind=="区域伤害" && x.Target==target.Id);
                    Check(hit.DamageRoll==(int)Math.Max(1,Math.Floor(roll*(1+distance*.2)-armor)) && original-target.Hp==hit.DamageRoll,"panel damage gains twenty percent per cell "+distance);
                    var push=s.Events.First(x=>x.SubjectId=="ChargePush");
                    var pushClip=DataApi.GetData<CrownAnimationData>("Empire_Knight_ChargePush");
                    var pushStyle=CrownAnimationPresentationStyles.Resolve(pushClip,push,u,target,false,false);
                    Check(push.HasPresentationValue && push.PresentationValue==distance && Mathf.Abs(pushStyle.Echo.ToScale-(1.2f+(distance-1)*.1f))<.0001f,
                        "impact echo uses captured collision distance, distance="+distance);
                    Check(pushStyle.Displacement.Duration==1.2f && Mathf.Abs(pushStyle.Displacement.Travel(push,1.2f).x-distance*48)<.001f,
                        "longer push reaches its endpoint in fixed 1.2 seconds, distance="+distance);
                }
                {
                    var s=State();var u=Knight(s);var friend=CrownEconomyRules.AddUnit(s,"Empire_Spearman",0,new CrownCell(10,7),false);friend.Hp=1000;
                    CrownEconomyRules.AddUnit(s,"Empire_Archer",1,new CrownCell(12,7),false);
                    int protection=u.Hp+u.Shield;
                    Check(Cast(s,u,new CrownCell(1,0))==null && u.Cell.X==9 && friend.Cell.X==10,"friendly polearm stops charge without push");
                    var hit=s.Events.First(x=>x.Kind=="区域伤害" && x.Target==friend.Id);
                    Check(protection-u.Hp-u.Shield==Math.Floor(hit.DamageRoll*.5),"polearm reflects half resolved damage through shields");
                }
                foreach(var terrain in new[]{CrownTerrain.Forest,CrownTerrain.Hill,CrownTerrain.Water,CrownTerrain.Bridge,CrownTerrain.Road})
                {
                    var s=State();var u=Knight(s);s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(10,7),Terrain=terrain});
                    int protection=u.Hp+u.Shield;
                    Check(Cast(s,u,new CrownCell(1,0))==null && u.Cell.X==(terrain==CrownTerrain.Road?12:9),"terrain blocks or permits charge "+terrain);
                    Check((protection>u.Hp+u.Shield)==(terrain==CrownTerrain.Forest),"only forest terrain reflects "+terrain);
                }
                {
                    var s=State();var u=Knight(s);s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=u.Cell,Terrain=CrownTerrain.Forest});
                    Check(Cast(s,u,new CrownCell(1,0))!=null && !u.Acted,"non-flat starting cell cannot charge");
                }
                {
                    var s=State();var u=Knight(s);var skillState=u.Skills[0];u.Skills.Clear();
                    Check(Cast(s,u,new CrownCell(1,0))!=null && !u.Acted,"unowned skill cannot charge");u.Skills.Add(skillState);
                    Check(CrownSkillRules.Error(s,u,skill,null,new CrownCell(8,8))!=null && !u.Acted,"diagonal direction is rejected without action cost");
                    s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(8,7),Terrain=CrownTerrain.Hill});
                    Check(Cast(s,u,new CrownCell(1,0))!=null && u.Cell.Equals(new CrownCell(7,7)) && !u.Acted,"immediately blocked nonforest direction cannot charge");
                }
                foreach(bool skip in new[]{false,true})
                {
                    var s=State();var u=Knight(s);var enemy=CrownEconomyRules.AddUnit(s,"Empire_Spearman",1,new CrownCell(10,7),false);enemy.Hp=1000;
                    var battle=ObjectPool<CrownBattleComponent>.Alloc();battle.State=s;battle.AnnouncedTurnPlayer=0;battle.AnnouncedOwnTurn=1;
                    try
                    {
                        CrownPresentation.SetResourcesEnabled(battle,false);CrownPresentation.Capture(battle);
                        Check(CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.Skill,Player=0,Revision=s.Revision,
                            Unit=u.Id,SkillId=skill.Id,Destination=new CrownCell(8,7)})==null,"official action accepts charge, skip="+skip);
                        CrownActionScheduling.Seal(battle);
                        CrownPresentation.BeginEvent(battle);
                        var charge=battle.PresentationEvents[0];
                        float travelSeconds=CrownPresentation.Duration(battle,charge);
                        Check(Mathf.Abs(travelSeconds-1.2f)<.0001f,"charge clock ends at accelerated arrival");
                        if(!skip)
                        {
                            int hp=battle.VisualUnits.Find(x=>x.Id==enemy.Id).Hp;
                            CrownPresentation.Tick(battle,travelSeconds-.001f,false);
                            Check(battle.PresentationIndex==0 && battle.VisualUnits.Find(x=>x.Id==enemy.Id).Hp==hp,"victim health unchanged before contact");
                            CrownPresentation.Tick(battle,.002f,false);
                            var pushEvent=battle.PresentationEvents[battle.PresentationIndex];
                            var impact=CrownPresentation.DisplacementImpact(battle,pushEvent);
                            Check(impact.HasValue && battle.VisualUnits.Find(x=>x.Id==enemy.Id).Hp==impact.Value.HpAfter && impact.Value.HpAfter<hp,
                                "damage appears at contact while push begins");
                            Check(CrownPresentation.FacesLeft(battle,enemy.Id),"victim interaction direction recorded immediately at contact");
                            Check(CrownPresentation.Duration(battle,pushEvent)<=1.2001f,"push and hit finish within 1.2 seconds");
                            Check(battle.VisualUnits.Find(x=>x.Id==enemy.Id).Cell.X==10,"victim remains at push origin until shared displacement completes");
                            float before=battle.PresentationTime;
                            CrownPresentation.Tick(battle,0,false);
                            Check(battle.PresentationTime==before,"zero delta preserves charge event clock");
                            CrownPresentation.Tick(battle,.2f,false);
                            Check(battle.PresentationEvents[battle.PresentationIndex].Equals(pushEvent) &&
                                battle.VisualUnits.Find(x=>x.Id==enemy.Id).Hp==impact.Value.HpAfter,"push and damage share a clock without repeated damage");
                        }
                        CrownPresentation.Tick(battle,100,skip);
                        for(int remaining=0;remaining<16 && battle.VisualSnapshot;remaining++)CrownPresentation.Tick(battle,100,skip);
                        Check(u.Cell.X==9 && enemy.Cell.X==13,"presentation consumption never repeats displacement, skip="+skip);
                        Check(!CrownPresentation.FacesLeft(battle,u.Id),"push echo preserves charge facing, skip="+skip);
                        Check(!battle.VisualSnapshot,"completed charge releases its snapshot, skip="+skip+" phase="+s.Phase+" cursor="+battle.PresentationIndex+" count="+battle.PresentationEvents.Count+" time="+battle.PresentationTime);
                    }
                    finally{CrownPresentation.ClearAllSnapshots(battle);battle.State=null;battle.CollectToPool();}
                }
                foreach(bool fatal in new[]{false,true})
                {
                    var s=State();var u=Knight(s);var v=CrownEconomyRules.AddUnit(s,"Empire_Archer",1,new CrownCell(10,7),false);
                    v.Hp=fatal?1:1000;v.Shield=0;int victimId=v.Id;
                    CrownEconomyRules.AddUnit(s,"Empire_Spearman",1,new CrownCell(11,7),false);
                    var battle=ObjectPool<CrownBattleComponent>.Alloc();battle.State=s;battle.AnnouncedTurnPlayer=0;battle.AnnouncedOwnTurn=1;
                    try
                    {
                        CrownPresentation.SetResourcesEnabled(battle,false);CrownPresentation.Capture(battle);
                        Check(CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.Skill,Player=0,Revision=s.Revision,
                            Unit=u.Id,SkillId=skill.Id,Destination=new CrownCell(8,7)})==null,"blocked push charge accepted, fatal="+fatal);
                        CrownActionScheduling.Seal(battle);CrownPresentation.BeginEvent(battle);
                        float arrival=CrownPresentation.Duration(battle,battle.PresentationEvents[0]);
                        CrownPresentation.Tick(battle,arrival+.001f,false);
                        var push=battle.PresentationEvents[battle.PresentationIndex];
                        var hit=CrownPresentation.DisplacementImpact(battle,push);
                        var visual=battle.VisualUnits.Find(x=>x.Id==victimId);
                        Check(hit.HasValue && visual!=null && visual.Hp==hit.Value.HpAfter && (visual.Hp<=0)==fatal &&
                            push.Cell.Equals(push.DisplacementOrigin),"blocked victim takes damage at contact, fatal="+fatal);
                        var hitClip=battle.Animations.Event(battle,"Hit",CrownBoardRules.UnitData(visual).VisualId,hit.Value,CrownBoardRules.UnitData(visual).Hp);
                        Check(hitClip.Kind==CrownAnimationKind.Hit && CrownPresentation.PoseDuration(battle,hitClip,hit.Value,visual,u)>0,
                            "blocked impact resolves existing hit animation, fatal="+fatal);
                        float remaining=CrownPresentation.Duration(battle,push)-battle.PresentationTime;
                        CrownPresentation.Tick(battle,remaining+.001f,false);
                        Check(!fatal || !battle.VisualUnits.Exists(x=>x.Id==victimId),
                            "fatal victim is released after the first reaction without a second death animation");
                        for(int n=0;n<16 && battle.VisualSnapshot;n++)CrownPresentation.Tick(battle,100,false);
                        Check(!battle.VisualSnapshot && (s.Units.Find(x=>x.Id==victimId)==null)==fatal,
                            "blocked impact completes and settles death, fatal="+fatal);
                    }
                    finally{CrownPresentation.ClearAllSnapshots(battle);battle.State=null;battle.CollectToPool();}
                }
                {
                    var s=State();var u=Knight(s);var v=CrownEconomyRules.AddUnit(s,"Empire_Archer",1,new CrownCell(10,7),false);v.Hp=1000;
                    CrownEconomyRules.AddUnit(s,"Empire_Spearman",1,new CrownCell(11,7),false);
                    Check(Cast(s,u,new CrownCell(1,0))==null && v.Cell.X==10,"occupied push destination preserves target footprint");
                    var push=s.Events.First(x=>x.SubjectId=="ChargePush");
                    var clip=DataApi.GetData<CrownAnimationData>("Empire_Knight_ChargePush");
                    var style=CrownAnimationPresentationStyles.Resolve(clip,push,u,v,false,false);
                    Check(style.Echo.FollowDisplacement && style.Echo.Duration==1.2f && style.Echo.Sample(.6f,out _,out float alpha) && Mathf.Abs(alpha-.325f)<.0001f && !style.Echo.Sample(1.2f,out _,out _),"follow echo fades on shared clock and ends at 1.2 seconds");
                    Check(style.Echo.FromScale==1 && Mathf.Abs(style.Echo.ToScale-1.4f)<.0001f && style.Echo.Sample(.3f,out float impactScale,out _) && impactScale>1,
                        "impact echo expands immediately even when push destination is blocked");
                    var move=s.Events.First(x=>x.SubjectId=="Charge");var action=DataApi.GetData<CrownAnimationData>("Empire_Knight_Charge");
                    var start=CrownAnimationPresentationStyles.Resolve(action,move,u,u,false,false);
                    Check(start.Displacement.Delay==0 && start.Displacement.Travel(move,.1f).x>0 &&
                        start.Displacement.Travel(move,.3f).magnitude<start.Displacement.Travel(move,.6f).magnitude*.5f &&
                        Mathf.Abs(start.Displacement.Travel(move,1.2f).x-96)<.001f && start.Echo.ToScale==1.5f,
                        "charge starts immediately, accelerates alongside echo and reaches stop at event end");
                }
                CrownUnitModelRules.ValidateCatalog();Check(true,"unit models resolve charge action groups");
                var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                GameObject root=null;
                try
                {
                    root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),preview);
                    var view=root.GetComponent<CrownUnitView>();var renderer=root.AddComponent<CrownUnitController>();
                    renderer.SetView(view);renderer.Bind();renderer.UnitStatus(null,false);
                    var clip=DataApi.GetData<CrownAnimationData>("Empire_Knight_Charge");
                    var frame=clip.Frames[0];var sprite=ResourceApi.LoadSprite(frame.SpriteKey);
                    var idle=ResourceApi.LoadSprite(DataApi.GetData<CrownAnimationData>("Empire_Knight_Idle").Frames[0].SpriteKey);
                    renderer.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find(clip.VisualId));
                    foreach(bool left in new[]{false,true})foreach(float seconds in new[]{0f,.1f,.6f,1.2f})
                    {
                        var offset=new Vector2((left?-1:1)*48*seconds,0);
                        renderer.Paint(idle,0);renderer.Animate(Vector2.zero,1,"",0);
                        renderer.Pose(sprite,frame,left);renderer.Present(default,seconds,null,null,displacement:offset);
                        Check(view.Unit.sprite==sprite,"production renderer preserves charge frame from start, left="+left+", time="+seconds);
                        Check((renderer.DrawPosition-renderer.DrawRoot.anchoredPosition-offset).sqrMagnitude<.0001f,
                            "production renderer preserves displacement alongside pose, time="+seconds);
                    }
                    using var preload=BbxCommon.Ui.UiApi.EditorOperation.BeginPreloadedViewValidationScope();
                    var productionView=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownProduction.prefab").GetComponent<CrownProductionView>();
                    var production=(CrownProductionController)BbxCommon.Ui.UiApi.OpenUiController(productionView,BbxCommon.Ui.UiApi.GetUiControllerTypeId(productionView),root.transform,false);
                    var boardRoot=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownBoard.prefab"),preview);
                    try
                    {
                        var board=boardRoot.AddComponent<CrownBoardController>();board.SetView(boardRoot.GetComponent<CrownBoardView>());
                        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                        var type=typeof(CrownBoardController);
                        var state=State();var knight=Knight(state);var victim=CrownEconomyRules.AddUnit(state,"Empire_Archer",1,new CrownCell(10,7),false);
                        var battle=ObjectPool<CrownBattleComponent>.Alloc();battle.State=state;
                        battle.VisualUnits.Add(knight);battle.VisualUnits.Add(victim);
                        type.GetField("component",flags).SetValue(board,battle);
                        ((Dictionary<int,CrownUnitController>)type.GetField("unitDrawings",flags).GetValue(board)).Add(victim.Id,renderer);
                        try
                        {
                            var push=new CrownBattleEvent{Kind="技能动画",Actor=knight.Id,Target=victim.Id,SubjectId="ChargePush",
                                HasDisplacement=true,DisplacementOrigin=victim.Cell,Cell=new CrownCell(13,7)};
                            var hit=new CrownBattleEvent{Kind="区域伤害",Actor=knight.Id,Target=victim.Id,Cell=victim.Cell,HpLoss=10,HpAfter=50,AttackId="Empire_Knight_PrimaryAttack"};
                            var heavySprite=ResourceApi.LoadSprite(DataApi.GetData<CrownAnimationData>("Empire_Archer_HitReaction_Heavy").Frames[0].SpriteKey);
                            ResourceApi.LoadSprite(DataApi.GetData<CrownAnimationData>("Empire_Archer_HitReaction_Light").Frames[0].SpriteKey);
                            battle.PresentationEvents.Add(push);battle.PresentationEvents.Add(hit);
                            renderer.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find("Empire_Archer"));
                            var method=type.GetMethod("DrawEventTarget",flags);
                            Vector2 Draw(float time)
                            {
                                method.Invoke(board,new object[]{hit,knight,victim,time,0f,time/1.2f,DataApi.GetData<CrownPresentationData>(),state.ActiveMap,-1,(CrownBattleEvent?)push});
                                return renderer.DrawPosition-renderer.DrawRoot.anchoredPosition;
                            }
                            var start=Draw(0);var middle=Draw(.6f);
                            Check(middle.x>start.x+48,"actual board target drawing visibly retreats during charge impact");
                            push.Cell=push.DisplacementOrigin;
                            battle.PresentationEvents[0]=push;
                            start=Draw(0);middle=Draw(.6f);
                            Check(middle.x>start.x+1,"blocked charge still uses ordinary attack recoil in actual board drawing");
                            hit.HpAfter=0;battle.PresentationEvents[1]=hit;
                            Draw(.6f);
                            Check(view.Unit.color.a>0 && view.Unit.color.a<1 && view.Unit.sprite==heavySprite,
                                "actual board uses the same target drawing with heavy pose and fade for fatal damage; alpha="+view.Unit.color.a+", sprite="+view.Unit.sprite?.name);
                            push.Cell=new CrownCell(13,7);
                            var impactClip=DataApi.GetData<CrownAnimationData>("Empire_Knight_ChargePush");
                            var impactStyle=CrownAnimationPresentationStyles.Resolve(impactClip,push,knight,victim,false,false);
                            foreach(float distance in new[]{0f,1f,2f,3f,4f,5f,8f})
                            {
                                var sample=push;sample.HasPresentationValue=true;sample.PresentationValue=distance;
                                var scaled=CrownPresentation.Style(battle,impactClip,sample,knight,victim);
                                float expected=1.2f+(Mathf.Clamp(distance,1,5)-1)*.1f;
                                Check(Mathf.Abs(scaled.Echo.ToScale-expected)<.0001f,"animation graph clamps and maps distance without stale style cache, distance="+distance);
                                renderer.Animate(Vector2.zero,1,"",0);renderer.Pose(sprite,frame,false);
                                renderer.Present(scaled,.6f,knight,victim);
                                scaled.Echo.Sample(.6f,out float expectedScale,out _);
                                Check(Mathf.Abs(view.PoseEcho.rectTransform.localScale.x/view.Unit.rectTransform.localScale.x-expectedScale)<.0001f,
                                    "production echo applies distance-dependent scale, distance="+distance);
                            }
                            var legacy=CrownPresentation.Style(battle,impactClip,push,knight,victim);
                            Check(!push.HasPresentationValue && legacy.Echo.ToScale==1.5f,"events without a value preserve authored fallback scale");
                            renderer.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find("Empire_Knight"));
                            foreach(bool left in new[]{false,true})foreach(float time in new[]{0f,.3f,.6f,1.199f})
                            {
                                renderer.Animate(Vector2.zero,1,"",0);renderer.Pose(sprite,frame,left);
                                renderer.Present(impactStyle,time,knight,victim);
                                var body=view.Unit.rectTransform.anchoredPosition;
                                renderer.ShowPoseEcho(impactStyle.Echo,time,impactStyle.Displacement.Travel(push,time));
                                impactStyle.Echo.Sample(time,out float scale,out float opacity);
                                Check(view.PoseEcho.enabled && view.PoseEcho.sprite==sprite && Mathf.Abs(view.PoseEcho.rectTransform.localScale.x/view.Unit.rectTransform.localScale.x-scale)<.0001f,
                                    "production impact echo uses expanding knight pose, left="+left+", time="+time);
                                Check((view.PoseEcho.rectTransform.anchoredPosition-body-impactStyle.Displacement.Travel(push,time)).sqrMagnitude<.001f &&
                                    view.Unit.rectTransform.anchoredPosition==body && Mathf.Abs(view.PoseEcho.color.a-opacity)<.0001f,
                                    "impact expansion preserves knight body and follows push while fading, time="+time);
                            }
                            renderer.ShowPoseEcho(impactStyle.Echo,1.2f);
                            Check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null,"impact expansion releases echo at the original event end");
                        }
                        finally{battle.VisualUnits.Clear();battle.Animations.Clear();battle.State=null;battle.CollectToPool();}
                    }
                    finally{UnityEngine.Object.DestroyImmediate(boardRoot);production.Destroy();}
                }
                finally
                {
                    if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
                }
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;
                foreach(var lang in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(lang);
                    Check(!skill.Description.Contains("{") && !tech.Description.Contains("{") && ResourceApi.LoadSprite(skill.IconKey)!=null,lang+" descriptions and icon resolve");
                }
                File.WriteAllLines("AutoDoc/Temp/empire-charge-verification.txt",checks);
                return checks.Count+" charge checks passed";
            }
            finally
            {
                foreach(var s in states){foreach(var u in s.Units)u.CollectToPool();s.Units.Clear();}
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
    }
}

