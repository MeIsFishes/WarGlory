using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class TaskContextCrownAnimationEvent : TaskContextFrameAnimationEvent
    {
        public CrownUnitState Actor,Interaction;
        public CrownAnimationPresentationStyle PresentationStyle;
        public bool HasMotion,HasEcho,HasOverlay;
        public int FirstCandidateFrame,LastCandidateFrame;
        public int PreviousCandidateFrame=-1;
        public float AttackHoldSeconds,ReactionDuration;
        public CrownBattleEvent? CombatEvent;
        public CrownProjectileStyle ProjectileStyle;
        public CrownShaderPresentation ShaderPresentation;
        public bool HasProjectileStyle;
        public Vector2 ProjectileStart,ProjectileEnd;
        // Null for an explicit world origin (e.g. the previous link of a chain).
        internal CrownUnitPoses ProjectileModel;
        internal bool ProjectileFacingLeft;
        public bool HasProjectileEndpoints;
        public new enum EField { Actor,Interaction,Animation,CombatEvent,ProjectileStart,ProjectileEnd,HasProjectileEndpoints,Frame,AudioOutput,FirstCandidateFrame,LastCandidateFrame,PreviousCandidateFrame,AttackHoldSeconds,ReactionDuration }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields()
        {
            RegisterObject(EField.Actor,Actor);RegisterObject(EField.Interaction,Interaction);
            RegisterObject(EField.Animation,Animation);RegisterObject(EField.CombatEvent,CombatEvent);
            RegisterObject(EField.ProjectileStart,ProjectileStart);RegisterObject(EField.ProjectileEnd,ProjectileEnd);
            RegisterObject(EField.HasProjectileEndpoints,HasProjectileEndpoints);
            RegisterInt(EField.Frame,Frame);RegisterObject(EField.AudioOutput,AudioOutput);
            RegisterInt(EField.FirstCandidateFrame,FirstCandidateFrame);RegisterInt(EField.LastCandidateFrame,LastCandidateFrame);
            RegisterInt(EField.PreviousCandidateFrame,PreviousCandidateFrame);
            RegisterFloat(EField.AttackHoldSeconds,AttackHoldSeconds);RegisterFloat(EField.ReactionDuration,ReactionDuration);
        }
        protected override void OnContextCollect()
        {
            base.OnContextCollect();Actor=Interaction=null;CombatEvent=null;ProjectileStyle=default;ShaderPresentation=null;
            ProjectileModel=null;ProjectileFacingLeft=false;HasProjectileStyle=HasProjectileEndpoints=false;ProjectileStart=ProjectileEnd=default;
            PresentationStyle=default;HasMotion=HasEcho=HasOverlay=false;FirstCandidateFrame=LastCandidateFrame=0;PreviousCandidateFrame=-1;AttackHoldSeconds=ReactionDuration=0;
        }
    }


    public enum ECrownTagMatch { Any,All }
    [TaskComment("只读指定单位的标签；空单位或空标签条件失败")]
    public sealed class TaskConditionCrownUnitTags : TaskConditionBase
    {
        public CrownUnitState Unit;
        public ECrownUnitTag Tags;
        public ECrownTagMatch Match;
        public enum EField { Unit,Tags,Match }
        protected override void RegisterFields()
        {
            RegisterField(EField.Unit,Unit,(f,c)=>Unit=ReadValue<CrownUnitState>(f,c));
            RegisterField(EField.Tags,Tags,(f,c)=>Tags=ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.Match,Match,(f,c)=>Match=ReadEnum<ECrownTagMatch>(f,c));
        }
        protected override EConditionState OnConditionUpdate(float deltaTime)
        {
            if(Unit==null || Tags==ECrownUnitTag.None)return EConditionState.Failed;
            if(!Enum.IsDefined(typeof(ECrownTagMatch),Match))throw new InvalidOperationException("Invalid tag match mode");
            var found=CrownBoardRules.UnitData(Unit).Tags&Tags;
            return (Match==ECrownTagMatch.All?found==Tags:found!=ECrownUnitTag.None)?EConditionState.Succeeded:EConditionState.Failed;
        }
        protected override void OnConditionCollect(){Unit=null;Tags=ECrownUnitTag.None;Match=ECrownTagMatch.Any;}
    }
}
