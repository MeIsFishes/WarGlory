using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownUnitBonusUiText
    {
        public static void Position(UiControllerBase controller,UiViewBase view,Vector2 position)
        {
            var content=(RectTransform)controller.transform.parent;
            view.transform.position=content.TransformPoint(new Vector3(position.x,content.rect.yMax+position.y,0));
            view.transform.localScale=Vector3.one;
        }
    }
}
