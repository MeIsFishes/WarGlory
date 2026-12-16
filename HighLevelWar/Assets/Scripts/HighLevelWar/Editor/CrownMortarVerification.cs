using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BbxCommon;
using UnityEngine;
using UnityEditor;

namespace HighLevelWar.Editor
{
    /// <summary>Edit-mode regression through the production skill and combat entry points.</summary>
    public static class CrownMortarVerification
    {
        public static string Run()
        {
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label)
            {
                if(!ok)throw new InvalidOperationException(label);
                checks.Add("PASS "+label);
            }
            var definition=DataApi.GetData<CrownUnitCsvData>("Goblin_GoblinMortar");
            var skill=DataApi.GetData<CrownSkillCsvData>("goblin-mortar");
            var attack=DataApi.GetData<CrownAttackCsvData>(skill.AttackId);
            Check(definition.Tier==1 && definition.Gold==80 && definition.Food==0 && definition.Hp==20 && definition.Supply==4,"recruitment and unit values");
            Check(definition.AttackIds.Length==0 && attack.SkillOnly && attack.DamageMin==13 && attack.DamageMax==18 && attack.MinRange==3 && attack.MaxRange==5 && !attack.Reload && attack.ReloadTurns==0,"skill-only payload values and no reload buff");
            Check(skill.Cooldown==0 && skill.SpCost==0 && skill.UsesAttackAction,"no cooldown and attack action");
            Check(definition.SupportsFaction(CrownFaction.Goblin),"Goblin recruitment roster");
            Check(definition.FootprintWidth==1 && definition.FootprintHeight==1,"single-cell footprint");
            foreach(string key in new[]{skill.CastCellTask,skill.TargetTask,skill.EffectTask})
                Check(TaskApi.ValidateImmediateDefinition(key,typeof(TaskContextCrownSkill))==null,key+" immediate validation");
            Check(true,"all three Task stages are immediate definitions");
            var queryMethod=typeof(CrownSkillRules).GetMethod("QueryCells",BindingFlags.Static|BindingFlags.NonPublic);
            var hintsField=typeof(TaskContextCrownSkill).GetField("HintCells",BindingFlags.Instance|BindingFlags.NonPublic);
            var cellsField=typeof(TaskContextCrownSkill).GetField("Cells",BindingFlags.Instance|BindingFlags.NonPublic);
            var grant=typeof(CrownTechnologyRules).GetMethod("InitializeCompletedTechnology",BindingFlags.Static|BindingFlags.NonPublic);
            foreach(string unitId in new[]{"Goblin_GoblinMortar","Empire_Catapult"})
            {
                var usedSkill=DataApi.GetData<CrownSkillCsvData>(unitId==definition.Id?skill.Id:"catapult");
                var ownerHits=new HashSet<int>();
                var landings=new HashSet<CrownCell>();
                for(uint seed=1;seed<=32;seed++)
                {
                    var fixture=ObjectPool<CrownBattleComponent>.Alloc();
                    try
                    {
                        var map=new CrownMapDefinition{Id="mortar-verification",Width=16,Height=16};
                        var state=fixture.State=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready,RandomState=unchecked(seed*2654435761u),
                            Armies=new[]{new CrownArmyState{Info={Team=0,OwnTurn=1}},new CrownArmyState{Info={Team=1,OwnTurn=1}},new CrownArmyState{Info={Team=0,OwnTurn=1}}}};
                        state.Armies[0].Info.Faction=CrownFaction.Empire;
                        bool scatter=(seed&1)==0;
                        if(scatter)grant.Invoke(null,new object[]{state,0,DataApi.GetData<CrownTechnologyCsvData>("empire-scatter")});
                        var actor=CrownEconomyRules.AddUnit(state,unitId,0,new CrownCell(2,6),false);
                        if(unitId==definition.Id && seed==1)
                        {
                            var footprint=CrownBoardRules.Footprint(actor);
                            Check(footprint.Width==1 && footprint.Height==1 && footprint.Center==new Vector2(2,6),"single-cell center");
                            Check(CrownBoardRules.UnitAt(state,new CrownCell(2,6))==actor && CrownBoardRules.UnitAt(state,new CrownCell(3,6))!=actor,"selection matches the occupied cell");
                            Check(CrownBoardRules.FootprintCost(state,CrownBoardRules.UnitData(actor),new CrownCell(15,6))>=0,"single-cell footprint fits at the map edge");
                            var step=new List<CrownCell>{new CrownCell(3,6)};
                            Check(CrownBoardRules.ValidatePath(state,actor,step,step[0])==null,"movement to the adjacent cell");
                            var settlement=new CrownBuildingDefinition{Id="mortar-deployment",Anchor=new CrownCell(10,10),Members=new List<CrownCell>{new CrownCell(11,10)},Owner=0};
                            map.Buildings.Add(settlement);
                            var order=new CrownBuildingState{Id=settlement.Id,Owner=0,UnitId=definition.Id};
                            Check(CrownEconomyRules.DeploymentCell(state,order,out var deployed,unitData:definition) && new CrownUnitFootprint(deployed,definition).Fits(settlement),"recruitment deployment fits the footprint");
                            map.Buildings.Remove(settlement);
                        }
                        var center=new CrownCell(6,6);
                        for(int y=5;y<=7;y++)for(int x=5;x<=7;x++)
                            CrownEconomyRules.AddUnit(state,"Empire_Knight",(x+y)%3,new CrownCell(x,y),false,shield:0);
                        uint before=state.RandomState;
                        var query=(TaskContextCrownSkill)queryMethod.Invoke(null,new object[]{state,actor,usedSkill,center,true,null,false});
                        try
                        {
                            var hints=(List<CrownCell>)hintsField.GetValue(query);
                            var cells=(List<CrownCell>)cellsField.GetValue(query);
                            if(unitId==definition.Id)
                            {
                                if(hints.Distinct().Count()!=9 || hints.Any(c=>Math.Max(Math.Abs(c.X-center.X),Math.Abs(c.Y-center.Y))>1))throw new InvalidOperationException("Mortar square geometry");
                                if(cells.Any(c=>{int d=CrownBoardRules.Footprint(actor).DistanceTo(c);return d<3 || d>5;}))throw new InvalidOperationException("Range ring");
                            }
                            else if(hints.Count!=9)throw new InvalidOperationException("Legacy square area changed");
                        }
                        finally{query.CollectToPool();}
                        if(state.RandomState!=before)throw new InvalidOperationException("Preview consumed RNG");
                        string error=CrownSkillRules.Execute(state,new CrownAction{Kind=CrownActionKind.Skill,Player=0,Unit=actor.Id,SkillId=usedSkill.Id,Destination=center,Target=-1});
                        if(error!=null)throw new InvalidOperationException(unitId+": "+error);
                        var hits=state.Events.Where(e=>e.Actor==actor.Id && e.Kind=="散射").ToArray();
                        int expected=unitId==definition.Id?1:scatter?4:3;
                        if(hits.Length!=expected || hits.Select(e=>e.Target).Distinct().Count()!=expected)
                            throw new InvalidOperationException(unitId+" seed="+seed+" unexpected landing count="+hits.Length+"; "+string.Join(";",state.Events.Select(e=>e.Kind+":"+e.Actor+":"+e.Target)));
                        foreach(var hit in hits)
                        {
                            var victim=state.Units.Find(u=>u.Id==hit.Target);
                            if(victim==null || victim.Hp>=50)throw new InvalidOperationException("Landing did not damage its occupant");
                            ownerHits.Add(victim.Owner);landings.Add(victim.Cell);
                        }
                        if(unitId==definition.Id)
                        {
                            if(!actor.Acted || actor.Buffs.Exists(b=>b.Kind==CrownBuffKind.AttackBlocked))throw new InvalidOperationException("Action/reload semantics");
                            actor.Acted=false;
                            if(CrownSkillRules.AvailabilityProblem(state,actor,usedSkill)!=null)throw new InvalidOperationException("Unexpected cooldown after attack action restored");
                            state.Armies[0].Info.OwnTurn++;
                            if(CrownSkillRules.AvailabilityProblem(state,actor,usedSkill)!=null)throw new InvalidOperationException("Not ready next own turn");
                            var empty=new CrownCell(2,2);
                            if(CrownSkillRules.Error(state,actor,usedSkill,null,empty)!=null)throw new InvalidOperationException("Empty aim point rejected");
                            if(CrownSkillRules.Execute(state,new CrownAction{Kind=CrownActionKind.Skill,Player=0,Unit=actor.Id,SkillId=usedSkill.Id,Destination=empty,Target=-1})!=null ||
                                !state.Events.Any(e=>e.Actor==actor.Id && e.Kind=="散射落空"))throw new InvalidOperationException("Empty landing not resolved");
                        }
                    }
                    finally{fixture.CollectToPool();}
                }
                if(unitId==definition.Id)Check(landings.Count==9,"all nine mortar cells sampled across seeds");
                Check(ownerHits.SetEquals(new[]{0,1,2}),unitId+" hits own, enemy and allied owners across deterministic seeds");
            }
            Check(true,"scatter technology changes catapult landings from three to four, mortar stays at one");
            Check(true,"square geometry, range, read-only RNG, legacy square, empty misses and cooldown regression");
            var movement=CrownAnimationRules.Movement(new CrownUnitState{UnitId=definition.Id});
            Check(movement.Frames.Length==4 && movement.Frames.Select(f=>f.SpriteKey).Distinct().Count()==4 &&
                movement.Frames.All(f=>Mathf.Approximately(f.Seconds,.3f)),"four distinct movement frames at 0.3 seconds");
            var layout=DataApi.GetData<CrownPresentationData>().Find(definition.Id);
            var authored=DataApi.GetEnumerator<CrownAnimationData>().Where(a=>a.VisualId==definition.Id).ToArray();
            var poseKeys=new HashSet<string>();
            foreach(var clip in authored)foreach(var frame in clip.Frames)
            {
                var source=CrownAnimationResolutionAssets.ReadSize(CrownAnimationResolutionAssets.SourcePath(frame.SpriteKey));
                float required=layout.MapSize*frame.Scale*CrownMapZoom.Maximum;
                var runtime=AssetDatabase.LoadAssetAtPath<Texture2D>(CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey));
                Check(Math.Max(source.x,source.y)>=required && Math.Max(runtime.width,runtime.height)>=required,frame.SpriteKey+" source and imported frame cover maximum zoom");
                poseKeys.Add(frame.SpriteKey);
            }
            Check(poseKeys.Count==9,"nine independent full-canvas pose resources");
            CrownUnitModelRules.ValidateCatalog();
            Check(true,"full unit model catalog validation");
            string result=string.Join("\n",checks);
            File.WriteAllText("AutoDoc/Temp/2026-11-07-goblin-mortar-verification.txt",result);
            return result;
        }
    }
}
