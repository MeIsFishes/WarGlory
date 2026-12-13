using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownUnitStatusController : CrownUiControllerBase<CrownUnitStatusView>
    {
        private CrownBoardController board;
        private int unitId,index;
        private string iconKey,title;
        private System.Func<string> read;
        private RectTransform Anchor=>m_View.Frame.rectTransform;

        protected override void OnCrownInit()
        {
            read=()=>board?.ReadUnitStatus(unitId,index,iconKey);
            m_View.Hover.AddCallback(EUiEvent.PointerEnter,_=>m_View.Highlight.enabled=true);
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>m_View.Highlight.enabled=false);
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>
            {
                if(board!=null)UiApi.GetUiController<CrownAttributeTooltipController>().Open(Anchor,title,read,m_View.Icon.sprite,beside:board.UnitStatusPanel);
            });
        }

        internal void Bind(CrownBoardController owner,int id,int position,CrownUnitBuff buff,int layers)
        {
            if(unitId!=id || iconKey!=buff.IconKey || title!=buff.DisplayName)
            {
                CloseTip();
                m_View.Hover.CancelHover();
            }
            board=owner;unitId=id;index=position;title=buff.DisplayName;
            if(iconKey!=buff.IconKey || m_View.Icon.sprite==null)
            {
                iconKey=buff.IconKey;
                m_View.Icon.sprite=ResourceApi.LoadSprite(iconKey);
            }
            m_View.Frame.color=buff.Negative?new Color32(178,54,45,255):new Color32(57,135,60,255);
            m_View.Badge.gameObject.SetActive(layers>1);
            if(layers>1)m_View.Count.text="×"+layers;
        }
        private void CloseTip()
        {
            m_View.Highlight.enabled=false;
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(Anchor);
        }
        protected override void OnUiHide()=>CloseTip();
        protected override void OnUiClose()
        {
            CloseTip();board=null;unitId=index=-1;iconKey=title=null;m_View.Icon.sprite=null;
        }
    }
}
