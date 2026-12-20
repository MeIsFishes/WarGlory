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
            if(building.Owner!=owner)building.DefenseDamagedSinceTurnStart=false;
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

        internal static void Recover(CrownBattleState state,int owner)
        {
            foreach(var building in state.Buildings)
            {
                if(building.Owner!=owner)continue;
                if(!building.DefenseDamagedSinceTurnStart && building.Defense<building.MaxDefense)
                    building.Defense=(int)Math.Min(building.MaxDefense,building.Defense+((long)building.MaxDefense+4)/5);
                building.DefenseDamagedSinceTurnStart=false;
            }
        }

        internal static CrownBuildingDefinition ProtectingSite(CrownBattleState state,int attackerOwner,CrownUnitState target,
            CrownCell? impact=null)
        {
            if(target==null || target.Hp<=0 || !CrownTeamRules.IsEnemy(state,attackerOwner,target.Owner))return null;
            var footprint=CrownBoardRules.Footprint(target);
            if(impact.HasValue && footprint.Contains(impact.Value))
            {
                var site=CrownBoardRules.BuildingAt(state,impact.Value);
                if(Protects(site))return site;
            }
            for(int i=0;i<footprint.Width*footprint.Height;i++)
            {
                var site=CrownBoardRules.BuildingAt(state,footprint.CellAt(i));
                if(Protects(site))return site;
            }
            return null;

            bool Protects(CrownBuildingDefinition site)
            {
                if(site==null)return false;
                var building=CrownBoardRules.Building(state,site.Id);
                return building is {Defense:>0} && CrownTeamRules.SameTeam(state,building.Owner,target.Owner) &&
                    CrownTeamRules.IsEnemy(state,attackerOwner,building.Owner);
            }
        }

        internal static void Absorb(CrownBattleState state,CrownBuildingState building,CrownBattleEvent hit)
        {
            int loss=Math.Min(Math.Max(0,hit.DamageRoll),building.Defense);
            if(loss<=0)return;
            building.Defense-=loss;
            building.DefenseDamagedSinceTurnStart=true;
            hit.IsSettlementDefenseAttack=true;hit.Target=-1;hit.Player=building.Owner;hit.SubjectId=building.Id;
            if(hit.Actor>=0 && hit.Kind==CrownEventKind.Attack && state.UnitById(hit.Actor) is { } actor)
                CrownUnitModelRules.CaptureModule(ref hit,CrownBoardRules.UnitData(actor));
            hit.HpLoss=loss;hit.HpAfter=building.Defense;
            CrownBattleLog.Add(state,hit);
        }

        internal static int StrikeDamage(CrownAttackData attack,int roll,double scale=1,bool counter=false)
        {
            decimal amount=CrownCombatRules.MitigatedAmount((roll+(decimal)attack.Bonus)*(decimal)scale,0,attack.Reduction);
            return (int)Math.Min(int.MaxValue,CrownCombatRules.CounterAmount(amount,attack.Profile.Unit,counter));
        }

        internal static bool InterceptStrike(TaskContextCrownAttack context,CrownUnitState target,CrownCell cell,
            CrownAttackProfile profile,int index,int count)
        {
            var state=context.State;var attacker=context.Attacker;
            var site=ProtectingSite(state,attacker.Owner,target,cell);
            if(site==null)
            {
                var footprint=CrownBoardRules.Footprint(target);
                foreach(var prior in context.InterceptingFortifications)
                    if(footprint.Intersects(prior) && CrownTeamRules.SameTeam(state,CrownBoardRules.Building(state,prior.Id).Owner,target.Owner))return true;
                return false;
            }
            context.InterceptingFortifications.Add(site);
            context.ReceivedAttackTargets.Add(target.Id);
            var building=CrownBoardRules.Building(state,site.Id);
            var attack=ObjectPool<CrownAttackData>.Alloc();
            try
            {
                attack.BuildForSettlementDefense(profile,building.Defense,building.MaxDefense);
                var roll=attack.RollInfo;
                int damage=CrownCombatRules.RollDamage(state,attack.Minimum,attack.Maximum,roll.Mode);
                Absorb(state,building,new CrownBattleEvent{Kind=CrownEventKind.Attack,Actor=attacker.Id,Cell=cell,AttackId=profile.Definition.Id,
                    DamageRoll=StrikeDamage(attack,damage,context.DamageScale,context.Counter),
                    DamageMinimum=StrikeDamage(attack,attack.Minimum,context.DamageScale,context.Counter),
                    DamageMaximum=StrikeDamage(attack,attack.Maximum,context.DamageScale,context.Counter),
                    RollMode=roll.Mode,HasDamageRoll=true,StrikeIndex=index,StrikeCount=count});
            }
            finally{attack.CollectToPool();}
            return true;
        }

        internal static int ConfiguredMaximum(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState building)
        {
            if(definition.Headquarters)
                return building.Owner<0?0:CrownHeadquartersCsvData.Get(state.Armies[building.Owner].Info.Faction,building.Tier).MaxDefense;
            int maximum=CrownSettlementConstructionRules.Template(definition)?.MaxDefense??0;
            foreach(var built in building.CompletedConstruction)
                maximum=checked(maximum+(CrownSettlementConstructionRules.CompletedVisual(definition,built)?.DefenseBonus??0));
            return maximum;
        }

        internal static void SyncMaximum(CrownBattleState state,CrownBuildingDefinition definition,CrownBuildingState building)
        {
            int maximum=ConfiguredMaximum(state,definition,building);
            if(maximum==building.MaxDefense)return;
            building.Defense=building.Defense>0 || building.MaxDefense==0
                ?(int)Math.Clamp(building.Defense+(long)maximum-building.MaxDefense,0,maximum):0;
            building.MaxDefense=maximum;
        }

        internal static bool Blocks(CrownBattleState state,int owner,int index)
        {
            var building=state.Buildings[index];
            return building.Defense>0 && CrownTeamRules.IsEnemy(state,owner,building.Owner);
        }

        internal static bool IsTarget(CrownBattleState state,CrownUnitState attacker,CrownBuildingDefinition definition)
        {
            if(definition==null || attacker==null)return false;
            var building=CrownBoardRules.Building(state,definition.Id);
            return building!=null && building.Defense>0 && CrownTeamRules.IsEnemy(state,attacker.Owner,building.Owner);
        }

        internal static string AttackProblem(CrownBattleState state,CrownUnitState attacker,CrownCell origin,
            CrownBuildingDefinition definition,string attackId,out CrownAttackProfile? attack,bool allowSkill=false,bool useCastRange=false)
        {
            attack=null;
            if(!IsTarget(state,attacker,definition))return "CROWN_SETTLEMENT_DEFENSE_INVALID_TARGET";
            int distance=useCastRange?new CrownAttackProfile(CrownBoardRules.UnitData(attacker),attackId).MinRange:
                CrownBoardRules.Footprint(attacker,origin).DistanceTo(definition);
            if(distance==0 || CrownBoardRules.UnitData(attacker).Strikes<=0)return "CROWN_TEXT_0168";
            attack=CrownAttackRules.FindAvailable(state,attacker,distance,false,attackId,false,false,allowSkill,true,out bool reloading);
            return attack.HasValue?null:reloading?"CROWN_TEXT_0169":"CROWN_TEXT_0168";
        }

        internal static bool AttackPosition(CrownBattleState state,CrownUnitState attacker,CrownBuildingDefinition definition,
            out CrownCell origin,string attackId=null,ISet<CrownCell> reserved=null)
        {
            origin=attacker.Cell;
            if(!IsTarget(state,attacker,definition))return false;
            if(!CrownBoardRules.Footprint(attacker,origin).Intersects(reserved) &&
                AttackProblem(state,attacker,origin,definition,attackId,out _)==null)return true;
            using var cells=CrownBoardRules.ReachableCells(state,attacker,reserved:reserved);
            int best=int.MaxValue;
            foreach(var pair in cells)
            {
                if(pair.Value>best || pair.Value==best && (pair.Key.Y>origin.Y || pair.Key.Y==origin.Y && pair.Key.X>=origin.X) ||
                    CrownBoardRules.Footprint(attacker,pair.Key).Intersects(reserved) ||
                    CrownBoardRules.Occupant(state,attacker,pair.Key)!=null ||
                    AttackProblem(state,attacker,pair.Key,definition,attackId,out _)!=null)continue;
                best=pair.Value;origin=pair.Key;
            }
            return best!=int.MaxValue;
        }

        internal static void Resolve(CrownBattleState state,CrownUnitState attacker,CrownBuildingDefinition definition,
            CrownAttackProfile attack,bool skill=false,double damageScale=1)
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
                    Absorb(state,building,new CrownBattleEvent
                    {
                        Kind=CrownEventKind.Attack,Actor=attacker.Id,
                        Cell=impact,SubjectId=definition.Id,AttackId=attackId,StrikeIndex=i+1,StrikeCount=count,
                        HasDamageRoll=true,
                        DamageMinimum=StrikeDamage(data,data.Minimum,damageScale),DamageMaximum=StrikeDamage(data,data.Maximum,damageScale),
                        DamageRoll=StrikeDamage(data,roll,damageScale),
                        RollMode=rollInfo.Mode,AdvantageLayers=rollInfo.Advantage,DisadvantageLayers=rollInfo.Disadvantage
                    });
                }
            }
            finally{data.CollectToPool();}
            CrownBuffRules.ConsumeNextAttackMagical(attacker);
            attacker.UsedFirstAttackModes|=(attack.Definition.Tags&ECrownAttackTag.Melee)!=0?1:2;
            CrownBuffRules.Dispatch(state,CrownCombatEventKind.AttackCompleted,attacker,attackId:attackId,attackTags:attack.EffectiveTags);
            if(!skill)attacker.Acted=true;
        }
    }
}
