using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownAttackTooltipColumnController : CrownUiControllerBase<CrownAttackTooltipColumnView>
    {
        public const float NameHeight=36, SectionGap=16, ColumnGap=32, DividerBottomInset=16;
        public float BasicHeight {get;private set;}
        public float SourcesHeight {get;private set;}
        public void Bind(CrownAttackDescription description,float width,bool divider)
        {
            m_View.Name.text=description.Name;m_View.Basic.text=description.Basic;m_View.Sources.text=description.Sources;
            m_View.Divider.gameObject.SetActive(divider);
            m_View.Name.rectTransform.sizeDelta=new Vector2(width,NameHeight);
            BasicHeight=Mathf.Ceil(m_View.Basic.GetPreferredValues(description.Basic,width,0).y)+4;
            SourcesHeight=string.IsNullOrEmpty(description.Sources)?0:Mathf.Ceil(m_View.Sources.GetPreferredValues(description.Sources,width,0).y)+4;
            m_View.Basic.rectTransform.sizeDelta=new Vector2(width,BasicHeight);
            m_View.Sources.rectTransform.sizeDelta=new Vector2(width,SourcesHeight);
            m_View.Sources.gameObject.SetActive(SourcesHeight>0);
        }
        public void Layout(int index,float width,float height,float basicHeight)
        {
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);
            rect.sizeDelta=new Vector2(width,height);
            ((RectTransform)m_View.transform).sizeDelta=new Vector2(width,height);
            transform.localPosition=new Vector3(index*(width+ColumnGap)+width*.5f,-height*.5f,0);
            m_View.Basic.rectTransform.anchoredPosition=new Vector2(0,-NameHeight-SectionGap);
            m_View.Sources.rectTransform.anchoredPosition=new Vector2(0,-NameHeight-SectionGap-basicHeight-SectionGap);
            var divider=m_View.Divider.rectTransform;divider.anchoredPosition=new Vector2(-width*.5f-ColumnGap*.5f,-DividerBottomInset*.5f);
            divider.sizeDelta=new Vector2(3,height+DividerBottomInset);
        }
        protected override void OnUiClose()
        {
            m_View.Name.text=m_View.Basic.text=m_View.Sources.text="";BasicHeight=SourcesHeight=0;
        }
    }
}
