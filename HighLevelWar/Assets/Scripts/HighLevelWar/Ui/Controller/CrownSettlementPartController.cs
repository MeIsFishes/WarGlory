using BbxCommon;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    // Pooled settlement presentation effects. Architecture belongs to the Village.
    public sealed class CrownSettlementPartController : CrownUiControllerBase<CrownSettlementPartView>
    {
        private readonly FrameAnimationViewResources animationImages=new();
        private readonly Vector4[] smokePoints=new Vector4[32];
        private List<CrownCell> smokeFootprint;
        private Vector2 smokeOrigin,smokeSize;
        private Material smokeMaterial;
        public void SetDrawOrder(int order)=>m_View.DrawingGroup.sortingOrder=order;
        public RectTransform DrawRoot => m_View.Drawing;
        public bool IsDrawn => m_View.Drawing.gameObject.activeSelf;

        public void Bind(RectTransform layer, Vector2 ground)
        {
            DrawRoot.SetParent(layer, false);
            DrawRoot.anchoredPosition = ground;
            Conceal();
        }

        public void Conceal() => DrawRoot.gameObject.SetActive(false);

        public void Pose(FrameAnimationFrame frame, Vector2 size, Func<string, Sprite> sprite)
        {
            DrawRoot.gameObject.SetActive(true);
            Paint(m_View.Body, sprite(frame.SpriteKey), frame.SourceUv, Vector2.Scale(frame.Offset, size), size * frame.Scale);
            m_View.Smoke.enabled = m_View.Mallet.enabled = false;
        }

        public void TransitionEffects(float seconds,Vector2 anchor,CrownBuildingTemplate model,CrownSettlementLayoutDocument layout,
            CrownWholeSettlementAppearance appearance,CrownSettlementTransitionCsvData transition,Func<string,Sprite> sprite)
        {
            DrawRoot.gameObject.SetActive(true);
            m_View.Body.enabled=false;
            DrawRoot.anchoredPosition=anchor;
            var size=(layout?.Size(model,appearance)??model.ModelSize)*48;
            var offset=layout?.Offset(model,appearance)??model.ModelOffset;
            var center=new Vector2(offset.x,-offset.y)*48;
            DrawSmoke(seconds,model.Footprint,center,size);
            bool hammer=transition.Kind==ECrownSettlementTransitionKind.Build && seconds>0 &&
                seconds<CrownSettlementPresentation.ModelSwapSeconds;
            m_View.Mallet.enabled=hammer;
            if(hammer)
            {
                var hammerSize=transition.EffectSize*48;
                var hammerPosition=center+Vector2.Scale(transition.EffectPoint-Vector2.one*.5f,size);
                Overlay(m_View.Mallet,CrownAnimationRules.Presentation("Upgrade-Mallet"),seconds,
                    hammerPosition+new Vector2(hammerSize.x*.42f,hammerSize.y*.45f),
                    Mathf.Max(hammerSize.x,hammerSize.y)*.9f,1,sprite);
            }
        }

        private void DrawSmoke(float seconds,List<CrownCell> footprint,Vector2 center,Vector2 size)
        {
            var image=m_View.Smoke;
            if(smokeMaterial==null)
            {
                var shader=ResourceApi.LoadNativeShader("Crown/Art/Effects/Crown_SettlementSmoke");
                if(shader==null || !shader.isSupported){image.enabled=false;return;}
                smokeMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            }
            if(smokeFootprint!=footprint || smokeOrigin!=center || smokeSize!=size)
            {
                smokeFootprint=footprint;
                smokeOrigin=center;
                smokeSize=size;
                const float cellSize=48;
                var lower=center-size*.5f;
                var upper=center+size*.5f;
                int pointCount=0;
                foreach(var cell in footprint)
                {
                    var ground=new Vector2(cell.X,-cell.Y);
                    lower=Vector2.Min(lower,(ground-Vector2.one*.5f)*cellSize);
                    upper=Vector2.Max(upper,(ground+Vector2.one*.5f)*cellSize);
                    if(pointCount+2>smokePoints.Length)continue;
                    float seed=Mathf.Repeat(pointCount*.618f,1);
                    smokePoints[pointCount++]=new Vector4(ground.x-.19f,ground.y+.08f,.56f+seed*.14f,seed);
                    seed=Mathf.Repeat(pointCount*.618f,1);
                    smokePoints[pointCount++]=new Vector4(ground.x+.26f,ground.y+.58f,.59f+seed*.16f,seed);
                }
                lower-=Vector2.one*cellSize*1.3f;
                upper+=new Vector2(1.3f,2.1f)*cellSize;
                image.rectTransform.anchoredPosition=(lower+upper)*.5f;
                image.rectTransform.sizeDelta=upper-lower;
                smokeMaterial.SetVector("_Bounds",new Vector4(lower.x/cellSize,lower.y/cellSize,
                    (upper.x-lower.x)/cellSize,(upper.y-lower.y)/cellSize));
                smokeMaterial.SetFloat("_PointCount",pointCount);
                smokeMaterial.SetVectorArray("_Points",smokePoints);
            }
            image.texture=Texture2D.whiteTexture;
            image.uvRect=new Rect(0,0,1,1);
            image.material=smokeMaterial;
            image.enabled=true;
            smokeMaterial.SetVector("_Timing",new Vector4(seconds,CrownSettlementPresentation.ModelSwapSeconds,0,0));
        }

        private void Overlay(CrownSpriteVisual image, CrownAnimationData clip, float seconds, Vector2 center,
            float size, float alpha, Func<string, Sprite> sprite)
        {
            int index = clip.PlaybackSequence.LoopFrameAt(Mathf.Max(0, seconds) / clip.Duration) % clip.Frames.Length;
            var frame = clip.Frames[index];
            Paint(image, sprite(frame.SpriteKey), frame.SourceUv, center + frame.Offset * size, Vector2.one * (size * frame.Scale));
            image.color = new Color(1, 1, 1, alpha);
        }

        private void Paint(CrownSpriteVisual image, Sprite sprite, Rect uv, Vector2 position, Vector2 size)
        {
            if (sprite == null) throw new InvalidOperationException("Missing settlement part sprite");
            image.enabled = true;
            animationImages.Bind(image,sprite);
            image.uvRect = uv;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
        }

        protected override void OnUiHide(){if(!m_Destroying)Conceal();}
        protected override void OnUiClose()
        {
            if(!m_Destroying)
            {
                Conceal();
                // Only a normal Close restores the hierarchy for pooled reuse.
                DrawRoot.SetParent(m_View.transform, false);
                m_View.Body.texture = m_View.Smoke.texture = m_View.Mallet.texture = null;
                m_View.Smoke.material=null;
            }
            smokeFootprint=null;
            animationImages.Dispose();
        }
        protected override void OnCrownDestroy()
        {
            animationImages.Dispose();
            if(smokeMaterial!=null)
            {
                if(Application.isPlaying)Destroy(smokeMaterial);
                else DestroyImmediate(smokeMaterial);
            }
            // The board can destroy the drawing before its Controller. Any still-live
            // detached root remains ours, but must not be reparented during teardown.
            if (DrawRoot == null || DrawRoot.IsChildOf(transform)) return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(DrawRoot.gameObject);
            else UnityEngine.Object.DestroyImmediate(DrawRoot.gameObject);
        }
    }
}
