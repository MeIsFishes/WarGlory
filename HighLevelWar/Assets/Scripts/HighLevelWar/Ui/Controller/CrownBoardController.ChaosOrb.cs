using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private sealed class ChaosBurstAudio : IFrameAnimationAudioOptionsOutput
        {
            public void PlayAnimationAudio(string key,float volume)
            {
                var options=AudioPlayOptions.Default;
                options.Volume=volume;
                PlayAnimationAudio(key,options);
            }
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)
                =>CrownAudio.PlayAnimationSound(key=="Crown_ChaosOrb_Burst"?"Crown_ChaosOrb_BurstWet":key,options);
            public void StopAnimationAudio(AudioHandle handle)=>AudioApi.Stop(handle);
        }

        private static readonly ChaosBurstAudio chaosBurstAudio=new();

        private readonly struct ChaosRainDrop
        {
            public readonly Vector2 Target,Ray;
            public readonly float Delay,Attachment,Life,Variation,Lane;

            public ChaosRainDrop(CrownCell origin,CrownCell cell,Vector2 target,int radius)
            {
                Target=target;
                int x=cell.X-origin.X,y=cell.Y-origin.Y;
                uint seed=unchecked((uint)((x+73)*73856093^(y+51)*19349663));
                seed^=seed>>13;
                seed=unchecked(seed*0x85ebca6b);
                Variation=(seed&0xffff)/65535f;
                float stagger=(seed>>16)/65535f;
                bool center=x==0 && y==0;
                Delay=center?0:.035f+stagger*.19f+Mathf.Sqrt(x*x+y*y)*.025f;
                Attachment=Mathf.Lerp(.28f,.44f,Variation);
                Life=CrownDelayedAreaPresentation.ChaosFirstLanding-CrownDelayedAreaPresentation.ChaosRainStart
                    +(center?0:Mathf.Lerp(.025f,.32f,stagger));
                Lane=(x+y*.20f)/Mathf.Max(1,radius+.24f);
                Ray=new Vector2(Mathf.Sign(x)*(x==0?0:.155f+.055f*Mathf.Abs(x)+.04f*(1+y/(float)Mathf.Max(1,radius))),1).normalized;
            }

            public float Apex=>Mathf.Lerp(Attachment,Life,.38f);

            public Vector2 Head(Vector2 launch,float age)
            {
                const float sprayHeight=66;
                float controlY=Mathf.Max(launch.y,Target.y)+sprayHeight*Mathf.Lerp(1.17f,1.36f,Variation);
                float across=Target.x-launch.x;
                float advance=Mathf.Sign(across)*Mathf.Clamp(Mathf.Sign(across)*Ray.x*(controlY-launch.y)/Ray.y,0,Mathf.Abs(across)*.5f);
                var first=new Vector2(launch.x+advance,controlY);
                var second=new Vector2(Target.x,controlY);
                float apex=Apex/Life;
                float bias=apex*Mathf.Sqrt(controlY-Target.y)/((1-apex)*Mathf.Sqrt(controlY-launch.y));
                float t=Mathf.Clamp01(age/Life);
                float u=t/Mathf.Lerp(bias,1,t);
                var a=Vector2.Lerp(launch,first,u);
                var b=Vector2.Lerp(first,second,u);
                var c=Vector2.Lerp(second,Target,u);
                return Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(b,c,u),u);
            }
        }

        private void RenderChaosBurst(CrownDelayedAreaState area,CrownMapDefinition map,float seconds,ref int count)
        {
            var cells=SimplePool<List<CrownCell>>.Alloc();
            try
            {
                CrownDelayedAreaRules.Cells(map,area.Cell,area.Spec,area.Injections,cells);
                int radius=area.Spec.Stage(area.Injections).Radius;
                var center=MapPoint(area.Cell,map);
                float rainTime=seconds-CrownDelayedAreaPresentation.ChaosRainStart;
                float lastDetach=0;
                foreach(var cell in cells)
                {
                    var drop=new ChaosRainDrop(area.Cell,cell,MapPoint(cell,map),radius);
                    lastDetach=Mathf.Max(lastDetach,drop.Delay+drop.Attachment);
                }
                if(rainTime<lastDetach)
                    AreaItem(count++).ChaosRupture(area,center,seconds,CrownDelayedAreaPresentation.ChaosRainStart+lastDetach);
                if(rainTime<0)return;

                float orbRadius=Mathf.Lerp(30,76,(float)area.Injections/Mathf.Max(1,area.Spec.MaxInjections))*.5f;
                var origin=center+Vector2.up*20;
                foreach(var cell in cells)
                {
                    var drop=new ChaosRainDrop(area.Cell,cell,MapPoint(cell,map),radius);
                    float age=rainTime-drop.Delay;
                    if(age<0)continue;
                    if(age>=drop.Life)
                    {
                        float impact=(age-drop.Life)/.63f;
                        if(impact<1)AreaItem(count++).ChaosSplash(drop.Target,impact,drop.Variation);
                        continue;
                    }

                    var launch=ChaosSurface(origin,drop.Ray,orbRadius,CrownDelayedAreaPresentation.ChaosRainStart+drop.Delay);
                    var head=ChaosHead(drop,origin,launch,orbRadius,age);
                    if(age<drop.Attachment)
                        AreaItem(count++).ChaosTongue(area,origin,head,drop.Ray,drop.Lane,seconds,age/drop.Attachment);
                    float detach=Mathf.Clamp01((age-drop.Attachment)/.21f);
                    float rebound=4*detach*(1-detach);rebound*=rebound;
                    float stretch=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.021f,.245f,age-drop.Apex));
                    float round=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f*drop.Attachment,.88f*drop.Attachment,age));
                    float width=Mathf.Lerp(3.91f,5.42f,drop.Variation)*Mathf.Lerp(.52f,1,round)*(1+.19f*rebound);
                    float opacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f*drop.Attachment,.51f*drop.Attachment,age));
                    var tangent=ChaosHead(drop,origin,launch,orbRadius,age+.012f)
                        -ChaosHead(drop,origin,launch,orbRadius,Mathf.Max(0,age-.012f));
                    AreaItem(count++).ChaosDrop(head,tangent.sqrMagnitude>.0001f?tangent.normalized:Vector2.down,stretch,width,opacity);
                }
            }
            finally{cells.Clear();cells.CollectToPool();}
        }

        private static Vector2 ChaosSurface(Vector2 origin,Vector2 ray,float radius,float seconds)
        {
            float progress=seconds*.5f;
            float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.53f,progress))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,.94f,progress)));
            var surface=ray*.87f;
            surface.y*=1+.70f*pull*Mathf.Exp(-surface.x*surface.x*2.5f);
            return origin+surface*(radius*CrownAreaEffectController.ChaosScale(seconds));
        }

        private static Vector2 ChaosHead(ChaosRainDrop drop,Vector2 origin,Vector2 launch,float radius,float age)
        {
            var head=drop.Head(launch,age);
            if(age>=drop.Attachment)return head;
            // The surface offset reaches zero with zero velocity at detachment.
            float follow=1-Mathf.SmoothStep(0,1,age/drop.Attachment);
            return head+(ChaosSurface(origin,drop.Ray,radius,CrownDelayedAreaPresentation.ChaosRainStart+drop.Delay+age)-launch)*follow;
        }
    }
}
