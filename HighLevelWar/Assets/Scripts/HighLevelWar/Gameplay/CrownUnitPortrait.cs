using BbxCommon;

namespace HighLevelWar
{
    public static class CrownUnitPortrait
    {
        public static string AvatarKey(string unitId)=>DataApi.GetData<CrownUnitCsvData>(unitId)?.AvatarKey;
        public static string BackdropKey(CrownBattleState state,int owner)
            =>state!=null && owner>=0 && owner<state.Armies.Length?
                CrownFactionCsvData.Get(state.Armies[owner].Info.Faction).UnitBackdropKey:"Crown_UI_UnitPortraitBackdrop";
        public static string Key(ICrownUnitStats unit)
        {
            var layout=DataApi.GetData<CrownPresentationData>()?.Find(unit.VisualId);
            return string.IsNullOrEmpty(layout?.PreviewSpriteKey)?unit.PortraitKey:layout.PreviewSpriteKey;
        }
    }
}
