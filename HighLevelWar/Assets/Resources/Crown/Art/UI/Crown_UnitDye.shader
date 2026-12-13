Shader "Crown/UnitDye"
{
    Properties
    {
        _CrownUvRect ("Sprite UV rectangle", Vector) = (0,0,1,1)
        _GroundCutCount ("Building ground cut edges", Int) = 0
        _ArchitectureUvRect ("Building animation frame", Vector) = (0,0,1,1)
        _ArchitecturePose ("Building animation pose", Vector) = (0,0,1,1)
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _FormFrom ("Current form", 2D) = "black" {}
        [PerRendererData] _FormTo ("Next form", 2D) = "black" {}
        [PerRendererData] _FormPhase ("Active, progress, reverse, seed", Vector) = (0,0,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        _TeamColor ("Player color", Color) = (0.66,0.2,0.28,1)
        _AvatarMask ("Portrait dye masks", 2D) = "black" {}
        _AvatarMaskRect ("Portrait mask UV rectangle", Vector) = (0,0,0,0)
        _SourceProfile ("Source palette: red / teal / blue / flash / cyan / flags / brown / muted blue / wine / quilt / wool / dark cloth / ochre / leaves / slate / flag teal", Float) = 0
        _DyeProtectCount ("Dye exclusion region count", Float) = 0
        _DyeProtectRect0 ("Dye exclusion region 0", Vector) = (0,0,0,0)
        _DyeProtectRect1 ("Dye exclusion region 1", Vector) = (0,0,0,0)
        _DyeProtectRect2 ("Dye exclusion region 2", Vector) = (0,0,0,0)
        _DyeProtectRect3 ("Dye exclusion region 3", Vector) = (0,0,0,0)
        _Desaturation ("Acted desaturation", Range(0,1)) = 0
        _PriestWhite ("Priest ivory vestments", Range(0,1)) = 0
        _UnitFinish ("Warm ink / brush relief / outline / matte highlights", Vector) = (0,0,0,0)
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
            float4 _UnitFinish, _MainTex_TexelSize;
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
            // Sample the original drawing, never the player palette. Transparent neighbours
            // contribute to the silhouette but not to the light/dark contrast inside it.
            float2 inkSample(float2 uv,float2 dx,float2 dy,float center)
            {
                float2 inset=.5*abs(_MainTex_TexelSize.xy);
                float2 lo=_CrownUvRect.xy,hi=lo+_CrownUvRect.zw;
                float2 p=clamp(uv,min(lo,hi)+inset,max(lo,hi)-inset);
                float4 s=tex2Dgrad(_MainTex,p,dx,dy);
                #ifndef UNITY_COLORSPACE_GAMMA
                s.rgb=LinearToGammaSpace(s.rgb);
                #endif
                return float2(lerp(center,dot(s.rgb,float3(.299,.587,.114)),s.a),s.a);
            }
            // Interpolated flecks in sprite space stay attached to the artwork as the camera pans.
            float brushValue(float2 p)
            {
                float2 f=frac(p);
                f=f*f*(3-2*f);
                float4 lattice=dot(floor(p),float2(.1031,.11369))+float4(0,.1031,.11369,.21679);
                float4 h=frac(lattice);
                h=frac((h+31.32)*h*37.21);
                return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y)-.5;
            }
            float3 finishUnit(float3 rgb,float2 uv,float center,float chroma)
            {
                float2 dx=ddx(uv),dy=ddy(uv);
                float2 texel=max(abs(_MainTex_TexelSize.xy),.00001);
                float radius=clamp(max(_MainTex_TexelSize.z,_MainTex_TexelSize.w)*.0038,1,2.2);
                float2 stepUv=max(texel*radius,.7*(abs(dx)+abs(dy)));
                float2 l=inkSample(uv-float2(stepUv.x,0),dx,dy,center);
                float2 r=inkSample(uv+float2(stepUv.x,0),dx,dy,center);
                float2 d=inkSample(uv-float2(0,stepUv.y),dx,dy,center);
                float2 u=inkSample(uv+float2(0,stepUv.y),dx,dy,center);
                float edge=1-min(min(l.y,r.y),min(u.y,d.y));
                float detail=center-.25*(l.x+r.x+u.x+d.x);
                float2 diagonal=stepUv*float2(-2.6,3.4);
                float2 nw=inkSample(uv+diagonal,dx,dy,center);
                float2 se=inkSample(uv-diagonal,dx,dy,center);
                float planes=center-.5*(nw.x+se.x);

                // Replace pure black strokes with dark umber. Keep a narrow warm glint
                // on the lit side of a crease without fading the outside silhouette.
                float ink=1-smoothstep(.035,.235,center);
                float rim=saturate((center-min(d.x,r.x))*.95)*smoothstep(.12,.42,center);
                rgb+=_UnitFinish.x*(ink*float3(.125,.081,.062)+rim*float3(.105,.075,.043));

                float2 p=(uv-_CrownUvRect.xy)/(texel*radius);
                float2 stroke=float2(.84*p.x+.54*p.y,.84*p.y-.54*p.x);
                float footprint=max(length(dx/texel),length(dy/texel))/radius;
                float grain=brushValue(stroke*float2(.32,.76))*(1-smoothstep(.65,2.1,footprint));
                grain+=.65*brushValue(stroke.yx*float2(.13,.33))*(1-smoothstep(1.4,4.5,footprint));
                float relief=clamp(.31*detail+.21*planes+.095*(se.x-nw.x),-.09,.085);
                float body=smoothstep(.065,.3,center)*(1-.72*edge);
                rgb+=_UnitFinish.y*body*(relief+.115*grain+.052*(se.y-nw.y))*float3(1,.95,.87);

                float outline=saturate(.87*edge+.48*max(-detail,0));
                rgb=lerp(rgb,float3(.115,.066,.05),_UnitFinish.z*outline);
                float shine=smoothstep(.62,.98,center)*(1-smoothstep(.09,.34,chroma));
                return saturate(rgb)*(1-shine*_UnitFinish.w*float3(.115,.155,.18));
            }
            sampler2D _FormFrom, _FormTo;
            float4 _FormPhase, _FormCanvas, _FromPose, _ToPose, _FromUV, _ToUV;

            float formAlpha(sampler2D image,float2 uv,float4 atlas)
            {
                float2 inside=step(abs(uv-.5),.5);
                return tex2D(image,atlas.xy+saturate(uv)*atlas.zw).a*inside.x*inside.y;
            }

            // The coarse alpha guides the contour between poses without displacing any UVs.
            float formContour(sampler2D image,float2 uv,float4 atlas,float softness)
            {
                float sharp=formAlpha(image,uv,atlas);
                float2 radius=atlas.zw*.085;
                float2 sampleUV=atlas.xy+clamp(uv,.045,.955)*atlas.zw;
                float soft=tex2Dgrad(image,sampleUV,float2(radius.x,0),float2(0,radius.y)).a;
                float2 inside=step(abs(uv-.5),.5);
                return lerp(sharp,soft*inside.x*inside.y,softness);
            }

            // Isolated from normal dyeing. The two registered poses share a padded quad.
            fixed4 formShadow(float2 uv,float opacity)
            {
                float t=_FormPhase.y,rev=_FormPhase.z;
                float k=smoothstep(.12,.86,t);
                float pulse=4*k*(1-k);
                float2 pos=(uv-.5)*_FormCanvas.zw+_FormCanvas.xy;
                float2 center=lerp(_FromPose.xy,_ToPose.xy,k);
                float2 size=lerp(abs(_FromPose.zw),abs(_ToPose.zw),k);
                float2 p=(pos-center)/max(size,.001);
                float2 oldUV=.5+(pos-_FromPose.xy)/_FromPose.zw;
                float2 newUV=.5+(pos-_ToPose.xy)/_ToPose.zw;
                float a=formContour(_FormFrom,oldUV,_FromUV,.74*pulse);
                float b=formContour(_FormTo,newUV,_ToUV,.74*pulse);
                float field=lerp(a,b,k);
                float alpha=lerp(field,smoothstep(.28,.52,field),pulse);
                float shade=lerp(1-k,k,rev);
                float3 ghost=lerp(float3(.012,.009,.021),float3(1,1,1),shade);

                // Stagger thin, tapered tufts launched from opaque parts of the body.
                float2 grid=p*float2(12,8);
                float lane=floor(grid.x)+_FormPhase.w*17.7;
                float seed=frac(sin(lane*78.233)*4375.54);
                float age=frac(t*1.65+seed);
                float2 travel=float2(.38*sin(age*5+seed*25),age*(2.8+seed*2.2));
                float2 cell=floor(grid-travel);
                float h=frac(sin(dot(cell,float2(12.9898,78.233))+_FormPhase.w)*14375.6);
                float2 root=(cell+.5)/float2(12,8);
                float2 strand=grid-travel-cell-.5;
                float y=strand.y/(.22+.22*h);
                float x=strand.x+.14*y*y+(.18-h*.36)*y;
                float width=.11*(1-abs(y));
                float aa=clamp(fwidth(x)*.45,.015,.12);
                float hair=(1-smoothstep(width-aa,width+aa,abs(x)))*saturate(1-abs(y));
                float mask=max(formAlpha(_FormFrom,.5+root*sign(_FromPose.zw),_FromUV),
                               formAlpha(_FormTo,.5+root*sign(_ToPose.zw),_ToUV));
                hair*=mask*pulse*saturate(6*age)*saturate(5*(1-age))*step(.23,h);
                float3 fur=lerp(float3(.045,.025,.052),float3(.8,.84,.95),step(.74,h));
                float coverage=hair+alpha*(1-hair);
                clip(coverage-.005);
                return fixed4(lerp(ghost,fur,hair/max(.005,coverage)),coverage*opacity);
            }

            fixed4 frag(v2f i):SV_Target
            {
                UNITY_BRANCH if(_FormPhase.x>.5)return formShadow(i.uv,i.color.a);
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
                float2 poseUv=(i.uv-_CrownUvRect.xy)/_CrownUvRect.zw;
                float red=smoothstep(.15,.35,(rgb.r-max(rgb.g,rgb.b))/scale)*(1-smoothstep(.18,.25,(rgb.g-rgb.b)/max(chroma,.01)));
                float teal=smoothstep(.12,.3,(min(rgb.g,rgb.b)-rgb.r)/scale)*(1-smoothstep(.025,.12,(rgb.b-rgb.g)/scale));
                float blue=smoothstep(.16,.38,(rgb.b-rgb.r)/scale)*smoothstep(.04,.2,(rgb.b-rgb.g)/scale);
                float mask=(_SourceProfile<.5?red:_SourceProfile>14.5?teal:blue)*smoothstep(.22,.42,chroma/scale);
                if(_SourceProfile>3.5 && _SourceProfile<4.5)mask=smoothstep(.12,.3,(min(rgb.g,rgb.b)-rgb.r)/scale)*smoothstep(.22,.42,chroma/scale);
                // This profile is assigned only to Goblin flags and headquarters, never green skin.
                if(_SourceProfile>4.5 && _SourceProfile<5.5)mask=smoothstep(-.04,.015,(rgb.g-max(rgb.r,rgb.b))/scale)*
                    smoothstep(.12,.32,(min(rgb.r,rgb.g)-rgb.b)/scale);
                // Green mantles can be much darker and less saturated than the flag artwork.
                if(_SourceProfile>.5 && _SourceProfile<1.5)
                    mask=smoothstep(.02,.095,(rgb.g-rgb.r)/scale)*smoothstep(.01,.09,(rgb.b-rgb.r)/scale)*
                         (1-smoothstep(.04,.13,(rgb.b-rgb.g)/scale));
                // Muted blue cloth and roof tiles. Do not recolor the dark openings in stonework.
                if((_SourceProfile>6.5 && _SourceProfile<7.5) || (_SourceProfile>13.5 && _SourceProfile<14.5))
                {
                    mask=smoothstep(.035,.08,(rgb.b-rgb.r)/scale)*smoothstep(.025,.065,(rgb.b-rgb.g)/scale)*
                         smoothstep(.085,.13,chroma/scale);
                    if(_SourceProfile>13.5)mask*=smoothstep(.16,.27,hi);
                }
                // Natural markings, dark scarves, straw skirts and leaf coverings.
                if((_SourceProfile>5.5 && _SourceProfile<6.5) || (_SourceProfile>10.5 && _SourceProfile<13.5))
                {
                    float warmth=(rgb.r-max(rgb.g,rgb.b))/scale;
                    float hue=(rgb.g-rgb.b)/max(chroma,.01);
                    if(_SourceProfile<6.5)
                        mask=smoothstep(.12,.22,warmth)*(1-smoothstep(.30,.39,hue))*smoothstep(.13,.23,hi)*
                             (1-smoothstep(.49,.65,hi))*smoothstep(.035,.11,hue);
                    else if(_SourceProfile<11.5)
                        // Scarves sit above the rider's leather gear and the mount's coat.
                        mask=smoothstep(.03,.086,warmth)*(1-smoothstep(.35,.49,chroma/scale))*smoothstep(.085,.14,hi)*
                             (1-smoothstep(.345,.43,hi))*(1-smoothstep(.51,.60,hue))*smoothstep(.455,.596,poseUv.y);
                    else if(_SourceProfile<12.5)
                        mask=smoothstep(.16,.235,warmth)*smoothstep(.43,.56,chroma/scale)*smoothstep(.45,.59,hi)*
                             (1-smoothstep(.62,.68,hue));
                    else
                        mask=smoothstep(.03,.1,(min(rgb.r,rgb.g)-rgb.b)/scale)*smoothstep(.44,.56,chroma/scale);
                }
                // Morgan's wine-red cloth is cooler than the warm wyvern membranes and leather.
                if(_SourceProfile>7.5 && _SourceProfile<8.5)mask=smoothstep(.15,.35,(rgb.r-max(rgb.g,rgb.b))/scale)*
                    (1-smoothstep(-.01,.11,(rgb.g-rgb.b)/max(chroma,.01)))*smoothstep(.24,.45,chroma/scale);
                // Northern wool may be warmer than blue. Leather lacks the violet component.
                // Bright cyan strokes and icy highlights must stay outside the cloth dye.
                if(_SourceProfile>8.5 && _SourceProfile<10.5)
                {
                    float wool=smoothstep(-.014,.042,(rgb.b-rgb.g)/scale)*smoothstep(-.26,-.13,(rgb.b-rgb.r)/scale);
                    float quilt=smoothstep(-.075,.008,(rgb.b-rgb.g)/scale)*smoothstep(-.36,-.24,(rgb.b-rgb.r)/scale);
                    mask=(_SourceProfile<9.5?quilt:wool)*(1-smoothstep(.60,.79,hi))*smoothstep(.08,.17,hi);
                }
                float3 target=_TeamColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                target=LinearToGammaSpace(target);
                #endif
                // Retain the source's light/shadow and a small neutral highlight component.
                float lightness=(_SourceProfile>10.5 && _SourceProfile<11.5)?hi*1.58:hi;
                float3 dyed=saturate(target*(lightness/.7)+(1-target)*lo*.12);
                float excluded=0;
                if(_DyeProtectCount>.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect0));
                if(_DyeProtectCount>1.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect1));
                if(_DyeProtectCount>2.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect2));
                if(_DyeProtectCount>3.5)excluded=max(excluded,protectedArea(poseUv,_DyeProtectRect3));
                // A tool can overlap the coat. Keep the warmer stitching behind its neutral steel.
                if(_SourceProfile>8.5 && _SourceProfile<9.5)
                    excluded*=1-smoothstep(.105,.17,(rgb.r-rgb.g)/scale);
                mask*=1-excluded;
                if (_AvatarMaskRect.z > 0)
                    mask = tex2D(_AvatarMask, _AvatarMaskRect.xy + poseUv * _AvatarMaskRect.zw).a;
                float3 sourceRgb=rgb;
                rgb=lerp(rgb,dyed,mask);
                // Priest linen stays ivory; colored vestments retain the full faction dye.
                // Whitening must not wash out the red-source shoulder cloth and trim.
                float linen=(1-smoothstep(.12,.24,chroma))*smoothstep(.55,.85,lo);
                rgb=lerp(rgb,float3(1,.995,.98)*(.22+.78*hi),linen*_PriestWhite*.7);
                UNITY_BRANCH
                if(any(_UnitFinish>0))
                    rgb=finishUnit(rgb,i.uv,dot(sourceRgb,float3(.299,.587,.114)),chroma);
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
