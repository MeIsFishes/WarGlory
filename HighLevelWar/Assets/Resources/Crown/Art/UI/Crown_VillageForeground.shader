Shader "Crown/VillageForeground"
{
    Properties
    {
        _CrownUvRect ("Sprite UV rectangle", Vector) = (0,0,1,1)
        _GroundCutCount ("Authored ground cut edges", Int) = 0
        _AdaptRoad ("Adapt authored ground to map roads", Float) = 0
        _BuildingRoads ("Generated building roads", 2D) = "black" {}
        _WetCells ("Map topology", 2D) = "black" {}
        _MapSize ("Map size", Vector) = (1,1,0,0)
        _VillageMapRect ("Model rectangle in map cells", Vector) = (0,0,1,1)
        _RoadDirtTex ("Dirt material", 2D) = "white" {}
        _RoadGravelTex ("Gravel material", 2D) = "white" {}
        _RoadCobbleTex ("Cobble material", 2D) = "white" {}
        _RoadGround0 ("Ground region 0", Vector) = (0,0,0,0)
        _RoadGround1 ("Ground region 1", Vector) = (0,0,0,0)
        _RoadGround2 ("Ground region 2", Vector) = (0,0,0,0)
        _RoadGround3 ("Ground region 3", Vector) = (0,0,0,0)
        _RoadGround4 ("Ground region 4", Vector) = (0,0,0,0)
        _RoadGround5 ("Ground region 5", Vector) = (0,0,0,0)
        _RoadGround6 ("Ground region 6", Vector) = (0,0,0,0)
        _RoadGround7 ("Ground region 7", Vector) = (0,0,0,0)
        [HideInInspector] _ReceiveGroundShadow ("Ground regions receive board shadows", Float) = 0
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _SettlementTarget ("Complete settlement target model", 2D) = "white" {}
        _SettlementBase ("Complete settlement without the changing facility", 2D) = "white" {}
        _SettlementFrame ("Authored upgrade construction frame", 2D) = "white" {}
        _SettlementUpgrade ("Use independent upgrade frames", Float) = 0
        _SettlementRegisteredFrame ("Use registered whole construction frames", Float) = 0
        _SettlementFrameUv ("Upgrade atlas source rectangle", Vector) = (0,0,1,1)
        _SettlementFrameRect ("Upgrade frame fixed placement", Vector) = (0,0,1,1)
        _SettlementFrameRoof ("Upgrade roof in frame local coordinates", Vector) = (0,0,0,0)
        _SettlementFrameTintProfile ("Construction roof palette: terracotta / straw / slate", Float) = 0
        _SettlementTransition ("Complete model transition enabled", Float) = 0
        _SettlementProgress ("Complete model transition progress", Range(0,1)) = 0
        _SettlementReverse ("Subject demolition mode", Float) = 0
        _SettlementRegion ("Authored changing subject bounds", Vector) = (0,0,1,1)
        _SettlementBodyPose ("Growth, breakup, gravity, opacity", Vector) = (0,0,0,1)
        _SettlementSubject0 ("Changed structure region 0", Vector) = (0,0,0,0)
        _SettlementSubject1 ("Changed structure region 1", Vector) = (0,0,0,0)
        _SettlementCounts ("Authored outline vertex counts", Vector) = (0,0,0,0)
        _ColorMask ("Color mask", Float) = 15
        _VillageStencilOp ("World occlusion stencil operation", Float) = 0
        _ChromaMatte ("Use authored magenta matte", Float) = 0
        _ContactShadow ("Ground contact shadow strength", Range(0,1)) = .3
        _ContactUV ("Contact radius in sprite UV", Vector) = (.008,.008,0,0)
        _OwnershipColor ("Owner roof color", Color) = (1,1,1,1)
        _OwnershipTint ("Owner roof tint enabled", Float) = 0
        _ClothBrightness ("Authored cloth brightness", Range(.1,1)) = 1
        _ArchitectureUv ("Independent body atlas rectangle", Vector) = (0,0,1,1)
        _ArchitectureMirrorX ("Mirror complete architecture and animation", Float) = 0
        _WholeTint ("Use small authored accents", Float) = 0
        _WholeAccentSolid ("Dye all material within accent regions", Float) = 0
        _WholeAccentPalette ("Accent cloth palette: red, blue, goblin green", Float) = 2
        _ConstructionAccentPalette ("Construction cloth palette: red, blue, goblin green", Float) = 2
        _MatteFeatherUv ("Source matte fringe radius", Vector) = (.025,.025,0,0)
        _BannerProfile ("Headquarters cloth: 0 roof, 1 crimson, 2 teal, 3 goblin green, 4 blue", Float) = 0
        _RoofStraw ("Select golden straw instead of red terracotta", Float) = 0
        _Roof0 ("Roof tint region 0", Vector) = (0,0,0,0)
        _Roof1 ("Roof tint region 1", Vector) = (0,0,0,0)
        _Roof2 ("Roof tint region 2", Vector) = (0,0,0,0)
        _Roof3 ("Roof tint region 3", Vector) = (0,0,0,0)
        _Roof4 ("Roof tint region 4", Vector) = (0,0,0,0)
        _Roof5 ("Roof tint region 5", Vector) = (0,0,0,0)
        _Roof6 ("Roof tint region 6", Vector) = (0,0,0,0)
        _Roof7 ("Roof tint region 7", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        ColorMask [_ColorMask]
        // Mark the building and clear any unit silhouette behind its visible pixels.
        Stencil { Ref 128 Comp Always Pass [_VillageStencilOp] WriteMask 192 }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            // Never let an Editor Canvas draw a cyan async-compilation placeholder.
            // Both UI variants are prepared during the existing loading stage.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "Crown_BoardShadow.cginc"
            float4 _CrownUvRect;
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 local:TEXCOORD1; float4 shadowScreen:TEXCOORD2; };
            sampler2D _MainTex;
            sampler2D _SettlementTarget;
            sampler2D _SettlementBase;
            sampler2D _SettlementFrame;
            float _SettlementUpgrade;
            float _SettlementRegisteredFrame;
            float _SettlementFrameTintProfile;
            float4 _SettlementFrameUv,_SettlementFrameRect,_SettlementFrameRoof;
            float _SettlementTransition,_SettlementProgress,_SettlementReverse;
            float4 _SettlementRegion,_SettlementBodyPose;
            float _SettlementWholeConstruction;
            float4 _SettlementSubject0,_SettlementSubject1;
            float4 _SettlementEdges[16],_SettlementCounts;
            sampler2D _BuildingRoads;
            sampler2D _WetCells,_RoadDirtTex,_RoadGravelTex,_RoadCobbleTex;
            float4 _MapSize,_VillageMapRect;
            float _AdaptRoad,_ReceiveGroundShadow;
            #include "Crown_BuildingGround.cginc"
            float4 _RoadGround0,_RoadGround1,_RoadGround2,_RoadGround3,_RoadGround4,_RoadGround5,_RoadGround6,_RoadGround7;
            #include "Crown_RoadField.cginc"
            float groundRegion(float2 uv,float4 r)
            {
                float2 halfSize=(r.zw-r.xy)*.5;
                float radius=min(halfSize.x,halfSize.y)*.75;
                float2 d=abs(uv-(r.xy+r.zw)*.5)-halfSize+radius;
                float interior=radius-length(max(d,0))-min(max(d.x,d.y),0);
                // Feather inside the authored safe region; never reach into architecture.
                // Narrow paths must still have an opaque interior. A fixed .025 UV
                // feather consumed their whole width, leaving the old dirt visible.
                float feather=min(.025,min(halfSize.x,halfSize.y)*.45);
                float edgeNoise=(noise(uv*190)-.5)*min(.005,feather*.4);
                return smoothstep(0,max(.0001,feather),interior+min(0,edgeNoise))*step(.001,r.z-r.x)*step(.001,r.w-r.y);
            }
            float _ChromaMatte;
            float _ContactShadow;
            float4 _ContactUV;
            float4 _ClipRect;
            float4 _Roof0,_Roof1,_Roof2,_Roof3,_OwnershipColor;
            float4 _Roof4,_Roof5,_Roof6,_Roof7;
            float _OwnershipTint,_RoofStraw,_BannerProfile,_WholeTint,_WholeAccentSolid;
            float _WholeAccentPalette,_ConstructionAccentPalette;
            float _ClothBrightness;
            float4 _MatteFeatherUv;
            float4 _ArchitectureUv;
            float _ArchitectureMirrorX;
            v2f vert(appdata v) { v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.shadowScreen=ComputeScreenPos(o.vertex);o.uv=v.uv*_CrownUvRect.zw+_CrownUvRect.xy;o.color=v.color;return o; }
            float inside(float2 p,float4 r)
            { return step(r.x,p.x)*step(r.y,p.y)*step(p.x,r.z)*step(p.y,r.w)*step(.0001,r.z-r.x)*step(.0001,r.w-r.y); }
            float4 premultiply(float4 c){return float4(c.rgb*c.a,c.a);}
            float4 over(float4 front,float4 back){return front+back*(1-front.a);}
            float subject(float2 uv,int start,int count,float4 bounds)
            {
                if(inside(uv,bounds)<.5)return 0;
                float parity=0;
                [loop]for(int i=0;i<count;i++)
                {
                    float4 e=_SettlementEdges[start+i];float dy=e.w-e.y;
                    if((e.y>uv.y)!=(e.w>uv.y))
                    {
                        float crossing=e.x+(uv.y-e.y)*(e.z-e.x)/dy;
                        if(uv.x<crossing)parity=1-parity;
                    }
                }
                return parity;
            }
            float changed(float4 left,float4 right)
            {
                float4 a=premultiply(left),b=premultiply(right);
                float4 d=abs(a-b);
                return step(.003,max(max(d.x,d.y),max(d.z,d.w)));
            }
            float difference(float2 uv,float4 left,float4 right)
            {
                return changed(left,right)*max(subject(uv,0,(int)_SettlementCounts.x,_SettlementSubject0),subject(uv,8,(int)_SettlementCounts.y,_SettlementSubject1));
            }
            float roofRegion(float2 uv)
            {
                float roof=max(max(inside(uv,_Roof0),inside(uv,_Roof1)),max(inside(uv,_Roof2),inside(uv,_Roof3)));
                return max(roof,max(max(inside(uv,_Roof4),inside(uv,_Roof5)),max(inside(uv,_Roof6),inside(uv,_Roof7))));
            }
            fixed4 dyeSample(fixed4 c,float roof,float construction)
            {
                float3 rgb=c.rgb,target=_OwnershipColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=LinearToGammaSpace(rgb);target=LinearToGammaSpace(target);
                #endif
                float hi=max(rgb.r,max(rgb.g,rgb.b)),lo=min(rgb.r,min(rgb.g,rgb.b));
                // Region AND red terracotta chroma: neutral masonry and dark windows stay intact.
                float terracotta=smoothstep(.18,.34,(rgb.r-max(rgb.g,rgb.b))/max(hi,.01));
                // Terracotta is red; golden timber and orange furnace light are not pigment.
                terracotta*=1-smoothstep(.25,.40,(rgb.g-rgb.b)/max(hi-lo,.01));
                float straw=smoothstep(.12,.25,(rgb.g-rgb.b)/max(hi,.01))*smoothstep(.35,.55,rgb.g)*smoothstep(0,.035,rgb.r-rgb.g);
                float slate=(1-smoothstep(.10,.22,hi-lo))*smoothstep(.18,.28,hi)*(1-smoothstep(.64,.82,hi));
                float pigmentMask=lerp(terracotta,straw,_RoofStraw);
                if(construction>.5)pigmentMask=_SettlementFrameTintProfile<.5?terracotta:_SettlementFrameTintProfile<1.5?straw:slate;
                float mask=roof*_OwnershipTint*pigmentMask;
                float chroma=hi-lo,scale=max(hi,.03);
                float red=smoothstep(.15,.35,(rgb.r-max(rgb.g,rgb.b))/scale)*(1-smoothstep(.07,.22,(rgb.g-rgb.b)/max(chroma,.01)));
                float teal=smoothstep(.12,.3,(min(rgb.g,rgb.b)-rgb.r)/scale);
                float blue=smoothstep(.16,.38,(rgb.b-rgb.r)/scale)*smoothstep(.04,.2,(rgb.b-rgb.g)/scale);
                if(_BannerProfile>.5)mask=_OwnershipTint*(_BannerProfile>1.5?teal:red)*smoothstep(.22,.42,chroma/scale);
                if(_BannerProfile>2.5)mask=roof*_OwnershipTint*
                    smoothstep(-.04,.015,(rgb.g-max(rgb.r,rgb.b))/scale)*
                    smoothstep(.12,.32,(min(rgb.r,rgb.g)-rgb.b)/scale);
                if(_BannerProfile>3.5)mask=roof*_OwnershipTint*blue*smoothstep(.22,.42,chroma/scale);
                if(_WholeTint>.5)
                {
                    float palette=construction>.5?_ConstructionAccentPalette:_WholeAccentPalette;
                    float accent=palette<1.5?red:teal;
                    if(palette>2.5)accent=smoothstep(-.04,.015,(rgb.g-max(rgb.r,rgb.b))/scale)*smoothstep(.12,.32,(min(rgb.r,rgb.g)-rgb.b)/scale);
                    if(palette>3.5)accent=blue;
                    // Authored construction cloth is independent of static model UV regions and roof pigment.
                    mask=(construction>.5?1:roof)*_OwnershipTint*lerp(accent*smoothstep(.16,.32,chroma/scale),1,_WholeAccentSolid*step(construction,.5));
                }
                // Roof pigment is weathered clay/straw, not a luminous team marker.
                // Retain authored light/shadow variation while mixing a little neutral
                // material into the chosen color; flags keep the player's exact color.
                float3 pigment=lerp(target,float3(.52,.49,.44),.24);
                if(_BannerProfile>.5||_WholeTint>.5)pigment=target;
                float3 dyed=saturate(pigment*(hi/.82)+(1-pigment)*lo*.08);
                if(_BannerProfile>.5||_WholeTint>.5)dyed=saturate((target*(hi/.7)+(1-target)*lo*.12)*_ClothBrightness);
                rgb=lerp(rgb,dyed,mask);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=GammaToLinearSpace(rgb);
                #endif
                c.rgb=rgb;
                return c;
            }
            fixed4 architecture(fixed4 c,float2 uv)
            {
                // Remove authored open-ground chroma before dyeing: a player's purple
                // pigment must never be mistaken for the artwork's magenta matte.
                float matte=_ChromaMatte*smoothstep(.12,.55,min(c.r,c.b)-c.g);
                c.a*=1-matte;
                c.rb-=_ChromaMatte*max(0,min(c.r,c.b)-c.g-.10);
                float surround=1;
                if(_WholeTint>.5)
                {
                    float2 r=_MatteFeatherUv.xy;
                    float2 atlas=_ArchitectureUv.xy+uv*_ArchitectureUv.zw;
                    surround=(tex2D(_MainTex,atlas+float2(r.x,0)).a+tex2D(_MainTex,atlas-float2(r.x,0)).a+
                        tex2D(_MainTex,atlas+float2(0,r.y)).a+tex2D(_MainTex,atlas-float2(0,r.y)).a+
                        tex2D(_MainTex,atlas+r*.707).a+tex2D(_MainTex,atlas-r*.707).a+
                        tex2D(_MainTex,atlas+float2(r.x,-r.y)*.707).a+tex2D(_MainTex,atlas+float2(-r.x,r.y)*.707).a)*.125;
                    // Reject saturated red matte residue only next to transparent source pixels.
                    // Opaque terracotta roofs and red fruit inside the painted scene are preserved.
                    float3 fringeRgb=c.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    fringeRgb=LinearToGammaSpace(fringeRgb);
                    #endif
                    float redFringe=smoothstep(.28,.48,fringeRgb.r)*(1-smoothstep(.42,.66,max(fringeRgb.g,fringeRgb.b)/max(fringeRgb.r,.01)));
                    float greenFringe=smoothstep(.50,.70,fringeRgb.g)*(1-smoothstep(.10,.30,max(fringeRgb.r,fringeRgb.b)/max(fringeRgb.g,.01)));
                    c.a*=1-max(redFringe,greenFringe)*(1-smoothstep(.30,.62,surround));
                }
                // Grass fringe alpha is baked from the full source during the existing offline export.
                return dyeSample(c,roofRegion(uv),0);
            }
            fixed4 constructionModel(float2 uv,fixed4 source,fixed4 target)
            {
                float4 result=0;
                if(_SettlementUpgrade>.5)
                {
                    // The building is painted in independent upright construction frames.
                    // Placement comes from the existing registered frame; no growth deformation.
                    float4 foundation=tex2D(_SettlementBase,uv);
                    float clear=inside(uv,_SettlementRegion+float4(-.025,-.025,.025,.025));
                    float4 backing=lerp(premultiply(architecture(source,uv)),premultiply(architecture(foundation,uv)),clear);
                    backing*=1-_SettlementWholeConstruction*clear;
                    float2 local=(uv-_SettlementFrameRect.xy)/(_SettlementFrameRect.zw-_SettlementFrameRect.xy);
                    float2 sampleUv=_SettlementFrameUv.xy+local*_SettlementFrameUv.zw;
                    float4 construction=premultiply(dyeSample(tex2D(_SettlementFrame,sampleUv),inside(local,_SettlementFrameRoof),1))*inside(uv,_SettlementFrameRect);
                    if(_SettlementRegisteredFrame>.5)
                        construction=premultiply(dyeSample(tex2D(_SettlementFrame,sampleUv),1,1))*inside(uv,_SettlementRegion)*inside(uv,_SettlementFrameRect);
                    result=over(construction,backing);
                    // Keep the independently painted construction frame until completion.
                    // The endpoint above replaces it with the full upgraded model, without
                    // double exposures between separately painted finished illustrations.
                    // A registered complete canvas owns transparent pixels as well as opaque ones.
                    // Keep the established fade for local-subject overlays and legacy body tracks.
                    if(_SettlementRegisteredFrame<.5 || _SettlementWholeConstruction<.5)
                        result=lerp(premultiply(architecture(source,uv)),result,smoothstep(0,.08,_SettlementProgress));
                }
                else if(_SettlementReverse<.5)
                {
                    // The new subject rises from its own foundation. Existing identical pixels stay fixed.
                    float growth=_SettlementBodyPose.x;
                    // Never remove fixed architecture behind a structure being erected.
                    // The completed target replaces the whole model only at the sequence endpoint.
                    float4 foundation=tex2D(_SettlementBase,uv);
                    // Clearing the previous level only blends complete, fixed models: a small
                    // registration allowance cannot deform background masonry or create holes.
                    float clear=inside(uv,_SettlementRegion+float4(-.025,-.025,.025,.025))*changed(source,foundation);
                    result=lerp(premultiply(architecture(source,uv)),premultiply(architecture(foundation,uv)),smoothstep(0,.3,growth)*clear);
                    float2 q=uv;q.y=_SettlementRegion.y+(uv.y-_SettlementRegion.y)/max(.001,growth);
                    float4 assembled=tex2D(_SettlementTarget,q);
                    float4 part=premultiply(architecture(assembled,q))*difference(q,assembled,tex2D(_SettlementBase,q))*step(.001,growth);
                    result=over(part,result);
                }
                else
                {
                    // Keep the final base intact; the changed source subject breaks into rigid masonry pieces.
                    result=premultiply(architecture(target,uv));
                    float2 size=(_SettlementRegion.zw-_SettlementRegion.xy)/3;
                    [unroll]for(int y=0;y<3;y++)[unroll]for(int x=0;x<3;x++)
                    {
                        float2 lower=_SettlementRegion.xy+float2(x,y)*size;
                        float2 center=lower+size*.5;
                        float sign=fmod(x+y*3,2)*2-1;
                        float angle=sign*_SettlementBodyPose.y*(.25+y*.12);
                        float2 shift=float2(sign*size.x*.22*_SettlementBodyPose.y,-size.y*(.7+y*.35)*_SettlementBodyPose.z);
                        float2 local=uv-center-shift;
                        float c=cos(angle),s=sin(angle);
                        float2 q=float2(c*local.x+s*local.y,-s*local.x+c*local.y)+center;
                        float valid=inside(q,float4(lower,lower+size));
                        float crack=(1-smoothstep(0,max(.00001,.018*_SettlementBodyPose.y),min(min(q.x-lower.x,lower.x+size.x-q.x),min(q.y-lower.y,lower.y+size.y-q.y))))*step(.001,_SettlementBodyPose.y);
                        float4 original=tex2D(_MainTex,q);
                        float4 part=premultiply(architecture(original,q))*difference(q,original,tex2D(_SettlementTarget,q))*valid*_SettlementBodyPose.w*(1-crack*.5);
                        result=over(part,result);
                    }
                }
                return fixed4(result.rgb/max(.00001,result.a),result.a);
            }
            fixed4 completeModel(float2 uv)
            {
                if(_ArchitectureMirrorX>.5)uv.x=1-uv.x;
                float2 atlas=_ArchitectureUv.xy+uv*_ArchitectureUv.zw;
                fixed4 source=tex2D(_MainTex,atlas);
                fixed4 model=source;
                // Day/night artwork shares registration, mirror and dye masks.
                if(_SettlementTransition>1.5)
                    model=lerp(source,tex2D(_SettlementTarget,atlas),_SettlementProgress);
                else if(_SettlementTransition>.5 && _SettlementProgress>=1)
                    model=tex2D(_SettlementTarget,uv);
                fixed4 result=architecture(model,uv);
                if(_SettlementTransition==1 && _SettlementProgress>0 && _SettlementProgress<1)
                    result=constructionModel(uv,source,tex2D(_SettlementTarget,uv));
                return result;
            }
            float coverage(float2 uv)
            {
                fixed4 sample=completeModel(uv);
                return sample.a*inside(uv,float4(0,0,1,1));
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=completeModel(i.uv);
                // Authored matte was removed in each sample before ownership dye.
                c.a*=1-groundCut(i.uv);
                bool receiveShadow=_ReceiveGroundShadow>.5 && _CrownBoardShadowActive>.5;
                float mask=0;
                if(_AdaptRoad>.5 || receiveShadow)
                    mask=max(max(max(groundRegion(i.uv,_RoadGround0),groundRegion(i.uv,_RoadGround1)),
                        max(groundRegion(i.uv,_RoadGround2),groundRegion(i.uv,_RoadGround3))),
                        max(max(groundRegion(i.uv,_RoadGround4),groundRegion(i.uv,_RoadGround5)),
                        max(groundRegion(i.uv,_RoadGround6),groundRegion(i.uv,_RoadGround7))));
                if(_AdaptRoad>.5)
                {
                    float2 q=_VillageMapRect.xy+i.uv*_VillageMapRect.zw;
                    float4 tag=tex2D(_WetCells,(floor(q)+.5)/_MapSize.xy);
                    float4 path=tex2D(_BuildingRoads,q/_MapSize.xy);
                    float mapRoad=(tag.b>.02 && tag.b<.55)?1-path.g:0;
                    // Reveal the terrain pass, including its faction transition and shoulders.
                    c.a*=1-mask*max(mapRoad,smoothstep(.02,.21,path.b));
                }
                // Only the ground pass receives contact shade. Foreground coverage
                // and stencil remain the authored building silhouette, so shade
                // cannot hide units or become a new logical village boundary.
                if(_ContactShadow>0 && _GroundCutCount==0 && i.uv.y<.42)
                {
                    float2 r=_ContactUV.xy;
                    float near=coverage(i.uv+float2(0,r.y));
                    float soft=(coverage(i.uv+float2(-r.x,r.y))+coverage(i.uv+float2(r.x,r.y))+
                        coverage(i.uv+float2(-r.x*.5,r.y*2))+coverage(i.uv+float2(r.x*.5,r.y*2)))*.25;
                    float shade=(near*.55+soft*.45)*_ContactShadow*(1-smoothstep(.22,.42,i.uv.y));
                    float under=shade*(1-c.a);
                    float alpha=c.a+under;
                    c.rgb=(c.rgb*c.a+float3(.10,.085,.065)*under)/max(alpha,.0001);
                    c.a=alpha;
                }
                c*=i.color;
                if(receiveShadow)c.rgb=applyBoardShadow(c.rgb,i.shadowScreen,mask);
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                clip(c.a-.001);return c;
            }
            ENDCG
        }
    }
}
