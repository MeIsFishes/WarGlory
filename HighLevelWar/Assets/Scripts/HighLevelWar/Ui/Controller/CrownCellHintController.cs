using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownCellHintController : CrownUiControllerBase<CrownCellHintView>
    {
        private bool selectedCell,reachableCell;
        private Color destinationFrameColor;
        protected override void OnCrownInit()=>destinationFrameColor=m_View.DestinationFrame.color;
        public void Bind(Vector2 offset,bool selected,bool reachable,int edges,Color owner)
        {
            m_View.PathRoot.gameObject.SetActive(false);
            m_View.PathRoot.anchoredPosition=Vector2.zero;
            ((RectTransform)m_View.transform).anchoredPosition=offset;
            selectedCell=selected;reachableCell=reachable;
            for(int i=0;i<4;i++)
            {
                m_View.Edges[i].enabled=(edges&(1<<i))!=0;m_View.Edges[i].color=owner;
                m_View.SelectedEdges[i].enabled=selected||reachable;
                m_View.SelectedEdges[i].color=selected?new Color(1,.82f,.25f):new Color(.32f,.76f,1,.86f);
            }
            m_View.Selection.enabled=selected||reachable;
            m_View.Selection.color=selected?new Color(1,.82f,.25f,.18f):new Color(.15f,.60f,.95f,.25f);
        }
        public void Preview(Sprite ghost,int target,int ghostColor=0,string ghostUnitId=null,string ghostVisualId=null,Color? hintColor=null,bool ghostLeft=false)
        {
            m_View.TargetMark.rectTransform.anchoredPosition=Vector2.zero;
            // Bind restores the selection borders before target hints are applied.
            var layout=ghostUnitId==null?null:BbxCommon.DataApi.GetData<CrownPresentationData>()?.Find(ghostVisualId??ghostUnitId);
            m_View.Ghost.rectTransform.sizeDelta=Vector2.one*(layout?.MapSize??46);
            m_View.Ghost.rectTransform.anchoredPosition=(layout?.MapOffset??new Vector2(0,3));
            if(ghost!=null && layout!=null && ghost.name==layout.PreviewSpriteKey)
            {
                m_View.Ghost.rectTransform.sizeDelta*=layout.PreviewScale;
                m_View.Ghost.rectTransform.anchoredPosition+=layout.PreviewOffset*(layout.MapSize/46);
            }
            bool mirror=layout?.MirrorForFacing(ghostLeft)??ghostLeft;
            if(mirror)
            {
                var position=m_View.Ghost.rectTransform.anchoredPosition;
                position.x=2*(layout?.FacingCenterX??0)-position.x;
                m_View.Ghost.rectTransform.anchoredPosition=position;
            }
            var unit=ghostUnitId==null?null:BbxCommon.DataApi.GetData<CrownUnitCsvData>(ghostUnitId);
            var footprint=new CrownUnitFootprint(default,unit);
            m_View.Ghost.rectTransform.anchoredPosition+=new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24);
            m_View.Ghost.rectTransform.localScale=new Vector3(mirror?-1:1,1,1);
            m_View.Ghost.sprite=ghost;m_View.Ghost.enabled=ghost!=null;CrownPlayerColors.Apply(m_View.Ghost,ghostColor);m_View.Ghost.color=new Color(1,1,1,BbxCommon.DataApi.GetData<CrownPresentationData>().DestinationAlpha);
            m_View.DestinationFrame.enabled=false;
            if(ghost!=null && footprint.IsMultiCell)ShowDestinationFrame(footprint);
            for(int i=0;i<m_View.DestinationEdges.Length;i++)
            {
                var edge=m_View.DestinationEdges[i];edge.enabled=ghost!=null && !footprint.IsMultiCell;
                edge.color=BbxCommon.DataApi.GetData<CrownPresentationData>().PathHighlight;
                var center=new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24);var half=new Vector2(footprint.Width*24-3,footprint.Height*24-3);
                edge.rectTransform.anchoredPosition=center+new Vector2(i==0?-half.x:i==1?half.x:0,i==2?half.y:i==3?-half.y:0);
                edge.rectTransform.sizeDelta=i<2?new Vector2(2,footprint.Height*48-4):new Vector2(footprint.Width*48-4,2);
            }
            m_View.TargetOverlay.enabled=target!=0 && !reachableCell && !selectedCell;m_View.TargetMark.text=target==6?"╳":target==2?"+":target==3?"◇":target==4?"↗":"";
            m_View.TargetMark.enabled=!string.IsNullOrEmpty(m_View.TargetMark.text);
            var color=(target==2 || target==7)?new Color(.25f,1,.55f):target==3?new Color(1,.65f,.2f):target==4?new Color(.8f,.45f,1):target==6?new Color(1,.6f,.45f):new Color(1,.3f,.3f);
            if(hintColor.HasValue)color=hintColor.Value;
            m_View.TargetMark.color=color;
            if(target!=0 && !selectedCell && !reachableCell)
                foreach(var edge in m_View.SelectedEdges){edge.enabled=true;edge.color=color;}
            if(!hintColor.HasValue)color.a=target==7?.15f:.34f;m_View.TargetOverlay.color=color;
        }
        public void ShowRecruitTile()
        {
            Preview(null,0);
            m_View.TargetOverlay.color=new Color(1,1,1,.34f);
            m_View.TargetOverlay.enabled=true;
        }
        public void ShowDestinationFrame(CrownUnitFootprint footprint,bool invalid=false)
        {
            var frame=m_View.DestinationFrame;
            frame.enabled=true;
            frame.color=invalid?new Color(1,.24f,.24f,.9f):destinationFrameColor;
            frame.rectTransform.anchoredPosition=new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24);
            frame.rectTransform.sizeDelta=new Vector2(footprint.Width*48,footprint.Height*48);
        }
        public void PathGeometry(bool active,Vector2 incoming,Vector2 outgoing,bool endpoint,Vector2 centerOffset=default)
        {
            m_View.PathRoot.anchoredPosition=centerOffset;
            m_View.PathRoot.gameObject.SetActive(active);if(!active)return;
            var data=BbxCommon.DataApi.GetData<CrownPresentationData>();
            m_View.PathShape.Set(incoming,outgoing,endpoint,data.PathWidth*48,data.PathOutline,data.PathHighlight,data.PathColor);
        }
        public void ChainGeometry(Vector2 from,Vector2 to,int order,Color color)
        {
            m_View.PathRoot.anchoredPosition=Vector2.zero;
            var data=BbxCommon.DataApi.GetData<CrownPresentationData>();
            m_View.PathRoot.gameObject.SetActive(true);
            m_View.PathShape.SetLink(from,to,data.PathWidth*36,data.PathOutline,Color.white,color);
            m_View.TargetMark.text=order.ToString();m_View.TargetMark.enabled=true;m_View.TargetMark.color=color;
            m_View.TargetMark.rectTransform.anchoredPosition=new Vector2(-16,-16);
        }
    }
}
