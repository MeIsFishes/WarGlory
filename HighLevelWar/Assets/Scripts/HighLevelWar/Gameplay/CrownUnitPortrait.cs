using BbxCommon;

namespace HighLevelWar
{
    public static class CrownUnitPortrait
    {
        public static string AvatarKey(string unitId)=>DataApi.GetData<CrownUnitCsvData>(unitId)?.AvatarKey;
        public static void BindAvatar(UnityEngine.UI.Image image, string unitId, int playerColor)
        {
            var unit = DataApi.GetData<CrownUnitCsvData>(unitId);
            image.sprite = unit == null ? null : ResourceApi.LoadSprite(unit.AvatarKey);
            var front = EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            image.material = image.sprite != null && unit.AvatarDyeTile >= 0 && playerColor != 0 && front != null
                ? front.DyeMaterial(image.sprite.name, playerColor, avatarDyeTile: unit.AvatarDyeTile)
                : null;
        }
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
