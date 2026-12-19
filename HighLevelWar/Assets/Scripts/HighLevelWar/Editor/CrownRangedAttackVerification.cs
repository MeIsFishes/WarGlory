using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownRangedAttackVerification
    {
        private sealed class SoundOutput : IFrameAnimationAudioOptionsOutput
        {
            public int Count;
            public string Key;
            public float Volume;
            public void PlayAnimationAudio(string key,float volume){Count++;Key=key;Volume=volume;}
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options){PlayAnimationAudio(key,options.Volume);return default;}
            public void StopAnimationAudio(AudioHandle handle){}
        }
        public static string Run()=>Run(pistolOnly:false);
        public static string RunPistol()=>Run(pistolOnly:true);
        private static string Run(bool pistolOnly)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            if(!pistolOnly)
            {
                var karl=DataApi.GetData<CrownAttackCsvData>("Empire_Karl_PrimaryAttack");
                Check(karl.DamageMin==8 && karl.DamageMax==15 && karl.Strikes==2,"Karl primary damage is 8 to 15 and keeps double strike");
                var windmill=DataApi.GetData<CrownAttackCsvData>("Empire_Karl_Windmill");
                Check(windmill.DamageMin==8 && windmill.DamageMax==15 && windmill.Strikes==1 &&
                    windmill.SkillOnly && windmill.Scatter && string.IsNullOrEmpty(windmill.DamageSourceAttackId),
                    "Karl windmill uses its own single-strike scatter profile");
            }
            var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1}};
            var target=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=10,Cell=new CrownCell(2,0)};
            var actor=new CrownUnitState{Id=1,UnitId="Republic_PistolCavalry",Hp=35,Cell=new CrownCell(0,0)};
            battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
            var e=new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,AttackId="Republic_PistolCavalry_PrimaryAttack",HpAfter=8,HpLoss=2};
            var pistol=CrownAnimationRules.Action(battle,e,actor);
            Check(string.IsNullOrEmpty(pistol.ActionSettings.ProjectileKey),"pistol exercises the hitscan path without a projectile image");
            var style=CrownPresentation.Style(battle,pistol,e,actor,target);
            Check(!style.Motion.Enabled && style.Motion.At(.2f,false,actor,target)==Vector2.zero,"pistol stays at its origin");
            Check(style.Echo.Sample(.2f,out float scale,out float alpha) && scale>1 && alpha>0,"pistol keeps expanding echo at its origin");
            var muzzle=style.Overlay;
            Check(muzzle.UseFrameOrigin && muzzle.OriginOffset.x>0 && muzzle.OriginOffset.y>0 &&
                muzzle.Shader?.Material.shader.name=="Crown/Effects/CannonSurface","pistol submits a Shader overlay at its pose muzzle");
            Check(Mathf.Abs(muzzle.Duration-1.5f)<.001f && muzzle.Sample(0,out float ignition) && ignition==0 &&
                muzzle.Sample(1.4f,out float smoke) && smoke>0 && !muzzle.Sample(1.51f,out _),
                "pistol muzzle overlay plays from release to about 1.5 seconds");
            Check(CrownPresentation.PoseDuration(battle,pistol,e,actor,target)>=muzzle.Duration,
                "pistol presentation holds through the muzzle overlay");
            Check(!style.Echo.Sample(.70f,out _,out _) && muzzle.Sample(1.4f,out _),
                "pistol smoke continues after the pose echo has ended");
            var overlayArgs="Overlay.AnimationKey,string,"+muzzle.Animation.Id+";Overlay.Delay,float,0;Overlay.PlaybackRate,float,1;Overlay.Opacity,float,1";
            Check(TaskBlackboardInjection.TryParse(overlayArgs+";EffectOffsetX,float,4;EffectOffsetY,float,-2",out var inputs,out _),
                "effect offsets parse as a generic Task input");
            var shifted=CrownAnimationPresentationStyles.Resolve(pistol,e,actor,target,false,false,
                "CrownAnimationOverlayPresentation",inputs,overlayOnly:true,overlayFrame:style.Frame).Overlay;
            Check(shifted.OriginOffset==muzzle.OriginOffset+new Vector2(4,-2),"Task adds the delta once to the selected frame");
            var layout=new CrownUnitPoses{FacingCenterX=3};
            var launch=CrownProjectileStyles.Resolve("Projectile_Shotgun_Fan",pistol,e,actor,target,Vector2.zero,Vector2.right,layout,true,style.Frame,inputs);
            Check(launch.Start*48==new Vector2(6-shifted.OriginOffset.x,shifted.OriginOffset.y),"projectile and overlay share one mirrored origin");
            var chain=CrownProjectileStyles.Resolve("Projectile_Shotgun_Fan",pistol,e,actor,target,Vector2.up,Vector2.right,effectParameters:inputs);
            Check(chain.Start==Vector2.up,"world origins bypass unit offsets");
            Check(TaskBlackboardInjection.TryParse(overlayArgs,out var plain,out _) &&
                CrownAnimationPresentationStyles.Resolve(pistol,e,actor,target,false,false,"CrownAnimationOverlayPresentation",plain,
                    overlayOnly:true,overlayFrame:style.Frame).Overlay.OriginOffset==muzzle.OriginOffset,"pooled nodes reset both offsets");
            var properties=new MaterialPropertyBlock();
            muzzle.Shader.Apply(properties);
            Check(properties.GetFloat("_Mode")==2,"pistol uses the flash and smoke Shader mode");
            var output=new SoundOutput();
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                context.Animation=pistol;context.Actor=actor;context.Interaction=target;context.CombatEvent=e;context.AudioOutput=output;
                foreach(var cue in pistol.Sequence.Events.Where(c=>c.Frame==0))
                    Check(FrameAnimationEventInvoker.Invoke(cue,context)==ETaskRunState.Succeeded,"pistol release sound Task completes synchronously");
                Check(output.Count==1 && output.Key=="Crown_PistolShot_Single" && output.Volume>0,"pistol release submits exactly one configured pistol sound");
            }
            finally{context.CollectToPool();}
            var audio=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Crown/Audio/Crown_PistolShot_Single.wav");
            Check(audio!=null && audio.samples>0 && ResourceApi.GetAllFile("Crown_PistolShot_Single")?.Count==1,"pistol sound exists with a unique resource key");
            e.AttackId="Republic_PistolCavalry_Sabre";battle.Animations.Clear();
            var sabre=CrownAnimationRules.Action(battle,e,actor);
            var sabreStyle=CrownPresentation.Style(battle,sabre,e,actor,target);
            Check(sabreStyle.Motion.Enabled && sabreStyle.Overlay.Shader==null,
                "pistol cavalry sabre retains melee movement without the muzzle Shader");
            if(pistolOnly)
            {
                battle.Animations.Clear();
                return string.Join("\n",checks);
            }
            int count=0;
            foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
            {
                actor=new CrownUnitState{Id=1,UnitId=unit.Id,Hp=unit.Hp,Cell=new CrownCell(0,0)};
                battle.VisualUnits[0]=actor;
                foreach(string id in unit.AttackIds)
                {
                    var attack=DataApi.GetData<CrownAttackCsvData>(id);
                    if(attack.IsHealing || (attack.Tags&ECrownAttackTag.Ranged)==0)continue;
                    // Incomplete summons have no attack pose until their construction state changes.
                    var model=CrownUnitModelRules.ForVisual(CrownBoardRules.UnitData(actor).VisualId);
                    if(string.IsNullOrEmpty(model.Group(attack.AnimationGroupId,true)))continue;
                    e.AttackId=id;battle.Animations.Clear();
                    var clip=CrownAnimationRules.Action(battle,e,actor);
                    if(clip.PresentationTaskKey!="CrownAnimationActionPresentation")continue;
                    var ranged=CrownPresentation.Style(battle,clip,e,actor,target);
                    var motion=ranged.Motion;
                    if(clip.PresentationInjection.GetDouble("Recoil.Enabled")==1)
                    {
                        float middle=motion.Delay+motion.Duration*.5f;
                        Check(motion.Enabled && motion.Direction==ECrownAnimationDirection.OppositeFacing &&
                            motion.FromDistance>=0 && motion.ToDistance>motion.FromDistance &&
                            motion.At(middle,false,actor,target).x<0 && motion.At(middle,true,actor,target).x>0,
                            id+" configured recoil moves backward in both facings");
                    }
                    else Check(!motion.Enabled,id+" common ranged attack stays at origin");
                    count++;
                }
            }
            Check(count>1,"all unit ranged modes using the common attack Task were covered");
            battle.Animations.Clear();
            Directory.CreateDirectory("AutoDoc/Temp/AttackPresentation");
            File.WriteAllLines("AutoDoc/Temp/AttackPresentation/checks.txt",checks);
            return string.Join("\n",checks);
        }
    }
}
