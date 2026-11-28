using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownAreaEffectController
    {
        private static readonly int OrbTex=Shader.PropertyToID("_OrbTex"), OrbRect=Shader.PropertyToID("_OrbRect"),
            NextTex=Shader.PropertyToID("_NextTex"), NextRect=Shader.PropertyToID("_NextRect"),
            Effect=Shader.PropertyToID("_Effect"), Quad=Shader.PropertyToID("_Quad"),
            A=Shader.PropertyToID("_A"), B=Shader.PropertyToID("_B"), C=Shader.PropertyToID("_C"), D=Shader.PropertyToID("_D");
        private Material chaosSurface;
        private MaterialPropertyBlock surfaceProperties;
        private bool usingSurface;

        private void ClearSurface()
        {
            if(!usingSurface)return;
            usingSurface=false;
            m_View.Sprite.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            m_View.Sprite.Renderer.SetPropertyBlock(null);
            m_View.Sprite.material=null;
            surfaceProperties.Clear();
        }

        private MaterialPropertyBlock ChaosShape(Vector2 position,Vector2 size,int mode,float phase,float variation,float opacity,float angle=0)
        {
            surfaceProperties??=new MaterialPropertyBlock();
            if(chaosSurface==null)
                chaosSurface=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/Effects/ChaosOrb"),m=>m.name=="Crown_ChaosOrbVfx")
                    ??throw new InvalidOperationException("Missing Crown_ChaosOrbVfx material");
            var visual=m_View.Sprite;
            usingSurface=true;
            visual.Renderer.sortingOrder=CrownSpriteOrder.Effects;
            ((RectTransform)transform).anchoredPosition=position;
            visual.texture=Texture2D.whiteTexture;
            visual.material=chaosSurface;
            visual.preserveAspect=false;
            visual.rectTransform.anchoredPosition=Vector2.zero;
            visual.rectTransform.sizeDelta=size;
            visual.rectTransform.localEulerAngles=new Vector3(0,0,angle);
            visual.color=Color.white;
            surfaceProperties.Clear();
            surfaceProperties.SetVector(Effect,new Vector4(mode,phase,variation,opacity));
            return surfaceProperties;
        }

        private void CommitSurface()
        {
            var visual=m_View.Sprite;
            // Rebind the carrier after resizing, including manually sampled Edit Mode frames.
            visual.Refresh();
            visual.Renderer.SetPropertyBlock(surfaceProperties);
        }

        public void ChainBlast(Vector2 position,float size,float progress,float variation)
        {
            if(animationKey!=null)ReleaseAnimation();
            ChaosShape(position,Vector2.one*size,5,progress,variation,1);
            CommitSurface();
        }

        private static void BindTexture(MaterialPropertyBlock block,Sprite sprite,int textureId,int rectId)
        {
            var rect=sprite.rect;
            var texture=sprite.texture;
            block.SetTexture(textureId,texture);
            block.SetVector(rectId,new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height));
        }

        private Sprite ChaosSprite(CrownDelayedAreaState area,int level,float clock)
        {
            var runtime=PrepareAnimation(area.Spec.Stage(level).AnimationKey);
            return runtime?.SpriteAt(runtime.FrameAt(Mathf.Repeat(clock,runtime.Duration)));
        }

        private static Vector2 Fit(Sprite sprite,float diameter)
        {
            float aspect=sprite.rect.width/sprite.rect.height;
            return new Vector2(Mathf.Min(diameter,diameter*aspect),Mathf.Min(diameter,diameter/aspect));
        }

        private static float Diameter(CrownDelayedAreaState area,int level)
            =>Mathf.Lerp(30,76,(float)level/Math.Max(1,area.Spec.MaxInjections));

        public void ChaosFusion(CrownDelayedAreaState area,Vector2 position,float seconds,float duration)
        {
            int prior=Math.Max(0,area.Injections-1);
            float progress=duration>0?seconds/duration:1;
            if(progress<=.25f){Orb(area,position,seconds,injections:prior);return;}
            if(progress>=.85f){Orb(area,position,0);return;}
            var oldSprite=ChaosSprite(area,prior,seconds);
            var nextLoop=CrownDelayedAreaPresentation.Loop(area);
            var runtime=animationResources?.Get(nextLoop);
            if(oldSprite==null || runtime==null)return;
            var nextSprite=runtime.SpriteAt(runtime.FrameAt(Mathf.Repeat(seconds-duration,runtime.Duration)));
            float phase=Mathf.InverseLerp(.25f,.85f,progress);
            float growth=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1,phase));
            float oldAgitation=Mathf.Pow((float)prior/Math.Max(1,area.Spec.MaxInjections),2);
            float contact=duration*.25f;
            float pulse=1+Mathf.Lerp(.012f,.14f,oldAgitation)*Mathf.Sin(contact*Mathf.Lerp(1.4f,9,oldAgitation));
            var size=Vector2.Lerp(Fit(oldSprite,Diameter(area,prior)*pulse),Fit(nextSprite,Diameter(area,area.Injections)),growth);
            float rise=20+Mathf.Lerp(oldAgitation*2*Mathf.Cos(contact*8),2*Mathf.Pow((float)area.Injections/Math.Max(1,area.Spec.MaxInjections),2),growth);
            var block=ChaosShape(position+Vector2.up*rise,size*1.2f,0,phase,growth,.94f);
            block.SetVector(Quad,new Vector4(1.2f,1.2f,0,0));
            BindTexture(block,oldSprite,OrbTex,OrbRect);
            BindTexture(block,nextSprite,NextTex,NextRect);
            CommitSurface();
        }

        public void ChaosRupture(CrownDelayedAreaState area,Vector2 position,float seconds,float lastDetach)
        {
            var sprite=ChaosSprite(area,area.Injections,0);
            if(sprite==null)return;
            float progress=seconds/2f;
            float scale=ChaosScale(seconds);
            float withdraw=Mathf.SmoothStep(0,1,Mathf.InverseLerp(lastDetach-.26f,lastDetach,seconds));
            var fit=Fit(sprite,Diameter(area,area.Injections))*scale*(1-withdraw);
            var block=ChaosShape(position+Vector2.up*(20+withdraw*10),Vector2.Scale(fit,new Vector2(1.18f,2.25f)),1,progress,0,.94f);
            block.SetVector(Quad,new Vector4(1.18f,2.25f,0,0));
            int level=Mathf.Clamp(area.Injections,0,4);
            block.SetVector(A,new Vector4(level==0?3:level==1?4:level*2+1,level%2==0?.24f+level*.10f:-.26f-level*.08f,1+level/2,0));
            BindTexture(block,sprite,OrbTex,OrbRect);
            CommitSurface();
        }

        public static float ChaosScale(float seconds)=>seconds<CrownDelayedAreaPresentation.ChaosRelease
            ?Mathf.SmoothStep(1,.30f,seconds/CrownDelayedAreaPresentation.ChaosRelease)
            :Mathf.SmoothStep(.30f,1,Mathf.InverseLerp(CrownDelayedAreaPresentation.ChaosRelease,1.4f,seconds));

        public void ChaosTongue(CrownDelayedAreaState area,Vector2 origin,Vector2 head,Vector2 ray,float lane,float seconds,float phase)
        {
            var sprite=ChaosSprite(area,area.Injections,0);
            if(sprite==null)return;
            var radius=Fit(sprite,Diameter(area,area.Injections))*(.5f*ChaosScale(seconds));
            float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.38f,phase));
            float lean=lane*radius.x*pull;
            var root=origin+new Vector2(lean*.30f,-radius.y*(1-.28f*pull));
            var tip=Vector2.Lerp(origin+Vector2.up*radius.y,head,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.27f,phase)));
            float reach=Mathf.Max(0,tip.y-root.y);
            var first=root+new Vector2(lean*1.15f,reach/3);
            var second=tip-Vector2.Lerp(Vector2.up,ray,pull)*(reach/3);
            float trim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,1,phase));
            var a=Vector2.Lerp(root,first,trim);
            var b=Vector2.Lerp(first,second,trim);
            var c=Vector2.Lerp(second,tip,trim);
            var start=Vector2.Lerp(Vector2.Lerp(a,b,trim),Vector2.Lerp(b,c,trim),trim);
            first=Vector2.Lerp(b,c,trim);
            second=c;
            var min=Vector2.Min(Vector2.Min(start,first),Vector2.Min(second,tip))-Vector2.one*radius.x;
            var max=Vector2.Max(Vector2.Max(start,first),Vector2.Max(second,tip))+Vector2.one*radius.x;
            var center=(min+max)*.5f;
            var halfSize=(max-min)*.5f;
            var block=ChaosShape(center,halfSize*2,2,phase,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.075f,phase))*.87f);
            block.SetVector(Quad,new Vector4(halfSize.x,halfSize.y,0,0));
            block.SetVector(A,new Vector4(start.x-center.x,start.y-center.y,radius.x,0));
            block.SetVector(B,first-center);
            block.SetVector(C,second-center);
            block.SetVector(D,tip-center);
            BindTexture(block,sprite,OrbTex,OrbRect);
            CommitSurface();
        }

        public void ChaosDrop(Vector2 position,Vector2 tangent,float stretch,float radius,float opacity)
        {
            if(animationKey!=null)ReleaseAnimation();
            var size=new Vector2(radius*2,Mathf.Lerp(radius*2,24,stretch));
            position-=tangent*(size.y*.5f*stretch);
            ChaosShape(position,size,3,stretch,0,opacity,Vector2.SignedAngle(Vector2.down,tangent));
            CommitSurface();
        }

        public void ChaosSplash(Vector2 position,float t,float variation)
        {
            if(animationKey!=null)ReleaseAnimation();
            float radius=Mathf.Lerp(11.2f,18.9f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.8f,t)))*Mathf.Lerp(.86f,1.22f,variation);
            ChaosShape(position,Vector2.one*radius*2,4,t,variation,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1,t)));
            CommitSurface();
        }
    }
}
