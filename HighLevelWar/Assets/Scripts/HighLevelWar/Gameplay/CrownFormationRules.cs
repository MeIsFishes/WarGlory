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
        // Only authoritative position/death/research/turn transitions call this; queries do not grant shield.
        public static void Refresh(CrownBattleState state)
        {
            foreach(var unit in state.Units)
            {
                var technology=Qualifies(state,unit);
                bool source=unit.AttributeSources.Exists(x=>x.Id==SourceId);
                if(technology==null)
                {
                    if(unit.FormationShieldRemaining>0)unit.Shield=Math.Max(0,unit.Shield-unit.FormationShieldRemaining);
                    unit.FormationShieldRemaining=0;
                    if(source)CrownAttributeRules.RemoveTemporary(unit,SourceId);
                    continue;
                }
                if(!source)CrownAttributeRules.SetTemporary(unit,new CrownAttributeSource{Id=SourceId,Description=technology.Value.DisplayName,Duration=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0216"),
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Shield,Flat=technology.Value.EffectAmount,Multiplier=1}}});
                int turn=Math.Max(1,state.Armies[unit.Owner].Info.OwnTurn);
                if(unit.FormationShieldGrantedTurn==turn)continue;
                // A new owner turn replaces the previous turn's remaining formation portion.
                unit.Shield=Math.Max(0,unit.Shield-unit.FormationShieldRemaining);
                int added=Math.Min(technology.Value.EffectAmount,Math.Max(0,CrownBoardRules.UnitData(unit).Shield-unit.Shield));
                unit.Shield+=added;unit.FormationShieldRemaining=added;unit.FormationShieldGrantedTurn=turn;
                CrownUnitChanges.Detail(unit);
            }
        }
        public static void ShieldDamaged(CrownUnitState unit,int loss)
        {unit.FormationShieldRemaining=Math.Max(0,unit.FormationShieldRemaining-Math.Max(0,loss));}
        public static void Validate(CrownBattleState state)
        {
            foreach(var unit in state.Units)
            {
                var technology=Qualifies(state,unit);var source=unit.AttributeSources.Find(x=>x.Id==SourceId);
                if(unit.FormationShieldRemaining<0 || unit.FormationShieldRemaining>unit.Shield || unit.FormationShieldGrantedTurn<0 ||
                    unit.Owner<0 && (unit.FormationShieldRemaining!=0 || unit.FormationShieldGrantedTurn!=0) ||
                    unit.Owner>=0 && unit.FormationShieldGrantedTurn>Math.Max(1,state.Armies[unit.Owner].Info.OwnTurn))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0217"));
                if(technology==null)
                {
                    if(source!=null || unit.FormationShieldRemaining!=0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0218"));
                    continue;
                }
                if(source==null || unit.FormationShieldRemaining>technology.Value.EffectAmount || unit.FormationShieldGrantedTurn!=Math.Max(1,state.Armies[unit.Owner].Info.OwnTurn) ||
                    !string.IsNullOrEmpty(source.UnitId) || !string.IsNullOrEmpty(source.ExcludedUnitId) || source.AllTags!=0 || source.AnyTags!=0 || source.ExcludedTags!=0 ||
                    source.AnyUnitIds!=null && source.AnyUnitIds.Length!=0 ||
                    source.Changes.Count!=1 || source.Changes[0].Attribute!=ECrownAttribute.Shield || source.Changes[0].Flat!=technology.Value.EffectAmount || source.Changes[0].Multiplier!=1)
                    throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0219"));
            }
        }
    }
}
