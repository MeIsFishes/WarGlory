using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    // The preloaded tooltip item renders one section and its optional leading dividers.
    public sealed class CrownAttackTooltipColumnController : CrownUiControllerBase<CrownAttackTooltipColumnView>
    {
        private float labelWidth, valueWidth;

        public float Bind(string body, string value, float width, float columnGap, CrownAttackRollMode roll, TMP_SpriteAsset icons = null)
        {
            m_View.GaugeTrack.gameObject.SetActive(false);
            m_View.Body.spriteAsset = icons;
            m_View.Value.spriteAsset = icons;
            m_View.Body.color = CrownUiColors.Ink;
            m_View.Body.alignment = TextAlignmentOptions.TopLeft;
            m_View.Body.text = body;
            m_View.Value.text = value ?? string.Empty;
            m_View.Value.gameObject.SetActive(value != null);
            bool showArrow = roll != CrownAttackRollMode.Normal;
            var arrow = m_View.RollArrow;
            arrow.gameObject.SetActive(showArrow);
            float labelInset = 0;
            if (showArrow)
            {
                bool advantage = roll == CrownAttackRollMode.Advantage;
                arrow.color = advantage ? new Color(.34f, .48f, .20f) : new Color(.63f, .30f, .21f);
                arrow.rectTransform.localScale = new Vector3(1, advantage ? 1 : -1, 1);
                m_View.Body.color = arrow.color;
                labelInset = arrow.rectTransform.rect.width + 6;
            }
            m_View.Body.rectTransform.anchoredPosition = new Vector2(labelInset, 0);
            labelWidth = width;
            valueWidth = 0;
            float valueHeight = 0;
            if (value != null)
            {
                float available = width - Mathf.Min(columnGap, width * .25f);
                float preferred = m_View.Value.GetPreferredValues(value).x + 2;
                valueWidth = Mathf.Clamp(preferred, available * .32f, available * .64f);
                labelWidth = available - valueWidth;
                valueHeight = m_View.Value.GetPreferredValues(value, valueWidth, 0).y;
                m_View.Body.alignment = TextAlignmentOptions.MidlineLeft;
            }
            labelWidth = Mathf.Max(1, labelWidth - labelInset);
            float labelHeight = string.IsNullOrEmpty(body) ? 0 : m_View.Body.GetPreferredValues(body, labelWidth, 0).y;
            if (showArrow) labelHeight = Mathf.Max(labelHeight, arrow.rectTransform.rect.height + 4);
            return Mathf.Ceil(Mathf.Max(labelHeight, valueHeight));
        }

        public float BindTitle(string title, float width, TMP_SpriteAsset icons = null)
        {
            m_View.GaugeTrack.gameObject.SetActive(false);
            m_View.Body.spriteAsset = icons;
            labelWidth = width;
            valueWidth = 0;
            m_View.Value.gameObject.SetActive(false);
            m_View.RollArrow.gameObject.SetActive(false);
            m_View.Body.rectTransform.anchoredPosition = Vector2.zero;
            m_View.Body.color = CrownUiColors.Text;
            m_View.Body.alignment = TextAlignmentOptions.MidlineLeft;
            m_View.Body.text = "<b><size=+2>" + title + "</size></b>";
            return string.IsNullOrEmpty(title) ? 0 : m_View.Body.GetPreferredValues(m_View.Body.text, width, 0).y;
        }

        internal float BindGauge(float ratio, float width)
        {
            labelWidth = width;
            valueWidth = 0;
            m_View.Body.text = string.Empty;
            m_View.Value.gameObject.SetActive(false);
            m_View.RollArrow.gameObject.SetActive(false);
            m_View.GaugeTrack.gameObject.SetActive(true);
            var fill = m_View.GaugeFill;
            fill.gameObject.SetActive(ratio > 0);
            fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
            fill.offsetMax = new Vector2(Mathf.Lerp(1, -1, ratio), -1);
            return m_View.GaugeTrack.rect.height;
        }

        public void Layout(float x, float top, float width, float height, float pageDividerHeight, bool sectionDivider, float pageDividerInset = 0)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
            m_View.Body.rectTransform.sizeDelta = new Vector2(labelWidth, height);
            m_View.Value.rectTransform.sizeDelta = new Vector2(valueWidth, height);
            var divider = m_View.PageDivider.rectTransform;
            divider.gameObject.SetActive(pageDividerHeight > 0);
            divider.anchoredPosition = new Vector2(divider.anchoredPosition.x, -pageDividerInset);
            divider.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pageDividerHeight);
            m_View.SectionDivider.gameObject.SetActive(sectionDivider);
            m_View.SectionDivider.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        protected override void OnUiClose()
        {
            m_View.GaugeTrack.gameObject.SetActive(false);
            m_View.Body.spriteAsset = null;
            m_View.Value.spriteAsset = null;
            m_View.Body.text = string.Empty;
            m_View.Value.text = string.Empty;
        }
    }
}
