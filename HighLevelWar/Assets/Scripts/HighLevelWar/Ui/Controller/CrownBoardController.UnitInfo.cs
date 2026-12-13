using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        // Retain the attribute IDs used by the shared tooltip rules.
        private static readonly int[] UnitAttributeGroups={2,4,5,6};
        private System.Action<int,RectTransform> m_UnitAttributeHover;
        private enum HudRelation { Default, Own, Ally, Enemy }
        private static readonly int HudRelationProperty=Shader.PropertyToID("_HudRelation");
        private HudRelation m_HudRelation;
        private Material m_HudRelationMaterial;
        private (Graphic Surface,Material Original)[] m_HudRelationSurfaces;
        private Image m_CombatRelationBorder;
        private Color m_CombatDefaultBorder;
        // The overlay Canvas displays one clipped surface. The native icon camera runs
        // only to populate a changed four-attribute layout, never on an idle frame.
        private RenderTexture m_UnitIconLayout;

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

        private void SetUnitPanelVisible(bool visible)
        {
            if(m_View.UnitPanel.activeSelf==visible)return;
            if(!visible)UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseForPanel(m_View.UnitPanel.transform);
            m_View.UnitPanel.SetActive(visible);
        }

        private readonly System.Collections.Generic.List<CrownUnitBuff> unitStatusRows=new();
        private readonly System.Collections.Generic.List<int> unitStatusHeads=new();
        private int statusUnitId=-1;
        internal RectTransform UnitStatusPanel=>(RectTransform)m_View.UnitPanel.transform;

        private void RefreshUnitAttributes(CrownBattleState state,CrownUnitState unit)
        {
            var stats=CrownBoardRules.UnitData(unit);
            int shield=checked(unit.Shield+unit.TemporaryShield);
            SetVital(0,unit.Hp,stats.Hp);
            SetVital(1,unit.Sp,stats.SpMax);
            SetVital(2,shield,checked(stats.Shield+unit.GrantedShieldCapacity+unit.TemporaryShield));
            for(int i=0;i<UnitAttributeGroups.Length;i++)
            {
                int group=UnitAttributeGroups[i];
                string value=group switch
                {
                    2=>stats.DamageMin+" ~ "+stats.DamageMax,
                    4=>CrownCombatRules.Armor(state,unit).ToString(),
                    5=>CrownBoardRules.MovementTotal(unit).ToString(),
                    _=>CrownUiText.Range(stats)
                };
                m_View.UnitAttributes.GetItem<CrownUnitAttributeController>(i).Bind(unit.Id,group,value,m_UnitAttributeHover);
            }
            RefreshUnitIconSurface();
            m_View.UnitTags.text="<nobr>"+CrownAttributeRules.Tags(stats).Replace("、","</nobr>、<nobr>")+"</nobr>";
            RefreshUnitStatuses(state,unit);

            void SetVital(int row,int current,int maximum)
            {
                maximum=Mathf.Max(current,maximum);
                m_View.UnitVitalValues[row].text=current+" / "+maximum;
                float width=m_View.UnitVitalTracks[row].rectTransform.rect.width-2;
                float perPoint=maximum>0?width/maximum:0;
                var fill=m_View.UnitVitalFills[row].rectTransform;
                if(row==2)
                    CrownShieldBar.Layout(fill,m_View.UnitPhysicalFill.rectTransform,m_View.UnitMagicalFill.rectTransform,
                        shield,unit.PhysicalBarrier,unit.MagicalBarrier,0,perPoint,width);
                else fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,perPoint*current);
            }
        }

        private void ClearUnitStatuses()
        {
            if(statusUnitId<0)return;
            m_View.UnitStatuses.ClearItems();
            unitStatusRows.Clear();unitStatusHeads.Clear();statusUnitId=-1;
        }

        private void RefreshUnitStatuses(CrownBattleState state,CrownUnitState unit)
        {
            CrownBuffRules.CollectVisible(unit,unitStatusRows,state);
            unitStatusHeads.Clear();
            for(int i=0;i<unitStatusRows.Count;i++)
            {
                bool duplicate=false;
                foreach(int head in unitStatusHeads)
                    if(CrownBuffRules.SameStatus(unitStatusRows[i],unitStatusRows[head])){duplicate=true;break;}
                if(!duplicate)unitStatusHeads.Add(i);
            }
            var list=m_View.UnitStatuses;
            var scroll=m_View.UnitStatusScroll;
            float width=Mathf.Max(scroll.viewport.rect.width,unitStatusHeads.Count*CrownUnitStatusView.Stride);
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            if(statusUnitId!=unit.Id || width<=scroll.viewport.rect.width)
            {
                scroll.StopMovement();scroll.content.anchoredPosition=Vector2.zero;
            }
            statusUnitId=unit.Id;
            list.ModifyCount<CrownUnitStatusController>(unitStatusHeads.Count);
            for(int i=0;i<unitStatusHeads.Count;i++)
            {
                var row=unitStatusRows[unitStatusHeads[i]];
                int layers=0;
                foreach(var item in unitStatusRows)
                    if(CrownBuffRules.SameStatus(item,row))layers+=CrownBuffRules.DisplayStacks(item);
                list.GetItem<CrownUnitStatusController>(i).Bind(this,unit.Id,i,row,layers);
            }
        }

        internal string ReadUnitStatus(int unitId,int index,string key)
        {
            if(component?.State==null || selected!=unitId || statusUnitId!=unitId ||
                (uint)index>=(uint)unitStatusHeads.Count)return null;
            var row=unitStatusRows[unitStatusHeads[index]];
            if(row.IconKey!=key || !drawnUnits.TryGetValue(unitId,out var unit) && !actualUnits.TryGetValue(unitId,out unit))return null;
            return CrownBuffRules.DescribeStatus(component.State,unit,row,unitStatusRows);
        }

        private void RefreshUnitIconSurface()
        {
            var surface=m_View.UnitAttributeIconSurface;
            if(!surface.gameObject.activeInHierarchy)return;
            var rect=surface.rectTransform;
            Vector2 size=rect.rect.size;
            if(size.x<=0 || size.y<=0)return;
            int width=Mathf.CeilToInt(size.x*Mathf.Max(1,Mathf.Abs(rect.lossyScale.x)));
            int height=Mathf.CeilToInt(size.y*Mathf.Max(1,Mathf.Abs(rect.lossyScale.y)));
            var items=m_View.UnitAttributes.ItemWrapper;
            var target=m_UnitIconLayout;
            if(target==null || target.width!=width || target.height!=height || !target.IsCreated())
            {
                if(target!=null){target.Release();ReleaseDrawingResource(target);}
                target=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32)
                    {name="Unit attribute icons",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                target.Create();m_UnitIconLayout=target;
                var cam=m_View.UnitAttributeIconCamera;
                cam.targetTexture=target;
                cam.transform.SetPositionAndRotation(rect.TransformPoint(rect.rect.center)-rect.forward*10,rect.rotation);
                cam.orthographicSize=rect.TransformVector(Vector3.up*size.y).magnitude*.5f;
                cam.aspect=rect.TransformVector(Vector3.right*size.x).magnitude/(2*cam.orthographicSize);
                try
                {
                    for(int i=0;i<items.Count;i++)items.GetItem<CrownUnitAttributeController>(i).IconRenderer.forceRenderingOff=false;
                    cam.Render();
                }
                finally
                {
                    for(int i=0;i<items.Count;i++)items.GetItem<CrownUnitAttributeController>(i).IconRenderer.forceRenderingOff=true;
                    cam.targetTexture=null;
                }
            }
            if(surface.texture!=target)surface.texture=target;
        }

        private void ReleaseUnitIconSurfaces()
        {
            if(m_View.UnitAttributeIconSurface!=null)m_View.UnitAttributeIconSurface.texture=null;
            if(m_UnitIconLayout==null)return;
            m_UnitIconLayout.Release();ReleaseDrawingResource(m_UnitIconLayout);m_UnitIconLayout=null;
        }

        private void ShowUnitAttribute(int index,RectTransform anchor)
        {
            if(component?.State==null || component.State.Phase!=CrownPhase.Ready)return;
            var unit=component.State.Units.Find(u=>u.Id==selected);
            if(unit==null)return;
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
                if(index==8)return CrownAttributeRules.Describe(stats,ECrownAttribute.SpMax)+"\n"+CrownAttributeRules.Describe(stats,ECrownAttribute.SpRecovery);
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
