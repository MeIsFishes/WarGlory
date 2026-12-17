using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownPlayerInfo
    {
        public CrownPlayerIdentity Identity;
        public CrownPlayerControl Control;
        public string RoleId;
        public int AiResourceLevel;
        public CrownFaction LastLocalFaction,Faction;
        public bool HasLocalFaction,Defeated,AbilityUsed;
        public int Team,ColorRgb,OwnTurn,Recruited,Lost,Captured;
    }
    [Serializable] public sealed class CrownPlayerEconomy
    {
        public int Food,Gold,IncomeFood,IncomeGold,Tribute,IncomeTribute;
        public List<CrownVillageIncomeSource> VillageIncomeSources=new();
        [NonSerialized] public readonly ListenableVariable<CrownResourceTotals> Resources=new(default);
    }
    [Serializable] public struct CrownFactionSkillState
    {
        public string Id,ModelState,TerrainState;
        public int EndsOwnTurn,ReadyOwnTurn,TargetId;
        public ECrownSkillTarget TargetType;
        public CrownCell Cell;
        public bool SuppressesIncome,LockUnitOrdersDuringTransition;
    }
    [Serializable] public sealed class CrownPlayerProgression
    {
        public List<CrownAttributeSource> AttributeSources=new();
        public List<string> CompletedTechnologies=new();
        public CrownResearchState Research;
        public List<CrownFactionSkillState> GlobalSkills=new();
        public string AbilityModelState
        {
            get
            {
                for(int i=GlobalSkills.Count-1;i>=0;i--)
                    if(!string.IsNullOrEmpty(GlobalSkills[i].ModelState))return GlobalSkills[i].ModelState;
                return null;
            }
        }
        [NonSerialized] public Dictionary<string,CrownUnitStats> AttributeCache;
        [NonSerialized] internal CrownTechnologyIndex TechnologyIndex;
    }
    [Serializable] public sealed class CrownPlayerAi
    {
        public bool AiCheatApplied;
        public CrownAiPlanState AiPlan=new();
        public string AiDevelopmentGoal;
        public int AiDevelopmentSinceTurn;
        public CrownAiCampaignState AiCampaign;
        public uint AiSelectionRandom;
        public int AiNextMobilizationId=1;
        public List<CrownSquadState> Squads=new();
    }
    public sealed class CrownPlayerInfoComponent : EcsRawComponent
    {
        public int Player=-1;
        public CrownPlayerInfo Data;
        protected override void OnComponentCollect(){Player=-1;Data=null;}
    }
    public sealed class CrownPlayerEconomyComponent : EcsRawComponent
    {
        public CrownPlayerEconomy Data;
        protected override void OnComponentCollect(){Data?.Resources.MakeInvalid();Data=null;}
    }
    public sealed class CrownPlayerProgressionComponent : EcsRawComponent
    {
        public CrownPlayerProgression Data;
        protected override void OnComponentCollect(){Data=null;}
    }
    public sealed class CrownPlayerAiComponent : EcsRawComponent
    {
        public CrownPlayerAi Data;
        protected override void OnComponentCollect(){Data=null;}
    }
    public sealed class CrownPlayerUnitsComponent : EcsRawComponent
    {
        private readonly List<CrownUnitState> units=new();
        public IReadOnlyList<CrownUnitState> Units=>units;
        internal void Add(CrownUnitState unit){if(!units.Contains(unit))units.Add(unit);}
        internal void Remove(int id){for(int i=units.Count-1;i>=0;i--)if(units[i].Id==id)units.RemoveAt(i);}
        protected override void OnComponentCollect(){units.Clear();}
    }
    public sealed class CrownPlayerTerritoryComponent : EcsRawComponent
    {
        private readonly List<CrownCell> cells=new();
        public IReadOnlyList<CrownCell> Cells=>cells;
        public readonly ListenableVariable<int> Changed=new(0);
        internal List<CrownCell> MutableCells=>cells;
        protected override void OnComponentCollect(){Changed.MakeInvalid();Changed.SetValue(0);cells.Clear();}
    }
}
