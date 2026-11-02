using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownHeroUpgradeChoiceController : CrownUiControllerBase<CrownHeroUpgradeChoiceView>
    {
        private CrownHeroUpgradeCsvData m_Option;
        private int m_UnitId;
        private Action<int,string> m_Click;
        private Action<int,string> m_Preview;
        private bool m_Locked,m_Learned,m_Previewing;
        private RectTransform m_HoverAnchor;
        protected override void OnCrownInit()
        {
            m_View.Select.onClick.AddListener(()=>
            {
                if(m_Option!=null && m_View.Select.gameObject.activeSelf && m_View.Select.interactable)
                    m_Click?.Invoke(m_UnitId,m_Option.Id);
            });
            BindHover(m_View.Hover,m_View.Icon.rectTransform);
            BindHover(m_View.SelectHover,(RectTransform)m_View.Select.transform);
        }
        private void BindHover(UiEventListener listener,RectTransform anchor)
        {
            listener.AddCallback(EUiEvent.Hover,_=>
            {
                if(m_Option==null)return;
                EndHover();m_HoverAnchor=anchor;
                if(anchor==m_View.Select.transform && m_View.Select.interactable)
                {m_Previewing=true;m_Preview?.Invoke(m_UnitId,m_Option.Id);}
                UiApi.GetUiController<CrownAttributeTooltipController>().Open(anchor,m_Option.DisplayName,()=>m_Option?.Description);
            });
            listener.AddCallback(EUiEvent.PointerExit,_=>{if(m_HoverAnchor==anchor)EndHover();});
        }
        private void EndHover()
        {
            if(m_Previewing){m_Previewing=false;m_Preview?.Invoke(m_UnitId,null);}
            if(m_HoverAnchor!=null)UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(m_HoverAnchor);
            m_HoverAnchor=null;
        }
        public void Bind(CrownHeroUpgradeCsvData option,int unitId,int index,bool available,bool learned,
            bool locked,Action<int,string> click,Action<int,string> preview)
        {
            if(m_UnitId!=unitId || m_Option?.Id!=option.Id)EndHover();
            m_UnitId=unitId;m_Option=option;m_Click=click;m_Preview=preview;m_Locked=locked;m_Learned=learned;
            SetLockPreview(false);
            transform.localPosition=new Vector3(CrownHeroUpgradeChoiceView.Width*.5f+index*CrownHeroUpgradeChoiceView.Stride,0,0);
            m_View.Name.text=option.DisplayName;
            var sprite=ResourceApi.LoadSprite(option.IconKey);
            m_View.Icon.texture=sprite==null?null:sprite.texture;
            var crop=option.IconUv;
            var rect=sprite==null?new Rect(0,0,1,1):sprite.rect;
            var texture=sprite==null?Vector2.one:new Vector2(sprite.texture.width,sprite.texture.height);
            m_View.Icon.uvRect=new Rect((rect.x+crop.x*rect.width)/texture.x,(rect.y+crop.y*rect.height)/texture.y,
                crop.z*rect.width/texture.x,crop.w*rect.height/texture.y);
            m_View.Icon.material=learned?null:m_View.Grayscale;
            m_View.Icon.color=Color.white;
            bool showSelect=available && !learned;
            if(!showSelect && m_HoverAnchor==m_View.Select.transform)EndHover();
            m_View.Select.gameObject.SetActive(showSelect);
            m_View.Select.interactable=available;
        }
        public void SetLockPreview(bool preview)
        {
            m_View.Lock.gameObject.SetActive(!m_Learned && (m_Locked || preview));
            m_View.Lock.color=m_Locked?new Color(.95f,.3f,.3f):new Color(1f,.72f,.25f,.9f);
        }
        protected override void OnTypographyChanged(){if(m_Option!=null)m_View.Name.text=m_Option.DisplayName;}
        protected override void OnUiHide(){EndHover();}
        protected override void OnUiClose()
        {
            EndHover();m_Option=null;m_Click=m_Preview=null;m_UnitId=0;m_Locked=m_Learned=false;
            m_View.Lock.gameObject.SetActive(false);
            m_View.Icon.texture=null;m_View.Icon.uvRect=new Rect(0,0,1,1);m_View.Icon.material=null;
            m_View.Select.gameObject.SetActive(false);
        }
    }
}
