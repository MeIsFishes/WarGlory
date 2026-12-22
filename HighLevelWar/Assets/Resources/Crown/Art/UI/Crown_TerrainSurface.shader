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
        _BuildingRoadFrame ("Path axis, radius and distance", 2D) = "black" {}
        _RoadDirtTex ("Road earth", 2D) = "white" {}
        _RoadGravelTex ("Road gravel", 2D) = "white" {}
        _RoadCobbleTex ("Road paving", 2D) = "white" {}
        _RangeTex ("Mountain range", 2D) = "black" {}
        _RiverField ("River distances", 2D) = "black" {}
        _BankDetails ("Generated bank foliage and stones", 2D) = "black" {}
        _BankTileSize ("Generated bank cell pixels", Float) = 0
        _RangeBounds ("Mountain range rect", Vector) = (0,0,0,0)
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
        _TerrainTint ("Player terrain tint", 2D) = "white" {}
        _FactionCells ("Derived faction ownership", 2D) = "black" {}
        _BorderCells ("Derived player edges", 2D) = "black" {}
        _BorderFromCells ("Source player edges", 2D) = "black" {}
        _BorderToCells ("Target player edges", 2D) = "black" {}
        _FactionTextures ("Faction texture palette", 2DArray) = "" {}
        _MapSize ("Map cells", Vector) = (1,1,0,0)
        _PreviewCell ("Editor cell (xy, road diagnostic, enabled)", Vector) = (0,0,0,0)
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
            #include "Crown_BoardShadow.cginc"
            float4 _CrownUvRect;
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; float2 map:TEXCOORD2; float4 shadowScreen:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex,_GroundTex,_WaterTex,_RockTex,_WetCells;
            sampler2D _BuildingRoads;
            UNITY_DECLARE_TEX2D_NOSAMPLER(_RangeTex);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_RiverField);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BankDetails);
            float4 _RiverField_TexelSize,_BankDetails_TexelSize;
            float _BankTileSize;
            float4 _RangeBounds;
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BuildingRoadFrame);
            UNITY_DECLARE_TEX2D(_BakedSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionSourceSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_MeadowSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionFromCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionToCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_TerrainTint);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BorderCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BorderFromCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_BorderToCells);
            // Keep this palette capacity in sync with CrownFactionTerrainLayout.
            #define CROWN_FACTION_COUNT 6
            float4 _FactionEdgeStyles[CROWN_FACTION_COUNT];
            float4 _NeutralEdgeStyle;
            float _NeutralBorderLayer;
            float4 _FactionBorderLayers;
            float4 _ExtraFactionBorderLayers;
            float _FactionSmoothRoadOutline[CROWN_FACTION_COUNT+1];
            float _FactionMeadowSuppression[CROWN_FACTION_COUNT+1];
            float4 _FactionRoadStyles[CROWN_FACTION_COUNT+1];
            float4 _FactionRoadCompaction[CROWN_FACTION_COUNT+1];
            float4 _FactionRoadDetails[CROWN_FACTION_COUNT+1];
            float4 _FactionLaneDetails[CROWN_FACTION_COUNT+1];
            float4 _PlayerFactions[2];
            float4 _SurfacePaint[CROWN_FACTION_COUNT+1],_SurfaceAccents[CROWN_FACTION_COUNT+1];
            float4 _RoadRibbons[CROWN_FACTION_COUNT+1];
            float4 _CenterPigment[CROWN_FACTION_COUNT+1],_PaintSources[CROWN_FACTION_COUNT+1];
            float4 _CenterStrip[CROWN_FACTION_COUNT+1];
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
                o.shadowScreen=ComputeScreenPos(o.vertex);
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
                float4 style=float4(.20,.36,0,0)*neutralFactionWeight(weights);
                [unroll]for(int n=0;n<4;n++)style+=_FactionEdgeStyles[n]*weights.packed[n];
                [unroll]for(int extraFaction=4;extraFaction<CROWN_FACTION_COUNT;extraFaction++)
                    style+=_FactionEdgeStyles[extraFaction]*weights.extra[extraFaction&1];
                return style;
            }
            float profileWeight(FactionWeights weights,int index)
            {
                if(index==CROWN_FACTION_COUNT)return neutralFactionWeight(weights);
                return index<4?weights.packed[index&3]:weights.extra[index&1];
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
                float layer=faction<0?_NeutralBorderLayer:(faction<4?_FactionBorderLayers[faction&3]:_ExtraFactionBorderLayers[faction&1]);
                if(layer<0)return 0;
                // Overlap translated phases so the authored end edges cannot make a repeat seam.
                float v=frac(along*.25);
                float blend=1-smoothstep(.20,.45,abs(v-.5));
                float4 a=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(clamp(across,.002,.998),clamp(v,.002,.998),layer),lod);
                float4 b=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(clamp(across,.002,.998),clamp(frac(v+.5),.002,.998),layer),lod);
                a.rgb*=a.a;b.rgb*=b.a;float4 result=lerp(b,a,blend);
                return float4(result.rgb/max(.0001,result.a),result.a);
            }
            // Sample the painted edge in two fixed map projections. Only their
            // weights turn, so the pigment stays still through bends and junctions.
            float4 paintedShoulder(int faction,float across,float2 q,float2 normal,float lod)
            {
                float alongX=smoothstep(.26,.84,abs(normal.y));
                float4 x=borderTexture(faction,across,q.x*4.1+6.7,lod);
                float4 y=borderTexture(faction,across,q.y*4.1+1.3,lod);
                float alpha=lerp(y.a,x.a,alongX);
                return float4(lerp(y.rgb*y.a,x.rgb*x.a,alongX)/max(.0001,alpha),alpha);
            }
            // The shoulder uses the edge painting of each contributing owner.
            float4 profileShoulder(FactionWeights weights,float across,float2 q,float2 normal,float lod)
            {
                float4 paint=0;
                float total=0;
                [loop]for(int index=0;index<=CROWN_FACTION_COUNT;index++)
                {
                    int owner=index==CROWN_FACTION_COUNT?-1:index;
                    float style=_FactionRoadDetails[index].x;
                    float weight=profileWeight(weights,index)*style;
                    if(weight>.00001)
                    {
                        float4 sample=paintedShoulder(owner,across,q,normal,lod);
                        total+=weight;
                        paint=lerp(paint,sample,weight/total);
                    }
                }
                return paint;
            }
            // World-anchored small clumps on the sand bench. Evaluate the
            // distance at the root so leaf tips can project over the cut.
            float3 sandBenchDetail(float3 color,float3 sand,float2 q,float distance,float2 inward,float pixel)
            {
                float2 pitch=float2(.245,.219);
                float2 tile=floor(q/pitch);
                float seed=hash21(tile+73);
                float2 root=(tile+.5+.24*(float2(hash21(tile+11),hash21(tile+57))-.5))*pitch;
                float2 p=q-root;
                float rootDistance=distance-dot(p,inward);
                float bench=smoothstep(-.134,-.077,rootDistance)*(1-smoothstep(-.029,.006,rootDistance));
                float opacity=bench*(1-smoothstep(.023,.065,pixel));
                [branch]if(opacity>.001 && seed>.47)
                {
                    float aa=max(.0013,pixel*.76);
                    if(seed>.72)
                    {
                        float size=lerp(.64,1.16,hash21(tile+17));
                        float foot=length((p-float2(.012,-.003)*size)/float2(.067,.013));
                        color*=1-.14*opacity*(1-smoothstep(.14,size,foot));
                        float3 leaf=sand*float3(.63,.64,.39);
                        [unroll]for(int blade=0;blade<7;blade++)
                        {
                            float spread=(blade-3)/3.0;
                            float random=hash21(tile+blade*13.7);
                            float height=size*(.032+.055*random)*(1-.35*abs(spread));
                            float t=saturate(p.y/height);
                            float x=size*spread*(.013+t*(.018+t*.032))+size*t*t*(random-.45)*.035;
                            float width=size*(.003+.0033*random)*(1-.90*t);
                            float shape=(1-smoothstep(max(0,width-aa),width+aa,abs(p.x-x)))*
                                smoothstep(-aa,aa,p.y)*(1-smoothstep(height-aa,height+aa,p.y));
                            color=lerp(color,leaf*(.86+.61*t+.26*random),shape*opacity);
                        }
                    }
                    else
                    {
                        float2 rock=p/lerp(.72,1.18,seed);
                        rock.x+=rock.y*.42;
                        float2 extent=abs(rock)/float2(.031,.012);
                        float dist=max(max(extent.x,extent.y),dot(extent,float2(.70,.65)));
                        float fade=clamp(aa/.017,.06,.72);
                        float stone=1-smoothstep(.94-fade,1+fade,dist);
                        float light=smoothstep(-.004-aa,-.002+aa,rock.y-.11*rock.x);
                        color=lerp(color,sand*lerp(.78,1.13,light),opacity*stone*.92);
                    }
                }
                return color;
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
                weights.extra=float2(first==4,first==5)*firstWeight;
                weights.extra+=float2(second==4,second==5)*(1-firstWeight);
                return weights;
            }
            FactionWeights playerTerrainWeights(float2 q,out float4 roadStyle,out FactionWeights roadWeights)
            {
                int winner,runner;float margin,active;float2 gradient;
                playerTerritory(q,winner,runner,margin,active,gradient);
                float a=.5+.5*smoothstep(0,max(.0001,abs(gradient.x)*fwidth(q.x)+abs(gradient.y)*fwidth(q.y)),margin);
                int first=playerFaction(winner),second=playerFaction(runner);
                float4 firstStyle=_FactionRoadStyles[first<0?CROWN_FACTION_COUNT:first];
                float4 secondStyle=_FactionRoadStyles[second<0?CROWN_FACTION_COUNT:second];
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
            float pressedRoadTone(float2 q,float distance,float width,float2 centerNormal,float looseSurface,float pixelFootprint)
            {
                // Read the wear along the centre of the drawn route, with phase
                // held in map space. The strokes are distance contours of that
                // route and meet again on the far side of a grid face.
                float2 spine=q-centerNormal*min(distance,.13)*smoothstep(.004,.025,distance);
                float pressure=noise(spine*4.8+18);
                float elongation=noise(spine*14.1+71);
                float breakup=noise(q*float2(24,29)+8);
                float offsetNoise=noise(q*float2(9,12)+54);
                float drift=width*(noise(spine*8.2+37)+.74*offsetNoise-.87);
                float across=distance+drift*.65;
                float feather=max(.004,pixelFootprint*.64);
                float packedWidth=width*lerp(.52,1.31,pressure);
                float broad=1-smoothstep(packedWidth*.20,packedWidth+feather,distance);
                float core=(1-smoothstep(.004,.013+feather,abs(across)))*(.47+.53*elongation);
                float shoulder=across-width*lerp(.98,1.76,offsetNoise);
                float shadow=1-smoothstep(.003,.012+feather,abs(shoulder));
                float light=1-smoothstep(.002,.009+feather,abs(shoulder-width*.34));
                float chips=smoothstep(.41,.76,elongation*.68+breakup*.52);
                float taper=1-smoothstep(width*1.85,width*3.1+feather,distance);
                return broad*lerp(-.025,-.137,pressure)-core*.069+
                    taper*chips*lerp(1,.55,looseSurface)*(light*.119-shadow*.091);
            }
            float fineRoadGravel(float2 q,float2 roadAxis,float pixelFootprint)
            {
                float2 field=q*29;
                float2 cell=floor(field);
                float seed=hash21(cell+43);
                float2 position=.29+.42*float2(hash21(cell+15),hash21(cell+67));
                float2 local=frac(field),delta=local-position;
                float radius=lerp(.128,.26,seed);
                float longitudinal=.5*(dot(delta,delta)+dot(roadAxis,float2(delta.x*delta.x-delta.y*delta.y,2*delta.x*delta.y)));
                float stone=sqrt(max(0,dot(delta,delta)-.42*longitudinal));
                float filter=clamp(pixelFootprint*11,.006,.20);
                float body=1-smoothstep(radius-filter*.7,radius+filter,stone);
                float lit=smoothstep(-radius*.25,radius*.42,delta.y-delta.x*.72);
                float2 margin=smoothstep(0,.066,min(local,1-local));
                return body*margin.x*margin.y*(lit-.20)*smoothstep(.42,.74,seed)*(1-smoothstep(.022,.056,pixelFootprint));
            }
            float windRippleTone(float2 q,float pixelFootprint)
            {
                // Low oblique ridges continue through neighbouring cells. The
                // broad shaded face and narrow lit crest have different widths.
                float2 wind=float2(dot(q,float2(.93,.37)),dot(q,float2(-.37,.93)));
                float bend=noise(wind*float2(.67,1.12)+31);
                float group=noise(wind*float2(.89,1.53)+16);
                float phase=wind.y*1.14+.68*bend+.23*noise(wind*2.21+37);
                float flank=frac(phase)-.48;
                float crown=exp2(-flank*flank*76);
                float foot=flank+.16;
                float lee=exp2(-foot*foot*24);
                float dune=smoothstep(.13,.79,group)*(.145*crown-.158*lee);
                // Wind combs the face in broken patches. Outside those patches
                // let the original granulated painting show through.
                float local=noise(wind*float2(2.8,4.3)+11);
                float stroke=wind.y*14.7+3.15*bend+1.53*local+.59*noise(wind*9.4+47);
                float mark=frac(stroke)-.47;
                float strand=(1-smoothstep(.016,.140,abs(mark)))-.56*(1-smoothstep(.03,.19,abs(mark+.19)));
                float gaps=smoothstep(.42,.73,noise(wind*float2(7.7,16.4)+82)+.20*(local-.5));
                return dune*.52+strand*gaps*group*.023*(1-smoothstep(.017,.063,pixelFootprint));
            }
            // The long axis of the painted flakes follows the route. Blend two
            // phases along the strip to keep the original clamp texture seamless.
            float3 roadRibbonColor(float along,float across,float layer,float lod)
            {
                float u=frac(along),v=clamp(.5+.25*across,.02,.98);
                float3 paint=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(u,v,layer),lod).rgb;
                // Overlap the middle of the painting at the wrap, on both sides of the seam.
                float seam=1-smoothstep(.02,.12,min(u,1-u));
                if(seam>.001)
                    paint=lerp(paint,UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(frac(u+.5),v,layer),lod).rgb,seam);
                return paint;
            }
            // Both axes of each sample are rigid in map space. Only the blend between
            // parallel paintings depends on the lane; a stone or leaf never inherits its curvature.
            float3 planarRoadPaint(float2 q,int heading,float distance,float2 outward,float nominalHalf,float4 ribbon,float lod)
            {
                const float diagonal=.70710678;
                float2 axis=heading==0?float2(1,0):heading==1?float2(diagonal,diagonal):
                            heading==2?float2(0,1):float2(-diagonal,diagonal);
                float2 normal=float2(-axis.y,axis.x);
                float lateral=dot(q,normal);
                float band=(lateral-distance*sign(dot(outward,normal)))*8;
                float offset=lateral-floor(band)*.125;
                float along=dot(q,axis)*ribbon.y+(heading==2?.29:0);
                float3 a=roadRibbonColor(along,offset/nominalHalf,ribbon.x,lod);
                float blend=smoothstep(.12,.88,frac(band));
                if(blend>.001)
                    a=lerp(a,roadRibbonColor(along,(offset-.125)/nominalHalf,ribbon.x,lod),blend);
                return a;
            }
            float3 vergeGrass(float3 color,float3 ground,float2 q,float edge,float2 inward,float pixel,float strength)
            {
                float2 pitch=float2(.204,.179),tile=floor(q/pitch);
                float seed=hash21(tile+64);
                float2 root=(tile+.5+.27*(float2(hash21(tile+7),hash21(tile+52))-.5))*pitch;
                float2 p=q-root;
                float rootEdge=edge-dot(p,inward);
                float cover=strength*smoothstep(-.107,-.052,rootEdge)*(1-smoothstep(.003,.035,rootEdge));
                cover*=smoothstep(.16,.61,seed+.29*(noise(root*3.7)-.5));
                if(cover<.01)return color;
                float size=.67+.39*hash21(tile+17),aa=max(.001,pixel*.64);
                float3 leaf=ground*float3(1.08,1.09,.87);
                [unroll]for(int blade=0;blade<5;blade++)
                {
                    float fan=(blade-2)*.5,variant=hash21(tile+blade*17.3);
                    float height=(.041+.049*variant)*size*(1-.32*abs(fan));
                    float t=saturate(p.y/height);
                    float x=size*(.012*fan+t*(.051*fan+.019+.022*(seed-.5))+.014*t*t);
                    float width=size*(.002+.008*sin(3.14159*t))*(.73+.32*variant);
                    float shape=(1-smoothstep(max(0,width-aa),width+aa,abs(p.x-x)))*
                            smoothstep(-aa,aa,p.y)*(1-smoothstep(height-aa,height+aa,p.y));
                    color=lerp(color,leaf*(.62+.43*t+.17*variant),shape*cover*.82);
                }
                return color;
            }
            // The convex side of each elbow carries a drift. Neighbouring elbows may share
            // one bank; combine their coverage before lighting it to avoid doubled shadows.
            float2 snowCrossSection(float phase,float facets,float lee)
            {
                float shadow=smoothstep(-.27,-.05,phase)*(1-smoothstep(.04,.16,phase))*(.61+.39*facets);
                float crest=smoothstep(.052,.122,phase)*(1-smoothstep(.13,.25,phase))*(.26+.74*facets);
                return float2(shadow*(.62+.48*lee),crest);
            }
            float2 outerSnowDrifts(float2 q,float pathWeight,float pathField,float2 inward,float distance)
            {
                float2 first=floor(q-.5),result=0;
                float grain=noise(q*5.7+11),broad=noise(q*2.35+29);
                float2 wind=float2(dot(q,float2(.91,.41)),dot(q,float2(-.41,.91)));
                float facets=noise(wind*float2(5.8,19)+17)*.68+noise(wind*float2(12,37)+61)*.32;
                [loop]for(int j=0;j<4;j++)
                {
                    float2 cell=first+float2(j&1,j>>1);
                    if(any(cell<0)||any(cell>=_MapSize.xy)||visibleRoad(cell)<.5)continue;
                    float4 links=roadLinksAt(cell);
                    float2 turn=roadLinkSum(links);
                    if(abs(turn.x*turn.y)<.5)continue;
                    float2 local=q-cell-.5,radial=local-.5*turn;
                    float r=length(radial);
                    float spread=smoothstep(.44,.85,dot(radial/max(r,.001),-turn*.70710678));
                    spread*=1-smoothstep(.78,.99,max(abs(local.x),abs(local.y)));
                    float phase=r-.96-.16*(broad-.5)-.09*(grain-.5)-.075*(facets-.5);
                    float lee=saturate(.5+.35*dot(turn,float2(-.7071,.7071)));
                    result=max(result,spread*snowCrossSection(phase,facets,lee));
                }
                if(pathWeight>.01)
                {
                    // On a convex shoulder the edge recedes on both sides of its tangent.
                    float2 along=float2(inward.y,-inward.x)*.21;
                    float neighbors=tex2D(_BuildingRoads,(q+along)/_MapSize.xy).b+tex2D(_BuildingRoads,(q-along)/_MapSize.xy).b;
                    float convex=smoothstep(.012,.085,2*pathField-neighbors);
                    float phase=-distance-.115-.11*(broad-.5)-.06*(grain-.5)-.05*(facets-.5);
                    float lee=saturate(.5+.35*dot(inward,float2(-.7071,.7071)));
                    result=max(result,pathWeight*convex*snowCrossSection(phase,facets,lee));
                }
                return result*(.49+.51*smoothstep(.19,.8,broad+.28*(grain-.5)));
            }
            float3 centerPigment(float along,float across,float layer,float lod,float reliefGain)
            {
                float phase=frac(along*2.18);
                float blend=smoothstep(.045,.19,min(phase,1-phase));
                float v=clamp(.5+across*1.32,.025,.975);
                float3 uvA=float3(phase,v,layer),uvB=float3(frac(phase+.5),v,layer);
                float3 a=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,uvA,lod).rgb;
                float3 b=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,uvB,lod).rgb;
                float3 pigment=lerp(b,a,blend);
                // Lift the painted facets out of the local sand tone. A coarse
                // mip estimates that tone without inventing another crack shape.
                float3 sandA=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,uvA,max(lod,7)).rgb;
                float3 sandB=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,uvB,max(lod,7)).rgb;
                float relief=dot(pigment-lerp(sandB,sandA,blend),float3(.30,.59,.11));
                return pigment+reliefGain*relief;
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
            float3 terrainTint(float2 q)
            {
                return UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_TerrainTint,_FactionTextures,clamp(q,.5,_MapSize.xy-.5)/_MapSize.xy,0).rgb;
            }
            // Workbench controls in board cells. The CPU stores distances, not final colors.
            float3 paintRiver(float3 ground,float3 dirt,float3 chips,float3 water,float3 shoal,
                float shallow,float2 p,float4 field,float footprint,out float cover,out float bank)
            {
                const float ripple=.81, shelf=.43, thickness=1.00, bend=.50;
                float d=field.r*2-1, r=max(.5,2*field.g);
                float fine=(ground.g*255-100)*.00052+(chips.r*255-173)*.00064;
                d+=bend*field.b*(fine+.014*(noise(p*33)-.5));
                float aa=max(.009,.55*footprint);
                cover=smoothstep(-aa,aa,d);
                float z=-d/(thickness*r);
                float soil=(1-smoothstep(.068,.16,z))*field.b;
                bank=soil*(1-cover);
                float lip=smoothstep(.064,.093,z)*(1-smoothstep(.095,.158,z));
                float face=(.42+.32*smoothstep(.002,.072,z)+.1*r)*(.6375*chips.r+.5+.11*r);
                float crest=lip*(.06+.18*saturate(2.6*r-2))*field.b;
                float3 land=lerp(ground,dirt*face,soil)+chips*crest*float3(1,1,.67);

                float phase=p.y+.052*(noise(p*float2(1.9,2.2))-.5);
                float grain=2*noise(float2(p.x*8,phase*52))-1;
                float tone=8*(noise(p*float2(1.5,2))-.5)+5.4*(noise(p*float2(3.5,8))-.5)
                    +1.3*grain+(dirt.r*255-150)*.105;
                float glint=smoothstep(.31,.78,2*noise(p*float2(1.56,2.38)+float2(1,0))-1)
                    *(smoothstep(.5,.91,2*noise(float2(4.1*p.x,phase*51))-1)+.19*smoothstep(.36,.96,grain));
                float shallows=1-smoothstep(0,shelf*r,d);
                float glimmer=glint*ripple*(1-shallows*.61)*(1-smoothstep(.02,.07,footprint));
                float bedLight=(chips.r*255-178)*.48+(dirt.r*255-149)*.26+(ground.g*255-103)*.17;
                float sand=shallows*shallows*shallows;
                float3 river=(float3(27,66,81)+tone+glimmer*float3(62,76,81)+shallows*float3(30,36,24)
                    +sand*(float3(42,4,-26)+bedLight))/255;
                river+=.055*(water-float3(.13,.29,.38));
                river=lerp(river,shoal,smoothstep(0,1,shallow));
                river*=(.54+.46*field.b)*(.69+.31*smoothstep(.003,.102,d));
                return lerp(land,river,cover);
            }

            float4 riverProps(float2 p)
            {
                if(_BankTileSize<1)return 0;
                float2 uv=(floor(p)+.5)*_BankDetails_TexelSize.xy;
                float4 slot=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BankDetails,_BakedSurface,uv,0);
                if(slot.a<.5)return 0;
                float2 pixel=round(slot.rg*255)*_BankTileSize+float2(0,_MapSize.y);
                pixel+=clamp(frac(p)*_BankTileSize,.5,_BankTileSize-.5);
                return UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_BankDetails,_BakedSurface,pixel*_BankDetails_TexelSize.xy,0);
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
                    rock=factionObject(rock,uv,highRock?4:3,foliageFactionWeights(origin),dx,dy)*i.color;
                    rock.rgb*=terrainTint(origin+.5);
                    return rock;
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
                    cached.rgb*=terrainTint(q);
                    cached.rgb=applyBoardShadow(cached.rgb,i.shadowScreen,1);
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
                float windPaint=0;
                float duneWeight=0;
                float3 plainColor=ground;
                [loop]for(int index=0;index<=CROWN_FACTION_COUNT;index++)
                {
                    float amount=profileWeight(factionBlend,index)*_SurfacePaint[index].w;
                    if(amount<=.001)continue;
                    duneWeight+=amount;
                    // Keep the painter's tapering wind crests intact across the
                    // open slope. Cross back to the patch blend at UV boundaries.
                    float sandLayer=_PaintSources[index].z;
                    if(sandLayer>=0)
                    {
                        float scale=_PaintSources[index].w*.32;
                        float2 drift=float2(noise(q*.64+15),noise(q*.53+79))-.5;
                        float2 uv=frac(i.map*scale+drift*.29+.21);
                        float2 margin=min(uv,1-uv);
                        float native=smoothstep(.006,.116,min(margin.x,margin.y));
                        float lod=factionLod(mapDx*scale,mapDy*scale);
                        float3 original=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,sandLayer),lod).rgb;
                        float3 wash=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,sandLayer),lod+3.4).rgb;
                        ground+=(original+.73*(original-wash)-plainColor)*(native*amount*.87);
                    }
                }
                if(duneWeight>.001)
                {
                    windPaint=windRippleTone(q,pixelFootprint);
                    ground*=1+duneWeight*windPaint;
                }
                fixed4 source=fixed4(ground,1);
                float2 riverPosition=float2(q.x,_MapSize.y-q.y);
                float2 riverUv=(riverPosition/_MapSize.xy)* (1-_RiverField_TexelSize.xy)+.5*_RiverField_TexelSize.xy;
                float4 channel=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_RiverField,_BakedSurface,riverUv,0);
                float waterCover=0,bankCover=0;
                [branch] if(channel.r>.27)
                {
                    float shallow=0;
                    [unroll] for(int wy=-1;wy<=1;wy++)
                    [unroll] for(int wx=-1;wx<=1;wx++)
                    {
                        float2 origin=cell+float2(wx,wy);
                        float2 weight=smoothstep(-.28,.28,q-origin)-smoothstep(-.28,.28,q-origin-1);
                        float tag=tagAt(origin).r;
                        shallow+=weight.x*weight.y*step(.5,tag)*(1-step(.9,tag));
                    }
                    float3 river=factionField(paintedField(_WaterTex,i.map*3),i.map*3,6,factionBlend);
                    float3 shoal=factionField(paintedField(_ShoalTex,i.map*3),i.map*3,5,factionBlend);
                    float3 dirt=paintedField(_RoadDirtTex,i.map*2.8);
                    float3 chips=paintedField(_RoadGravelTex,i.map*2.5);
                    source.rgb=paintRiver(ground,dirt,chips,river,shoal,shallow,riverPosition,channel,pixelFootprint,waterCover,bankCover);
                }
                // The ground template cache shares meadow and road sprites. Their cell type sets the layer.
                fixed4 groundProps=UNITY_SAMPLE_TEX2D_SAMPLER(_MeadowSurface,_FactionTextures,q/_MapSize.xy);
                bool roadTile=topology.b>.02 && topology.b<.55;
                if(!roadTile)source.rgb=groundProps.rgb+source.rgb*(1-groundProps.a);
                FactionWeights compacted;
                float neutralWeight=neutralFactionWeight(roadWeights);
                float ribbonWeight=neutralWeight*_RoadRibbons[CROWN_FACTION_COUNT].z;
                float ribbonGrass=ribbonWeight*_SurfaceAccents[CROWN_FACTION_COUNT].z;
                float4 paintStyle=neutralWeight*_SurfacePaint[CROWN_FACTION_COUNT];
                float4 accents=neutralWeight*_SurfaceAccents[CROWN_FACTION_COUNT];
                float shoulderScatter=neutralWeight*_CenterStrip[CROWN_FACTION_COUNT].w;
                float retained=neutralWeight*_FactionRoadCompaction[CROWN_FACTION_COUNT].x*_SurfacePaint[CROWN_FACTION_COUNT].z;
                float smoothOutline=neutralWeight*_FactionSmoothRoadOutline[CROWN_FACTION_COUNT];
                float4 compactionSettings=neutralWeight*_FactionRoadCompaction[CROWN_FACTION_COUNT];
                float4 roadDetails=neutralWeight*_FactionRoadDetails[CROWN_FACTION_COUNT];
                float4 laneDetails=neutralWeight*_FactionLaneDetails[CROWN_FACTION_COUNT];
                float2 textureStyle=neutralWeight*_FactionRoadTextureDirections[CROWN_FACTION_COUNT].zw;
                [unroll]for(int n=0;n<4;n++)
                {
                    float4 setting=roadWeights.packed[n]*_FactionRoadCompaction[n];
                    smoothOutline+=roadWeights.packed[n]*_FactionSmoothRoadOutline[n];
                    float keep=setting.x*_SurfacePaint[n].z;
                    compacted.packed[n]=setting.x-keep;
                    retained+=keep;
                    paintStyle+=roadWeights.packed[n]*_SurfacePaint[n];
                    ribbonWeight+=roadWeights.packed[n]*_RoadRibbons[n].z;
                    ribbonGrass+=roadWeights.packed[n]*_RoadRibbons[n].z*_SurfaceAccents[n].z;
                    accents+=roadWeights.packed[n]*_SurfaceAccents[n];
                    shoulderScatter+=roadWeights.packed[n]*_CenterStrip[n].w;
                    compactionSettings+=setting;
                    roadDetails+=roadWeights.packed[n]*_FactionRoadDetails[n];
                    laneDetails+=roadWeights.packed[n]*_FactionLaneDetails[n];
                    textureStyle+=roadWeights.packed[n]*_FactionRoadTextureDirections[n].zw;
                }
                [unroll]for(int extraRoadFaction=4;extraRoadFaction<CROWN_FACTION_COUNT;extraRoadFaction++)
                {
                    float weight=roadWeights.extra[extraRoadFaction&1];
                    float4 setting=weight*_FactionRoadCompaction[extraRoadFaction];
                    smoothOutline+=weight*_FactionSmoothRoadOutline[extraRoadFaction];
                    float keep=setting.x*_SurfacePaint[extraRoadFaction].z;
                    compacted.extra[extraRoadFaction&1]=setting.x-keep;
                    retained+=keep;
                    paintStyle+=weight*_SurfacePaint[extraRoadFaction];
                    ribbonWeight+=weight*_RoadRibbons[extraRoadFaction].z;
                    ribbonGrass+=weight*_RoadRibbons[extraRoadFaction].z*_SurfaceAccents[extraRoadFaction].z;
                    accents+=weight*_SurfaceAccents[extraRoadFaction];
                    shoulderScatter+=weight*_CenterStrip[extraRoadFaction].w;
                    compactionSettings+=setting;
                    roadDetails+=weight*_FactionRoadDetails[extraRoadFaction];
                    laneDetails+=weight*_FactionLaneDetails[extraRoadFaction];
                    textureStyle+=weight*_FactionRoadTextureDirections[extraRoadFaction].zw;
                }
                float edgeNoise=1-saturate(smoothOutline);
                compactionSettings.w*=edgeNoise;
                laneDetails.yz*=edgeNoise;
                float alignment=textureStyle.x,centerWear=textureStyle.y;
                float sandVerge=roadDetails.x,directionalWear=roadDetails.y,edgeFeather=roadDetails.z;
                float compaction=compactionSettings.x;
                float2 bankShape=compactionSettings.yz/max(.0001,compaction);
                float flatness=1-smoothstep(0,.025,bankShape.y);
                float softEdge=flatness*compaction;
                float3 roadMaterials;float road=roadDensity(q,roadMaterials);
                float wide=wideRoadAmount(q);float2 widthOffsets=roadWidthOffsets(roadStyle.xy);
                float4 buildingRoad=tex2D(_BuildingRoads,q/_MapSize.xy);
                float bridgeBlend=0;
                if(buildingRoad.b>0 && buildingRoad.a>.01 && (any(widthOffsets>0) || roadStyle.z>.001 || roadDetails.w>.001))
                    bridgeBlend=bridgeApproachBlend(q);
                float shapeStrength=roadDetails.w*(1-bridgeBlend)*(1-step(.9,topology.b));
                // Full parallel spans can narrow uniformly. At their split or an authored landing,
                // ease off the inset so the original network remains connected to its receiving arm.
                float dressedLane=saturate(2*max(laneDetails.x,laneDetails.z));
                float landing=smoothstep(.48,.86,buildingRoad.a)*smoothstep(.36,.61,buildingRoad.b);
                float retainedInset=lerp(.50,1,smoothstep(.45,.92,wide))*(1-.93*landing);
                widthOffsets.y*=lerp(1,retainedInset,dressedLane*shapeStrength);
                laneDetails.y*=1-smoothstep(.18,.59,buildingRoad.b);
                float2 track,mapAxis;
                float roadEdge,pathEdge,centerDistance,paintHalfWidth;
                float3 centerline=float3(shapeStrength,roadStyle.x,pixelFootprint);
                bool traceCenter=max(ribbonWeight,max(max(centerWear,accents.x),max(paintStyle.x,paintStyle.y)))>.001;
                bool traceDirection=traceCenter || max(directionalWear,alignment)>.001;
                float mapRoadCover=roadCoverage(q,road,wide,widthOffsets,compactionSettings.w,softEdge,
                    edgeFeather,smoothOutline,centerline,laneDetails,roadStyle.z>.001,traceDirection,traceCenter,
                    track,roadEdge,mapAxis,centerDistance,paintHalfWidth);
                float4 frame=UNITY_SAMPLE_TEX2D_SAMPLER(_BuildingRoadFrame,_FactionTextures,q/_MapSize.xy);
                float2 pathMeasures=frame.ba/max(.001,1-frame.ba);
                float pathCover=buildingRoadCoverage(q,buildingRoad,pathMeasures.x,wide,widthOffsets,bridgeBlend,compactionSettings.w,softEdge,edgeFeather,smoothOutline,centerline,laneDetails.z,pathEdge);
                float visibleMapRoad=mapRoadCover*(1-buildingRoad.g);
                float roadCover=max(visibleMapRoad,pathCover);
                if(_PreviewCell.w>.5 && _PreviewCell.z>1.5)
                {
                    float coverage=_PreviewCell.z>2.5?visibleMapRoad:roadCover;
                    return float4(coverage.xxx,1);
                }
                // Both geometry sources supply the same road cross section. At the landing
                // the outermost edge wins; the authored radius remains local to the path.
                float pathMix=smoothstep(.005,.12,buildingRoad.b)*step(.001,frame.b);
                pathMix*=lerp(1,smoothstep(-.075,.075,pathEdge-roadEdge),step(0,centerDistance)*(1-buildingRoad.g));
                float2 pathAxis=frame.rg*2-1;
                if(pathMix>0)
                {
                    float pathRadius=max(.025,pathMeasures.x+(roadStyle.x*.5-.24)*buildingRoad.a*shapeStrength*(1-smoothstep(.06,.55,wide)));
                    paintHalfWidth=lerp(paintHalfWidth,pathRadius,pathMix);
                    centerDistance=lerp(centerDistance<0?pathMeasures.y:centerDistance,pathMeasures.y,pathMix);
                    track=lerp(track,float2(pathMeasures.y,saturate(length(pathAxis))),pathMix);
                    wide*=lerp(1,buildingRoad.a,pathMix);
                }
                float pressedWidth=min(.037,roadStyle.x*.105);
                float wearAmount=0;
                if(centerWear>.001 && centerDistance>=0)
                {
                    wearAmount=centerWear*track.y*smoothstep(.35,.78,roadCover)*(1-bridgeBlend);
                    wearAmount*=(1-step(.9,topology.b))*(1-smoothstep(.035,.098,pixelFootprint));
                }
                // Measure the side of the actual road and authored approaches before adding eroded edge noise.
                float2 roadNormal=mapGradient(roadEdge,mapDx,mapDy),pathNormal=mapGradient(pathEdge,mapDx,mapDy);
                float roadRate=max(.14,length(roadNormal)),pathRate=max(.14,length(pathNormal));
                float edgeDistance=lerp(roadEdge/roadRate,pathEdge/pathRate,pathMix);
                float2 inward=lerp(roadNormal/roadRate,pathNormal/pathRate,pathMix);
                roadEdge=lerp(roadEdge,pathEdge,pathMix);
                roadRate=lerp(roadRate,pathRate,pathMix);
                float2 centerGradient=mapGradient(centerDistance,mapDx,mapDy);
                float2 centerNormal=centerGradient/max(.48,length(centerGradient));
                // Give the pressed sand painting more weight while retaining
                // the configured compaction used to shape the road contour.
                float materialCompaction=compaction-retained;
                FactionWeights laid;
                laid.packed=roadWeights.packed-compacted.packed;
                laid.extra=roadWeights.extra-compacted.extra;
                float3 brush=identityBrush;
                float2 roadAxis=0;
                if(traceDirection)
                {
                    float2 roadsideAxis=roadAxisFromNormal(roadNormal)*smoothstep(.05,.5,length(roadNormal));
                    float2 visibleAxis=lerp(roadsideAxis,mapAxis,smoothstep(.12,.65,mapRoadCover));
                    roadAxis=lerp(visibleAxis,pathAxis,pathMix);
                    mapAxis=lerp(mapAxis,pathAxis,pathMix);
                    float wornBrush=wearAmount*(1-smoothstep(0,pressedWidth*2.6,centerDistance));
                    float brushStrength=saturate(directionalWear+.24*wornBrush);
                    brush=roadTextureBrush(roadAxis,brushStrength*(1-bridgeBlend)*(1-waterCover));
                }
                float3 baseRoad=roadSurface(i.map,roadMaterials,brush);
                // When the tangent turns within one paint patch, give the original
                // grain more weight so straight scuffs do not curl into tight bands.
                float turnRate=max(length(ddx(roadAxis))/max(.001,length(mapDx)),length(ddy(roadAxis))/max(.001,length(mapDy)));
                float turnFade=lerp(1,.38,smoothstep(1.6,5.2,turnRate));
                float2 textureAxis=alignment>.001?roadAxis*turnFade*(1-bridgeBlend)*(1-waterCover):float2(0,0);
                float3 roadColor=factionField(baseRoad,i.map*2,1,laid,0,brush,textureAxis)-baseRoad*materialCompaction;
                if(materialCompaction>.0001)
                {
                    float roadFloor=smoothstep(.35,.90,roadCover);
                    // Flat tracks read as unevenly worn wind ripples in the same ground material.
                    float wear=lerp(roadFloor,smoothstep(.13,.86,roadCover)*lerp(.55,1,noise(q*4.8+59)),flatness);
                    float3 sand=factionField(baseGround,i.map*2.8,0,compacted,wear*lerp(.95,1.2,flatness))-baseGround*(1-materialCompaction);
                    float bankWidth=max(.001,bankShape.x);
                    float t=saturate(edgeDistance/bankWidth);
                    float slope=6*t*(1-t)*bankShape.y/bankWidth*(1-bridgeBlend);
                    float3 normal=normalize(float3(inward*slope,1));
                    float3 mapLight=normalize(float3(-1,1,1.2));
                    float illumination=lerp(.92,1-.055*wear,flatness)+lerp(.54,.29,flatness)*(max(0,dot(normal,mapLight))-mapLight.z);
                    float grain=(noise(q*float2(49,41)+23)-.5)*(1-smoothstep(.012,.039,pixelFootprint));
                    illumination+=grain*wear*.055*sandVerge;
                    illumination+=windPaint*sandVerge*lerp(.92,.36,wear);
                    roadColor+=sand*illumination;
                }
                if(roadStyle.z>.001 && (mapRoadCover>.001 || buildingRoad.r>.01))
                {
                    // The road's sand color also blends through the contour so its wheel lanes do not show a hard seam.
                    float3 roadGround=factionField(baseGround,i.map*2.8,0,roadWeights);
                    track.y*=1-bridgeBlend;
                    float wheelWidth=lerp(lerp(roadStyle.x,roadStyle.y,wide),paintHalfWidth*2,pathMix);
                    roadColor=wheelWornSand(roadColor,roadGround,q,track,wheelWidth,roadStyle.z,pixelFootprint);
                }

                float paintCenter=smoothstep(.34,.85,roadCover)*(1-bridgeBlend)*(1-waterCover);
                if(centerDistance>=0 && paintCenter*max(accents.x,max(paintStyle.x,paintStyle.y))>.001)
                {
                    // The exposed winter lane is paler than the soil under its snow shoulders.
                    float coolCenter=accents.x*paintCenter*(1-smoothstep(.057,.219,centerDistance));
                    float temper=lerp(.83,1.11,noise(q*5.1+11));
                    roadColor*=lerp(1,float3(1,1.117,1.304),coolCenter*temper);
                    float centerCover=paintCenter*smoothstep(.15,.72,length(roadAxis));
                    float3 baseCenter=roadColor;
                    [loop]for(int index=0;index<=CROWN_FACTION_COUNT;index++)
                    {
                        float strength=profileWeight(roadWeights,index)*_SurfacePaint[index].x*centerCover;
                        if(strength<=.001)continue;
                        float3 strip=_CenterStrip[index].xyz;
                        if(strip.x>0)strength*=1-smoothstep(strip.x*.55,strip.x,centerDistance);
                        float layer=_PaintSources[index].x;
                        // Across is signed travel distance; it stays continuous
                        // through the centre. Fixed along-map axes avoid twisting
                        // the artwork around an arbitrary tile origin on bends.
                        float scale=_PaintSources[index].y;
                        float density=scale*max(.61*strip.y,.4752*strip.z);
                        float lod=factionLod(mapDx*density,mapDy*density);
                        float across=centerDistance*scale*.36*strip.z;
                        float along=scale*.28*strip.y;
                        float3 alongX=centerPigment(q.x*along,across*sign(centerNormal.y),layer,lod,_CenterPigment[index].w);
                        float3 alongY=centerPigment(q.y*along+.31,-across*sign(centerNormal.x),layer,lod,_CenterPigment[index].w);
                        float3 flakes=lerp(alongY,alongX,smoothstep(-.32,.32,roadAxis.x));
                        roadColor+=(flakes*_CenterPigment[index].xyz-baseCenter)*(strength*.78);
                    }
                    float chipCover=paintStyle.y*centerCover;
                    if(chipCover>.001)
                    {
                        // Sparse chips rest in the compacted bed independently of
                        // the long scuffs. Fade them below their pixel footprint.
                        float2 grains=q*float2(16.3,20.1);
                        float2 cellId=floor(grains);
                        float2 grain=frac(grains)-(.28+.44*float2(hash21(cellId+57),hash21(cellId+9)));
                        float radius=lerp(.095,.22,hash21(cellId+73));
                        float aa=min(.21,pixelFootprint*15);
                        float stone=1-smoothstep(max(0,radius-aa),radius+aa,length(grain*float2(.85,1.14)));
                        float chips=smoothstep(.53,.78,hash21(cellId+91))*stone*(1-smoothstep(.019,.043,pixelFootprint));
                        float face=smoothstep(-radius*.4,radius*.33,grain.y-grain.x*.46);
                        roadColor*=1+chipCover*chips*lerp(-.088,.17,face);
                    }
                }
                float wearShade=1;
                [branch]if(wearAmount>.001)
                {
                    wearShade+=wearAmount*pressedRoadTone(q,centerDistance,pressedWidth,centerNormal,max(snowAmount,sandVerge),pixelFootprint);
                    roadColor*=wearShade;
                }
                float gravelAmount=accents.y;
                gravelAmount*=smoothstep(.08,.45,roadCover)*(1-bridgeBlend);
                [branch]if(gravelAmount>.001)
                    roadColor*=1+gravelAmount*fineRoadGravel(q,roadAxis,pixelFootprint);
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
                float vergeClearance=max(1-max(courtyard(cell),step(.5,buildingRoad.g)),pathMix)*(1-waterCover);
                float paintedRoad=roadCover,shoulderCover=0;
                float layering=saturate(2*(edgeFeather-.20)+sandVerge*.62)*vergeClearance*(1-bridgeBlend);
                layering*=1-.71*snowAmount;
                // Carry the ground material just beyond the travelling surface.
                // Incoming turf, snow or loose sand can overlap it by different
                // amounts without moving any lane, yard or bridge boundary.
                float shoulderBand=smoothstep(-.15,-.071,edgeDistance)*(1-smoothstep(.046,.12,edgeDistance));
                layering*=shoulderBand*smoothstep(.004,.095,roadCover)*(1-smoothstep(.75,.96,roadCover));
                [branch]if(layering>.001)
                {
                    float bank=noise(q*6.4+11);
                    float crumbs=noise(q*24.3+53);
                    float apron=lerp(.047,.099,bank);
                    float foot=smoothstep(-apron,-apron*.28,edgeDistance);
                    paintedRoad=lerp(roadCover,max(roadCover,foot),layering*.64);
                    float tuft=smoothstep(.31,.77,bank+.15*crumbs);
                    float lip=lerp(-.074,.040,tuft);
                    float margin=lerp(.029,.045,max(snowAmount,saturate(sandVerge)))+pixelFootprint*.47;
                    shoulderCover=(1-smoothstep(lip-margin,lip+margin,edgeDistance))*layering;
                    shoulderCover*=.63+.30*crumbs;
                }
                source.rgb=lerp(source.rgb,roadColor,paintedRoad*(1-waterCover));
                source.rgb=lerp(source.rgb,ground,shoulderCover);
                float vergeAA=min(.24,fwidth(q.x*42-q.y*12)*.45);
                float exposedVerge=vergeClearance*(1-snowAmount);
                float neutralGround=neutralFactionWeight(factionBlend);
                float suppression=_FactionMeadowSuppression[CROWN_FACTION_COUNT]*neutralGround;
                [unroll]for(int meadowFaction=0;meadowFaction<4;meadowFaction++)
                    suppression+=_FactionMeadowSuppression[meadowFaction]*factionBlend.packed[meadowFaction];
                [unroll]for(int extraMeadowFaction=4;extraMeadowFaction<CROWN_FACTION_COUNT;extraMeadowFaction++)
                    suppression+=_FactionMeadowSuppression[extraMeadowFaction]*factionBlend.extra[extraMeadowFaction&1];
                exposedVerge*=1-saturate(suppression);
                if(roadCover>.12 && roadCover<.91 && exposedVerge>0)
                {
                    float verge=meadowVergeCoverage(q,roadCover,vergeAA)*exposedVerge;
                    source.rgb=lerp(source.rgb,ground*fixed3(1.07,1.12,1.02),verge);
                }
                float bankAccess=vergeClearance*(1-bankCover)*(1-bridgeBlend)*(1-step(.9,topology.b));
                // Keep the base road grain where a single lane fans out onto a much wider deck.
                bankAccess*=1-smoothstep(.43,.72,pathMeasures.x)*pathMix*smoothstep(0,.04,bridgeBlend);
                // Use the smooth route normal for lighting. Derivatives of the
                // eroded silhouette would light each small chip independently.
                float laneNormalWeight=centerDistance>=0?shapeStrength*(1-smoothstep(.06,.55,wide)):0;
                float2 rimNormal=lerp(inward,-centerNormal,laneNormalWeight*smoothstep(.25,.70,length(centerNormal)));
                rimNormal/=max(.1,length(rimNormal));
                float rimDistance=lerp(edgeDistance,roadEdge/clamp(roadRate,.90,1.25),laneNormalWeight);
                // The compact road density remains continuous beyond the
                // one-cell curve solver. Use it for the sand piled outside
                // the cut so a broad slope can cross the non-road tile face.
                float roadUnion=max(road*(1-buildingRoad.g),buildingRoad.r);
                float2 apronGradient=mapGradient(roadUnion,mapDx,mapDy);
                if(accents.w>.001 && bankAccess>.001)
                {
                    float dunePatch=noise(q*float2(1.37,1.08)+64);
                    float reach=smoothstep(.035,.41,roadUnion)*(1-smoothstep(.80,.98,roadUnion));
                    float flank=dot(apronGradient,normalize(float2(-1,1)))/max(.76,length(apronGradient));
                    float apron=reach*smoothstep(.16,.79,dunePatch)*(.065+.095*flank);
                    source.rgb*=1+apron*bankAccess*saturate(accents.w*1.6)*(1-roadCover);
                }
                float bankBand=smoothstep(-.155,-.096,rimDistance)*(1-smoothstep(.073,.119,rimDistance));
                // The lane distance outside a disconnected tile is a sentinel.
                bankBand*=smoothstep(-.22,-.15,roadEdge)*bankAccess;
                // Scatter the local ground pigment a short distance into the cut.
                // Sample in map space so the patches stay connected across tile faces.
                if(shoulderScatter*bankBand>.001 && rimDistance>-.025)
                {
                    float clump=noise(q*12.7+27);
                    float fleck=noise(q*45.9+8);
                    float toe=.013+.073*clump;
                    float reach=1-smoothstep(toe*.32,toe+pixelFootprint,rimDistance);
                    float loose=smoothstep(.42,.74,.61*fleck+.39*clump);
                    source.rgb=lerp(source.rgb,ground,shoulderScatter*bankBand*reach*loose);
                }
                float bankLod=factionLod(mapDx*4.4,mapDy*4.4);
                [branch]if(bankBand>.001)
                {
                    float2 rim=q-rimNormal*clamp(rimDistance,-.10,.09);
                    float swell=noise(rim*3.1+43);
                    float chips=noise(q*17.6+97);
                    float patch=smoothstep(.24,.72,swell+.16*(chips-.5));
                    float feather=max(.0025,pixelFootprint*.72);
                    if(sandVerge>.001)
                    {
                        float light=dot(rimNormal,normalize(float2(-1,1)));
                        float lee=smoothstep(-.15,.79,-light);
                        float height=patch*(.32+.68*lee);
                        float cut=rimDistance-lerp(-.012,.013,patch)-.004*(chips-.5);
                        float2 windCut=float2(q.x+q.y*.58,q.y-q.x*.58);
                        float facet=noise(windCut*float2(26,14)+23);
                        float faceWidth=.005+(.012+.019*facet)*height;
                        float top=smoothstep(-.094,-.024,cut)*(1-smoothstep(-feather,feather,cut));
                        float face=smoothstep(-feather,feather,cut)*(1-smoothstep(faceWidth-feather,faceWidth+feather,cut));
                        float shade=(1-smoothstep(faceWidth,faceWidth+.027*height+feather,cut))*smoothstep(.001,faceWidth,cut);
                        float4 paint=profileShoulder(roadWeights,.49+cut*4.4,q,rimNormal,bankLod);
                        float pigment=dot(paint.rgb,float3(.30,.59,.11));
                        float stratum=(pigment-.62)*paint.a;
                        float3 loose=ground*(1+.36*stratum+.07*height);
                        float notch=smoothstep(.35,.76,noise(rim*39+19))*(1-smoothstep(.009,.035,pixelFootprint));
                        float plane=smoothstep(.28,.68,facet);
                        float3 wall=lerp(loose,roadColor,.40)*lerp(1.00,.85,lee)*(1+.12*stratum+.090*(plane-.5)-.037*notch);
                        float3 sand=source.rgb*(1-.11*lee*height*shade);
                        sand=lerp(sand,wall,face*(.39+.61*height));
                        sand=lerp(sand,loose,top);
                        // A short diagonal score breaks the upper bench into
                        // overlapping plates. Let most scores die before the toe.
                        float slash=frac(dot(q,float2(8.7,11.8))+.88*noise(q*5.8+21)+cut*12);
                        float score=1-smoothstep(.025,.13+pixelFootprint*3,abs(slash-.47));
                        float cutEnd=(1-smoothstep(.016,.049,abs(cut+.011)))*smoothstep(.32,.73,facet);
                        sand*=1-.077*score*cutEnd*(.32+.68*lee);
                        float crest=1-smoothstep(feather,.010+feather,abs(cut+.005));
                        sand+=ground*crest*height*(.055+.060*notch);
                        source.rgb=lerp(source.rgb,sand,bankBand*saturate(sandVerge*1.6));
                    }
                    if(snowAmount>.001)
                    {
                        float snowRim=rimDistance-.037*(patch-.45);
                        float root=smoothstep(-.12,-.045,snowRim);
                        float reach=1-smoothstep(.050,.087,snowRim);
                        float shade=1-smoothstep(.010,.064+feather,abs(snowRim-.025));
                        source.rgb*=1-.10*shade*root*patch*snowAmount*bankBand;
                        source.rgb=lerp(source.rgb,ground,root*reach*snowAmount*bankBand*(.18+.42*patch));
                    }
                    if(accents.z>.001)
                    {
                        float across=.80+(rimDistance-.023*(patch-.45))*3.3;
                        float tuft=bankBand*smoothstep(-.085,-.038,rimDistance)*(.16+.69*patch)*smoothstep(.25,.70,chips+.15*patch);
                        [loop]for(int index=0;index<=CROWN_FACTION_COUNT;index++)
                        {
                            int owner=index==CROWN_FACTION_COUNT?-1:index;
                            float amount=profileWeight(roadWeights,index);
                            [branch]if(amount>.001 && _SurfaceAccents[index].z>0 && _RoadRibbons[index].z==0)
                            {
                                float4 blades=paintedShoulder(owner,across,q,rimNormal,bankLod);
                                float3 color=lerp(ground,blades.rgb,_SurfaceAccents[index].z);
                                source.rgb=lerp(source.rgb,color,blades.a*tuft*amount);
                            }
                        }
                    }
                }
                [branch]if(sandVerge>.001 && bankAccess>.001 && roadEdge>-.223 && rimDistance>-.221 && rimDistance<.098)
                {
                    float3 dressed=sandBenchDetail(source.rgb,ground,q,rimDistance,rimNormal,pixelFootprint);
                    source.rgb=lerp(source.rgb,dressed,bankAccess*saturate(sandVerge*1.6));
                }
                // A single painted cross-section carries material continuously from one verge to the other.
                [branch]if(ribbonWeight>.001 && bankAccess>.001 && centerDistance>=0)
                {
                    float across=centerDistance/paintHalfWidth;
                    float coverage=bankAccess*(1-smoothstep(1.18,1.68,across))*(1-smoothstep(.10,.62,wide));
                    // The junction field may close a gap between strokes. Only paint the
                    // ribbon inside its actual verge, including where nearest axes switch.
                    float pathPaintDomain=smoothstep(.27,.45,buildingRoad.b);
                    coverage*=lerp(1,pathPaintDomain,max(pathMix,buildingRoad.g));
                    coverage*=smoothstep(.12,.63,length(mapAxis));
                    // Ease the paint back into the approach or ground before leaving the traced road cell.
                    float2 local=q-cell-.5;
                    float2 neighborX=cell+float2(sign(local.x),0),neighborY=cell+float2(0,sign(local.y));
                    float4 links=roadLinksAt(cell);
                    float2 turn=roadLinkSum(links);
                    float insideBend=abs(turn.x*turn.y)*smoothstep(.025,.17,.5-length(local-turn*.5));
                    float2 joins=float2((local.x<0?links.x:links.y)*(1-courtyard(neighborX)),(local.y<0?links.w:links.z)*(1-courtyard(neighborY)));
                    float2 face=lerp(smoothstep(.005,.18,.5-abs(local)),float2(1,1),joins);
                    float tileFade=face.x*face.y;
                    // The tip closes radially. Its underlying soil has no preferred direction.
                    if(dot(links,1)<1.5)
                        tileFade*=smoothstep(-.16,.20,dot(local,roadLinkSum(links)));
                    coverage*=lerp(tileFade,1,pathMix)*track.y;
                    float angle=atan2(mapAxis.y,mapAxis.x)*.63661977;
                    int firstHeading=((int)floor(angle)+4)&3;
                    float headingBlend=smoothstep(.12,.88,frac(angle));
                    float3 underpaint=source.rgb;
                    [loop]for(int index=0;index<=CROWN_FACTION_COUNT;index++)
                    {
                        float4 ribbon=_RoadRibbons[index];
                        float opacity=coverage*profileWeight(roadWeights,index)*ribbon.z;
                        if(opacity<=.001)continue;
                        float nominalHalf=_FactionRoadStyles[index].x*.5;
                        float density=max(ribbon.y,.25*ribbon.w/nominalHalf);
                        float lod=factionLod(mapDx*density,mapDy*density);
                        float target=centerDistance+smoothstep(.65,1.1,across)*(nominalHalf-paintHalfWidth);
                        float3 color=planarRoadPaint(q,firstHeading,target,centerNormal,nominalHalf,ribbon,lod);
                        if(headingBlend>.001)
                            color=lerp(color,planarRoadPaint(q,(firstHeading+1)&3,target,centerNormal,nominalHalf,ribbon,lod),headingBlend);
                        // Where strokes converge, expose a stationary swatch of the roadbed.
                        // An inner shoulder clips it to the lane instead of folding the outer strip into the turn.
                        float pocket=max(insideBend*(1-pathMix),1-smoothstep(.55,.87,paintHalfWidth/nominalHalf));
                        pocket*=lerp(smoothstep(.005,.14,.5-max(abs(local.x),abs(local.y))),1,pathMix)*
                                smoothstep(.55,.89,roadCover)*(1-smoothstep(.60,1,across));
                        if(pocket>.001)
                        {
                            float acrossSwatch=1.12*(abs(2*frac(dot(q,float2(-.259,.966))/(nominalHalf*2.24)+.17)-1)-.5);
                            float3 bed=roadRibbonColor(dot(q,float2(.966,.259))*ribbon.y+.37,acrossSwatch,ribbon.x,lod);
                            color=lerp(color,bed,pocket);
                        }
                        color*=lerp(1,wearShade,.70);
                        source.rgb+=opacity*(color-underpaint);
                    }
                }
                if(ribbonGrass*bankBand>.001)
                    source.rgb=vergeGrass(source.rgb,ground,q,rimDistance,rimNormal,pixelFootprint,ribbonGrass*bankBand);
                [branch]if(snowAmount*bankAccess>.001 && roadCover<.99 && (road>.0001 || pathMix>.01))
                {
                    float2 drift=outerSnowDrifts(q,pathMix,buildingRoad.b,rimNormal,rimDistance)*snowAmount*bankAccess*(1-roadCover);
                    source.rgb*=1-drift.x*float3(.22,.175,.105);
                    source.rgb=lerp(source.rgb,float3(.97,.96,.965),drift.y*.78);
                }
                float snowPatch=noise(q*6.7+12);
                float snowAcross=lerp(.35,.95,saturate((roadUnion-.35)/.6));
                float snowLod=factionLod(ddx(q)*float2(2,.25),ddy(q)*float2(2,.25));
                // Density derivatives select the along-road direction and a fixed map-space light.
                float2 normal=mapGradient(roadUnion,mapDx,mapDy);
                float horizontal=abs(normal.y)/max(.00001,abs(normal.x)+abs(normal.y));
                float4 snowBank=0;
                if(snowAmount>.001 && bankCover>0)
                {
                    [loop]for(int index=0;index<CROWN_FACTION_COUNT;index++)
                    {
                        float amount=profileWeight(factionBlend,index)*_FactionEdgeStyles[index].w;
                        if(amount<=0)continue;
                        float4 x=borderTexture(index,snowAcross,q.x,snowLod),y=borderTexture(index,snowAcross,q.y,snowLod);
                        snowBank+=lerp(y,x,horizontal)*(amount/snowAmount);
                    }
                }
                snowBank.rgb*=1+dot(normal/max(.00001,length(normal)),normalize(float2(-1,1)))*.10;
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
                [branch] if(_BankTileSize>0 && deck<.01)
                {
                    float4 props=riverProps(riverPosition);
                    source.rgb=props.rgb+source.rgb*(1-props.a);
                }
                // Preview composition; the battlefield draws hills and groves at cell depth.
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
                if(_RangeBounds.z>0)
                {
                    float2 ridgeUv=(q-_RangeBounds.xy)/_RangeBounds.zw;
                    float2 shadeUv=ridgeUv-float2(.11,-.084)/_RangeBounds.zw;
                    fixed shade=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_RangeTex,_BakedSurface,saturate(shadeUv),3.6).a;
                    if(all(shadeUv>=0) && all(shadeUv<=1))source.rgb=lerp(source.rgb,fixed3(.14,.11,.10),shade*.47);
                    fixed4 ridge=UNITY_SAMPLE_TEX2D_SAMPLER(_RangeTex,_BakedSurface,saturate(ridgeUv));
                    if(all(ridgeUv>=0) && all(ridgeUv<=1))source.rgb=lerp(source.rgb,ridge.rgb,ridge.a);
                }
                // Individual trees are assembled once and shared by every receiving cell.
                fixed4 forest=tex2D(_ForestSurface,q/_MapSize.xy)*_ForestOpacity;
                source.rgb=forest.rgb+source.rgb*(1-forest.a);
                if(_PreviewCell.w>.5 && _PreviewCell.z>.5 && centerDistance>=0)
                {
                    float guide=1-smoothstep(.012,.012+max(.003,pixelFootprint),centerDistance);
                    source.rgb=lerp(source.rgb,float3(1,.88,.26),guide*(1-buildingRoad.g));
                }
                source*=i.color;
                source.rgb*=terrainTint(q);
                source.rgb=applyBoardShadow(source.rgb,i.shadowScreen,1);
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
