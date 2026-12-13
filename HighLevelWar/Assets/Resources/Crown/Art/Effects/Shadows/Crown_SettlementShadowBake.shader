Shader "Hidden/Crown/SettlementShadowBake"
{
    Properties
    {
        _MainTex ("Cast falloff", 2D) = "white" {}
        _FoundationSource ("Settlement sprite", 2D) = "black" {}
        [HideInInspector] _SourceRect ("Source UV rectangle", Vector) = (0,0,1,1)
        [HideInInspector] _SourceMatte ("Source chroma matte", Float) = 0
        [HideInInspector] _MirrorX ("Mirror source art", Float) = 0
        [HideInInspector] _CastInvU ("Cast to source U", Vector) = (1,0,0,0)
        [HideInInspector] _CastInvV ("Cast to source V", Vector) = (0,1,0,0)
        [HideInInspector] _CastGround ("Ground line and height", Vector) = (0,0,1,0)
        [HideInInspector] _CastEdgeSpread ("Projection edge spread in source UV", Vector) = (0,0,0,0)
        [HideInInspector] _CastUnmovedUv ("Unmoved source UV rectangle", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        ColorMask R
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _FoundationSource, _MainTex;
            float4 _CastInvU, _CastInvV, _CastGround, _CastUnmovedUv, _CastEdgeSpread;
            float4 _SourceRect, _ContactBounds, _ContactStep;
            float _MirrorX, _SourceMatte;
            int _MarkedEdgeCount,_IncludeProjection;
            float4 _MarkedEdges[96],_MarkedRegionStyles[20];
            float MarkedCoverage(float2 uv)
            {
                float nearest=4,coverage=0;
                int winding=0,region=0;
                [loop] for(int i=0;i<_MarkedEdgeCount;i++)
                {
                    float4 edge=_MarkedEdges[i];
                    bool last=edge.w>2;
                    if(last)edge.w-=4;
                    float2 a=edge.xy,b=edge.zw,d=b-a;
                    float cross=d.x*(uv.y-a.y)-d.y*(uv.x-a.x);
                    if(a.y<=uv.y && b.y>uv.y && cross>0)winding++;
                    if(a.y>uv.y && b.y<=uv.y && cross<0)winding--;
                    float t=saturate(dot(uv-a,d)/max(dot(d,d),.0000001));
                    nearest=min(nearest,length(uv-a-d*t));
                    if(last)
                    {
                        float2 style=_MarkedRegionStyles[region++].xy;
                        float distance=winding==0?-nearest:nearest;
                        coverage=max(coverage,style.x*smoothstep(-style.y,style.y,distance));
                        nearest=4;
                        winding=0;
                    }
                }
                return coverage;
            }

            float SourceCoverage(float2 uv)
            {
                float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                uv.x=lerp(uv.x,1-uv.x,_MirrorX);
                fixed4 pixel=tex2D(_FoundationSource,_SourceRect.xy+saturate(uv)*_SourceRect.zw);
                float matte=_SourceMatte*smoothstep(.12,.55,min(pixel.r,pixel.b)-pixel.g);
                return pixel.a*(1-matte)*inside;
            }

            float Coverage(float2 uv)
            {
                return SourceCoverage(uv)*(1-smoothstep(_ContactBounds.w-.035,_ContactBounds.w,uv.y));
            }

            float ProjectedCoverage(float2 uv)
            {
                return SourceCoverage(uv)*step(_CastGround.x+_CastGround.y*uv.x,uv.y);
            }

            float CastCoverage(float2 uv,float2 unmoved)
            {
                // Invert the affine ground projection and sample the original painted sprite.
                float3 samplePosition=float3(uv,1);
                float2 projectedUv=float2(dot(_CastInvU.xyz,samplePosition),dot(_CastInvV.xyz,samplePosition));
                float height=projectedUv.y-(_CastGround.x+_CastGround.y*projectedUv.x);
                // Filter in ground space so a long cast keeps the same feathered edge width.
                float2 xOffset=_CastEdgeSpread.xy, yOffset=_CastEdgeSpread.zw;
                float2 diagonal=xOffset+yOffset, oppositeDiagonal=xOffset-yOffset;
                float silhouette=.25*ProjectedCoverage(projectedUv)+.125*(
                    ProjectedCoverage(projectedUv+xOffset)+ProjectedCoverage(projectedUv-xOffset)+
                    ProjectedCoverage(projectedUv+yOffset)+ProjectedCoverage(projectedUv-yOffset))+.0625*(
                    ProjectedCoverage(projectedUv+diagonal)+ProjectedCoverage(projectedUv-diagonal)+
                    ProjectedCoverage(projectedUv+oppositeDiagonal)+ProjectedCoverage(projectedUv-oppositeDiagonal));
                float ramp=tex2D(_MainTex,float2(lerp(.25,.82,saturate(height/_CastGround.z)),.5)).a;
                float grounded=SourceCoverage(unmoved)*(1-step(_CastGround.x+_CastGround.y*unmoved.x,unmoved.y));
                return max(silhouette*lerp(.72,1,ramp),grounded);
            }

            float ContactCoverage(float2 source)
            {
                float2 stepSize=_ContactStep.xy;
                float near=Coverage(source+stepSize*float2(0,2));
                float middle=Coverage(source+stepSize*float2(-1.5,4))+
                    Coverage(source+stepSize*float2(1.5,4));
                float far=Coverage(source+stepSize*float2(-3,7))+
                    Coverage(source+stepSize*float2(3,7));
                float tail=Coverage(source+stepSize*float2(0,10));
                return near*.38+middle*.20+far*.08+tail*.06;
            }

            fixed4 Frag(v2f_img i):SV_Target
            {
                float2 source=_CastUnmovedUv.xy+i.uv*_CastUnmovedUv.zw;
                float strength=_MarkedEdgeCount>0?MarkedCoverage(source):0;
                [branch] if(_IncludeProjection>0)
                {
                    strength=max(strength,.60*CastCoverage(i.uv,source));
                    [branch] if(all(source>=_ContactBounds.xy) && all(source<=_ContactBounds.zw))
                        strength=max(strength,.78*ContactCoverage(source));
                }
                return fixed4(saturate(strength),0,0,0);
            }
            ENDCG
        }
    }
}
