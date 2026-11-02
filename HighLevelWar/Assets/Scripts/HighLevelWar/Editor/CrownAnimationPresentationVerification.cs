using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownAnimationPresentationVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool passed,string label)
            {
                if(!passed)throw new InvalidOperationException(label);
                checks.Add(label);
            }
            bool Near(float a,float b)=>Mathf.Abs(a-b)<.0001f;
            var e=new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,HpLoss=2,HpAfter=8,AttackId="Shared_Dagger_MeleeAttack"};
            var actor=new CrownUnitState{Id=1,UnitId="Empire_Archer",Hp=10,Cell=new CrownCell(0,0)};
            var target=new CrownUnitState{Id=2,UnitId="Empire_LongbowGuard",Hp=10,Cell=new CrownCell(2,0)};
            var clips=AssetDatabase.FindAssets("t:CrownAnimationData",new[]{"Assets/Resources/Crown/Data/Animations"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            int actionCount=0,hitCount=0,skillCount=0;
            foreach(var clip in clips)
            {
                clip.Validate();
                if(clip.Kind!=CrownAnimationKind.Action && clip.Kind!=CrownAnimationKind.Hit && string.IsNullOrEmpty(clip.PresentationTaskKey))continue;
                var style=CrownAnimationPresentationStyles.Resolve(clip,e,actor,target,true,true);
                if(style.Overlay.Animation!=null)
                {
                    Check(clip.Frames.Length==1 && style.Duration>=style.Overlay.Duration,clip.Id+" independent effect preserves a single actor pose and full effect duration");
                    continue;
                }
                Check(style.Echo.Enabled && style.Motion.Enabled==(clip.Kind!=CrownAnimationKind.SkillAction),clip.Id+" configured effects");
                if(clip.Kind==CrownAnimationKind.Action)
                {
                    actionCount++;
                    style=CrownAnimationPresentationStyles.Resolve(clip,e,actor,target,true,false);
                    Check(!style.Motion.Enabled && style.Echo.Enabled,clip.Id+" ranged stays in place");
                }
                if(clip.Kind==CrownAnimationKind.Hit)
                {
                    hitCount++;
                    var fatal=e;fatal.HpAfter=0;
                    style=CrownAnimationPresentationStyles.Resolve(clip,fatal,target,actor,true,false);
                    Check(style.Motion.Enabled && !style.Echo.Enabled,clip.Id+" fatal echo controlled by Task condition");
                    style=CrownAnimationPresentationStyles.Resolve(clip,e,target,actor,false,false);
                    Check(!style.Motion.Enabled && style.Echo.Enabled,clip.Id+" noncontact hit follows its configured push gate");
                }
                if(clip.Kind==CrownAnimationKind.SkillAction)skillCount++;
            }
            Check(actionCount>0 && hitCount>0 && skillCount==clips.Count(c=>c.Kind==CrownAnimationKind.SkillAction && !string.IsNullOrEmpty(c.PresentationTaskKey) && c.PresentationTaskKey!="CrownAnimationOverlayPresentation"),"all configured action/hit/skill pose styles covered");
            var source=clips.First(c=>c.Id=="Empire_Archer_MeleeAttack_Light");
            var sample=UnityEngine.Object.Instantiate(source);
            var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1}};
            battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
            battle.State.Events.Add(e);
            try
            {
                sample.PresentationTaskParameters=source.PresentationTaskParameters
                    .Replace("Motion.ToDistance,float,0.4","Motion.ToDistance,float,0.9")
                    .Replace("Motion.Delay,float,0","Motion.Delay,float,0.25")
                    .Replace("Motion.Duration,float,1.2","Motion.Duration,float,2")
                    .Replace("Echo.FromScale,float,1;","Echo.FromScale,float,1.8;")
                    .Replace("Echo.ToScale,float,1.2;","Echo.ToScale,float,0.7;")
                    .Replace("Echo.Delay,float,0","Echo.Delay,float,0.5")
                    .Replace("Echo.Duration,float,0.6","Echo.Duration,float,3");
                var custom=CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true);
                Check(Near(custom.Duration,3.5f),"configured delay and duration form full presentation tail");
                Check(custom.Motion.At(.1f,false,actor,target)==Vector2.zero,"motion respects delay");
                Check(Near(custom.Motion.At(2.25f,false,actor,target).x,.9f),"configured motion distance applied");
                Check(custom.Motion.Direction==ECrownAnimationDirection.TowardInteraction,"melee motion uses interaction direction");
                Check(Near(custom.Motion.At(2.25f,true,actor,target).x,.9f),"facing does not override target direction");
                var targetCell=target.Cell;
                foreach(var cell in new[]{new CrownCell(0,-2),new CrownCell(0,2),new CrownCell(-2,0),new CrownCell(2,0),
                    new CrownCell(-2,-2),new CrownCell(2,-2),new CrownCell(-2,2),new CrownCell(2,2)})
                {
                    target.Cell=cell;
                    var expected=new Vector2(cell.X,-cell.Y).normalized*.9f;
                    Check(Vector2.Distance(custom.Motion.At(2.25f,false,actor,target),expected)<.0001f &&
                        Vector2.Distance(custom.Motion.At(2.25f,true,actor,target),expected)<.0001f,
                        "melee motion follows target at "+cell.X+","+cell.Y+" for either facing");
                }
                target.Cell=targetCell;
                var motion=custom.Motion;motion.HoldEnd=false;
                Check(motion.At(2.26f,false,actor,target)==Vector2.zero,"HoldEnd false restores base position");
                motion.Direction=ECrownAnimationDirection.AwayFromInteraction;motion.HoldEnd=true;
                Check(motion.At(2.25f,false,actor,target).x<0,"push points away from interaction");
                motion.Direction=ECrownAnimationDirection.TowardInteraction;
                Check(motion.At(2.25f,false,actor,target).x>0,"forward can point toward interaction");
                Check(motion.At(2.25f,false,actor,actor)==Vector2.zero,"self interaction has defined zero displacement");
                Check(!custom.Echo.Sample(.49f,out _,out _),"echo respects delay");
                Check(custom.Echo.Sample(.5f,out float scale,out float alpha) && Near(scale,1.8f) && Near(alpha,1),"inward echo starts at authored scale and opacity");
                Check(custom.Echo.Sample(2,out scale,out alpha) && scale<1.8f && scale>.7f && Near(alpha,.5f),"inward echo samples configured interval");
                Check(!custom.Echo.Sample(3.5f,out _,out _),"expired echo releases its visual");
                Check(Near(CrownPresentation.PoseDuration(battle,sample,e,actor,target),3.5f),"business duration includes configured effect tail");
                battle.Animations.Clear();
                var selected=CrownAnimationRules.Action(battle,e,actor);
                string originalParameters=selected.PresentationTaskParameters;
                try
                {
                    selected.PresentationTaskParameters=sample.PresentationTaskParameters;
                    Check(CrownPresentation.Duration(battle,e)>=3.5f,"ordinary attack business clock includes configured tail");
                }
                finally{selected.PresentationTaskParameters=originalParameters;battle.Animations.Clear();}
                VerifyController(custom,source,actor,target,Check);
                var outward=custom.Echo;outward.FromScale=.5f;outward.ToScale=2;outward.FromAlpha=.2f;outward.ToAlpha=.9f;
                Check(outward.Sample(2,out scale,out alpha) && scale>.5f && scale<2 && alpha>.2f && alpha<.9f,"outward and fade-in are independently configurable");
                outward.Ease=ECrownAnimationEase.Linear;outward.AlphaEase=ECrownAnimationEase.InCubic;
                Check(outward.Sample(2,out scale,out alpha) && Near(scale,1.25f) && alpha<.3f,"scale and opacity easing are independent");
                sample.PresentationTaskParameters=sample.PresentationTaskParameters
                    .Replace("Motion.Enabled,bool,true","Motion.Enabled,bool,false")
                    .Replace("Echo.Enabled,bool,true","Echo.Enabled,bool,false");
                var disabled=CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true);
                Check(!disabled.Motion.Enabled && !disabled.Echo.Enabled && disabled.Duration==0,"disabled nodes do not gain fallback effects");
                sample.PresentationTaskKey=null;sample.PresentationTaskParameters=null;
                Check(CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true).Duration==0,"missing presentation graph means no effects");
                sample.PresentationTaskKey=source.PresentationTaskKey;
                sample.PresentationTaskParameters=source.PresentationTaskParameters.Replace("Echo.Duration,float,0.6","Echo.Duration,float,-1");
                bool rejected=false;
                try{CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true);}catch(Exception){rejected=true;}
                Check(rejected,"invalid configured duration rejected");
                var hit=clips.First(c=>c.Id=="Empire_LongbowGuard_HitReaction_Heavy");
                var light=battle.Animations.Style(battle,hit,e,target,actor,true,false);
                var fatal=e;fatal.HpAfter=0;
                var lethal=battle.Animations.Style(battle,hit,fatal,target,actor,true,false);
                Check(light.Echo.Enabled && !lethal.Echo.Enabled,"same-event fatal cache does not reuse living echo");
                battle.PresentationIndex++;
                Check(!battle.Animations.Style(battle,hit,e,target,actor,false,false).Motion.Enabled,"next event does not retain prior motion");
                var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                context.PresentationStyle=custom;context.HasMotion=context.HasEcho=true;context.CollectToPool();
                context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                Check(!context.HasMotion && !context.HasEcho && context.PresentationStyle.Duration==0,"pooled context clears all submitted effects");
                context.CollectToPool();
                var motionBefore=actor.Cell;
                _=custom.Motion.At(1,false,actor,target);
                Check(actor.Cell.Equals(motionBefore),"presentation never mutates board cells");
            }
            finally
            {
                battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;
                actor.CollectToPool();target.CollectToPool();UnityEngine.Object.DestroyImmediate(sample);
            }
            string path="AutoDoc/Temp/2026-10-29-CrownAttackPresentationTasks-Verification.json";
            File.WriteAllText(path,Newtonsoft.Json.JsonConvert.SerializeObject(new {status="passed",count=checks.Count,actions=actionCount,hits=hitCount,skills=skillCount,checks},Newtonsoft.Json.Formatting.Indented));
            return "PASS "+checks.Count+" checks; "+actionCount+" actions, "+hitCount+" hits, "+skillCount+" skills; "+path;
        }
        private static void VerifyController(CrownAnimationPresentationStyle style,CrownAnimationData clip,
            CrownUnitState actor,CrownUnitState target,Action<bool,string> check)
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                new GameObject("Presentation verification camera",typeof(Camera));
                new GameObject("Presentation verification light",typeof(Light));
                var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                var view=root.GetComponent<CrownUnitView>();var controller=root.AddComponent<CrownUnitController>();
                controller.SetView(view);controller.Bind();controller.UnitStatus(null,false);
                var frame=clip.Frames[0];var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey));
                controller.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find(clip.VisualId));
                controller.Paint(sprite,0);controller.Animate(Vector2.zero,1,"",0);controller.Pose(sprite,frame,false);
                var basePosition=view.Unit.rectTransform.anchoredPosition;
                controller.Present(style,2,actor,target);
                style.Echo.Sample(2,out float scale,out float alpha);
                check(view.PoseEcho.enabled && Mathf.Abs(view.PoseEcho.rectTransform.localScale.x-view.Unit.rectTransform.localScale.x*scale)<.0001f,"production controller applies configured echo scale");
                check(Mathf.Abs(view.PoseEcho.color.a-view.Unit.color.a*alpha)<.0001f,"production controller applies configured echo opacity");
                check(Vector2.Distance(view.Unit.rectTransform.anchoredPosition-basePosition,style.Motion.At(2,false,actor,target)*48)<.0001f,"production controller applies configured displacement");
                check(view.HitFlash.rectTransform.anchoredPosition==view.Unit.rectTransform.anchoredPosition,"hit flash follows configured displacement");
                controller.Present(default,2,actor,target);
                check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null && view.Unit.rectTransform.anchoredPosition==basePosition,"disabled style clears production visual and motion");
                controller.Present(style,2,actor,target);controller.Animate(Vector2.zero,1,"",0);controller.ClearPoseEcho();
                check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null,"event reset clears production echo reference");
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
