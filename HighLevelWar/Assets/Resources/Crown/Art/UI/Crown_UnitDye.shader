Shader "Crown/UnitDye"
{
    Properties
    {
        _CrownUvRect ("Sprite UV rectangle", Vector) = (0,0,1,1)
        _GroundCutCount ("Building ground cut edges", Int) = 0
        _ArchitectureUvRect ("Building animation frame", Vector) = (0,0,1,1)
        _ArchitecturePose ("Building animation pose", Vector) = (0,0,1,1)
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TeamColor ("Player color", Color) = (0.66,0.2,0.28,1)
        _AvatarMask ("Portrait dye masks", 2D) = "black" {}
        _AvatarMaskRect ("Portrait mask UV rectangle", Vector) = (0,0,0,0)
        _SourceProfile ("Source palette: red / teal / blue / flash / HQ cyan / goblin flags / saturated red / muted blue", Float) = 0
        _DyeProtectCount ("Dye exclusion region count", Float) = 0
        _DyeProtectRect0 ("Dye exclusion region 0", Vector) = (0,0,0,0)
        _DyeProtectRect1 ("Dye exclusion region 1", Vector) = (0,0,0,0)
        _DyeProtectRect2 ("Dye exclusion region 2", Vector) = (0,0,0,0)
        _DyeProtectRect3 ("Dye exclusion region 3", Vector) = (0,0,0,0)
        _Desaturation ("Acted desaturation", Range(0,1)) = 0
        _PriestWhite ("Priest ivory vestments", Range(0,1)) = 0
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            float4 _CrownUvRect;
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 local:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            sampler2D _AvatarMask;
            float4 _AvatarMaskRect;
            #include "Crown_BuildingGround.cginc"
            float4 _ArchitectureUvRect,_ArchitecturePose;
            fixed4 _Color, _TextureSampleAdd, _TeamColor;
            float4 _ClipRect;
            float _SourceProfile;
            float _DyeProtectCount;
            float4 _DyeProtectRect0,_DyeProtectRect1,_DyeProtectRect2,_DyeProtectRect3;
            float _Desaturation;
            float _PriestWhite;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv*_CrownUvRect.zw+_CrownUvRect.xy;o.color=v.color*_Color;return o;
            }
            float protectedArea(float2 uv,float4 r)
            {
                return step(r.x,uv.x)*step(uv.x,r.x+r.z)*step(r.y,uv.y)*step(uv.y,r.y+r.w)*
                    step(.00001,r.z)*step(.00001,r.w);
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv)+_TextureSampleAdd;
                if(_GroundCutCount>0)
                {
                    float2 localUv=(i.uv-_ArchitectureUvRect.xy)/_ArchitectureUvRect.zw;
                    float2 modelUv=(localUv-.5)*_ArchitecturePose.zw+_ArchitecturePose.xy+.5;
                    c.a*=1-groundCut(modelUv);clip(c.a-.001);
                }
                float3 rgb=c.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=LinearToGammaSpace(rgb);
                #endif
                float hi=max(rgb.r,max(rgb.g,rgb.b)),lo=min(rgb.r,min(rgb.g,rgb.b));
                float chroma=hi-lo;
                // Red cloth excludes orange leather/skin; cyan and blue exclude low-chroma steel.
                float scale=max(hi,.03);
                float red=smoothstep(.15,.35,(rgb.r-max(rgb.g,rgb.b))/scale)*(1-smoothstep(.18,.25,(rgb.g-rgb.b)/max(chroma,.01)));
                float teal=smoothstep(.12,.3,(min(rgb.g,rgb.b)-rgb.r)/scale)*(1-smoothstep(.025,.12,(rgb.b-rgb.g)/scale));
                float blue=smoothstep(.16,.38,(rgb.b-rgb.r)/scale)*smoothstep(.04,.2,(rgb.b-rgb.g)/scale);
                float mask=(_SourceProfile<.5?red:_SourceProfile<1.5?teal:blue)*smoothstep(.22,.42,chroma/scale);
                if(_SourceProfile>3.5)mask=smoothstep(.12,.3,(min(rgb.g,rgb.b)-rgb.r)/scale)*smoothstep(.22,.42,chroma/scale);
                // This profile is assigned only to Goblin flags and headquarters, never green skin.
                if(_SourceProfile>4.5 && _SourceProfile<5.5)mask=smoothstep(-.04,.015,(rgb.g-max(rgb.r,rgb.b))/scale)*
                    smoothstep(.12,.32,(min(rgb.r,rgb.g)-rgb.b)/scale);
                // Saturated red textiles share a hue with pink skin. Keep pale skin out of this palette.
                if(_SourceProfile>5.5 && _SourceProfile<6.5)mask=red*smoothstep(.54,.68,chroma/scale);
                // Muted blue textiles retain their hue while excluding near-neutral steel and fur.
                if(_SourceProfile>6.5 && _SourceProfile<7.5)mask=smoothstep(.035,.08,(rgb.b-rgb.r)/scale)*
                    smoothstep(.025,.065,(rgb.b-rgb.g)/scale)*smoothstep(.085,.13,chroma/scale);
                // Morgan's wine-red cloth is cooler than the warm wyvern membranes and leather.
                if(_SourceProfile>7.5)mask=smoothstep(.15,.35,(rgb.r-max(rgb.g,rgb.b))/scale)*
                    (1-smoothstep(-.01,.11,(rgb.g-rgb.b)/max(chroma,.01)))*smoothstep(.24,.45,chroma/scale);
                float3 target=_TeamColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                target=LinearToGammaSpace(target);
                #endif
                // Retain the source's light/shadow and a small neutral highlight component.
                float3 dyed=saturate(target*(hi/.7)+(1-target)*lo*.12);
                float2 poseUv=(i.uv-_CrownUvRect.xy)/_CrownUvRect.zw;
                float excluded=0;
                if(_DyeProtectCount>.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect0));
                if(_DyeProtectCount>1.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect1));
                if(_DyeProtectCount>2.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect2));
                if(_DyeProtectCount>3.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect3));
                mask*=1-excluded;
                if (_AvatarMaskRect.z > 0)
                    mask = tex2D(_AvatarMask, _AvatarMaskRect.xy + poseUv * _AvatarMaskRect.zw).a;
                rgb=lerp(rgb,dyed,mask);
                // Priest linen stays ivory; colored vestments retain the full faction dye.
                // Whitening must not wash out the red-source shoulder cloth and trim.
                float linen=(1-smoothstep(.12,.24,chroma))*smoothstep(.55,.85,lo);
                rgb=lerp(rgb,float3(1,.995,.98)*(.22+.78*hi),linen*_PriestWhite*.7);
                rgb=lerp(rgb,dot(rgb,float3(.299,.587,.114)).xxx,_Desaturation);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=GammaToLinearSpace(rgb);
                #endif
                // Profile 3 is the shared hit overlay: preserve sprite alpha, replace its color with white.
                c.rgb=_SourceProfile>2.5 && _SourceProfile<3.5?float3(1,1,1):rgb;c*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
