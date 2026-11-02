using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownEditorSpawnLabelController : CrownUiControllerBase<CrownEditorSpawnLabelView>
    {
        public void Bind(Vector2 position, int owner)
        {
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);
            root.anchoredPosition=position;root.sizeDelta=new Vector2(104,32);
            m_View.Label.text=LocApi.GetLocText("CROWN_EDITOR_Player",owner+1);
            m_View.Flag.color=CrownPlayerColors.Color(CrownPlayerColors.Presets[owner]);
        }
    }
}
