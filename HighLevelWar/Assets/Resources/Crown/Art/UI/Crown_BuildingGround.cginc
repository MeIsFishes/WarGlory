#ifndef CROWN_BUILDING_GROUND_INCLUDED
#define CROWN_BUILDING_GROUND_INCLUDED
            int _GroundCutCount;
            float4 _GroundCutEdges[128];
            float groundCut(float2 uv)
            {
                float winding=0,nearest=2,cut=0;
                [loop] for(int e=0;e<_GroundCutCount;e++)
                {
                    float4 edge=_GroundCutEdges[e];bool last=edge.w>1;
                    if(last)edge.w-=2;
                    float2 a=edge.xy,b=edge.zw,d=b-a;
                    float cross=d.x*(uv.y-a.y)-d.y*(uv.x-a.x);
                    if(a.y<=uv.y && b.y>uv.y && cross>0)winding+=1;
                    if(a.y>uv.y && b.y<=uv.y && cross<0)winding-=1;
                    float t=saturate(dot(uv-a,d)/max(dot(d,d),.0000001));
                    nearest=min(nearest,length(uv-a-d*t));
                    if(last)
                    {
                        // Union polygon coverage, not their edge distances: inner edges
                        // must not reveal a thin strip of the original baked road.
                        cut=max(cut,abs(winding)>.5?smoothstep(0,.003,nearest):0);
                        winding=0;nearest=2;
                    }
                }
                return cut;
            }
#endif
