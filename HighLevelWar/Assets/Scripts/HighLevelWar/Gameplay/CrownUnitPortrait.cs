using System.Collections.Generic;
using BbxCommon;
using Cysharp.Threading.Tasks;
using UnityEngine;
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
                var pose=CrownAnimationRules.Select("Idle",visual).Frames[0];
                visualId=visual;
                Load(image,pose,revision).Forget();
            }

            private async UniTask Load(Image image,FrameAnimationFrame pose,int request)
            {
                using var frame=await ResourceApi.AcquireAnimationSpriteAsync(pose.SpriteKey);
                if(request!=revision || image==null)return;
                frames.Bind(image,frame.Sprite);
                Fit(image,pose);
                CrownPlayerColors.Apply(image,playerColor);
                image.enabled=true;
            }

            // Imported outlines follow the visible pixels even on non-readable, full-rect sprites.
            private static Rect VisibleBounds(Sprite sprite)
            {
                var points=SimplePool<List<Vector2>>.Alloc();
                try
                {
                    var min=sprite.rect.size;
                    var max=Vector2.zero;
                    var pivot=sprite.pivot;
                    float ppu=sprite.pixelsPerUnit;
                    int count=sprite.GetPhysicsShapeCount();
                    for(int i=0;i<count;i++)
                    {
                        sprite.GetPhysicsShape(i,points);
                        foreach(var point in points)
                        {
                            var pixel=point*ppu+pivot;
                            min=Vector2.Min(min,pixel);
                            max=Vector2.Max(max,pixel);
                        }
                    }
                    return max.x>min.x && max.y>min.y ? new Rect(min,max-min) : new Rect(Vector2.zero,sprite.rect.size);
                }
                finally { points.CollectToPool(); }
            }

            private static void Fit(Image image,FrameAnimationFrame pose)
            {
                var rect=image.rectTransform;
                var box=rect.rect.size;
                var canvas=image.sprite.rect.size;
                var visible=VisibleBounds(image.sprite);
                // Leave 4% on each edge. Wide or tall silhouettes take priority over body height.
                var limit=box*.46f;
                float scale=Mathf.Min(limit.x*2/visible.width,limit.y*2/visible.height);
                float shiftY=0;
                if(pose.Foot.w>pose.Foot.z)
                {
                    float foot=pose.Foot.y*canvas.y;
                    float baseline=-box.y*.40f;
                    if(pose.Head.z>0 && pose.Head.y>pose.Foot.y)
                        scale=Mathf.Min(scale,box.y*.70f/((pose.Head.y-pose.Foot.y)*canvas.y));
                    if(visible.yMax>foot)
                        scale=Mathf.Min(scale,(limit.y-baseline)/(visible.yMax-foot));
                    // Lift only if part of the silhouette extends below the foot marker.
                    shiftY=Mathf.Max(baseline+(visible.center.y-foot)*scale,visible.height*scale*.5f-limit.y);
                }
                float originalScale=Mathf.Min(box.x/canvas.x,box.y/canvas.y);
                rect.localScale=Vector3.one*(scale/originalScale);
                rect.anchoredPosition=(canvas*.5f-visible.center)*scale+Vector2.up*shiftY;
            }

            public void Clear(Image image)
            {
                revision++;
                image.enabled=false;
                if(visualId!=null)
                {
                    image.rectTransform.localScale=Vector3.one;
                    image.rectTransform.anchoredPosition=Vector2.zero;
                    visualId=null;
                }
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
