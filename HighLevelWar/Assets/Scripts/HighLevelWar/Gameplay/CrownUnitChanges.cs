using System;

namespace HighLevelWar
{
    [Flags] public enum CrownUnitChangeKind
    {
        Spawned=1, Removed=2, Died=4, Position=8, MovementStarted=16, MovementEnded=32, Visibility=64, Ownership=128
    }
    public readonly struct CrownUnitChange
    {
        public readonly CrownUnitChangeKind Kind;
        public readonly int UnitId;
        public CrownUnitChange(CrownUnitChangeKind kind,CrownUnitState unit=null,int unitId=-1)
        {Kind=kind;UnitId=unit?.Id??unitId;}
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
            if(unit.Channel!=null)CrownChannelRules.Cancel(state,unit,"control-changed");
            unit.Owner=owner;unit.SpRecoveryBlockedOwnTurn=owner>=0?state.Armies[owner].Info.OwnTurn:0;
            CrownBuffRules.RebaseFrozen(state,unit);
            unit.Strategy.Clear();CrownAttributeRules.Bind(state,unit);
            CrownChannelRules.Validate(state);
            CrownFormationRules.Refresh(state);CrownBoardRules.UpdateVisibility(state);
            Notify(state,CrownUnitChangeKind.Ownership,unit);CrownResourceRules.Changed(state);
        }
        // Synchronous semantic notification; no retained pooled-unit references after delivery.
        public static void Notify(CrownBattleState state,CrownUnitChangeKind kind,CrownUnitState unit=null,int unitId=-1)
        {
            if(state==null)return;
            if((kind&CrownUnitChangeKind.Position)!=0 && unit!=null && state.Units.Contains(unit))CrownChannelRules.Validate(state);
            var change=new CrownUnitChange(kind,unit,unitId);
            if(state.UnitChanges.Value.Equals(change))state.UnitChanges.SetDirty();
            else state.UnitChanges.SetValue(change);
        }
    }
}
