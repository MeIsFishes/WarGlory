Shader "Crown/ElementalHit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Quad", 2D) = "white" {}
        [PerRendererData] _ReactionTex ("Current unit frame", 2D) = "white" {}
        [PerRendererData] _ReactionRect ("Frame in texture", Vector) = (0,0,1,1)
        [PerRendererData] _Reaction ("Kind, seconds, progress, opacity", Vector) = (0,0,0,0)
        [PerRendererData] _ReactionLayout ("Quad padding XY, drawn pose size ZW", Vector) = (1.6,1.6,64,64)
        [PerRendererData] _Flash ("Flash preference", Float) = 1
        _SlowFrost ("Gradual heavy frost buildup", Float) = 0
        [PerRendererData] _Seed ("Unit seed", Float) = 0
        [PerRendererData] _CenterFireBurst ("Centered fire burst", Float) = 0
        [PerRendererData] _FireburstLayout ("Frame proportions and facing", Vector) = (1,1,1,0)
        [PerRendererData] _Effect ("Ground progress + 1, cell to center, flash", Vector) = (0,0,0,0)
        [PerRendererData] _SpellLayout ("Spell layout or head circle", Vector) = (0,0,0,0)
        [PerRendererData] _SpellScale ("Source and plane sizes", Vector) = (1,1,64,64)
        _FlameAtlas ("Flame, 12 frames in 4 columns", 2D) = "black" {}
        _Icicle ("Hanging icicle", 2D) = "black" {}
        _FleckShape ("Count, side spread, rise and radius",Vector)=(14,1,1,1)
        _FleckFade ("Delay, fade start, fade end, brightness",Vector)=(.2,.35,.98,1)
        _FleckOuter ("Particle glow",Color)=(1,.24,.025,1)
        _FleckInner ("Particle core",Color)=(1,.72,.25,1)
        _HolyMix ("Holy green and blue mix",Vector)=(.82,.69,0,0)
        _HealingMix ("Healing red, green mix, blue, original blue",Vector)=(.55,.12,.55,.22)
        _HealingWave ("Healing wave",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _ReactionTex, _FlameAtlas, _Icicle;
            float4 _ReactionRect, _Reaction, _ReactionLayout;

            // Anchors use the current frame UV. Free particles use a square 64-unit reference
            // so pose changes, raster padding and non-square frames never stretch a particle.
            float2 ParticleDelta(float2 uvOffset)
            {
                return uvOffset*(_ReactionLayout.zw/64.);
            }
            float4 _FleckShape,_FleckFade,_FleckOuter,_FleckInner,_HolyMix,_HealingMix;
            float _Flash, _Seed, _HealingWave, _CenterFireBurst, _SlowFrost;
            float4 _FireburstLayout, _Effect, _SpellLayout, _SpellScale;
            static const float SettlementFireLow=-13, SettlementFireBreached=-14;
            static const float2 SettlementFireBand=float2(.50,.75);

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 mounts01 : TEXCOORD1;
                float4 mounts23 : TEXCOORD2;
                float3 edge0 : TEXCOORD3;
                float3 edge1 : TEXCOORD4;
                float3 edge2 : TEXCOORD5;
                float3 edge3 : TEXCOORD6;
            };

            float Inside(float2 uv)
            {
                return step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
            }
            float2 FrameUV(float2 uv) { return _ReactionRect.xy+saturate(uv)*_ReactionRect.zw; }
            float AlphaLOD(float2 uv)
            {
                return tex2Dlod(_ReactionTex,float4(FrameUV(uv),0,0)).a*Inside(uv);
            }
            float4 Frame(float2 uv) { return tex2D(_ReactionTex,FrameUV(uv))*Inside(uv); }

            float Hash(float2 p)
            {
                float3 q=frac(p.xyx*.1031);
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            float2 UpperSurface(float x, bool onBody)
            {
                [loop] for(int row=0;row<40;row++)
                {
                    float2 p=float2(x,1-(row+.5)/40);
                    if(AlphaLOD(p)<.48 || AlphaLOD(p+float2(0,-.025))<.60 ||
                       AlphaLOD(p+float2(-.012,.038))>.47 || AlphaLOD(p+float2(.012,.038))>.47 ||
                       AlphaLOD(p+float2(0,.038))>.47)continue;
                    float lower=p.y, upper=p.y+.038;
                    [unroll] for(int stepIndex=0;stepIndex<4;stepIndex++)
                    {
                        float sampleY=(lower+upper)*.5;
                        if(AlphaLOD(float2(x,sampleY))>.48)lower=sampleY;
                        else upper=sampleY;
                    }
                    p.y=lower;
                    // Flames sit slightly inside the visible body; an icicle starts exactly at its upper edge.
                    if(onBody && AlphaLOD(p+float2(0,-.14))>.60)p.y-=.14;
                    return p;
                }
                return float2(-1,-1);
            }

            float2 Attachment(float x, float index, bool onBody)
            {
                x+=(Hash(float2(index,_Seed))-.5)*.065;
                float2 contact=UpperSurface(x,onBody);
                if(contact.x<0)contact=UpperSurface(lerp(x,.5,.45),onBody);
                return contact;
            }

            float3 OutlineRow(float y)
            {
                float left=2, right=-1;
                [loop] for(int column=0;column<40;column++)
                {
                    float x=(column+.5)/40;
                    if(left>1 && AlphaLOD(float2(x,y))>.45)left=x;
                    if(right<0 && AlphaLOD(float2(1-x,y))>.45)right=1-x;
                    if(left<=1 && right>=0)break;
                }
                return float3(left,right,y);
            }

            bool IsSettlementFire()
            {
                return _Effect.x==SettlementFireLow || _Effect.x==SettlementFireBreached;
            }

            float SettlementCoverage(float2 uv)
            {
                float inside=Inside(uv);
                if(_Effect.w<0)uv.x=1-uv.x;
                float4 model=tex2Dlod(_ReactionTex,float4(_SpellLayout.xy+saturate(uv)*_SpellLayout.zw,0,0));
                float matte=step(1.5,abs(_Effect.w))*smoothstep(.12,.55,min(model.r,model.b)-model.g);
                return model.a*inside*(1-matte);
            }

            bool SettlementMountPixel(float2 uv)
            {
                if(SettlementCoverage(uv)<.72 || SettlementCoverage(uv-float2(0,.024))<.65)return false;
                return max(SettlementCoverage(uv-float2(.016,0)),SettlementCoverage(uv+float2(.016,0)))>.65;
            }

            float SettlementFireSeed()
            {
                return fmod(_Effect.z,31);
            }

            float2 SettlementFireMount(int index)
            {
                int2 size=max(1,int2(round(_SpellScale.xy*_SpellLayout.zw)));
                float rowStep=1./size.y;
                float lane=(index+.5)/4;
                float x=lerp(.15,.87,lane)+(Hash(float2(index,SettlementFireSeed()))-.5)*.065;
                float placement=frac((_Effect.z+53)*.1031);
                placement*=placement+33.33;
                float stagger=frac(index*.618+frac(2*placement*placement)*.87);
                float ratio=lerp(SettlementFireBand.x,SettlementFireBand.y,stagger);

                [loop] for(int attempt=0;attempt<4;attempt++)
                {
                    float column=(floor(lerp(x,.5,attempt*.20)*size.x)+.5)/size.x;
                    int bottom=-1, top=-1;
                    [loop] for(int row=0;row<size.y;row++)
                    {
                        int fromTop=size.y-1-row;
                        if(bottom<0 && SettlementMountPixel(float2(column,(row+.5)*rowStep)))bottom=row;
                        if(top<0 && SettlementMountPixel(float2(column,(fromTop+.5)*rowStep)))top=fromTop;
                        if(bottom>=0 && top>=0)break;
                    }
                    if(bottom<0 || top<=bottom)continue;

                    float2 band=lerp((float)bottom,(float)top,SettlementFireBand);
                    int first=(int)ceil(band.x), last=(int)floor(band.y);
                    if(first>last)continue;
                    int target=clamp((int)round(lerp((float)bottom,(float)top,ratio)),first,last);
                    [loop] for(int offset=0;offset<=last-first;offset++)
                    {
                        int lower=target-offset, higher=target+offset;
                        float2 candidate=float2(column,(lower+.5)*rowStep);
                        if(lower>=first && SettlementMountPixel(candidate))return candidate;
                        candidate.y=(higher+.5)*rowStep;
                        if(offset>0 && higher<=last && SettlementMountPixel(candidate))return candidate;
                    }
                }
                return float2(-1,-1);
            }

            Varyings vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.vertex=UnityObjectToClipPos(vertex);
                float2 framePadding=_ReactionLayout.xy;
                if(_CenterFireBurst>.5 || (_Effect.x!=0 && _Effect.x!=-5))framePadding=1.6;
                if(_Effect.x==-4 && _SpellLayout.w>0)framePadding=_SpellLayout.ww;
                o.uv=(uv-.5)*framePadding+.5;
                o.mounts01=o.mounts23=-1;
                o.edge0=o.edge1=o.edge2=o.edge3=float3(2,-1,0);
                if(IsSettlementFire())
                {
                    o.uv=uv;
                    o.mounts01=float4(SettlementFireMount(0),SettlementFireMount(1));
                    o.mounts23=float4(SettlementFireMount(2),SettlementFireMount(3));
                    return o;
                }
                float kind=_Reaction.x;
                if((kind==2 || kind==4) && _CenterFireBurst<=.5)
                {
                    o.mounts01=float4(Attachment(.24,0,kind==2),Attachment(.42,1,kind==2));
                    o.mounts23=float4(Attachment(.61,2,kind==2),Attachment(.78,3,kind==2));
                }
                if(kind>=5 && kind<=6)
                {
                    o.edge0=OutlineRow(.25);
                    o.edge1=OutlineRow(.42);
                    o.edge2=OutlineRow(.59);
                    o.edge3=OutlineRow(.76);
                }
                if(_Effect.x==-4)
                {
                    // Use the current pose's head circle. Legacy frames use the silhouette.
                    float left=1,right=0;
                    [loop] for(int row=0;row<13;row++)
                    {
                        float3 span=OutlineRow((row+.5)/13);
                        left=min(left,span.x);right=max(right,span.y);
                    }
                    float center=(left+right)*.5;
                    float ratio=_SpellScale.x/max(1,_SpellScale.y);
                    if(_SpellLayout.z>0)
                        o.mounts01=float4(_SpellLayout.x,_SpellLayout.y+1.45*_SpellLayout.z*ratio,1.25*_SpellLayout.z,0);
                    else
                    {
                        float2 tip=UpperSurface(center,false);
                        if(tip.x<0)
                            [loop] for(int n=1;n<=12;n++)
                            {
                                float dx=n/40.;
                                float2 a=UpperSurface(center-dx,false),b=UpperSurface(center+dx,false);
                                tip=a.y>b.y?a:b;
                                if(tip.x>=0)break;
                            }
                        float radius=clamp(min(max(.19,right-left)*_SpellScale.x,_SpellScale.y)*.18,6,14)/max(1,_SpellScale.x);
                        o.mounts01=float4(center,tip.y<0?-1:tip.y+radius*ratio*.58,radius,0);
                    }
                    float cycle=floor(_Effect.y/.96);
                    [unroll] for(int s=0;s<2;s++)
                    {
                        float2 starOrigin=float2(center,.55);
                        [loop] for(int attempt=0;attempt<14;attempt++)
                        {
                            float key=attempt+s*23+cycle*19;
                            float2 p=float2(lerp(left,right,Hash(float2(key,4))),.20+.64*Hash(float2(key,9)));
                            if(AlphaLOD(p)>.65){starOrigin=p;break;}
                        }
                        if(s==0)o.mounts23.xy=starOrigin;else o.mounts23.zw=starOrigin;
                    }
                }
                return o;
            }

            void Over(inout float4 layer,float3 color,float opacity)
            {
                opacity=saturate(opacity);
                layer=float4(color*opacity,opacity)+layer*(1-opacity);
            }
            float SegmentDistance(float2 p,float2 a,float2 b)
            {
                float2 ab=b-a;
                return length(p-a-ab*saturate(dot(p-a,ab)/max(dot(ab,ab),.000001)));
            }

            void FlameFrame(inout float4 layer,float2 fromMount,float size,float frame)
            {
                float2 q=fromMount/size*float2(1.1,1)+float2(.5,.11);
                if(Inside(q)==0)return;
                float2 tile=float2(fmod(frame,4),2-floor(frame/4));
                float4 flame=tex2D(_FlameAtlas,(tile+clamp(q,.005,.995))/float2(4,3));
                Over(layer,flame.rgb,flame.a*.91);
            }

            void Flame(inout float4 layer,float2 uv,float2 anchor,float index,float progress)
            {
                if(anchor.x<0)return;
                float size=lerp(.20,.31,Hash(float2(index,_Seed+7)));
                FlameFrame(layer,ParticleDelta(uv-anchor),size,min(11,floor(progress*12)));
            }

            void SettlementFireCluster(inout float4 layer,float2 uv,float2 anchor,int index)
            {
                if(anchor.x<0)return;
                float2 p=(uv-anchor)*_SpellScale.zw/max(1,min(_SpellScale.z,_SpellScale.w));
                if(abs(p.x)>.30 || p.y<-.13 || p.y>.62)return;
                bool breached=_Effect.x==SettlementFireBreached;
                float seed=SettlementFireSeed();
                float light=0;
                [unroll] for(int mote=0;mote<3;mote++)
                {
                    float id=index*8+mote+seed*21;
                    float r=Hash(float2(id,2)), s=Hash(float2(id,8));
                    float progress=frac(_Effect.y/.9+r+index*.21);
                    float delay=r*_FleckFade.x;
                    if(progress<delay)continue;
                    float life=saturate((progress-delay)/(1-delay));
                    float2 origin=float2((r-.5)*.12,(s-.1)*.09);
                    float2 travel=float2((r-.5)*.35+sin(life*7+id)*.029,.18+s*.26)*life;
                    float radius=(s*.009+.005)*(1-life*.68)*(breached?1:.56);
                    float distance=length((p-origin-travel)*float2(1,.65));
                    float fade=1-smoothstep(_FleckFade.y,_FleckFade.z,life);
                    light=max(light,fade*exp(-distance/radius)*1.55);
                }
                Over(layer,_FleckOuter.rgb,light*.55);
                Over(layer,_FleckInner.rgb,light*.90);

                // The last four hit frames extinguish the flame. Keep the burning frames at 8 FPS.
                float frame=fmod(floor((_Effect.y+index*.18)*8),8);
                float size=lerp(.20,.31,Hash(float2(index,seed+7)))*(breached?1:.46);
                FlameFrame(layer,p,size,frame);
            }

            float4 SettlementFire(Varyings input)
            {
                float4 layer=0;
                SettlementFireCluster(layer,input.uv,input.mounts01.xy,0);
                SettlementFireCluster(layer,input.uv,input.mounts01.zw,1);
                SettlementFireCluster(layer,input.uv,input.mounts23.xy,2);
                SettlementFireCluster(layer,input.uv,input.mounts23.zw,3);
                float2 uv=input.uv;
                return layer*smoothstep(0,.03,uv.x)*(1-smoothstep(.97,1,uv.x))*(1-smoothstep(.94,1,uv.y));
            }

            void Icicle(inout float4 layer,float2 uv,float2 anchor,float index,float progress,float melt)
            {
                if(anchor.x<0)return;
                float size=lerp(.21,.29,Hash(float2(index,_Seed+7)));
                float growth=lerp(.32,1,smoothstep(0,.085,progress));
                if(_SlowFrost>.5)
                {
                    float onset=.10+index*.046;
                    growth=smoothstep(onset,onset+.44,progress);
                    if(growth<.001)return;
                }
                float height=max(.035,growth*(1-melt));
                float2 delta=ParticleDelta(uv-anchor)/size;
                float2 q=float2(delta.x/(.72*(1-melt*.59))+.5,.93+delta.y/height);
                if(fmod(index,2)==0)q.x=1-q.x;
                float4 ice=tex2D(_Icicle,saturate(q));
                float value=dot(ice.rgb,float3(.2126,.7152,.0722));
                float3 blue=lerp(float3(.065,.25,.63),float3(.62,.88,1),value);
                Over(layer,lerp(blue,ice.rgb,melt),ice.a*(1-melt)*Inside(q)*.90*(_SlowFrost>.5?smoothstep(.02,.36,growth):1));
                float drip=frac(_Reaction.y*3.8+index*.32);
                float distance=length((delta-float2(0,-height*.78-drip*.43))*float2(1.22,.72));
                Over(layer,float3(.52,.85,1),(1-smoothstep(.043,.086,distance))*melt*(1-melt)*(1-drip)*.68);
            }

            void SparkRow(inout float2 sparks,float3 edge,float2 uv,float index,bool heavy)
            {
                if(edge.x>edge.y)return;
                [unroll] for(int side=0;side<2;side++)
                {
                    float id=index*2+side+_Seed*13;
                    float chance=Hash(float2(id,2));
                    float age=_Reaction.y-max(0,Hash(float2(id,7))-.39)*.026;
                    float interval=lerp(.23,.49,Hash(float2(id,11)));
                    float life=fmod(age,interval)/lerp(.082,.14,chance);
                    if(age<0 || life>=1)continue;
                    float burst=floor(age/interval);
                    float jitter=Hash(float2(id,7+burst));
                    float2 anchor=float2(lerp(edge.x,edge.y,side),edge.z);
                    float2 outwards=normalize(float2(side*2-1,(jitter-.5)*1.9));
                    float2 across=float2(-outwards.y,outwards.x);
                    float extent=lerp(.023,.053,jitter)*(heavy?1:.86);
                    float2 sparkUV=ParticleDelta(uv-anchor);
                    float2 a=outwards*(.004+life*extent);
                    float2 b=a+outwards*extent*(1-life*.64);
                    float2 bend=lerp(a,b,.50)+across*extent*(chance-.5)*.45;
                    float d=min(SegmentDistance(sparkUV,a,bend),SegmentDistance(sparkUV,bend,b));
                    d=min(d,length(sparkUV-b-outwards*extent*.29-across*(jitter-.5)*.017)+.0004);
                    float tail=burst==0?1:(heavy?.79:.56)*(1-smoothstep(.66,1,_Reaction.z));
                    float brightness=(1-smoothstep(.09,1,life))*lerp(.82,1,chance)*tail;
                    sparks=max(sparks,(1-smoothstep(float2(.0018,.0015),float2(.0065,.014),d))*brightness);
                }
            }

            void LightBody(inout float4 layer,float2 uv,float4 body,float progress,float kind)
            {
                float flash=exp(-progress*12);
                float grain=Noise(uv*float2(18,24)+float2(_Seed,-_Reaction.y*9));
                float coarse=Noise(uv*float2(7,10)+float2(_Seed,-_Reaction.y*5));
                float fade=1-smoothstep(.24,1,progress);
                float2 x=float2(.011,0),y=float2(0,.011);
                float4 nearby=float4(Frame(uv+x).a,Frame(uv-x).a,Frame(uv+y).a,Frame(uv-y).a);
                float rim=body.a*(1-min(min(nearby.x,nearby.y),min(nearby.z,nearby.w)));
                float outside=max(0,max(max(nearby.x,nearby.y),max(nearby.z,nearby.w))-body.a);
                float3 tint, light;
                float coat, aura;
                if(kind<3)
                {
                    tint=float3(1,.26,.027);light=float3(1,.71,.25);
                    float lift=.30+progress*.76;
                    float sweep=smoothstep(lift-.52,lift-.10,uv.y)*(1-smoothstep(lift,lift+.17,uv.y));
                    coat=flash*.42+fade*sweep*smoothstep(.36,.76,coarse*.67+grain*.33+.22*(1-uv.y))*.84;
                    aura=smoothstep(.25,.80,coarse)*fade;
                }
                else if(kind<5)
                {
                    tint=float3(.26,.71,.98);light=float3(.73,.95,1);
                    float2 facets=uv*float2(16,14);
                    facets.x+=floor(facets.y)*.5;
                    float band=smoothstep(.03,.20,progress)*(1-smoothstep(.58,1,progress));
                    float reach=1-smoothstep(.01,.20,length(uv-.53)*1.7-progress*2.65);
                    float crystal=Hash(floor(facets)+_Seed);
                    float vein=1-smoothstep(.01,.09,abs(frac(facets.x+facets.y*.5)-.5));
                    coat=flash*.34+band*reach*(.22+crystal*.37+vein*.19);
                    aura=fade*(.35+crystal*.55);
                }
                else
                {
                    tint=float3(.60,.40,1);light=float3(.88,.84,1);
                    float glow=exp(-progress*4)*(.48+.52*Noise(float2(floor(_Reaction.y*22),_Seed)));
                    coat=flash*.57+glow*grain*.42;
                    aura=max(glow,flash)*fade;
                }
                Over(layer,tint*(.49+.62*dot(body.rgb,float3(.3,.56,.14))),body.a*coat*_Flash*fade);
                Over(layer,light,(body.a*flash*.24+rim*aura*.62+outside*aura*.54)*_Flash*fade);
            }

            // Use the fire hit's rising light on the current pose. Rotate each blade
            // around its vein and vary the width as the leaf turns away.
            void HealingLeaves(inout float4 layer,float2 uv,float progress)
            {
                float2 pixelSize=fwidth(ParticleDelta(uv));
                float pixel=max(pixelSize.x,pixelSize.y);
                float fade=(1-smoothstep(.72,1,progress))*lerp(.45,1,_Flash);
                [loop] for(int i=0;i<12;i++)
                {
                    float id=i+_Seed*13;
                    float r=Hash(float2(id,5)),s=Hash(float2(id,23));
                    float life=saturate((progress-.23*s)/(.67+.10*r));
                    float2 origin=float2((r-.5)*.74,.09+.36*Hash(float2(id,9)));
                    if(AlphaLOD(origin+float2(.5,0))<.12)origin.x*=.60;
                    float wave=life*5.3+id*2.4;
                    float2 travel=float2(.085*sin(wave)+origin.x*.36*life,life*(.54+.31*s));
                    float2 d=ParticleDelta(uv-origin-float2(.5,0))-travel;
                    float reach=.038+.028*r;
                    if(dot(d,d)>2.8*reach*reach)continue;
                    float a=wave*.72+sin(wave)*.43;
                    float2 axis=float2(cos(a),sin(a));
                    float x=dot(d,axis),y=dot(d,float2(-axis.y,axis.x));
                    y+=.16*x*x/reach;
                    float edge=(reach-x*x/reach)*(.26+.24*abs(cos(wave*1.37)))-abs(y);
                    float blade=smoothstep(-pixel*.52,pixel*.52,edge);
                    float vein=1-smoothstep(0,pixel+.002,abs(y));
                    float3 leaf=lerp(float3(.035,.62,.21),float3(.51,1,.29),smoothstep(-pixel,pixel,y));
                    float opacity=smoothstep(0,.16,life)*(1-smoothstep(.68,1,life))*fade;
                    Over(layer,lerp(leaf,float3(.88,1,.58),vein*.8),opacity*blade);
                }
            }

            void Flecks(inout float4 layer,float2 uv,float progress,bool frost)
            {
                float coverage=0;
                int count=int(clamp(_FleckShape.x,0.,32.));
                [loop] for(int i=0;i<count;i++)
                {
                    float id=i+_Seed*21;
                    float r=Hash(float2(id,2)), s=Hash(float2(id,8));
                    float delay=r*saturate(_FleckFade.x)*.9999;
                    float life=saturate((progress-delay)/(1-delay));
                    float2 origin=float2((r-.5)*.70,(s-.5)*.62);
                    if(AlphaLOD(origin+.5)<.2)origin*=.62;
                    if(AlphaLOD(origin+.5)<.2)continue;
                    float2 delta=frost
                        ?normalize(origin+.0001)*(.08+s*.25)*life-float2(0,life*life*.16)
                        :float2(((r-.5)*.35*life+sin(life*7+id)*life*.029)*_FleckShape.y,(.18+s*.26)*life*_FleckShape.z);
                    float2 d=ParticleDelta(uv-.5-origin)-delta;
                    float radius=(s*.009+.005)*(1-life*.68)*max(.01,_FleckShape.w);
                    float distance=frost?abs(d.x)+abs(d.y)*.67:length(d*float2(1,.65));
                    float active=step(delay,progress)*(1-smoothstep(_FleckFade.y,max(_FleckFade.y+.001,_FleckFade.z),life));
                    coverage=max(coverage,active*exp(-distance/radius)*1.55*_FleckFade.w);
                }
                Over(layer,frost?float3(.28,.69,1):_FleckOuter.rgb,coverage*.55);
                Over(layer,frost?float3(.74,.95,1):_FleckInner.rgb,coverage*.9);
            }

            float WaveGlow(float2 distance,float width)
            {
                float2 scaled=distance/width;
                return exp(-dot(scaled,scaled));
            }

            float4 HealingWaveHit(float2 uv,float progress)
            {
                float2 p=float2(uv.x-.5,.44-uv.y);
                float fade=pow(1.-progress,1.75);
                float flash=WaveGlow(p*float2(1.5,.84),.13)*exp(-progress*7.)*(1.-progress);
                float sparks=0.;
                for(int i=0;i<8;i++)
                {
                    float seed=float(i)+1.;
                    float x=(frac(sin(seed*19.13)*821.7)-.5)*(.20+.38*progress);
                    float y=.03-progress*(.29+.14*frac(seed*.618))+.075*cos(seed*3.2);
                    float2 d=(ParticleDelta(p)-float2(x,y))*float2(1.3,.58);
                    sparks+=WaveGlow(d,.018+.007*frac(seed*.39));
                }
                float core=flash+fade*.59*sparks;
                float halo=flash*.79+fade*.6*WaveGlow(p*float2(1.12,.78),.22);
                float alpha=saturate(core+halo*.68);
                float3 rgb=lerp(float3(.96,.71,.23),float3(1.,.99,.85),saturate(core/max(alpha,.001)));
                return float4(rgb*alpha,alpha)*_Reaction.w*lerp(.3,1.,_Flash);
            }

            float PreviewGlow(float2 p,float radius)
            {
                float d=length(p)/radius;
                return d<.34?lerp(1,.48,d/.34):.48*saturate((1-d)/.66);
            }

            float4 FireblastGround(float2 uv,float progress)
            {
                float2 cell=(uv-.5)/1.6;
                float2 p=cell-_Effect.yz;
                float distance=length(p);
                float fade=1-progress;
                float edge=.5-max(abs(cell.x),abs(cell.y));
                float bounds=smoothstep(0,.031,edge);
                float inset=smoothstep(.034,.054,edge);
                float light=PreviewGlow(p,.68+progress*1.1);
                float pulse=1-smoothstep(.022,.087,abs(distance-(.13+progress*1.6)));
                float noise=Hash(floor(p*21));
                float ember=smoothstep(.79,.98,noise)*WaveGlow(frac(p*21)-.5,.19);
                float4 layer=0;
                Over(layer,float3(.36,.075,.016),inset*(.19+.28*light)*fade);
                Over(layer,float3(1,.37,.09),bounds*(light*.5*fade*fade+pulse*.56*fade));
                Over(layer,float3(1,.56,.19),(bounds-inset)*(.25+.46*light)*fade*fade);
                Over(layer,float3(1,.68,.30),inset*ember*.81*light*fade);
                return layer*lerp(.3,1.,_Effect.w);
            }

            float4 CenteredFireBurst(float2 uv,float progress)
            {
                // The enlarged square uses the current frame's longest side as its reference.
                float2 p=(uv-.5)*.95;
                float fade=1-progress;
                float3 orange=float3(1,.60,.28), hot=float3(1,.78,.55);
                float4 layer=0;
                Over(layer,float3(.61,.14,.04),PreviewGlow(p,.37+.24*progress)*fade*.29);

                Over(layer,orange,PreviewGlow(p,.24+.415*progress)*fade*fade*.96);
                Over(layer,hot,PreviewGlow(p,.13+.135*progress)*fade*fade*fade);
                Over(layer,float3(1,.97,.85),PreviewGlow(p,.062+.056*progress)*pow(fade,4)*.94);

                if(progress<.62)
                {
                    float2 tilt=float2(p.x*_FireburstLayout.z,p.y);
                    tilt=float2(tilt.x*.986+tilt.y*.169,tilt.y*.986-tilt.x*.169);
                    float ringDistance=length(tilt*float2(1,1.23));
                    float ring=1-smoothstep(.0035,.012,abs(ringDistance-(.073+.472*progress)));
                    float corona=1-smoothstep(.004,.026,abs(ringDistance-(.073+.472*progress)));
                    Over(layer,orange,corona*saturate(1-progress/.62)*.42);
                    Over(layer,hot,ring*saturate(1-progress/.62)*.84);
                }

                [loop] for(int i=0;i<24;i++)
                {
                    float angle=(i+Hash(float2(i,_Seed))*.9)*.2617994;
                    float2 direction=float2(cos(angle),sin(angle));
                    float random=Hash(float2(i,_Seed+13));
                    float reach=lerp(.13,.665,random)*(1-fade*fade);
                    float2 tip=direction*reach-float2(0,progress*progress*.079);
                    float2 tail=tip-direction*lerp(.022,.10,random)*fade;
                    float distance=SegmentDistance(p,tail,tip);
                    float life=pow(fade,1.35)*smoothstep(0,.06,progress);
                    Over(layer,orange,(1-smoothstep(.004,.02,distance))*life*.55);
                    Over(layer,hot,(1-smoothstep(.0015,.007,distance))*life*.92);
                }
                float edge=1-smoothstep(.69,.76,max(abs(p.x),abs(p.y)));
                return layer*edge*_Reaction.w*lerp(.3,1.,_Flash);
            }

            float4 Bloodlust(float2 uv)
            {
                float t=_Effect.y, depth=_Effect.z;
                float fade=saturate(t*9)*saturate((1-t)*7)*_Effect.w*.9;
                float2 p=uv-float2(.5,depth);
                float rise=1-2*depth;
                float3 rose=float3(.94,.30,.46),hot=float3(1,.68,.57);
                float4 layer=0;
                float glow=length(float2(p.x*2.05,(p.y-rise*.30)*2.1));
                Over(layer,rose,(1-smoothstep(.05,1,glow))*.43*fade);
                float ring=abs(length(p/float2(.367,depth))-1);
                Over(layer,hot,(1-smoothstep(.028,.16,ring))*.69*fade);
                [unroll] for(int n=0;n<3;n++)
                {
                    float q=frac(t*1.4+n/3.);
                    float2 ellipse=(p-float2(0,q*rise))/float2(.367*(.88+.12*sin(q*3.14159)),depth);
                    float arc=step(.11,frac(atan2(ellipse.y,ellipse.x)/6.28318+t*.8+n*.16));
                    float edge=abs(length(ellipse)-1);
                    Over(layer,n==1?hot:rose,(1-smoothstep(.026,.15,edge))*arc*sin(q*3.14159)*fade*.74);
                }
                [loop] for(int moteIndex=0;moteIndex<22;moteIndex++)
                {
                    float q=frac(t*1.4+Hash(float2(moteIndex,9))),a=moteIndex*2.4+t*8;
                    float2 d=float2(cos(a)*.35,sin(a)*depth)*lerp(.62,1,Hash(float2(moteIndex,13)));
                    float2 delta=p-float2(d.x,d.y+q*rise);
                    float mote=length(delta*(_SpellScale.zw/64.)*float2(1.35,1));
                    Over(layer,rose,(1-smoothstep(.004,.046,mote))*.60*fade);
                    Over(layer,hot,(1-smoothstep(.004,.013,mote))*.79*fade);
                }
                return layer;
            }

            float4 IgniteTrail(float2 uv)
            {
                float4 layer=0;
                float3 orange=float3(1,.37,.12),hot=float3(1,.86,.54);
                if(_Effect.x==-2)
                {
                    float d=length(uv-.5);
                    Over(layer,orange,(1-smoothstep(.015,.48,d))*_Effect.y*.85);
                    Over(layer,hot,(1-smoothstep(.015,.19,d))*_Effect.y);
                }
                else
                    [loop] for(int n=14;n>=0;n--)
                    {
                        float t=_Effect.y-n*.026;
                        if(t<0)continue;
                        float2 trailCenter=lerp(_SpellLayout.xy,_SpellLayout.zw,t);
                        trailCenter.y+=sin(t*3.14159)*_Effect.z;
                        trailCenter.y+=(Hash(float2(n,7))-.5)*saturate(t*10)*n*.6/_SpellScale.y;
                        float d=length((uv-trailCenter)*_SpellScale.xy);
                        float tail=1-n/15.;
                        Over(layer,orange,(1-smoothstep(1,17-n*.40,d))*tail*.65);
                        if(n==0)Over(layer,hot,(1-smoothstep(1,8,d))*.92);
                    }
                return layer*_Effect.w;
            }

            float4 Stunned(Varyings i)
            {
                float2 uv=i.uv;
                if(_Effect.z<0)uv.x=1-uv.x;
                float phase=fmod(_Effect.y,.96), pulse=sin(3.14159*saturate((phase-.035)/.48));
                pulse*=pulse;
                float4 layer=0,body=Frame(uv);
                float3 gold=float3(1,.76,.26),hot=float3(1,.95,.64);
                float brightness=.36+.64*dot(body.rgb,float3(.22,.62,.16));
                Over(layer,lerp(gold,hot,brightness)*brightness,body.a*pulse*.78*_Effect.w);
                float ratio=_SpellScale.x/max(1,_SpellScale.y);
                float radius=i.mounts01.z;
                if(i.mounts01.y>=0)
                {
                    float2 ring=uv-i.mounts01.xy;
                    float band=abs(length(ring/float2(radius,radius*ratio*.28))-1);
                    Over(layer,gold,(1-smoothstep(.035,.36,band))*(.48+.13*pulse));
                    Over(layer,hot,(1-smoothstep(.028,.16,band))*.89);
                }
                [unroll] for(int s=0;s<2;s++)
                {
                    float age=(phase-.095-s*.065)/.32;
                    if(age<=0 || age>=1 || (s==1 && Hash(float2(floor(_Effect.y/.96),6))<.55))continue;
                    float2 delta=uv-(s==0?i.mounts23.xy:i.mounts23.zw);
                    delta.y-=age*5/max(1,_SpellScale.y);
                    delta*=float2(_SpellScale.x/3.1,_SpellScale.y/4.2);
                    float2 a=abs(delta);
                    float shape=pow(a.x,.57)+pow(a.y,.57);
                    float alpha=sin(3.14159*age)*sqrt(pulse);
                    Over(layer,gold,(1-smoothstep(.94,1.22,shape))*alpha*.78);
                    Over(layer,hot,(1-smoothstep(.72,1,shape))*alpha*.94);
                }
                return layer;
            }

            float FrostFacetSide(float2 a,float2 b,float2 p)
            {
                return (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
            }
            float4 WardRing(float2 pos,float phase)
            {
                float radius=length(pos), angle=atan2(pos.y,pos.x);
                float front=.018+.84*phase;
                float ridge=sin(11.*angle+phase*3.)*.55+sin(23.*angle-phase*4.)*.28+sin(37.*angle)*.17;
                float delta=radius-front-.007*ridge*phase;
                if(delta<-.15 || delta>.28){return 0;}
                float width=lerp(.009,.042,smoothstep(0.,.24,phase));
                float across=delta/width;
                float band=exp(-across*across);
                float lip=exp(-abs(delta-.28*width)*115.);
                float fog=0.;
                // Successive wisps detach from the moving crest and outrun it before evaporating.
                for(int j=0;j<32;j++){
                  float k=float(j), age=frac(phase*2.8+k*.618);
                  float a=k*2.39996+.07*sin(k*3.13+age*2.);
                  float spread=front+age*(.095+.035*sin(k*7.1));
                  float2 dir=float2(cos(a),sin(a)), offset=pos-dir*spread;
                  float2 local=float2(dot(offset,dir),dot(offset,float2(-dir.y,dir.x)));
                  local/=float2(.016+.034*age,.016+front*.095);
                  float curl=.22*sin(local.y*3.+k+age*5.);
                  local.x+=curl;
                  fog+=exp(-dot(local,local))*sin(age*3.14159)*(1.-age);
                }
                fog*=smoothstep(.03,.20,phase);
                float a=clamp(.63*band+.40*lip+.85*fog,0.,1.);
                float3 rgb=lerp(float3(.30,.68,.90),float3(.89,.98,1.),clamp(.72*lip+.25*band+.32*fog,0.,1.));
                return float4(rgb*a,a)*(1-smoothstep(.38,1,phase));
            }

            float4 FrostSpellSurface(float2 uv)
            {
                float2 p=uv*2-1;
                float t=_Effect.y,shape=_Effect.z,facet=_Effect.w;
                float alpha=0;
                float3 tint=float3(.68,.88,1);
                if(_Effect.x==-10)return WardRing(_SpellLayout.xy+p*_SpellLayout.zw,t);
                if(_Effect.x==-11)
                {
                    float2 bodyUV=(uv-.5)*1.6+.5;
                    if(shape<0)bodyUV.x=1-bodyUV.x;
                    float4 body=Frame(bodyUV);
                    float halo=0;
                    [unroll] for(int j=0;j<8;j++)
                    {
                        float2 offset=.055*float2(cos(j*.785398),sin(j*.785398))*min(_SpellScale.x,_SpellScale.y)/max(_SpellScale.xy,1.);
                        halo+=Frame(bodyUV+offset).a*.08;
                    }
                    tint=lerp(float3(.13,.5,1),float3(.88,1,1),saturate(bodyUV.y));
                    alpha=(.79*body.a+.45*halo)*saturate(t/.11)*(1-t*t*t);
                }
                else if(_Effect.x==-12)
                {
                    float r=length(p);alpha=.72*sin(3.14159*t)*(1-smoothstep(0,1,r));
                    tint=lerp(float3(.45,.80,1),float3(.91,.99,1),1-smoothstep(0,.3,r));
                }
                else if(_Effect.x==-6)
                {
                    float mass=0;
                    [loop] for(int j=0;j<26;j++)
                    {
                        float k=j, age=max(0,t-(j%7)*.032+.035);
                        float distance=(1.60+.25*sin(k*13.7))*age/(1+.22*age);
                        float angle=k*2.39996+.25*sin(k*3.8)+.38*sin(k*7.13)*sin(age*4.8);
                        float width=(.23+.05*sin(k*11.3))*(.72+.28*saturate(age*4));
                        float2 local=(p-distance*float2(cos(angle),sin(angle)))/width;
                        float r=length(local);
                        if(r>1.2)continue;
                        float spin=(.6+t*2.3)*(1-smoothstep(0,1.2,r))*sin(k*3.73+.9);
                        local=mul(float2x2(cos(spin),-sin(spin),sin(spin),cos(spin)),local);
                        float2 drift=float2(k*3.73+.53*t,k*1.53-.87*t);
                        float billow=Noise(local*2.3+drift);
                        mass+=saturate(age*18)*saturate((1.1-distance)/.4)*
                            (1-smoothstep(.16,1.05,r+(.5-billow)*.48))*(.25+.92*billow+.34*Noise(local*5.7+drift+billow));
                    }
                    alpha=(1-exp(-1.45*mass))*(1-smoothstep(.74,.99,length(p)+.075*(Noise(p*9+t)-.5)))*(1-smoothstep(.9,1,t));
                    tint=lerp(float3(.48,.73,.84),float3(.91,.98,1),1-exp(-1.7*mass));
                }
                else if(_Effect.x==-7)
                {
                    float2 samplePos=float2(p.x*.105,uv.y);
                    float2 top=float2(0,1), tip=float2(0,0);
                    float2 left=float2(-.049-.049*facet,.37+.23*shape);
                    float2 right=float2(.048+.049*shape,.49+.25*facet);
                    float2 ridge=float2(-.031+.055*shape,.47+.18*facet);
                    float edge=min(min(FrostFacetSide(top,left,samplePos),FrostFacetSide(left,tip,samplePos)),
                        min(FrostFacetSide(tip,right,samplePos),FrostFacetSide(right,top,samplePos)));
                    alpha=smoothstep(0,.001,edge)*step(t,uv.y);
                    bool upper=samplePos.x<ridge.x ? FrostFacetSide(left,ridge,samplePos)>0 : FrostFacetSide(ridge,right,samplePos)>0;
                    if(upper)tint=FrostFacetSide(ridge,top,samplePos)>0?float3(.91,.98,1):float3(.65,.86,.94);
                    else tint=FrostFacetSide(tip,ridge,samplePos)>0?float3(.64,.81,.89):float3(.39,.62,.74);
                }
                else if(_Effect.x==-8)
                {
                    float2 q=p-float2(0,-.33);
                    float mist=Noise(q*float2(5,3)+float2(-t*1.3,facet*12));
                    alpha=saturate(.28+.56*mist)*exp(-dot(q*float2(1.9,4),q*float2(1.9,4)))*(1-smoothstep(.74,1,length(q)));
                    if(t<.42)
                    {
                        float pulse=t/.42;
                        alpha+=exp(-9*length(q))*(1-pulse);
                        [unroll] for(int k=0;k<11;k++)
                        {
                            float a=.12+2.90*frac(k*.618+facet);
                            float2 chip=float2(cos(a),sin(a)*1.55)*(.25+.63*frac(k*.417+shape))*pulse;
                            chip.y-=.47*pulse*pulse;
                            float2 delta=abs(q-chip)*(_SpellScale.zw/36.);
                            alpha+=(1-smoothstep(.02,.075,delta.x+delta.y*.6))*(1-pulse);
                        }
                    }
                }
                else
                {
                    float r=length(p)/.59;
                    alpha=(1.25*exp(-3.5*r)+.85*exp(-16*r))*(.82+.18*sin(t*18))*(1-smoothstep(.68,1,r))*(1-smoothstep(.82,1,t));
                    [unroll] for(int i=0;i<18;i++)
                    {
                        float age=(t-i*.037)/.36;
                        if(age<=0 || age>=1)continue;
                        float2 mote=2*age*float2(shape*(.21*sin(i*2.4)+.08+.035*sin(age*5+i)),.23+.12*(i%4)/3.);
                        float h=(.020+.006*(i%3))*sin(3.14159*age);
                        float2 delta=abs(p-mote);
                        alpha+=1-smoothstep(h*.6,h*2,delta.x+delta.y*.65);
                    }
                    tint=lerp(float3(.10,.47,1),float3(.85,.98,1),exp(-7*r));
                }
                alpha=saturate(alpha);
                return float4(tint*alpha,alpha);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float kind=_Reaction.x, progress=_Reaction.z;
                // Begin Unity spell surfaces
                float2 plane=(i.uv+.3)/1.6;
                if(IsSettlementFire())return SettlementFire(i);
                if(_Effect.x<=-6)return FrostSpellSurface(plane);
                if(_Effect.x==-1)return Bloodlust(plane);
                if(_Effect.x==-2 || _Effect.x==-3)return IgniteTrail(plane);
                if(_Effect.x==-4)return Stunned(i);
                if(_Effect.x==-5)
                {
                    float4 burning=0;
                    LightBody(burning,i.uv,Frame(i.uv),.20+progress*.22,1);
                    Flecks(burning,i.uv,progress,false);
                    return burning*_Reaction.w;
                }
                // End Unity spell surfaces
                if(_Effect.x>=1)return FireblastGround(i.uv,saturate(_Effect.x-1));
                if(_CenterFireBurst>.5)
                {
                    float4 burst=CenteredFireBurst(i.uv,saturate(progress));
                    if(kind!=1 || progress>=1)return burst;
                    float2 bodyUV=(i.uv-.5)*.95*_FireburstLayout.xy+.5;
                    float4 lightFire=0;
                    LightBody(lightFire,bodyUV,Frame(bodyUV),progress,kind);
                    Flecks(lightFire,bodyUV,progress,false);
                    lightFire*=_Reaction.w;
                    return lightFire+burst*(1-lightFire.a);
                }
                bool holy=kind==7, healing=kind==8;
                if(healing && _HealingWave>.5)return HealingWaveHit(i.uv,saturate(progress));
                if(healing)
                {
                    float4 heal=0;
                    LightBody(heal,i.uv,Frame(i.uv),saturate(progress),1);
                    heal.rgb=float3(heal.g*_HealingMix.x,lerp(heal.r,heal.g,_HealingMix.y),heal.g*_HealingMix.z+heal.b*_HealingMix.w);
                    HealingLeaves(heal,i.uv,saturate(progress));
                    return heal*_Reaction.w;
                }
                if(holy)kind=1;
                float4 body=Frame(i.uv);
                float4 layer=0;
                if(kind==6)
                {
                    float flash1=1-smoothstep(.06,.09,progress);
                    float flash2=smoothstep(.135,.18,progress)*(1-smoothstep(.235,.28,progress));
                    float flash3=smoothstep(.33,.38,progress)*(1-smoothstep(.45,.88,progress));
                    Over(layer,float3(.009,.012,.020),body.a*(flash1+flash2+flash3)*_Flash);
                    if(progress<.48 && body.a>0)
                    {
                        float sweepIndex=progress/.24, sweep=frac(sweepIndex);
                        float front=lerp(-.12,1.12,sweepIndex<1?sweep:1-sweep);
                        float zig=abs(frac(i.uv.x*7+floor(sweepIndex)*.29)-.5)-.25;
                        float path=.79-i.uv.x*.52+zig*.22+Noise(float2(i.uv.x*14,floor(sweepIndex)+_Seed))*.055;
                        float distance=abs(i.uv.y-path);
                        float segment=1-smoothstep(.05,.32,abs(i.uv.x-front));
                        Over(layer,float3(.37,.42,1),(1-smoothstep(.004,.026,distance))*segment*body.a*.75);
                        Over(layer,float3(.83,.92,1),(1-smoothstep(.002,.009,distance))*segment*body.a);
                    }
                }
                else
                {
                    float melt=smoothstep(5.0/7,1,progress);
                    if(kind==4)
                    {
                        float3 frozen=float3(.26,.71,.98)*(.49+.62*dot(body.rgb,float3(.3,.56,.14)));
                        Over(layer,frozen,body.a*.72*(1-melt)*_Flash*(_SlowFrost>.5?smoothstep(.02,.57,progress):1));
                    }
                    float reaction=kind==2?saturate(_Reaction.y/.9):kind==4?saturate(_Reaction.y/1.12):progress;
                    if(reaction<1)
                    {
                        if(kind!=4 || _SlowFrost<=.5)LightBody(layer,i.uv,body,reaction,kind);
                        if(kind<5)Flecks(layer,i.uv,reaction,kind>=3);
                    }
                    if(kind==2)
                    {
                        Flame(layer,i.uv,i.mounts01.xy,0,progress);
                        Flame(layer,i.uv,i.mounts01.zw,1,progress);
                        Flame(layer,i.uv,i.mounts23.xy,2,progress);
                        Flame(layer,i.uv,i.mounts23.zw,3,progress);
                    }
                    if(kind==4)
                    {
                        Icicle(layer,i.uv,i.mounts01.xy,0,progress,melt);
                        Icicle(layer,i.uv,i.mounts01.zw,1,progress,melt);
                        Icicle(layer,i.uv,i.mounts23.xy,2,progress,melt);
                        Icicle(layer,i.uv,i.mounts23.zw,3,progress,melt);
                    }
                }
                if(kind>=5)
                {
                    float2 sparks=0;
                    SparkRow(sparks,i.edge0,i.uv,0,kind==6);
                    SparkRow(sparks,i.edge1,i.uv,1,kind==6);
                    SparkRow(sparks,i.edge2,i.uv,2,kind==6);
                    SparkRow(sparks,i.edge3,i.uv,3,kind==6);
                    Over(layer,float3(.50,.40,1),sparks.y*.63);
                    Over(layer,float3(.96,.94,1),sparks.x);
                }
                if(holy)layer.rgb=float3(layer.r,lerp(layer.g,layer.r,_HolyMix.x),lerp(layer.b,layer.r,_HolyMix.y));
                return layer*_Reaction.w;
            }
            ENDCG
        }
    }
}
