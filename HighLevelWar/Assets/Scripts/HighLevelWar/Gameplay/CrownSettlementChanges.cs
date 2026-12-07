using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [System.Flags] public enum CrownSettlementChangeKind { Owner=1,Prosperity=2 }
    public readonly struct CrownSettlementChange
    {
        public readonly string BuildingId;
        public readonly CrownSettlementChangeKind Kind;
        public CrownSettlementChange(string id,CrownSettlementChangeKind kind){BuildingId=id;Kind=kind;}
    }
    public static class CrownSettlementChanges
    {
        // Commit both inputs before notifying territory consumers.
        public static void Set(CrownBattleState state,CrownBuildingState building,int owner,int prosperity)
        {
            var kind=(building.Owner!=owner?CrownSettlementChangeKind.Owner:0)|(building.Prosperity!=prosperity?CrownSettlementChangeKind.Prosperity:0);
            if(kind==0)return;
            using var resources=CrownResourceRules.Batch(state);
            if((kind&CrownSettlementChangeKind.Owner)!=0 && building.Order==CrownOrderKind.Ritual)CrownEconomyRules.ClearOrder(state,building);
            building.Owner=owner;building.Prosperity=prosperity;
            CrownMythicRitualRules.Validate(state);
            if((kind&CrownSettlementChangeKind.Owner)!=0)state.OwnershipRevision++;
            var change=new CrownSettlementChange(building.Id,kind);
            if(state.SettlementChanges.Value.Equals(change))state.SettlementChanges.SetDirty();else state.SettlementChanges.SetValue(change);
        }
    }

    public static class CrownSettlementDefenseRules
    {
        public const string NoEntryKey="CROWN_SETTLEMENT_DEFENSE_NO_ENTRY";

        internal static int ConfiguredMaximum(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState building)
        {
            if(definition.Headquarters)
                return building.Owner<0?0:CrownHeadquartersCsvData.Get(state.Armies[building.Owner].Info.Faction,building.Tier).MaxDefense;
            return string.IsNullOrEmpty(definition.SettlementTemplateId)?0:
                DataApi.GetData<CrownSettlementTemplateCsvData>(definition.SettlementTemplateId)?.MaxDefense??0;
        }

        internal static bool Blocks(CrownBattleState state,int owner,int index,bool knownOnly)
        {
            var building=state.Buildings[index];
            if(knownOnly && state.Fog && owner>=0 && owner<state.Intel.Length)
            {
                var intel=state.Intel[owner];
                if(index<intel.BuildingOwners.Count && index<intel.Settlements.Count)
                    return intel.Settlements[index].Defense>0 && CrownTeamRules.IsEnemy(state,owner,intel.BuildingOwners[index]);
            }
            return building.Defense>0 && CrownTeamRules.IsEnemy(state,owner,building.Owner);
        }

        internal static bool IsTarget(CrownBattleState state,CrownUnitState attacker,CrownBuildingDefinition definition)
        {
            if(definition==null || attacker==null)return false;
            var building=CrownBoardRules.Building(state,definition.Id);
            return building!=null && building.Defense>0 && CrownTeamRules.IsEnemy(state,attacker.Owner,building.Owner) &&
                (!state.Fog || CrownBoardRules.CellVisible(state,attacker.Owner,definition.Anchor) ||
                    definition.Members.Exists(cell=>CrownBoardRules.CellVisible(state,attacker.Owner,cell)));
        }

        internal static string AttackProblem(CrownBattleState state,CrownUnitState attacker,CrownCell origin,
            CrownBuildingDefinition definition,string attackId,out CrownAttackProfile? attack)
        {
            attack=null;
            if(!IsTarget(state,attacker,definition))return "CROWN_SETTLEMENT_DEFENSE_INVALID_TARGET";
            int distance=CrownBoardRules.Footprint(attacker,origin).DistanceTo(definition);
            if(distance==0 || CrownBoardRules.UnitData(attacker).Strikes<=0)return "CROWN_TEXT_0168";
            attack=CrownAttackRules.FindAvailable(state,attacker,distance,false,attackId,false,false,false,true,out bool reloading);
            return attack.HasValue?null:reloading?"CROWN_TEXT_0169":"CROWN_TEXT_0168";
        }

        internal static bool AttackPosition(CrownBattleState state,CrownUnitState attacker,CrownBuildingDefinition definition,
            out CrownCell origin,string attackId=null,ISet<CrownCell> reserved=null)
        {
            origin=attacker.Cell;
            if(!IsTarget(state,attacker,definition))return false;
            if(!CrownBoardRules.Footprint(attacker,origin).Intersects(reserved) &&
                AttackProblem(state,attacker,origin,definition,attackId,out _)==null)return true;
            var cells=CrownBoardRules.Reachable(state,attacker,out _,reserved:reserved);
            int best=int.MaxValue;
            foreach(var pair in cells)
            {
                if(pair.Value>best || pair.Value==best && (pair.Key.Y>origin.Y || pair.Key.Y==origin.Y && pair.Key.X>=origin.X) ||
                    CrownBoardRules.Footprint(attacker,pair.Key).Intersects(reserved) ||
                    CrownBoardRules.Occupant(state,attacker,pair.Key,false,true)!=null ||
                    AttackProblem(state,attacker,pair.Key,definition,attackId,out _)!=null)continue;
                best=pair.Value;origin=pair.Key;
            }
            return best!=int.MaxValue;
        }

        internal static void Resolve(CrownBattleState state,CrownUnitState attacker,CrownBuildingDefinition definition,
            CrownAttackProfile attack)
        {
            var building=CrownBoardRules.Building(state,definition.Id);
            var footprint=CrownBoardRules.Footprint(attacker);
            var impact=definition.Anchor;
            foreach(var cell in definition.Members)
                if(footprint.DistanceTo(cell)<footprint.DistanceTo(impact))impact=cell;
            CrownBoardRules.FaceHorizontally(attacker,impact.X-footprint.Center.x);
            string attackId=attack.Definition.Id;
            CrownBuffRules.Dispatch(state,CrownCombatEventKind.AttackStarted,attacker,attackId:attackId,attackTags:attack.EffectiveTags);
            var data=ObjectPool<CrownAttackData>.Alloc();
            try
            {
                int count=attack.Strikes;
                for(int i=0;i<count && building.Defense>0 && attacker.Hp>0;i++)
                {
                    data.BuildForSettlementDefense(attack,building.Defense,building.MaxDefense);
                    var rollInfo=data.RollInfo;
                    int roll=CrownCombatRules.RollDamage(state,data.Minimum,data.Maximum,rollInfo.Mode);
                    int damage=CrownCombatRules.DamageFromStats((long)roll+data.Bonus,data.Armor,sourceReduction:data.Reduction);
                    int loss=Math.Min(damage,building.Defense);
                    building.Defense-=loss;
                    CrownBattleLog.Add(state,new CrownBattleEvent
                    {
                        Kind="攻击",IsSettlementDefenseAttack=true,Actor=attacker.Id,Target=-1,Player=building.Owner,
                        Cell=impact,SubjectId=definition.Id,AttackId=attackId,StrikeIndex=i+1,StrikeCount=count,
                        HpLoss=loss,HpAfter=building.Defense,HasDamageRoll=true,
                        DamageMinimum=data.DamageMinimum,DamageMaximum=data.DamageMaximum,DamageRoll=damage,
                        RollMode=rollInfo.Mode,AdvantageLayers=rollInfo.Advantage,DisadvantageLayers=rollInfo.Disadvantage
                    });
                }
            }
            finally{data.CollectToPool();}
            CrownBuffRules.ConsumeNextAttackMagical(attacker);
            attacker.UsedFirstAttackModes|=(attack.Definition.Tags&ECrownAttackTag.Melee)!=0?1:2;
            CrownBuffRules.Dispatch(state,CrownCombatEventKind.AttackCompleted,attacker,attackId:attackId,attackTags:attack.EffectiveTags);
            attacker.Acted=true;
        }
    }
}
