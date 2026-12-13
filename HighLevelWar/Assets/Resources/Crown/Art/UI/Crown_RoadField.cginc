#ifndef CROWN_ROAD_FIELD_INCLUDED
#define CROWN_ROAD_FIELD_INCLUDED
            float hash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y);
            }
            static const float3 identityBrush=float3(1,0,1);
            float2 brushOffset(float2 offset,float3 brush)
            {
                return float2(dot(offset,brush.xy),dot(offset,brush.yz));
            }
            float3 paintedField(sampler2D textureSampler,float2 mapPosition,float3 brush)
            {
                // Overlapping translated patches keep the authored stroke direction.
                // Unlike mirrored UVs, they do not reflect painted strokes into diamonds.
                // Both meadow and water use stable map coordinates, including bridges.
                float2 p=mapPosition/2.8,origin=floor(p),blend=frac(p);
                float2 gradientX=brushOffset(ddx(p),brush)*.32,gradientY=brushOffset(ddy(p),brush)*.32;
                blend=blend*blend*(3-2*blend);
                float3 result=0;
                [unroll] for(int y=0;y<=1;y++)
                [unroll] for(int x=0;x<=1;x++)
                {
                    float2 corner=float2(x,y),patch=origin+corner;
                    float2 phase=float2(hash21(patch+19),hash21(patch+73))-.5;
                    // Coordinates remain inside the source, independent of wrap mode.
                    float2 uv=.5+brushOffset(p-patch,brush)*.32+phase*.28;
                    float weight=(x==0?1-blend.x:blend.x)*(y==0?1-blend.y:blend.y);
                    result+=tex2Dgrad(textureSampler,uv,gradientX,gradientY).rgb*weight;
                }
                return result;
            }
            float3 paintedField(sampler2D textureSampler,float2 mapPosition)
            {
                return paintedField(textureSampler,mapPosition,identityBrush);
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
            void roadEdgeSettings(float2 q,float wide,float roadBlend,float softness,float edgeFeather,float smoothOutline,out float threshold,out float feather)
            {
                float baseline=lerp(.80,.94,wide);
                float smoothFeather=lerp(.055,.025,wide)*lerp(.65,1,roadBlend)*lerp(1,2,softness)*(1+.8*edgeFeather);
                if(smoothOutline>=1)
                {
                    threshold=baseline;
                    feather=smoothFeather;
                    return;
                }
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
                // Softness widens the existing coverage band. Noise leaves short, firm stretches of edge between the soft ones.
                if(edgeFeather>0)
                    feather*=1+edgeFeather*lerp(.15,1.45,smoothstep(.24,.76,noise(q*5.4+39)));
                if(smoothOutline>0)
                {
                    threshold=lerp(threshold,baseline,smoothOutline);
                    feather=lerp(feather,smoothFeather,smoothOutline);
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
            float roadLaneBand(float feather,float pixelFootprint)
            {
                return clamp(max(feather*.52,pixelFootprint*.65),.012,.047);
            }
            float roadLaneHalfWidth(float width,float shoulder,float band)
            {
                return min(width*.5,.498-band+min(0,shoulder));
            }
            float roadShoulderBreakup(float2 q,float amount)
            {
                if(amount<=0)return 0;
                // Larger gaps expose ground between the small eroded patches along the lane edge.
                float islands=smoothstep(.29,.72,noise(q*5.4+19));
                float grit=noise(q*20.7+53)-.5;
                return amount*((islands-.48)*.115+grit*.027);
            }
            float laneShoulder(float2 q,float roughness,float breakup)
            {
                return clamp(roughness*.54+roadShoulderBreakup(q,breakup),-.055,.055);
            }
            void blendLaneCoverage(float laneEdge,float shoulder,float band,float weight,inout float edge,inout float cover)
            {
                float dressedEdge=laneEdge-shoulder;
                cover=lerp(cover,smoothstep(-band,band,dressedEdge),weight);
                edge=lerp(edge,dressedEdge,weight);
            }
            float buildingRoadCoverage(float2 q,float4 field,float halfWidth,float wide,float2 widthOffsets,float bridgeBlend,float variation,float softness,
                float edgeFeather,float smoothOutline,float3 centerline,float shoulderBreakup,out float edgeField)
            {
                edgeField=-1;
                if(field.b<=0)return 0;
                wide*=field.a;
                float joinStrength=centerline.x*(1-smoothstep(.06,.55,wide));
                float threshold,feather;roadEdgeSettings(q,wide,1,softness*(1-bridgeBlend),edgeFeather*(1-bridgeBlend),smoothOutline,threshold,feather);
                // B stores distance from the authored edge in map-cell units.
                // Convert it to the common road field scale before thresholding;
                // coarse/fine noise and feather then match the map road at the join.
                float distance=(.5-field.b)*.6;
                float baseline=lerp(.80,.94,wide);
                // A verge cannot consume both halves of a narrow path. Preserve its
                // authored core and let full-sized shoulders return as the gate widens.
                float edgeScale=smoothstep(.04,.12,halfWidth);
                threshold=lerp(baseline,threshold,edgeScale);
                feather=min(feather,max(centerline.z,.48*halfWidth));
                float density=baseline-distance*lerp(1.1,.7,wide);
                float shoulderOffset=roadShoulderOffset(q,variation,wide)*edgeScale;
                float inset=(lerp(widthOffsets.x,widthOffsets.y,wide)*field.a+shoulderOffset)*(1-bridgeBlend);
                float baseRoughness=threshold-baseline;
                threshold+=inset;
                edgeField=density-baseline-inset;
                float coverage=smoothstep(threshold-feather,threshold+feather,density);
                if(joinStrength>.001)
                {
                    // The raster approach reaches a .24-cell radius at the outer single lane (AddConnection).
                    // Match the rendered lane radius after the authored path widens, keeping the gate's own width.
                    float widthOffset=lerp(widthOffsets.x,widthOffsets.y,wide);
                    float tunedRoughness=baseRoughness*lerp(1,.45,saturate(widthOffset/.045));
                    float tunedFeather=feather*lerp(1,.65,saturate(widthOffset/.045));
                    float shoulder=laneShoulder(q,tunedRoughness+shoulderOffset,shoulderBreakup*edgeScale);
                    float band=roadLaneBand(tunedFeather,centerline.z);
                    float match=roadLaneHalfWidth(centerline.y,shoulder,band)-.24;
                    blendLaneCoverage(-distance+match*field.a,shoulder,band,joinStrength,edgeField,coverage);
                }
                return coverage;
            }
            float2 roadAxisFromNormal(float2 normal)
            {
                // Double-angle encoding represents a lane axis without a sign flip at a tile face.
                float squared=dot(normal,normal);
                return float2(normal.y*normal.y-normal.x*normal.x,-2*normal.x*normal.y)/max(.0001,squared);
            }
            float2 mapRoadAxis(float2 q,float2 local,float4 links,bool elbow,float2 turnCenter,float wide)
            {
                float2 axes=float2(links.x+links.y,links.z+links.w);
                float count=axes.x+axes.y;
                if(elbow)
                    return roadAxisFromNormal(q-turnCenter)*(1-smoothstep(.09,.80,wide));
                if(count>.5 && count<2.5)return float2((axes.x-axes.y)/count,0);
                // Fade directional cues into the center of junctions; each arm matches the adjacent straight cell.
                float2 arm=float2(local.x<0?links.x:links.y,local.y<0?links.w:links.z);
                arm*=smoothstep(.14,.47,abs(local));
                return float2((arm.x-arm.y)/max(1,arm.x+arm.y),0);
            }
            float3 roadTextureBrush(float2 axis,float strength)
            {
                float confidence=length(axis);
                float2 doubledAxis=axis/max(.0001,confidence);
                // Stretch the painted material along the unsigned axis about each sample patch's own origin.
                // The perpendicular scale stays at one, preserving the size of the fine gravel.
                return identityBrush-.28*strength*saturate(confidence)*float3(1+doubledAxis.x,doubledAxis.y,1-doubledAxis.x);
            }
            static const float2 roadSides[4]={float2(-1,0),float2(1,0),float2(0,1),float2(0,-1)};
            static const int bothRoadTurnSides=4;
            float4 roadLinksAt(float2 cell)
            {
                return float4(visibleRoad(cell+roadSides[0]),visibleRoad(cell+roadSides[1]),
                    visibleRoad(cell+roadSides[2]),visibleRoad(cell+roadSides[3]));
            }
            float2 roadLinkSum(float4 links)
            {
                return float2(links.y-links.x,links.z-links.w);
            }
            int roadShapeAt(float2 cell)
            {
                float4 tag=tex2D(_WetCells,(cell+.5)/_MapSize.xy);
                return tag.b>.02 && tag.b<.55 && tag.g<.10?(int)round(tag.g*255):0;
            }
            float roadSpurAt(float2 cell)
            {
                return roadShapeAt(cell)&1;
            }
            float roadCurveDistance(float2 q,float2 a,float2 c,float2 d,float2 b,int segments,out float2 axis)
            {
                float best=2,bestT=0;
                float2 previous=a;
                float interval=rcp((float)segments);
                [loop]for(int step=1;step<=segments;step++)
                {
                    float t=step*interval,s=1-t;
                    float2 next=s*s*s*a+3*s*s*t*c+3*s*t*t*d+t*t*t*b;
                    float2 segment=next-previous;
                    float along=saturate(dot(q-previous,segment)/max(.00001,dot(segment,segment)));
                    float distance=length(q-previous-segment*along);
                    if(distance<best){best=distance;bestT=(step-1+along)*interval;}
                    previous=next;
                }
                float remaining=1-bestT;
                float2 tangent=remaining*remaining*(c-a)+2*remaining*bestT*(d-c)+bestT*bestT*(b-d);
                axis=roadAxisFromNormal(float2(tangent.y,-tangent.x));
                return best;
            }
            float roadTurnPairDistance(float2 q,float2 from,float2 to,float2 forward,out float2 axis)
            {
                float2 sideways=float2(-forward.y,forward.x);
                float2 span=to-from,relative=q-from;
                float run=max(.01,dot(span,forward)),shift=dot(span,sideways);
                float along=dot(relative,forward),t=saturate(along/run);
                float eased=t*t*(3-2*t),slope=shift*6*t*(1-t)/run;
                float across=dot(relative,sideways)-shift*eased;
                axis=roadAxisFromNormal(sideways-forward*slope);
                return length(float2(along-run*t,across*rsqrt(1+slope*slope)));
            }
            float chainedTurnDistance(float2 local,float2 turn,int pairedSide,out float2 axis)
            {
                float2 from=float2(turn.x,0),to=float2(0,turn.y);
                float2 diagonal=normalize(to-from);
                if(pairedSide==bothRoadTurnSides)
                {
                    float2 normal=float2(-diagonal.y,diagonal.x);
                    axis=roadAxisFromNormal(normal);
                    return abs(dot(local-from,normal));
                }

                bool pairedAcrossX=pairedSide<2;
                float2 start=pairedAcrossX?to:from,end=pairedAcrossX?from:to;
                float2 forward=-2*start,sideways=float2(-forward.y,forward.x);
                float2 relative=local-start;
                float along=dot(relative,forward),shift=dot(end-start,sideways);
                // Match the perpendicular tangent at the single turn's outer face
                // and the diagonal tangent at the shared face of the long run.
                float t=saturate(2*along);
                float slope=shift*t*(8-6*t);
                float across=dot(relative,sideways)-shift*t*t*(2-t);
                across-=slope*max(0,along-.5);
                axis=roadAxisFromNormal(sideways-forward*slope);
                return abs(across)*rsqrt(1+slope*slope);
            }
            float extendedTurnDistance(float2 local,int tag,out float2 axis)
            {
                if(tag<=64)
                {
                    // Each cell of the paired bend reconstructs the same endpoints.
                    int spanTag=tag-1;
                    float2 run=roadSides[spanTag&3];
                    float2 entry=float2(-run.y,run.x)*((spanTag&4)!=0?1:-1);
                    float2 from=entry*.5-run*((spanTag>>3)&3);
                    float2 to=from+run*(2+(spanTag>>5))-entry;
                    // Hold the outer face tangent for longer before leaning into
                    // the shared span. Both shoulders follow the same cubic.
                    return roadCurveDistance(local,from,from-entry*.72,to+entry*.72,to,12,axis);
                }

                bool oneApproach=tag>=77;
                int cornerTag=tag-(oneApproach?77:65);
                float2 quadrant=float2((cornerTag&1)!=0?1:-1,(cornerTag&2)!=0?1:-1);
                const float radius=.82;
                float2 radii=radius;
                int approach=cornerTag>>2;
                if(oneApproach)
                {
                    bool extendY=(cornerTag&8)!=0;
                    radii=extendY?float2(.5,radius):float2(radius,.5);
                    if((cornerTag&4)!=0)approach=extendY?2:1;
                    else approach=0;
                }
                float2 relative=local*quadrant+float2(approach==1?1:0,approach==2?1:0);
                if(relative.x>=radii.x)
                {
                    axis=float2(1,0);
                    return abs(relative.y);
                }
                if(relative.y>=radii.y)
                {
                    axis=float2(-1,0);
                    return abs(relative.x);
                }
                float2 ellipse=relative/radii-1;
                float2 normal=ellipse/radii;
                axis=roadAxisFromNormal(normal*quadrant);
                float radial=length(ellipse);
                return abs(radial-1)*radial/max(.001,length(normal));
            }
            float centerlineRoadEdge(float2 cell,float2 local,float4 links,bool elbow,float2 turnCenter,float halfWidth,float spurReduction,
                float smoothPairs,out float centerDistance,out float2 compoundAxis)
            {
                int shape=spurReduction>0 || smoothPairs>.001?roadShapeAt(cell):0;
                float spur=spurReduction>0?(shape&1):0;
                halfWidth*=1-spurReduction*spur;
                compoundAxis=0;
                if(elbow)
                {
                    // A quarter circle meets both connected face centers tangentially.
                    centerDistance=abs(length(local-turnCenter)-.5);
                    int pair=(shape>>2)-1,side=clamp(pair,0,3);
                    [branch]if(smoothPairs>.001 && pair>=0)
                    {
                        float curved=centerDistance;
                        if(pair==bothRoadTurnSides)
                            curved=chainedTurnDistance(local,turnCenter,pair,compoundAxis);
                        else if(links[side]>.5 && visibleRoad(cell+roadSides[side])>.5)
                        {
                            float2 mate=roadSides[side];
                            if((roadShapeAt(cell+mate)>>2)-1==bothRoadTurnSides)
                                curved=chainedTurnDistance(local,turnCenter,pair,compoundAxis);
                            else
                            {
                                float2 exit=roadLinkSum(links)-mate;
                                curved=roadTurnPairDistance(local,exit*.5,mate-exit*.5,-exit,compoundAxis);
                            }
                        }
                        centerDistance=lerp(centerDistance,curved,smoothPairs);
                        compoundAxis*=smoothPairs;
                    }
                    return halfWidth-centerDistance;
                }
                float count=dot(links,1);
                if(count<.5)
                {
                    centerDistance=length(float2(max(0,abs(local.x)-.20),local.y));
                    return halfWidth*.58-centerDistance;
                }
                float4 spurLinks=0;
                if(spurReduction>0 && spur==0)
                {
                    [unroll]for(int side=0;side<4;side++)
                        if(links[side]>.5)spurLinks[side]=roadSpurAt(cell+roadSides[side]);
                }
                [branch]if(count>2.5 && count<3.5 && dot(spurLinks,1)>.5)
                {
                    float2 turn=roadLinkSum(links-spurLinks)*.5;
                    if(dot(turn,turn)>.4)
                    {
                        // Keep the two main arms in one bend. The narrow arm meets its tangent inside the tile.
                        float2 branch=roadLinkSum(spurLinks),arcDirection=normalize(turn);
                        float2 from=branch*.5,join=turn-arcDirection*.5;
                        float2 tangent=float2(-arcDirection.y,arcDirection.x);
                        tangent*=dot(join-from,tangent)<0?-1:1;
                        float2 branchAxis;
                        float trail=roadCurveDistance(local,from,from-branch*.28,join-tangent*.16,join,6,branchAxis);
                        float trunk=abs(length(local-turn)-.5);
                        centerDistance=min(trunk,trail);
                        float mainEdge=halfWidth-trunk,trailEdge=halfWidth*(1-spurReduction)-trail;
                        compoundAxis=lerp(branchAxis,roadAxisFromNormal(local-turn),smoothstep(-.11,.11,mainEdge-trailEdge));
                        return max(mainEdge,trailEdge);
                    }
                }
                float edge=-1;
                centerDistance=1;
                [unroll]for(int side=0;side<4;side++)
                {
                    if(links[side]<.5)continue;
                    float2 direction=roadSides[side];
                    float along=clamp(dot(local,direction),0,.5);
                    float distance=length(local-along*direction);
                    bool branch=count==3 && links[side^1]<.5;
                    // At the shared face every arm has the same lane width as the adjacent cell.
                    float tipWidth=count==1?.62:branch?.69:1;
                    float width=halfWidth*lerp(tipWidth,1,smoothstep(.04,.44,along));
                    if(spurLinks[side]>.5)
                        width=halfWidth*(1-spurReduction);
                    centerDistance=min(centerDistance,distance);
                    edge=max(edge,width-distance);
                }
                return edge;
            }
            float roadCoverage(float2 q,float density,float wide,float2 widthOffsets,float variation,float softness,float edgeFeather,float smoothOutline,
                float3 centerline,float4 laneDetails,bool traceWheels,bool traceDirection,bool traceCenterWear,
                out float2 track,out float edgeField,out float2 axis,out float centerDistance,out float paintHalfWidth)
            {
                // Eroded shoulders use the same map-space field inside and outside
                // villages. Broad variation breaks the stamped outline; fine grain
                // mixes exposed earth and meadow without changing logical road cells.
                // At the broad-road shoulder the union density crosses this
                // threshold about 40% into the outer cell, with authored noise.
                float threshold,feather;roadEdgeSettings(q,wide,1,softness,edgeFeather,smoothOutline,threshold,feather);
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
                axis=0;
                centerDistance=-1;
                paintHalfWidth=max(.025,centerline.y*.5);
                float wideDirection=0,wideDirectionWeight=0;
                if((traceWheels || traceCenterWear) && onRoad)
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
                            if(traceCenterWear)
                            {
                                wideDirection=h>v?1:-1;
                                wideDirectionWeight=doubleTrack;
                            }
                        }
                        else track.y*=1-doubleTrack;
                    }
                    if(traceCenterWear)centerDistance=track.x;
                }
                float2 turnCenter=cell+.5+float2(e-w,n-s)*.5;
                if(wide<.15 && onRoad && elbow)
                {
                    // Use the shared density on tile faces and fade in the
                    // quarter circle inside the elbow. Broad lanes also blend
                    // out the correction as their influence reaches the turn.
                    float2 faceDistance=.5-abs(local);
                    float turnBlend=smoothstep(0,.30,min(faceDistance.x,faceDistance.y))*(1-smoothstep(.01,.15,wide));
                    float distance=abs(length(q-turnCenter)-.5);
                    float arcDensity=smoothstep(-.65,.65,distance+.5)-smoothstep(-.65,.65,distance-.5);
                    density=lerp(density,arcDensity,turnBlend);
                    if(traceWheels)
                        track.x=lerp(min(abs(local.x),abs(local.y)),distance,smoothstep(0,.16,min(faceDistance.x,faceDistance.y)));
                    if(traceCenterWear)
                        centerDistance=lerp(distance,centerDistance,smoothstep(.05,.15,wide));
                }
                float taper=roadEndTaper(q);
                track.y*=taper;
                if(traceDirection && onRoad)
                    axis=taper*lerp(mapRoadAxis(q,local,float4(w,e,n,s),elbow,turnCenter,wide),float2(wideDirection,0),wideDirectionWeight);
                edgeField=density-contour;
                float coverage=smoothstep(threshold-feather,threshold+feather,density)*taper;
                // A full 2×2 road block uses the merged wide-road field and its existing approaches.
                float centerWeight=centerline.x*(1-smoothstep(.06,.55,wide));
                [branch]if(centerWeight>.001)
                {
                    float shoulder=laneShoulder(q,threshold-baseThreshold-inset,laneDetails.z);
                    float band=roadLaneBand(feather,centerline.z);
                    float laneEdge=-.25;
                    float2 lanePoint=q;
                    if(laneDetails.y>0)
                        lanePoint+=(float2(noise(q*.64+23),noise(q*.62+61))-.5)*laneDetails.y;
                    float2 laneCell=floor(lanePoint);
                    if(visibleRoad(laneCell)>.5)
                    {
                        float4 laneLinks=all(cell==laneCell)?float4(w,e,n,s):roadLinksAt(laneCell);
                        float2 turn=roadLinkSum(laneLinks)*.5;
                        bool laneElbow=abs(turn.x)>.25 && abs(turn.y)>.25 && dot(laneLinks,1)<2.5;
                        float2 laneLocal=lanePoint-laneCell-.5,compoundAxis;
                        // Leave room for the full shoulder band at the unconnected faces of a single lane.
                        float halfWidth=roadLaneHalfWidth(centerline.y,shoulder,band);
                        float reduction=max(0,laneDetails.x);
                        float shapedDistance;
                        laneEdge=centerlineRoadEdge(laneCell,laneLocal,laneLinks,laneElbow,turn,halfWidth,reduction,laneDetails.w,shapedDistance,compoundAxis);
                        // Keep artwork proportional to the lane taper before edge erosion perturbs its silhouette.
                        paintHalfWidth=lerp(paintHalfWidth,max(.025,laneEdge+shapedDistance),centerWeight);
                        [branch]if(laneDetails.w>.001)
                        {
                            int curve=(int)round(tex2D(_WetCells,(laneCell+.5)/_MapSize.xy).r*255);
                            [branch]if(curve>0 && curve<=92)
                            {
                                float2 longAxis;
                                float easedDistance=extendedTurnDistance(laneLocal,curve,longAxis);
                                laneEdge+=(shapedDistance-easedDistance)*laneDetails.w;
                                shapedDistance=lerp(shapedDistance,easedDistance,laneDetails.w);
                                compoundAxis=lerp(compoundAxis,longAxis,laneDetails.w);
                            }
                        }
                        centerDistance=centerDistance<0?shapedDistance:lerp(centerDistance,shapedDistance,centerWeight);
                        if(traceDirection && (laneDetails.y>0 || laneDetails.w>0 || reduction>0))
                        {
                            float2 curveAxis=mapRoadAxis(lanePoint,laneLocal,laneLinks,laneElbow,laneCell+.5+turn,wide);
                            axis=lerp(curveAxis,compoundAxis,saturate(length(compoundAxis)));
                        }
                    }
                    blendLaneCoverage(laneEdge,shoulder,band,centerWeight,edgeField,coverage);
                }
                return coverage;
            }
            float roadCoverage(float2 q,float density)
            {
                float2 unusedTrack,unusedAxis;float unusedEdge,unusedDistance,unusedWidth;
                return roadCoverage(q,density,wideRoadAmount(q),float2(0,0),0,0,0,0,0,0,false,false,false,unusedTrack,unusedEdge,unusedAxis,unusedDistance,unusedWidth);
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
            float3 roadSurface(float2 mapPosition,float3 roadMaterials,float3 brush)
            {
                // Read the earth strip as a two-dimensional painting. A noisy V
                // coordinate formerly stretched a few texel rows into cloudy bands.
                // Compensate for the strip's 1:5 aspect so strokes are not squashed.
                float2 density=float2(3,15);
                float2 p=mapPosition*density/2.8,origin=floor(p),blend=frac(p);
                float2 gradientX=brushOffset(ddx(p)/density,brush)*density*float2(.32,.064);
                float2 gradientY=brushOffset(ddy(p)/density,brush)*density*float2(.32,.064);
                blend=blend*blend*(3-2*blend);
                float3 earth=0;
                [unroll] for(int y=0;y<=1;y++)
                [unroll] for(int x=0;x<=1;x++)
                {
                    float2 corner=float2(x,y),patch=origin+corner;
                    float2 phase=float2(hash21(patch+19),hash21(patch+73))-.5;
                    float2 uv=.5+brushOffset((p-patch)/density,brush)*density*.32+phase*.28;
                    uv.y=.5+(uv.y-.5)*.2;
                    float weight=(x==0?1-blend.x:blend.x)*(y==0?1-blend.y:blend.y);
                    earth+=tex2Dgrad(_RoadDirtTex,uv,gradientX,gradientY).rgb*weight;
                }
                // Keep the artist's grain; repeated procedural light/dark blobs
                // obscure small painted stones at the tactical camera distance.
                float3 sand=earth*.87*roadMaterials.x;
                sand+=paintedField(_RoadGravelTex,mapPosition*2,brush)*1.05*roadMaterials.y;
                sand+=paintedField(_RoadCobbleTex,mapPosition*2,brush)*1.05*roadMaterials.z;
                return sand;
            }
#endif
