using BbxCommon;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownUnitPortrait
    {
        // Each detail panel holds only the displayed idle sprite, never the whole clip.
        public sealed class Detail
        {
            private readonly FrameAnimationViewResources frames=new();
            private string visualId;
            private int playerColor,revision;

            public void Bind(Image image,string visual,int color)
            {
                playerColor=color;
                if(visualId==visual)
                {
                    if(image.sprite!=null)CrownPlayerColors.Apply(image,color);
                    return;
                }
                Clear(image);
                string key=CrownAnimationRules.Select("Idle",visual).Frames[0].SpriteKey;
                visualId=visual;
                Load(image,key,revision).Forget();
            }

            private async UniTask Load(Image image,string key,int request)
            {
                using var frame=await ResourceApi.AcquireAnimationSpriteAsync(key);
                if(request!=revision || image==null)return;
                frames.Bind(image,frame.Sprite);
                CrownPlayerColors.Apply(image,playerColor);
                image.enabled=true;
            }

            public void Clear(Image image)
            {
                revision++;
                visualId=null;
                image.enabled=false;
                frames.Dispose();
            }
        }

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
