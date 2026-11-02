using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownSkillScheduleVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();var states=new List<CrownBattleState>();
            void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add(label);}
            var skill=DataApi.GetData<CrownSkillCsvData>("karl-windmill");string original=skill.TargetTask;
            var offsets=new[]{new CrownCell(1,0),new CrownCell(1,-1),new CrownCell(0,-1),new CrownCell(-1,-1),new CrownCell(-1,0),new CrownCell(-1,1),new CrownCell(0,1),new CrownCell(1,1)};
            (CrownBattleState state,CrownUnitState actor,List<CrownBattleEvent> hits,string error) Cast(bool left,int mask,int level=1,bool friend=false,bool lethal=false,bool ogre=false,CrownCell? origin=null)
            {
                var map=new CrownMapDefinition{Id="windmill-pose-verification",Width=14,Height=14};
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}},
                    Intel=new[]{new CrownIntel(),new CrownIntel()}};
                var center=origin??new CrownCell(6,6);states.Add(s);var actor=CrownEconomyRules.AddUnit(s,"Empire_Karl",0,center,false);actor.Sp=100;actor.HeroLevel=level;actor.AttributesReady=false;
                for(int i=0;i<8;i++)if((mask&(1<<i))!=0)
                {
                    var delta=offsets[i];var cell=new CrownCell(center.X+(left?-delta.X:delta.X),center.Y+delta.Y);
                    if(cell.X<0 || cell.Y<0 || cell.X>=map.Width || cell.Y>=map.Height)continue;
                    var target=CrownEconomyRules.AddUnit(s,ogre?"Goblin_Ogre":"Empire_Spearman",friend?0:1,cell,false);
                    target.Hp=lethal?1:200;
                    if(ogre)break;
                }
                s.Events.Clear();int sp=actor.Sp;
                string error=CrownSkillRules.Execute(s,new CrownAction{Kind=CrownActionKind.Skill,Player=0,Unit=actor.Id,SkillId=skill.Id,Destination=actor.Cell,PresentationFacingLeft=left});
                var hits=s.Events.Where(e=>e.Pose.Enabled).ToList();
                Check(actor.Cell.Equals(center),"body logical cell stays fixed");
                if(error==null)Check(actor.Sp==sp-CrownSkillRules.Cost(actor,skill),"skill cost charged once");
                else Check(actor.Sp==sp && hits.Count==0,"rejected empty/friendly cast has no pose or cost");
                return (s,actor,hits,error);
            }
            TaskGroupInfo Graph(string name)=>JsonApi.Deserialize<TaskGroupInfo>(LitJson.JsonMapper.ToObject(File.ReadAllText("Assets/Resources/Crown/Task/"+name+".json")));
            void Set(TaskValueInfo node,string field,string value)
            {
                var index=node.FieldInfos.FindIndex(f=>f.FieldName==field);
                var item=new TaskFieldInfo{FieldName=field,ValueSource=ETaskFieldValueSource.Value,Value=value};
                if(index<0)node.FieldInfos.Add(item);else node.FieldInfos[index]=item;
            }
            string RegisterEntry(string name,TaskGroupInfo sequence)
            {
                TaskApi.RegisterTask(name,sequence);var entry=Graph("CrownSkillRingTargets");
                var build=entry.TaskInfos.Values.Single(n=>n.FullTypeName==typeof(TaskOnceCrownSkillTargets).FullName);
                Set(build,"SequenceTask",name);TaskApi.RegisterTask(name+"Entry",entry);return name+"Entry";
            }
            try
            {
                Check(TaskApi.ValidateImmediateDefinition("CrownSkillWindmillSequence",typeof(TaskContextCrownSkill))==null,"pose declarations run synchronously without Wait decoding");
                for(int level=1;level<=5;level++)
                {
                    var clip=DataApi.GetData<CrownAnimationData>("Empire_Karl_Level"+level+"_Windmill");clip.Validate();
                    Check(clip.Frames.Length==8,"eight real direction poses at level "+level);
                    Check(clip.Frames.Select(f=>f.SpriteKey).Distinct().Count()==8,"eight distinct images at level "+level);
                    foreach(bool left in new[]{false,true})foreach(int mask in new[]{1,85,255})
                    {
                        var cast=Cast(left,mask,level);Check(cast.error==null,"valid cast level/facing/mask "+level+"/"+left+"/"+mask);
                        var expected=Enumerable.Range(0,8).Where(i=>(mask&(1<<i))!=0).ToArray();
                        Check(cast.hits.Count==expected.Length,"only valid enemy directions produce poses");
                        Check(cast.hits.Select(h=>h.Target).Distinct().Count()==cast.hits.Count,"one hit per enemy");
                        for(int j=0;j<expected.Length;j++)
                        {
                            int i=expected[j];var e=cast.hits[j];var delta=offsets[i];
                            Check(e.Cell.Equals(new CrownCell(6+(left?-delta.X:delta.X),6+delta.Y)) && e.Pose.Frame==i,"configured direction maps to its pose "+i);
                            Check(Mathf.Abs(e.FixedImpactTime-j*.5f)<.00001f && Mathf.Abs(e.ActionDuration-(expected.Length*.5f+.5f))<.00001f,"compact half-second poses and configured recovery");
                            Check(e.Pose.FacingLeft==left && e.StrikeIndex==j+1 && e.StrikeCount==expected.Length,"journal captures facing and actual strike count");
                        }
                        var battle=ObjectPool<CrownBattleComponent>.Alloc();battle.State=cast.state;
                        try
                        {
                            CrownPresentation.Capture(battle);battle.PresentationIndex=cast.state.Events.FindIndex(e=>e.Pose.Enabled);
                            var first=cast.state.Events[battle.PresentationIndex];CrownPresentation.RevealParticipants(battle);
                            CrownProjectileSystem.Prepare(battle,first,CrownProjectileSystem.Animation(battle,first));
                            var actor=battle.VisualUnits.Find(u=>u.Id==cast.actor.Id);
                            for(int j=0;j<expected.Length;j++)
                            {
                                var sample=CrownPresentation.SampleActionPose(battle,first,actor,j*.5f+.1f);
                                Check(sample.Frame==expected[j] && !sample.Recovery,"production sampler follows compact declared poses");
                                Check(!sample.Style.Motion.Enabled && sample.Style.Echo.Enabled && sample.Style.Echo.ToScale>sample.Style.Echo.FromScale,"only actor echo expands");
                                var e=cast.hits[j];var target=battle.VisualUnits.Find(u=>u.Id==e.Target);
                                var hit=battle.Animations.Event(battle,"Hit",CrownBoardRules.UnitData(target).VisualId,e,CrownBoardRules.UnitData(target).Hp);
                                var style=CrownPresentation.Style(battle,hit,e,target,actor);
                                Check(style.Motion.Enabled && style.Motion.Direction==ECrownAnimationDirection.AwayFromInteraction && Mathf.Abs(style.Motion.Duration-1.2f)<.00001f,"skill hit uses normal configured 1.2s recoil");
                                Check(style.Echo.Enabled && style.Echo.FromScale>style.Echo.ToScale,"target echo contracts");
                                float tail=CrownPresentation.ScatterDuration(battle,j),wanted=e.FixedImpactTime+1.2f;Check(tail>=wanted,"reaction tail level="+level+" mask="+mask+" step="+j+" actual="+tail.ToString("R")+" expected="+wanted.ToString("R")+" style="+style.Duration+" loss="+e.HpLoss);
                            }
                            var recovery=CrownPresentation.SampleActionPose(battle,first,actor,expected.Length*.5f+.1f);
                            Check(recovery.Recovery && recovery.Clip.Kind==CrownAnimationKind.Idle && recovery.Style.Echo.FromScale>recovery.Style.Echo.ToScale,"configured recovery uses Idle with contracting echo");
                            Check(!recovery.Style.Motion.Enabled,"recovery body remains fixed");
                            Check(!recovery.Style.Echo.Sample(recovery.Event.Pose.Recovery.Seconds+.01f,out _,out _),"recovery echo releases after its hold");
                            Check(CrownPresentation.FacesLeft(battle,actor.Id)==left,"display mirror agrees with committed geometry");
                        }
                        finally{CrownPresentation.ClearSnapshot(battle);battle.State=null;battle.CollectToPool();}
                    }
                }
                var empty=Cast(false,0);Check(empty.error!=null,"empty ring rejected");
                var friendly=Cast(false,255,friend:true);Check(friendly.error!=null,"friendly ring rejected");
                var large=Cast(false,1,ogre:true);Check(large.error==null && large.hits.Count==1,"multicell enemy contributes a single pose and timeslot");
                var dead=Cast(false,255,lethal:true);Check(dead.error==null && dead.hits.Count==8 && dead.state.Events.Count(e=>e.Kind=="死亡")==8,"lethal strikes keep compact pose journal");

                foreach(bool left in new[]{false,true})
                {
                    var edge=Cast(left,255,origin:new CrownCell(0,0));
                    int[] expected=left?new[]{4,5,6}:new[]{0,6,7};
                    Check(edge.error==null && edge.hits.Select(h=>h.Pose.Frame).SequenceEqual(expected),"map corner skips out-of-bounds slots in either facing");
                    Check(edge.hits.Select((h,i)=>Mathf.Abs(h.FixedImpactTime-i*.5f)<.00001f).All(v=>v),"map corner has no empty time slots");
                }
                var lifecycle=Cast(false,255);var playback=ObjectPool<CrownBattleComponent>.Alloc();playback.State=lifecycle.state;
                try
                {
                    CrownPresentation.Capture(playback);
                    playback.PresentationIndex=lifecycle.state.Events.FindIndex(h=>h.Pose.Enabled);
                    CrownPresentation.RevealParticipants(playback);
                    var entry=lifecycle.state.Events[playback.PresentationIndex];
                    CrownProjectileSystem.Prepare(playback,entry,CrownProjectileSystem.Animation(playback,entry));
                    lifecycle.state.Phase=CrownPhase.Presenting;lifecycle.state.PhaseAfterPresentation=CrownPhase.Ready;
                    int index=playback.PresentationIndex;uint random=lifecycle.state.RandomState;
                    int[] hp=lifecycle.state.Units.Select(u=>u.Hp).ToArray();
                    playback.PresentationTime=.25f;playback.UiBlockers=1;
                    CrownPresentation.Tick(playback,10,1,false);
                    Check(playback.PresentationTime==.25f && playback.PresentationIndex==index,"modal pause holds pose clock and event index");
                    playback.UiBlockers=0;
                    CrownPresentation.Tick(playback,0,1,true);
                    Check(playback.PresentationWasSkipped && playback.PresentationIndex==lifecycle.state.Events.Count,"skip consumes the committed pose journal");
                    Check(lifecycle.state.RandomState==random && lifecycle.state.Units.Select(u=>u.Hp).SequenceEqual(hp),"skip never resolves damage or random a second time");
                    Check(!playback.VisualSnapshot && playback.VisualUnits.Count==0 && playback.ScatterEventIndices.Count==0 && !playback.Projectile.HasProjectile,"skip releases snapshots, pose grouping and projectile scope");
                    CrownPresentation.Capture(playback);playback.PresentationIndex=index;CrownPresentation.RevealParticipants(playback);
                    CrownProjectileSystem.Prepare(playback,entry,CrownProjectileSystem.Animation(playback,entry));
                    CrownPresentation.ClearSnapshot(playback);
                    Check(!playback.VisualSnapshot && playback.VisualUnits.Count==0 && playback.ScatterEventIndices.Count==0,"interruption clears an active eight-pose snapshot");
                }
                finally{playback.State=null;playback.CollectToPool();}

                var modified=Graph("CrownSkillWindmillSequence");
                var nodes=modified.TaskInfos.Values.Where(n=>n.FullTypeName==typeof(TaskOnceCrownSkillTargets).FullName).ToArray();
                Set(nodes[0],"Frame","7");Set(nodes[0],"OffsetX","-2");
                skill.TargetTask=RegisterEntry("VerifyWindmillMapping",modified);
                var moved=Cast(false,255);Check(moved.hits.Count==7 && moved.hits[0].Pose.Frame==1 && moved.hits[0].FixedImpactTime==0,"editing offset skips old direction and compacts the next pose without code");
                skill.TargetTask=original;
                var clean=Cast(true,1);
                Check(clean.hits.Count==1 && clean.hits[0].Pose.Frame==0 && clean.hits[0].Pose.FacingLeft,"later cast reuses pooled contexts without old declarations or facing");
                string status="PASS "+checks.Count+" checks; no Play Mode";
                File.WriteAllText("AutoDoc/Temp/2026-10-30-KarlWindmillPoses-Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{status,checks},Newtonsoft.Json.Formatting.Indented));
                return status;
            }
            finally
            {
                skill.TargetTask=original;
                foreach(var s in states){foreach(var unit in s.Units)unit.CollectToPool();s.Units.Clear();}
            }
        }
    }
}
