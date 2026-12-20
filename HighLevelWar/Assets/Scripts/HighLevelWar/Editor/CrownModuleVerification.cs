using System;
using System.Linq;
using System.Threading.Tasks;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighLevelWar.Editor
{
    public static class CrownModuleVerification
    {
        public static async Task<string> Run(Action<CrownUnitView,string,bool> capture=null)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            CrownUnitController drawing=null;
            int checks=0;
            void Check(bool ok,string where)
            {
                if(!ok)throw new InvalidOperationException("Module verification: "+where);
                checks++;
            }
            try
            {
                SceneManager.SetActiveScene(scene);
                var canvas=new GameObject("Module preview",typeof(RectTransform),typeof(Canvas));
                canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                drawing=UiApi.OpenUiController<CrownUnitController>(canvas.transform);
                var view=drawing.GetComponentInChildren<CrownUnitView>(true);
                foreach(bool wolf in new[]{false,true})
                for(int level=1;level<=5;level++)
                {
                    using var frames=new FrameAnimationResourceScope();
                    var battle=ObjectPool<CrownBattleComponent>.Alloc();
                    try
                    {
                        var army=new CrownArmyState{Info={Faction=CrownFaction.Werewolf,Team=0,OwnTurn=1}};
                        if(wolf)army.Progression.GlobalSkills.Add(new CrownFactionSkillState{Id="full-moon",ModelState="Wolf",EndsOwnTurn=3});
                        var map=new CrownMapDefinition{Id="modules",Width=12,Height=12};
                        battle.State=new CrownBattleState{ActiveMap=map,MapId=map.Id,RandomState=71231,
                            Armies=new[]{army,new CrownArmyState{Info={Team=1,OwnTurn=1}}}};
                        var actor=CrownEconomyRules.AddUnit(battle.State,"Werewolf_Blake",0,new CrownCell(2,2),false,
                            startup:new CrownUnitStartupData{HeroLevel=level});
                        var target=CrownEconomyRules.AddUnit(battle.State,"Empire_Morgan",1,new CrownCell(4,2),false);
                        var model=CrownBoardRules.UnitData(actor).VisualId;
                        Check(model=="Werewolf_Blake_"+(wolf?"Wolf":"Human")+level,model);
                        var idle=CrownAnimationRules.Select("Idle",model);
                        await frames.PrepareAsync(idle);
                        drawing.Bind();drawing.Paint(frames.Get(idle).SpriteAt(0),0);drawing.UnitStatus(actor,false);
                        await drawing.PrepareIdleAnimationAsync();
                        drawing.Breathe(0,false,actor);
                        var other=view.Modules.GetItem<CrownUnitModuleController>(0).GetComponentInChildren<CrownUnitModuleView>(true);
                        var owner=wolf?"Werewolf_Blake_Solo"+level:"Werewolf_Blake_H"+level;
                        var pet=wolf?"Werewolf_Blake_Grey":"Werewolf_Blake_Dog";
                        Check(view.Unit.sprite.name==owner+"-idleA" && other.Body.sprite.name==pet+"-idleA",model+" idle");
                        battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
                        var clips=DataApi.GetEnumerator<CrownAnimationData>().Where(c=>c.VisualId==model).Distinct().ToArray();
                        Check(clips.Length==9,model+" clips");
                        foreach(var clip in clips)
                        {
                            await frames.PrepareAsync(clip);
                            var runtime=frames.Get(clip);
                            foreach(bool left in new[]{false,true})
                            {
                                target.Cell=new CrownCell(left?0:4,2);
                                drawing.Animate(Vector2.zero,1,"",0);
                                drawing.Face(left);
                                var center=view.Unit.rectTransform.anchoredPosition;
                                if(clip==idle)capture?.Invoke(view,clip.Id,left);
                                if(clip.Kind!=CrownAnimationKind.Action)
                                {
                                    for(int i=0;i<runtime.FrameCount;i++)
                                    {
                                        var frame=runtime.Sequence.Frames[i];
                                        string otherSuffix=frame.SpriteKey.Substring(model.Length);
                                        if(clip.Kind==CrownAnimationKind.Move)
                                        {
                                            drawing.PoseMovement(runtime.SpriteAt(i),frame,left,clip,(i+.5f)*clip.Duration/runtime.FrameCount);
                                            otherSuffix=clip.Frames[(i+2)%runtime.FrameCount].SpriteKey.Substring(model.Length);
                                            Check(other.Body.rectTransform.anchoredPosition==view.Unit.rectTransform.anchoredPosition &&
                                                otherSuffix!=frame.SpriteKey.Substring(model.Length),frame.SpriteKey+" independent gait");
                                        }
                                        else drawing.Pose(runtime.SpriteAt(i),frame,left);
                                        if(clip!=idle)capture?.Invoke(view,frame.SpriteKey,left);
                                        string suffix=frame.SpriteKey.Substring(model.Length);
                                        if(clip==idle)continue;
                                        Check(view.Unit.sprite.name==owner+suffix && other.Body.sprite.name==pet+otherSuffix &&
                                            other.Body.rectTransform.localScale==view.Unit.rectTransform.localScale,frame.SpriteKey);
                                    }
                                    continue;
                                }
                                bool bite=clip.GroupId.EndsWith("_Bite",StringComparison.Ordinal);
                                string attack=bite?(wolf?"Blake_Fang":"Blake_Hound"):
                                    clip.GroupId.EndsWith("_Melee",StringComparison.Ordinal)?"Blake_Opening":wolf?"Blake_GreatBow":"Blake_Bow";
                                var hit=new CrownBattleEvent{Kind=CrownEventKind.Attack,Actor=actor.Id,Target=target.Id,
                                    ActorModelId=model,ActorModuleId=bite?"Companion":"Hunter",AttackId=attack,Cell=target.Cell,
                                    StrikeCount=1,StrikeIndex=1,HitPresentation=bite?CrownHitPresentationOptions.Pounce:0};
                                var style=CrownPresentation.Style(battle,clip,hit,actor,target);
                                var sample=new CrownActionPoseSample{Event=hit,Clip=clip,Seconds=.16f,Style=style};
                                void Draw()=>drawing.PresentAction(runtime.SpriteAt(0),runtime.Sequence.Frames[0],left,sample,actor,target);
                                Draw();
                                string label=clip.Id+" mirror="+left;
                                Check(view.Unit.sprite.name.StartsWith(bite?pet:owner) &&
                                    (bite?other.Body.sprite.name==owner+"-command":other.Body.sprite.name.StartsWith(pet+"-idle")),label+" sprites");
                                Check((view.Unit.rectTransform.anchoredPosition.x-center.x)*(left?-1:1)>0 &&
                                    other.Body.rectTransform.anchoredPosition==center && view.UnitFooter.anchoredPosition==Vector2.zero,label+" isolated motion");
                                Check(view.PoseEcho.sprite==view.Unit.sprite,label+" echo");
                                if(!bite)
                                {
                                    sample.Seconds=style.Motion.Duration*.5f;
                                    Draw();
                                }
                                capture?.Invoke(view,clip.Id,left);
                                var resting=other.Body.sprite;
                                // A single large step may cross both idle frames and return to the original sprite.
                                for(int step=0;step<13 && other.Body.sprite==resting;step++)
                                    drawing.Breathe(.25f,true,actor);
                                Check((bite?other.Body.sprite==resting:other.Body.sprite!=resting) &&
                                    other.Body.rectTransform.anchoredPosition==center,label+" command hold or idle clock");
                                Check(other.Body.Renderer.enabled && other.Body.Renderer.gameObject.activeInHierarchy &&
                                    Vector3.Distance(view.UnitLayer.InverseTransformPoint(other.Body.transform.position),center)<.001f,
                                    label+" world position");
                                sample.Seconds=2;Draw();
                                Check(view.Unit.rectTransform.anchoredPosition==center,label+" return");
                                if(bite)
                                {
                                    sample.Event.HitPresentation=0;
                                    sample.Event.Kind=CrownEventKind.Counter;
                                    sample.Seconds=style.Motion.Duration*.5f;
                                    Draw();
                                    Check((view.Unit.rectTransform.anchoredPosition.x-center.x)*(left?-1:1)>0 &&
                                        other.Body.rectTransform.anchoredPosition==center && other.Body.sprite.name==owner+"-command",label+" counter command");
                                    sample.Event.Kind=CrownEventKind.Attack;
                                    Draw();
                                    Check(other.Body.sprite.name==owner+"-command" && other.Body.rectTransform.anchoredPosition==center,
                                        label+" normal bite command");
                                    drawing.Breathe(0,false,actor);
                                    Check(view.Unit.rectTransform.anchoredPosition==center && !view.PoseEcho.enabled &&
                                        view.Unit.sprite.name.StartsWith(owner+"-idle"),label+" interrupted action");
                                }
                                sample.Event.ActorModuleId=null;Draw();
                                Check(view.Unit.sprite==runtime.SpriteAt(0) && !other.Body.enabled,label+" legacy");
                            }
                        }
                        drawing.UnitStatus(target,false);
                        Check(view.Modules.VisibleCount==0,model+" unbind");
                    }
                    finally{battle.VisualUnits.Clear();battle.CollectToPool();}
                }
                return checks+" module checks passed";
            }
            finally
            {
                if(drawing!=null){drawing.Close();drawing.Destroy();}
                SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
