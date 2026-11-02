using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    public enum ECrownOperationPhase { Assembling,Attacking,Captured,Destroyed,Cancelled }
    [Serializable] public sealed class CrownFrontOperation
    {
        public int Id,CreatedTurn,DepartedTurn,CompletedTurn,FrontRevision;
        public string Source,Target;
        public ECrownOperationPhase Phase;
        public List<CrownOperationRoute> Routes=new();
        public List<string> ProductionBuildings=new();
        public bool ProductionAssigned;
        public bool SideRaid,GuardKnown;
        public double ObservedGuardPower;
        public int GuardObservedRevision;
        public bool Active=>Phase==ECrownOperationPhase.Assembling || Phase==ECrownOperationPhase.Attacking;
    }
    [Serializable] public sealed class CrownOperationRoute
    {
        public int SquadId,Version=1;
        public long PlannedPopulation,MinimumPopulation,MaximumPopulation,RealizedPopulation;
        public double Weight,RandomWeight,BudgetUse,Detour,Overlap;
        public long OriginalCost,PollutedCost;
        public long ArmyCost9,PollutedArmyCost9;
        public List<CrownCell> Cells=new(),Waypoints=new();
        public bool Blocked;
    }
    public sealed class CrownOperationProposal
    {
        public int Revision,Player,FrontRevision,TargetCount;
        public uint PreviousRandom,NextRandom;
        public long AvailablePopulation;
        public List<CrownFrontOperation> Batches=new();
        public List<CrownSquadState> Squads=new();
    }
    [Serializable] public sealed class CrownObservedFront
    {
        public string Source,Target;
        public bool Neutral,Unknown;
    }
}
