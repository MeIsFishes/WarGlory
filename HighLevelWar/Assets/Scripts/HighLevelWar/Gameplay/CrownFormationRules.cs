using System;
using System.Collections.Generic;
namespace HighLevelWar
{
    public static class CrownFormationRules
    {
        public const string SourceId="technology:pike-formation";
        private static CrownTechnologyModifier? Qualifies(CrownBattleState state,CrownUnitState unit)
        {
            if(unit.Owner<0 || unit.Hp<=0)return null;
            var technology=CrownTechnologyRules.Capability(state,unit.Owner,CrownBoardRules.UnitData(unit),"PikeFormation");
            if(technology==null)return null;
            foreach(var other in state.Units)
                if(other!=unit && other.Owner==unit.Owner && other.Hp>0 && (CrownBoardRules.UnitData(other).Tags&ECrownUnitTag.Polearm)!=0 &&
                    CrownBoardRules.Distance(unit,unit.Cell,other)==1)return technology;
            return null;
        }
        internal static void Clear(CrownUnitState unit)
        {
            unit.Shield=Math.Max(0,unit.Shield-unit.FormationShieldRemaining);
            unit.FormationShieldRemaining=unit.FormationShieldGrantedTurn=0;
            if(unit.AttributeSources.Exists(x=>x.Id==SourceId))CrownAttributeRules.RemoveTemporary(unit,SourceId);
        }

        // Sample adjacency once, immediately before this owner's normal shield refill.
        internal static void BeginTurn(CrownBattleState state,CrownUnitState unit)
        {
            if(unit.Owner<0 || unit.Owner!=state.CurrentPlayer || unit.Hp<=0)return;
            int turn=state.Armies[unit.Owner].Info.OwnTurn;
            if(unit.FormationShieldGrantedTurn==turn)return;
            if(Qualifies(state,unit) is not { } technology)
            {
                Clear(unit);
                return;
            }
            if(!unit.AttributeSources.Exists(x=>x.Id==SourceId))
                CrownAttributeRules.SetTemporary(unit,new CrownAttributeSource{Id=SourceId,Description=technology.DisplayName,
                    Duration=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0216"),
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Shield,Flat=technology.EffectAmount,Multiplier=1}}});
            unit.FormationShieldGrantedTurn=turn;
            unit.FormationShieldRemaining=technology.EffectAmount;
        }
        public static void ShieldDamaged(CrownUnitState unit,int loss)
        {unit.FormationShieldRemaining=Math.Max(0,unit.FormationShieldRemaining-Math.Max(0,loss));}
        public static void Validate(CrownBattleState state)
        {
            foreach(var unit in state.Units)
            {
                var source=unit.AttributeSources.Find(x=>x.Id==SourceId);
                if(unit.FormationShieldRemaining<0 || unit.FormationShieldRemaining>unit.Shield || unit.FormationShieldGrantedTurn<0 ||
                    unit.Owner<0 && (unit.FormationShieldRemaining!=0 || unit.FormationShieldGrantedTurn!=0) ||
                    unit.Owner>=0 && unit.FormationShieldGrantedTurn>Math.Max(1,state.Armies[unit.Owner].Info.OwnTurn))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0217"));
                if(source==null)
                {
                    if(unit.FormationShieldRemaining!=0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0218"));
                    continue;
                }
                // Movement after the grant does not invalidate a saved turn snapshot.
                var technology=CrownTechnologyRules.Capability(state,unit.Owner,CrownBoardRules.UnitData(unit),"PikeFormation");
                if(technology==null || unit.FormationShieldRemaining>technology.Value.EffectAmount || unit.FormationShieldGrantedTurn!=Math.Max(1,state.Armies[unit.Owner].Info.OwnTurn) ||
                    !string.IsNullOrEmpty(source.UnitId) || !string.IsNullOrEmpty(source.ExcludedUnitId) || source.AllTags!=0 || source.AnyTags!=0 || source.ExcludedTags!=0 ||
                    source.AnyUnitIds!=null && source.AnyUnitIds.Length!=0 ||
                    source.Changes.Count!=1 || source.Changes[0].Attribute!=ECrownAttribute.Shield || source.Changes[0].Flat!=technology.Value.EffectAmount || source.Changes[0].Multiplier!=1)
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0219"));
            }
        }
    }
}
