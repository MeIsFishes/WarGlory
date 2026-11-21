using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownTechnologyConnectionController : UiControllerBase<CrownTechnologyConnectionView>
    {
        public void Bind(Vector2 from,Vector2 to)
        {
            // End at the square frame boundaries, even for branching prerequisites.
            from+=Vector2.up*12;to+=Vector2.up*12;
            var delta=to-from;var direction=delta.normalized;
            float inset=40/Mathf.Max(Mathf.Abs(direction.x),Mathf.Abs(direction.y));
            from+=direction*inset;to-=direction*inset;delta=to-from;
            var rect=m_View.Line.rectTransform;var parent=(RectTransform)transform.parent;
            rect.position=parent.TransformPoint(new Vector3((from.x+to.x)*.5f,parent.rect.yMax+(from.y+to.y)*.5f,0));
            rect.sizeDelta=new Vector2(delta.magnitude,2);rect.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }
    }
}
