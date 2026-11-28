using System;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownUnitAttributeController : CrownUiControllerBase<CrownUnitAttributeView>
    {
        private static readonly string[] Labels={"CROWN_TEXT_0854","CROWN_TEXT_0855","CROWN_TEXT_0112","CROWN_TEXT_0081","CROWN_TEXT_0018","CROWN_TEXT_0857"};
        private Action<int,RectTransform> m_Hover;
        private int m_Group=-1,m_UnitId=-1;
        public SpriteRenderer IconRenderer=>m_View.Icon.Renderer;
        protected override void OnCrownInit()
        {
            m_View.Icon.Renderer.forceRenderingOff=true;
            MaterialReferenceManager.AddFontAsset(m_View.AttackCountFont);
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>m_Hover?.Invoke(m_Group,(RectTransform)m_View.Hover.transform));
            // The tooltip owns the short pointer-exit grace period so its scrollbars remain reachable.
        }
        public void Bind(int unitId,int group,string value,int strikes,Action<int,RectTransform> hover)
        {
            if(m_Group!=group || m_UnitId!=unitId)EndHover();
            m_Group=group;m_UnitId=unitId;m_Hover=hover;
            int slot=SlotForGroup(group);
            m_View.Label.text=LocApi.GetLocText(Labels[slot]);
            m_View.Value.text=strikes==1?value:value+" <size=80%><font=\""+m_View.AttackCountFont.name+"\">X "+strikes+"</font></size>";
            m_View.Icon.uvRect=new Rect(slot%3/3f,slot<3?.5f:0,1f/3f,.5f);
        }
        private static int SlotForGroup(int group)=>group>2?group-1:group;
        private void EndHover()=>UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor((RectTransform)m_View.Hover.transform);
        protected override void OnUiHide(){EndHover();}
        protected override void OnUiClose(){EndHover();m_Group=m_UnitId=-1;m_Hover=null;m_View.Value.text="";}
        protected override void OnTypographyChanged(){if(m_Group>=0)m_View.Label.text=LocApi.GetLocText(Labels[SlotForGroup(m_Group)]);}
    }
}
