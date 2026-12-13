using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Production catalog validation through the same resource and Task APIs as battle startup.</summary>
    public static class CrownUnitModelAssets
    {
        public static string IdleVerificationStatus {get;private set;}="idle";
        public static string StartIdlePlaybackVerification()
        {
            if(EditorApplication.isPlaying || IdleVerificationStatus=="running")throw new InvalidOperationException("Idle Edit Mode required");
            IdleVerificationStatus="running";
            VerifyIdlePlaybackAsync().Forget(error=>
            {
                IdleVerificationStatus="FAILED: "+error;
                File.WriteAllText("AutoDoc/Temp/2026-10-31-UnitIdleMovement-Evidence/controller-verification.txt",IdleVerificationStatus);
            });
            return IdleVerificationStatus;
        }
        private static async UniTask VerifyIdlePlaybackAsync()
        {
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();using var resources=new FrameAnimationResourceScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            CrownUnitController controller=null;
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var canvas=new GameObject("Idle verification canvas",typeof(RectTransform),typeof(Canvas));canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab").GetComponent<CrownUnitView>();
                controller=(CrownUnitController)UiApi.OpenUiController(source,UiApi.GetUiControllerTypeId(source),canvas.transform,true);controller.Show();
                var view=controller.GetComponentInChildren<CrownUnitView>(true);
                foreach(string unitId in new[]{"Shared_Falcon","Republic_PegasusKnight","Empire_WyvernKnight","Goblin_Bat","Empire_Spearman"})
                {
                    var unit=new CrownUnitState{Id=42,UnitId=unitId,Hp=10};
                    var model=CrownBoardRules.UnitData(unit).VisualId;
                    var idle=CrownAnimationRules.Select("Idle",model);var move=CrownAnimationRules.Select("Move",model,moving:true);
                    await resources.PrepareAsync(idle);await resources.PrepareAsync(move);
                    var runtime=resources.Get(idle);var movement=resources.Get(move);
                    Check(runtime.FrameCount==2 && movement.FrameCount==move.Sequence.Frames.Length,unitId+" prepares all authored frames through resource leases");
                    controller.Bind();controller.Paint(runtime.SpriteAt(0),0);controller.UnitStatus(unit,false);await controller.PrepareIdleAnimationAsync();
                    controller.Breathe(0,false,unit);controller.Breathe(1.9f,false,unit);
                    Check(view.Unit.sprite==runtime.SpriteAt(0),unitId+" idle does not use the former fast wing interval");
                    controller.Breathe(1.11f,false,unit);
                    Check(view.Unit.sprite==runtime.SpriteAt(1),unitId+" idle switches within the common configured range");
                    var interval=idle.IdleFrameInterval;
                    try
                    {
                        idle.IdleFrameInterval=new Vector2(.1f,.1f);
                        controller.Breathe(0,true,unit);controller.Breathe(0,false,unit);controller.Breathe(.101f,false,unit);
                        Check(view.Unit.sprite==runtime.SpriteAt(1),unitId+" controller reads a custom fixed idle interval");
                        controller.Breathe(0,false,unit);
                        Check(view.Unit.sprite==runtime.SpriteAt(1),unitId+" zero presentation delta keeps the current frame");
                        controller.Breathe(1,true,unit);
                        Check(view.Unit.sprite==runtime.SpriteAt(1),unitId+" a covering action suppresses idle updates");
                    }
                    finally{idle.IdleFrameInterval=interval;}
                    for(int frame=0;frame<movement.FrameCount;frame++)
                    {
                        Check(movement.SpriteAt(frame)!=null,unitId+" prepared movement sprite exists "+frame);
                        controller.Pose(movement.SpriteAt(frame),movement.Sequence.Frames[frame],false);
                        Check(view.Unit.sprite==movement.SpriteAt(frame),unitId+" production controller draws movement frame "+frame);
                    }
                }
                for(int level=1;level<=5;level++){
                    var fixture=ObjectPool<CrownBattleComponent>.Alloc();
                    try{
                        var map=new CrownMapDefinition{Id="karl-four-lifecycle",Width=12,Height=12};
                        fixture.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                        var state=fixture.State;fixture.AnnouncedTurnPlayer=0;fixture.AnnouncedOwnTurn=1;
                        CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(10,10),false);
                        var owner=CrownEconomyRules.AddUnit(state,"Empire_Karl",0,new CrownCell(2,2),false,startup:new CrownUnitStartupData{HeroLevel=level});
                        var other=CrownEconomyRules.AddUnit(state,"Empire_Karl",0,new CrownCell(2,4),false,startup:new CrownUnitStartupData{HeroLevel=level});
                        var clip=CrownAnimationRules.Movement(owner);clip.Validate();
                        Check(clip.VisualId=="Empire_Karl_Level"+level&&clip.Sequence.Frames.Length==4&&clip.Sequence.Frames.All(f=>Mathf.Abs(f.Seconds-.3f)<.00001f)&&Mathf.Abs(clip.Sequence.DefaultFrameSeconds-.3f)<.00001f,"L"+level+" authored four .3s poses");
                        Check(clip.Sequence.Frames.Select(f=>f.SpriteKey).SequenceEqual(new[]{"Crown_IMP_KARL_L"+level+"_Movement_A","Crown_IMP_KARL_L"+level+"_Movement_PassingA","Crown_IMP_KARL_L"+level+"_Movement_B","Crown_IMP_KARL_L"+level+"_Movement_PassingB"}),"L"+level+" exact A/PassingA/B/PassingB routes");
                        ResourceApi.RetireAnimation(clip.ResourceKey);ResourceApi.RegisterAnimationDefinition(clip);
                        var path=new List<CrownCell>{new CrownCell(3,2),new CrownCell(4,2),new CrownCell(5,2)};
                        Check(CrownMovementRules.TryStart(fixture,new CrownAction{Kind=CrownActionKind.Wait,Unit=owner.Id,Player=0,Revision=state.Revision,Destination=path.Last(),Path=path}),"L"+level+" public movement starts");
                        fixture.Animations.ResourcesEnabled=true;CrownMovementRules.Tick(fixture,.2f);var move=fixture.Movements.Single();
                        Check(move.Time==0&&move.AnimationResources!=null,"L"+level+" cold resource waiting freezes clock");
                        await move.AnimationResources.PrepareAsync(clip);var runtime=move.AnimationResources.Get(clip);
                        Check(runtime.FrameCount==4&&runtime.Sequence.Frames.All(f=>Mathf.Abs(f.Seconds-.3f)<.00001f)&&Mathf.Abs(runtime.Duration-1.2f)<.00001f,"L"+level+" actual prepared runtime is 4x.3");
                        controller.Bind();controller.Paint(runtime.SpriteAt(0),0);controller.UnitStatus(owner,false);
                        foreach(bool facingLeft in new[]{false,true})for(int frame=0;frame<4;frame++){controller.Pose(runtime.SpriteAt(frame),runtime.Sequence.Frames[frame],facingLeft);Check(view.Unit.sprite==runtime.SpriteAt(frame),"L"+level+" native controller draws prepared cycle "+frame+" facing "+facingLeft);}
                        Check(runtime.FrameAt(.2999f)==0&&runtime.FrameAt(.3f)==1&&runtime.FrameAt(.5999f)==1&&runtime.FrameAt(.6f)==2&&runtime.FrameAt(.9001f)==3&&runtime.FrameAt(1.1999f)==3,"L"+level+" prepared sampler crosses all four boundaries");
                        CrownMovementRules.Tick(fixture,.4f);Check(Mathf.Abs(move.Time-.4f)<.00001f&&CrownAnimationRules.MovementFrameAt(clip,move.Time)==1,"L"+level+" ready resumes held phase");
                        float held=move.Time;fixture.UiBlockers=1;CrownBattleSystem.TickCommands(fixture,.8f);fixture.UiBlockers=0;CrownMovementRules.Tick(fixture,0);CrownMovementRules.Tick(fixture,-1);
                        Check(move.Time==held,"L"+level+" modal pause and nonpositive delta freeze phase");
                        var parallelPath=new List<CrownCell>{new CrownCell(3,4),new CrownCell(4,4),new CrownCell(5,4)};
                        Check(CrownMovementRules.TryStart(fixture,new CrownAction{Kind=CrownActionKind.Wait,Unit=other.Id,Player=0,Revision=state.Revision,Destination=parallelPath.Last(),Path=parallelPath}),"L"+level+" parallel public movement starts");
                        CrownMovementRules.Tick(fixture,.24f);var parallel=fixture.Movements.Single(m=>m.Action.Unit==other.Id);
                        Check(Mathf.Abs(move.Time-.64f)<.00001f&&move.Distance>1&&CrownAnimationRules.MovementFrameAt(clip,move.Time)==2,"L"+level+" cross-cell time is continuous at .64s");
                        Check(Mathf.Abs(parallel.Time-.24f)<.00001f&&CrownAnimationRules.MovementFrameAt(clip,parallel.Time)==0,"L"+level+" independent operation keeps own phase");
                        var parallelLease=parallel.AnimationResources;other.Hp=0;CrownMovementRules.Tick(fixture,0);
                        Check(fixture.Movements.Count==1&&parallel.Animation==null&&parallel.AnimationResources==null&&parallelLease.Count==0,"L"+level+" death releases only its own lease");
                        var oldLease=move.AnimationResources;int nextLevel=level==5?4:level+1;owner.HeroLevel=nextLevel;CrownAttributeRules.Bind(state,owner);float phase=move.Time;CrownMovementRules.Tick(fixture,0);
                        Check(move.Time==phase&&move.Animation.VisualId=="Empire_Karl_Level"+nextLevel&&oldLease.Count==0,"L"+level+" model change disposes old lease without phase reset");
                        await move.AnimationResources.PrepareAsync(move.Animation);Check(move.AnimationResources.Get(move.Animation).FrameCount==4,"L"+level+" changed model also prepares four poses");
                        var arrivalLease=move.AnimationResources;CrownMovementRules.Tick(fixture,10);
                        Check(fixture.Movements.Count==0&&arrivalLease.Count==0&&move.Time==0&&move.AnimationResources==null&&move.Animation==null&&move.SoundFrame==-1,"L"+level+" arrival and pool collection clear lease/phase/cursor");
                        state.Phase=CrownPhase.Ready;state.Events.Clear();CrownPresentation.Capture(fixture);
                        state.Events.Add(new CrownBattleEvent{Kind="移动",Actor=owner.Id,Target=owner.Id,Cell=new CrownCell(6,2)});
                        state.Events.Add(new CrownBattleEvent{Kind="移动",Actor=owner.Id,Target=owner.Id,Cell=new CrownCell(7,2)});
                        state.Phase=CrownPhase.Presenting;fixture.PresentationIndex=0;CrownPresentation.BeginEvent(fixture);
                        CrownPresentation.Tick(fixture,.63f,false);
                        var visual=fixture.VisualUnits.Single(u=>u.Id==owner.Id);var journalClip=CrownAnimationRules.Movement(visual);
                        Check(fixture.PresentationIndex==1&&Mathf.Abs(fixture.CompletedMoveSeconds-.4f)<.00001f&&CrownAnimationRules.MovementFrameAt(journalClip,fixture.CompletedMoveSeconds+fixture.PresentationTime)==2,"L"+level+" journal cells accumulate seconds through .6s");
                        held=fixture.PresentationTime;fixture.UiBlockers=1;CrownPresentation.Tick(fixture,.5f,false);fixture.UiBlockers=0;
                        Check(fixture.PresentationTime==held,"L"+level+" journal pause freezes presentation seconds");
                        CrownPresentation.ClearSnapshot(fixture);Check(fixture.CompletedMoveSeconds==0,"L"+level+" snapshot recycle clears accumulated seconds");
                    }finally{fixture.CollectToPool();}
                }
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    var map=new CrownMapDefinition{Id="movement-resource-wait",Width=12,Height=12};
                    battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                        Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                    CrownEconomyRules.AddUnit(battle.State,"Empire_Spearman",1,new CrownCell(10,10),false);
                    var owner=CrownEconomyRules.AddUnit(battle.State,"Republic_Will",0,new CrownCell(2,2),false);
                    var clip=CrownAnimationRules.Movement(owner);
                    ResourceApi.RetireAnimation(clip.ResourceKey);ResourceApi.RegisterAnimationDefinition(clip);
                    var path=new List<CrownCell>{new CrownCell(3,2),new CrownCell(4,2)};
                    Check(CrownMovementRules.TryStart(battle,new CrownAction{Kind=CrownActionKind.Wait,Unit=owner.Id,Player=0,
                        Revision=battle.State.Revision,Destination=path[path.Count-1],Path=path}),"resource-wait movement starts through ordinary rules");
                    battle.Animations.ResourcesEnabled=true;
                    CrownMovementRules.Tick(battle,.61f);var move=battle.Movements.Single();
                    Check(move.Time==0 && move.AnimationResources!=null,"cold resource request does not advance movement time");
                    await move.AnimationResources.PrepareAsync(clip);
                    CrownMovementRules.Tick(battle,.61f);
                    Check(Mathf.Abs(move.Time-.61f)<.00001f && CrownAnimationRules.MovementFrameAt(clip,move.Time)==2,
                        "prepared movement resumes from held phase on the same sampler");
                    var lease=move.AnimationResources;CrownMovementRules.Tick(battle,1);
                    Check(battle.Movements.Count==0 && move.AnimationResources==null && lease.Count==0,
                        "arrival releases the prepared movement lease");
                }
                finally{battle.CollectToPool();}
            }
            finally
            {
                if(controller!=null){controller.Close();controller.Destroy();}
                if(original.IsValid() && original.isLoaded)UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                if(scene.IsValid() && scene.isLoaded)UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
            IdleVerificationStatus=checks.Count+" controller playback checks passed\n"+string.Join("\n",checks);
            File.WriteAllText("AutoDoc/Temp/2026-10-31-UnitIdleMovement-Evidence/controller-verification.txt",IdleVerificationStatus);
        }

        public static string VerifyAnimationPlayback()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            CrownUnitModelRules.ValidateCatalog();
            foreach(var clip in DataApi.GetEnumerator<CrownAnimationData>())clip.Validate();
            Check(true,"all animation assets and model routes validate");
            int flying=0,models=0,stationary=0;var movementVisuals=new HashSet<string>();
            foreach(var model in DataApi.GetEnumerator<CrownUnitModelCsvData>())
            {
                models++;
                var unit=DataApi.GetData<CrownUnitCsvData>(model.UnitId);
                var idle=CrownAnimationRules.Select("Idle",model.Id);
                if(string.IsNullOrEmpty(model.MoveGroup))
                {
                    stationary++;
                    int movementBudget=model.MoveOverride>=0 ? model.MoveOverride : unit.Move;
                    Check(movementBudget==0 && string.IsNullOrEmpty(model.MoveVisualId),model.Id+" stationary model has no movement route");
                    continue;
                }
                var move=CrownAnimationRules.Select("Move",model.Id,moving:true);
                movementVisuals.Add(move.VisualId);
                int idleProfile=CrownPlayerColors.SourceProfile(idle.Frames[0].SpriteKey);
                Check(move.Frames.All(f=>CrownPlayerColors.SourceProfile(f.SpriteKey)==idleProfile),
                    model.Id+" keeps the idle dye profile throughout movement");
                bool isFlying=(unit.Tags&ECrownUnitTag.Flying)!=0;
                int frameCount=move.Sequence.Frames.Length;
                bool pair=frameCount==2;
                Check(frameCount==4 || (pair && isFlying &&
                    move.Frames.Select(f=>f.SpriteKey).SequenceEqual(idle.Frames.Select(f=>f.SpriteKey))),
                    model.Id+" uses four movement poses or the flying model's two idle poses in order");
                Check(move.Kind==CrownAnimationKind.Move && move.Frames.Length==frameCount &&
                    move.Frames.Select(f=>f.SpriteKey).Distinct().Count()==frameCount &&
                    move.Frames.All(f=>Mathf.Approximately(f.Seconds,pair?.6f:.3f)) &&
                    Mathf.Abs(move.Duration-1.2f)<.00001f,model.Id+" preserves its cycle with the required distinct movement poses");
                float first=move.PlaybackSequence.TimeAt(1),second=move.PlaybackSequence.TimeAt(2);
                float third=pair?move.Duration:move.PlaybackSequence.TimeAt(3);
                var samples=pair?new[]{0f,.2999f,.3f,first-.0001f,first,.8999f,.9f,move.Duration-.0001f,move.Duration,6.01f}:
                    new[]{0f,first-.0001f,first,second-.0001f,second,third-.0001f,third,move.Duration-.0001f,move.Duration,6.01f};
                var expected=pair?new[]{0,0,0,0,1,1,1,1,2,10}:new[]{0,0,1,1,2,2,3,3,4,20};
                Check(samples.Select(t=>CrownAnimationRules.MovementFrameAt(move,t)).SequenceEqual(expected),
                    model.Id+" crosses fixed frame and loop boundaries with an absolute event cursor");
                Check(CrownAnimationRules.MovementFrameAt(move,.4f+.24f)==CrownAnimationRules.MovementFrameAt(move,.64f),
                    model.Id+" per-cell accumulated seconds match the continuous movement clock");
                if(isFlying)
                {
                    flying++;
                    foreach(var frame in move.Frames)
                    {
                        var idleFrame=idle.Frames.FirstOrDefault(candidate=>candidate.SpriteKey==frame.SpriteKey);
                        if(idleFrame!=null)Check(frame.Scale==idleFrame.Scale && frame.Offset==idleFrame.Offset &&
                            frame.SourceUv==idleFrame.SourceUv && frame.RasterPadding==idleFrame.RasterPadding &&
                            frame.GroundMotion==idleFrame.GroundMotion,model.Id+" preserves shared wing frame registration "+frame.SpriteKey);
                    }
                }
            }
            checks.Add($"Catalog coverage: {models} model rows, {stationary} stationary, {flying} flying, {movementVisuals.Count} movement visuals");
            var cueClip=CrownAnimationRules.Select("Move","Empire_Spearman",moving:true);
            int beforeCue=CrownAnimationRules.MovementFrameAt(cueClip,.5999f),atCue=CrownAnimationRules.MovementFrameAt(cueClip,.6f);
            Check(CrownAnimationEvents.Crossed(0,-1,0,4,true) && !CrownAnimationEvents.Crossed(2,0,beforeCue,4,true) &&
                CrownAnimationEvents.Crossed(2,beforeCue,atCue,4,true) && !CrownAnimationEvents.Crossed(2,atCue,atCue,4,true) &&
                CrownAnimationEvents.Crossed(0,atCue,CrownAnimationRules.MovementFrameAt(cueClip,1.2f),4,true),
                "movement cues follow the timed frame boundary once, hold during pauses, and repeat at the loop");
            var alias=DataApi.GetData<CrownUnitModelCsvData>("Empire_Spearman");string moveGroup=alias.MoveGroup;
            try
            {
                alias.MoveGroup=alias.IdleGroup;bool rejected=false;
                try{CrownUnitModelRules.ValidateCatalog();}catch(InvalidOperationException){rejected=true;}
                Check(rejected,"movement group cannot alias idle animations");
            }
            finally{alias.MoveGroup=moveGroup;}
            var invalid=UnityEngine.Object.Instantiate(DataApi.GetData<CrownAnimationData>("Empire_Spearman_Movement"));
            try
            {
                string original=JsonUtility.ToJson(invalid.Sequence);
                for(int variant=0;variant<3;variant++)
                {
                    invalid.Sequence=JsonUtility.FromJson<FrameAnimationSequence>(original);
                    if(variant==0)invalid.Sequence.Frames=new[]{invalid.Sequence.Frames[0]};
                    if(variant==1)invalid.Sequence.Frames[1].SpriteKey=invalid.Sequence.Frames[0].SpriteKey;
                    if(variant==2)invalid.Sequence.Frames[0].Seconds=0;
                    bool rejected=false,preparedRejected=false;
                    try{invalid.Validate();}catch(ArgumentException){rejected=true;}
                    try{invalid.ValidatePreparedSequence(invalid.Sequence);}catch(ArgumentException){preparedRejected=true;}
                    Check(rejected && preparedRejected,"author and prepared movement reject illegal configuration "+variant);
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(invalid);}
            var fixture=UnityEngine.Object.Instantiate(DataApi.GetData<CrownAnimationData>("Shared_Falcon_Idle"));
            try
            {
                fixture.IdleFrameInterval=new Vector2(.4f,.4f);fixture.Validate();
                Check(true,"fixed authored idle interval is valid");
                foreach(var range in new[]{new Vector2(0,1),new Vector2(2,1),new Vector2(1,float.NaN),new Vector2(1,float.PositiveInfinity)})
                {
                    fixture.IdleFrameInterval=range;bool rejected=false;
                    try{fixture.Validate();}catch(ArgumentException){rejected=true;}
                    Check(rejected,"invalid idle range is rejected: "+range);
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(fixture);}
            string result=checks.Count+" model animation checks passed\n"+string.Join("\n",checks);
            File.WriteAllText("AutoDoc/Temp/2026-10-31-UnitIdleMovement-Evidence/config-verification.txt",result);
            return result;
        }

        public static string Validate()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            CrownUnitModelRules.ValidateCatalog();
            var rows=new List<string>();
            foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
                rows.Add(unit.Id+" -> "+CrownUnitModelRules.Select(unit.Id).Id);
            for(int level=1;level<=5;level++)
            {
                var hero=new CrownUnitState{UnitId="Republic_Elliott",HeroLevel=level};
                var model=CrownUnitModelRules.Select(hero.UnitId,null,hero);
                if(model.VisualId!="Republic_Elliott_Level"+level)throw new InvalidOperationException("Wrong Elliott level model");
                rows.Add("Elliott level "+level+" -> "+model.Id);
            }
            var army=new CrownArmyState();army.Progression.CompletedTechnologies.Add("republic-tower-shield");
            if(CrownUnitModelRules.Select("Republic_CrossbowMilitia",army).VisualId!="Republic_CrossbowMilitia_TowerShield")
                throw new InvalidOperationException("Tower shield model condition failed");
            rows.Add("Tower shield -> Republic_CrossbowMilitia_TowerShield");
            string result=string.Join("\n",rows);
            File.WriteAllText("AutoDoc/Temp/will-model-development-validation.txt",result);
            return result;
        }
    }
}

