using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownCastShapeVerification
    {
        // Editor tests inspect the existing internal query without widening the gameplay API.
        private sealed class QueryResult
        {
            private readonly TaskContextCrownSkill context;
            public readonly List<CrownCell> Cells,HintCells;
            public QueryResult(CrownBattleState state,CrownUnitState unit,CrownSkillCsvData skill,CrownCell cell)
            {
                context=(TaskContextCrownSkill)typeof(CrownSkillRules).GetMethod("QueryCells",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{state,unit,skill,cell,true});
                Cells=(List<CrownCell>)typeof(TaskContextCrownSkill).GetField("Cells",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(context);
                HintCells=(List<CrownCell>)typeof(TaskContextCrownSkill).GetField("HintCells",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(context);
            }
            public void CollectToPool()=>context.CollectToPool();
        }
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();var states=new List<CrownBattleState>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
            var skill=DataApi.GetData<CrownSkillCsvData>("grizzik-summon-ogre");
            var definition=DataApi.GetData<CrownUnitCsvData>("Goblin_GrizzikFusion_Ogre");
            void Configure(int width,int height,int min=1,int max=1)
            {
                definition.FootprintWidth=width;definition.FootprintHeight=height;
                if(!TaskBlackboardInjection.TryParse("TargetType,int,3;MinRange,int,"+min+";Range,int,"+max+";GridColor,string,#66CCFF66",out var injection,out var error))throw new Exception(error);
                skill.CastCellBlackboard=injection;
            }
            (CrownBattleState state,CrownUnitState hero) State()
            {
                var map=new CrownMapDefinition{Id="cast-shape-verification",Width=18,Height=18};
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Goblin,Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},
                    new CrownArmyState{Info={Faction=CrownFaction.Empire,Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}},Intel=new[]{new CrownIntel(),new CrownIntel()}};
                states.Add(s);CrownEconomyRules.AddUnit(s,"Shared_Priest",1,new CrownCell(17,17),false);
                var hero=CrownEconomyRules.AddUnit(s,"Goblin_Grizzik",0,new CrownCell(7,7),false);
                CrownSkillRules.Grant(hero,skill.Id);hero.Sp=80;return (s,hero);
            }
            CrownCell[] Cells(CrownBattleState s,CrownUnitState hero,CrownCell selected=default)
            {var c=new QueryResult(s,hero,skill,selected);try{return c.Cells.ToArray();}finally{c.CollectToPool();}}
            string Cast(CrownBattleState s,CrownUnitState hero,CrownCell cell)
                =>CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId=skill.Id,Destination=cell});
            try
            {
                foreach(var size in new[]{new Vector2Int(1,1),new Vector2Int(2,2),new Vector2Int(3,3),new Vector2Int(2,3),new Vector2Int(3,2)})
                {
                    var original=new CrownUnitFootprint(new CrownCell(4,8),size.x,size.y);var recorded=CrownSkillAreaRules.RecordedCell(original);
                    var restored=CrownSkillAreaRules.FromRecordedCell(recorded,size.x,size.y);
                    Check(restored.Anchor.Equals(original.Anchor) && restored.Center==original.Center,"record roundtrip "+size);
                    Check(recorded.Equals(size.x%2==1 && size.y%2==1?new CrownCell(4+size.x/2,8-size.y/2):original.Anchor),"center-cell versus lower-left "+size);
                    var pointer=original.Center+new Vector2(.21f,-.27f);var snapped=CrownSkillAreaRules.SnapCell(pointer,size.x,size.y);
                    Check(snapped.Equals(recorded),"nearest geometric center "+size);
                    var chosen=CrownSkillAreaRules.FromRecordedCell(snapped,size.x,size.y);
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    {
                        var alternative=new CrownUnitFootprint(new CrownCell(original.Anchor.X+dx,original.Anchor.Y+dy),size.x,size.y);
                        Check((chosen.Center-pointer).sqrMagnitude<=(alternative.Center-pointer).sqrMagnitude,"snap minimizes center distance "+size+" "+dx+","+dy);
                    }
                    Configure(size.x,size.y);var test=State();var candidates=Cells(test.state,test.hero);
                    Check(candidates.Length==(size.x==1 && size.y==1?4:2*(size.x+size.y)) && candidates.Distinct().Count()==candidates.Length,"all edge placements, no duplicate records "+size);
                    var area=new CrownUnitFootprint(new CrownCell(8,7),size.x,size.y);var request=CrownSkillAreaRules.RecordedCell(area);
                    var query=new QueryResult(test.state,test.hero,skill,request);
                    try{Check(query.Cells.Contains(request) && query.HintCells.ToHashSet().SetEquals(Enumerable.Range(0,size.x*size.y).Select(area.CellAt)),"record and complete preview footprint agree "+size);}
                    finally{query.CollectToPool();}
                    uint random=test.state.RandomState;
                    Check(typeof(CrownSkillRules).GetMethod("AiAction",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{test.state,test.hero}) is CrownAction ai && candidates.Contains(ai.Destination),"AI records candidate coordinate "+size);
                    Check(test.state.RandomState==random,"preview and AI preserve random stream "+size);
                    var saved=JsonUtility.FromJson<CrownAction>(JsonUtility.ToJson(new CrownAction{Kind=CrownActionKind.Skill,Unit=test.hero.Id,SkillId=skill.Id,Destination=request}));
                    Check(saved.Destination.Equals(request) && Cast(test.state,test.hero,saved.Destination)==null && test.state.Units.Last().Cell.Equals(area.Anchor),"serialized request spawns at decoded anchor "+size);
                }
                Configure(2,2);var empty=State();var all=Cells(empty.state,empty.hero);
                var expected=new[]{new CrownCell(8,7),new CrownCell(8,8),new CrownCell(5,7),new CrownCell(5,8),new CrownCell(6,6),new CrownCell(7,6),new CrownCell(6,9),new CrownCell(7,9)};
                Check(all.ToHashSet().SetEquals(expected),"exactly eight 2x2 edge-touching placements");
                Check(!all.Contains(new CrownCell(8,6)) && !all.Contains(new CrownCell(9,7)),"corner-only and separated placements rejected at range one");
                var origin=new CrownUnitFootprint(new CrownCell(7,7));var corner=new CrownUnitFootprint(new CrownCell(8,6),2,2);
                Check(!CrownSkillAreaRules.InCastRange(origin,corner,1,1) && CrownSkillAreaRules.InCastRange(origin,corner,1,3),"corner gains eligibility only from actual center range");
                var far=new CrownUnitFootprint(new CrownCell(9,7),2,2);
                Check(CrownSkillAreaRules.InCastRange(origin,far,1,3) && !CrownSkillAreaRules.InCastRange(origin,new CrownUnitFootprint(new CrownCell(10,7),2,2),1,3),"center at range boundary passes, farther center fails");
                Check(CrownSkillAreaRules.InCastRange(origin,new CrownUnitFootprint(new CrownCell(8,7),2,2),0,0),"multi-cell shape retains adjacent fallback at zero configured maximum");
                Check(!CrownSkillAreaRules.InCastRange(origin,new CrownUnitFootprint(new CrownCell(8,7),2,2),3,4),"fallback does not bypass minimum range exclusion");
                Configure(2,2,1,3);var ranged=State();Check(Cells(ranged.state,ranged.hero).Contains(new CrownCell(9,7)),"range task honors configured range above one");
                Check(Cast(ranged.state,ranged.hero,new CrownCell(9,7))==null,"effect stage also accepts farther valid center");
                var distantOnly=State();foreach(var delta in new[]{new CrownCell(1,0),new CrownCell(-1,0),new CrownCell(0,1),new CrownCell(0,-1)})
                    CrownEconomyRules.AddUnit(distantOnly.state,"Goblin_GoblinBoy",0,new CrownCell(7+delta.X,7+delta.Y),false);
                Check(CrownSkillRules.AvailabilityProblem(distantOnly.state,distantOnly.hero,skill)==null && Cells(distantOnly.state,distantOnly.hero).Contains(new CrownCell(9,7)),"availability scans full configured range when all adjacent placements blocked");
                var shortened=State();Check(Cells(shortened.state,shortened.hero).Contains(new CrownCell(9,7)),"farther target initially within configured range");
                Configure(2,2);Check(!CrownSummonRules.SpawnControlled(shortened.state,shortened.hero,skill,new CrownCell(9,7)),"effect rechecks range after configuration changes");
                Configure(2,2,0,0);var zero=State();Check(Cells(zero.state,zero.hero).Length==8,"range task preserves adjacent fallback with zero configured maximum");
                Configure(2,2);var stale=State();var valid=new CrownCell(8,7);Check(Cells(stale.state,stale.hero).Contains(valid),"initial empty 2x2 placement valid");
                CrownEconomyRules.AddUnit(stale.state,"Goblin_GoblinBoy",0,new CrownCell(9,6),false);
                int count=stale.state.Units.Count,sp=stale.hero.Sp;uint seed=stale.state.RandomState;
                Check(Cast(stale.state,stale.hero,valid)!=null && !CrownSummonRules.SpawnControlled(stale.state,stale.hero,skill,valid),"execution and direct effect recheck far-corner blocker");
                Check(stale.state.Units.Count==count && stale.hero.Sp==sp && !stale.hero.Acted &&
                    stale.hero.Skills.Single(owned=>owned.Id==skill.Id).ReadyOwnTurn==0 && stale.state.RandomState==seed,
                    "failed summon has no cost, cooldown, action or random side effect");
                foreach(var edge in new[]{new CrownCell(-1,7),new CrownCell(17,7),new CrownCell(7,0),new CrownCell(7,18)})
                    Check(CrownSummonRules.PlacementProblem(stale.state,stale.hero,skill.SummonId,edge)!=null,"full footprint rejects map edge "+edge);
                var building=State();building.state.ActiveMap.Buildings.Add(new CrownBuildingDefinition{Id="blocked",Anchor=new CrownCell(9,6)});
                Check(CrownSummonRules.PlacementProblem(building.state,building.hero,skill.SummonId,valid)!=null,"far-corner building blocks entire placement");
                var terrain=State();terrain.state.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(9,6),Terrain=CrownTerrain.Water});
                Check(CrownSummonRules.PlacementProblem(terrain.state,terrain.hero,skill.SummonId,valid)!=null,"far-corner impassable terrain blocks entire placement");
                var largeOrigin=new CrownUnitFootprint(new CrownCell(7,8),2,2);
                Check(CrownSkillAreaRules.InCastRange(largeOrigin,new CrownUnitFootprint(new CrownCell(9,8),2,2),1,1) && CrownSkillAreaRules.InCastRange(largeOrigin,new CrownUnitFootprint(new CrownCell(5,8),2,2),1,1),"multi-cell caster symmetric edge fallback");
                Check(!CrownSkillAreaRules.InCastRange(largeOrigin,new CrownUnitFootprint(new CrownCell(9,6),2,2),1,1),"multi-cell caster corner-only contact rejected");
                var board=new GameObject("Cast shape controller verification");
                try
                {
                    var controller=board.AddComponent<CrownBoardController>();var type=typeof(CrownBoardController);var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                    type.GetField("selectedSkill",flags).SetValue(controller,skill.Id);
                    var map=new CrownMapDefinition{Width=18,Height=18};var pointer=new Vector2(8.6f,6.6f);var local=new Vector2((pointer.x+.5f-map.Width*.5f)*48,(map.Height*.5f-pointer.y-.5f)*48);
                    var result=(CrownCell)type.GetMethod("MapPointerCell",flags).Invoke(controller,new object[]{local,map});
                    Check(result.Equals(new CrownCell(8,7)),"production controller converts pointer around geometric center");
                    type.GetField("selectedSkill",flags).SetValue(controller,null);
                    var ordinary=(CrownCell)type.GetMethod("MapPointerCell",flags).Invoke(controller,new object[]{local,map});
                    Check(ordinary.Equals(new CrownCell(9,7)),"clearing selection restores normal cell snapping");
                }
                finally{UnityEngine.Object.DestroyImmediate(board);}
                string file="AutoDoc/Temp/2026-11-16-Grizzik-CastShape-Verification.txt";File.WriteAllLines(file,checks);return checks.Count+" cast-shape checks passed: "+file;
            }
            finally{foreach(var s in states){foreach(var u in s.Units)u.CollectToPool();s.Units.Clear();}}
        }
    }
}
