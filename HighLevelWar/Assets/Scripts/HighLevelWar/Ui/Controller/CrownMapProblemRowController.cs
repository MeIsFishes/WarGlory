using System;
using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownMapProblemRowController : CrownUiControllerBase<CrownMapProblemRowView>
    {
        private CrownMapProblem m_Problem;
        private Action<CrownMapProblem> m_Locate;
        protected override void OnCrownInit() => m_View.Button.onClick.AddListener(() => m_Locate?.Invoke(m_Problem));
        public float Bind(CrownMapProblem problem, CrownMapDefinition map, float width, float top, Action<CrownMapProblem> locate)
        {
            m_Problem = problem; m_Locate = locate;
            var cell = problem.Cell;
            string message = problem.Message;
            if (cell.HasValue)
            {
                var display = CrownMapEditingRules.DisplayCell(map, cell.Value);
                message = BbxCommon.LocApi.GetLocText("CROWN_EDITOR_ValidationLocated", display.X, display.Y, message);
            }
            m_View.Message.text = message;
            m_View.Message.enableAutoSizing = false; m_View.Message.fontSize = 18;
            float height = Mathf.Max(40, m_View.Message.GetPreferredValues(message, width - 24, 0).y + 16);
            var root = (RectTransform)transform; root.anchorMin = root.anchorMax = new Vector2(.5f, 1); root.pivot = new Vector2(.5f, 1);
            root.sizeDelta = new Vector2(width, height); root.anchoredPosition = new Vector2(0, -top);
            ((RectTransform)m_View.transform).anchoredPosition = Vector2.zero;
            m_View.Button.interactable = cell.HasValue || !string.IsNullOrEmpty(problem.BuildingId);
            return height;
        }
        protected override void OnUiClose() { m_Problem = null; m_Locate = null; }
    }
}
