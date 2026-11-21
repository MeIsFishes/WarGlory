using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownAreaEffectController : CrownUiControllerBase<CrownAreaEffectView>
    {
        private string m_Key;
        private string animationKey;
        private FrameAnimationResourceScope animationResources;
        private readonly FrameAnimationViewResources animationImages=new();
        private void Image(string key)
        {if(m_Key==key)return;m_Key=key;m_View.Sprite.sprite=ResourceApi.LoadSprite(key);}
        private void Animate(CrownDelayedAreaState area,float clock,int injections)
        {
            var stage=area.Spec.Stage(injections);string key=stage.AnimationKey;
            if(string.IsNullOrEmpty(key)){if(animationKey!=null)ReleaseAnimation();Image(stage.SpriteKey);return;}
            var runtime=PrepareAnimation(key);
            if(runtime==null)return;
            animationImages.Bind(m_View.Sprite,runtime.SpriteAt(runtime.FrameAt(Mathf.Repeat(Mathf.Max(0,clock),runtime.Duration))));
        }
        private FrameAnimationRuntime PrepareAnimation(string key)
        {
            if(animationKey!=key)
            {
                ReleaseAnimation();m_View.Sprite.sprite=null;animationKey=key;
                animationResources=new FrameAnimationResourceScope();
            }
            var asset=DataApi.GetData<FrameAnimationAsset>(animationKey)??throw new InvalidOperationException("Missing area animation: "+animationKey);
            return animationResources.Get(asset);
        }
        private void ReleaseAnimation()
        {
            animationImages.Dispose();animationResources?.Dispose();animationResources=null;animationKey=null;m_Key=null;
        }
        public void Burst(CrownAnimationOverlay effect,Vector2 position,float seconds,CrownDelayedAreaState area=null)
        {
            if(!effect.Sample(seconds,out float localTime)){ReleaseAnimation();m_View.Sprite.sprite=null;return;}
            var runtime=PrepareAnimation(effect.Animation.Id);
            if(runtime==null)return;
            int index=runtime.FrameAt(effect.VisualTime(localTime,false));var frame=runtime.Sequence.Frames[index];
            animationImages.Bind(m_View.Sprite,runtime.SpriteAt(index));
            ((RectTransform)transform).anchoredPosition=position;
            m_View.Sprite.preserveAspect=true;
            m_View.Sprite.rectTransform.anchoredPosition=Vector2.up*20+frame.Offset;
            m_View.Sprite.rectTransform.sizeDelta=Vector2.one*(effect.Animation.EffectSize*frame.Scale);
            m_View.Sprite.rectTransform.localEulerAngles=Vector3.zero;
            m_View.Sprite.color=new Color(1,1,1,effect.OpacityAt(seconds));
            if(area!=null)
            {
                var stage=area.Spec.Stage(area.Injections);
                // Cover the selected cells, including the corners of square stages.
                float diameter=(stage.Radius*2+1)*48*(stage.Square?Mathf.Sqrt(2):1);
                float progress=Mathf.Clamp01((seconds-effect.Delay)/(effect.Duration-effect.Delay));
                float growth=progress<.5f?Mathf.Lerp(.2f,1,Mathf.SmoothStep(0,1,progress*2)):
                    Mathf.Lerp(1,1.25f,Mathf.SmoothStep(0,1,(progress-.5f)*2));
                m_View.Sprite.rectTransform.anchoredPosition=frame.Offset;
                m_View.Sprite.rectTransform.sizeDelta=Vector2.one*(diameter*growth*frame.Scale);
                m_View.Sprite.color=new Color(1,1,1,effect.OpacityAt(seconds)*(1-Mathf.SmoothStep(0,1,progress)));
            }
        }
        public void Orb(CrownDelayedAreaState area,Vector2 position,float clock,float arrival=1,float opacity=1,int injections=-1)
        {
            if(injections<0)injections=area.Injections;
            ((RectTransform)transform).anchoredPosition=position;
            Animate(area,clock,injections);m_View.Sprite.preserveAspect=true;
            float strength=Mathf.Clamp01(injections/(float)Math.Max(1,area.Spec.MaxInjections));
            float agitation=strength*strength;
            float pulse=1+Mathf.Lerp(.012f,.14f,agitation)*Mathf.Sin(clock*Mathf.Lerp(1.4f,9,agitation));
            float size=Mathf.Lerp(30,76,strength)*pulse;
            m_View.Sprite.rectTransform.anchoredPosition=new Vector2(agitation*2.5f*Mathf.Sin(clock*11),20+agitation*2*Mathf.Cos(clock*8));
            m_View.Sprite.rectTransform.sizeDelta=new Vector2(size*(1+agitation*.07f*Mathf.Sin(clock*7)),size*(1-agitation*.07f*Mathf.Sin(clock*7)))*Mathf.SmoothStep(.15f,1,Mathf.Clamp01(arrival));
            m_View.Sprite.rectTransform.localEulerAngles=new Vector3(0,0,Mathf.Lerp(1,13,agitation)*Mathf.Sin(clock*Mathf.Lerp(.6f,3,agitation)));
            m_View.Sprite.color=new Color(1,1,1,(Mathf.Lerp(.95f,.85f,agitation)+.1f*agitation*Mathf.Sin(clock*8))*Mathf.Clamp01(opacity));
        }
        public void Inject(CrownAnimationOverlay energy,Vector2 position,float seconds)
        {
            Burst(energy,position,seconds);
            // The dedicated violet filament is already painted at its authored thickness and color.
            m_View.Sprite.color=new Color(1,1,1,energy.Opacity);
        }
        public void Link(string key,Vector2 from,Vector2 to,float width,Color tint)
        {
            if(animationKey!=null)ReleaseAnimation();
            Image(key);
            var delta=to-from;
            ((RectTransform)transform).anchoredPosition=(from+to)*.5f;
            var sprite=m_View.Sprite;
            sprite.preserveAspect=false;
            sprite.rectTransform.anchoredPosition=Vector2.zero;
            sprite.rectTransform.sizeDelta=new Vector2(delta.magnitude*1.1f,width);
            sprite.rectTransform.localEulerAngles=new Vector3(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            sprite.color=tint;
        }
        protected override void OnUiHide(){ReleaseAnimation();m_View.Sprite.sprite=null;}
        protected override void OnUiClose(){ReleaseAnimation();m_View.Sprite.sprite=null;}
        protected override void OnCrownDestroy(){ReleaseAnimation();}
    }
}
