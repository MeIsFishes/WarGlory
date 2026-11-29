using System;
using System.Linq;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Per-battle planning memory, serialized with its owning army snapshot.</summary>
    [Serializable]
    public sealed class CrownAiPlanState
    {
        public CrownAiPointPlan Points = new();
        public int BudgetTurn = -1, DecisionTurn = -1, GoalTier;
        public string Technology, PendingUnit, PendingObjective;
        public int PendingSquadId;
        public string PendingFormationPosition;
        public uint PendingFormationRandom;
        public int PendingTurn = -1;
        public ECrownStrategicTask PendingKind;
        public long ReserveFood, ReserveGold, SavedFood, SavedGold;
        public bool HasGoal, HomeEmergency, Emergency;
        public double Pressure;
        public uint Random;
        public int NextEvaluation;
        public readonly List<CrownAiScoreRecord> Trace = new();
    }

    [Serializable]
    public sealed class CrownAiStrategicPoint
    {
        public string Id, Target, Route;
        public CrownCell Cell;
        public bool Front, Temporary;
        public double Friendly, Enemy, Score, Committed, Desired;
        public int EnemyDistance;
        [NonSerialized]
        public int[] Field;
        public List<string> Neighbors = new();
    }

    [Serializable]
    public sealed class CrownAiPointMember
    {
        public int Unit, Turn;
        public string PointId, Neutral;
    }

    [Serializable]
    public sealed class CrownAiPointOrder
    {
        public string Building, PointId;
    }

    [Serializable]
    public sealed class CrownAiPointPlan
    {
        public bool Initialized, Attack;
        public int Turn = -1, AttackSince = -1, DevelopedTurn = -1, ResearchDecisionTurn = -1;
        public string Objective;
        public uint Random;
        public List<CrownAiStrategicPoint> Points = new();
        public List<CrownAiPointMember> Members = new();
        public List<CrownAiPointOrder> Orders = new();
        public int Changes, AttackTurns, NoFrontTurns, Unreachable;
        [NonSerialized]
        public List<CrownAiStrategicPoint> Spare = new();
        [NonSerialized]
        public int[] IslandByCell;
        [NonSerialized]
        public List<CrownAiIslandRoute> IslandRoutes;
        [NonSerialized] internal int[] NeutralClaims, NeutralProjectedOwners, NeutralActualOwners;
    }

    public sealed class CrownAiIslandRoute
    {
        public string Id;
        public int A, B;
        public CrownCell ShoreA, ShoreB, Center;
        public List<CrownCell> Cells = new();
    }

    internal static class CrownAiFiveLayers
    {
        // Roughly two full-strength peasant levies; AI commitment only, not a capture rule.
        const double MinimumCapturePower = 175;
        static CrownAiPointSettings Settings(CrownBattleState s) => CrownSetupRules.Role(s.Armies[s.CurrentPlayer].Info.RoleId).StrategicPoints;
        static int Index(CrownBattleState s, CrownCell c) => c.Y * s.ActiveMap.Width + c.X;
        static int Owner(CrownBattleState s, int p, string id)
        {
            int index = s.ActiveMap.Buildings.FindIndex(x => x.Id == id);
            return index >= 0 && index < s.Intel[p].BuildingOwners.Count ? s.Intel[p].BuildingOwners[index] : -2;
        }

        static bool Enemy(CrownBattleState s, int p, CrownUnitState u) => u.Hp > 0 && CrownTeamRules.IsEnemy(s, p, u.Owner) && CrownBoardRules.UnitVisible(s, p, u);
        static double Power(CrownBattleState s, CrownUnitState u) => CrownCombatPowerRules.Evaluate(CrownBoardRules.UnitData(u), u.Hp, checked(u.Shield + u.TemporaryShield), CrownCombatRules.Armor(s, u));
        static bool NearbyNeutral(CrownBattleState s, CrownBuildingDefinition site) => Owner(s, s.CurrentPlayer, site.Id) == -1 &&
            CrownNavigationCache.For(s).NearestBuildingDistance(s, s.ActiveMap.Buildings.IndexOf(site), s.CurrentPlayer) <= Settings(s).LocalRadius;

        internal static bool FrontNeutral(CrownBattleState s, CrownBuildingDefinition site)
        {
            int player = s.CurrentPlayer;
            if (Owner(s, player, site.Id) != -1)
                return false;
            var nav = CrownNavigationCache.For(s);
            int target = s.ActiveMap.Buildings.IndexOf(site);
            if (nav.NearestBuildingDistance(s, target, player) == int.MaxValue)
                return false;
            if (s.FrontTopology == null || !s.FrontTopology.Ready)
                CrownFrontTopology.Initialize(s);
            var sites = s.ActiveMap.Buildings;
            var claims = SimplePool<List<int>>.Alloc();
            var memory = s.Armies[player].Ai.AiPlan.Points;
            if (memory.NeutralClaims == null || memory.NeutralClaims.Length != sites.Count)
            {memory.NeutralClaims = new int[sites.Count];memory.NeutralProjectedOwners = new int[sites.Count];memory.NeutralActualOwners = new int[sites.Count];}
            var projected = memory.NeutralProjectedOwners;
            claims.Clear();
            try
            {
                foreach (var building in sites)
                {
                    int owner = s.Buildings.Find(b => b.Id == building.Id).Owner;
                    claims.Add(owner >= 0 ? 1 << owner : 0);
                }
                // Strategic forecast: every AI's dispatched capture forces count as
                // future ownership, including opponents that have not reached the site.
                foreach (var unit in s.Units)
                {
                    if (unit.Hp <= 0 || unit.Owner < 0 || s.Armies[unit.Owner].Info.Control != CrownPlayerControl.RoleAi ||
                        s.Armies[unit.Owner].Info.Defeated)
                        continue;
                    string goal = unit.Strategy.Kind == ECrownStrategicTask.Capture ? unit.Strategy.TargetBuilding :
                        s.Armies[unit.Owner].Ai.AiPlan.Points.Members.Find(member => member.Unit == unit.Id)?.Neutral;
                    int index = sites.FindIndex(b => b.Id == goal);
                    if (index >= 0 && s.Buildings.Find(b => b.Id == goal).Owner == -1)
                        claims[index] |= 1 << unit.Owner;
                }
                // Merge vacant route segments into their nearest projected territory.
                // This also avoids turn-order bias before every AI has planned its opening.
                bool changed = false;
                for (int i = 0; i < sites.Count; i++)
                    if (claims[i] != memory.NeutralClaims[i] || s.Buildings.Find(b => b.Id == sites[i].Id).Owner != memory.NeutralActualOwners[i])
                    {changed = true;break;}
                if (changed)for (int i = 0; i < sites.Count; i++)
                {
                    if (claims[i] != 0){projected[i] = claims[i];continue;}
                    int nearest = int.MaxValue, mask = 0;
                    for (int source = 0; source < sites.Count; source++)
                    {
                        int sourceOwner = s.Buildings.Find(b => b.Id == sites[source].Id).Owner;
                        if (sourceOwner < 0)continue;
                        int distance = nav.BuildingDistance(source, i);
                        if (distance == int.MaxValue || distance > nearest)continue;
                        if (distance < nearest){nearest = distance;mask = 0;}
                        mask |= 1 << sourceOwner;
                    }
                    projected[i] = mask;
                }
                if (changed)
                {
                    claims.CopyTo(memory.NeutralClaims);
                    for (int i = 0; i < sites.Count; i++)memory.NeutralActualOwners[i] = s.Buildings.Find(b => b.Id == sites[i].Id).Owner;
                }
                bool Opposing(int mask)
                {
                    for (int p = 0; p < s.Armies.Length; p++)
                        if ((mask & (1 << p)) != 0 && CrownTeamRules.IsEnemy(s, player, p))return true;
                    return false;
                }
                if (Opposing(projected[target]))return true;
                if (s.FrontTopology.Neighbors.TryGetValue(site.Id, out var neighbors))
                    foreach (var neighbor in neighbors)
                    {
                        int index = sites.FindIndex(b => b.Id == neighbor);
                        if (index >= 0 && Opposing(projected[index]))return true;
                    }
                return false;
            }
            finally{claims.Clear();claims.CollectToPool();}
        }

        static bool RearNeutralCovered(CrownBattleState s, CrownAiStrategicPoint point, int except = 0)
        {
            if (point?.Target == null || Owner(s, s.CurrentPlayer, point.Target) != -1)return false;
            var site = s.ActiveMap.Buildings.Find(b => b.Id == point.Target);
            return !FrontNeutral(s, site) && s.Units.Any(u => u.Id != except && u.Owner == s.CurrentPlayer && u.Hp > 0 &&
                u.Strategy.Kind == ECrownStrategicTask.Capture && u.Strategy.TargetBuilding == site.Id);
        }

        static void NeutralPower(CrownBattleState s, CrownBuildingDefinition site, out double guards, out double sent)
        {
            guards = sent = 0;
            foreach (var u in s.Units)
            {
                if (u.Hp <= 0)
                    continue;
                if (u.Owner == -1 && CrownBoardRules.UnitVisible(s, s.CurrentPlayer, u) && CrownFrontTopology.Gap(CrownBoardRules.Footprint(u), site) <= 1)
                    guards += Power(s, u);
                else if (u.Owner == s.CurrentPlayer && u.Strategy.Kind == ECrownStrategicTask.Capture && u.Strategy.TargetBuilding == site.Id)
                    sent += Power(s, u);
            }
        }

        static double NeutralCaptureShortage(CrownBattleState s)
        {
            double shortage = 0;
            foreach (var site in s.ActiveMap.Buildings)
            {
                if (!NearbyNeutral(s, site))
                    continue;
                NeutralPower(s, site, out double guards, out double sent);
                if (guards > 0)
                    shortage = Math.Max(shortage, Math.Clamp(1 - sent / (guards * 1.5), 0, 1));
            }
            return shortage;
        }

        static double UpgradeScore(TaskContextCrownAi c, CrownBuildingState home, CrownAiRoleData role)
        {
            var s = c.State;
            var army = s.Armies[s.CurrentPlayer];
            int completed = 0, current = 0;
            foreach (var id in army.Progression.CompletedTechnologies)
            {
                var technology = DataApi.GetData<CrownTechnologyCsvData>(id);
                if (technology == null || technology.Placeholder || technology.Faction != army.Info.Faction)
                    continue;
                completed++;
                if (technology.Tier == home.Tier)
                    current++;
            }
            var rules = DataApi.GetData<CrownRulesData>();
            c.SetBlackBoardDoubleValue("Ai.Fact.CompletedTechnologies", completed);
            c.SetBlackBoardDoubleValue("Ai.Fact.CompletedCurrentTierTechnologies", current);
            c.SetBlackBoardDoubleValue("Ai.Fact.RequiredCurrentTierTechnologies", role.UpgradeTechnologyTargets[home.Tier - 1]);
            c.SetBlackBoardDoubleValue("Ai.Fact.Affordable", army.Economy.Food >= rules.UpgradeFood[home.Tier - 1] && army.Economy.Gold >= rules.UpgradeGold[home.Tier - 1] ? 1 : 0);
            c.SetBlackBoardDoubleValue("Ai.Fact.IncomeGold", army.Economy.IncomeGold-CrownEconomyRules.PreviewNextTurn(c.State,c.State.CurrentPlayer).UpkeepGold);
            c.SetBlackBoardDoubleValue("Ai.Fact.OwnTurn", army.Info.OwnTurn);
            var site = s.ActiveMap.Buildings.Find(x => x.Id == home.Id);
            c.SetBlackBoardDoubleValue("Ai.Fact.Emergency", s.Units.Any(u => u.Owner >= 0 && Enemy(s, s.CurrentPlayer, u) && CrownFrontTopology.Gap(CrownBoardRules.Footprint(u), site) <= Settings(s).LocalRadius) ? 1 : 0);
            c.SetBlackBoardDoubleValue("Ai.Fact.NeutralCaptureShortage", NeutralCaptureShortage(s));
            return CrownAiScoring.EvaluateFromBase(c, role.UpgradeScoreTask, "development", "tier:" + (home.Tier + 1),
                "Ai.Score", home.Tier == 2 ? role.TierThreeUpgradeBaseBonus : 0);
        }

        static bool NeutralNeedsReinforcement(CrownBattleState s, CrownAiStrategicPoint pt)
        {
            if (!pt.Id.StartsWith("N:", StringComparison.Ordinal))
                return false;
            var site = s.ActiveMap.Buildings.Find(x => x.Id == pt.Target);
            if (site == null || Owner(s, s.CurrentPlayer, site.Id) != -1)
                return false;
            RefreshNeutralPoint(s, pt);
            NeutralPower(s, site, out _, out double sent);
            return pt.Front ? sent < pt.Desired : sent <= 0;
        }

        static void EnsureNeutralPoint(CrownBattleState s, CrownAiPointPlan br, CrownBuildingDefinition site)
        {
            if (br.Points.Any(pt => pt.Id == "N:" + site.Id))
                return;
            var point = NewPoint(br, "N:" + site.Id, site.Anchor, false, true, site.Id);
            point.Field = CrownAiPlanner.InfantryGField(s, site.Anchor);
            RefreshNeutralPoint(s, point);
            br.Points.Add(point);
        }

        static void RefreshNeutralPoint(CrownBattleState s, CrownAiStrategicPoint point)
        {
            var site = s.ActiveMap.Buildings.Find(b => b.Id == point.Target);
            point.Front = FrontNeutral(s, site);
            NeutralPower(s, site, out double guards, out _);
            point.Desired = point.Front ? Math.Max(MinimumCapturePower, guards * 1.5) : 0;
            point.Score = Settings(s).PointBase + Settings(s).TargetBonus;
        }
        static double LocalWeight(int d, CrownAiPointSettings settings) => d > settings.LocalRadius ? 0 : (settings.LocalRadius + 1 - d) / (double)(settings.LocalRadius + 1);
        static int Pick(CrownAiPointPlan br, List<double> scores, double temperature) => CrownAiSystem.Softmax(scores, temperature, double.MinValue, ref br.Random, retention: 1);
        static CrownAction Action(CrownBattleState s, CrownActionKind k) => new()
        {
            Kind = k,
            Player = s.CurrentPlayer,
            Revision = s.Revision
        };
        static CrownAiPointMember Memory(CrownAiPointPlan br, int unit)
        {
            var m = br.Members.Find(x => x.Unit == unit);
            if (m == null)
            {
                m = new()
                {
                    Unit = unit
                };
                br.Members.Add(m);
            }

            return m;
        }

        static void RecyclePoints(CrownAiPointPlan br)
        {
            br.Spare ??= new();
            br.Spare.AddRange(br.Points);
            br.Points.Clear();
        }

        static CrownAiStrategicPoint NewPoint(CrownAiPointPlan br, string id, CrownCell cell, bool front, bool temporary = false, string target = null, string route = null)
        {
            var pt = br.Spare.Count > 0 ? br.Spare[br.Spare.Count - 1] : new CrownAiStrategicPoint();
            if (br.Spare.Count > 0)
                br.Spare.RemoveAt(br.Spare.Count - 1);
            pt.Id = id;
            pt.Cell = cell;
            pt.Front = front;
            pt.Temporary = temporary;
            pt.Target = target;
            pt.Route = route;
            pt.Friendly = pt.Enemy = pt.Score = pt.Committed = pt.Desired = 0;
            pt.Field = null;
            pt.Neighbors.Clear();
            return pt;
        }

        static double CommittedPower(CrownBattleState s, CrownAiPointPlan br, CrownAiStrategicPoint point, int except = 0)
        {
            double total = 0;
            foreach (var m in br.Members)
            {
                if (m.Unit == except)
                    continue;
                var assigned = br.Points.Find(x => x.Id == m.PointId);
                if (assigned == null || (point.Route == null ? assigned.Id != point.Id : assigned.Route != point.Route))
                    continue;
                var u = s.Units.Find(x => x.Id == m.Unit && x.Hp > 0);
                if (u != null)
                    total += Power(s, u);
            }

            return total;
        }

        static double CommitmentScore(CrownBattleState s, CrownAiStrategicPoint pt, double committed)
        {
            double ratio = committed / Math.Max(1, pt.Desired);
            return Settings(s).NeedReward * Math.Clamp(1 - ratio, -1, 1) - Settings(s).ExcessPenalty * Math.Clamp(ratio - 1, 0, 2);
        }

        static double ForwardBonus(CrownBattleState s, CrownAiStrategicPoint current, CrownAiStrategicPoint next) => current == null || current == next || current.EnemyDistance == int.MaxValue || next.EnemyDistance == int.MaxValue ? 0 : Settings(s).AdjacentDirectionWeight * Math.Clamp((current.EnemyDistance - next.EnemyDistance) / 3d, 0, 1);
        internal static void Plan(TaskContextCrownAi c)
        {
            var s = c.State;
            var ai = s.Armies[s.CurrentPlayer].Ai;
            var br = ai.AiPlan.Points ??= new();
            if (c.Scheduling != null && (c.Scheduling.Commands.Count > 0 || c.Scheduling.Movements.Count > 0 || s.Phase == CrownPhase.Presenting))
            {
                Tactics(c);
                return;
            }

            Initialize(s, br);
            if (br.IslandByCell == null)
            {
                // Unity snapshots restore optional null strings as empty strings.
                // Normalize memory before rebuilding derived navigation, without drawing RNG.
                if (string.IsNullOrEmpty(br.Objective))
                    br.Objective = null;
                foreach (var member in br.Members)
                {
                    if (string.IsNullOrEmpty(member.Neutral))
                        member.Neutral = null;
                    if (string.IsNullOrEmpty(member.PointId))
                        member.PointId = null;
                }

                foreach (var point in br.Points)
                {
                    if (string.IsNullOrEmpty(point.Target))
                        point.Target = null;
                    if (string.IsNullOrEmpty(point.Route))
                        point.Route = null;
                }

                foreach (var unit in s.Units)
                    if (unit.Owner == s.CurrentPlayer)
                        CrownAiStrategy.Validate(s, unit);
                BuildIslandRoutes(s, br);
            }

            if (br.Turn != s.Armies[s.CurrentPlayer].Info.OwnTurn)
                PlanPoints(s, br);
            else
                foreach (var pt in br.Points)
                    pt.Field ??= CrownAiPlanner.InfantryGField(s, pt.Cell);
            if (CrownAiPlanner.TryBranch(c, CrownAiBranch.Deploy))
                return;
            var action = Economy(c, br);
            if (action.HasValue)
            {
                c.Result = action.Value;
                c.HasResult = true;
                c.SelectedBranch = CrownAiBranch.Construction;
                return;
            }

            Tactics(c);
        }

        static void Tactics(TaskContextCrownAi c)
        {
            CrownAiSystem.BuildUnitActions(c);
            if (CrownAiPlanner.TryBranch(c, CrownAiBranch.Tactical))
                return;
            if (CrownAiPlanner.TryBranch(c, CrownAiBranch.Movement))
                return;
            CrownAiPlanner.TryBranch(c, CrownAiBranch.EndTurn);
        }

        static void Initialize(CrownBattleState s, CrownAiPointPlan br)
        {
            if (br.Initialized)
                return;
            int p = s.CurrentPlayer;
            var ai = s.Armies[p].Ai;
            ai.Squads.Clear();
            ai.AiCampaign = new();
            foreach (var u in s.Units)
                if (u.Owner == p)
                {
                    u.Strategy.Clear();
                    u.SquadRole = ECrownSquadMemberRole.None;
                }

            foreach (var b in s.Buildings)
                if (b.Owner == p)
                {
                    b.AiMobilizationId = 0;
                    b.AiObjective = null;
                    b.AiObjectiveKind = ECrownStrategicTask.None;
                }

            ai.AiPlan.ReserveFood = ai.AiPlan.ReserveGold = 0;
            ai.AiPlan.PendingUnit = ai.AiPlan.PendingObjective = null;
            ai.AiPlan.HasGoal = false;
            ai.AiPlan.GoalTier = 0;
            ai.AiPlan.DecisionTurn = -1;
            br.Initialized = true;
            br.Random = unchecked(s.InitialSeed ^ (uint)(p + 1) * 2654435761u);
            br.Turn = -1;
        }

        static void PlanPoints(CrownBattleState s, CrownAiPointPlan br)
        {
            int p = s.CurrentPlayer, turn = s.Armies[p].Info.OwnTurn;
            br.Turn = turn;
            BuildPoints(s, br);
            var friends = SimplePool<List<CrownUnitState>>.Alloc();
            friends.Clear();
            var guards = SimplePool<HashSet<int>>.Alloc();
            guards.Clear();
            var used = SimplePool<HashSet<string>>.Alloc();
            used.Clear();
            try
            {
                foreach (var u in s.Units)
                    if (u.Owner == p && u.Hp > 0)
                        friends.Add(u);
                friends.Sort((a, b) => a.Id.CompareTo(b.Id));
                br.Members.RemoveAll(m => !friends.Exists(u => u.Id == m.Unit));
                // Restore all still-valid capture commitments, including newly produced
                // units and old snapshots that only stored Strategy/PointId.
                foreach (var u in friends)
                {
                    var member = Memory(br, u.Id);
                    if (member.Neutral != null && Owner(s, p, member.Neutral) != -1)
                        member.Neutral = null;
                    if (member.Neutral == null && u.Strategy.Kind == ECrownStrategicTask.Capture &&
                        Owner(s, p, u.Strategy.TargetBuilding) == -1)
                        member.Neutral = u.Strategy.TargetBuilding;
                }
                foreach (var site in s.ActiveMap.Buildings.Where(x => Owner(s, p, x.Id) == p && (x.Headquarters || s.Units.Any(u => Enemy(s, p, u) && CrownFrontTopology.Gap(CrownBoardRules.Footprint(u), x) <= 5))))
                {
                    var guard = friends.Where(u => !guards.Contains(u.Id) && Memory(br, u.Id).Neutral == null && CrownBoardRules.UnitData(u).MinRange <= 1 && u.CaptureProgress == 0).OrderBy(u => CrownFrontTopology.Gap(CrownBoardRules.Footprint(u), site)).FirstOrDefault();
                    if (guard != null)
                    {
                        guards.Add(guard.Id);
                        Memory(br, guard.Id).PointId = null;
                        Duty(s, guard, site.Anchor, site.Id, ECrownStrategicTask.Guard, 0);
                    }
                }

                foreach (var u in friends)
                {
                    var m = Memory(br, u.Id);
                    if (m.Neutral == null)
                        continue;
                    if (Owner(s, p, m.Neutral) != -1)
                    {
                        m.Neutral = null;
                        continue;
                    }

                    used.Add(m.Neutral);
                    if (!guards.Contains(u.Id))
                        Duty(s, u, s.ActiveMap.Buildings.Find(x => x.Id == m.Neutral).Anchor, m.Neutral, ECrownStrategicTask.Capture, 0);
                }

                foreach (var site in s.ActiveMap.Buildings.Where(x => Owner(s, p, x.Id) == -1 && !used.Contains(x.Id)).OrderBy(x => CrownNavigationCache.For(s).NearestBuildingDistance(s, s.ActiveMap.Buildings.IndexOf(x), p)))
                {
                    if (used.Count >= Settings(s).NeutralSlots)
                        break;
                    var field = CrownNavigationCache.For(s).BuildingField(s.ActiveMap.Buildings.IndexOf(site));
                    var u = friends.Where(x => !guards.Contains(x.Id) && Memory(br, x.Id).Neutral == null).OrderBy(x => field[Index(s, x.Cell)]).FirstOrDefault();
                    if (u == null || field[Index(s, u.Cell)] == int.MaxValue)
                        continue;
                    Memory(br, u.Id).Neutral = site.Id;
                    used.Add(site.Id);
                    Duty(s, u, site.Anchor, site.Id, ECrownStrategicTask.Capture, 0);
                }

                foreach (var site in s.ActiveMap.Buildings)
                    if (used.Contains(site.Id))
                        EnsureNeutralPoint(s, br, site);

                foreach (var u in friends)
                {
                    var m = Memory(br, u.Id);
                    if (guards.Contains(u.Id) || m.Neutral != null || u.CaptureProgress > 0)
                    {
                        m.PointId = null;
                        continue;
                    }

                    // A nearby neutral's force deficit takes precedence over ordinary points.
                    var neutral = br.Points.Where(pt => NeutralNeedsReinforcement(s, pt) && pt.Field[Index(s, u.Cell)] != int.MaxValue)
                        .OrderBy(pt => pt.Field[Index(s, u.Cell)]).FirstOrDefault();
                    if (neutral != null)
                    {
                        m.Neutral = neutral.Target;
                        m.PointId = null;
                        Duty(s, u, neutral.Cell, neutral.Target, ECrownStrategicTask.Capture, 0);
                        continue;
                    }

                    var current = br.Points.Find(x => x.Id == m.PointId);
                    if (RearNeutralCovered(s, current, u.Id))current = null;
                    bool arrived = current != null && CrownBoardRules.Footprint(u).DistanceTo(current.Cell) <= 1;
                    if (current == null || arrived && turn - m.Turn >= 2)
                    {
                        var possible = SimplePool<List<CrownAiStrategicPoint>>.Alloc();
                        possible.Clear();
                        var scores = SimplePool<List<double>>.Alloc();
                        scores.Clear();
                        try
                        {
                            foreach (var pt in br.Points)
                            {
                                if (pt.Id.StartsWith("N:", StringComparison.Ordinal))
                                    continue;
                                if (RearNeutralCovered(s, pt, u.Id))continue;
                                if (current != null && arrived && pt.Id != current.Id && !current.Neighbors.Contains(pt.Id))
                                    continue;
                                int g = pt.Field[Index(s, u.Cell)];
                                if (g == int.MaxValue)
                                    continue;
                                double score = pt.Score - g * Settings(s).DistancePenalty + ForwardBonus(s, current, pt) + CommitmentScore(s, pt, CommittedPower(s, br, pt, u.Id));
                                if (current == pt)
                                    score += Settings(s).StayBonus;
                                possible.Add(pt);
                                scores.Add(score);
                            }

                            int pick = Pick(br, scores, Settings(s).Temperature);
                            if (pick >= 0)
                                current = possible[pick];
                            else
                                br.Unreachable++;
                        }
                        finally
                        {
                            possible.Clear();
                            possible.CollectToPool();
                            scores.Clear();
                            scores.CollectToPool();
                        }
                    }

                    if (current != null)
                        Assign(s, br, u, current);
                }
                foreach (var point in br.Points)
                    if (point.Id.StartsWith("N:", StringComparison.Ordinal))RefreshNeutralPoint(s, point);
            }
            finally
            {
                friends.Clear();
                friends.CollectToPool();
                guards.Clear();
                guards.CollectToPool();
                used.Clear();
                used.CollectToPool();
            }
        }

        static void Assign(CrownBattleState s, CrownAiPointPlan br, CrownUnitState u, CrownAiStrategicPoint pt)
        {
            if (RearNeutralCovered(s, pt, u.Id))return;
            var m = Memory(br, u.Id);
            if (m.PointId != pt.Id)
            {
                br.Changes++;
                m.Turn = s.Armies[u.Owner].Info.OwnTurn;
            }

            m.PointId = pt.Id;
            if (pt.Target != null && Owner(s, u.Owner, pt.Target) == -1)
                m.Neutral = pt.Target;
            if (pt.Target != null && Owner(s, u.Owner, pt.Target) != -1 && CrownBoardRules.Footprint(u).DistanceTo(pt.Cell) > 2 && pt.Friendly < pt.Desired * Settings(s).StageRatio)
            {
                var path = CrownBoardRules.PathAStarQuery(s, CrownBoardRules.UnitData(u), new[] { u.Cell }, new[] { pt.Cell });
                if (path != null && path.Count > 0)
                {
                    Duty(s, u, path[Math.Max(0, path.Count - 5)], null, ECrownStrategicTask.Reinforce, 1);
                    return;
                }
            }

            Duty(s, u, pt.Cell, pt.Target, pt.Target == null ? ECrownStrategicTask.Reinforce : ECrownStrategicTask.Capture, pt.Target == null ? 1 : 0);
        }

        static void Duty(CrownBattleState s, CrownUnitState u, CrownCell cell, string target, ECrownStrategicTask kind, int radius)
        {
            var d = u.Strategy;
            int priority = target != null && Owner(s, u.Owner, target) == -1 ? 45 : kind == ECrownStrategicTask.Guard ? 50 : 35;
            if (d.Destination.Equals(cell) && d.TargetBuilding == target && d.Kind == kind)
            {
                d.Priority = priority;
                return;
            }
            d.Clear();
            d.Priority = priority;
            d.Owner = u.Owner;
            d.Kind = kind;
            d.Stance = ECrownBattleStance.Hurry;
            d.Destination = cell;
            d.TargetBuilding = target;
            d.Radius = radius;
            d.AssignedTurn = d.LastProgressTurn = s.Armies[u.Owner].Info.OwnTurn;
            u.SquadRole = ECrownSquadMemberRole.None;
        }

        static CrownAction? Economy(TaskContextCrownAi c, CrownAiPointPlan br)
        {
            var s = c.State;
            int p = s.CurrentPlayer;
            var role = CrownSetupRules.Role(s.Armies[p].Info.RoleId);
            ReserveDevelopment(s);
            if (br.DevelopedTurn != br.Turn)
            {
                var home = CrownTechnologyRules.Headquarters(s, p);
                var development = ChooseDevelopment(c, br, home, role);
                if (development.HasValue) return development;

                CrownMythicRitualCsvData mythic=null;
                if(!s.Armies[p].Ai.AiPlan.HasGoal && home!=null && s.Armies[p].Info.Faction==CrownFaction.Northern)
                    foreach(var candidate in DataApi.GetEnumerator<CrownMythicRitualCsvData>())
                    {
                        if(CrownMythicRitualRules.Problem(s,home,candidate.UnitId)!=null)continue;
                        var data=DataApi.GetData<CrownUnitCsvData>(candidate.UnitId);
                        var prior=mythic==null?null:DataApi.GetData<CrownUnitCsvData>(mythic.UnitId);
                        if(prior==null || data.Tier>prior.Tier || data.Tier==prior.Tier && data.Food>prior.Food)mythic=candidate;
                    }
                if(mythic!=null)
                {
                    var ritual=Action(s,CrownActionKind.BeginRitual);ritual.Building=home.Id;ritual.RecruitId=mythic.UnitId;return ritual;
                }
            }

            var bids = SimplePool<List<(CrownBuildingState site, CrownAiStrategicPoint point, string unit, double score)>>.Alloc();
            bids.Clear();
            var scores = SimplePool<List<double>>.Alloc();
            scores.Clear();
            try
            {
                bool neutralBids = false;
                foreach (var site in s.Buildings)
                {
                    if (site.Owner != p || site.Order == CrownOrderKind.Recruit || CrownEconomyRules.RecruitmentLimitReached(s,site) || !CrownEconomyRules.RecruitmentEnabled(s.ActiveMap.Buildings.Find(v => v.Id == site.Id)))
                        continue;
                    CrownAiStrategicPoint best = null;
                    double bestScore = double.NegativeInfinity;
                    int minimum = int.MaxValue;
                    bool neutralPriority = false;
                    var anchor = s.ActiveMap.Buildings.Find(v => v.Id == site.Id).Anchor;
                    foreach (var pt in br.Points)
                    {
                        if (RearNeutralCovered(s, pt))continue;
                        int g = pt.Field[Index(s, anchor)];
                        if (pt.Front)
                            minimum = Math.Min(minimum, g);
                        if (g == int.MaxValue)
                            continue;
                        bool needsNeutral = NeutralNeedsReinforcement(s, pt);
                        if (pt.Id.StartsWith("N:", StringComparison.Ordinal) && !needsNeutral)
                            continue;
                        if (neutralPriority && !needsNeutral)
                            continue;
                        double score = pt.Score - g * Settings(s).DistancePenalty + CommitmentScore(s, pt, CommittedPower(s, br, pt));
                        if (needsNeutral && !neutralPriority || score > bestScore)
                        {
                            best = pt;
                            bestScore = score;
                            neutralPriority = needsNeutral;
                        }
                    }

                    if (best == null)
                        continue;
                    string unit = ChooseUnit(s, br, site, best);
                    if (unit != null)
                    {
                        if (neutralBids && !neutralPriority)
                            continue;
                        if (neutralPriority && !neutralBids)
                        {
                            bids.Clear();
                            scores.Clear();
                            neutralBids = true;
                        }
                        double score = bestScore + (minimum <= 6 ? 10 : 0);
                        bids.Add((site, best, unit, score));
                        scores.Add(score);
                    }
                }

                int pick = Pick(br, scores, Settings(s).Temperature);
                if (pick < 0)
                    return null;
                var bid = bids[pick];
                var order = br.Orders.Find(x => x.Building == bid.site.Id);
                if (order == null)
                {
                    order = new()
                    {
                        Building = bid.site.Id
                    };
                    br.Orders.Add(order);
                }

                order.PointId = bid.point.Id;
                var a = Action(s, CrownActionKind.Recruit);
                a.Building = bid.site.Id;
                a.RecruitId = bid.unit;
                return a;
            }
            finally
            {
                bids.Clear();
                bids.CollectToPool();
                scores.Clear();
                scores.CollectToPool();
            }
        }

        const double ConstructionScore = 100;

        static CrownAction? ChooseDevelopment(TaskContextCrownAi c, CrownAiPointPlan br, CrownBuildingState home,
            CrownAiRoleData role)
        {
            var s = c.State;
            int player = s.CurrentPlayer;
            var army = s.Armies[player];
            var plan = army.Ai.AiPlan;
            // The planner submits one action at a time. Resume with the next decision after payment.
            if (plan.DecisionTurn != br.Turn)
            {
                plan.DecisionTurn = br.Turn;
                if (home != null && home.Order != CrownOrderKind.Upgrade && home.Tier < role.MaxBaseTier)
                {
                    if (!plan.HasGoal && ChooseNow("tier:" + (home.Tier + 1), UpgradeScore(c, home, role)))
                    {
                        plan.HasGoal = true;
                        plan.GoalTier = home.Tier + 1;
                        ReserveDevelopment(s);
                    }
                    if (plan.HasGoal && CrownEconomyRules.UpgradeProblem(s, home) == null)
                    {
                        var action = Action(s, CrownActionKind.Upgrade);
                        action.Building = home.Id;
                        return action;
                    }
                }
            }

            long food = Math.Max(0, army.Economy.Food - plan.ReserveFood);
            long gold = Math.Max(0, army.Economy.Gold - plan.ReserveGold);
            if (br.ResearchDecisionTurn != br.Turn)
            {
                br.ResearchDecisionTurn = br.Turn;
                bool surplus = food > 250 && gold > 100;
                if (home != null)
                    foreach (var id in role.ResearchOrder)
                    {
                        var tech = DataApi.GetData<CrownTechnologyCsvData>(id);
                        if (tech == null || tech.Food > food || tech.Gold > gold ||
                            (!surplus && (tech.Food > plan.SavedFood || tech.Gold > plan.SavedGold)) ||
                            CrownTechnologyRules.Problems(s, player, tech).Count != 0) continue;
                        if (ChooseNow(id, role.ResearchPriorities.TryGetValue(id, out double priority) ? priority : 100))
                        {
                            var action = Action(s, CrownActionKind.Research);
                            action.Building = home.Id;
                            action.TechnologyId = id;
                            return action;
                        }
                        break;
                    }
            }

            br.DevelopedTurn = br.Turn;
            return NextConstruction(s, player, Math.Min(food, plan.SavedFood), Math.Min(gold, plan.SavedGold));

            bool ChooseNow(string id, double score)
            {
                var scores = SimplePool<List<double>>.Alloc();
                var ids = SimplePool<List<string>>.Alloc();
                scores.Clear(); ids.Clear();
                try
                {
                    scores.Add(score); ids.Add(id);
                    string skip = "skip:" + id;
                    scores.Add(CrownAiScoring.Evaluate(c, "AiSkipDevelopmentScore", "development", skip));
                    ids.Add(skip);
                    return CrownAiScoring.Choose(c, scores, ids, "development", role.DevelopmentTemperature,
                        ref br.Random, retention:1) == 0;
                }
                finally
                {
                    scores.Clear(); scores.CollectToPool();
                    ids.Clear(); ids.CollectToPool();
                }
            }
        }

        static double SkipConstructionScore(CrownBattleState state, int player, CrownBuildingDefinition site)
        {
            double friendly = 0, enemy = 0;
            foreach (var unit in state.Units)
            {
                if (unit.Hp <= 0 || unit.Owner < 0 || CrownFrontTopology.Gap(CrownBoardRules.Footprint(unit), site) > 5) continue;
                if (unit.Owner == player) friendly += Power(state, unit);
                else if (Enemy(state, player, unit)) enemy += Power(state, unit);
            }
            if (enemy == 0) return 0;
            return friendly == 0 ? 200 : Math.Min(200, 50 * enemy / friendly);
        }

        static double ResourceConstructionScore(CrownAiRoleData role, CrownEconomyRules.SettlementPreview forecast, int extraFood, int extraGold)
        {
            double total = (double)forecast.IncomeFood + forecast.IncomeGold;
            double foodShare = total > 0 ? forecast.IncomeFood / total : .5;
            double targetShare = role.TargetFoodParts / ((double)role.TargetFoodParts + role.TargetGoldParts);
            double gap = targetShare - foodShare;
            return extraFood * (1 + 20 * Math.Max(0, gap)) + extraGold * (1 + 20 * Math.Max(0, -gap));
        }

        static CrownAction? NextConstruction(CrownBattleState s, int player, long food, long gold)
            => FindConstruction(s, player, food, gold, false);

        static CrownAction? FindConstruction(CrownBattleState s, int player, long food, long gold, bool availabilityOnly)
        {
            var role = CrownSetupRules.Role(s.Armies[player].Info.RoleId);
            var forecast = availabilityOnly ? default : CrownEconomyRules.PreviewNextTurn(s, player);
            var candidates = SimplePool<List<(CrownAction action, CrownSettlementStageDefinition stage)>>.Alloc();
            var scores = SimplePool<List<double>>.Alloc();
            var projected = SimplePool<List<CrownSettlementBuiltStage>>.Alloc();
            var siteScores = SimplePool<List<double>>.Alloc();
            siteScores.Clear();
            var replacement = SimplePool<CrownSettlementBuiltStage>.Alloc();
            candidates.Clear(); scores.Clear(); projected.Clear();
            try
            {
                CrownAction? fallback = null;
                foreach (var definition in s.ActiveMap.Buildings)
                {
                    if (definition.Headquarters || definition.SettlementMenu?.Routes == null) continue;
                    var site = CrownBoardRules.Building(s, definition.Id);
                    if (site == null || site.Owner != player || site.Order == CrownOrderKind.Construction) continue;
                    bool? buildHere = null;
                    foreach (var route in definition.SettlementMenu.Routes)
                    foreach (var stage in route.Stages)
                    {
                        if (CrownSettlementConstructionRules.Eligibility(definition, site, stage, route) != null ||
                            CrownUnitBonusRules.ConstructionProblem(s, site, stage) != null) continue;
                        var action = Action(s, CrownActionKind.Construction);
                        action.Building = site.Id;
                        action.ConstructionStageId = stage.Id;
                        if (CrownUnitBonusRules.RequiresConstructionSelection(s, site, stage.Id))
                        {
                            foreach (var id in CrownFactionCsvData.Get(s.Armies[player].Info.Faction).UnitIds)
                                if (CrownUnitBonusRules.CandidateProblem(s, site, id, stage.Id) == null)
                                { action.RecruitId = id; break; }
                            if (action.RecruitId == null) continue;
                        }
                        if (availabilityOnly) return action;
                        if (!buildHere.HasValue)
                        {
                            siteScores.Add(ConstructionScore);
                            siteScores.Add(SkipConstructionScore(s, player, definition));
                            buildHere = Pick(s.Armies[player].Ai.AiPlan.Points, siteScores, role.DevelopmentTemperature) == 0;
                            siteScores.Clear();
                        }
                        if (!buildHere.Value) continue;
                        if (!stage.Effects.Exists(e => e.Kind == ECrownSettlementEffectKind.Resource))
                        {
                            if (!fallback.HasValue && Affordable(stage)) fallback = action;
                            continue;
                        }

                        var holding = CrownActionRules.NextHolding(s, definition, player, s.Fog);
                        if (holding.Owner != player || holding.ClearConstruction) continue;
                        var before = CrownEconomyRules.BuildingIncomeWithStages(s, player, definition, site.Tier, holding.Prosperity, site.CompletedConstruction);
                        projected.Clear();
                        foreach (var built in site.CompletedConstruction)
                            if (built.RouteId != route.Id) projected.Add(built);
                        replacement.RouteId = route.Id;
                        replacement.StageId = stage.Id;
                        projected.Add(replacement);
                        var after = CrownEconomyRules.BuildingIncomeWithStages(s, player, definition, site.Tier, holding.Prosperity, projected);
                        double score = ResourceConstructionScore(role, forecast, after.Food - before.Food, after.Gold - before.Gold);
                        candidates.Add((action, stage));
                        scores.Add(score);
                    }
                }
                if (candidates.Count == 0) return fallback;
                int pick = Pick(s.Armies[player].Ai.AiPlan.Points, scores, role.DevelopmentTemperature);
                var selected = candidates[pick];
                return Affordable(selected.stage) ? selected.action : (CrownAction?)null;
            }
            finally
            {
                siteScores.Clear(); siteScores.CollectToPool();
                projected.Clear(); projected.CollectToPool();
                replacement.StageId = replacement.RouteId = null;
                SimplePool<CrownSettlementBuiltStage>.Collect(replacement);
                candidates.Clear(); candidates.CollectToPool();
                scores.Clear(); scores.CollectToPool();
            }

            bool Affordable(CrownSettlementStageDefinition stage)
            {
                var cost = CrownSettlementConstructionRules.Cost(s, player, stage);
                return cost.Food <= food && cost.Gold <= gold;
            }
        }

        static bool HasDevelopment(CrownBattleState s, int player, CrownAiRoleData role, CrownBuildingState home)
        {
            var army = s.Armies[player];
            if (home != null)
            {
                if (home.Tier < role.MaxBaseTier || !string.IsNullOrEmpty(army.Progression.Research.TechnologyId)) return true;
                foreach (var id in role.ResearchOrder)
                {
                    if (CrownTechnologyRules.Completed(army, id)) continue;
                    var technology = DataApi.GetData<CrownTechnologyCsvData>(id);
                    if (technology != null && !technology.Placeholder && technology.Tier <= home.Tier &&
                        CrownTechnologyRules.PrerequisitesMet(army, technology) && !CrownTechnologyRules.Locked(army, technology)) return true;
                }
            }
            foreach (var site in s.Buildings)
                if (site.Owner == player && site.Order == CrownOrderKind.Construction) return true;
            return FindConstruction(s, player, 0, 0, true).HasValue;
        }

        internal static void RecruitResources(CrownBattleState s, int player, out long food, out long gold)
        {
            var army = s.Armies[player];
            bool reserve = army.Info.Control == CrownPlayerControl.RoleAi;
            var plan = army.Ai.AiPlan;
            food = Math.Max(0, (long)army.Economy.Food - (reserve ? Math.Max(plan.SavedFood, plan.ReserveFood) : 0));
            gold = Math.Max(0, (long)army.Economy.Gold - (reserve ? Math.Max(plan.SavedGold, plan.ReserveGold) : 0));
        }

        internal static void ReserveDevelopment(CrownBattleState s) => RefreshUpgradeReserve(s, s.CurrentPlayer);

        static void RefreshUpgradeReserve(CrownBattleState s, int player)
        {
            var army = s.Armies[player];
            var p = army.Ai.AiPlan;
            p.ReserveFood = p.ReserveGold = 0;
            var home = CrownTechnologyRules.Headquarters(s, player);
            var role = army.Info.Control == CrownPlayerControl.RoleAi ? CrownSetupRules.Role(army.Info.RoleId) : null;
            if (role == null || !HasDevelopment(s, player, role, home))
            {
                p.SavedFood = p.SavedGold = 0;
                p.HasGoal = false;
                p.GoalTier = 0;
                p.BudgetTurn = army.Info.OwnTurn;
                return;
            }
            bool newTurn = army.Info.OwnTurn > 0 && p.BudgetTurn != army.Info.OwnTurn;
            p.SavedFood = Math.Clamp(p.SavedFood + (newTurn ? role.DevelopmentFundFoodPerTurn : 0), 0, Math.Max(0, army.Economy.Food));
            p.SavedGold = Math.Clamp(p.SavedGold + (newTurn ? role.DevelopmentFundGoldPerTurn : 0), 0, Math.Max(0, army.Economy.Gold));
            p.BudgetTurn = army.Info.OwnTurn;
            if (!p.HasGoal || home == null || home.Order == CrownOrderKind.Upgrade ||
                p.GoalTier != home.Tier + 1 || p.GoalTier > Math.Min(3, role.MaxBaseTier))
            {
                p.HasGoal = false;
                p.GoalTier = 0;
                return;
            }
            var rules = DataApi.GetData<CrownRulesData>();
            p.ReserveFood = rules.UpgradeFood[home.Tier - 1];
            p.ReserveGold = rules.UpgradeGold[home.Tier - 1];
        }

        internal static void PaidDevelopment(CrownBattleState s, int player, int food, int gold)
        {
            var plan = s.Armies[player].Ai.AiPlan;
            plan.SavedFood = Math.Max(0, plan.SavedFood - food);
            plan.SavedGold = Math.Max(0, plan.SavedGold - gold);
            RefreshUpgradeReserve(s, player);
        }

        internal static void Paid(CrownBattleState s, CrownBuildingState b, ICrownUnitStats d)
        {
            b.AiMobilizationId = 0;
            b.AiObjective = null;
            b.AiObjectiveKind = ECrownStrategicTask.None;
        }

        internal static void AttachProduced(CrownBattleState s, CrownBuildingState b, CrownUnitState u)
        {
            var br = s.Armies[b.Owner].Ai.AiPlan.Points;
            if (br == null || !br.Initialized)
                return;
            var order = br.Orders.Find(x => x.Building == b.Id);
            var point = br.Points.Find(x => x.Id == order?.PointId);
            if (point != null)
                Assign(s, br, u, point);
        }

        static CrownCell Legal(CrownBattleState s, CrownCell goal)
        {
            var nav = CrownNavigationCache.For(s);
            if (nav.TerrainCost(CrownMovement.Foot, goal) >= 0)
                return goal;
            var m = s.ActiveMap;
            CrownCell best = default;
            int distance = int.MaxValue;
            for (int y = 0; y < m.Height; y++)
                for (int x = 0; x < m.Width; x++)
                {
                    var c = new CrownCell(x, y);
                    int d = c.Distance(goal);
                    if (d < distance && nav.TerrainCost(CrownMovement.Foot, c) >= 0)
                    {
                        best = c;
                        distance = d;
                    }
                }

            return best;
        }

        static List<CrownCell> Path(CrownBattleState s, CrownCell a, CrownCell z) => CrownBoardRules.PathAStarQuery(s, CrownNavigationQuery.Foot, new[] { a }, new[] { z });
        static void BuildPoints(CrownBattleState s, CrownAiPointPlan br)
        {
            RecyclePoints(br);
            int p = s.CurrentPlayer;
            var m = s.ActiveMap;
            var nav = CrownNavigationCache.For(s);
            var own = SimplePool<List<CrownCell>>.Alloc();
            own.Clear();
            var hostile = SimplePool<List<CrownCell>>.Alloc();
            hostile.Clear();
            var known = SimplePool<List<int>>.Alloc();
            known.Clear();
            var candidates = SimplePool<List<CrownCell>>.Alloc();
            candidates.Clear();
            var frontCells = SimplePool<HashSet<CrownCell>>.Alloc();
            frontCells.Clear();
            try
            {
                for (int i = 0; i < m.Buildings.Count; i++)
                {
                    int owner = s.Intel[p].BuildingOwners[i];
                    known.Add(owner);
                    if (owner == p)
                    {
                        own.Add(m.Buildings[i].Anchor);
                        own.AddRange(m.Buildings[i].Members);
                    }
                    else if (owner >= 0 && CrownTeamRules.IsEnemy(s, p, owner))
                    {
                        hostile.Add(m.Buildings[i].Anchor);
                        hostile.AddRange(m.Buildings[i].Members);
                    }
                }

                if (hostile.Count == 0)
                    for (int i = 0; i < m.Buildings.Count; i++)
                        if (known[i] == -1)
                            hostile.Add(m.Buildings[i].Anchor);
                var friendField = nav.FootDistances(own);
                var enemyField = nav.FootDistances(hostile);
                for (int y = 0; y < m.Height; y++)
                    for (int x = 0; x < m.Width; x++)
                    {
                        var c = new CrownCell(x, y);
                        int ix = Index(s, c);
                        if (nav.TerrainCost(CrownMovement.Foot, c) < 0)
                            continue;
                        bool edge = false, front = false;
                        {
                            if (friendField[ix] == int.MaxValue || enemyField[ix] == int.MaxValue || friendField[ix] > enemyField[ix])
                                continue;
                            for (int n = 0; n < 4; n++)
                            {
                                var a = CrownBoardRules.Neighbor(c, n);
                                if (!m.InBounds(a) || nav.TerrainCost(CrownMovement.Foot, a) < 0)
                                    continue;
                                int j = Index(s, a);
                                if (friendField[j] > enemyField[j])
                                {
                                    edge = front = true;
                                    break;
                                }
                            }
                        }

                        if (edge)
                        {
                            candidates.Add(c);
                            if (front)
                                frontCells.Add(c);
                        }
                    }

                candidates.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
                var points = br.Points;
                foreach (var cell in candidates)
                {
                    if (points.Any(x => x.Cell.Distance(cell) < 3))
                        continue;
                    bool front = frontCells.Contains(cell) || frontCells.Any(x => x.Distance(cell) <= 1);
                    points.Add(NewPoint(br, "B:" + cell.X + ":" + cell.Y, cell, front));
                }

                if (!points.Any(x => x.Front))
                    br.NoFrontTurns++;
                var astate = s.Armies[p];
                var forecast = CrownEconomyRules.PreviewNextTurn(s, p);
                double fill = (double)CrownEconomyRules.SupplyUsed(s, p) / Math.Max(1, CrownEconomyRules.SupplyCapacity(s, p));
                bool enough = fill > .60 && forecast.IncomeFood > forecast.RepairFood && forecast.IncomeGold >= forecast.RepairGold+forecast.UpkeepGold && astate.Economy.Food >= 60;
                bool dangerous = s.Units.Any(u => Enemy(s, p, u) && m.Buildings.Any(b => b.Headquarters && Owner(s, p, b.Id) == p && CrownFrontTopology.Gap(CrownBoardRules.Footprint(u), b) <= 5));
                br.Attack = enough && !dangerous || br.Attack && !dangerous && fill > .42 && astate.Info.OwnTurn - br.AttackSince < 8;
                if (br.Attack)
                {
                    if (br.AttackSince < 0)
                        br.AttackSince = astate.Info.OwnTurn;
                    br.AttackTurns++;
                    Stretch(s, br);
                }
                else
                {
                    br.AttackSince = -1;
                    br.Objective = null;
                }

                double referencePower = 160;
                {
                    var basic = CrownSetupRules.Role(astate.Info.RoleId).AllowedUnits.Select(id => CrownAttributeRules.ForPlayer(s, p, id)).Where(d => d != null && d.Tier == 1 && !d.Healer).ToList();
                    if (basic.Count > 0)
                        referencePower = basic.Average(d => CrownCombatPowerRules.Evaluate(d, d.Hp, d.Shield, d.Armor));
                }

                if (Settings(s).MultiRoute && br.Attack)
                    AddRoutePoints(s, br);
                foreach (var site in m.Buildings)
                    if (NearbyNeutral(s, site) || Owner(s, p, site.Id) == -1 && br.Members.Any(member => member.Neutral == site.Id))
                        EnsureNeutralPoint(s, br, site);
                foreach (var pt in br.Points)
                {
                    pt.Field = CrownAiPlanner.InfantryGField(s, pt.Cell);
                    pt.EnemyDistance = enemyField[Index(s, pt.Cell)];
                    pt.Friendly = pt.Enemy = pt.Committed = 0;
                    foreach (var u in s.Units)
                    {
                        if (u.Hp <= 0)
                            continue;
                        int d = CrownBoardRules.Footprint(u).DistanceTo(pt.Cell);
                        double weight = LocalWeight(d, Settings(s));
                        if (weight <= 0)
                            continue;
                        if (CrownTeamRules.SameTeam(s, p, u.Owner) && (u.Owner == p || CrownBoardRules.UnitVisible(s, p, u)))
                            pt.Friendly += Power(s, u) * weight;
                        else if (Enemy(s, p, u))
                            pt.Enemy += Power(s, u) * weight;
                    }

                    double ratio = pt.Enemy > 0 ? pt.Friendly / pt.Enemy : 99;
                    double stance = pt.Enemy <= 0 ? 0 : ratio <= 1 ? 8 + 10 * ratio : 18 / (1 + 1.25 * (ratio - 1));
                    int boundary = Math.Min(Math.Min(pt.Cell.X, m.Width - 1 - pt.Cell.X), Math.Min(pt.Cell.Y, m.Height - 1 - pt.Cell.Y));
                    pt.Desired = Math.Max(80, pt.Enemy * 1.25);
                    if (pt.Target != null)
                    {
                        pt.Desired = Math.Max(referencePower * 3, pt.Enemy * 1.35);
                    }

                    {
                        pt.Score = Settings(s).PointBase + stance + (pt.Target != null ? Settings(s).TargetBonus : 0) - (boundary < 2 ? Settings(s).BoundaryPenalty : 0) - (pt.Front ? 0 : 1000);
                        if (pt.Route != null)
                        {
                            pt.Desired = Math.Max(referencePower * 2, pt.Enemy * 1.25);
                            double reserved = CommittedPower(s, br, pt);
                            pt.Score += Settings(s).RouteNeedBonus * Math.Clamp(1 - reserved / Math.Max(1, pt.Desired), 0, 1);
                        }
                    }

                    if (pt.Id.StartsWith("N:", StringComparison.Ordinal))
                        RefreshNeutralPoint(s, pt);
                }

                foreach (var a in br.Points)
                    foreach (var b in br.Points)
                    {
                        if (a == b || a.Cell.Distance(b.Cell) > 6)
                            continue;
                        if (a.Field[Index(s, b.Cell)] <= 6)
                            a.Neighbors.Add(b.Id);
                    }
            }
            finally
            {
                own.Clear();
                own.CollectToPool();
                hostile.Clear();
                hostile.CollectToPool();
                known.Clear();
                known.CollectToPool();
                candidates.Clear();
                candidates.CollectToPool();
                frontCells.Clear();
                frontCells.CollectToPool();
            }
        }

        static void Stretch(CrownBattleState s, CrownAiPointPlan br)
        {
            int p = s.CurrentPlayer;
            var m = s.ActiveMap;
            var nav = CrownNavigationCache.For(s);
            var candidates = SimplePool<List<CrownBuildingDefinition>>.Alloc();
            candidates.Clear();
            var scores = SimplePool<List<double>>.Alloc();
            scores.Clear();
            var affected = SimplePool<List<CrownAiStrategicPoint>>.Alloc();
            affected.Clear();
            try
            {
                foreach (var site in m.Buildings)
                {
                    int owner = Owner(s, p, site.Id);
                    if (owner < 0 || !CrownTeamRules.IsEnemy(s, p, owner))
                        continue;
                    double distance = double.MaxValue;
                    foreach (var pt in br.Points.Where(x => x.Front))
                        distance = Math.Min(distance, nav.BuildingField(m.Buildings.IndexOf(site))[Index(s, pt.Cell)]);
                    if (distance >= int.MaxValue)
                        continue;
                    var income = CrownEconomyRules.KnownBuildingIncome(s, p, site);
                    double score = (site.Headquarters ? 100 : 30) + income.Food * .3 + income.Gold * .6 + income.Tribute*.6 - distance * .7;
                    if (br.Objective == site.Id)
                        score += 50;
                    candidates.Add(site);
                    scores.Add(score);
                }

                int selected = Pick(br, scores, Settings(s).Temperature);
                if (selected < 0)
                    return;
                var target = candidates[selected];
                br.Objective = target.Id;
                var field = nav.BuildingField(m.Buildings.IndexOf(target));
                var root = br.Points.Where(x => x.Front).OrderBy(x => field[Index(s, x.Cell)]).FirstOrDefault();
                if (root == null)
                    return;
                var before = root.Cell;
                root.Target = target.Id;
                root.Cell = Legal(s, target.Anchor);
                root.Id = "A:" + target.Id;
                root.Front = true;
                foreach (var point in br.Points)
                    if (point != root && point.Cell.Distance(before) <= 6)
                        affected.Add(point);
                foreach (var neighbor in affected)
                {
                    var old = neighbor.Cell;
                    var route = Path(s, old, root.Cell);
                    if (route != null && route.Count > 1)
                        neighbor.Cell = route[Math.Min(route.Count - 1, (route.Count - 1) / 2)];
                    neighbor.Temporary = true;
                    neighbor.Front = true;
                    neighbor.Id = "S:" + old.X + ":" + old.Y;
                    AddSide(s, br, neighbor.Cell, root.Cell, target.Id);
                    AddSide(s, br, old, neighbor.Cell, null);
                }

                if (affected.Count == 0)
                    AddSide(s, br, before, root.Cell, target.Id);
            }
            finally
            {
                candidates.Clear();
                candidates.CollectToPool();
                scores.Clear();
                scores.CollectToPool();
                affected.Clear();
                affected.CollectToPool();
            }
        }

        static void AddSide(CrownBattleState s, CrownAiPointPlan br, CrownCell from, CrownCell to, string target)
        {
            var cells = Path(s, from, to);
            if (cells == null)
                return;
            for (int i = 3; i < cells.Count - 1; i += 3)
            {
                var c = cells[i];
                if (br.Points.Any(x => x.Cell.Distance(c) < 2))
                    continue;
                br.Points.Add(NewPoint(br, "T:" + c.X + ":" + c.Y, c, true, true));
            }
        }

        static void BuildIslandRoutes(CrownBattleState s, CrownAiPointPlan br)
        {
            var m = s.ActiveMap;
            var nav = CrownNavigationCache.For(s);
            int size = m.Width * m.Height;
            br.IslandByCell = Enumerable.Repeat(-1, size).ToArray();
            br.IslandRoutes = new List<CrownAiIslandRoute>();
            var bridge = new bool[size];
            foreach (var terrain in m.Terrain)
                if ((int)terrain.Terrain == 7)
                    bridge[Index(s, terrain.Cell)] = true;
            var queue = new Queue<int>();
            int island = 0;
            for (int first = 0; first < size; first++)
            {
                var origin = new CrownCell(first % m.Width, first / m.Width);
                if (bridge[first] || br.IslandByCell[first] >= 0 || nav.TerrainCost(CrownMovement.Foot, origin) < 0)
                    continue;
                br.IslandByCell[first] = island;
                queue.Enqueue(first);
                while (queue.Count > 0)
                {
                    int ix = queue.Dequeue();
                    var c = new CrownCell(ix % m.Width, ix / m.Width);
                    for (int n = 0; n < 4; n++)
                    {
                        var next = CrownBoardRules.Neighbor(c, n);
                        if (!m.InBounds(next))
                            continue;
                        int j = Index(s, next);
                        if (!bridge[j] && br.IslandByCell[j] < 0 && nav.TerrainCost(CrownMovement.Foot, next) >= 0)
                        {
                            br.IslandByCell[j] = island;
                            queue.Enqueue(j);
                        }
                    }
                }

                island++;
            }

            var visited = new bool[size];
            for (int first = 0; first < size; first++)
            {
                if (!bridge[first] || visited[first])
                    continue;
                visited[first] = true;
                queue.Enqueue(first);
                var route = new CrownAiIslandRoute();
                var shores = new Dictionary<int, CrownCell>();
                while (queue.Count > 0)
                {
                    int ix = queue.Dequeue();
                    var c = new CrownCell(ix % m.Width, ix / m.Width);
                    route.Cells.Add(c);
                    for (int n = 0; n < 4; n++)
                    {
                        var next = CrownBoardRules.Neighbor(c, n);
                        if (!m.InBounds(next))
                            continue;
                        int j = Index(s, next);
                        if (bridge[j] && !visited[j])
                        {
                            visited[j] = true;
                            queue.Enqueue(j);
                        }
                        else if (!bridge[j] && br.IslandByCell[j] >= 0 && !shores.ContainsKey(br.IslandByCell[j]))
                            shores[br.IslandByCell[j]] = next;
                    }
                }

                if (shores.Count != 2)
                    continue;
                var ids = shores.Keys.OrderBy(x => x).ToArray();
                route.A = ids[0];
                route.B = ids[1];
                route.Id = "bridge-" + route.A + "-" + route.B;
                route.ShoreA = shores[route.A];
                route.ShoreB = shores[route.B];
                double x = route.Cells.Average(c => c.X), y = route.Cells.Average(c => c.Y);
                route.Center = route.Cells.OrderBy(c => Math.Abs(c.X - x) + Math.Abs(c.Y - y)).ThenBy(c => c.Y).ThenBy(c => c.X).First();
                br.IslandRoutes.Add(route);
            }
        }

        static void AddRoutePoints(CrownBattleState s, CrownAiPointPlan br)
        {
            if (br.IslandRoutes == null || br.IslandRoutes.Count == 0)
                return;
            int p = s.CurrentPlayer;
            var m = s.ActiveMap;
            var own = SimplePool<HashSet<int>>.Alloc();
            own.Clear();
            var hostile = SimplePool<HashSet<int>>.Alloc();
            hostile.Clear();
            var candidates = SimplePool<List<CrownBuildingDefinition>>.Alloc();
            candidates.Clear();
            try
            {
                for (int i = 0; i < m.Buildings.Count; i++)
                {
                    int region = br.IslandByCell[Index(s, m.Buildings[i].Anchor)], owner = s.Intel[p].BuildingOwners[i];
                    if (region < 0)
                        continue;
                    if (owner == p)
                        own.Add(region);
                    else if (owner >= 0 && CrownTeamRules.IsEnemy(s, p, owner))
                        hostile.Add(region);
                }

                foreach (var route in br.IslandRoutes)
                    foreach (bool reverse in new[]
                    {
                        false,
                        true
                    }

                    )
                    {
                        int from = reverse ? route.B : route.A, to = reverse ? route.A : route.B;
                        if (!own.Contains(from) || own.Contains(to) && !hostile.Contains(to))
                            continue;
                        var shore = reverse ? route.ShoreB : route.ShoreA;
                        candidates.Clear();
                        foreach (var site in m.Buildings)
                        {
                            int owner = Owner(s, p, site.Id);
                            if (br.IslandByCell[Index(s, site.Anchor)] == to && owner != p && (owner == -1 || owner >= 0 && CrownTeamRules.IsEnemy(s, p, owner)))
                                candidates.Add(site);
                        }

                        var target = candidates.OrderBy(site =>
                        {
                            int ix = m.Buildings.IndexOf(site), g = CrownNavigationCache.For(s).BuildingField(ix)[Index(s, shore)];
                            int owner = s.Intel[p].BuildingOwners[ix];
                            return g + (owner >= 0 ? -4 : 0);
                        }).FirstOrDefault();
                        if (target == null)
                            continue;
                        var pt = NewPoint(br, "L:" + route.Id + ":" + to, Legal(s, target.Anchor), true, true, target.Id, route.Id);
                        br.Points.Add(pt);
                        int start = br.Points.Count;
                        AddSide(s, br, shore, pt.Cell, null);
                        for (int j = start; j < br.Points.Count; j++)
                            br.Points[j].Route = route.Id;
                    }
            }
            finally
            {
                own.Clear();
                own.CollectToPool();
                hostile.Clear();
                hostile.CollectToPool();
                candidates.Clear();
                candidates.CollectToPool();
            }
        }

        static string ChooseUnit(CrownBattleState s, CrownAiPointPlan br, CrownBuildingState site, CrownAiStrategicPoint pt)
        {
            var role = CrownSetupRules.Role(s.Armies[s.CurrentPlayer].Info.RoleId);
            var ids = SimplePool<List<string>>.Alloc();
            ids.Clear();
            var scores = SimplePool<List<double>>.Alloc();
            scores.Clear();
            var threats = SimplePool<List<CrownUnitState>>.Alloc();
            threats.Clear();
            var goals = SimplePool<List<CrownCell>>.Alloc();
            goals.Clear();
            goals.Add(pt.Cell);
            try
            {
                double threatWeight = 0;
                int ranged = 0, living = 0;
                foreach (var u in s.Units)
                {
                    if (u.Owner == s.CurrentPlayer)
                    {
                        living++;
                        if (CrownBoardRules.UnitData(u).MaxRange > 1)
                            ranged++;
                    }

                    if (Enemy(s, s.CurrentPlayer, u))
                    {
                        double w = LocalWeight(CrownBoardRules.Footprint(u).DistanceTo(pt.Cell), Settings(s));
                        if (w > 0)
                        {
                            threats.Add(u);
                            threatWeight += w;
                        }
                    }
                }

                var anchor = s.ActiveMap.Buildings.Find(b => b.Id == site.Id).Anchor;
                var economy = s.Armies[s.CurrentPlayer].Economy;
                var forecast = CrownEconomyRules.PreviewNextTurn(s, s.CurrentPlayer);
                int headquartersTier = CrownEconomyRules.HeadquartersTier(s, s.CurrentPlayer);
                foreach (var entry in role.Roster)
                {
                    string id = entry.UnitId;
                    var data = DataApi.GetData<CrownUnitCsvData>(id);
                    if (data == null || CrownEconomyRules.RecruitProblems(s, site, data).Count != 0)
                        continue;
                    var d = CrownAttributeRules.ForPlayer(s, s.CurrentPlayer, id);
                    int travel = CrownNavigationCache.For(s).Distances(d, goals, false)[Index(s, anchor)];
                    if (travel == int.MaxValue)
                        continue;
                    double power = CrownCombatPowerRules.Evaluate(d, d.Hp, d.Shield, d.Armor), reload = d.Reload ? 1.5 : 1;
                    double baseScore = power / Math.Max(1, d.Supply) * (threats.Count > 0 ? .35 : 1) + d.Move * 1.5;
                    double score = baseScore * entry.RecruitBaseMultiplier - travel / (double)Math.Max(1, d.Move) * 2;
                    score += entry.AffordableRecruitAdjustment(headquartersTier);
                    score -= role.StrategicPoints.MilitiaRecruitPenalty(headquartersTier, d.Tags);
                    // RecruitProblems already checked the price against resources left after reserves.
                    if (d.Food > 0)
                        score += entry.AffordableFoodBonus;
                    if (d.Gold > 0)
                        score += role.StrategicPoints.AffordableGoldUnitBonus;
                    score -= 40d * d.Food / Math.Max(100, economy.Food + 2 * Math.Max(0, forecast.IncomeFood - forecast.RepairFood) + 100);
                    score -= 40d * d.Gold / Math.Max(60, economy.Gold + 2 * Math.Max(0, forecast.IncomeGold - forecast.RepairGold-forecast.UpkeepGold) + 60);
                    var recruitDefinition=DataApi.GetData<CrownUnitCsvData>(d.Id);
                    score -= 40d * CrownEconomyRules.RecruitTributeCost(s,site,id) / Math.Max(60,economy.Tribute+2*Math.Max(0,forecast.IncomeTribute)+60);
                    score -= 40d * CrownEconomyRules.GoldUpkeep(s,site.Owner,recruitDefinition) / Math.Max(25,economy.Gold+2*Math.Max(0,forecast.IncomeGold-forecast.UpkeepGold-forecast.RepairGold)+25);
                    if (threats.Count > 0)
                    {
                        double output = 0, incoming = 0;
                        foreach (var enemy in threats)
                        {
                            double w = LocalWeight(CrownBoardRules.Footprint(enemy).DistanceTo(pt.Cell), Settings(s));
                            output += CrownCombatRules.Damage(s, d, enemy) * Math.Max(1, d.Strikes) / reload * w;
                            var e = CrownBoardRules.UnitData(enemy);
                            incoming += CrownCombatRules.BaseDamage(e, d) * Math.Max(1, e.Strikes) / (e.Reload ? 1.5 : 1) * w;
                        }

                        output /= threatWeight;
                        incoming /= threatWeight;
                        score += output / Math.Max(1, d.Supply) * 14 + Math.Min(5, d.Hp / Math.Max(1, incoming)) * 6;
                    }

                    double share = (ranged + (d.MaxRange > 1 ? 1 : 0)) / (double)Math.Max(1, living + 1);
                    if (d.MaxRange > 1)
                        score -= Math.Max(0, share - .4) * 80;
                    if (d.Healer)
                    {
                        int wounded = 0;
                        foreach (var u in s.Units)
                            if (u.Owner == s.CurrentPlayer && u.Hp < CrownBoardRules.UnitData(u).Hp && CrownBoardRules.Footprint(u).DistanceTo(pt.Cell) <= Settings(s).LocalRadius)
                                wounded++;
                        score += wounded * 12 - 20;
                    }

                    ids.Add(id);
                    scores.Add(score);
                }

                int pick = Pick(br, scores, Settings(s).RecruitTemperature);
                return pick < 0 ? null : ids[pick];
            }
            finally
            {
                ids.Clear();
                ids.CollectToPool();
                scores.Clear();
                scores.CollectToPool();
                threats.Clear();
                threats.CollectToPool();
                goals.Clear();
                goals.CollectToPool();
            }
        }
    }

    [TaskComment("Plan independent strategic points and island routes, spend on development/recruitment, then issue one unit action.")]
    public sealed class TaskOnceCrownAiPlan : TaskOnceBase
    {
        public enum EField
        {
        }

        protected override void RegisterFields()
        {
        }

        protected override EOnceState OnExecute()
        {
            CrownAiFiveLayers.Plan((TaskContextCrownAi)TaskContext);
            return EOnceState.Succeeded;
        }
    }
}
