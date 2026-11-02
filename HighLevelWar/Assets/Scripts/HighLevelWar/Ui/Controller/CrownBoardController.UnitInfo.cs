using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private System.Action<int,RectTransform> m_UnitAttributeHover;
        private void RefreshUnitAttributes(CrownBattleState state,CrownUnitState unit)
        {
            var stats=CrownBoardRules.UnitData(unit);
            int shieldMaximum=checked(stats.Shield+unit.GrantedShieldCapacity);
            bool shield=shieldMaximum>0 || unit.Shield>0 || unit.TemporaryShield>0,strikes=stats.Strikes!=1;
            int count=7-(shield?0:1)-(strikes?0:1);
            float height=Mathf.CeilToInt(count/2f)*36;
            var list=(RectTransform)m_View.UnitAttributes.transform;
            list.sizeDelta=new Vector2(440,height);list.anchoredPosition=new Vector2(126,68-height*.5f);
            m_View.UnitAttributes.ModifyCount<CrownUnitAttributeController>(count);
            int item=0;
            for(int group=0;group<7;group++)
            {
                if(group==1 && !shield || group==3 && !strikes)continue;
                string value=group switch
                {
                    0=>unit.Hp+" / "+stats.Hp,
                    1=>unit.TemporaryShield>0?LocApi.GetLocText("CROWN_TEMP_SHIELD_VALUES",unit.Shield,shieldMaximum,unit.TemporaryShield):unit.Shield+" / "+shieldMaximum,
                    2=>stats.DamageMin+" ~ "+stats.DamageMax,
                    3=>stats.Strikes.ToString(),
                    4=>CrownCombatRules.Armor(state,unit).ToString(),
                    5=>CrownBoardRules.MovementTotal(unit).ToString(),
                    _=>CrownUiText.Range(stats)
                };
                m_View.UnitAttributes.GetItem<CrownUnitAttributeController>(item++).Bind(unit.Id,group,value,m_UnitAttributeHover);
            }
            m_View.UnitAttributes.RefreshLayout();
            float top=68-height-12;
            m_View.UnitTagsRoot.anchoredPosition=new Vector2(126,top);
            m_View.UnitTagsRoot.sizeDelta=new Vector2(440,top+156);
            m_View.UnitTags.rectTransform.sizeDelta=new Vector2(380,top+156);
            m_View.UnitTags.text=CrownAttributeRules.Tags(stats);
        }
        private void ShowUnitAttribute(int index,RectTransform anchor)
        {
            if(component?.State==null || component.State.Phase!=CrownPhase.Ready)return;
            var unit=component.State.Units.Find(u=>u.Id==selected);
            if(unit==null || !CrownBoardRules.UnitVisible(component.State,CrownObserver.Player(component.State),unit))return;
            int unitId=unit.Id;
            if(index==2)
            {
                UiApi.GetUiController<CrownAttributeTooltipController>().OpenAttacks(anchor,()=>
                {
                    var current=component?.State.Units.Find(u=>u.Id==unitId);
                    return current==null || selected!=unitId?null:CrownBoardRules.UnitData(current);
                },()=>
                {
                    var current=component?.State.Units.Find(u=>u.Id==unitId);
                    return current==null?null:CrownBuffRules.DescribeScheduled(component.State,current);
                });
                return;
            }
            UiApi.GetUiController<CrownAttributeTooltipController>().Open(anchor,null,()=>
            {
                var current=component?.State.Units.Find(u=>u.Id==unitId);
                if(current==null || selected!=unitId)return LocApi.GetLocText("CROWN_TEXT_0535");
                var stats=CrownBoardRules.UnitData(current);
                string text=index==4?CrownAttributeRules.Describe(stats,ECrownAttribute.Armor,finalValue:CrownCombatRules.Armor(component.State,current)):
                    index==5?CrownAttributeRules.Describe(stats,ECrownAttribute.Move,finalValue:CrownBoardRules.MovementTotal(current)):
                    CrownAttributeRules.DescribeGroup(stats,index);
                if(index==4)text+=LocApi.GetLocText("CROWN_TEXT_0536")+current.TemporaryArmor+LocApi.GetLocText("CROWN_TEXT_0537")+
                    CrownBoardRules.TerrainArmor(component.State,current)+LocApi.GetLocText("CROWN_BUILDING_ARMOR")+CrownBoardRules.BuildingArmor(component.State,current);
                if(index==1)text+="\n"+LocApi.GetLocText("CROWN_TEMP_SHIELD_DETAIL",current.Shield,checked(stats.Shield+current.GrantedShieldCapacity),current.TemporaryShield);
                if(index==5)text+=LocApi.GetLocText("CROWN_TEXT_0539")+current.TemporaryMove;
                return text;
            });
        }
    }
}
