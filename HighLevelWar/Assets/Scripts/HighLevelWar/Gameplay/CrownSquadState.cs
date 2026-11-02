using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    public enum ECrownSquadPhase { Assembling, Active, Regrouping }
    public enum ECrownSquadTactics { Engage,Avoid,PassiveAvoid }
    [Serializable]
    public sealed class CrownFormationSlot
    {
        public string Position,UnitId,ProducerId;
        public int MemberId;
        public bool Optional;
    }
    [Serializable]
    public sealed class CrownSquadState
    {
        public int OperationId,OperationRoute;
        public List<CrownFormationSlot> FormationSlots;
        public bool ExpansionClosed;
        public uint FormationRandom;
        public string TemplateId;
        public string BehaviorTask,CommandTask;
        public int Copy,Generation,LastChangedTurn,LaunchedCount,TargetUnit;
        public ECrownSquadPhase Phase;
        public ECrownSquadOrder Order;
        public ECrownSquadTactics Tactics;
        public int TacticsTurn=-1;
        public string FrontId;
        public bool Replenishing,ReplenishmentClosed;
        public CrownCell Rally,Destination;
        public string TargetBuilding;
        public List<int> Members=new();
        public int[] Desired;
        public int MobilizationId,CreatedTurn,AssemblyDeadline;
        public string ProductionBuilding;
        public string AssemblyObjective;
        public long NeutralBudgetFood,NeutralBudgetGold;
        public long BudgetFood,BudgetGold;
        public string[] CompositionUnits;
        public ECrownSquadMemberRole[] CompositionRoles;
    }
}
