using System;

namespace HighLevelWar
{
    [Flags] public enum CrownUnitChangeKind
    {
        Spawned=1, Removed=2, Died=4, Position=8, MovementStarted=16, MovementEnded=32, Ownership=128,
        Stats=256, AttackProfile=512, SkillSet=1024, SkillCooldown=2048
    }
    public readonly struct CrownUnitChange
    {
        public readonly CrownUnitChangeKind Kind;
        public readonly int UnitId;
        public readonly string SkillId;
        public CrownUnitChange(CrownUnitChangeKind kind,CrownUnitState unit=null,int unitId=-1,string skillId=null)
        {Kind=kind;UnitId=unit?.Id??unitId;SkillId=skillId;}
    }
    public static class CrownUnitChanges
    {
        // Runtime control changes commit through this entry so a transient hostile target cannot resume a channel.
        public static void ChangeOwner(CrownBattleState state,CrownUnitState unit,int owner)
        {
            if(state==null || unit==null || !state.Units.Contains(unit) || unit.Hp<=0 || owner< -1 || owner>=state.Armies.Length ||
                owner>=0 && !CrownTeamRules.IsParticipant(state,owner))throw new ArgumentException("Invalid runtime unit ownership change");
            if(unit.Owner==owner)return;
            using var resources=CrownResourceRules.Batch(state);
            CrownBuffRules.Dispatch(state,CrownCombatEventKind.ArmyLeft,unit);
            if(unit.Channel!=null)CrownChannelRules.Cancel(state,unit,"control-changed");
            if(unit.HeroLevel>0 && unit.HeroRecruiter==0)unit.HeroRecruiter=unit.Owner+1;
            CrownFormationRules.Clear(unit);
            int previousOwner=unit.Owner;
            unit.Owner=owner;unit.SpRecoveryBlockedOwnTurn=owner>=0?state.Armies[owner].Info.OwnTurn:0;
            CrownBuffRules.RebaseFrozen(state,unit,previousOwner);
            unit.Strategy.Clear();CrownAttributeRules.Bind(state,unit);
            CrownBuffRules.Dispatch(state,CrownCombatEventKind.ArmyJoined,unit);
            CrownChannelRules.Validate(state);
            Notify(state,CrownUnitChangeKind.Ownership,unit);CrownResourceRules.Changed(state);
        }
        // Detailed observers subscribe during a live policy episode. Preview copies have no observer.
        internal static void Detail(CrownUnitState unit,CrownUnitChangeKind kind=CrownUnitChangeKind.Stats,string skillId=null)
        {
            var state=unit?.ResourceState;
            if(state?.ObserveUnitDetails==true)Notify(state,kind,unit,skillId:skillId);
        }
        // Synchronous semantic notification; no retained pooled-unit references after delivery.
        public static void Notify(CrownBattleState state,CrownUnitChangeKind kind,CrownUnitState unit=null,int unitId=-1,string skillId=null)
        {
            if(state==null)return;
            // Invalidate before any synchronous rule/observer can query the new footprint.
            if((kind&(CrownUnitChangeKind.Position|CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Removed|CrownUnitChangeKind.Died))!=0)
                state.Occupancy.Invalidate();
            if((kind&(CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Removed))!=0)
                state.InvalidateUnitIndex();
            if((kind&CrownUnitChangeKind.Removed)!=0 && unit?.ResourceState==state)
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.ArmyLeft,unit);
            if((kind&CrownUnitChangeKind.Position)!=0 && unit!=null && state.Units.Contains(unit))CrownChannelRules.Validate(state);
            if((kind&CrownUnitChangeKind.Died)!=0)CrownResourceRules.Changed(state);
            else if((kind&CrownUnitChangeKind.Position)!=0)CrownResourceRules.RepairsChanged(state);
            var change=new CrownUnitChange(kind,unit,unitId,skillId);
            if(state.UnitChanges.Value.Equals(change))state.UnitChanges.SetDirty();
            else state.UnitChanges.SetValue(change);
        }
    }
}
