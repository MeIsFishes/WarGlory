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
        _DetailTex ("Meadow detail atlas (2 by 2)", 2D) = "black" {}
        _RockTex ("Mountain and hill atlas (2 by 2)", 2D) = "black" {}
        _ShoreTex ("River stone atlas (2 by 2)", 2D) = "black" {}
        _WetCells ("Derived water topology", 2D) = "black" {}
        _ForestSurface ("Cached individual forest", 2D) = "black" {}
        _ForestOpacity ("Forest contribution",Float)=1
        _BakedSurface ("Cached continuous terrain", 2D) = "black" {}
        _UseBakedSurface ("Use cached terrain", Float) = 0
        [HideInInspector] _UseFactionTransition ("Blend terrain caches", Float) = 0
        [HideInInspector] _FactionSourceSurface ("Preserved terrain", 2D) = "black" {}
        [HideInInspector] _FactionFromCells ("Source weights", 2D) = "black" {}
        [HideInInspector] _FactionToCells ("Target weights", 2D) = "black" {}
        _FactionCells ("Derived faction ownership", 2D) = "black" {}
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
            sampler2D _MainTex,_GroundTex,_WaterTex,_DetailTex,_RockTex,_ShoreTex,_WetCells;
            sampler2D _BuildingRoads;
            UNITY_DECLARE_TEX2D(_BakedSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionSourceSurface);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionFromCells);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionToCells);
            sampler2D _ForestSurface;
            float _UseFactionTransition;
            float _UseBakedSurface;
            float _ForestOpacity;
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
                        float progress=magnitude>.00001?saturate(dot(current-from,delta)/magnitude):1;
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
                fixed3 ground=paintedField(_GroundTex,i.map*2.8);
                float4 factionBlend=factionWeights(q);
                ground=factionField(ground,i.map*2.8,0,factionBlend);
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
                // Low meadow details are anchored independently of the receiving cell.
                [unroll] for(int dy=-1;dy<=1;dy++)
                [unroll] for(int dx=-1;dx<=1;dx++)
                {
                    float2 origin=cell+float2(dx,dy);
                    if(any(origin<0) || any(origin>=_MapSize.xy))continue;
                    float tag=tagAt(origin).a;
                    if(tag>.1)
                    {
                        float variant=floor(tag*5+.5)-1,seed=hash21(origin+37);
                        float size=variant>2.5?.16+.06*seed:.38+.08*seed;
                        float2 center=.32+.36*float2(hash21(origin+11),hash21(origin+29));
                        float2 uv=(q-origin-center)/size+.5;
                        float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                        uv.x=seed>.5?1-uv.x:uv.x;
                        float2 quadrant=float2(fmod(variant,2),1-floor(variant/2));
                        // The grass crop excludes the two pebbles in the atlas quadrant.
                        float2 detailUv=variant>2.5?lerp(float2(.66,.21),float2(.80,.345),clamp(uv,.002,.998)):
                            (quadrant+clamp(uv,.002,.998))*.5;
                        fixed4 detail=tex2D(_DetailTex,detailUv);
                        if(variant>2.5)
                        {detail.rgb=factionField(detail.rgb,i.map*2.8,0,factionBlend);float4 detailWeights=factionWeights(origin+.5);detail.a*=dot(detailWeights,_FactionGrassDetails)+saturate(1-dot(detailWeights,1));}
                        if(variant<2.5)
                        {
                            // Five existing rock silhouettes: the angular meadow cluster
                            // plus four shore-stone variants, all kept small on grass.
                            float stoneVariant=floor(hash21(origin+float2(113,47))*5);
                            if(stoneVariant<4)
                            {
                                float2 stoneQuadrant=float2(fmod(stoneVariant,2),1-floor(stoneVariant/2));
                                detail=tex2D(_ShoreTex,(stoneQuadrant+clamp(uv,.002,.998))*.5);
                            }
                        }
                        source.rgb=lerp(source.rgb,detail.rgb,detail.a*inside*(1-waterCover));
                    }
                }
                float3 roadMaterials;float road=roadDensity(q,roadMaterials);
                float roadCover=roadCoverage(q,road);
                fixed3 roadColor=roadSurface(q,i.map,roadMaterials);
                roadColor=factionField(roadColor,i.map*2,1,factionBlend);
                // Courtyard follows the authored footprint, never model overhang.
                float2 buildingRoad=tex2D(_BuildingRoads,q/_MapSize.xy).rg;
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
                float pathCover=smoothstep(.08,.92,buildingRoad.r+(noise(q*29)-.5)*.13);
                roadCover=max(roadCover*(1-buildingRoad.g),pathCover);
                source.rgb=lerp(source.rgb,roadColor,roadCover*(1-waterCover));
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
                // Authored village decoration remains a separate choice from terrain type.
                if(topology.a>.02 && topology.a<.04)
                {
                    fixed4 decoration=tex2D(_MainTex,i.uv);source.rgb=lerp(source.rgb,decoration.rgb,decoration.a);
                }
                // Shore rocks share edge anchors on both sides of every wet/dry boundary.
                [unroll] for(int sy=-1;sy<=1;sy++)
                [unroll] for(int sx=-1;sx<=1;sx++)
                [unroll] for(int axis=0;axis<2;axis++)
                {
                    float2 origin=cell+float2(sx,sy),direction=axis==0?float2(1,0):float2(0,1);
                    if(any(origin<0) || any(origin+direction>=_MapSize.xy))continue;
                    float4 leftTag=tagAt(origin),rightTag=tagAt(origin+direction);
                    float seed=hash21(origin+float2(axis*37,91));
                    if(abs(step(.5,leftTag.r)-step(.5,rightTag.r))>.5 && leftTag.b<.9 && rightTag.b<.9 && seed>.40)
                    {
                        float size=.62+.30*seed;
                        float2 anchor=origin+.5+direction*.5+float2(0,.10);
                        float2 uv=(q-anchor)/size+.5;
                        float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                        float variant=floor(seed*4),coverage=inside;
                        float2 quadrant=float2(fmod(variant,2),1-floor(variant/2));
                        fixed4 stone=tex2D(_ShoreTex,(quadrant+clamp(uv,.002,.998))*.5);
                        source.rgb=lerp(source.rgb,stone.rgb,stone.a*coverage);
                    }
                }
                // Fixed terrain stack: meadow, roads, rocks, then forest.
                // Every receiving cell samples the same neighbouring silhouettes.
                [unroll] for(int ry=1;ry>=-1;ry--)
                [unroll] for(int rx=-1;rx<=1;rx++)
                {
                    float2 origin=cell+float2(rx,ry);
                    if(any(origin<0) || any(origin>=_MapSize.xy))continue;
                    float tag=tex2D(_WetCells,(origin+.5)/_MapSize.xy).g;
                    bool highRock=tag>.27 && tag<.33 && tex2D(_WetCells,(origin+.5)/_MapSize.xy).r<.5;
                    bool lowRock=tag>.52 && tag<.58 && tex2D(_WetCells,(origin+.5)/_MapSize.xy).r<.5;
                    if(highRock || lowRock)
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
