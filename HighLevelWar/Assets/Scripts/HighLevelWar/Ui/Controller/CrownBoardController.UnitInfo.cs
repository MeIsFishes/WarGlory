using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        // Retain the attribute IDs used by the shared tooltip rules.
        private static readonly int[] UnitAttributeGroups={0,1,2,4,5,6};
        private System.Action<int,RectTransform> m_UnitAttributeHover;
        private enum HudRelation { Default, Own, Ally, Enemy }
        private static readonly int HudRelationProperty=Shader.PropertyToID("_HudRelation");
        private HudRelation m_HudRelation;
        private Material m_HudRelationMaterial;
        private (Graphic Surface,Material Original)[] m_HudRelationSurfaces;
        private Image m_CombatRelationBorder;
        private Color m_CombatDefaultBorder;

        private void InitSelectionHudColors()
        {
            m_CombatRelationBorder=m_View.CombatPanel.GetComponent<Image>();
            m_CombatDefaultBorder=m_CombatRelationBorder.color;
            m_HudRelationSurfaces=new[]
            {
                WithMaterial(m_View.UnitPanel.GetComponent<Image>()),
                WithMaterial(m_View.CombatHeader.GetComponent<RawImage>()),
                WithMaterial(m_View.HeroUpgradePanel.GetComponent<Image>()),
                WithMaterial(m_View.SkillPanel.GetComponent<Image>()),
                WithMaterial(m_View.HeroUpgradeSidebar.GetComponent<Image>()),
                WithMaterial(m_View.SkillSidebar.GetComponent<Image>())
            };
            var source=m_View.Board.GetComponent<CrownWorldCanvas>().DefaultMaterial;
            m_HudRelationMaterial=new Material(source);
            m_HudRelationMaterial.EnableKeyword("CROWN_HUD_RELATION");

            static (Graphic,Material) WithMaterial(Graphic surface)=>(surface,surface.material);
        }

        private void RefreshSelectionHudColors(CrownBattleState state,int observer,int owner)
        {
            if(!CrownTeamRules.IsParticipant(state,observer) || !CrownTeamRules.IsParticipant(state,owner))
            {
                ApplySelectionHudColors(HudRelation.Default);
                return;
            }
            ApplySelectionHudColors(owner==observer?HudRelation.Own:
                CrownTeamRules.SameTeam(state,observer,owner)?HudRelation.Ally:HudRelation.Enemy);
        }

        private void ApplySelectionHudColors(HudRelation relation)
        {
            if(m_HudRelation==relation)return;
            m_HudRelation=relation;
            bool recolor=relation==HudRelation.Ally || relation==HudRelation.Enemy;
            if(recolor)m_HudRelationMaterial.SetFloat(HudRelationProperty,relation==HudRelation.Ally?1:2);
            foreach(var (surface,original) in m_HudRelationSurfaces)
                surface.material=recolor?m_HudRelationMaterial:original;
            m_CombatRelationBorder.color=relation switch
            {
                HudRelation.Own=>new Color32(66,114,167,255),
                HudRelation.Ally=>new Color32(68,124,82,255),
                HudRelation.Enemy=>new Color32(169,81,80,255),
                _=>m_CombatDefaultBorder
            };
        }

        private void ReleaseSelectionHudColors()
        {
            if(m_HudRelationMaterial!=null)ReleaseDrawingResource(m_HudRelationMaterial);
            m_HudRelationMaterial=null;
        }

        private void RefreshUnitAttributes(CrownBattleState state,CrownUnitState unit)
        {
            var stats=CrownBoardRules.UnitData(unit);
            int shieldMaximum=checked(stats.Shield+unit.GrantedShieldCapacity);
            bool shield=shieldMaximum>0 || unit.Shield>0 || unit.TemporaryShield>0;
            int count=UnitAttributeGroups.Length-(shield?0:1);
            float height=Mathf.CeilToInt(count/2f)*36;
            var list=(RectTransform)m_View.UnitAttributes.transform;
            list.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            m_View.UnitAttributes.ModifyCount<CrownUnitAttributeController>(count);
            int item=0;
            foreach(int group in UnitAttributeGroups)
            {
                if(group==1 && !shield)continue;
                string value=group switch
                {
                    0=>unit.Hp+" / "+stats.Hp,
                    1=>unit.TemporaryShield>0?LocApi.GetLocText("CROWN_TEMP_SHIELD_VALUES",unit.Shield,shieldMaximum,unit.TemporaryShield):unit.Shield+" / "+shieldMaximum,
                    2=>stats.DamageMin+" ~ "+stats.DamageMax,
                    4=>CrownCombatRules.Armor(state,unit).ToString(),
                    5=>CrownBoardRules.MovementTotal(unit).ToString(),
                    _=>CrownUiText.Range(stats)
                };
                m_View.UnitAttributes.GetItem<CrownUnitAttributeController>(item++).Bind(
                    unit.Id,group,value,group==2?stats.Strikes:1,m_UnitAttributeHover);
            }
            m_View.UnitAttributes.RefreshLayout();
            float top=list.anchoredPosition.y-height-12;
            var tags=m_View.UnitTagsRoot;
            tags.anchoredPosition=new Vector2(tags.anchoredPosition.x,top);
            tags.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,top+((RectTransform)tags.parent).rect.height*.5f);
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
                UiApi.GetUiController<CrownAttributeTooltipController>().Open(anchor,null,()=>
                {
                    var state=component?.State;
                    var current=state?.Units.Find(u=>u.Id==unitId);
                    return current==null || selected!=unitId?null:CrownAttackTooltipContent.Format(
                        CrownBoardRules.UnitData(current),CrownBuffRules.DescribeScheduled(state,current));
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
