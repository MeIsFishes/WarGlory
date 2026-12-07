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
            // A footprint removes map roads from the field itself, before any
            // filtering, width or endpoint decisions. Authored paths are separate.
            float visibleRoad(float2 cell)
            {
                // Continue boundary roads into virtual cells beyond the map.
                // Density filtering and end detection must see the same extension.
                cell=clamp(cell,float2(0,0),_MapSize.xy-1);
                float4 tag=tex2D(_WetCells,(cell+.5)/_MapSize.xy);
                float occupied=tex2D(_BuildingRoads,(cell+.5)/_MapSize.xy).g;
                return ((tag.b>.02 && tag.b<.55) || tag.b>.9)?1-step(.5,occupied):0;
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
                    float road=visibleRoad(cell);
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
                    // An authored approach joins this cell to a courtyard or bridge;
                    // it is not a free end even when the footprint road is suppressed.
                    if(tag.b<.02 || tag.b>.55 || building.g>.5 || building.r>.5)continue;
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
                            // Return to the surrounding field continuously at every
                            // edge of the local effect, including its inward edge.
                            float influence=smoothstep(0,.20,along)*(1-smoothstep(1.03,1.65,along))*(1-smoothstep(.65,.8,across));
                            keep=min(keep,lerp(1,taper,influence));
                        }
                    }
                    else if(count<.5 && all(abs(f-.5)<.85))
                    {
                        // An isolated road tile is a short trail with two tapered tips.
                        float width=.25*(1-smoothstep(.04,.53,abs(f.x-.5)));
                        float taper=(1-smoothstep(max(0,width-.025),width+.025,abs(f.y-.5)))*(1-smoothstep(.44,.56,abs(f.x-.5)));
                        float2 influence=1-smoothstep(.65,.85,abs(f-.5));
                        keep=min(keep,lerp(1,taper,influence.x*influence.y));
                    }
                }
                return keep;
            }
            float roadCell(float2 cell)
            {
                return visibleRoad(cell);
            }
            float wideRoadBlock(float2 q,float2 origin)
            {
                float2 weight=smoothstep(-.65,.65,q-origin)-smoothstep(-.65,.65,q-origin-2);
                return weight.x*weight.y;
            }
            float wideRoadAmount(float2 q)
            {
                // A parallel pair of lanes forms a 2x2 block. A single lane,
                // including its ordinary corners and ends, keeps the original field.
                // Include every block whose smooth kernel reaches q, even when q
                // lies in a neighbouring single lane or grass cell. Blocks enter
                // and leave this window only where their contribution is zero.
                float amount=0;float2 origin=floor(q);
                [unroll] for(int y=-2;y<=1;y++)
                [unroll] for(int x=-2;x<=1;x++)
                {
                    float2 cell=origin+float2(x,y);
                    float block=roadCell(cell)*roadCell(cell+float2(1,0))*roadCell(cell+float2(0,1))*roadCell(cell+1);
                    amount=max(amount,block*wideRoadBlock(q,cell));
                }
                return amount;
            }
            void roadEdgeSettings(float2 q,float wide,float roadBlend,float softness,out float threshold,out float feather)
            {
                float broad=noise(q*3.7)-.5,fine=noise(q*27)-.5;
                float roughness=lerp(.35,1,roadBlend);
                threshold=lerp(.80,.94,wide)+roughness*(broad*lerp(.10,.045,wide)+fine*lerp(.055,.015,wide));
                feather=lerp(.055,.025,wide)*lerp(.65,1,roadBlend);
                if(softness>.001)
                {
                    float looseSand=noise(q*5.6+47);
                    threshold+=(looseSand-.5)*.055*softness;
                    feather*=lerp(1,1.55+.9*looseSand,softness);
                }
            }
            float2 roadWidthOffsets(float2 widths)
            {
                // Invert the same kernel used for the straight one- and two-cell cross sections.
                float2 radius=widths*.5,lanes=float2(.5,1);
                float2 density=smoothstep(-.65,.65,radius+lanes)-smoothstep(-.65,.65,radius-lanes);
                return max(0,density-float2(.80,.94));
            }
            float roadShoulderOffset(float2 q,float variation,float wide)
            {
                if(variation<=0)return 0;
                float noiseOffset=(noise(q*2.65+41)-.5)*1.6+(noise(q*6.2+73)-.5)*.4;
                return noiseOffset*variation*lerp(.42,.32,wide);
            }
            float buildingRoadCoverage(float2 q,float4 field,float wide,float2 widthOffsets,float bridgeBlend,float variation,float softness,out float edgeField)
            {
                edgeField=-1;
                if(field.b<=0)return 0;
                wide*=field.a;
                float threshold,feather;roadEdgeSettings(q,wide,field.a,softness*(1-bridgeBlend),threshold,feather);
                // B stores distance from the authored edge in map-cell units.
                // Convert it to the common road field scale before thresholding;
                // coarse/fine noise and feather then match the map road at the join.
                float distance=(.5-field.b)*.6;
                float baseline=lerp(.80,.94,wide);
                float density=baseline-distance*lerp(1.1,.7,wide);
                float inset=(lerp(widthOffsets.x,widthOffsets.y,wide)+roadShoulderOffset(q,variation,wide))*field.a*(1-bridgeBlend);
                threshold+=inset;
                edgeField=density-baseline-inset;
                return smoothstep(threshold-feather,threshold+feather,density);
            }
            float roadCoverage(float2 q,float density,float wide,float2 widthOffsets,float variation,float softness,bool traceWheels,out float2 track,out float edgeField)
            {
                // Eroded shoulders use the same map-space field inside and outside
                // villages. Broad variation breaks the stamped outline; fine grain
                // mixes exposed earth and meadow without changing logical road cells.
                // At the broad-road shoulder the union density crosses this
                // threshold about 40% into the outer cell, with authored noise.
                float threshold,feather;roadEdgeSettings(q,wide,1,softness,threshold,feather);
                float inset=lerp(widthOffsets.x,widthOffsets.y,wide);
                float tuning=saturate(inset/.045),baseThreshold=lerp(.80,.94,wide);
                threshold=baseThreshold+inset+(threshold-baseThreshold)*lerp(1,.45,tuning);
                feather*=lerp(1,.65,tuning);
                float shoulderOffset=roadShoulderOffset(q,variation,wide);
                float contour=baseThreshold+inset+shoulderOffset;
                // Leave room below the kernel's flat centre on wide roads, so
                // shoulder variation cannot introduce a second edge inside the road.
                if(variation>0)contour=min(contour,lerp(.915,.985,wide));
                threshold+=contour-baseThreshold-inset;
                float2 cell=floor(q);
                float w=visibleRoad(cell+float2(-1,0)),e=visibleRoad(cell+float2(1,0));
                float n=visibleRoad(cell+float2(0,1)),s=visibleRoad(cell+float2(0,-1));
                bool onRoad=visibleRoad(cell)>.5;
                bool elbow=abs(w+e-1)<.01 && abs(n+s-1)<.01;
                float2 local=q-cell-.5;
                track=0;
                if(traceWheels && onRoad)
                {
                    float horizontal=local.x<0?w:e,vertical=local.y<0?s:n;
                    float count=w+e+n+s;
                    if(n+s<.5)horizontal=1;
                    if(w+e<.5 && n+s>.5)vertical=1;
                    track.x=min(lerp(1,abs(local.y),horizontal),lerp(1,abs(local.x),vertical));
                    // Foot traffic and turning carts disturb the middle of a junction.
                    track.y=count<2.5?1:smoothstep(.12,.43,max(abs(local.x),abs(local.y)));
                    if(wide>.05)
                    {
                        // Two parallel lanes share one centreline between their cells.
                        // At a square end, the next connected cell breaks the axis tie.
                        float h=w+e,v=n+s;
                        if(abs(h-v)<.01)
                        {
                            h+=w*visibleRoad(cell+float2(-2,0))+e*visibleRoad(cell+float2(2,0));
                            v+=s*visibleRoad(cell+float2(0,-2))+n*visibleRoad(cell+float2(0,2));
                        }
                        float doubleTrack=smoothstep(.05,.45,wide);
                        if(abs(h-v)>.01)
                        {
                            float across=h>v?local.y-(n-s)*.5:local.x-(e-w)*.5;
                            track.x=lerp(track.x,abs(across),doubleTrack);
                            track.y=lerp(track.y,1,doubleTrack);
                        }
                        else track.y*=1-doubleTrack;
                    }
                }
                if(wide<.15 && onRoad && elbow)
                {
                    // Use the shared density on tile faces and fade in the
                    // quarter circle inside the elbow. Broad lanes also blend
                    // out the correction as their influence reaches the turn.
                    float2 faceDistance=.5-abs(local);
                    float turnBlend=smoothstep(0,.30,min(faceDistance.x,faceDistance.y))*(1-smoothstep(.01,.15,wide));
                    float2 center=cell+.5+float2(e-w,n-s)*.5;
                    float distance=abs(length(q-center)-.5);
                    float arcDensity=smoothstep(-.65,.65,distance+.5)-smoothstep(-.65,.65,distance-.5);
                    density=lerp(density,arcDensity,turnBlend);
                    if(traceWheels)
                        track.x=lerp(min(abs(local.x),abs(local.y)),distance,smoothstep(0,.16,min(faceDistance.x,faceDistance.y)));
                }
                float taper=roadEndTaper(q);
                track.y*=taper;
                edgeField=density-contour;
                return smoothstep(threshold-feather,threshold+feather,density)*taper;
            }
            float roadCoverage(float2 q,float density)
            {
                float2 unusedTrack;float unusedEdge;
                return roadCoverage(q,density,wideRoadAmount(q),float2(0,0),0,0,false,unusedTrack,unusedEdge);
            }
            float roadVergeCoverage(float2 q,float roadCover,float pixelFootprint)
            {
                float shoulder=smoothstep(.015,.24,roadCover)*(1-smoothstep(.40,.73,roadCover));
                float2 wind=float2(q.x*.94+q.y*.34,q.y*.94-q.x*.34);
                float patches=smoothstep(.39,.77,noise(wind*float2(4.6,10.8)+31)+.18*noise(q*14.3+8));
                float fineScale=1-smoothstep(.022,.08,pixelFootprint);
                float grit=smoothstep(.43,.78,noise(wind*float2(16,39)+19));
                return shoulder*patches*lerp(.63,.27+.73*grit,fineScale);
            }
            float3 wheelWornSand(float3 road,float3 ground,float2 q,float2 track,float width,float strength,float antialias)
            {
                // Paint the ruts in road coordinates so the ground grain stays independent of direction.
                float spacing=min(.115,width*.25);
                float profile=track.x-spacing+(noise(q*8.3)-.5)*.018;
                float filter=max(.008,antialias*.7);
                float groove=(1-smoothstep(.011,.025+filter,abs(profile)))*(.65+.35*noise(q*25+19));
                float ridge=1-smoothstep(.007,.018+filter,abs(profile-.038));
                float detail=track.y*(1-smoothstep(.10,.29,filter));
                float3 worn=lerp(ground,road,.22)+ground*(ridge*.12-groove*.36)*detail;
                return lerp(road,worn,strength);
            }
            float meadowVergeCoverage(float2 q,float roadCover,float antialias)
            {
                // Short blade tips reach into the same feather used by map roads and authored paths.
                // Patch gaps and the inner falloff leave a clean travel lane.
                float shoulder=smoothstep(.12,.42,roadCover)*(1-smoothstep(.59,.91,roadCover));
                float2 field=float2(q.x*42-q.y*12,q.y*19);
                float row=floor(field.y);
                field.x+=hash21(float2(row,17));
                float seed=hash21(floor(field)+51);
                float2 local=frac(field);
                float bladeWidth=lerp(.24,.025,local.y)*lerp(.67,1.38,seed);
                float center=.5+(seed-.5)*.31+(seed-.35)*local.y*.40;
                float blade=1-smoothstep(max(0,bladeWidth-antialias),bladeWidth+antialias,abs(local.x-center));
                blade*=1-smoothstep(.58,.94,local.y+seed*.19);
                float growth=noise(q*5.2+33)+.25*noise(q*15.4+5);
                float patch=smoothstep(.42,.79,growth)*smoothstep(.13,.50,seed);
                return shoulder*blade*patch*.88;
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
