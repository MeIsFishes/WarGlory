using BbxCommon;
using System;
using UnityEngine;

namespace HighLevelWar
{
    // Pooled construction effects or a construction site. Completed architecture belongs to the Village.
    public sealed class CrownSettlementPartController : CrownUiControllerBase<CrownSettlementPartView>
    {
        private readonly FrameAnimationViewResources animationImages=new();
        public void SetDrawOrder(int order)=>m_View.DrawingGroup.sortingOrder=order;
        public RectTransform DrawRoot => m_View.Drawing;
        public bool IsDrawn => m_View.Drawing.gameObject.activeSelf;

        public void Bind(RectTransform layer, Vector2 ground)
        {
            DrawRoot.SetParent(layer, false);
            DrawRoot.anchoredPosition = ground;
            Conceal();
        }

        public void Conceal() => DrawRoot.gameObject.SetActive(false);

        public void Pose(FrameAnimationFrame frame, Vector2 size, Func<string, Sprite> sprite)
        {
            DrawRoot.gameObject.SetActive(true);
            Paint(m_View.Body, sprite(frame.SpriteKey), frame.SourceUv, Vector2.Scale(frame.Offset, size), size * frame.Scale);
            m_View.Smoke.enabled = m_View.Mallet.enabled = false;
        }

        public void Construction(float seconds, Vector2 size, Func<string, Sprite> sprite,float scale=1)
        {
            Overlay(m_View.Smoke, CrownAnimationRules.Presentation("Upgrade-Smoke"), seconds,
                new Vector2(0, size.y * .15f), Mathf.Max(size.x, size.y) * 1.2f * scale, .65f, sprite);
            Overlay(m_View.Mallet, CrownAnimationRules.Presentation("Upgrade-Mallet"), seconds,
                new Vector2(size.x * .42f, size.y * .45f), Mathf.Max(size.x, size.y) * .6f * scale, 1, sprite);
        }

        // Completed architecture is drawn only by the complete Village model.
        public void Effects(float seconds,Vector2 size,Func<string,Sprite> sprite,bool hammer,float alpha=1)
        {
            DrawRoot.gameObject.SetActive(true);
            m_View.Body.enabled=false;
            Construction(seconds,size,sprite,hammer?1.5f:1);
            m_View.Mallet.enabled=hammer;
            var color=m_View.Smoke.color;color.a*=Mathf.Clamp01(alpha);m_View.Smoke.color=color;
        }

        private void Overlay(CrownSpriteVisual image, CrownAnimationData clip, float seconds, Vector2 center,
            float size, float alpha, Func<string, Sprite> sprite)
        {
            int index = clip.PlaybackSequence.LoopFrameAt(Mathf.Max(0, seconds) / clip.Duration) % clip.Frames.Length;
            var frame = clip.Frames[index];
            Paint(image, sprite(frame.SpriteKey), frame.SourceUv, center + frame.Offset * size, Vector2.one * (size * frame.Scale));
            image.color = new Color(1, 1, 1, alpha);
        }

        private void Paint(CrownSpriteVisual image, Sprite sprite, Rect uv, Vector2 position, Vector2 size)
        {
            if (sprite == null) throw new InvalidOperationException("Missing settlement part sprite");
            image.enabled = true;
            animationImages.Bind(image,sprite);
            image.uvRect = uv;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
        }

        protected override void OnUiHide(){if(!m_Destroying)Conceal();}
        protected override void OnUiClose()
        {
            if(!m_Destroying)
            {
                Conceal();
                // Only a normal Close restores the hierarchy for pooled reuse.
                DrawRoot.SetParent(m_View.transform, false);
                m_View.Body.texture = m_View.Smoke.texture = m_View.Mallet.texture = null;
            }
            animationImages.Dispose();
        }
        protected override void OnCrownDestroy()
        {
            animationImages.Dispose();
            // The board can destroy the drawing before its Controller. Any still-live
            // detached root remains ours, but must not be reparented during teardown.
            if (DrawRoot == null || DrawRoot.IsChildOf(transform)) return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(DrawRoot.gameObject);
            else UnityEngine.Object.DestroyImmediate(DrawRoot.gameObject);
        }
    }
}
