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
}
