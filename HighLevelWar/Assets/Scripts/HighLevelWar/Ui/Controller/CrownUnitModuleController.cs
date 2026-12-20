using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>One pooled extra drawing in the unit's sorting group. No health bar or selection target.</summary>
    public sealed class CrownUnitModuleController : CrownUiControllerBase<CrownUnitModuleView>
    {
        private readonly FrameAnimationViewResources m_Images=new();
        internal RectTransform BodyRect=>m_View.Body.rectTransform;
        internal void SetFrame(Sprite sprite,int color,bool dimmed,int order,RectTransform occlusionRoot)
        {
            var body=m_View.Body;
            m_Images.Bind(body,sprite);
            CrownPlayerColors.Apply(body,color,dimmed,CrownDyePass.WorldUnit);
            body.Renderer.sortingOrder=order;
            m_Images.Bind(m_View.Flash,sprite);
            var ghost=m_View.Occlusion;
            if(ghost.transform.parent!=occlusionRoot)ghost.transform.SetParent(occlusionRoot,false);
            m_Images.Bind(ghost,sprite);
            ghost.Renderer.sortingOrder=order;
        }

        internal void Sync(CrownUnitView owner,Vector2 offset,bool visible)
        {
            var body=m_View.Body;
            body.enabled=visible && owner.Unit.enabled && body.sprite!=null;
            m_View.Flash.enabled=body.enabled && owner.HitFlash.enabled;
            m_View.Occlusion.enabled=body.enabled && owner.OcclusionBody.enabled;
            if(!body.enabled)return;
            var source=owner.Unit.rectTransform;
            body.color=owner.Unit.color;
            Copy(body,owner.Unit);
            if(m_View.Flash.enabled){m_View.Flash.color=owner.HitFlash.color;Copy(m_View.Flash,owner.HitFlash);}
            if(m_View.Occlusion.enabled)
            {
                m_View.Occlusion.material=owner.OcclusionBody.material;
                m_View.Occlusion.color=owner.OcclusionBody.color;
                Copy(m_View.Occlusion,owner.OcclusionBody);
            }

            void Copy(CrownSpriteVisual image,CrownSpriteVisual reference)
            {
                image.Renderer.gameObject.layer=reference.Renderer.gameObject.layer;
                var rect=image.rectTransform;
                rect.anchoredPosition=source.anchoredPosition-offset;
                rect.sizeDelta=source.sizeDelta;
                rect.localScale=source.localScale;
                rect.localRotation=source.localRotation;
            }
        }

        protected override void OnUiClose()
        {
            m_View.Occlusion.transform.SetParent(m_View.transform,false);
            m_View.Body.enabled=m_View.Flash.enabled=m_View.Occlusion.enabled=false;
            m_View.Body.material=m_View.Occlusion.material=null;
            m_Images.Dispose();
        }
        protected override void OnCrownDestroy()=>m_Images.Dispose();
    }
}
