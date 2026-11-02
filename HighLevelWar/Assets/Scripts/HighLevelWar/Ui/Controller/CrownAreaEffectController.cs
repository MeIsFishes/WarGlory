using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownAreaEffectController : CrownUiControllerBase<CrownAreaEffectView>
    {
        private string m_Key;
        private void Image(string key)
        {if(m_Key==key)return;m_Key=key;m_View.Sprite.sprite=ResourceApi.LoadSprite(key);}
        public void Orb(CrownDelayedAreaState area,Vector2 position,float clock,float arrival=1)
        {
            ((RectTransform)transform).anchoredPosition=position;
            Image(area.Spec.Stage(area.Injections).SpriteKey);m_View.Sprite.preserveAspect=true;
            m_View.Sprite.rectTransform.anchoredPosition=new Vector2(0,20);
            float pulse=1+.035f*Mathf.Sin(clock*2.2f);
            m_View.Sprite.rectTransform.sizeDelta=Vector2.one*(54*pulse*Mathf.SmoothStep(.15f,1,Mathf.Clamp01(arrival)));
            m_View.Sprite.rectTransform.localEulerAngles=new Vector3(0,0,4*Mathf.Sin(clock*.7f));
            m_View.Sprite.color=new Color(1,1,1,.83f+.1f*Mathf.Sin(clock*1.8f));
        }
        public void Drop(string key,Vector2 center,Vector2 destination,int kind,float progress)
        {
            Image(key);m_View.Sprite.preserveAspect=false;
            progress=Mathf.Clamp01(progress);float travel=Mathf.SmoothStep(0,1,Mathf.Clamp01(progress/.72f));
            ((RectTransform)transform).anchoredPosition=Vector2.Lerp(center+Vector2.up*24,destination,travel)+Vector2.up*(12*Mathf.Sin(travel*Mathf.PI));
            float spread=Mathf.Clamp01((progress-.72f)/.28f);
            m_View.Sprite.rectTransform.anchoredPosition=Vector2.zero;m_View.Sprite.rectTransform.localEulerAngles=Vector3.zero;
            m_View.Sprite.rectTransform.sizeDelta=new Vector2(Mathf.Lerp(64,80,spread),Mathf.Lerp(64,3,spread));
            var color=kind<0?new Color(.33f,.95f,.38f):kind>0?new Color(.72f,.32f,.94f):new Color(.57f,.42f,.66f);
            color.a=(kind==0?.32f:.78f)*(1-spread);m_View.Sprite.color=color;
        }
        public void Charge(CrownDelayedAreaState area,Vector2 from,Vector2 to,float progress)
        {
            Image(area.Spec.Stage(area.Injections).SpriteKey);m_View.Sprite.preserveAspect=true;
            ((RectTransform)transform).anchoredPosition=Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,progress));
            m_View.Sprite.rectTransform.anchoredPosition=Vector2.up*20;m_View.Sprite.rectTransform.sizeDelta=Vector2.one*18;
            m_View.Sprite.rectTransform.localEulerAngles=new Vector3(0,0,progress*180);m_View.Sprite.color=new Color(1,.75f,1,1-progress);
        }
        protected override void OnUiClose(){m_Key=null;m_View.Sprite.sprite=null;}
    }
}
