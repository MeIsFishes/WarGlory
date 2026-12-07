Shader "Crown/TerrainSurface"
{
    Properties
    {
        _CrownUvRect ("Sprite UV rectangle", Vector) = (0,0,1,1)
        [PerRendererData] _MainTex ("Authored terrain", 2D) = "white" {}
        _GroundTex ("Continuous meadow", 2D) = "white" {}
        _ShoalTex ("Shallow water material", 2D) = "white" {}
        _BridgeTex ("Bridge masonry detail", 2D) = "white" {}
        _WaterTex ("Water below bridge", 2D) = "white" {}
        _BuildingRoads ("Generated building roads", 2D) = "black" {}
        _RoadDirtTex ("Road earth", 2D) = "white" {}
        _RoadGravelTex ("Road gravel", 2D) = "white" {}
        _RoadCobbleTex ("Road paving", 2D) = "white" {}
        _RockTex ("Mountain and hill atlas (2 by 2)", 2D) = "black" {}
        _WetCells ("Derived water topology", 2D) = "black" {}
        _ForestSurface ("Cached individual forest", 2D) = "black" {}
        _MeadowSurface ("Cached authored meadow templates", 2D) = "black" {}
        _ForestOpacity ("Forest contribution",Float)=1
        _RockOpacity ("Baked rock contribution",Float)=1
        _RockOnly ("Draw isolated rock quad",Float)=0
        _BakedSurface ("Cached continuous terrain", 2D) = "black" {}
        _UseBakedSurface ("Use cached terrain", Float) = 0
        [HideInInspector] _UseFactionTransition ("Blend terrain caches", Float) = 0
        [HideInInspector] _FactionSourceSurface ("Preserved terrain", 2D) = "black" {}
        [HideInInspector] _FactionFromCells ("Source weights", 2D) = "black" {}
        [HideInInspector] _FactionToCells ("Target weights", 2D) = "black" {}
        _FactionCells ("Derived faction ownership", 2D) = "black" {}
        _BorderCells ("Derived player edges", 2D) = "black" {}
        _BorderFromCells ("Source player edges", 2D) = "black" {}
        _BorderToCells ("Target player edges", 2D) = "black" {}
        _FactionTextures ("Faction texture palette", 2DArray) = "" {}
        _MapSize ("Map cells", Vector) = (1,1,0,0)
        _PreviewCell ("Editor cell (xy, unused, enabled)", Vector) = (0,0,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma require 2darray
            #pragma editor_sync_compilation
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            float4 _CrownUvRect;
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; float2 map:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex,_GroundTex,_WaterTex,_RockTex,_WetCells;
            sampler2D _BuildingRoads;
            UNITY_DECLARE_TEX2D(_BakedSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionSourceSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_MeadowSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionFromCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionToCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BorderCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BorderFromCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BorderToCells);
            float4 _FactionEdgeStyles[5];
            float4 _NeutralEdgeStyle;
            float _NeutralBorderLayer;
            float4 _FactionBorderLayers;
            float _ExtraFactionBorderLayer;
            float _FactionMeadowSuppression[6];
            float4 _FactionRoadStyles[6];
            float4 _FactionRoadCompaction[6];
            float _FactionSandVerge[6];
            float4 _PlayerFactions[2];
            sampler2D _ForestSurface;
            float _UseFactionTransition;
            float _UseBakedSurface;
            float _ForestOpacity;
            float _RockOpacity,_RockOnly;
            sampler2D _RoadDirtTex,_RoadGravelTex,_RoadCobbleTex,_ShoalTex,_BridgeTex;
            float4 _MapSize;
            float4 _PreviewCell;
            fixed4 _Color,_TextureSampleAdd;
            float4 _ClipRect;
            float4x4 _WorldToMap;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xy;o.uv=v.uv*_CrownUvRect.zw+_CrownUvRect.xy;o.color=v.color*_Color;
                o.map=mul(_WorldToMap,mul(unity_ObjectToWorld,v.vertex)).xy/48;
                return o;
            }
            #include "Crown_RoadField.cginc"
            #include "Crown_FactionTerrain.cginc"
            float4 tagAt(float2 cell) { return tex2D(_WetCells,(cell+.5)/_MapSize.xy); }
            float wet(float2 cell) { return step(.5,tagAt(cell).r); }
            float courtyard(float2 cell)
            {
                if(any(cell<0) || any(cell>=_MapSize.xy))return 0;
                float tag=tagAt(cell).a;return step(.04,tag)*(1-step(.08,tag));
            }
            float4 edgeStyle(FactionWeights weights)
            {
                float4 style=float4(.20,.36,0,0)*saturate(1-dot(weights.packed,1)-weights.extra);
                [unroll]for(int n=0;n<4;n++)style+=_FactionEdgeStyles[n]*weights.packed[n];
                style+=_FactionEdgeStyles[4]*weights.extra;
                return style;
            }
            float3 snowRelief(float3 snow,float2 q,float grainVisibility)
            {
                float drift=noise(q*1.35+21),ridge=noise(q*4.2+8);
                float2 wind=float2(q.x*8+q.y*5,q.y*18-q.x*7);
                float ripple=noise(wind+ridge*.65+37)-.5;
                float grain=noise(q*27+71)-.5;
                float relief=grainVisibility*(.070*ripple+.032*grain);
                return snow*lerp(float3(.86,.90,.96),float3(1.01,1.015,1.02),smoothstep(.18,.8,drift))
                    +float3(.025,.028,.035)*(ridge-.5)+float3(.94,.98,1.07)*relief;
            }
            float4 borderTexture(int faction,float across,float along,float lod)
            {
                float layer=faction<0?_NeutralBorderLayer:(faction==4?_ExtraFactionBorderLayer:_FactionBorderLayers[faction&3]);
                if(layer<0)return 0;
                // Overlap translated phases so the authored end edges cannot make a repeat seam.
                float v=frac(along*.25);
                float blend=1-smoothstep(.20,.45,abs(v-.5));
                float4 a=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(clamp(across,.002,.998),clamp(v,.002,.998),layer),lod);
                float4 b=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(clamp(across,.002,.998),clamp(frac(v+.5),.002,.998),layer),lod);
                a.rgb*=a.a;b.rgb*=b.a;float4 result=lerp(b,a,blend);
                return float4(result.rgb/max(.0001,result.a),result.a);
            }
            void playerTerritory(float2 q,out int winner,out int runner,out float margin,out float active,out float2 scoreGradient)
            {
                float best=-1,second=-1;winner=8;runner=8;float2 bestGradient=0,secondGradient=0;scoreGradient=0;
                [loop]for(int group=0;group<3;group++)
                {
                    float2 uv=(clamp(q,.5,_MapSize.xy-.5)/_MapSize.xy+float2(0,group))/float2(1,3);
                    float2 halfStep=.5/(_MapSize.xy*float2(1,3));
                    float2 low=float2(.5/_MapSize.x,(group+.5/_MapSize.y)/3);
                    float2 high=float2(1-.5/_MapSize.x,(group+1-.5/_MapSize.y)/3);
                    float4 scores=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BorderCells,_FactionTextures,uv,0);
                    // Smooth central differences keep the border frame continuous across grid intervals.
                    float4 scoreDx=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BorderCells,_FactionTextures,min(uv+float2(halfStep.x,0),high),0)
                        -UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BorderCells,_FactionTextures,max(uv-float2(halfStep.x,0),low),0);
                    float4 scoreDy=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BorderCells,_FactionTextures,min(uv+float2(0,halfStep.y),high),0)
                        -UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BorderCells,_FactionTextures,max(uv-float2(0,halfStep.y),low),0);
                    [loop]for(int channel=0;channel<4;channel++)
                    {
                        int player=group*4+channel;if(player>8)continue;
                        float score=scores[channel];
                        if(score>best){second=best;runner=winner;secondGradient=bestGradient;best=score;winner=player;bestGradient=float2(scoreDx[channel],scoreDy[channel]);}
                        else if(score>second){second=score;runner=player;secondGradient=float2(scoreDx[channel],scoreDy[channel]);}
                    }
                }
                margin=max(0,best-second);scoreGradient=bestGradient-secondGradient;active=step(.001,best)*step(.00001,second);
            }
            int playerFaction(int player)
            {return player<8?(int)_PlayerFactions[player<4?0:1][player&3]:-1;}
            FactionWeights factionPairWeights(int first,int second,float firstWeight)
            {
                FactionWeights weights;
                weights.packed=float4(first==0,first==1,first==2,first==3)*firstWeight;
                weights.packed+=float4(second==0,second==1,second==2,second==3)*(1-firstWeight);
                weights.extra=(first==4?firstWeight:0)+(second==4?1-firstWeight:0);
                return weights;
            }
            FactionWeights playerTerrainWeights(float2 q,out float4 roadStyle,out FactionWeights roadWeights)
            {
                int winner,runner;float margin,active;float2 gradient;
                playerTerritory(q,winner,runner,margin,active,gradient);
                float a=.5+.5*smoothstep(0,max(.0001,abs(gradient.x)*fwidth(q.x)+abs(gradient.y)*fwidth(q.y)),margin);
                int first=playerFaction(winner),second=playerFaction(runner);
                float4 firstStyle=_FactionRoadStyles[first<0?5:first],secondStyle=_FactionRoadStyles[second<0?5:second];
                float halfBlend=max(firstStyle.w,secondStyle.w)*.5;
                // The two profiles meet halfway on the same influence contour as the ground.
                // World-space distance makes the taper independent of pixel density and cell faces.
                float distance=margin/max(.00001,length(gradient));
                float roadWeight=halfBlend>0?.5+.5*smoothstep(0,halfBlend,distance):a;
                roadStyle=lerp(secondStyle,firstStyle,roadWeight);
                roadWeights=factionPairWeights(first,second,roadWeight);
                return factionPairWeights(first,second,a);
            }
            float3 borderDressing(float3 color,float2 q,float road,float wetness,float deck)
            {
                int winner=8,runner=8;float margin=0,active=0;float2 scoreGradient=0;playerTerritory(q,winner,runner,margin,active,scoreGradient);
                float2 gradient=scoreGradient;
                float distance=abs(margin)/max(.00001,length(gradient));
                int faction=playerFaction(winner);
                float4 style=faction<0?_NeutralEdgeStyle:_FactionEdgeStyles[max(0,faction)];float width=max(.001,style.x);
                float dry=(1-wetness)*(1-deck)*(1-smoothstep(.04,.30,road));
                float lod=factionLod(ddx(q)/float2(width*2,4),ddy(q)/float2(width*2,4));
                [branch]if(active<.5 || distance>width || dry<.001)return color;
                float across=lerp(.5+distance/(width*2),.85-distance/width*.5,style.w);
                float horizontal=abs(gradient.y)/max(.00001,abs(gradient.x)+abs(gradient.y));
                float4 border=lerp(borderTexture(faction,across,q.y,lod),borderTexture(faction,across,q.x,lod),horizontal);
                float2 outward=-gradient/max(.00001,length(gradient));
                border.rgb*=lerp(1,1+dot(outward,normalize(float2(-1,1)))*.12,style.w);
                float patch=lerp(.65,1,smoothstep(.24,.65,noise(q*3.7+33)));
                float coverage=(1-smoothstep(width*.65,width,distance))*dry*style.y*patch;
                return lerp(color,border.rgb,border.a*coverage);
            }
            float boxDistance(float2 samplePosition,float2 center,float2 halfSize)
            {
                float2 d=abs(samplePosition-center)-halfSize;return length(max(d,0))+min(max(d.x,d.y),0);
            }
            float bridgeDistance(float2 q)
            {
                float coverage=0;float2 cell=floor(q);
                [unroll] for(int y=-1;y<=1;y++)
                [unroll] for(int x=-1;x<=1;x++)
                {
                    float2 origin=cell+float2(x,y);
                    if(any(origin<0) || any(origin>=_MapSize.xy))continue;
                    float4 tag=tagAt(origin);if(tag.b<.9)continue;
                    // Integrate complete cells. Shared borders and four-cell junctions
                    // have coverage one, so they cannot become deck edges or rail seams.
                    float2 weight=smoothstep(-.06,.06,q-origin)-smoothstep(-.06,.06,q-origin-1);
                    coverage+=weight.x*weight.y;
                }
                return (.5-coverage)*.12;
            }
            float bridgeApproachBlend(float2 q)
            {
                float distance=2;float2 cell=floor(q);
                [loop]for(int y=-2;y<=2;y++)
                [loop]for(int x=-2;x<=2;x++)
                {
                    float2 bridge=cell+float2(x,y);
                    if(any(bridge<0) || any(bridge>=_MapSize.xy) || tagAt(bridge).b<.9)continue;
                    distance=min(distance,length(max(abs(q-bridge-.5)-.5,0)));
                }
                return 1-smoothstep(.08,1.4,distance);
            }
            float2 mapGradient(float field,float2 mapDx,float2 mapDy)
            {
                float determinant=mapDx.x*mapDy.y-mapDx.y*mapDy.x;
                float dx=ddx(field),dy=ddy(field);
                return float2(dx*mapDy.y-dy*mapDx.y,dy*mapDx.x-dx*mapDy.x)*
                    (sign(determinant)/max(.000001,abs(determinant)));
            }
            // Only bridge/water boundaries get rails. Shared deck cells and dry
            // landings stay open, including elbows, crossings and wide bridges.
            float2 bridgeRail(float2 q)
            {
                float2 cell=floor(q),f=frac(q);
                if(tagAt(cell).b<.9)return float2(0,0);
                float distance=1,along=0;
                [unroll]for(int edge=0;edge<4;edge++)
                {
                    float2 direction=edge==0?float2(-1,0):edge==1?float2(1,0):edge==2?float2(0,-1):float2(0,1);
                    float4 neighbour=tagAt(cell+direction);
                    if(neighbour.r<.5 || neighbour.b>.9)continue;
                    float d=edge==0?f.x:edge==1?1-f.x:edge==2?f.y:1-f.y;
                    if(d<distance){distance=d;along=edge<2?q.y:q.x;}
                }
                float beam=1-smoothstep(.035,.055,abs(distance-.095));
                float post=(1-smoothstep(.04,.06,abs(frac(along*2)-.5)))*(1-smoothstep(.16,.19,distance));
                float highlight=1-smoothstep(.012,.025,abs(distance-.07));
                return float2(max(beam,post),highlight);
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 q=i.map+_MapSize.xy*.5;
                if(_RockOnly>.5)
                {
                    float2 origin=round(q-(i.uv-.5)*1.3-.5);
                    float tag=tagAt(origin).g;
                    bool highRock=tag>.27 && tag<.33;
                    float variant=floor((tag*255-(highRock?64:128))/8+.5)-1;
                    float2 uv=(float2(variant,highRock?1:0)+clamp(i.uv,.002,.998))*.5;
                    float2 dx=ddx(q)/(1.3*2),dy=ddy(q)/(1.3*2);
                    fixed4 rock=tex2Dgrad(_RockTex,uv,dx,dy);
                    return factionObject(rock,uv,highRock?4:3,foliageFactionWeights(origin),dx,dy)*i.color;
                }
                if(_PreviewCell.w>.5){q=_PreviewCell.xy+i.uv*(_PreviewCell.w>1.5?_MapSize.xy:float2(1,1));i.map=q-_MapSize.xy*.5;}
                [branch] if(_UseBakedSurface>.5)
                {
                    float2 uv=q/_MapSize.xy;
                    fixed4 cached=UNITY_SAMPLE_TEX2D(_BakedSurface,uv);
                    [branch] if(_UseFactionTransition>.5)
                    {
                        float2 drift=float2(noise(q*2.1+13),noise(q*2.1+57))-.5;
                        float2 cellUv=(q+drift*.16)/_MapSize.xy;
                        float4 from=UNITY_SAMPLE_TEX2D_SAMPLER(_FactionFromCells,_FactionTextures,cellUv);
                        float4 to=UNITY_SAMPLE_TEX2D_SAMPLER(_FactionToCells,_FactionTextures,cellUv);
                        float4 current=UNITY_SAMPLE_TEX2D_SAMPLER(_FactionCells,_FactionTextures,cellUv);
                        float4 delta=to-from;
                        float magnitude=dot(delta,delta);
                        float numerator=dot(current-from,delta),total=magnitude;
                        [loop]for(int group=0;group<3;group++)
                        {
                            float2 fieldUv=(clamp(q,.5,_MapSize.xy-.5)/_MapSize.xy+float2(0,group))/float2(1,3);
                            float4 borderFrom=UNITY_SAMPLE_TEX2D_SAMPLER(_BorderFromCells,_FactionTextures,fieldUv);
                            float4 borderTo=UNITY_SAMPLE_TEX2D_SAMPLER(_BorderToCells,_FactionTextures,fieldUv);
                            float4 borderCurrent=UNITY_SAMPLE_TEX2D_SAMPLER(_BorderCells,_FactionTextures,fieldUv);
                            float4 borderDelta=borderTo-borderFrom;
                            total+=dot(borderDelta,borderDelta);numerator+=dot(borderCurrent-borderFrom,borderDelta);
                        }
                        float progress=total>.00001?saturate(numerator/total):1;
                        cached=lerp(UNITY_SAMPLE_TEX2D_SAMPLER(_FactionSourceSurface,_BakedSurface,uv),cached,progress);
                    }
                    cached*=i.color;
                    #ifdef UNITY_UI_CLIP_RECT
                    cached.a*=UnityGet2DClipping(i.local,_ClipRect);
                    #endif
                    #ifdef UNITY_UI_ALPHACLIP
                    clip(cached.a-.001);
                    #endif
                    return cached;
                }
                float2 cell=floor(q),f=frac(q);float4 topology=tagAt(cell);
                fixed3 baseGround=paintedField(_GroundTex,i.map*2.8);
                float4 roadStyle;
                FactionWeights roadWeights,factionBlend=playerTerrainWeights(q,roadStyle,roadWeights);
                fixed3 ground=factionField(baseGround,i.map*2.8,0,factionBlend);
                float snowAmount=edgeStyle(factionBlend).w;
                float2 mapDx=ddx(q),mapDy=ddy(q);
                float pixelFootprint=max(length(mapDx),length(mapDy));
                float grainVisibility=1-smoothstep(.035,.075,pixelFootprint);
                if(snowAmount>0)ground=lerp(ground,snowRelief(ground,q,grainVisibility),snowAmount);
                fixed4 source=fixed4(ground,1);
                // All receiving cells evaluate one continuous wetness field. Deep/shallow
                // water, banks and dry land cannot choose unrelated textures at a grid edge.
                float wetness=0,shallow=0;
                [unroll] for(int wy=-1;wy<=1;wy++)
                [unroll] for(int wx=-1;wx<=1;wx++)
                {
                    float2 origin=cell+float2(wx,wy);
                    float2 weight=smoothstep(-.28,.28,q-origin)-smoothstep(-.28,.28,q-origin-1);
                    float4 tag=tagAt(origin);float w=weight.x*weight.y;
                    wetness+=w*step(.5,tag.r);shallow+=w*step(.5,tag.r)*(1-step(.9,tag.r));
                }
                float boundary=wetness+(noise(q*8.1)-.5)*.075;
                float waterCover=smoothstep(.38,.62,boundary);
                float bankCover=smoothstep(.20,.38,boundary)*(1-smoothstep(.56,.74,boundary));
                fixed3 river=paintedField(_WaterTex,i.map*3);
                fixed3 shoal=paintedField(_ShoalTex,i.map*3);
                river=factionField(river,i.map*3,6,factionBlend);
                shoal=factionField(shoal,i.map*3,5,factionBlend);
                river=lerp(river,shoal,smoothstep(0,1,shallow));
                source.rgb=lerp(ground,river,waterCover);
                fixed3 bank=paintedField(_RoadGravelTex,i.map*2.2)*.77;
                source.rgb=lerp(source.rgb,bank,bankCover*.8);
                // The ground template cache shares meadow and road sprites. Their cell type sets the layer.
                fixed4 groundProps=UNITY_SAMPLE_TEX2D_SAMPLER(_MeadowSurface,_FactionTextures,q/_MapSize.xy);
                bool roadTile=topology.b>.02 && topology.b<.55;
                if(!roadTile)source.rgb=groundProps.rgb+source.rgb*(1-groundProps.a);
                FactionWeights compacted;
                float neutralWeight=saturate(1-dot(roadWeights.packed,1)-roadWeights.extra);
                float4 compactionSettings=neutralWeight*_FactionRoadCompaction[5];
                float sandVerge=neutralWeight*_FactionSandVerge[5];
                [unroll]for(int n=0;n<4;n++)
                {
                    float4 setting=roadWeights.packed[n]*_FactionRoadCompaction[n];
                    compacted.packed[n]=setting.x;
                    compactionSettings+=setting;
                    sandVerge+=roadWeights.packed[n]*_FactionSandVerge[n];
                }
                float4 extra=roadWeights.extra*_FactionRoadCompaction[4];
                compacted.extra=extra.x;
                compactionSettings+=extra;
                sandVerge+=roadWeights.extra*_FactionSandVerge[4];
                float compaction=compactionSettings.x;
                float2 bankShape=compactionSettings.yz/max(.0001,compaction);
                float flatness=1-smoothstep(0,.025,bankShape.y);
                float softEdge=flatness*compaction;
                float3 roadMaterials;float road=roadDensity(q,roadMaterials);
                float wide=wideRoadAmount(q);float2 widthOffsets=roadWidthOffsets(roadStyle.xy);
                float2 track;
                float roadEdge,pathEdge;
                float mapRoadCover=roadCoverage(q,road,wide,widthOffsets,compactionSettings.w,softEdge,roadStyle.z>.001,track,roadEdge);
                float4 buildingRoad=tex2D(_BuildingRoads,q/_MapSize.xy);
                float bridgeBlend=0;
                if(buildingRoad.b>0 && buildingRoad.a>.01 && (any(widthOffsets>0) || roadStyle.z>.001))
                    bridgeBlend=bridgeApproachBlend(q);
                float pathCover=buildingRoadCoverage(q,buildingRoad,wide,widthOffsets,bridgeBlend,compactionSettings.w,softEdge,pathEdge);
                float visibleMapRoad=mapRoadCover*(1-buildingRoad.g);
                float roadCover=max(visibleMapRoad,pathCover);
                float pathMix=smoothstep(-.12,.12,pathCover-visibleMapRoad)*smoothstep(0,.40,pathCover);
                // Measure the side of the actual road and authored approaches before adding eroded edge noise.
                float2 roadNormal=mapGradient(roadEdge,mapDx,mapDy),pathNormal=mapGradient(pathEdge,mapDx,mapDy);
                float roadRate=max(.14,length(roadNormal)),pathRate=max(.14,length(pathNormal));
                float edgeDistance=lerp(roadEdge/roadRate,pathEdge/pathRate,pathMix);
                float2 inward=lerp(roadNormal/roadRate,pathNormal/pathRate,pathMix);
                FactionWeights laid;
                laid.packed=roadWeights.packed-compacted.packed;
                laid.extra=roadWeights.extra-compacted.extra;
                float3 baseRoad=roadSurface(q,i.map,roadMaterials);
                float3 roadColor=factionField(baseRoad,i.map*2,1,laid)-baseRoad*compaction;
                if(compaction>.0001)
                {
                    float roadFloor=smoothstep(.35,.90,roadCover);
                    // Flat tracks read as unevenly worn wind ripples in the same ground material.
                    float wear=lerp(roadFloor,smoothstep(.13,.86,roadCover)*lerp(.55,1,noise(q*4.8+59)),flatness);
                    float3 sand=factionField(baseGround,i.map*2.8,0,compacted,wear*lerp(.95,1.2,flatness))-baseGround*(1-compaction);
                    float bankWidth=max(.001,bankShape.x);
                    float t=saturate(edgeDistance/bankWidth);
                    float slope=6*t*(1-t)*bankShape.y/bankWidth*(1-bridgeBlend);
                    float3 normal=normalize(float3(inward*slope,1));
                    float3 mapLight=normalize(float3(-1,1,1.2));
                    float illumination=lerp(.92,1-.055*wear,flatness)+.54*(max(0,dot(normal,mapLight))-mapLight.z);
                    float grain=(noise(q*float2(49,41)+23)-.5)*(1-smoothstep(.012,.039,pixelFootprint));
                    illumination+=grain*wear*.055*sandVerge;
                    roadColor+=sand*illumination;
                }
                if(roadStyle.z>.001 && (mapRoadCover>.001 || buildingRoad.r>.01))
                {
                    // The road's sand color also blends through the contour so its wheel lanes do not show a hard seam.
                    float3 roadGround=factionField(baseGround,i.map*2.8,0,roadWeights);
                    float strength=roadStyle.z*max(1-buildingRoad.g,buildingRoad.a);
                    track.y*=1-bridgeBlend;
                    roadColor=wheelWornSand(roadColor,roadGround,q,track,lerp(roadStyle.x,roadStyle.y,wide),strength,pixelFootprint);
                }
                // Courtyard follows the authored footprint, never model overhang.
                if(courtyard(cell)>.5 && buildingRoad.g<.01)
                {
                    float distance=2;
                    [unroll] for(int cy=-1;cy<=1;cy++)
                    [unroll] for(int cx=-1;cx<=1;cx++)
                    {
                        float2 offset=float2(cx,cy),d=max(abs(f-offset-.5)-.5,0);
                        distance=min(distance,length(d)+courtyard(cell+offset)*2);
                    }
                    float cover=smoothstep(.015,.08,distance);
                    fixed3 yard=paintedField(_RoadGravelTex,i.map*2)*(.92+.06*noise(q*3.1));
                    yard=factionField(yard,i.map*2,1,factionBlend);
                    source.rgb=lerp(source.rgb,lerp(yard,roadColor,smoothstep(.08,.70,road)),cover);
                }
                source.rgb=lerp(source.rgb,roadColor,roadCover*(1-waterCover));
                float vergeAA=min(.24,fwidth(q.x*42-q.y*12)*.45);
                float exposedVerge=(1-max(courtyard(cell),step(.5,buildingRoad.g)))*(1-waterCover)*(1-snowAmount);
                float neutralGround=saturate(1-dot(factionBlend.packed,1)-factionBlend.extra);
                float suppression=_FactionMeadowSuppression[4]*factionBlend.extra+_FactionMeadowSuppression[5]*neutralGround;
                [unroll]for(int n=0;n<4;n++)suppression+=_FactionMeadowSuppression[n]*factionBlend.packed[n];
                exposedVerge*=1-saturate(suppression);
                if(roadCover>.12 && roadCover<.91 && exposedVerge>0)
                {
                    float verge=meadowVergeCoverage(q,roadCover,vergeAA)*exposedVerge;
                    source.rgb=lerp(source.rgb,ground*fixed3(1.07,1.12,1.02),verge);
                }
                if(sandVerge>.001 && roadCover>.015 && roadCover<.73)
                {
                    float dry=(1-waterCover)*(1-step(.5,buildingRoad.g))*(1-bridgeBlend);
                    float drift=roadVergeCoverage(q,roadCover,pixelFootprint)*sandVerge*dry;
                    float lightSand=lerp(.075,.018,softEdge)*(1+noise(q*9.5+67));
                    source.rgb=lerp(source.rgb,ground*(1+lightSand),drift);
                }
                float snowPatch=noise(q*6.7+12),snowDrift=noise(q*2.3+81);
                // A broad density band supplies the snow shoulder; the narrow alpha feather alone is insufficient.
                float roadUnion=max(road*(1-buildingRoad.g),buildingRoad.r);
                float shoulder=smoothstep(.38,.65,roadUnion)*(1-smoothstep(.78,.93,roadUnion));
                shoulder*=roadEndTaper(q);
                float powder=smoothstep(.66,.9,snowPatch)*.18*roadCover;
                float snowMask=snowAmount*(1-waterCover)*saturate(shoulder*(.5+.5*snowDrift)+powder);
                float snowAcross=lerp(.35,.95,saturate((roadUnion-.35)/.6));
                float snowLod=factionLod(ddx(q)*float2(2,.25),ddy(q)*float2(2,.25));
                float4 bankX=borderTexture(3,snowAcross,q.x,snowLod),bankY=borderTexture(3,snowAcross,q.y,snowLod);
                // Density derivatives select the along-road direction and a fixed map-space light.
                float2 normal=mapGradient(roadUnion,mapDx,mapDy);
                float horizontal=abs(normal.y)/max(.00001,abs(normal.x)+abs(normal.y));
                float4 snowBank=lerp(bankY,bankX,horizontal);
                snowBank.rgb*=1+dot(normal/max(.00001,length(normal)),normalize(float2(-1,1)))*.10;
                source.rgb=lerp(source.rgb,snowBank.rgb,snowMask*snowBank.a);
                float vergeRate=length(mapGradient(roadCover,mapDx,mapDy));
                if(snowAmount>.001)
                {
                    // The combined contour includes bridge approaches and tapered ends.
                    // Keep a feather in map units even when the road alpha changes abruptly.
                    float vergeDistance=(roadCover-.5)/max(.001,vergeRate);
                    float shoulderBand=1-smoothstep(.012,.065+pixelFootprint*.5,abs(vergeDistance));
                    float continuousSnow=shoulderBand*lerp(.27,.45,snowDrift);
                    float dust=max(roadVergeCoverage(q,roadCover*.84,pixelFootprint)*1.45,continuousSnow);
                    dust*=1-smoothstep(.70,.96,roadCover);
                    float3 vergeSnow=lerp(ground,snowBank.rgb,snowBank.a*.35);
                    source.rgb=lerp(source.rgb,vergeSnow,saturate(dust)*snowAmount*(1-waterCover));
                }
                float bankSnow=snowAmount*bankCover*(1-waterCover)*smoothstep(.3,.65,snowPatch)*.7;
                source.rgb=lerp(source.rgb,snowBank.rgb,bankSnow*snowBank.a);
                // Bridge decks support every four-way connection mask, including islands,
                // ends, elbows, T and cross junctions. Masonry uses the existing textures.
                float deckDistance=bridgeDistance(q);
                float deck=1-smoothstep(-.008,.012,deckDistance);
                fixed3 stone=paintedField(_RoadCobbleTex,i.map*2.8);
                stone=factionField(stone,i.map*2.8,7,factionBlend);
                fixed4 masonry=tex2D(_BridgeTex,float2(.25+frac(q.x*.8)*.5,.44+frac(q.y*.8)*.08));
                stone=lerp(stone,masonry.rgb,masonry.a*.25);
                source.rgb=lerp(source.rgb,stone,deck);
                float2 railing=bridgeRail(q);
                fixed3 timber=lerp(fixed3(.22,.13,.065),fixed3(.62,.43,.22),railing.y);
                source.rgb=lerp(source.rgb,timber,railing.x);
                source.rgb=borderDressing(source.rgb,q,roadCover,waterCover,deck);
                if(roadTile)
                {
                    float dry=(1-waterCover)*(1-deck)*(1-step(.5,buildingRoad.g));
                    source.rgb=lerp(source.rgb,groundProps.rgb+source.rgb*(1-groundProps.a),dry);
                }
                // Authored village decoration remains a separate choice from terrain type.
                if(topology.a>.02 && topology.a<.04)
                {
                    fixed4 decoration=tex2D(_MainTex,i.uv);source.rgb=lerp(source.rgb,decoration.rgb,decoration.a);
                }
                // Preview composition; the battlefield draws rocks and groves at cell depth.
                // Every receiving cell samples the same neighbouring silhouettes.
                [unroll] for(int ry=1;ry>=-1;ry--)
                [unroll] for(int rx=-1;rx<=1;rx++)
                {
                    float2 origin=cell+float2(rx,ry);
                    if(any(origin<0) || any(origin>=_MapSize.xy))continue;
                    float tag=tex2D(_WetCells,(origin+.5)/_MapSize.xy).g;
                    bool highRock=tag>.27 && tag<.33 && tex2D(_WetCells,(origin+.5)/_MapSize.xy).r<.5;
                    bool lowRock=tag>.52 && tag<.58 && tex2D(_WetCells,(origin+.5)/_MapSize.xy).r<.5;
                    if((highRock || lowRock) && _RockOpacity>.5)
                    {
                        float variant=floor((tag*255-(highRock?64:128))/8+.5)-1;
                        float2 uv=(q-origin-.5)/1.3+.5;
                        float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                        float2 quadrant=float2(variant,highRock?1:0);
                        float2 rockGradientX=ddx(q)/(1.3*2),rockGradientY=ddy(q)/(1.3*2);
                        fixed4 rock=tex2Dgrad(_RockTex,(quadrant+clamp(uv,.002,.998))*.5,rockGradientX,rockGradientY);
                        rock=factionObject(rock,(quadrant+clamp(uv,.002,.998))*.5,highRock?4:3,foliageFactionWeights(origin),rockGradientX,rockGradientY);
                        source.rgb=lerp(source.rgb,rock.rgb,rock.a*inside);
                    }
                }
                // Individual trees are assembled once and shared by every receiving cell.
                fixed4 forest=tex2D(_ForestSurface,q/_MapSize.xy)*_ForestOpacity;
                source.rgb=forest.rgb+source.rgb*(1-forest.a);
                source*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                source.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(source.a-.001);
                #endif
                return source;
            }
            ENDCG
        }
    }
}
