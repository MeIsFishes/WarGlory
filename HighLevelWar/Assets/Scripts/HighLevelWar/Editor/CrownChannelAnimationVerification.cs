using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownChannelAnimationVerification
    {
        public static string Status {get;private set;}="idle";
        private static bool running;
        public static string Start()
        {
            if(EditorApplication.isPlaying || running)throw new InvalidOperationException("Idle Edit Mode required");
            running=true;Status="preparing";
            Run().Forget(error=>{Status="FAILED: "+error;running=false;File.WriteAllText("AutoDoc/Temp/2026-10-29-WillChannelTask-VerificationFailure.txt",Status);});
            return Status;
        }
        private static async UniTask Run()
        {
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            using var resources=new FrameAnimationResourceScope();
            var checks=new List<string>();
            var errors=new List<string>();
            Application.LogCallback record=(message,trace,type)=>{if(type==LogType.Error || type==LogType.Exception)errors.Add(message);};
            Application.logMessageReceived+=record;
            void Check(bool passed,string label)
            {if(!passed)throw new InvalidOperationException(label);checks.Add(label);}
            try
            {
                CrownUnitModelRules.ValidateCatalog();
                Check(!AssetDatabase.FindAssets("t:CrownAnimationData",new[]{"Assets/Resources/Crown/Data/Animations"})
                    .Select(g=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(g))).Any(c=>c.Id.Contains("_Channel")),"legacy animation assets removed");
                var build=DataApi.GetData<CrownSkillCsvData>("will-build");
                Check(build.ChannelTask=="CrownChannelAnimation" && build.ChannelAnimationGroup=="Construction","channel skill owns explicit Task and pose route");
                for(int level=1;level<=5;level++)
                {
                    Status="preparing level "+level;
                    var owner=new CrownUnitState{Id=level,UnitId="Republic_Will",HeroLevel=level,Hp=10,Cell=new CrownCell(2,2),
                        Channel=new CrownChannelState{SkillId="will-build",DefinitionId="WillWatchtower",TargetUnitId=99,ReadyOwnTurn=3,OriginCell=new CrownCell(2,2)}};
                    var clip=CrownAnimationRules.Select(build.ChannelAnimationGroup,CrownBoardRules.UnitData(owner).VisualId);
                    clip.Validate();
                    Check(clip.Frames.Length==2 && clip.Events.Length==0 && string.IsNullOrEmpty(clip.PresentationTaskKey),"level "+level+" exactly two silent poses");
                    Check(clip.Id=="Republic_Will_Level"+level+"_ConstructionPoses","level "+level+" selects its own equipment tier");
                    await resources.PrepareAsync(clip);
                    var context=TaskApi.CreateContext<TaskContextCrownChannelAnimation>();
                    context.Unit=owner;context.Animation=resources.Get(clip);
                    var task=TaskApi.CreateScopedTask(build.ChannelTask,context);
                    try
                    {
                        Check(task.State==ETaskRunState.Running && context.Frame==0,"level "+level+" starts raised immediately");
                        task.Tick(1.499f);Check(context.Frame==0,"level "+level+" holds raised before 1.5");
                        task.Tick(.001f);Check(context.Frame==1,"level "+level+" switches lowered at 1.5");
                        task.Tick(1.499f);Check(context.Frame==1,"level "+level+" holds lowered before 3.0");
                        task.Tick(.001f);Check(context.Frame==0,"level "+level+" returns raised at 3.0");
                        task.Tick(3.2f);Check(context.Frame==0,"level "+level+" large step retains phase");
                        task.Tick(1.3f);Check(context.Frame==1,"level "+level+" preserved remainder reaches next boundary");
                        int paused=context.Frame;task.Tick(0);Check(context.Frame==paused,"level "+level+" zero clock preserves frame");
                        var other=TaskApi.CreateContext<TaskContextCrownChannelAnimation>();
                        other.Unit=owner;other.Animation=context.Animation;
                        var second=TaskApi.CreateScopedTask(build.ChannelTask,other);
                        try
                        {
                            Check(other.Frame==0 && context.Frame==1,"parallel scopes have independent phase");
                            task.Dispose();
                            Check(context.Frame==-1 && other.Frame==0,"disposing first graph leaves second intact");
                            second.Tick(1.5f);Check(other.Frame==1,"second graph remains functional after first disposal");
                            task.Dispose();Check(other.Frame==1,"scope disposal is idempotent across later allocations");
                        }
                        finally{second.Dispose();other.CollectToPool();}
                    }
                    finally{task.Dispose();context.CollectToPool();}
                    var reused=TaskApi.CreateContext<TaskContextCrownChannelAnimation>();
                    Check(reused.Unit==null && reused.Animation==null && reused.Frame==-1,"pooled channel context clears borrowed references");
                    reused.CollectToPool();

                    var battle=new CrownBattleComponent{State=new CrownBattleState{Phase=CrownPhase.Ready,Revision=1,RandomState=123}};
                    battle.State.Units.Add(owner);
                    try
                    {
                        CrownChannelAnimations.Tick(battle,0);
                        var playback=battle.ChannelAnimations[owner.Id];
                        Check(playback.Running && playback.Frame==0,"level "+level+" actual owner mounts one prepared graph");
                        CrownChannelAnimations.Tick(battle,1.5f);Check(playback.Frame==1,"actual owner clock advances Task");
                        battle.UiBlockers=1;CrownChannelAnimations.Tick(battle,10);Check(playback.Frame==1,"modal pause freezes channel Task");
                        battle.UiBlockers=0;CrownChannelAnimations.Tick(battle,1.5f);Check(playback.Frame==0,"resume retains prior channel phase");
                        Check(battle.State.RandomState==123,"channel Task never consumes combat random state");
                        battle.State.Phase=CrownPhase.Presenting;battle.VisualSnapshot=true;
                        var visual=new CrownUnitState{Id=owner.Id,UnitId=owner.UnitId,HeroLevel=level,Hp=10,Cell=owner.Cell,Channel=owner.Channel.Copy()};
                        battle.VisualUnits.Add(visual);
                        battle.State.Events.Add(new CrownBattleEvent{Kind="攻击",Actor=owner.Id,Target=77});
                        CrownChannelAnimations.Tick(battle,10);Check(playback.Frame==0,"combat pose cover pauses channel Task");
                        battle.State.Events.Clear();
                        CrownChannelAnimations.Tick(battle,.75f);
                        Check(ReferenceEquals(playback,battle.ChannelAnimations[owner.Id]),"snapshot rebind does not duplicate unit Task");
                        CrownPresentation.ClearSnapshot(battle);
                        battle.State.Phase=CrownPhase.Ready;
                        CrownChannelAnimations.Tick(battle,.75f);Check(playback.Frame==1,"snapshot replacement preserves phase before recycling visual owner");
                        owner.Channel.TargetUnitId++;
                        CrownChannelAnimations.Tick(battle,0);Check(battle.ChannelAnimations[owner.Id].Frame==0,"new channel instance restarts at raised");
                        owner.Channel=null;CrownChannelAnimations.Tick(battle,0);Check(battle.ChannelAnimations.Count==0,"channel cancellation removes graph and resources");
                        owner.Channel=new CrownChannelState{SkillId="will-build",DefinitionId="WillWatchtower",TargetUnitId=100,ReadyOwnTurn=4,OriginCell=owner.Cell};
                        CrownChannelAnimations.Tick(battle,0);owner.Hp=0;
                        CrownChannelAnimations.Tick(battle,0);Check(battle.ChannelAnimations.Count==0,"death removes channel Task");
                        owner.Hp=10;CrownChannelAnimations.Tick(battle,0);battle.State.Phase=CrownPhase.Finished;
                        CrownChannelAnimations.Tick(battle,1);Check(battle.ChannelAnimations.Count==0,"finished battle releases unit Tasks");
                    }
                    finally{CrownChannelAnimations.Clear(battle);battle.VisualUnits.Clear();battle.State.Units.Clear();owner.CollectToPool();}
                }

                var info=JsonApi.DeserializeFromString<TaskGroupInfo>(File.ReadAllText("Assets/Resources/Crown/Task/CrownChannelAnimation.json"));
                var fields=info.TaskInfos.Values.First(v=>v.FullTypeName==typeof(TaskNodeCrownChannelAnimation).FullName).FieldInfos;
                int intervalIndex=fields.FindIndex(f=>f.FieldName=="FrameInterval");
                var interval=fields[intervalIndex];interval.Value="2.25";fields[intervalIndex]=interval;
                TaskApi.RegisterTask("CrownChannelAnimationVerificationInterval",info);
                var testOwner=new CrownUnitState{Id=500,UnitId="Republic_Will",Hp=10,Channel=new CrownChannelState{SkillId="will-build"}};
                var testContext=TaskApi.CreateContext<TaskContextCrownChannelAnimation>();
                testContext.Unit=testOwner;
                testContext.Animation=resources.Get(DataApi.GetData<CrownAnimationData>("Republic_Will_Level1_ConstructionPoses"));
                try
                {
                    using var task=TaskApi.CreateScopedTask("CrownChannelAnimationVerificationInterval",testContext);
                    task.Tick(1.5f);Check(testContext.Frame==0,"Task interval controls playback instead of asset frame metadata");
                    task.Tick(.75f);Check(testContext.Frame==1,"custom Task interval applied at exact boundary");
                    bool invalid=false;try{task.Tick(float.NaN);}catch(ArgumentOutOfRangeException){invalid=true;}
                    Check(invalid,"scoped Task rejects invalid clock input");
                }
                finally{testContext.CollectToPool();testOwner.CollectToPool();}
                Check(errors.Count==0,"no new runtime errors during verification");
                Status="PASS "+checks.Count+" checks, five levels; no Play Mode";
                File.WriteAllText("AutoDoc/Temp/2026-10-29-WillChannelTask-Verification.json",
                    Newtonsoft.Json.JsonConvert.SerializeObject(new{status=Status,checks,errors},Newtonsoft.Json.Formatting.Indented));
            }
            finally{Application.logMessageReceived-=record;running=false;}
        }
    }
}
