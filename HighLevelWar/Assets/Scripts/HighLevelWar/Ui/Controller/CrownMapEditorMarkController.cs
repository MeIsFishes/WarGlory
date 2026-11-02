using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownMapEditorMarkController : CrownUiControllerBase<CrownMapEditorMarkView>
    {
        public void Bind(Vector2 position, Vector2 size, Color color, bool outlined)
        {
            var root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = position; root.sizeDelta = size;
            var view = (RectTransform)m_View.transform;
            view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = view.offsetMax = Vector2.zero;
            m_View.Fill.color = outlined ? new Color(color.r, color.g, color.b, .10f) : color;
            foreach (var border in m_View.Borders) { border.gameObject.SetActive(outlined); border.color = color; }
        }
    }
}
