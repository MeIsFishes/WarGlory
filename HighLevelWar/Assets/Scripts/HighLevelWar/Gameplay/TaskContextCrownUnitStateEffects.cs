using System;
using BbxCommon;

namespace HighLevelWar
{
    [TaskComment("为单位应用、移除或延时切换具名属性和状态来源")]
    public sealed class TaskOnceCrownSkillUnitSource : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownSkill)TaskContext;
            var unit=context.Unit;
            string id=CrownTaskInputs.Text(context,"SourceId");
            if(id.Length==0)throw new ArgumentException("A unit source requires an id.");
            bool remove=context.GetBlackBoardLongValue("Remove")!=0;
            int delay=checked((int)context.GetBlackBoardLongValue("DelayOwnTurns"));
            if(delay<0)throw new ArgumentOutOfRangeException(nameof(delay));
            CrownAttributeSource source=null;
            if(!remove)
            {
                source=CrownTaskInputs.Source(context,id,context.Skill.DisplayName);
                source.Id=id;
            }
            if(delay>0 && unit.Buffs.Exists(buff=>buff.Kind==CrownBuffKind.PendingAttributeSource))
                return EOnceState.Failed;
            CrownSkillUtility.RequestAnimation(context);
            if(delay>0)
            {
                CrownBuffRules.StoreStatus(unit,new CrownUnitBuff{Kind=CrownBuffKind.PendingAttributeSource,SourceId=id,DisplayName=context.Skill.DisplayName,
                    StartsOnOwnTurn=checked(CrownBuffRules.OwnTurn(context.State,unit.Owner)+delay),ScheduledSource=source});
            }
            else if(remove)CrownAttributeRules.RemoveTemporary(unit,id);
            else CrownAttributeRules.SetTemporary(unit,source);
            context.Resolved=true;
            return EOnceState.Succeeded;
        }
    }

    [TaskComment("按配置的单位和目标模型配对，将对应武装投影给目标单位")]
    public sealed class TaskOnceCrownSkillWeaponLoadout : TaskOnceBase
    {
        public string AfterOverlay;
        public enum EField { AfterOverlay }
        protected override void RegisterFields()
        {
            RegisterField(EField.AfterOverlay,AfterOverlay,(f,c)=>AfterOverlay=ReadString(f,c));
        }
        protected override void OnTaskCollect(){AfterOverlay=null;}
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownSkill)TaskContext;
            var target=context.Target;
            if(target==null || target.Hp<=0)return EOnceState.Failed;
            foreach(string entry in CrownTaskInputs.Text(context,"Models").Split('|',StringSplitOptions.RemoveEmptyEntries))
            {
                var tokens=entry.Split('=');
                if(tokens.Length!=2)throw new ArgumentException("Invalid weapon model mapping: "+entry);
                if(tokens[0]!=target.UnitId)continue;
                var model=CrownUnitModelRules.ForVisual(tokens[1]);
                if(model.UnitId!=target.UnitId || model.AttackIdsOverride==null)throw new ArgumentException("Missing weapon loadout: "+entry);
                var source=new CrownAttributeSource{Id="weapon:"+context.Skill.Id,Description=context.Skill.DisplayName,
                    AttackIdsOverride=model.AttackIdsOverride};
                int duration=checked((int)context.GetBlackBoardLongValue("DurationOwnTurns"));
                if(duration>0)
                {
                    duration+=CrownTechnologyRules.Capability(context.State,context.Unit.Owner,CrownBoardRules.UnitData(context.Unit),"LoadoutDuration")?.EffectTurns??0;
                    int expiry=checked(CrownBuffRules.OwnTurn(context.State,context.Unit.Owner)+duration);
                    CrownBuffRules.SetTimedAttributes(target,source,context.Unit.Owner,expiry,true,sourceActorId:context.Unit.Id,
                        iconKey:context.Skill.IconKey);
                }
                else CrownAttributeRules.SetTemporary(target,source);
                var snapshot=CrownSummonEventSnapshot.Capture(target);
                bool separate=!string.IsNullOrEmpty(AfterOverlay);
                CrownSkillUtility.RequestAnimation(context,target,impactSnapshot:separate?null:snapshot);
                if(separate)
                    CrownBattleLog.Add(context.State,new CrownBattleEvent{Kind=CrownPresentation.UnitOverlayEventKind,
                        Actor=target.Id,Target=target.Id,Cell=target.Cell,Player=target.Owner,SubjectId=AfterOverlay,
                        Spawn=snapshot});
                context.Resolved=true;
                return EOnceState.Succeeded;
            }
            return EOnceState.Failed;
        }
    }
}
