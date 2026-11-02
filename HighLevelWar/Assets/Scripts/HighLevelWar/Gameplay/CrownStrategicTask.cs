using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    public enum ECrownStrategicTask { None,Guard,Capture,Reinforce,Attack,Flank,Scout,Retreat,Yield,Support,Defend }
    public enum ECrownBattleStance { Hurry,Cautious,Hold,Aggressive }
    public enum ECrownUnitTaskOutcome { None,Progress,Arrived,Blocked,InvalidTarget,RetreatRequested,Holding }
    public enum ECrownStrategyBranch { Emergency,Retreat,ContinueCapture,Yield,Guard,Keep,Flank,Reinforce,Objective,Fallback,Support,SquadAssignment,SquadDefense,SquadRally,SquadGuard,SquadFollow,SquadAdvance,SquadWithdraw,SquadScreen,SquadMedical,SquadTemporaryObjective }

    [Serializable]
    public sealed class CrownStrategicTask
    {
        public bool Reconnaissance;
        public int OperationId,RouteVersion;
        public CrownCell? AlternativeWaypoint;
        public ECrownStrategicTask Kind;
        public ECrownBattleStance Stance;
        public ECrownUnitTaskOutcome Outcome;
        public int OutcomeTurn;
        public int Owner=-1,Radius,Priority,WaypointIndex,AssignedTurn,LastCheckedTurn,LastProgressTurn;
        public int LastDistance=int.MaxValue,WaitStartedTurn=-1,PartnerId,ReplanAfterTurn;
        public string TargetBuilding;
        public CrownCell Destination;
        public List<CrownCell> Waypoints=new();
        public void Clear(bool preserveOutcome=false)
        {
            Reconnaissance=false;OperationId=RouteVersion=0;AlternativeWaypoint=null;
            Kind=default;Stance=default;Owner=-1;Radius=Priority=WaypointIndex=AssignedTurn=LastCheckedTurn=LastProgressTurn=PartnerId=ReplanAfterTurn=0;
            LastDistance=int.MaxValue;WaitStartedTurn=-1;TargetBuilding=null;Destination=default;Waypoints?.Clear();
            if(!preserveOutcome){Outcome=default;OutcomeTurn=0;}
        }
    }
}
