using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownMovementPresentationEvent { Started,Ended }

    public static class CrownMovementPresentation
    {
        private static long nextOperation;
        public static long Begin(CrownUnitState unit)
        {
            long operation=checked(++nextOperation);
            unit.MovementPresentationOperation=operation;
            CrownSkillRules.EnsurePassives(unit);
            foreach(var mounted in unit.PassiveSkills)mounted.MovementEvents.Dispatch(CrownMovementPresentationEvent.Started);
            return operation;
        }
        public static void End(CrownUnitState unit,long operation)
        {
            if(unit==null || operation==0 || unit.MovementPresentationOperation!=operation)return;
            unit.MovementPresentationOperation=0;
            foreach(var mounted in unit.PassiveSkills)mounted.MovementEvents.Dispatch(CrownMovementPresentationEvent.Ended);
        }
        public static bool UsesMovementModel(CrownUnitState unit)
        {
            if(unit==null || unit.MovementPresentationOperation==0)return false;
            foreach(var mounted in unit.PassiveSkills)
                if(mounted.MovementModelOperation==unit.MovementPresentationOperation)return true;
            return false;
        }
    }

    [TaskComment("监听自身移动表现起止，在该次移动启用正式模型表的移动外观；卸载或结束恢复当前人物")]
    public sealed class TaskCrownMovementModel : TaskBase,IMessageListener<CrownMovementPresentationEvent>
    {
        public bool Enabled=true;
        private TaskContextCrownPassive bound;
        public enum EField { Enabled }
        protected override void RegisterFields()=>RegisterField(EField.Enabled,Enabled,(f,c)=>Enabled=ReadBool(f,c));
        protected override void OnEnter()
        {
            bound=TaskContext as TaskContextCrownPassive??throw new InvalidOperationException("Movement model requires a passive context");
            if(bound.Describe)return;
            bound.MovementEvents.AddListener(CrownMovementPresentationEvent.Started,this);
            bound.MovementEvents.AddListener(CrownMovementPresentationEvent.Ended,this);
            Synchronize();
        }
        private void Synchronize()=>bound.MovementModelOperation=Enabled && bound.Unit?.Hp>0?bound.Unit.MovementPresentationOperation:0;
        public void OnRespond(CrownMovementPresentationEvent key,MessageData data)=>Synchronize();
        protected override ETaskRunState OnUpdate(float deltaTime)=>ETaskRunState.Running;
        private void Unbind()
        {
            if(bound==null)return;
            if(!bound.Describe)
            {
                bound.MovementEvents.RemoveListener(CrownMovementPresentationEvent.Started,this);
                bound.MovementEvents.RemoveListener(CrownMovementPresentationEvent.Ended,this);
            }
            bound.MovementModelOperation=0;bound=null;
        }
        protected override void OnExit()=>Unbind();
        protected override void OnTaskCollect(){Unbind();Enabled=true;}
    }
}
