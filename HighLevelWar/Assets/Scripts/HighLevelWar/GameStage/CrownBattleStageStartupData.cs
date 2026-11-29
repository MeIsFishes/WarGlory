using System;
using System.Collections.Generic;

namespace HighLevelWar
{
    // Explicit control kinds shared by setup and active battles.
    public enum CrownPlayerControl { Local=0, Closed=3, RoleAi=4 }
    public enum CrownBirthSpMode { Default=0, Zero=1, Full=2 }

    [Serializable]
    public sealed class CrownUnitStartupData
    {
        public string UnitId;
        [UnityEngine.Tooltip("Lower-left occupied cell in map coordinates. X grows right; Y grows downward. Footprint extends right and upward.")]
        public int X,Y;
        [UnityEngine.Tooltip("-1 uses the unit's maximum HP.")]
        public int Hp=-1;
        [UnityEngine.Tooltip("-1 uses the unit's maximum shield.")]
        public int Shield=-1;
        [UnityEngine.Tooltip("Use the unit default or explicitly start at zero or the final maximum SP.")]
        public CrownBirthSpMode BirthSpMode;
        public int HeroLevel=1,HeroExperience;
        public string[] HeroUpgradeIds=Array.Empty<string>();
        public CrownUnitStartupData CreateSnapshot()
        {
            var result=(CrownUnitStartupData)MemberwiseClone();
            result.HeroUpgradeIds=HeroUpgradeIds==null?Array.Empty<string>():(string[])HeroUpgradeIds.Clone();
            return result;
        }
    }

    [Serializable]
    public sealed class CrownPlayerSetup
    {
        public CrownPlayerControl Control;
        public string RoleId;
        [UnityEngine.Range(0,CrownSetupRules.MaxAiResourceLevel)] public int AiResourceLevel;
#if UNITY_EDITOR && ODIN_INSPECTOR
        [Sirenix.OdinInspector.DrawWithUnity]
#endif
        public CrownFaction LastLocalFaction;
        public bool HasLocalFaction;
#if UNITY_EDITOR && ODIN_INSPECTOR
        [Sirenix.OdinInspector.DrawWithUnity]
#endif
        public CrownFaction Faction;
        public int ColorRgb,Team=1;
        [UnityEngine.Tooltip("-1 uses the standard starting resources.")]
        public int InitialFood=-1,InitialGold=-1;
        [UnityEngine.Tooltip("-1 keeps map building tiers; otherwise sets all owned buildings to this tier.")]
        public int BuildingTier=-1;
        public List<CrownUnitStartupData> Units=new();
        public int EffectiveAiResourceLevel=>Control==CrownPlayerControl.RoleAi?UnityEngine.Mathf.Clamp(AiResourceLevel,0,CrownSetupRules.MaxAiResourceLevel):0;
        public bool Enabled=>Control!=CrownPlayerControl.Closed;
        public CrownPlayerSetup CreateSnapshot()
        {
            var result=(CrownPlayerSetup)MemberwiseClone();
            result.Units=Units?.ConvertAll(unit=>unit?.CreateSnapshot());
            return result;
        }
    }

    [Serializable]
    public sealed class CrownBattleStageStartupData
    {
        public string MapId;
        public CrownPlayerSetup[] Players;
#if UNITY_EDITOR && ODIN_INSPECTOR
        [Sirenix.OdinInspector.DrawWithUnity]
#endif
        public CrownFaction LeftFaction=CrownFaction.Empire;
        public int LeftColorRgb,RightColorRgb;
        public int FirstPlayer,HumanPlayer;
        public bool Fog,LocalMultiplayer,AiEnabled;
        [UnityEngine.Tooltip("Include the map default units and building guards in addition to Players.Units.")]
        public bool SpawnMapUnits=true;
        [UnityEngine.HideInInspector] public bool FullTechnology;
        public const uint DefaultSeed=20260913;
        public uint Seed=DefaultSeed;
        public CrownBattleStageStartupData CreateSnapshot()
        {
            var result=(CrownBattleStageStartupData)MemberwiseClone();
            if(Players!=null)
            {
                result.Players=new CrownPlayerSetup[Players.Length];
                for(int i=0;i<Players.Length;i++)result.Players[i]=Players[i]?.CreateSnapshot();
            }
            return result;
        }
        public static CrownBattleStageStartupData FromState(CrownBattleState state)=>new CrownBattleStageStartupData
        {
            Players=CrownSetupRules.PlayersFromState(state),
            MapId=state.MapId,LeftFaction=state.Armies[0].Info.Faction,FirstPlayer=state.FirstPlayer,HumanPlayer=state.HumanPlayer,
            LeftColorRgb=state.Armies[0].Info.ColorRgb,RightColorRgb=state.Armies[1].Info.ColorRgb,
            Fog=state.Fog,LocalMultiplayer=state.LocalMultiplayer,AiEnabled=state.AiEnabled,
            SpawnMapUnits=state.SpawnMapUnits,
            FullTechnology=state.FullTechnology,
            Seed=state.InitialSeed
        };
        public void ValidateStructure()
        {
            if(Players!=null)
            {
                var problems=CrownSetupRules.StructureProblems(this);
                if(problems.Count>0)throw new ArgumentException(string.Join("\n",problems));
                for(int p=0;p<Players.Length;p++)
                {
                    var units=Players[p].Units;
                    if(Players[p].InitialFood< -1 || Players[p].InitialGold< -1 || Players[p].BuildingTier!= -1 && (Players[p].BuildingTier<1 || Players[p].BuildingTier>3))throw new ArgumentException($"Invalid Players[{p}] resource or building tier override.");
                    if(!Players[p].Enabled && units?.Count>0)throw new ArgumentException($"Closed Players[{p}] cannot have initial units.");
                    if(units==null)continue;
                    for(int i=0;i<units.Count;i++)
                    {
                        var unit=units[i];
                        if(unit==null || string.IsNullOrWhiteSpace(unit.UnitId) || unit.X<0 || unit.Y<0 || unit.Hp==0 || unit.Hp< -1 || unit.Shield< -1 || !Enum.IsDefined(typeof(CrownBirthSpMode),unit.BirthSpMode) || unit.HeroLevel<1 || unit.HeroLevel>5 || unit.HeroExperience<0)
                            throw new ArgumentException($"Invalid Players[{p}].Units[{i}]: UnitId, non-negative X/Y, Hp (-1 or positive), Shield (-1 or non-negative), and a valid BirthSpMode are required.");
                    }
                }
                return;
            }
            if(!CrownPlayerColors.Valid(LeftColorRgb) || !CrownPlayerColors.Valid(RightColorRgb) || string.IsNullOrWhiteSpace(MapId) || FirstPlayer<0 || FirstPlayer>1 || HumanPlayer<0 || HumanPlayer>1 || Seed==0)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0451"));
        }
    }
}
