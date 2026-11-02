using System;

namespace HighLevelWar
{
    [Flags] public enum CrownUnitChangeKind
    {
        Spawned=1, Removed=2, Died=4, Position=8, MovementStarted=16, MovementEnded=32, Visibility=64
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
        // Synchronous semantic notification; no retained pooled-unit references after delivery.
        public static void Notify(CrownBattleState state,CrownUnitChangeKind kind,CrownUnitState unit=null,int unitId=-1)
        {
            if(state==null)return;
            var change=new CrownUnitChange(kind,unit,unitId);
            if(state.UnitChanges.Value.Equals(change))state.UnitChanges.SetDirty();
            else state.UnitChanges.SetValue(change);
        }
    }
}
