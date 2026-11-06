using BbxCommon;

namespace HighLevelWar
{
    public static class CrownUnitPortrait
    {
        public static string HeadKey(ICrownUnitStats unit)=>unit.PortraitKey;
        public static string Key(ICrownUnitStats unit)
        {
            var layout=DataApi.GetData<CrownPresentationData>()?.Find(unit.VisualId);
            return string.IsNullOrEmpty(layout?.PreviewSpriteKey)?unit.PortraitKey:layout.PreviewSpriteKey;
        }
    }
}
