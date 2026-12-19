using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownAttackDeath
    {
        public int ActorId, ActorOwner, TargetId, TargetOwner;
        public ECrownUnitTag Tags;
        public CrownCell ActorCell,TargetCell;
        public int TargetMaxHp;
        public bool DirectAttack;
        public string AttackId;

        internal bool IsEnemyKillBy(CrownBattleState state,CrownUnitState unit)
            =>ActorId==unit.Id && ActorOwner==unit.Owner && TargetOwner>=0 &&
              CrownTeamRules.IsEnemy(state,unit.Owner,TargetOwner);
    }

    public sealed class TaskContextCrownAttack : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownUnitState Attacker, Target;
        internal CrownCell Center;
        internal bool Scatter, Counter, Skill, ForcedContact, HitStatusRolled;
        internal bool? FacingBeforeAttack;
        internal bool DirectionalAttack,PreserveTargetFacing;
        internal IReadOnlyList<CrownSkillPoseStep> PoseSteps;
        internal CrownActionPose Pose;
        internal float PoseTime;
        internal double DamageScale=1;
        internal string AttackId;
        internal CrownAttackProfile? Weapon;
        internal CrownHitType HitType=CrownHitType.Inherit;
        internal IReadOnlyList<CrownCell> SelectedCells;
        internal readonly List<CrownAttackDeath> Deaths = new();
        internal readonly HashSet<int> ReceivedAttackTargets = new();
        internal readonly HashSet<CrownBuildingDefinition> InterceptingFortifications=new();
        public enum EField { }
        public override Type GetFieldEnumType() => typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()
        {
            State = null; Attacker = Target = null; Center = default;
            FacingBeforeAttack=null;DirectionalAttack=PreserveTargetFacing=false;
            Scatter = Counter = Skill = ForcedContact = HitStatusRolled = false;PoseSteps=null;Pose=default;PoseTime=0;DamageScale=1; Deaths.Clear();
            AttackId=null;Weapon=null;HitType=CrownHitType.Inherit;SelectedCells=null;ReceivedAttackTargets.Clear();
            InterceptingFortifications.Clear();
        }
    }

    [TaskComment("验证并结算一个主动、反击或散射攻击组，组前后各派发一次Buff事件")]
    public sealed class TaskOnceCrownAttack : TaskOnceBase
    {
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { HitType }
        protected override void RegisterFields()=>RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAttack)TaskContext;
            if(hitType!=CrownHitType.Inherit)context.HitType=hitType;
            return CrownCombatRules.ExecuteGroup(context)?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect()=>hitType=CrownHitType.Inherit;
    }
}
