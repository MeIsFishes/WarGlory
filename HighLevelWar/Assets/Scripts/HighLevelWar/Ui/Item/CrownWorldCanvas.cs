using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    /// <summary>World-space UI style shared by the two battlefield canvases.</summary>
    public sealed class CrownWorldCanvas : BbxUiItem
    {
        public Material DefaultMaterial;
        public static Material DefaultFor(Graphic graphic)
        {
            var world=graphic.GetComponentInParent<CrownWorldCanvas>();
            return world!=null?world.DefaultMaterial:null;
        }
    }
}
