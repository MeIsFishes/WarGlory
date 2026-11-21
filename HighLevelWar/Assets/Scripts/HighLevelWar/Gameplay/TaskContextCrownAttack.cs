using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public struct CrownAttackDeath
    {
        public int ActorId, ActorOwner, TargetId, TargetOwner;
        public ECrownUnitTag Tags;
    }

    public sealed class TaskContextCrownAttack : TaskContextBase
    {
        internal CrownBattleState State;
        internal CrownUnitState Attacker, Target;
        internal CrownCell Center;
        internal bool Scatter, Counter, Skill;
        internal IReadOnlyList<CrownSkillPoseStep> PoseSteps;
        internal CrownActionPose Pose;
        internal float PoseTime;
        internal double DamageScale=1;
        internal string AttackId;
        internal IReadOnlyList<CrownCell> SelectedCells;
        internal readonly List<CrownAttackDeath> Deaths = new();
        internal readonly HashSet<int> ReceivedAttackTargets = new();
        public enum EField { }
        public override Type GetFieldEnumType() => typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()
        {
            State = null; Attacker = Target = null; Center = default;
            Scatter = Counter = Skill = false;PoseSteps=null;Pose=default;PoseTime=0;DamageScale=1; Deaths.Clear();
            AttackId=null;SelectedCells=null;ReceivedAttackTargets.Clear();
        }
    }

    [TaskComment("验证并结算一个主动、反击或散射攻击组，组前后各派发一次Buff事件")]
    public sealed class TaskOnceCrownAttack : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
            => CrownCombatRules.ExecuteGroup((TaskContextCrownAttack)TaskContext) ? EOnceState.Succeeded : EOnceState.Failed;
    }
}
