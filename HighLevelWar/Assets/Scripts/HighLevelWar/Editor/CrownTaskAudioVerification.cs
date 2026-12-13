using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar.Editor
{
    public static class CrownTaskAudioVerification
    {
        private sealed class Output : IFrameAnimationAudioOptionsOutput
        {
            public readonly List<(string key,AudioPlayOptions options,AudioHandle handle)> Requests=new();
            public readonly List<AudioHandle> Stops=new();
            public void PlayAnimationAudio(string key,float volume)
            {var options=AudioPlayOptions.Default;options.Volume=volume;PlayAnimationAudio(key,options);}
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)
            {
                var handle=(AudioHandle)Activator.CreateInstance(typeof(AudioHandle),BindingFlags.Instance|BindingFlags.NonPublic,
                    null,new object[]{Requests.Count+1,1},null);
                Requests.Add((key,options,handle));return handle;
            }
            public void StopAnimationAudio(AudioHandle handle){if(handle.IsValid)Stops.Add(handle);}
        }
        private sealed class LegacyOutput : IFrameAnimationAudioOutput
        {
            public int Count;
            public void PlayAnimationAudio(string key,float volume)=>Count++;
        }
        public static async System.Threading.Tasks.Task<string> Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool valid,string label){if(!valid)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            void Reject(Action action,string label)
            {bool rejected=false;try{action();}catch(InvalidOperationException){rejected=true;}Check(rejected,label);}
            var keys=new[]{"CrownAnimationSound","CrownChaosOrbCompanion","CrownChaosOrbInject","CrownChaosOrbBurstCompanion"}
                .Concat(new[]{"Select","Confirm","Invalid","Arrow","Heal","Capture","Turn","Victory","Defeat","Move","Heavy","Magic","CaptureFlagLand"}.Select(x=>"CrownSound"+x))
                .Append(DataApi.GetData<CrownFactionSkillCsvData>("full-moon").CastSoundTask);
            var audioKeys=new HashSet<string>();
            foreach(var key in keys)
            {
                Check(TaskApi.ValidateImmediateDefinition(key,typeof(TaskContextCrownAnimationEvent))==null,"valid synchronous Task: "+key);
                var output=new Output();
                if(key=="CrownAnimationSound")
                {
                    var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                    try{context.AudioOutput=output;context.SetBlackBoardObjectValue("Audio.Key","CannonFire");context.SetBlackBoardDoubleValue("Audio.Volume",.6);TaskApi.RunImmediate(key,context);}
                    finally{context.CollectToPool();}
                }
                else CrownAudio.PlayTask(key,output);
                Check(output.Requests.Count==1,"exactly one request: "+key);
                var request=output.Requests[0];audioKeys.Add(request.key);
                Check(request.options.GroupKey=="CrownEffects" && request.options.MaxConcurrent==0 && request.options.ConcurrencyVolumeFalloff==0,"independent voices: "+key);
                Check(request.options.Loop==(key=="CrownChaosOrbCompanion"),"configured loop mode: "+key);
                if(key=="CrownSoundFullMoon")Check(request.key=="Crown_MoonRise","moonrise uses the mix without unit fur");
                if(key.StartsWith("CrownChaos"))Check(request.options.Volume==1,"baked gain is not multiplied twice: "+key);
            }
            audioKeys.UnionWith(new[]{"Crown_MoonFall","Crown_MoonFur","Crown_MoonShed"});
            foreach(var key in audioKeys)
            {
                Check(ResourceApi.GetAllFile(key)?.Count==1,"unique resource key: "+key);
                var clip=await ResourceApi.LoadAudio(key);
                Check(clip!=null,"audio loads: "+key);
                if(key is "Crown_MoonFur" or "Crown_MoonShed")
                    Check(clip.channels==1 && Mathf.Abs(clip.length-3)<.05f,"three-second positional fur: "+key);
            }
            var battleOutput=new Output();
            foreach(var kind in new[]{"治疗","区域治疗","指挥能力","散射落空"})CrownAudio.PlayBattleEvent(kind,battleOutput);
            CrownAudio.PlayBattleEvent("未配置事件",battleOutput);
            Check(battleOutput.Requests.Select(x=>x.key).SequenceEqual(new[]{"impactGlass_heavy_000","impactWood_heavy_000"}),"healing results and unconfigured events are silent");
            for(int level=1;level<=5;level++)
            {
                var loop=DataApi.GetData<CrownAnimationData>("Crown_ChaosOrb_"+level+"_Loop");
                var burst=DataApi.GetData<CrownAnimationData>("Crown_ChaosOrb_"+level+"_Burst");
                Check(loop.CompanionTaskKey=="CrownChaosOrbCompanion" && loop.InteractionTaskKey=="CrownChaosOrbInject","orb links: "+level);
                Check(burst.CompanionTaskKey=="CrownChaosOrbBurstCompanion" && string.IsNullOrEmpty(burst.InteractionTaskKey),"independent burst link: "+level);
                Check(loop.AdditionalDependencies.Any(x=>x.Key==loop.CompanionTaskKey) && loop.AdditionalDependencies.Any(x=>x.Key==loop.InteractionTaskKey),"companion Task dependencies: "+level);
            }
            var first=DataApi.GetData<CrownAnimationData>("Crown_ChaosOrb_1_Loop");
            var last=DataApi.GetData<CrownAnimationData>("Crown_ChaosOrb_5_Loop");
            var a=ObjectPool<CrownAnimationCompanion>.Alloc();var b=ObjectPool<CrownAnimationCompanion>.Alloc();
            var firstOutput=new Output();var secondOutput=new Output();
            try
            {
                a.Initialize(first,firstOutput);b.Initialize(first,secondOutput);
                Check(a.Matches(last),"level change preserves instance companion");
                for(int i=0;i<100;i++)a.Interact(last,72);
                Check(firstOutput.Requests.Count==2,"one injection despite 100 redraws and level change");
                a.Interact(last,73);Check(firstOutput.Requests.Count==3,"new event injects once");
                a.CollectToPool();a=null;
                Check(firstOutput.Stops.Count==3 && secondOutput.Stops.Count==0,"destroy stops only its own loop and injections");
                a=ObjectPool<CrownAnimationCompanion>.Alloc();a.Initialize(first,firstOutput);a.Interact(first,73);
                Check(firstOutput.Requests.Count==5,"pooled instance resets event token and restarts once");
            }
            finally{a?.CollectToPool();b.CollectToPool();}
            Check(firstOutput.Stops.Count==5 && secondOutput.Stops.Count==1,"all owned handles stopped on collection");
            Check(firstOutput.Requests.Where(x=>x.key=="Crown_ChaosOrb_Inject").All(x=>x.options.Pitch==1),"injection keeps its authored audio pitch");
            var legacy=new LegacyOutput();FrameAnimationAudioOptions.Play(legacy,"CannonFire",AudioPlayOptions.Default);
            Check(legacy.Count==1,"legacy output accepts original default request");
            var legacyContext=TaskApi.CreateContext<TaskContextFrameAnimationEvent>();
            try
            {
                legacyContext.AudioOutput=legacy;legacyContext.SetBlackBoardObjectValue("Audio.Key","CannonFire");legacyContext.SetBlackBoardDoubleValue("Audio.Volume",.6);
                TaskApi.RunImmediate("FrameAnimationSound",legacyContext);
                Check(legacy.Count==2,"pooled extended node restores defaults for an unchanged legacy graph");
            }
            finally{legacyContext.CollectToPool();}
            var loopOptions=AudioPlayOptions.Default;loopOptions.Loop=true;
            Reject(()=>FrameAnimationAudioOptions.Play(legacy,"CannonFire",loopOptions),"legacy output rejects unsupported options");
            Reject(()=>FrameAnimationAudioOptions.Create(1,float.NaN,0,false,128,"","",0,0),"invalid pitch rejected");
            var legacyGroup=FrameAnimationAudioOptions.Create(.7f,1,0,false,128,"","UnitReaction",1,.65f);
            Check(legacyGroup.MaxConcurrent==0 && legacyGroup.ConcurrencyVolumeFalloff==0 && legacyGroup.Volume==.7f,"legacy group settings preserve independent volume");

            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            CrownBoardController board=null;
            try
            {
                SceneManager.SetActiveScene(scene);var root=new GameObject("Task audio lifecycle",typeof(RectTransform),typeof(Canvas));
                var view=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownBoard.prefab").GetComponent<CrownBoardView>();
                board=(CrownBoardController)UiApi.OpenUiController(view,UiApi.GetUiControllerTypeId(view),root.transform,false);
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(CrownBoardController);
                var battle=new CrownBattleComponent{State=new CrownBattleState(),AnnouncedTurnPlayer=0,AnnouncedOwnTurn=0};type.GetField("component",flags).SetValue(board,battle);
                var area=new CrownDelayedAreaState{Id=42};
                void Call(string name,params object[] args)=>type.GetMethod(name,flags).Invoke(board,args);
                var owned=(IDictionary)type.GetField("areaCompanions",flags).GetValue(board);
                var seen=(HashSet<(int,bool)>)type.GetField("seenAreaCompanions",flags).GetValue(board);
                var scoped=ObjectPool<CrownAnimationCompanion>.Alloc();var orbOutput=new Output();scoped.Initialize(first,orbOutput);owned.Add((42,false),scoped);
                for(int i=0;i<100;i++)Call("AreaCompanion",area,last,false,true,orbOutput);
                Check(owned.Count==1 && ReferenceEquals(owned[(42,false)],scoped) && orbOutput.Requests.Count==2,"production board deduplicates redraws and upgrade");
                Call("AreaCompanion",area,DataApi.GetData<CrownAnimationData>("Crown_ChaosOrb_5_Burst"),true,false,orbOutput);
                Check(owned.Count==1 && owned.Contains((42,true)) && orbOutput.Stops.Count==2,"production burst destroys original before creating its own instance");
                seen.Clear();Call("EndAreaCompanions");Check(owned.Count==0,"invisible or expired instances removed");
                Call("AreaCompanion",area,first,false,false,orbOutput);Call("ClearAreaCompanions");
                Check(owned.Count==0,"battle/board teardown clears all companions");
                type.GetField("component",flags).SetValue(board,null);
            }
            finally
            {
                if(board!=null)board.Close();SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
            }
            const string folder="AutoDoc/Temp/TaskAudio/";Directory.CreateDirectory(folder);
            File.WriteAllLines(folder+"verification.txt",checks);
            return checks.Count+" checks passed; audio requests and lifecycle captured in Edit Mode, no audible playback claim.";
        }
    }
}
