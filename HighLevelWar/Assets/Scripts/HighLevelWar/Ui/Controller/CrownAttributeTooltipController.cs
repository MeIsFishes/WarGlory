using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownAttributeTooltipController : CrownUiControllerBase<CrownAttributeTooltipView>
    {
        public const string PageBreak = "<page>";
        public const string SectionBreak = "<hr>";
        public const string PageTitleStart = "<title>";
        public const string PageTitleEnd = "</title>";
        private static readonly string[] PageSeparators = { PageBreak };
        private static readonly string[] SectionSeparators = { SectionBreak };
        private static readonly Regex BodyRows = new("<row(?: (advantage|disadvantage))?>(.*?)(?:<value>(.*?))?</row>", RegexOptions.Singleline);

        private const float PageWidth = 400;
        public const float PageGap = 32;
        public const float SectionGap = 24;
        private const float BodyInset = 40;
        private const float PaperInset = 16;
        private const float PaperTitleOverlap = 8;
        private const float TitleTopInset = 24;
        private const float TitlePadding = 8;
        private const float PageTitleDividerInset = 2;

        private bool closeOnExit;
        private RectTransform source;
        private Func<string> readBody;
        private string displayedBody;
        private Vector2 layoutSize;
        private Vector2? layoutAnchor;
        private ListenableItemListener changed;
        private float outsideTime, rowSpacing, columnGap;

        protected override void InitListeners() =>
            changed = ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show, _ => Refresh());

        public void Open(RectTransform anchor, string title, Func<string> body, Sprite icon = null,
            float rowSpacing = 8, float columnGap = 20, bool closeOnPointerExit = true)
        {
            closeOnExit = closeOnPointerExit;
            source = anchor;
            readBody = body;
            displayedBody = null;
            outsideTime = 0;
            this.rowSpacing = Mathf.Max(0, rowSpacing);
            this.columnGap = Mathf.Max(0, columnGap);
            m_View.Header.gameObject.SetActive(icon != null || !string.IsNullOrEmpty(title));
            m_View.Title.text = title ?? string.Empty;
            m_View.Icon.sprite = icon;
            m_View.Icon.gameObject.SetActive(icon != null);
            var titleRect = m_View.Title.rectTransform;
            titleRect.offsetMin = new Vector2(icon == null ? 0 : 66, titleRect.offsetMin.y);
            transform.SetAsLastSibling();
            Show();
            Refresh();
            m_View.Scroll.StopMovement();
            m_View.Scroll.normalizedPosition = new Vector2(0, 1);
            SyncPageTitlePosition(Vector2.zero);
        }

        public void CloseFor(RectTransform anchor)
        {
            if (source == anchor) Hide();
        }

        public void CloseForPanel(Transform panel)
        {
            if (source != null && source.IsChildOf(panel)) Hide();
        }

        internal RectTransform VisiblePanelFor(RectTransform owner) =>
            IsShown() && owner != null && source != null && source.gameObject.activeInHierarchy && source.IsChildOf(owner)
                ? m_View.Panel : null;

        public bool ContainsPointerFor(RectTransform owner) =>
            VisiblePanelFor(owner) is RectTransform panel && ContainsPointer(panel);

        protected override void OnCrownShow()
        {
            changed.RebindTarget(EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.Changed);
            m_View.Scroll.onValueChanged.AddListener(SyncPageTitlePosition);
        }

        protected override void OnTypographyChanged()
        {
            displayedBody = null;
            Refresh();
        }

        private void Refresh()
        {
            if (source == null) return;
            string body = readBody == null ? string.Empty : readBody();
            if (body == null)
            {
                Hide();
                return;
            }

            var area = (RectTransform)m_View.Panel.parent;
            var anchor = UiApi.GetUiController<CrownBoardController>()?.BattleTooltipAnchor(source, area);
            if (body == displayedBody && layoutSize == area.rect.size && layoutAnchor == anchor) return;
            displayedBody = body;
            layoutSize = area.rect.size;
            layoutAnchor = anchor;

            var pages = body.Split(PageSeparators, StringSplitOptions.None);
            var titles = new string[pages.Length];
            bool hasPageTitles = false;
            var sections = new List<(string Label, string Value, CrownAttackRollMode Roll, bool Divider)>[pages.Length];
            int count = 0;
            for (int page = 0; page < pages.Length; page++)
            {
                string pageBody = pages[page].TrimStart('\r', '\n');
                if (pageBody.StartsWith(PageTitleStart, StringComparison.Ordinal))
                {
                    int end = pageBody.IndexOf(PageTitleEnd, PageTitleStart.Length, StringComparison.Ordinal);
                    if (end >= 0)
                    {
                        titles[page] = pageBody.Substring(PageTitleStart.Length, end - PageTitleStart.Length);
                        pageBody = pageBody.Substring(end + PageTitleEnd.Length);
                        hasPageTitles |= titles[page].Length > 0;
                    }
                }
                sections[page] = ParseSections(pageBody);
                count += sections[page].Count;
            }

            float availableWidth = anchor.HasValue ? area.rect.xMax - anchor.Value.x - CrownBoardController.BattleMessageDropdownGap : layoutSize.x - 48;
            float maxWidth = Mathf.Max(BodyInset * 2 + 1, availableWidth);
            float pageWidth = Mathf.Min(PageWidth, maxWidth - BodyInset * 2);
            float contentWidth = pages.Length * pageWidth + (pages.Length - 1) * PageGap;
            m_View.Sections.ModifyCount<CrownAttackTooltipColumnController>(count);
            var heights = new float[count];
            float contentHeight = 0;
            int item = 0;
            foreach (var page in sections)
            {
                float pageHeight = 0;
                for (int i = 0; i < page.Count; i++)
                {
                    var section = page[i];
                    if (i > 0) pageHeight += section.Divider ? SectionGap : rowSpacing;
                    var controller = m_View.Sections.GetItem<CrownAttackTooltipColumnController>(item);
                    float height = controller.Bind(section.Label, section.Value, pageWidth, columnGap, section.Roll);
                    heights[item++] = height;
                    pageHeight += height;
                }
                contentHeight = Mathf.Max(contentHeight, pageHeight);
            }

            contentHeight = Mathf.Max(24, contentHeight);
            item = 0;
            for (int page = 0; page < sections.Length; page++)
            {
                float top = 0;
                float x = page * (pageWidth + PageGap);
                for (int section = 0; section < sections[page].Count; section++)
                {
                    bool divider = sections[page][section].Divider;
                    if (section > 0) top += divider ? SectionGap : rowSpacing;
                    var controller = m_View.Sections.GetItem<CrownAttackTooltipColumnController>(item);
                    controller.Layout(x, top, pageWidth, heights[item], page > 0 && section == 0 ? contentHeight : 0, divider);
                    top += heights[item++];
                }
            }

            float panelWidth = Mathf.Min(contentWidth + BodyInset * 2, maxWidth);
            float headerHeight = 0;
            if (m_View.Header.gameObject.activeSelf)
            {
                var title = m_View.Title;
                float textWidth = Mathf.Max(1, panelWidth - BodyInset * 2 - title.rectTransform.offsetMin.x);
                float textHeight = title.GetPreferredValues(title.text, textWidth, 0).y;
                float iconHeight = 0;
                if (m_View.Icon.sprite != null)
                {
                    var iconRect = m_View.Icon.rectTransform.rect;
                    var spriteRect = m_View.Icon.sprite.rect;
                    iconHeight = Mathf.Min(iconRect.height, iconRect.width * spriteRect.height / spriteRect.width);
                }
                headerHeight = Mathf.Ceil(Mathf.Max(textHeight, iconHeight)) + TitlePadding;
                SetTitleBand(m_View.Header, TitleTopInset, headerHeight);
            }
            m_View.PageTitleViewport.gameObject.SetActive(hasPageTitles);
            m_View.PageTitles.ModifyCount<CrownAttackTooltipColumnController>(hasPageTitles ? pages.Length : 0);
            if (hasPageTitles)
            {
                var titleViewport = m_View.PageTitleViewport;
                float textHeight = 0;
                for (int page = 0; page < titles.Length; page++)
                    textHeight = Mathf.Max(textHeight, m_View.PageTitles.GetItem<CrownAttackTooltipColumnController>(page)
                        .BindTitle(titles[page], pageWidth));
                float titleHeight = Mathf.Ceil(textHeight) + TitlePadding;
                SetTitleBand(titleViewport, TitleTopInset + headerHeight, titleHeight);
                ((RectTransform)m_View.PageTitles.transform).sizeDelta = new Vector2(contentWidth, titleHeight);
                for (int page = 0; page < titles.Length; page++)
                {
                    var controller = m_View.PageTitles.GetItem<CrownAttackTooltipColumnController>(page);
                    float dividerHeight = page > 0 ? titleHeight - PageTitleDividerInset * 2 : 0;
                    controller.Layout(page * (pageWidth + PageGap), 0, pageWidth, titleHeight, dividerHeight,
                        sectionDivider: false, pageDividerInset: PageTitleDividerInset);
                }
                headerHeight += titleHeight;
            }
            if (headerHeight > 0) headerHeight += TitleTopInset - PaperInset;
            float padding = BodyInset * 2 + headerHeight;
            float availableHeight = anchor.HasValue ? anchor.Value.y - area.rect.yMin - CrownBoardController.BattleMessageBottomSpace : layoutSize.y - 48;
            float panelHeight = Mathf.Min(contentHeight + padding, Mathf.Max(padding + 1, availableHeight));
            var scroll = m_View.Scroll;
            scroll.viewport.anchoredPosition = new Vector2(0, -headerHeight * .5f);
            scroll.viewport.sizeDelta = new Vector2(panelWidth - BodyInset * 2, -padding);
            float paperTop = headerHeight > 0 ? PaperInset + headerHeight - PaperTitleOverlap : PaperInset;
            m_View.Paper.offsetMax = new Vector2(-PaperInset, -paperTop);
            m_View.Panel.sizeDelta = new Vector2(panelWidth, panelHeight);
            scroll.content.sizeDelta = new Vector2(contentWidth, contentHeight);
            ((RectTransform)m_View.Sections.transform).sizeDelta = scroll.content.sizeDelta;
            scroll.horizontal = contentWidth > scroll.viewport.rect.width + .5f;
            scroll.vertical = contentHeight > scroll.viewport.rect.height + .5f;
            scroll.horizontalScrollbar.gameObject.SetActive(scroll.horizontal);
            scroll.verticalScrollbar.gameObject.SetActive(scroll.vertical);
            if (!scroll.horizontal) scroll.horizontalNormalizedPosition = 0;
            if (!scroll.vertical) scroll.verticalNormalizedPosition = 1;
            SyncPageTitlePosition(Vector2.zero);
            Position();
        }

        private static void SetTitleBand(RectTransform rect, float top, float height)
        {
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.anchoredPosition = new Vector2(0, -top - height * .5f);
        }

        private static List<(string Label, string Value, CrownAttackRollMode Roll, bool Divider)> ParseSections(string body)
        {
            var blocks = new List<(string Label, string Value, CrownAttackRollMode Roll, bool Divider)>();
            foreach (string section in body.Split(SectionSeparators, StringSplitOptions.None))
            {
                bool divider = blocks.Count > 0;
                int start = 0;
                foreach (Match row in BodyRows.Matches(section))
                {
                    string prefix = section.Substring(start, row.Index - start).Trim('\r', '\n');
                    if (!string.IsNullOrWhiteSpace(prefix))
                    {
                        blocks.Add((prefix, null, CrownAttackRollMode.Normal, divider));
                        divider = false;
                    }
                    var roll = row.Groups[1].Value switch
                    {
                        "advantage" => CrownAttackRollMode.Advantage,
                        "disadvantage" => CrownAttackRollMode.Disadvantage,
                        _ => CrownAttackRollMode.Normal
                    };
                    blocks.Add((row.Groups[2].Value, row.Groups[3].Success ? row.Groups[3].Value : null, roll, divider));
                    divider = false;
                    start = row.Index + row.Length;
                }
                string tail = section.Substring(start).Trim('\r', '\n');
                if (!string.IsNullOrWhiteSpace(tail) || start == 0)
                    blocks.Add((tail, null, CrownAttackRollMode.Normal, divider));
            }
            return blocks;
        }

        private void SyncPageTitlePosition(Vector2 _)
        {
            if (!m_View.PageTitleViewport.gameObject.activeSelf) return;
            var scroll = m_View.Scroll;
            var content = scroll.content;
            var left = scroll.viewport.InverseTransformPoint(content.TransformPoint(new Vector3(content.rect.xMin, 0)));
            ((RectTransform)m_View.PageTitles.transform).anchoredPosition =
                new Vector2(left.x - scroll.viewport.rect.xMin, 0);
        }

        private void Position()
        {
            var panel = m_View.Panel;
            var parent = (RectTransform)panel.parent;
            float halfWidth = panel.rect.width * .5f;
            float halfHeight = panel.rect.height * .5f;
            if (layoutAnchor.HasValue)
            {
                var inset = UiApi.GetUiController<CrownBoardController>().PanelTopLeftInset(panel);
                panel.anchoredPosition = layoutAnchor.Value + new Vector2(halfWidth, -halfHeight) - inset;
                return;
            }
            float y = source.rect.center.y;
            var right = parent.InverseTransformPoint(source.TransformPoint(new Vector3(source.rect.xMax, y)));
            var left = parent.InverseTransformPoint(source.TransformPoint(new Vector3(source.rect.xMin, y)));
            const float margin = 12;
            float x = right.x + halfWidth + margin;
            if (x + halfWidth > parent.rect.xMax - margin) x = left.x - halfWidth - margin;
            panel.anchoredPosition = new Vector2(
                Mathf.Clamp(x, parent.rect.xMin + halfWidth + margin, parent.rect.xMax - halfWidth - margin),
                Mathf.Clamp(right.y, parent.rect.yMin + halfHeight + margin, parent.rect.yMax - halfHeight - margin));
        }

        protected override void OnCrownUpdate(float deltaTime)
        {
            if (source == null || !source.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }

            bool inside = ContainsPointer(source) || ContainsPointer(m_View.Panel);
            outsideTime = inside ? 0 : outsideTime + deltaTime;
            if (closeOnExit && outsideTime > .25f)
            {
                Hide();
                return;
            }

            var area = (RectTransform)m_View.Panel.parent;
            if (layoutSize != area.rect.size ||
                layoutAnchor != UiApi.GetUiController<CrownBoardController>()?.BattleTooltipAnchor(source, area)) Refresh();
            else Position();
        }

        private bool ContainsPointer(RectTransform rect)
        {
            var canvas = transform.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, camera);
        }

        protected override void OnUiHide()
        {
            m_View.Scroll.onValueChanged.RemoveListener(SyncPageTitlePosition);
            ClearContent();
        }
        protected override void OnUiClose() => ClearContent();

        private void ClearContent()
        {
            source = null;
            readBody = null;
            displayedBody = null;
            outsideTime = 0;
            m_View.Icon.sprite = null;
            m_View.Sections.ClearItems();
            m_View.PageTitles.ClearItems();
        }
    }

    internal static class CrownAttackTooltipContent
    {
        private const int AttributeFontSize = 18;

        public static string Format(ICrownUnitStats stats, string note = null)
        {
            if (stats == null) return null;
            if (stats.AttackIds.Length == 0) return LocApi.GetLocText("CROWN_ATTACK_TOOLTIP_NONE");

            var body = new StringBuilder();
            note = note?.Trim();
            foreach (string id in stats.AttackIds)
            {
                if (body.Length > 0) body.Append(CrownAttributeTooltipController.PageBreak);
                var attack = CrownAttributeRules.DescribeAttack(stats, id, FormatRow, FormatRoll, FormatDetails);
                body.Append(CrownAttributeTooltipController.PageTitleStart).Append(attack.Name)
                    .Append(CrownAttributeTooltipController.PageTitleEnd).Append(attack.Basic);
                if (!string.IsNullOrEmpty(attack.Sources))
                    body.Append("\n\n<size=16><color=#4F3D26>").Append(attack.Sources
                        .Replace("<color=#80C884>", "<color=#567B34>")
                        .Replace("<color=#E8877E>", "<color=#984D35>")
                        .Replace("<color=#FFFFFF>", "<color=#68563E>"))
                        .Append("</color></size>");
                if (!string.IsNullOrEmpty(note) && !new CrownAttackProfile(stats, id).Definition.IsHealing)
                    body.Append(string.IsNullOrEmpty(attack.Sources) ? "\n\n" : "\n")
                        .Append("<size=16><color=#4F3D26>").Append(note).Append("</color></size>");
                if (!string.IsNullOrEmpty(attack.Rolls))
                    body.Append(CrownAttributeTooltipController.SectionBreak).Append(attack.Rolls);
            }
            return body.ToString();
        }

        private static string FormatRow(string label, string value, bool mainAmount)
        {
            int labelSize = mainAmount ? 24 : AttributeFontSize;
            int valueSize = mainAmount ? 26 : AttributeFontSize;
            return $"<row><color=#4F3D26><size={labelSize}>{label}</size></color><value>" +
                $"<color=#4F3D26><size={valueSize}>{value}</size></color></row>";
        }

        private static string FormatDetails(string details) =>
            "<size=16><color=#4F3D26><indent=12>" + details + "</indent></color></size>";

        private static string FormatRoll(bool advantage, string condition, string source, int layers)
        {
            string line = condition.TrimStart('+', '-', '＋', '−', ' ');
            string layerCount = layers > 1 ? LocApi.GetLocText("CROWN_ATTACK_ROLL_LAYERS", layers) : string.Empty;
            if (string.IsNullOrWhiteSpace(source))
                line += layerCount;
            else
                line += "\n<indent=12>- " + LocApi.GetLocText("CROWN_ATTACK_ROLL_TOOLTIP_SOURCE", source + layerCount) + "</indent>";
            return $"<row {(advantage ? "advantage" : "disadvantage")}><size={AttributeFontSize}>{line}</size></row>";
        }
    }
}
