using System.Collections.Generic;
using System.Text;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    // Presentation queries only. Assignment authority remains in CrownUnitBonusRules.
    public static class CrownUnitBonusUiText
    {
        public static string Source(CrownBattleState state,CrownBuildingState building)
            =>LocApi.GetLocText(CrownSettlementConstructionRules.Definition(state,building).Name);
        public static string Effects(CrownSettlementStageDefinition stage)
        {
            if(stage==null)return string.Empty;
            var effects=stage.Effects;
            if(effects.Count==2 && effects.TrueForAll(e=>e.Kind==ECrownSettlementEffectKind.Attribute))
            {
                var food=effects.Find(e=>e.Attribute==ECrownAttribute.Food);
                var gold=effects.Find(e=>e.Attribute==ECrownAttribute.Gold);
                if(food!=null && gold!=null && food.Operation==ECrownSettlementEffectOperation.Percent &&
                    gold.Operation==food.Operation && food.Amount==gold.Amount)
                    return BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_ShortRecruitment",Signed(food.Amount));
                var minimum=effects.Find(e=>e.Attribute==ECrownAttribute.DamageMin);
                var maximum=effects.Find(e=>e.Attribute==ECrownAttribute.DamageMax);
                if(minimum!=null && maximum!=null && minimum.Operation==ECrownSettlementEffectOperation.Flat && maximum.Operation==minimum.Operation)
                    return BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_ShortAttack",Signed(minimum.Amount),Signed(maximum.Amount));
            }
            if(effects.Count==1 && effects[0].Kind==ECrownSettlementEffectKind.Attribute && effects[0].Operation==ECrownSettlementEffectOperation.Flat)
            {
                if(effects[0].Attribute==ECrownAttribute.Hp)return BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_ShortHealth",Signed(effects[0].Amount));
                if(effects[0].Attribute==ECrownAttribute.Armor)return BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_ShortArmor",Signed(effects[0].Amount));
            }
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                foreach(var effect in stage.Effects){if(text.Length>0)text.Append(" / ");text.Append(CrownSettlementEffectText.Summary(effect));}
                return text.ToString();
            }
            finally{text.CollectToPool();}
        }
        private static string Signed(double amount)=>amount.ToString("+0.##;-0.##;0",System.Globalization.CultureInfo.InvariantCulture);
        public static void FillSources(CrownBattleState state,int player,string unitId,List<CrownBuildingState> sources)
        {
            sources.Clear();
            foreach(var definition in CrownBoardRules.Map(state).Buildings)
            {
                var building=CrownBoardRules.Building(state,definition.Id);
                if(CrownUnitBonusRules.Kind(definition)!=ECrownUnitBonusKind.None && building?.Owner==player &&
                    building.AssignedBonusUnitId==unitId && CrownUnitBonusRules.CurrentStage(state,building)!=null)sources.Add(building);
            }
        }
        public static void Position(UiControllerBase controller,UiViewBase view,Vector2 position)
        {
            var content=(RectTransform)controller.transform.parent;
            view.transform.position=content.TransformPoint(new Vector3(position.x,content.rect.yMax+position.y,0));
            view.transform.localScale=Vector3.one;
        }
    }
}
