using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public enum CrownTooltipFrame { Standard, Dropdown }

    public sealed class CrownAttributeTooltipController : CrownUiControllerBase<CrownAttributeTooltipView>
    {
        public const string PageBreak = "<page>";
        public const string SectionBreak = "<hr>";
        public const string PageTitleStart = "<title>";
        public const string PageTitleEnd = "</title>";
        private static readonly string[] PageSeparators = { PageBreak };
        private static readonly string[] SectionSeparators = { SectionBreak };
        private static readonly Regex BodyRows = new("<row(?: (advantage|disadvantage|spaced))?>(.*?)(?:<value>(.*?))?</row>|<gauge=([0-9]+)/([0-9]+)>", RegexOptions.Singleline);
        private readonly struct Section
        {
            public readonly string Label, Value;
            public readonly CrownAttackRollMode Roll;
            public readonly bool Divider;
            public readonly float? Gauge;
            public readonly float GapBefore;

            public Section(string label, string value, CrownAttackRollMode roll, bool divider, float? gauge = null,
                float gapBefore = 0)
            {
                Label = label;
                Value = value;
                Roll = roll;
                Divider = divider;
                Gauge = gauge;
                GapBefore = gapBefore;
            }
        }

        private const float PageWidth = 400;
        internal const float MapWidth = 456;
        private const float MapBottomPadding = 8;
        private const float MapOwnerWidth = 100;
        public const float PageGap = 32;
        public const float SectionGap = 24;
        private const float BodyInset = 40;
        private const float PaperTitleOverlap = 8;
        private const float TitlePadding = 8;
        private const float PageTitleDividerInset = 2;

        private const float MapCardGap = 4;
        private CrownTooltipFrame frame;
        private bool closeOnExit, mapAltHeld, previewFade;
        private CrownDetailFade fade;
        private RectTransform source, besidePanel;
        private Func<string> readBody;
        private readonly CrownSkillDiagram diagram = new();
        private CrownSkillCsvData rangeSkill;
        private CrownUnitStats rangeStats;
        private CrownUnitState rangeCaster;
        private Action<List<CrownMapHoverCard>, bool> readMapCards;
        private readonly List<CrownMapHoverCard> mapCards = new();
        private string displayedBody;
        private Vector2 layoutSize;
        private Vector2? layoutAnchor;
        private ListenableItemListener changed;
        private float outsideTime, rowSpacing, columnGap;

        protected override void InitListeners() =>
            changed = ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show, _ =>
            {
                if (rangeCaster != null) displayedBody = null;
                Refresh();
            });

        public void OpenMapPreview(RectTransform anchor, Action<List<CrownMapHoverCard>, bool> readCards,
            CrownTooltipFrame frame = CrownTooltipFrame.Standard)
        {
            previewFade=false;
            m_View.InputGroup.alpha=1;
            bool opening = !IsShown() || source != anchor || readMapCards == null;
            this.frame = frame;
            source = anchor;
            besidePanel = null;
            readMapCards = readCards;
            ClearRange();
            readBody = null;
            displayedBody = null;
            mapAltHeld = MapAltHeld();
            if (opening)
            {
                closeOnExit = false;
                m_View.Sections.ClearItems();
                m_View.PageTitles.ClearItems();
                m_View.Panel.gameObject.SetActive(false);
                m_View.MapCards.gameObject.SetActive(true);
                transform.SetAsLastSibling();
                Show();
            }
            Refresh();
        }

        public void Open(RectTransform anchor, string title, Func<string> body, Sprite icon = null,
            float rowSpacing = 8, float columnGap = 20, bool closeOnPointerExit = true,
            CrownTooltipFrame frame = CrownTooltipFrame.Standard, RectTransform beside = null,
            CrownSkillCsvData skill = null, CrownUnitStats stats = null, CrownUnitState caster = null, bool preview = false)
        {
            previewFade=preview;
            if(preview)fade.Begin(m_View.InputGroup);else m_View.InputGroup.alpha=1;
            ClearRange();
            if (skill != null && !skill.IsPassive)
            {
                rangeSkill = skill;
                rangeStats = stats;
                rangeCaster = caster;
            }
            besidePanel = beside;
            this.frame = frame;
            readMapCards = null;
            mapCards.Clear();
            m_View.MapCards.ClearItems();
            m_View.MapCards.gameObject.SetActive(false);
            m_View.Panel.gameObject.SetActive(true);
            m_View.InputGroup.blocksRaycasts = true;
            closeOnExit = closeOnPointerExit;
            source = anchor;
            readBody = body;
            displayedBody = null;
            outsideTime = 0;
            this.rowSpacing = Mathf.Max(0, rowSpacing);
            this.columnGap = Mathf.Max(0, columnGap);
            SetHeader(m_View, title, null, icon);
            transform.SetAsLastSibling();
            Show();
            Refresh();
            m_View.Scroll.StopMovement();
            m_View.Scroll.normalizedPosition = new Vector2(0, 1);
            SyncPageTitlePosition(Vector2.zero);
        }

        internal static void SetHeader(CrownAttributeTooltipView view, string title, string owner, Sprite icon)
        {
            view.Header.gameObject.SetActive(icon != null || !string.IsNullOrEmpty(title));
            view.Title.text = title ?? string.Empty;
            view.Icon.sprite = icon;
            view.Icon.gameObject.SetActive(icon != null);
            view.MapOwner.text = owner ?? string.Empty;
            view.MapOwner.gameObject.SetActive(!string.IsNullOrEmpty(owner));
            var titleRect = view.Title.rectTransform;
            titleRect.offsetMin = new Vector2(icon == null ? 0 : 66, titleRect.offsetMin.y);
            titleRect.offsetMax = new Vector2(string.IsNullOrEmpty(owner) ? 0 : -MapOwnerWidth, titleRect.offsetMax.y);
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
            IsShown() && readMapCards == null && owner != null && source != null &&
                source.gameObject.activeInHierarchy && source.IsChildOf(owner)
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
            if (readMapCards != null)
            {
                mapCards.Clear();
                readMapCards(mapCards, mapAltHeld);
                if (mapCards.Count == 0) Hide();
                else LayoutMapCards();
                return;
            }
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

            float availableWidth = anchor.HasValue
                ? area.rect.xMax - anchor.Value.x - CrownBoardController.BattleMessageDropdownGap : layoutSize.x - 48;
            float availableHeight = anchor.HasValue
                ? anchor.Value.y - area.rect.yMin - CrownBoardController.BattleMessageBottomSpace : layoutSize.y - 48;
            if (rangeSkill != null)
                diagram.Bind(m_View.SkillRange, rangeSkill, rangeCaster == null ? rangeStats : CrownBoardRules.UnitData(rangeCaster), rangeCaster);
            LayoutPanel(m_View, body, availableWidth, availableHeight, rowSpacing, columnGap, false, frame);
            SyncPageTitlePosition(Vector2.zero);
            Position();
        }

        internal static void LayoutPanel(CrownAttributeTooltipView view, string body, float availableWidth,
            float availableHeight, float rowSpacing, float columnGap, bool mapPreview, CrownTooltipFrame frame)
        {
            bool thin = frame == CrownTooltipFrame.Dropdown;
            view.Panel.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier =
                thin ? CrownBoardController.DropdownFramePixelsPerUnitMultiplier : 4;
            float paperInset = thin ? 6 : 16;
            float titleTopInset = thin ? 12 : 24;
            var pages = body.Split(PageSeparators, StringSplitOptions.None);
            var titles = new string[pages.Length];
            bool hasPageTitles = false;
            var sections = new List<Section>[pages.Length];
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

            float maxWidth = Mathf.Max(BodyInset * 2 + 1, availableWidth);
            float pageWidth = Mathf.Min(mapPreview ? MapWidth - BodyInset * 2 : PageWidth, maxWidth - BodyInset * 2);
            float contentWidth = pages.Length * pageWidth + (pages.Length - 1) * PageGap;
            float diagramHeight = mapPreview ? 0 : CrownSkillDiagram.Place(view.SkillRange, pageWidth * .5f, 0, pageWidth, 32);
            if (diagramHeight > 0) diagramHeight += 12;
            view.Sections.ModifyCount<CrownAttackTooltipColumnController>(count);
            var heights = new float[count];
            float contentHeight = 0;
            int item = 0;
            foreach (var page in sections)
            {
                float pageHeight = 0;
                for (int i = 0; i < page.Count; i++)
                {
                    var section = page[i];
                    if (i > 0) pageHeight += section.Divider ? SectionGap : section.GapBefore + rowSpacing;
                    var controller = view.Sections.GetItem<CrownAttackTooltipColumnController>(item);
                    float height = section.Gauge is float ratio ? controller.BindGauge(ratio, pageWidth) :
                        controller.Bind(section.Label, section.Value, pageWidth, columnGap, section.Roll, mapPreview ? view.MapIcons : null);
                    heights[item++] = height;
                    pageHeight += height;
                }
                contentHeight = Mathf.Max(contentHeight, pageHeight);
            }

            contentHeight = Mathf.Max(24, contentHeight) + diagramHeight;
            item = 0;
            for (int page = 0; page < sections.Length; page++)
            {
                float top = diagramHeight;
                float x = page * (pageWidth + PageGap);
                for (int section = 0; section < sections[page].Count; section++)
                {
                    bool divider = sections[page][section].Divider;
                    if (section > 0) top += divider ? SectionGap : sections[page][section].GapBefore + rowSpacing;
                    var controller = view.Sections.GetItem<CrownAttackTooltipColumnController>(item);
                    controller.Layout(x, top, pageWidth, heights[item], page > 0 && section == 0 ? contentHeight : 0, divider);
                    top += heights[item++];
                }
            }

            float panelWidth = Mathf.Min(contentWidth + BodyInset * 2, maxWidth);
            float headerHeight = 0;
            if (view.Header.gameObject.activeSelf)
            {
                var title = view.Title;
                float textWidth = Mathf.Max(1, panelWidth - BodyInset * 2 - title.rectTransform.offsetMin.x + title.rectTransform.offsetMax.x);
                float textHeight = title.GetPreferredValues(title.text, textWidth, 0).y;
                float iconHeight = 0;
                if (view.Icon.sprite != null)
                {
                    var iconRect = view.Icon.rectTransform.rect;
                    var spriteRect = view.Icon.sprite.rect;
                    iconHeight = Mathf.Min(iconRect.height, iconRect.width * spriteRect.height / spriteRect.width);
                }
                headerHeight = Mathf.Ceil(Mathf.Max(textHeight, iconHeight)) + TitlePadding;
                SetTitleBand(view.Header, titleTopInset, headerHeight);
            }
            view.PageTitleViewport.gameObject.SetActive(hasPageTitles);
            view.PageTitles.ModifyCount<CrownAttackTooltipColumnController>(hasPageTitles ? pages.Length : 0);
            if (hasPageTitles)
            {
                var titleViewport = view.PageTitleViewport;
                float textHeight = 0;
                for (int page = 0; page < titles.Length; page++)
                    textHeight = Mathf.Max(textHeight, view.PageTitles.GetItem<CrownAttackTooltipColumnController>(page)
                        .BindTitle(titles[page], pageWidth, view.MapIcons));
                float titleHeight = Mathf.Ceil(textHeight) + TitlePadding;
                SetTitleBand(titleViewport, titleTopInset + headerHeight, titleHeight);
                ((RectTransform)view.PageTitles.transform).sizeDelta = new Vector2(contentWidth, titleHeight);
                for (int page = 0; page < titles.Length; page++)
                {
                    var controller = view.PageTitles.GetItem<CrownAttackTooltipColumnController>(page);
                    float dividerHeight = page > 0 ? titleHeight - PageTitleDividerInset * 2 : 0;
                    controller.Layout(page * (pageWidth + PageGap), 0, pageWidth, titleHeight, dividerHeight,
                        sectionDivider: false, pageDividerInset: PageTitleDividerInset);
                }
                headerHeight += titleHeight;
            }
            if (headerHeight > 0) headerHeight += titleTopInset - paperInset;
            float extraBottom = mapPreview ? MapBottomPadding : 0;
            // Map cards fit their full content and need no room for a scrollbar.
            float verticalInset = mapPreview && thin ? 26 : BodyInset;
            float padding = verticalInset * 2 + headerHeight + extraBottom;
            float panelHeight = Mathf.Min(contentHeight + padding, Mathf.Max(padding + 1, availableHeight));
            var scroll = view.Scroll;
            scroll.viewport.anchoredPosition = new Vector2(0, (extraBottom - headerHeight) * .5f);
            scroll.viewport.sizeDelta = new Vector2(panelWidth - BodyInset * 2, -padding);
            float paperTop = headerHeight > 0 ? paperInset + headerHeight - PaperTitleOverlap : paperInset;
            view.Paper.offsetMin = new Vector2(paperInset, paperInset);
            view.Paper.offsetMax = new Vector2(-paperInset, -paperTop);
            view.Panel.sizeDelta = new Vector2(panelWidth, panelHeight);
            scroll.content.sizeDelta = new Vector2(contentWidth, contentHeight);
            ((RectTransform)view.Sections.transform).sizeDelta = scroll.content.sizeDelta;
            scroll.horizontal = contentWidth > scroll.viewport.rect.width + .5f;
            scroll.vertical = contentHeight > scroll.viewport.rect.height + .5f;
            scroll.horizontalScrollbar.gameObject.SetActive(scroll.horizontal);
            scroll.verticalScrollbar.gameObject.SetActive(scroll.vertical);
            if (!scroll.horizontal) scroll.horizontalNormalizedPosition = 0;
            if (!scroll.vertical) scroll.verticalNormalizedPosition = 1;
        }

        private static void SetTitleBand(RectTransform rect, float top, float height)
        {
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.anchoredPosition = new Vector2(0, -top - height * .5f);
        }

        private static List<Section> ParseSections(string body)
        {
            var blocks = new List<Section>();
            foreach (string section in body.Split(SectionSeparators, StringSplitOptions.None))
            {
                bool divider = blocks.Count > 0;
                int start = 0;
                foreach (Match row in BodyRows.Matches(section))
                {
                    string prefix = section.Substring(start, row.Index - start).Trim('\r', '\n');
                    if (!string.IsNullOrWhiteSpace(prefix))
                    {
                        blocks.Add(new Section(prefix, null, CrownAttackRollMode.Normal, divider));
                        divider = false;
                    }
                    var roll = row.Groups[1].Value switch
                    {
                        "advantage" => CrownAttackRollMode.Advantage,
                        "disadvantage" => CrownAttackRollMode.Disadvantage,
                        _ => CrownAttackRollMode.Normal
                    };
                    if (int.TryParse(row.Groups[4].Value, out int progress) &&
                        int.TryParse(row.Groups[5].Value, out int maximum) && maximum > 0)
                        blocks.Add(new Section(null, null, CrownAttackRollMode.Normal, divider, (float)progress / maximum));
                    else if (row.Groups[2].Success)
                        blocks.Add(new Section(row.Groups[2].Value, row.Groups[3].Success ? row.Groups[3].Value : null, roll, divider,
                            gapBefore: row.Groups[1].Value == "spaced" ? 6 : 0));
                    divider = false;
                    start = row.Index + row.Length;
                }
                string tail = section.Substring(start).Trim('\r', '\n');
                if (!string.IsNullOrWhiteSpace(tail) || start == 0)
                    blocks.Add(new Section(tail, null, CrownAttackRollMode.Normal, divider));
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
            // Keep adjacent status icons accessible. The icon remains the hover target.
            if (besidePanel != null)
            {
                var corner = parent.InverseTransformPoint(besidePanel.TransformPoint(besidePanel.rect.max));
                if (corner.x + panel.rect.width <= parent.rect.xMax - margin)
                {
                    panel.anchoredPosition = new Vector2(corner.x + halfWidth,
                        Mathf.Clamp(right.y, parent.rect.yMin + halfHeight + margin, parent.rect.yMax - halfHeight - margin));
                    return;
                }
                if (corner.y + panel.rect.height <= parent.rect.yMax - margin)
                {
                    panel.anchoredPosition = new Vector2(
                        Mathf.Clamp(right.x, parent.rect.xMin + halfWidth + margin, parent.rect.xMax - halfWidth - margin),
                        corner.y + halfHeight);
                    return;
                }
            }
            float x = right.x + halfWidth + margin;
            if (x + halfWidth > parent.rect.xMax - margin) x = left.x - halfWidth - margin;
            panel.anchoredPosition = new Vector2(
                Mathf.Clamp(x, parent.rect.xMin + halfWidth + margin, parent.rect.xMax - halfWidth - margin),
                Mathf.Clamp(right.y, parent.rect.yMin + halfHeight + margin, parent.rect.yMax - halfHeight - margin));
        }

        private static bool MapAltHeld() => Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

        private void LayoutMapCards()
        {
            var queue = (RectTransform)m_View.MapCards.transform;
            var area = (RectTransform)queue.parent;
            var board = UiApi.GetUiController<CrownBoardController>();
            Vector2 anchor = board?.BattleTooltipAnchor(source, area)
                ?? (Vector2)area.InverseTransformPoint(source.position);
            layoutSize = area.rect.size;
            layoutAnchor = anchor;

            float availableWidth = Mathf.Max(1, area.rect.xMax - anchor.x - CrownBoardController.BattleMessageDropdownGap);
            float width = Mathf.Clamp(availableWidth, MapWidth * .6f, MapWidth);
            m_View.MapCards.ModifyCount<CrownMapTooltipCardController>(mapCards.Count);
            Vector2 inset = Vector2.zero;
            float height = 0;
            for (int index = 0; index < mapCards.Count; index++)
            {
                var card = m_View.MapCards.GetItem<CrownMapTooltipCardController>(index);
                card.Bind(mapCards[index], width, height, frame);
                if (index == 0 && board != null) inset = board.PanelTopLeftInset(card.Panel);
                height += card.Height + MapCardGap;
            }

            height -= MapCardGap;
            float availableHeight = Mathf.Max(1, anchor.y - area.rect.yMin - CrownBoardController.BattleMessageDropdownGap);
            float scale = Mathf.Min(1, availableWidth / width, availableHeight / height);
            queue.sizeDelta = new Vector2(width, height);
            queue.localScale = new Vector3(scale, scale, 1);
            queue.anchoredPosition = anchor - area.rect.center - inset * scale;
        }

        protected override void OnCrownUpdate(float deltaTime)
        {
            if (source == null || !source.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }

            if (readMapCards != null)
            {
                bool alt = MapAltHeld();
                if (alt != mapAltHeld)
                {
                    mapAltHeld = alt;
                    Refresh();
                }
                else
                {
                    var space = (RectTransform)m_View.MapCards.transform.parent;
                    if (layoutSize != space.rect.size ||
                        layoutAnchor != (Vector2)space.InverseTransformPoint(source.position)) LayoutMapCards();
                }
                return;
            }

            if (closeOnExit)
            {
                bool inside = ContainsPointer(source) || ContainsPointer(m_View.Panel) || (previewFade && CrownDetailFade.Focused(source));
                outsideTime = inside ? 0 : outsideTime + deltaTime;
                if (previewFade ? fade.Finished(m_View.InputGroup,inside,deltaTime) : outsideTime > .25f)
                {
                    Hide();
                    return;
                }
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
            return RectTransformUtility.RectangleContainsScreenPoint(rect, UiApi.PointerScreenPosition, camera);
        }

        protected override void OnUiHide()
        {
            m_View.Scroll.onValueChanged.RemoveListener(SyncPageTitlePosition);
            ClearContent();
        }
        protected override void OnUiClose() => ClearContent();
        protected override void OnCrownDestroy() => diagram.Release();

        private void ClearRange()
        {
            rangeSkill = null;
            rangeStats = null;
            rangeCaster = null;
            m_View.SkillRange.gameObject.SetActive(false);
        }

        private void ClearContent()
        {
            ClearRange();
            source = null;
            besidePanel = null;
            readBody = null;
            readMapCards = null;
            mapCards.Clear();
            displayedBody = null;
            outsideTime = 0;
            m_View.Icon.sprite = null;
            m_View.Sections.ClearItems();
            m_View.PageTitles.ClearItems();
            m_View.MapCards.ClearItems();
            m_View.MapCards.gameObject.SetActive(false);
        }
    }

    public readonly struct CrownMapHoverCard
    {
        public readonly string Title, Owner, Body;
        public CrownMapHoverCard(string title, string body, string owner = null)
        {
            Title = title;
            Owner = owner;
            Body = body;
        }
    }

    public sealed class CrownMapTooltipCardController : CrownUiControllerBase<CrownAttributeTooltipView>
    {
        private CrownMapHoverCard content;
        private CrownTooltipFrame frame;
        private float width;

        internal RectTransform Panel => m_View.Panel;
        internal float Height => m_View.Panel.rect.height;

        internal void Bind(CrownMapHoverCard value, float cardWidth, float top, CrownTooltipFrame frame)
        {
            if (this.frame != frame || width != cardWidth || content.Title != value.Title ||
                content.Owner != value.Owner || content.Body != value.Body)
            {
                this.frame = frame;
                content = value;
                width = cardWidth;
                CrownAttributeTooltipController.SetHeader(m_View, content.Title, content.Owner, null);
                CrownAttributeTooltipController.LayoutPanel(m_View, content.Body, width, float.PositiveInfinity, 4, 20, true, frame);
            }

            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(0, -top);
            rect.sizeDelta = new Vector2(width, Height);
        }

        protected override void OnUiClose()
        {
            content = default;
            width = 0;
            m_View.Sections.ClearItems();
            m_View.PageTitles.ClearItems();
        }
    }

    public static class CrownAttackTooltipContent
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
                AppendAttack(body, stats, id, note, skill: false);
            }
            return body.ToString();
        }

        internal static string FormatSingle(ICrownUnitStats stats, string id)
        {
            var body = new StringBuilder();
            AppendAttack(body, stats, id, null, skill: false);
            return body.ToString();
        }

        internal static string SkillDetails(ICrownUnitStats stats, CrownSkillCsvData skill)
        {
            string id = skill.PayloadId;
            if (string.IsNullOrEmpty(id)) return string.Empty;
            var body = new StringBuilder(CrownAttributeTooltipController.SectionBreak);
            AppendAttack(body, stats, id, null, skill: true);
            return body.ToString();
        }

        private static void AppendAttack(StringBuilder body, ICrownUnitStats stats, string id, string note, bool skill)
        {
            var attack = CrownAttributeRules.DescribeAttack(stats, id, FormatRow, FormatRoll, FormatDetails, skill);
            if (!skill) body.Append(CrownAttributeTooltipController.PageTitleStart)
                .Append("<sprite name=\"").Append(DataApi.GetData<CrownAttackCsvData>(id).IconKey)
                .Append("\"> ").Append(attack.Name)
                .Append(CrownAttributeTooltipController.PageTitleEnd);
            body.Append(attack.Basic);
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
