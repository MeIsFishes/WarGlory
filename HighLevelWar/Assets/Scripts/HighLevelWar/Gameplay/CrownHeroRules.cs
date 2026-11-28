using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownHeroRules
    {
        public const int RecruitmentGold = 50;
        public const int SecondRecruitmentGold = 200;
        public const int RecruitmentLimit = 2;
        public const int RevivalGold = 300, RevivalDiscountPerTurn = 60;
        public const int Supply = 5;
        public static CrownHeroCsvData Definition(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            foreach (var hero in DataApi.GetEnumerator<CrownHeroCsvData>())
                if (hero.UnitId == unitId) return hero;
            return null;
        }
        public static bool IsHero(ICrownUnitStats unit) => unit != null && (unit.Tags & ECrownUnitTag.Hero) != 0;
        public static List<CrownHeroCsvData> Roster(CrownFaction faction)
        {
            var result = new List<CrownHeroCsvData>();
            foreach (var hero in DataApi.GetEnumerator<CrownHeroCsvData>()) if (hero.Faction == faction) result.Add(hero);
            result.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return result;
        }
        public static bool OwnedOrPending(CrownBattleState state, int owner, string unitId, CrownBuildingState excludeOrder = null)
        {
            foreach (var unit in state.Units) if (RosterOwner(unit) == owner && unit.UnitId == unitId && unit.Summon == null) return true;
            foreach (var unit in state.FallenHeroes) if (RosterOwner(unit) == owner && unit.UnitId == unitId) return true;
            foreach (var building in state.Buildings)
                if (!ReferenceEquals(building, excludeOrder) && building.Owner == owner && building.Order == CrownOrderKind.Recruit &&
                    building.UnitId == unitId && CrownEconomyRules.PendingUnits(building) > 0) return true;
            return false;
        }
        public static int OccupiedSlots(CrownBattleState state,int owner,CrownBuildingState excludeOrder=null)
        {
            int count=0;
            foreach(var unit in state.Units)
                if(RosterOwner(unit)==owner && unit.Summon==null && Definition(unit.UnitId)!=null)count++;
            foreach(var unit in state.FallenHeroes)if(RosterOwner(unit)==owner)count++;
            foreach(var building in state.Buildings)
                if(!ReferenceEquals(building,excludeOrder) && building.Owner==owner && building.Order==CrownOrderKind.Recruit &&
                    Definition(building.UnitId)!=null)count+=CrownEconomyRules.PendingUnits(building);
            return count;
        }
        public static int RecruitmentCost(CrownBattleState state,int owner)
            =>OccupiedSlots(state,owner)==0?RecruitmentGold:SecondRecruitmentGold;
        public static int RosterOwner(CrownUnitState unit)=>unit.HeroRecruiter>0?unit.HeroRecruiter-1:unit.Owner;
        public static CrownUnitState HeroInSlot(CrownBattleState state,int owner,int index,out string unitId)
        {
            unitId=null;
            if(index<0)return null;
            // Creation IDs keep the original recruitment order through deaths, returns and snapshot reads.
            var owned=SimplePool<List<CrownUnitState>>.Alloc();
            try
            {
                foreach(var unit in state.Units)
                    if(RosterOwner(unit)==owner && unit.Summon==null && Definition(unit.UnitId)!=null)owned.Add(unit);
                foreach(var unit in state.FallenHeroes)if(RosterOwner(unit)==owner)owned.Add(unit);
                if(index<owned.Count)
                {
                    owned.Sort((a,b)=>a.Id.CompareTo(b.Id));
                    var unit=owned[index];unitId=unit.UnitId;return unit;
                }
                index-=owned.Count;
            }
            finally{owned.Clear();owned.CollectToPool();}
            foreach(var building in state.Buildings)
                if(building.Owner==owner && building.Order==CrownOrderKind.Recruit && Definition(building.UnitId)!=null)
                    for(int i=0;i<CrownEconomyRules.PendingUnits(building);i++)if(index--==0){unitId=building.UnitId;return null;}
            return null;
        }
        public static string UnitInSlot(CrownBattleState state,int owner,int index)
        {HeroInSlot(state,owner,index,out var id);return id;}
        public static int RevivalCost(CrownBattleState state,CrownUnitState hero)
        {
            long turns=Math.Max(0L,(long)state.Armies[RosterOwner(hero)].Info.OwnTurn-hero.HeroDeathOwnTurn);
            return (int)Math.Max(0L,RevivalGold-turns*RevivalDiscountPerTurn);
        }
        public static bool CollectRevivalPlacements(CrownBattleState state,CrownUnitState hero,CrownBuildingState building,
            CrownBuildingDefinition definition,HashSet<CrownCell> anchors=null)
        {
            int player=state.CurrentPlayer;
            if(hero==null || RosterOwner(hero)!=player || !state.FallenHeroes.Contains(hero) ||
                state.Armies[player].Economy.Gold<RevivalCost(state,hero) || building?.Owner!=player ||
                CrownEconomyRules.Blocked(state,building,false,true))return false;
            return CrownEconomyRules.CollectRecruitPlacements(state,building,definition,CrownAttributeRules.ForPlayer(state,player,hero.UnitId),anchors);
        }
        public static bool CanChooseRevival(CrownBattleState state,CrownUnitState hero)
        {
            if(state.Phase!=CrownPhase.Ready)return false;
            foreach(var definition in CrownBoardRules.Map(state).Buildings)
                if(CollectRevivalPlacements(state,hero,CrownBoardRules.Building(state,definition.Id),definition))return true;
            return false;
        }
        internal static void SettleRemovedUnit(CrownBattleState state,CrownUnitState unit)
        {
            int owner=RosterOwner(unit);
            if(owner<0 || unit.Summon!=null || Definition(unit.UnitId)==null || state.Armies[owner].Info.Defeated)
            {unit.CollectToPool();return;}
            // A retiring controller can also withdraw a living hero recruited by a surviving player.
            unit.Hp=0;unit.Owner=owner;
            unit.HeroDeathOwnTurn=state.Armies[owner].Info.OwnTurn;
            unit.Channel=null;
            unit.ArrivalBuilding=unit.CaptureBuilding=null;
            unit.VillageArrival=unit.CaptureProgress=0;
            unit.Strategy?.Clear();unit.AiFieldReserve=false;unit.AiCompletedObjective=null;unit.SquadRole=ECrownSquadMemberRole.None;
            unit.MovementPresentationOperation=unit.MovementSpent=0;
            unit.TemporaryArmor=unit.TemporaryMove=unit.FormationShieldRemaining=unit.FormationShieldGrantedTurn=0;
            CrownTemporaryShieldRules.Clear(unit);
            CrownBuffRules.ClearBattlefieldEffects(unit);
            foreach(var intel in state.Intel)intel?.RevealedUnits.Remove(unit.Id);
            unit.AttributesReady=false;
            state.FallenHeroes.Add(unit);
        }
        public static string Revive(CrownBattleState state,CrownBuildingState building,int unitId,CrownCell? destination)
        {
            var hero=state.FallenHeroes.Find(u=>u.Id==unitId && RosterOwner(u)==state.CurrentPlayer);
            if(hero==null || !destination.HasValue)return LocApi.GetLocText("CROWN_TEXT_0006");
            if(building==null || !state.Buildings.Contains(building))return LocApi.GetLocText("CROWN_TEXT_0197");
            string error=CrownEconomyRules.BuildingError(state,building,false,true);
            if(error!=null)return error;
            var army=state.Armies[state.CurrentPlayer];
            int cost=RevivalCost(state,hero);
            if(army.Economy.Gold<cost)return LocApi.GetLocText("CROWN_TEXT_0193");
            var definition=CrownBoardRules.Map(state).Buildings.Find(b=>b.Id==building.Id);
            var stats=CrownAttributeRules.ForPlayer(state,hero.Owner,hero.UnitId);
            error=CrownEconomyRules.SelectedSpawnError(state,building,definition,stats,destination.Value);
            if(error!=null)return error;

            using var resources=CrownResourceRules.Batch(state);
            // Rebind the retained sources and skills, including technology learned during the absence.
            CrownAttributeRules.Bind(state,hero);
            CrownTechnologyRules.ApplyOwnedToUnit(state,hero);
            CrownSkillRules.EnsurePassives(hero);
            var current=CrownBoardRules.UnitData(hero);
            hero.Hp=current.Hp;
            hero.Shield=checked(current.Shield+hero.GrantedShieldRemaining);
            hero.Sp=Math.Clamp(hero.Sp,0,current.SpMax);
            hero.Cell=destination.Value;hero.Acted=true;hero.Moved=hero.Healed=false;
            hero.HeroDeathOwnTurn=0;
            state.FallenHeroes.Remove(hero);state.Units.Add(hero);
            army.Economy.Gold-=cost;
            CrownUnitChanges.Notify(state,CrownUnitChangeKind.Spawned,hero);
            CrownFormationRules.Refresh(state);
            CrownResourceRules.Changed(state);
            CrownPresentation.RecordRecruitment(state,hero);
            return null;
        }
        public static string RecruitProblem(CrownBattleState state, CrownBuildingState building, string unitId, bool deployment = false)
        {
            var hero = Definition(unitId);
            if (hero == null) return null;
            if (state == null || building == null || building.Owner < 0 || building.Owner >= state.Armies.Length ||
                !state.Buildings.Contains(building)) return LocApi.GetLocText("CROWN_TEXT_0197");
            var definition = CrownBoardRules.Map(state).Buildings.Find(row => row.Id == building.Id);
            if (definition?.Headquarters != true) return LocApi.GetLocText("CROWN_HERO_HEADQUARTERS_ONLY");
            if (state.Armies[building.Owner].Info.Faction != hero.Faction) return LocApi.GetLocText("CROWN_TEXT_0181");
            int occupied=OccupiedSlots(state,building.Owner,deployment?building:null);
            if(occupied>=RecruitmentLimit)return LocApi.GetLocText("CROWN_HERO_SLOTS_FULL");
            if (OwnedOrPending(state, building.Owner, unitId, deployment ? building : null)) return LocApi.GetLocText("CROWN_HERO_ALREADY_OWNED");
            if(CrownEconomyRules.HeadquartersTier(state,building.Owner)<occupied+1)
                return LocApi.GetLocText("CROWN_HERO_SLOT_REQUIRES",CrownHeadquartersCsvData.Get(hero.Faction,occupied+1).DisplayName);
            return null;
        }
        public static void Initialize(CrownUnitState unit)
        {
            unit.HeroUpgrades.Clear();
            unit.HeroLevel = unit.HeroExperience = unit.HeroUpgradePoints = 0;
            var hero = Definition(unit.UnitId);
            if (hero == null) return;
            unit.HeroRecruiter=unit.Owner+1;
            var progression = DataApi.GetData<CrownHeroProgressionData>();
            unit.HeroLevel = progression.InitialLevel; unit.HeroUpgradePoints = progression.InitialPoints;
            unit.AttributeSources.Add(new CrownAttributeSource
            {
                Id = "hero:identity", Description = hero.DisplayName, UnitId = unit.UnitId
            });
        }
        public static void ValidateCatalog()
        {
            var unitIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var hero in DataApi.GetEnumerator<CrownHeroCsvData>())
            {
                hero.Validate();
                var unit = DataApi.GetData<CrownUnitCsvData>(hero.UnitId);
                if (!unitIds.Add(hero.UnitId) || !IsHero(unit) || !unit.SupportsFaction(hero.Faction) ||
                    unit.Food != 0 || unit.Gold != RecruitmentGold || unit.Supply < 0 ||
                    unit.ProductionCount != 1 || unit.Tier != 1 || string.IsNullOrWhiteSpace(unit.AvatarKey))
                    throw new ArgumentException("Invalid hero unit link or fixed recruitment: " + hero.Id);
                var allowed = new HashSet<string>(hero.UpgradeIds, StringComparer.Ordinal);
                foreach (var id in hero.UpgradeIds)
                {
                    var upgrade = DataApi.GetData<CrownHeroUpgradeCsvData>(id) ?? throw new ArgumentException("Missing hero upgrade: " + id);
                    if(!string.IsNullOrEmpty(upgrade.GroupId))foreach(var otherId in hero.UpgradeIds)
                    {
                        var other=DataApi.GetData<CrownHeroUpgradeCsvData>(otherId);
                        if(other?.GroupId==upgrade.GroupId && other.GroupCapacity!=upgrade.GroupCapacity)
                            throw new ArgumentException("Inconsistent hero upgrade group capacity: "+upgrade.GroupId);
                    }
                    string taskProblem = upgrade.Responses.Validate();
                    if (taskProblem != null) throw new ArgumentException("Invalid hero upgrade task: " + id + " / " + taskProblem);
                    upgrade.Source(hero.UnitId);
                    foreach (var prerequisite in upgrade.PrerequisiteIds)
                        if (!allowed.Contains(prerequisite)) throw new ArgumentException("Hero prerequisite outside option set: " + id);
                    foreach(var disabled in upgrade.DisabledUpgradeIds)
                        if(!allowed.Contains(disabled) || Array.IndexOf(upgrade.PrerequisiteIds,disabled)>=0)
                            throw new ArgumentException("Disabled hero upgrade outside option set or prerequisite: "+id+" / "+disabled);
                    Visit(id, new HashSet<string>(StringComparer.Ordinal));
                }
            }
            void Visit(string id, HashSet<string> path)
            {
                if (!path.Add(id)) throw new ArgumentException("Cyclic hero upgrades: " + id);
                var upgrade = DataApi.GetData<CrownHeroUpgradeCsvData>(id) ?? throw new ArgumentException("Missing hero upgrade: " + id);
                foreach (var prerequisite in upgrade.PrerequisiteIds) Visit(prerequisite, path);
                path.Remove(id);
            }
        }
    }
}
