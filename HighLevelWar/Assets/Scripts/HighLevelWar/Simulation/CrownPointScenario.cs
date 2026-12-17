using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    internal sealed partial class CrownPointScenario : IMessageListener<int>
    {
        internal const int Size=16, MinimumArmy=1500, MaximumArmy=2000, MaximumDifference=100;
        internal const int MinRangedPercent=30, MaxRangedPercent=60;
        internal const double KillRewardCap=.3, RangeBonus=.2;
        internal const int RequiredOpponentTurns=2;
        internal const string TacticsKey="CrownAi_republic_consul_tactics";
        internal const string FrontKey="republic-consul";
        internal static readonly string[] Roster={
            "Republic_SpearMilitia","Republic_CrossbowMilitia","Republic_CitizenCavalry",
            "Republic_Assassin","Republic_SwordMilitia","Republic_Halberdier","Shared_Priest",
            "Republic_WarhammerInfantry","Republic_Ballista","Empire_PeasantLevy",
            "Empire_Archer","Empire_ScoutCavalry","Empire_Knight"
        };
        private readonly CrownAiTacticsDocument Tactics;
        private readonly CrownAiTacticsDocument expansionTactics;
        // Either side may deploy the same unit. Training uses the same document for both.
        internal CrownAiTacticsDocument TacticsFor(int owner)=>owner==0?expansionTactics:Tactics;
        internal bool IsExpansion {get;}
        internal HashSet<int> RefreshedHunters {get;private set;}
        internal readonly CrownAiFrontPolicyData FrontParameters;
        internal readonly Dictionary<string,int> Prices=new();
        internal readonly int[] InitialValues=new int[2];
        internal readonly int[] TargetRangedPercents=new int[2];
        private readonly List<string> meleeRoster=new(), rangedRoster=new();
        private readonly int cheapestPrice=int.MaxValue;
        internal readonly Dictionary<string,double> UnitScores=new();
        internal readonly double[] InitialScores=new double[2], StepRewards=new double[2];
        // Scenarios generate IDs sequentially from 1. Preserve the order of first hits for observers.
        private struct UnitCounters
        {
            internal int SidePlusOne,Attacks,ZoneSidePlusOne;
            internal double Score;
        }
        private UnitCounters[] counters=Array.Empty<UnitCounters>();
        private readonly List<int> hitOrder=new();
        private ref UnitCounters Counters(int id)
        {
            if(id>=counters.Length)Array.Resize(ref counters,Math.Max(id+1,Math.Max(32,counters.Length*2)));
            return ref counters[id];
        }
        internal readonly int Seed,Budget;
        internal readonly bool Vertical;
        internal readonly int LowSide;
        internal CrownCell Center {get;private set;}
        internal CrownUnitFootprint Zone {get;private set;}
        internal int ProtectedRounds {get;private set;}
        internal int EligibleHolder {get;private set;}=-1;
        internal int HoldOwner {get;private set;}=-1;
        internal int HeldOpponentTurns {get;private set;}
        internal int TurnEndEventCount {get;private set;}
        private CrownBattleState observedState;
        private readonly Random random;
        private readonly bool mirrorOpening;

        internal CrownPointScenario(int seed,bool mirrorOpening=false)
        {
            Seed=seed;
            this.mirrorOpening=mirrorOpening;
            random=new Random(seed);
            Budget=random.Next(MinimumArmy,MaximumArmy+1);
            Vertical=random.Next(2)==0;
            LowSide=random.Next(2);
            // This tactics document inherits the shared rows and adds the assassin row.
            // Only the numerical front parameters are loaded. No army is bound to a role.
            Tactics=CrownAiJson.Load<CrownAiTacticsDocument>(TacticsKey);
            Tactics.Initialize();
            expansionTactics=Tactics;
            FrontParameters=DataApi.GetData<CrownAiFrontPolicyData>(FrontKey) ??
                throw new InvalidOperationException("Missing point scenario front parameters");
            foreach(string id in Roster)
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(id);
                if(unit==null || Tactics.Unit(id)==null || unit.FootprintWidth!=1 || unit.FootprintHeight!=1)
                    throw new InvalidOperationException("Invalid point scenario unit: "+id);
                int price=checked(unit.Food+2*unit.Gold);
                if(price<=0)throw new InvalidOperationException("Invalid price for "+id);
                Prices.Add(id,price);
                cheapestPrice=Math.Min(cheapestPrice,price);
                // Recruitment classifies units by primary attack range. A pure healer uses its healing range.
                int range=unit.PrimaryAttack?.MaxRange ?? unit.HealRange;
                (range>1?rangedRoster:meleeRoster).Add(id);
                double best=0;
                foreach(string mode in unit.AttackIds)
                {
                    var profile=new CrownAttackProfile(unit,mode);
                    // Attack and healing profiles use the same single-hit strength convention as unit.Attack.
                    double strength=Math.Floor(((double)profile.Minimum+profile.Maximum)/2);
                    best=Math.Max(best,strength*(1+RangeBonus*Math.Max(0,profile.MaxRange-1)));
                }
                UnitScores.Add(id,best);
            }
            if(meleeRoster.Count==0 || rangedRoster.Count==0)
                throw new InvalidOperationException("Point scenario requires both melee and ranged units");
        }

        internal void SetUp(CrownBattleComponent battle,int zoneSize,int protectedRounds)
        {
            ProtectedRounds=protectedRounds;
            var map=CreateMap(out var bands);
            int radius=zoneSize/2;
            var lowerLeft=new CrownCell(Center.X-radius,Center.Y+radius);
            Zone=new CrownUnitFootprint(lowerLeft,zoneSize,zoneSize);
            int first=random.Next(2);
            uint combatSeed=(uint)random.Next(1,int.MaxValue);
            var state=new CrownBattleState{
                ActiveMap=map,MapId=map.Id,PointScenario=this,Phase=CrownPhase.Ready,
                CurrentPlayer=first,FirstPlayer=first,InitialSeed=combatSeed,RandomState=combatSeed,
                SpawnMapUnits=false
            };
            battle.State=state;
            for(int p=0;p<2;p++)
            {
                var info=state.Armies[p].Info;
                info.Team=p;info.Control=CrownPlayerControl.Local;info.Faction=CrownFaction.Republic;
            }
            CrownResourceRules.Initialize(state);
            var army=DrawArmy(0);
            var firstCells=mirrorOpening?new CrownCell[army.Count]:null;
            for(int p=0;p<2;p++)
            {
                if(p==1)
                {
                    if(mirrorOpening)
                    {
                        InitialValues[1]=InitialValues[0];
                        TargetRangedPercents[1]=TargetRangedPercents[0];
                    }
                    else army=DrawArmy(1);
                }
                for(int i=0;i<army.Count;i++)
                {
                    CrownCell cell;
                    if(p==1 && mirrorOpening)cell=Reflect(firstCells[i]);
                    else
                    {
                        int index=random.Next(bands[p].Count);
                        cell=bands[p][index];
                        bands[p].RemoveAt(index);
                        if(firstCells!=null)firstCells[i]=cell;
                    }
                    var unit=CrownEconomyRules.AddUnit(state,army[i],p,cell,false);
                    double score=UnitScores[army[i]];
                    InitialScores[p]+=score;
                    Counters(unit.Id)=new UnitCounters{SidePlusOne=p+1,Score=score};
                    unit.Strategy.Owner=p;
                    unit.Strategy.Kind=ECrownStrategicTask.Attack;
                    unit.Strategy.Stance=ECrownBattleStance.Hurry;
                    unit.Strategy.Destination=Center;
                }
            }
            CrownNavigationCache.For(state,true);
            observedState=state;
            foreach(var unit in state.Units)UpdateZone(unit.Id,unit);
            // The battle removes all listeners when it returns to the pool.
            state.UnitChanges.MessageDispatcher.AddListener((int)EListenableVariableEvent.Dirty,this);
            CrownEconomyRules.BeginTurn(state);
            BeginTurn(state);
        }

        private List<string> DrawArmy(int player)
        {
            int target=random.Next(MinRangedPercent,MaxRangedPercent+1);
            TargetRangedPercents[player]=target;
            var army=new List<string>();
            var affordable=new List<string>(Roster.Length);
            for(int attempt=0;attempt<8192;attempt++)
            {
                army.Clear();
                int value=0,rangedCount=0;
                while(true)
                {
                    int nextCount=army.Count+1;
                    int lower=(MinRangedPercent*nextCount+99)/100,upper=MaxRangedPercent*nextCount/100;
                    int slots=(target*nextCount+50)/100;
                    if(lower<=upper)slots=Math.Max(lower,Math.Min(upper,slots));
                    bool pickRanged=rangedCount<slots;
                    affordable.Clear();
                    foreach(string unit in pickRanged?rangedRoster:meleeRoster)
                        if(Prices[unit]<=Budget-value)affordable.Add(unit);
                    if(affordable.Count==0)break;
                    string id=affordable[random.Next(affordable.Count)];
                    army.Add(id);value+=Prices[id];
                    if(pickRanged)rangedCount++;
                }
                if(value<MinimumArmy || Budget-value>=cheapestPrice || player==1 && Math.Abs(InitialValues[0]-value)>MaximumDifference ||
                    rangedCount*100<MinRangedPercent*army.Count || rangedCount*100>MaxRangedPercent*army.Count)continue;
                InitialValues[player]=value;
                // Shuffle before assigning deployment IDs used by action tie-breaks.
                for(int i=army.Count-1;i>0;i--)
                {
                    int other=random.Next(i+1);
                    (army[i],army[other])=(army[other],army[i]);
                }
                return army;
            }
            throw new InvalidOperationException("Army draw exhausted for seed "+Seed);
        }

        private CrownCell Reflect(CrownCell cell)=>Vertical
            ?new CrownCell(cell.X,Size-1-cell.Y)
            :new CrownCell(Size-1-cell.X,cell.Y);

        private CrownMapDefinition CreateMap(out List<CrownCell>[] bands)
        {
            var cells=new List<CrownCell>(Size*Size);
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
                if(!mirrorOpening || (Vertical?y:x)<Size/2)cells.Add(new CrownCell(x,y));
            while(true)
            {
                var map=new CrownMapDefinition{Id="point-16",Width=Size,Height=Size};
                // On the even board, mirrored terrain is placed in pairs.
                int rocks=mirrorOpening?2:random.Next(3,6);
                int trees=mirrorOpening?random.Next(15,26):random.Next(30,51);
                for(int i=0;i<rocks+trees;i++)
                {
                    int j=random.Next(i,cells.Count);
                    (cells[i],cells[j])=(cells[j],cells[i]);
                    var kind=i<rocks?CrownTerrain.Mountain:CrownTerrain.Forest;
                    map.Terrain.Add(new CrownTerrainPlacement{Cell=cells[i],Terrain=kind});
                    if(mirrorOpening)map.Terrain.Add(new CrownTerrainPlacement{Cell=Reflect(cells[i]),Terrain=kind});
                }
                var centers=new List<CrownCell>();
                var deployments=new List<List<CrownCell>[]>();
                for(int y=7;y<=8;y++)for(int x=7;x<=8;x++)
                {
                    var center=new CrownCell(x,y);
                    if(CrownBoardRules.Cost(map,center,CrownMovement.Foot)<0)continue;
                    var connected=ReachableBands(map,center);
                    // Even a roster consisting only of the cheapest unit must have room.
                    if(connected[0].Count<Budget/cheapestPrice || connected[1].Count<Budget/cheapestPrice)continue;
                    centers.Add(center);deployments.Add(connected);
                }
                if(centers.Count==0)continue;
                int choice=random.Next(centers.Count);
                Center=centers[choice];bands=deployments[choice];return map;
            }
        }

        private List<CrownCell>[] ReachableBands(CrownMapDefinition map,CrownCell center)
        {
            var bands=new[]{new List<CrownCell>(),new List<CrownCell>()};
            var visited=new HashSet<CrownCell>{center};
            var queue=new Queue<CrownCell>();queue.Enqueue(center);
            void Visit(int x,int y)
            {
                var cell=new CrownCell(x,y);
                if(map.InBounds(cell) && visited.Add(cell) && CrownBoardRules.Cost(map,cell,CrownMovement.Foot)>=0)queue.Enqueue(cell);
            }
            while(queue.Count>0)
            {
                var cell=queue.Dequeue();
                int axis=Vertical?cell.Y:cell.X;
                if(axis<3)bands[LowSide].Add(cell);
                if(axis>=(Vertical?map.Height:map.Width)-3)bands[1-LowSide].Add(cell);
                Visit(cell.X-1,cell.Y);Visit(cell.X+1,cell.Y);Visit(cell.X,cell.Y-1);Visit(cell.X,cell.Y+1);
            }
            return bands;
        }

        // Keep only slots, never pooled unit references. Slot order is the action tie-breaker.
        private readonly List<int>[] sides={new(),new()};
        private readonly List<int>[] enemies={new(),new()};
        private bool rosterDirty=true;
        internal List<int> ActiveSlots(CrownBattleState state)
        {
            if(rosterDirty)
            {
                sides[0].Clear();sides[1].Clear();
                enemies[0].Clear();enemies[1].Clear();
                for(int i=0;i<state.Units.Count;i++)
                {
                    if(state.HpAt(i)<=0)continue;
                    int owner=state.OwnerAt(i);
                    if(owner>=0)sides[owner].Add(i);
                    for(int side=0;side<2;side++)
                        if(CrownTeamRules.IsEnemy(state,owner,side))enemies[side].Add(i);
                }
                rosterDirty=false;
            }
            return sides[state.CurrentPlayer];
        }

        // The two contenders have distinct teams. Neutral units can be targeted by either.
        internal List<int> TargetSlots(int player,bool direct)=>direct?enemies[player]:sides[player];

        private readonly int[] inside=new int[2];
        private void UpdateZone(int id,CrownUnitState unit)
        {
            ref int previous=ref Counters(id).ZoneSidePlusOne;
            if(previous!=0)inside[previous-1]--;
            previous=0;
            if(unit==null || unit.Hp<=0 || unit.Owner<0 || !CrownBoardRules.Footprint(unit).Overlaps(Zone))return;
            previous=unit.Owner+1;
            inside[unit.Owner]++;
        }
        internal int Occupants(CrownBattleState state)
        {
            if(!IsExpansion && state==observedState)
                return (inside[0]>0?1:0)|(inside[1]>0?2:0);
            int mask=0;
            for(int i=0;i<state.Units.Count;i++)
                if(state.HpAt(i)>0 && state.OwnerAt(i)>=0 && CrownBoardRules.Footprint(state.Units[i]).Overlaps(Zone))mask|=1<<state.OwnerAt(i);
            return mask;
        }
        internal int AttacksReceived(int unit)=>(uint)unit<(uint)counters.Length?counters[unit].Attacks:0;

        internal void CountAttacks(HashSet<int> targets)
        {
            foreach(int id in targets)
            {
                if(Counters(id).Attacks++==0)hitOrder.Add(id);
                if(observedState.ObserveUnitDetails)CrownUnitChanges.Notify(observedState,CrownUnitChangeKind.Stats,unitId:id);
            }
        }

        internal void ResetAttackCounts(CrownBattleState state)
        {
            if(state.ObserveUnitDetails)
                foreach(int id in hitOrder)CrownUnitChanges.Notify(state,CrownUnitChangeKind.Stats,unitId:id);
            foreach(int id in hitOrder)counters[id].Attacks=0;
            hitOrder.Clear();
        }

        internal void BeginTurn(CrownBattleState state)
        {
            Observe(state);
            int defender=1-state.CurrentPlayer;
            EligibleHolder=state.Round>ProtectedRounds && Occupants(state)==(1<<defender)?defender:-1;
        }
        void IMessageListener<int>.OnRespond(int key,MessageData message)
        {
            const CrownUnitChangeKind affectsOccupancy=CrownUnitChangeKind.Position|CrownUnitChangeKind.Died|
                CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Removed|CrownUnitChangeKind.Ownership;
            var change=observedState.UnitChanges.Value;
            if((change.Kind&CrownUnitChangeKind.Died)!=0 && (uint)change.UnitId<(uint)counters.Length)
            {
                ref var lost=ref counters[change.UnitId];
                int side=lost.SidePlusOne-1;
                if(side>=0 && InitialScores[side]>0)StepRewards[1-side]+=KillRewardCap*lost.Score/InitialScores[side];
                lost.SidePlusOne=0;
            }
            if((change.Kind&affectsOccupancy)==0)return;
            if(!IsExpansion)
            {
                if((change.Kind&(affectsOccupancy&~CrownUnitChangeKind.Position))!=0)rosterDirty=true;
                bool gone=(change.Kind&(CrownUnitChangeKind.Died|CrownUnitChangeKind.Removed))!=0;
                UpdateZone(change.UnitId,gone?null:observedState.UnitById(change.UnitId));
            }
            Observe(observedState);
        }
        internal void Observe(CrownBattleState state)
        {
            int holder=EligibleHolder>=0?EligibleHolder:HoldOwner;
            if(holder<0 || Occupants(state)==(1<<holder))return;
            EligibleHolder=-1;
            HoldOwner=-1;
            HeldOpponentTurns=0;
        }
        internal bool FinishTurn(CrownBattleState state)
        {
            TurnEndEventCount=state.Events.Count;
            Observe(state);
            if(EligibleHolder<0)return false;
            HoldOwner=EligibleHolder;
            HeldOpponentTurns++;
            if(HeldOpponentTurns<RequiredOpponentTurns)return false;
            state.Winner=HoldOwner;state.VictoryReason="uncontested_opponent_turns";
            return true;
        }

    }
}
