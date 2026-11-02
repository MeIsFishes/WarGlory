#ifndef CROWN_ROAD_FIELD_INCLUDED
#define CROWN_ROAD_FIELD_INCLUDED
            float hash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y);
            }
            float3 paintedField(sampler2D textureSampler,float2 mapPosition)
            {
                // Overlapping translated patches keep the authored stroke direction.
                // Unlike mirrored UVs, they do not reflect painted strokes into diamonds.
                // Both meadow and water use stable map coordinates, including bridges.
                float2 p=mapPosition/2.8,origin=floor(p),blend=frac(p);
                float2 gradientX=ddx(p)*.32,gradientY=ddy(p)*.32;
                blend=blend*blend*(3-2*blend);
                float3 result=0;
                [unroll] for(int y=0;y<=1;y++)
                [unroll] for(int x=0;x<=1;x++)
                {
                    float2 corner=float2(x,y),patch=origin+corner;
                    float2 phase=float2(hash21(patch+19),hash21(patch+73))-.5;
                    // Coordinates remain inside the source, independent of wrap mode.
                    float2 uv=.5+(p-patch)*.32+phase*.28;
                    float weight=(x==0?1-blend.x:blend.x)*(y==0?1-blend.y:blend.y);
                    result+=tex2Dgrad(textureSampler,uv,gradientX,gradientY).rgb*weight;
                }
                return result;
            }
            float roadDensity(float2 q,out float3 materials)
            {
                // Integrate a compact smooth kernel across the UNION of road cells.
                // Adjacent lanes become a single surface; no per-cell spokes remain.
                // Shared map-space samples round turns and taper wide-to-narrow exits.
                float density=0;float2 origin=floor(q);materials=0;
                [unroll] for(int y=-1;y<=1;y++)
                [unroll] for(int x=-1;x<=1;x++)
                {
                    float2 cell=origin+float2(x,y);
                    float2 weight=smoothstep(-.65,.65,q-cell)-smoothstep(-.65,.65,q-cell-1);
                    float4 tag=tex2D(_WetCells,(cell+.5)/_MapSize.xy);
                    float road=((tag.b>.02 && tag.b<.55) || tag.b>.9)?1:0;
                    float amount=weight.x*weight.y*road;
                    density+=amount;
                    // Bridge G stores orientation, not a road material selection.
                    float gravel=tag.b<.9 && tag.g>.10 && tag.g<.16?1:0;
                    float cobble=tag.b<.9 && tag.g>.16 && tag.g<.21?1:0;
                    materials+=amount*float3(1-gravel-cobble,gravel,cobble);
                }
                materials=density>.0001?materials/density:float3(1,0,0);
                return density;
            }
            float visibleRoad(float2 cell)
            {
                if(any(cell<0) || any(cell>=_MapSize.xy))return 0;
                float4 tag=tex2D(_WetCells,(cell+.5)/_MapSize.xy);
                float suppressed=tex2D(_BuildingRoads,(cell+.5)/_MapSize.xy).g;
                return ((tag.b>.02 && tag.b<.55) || tag.b>.9)?1-suppressed:0;
            }
            float roadEndTaper(float2 q)
            {
                float keep=1;float2 origin=floor(q);
                [unroll] for(int y=-1;y<=1;y++)
                [unroll] for(int x=-1;x<=1;x++)
                {
                    float2 cell=origin+float2(x,y);
                    if(any(cell<0) || any(cell>=_MapSize.xy))continue;
                    float4 tag=tex2D(_WetCells,(cell+.5)/_MapSize.xy);
                    float3 building=tex2D(_BuildingRoads,(cell+.5)/_MapSize.xy).rgb;
                    if(tag.b<.02 || tag.b>.55 || building.g>.5)continue;
                    float w=visibleRoad(cell+float2(-1,0)),e=visibleRoad(cell+float2(1,0));
                    float n=visibleRoad(cell+float2(0,1)),s=visibleRoad(cell+float2(0,-1));
                    float count=w+e+n+s;float2 f=q-cell;
                    if(count>.5 && count<1.5)
                    {
                        float2 outward=float2(w-e,s-n);
                        float along=dot(f-.5,outward)+.5;
                        float across=abs(dot(f-.5,float2(-outward.y,outward.x)));
                        if(along>0 && along<1.65 && across<.8)
                        {
                            float width=.38*(1-smoothstep(.04,.99,along));
                            float taper=(1-smoothstep(max(0,width-.025),width+.025,across))*(1-smoothstep(.86,1.03,along));
                            keep=min(keep,taper);
                        }
                    }
                    else if(count<.5 && all(abs(f-.5)<.85))
                    {
                        // An isolated road tile is a short trail with two tapered tips.
                        float width=.25*(1-smoothstep(.04,.53,abs(f.x-.5)));
                        keep=min(keep,(1-smoothstep(max(0,width-.025),width+.025,abs(f.y-.5)))*(1-smoothstep(.44,.56,abs(f.x-.5))));
                    }
                }
                return keep;
            }
            float roadCell(float2 cell)
            {
                if(any(cell<0) || any(cell>=_MapSize.xy))return 0;
                float tag=tex2D(_WetCells,(cell+.5)/_MapSize.xy).b;
                return ((tag>.02 && tag<.55) || tag>.9)?1:0;
            }
            float wideRoadBlock(float2 q,float2 origin)
            {
                float2 weight=smoothstep(-.65,.65,q-origin)-smoothstep(-.65,.65,q-origin-2);
                return weight.x*weight.y;
            }
            float wideRoadAmount(float2 q)
            {
                float2 cell=floor(q);
                if(roadCell(cell)<.5)return 0;
                float w=roadCell(cell+float2(-1,0)),e=roadCell(cell+float2(1,0));
                float n=roadCell(cell+float2(0,-1)),s=roadCell(cell+float2(0,1));
                float nw=roadCell(cell+float2(-1,-1)),ne=roadCell(cell+float2(1,-1));
                float sw=roadCell(cell+float2(-1,1)),se=roadCell(cell+float2(1,1));
                // A parallel pair of lanes forms a 2x2 block. A single lane,
                // including its ordinary corners and ends, keeps the original field.
                // Use the same smooth union kernel as the road, never a per-cell
                // rectangular clip: turns and wide-to-narrow junctions stay round.
                float amount=0;
                if(n*w*nw>.5)amount=max(amount,wideRoadBlock(q,cell-1));
                if(n*e*ne>.5)amount=max(amount,wideRoadBlock(q,cell+float2(0,-1)));
                if(s*w*sw>.5)amount=max(amount,wideRoadBlock(q,cell+float2(-1,0)));
                if(s*e*se>.5)amount=max(amount,wideRoadBlock(q,cell));
                return amount;
            }
            float roadCoverage(float2 q,float density)
            {
                // Eroded shoulders use the same map-space field inside and outside
                // villages. Broad variation breaks the stamped outline; fine grain
                // mixes exposed earth and meadow without changing logical road cells.
                float broad=noise(q*3.7)-.5,fine=noise(q*27)-.5;
                float wide=wideRoadAmount(q);
                float threshold=lerp(.80+broad*.10+fine*.055,.94+broad*.045+fine*.015,wide);
                // At the broad-road shoulder the union density crosses this
                // threshold about 40% into the outer cell, with authored noise.
                float feather=lerp(.055,.025,wide);
                return smoothstep(threshold-feather,threshold+feather,density)*roadEndTaper(q);
            }
            float3 roadSurface(float2 q,float2 mapPosition,float3 roadMaterials)
            {
                // Read the earth strip as a two-dimensional painting. A noisy V
                // coordinate formerly stretched a few texel rows into cloudy bands.
                // Compensate for the strip's 1:5 aspect so strokes are not squashed.
                float2 p=mapPosition*float2(3,15)/2.8,origin=floor(p),blend=frac(p);
                float2 gradientX=ddx(p)*float2(.32,.064),gradientY=ddy(p)*float2(.32,.064);
                blend=blend*blend*(3-2*blend);
                float3 earth=0;
                [unroll] for(int y=0;y<=1;y++)
                [unroll] for(int x=0;x<=1;x++)
                {
                    float2 corner=float2(x,y),patch=origin+corner;
                    float2 phase=float2(hash21(patch+19),hash21(patch+73))-.5;
                    float2 uv=.5+(p-patch)*.32+phase*.28;
                    uv.y=.5+(uv.y-.5)*.2;
                    float weight=(x==0?1-blend.x:blend.x)*(y==0?1-blend.y:blend.y);
                    earth+=tex2Dgrad(_RoadDirtTex,uv,gradientX,gradientY).rgb*weight;
                }
                // Keep the artist's grain; repeated procedural light/dark blobs
                // obscure small painted stones at the tactical camera distance.
                float3 sand=earth*.87*roadMaterials.x;
                sand+=paintedField(_RoadGravelTex,mapPosition*2)*1.05*roadMaterials.y;
                sand+=paintedField(_RoadCobbleTex,mapPosition*2)*1.05*roadMaterials.z;
                return sand;
            }
#endif
