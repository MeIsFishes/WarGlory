using System;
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
    public static class CrownGoblinSkillPresentationVerification
    {
        public static async System.Threading.Tasks.Task<string> RunBurstTimeline()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            using var prepared=new FrameAnimationResourceScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var map=new CrownMapDefinition{Id="chaos-burst-timeline",Width=12,Height=12};
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,HumanPlayer=0,Phase=CrownPhase.Ready,
                Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,Faction=CrownFaction.Goblin,OwnTurn=1}},
                    new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,Faction=CrownFaction.Goblin,OwnTurn=1}}},Intel=new[]{new CrownIntel(),new CrownIntel()}};
            var battle=new CrownBattleComponent{State=state,EventCameraPanSeconds=.3f,AnnouncedTurnPlayer=0,AnnouncedOwnTurn=0};
            var scene=EditorSceneManager.NewPreviewScene();GameObject root=null,boardCanvas=null;CrownBoardController board=null;
            try
            {
                CrownNavigationCache.For(state);CrownResourceRules.Initialize(state);
                var creator=CrownEconomyRules.AddUnit(state,"Goblin_GoblinHighPriest",0,new CrownCell(1,1),false,shield:0);
                var friend=CrownEconomyRules.AddUnit(state,creator.UnitId,0,new CrownCell(5,5),false,shield:0);friend.Hp=1;
                var enemy=CrownEconomyRules.AddUnit(state,creator.UnitId,1,new CrownCell(5,5),false,shield:0);
                var dying=CrownEconomyRules.AddUnit(state,creator.UnitId,1,new CrownCell(5,5),false,shield:0);dying.Hp=1;int dyingId=dying.Id;
                var spec=DataApi.GetData<CrownSkillCsvData>("goblin-chaos-orb").DelayedArea;
                for(int id=2;id>=1;id--)state.DelayedAreas.Add(new CrownDelayedAreaState{Id=id,Owner=0,CreatorId=creator.Id,SkillId="goblin-chaos-orb",
                    Cell=new CrownCell(id==1?5:6,5),ReadyOwnTurn=1,Spec=spec.Copy()});
                CrownBoardRules.UpdateVisibility(state);CrownTerritoryRules.Refresh(state);
                int initialFriend=friend.Hp,initialEnemy=enemy.Hp;
                CrownPresentation.Capture(battle);CrownDelayedAreaRules.OwnTurnStarted(state);CrownPresentation.RecordKnowledge(state,default);
                var headers=state.Events.Select((e,i)=>(e,i)).Where(x=>x.e.Kind=="区域爆炸").ToArray();
                Check(headers.Length==2 && headers[0].e.Area.Id==1 && headers[1].e.Area.Id==2,"registered bursts preserve stable ball order");
                Check(headers[0].e.AreaResultCount==headers[1].i-headers[0].i-1 && headers[1].e.AreaResultCount==state.Events.Count-headers[1].i-1,"each burst owns exactly its committed result entries");
                int actualEnemy=enemy.Hp,actualFriend=friend.Hp,actualEvents=state.Events.Count;uint random=state.RandomState;
                CrownDelayedAreaRules.OwnTurnStarted(state);
                Check(state.Events.Count==actualEvents && friend.Hp==actualFriend && enemy.Hp==actualEnemy,"expired balls cannot settle twice");
                state.Phase=CrownPhase.Presenting;state.PhaseAfterPresentation=CrownPhase.Ready;
                CrownPresentation.Tick(battle,.2f,false);CrownPresentation.Tick(battle,100,true);
                Check(battle.PresentationIndex==0 && battle.PresentationTime==0,"turn banner blocks both playback and skip before it finishes");
                battle.AnnouncedOwnTurn=1;
                var visualFriend=battle.VisualUnits.Single(u=>u.Id==friend.Id);var visualEnemy=battle.VisualUnits.Single(u=>u.Id==enemy.Id);
                CrownPresentation.Tick(battle,battle.EventCameraPanSeconds,false);
                Check(visualFriend.Hp==initialFriend && visualEnemy.Hp==initialEnemy && !battle.ImpactShown,"camera prelude does not expose damage or healing");
                float impact=CrownPresentation.ImpactAt(battle,headers[0].e),span=CrownPresentation.Duration(battle,headers[0].e);
                CrownPresentation.Tick(battle,impact-battle.PresentationTime-.01f,false);
                Check(visualFriend.Hp==initialFriend && visualEnemy.Hp==initialEnemy,"all results remain unchanged before the first drop lands");
                CrownPresentation.Tick(battle,.011f,false);
                var firstResults=state.Events.Skip(1).Take(headers[0].e.AreaResultCount).ToArray();
                Check(visualFriend.Hp==firstResults.Last(e=>e.Kind=="区域治疗" && e.Target==friend.Id).HpAfter &&
                    visualEnemy.Hp==firstResults.Last(e=>e.Kind=="区域伤害" && e.Target==enemy.Id).HpAfter,"all damage and healing appear together when the rain reaches the ground");
                Check(battle.VisualUnits.Any(u=>u.Id==dyingId && u.Hp==0) && battle.VisualVisible[0].Contains(dyingId),"lethal victims remain visible for the shared death reaction");
                CrownPresentation.Tick(battle,span-battle.PresentationTime+.001f,false);
                Check(battle.PresentationIndex==headers[1].i && !battle.ImpactShown && battle.PresentationTime<.01f,"next ball begins only after the prior explosion and feedback finish");
                Check(!battle.VisualUnits.Any(u=>u.Id==dyingId),"finished burst releases dead visual units");
                int beforeSecond=visualEnemy.Hp;battle.UiBlockers=1;float paused=battle.PresentationTime;
                CrownPresentation.Tick(battle,100,false);Check(battle.PresentationTime==paused && visualEnemy.Hp==beforeSecond,"modal pause freezes the second ball");battle.UiBlockers=0;
                CrownPresentation.Tick(battle,100,true);
                Check(state.Phase==CrownPhase.Ready && enemy.Hp==actualEnemy && friend.Hp==actualFriend && state.RandomState==random,"skip reaches committed results without reroll or repeated effects");

                root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownAreaEffect.prefab"),scene);
                var view=root.GetComponent<CrownAreaEffectView>();var controller=root.AddComponent<CrownAreaEffectController>();controller.SetView(view);
                for(int level=0;level<spec.Stages.Length;level++)
                {
                    var area=new CrownDelayedAreaState{Id=1,Injections=level,Spec=spec,SkillId="goblin-chaos-orb"};
                    var burst=new CrownBattleEvent{Kind="区域爆炸",Area=area};
                    var style=CrownDelayedAreaPresentation.Resolve(burst);await prepared.PrepareAsync(CrownDelayedAreaPresentation.Loop(area));
                    Check(style.UsesChaosOrb && style.Duration==3.5f,"native burst duration at level "+level);
                    controller.ChaosRupture(area,Vector2.zero,0,1.65f);float initialSize=view.Sprite.rectTransform.sizeDelta.x;
                    controller.ChaosRupture(area,Vector2.zero,.44f,1.65f);
                    Check(Mathf.Abs(view.Sprite.rectTransform.sizeDelta.x/initialSize-.30f)<.001f,"native orb compresses to 30 percent at level "+level);
                    controller.ChaosRupture(area,Vector2.zero,1.38f,1.65f);
                    Check(view.Sprite.rectTransform.sizeDelta.x>initialSize*.99f && view.Sprite.color.a==1,"orb rebounds before the copies take over at level "+level);
                }
                boardCanvas=new GameObject("Burst timeline board",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(boardCanvas,scene);
                var boardSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownBoard.prefab").GetComponent<CrownBoardView>();
                board=(CrownBoardController)UiApi.OpenUiController(boardSource,UiApi.GetUiControllerTypeId(boardSource),boardCanvas.transform,false);
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;var boardType=typeof(CrownBoardController);
                boardType.GetField("component",flags).SetValue(board,battle);
                void Call(string name,params object[] args)=>boardType.GetMethod(name,flags).Invoke(board,args);
                Call("BindProjectileEvents",battle);
                state.Phase=CrownPhase.Presenting;state.Events.Clear();var onlyBurst=headers[0].e;onlyBurst.AreaResultCount=0;state.Events.Add(onlyBurst);
                battle.PresentationIndex=0;battle.PresentationTime=0;battle.AnnouncedOwnTurn=0;
                var owned=(System.Collections.IDictionary)boardType.GetField("areaCompanions",flags).GetValue(board);
                Call("RenderDelayedAreas");Check(owned.Count==0,"production board does not start burst audio or visuals during turn banner");
                battle.AnnouncedOwnTurn=1;Call("RenderDelayedAreas");
                Check(owned.Contains((onlyBurst.Area.Id,false)) && !owned.Contains((onlyBurst.Area.Id,true)),"camera prelude retains original orb and has no explosion voice");
                var viewport=(CrownBattleSpriteViewport)boardType.GetField("spriteViewport",flags).GetValue(board);viewport.Zoom=1;viewport.Pan=new Vector2(300,200);
                Call("AnimateBattleCurrent",false);battle.PresentationTime=battle.EventCameraPanSeconds;Call("AnimateBattleCurrent",false);
                var center=new Vector2((onlyBurst.Cell.X-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-onlyBurst.Cell.Y)*48);
                Check(Vector2.Distance(viewport.Pan,-center)<.01f,"production board camera reaches orb before explosion");
                battle.PresentationTime+=.01f;Call("RenderDelayedAreas");
                Check(owned.Count==0,"burst compression stops the original sound and precedes the explosion voice");
                battle.PresentationTime=battle.EventCameraPanSeconds+CrownDelayedAreaPresentation.ChaosRelease+.01f;Call("RenderDelayedAreas");
                Check(owned.Count==1 && owned.Contains((onlyBurst.Area.Id,true)),"explosion voice starts at the compression rebound");
                var companion=owned[(onlyBurst.Area.Id,true)];Call("RenderDelayedAreas");Call("RenderDelayedAreas");
                Check(ReferenceEquals(companion,owned[(onlyBurst.Area.Id,true)]),"redrawing the same explosion never restarts its sound");
                var boardView=board.GetComponentInChildren<CrownBoardView>(true);
                var fullArea=onlyBurst.Area.Copy();
                fullArea.Injections=4;
                onlyBurst.Area=fullArea;
                state.Events[0]=onlyBurst;
                viewport.Board.gameObject.SetActive(true);
                var camera=viewport.Camera;
                var cameraTarget=camera.targetTexture;
                var activeTarget=RenderTexture.active;
                using(var pixels=new CrownChaosBurstCapture(camera,center))
                {
                    try
                    {
                        foreach(float time in new[]{0,.44f,.77f,1.23f,1.52f,1.8f,2.17f,2.60f})
                        {
                            battle.PresentationTime=battle.EventCameraPanSeconds+time;
                            Call("RenderDelayedAreas");
                            pixels.AddFrame();
                        }
                        pixels.Save("AutoDoc/Temp/ChaosOrb-UnityBurst.png");
                    }
                    finally{camera.targetTexture=cameraTarget;RenderTexture.active=activeTarget;}
                }
                var block=new MaterialPropertyBlock();
                var affected=new List<CrownCell>();
                CrownDelayedAreaRules.Cells(map,fullArea.Cell,fullArea.Spec,4,affected);
                foreach(var targetCell in affected)
                {
                    var expected=new Vector2((targetCell.X-(map.Width-1)*.5f)*48,((map.Height-1)*.5f-targetCell.Y)*48);
                    bool hit=false;
                    for(int i=0;i<boardView.AreaEffects.ItemWrapper.Count;i++)
                    {
                        var item=boardView.AreaEffects.GetItem<CrownAreaEffectController>(i);
                        if(!item.IsShown() || ((RectTransform)item.transform).anchoredPosition!=expected)continue;
                        item.GetComponentInChildren<CrownAreaEffectView>(true).Sprite.Renderer.GetPropertyBlock(block);
                        if(block.GetVector("_Effect").x==4){hit=true;break;}
                    }
                    Check(hit,"native splash is centered on "+targetCell);
                }
                fullArea=fullArea.Copy();
                fullArea.Cell=new CrownCell(0,0);
                onlyBurst.Area=fullArea;
                state.Events[0]=onlyBurst;
                battle.PresentationTime=battle.EventCameraPanSeconds+1.8f;Call("RenderDelayedAreas");
                Check(Enumerable.Range(0,boardView.AreaEffects.ItemWrapper.Count)
                    .Count(i=>boardView.AreaEffects.GetItem<CrownAreaEffectController>(i).IsShown())==6,
                    "maximum-stage rain clips to the six valid cells at a map corner");
                onlyBurst.CellMask=0;state.Events[0]=onlyBurst;Call("RenderDelayedAreas");Check(owned.Count==0,"invisible explosion releases its voice scope");
                string output="AutoDoc/Temp/2026-11-10-ChaosBurst-Verification.txt";File.WriteAllLines(output,checks);
                return checks.Count+" burst timeline checks passed; "+output;
            }
            finally
            {
                if(board!=null)board.Destroy();
                if(boardCanvas!=null)UnityEngine.Object.DestroyImmediate(boardCanvas);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(scene);CrownPresentation.ClearAllSnapshots(battle);battle.Animations.Clear();
                CrownResourceRules.Release(state);state.AttackPreviewCache?.CollectToPool();
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
            }
        }

        private sealed class CrownChaosBurstCapture : IDisposable
        {
            private const int CellSize=256;
            private readonly RenderTexture target=new(CellSize,CellSize,24);
            private readonly Texture2D sheet=new(CellSize*4,CellSize*2,TextureFormat.RGB24,false);
            private readonly Camera camera;
            private int frame;

            public CrownChaosBurstCapture(Camera camera,Vector2 center)
            {
                this.camera=camera;
                target.Create();
                camera.targetTexture=target;
                camera.aspect=1;
                camera.orthographicSize=153;
                camera.transform.position=new Vector3(center.x,center.y+27,-100);
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.10f,.08f,.15f,1);
            }

            public void AddFrame()
            {
                camera.Render();
                RenderTexture.active=target;
                sheet.ReadPixels(new Rect(0,0,CellSize,CellSize),(frame%4)*CellSize,(1-frame/4)*CellSize,false);
                frame++;
            }

            public void Save(string path){sheet.Apply(false);File.WriteAllBytes(path,sheet.EncodeToPNG());}

            public void Dispose()
            {
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(sheet);
            }
        }

        public static async System.Threading.Tasks.Task<string> Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            using var preparedOrbs=new FrameAnimationResourceScope();
            foreach(var stage in DataApi.GetData<CrownSkillCsvData>("goblin-chaos-orb").DelayedArea.Stages)
            {
                if(!string.IsNullOrEmpty(stage.AnimationKey))await preparedOrbs.PrepareAsync(DataApi.GetData<FrameAnimationAsset>(stage.AnimationKey));
                if(!string.IsNullOrEmpty(stage.BurstAnimationKey))await preparedOrbs.PrepareAsync(DataApi.GetData<FrameAnimationAsset>(stage.BurstAnimationKey));
            }
            var injection=DataApi.GetData<CrownAnimationData>("Crown_ChaosOrb_Injection");
            await preparedOrbs.PrepareAsync(injection);
            const string output="AutoDoc/Temp/GoblinSkillsMortar/";Directory.CreateDirectory(output);
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var checks=new List<string>();var controllers=new List<UiControllerBase>();
            var map=new CrownMapDefinition{Id="goblin-presentation-check",Width=12,Height=12};
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,HumanPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,Faction=CrownFaction.Goblin,OwnTurn=1}},
                    new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=2,Faction=CrownFaction.Northern,OwnTurn=1}}},Intel=new[]{new CrownIntel(),new CrownIntel()}};
            var battle=new CrownBattleComponent{State=state};var previous=RenderTexture.active;
            Camera camera=null;RenderTexture target=null;Texture2D image=null,contact=null;
            void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            T Open<T,V>(string name,Transform parent) where T:UiControllerBase where V:UiViewBase
            {
                var view=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/"+name+".prefab").GetComponent<V>();
                var result=(T)UiApi.OpenUiController(view,UiApi.GetUiControllerTypeId(view),parent,false);controllers.Add(result);return result;
            }
            try
            {
                SceneManager.SetActiveScene(scene);CrownNavigationCache.For(state);CrownResourceRules.Initialize(state);
                CrownBoardRules.UpdateVisibility(state);CrownTerritoryRules.Refresh(state);
                battle.Terrain=CrownTerrainAdapter.Build(map,DataApi.GetData<CrownMapCatalogData>());
                var root=new GameObject("Goblin skill validation",typeof(RectTransform),typeof(Canvas));((RectTransform)root.transform).sizeDelta=new Vector2(1920,1080);
                Open<CrownProductionController,CrownProductionView>("CrownProduction",root.transform);
                var board=Open<CrownBoardController,CrownBoardView>("CrownBoard",root.transform);
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(CrownBoardController);
                void Set(string name,object value)=>type.GetField(name,flags).SetValue(board,value);
                void Call(string name,params object[] args)
                {try{type.GetMethod(name,flags).Invoke(board,args);}catch(TargetInvocationException error){throw error.InnerException??error;}}
                Set("component",battle);Call("BuildBoard");Call("BindResourcePlayer",0);
                var caster=CrownEconomyRules.AddUnit(state,"Goblin_GoblinHighPriest",0,new CrownCell(3,4),false,shield:0);
                Set("selected",caster.Id);((List<int>)type.GetField("selectedUnits",flags).GetValue(board)).Add(caster.Id);
                var view=board.GetComponentInChildren<CrownBoardView>(true);view.ConfirmPanel.SetActive(false);
                int active=0;
                foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>().Where(x=>!x.IsPassive))
                {
                    battle.Commands.Clear();Set("selectedSkill",skill.Id);
                    Call("QueueSkill",skill,-1,new CrownCell(5,4));
                    Check(battle.Commands.Count==1 && battle.Commands.Peek().Kind==CrownActionKind.Skill && battle.Commands.Peek().SkillId==skill.Id &&
                        !view.ConfirmPanel.activeSelf && !((CrownAction?)type.GetField("pending",flags).GetValue(board)).HasValue,"direct skill intent without confirmation: "+skill.Id);active++;
                }
                battle.Commands.Clear();
                var orb=DataApi.GetData<CrownSkillCsvData>("goblin-chaos-orb");
                battle.AnnouncedTurnPlayer=0;battle.AnnouncedOwnTurn=1;
                Set("selectedSkill",orb.Id);int beforeClickSp=caster.Sp;
                Call("IssueOrder",new CrownCell(5,4),null);
                Check(battle.Commands.Count==1 && battle.Commands.Peek().SkillId==orb.Id && !view.ConfirmPanel.activeSelf && caster.Sp==beforeClickSp,
                    "clicking a legal orb target queues immediately and leaves spending to execution");
                battle.Commands.Clear();
                var second=CrownEconomyRules.AddUnit(state,"Goblin_GoblinHighPriest",0,new CrownCell(3,5),false,shield:0);
                var cell=new CrownCell(5,4);var keys=new HashSet<string>();
                string Cast(CrownUnitState actor)=>CrownSkillRules.Execute(state,new CrownAction{Kind=CrownActionKind.Skill,SkillId=orb.Id,Unit=actor.Id,Player=0,Revision=state.Revision,Destination=cell,Target=-1});
                void CheckCastingSnapshot(int level)
                {
                    int castIndex=state.Events.FindIndex(e=>e.Kind=="技能动画");
                    int areaIndex=state.Events.FindIndex(e=>e.Area!=null);
                    Check(castIndex>=0 && areaIndex>castIndex,"cast precedes area change: "+level);
                    var castFrame=battle.KnowledgeFrames[castIndex+1];
                    Check(level==0?castFrame.State.DelayedAreas.Count==0:castFrame.State.DelayedAreas.Single().Injections==level-1,
                        "casting knowledge retains previous orb, never the committed new level: "+level);
                    Check(battle.KnowledgeFrames[areaIndex+1].State.DelayedAreas.Single().Injections==level,
                        "area event captures the new level: "+level);
                    state.Phase=CrownPhase.Presenting;battle.PresentationIndex=castIndex;battle.VisualKnowledge=castFrame;
                    foreach(float fraction in new[]{0f,.45f,.8f,.99f})
                    {
                        battle.PresentationTime=(level==0?CrownPresentation.Duration(battle,state.Events[castIndex]):CrownDelayedAreaPresentation.Injection(state.Events[areaIndex].Area).Duration)*fraction;Call("RenderDelayedAreas");
                        if(level==0)Check(Enumerable.Range(0,view.AreaEffects.ItemWrapper.Count).All(i=>!view.AreaEffects.GetItem<CrownAreaEffectController>(i).IsShown()),
                            "creation does not appear during casting: "+fraction);
                        else
                        {
                            var previous=view.AreaEffects.GetItem<CrownAreaEffectController>(0).GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                            var beam=view.AreaEffects.GetItem<CrownAreaEffectController>(1).GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                            Check(fraction==0?previous.sprite.name.StartsWith("Crown_ChaosOrb_L"+level+"_"):
                                fraction<.85f?previous.material!=null && previous.material.shader.name=="Crown/ChaosOrb VFX":
                                previous.sprite.name.StartsWith("Crown_ChaosOrb_L"+(level+1)+"_"),
                                "concurrent cast samples the old orb, one fusion surface and the new orb: "+level+" at "+fraction);
                            Check(beam.sprite!=null && beam.sprite.name.StartsWith("Crown_ChaosInjection_"),"beam begins with caster and stays on the same clock: "+level+" at "+fraction);
                        }
                    }
                    if(level>0)
                    {
                        var captured=state.Events[areaIndex].Area;
                        Check(CrownPresentation.Duration(battle,state.Events[castIndex])>=CrownDelayedAreaPresentation.Injection(captured).Duration,
                            "cast covers complete injection tail: "+level);
                        Check(CrownPresentation.Duration(battle,state.Events[areaIndex])==0,"paired area journal event has no second playback: "+level);
                        var companions=(System.Collections.IDictionary)type.GetField("areaCompanions",flags).GetValue(board);
                        var companion=companions[(captured.Id,false)];
                        var tokenField=typeof(CrownAnimationCompanion).GetField("interactionToken",flags);
                        long token=(long)tokenField.GetValue(companion);
                        Check(token==(((long)battle.PresentationRevision<<32)|(uint)castIndex),"injection audio starts in the casting event: "+level);
                        battle.PresentationIndex=areaIndex;battle.PresentationTime=0;battle.VisualKnowledge=battle.KnowledgeFrames[areaIndex+1];Call("RenderDelayedAreas");
                        var result=view.AreaEffects.GetItem<CrownAreaEffectController>(0).GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                        Check(result.sprite.name.StartsWith("Crown_ChaosOrb_L"+(level+1)+"_") && !view.AreaEffects.GetItem<CrownAreaEffectController>(1).IsShown(),
                            "paired area event keeps new orb and never restarts the beam: "+level);
                        Check((long)tokenField.GetValue(companion)==token,"paired area event never repeats injection audio: "+level);
                        battle.PresentationIndex=castIndex;battle.PresentationTime=CrownPresentation.Duration(battle,state.Events[castIndex])-.001f;
                        battle.VisualKnowledge=castFrame;battle.ImpactShown=false;
                        float pausedTime=battle.PresentationTime;battle.UiBlockers++;
                        try{CrownPresentation.Tick(battle,1,false);Check(battle.PresentationIndex==castIndex && battle.PresentationTime==pausedTime,"modal pause holds the shared cast/injection clock: "+level);}
                        finally{battle.UiBlockers--;}
                        CrownPresentation.Tick(battle,.002f,false);Call("RenderDelayedAreas");
                        Check(battle.PresentationIndex>areaIndex && state.DelayedAreas.Single().Injections==level,
                            "normal playback consumes the paired journal event without another wait or rules commit: "+level);
                    }
                    state.Phase=CrownPhase.Ready;CrownPresentation.ClearAllSnapshots(battle);Call("RenderDelayedAreas");
                }
                state.Events.Clear();CrownPresentation.Capture(battle);
                int sp=caster.Sp;Check(Cast(caster)==null && caster.Sp==sp-CrownSkillRules.Cost(caster,orb) && caster.Acted,"orb creation spends SP and action once");
                CheckCastingSnapshot(0);
                var area=state.DelayedAreas.Single();int ready=area.ReadyOwnTurn;
                Check(CrownDelayedAreaRules.Problem(state,caster,orb,cell)!=null,"creator cannot inject its own orb");
                for(int level=0;level<5;level++)
                {
                    if(level>0)
                    {
                        second.Acted=false;second.Sp=120;state.Events.Clear();CrownPresentation.Capture(battle);
                        Check(Cast(second)==null,"injection executes through formal skill rules: "+level);CheckCastingSnapshot(level);
                    }
                    Check(area.Injections==level && area.ReadyOwnTurn==ready,"injection strength without delaying expiry: "+level);
                    string key=area.Spec.Stage(level).SpriteKey;
                    Check(keys.Add(key) && ResourceApi.LoadSprite(key)!=null,"distinct prepared orb stage: "+level);
                }
                Check(CrownDelayedAreaRules.Problem(state,second,orb,cell)!=null,"maximum orb rejects another injection");
                second.Acted=false;second.Sp=0;Check(Cast(second)!=null && area.Injections==4,"insufficient SP cannot alter orb");
                var mortar=DataApi.GetData<CrownUnitCsvData>("Goblin_GoblinMortar");
                Check(mortar.FootprintWidth==1 && mortar.FootprintHeight==1 && !mortar.Large,"mortar is a small 1x1 unit");
                var mortarUnit=CrownEconomyRules.AddUnit(state,mortar.Id,0,new CrownCell(9,8),false,shield:0);
                Check(CrownBoardRules.UnitAt(state,new CrownCell(9,8))==mortarUnit && CrownBoardRules.UnitAt(state,new CrownCell(10,8))!=mortarUnit,"mortar occupies only its own cell");
                state.Events.Clear();state.Events.Add(new CrownBattleEvent{Kind="区域注入",Area=area.Copy(),HasEffectOrigin=true,EffectOrigin=CrownBoardRules.Footprint(second).Center});
                state.Phase=CrownPhase.Presenting;battle.PresentationIndex=0;battle.PresentationTime=.3f;
                Call("RenderDelayedAreas");
                Check(view.AreaEffects.ItemWrapper.Count==2,"injection board renders one orb and one overhead stream");
                var oldOrb=view.AreaEffects.GetItem<CrownAreaEffectController>(0).GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                var injectionView=view.AreaEffects.GetItem<CrownAreaEffectController>(1).GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                Check(oldOrb.color.a>.7f && oldOrb.sprite.name.StartsWith("Crown_ChaosOrb_L4_"),"previous level remains visible until the fine beam enters");
                Check(injectionView.sprite!=null && injectionView.sprite.name.StartsWith("Crown_ChaosInjection_"),"injection uses its dedicated redrawn fine filament");
                float injectDuration=CrownPresentation.Duration(battle,state.Events[0]);
                battle.PresentationTime=injectDuration*.45f;Call("RenderDelayedAreas");
                Check(oldOrb.material!=null && oldOrb.material.shader.name=="Crown/ChaosOrb VFX","one shader surface bridges both levels");
                float growing=oldOrb.rectTransform.sizeDelta.x;
                battle.PresentationTime=injectDuration*.625f;Call("RenderDelayedAreas");
                Check(oldOrb.rectTransform.sizeDelta.x>growing && oldOrb.color.a==1,"sphere remains visible and grows through the middle of fusion");
                battle.PresentationTime=injectDuration*.8f;Call("RenderDelayedAreas");
                Check(oldOrb.material!=null && oldOrb.color.a==1,"surface remains active while the final energy arc is spreading");
                battle.PresentationTime=injectDuration;Call("RenderDelayedAreas");
                Check(oldOrb.sprite.name.StartsWith("Crown_ChaosOrb_L5_") && oldOrb.material==null,"completed fusion displays the new loop and clears the shader");
                state.Phase=CrownPhase.Ready;state.Events.Clear();Call("RenderDelayedAreas");
                Check(!view.AreaEffects.GetItem<CrownAreaEffectController>(1).IsShown(),"board hides the stream after the presentation ends");
                board.Hide();

                var canvas=new GameObject("Chaos effects canvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                camera=new GameObject("Chaos effects camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=100;
                camera.transform.position=new Vector3(0,0,-100);camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.15f,.19f);canvas.worldCamera=camera;
                target=new RenderTexture(1000,400,24);target.Create();camera.targetTexture=target;image=new Texture2D(1000,400,TextureFormat.RGBA32,false);
                var items=new List<CrownAreaEffectController>();
                CrownAreaEffectController Item()
                {var item=Open<CrownAreaEffectController,CrownAreaEffectView>("CrownAreaEffect",canvas.transform);item.Show();items.Add(item);foreach(var child in item.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;return item;}
                var levels=Enumerable.Range(0,5).Select(_=>Item()).ToArray();var receiver=Item();var stream=Item();
                var energy=CrownDelayedAreaPresentation.Injection(area);
                var injectSound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/RubberduckWaterSlime/ChaosOrb/Crown_ChaosOrb_Inject.wav");
                Check(Mathf.Abs(energy.Duration-injectSound.length)<.001f,"injection animation spans its audio clip");
                Check(injection.Frames.Length==12 && injection.Frames[0].Offset.y>injection.Frames[2].Offset.y,"twelve drawn stream frames descend from above");
                void Capture(int frame)
                {
                    Canvas.ForceUpdateCanvases();camera.Render();
                    RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1000,400),0,0);image.Apply();contact.SetPixels((frame%4)*1000,(2-frame/4)*400,1000,400,image.GetPixels());
                }
                contact=new Texture2D(4000,1200,TextureFormat.RGBA32,false);
                float firstSize=0,lastSize=0;
                for(int frame=0;frame<12;frame++)
                {
                    float progress=frame/11f;
                    for(int level=0;level<5;level++)
                    {
                        var sample=area.Copy();sample.Injections=level;levels[level].Orb(sample,new Vector2(-200+level*100,30),frame*.13f);
                        float size=levels[level].GetComponentInChildren<CrownAreaEffectView>(true).Sprite.rectTransform.sizeDelta.x;
                        if(level==0)firstSize=size;if(level==4)lastSize=size;
                    }
                    receiver.ChaosFusion(area,new Vector2(175,-65),progress*energy.Duration,energy.Duration);
                    stream.Inject(energy,new Vector2(175,-65),progress*energy.Duration);
                    Capture(frame);
                }
                Check(lastSize>firstSize*2,"orb grows visibly across five strength levels");
                Check(stream.GetComponentInChildren<CrownAreaEffectView>(true).Sprite.sprite==null,"stream releases its frame after absorption");
                contact.Apply();File.WriteAllBytes(output+"chaos-timeline.png",contact.EncodeToPNG());

                foreach(var item in items)item.Hide();
                var castAnimation=DataApi.GetData<CrownAnimationData>("Goblin_GoblinHighPriest_Cast_Chaos");
                await preparedOrbs.PrepareAsync(castAnimation);var castRuntime=preparedOrbs.Get(castAnimation);
                var castEvent=new CrownBattleEvent{Kind="技能动画",Actor=caster.Id,Target=caster.Id,SubjectId="Chaos"};
                var castStyle=CrownAnimationPresentationStyles.Resolve(castAnimation,castEvent,caster,caster,false,false);
                var priest=Open<CrownUnitController,CrownUnitView>("CrownUnit",canvas.transform);priest.Show();priest.Bind();priest.UnitStatus(null,false);
                foreach(var child in priest.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
                var priestView=priest.GetComponentInChildren<CrownUnitView>(true);priestView.OverlayLayer.gameObject.SetActive(false);priestView.OcclusionLayer.gameObject.SetActive(false);
                priest.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find(caster.UnitId));priest.Paint(castRuntime.SpriteAt(0),0);
                camera.orthographicSize=64;
                for(int frame=0;frame<12;frame++)
                {
                    float seconds=frame*castStyle.Echo.Duration/11;
                    priest.Animate(Vector2.zero,1,"",0);priest.Pose(castRuntime.SpriteAt(0),castRuntime.Sequence.Frames[0],false);
                    priest.Present(castStyle,seconds,caster,caster);
                    if(frame==0)Check(priestView.PoseEcho.enabled && priestView.PoseEcho.rectTransform.localScale.x>priestView.Unit.rectTransform.localScale.x*1.4f,"casting starts with a clearly enlarged surrounding silhouette");
                    priestView.Unit.Refresh();priestView.PoseEcho.Refresh();Capture(frame);
                }
                Check(!priestView.PoseEcho.enabled,"casting echo clears at the authored end");
                priest.Hide();contact.Apply();File.WriteAllBytes(output+"chaos-cast-echo.png",contact.EncodeToPNG());
                camera.targetTexture=null;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(contact);
                target=new RenderTexture(256,256,24);target.Create();camera.targetTexture=target;camera.orthographicSize=55;
                image=new Texture2D(256,256,TextureFormat.RGBA32,false);contact=new Texture2D(2048,1280,TextureFormat.RGBA32,false);
                for(int level=0;level<5;level++)
                {
                    var sample=area.Copy();sample.Injections=level;var stage=sample.Spec.Stage(level);
                    var definition=DataApi.GetData<FrameAnimationAsset>(stage.AnimationKey);var runtime=preparedOrbs.Get(definition);
                    Check(runtime.FrameCount==8 && definition.Sequence.Frames.All(f=>Math.Abs(f.Seconds-.2f)<.00001f) && Math.Abs(runtime.Duration-1.6f)<.00001f,
                        "eight authored frames at 0.2 seconds each: level "+level);
                    var hashes=new HashSet<string>();using(var sha=System.Security.Cryptography.SHA256.Create())
                        foreach(var frame in definition.Sequence.Frames)hashes.Add(Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes("ArtSources/Animations/Originals/Crown/Art/Effects/ChaosOrb/"+frame.SpriteKey+".png"))));
                    Check(hashes.Count==8,"eight distinct drawn frame images: level "+level);
                    var item=levels[level];item.Show();var visual=item.GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                    item.Orb(sample,new Vector2(0,-20),0);var first=visual.sprite;
                    item.Orb(sample,new Vector2(0,-20),.1999f);Check(visual.sprite==first,"holds first frame until 0.2 seconds: level "+level);
                    item.Orb(sample,new Vector2(0,-20),.2f);Check(visual.sprite==runtime.SpriteAt(1),"switches at the first 0.2-second boundary: level "+level);
                    for(int frame=0;frame<8;frame++)
                    {
                        item.Orb(sample,new Vector2(0,-20),frame*.2f+.0001f);
                        Check(visual.sprite==runtime.SpriteAt(frame),"actual controller frame "+frame+" at level "+level);
                        Canvas.ForceUpdateCanvases();visual.Refresh();camera.Render();RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,256,256),0,0);image.Apply();contact.SetPixels(frame*256,(4-level)*256,256,256,image.GetPixels());
                    }
                    item.Orb(sample,new Vector2(0,-20),runtime.Duration);Check(visual.sprite==first,"loops to first frame after the authored 1.6-second cycle: level "+level);
                    item.Orb(sample,new Vector2(0,-20),1.8f+.0001f);Check(visual.sprite==runtime.SpriteAt(1),"next cycle follows the configured cadence: level "+level);
                    item.Hide();Check(visual.sprite==null,"hiding releases the displayed animation frame: level "+level);
                }
                receiver.Show();var reused=area.Copy();reused.Injections=0;
                receiver.Orb(reused,Vector2.zero,0);var reusedVisual=receiver.GetComponentInChildren<CrownAreaEffectView>(true).Sprite;var lowFrame=reusedVisual.sprite;
                reused.Injections=4;receiver.Orb(reused,Vector2.zero,.4001f);
                var highRuntime=preparedOrbs.Get(DataApi.GetData<FrameAnimationAsset>(reused.Spec.Stage(4).AnimationKey));
                Check(reusedVisual.sprite!=lowFrame && reusedVisual.sprite==highRuntime.SpriteAt(2),"reused controller switches strength without stale frames");
                receiver.Hide();receiver.Show();receiver.Orb(reused,Vector2.zero,.6001f);
                Check(reusedVisual.sprite==highRuntime.SpriteAt(3),"pooled hide/show prepares the right frame again");receiver.Hide();
                contact.Apply();Directory.CreateDirectory("AutoDoc/Temp/ChaosEightFrames");File.WriteAllBytes("AutoDoc/Temp/ChaosEightFrames/all-forty-frames.png",contact.EncodeToPNG());
                File.WriteAllText("AutoDoc/Temp/ChaosEightFrames/verification.txt",string.Join("\n",checks));
                File.WriteAllText(output+"verification.txt",string.Join("\n",checks)+"\nActive skill submission paths: "+active);
                // Consume the real burst Task output with the native controller and the presentation clock.
                Directory.CreateDirectory("AutoDoc/Temp/ChaosBurst");
                UnityEngine.Object.DestroyImmediate(contact);contact=new Texture2D(3072,1280,TextureFormat.RGBA32,false);camera.orthographicSize=100;
                for(int level=0;level<5;level++)
                {
                    var sample=area.Copy();sample.Injections=level;
                    var ev=new CrownBattleEvent{Kind="区域爆炸",Area=sample};
                    battle.Animations.Clear();state.Events.Clear();state.Events.Add(ev);battle.PresentationIndex=0;
                    var style=battle.Animations.AreaBurst(battle,ev);var runtime=preparedOrbs.Get(style.Overlay.Animation);
                    Check(style.Overlay.Animation.Id==sample.Spec.Stage(level).BurstAnimationKey && style.Overlay.Animation.Kind==CrownAnimationKind.Impact,
                        "burst Task selects independent level animation: "+level);
                    Check(runtime.FrameCount==12 && runtime.Sequence.Frames.Select(f=>f.SpriteKey).Distinct().Count()==12,"burst has twelve distinct authored frames: "+level);
                    Check(style.UsesChaosOrb && style.Duration==3.5f,
                        "native shader burst owns its gameplay presentation duration: "+level);
                    var item=levels[level];item.Show();var visual=item.GetComponentInChildren<CrownAreaEffectView>(true).Sprite;
                    for(int frame=0;frame<12;frame++)
                    {
                        float time=runtime.Sequence.TimeAt(frame)+.0001f;
                        item.Burst(style.Overlay,new Vector2(0,-20),time);
                        Check(visual.sprite==runtime.SpriteAt(frame),"native burst frame "+frame+" at level "+level);
                        Canvas.ForceUpdateCanvases();visual.Refresh();camera.Render();RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,256,256),0,0);image.Apply();contact.SetPixels(frame*256,(4-level)*256,256,256,image.GetPixels());
                    }
                    item.Burst(style.Overlay,Vector2.zero,runtime.Duration+style.Overlay.FadeOutSeconds*.25f);float earlyAlpha=visual.color.a;
                    Check(visual.sprite==runtime.SpriteAt(11),"fade holds final authored frame rather than looping: "+level);
                    item.Burst(style.Overlay,Vector2.zero,runtime.Duration+style.Overlay.FadeOutSeconds*.75f);
                    Check(visual.color.a>0 && visual.color.a<earlyAlpha,"burst tail genuinely fades out: "+level);
                    item.Burst(style.Overlay,Vector2.zero,style.Overlay.Duration);Check(visual.sprite==null,"one-shot burst ends without looping: "+level);
                    item.Burst(style.Overlay,Vector2.zero,.4001f);var paused=visual.sprite;
                    item.Burst(style.Overlay,Vector2.zero,.4001f);Check(visual.sprite==paused,"same paused presentation time holds burst frame: "+level);
                    item.Hide();Check(visual.sprite==null,"burst hide releases display: "+level);
                    state.Phase=CrownPhase.Presenting;battle.PresentationTime=battle.EventCameraPanSeconds+.599f;Call("RenderDelayedAreas");
                    Check(Enumerable.Range(0,view.AreaEffects.ItemWrapper.Count).Count(i=>view.AreaEffects.GetItem<CrownAreaEffectController>(i).IsShown())==1,
                        "board shows exactly one level burst: "+level);
                    battle.PresentationTime=battle.EventCameraPanSeconds+1.80f;Call("RenderDelayedAreas");
                    var affectedCells=new List<CrownCell>();CrownDelayedAreaRules.Cells(map,sample.Cell,sample.Spec,level,affectedCells);
                    Check(Enumerable.Range(0,view.AreaEffects.ItemWrapper.Count).Count(i=>view.AreaEffects.GetItem<CrownAreaEffectController>(i).IsShown())==affectedCells.Count,
                        "after detachment one droplet remains per affected cell: "+level);
                    battle.PresentationTime=battle.EventCameraPanSeconds+style.Duration+.0001f;Call("RenderDelayedAreas");
                    Check(Enumerable.Range(0,view.AreaEffects.ItemWrapper.Count).All(i=>!view.AreaEffects.GetItem<CrownAreaEffectController>(i).IsShown()),"board releases the burst completely at its authored end: "+level);
                    state.Phase=CrownPhase.Ready;state.Events.Clear();state.DelayedAreas.Clear();Call("RenderDelayedAreas");
                    Check(Enumerable.Range(0,view.AreaEffects.ItemWrapper.Count).All(i=>!view.AreaEffects.GetItem<CrownAreaEffectController>(i).IsShown()),"skip/end hides all old burst items: "+level);
                }
                state.Events.Clear();state.CurrentPlayer=0;state.Phase=CrownPhase.Ready;
                var due=area.Copy();state.DelayedAreas.Add(due);state.Armies[0].Info.OwnTurn=due.ReadyOwnTurn;
                caster.Hp=1;
                var enemy=CrownEconomyRules.AddUnit(state,caster.UnitId,1,due.Cell,false,shield:0);enemy.Hp=100;
                CrownDelayedAreaRules.OwnTurnStarted(state);
                Check(state.DelayedAreas.Count==0 && state.Events.Count(e=>e.Kind=="区域爆炸")==1,"expiry consumes its orb and produces one burst event without droplet payload");
                Check(caster.Hp>1 && enemy.Hp<100 && state.Events.Any(e=>e.Kind=="区域伤害") && state.Events.Any(e=>e.Kind=="区域治疗"),
                    "droplet removal preserves area damage and healing through formal combat events");
                int settledEvents=state.Events.Count,enemyHp=enemy.Hp,healedHp=caster.Hp;CrownDelayedAreaRules.OwnTurnStarted(state);
                Check(state.Events.Count==settledEvents && enemy.Hp==enemyHp && caster.Hp==healedHp,"expired burst cannot settle its damage or healing twice");
                contact.Apply();File.WriteAllBytes("AutoDoc/Temp/ChaosBurst/all-sixty-burst-frames.png",contact.EncodeToPNG());
                File.WriteAllText("AutoDoc/Temp/ChaosBurst/verification.txt",string.Join("\n",checks));
                return checks.Count+" checks passed; native loop/injection/burst frames captured";
            }
            finally
            {
                for(int i=controllers.Count-1;i>=0;i--)controllers[i].Destroy();
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                if(image!=null)UnityEngine.Object.DestroyImmediate(image);if(contact!=null)UnityEngine.Object.DestroyImmediate(contact);
                battle.Terrain?.Dispose();CrownPresentation.ClearAllSnapshots(battle);battle.Animations.Clear();CrownResourceRules.Release(state);state.AttackPreviewCache?.CollectToPool();
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
                SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
