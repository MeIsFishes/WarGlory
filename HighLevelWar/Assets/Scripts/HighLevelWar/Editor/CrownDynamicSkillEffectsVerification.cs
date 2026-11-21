using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownDynamicSkillEffectsVerification
    {
        public static string Status {get;private set;}="idle";
        private static bool running;
        public static string Start()
        {
            if(EditorApplication.isPlaying || running)throw new InvalidOperationException("Idle Edit Mode required");
            running=true;Status="preparing";
            Run().Forget(error=>{Status="FAILED: "+error;running=false;File.WriteAllText("AutoDoc/Temp/2026-10-30-DynamicSkillEffects-Failure.txt",Status);});
            return Status;
        }
        private static async UniTask Run()
        {
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();using var resources=new FrameAnimationResourceScope();
            var checks=new List<string>();var errors=new List<string>();
            Application.LogCallback record=(message,trace,type)=>{if(type==LogType.Error || type==LogType.Exception)errors.Add(message);};
            Application.logMessageReceived+=record;
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);}
            try
            {
                CrownUnitModelRules.ValidateCatalog();CrownSummonRules.ValidateCatalog();
                var white=DataApi.GetData<CrownAnimationData>("Shared_Effects_WhiteColumn");white.Validate();
                await resources.PrepareAsync(white);
                Check(resources.Get(white).FrameCount==12,"white column has twelve independently prepared frames");
                Check(white.EffectScaleWithModel && white.EffectSize==76,"white column preserves original model-relative size");
                var whiteKeys=new HashSet<string>();
                for(int i=0;i<12;i++)Check(whiteKeys.Add(white.Frames[i].SpriteKey) && white.Frames[i].SpriteKey=="Crown_WhiteBeam_"+(i+1).ToString("00") && white.Frames[i].Scale==1,"white column frame "+i+" is separately drawn with fixed author size");
                for(int level=1;level<=5;level++)
                {
                    Status="level "+level;
                    var surge=DataApi.GetData<CrownAnimationData>("Empire_Karl_Level"+level+"_ActionSurge");
                    var heal=DataApi.GetData<CrownAnimationData>("Empire_Karl_Level"+level+"_SecondWind");
                    Check(surge.Frames.Length==1 && heal.Frames.Length==1,"level "+level+" character actions remain single poses");
                    Check(surge.Frames[0].SpriteKey==heal.Frames[0].SpriteKey && surge.Frames[0].Scale==heal.Frames[0].Scale && surge.Frames[0].Offset==heal.Frames[0].Offset,"level "+level+" uses clean body without baked white column");
                    var actor=new CrownUnitState{Id=level,UnitId="Empire_Karl",HeroLevel=level,Hp=10};
                    var e=new CrownBattleEvent{Kind="技能动画",Actor=level,Target=level,SubjectId="ActionSurge"};
                    var style=CrownAnimationPresentationStyles.Resolve(surge,e,actor,actor,false,false);
                    Check(style.Overlay.Animation==white && style.Duration>surge.Duration,"level "+level+" independent white effect extends actor presentation");
                    Check(Mathf.Abs(style.Overlay.Opacity-.82f)<.0001f,"level "+level+" white opacity is configured explicitly");
                    Check(style.Overlay.Sample(.25f,out float time) && white.FrameAt(time)>0,"level "+level+" white frames advance while actor frame stays fixed");
                    Check(!style.Overlay.Sample(style.Duration+.01f,out _),"level "+level+" white layer ends rather than holding last frame");
                    Check(CrownAnimationPresentationStyles.Resolve(heal,e,actor,actor,false,false).Overlay.Animation==null,"level "+level+" healing does not duplicate its target impact layer");
                    var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1}};battle.VisualUnits.Add(actor);
                    try
                    {
                        var healing=new CrownBattleEvent{Kind="治疗",Actor=level,Target=level,AttackId="Empire_Karl_Healing",HpLoss=-1,HpAfter=11,HasDamageRoll=true};
                        Check(CrownPresentation.Duration(battle,healing)>=DataApi.GetData<CrownAnimationData>("Shared_Effects_HealingImpact_Light").Duration,"level "+level+" actual self-heal event preserves all twelve effect frames");
                    }
                    finally{battle.Animations.Clear();battle.VisualUnits.Clear();}
                    await resources.PrepareAsync(surge);Check(resources.Get(surge).FrameCount==1,"prepared actor remains one frame");
                }
                foreach(string id in new[]{"Shared_Effects_HealingImpact_Light","Shared_Effects_HealingImpact_Heavy","Goblin_GoblinShaman_HealHit"})
                {
                    var effect=DataApi.GetData<CrownAnimationData>(id);await resources.PrepareAsync(effect);
                    Check(resources.Get(effect).FrameCount==12,id+" prepares an independent twelve-frame effect");
                    for(int i=0;i<12;i++)
                    {
                        Check(effect.Frames[i].SpriteKey=="Crown_HealingRain_"+(i+1).ToString("00") && resources.Get(effect).SpriteAt(i)!=null,id+" frame "+i+" uses a separately drawn particle phase");
                        Check(effect.Frames[i].Offset==Vector2.zero,id+" particle phase "+i+" uses drawn motion without translating the whole field");
                    }
                }
                foreach(string model in new[]{"Shared_Priest","Empire_Karl_Level1","Empire_Karl_Level5"})
                {
                    var effect=CrownAnimationRules.Select("Shared_Effects_HealingImpact",model);
                    Check(effect.Frames[0].SpriteKey=="Crown_HealingRain_01",model+" resolves the shared healing-particle route");
                }
                var source=DataApi.GetData<CrownAnimationData>("Empire_Karl_Level1_ActionSurge");
                var fixture=UnityEngine.Object.Instantiate(source);
                try
                {
                    fixture.PresentationTaskParameters="Overlay.AnimationKey,string,Shared_Effects_WhiteColumn;Overlay.Delay,float,0.4;Overlay.PlaybackRate,float,2;Overlay.Opacity,float,0";
                    var style=CrownAnimationPresentationStyles.Resolve(fixture,default,null,null,false,false);
                    Check(!style.Overlay.Sample(.39f,out _),"configured nonzero delay is respected");
                    Check(style.Overlay.Sample(.65f,out float local) && Mathf.Abs(local-.5f)<.0001f,"configured playback rate controls independent sampling");
                    Check(style.Overlay.Opacity==0,"zero opacity remains zero without fallback");
                    Check(Mathf.Abs(style.Duration-(.4f+white.Duration/2))<.0001f,"delay and rate determine full overlay duration");
                    fixture.PresentationTaskParameters="Overlay.AnimationKey,string,Shared_Effects_WhiteColumn;Overlay.Delay,float,0;Overlay.PlaybackRate,float,0.5;Overlay.Opacity,float,1";
                    style=CrownAnimationPresentationStyles.Resolve(fixture,default,null,null,false,false);
                    Check(style.Duration>white.Duration && style.Overlay.Sample(white.Duration,out _),"slow playback may outlast body and original effect duration");
                    var c=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();c.Animation=fixture;c.ApplyBlackBoardInjection(fixture.PresentationInjection);
                    try
                    {
                        Check(TaskApi.RunImmediate(fixture.PresentationTaskKey,c)==ETaskRunState.Succeeded && c.HasOverlay,"effect graph submits a unique pure style");
                        bool duplicate=false;try{TaskApi.RunImmediate(fixture.PresentationTaskKey,c);}catch(InvalidOperationException){duplicate=true;}
                        Check(duplicate,"duplicate overlay submission is rejected");
                    }
                    finally{c.CollectToPool();}
                    var reused=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                    Check(!reused.HasOverlay && reused.PresentationStyle.Overlay.Animation==null,"pooled context releases the independent effect reference");reused.CollectToPool();
                    foreach(string inputs in new[]{"Overlay.AnimationKey,string,missing-effect;Overlay.Delay,float,0;Overlay.PlaybackRate,float,1;Overlay.Opacity,float,1","Overlay.AnimationKey,string,Shared_Effects_WhiteColumn;Overlay.Delay,float,-1;Overlay.PlaybackRate,float,1;Overlay.Opacity,float,1","Overlay.AnimationKey,string,Shared_Effects_WhiteColumn;Overlay.Delay,float,0;Overlay.PlaybackRate,float,0;Overlay.Opacity,float,1","Overlay.AnimationKey,string,Shared_Effects_WhiteColumn;Overlay.Delay,float,0;Overlay.PlaybackRate,float,1;Overlay.Opacity,float,1.1","Overlay.AnimationKey,string,Empire_Karl_Level1_ActionSurge;Overlay.Delay,float,0;Overlay.PlaybackRate,float,1;Overlay.Opacity,float,1"})
                    {
                        fixture.PresentationTaskParameters=inputs;bool invalid=false;
                        try{CrownAnimationPresentationStyles.Resolve(fixture,default,null,null,false,false);}catch(InvalidOperationException){invalid=true;}
                        Check(invalid,"invalid effect key, timing, opacity or actor recursion is rejected");
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(fixture);}
                Check(errors.Count==0,"no new runtime errors during dynamic effect verification");
                Status="PASS "+checks.Count+" checks; no Play Mode";
                File.WriteAllText("AutoDoc/Temp/2026-10-30-DynamicSkillEffects-Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{status=Status,checks,errors},Newtonsoft.Json.Formatting.Indented));
            }
            finally{Application.logMessageReceived-=record;running=false;}
        }
    }
}
