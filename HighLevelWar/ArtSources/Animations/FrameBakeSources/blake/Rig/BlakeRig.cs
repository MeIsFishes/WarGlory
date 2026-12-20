// Offline animation authoring, System.Drawing / PowerShell 7. No runtime dependencies.
// Orthographic rig. The Walk keys describe weight transfer in leg-length units.
// Camera right is +X, world up is -Y. Project Z before assembling the near and far chains.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Globalization;
using P=System.Drawing.PointF;
public static class BlakeRig
{
    const string Root="ArtSources/Animations/FrameBakeSources/blake/Rig/";
    const string Output="ArtSources/Animations/Work/Blake/Rig/";
    static P V(float x,float y){return new P(x,y);}
    static Pen Line(int rgb,float width) {
        return new Pen(Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
    }
    static void Stroke(Graphics g,int rgb,float w,params P[] p) {
        using(var pen=Line(rgb,w))g.DrawLines(pen,p);
    }
    // Local X points to the upper nock. Positive Y is the convex (target) side.
    // Measured outer spans on the registered 310-unit idle drawings, indexed by grade.
    static readonly float[] HalfSpan = {106,107,109,109,108,108,109,109,108,108};
    static readonly int[] Timber = {0xa86337,0xda8937,0x9c4023,0x4a3b3d,0xedcc99};
    static readonly int[] Light = {0xeebd85,0xfec26b,0xe68352,0x867974,0xffefd0};
    static float Sq(float x)=>x*x;
    static float Length(P a,P b)=>(float)Math.Sqrt(Sq(a.X-b.X)+Sq(a.Y-b.Y));
    static float Degrees(P a,P b)=>(float)(Math.Atan2(b.Y-a.Y,b.X-a.X)*180/Math.PI);
    static P Offset(P a,P v,float s)=>V(a.X+s*v.X,a.Y+s*v.Y);
    static P Unit(float deg)=>V((float)Math.Cos(deg*Math.PI/180),(float)Math.Sin(deg*Math.PI/180));
    static void Bow(Graphics g,int n,P hand,float angle,float half,float depth,float scale,
        P? release=null, float gap=0, bool strike=false, bool command=false)
    {
        int lv=n%5;
        bool wolf=n>=5, drawn=release.HasValue;
        P axis=Unit(angle),outward=Unit(angle+90);
        // The rigid grip blends into two working limbs. The short reflex at the
        // tips stays in the same plane, including the horn nocks on the third bow.
        P At(float t){
            float u=Math.Abs(t);
            float arc=wolf ? .80f*u*u+.2f*u*u*u :
                u*u*(1.1f+.42f*u)-.52f*(float)Math.Pow(u,9);
            if(!wolf&&!drawn)arc-=command?.56f*(float)Math.Exp(-Sq((u-.5f)/.245f)):.17f*(float)Math.Exp(-Sq((u-.47f)/.21f));
            if(command && !wolf && lv==3 && u>.93f)arc-=.19f*Sq((u-.93f)/.07f);
            if(drawn)arc=u*u*(1.02f+.23f*u)-.25f*(float)Math.Pow(u,10);
            if(strike && t<0) {
                float v=Math.Clamp((u-.12f)/.70f,0,1);
                arc=v*v*(3-2*v);
            }
            if(lv==2 && u>.945f)arc-=(wolf?.045f:.105f)*Sq((u-.945f)/.055f)*scale*16/depth;
            return Offset(Offset(hand,axis,half*t),outward,-arc*depth);
        }
        const int edge=0x321e1b;
        P high=At(.961f),low=At(-.961f);
        var cord=drawn?new[]{low,release.Value,high}:new[]{low,high};
        Stroke(g,0x412621,1.12f*scale,cord);
        Stroke(g,0xffda9d,.62f*scale,cord);
        var state=g.Save();
        // A closed fist covers the grip from both sides. Never terminate a stroke
        // on top of the fingers. Double grips are in model coordinates.
        void Mask(P center,float radius){
            using var p=new GraphicsPath();
            p.AddEllipse(center.X-radius,center.Y-radius,radius*2,radius*2);
            using var r=new Region(p);g.ExcludeClip(r);
        }
        if(gap>0)Mask(hand,gap);
        float tip=lv==2?(wolf?.913f:.792f):lv==4?.856f:lv==3?.912f:.929f;
        float thick=(wolf?6.25f:lv==0?4.3f:5.75f)*scale;
        float wrap=command && wolf?.19f:.369f;
        if(command && wolf)thick=5.5f*scale;
        for(int s=-1;s<=1;s+=2){
            for(int layer=0;layer<5;layer++){
                for(int j=0;j<96;j++){
                    float u=j/96f;
                    bool end=u>=tip,leather=u<(lv==4?wrap:.161f);
                    int mid=Timber[lv],lit=Light[lv];
                    if(leather || end && (lv==4 || lv==0)){mid=0x754631;lit=0xc5885d;}
                    else if(end && lv>=2){mid=lv==2?0xecc99c:0xa69388;lit=0xffeed1;}
                    else if(end){mid=0xeeb05d;lit=0xffe6a4;}
                    if(wolf&&lv==0&&!end&&!leather){mid=0xd19d6f;lit=0xf6d5a5;}
                    if(command && lv==4 && (leather || end)){mid=0x57342c;lit=0x95664d;}
                    if(command && lv==3 && !leather && !end){mid=0x392c2b;lit=0x6d5552;}
                    if(command && lv==1 && !leather && !end){mid=0xca7939;lit=0xffbf72;}
                    float w=thick*(1-.345f*u+.09f*(float)Math.Sin(u*3.14f));
                    if(leather)w=thick*1.08f;
                    if(end)w*=lv==2?Math.Min(1.18f,(1-u)*18+.17f):1.12f;
                    if(end&&lv==3)w*=command&&!wolf?Math.Min(1.42f,(1-u)*21f):1.24f;
                    float width=layer==0?w+1.45f*scale:layer==1?w:layer==2?w*.77f:layer==3?w*.38f:w*.075f;
                    int color=layer==0?edge:layer==1?0x61382a:layer==2?mid:layer==3?lit:0xf1d09f;
                    if(layer==4 && (lv==3||leather || u>.86f || u<.25f))continue;
                    float offset=(layer<2?0:layer==2?.069f:layer==3?.152f:.217f)*w;
                    Stroke(g,color,width,Offset(At(s*u),outward,offset),Offset(At(s*(j+1)/96f),outward,offset));
                }
            }
            void Bind(float u,float width,bool gold){
                P a=At(s*u),b=At(s*(u+.006f));
                P across=Unit(Degrees(a,b)+90);
                Stroke(g,edge,2.25f*scale,Offset(a,across,-width),Offset(b,across,width));
                Stroke(g,gold?0xcc955e:0x9a6241,1.15f*scale,Offset(a,across,-width*.84f),Offset(b,across,width*.84f));
                Stroke(g,0xffdfa4,.54f*scale,a,Offset(b,across,width*.64f));
            }
            for(int k=0;k<5;k++)Bind(.051f+k*.023f,thick*.485f,k==4);
            Bind(tip,thick*.37f,false);
            if(lv==2 || lv==4)Bind(tip-.024f,thick*.37f,false);
            if(lv==4)Bind(wrap-.006f,thick*.47f,true);
            if(lv!=2)Bind(.958f,thick*.34f,true);
        }
        g.Restore(state);
    }
    static int[] AttackX={278,671,1073,1454,1886,350,735,1125,1524,1917};
    static int[] AttackY={36,34,33,37,40,509,511,516,517,518};
    static int[] ReleaseX={137,527,931,1312,1695,157,529,931,1317,1700};
    static int[] ReleaseY={94,87,90,91,86,494,495,496,493,492};
    static void Attack(Graphics g,Bitmap atlas,int n){
        bool wolf=n>=5;
        int lv=n%5;
        int[] cuts={0,393,789,1176,1568,1983};
        int x=cuts[lv],y=wolf?398:0;
        int width=cuts[lv+1]-x;
        g.DrawImage(atlas,new Rectangle(0,0,width,395),new Rectangle(x,y,width,395),GraphicsUnit.Pixel);
        var hand=V(AttackX[n]-x+(wolf?-4:0),AttackY[n]-y+(wolf?1:0));
        float dx=hand.X+x-ReleaseX[n],dy=hand.Y+y-ReleaseY[n];
        float angle=(float)(Math.Atan2(dy,dx)*180/Math.PI);
        float unit=1.91f;
        float half=wolf?174f:lv==4?151f:153f;
        Bow(g,n,hand,angle-(wolf?90:93),half,wolf?83:81,unit,V(hand.X-dx,hand.Y-dy),0);
        var saved=g.Save();
        g.SetClip(new RectangleF(hand.X-25,hand.Y-24,52,50));
        g.DrawImage(atlas,new Rectangle(0,0,width,395),new Rectangle(x,y,width,395),GraphicsUnit.Pixel);
        g.Restore(saved);
    }
    static void Part(Graphics g,Bitmap atlas,int x,int y,P pivot,P target,float roll,params P[] region){
        var saved=g.Save();
        g.TranslateTransform(target.X,target.Y);
        g.RotateTransform(roll);
        g.TranslateTransform(-pivot.X,-pivot.Y);
        using(var p=new GraphicsPath()){
            p.AddPolygon(region);g.SetClip(p,CombineMode.Intersect);
            g.DrawImage(atlas,new Rectangle(0,0,353,443),new Rectangle(x,y,353,443),GraphicsUnit.Pixel);
        }
        g.Restore(saved);
    }
    static float Roll(P a,P b){return (float)(Math.Atan2(b.Y-a.Y,b.X-a.X)*180/Math.PI-90);}
    static void Walk(Graphics g,Bitmap atlas,int n,int frame,float[] key){
        int lv=n%5;
        bool wolf=n>=5;
        int x=lv*354,y=wolf?446:0;
        float stride=wolf?156:140;
        float mid=wolf?176:160;
        float rise=key[1]*128;
        float sway=frame==1?-3:frame==3?3:0;
        // Two independent hip / knee / hock / toe chains, depth-projected.
        for(int leg=1;leg>=0;leg--){
            int ix=2+leg*12;
            bool near=leg==0;
            float sign=near?-1:1;
            float footX=mid+key[ix+6]*stride+key[ix+8]*(wolf?158:139)*(1-Math.Abs(key[8])*1.66f)+key[8]*(wolf?40:34)*sign;
            float kneeX=mid+key[ix+3]*stride+key[ix+5]*(wolf?155:134)+key[8]*12*sign;
            float kneeHeight=wolf?332:326;
            float footHeight=wolf?393:401;
            float sole=wolf?435:439;
            float lift=frame%2==1 && (near==(frame==3))?19:0;
            float pitch=lift>0?16:key[ix+6]<-.22?11:-3;
            // Keep contact at either heel or ball of the planted foot as the ankle rolls.
            float correction=(float)Math.Sin(pitch*Math.PI/180)*(pitch>0?(near?29:48):-16);
            P ankle=V(footX,footHeight-lift-correction);
            P knee=V(kneeX,kneeHeight+(key[ix+4]-.425f)*105-rise);
            P hip=V(mid+sign*(wolf?35:26)+sway,252-rise);
            float ax=wolf?(near?78:263):(near?113:201);
            float kx=wolf?(near?113:254):(near?130:199);
            P fromKnee=V(kx,kneeHeight),fromFoot=V(ax,footHeight);
            float split=wolf?185:168;
            float left=near?(wolf?28:77):split;
            float right=near?split:(wolf?346:277);
            // The underlay is tucked beneath the tunic, kneepad and boot cuff.
            float size=wolf?55:46;
            Stroke(g,0x302023,size,hip,knee,ankle);
            Stroke(g,0x604239,size-5,hip,knee,ankle);
            int fabric=0; // Shared unoccluded trouser, gaiter and boot material in column one.
            float theta=Roll(hip,knee)-Roll(V(mid+sign*(wolf?35:26),256),fromKnee);
            Part(g,atlas,fabric,y,fromKnee,knee,theta,
                V(near?(wolf?114:111):split,279),V(near?split:(wolf?235:233),279),
                V(near?split:(wolf?280:237),kneeHeight+13),V(near?(wolf?70:77):split,kneeHeight+13),V(near?(wolf?86:84):split,kneeHeight-8));
            float shank=Roll(knee,ankle)-Roll(fromKnee,fromFoot);
            Part(g,atlas,fabric,y,fromFoot,ankle,shank,V(near?(wolf?71:79):split,kneeHeight+1),V(near?split:(wolf?295:244),kneeHeight+1),
                V(right,footHeight+8),V(left,footHeight+8));
            Part(g,atlas,fabric,y,fromFoot,ankle,pitch,V(left,footHeight-8),V(right,footHeight-8),
                V(right,sole+4),V(left,sole+4));
        }
        // Upper body counter-rotation around the pelvis keeps grip, quiver and scarf together.
        P center=V(mid,240);
        float lean=2.9f+3.4f*key[8];
        var chest=g.Save();
        g.TranslateTransform(mid+sway,240-rise);g.RotateTransform(lean);g.TranslateTransform(-mid,-240);
        if(wolf){
            Part(g,atlas,x,y,center,center,0,V(lv==3?0:12,0),V(337,0),V(337,280),V(310,282),V(301,291),V(289,294),V(274,290),V(237,246),V(247,311),
                V(210,346),V(193,334),V(186,310),V(134,lv>1?310:292),V(103,275),V(60,322),V(lv==3?0:12,345));
            if(lv==4)Part(g,atlas,x,y,center,center,0,V(0,225),V(117,224),V(82,334),V(31,398),V(0,400));
        }else{
            Part(g,atlas,x,y,center,center,0,V(lv==3?0:6,0),V(315,0),V(315,274),V(229,264),V(230,lv>=2?296:286),
                V(192,lv>=2?313:284),V(162,lv>=2?305:286),V(111,lv>=2?292:276),V(lv==3?0:6,267));
            if(lv==4)Part(g,atlas,x,y,center,center,0,V(0,190),V(108,215),V(88,308),V(30,394),V(0,394));
        }
        P hand=wolf?V(new[]{165,167,166,170,171}[lv],lv==0?266:263)
                   :V(new[]{253,254,249,257,258}[lv],250);
        float unit=wolf?2.017f:2.084f;
        Bow(g,n,hand,(wolf?-35:-49)+key[8]*5,HalfSpan[n]*unit,(wolf?20:15)*unit,unit,null,wolf?18.2f:13.3f);
        g.Restore(chest);
    }
    // Registration in the same units as HalfSpan. The two ends of each old
    // prop, contact with the fingers, and intervening stations are traced on
    // the unscaled source layer. The body mesh samples outside the old prop.
    static readonly float[][] Rails = {
        new float[]{61,202,91,197,116,190,137,182,163,173,189,159,211,140,234,113},
        new float[]{69,196,95,197,119,193,141,186,162,182,185,177,207,167,232,149},
        new float[]{66,208,91,201,112,193,139,182,164,172,189,158,209,140,227,117},
        new float[]{64,198,90,195,113,190,141,183,167,175,193,165,215,150,231,133},
        new float[]{68,200,95,194,118,186,139,178,166,168,193,154,211,139,233,118},
        new float[]{60,198,88,197,115,193,143,187,168,181,191,172,210,159,230,146},
        new float[]{72,181,95,185,117,185,142,179,166,179,191,175,216,163,232,153},
        new float[]{69,188,97,186,122,183,146,178,171,172,199,164,222,153,242,139},
        new float[]{68,195,94,194,122,190,148,184,164,181,185,177,207,167,226,153,244,134},
        new float[]{65,204,90,201,115,196,140,188,163,180,190,167,211,151,228,138},
        new float[]{106,217,121,205,146,194,175,168,190,163,206,156,218,136,226,125,234,119},
        new float[]{126,236,138,224,158,208,188,172,207,161,224,144,233,119,240,101,248,94},
        new float[]{93,211,112,198,145,187,183,155,204,146,220,132,232,103,244,91}
    };
    static readonly float[] Tilt={-28,-19,-29,-22,-26,-18,-14,-11,-18,-21,-37,-48,-39};
    static readonly float[] Foreshorten={.985f,.94f,.98f,.95f,.98f,.95f,.946f,.96f,.97f,.945f,.98f,.98f,.98f};
    static readonly float[][] Strike = {
        new float[]{136,165,272,240,164,190}, new float[]{142,168,275,240,170,191},
        new float[]{136,165,272,240,164,190}, new float[]{144,169,276,240,171,192},
        new float[]{136,165,272,240,164,190}, new float[]{150,167,274,241,179,191},
        new float[]{146,166,275,241,176,192}, new float[]{150,167,274,241,179,191},
        new float[]{146,166,275,241,176,192}, new float[]{150,167,274,241,179,191}
    };
    const float Pixels=1728f/310;
    // String samples relative to the line between tips. First two values
    // delimit the part hidden by the near bracer. Remaining pairs: X, delta Y.
    static readonly float[][] StringPath={
        new[]{128.5f,139,71,.6f,92,2.2f,119,2.8f,141,2.6f,198,.8f},
        new[]{132f,146.5f,81,-.5f,130,1.25f,146,2.3f,181,1.45f,215,.7f},
        new[]{130f,141,86,-1.9f,129,-.3f,141,-.8f,175,-1.2f,211,-.9f},
        new[]{130f,141,76,.1f,161,.2f,212,.8f},
        new[]{129.5f,140.5f,75,-1.4f,107,-.4f,128,-.2f,141,-1.1f,210,-1.1f},
        new[]{132.5f,143.5f,73,-.7f,105,-.5f,130,-1,165,-1,210,-1.2f},
        new[]{133.5f,145,77,-1.7f,98,-2.9f,130,-2.2f,180,-.6f,215,.3f},
        new[]{135.5f,147,77,-1.5f,110,-1.4f,143,-.4f,185,.9f,211,1.2f},
        new[]{140f,149,80,-.2f,93,.7f,117,2.9f,135,3.6f,185,3,207,2.1f,221,1.3f},
        new[]{131.5f,142,110,-.9f,130,-1,150,-1.5f,178,-1.5f,214,-.9f},
        new[]{170f,178,118,-2,140,-1,167,-1.2f,180,-2.9f,205,-4.1f},
        new[]{0f,0,135,-2.3f,167,-.2f,190,.25f,212,-1.1f},
        new[]{0f,0,102,-1.8f,111,.3f,144,2.1f,161,1.8f,210,.3f}
    };
    static void MaskString(Graphics g,int rail,P left,P right){
        var s=StringPath[rail];
        P last=left;
        using var cord=Line(0xffffff,2.25f);
        for(int j=2;j<=s.Length;j+=2){
            var next=j==s.Length?right:V(s[j],left.Y+(right.Y-left.Y)*(s[j]-left.X)/(right.X-left.X)+s[j+1]);
            g.DrawLine(cord,last,next);
            last=next;
        }
        if(s[0]>0){
            float y=left.Y+(right.Y-left.Y)*(s[0]-left.X)/(right.X-left.X);
            g.CompositingMode=CompositingMode.SourceCopy;
            g.FillRectangle(Brushes.Transparent,s[0],y-10,s[1]-s[0],16);
            if(rail==8)g.FillRectangle(Brushes.Transparent,179,150,12,14);
            g.CompositingMode=CompositingMode.SourceOver;
        }
    }
    // Transfer intact nearby material in coherent patches. Large neighborhoods
    // establish fold direction first. Smaller ones recover fur and stitching.
    // Never copy from the masked prop or from a previously synthesized patch.
    static void Detail(System.Numerics.Vector4[] p,int stride,System.Collections.Generic.List<int> region){
        var missing=new bool[p.Length];
        foreach(int i in region)missing[i]=true;
        var shifts=new int[p.Length];
        var rng=new Random(731);
        var guide=(System.Numerics.Vector4[])p.Clone();
        var work=region.Where(i=>p[i].W>30).ToArray();
        for(int pass=0;pass<6;pass++){
            int step=new[]{7,6,4,3,2,1}[pass],dir=pass%2==0?1:-1;
            var taps=(from y in Enumerable.Range(-2,5) from x in Enumerable.Range(-2,5)
                      orderby x*x+y*y select (y*stride+x)*step).ToArray();
            foreach(int i in work){
                int best=0;
                float score=float.MaxValue;
                void Try(int shift){
                    int j=i+shift;
                    if(shift==best || j<16*stride || j>=p.Length-16*stride || missing[j] || p[j].W<200)return;
                    int dx=j%stride-i%stride,dy=j/stride-i/stride;
                    if(Math.Abs(dx)>85 || Math.Abs(dy)>85 || j%stride<16 || j%stride>=stride-16)return;
                    float e=(dx*dx+dy*dy)*1.5f;
                    foreach(int t in taps){
                        if(missing[j+t])return;
                        var diff=p[i+t]-p[j+t];
                        e+=diff.LengthSquared()*(missing[i+t]?1:4);
                        if(e>=score)return;
                    }
                    best=shift;score=e;
                }
                Try(shifts[i]);
                Try(shifts[i-dir]);
                Try(shifts[i-dir*stride]);
                for(int r=80;r>=2;r/=2)Try(best+rng.Next(-r,r+1)+stride*rng.Next(-r,r+1));
                if(best!=0)shifts[i]=best;
            }
            foreach(int i in work){
                // Interpolate across the narrow string along garment folds,
                // avoiding repeated fragments of the neighboring trim.
                int a=1,b=1;
                while(a<=19 && missing[i-a*stride])a++;
                while(b<=19 && missing[i+b*stride])b++;
                if(a+b<=19 && a+b>=10 && p[i-a*stride].W>230 && p[i+b*stride].W>230){
                    float f=(float)a/(a+b);
                    int shift=0;
                    float error=float.MaxValue;
                    for(int d=-10;d<=10;d++){
                        int u=i-a*stride-(int)Math.Round(d*f),v=i+b*stride+(int)Math.Round(d*(1-f));
                        if(missing[u] || missing[v])continue;
                        float e=32*d*d;
                        for(int z=-4;z<=4;z++)e+=(p[u+z]-p[v+z]).LengthSquared();
                        if(e<error){error=e;shift=d;}
                    }
                    var top=p[i-a*stride-(int)Math.Round(shift*f)];
                    var bottom=p[i+b*stride+(int)Math.Round(shift*(1-f))];
                    p[i]=System.Numerics.Vector4.Lerp(top,bottom,f*f*(3-2*f));
                    continue;
                }
                if(shifts[i]==0)continue;
                var sample=p[i+shifts[i]];
                float blend=Math.Clamp((guide[i].W-95)/135f,0,1);
                p[i]=System.Numerics.Vector4.Lerp(guide[i],sample,blend);
            }
            Array.Reverse(work);
        }
    }
    // Rasterize the full prop mask first. Sample intact mesh edges only, so
    // joints between adjoining segments never propagate colors from the prop.
    static void Body(Bitmap b,P[] points,P left,P right,P fist,P other,float cover,float radius,int rail){
        using var mask=new Bitmap(b.Width,b.Height);
        using(var g=Graphics.FromImage(mask)){
            g.ScaleTransform(Pixels,Pixels);
            if(rail>=0)MaskString(g,rail,left,right);
            else {
                using var cord=Line(0xffffff,3.7f);
                g.DrawLine(cord,left,right);
            }
            using var pen=Line(0xffffff,2*radius);
            g.DrawLines(pen,points);
            if(rail>=10) {
                using var wider=Line(0xffffff,16);
                g.DrawLine(wider,Offset(fist,Unit(Tilt[rail]),-5),Offset(fist,Unit(Tilt[rail]),7));
            }
            if(rail==6){
                // The relaxed far paw hangs in front of the old bow.
                g.CompositingMode=CompositingMode.SourceCopy;
                g.FillPolygon(Brushes.Transparent,new[]{V(180.7f,163),V(191,162),V(194.8f,169.7f),V(196,176),V(194,184),V(187,187),V(182,179)});
            }
        }
        int lo=(int)((Math.Min(points.Min(v=>v.X),left.X)-9)*Pixels);
        int hi=(int)((Math.Max(points.Max(v=>v.X),right.X)+9)*Pixels);
        int y0=(int)((Math.Min(points.Min(v=>v.Y),right.Y)-12)*Pixels);
        int y1=(int)((Math.Max(points.Max(v=>v.Y),left.Y)+12)*Pixels);
        // Extend garment and fur color across the narrow occluded strip by
        // solving on the mask only. Use premultiplied samples at silhouettes.
        int stride=hi-lo+2,rows=y1-y0+2,size=stride*rows;
        var pixels=new System.Numerics.Vector4[size];
        var region=new System.Collections.Generic.List<int>();
        for(int i=0;i<size;i++){
            int x=i%stride+lo-1,y=i/stride+y0-1;
            P v=V(x/Pixels,y/Pixels);
            var c=b.GetPixel(x,y);
            if(mask.GetPixel(x,y).A!=0 && (rail>=10 || Length(v,fist)>=cover) && Length(v,other)>=cover && i>=stride && i<size-stride && i%stride>0 && i%stride<stride-1){
                region.Add(i);
            }else pixels[i]=new System.Numerics.Vector4(c.R,c.G,c.B,255)*(c.A/255f);
        }
        for(int pass=0;pass<170;pass++){
            foreach(int i in region){
                var mean=(pixels[i-1]+pixels[i+1]+pixels[i-stride]+pixels[i+stride])*.25f;
                pixels[i]+=1.86f*(mean-pixels[i]);
            }
        }
        if(rail>=0)Detail(pixels,stride,region);
        foreach(int i in region){
            var v=pixels[i];
            int C(float f)=>Math.Clamp((int)(f*255/Math.Max(1,v.W)),0,255);
            b.SetPixel(i%stride+lo-1,i/stride+y0-1,Color.FromArgb(Math.Clamp((int)((v.W-122)*11+127),0,255),C(v.X),C(v.Y),C(v.Z)));
        }
    }
    // Reuse the unobstructed fur and fingers from W3 A, and the human
    // knuckles from H2. Coordinates are in the donor's registered space.
    static void RestoreHands(Graphics g, int rail){
        bool human=rail>=10;
        if(rail!=0 && rail!=2 && rail!=3 && rail!=5 && rail!=9 && !human)return;
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        bool bare=rail==10;
        string id=bare?"H1-tiredA":human?"H2-hurt":"W3-tiredA";
        using var src=new Bitmap(Root+"Source/"+id+".png");
        using var path=new GraphicsPath();
        if(human){
            if(rail==11){
                g.TranslateTransform(189.8f,171.4f);
                g.RotateTransform(-9);
                g.ScaleTransform(1.03f,1.1f);
                g.TranslateTransform(-184.2f,-155.2f);
            }
            if(bare){
                path.AddPolygon(new[]{V(169,157),V(175,155),V(177,156),V(180,163.9f),V(175.3f,165.6f),V(174.6f,171.6f),V(176.5f,170),V(178.3f,171.4f),V(179.8f,170.5f),V(178.5f,173.4f),V(176.2f,174.6f),V(175.6f,174.6f),V(174,175.8f),V(172.5f,175.95f),V(171,175.4f),V(171,171.8f),V(170.7f,167),V(169,165)});
            }else{
                path.AddPolygon(new[]{V(175,154),V(175,150),V(178,147.5f),V(183,146.6f),V(188,149.2f),
                    V(186.8f,150.5f),V(187,156.3f),V(188.3f,156.6f),V(190.8f,156.4f),V(191.4f,156.8f),V(191.4f,158.5f),V(190.3f,160),V(189,160.5f),V(188,162),V(186,162.9f),V(184.5f,163.9f),V(182.5f,164),V(180.5f,164.6f),V(178.6f,163.4f),V(178.5f,161),V(181.6f,157.6f),V(182.7f,156),V(182.5f,153.2f),V(180,153.4f),V(176.5f,155.8f)});
            }
        }else{
            // Fit the wrist, thumb claw and outer claw, including the small
            // sideways shear as the fingers drape over the knee.
            using var fit=rail switch{
                0=>new Matrix(.92f,-.035f,.135f,1.12f,168,166.5f),
                2=>new Matrix(.9f,.065f,.15f,1.04f,178.9f,163.9f),
                3=>new Matrix(.80f,-.015f,.274f,1.155f,177,168.2f),
                5=>new Matrix(1.04f,.16f,.14f,.985f,180,165.4f),
                _=>new Matrix(1,0,.018f,1.04f,175.4f,170)
            };
            g.MultiplyTransform(fit);
            g.TranslateTransform(-174.5f,-169.5f);
            path.AddPolygon(new[]{V(174.5f,169.6f),V(179,167.7f),V(185,166.5f),V(190,171),V(196,177),
                V(198,186),V(194,190),V(190.4f,192.5f),V(189,193),V(184,193.5f),V(179,190),V(173,190.4f),V(171,187),V(172,177),V(174.2f,174),V(174.3f,171)});

        }
        g.SetClip(path,CombineMode.Intersect);
        float left=bare?310.549f:human?269.355f:256.753f,top=bare?250.35f:human?168.71f:184.108f;
        float size=bare?1126.722f:human?1213.548f:1214.637f;
        g.DrawImage(src,new RectangleF(left/Pixels,top/Pixels,size/Pixels,size/Pixels));
        g.Restore(state);
    }
    // The exposed tufts end in a point, even where the original bow
    // covered the silhouette. Draw the dark contour and the inner strands.
    static void Tail(Graphics g,int rail){
        if(rail!=1 && rail!=3 && rail!=4 && rail!=5)return;
        P a,tip,b;
        switch(rail){
            case 1:a=V(77,186);tip=V(85.6f,195);b=V(86,189);break;
            case 3:a=V(83.6f,190);tip=V(96.6f,202);b=V(97,187);break;
            case 4:a=V(85,186);tip=V(91,191.1f);b=V(92,185);break;
            default:a=V(78,189);tip=V(90.6f,203);b=V(93,186);break;
        }
        using var path=new GraphicsPath();
        path.AddBezier(a,V(a.X+1,a.Y+4),V(tip.X-3,tip.Y-1),tip);
        path.AddBezier(tip,V(tip.X-1,tip.Y-2),V(b.X-2,b.Y+1),b);
        using var edge=Line(0x362525,.46f);
        g.DrawPath(edge,path);
        float x=rail==3?105:b.X+4;
        if(rail==3){
            path.AddLines(new[]{b,V(99,184),V(101,187),V(101,184),V(x,179)});
            g.DrawLines(edge,new[]{b,V(99,184),V(101,187),V(101,184),V(x,179)});
        }else path.AddLine(b,V(x,b.Y-1));
        path.AddLines(new[]{V(x,207),V(a.X-2,207),V(a.X-2,a.Y),a});
        var state=g.Save();
        g.SetClip(path);
        g.Clear(Color.Transparent);
        g.Restore(state);
        using var strand=Line(0x9f7969,.48f);
        g.DrawBezier(strand,a.X+1.3f,a.Y,a.X+1.7f,a.Y+3,tip.X-2.5f,tip.Y-2,tip.X-.65f,tip.Y-.7f);
    }
    // Garment landmarks, independent of the bow projection.
    static void Trim(Graphics g,int rail){
        void Gold(float width,params P[] p){
            Stroke(g,0x2a161a,width+.68f,p);
            Stroke(g,0x996238,width,p);
            Stroke(g,0xd8a977,width*.72f,p);
        }
        if(rail==2){
            Stroke(g,0xc9a178,1.28f,V(160.8f,179.8f),V(164,178.4f),V(167.2f,177.7f));
            Stroke(g,0x352643,.55f,V(163,177),V(163.6f,179.6f));
        }
        if(rail==4 || rail==5){
            float y=rail==4?172:179;
            Gold(1.95f,V(120.8f,y-3),V(120.8f,y),V(125,y+1.8f),V(128.8f,y+4));
            if(rail==4)Stroke(g,0xbd8e60,1.7f,V(165,177.4f),V(168,175.4f),V(171,173.6f),V(174,172.5f));
            else Gold(1.65f,V(169.6f,175.3f),V(170.4f,181),V(170.5f,185.7f),V(167,188));
        }
        if(rail==6){
            Gold(2.6f,V(152,173),V(152.8f,181),V(152.9f,186));
            Stroke(g,0xc9986d,1.1f,V(174.3f,185.3f),V(175.9f,181.9f),V(178,184.3f));
        }
        if(rail==7){
            Stroke(g,0x2e1718,.75f,V(179,174),V(185,171.5f),V(193,169));
            Stroke(g,0xd69e67,.38f,V(179,173.3f),V(185,170.8f),V(193,168.3f));
        }
        if(rail==0 || rail==2 || rail==3){
            float x=rail==0?168:rail==2?179:176,y=rail==0?166.5f:rail==2?164:167;
            Stroke(g,0x321e1b,.74f,V(x-.5f,y+.3f),V(x+4,y-1),V(x+9.6f,y-1.7f));
            Stroke(g,rail==0?0xd6b495:0xba8660,.48f,V(x-.6f,y-.4f),V(x+4,y-1.7f),V(x+9.5f,y-2.4f));
        }
    }
    // Registered finger silhouettes, traced from the individual original
    // drawings. Two-handed poses have a second contour (indices 10 and 11).
    // The notch at the thumb admits the shaft without masking a knuckle.
    static readonly P[][] Grips={
        new[]{V(129,173),V(137,168),V(145,174),V(148,177),V(149,181),V(148,184),V(146,185),V(142,187),V(134,189),V(132,188),V(132,182),V(129,178)},
        new[]{V(132,176),V(136,172),V(140,171),V(146,175),V(150,178),V(151.7f,185),V(151,187),V(149,189),V(145,191),V(140,192),V(137,192),V(135,190),V(136.7f,189),V(136.5f,185.8f),V(134,183),V(132,180)},
        new[]{V(130,172),V(136,169),V(140,168),V(148,174),V(150,179),V(150,184),V(148,185.5f),V(144,187),V(139,188.6f),V(135,188.5f),V(134,187),V(134.6f,184),V(133.5f,181),V(130,177)},
        new[]{V(131,174),V(135,170),V(140,169),V(145,172),V(150,176),V(152.3f,179),V(152.8f,184),V(151,186.3f),V(147,188),V(141,189.6f),V(137,189),V(137,184),V(132,179)},
        new[]{V(130,170),V(135,166),V(140,166),V(146,169),V(149.5f,171),V(151,178),V(149.5f,180.4f),V(144,182.6f),V(137,184.6f),V(135,183.5f),V(135,179),V(134,177),V(130,174)},
        new[]{V(132,175),V(135,171),V(141,170),V(148,176),V(152.3f,181),V(153,188),V(151,190),V(146,192.4f),V(139,193.4f),V(135,192),V(135,186),V(134,184),V(132,181)},
        new[]{V(133.4f,169),V(137,164),V(144,163.5f),V(149.5f,173.3f),V(149.4f,181),V(147,183),V(142,184.2f),V(136,184.2f),V(135.5f,183),V(135,177),V(133,173)},
        new[]{V(137,171),V(142,167),V(146,166.5f),V(154.5f,172.4f),V(155.8f,175.4f),V(155.4f,181),V(153,183.5f),V(148,185.6f),V(142,186.3f),V(139,184.7f),V(139.4f,178),V(137,175)},
        new[]{V(139.7f,173),V(144,170),V(149,170),V(155,173.8f),V(158,176.5f),V(159.1f,182.5f),V(158.6f,184.8f),V(156,187),V(151,189.7f),V(145,190.1f),V(142.6f,188.8f),V(144,187.6f),V(144,183),V(140,180)},
        new[]{V(132.5f,179),V(135,175),V(141,173),V(148,178),V(150,181),V(151.6f,186.4f),V(150,189.6f),V(145,191.7f),V(138,193.6f),V(135.5f,192.6f),V(135.8f,187.6f),V(132.8f,184)},
        new[]{V(174.2f,176.6f),V(174,173),V(177,169),V(181,168),V(190.5f,171),V(192,173),V(193.2f,177),V(192.7f,179.7f),V(191,181.2f),V(186.5f,184.2f),V(182,184.8f),V(178.5f,183),V(177,181.7f),V(181,180.5f),V(180,177.6f),V(178,175.8f)},
        new[]{V(175,176),V(175.5f,172.8f),V(180,167),V(185,165.6f),V(192,168.7f),V(194.15f,171),V(194.3f,176),V(192,179.5f),V(188,182.5f),V(183,184.1f),V(179,183.5f),V(177.2f,181.5f),V(180,180.4f),V(180,176),V(179,175)}
    };
    static void ForegroundFingers(Graphics g,Bitmap original,int rail){
        using var path=new GraphicsPath();
        path.AddPolygon(Grips[rail]);
        if(rail==1 || rail==8)path.AddPolygon(Grips[rail==1?10:11]);
        var s=g.Save();
        g.SetClip(path);
        g.ResetTransform();
        g.DrawImageUnscaled(original,0,0);
        g.Restore(s);
    }
    public static void Pose(string id,int n,int rail,float x,float y,float w,float h,bool reference){
        bool bash=rail<0,wolf=n>=5;
        using var b=new Bitmap(1728,1536,PixelFormat.Format32bppArgb);
        using(var src=new Bitmap(Root+"Source/"+id+".png"))
        using(var layer=Graphics.FromImage(b)){
            layer.InterpolationMode=InterpolationMode.HighQualityBicubic;
            layer.PixelOffsetMode=PixelOffsetMode.HighQuality;
            layer.DrawImage(src,new RectangleF(x,y,w,h));
        }
        using var original=(Bitmap)b.Clone();
        P Center,other=V(-100,-100);
        float angle,half,depth,cover=wolf?7.7f:5.8f;
        float second=0;
        P a=V(0,0),z=V(0,0);
        if(bash){
            var k=Strike[n];
            P grip=V(k[0],k[1]),tip=V(k[2],k[3]);
            var knee=V(k[4],k[5]);
            // Both hands occupy the last fifth of the limb. Measure the projected
            // span from the contact point to the existing tip and its wind trail.
            P rear=Offset(grip,Unit(26),wolf?-27:-23);
            angle=Degrees(rear,tip);depth=wolf?16:15;
            half=Length(rear,tip)*.5f;
            Center=Offset(Offset(rear,Unit(angle),half),Unit(angle+90),depth);
            a=Offset(grip,Unit(28),-7.1f);z=Offset(grip,Unit(28),7.1f);
            float cordY=wolf?(n%2==1?188.9f:191.8f):(n==1?192.9f:191.7f);
            float slope=(223.4f-cordY)/55;
            Body(b,new[]{rear,grip,knee,Offset(knee,Unit(37),18)},
                V(grip.X,cordY+(grip.X-191)*slope),V(199,cordY+8*slope),a,z,wolf?8.5f:7.4f,4.6f,-1);
            using var g=Graphics.FromImage(b);
            g.ScaleTransform(Pixels,Pixels);
            using var path=new GraphicsPath();
            path.AddPolygon(new[]{V(knee.X+3,knee.Y+12),V(knee.X+8,knee.Y-12),V(knee.X+6,knee.Y-22),
                V(266,212),V(279,245),V(250,250),V(193,240)});
            g.SetClip(path);g.Clear(Color.Transparent);
        }else{
            var k=Rails[rail];
            P Knot(int i)=>V(k[i*2],k[i*2+1]);
            int last=k.Length/2-1;
            Center=Knot(3);
            if(rail==1 || rail==8)other=Knot(5);
            angle=Tilt[rail];half=HalfSpan[n]*Foreshorten[rail];
            depth=wolf?18:15;
            if(other.X>0){
                second=Length(Center,other)/half;
                angle=Degrees(Center,other);
            }
            // Follow the old line between its served ends.
            P left=Knot(0),right=Knot(last);
            var points=Enumerable.Range(0,last+1).Select(Knot).ToArray();
            Body(b,points,left,right,Center,other,cover,n==0?4.4f:rail==12?6.1f:rail==8?4.2f:5.65f,rail);
        }
        using(var g=Graphics.FromImage(b)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.ScaleTransform(Pixels,Pixels);
            if(rail>=10 || rail==8){
                // Beyond the outstretched wrist only the detached old tip remains.
                var clip=g.Save();
                g.SetClip(new RectangleF(rail==8?199:rail==10?184:rail==11?214:201,rail==8?146:80,106,rail==8?30:101));
                if(rail==8)g.SetClip(new RectangleF(224,126,50,25),CombineMode.Union);
                g.Clear(Color.Transparent);
                g.Restore(clip);
            }
            if(rail==8 || rail==1){
                float d=second/2;
                Center=Offset(Offset(Center,Unit(angle),d*half),Unit(angle+90),depth*d*d*.85f);

            }
            if(rail==6 || rail==0 || rail==3){
                var clip=g.Save();
                using var clear=new GraphicsPath();
                clear.AddPolygon(rail==6?
                    new[]{V(194,169),V(196,173),V(197,178),V(196,183),V(208,185),V(207,167)}:
                    rail==3?new[]{V(186,163),V(186,166),V(195,172),V(204,170),V(204,157)}:
                    new[]{V(178.8f,157),V(178.6f,163),V(188,171),V(197,175),V(198,162),V(182,153)});
                g.SetClip(clear);
                g.Clear(Color.Transparent);
                g.Restore(clip);
            }
            if(rail>=0 && rail<10)RestoreHands(g,rail);
            if(rail==7){
                var clip=g.Save();
                g.SetClip(new RectangleF(192,149,55,21));
                g.Clear(Color.Transparent);
                g.Restore(clip);
            }
            Trim(g,rail);
            Tail(g,rail);
            Bow(g,n,Center,angle,half,depth,1,null,0,bash);
            if(rail>=10){
                // The curled index finger hooks around the back of the grip.
                P start=rail==10?V(173,169):rail==11?V(190,172):V(184,156);
                P end=rail==10?V(177.5f,169.8f):rail==11?V(194.5f,172.3f):V(188.8f,156.2f);
                Stroke(g,0x341a17,4.9f,start,end);
                Stroke(g,0x693721,3.8f,start,end);
                Stroke(g,0xb57750,.52f,Offset(start,Unit(-90),.9f),Offset(end,Unit(-90),.9f));
                Stroke(g,0x381c13,.38f,Offset(end,Unit(206),1.7f),Offset(end,Unit(113),2));
            }
            if(rail>=10)RestoreHands(g,rail);
            if(bash){
                // Maintain the full outline of both fists around the short end.
                using var fingers=new GraphicsPath();
                var grip=V(Strike[n][0],Strike[n][1]);
                var outline=wolf?
                    new[]{V(-19,-5),V(-15,-10),V(-9,-13),V(-5,-12),V(4,-7),V(12,-7),V(17,-2),
                        V(17,2),V(14,7),V(10,10),V(5,9),V(-3,5),V(-10,3),V(-14,1),V(-19,-2)}:
                    new[]{V(-14,-6),V(-11,-10),V(-6,-10),V(3,-7),V(9,-6),V(15,-2),V(16,3),
                        V(14,6),V(11,9),V(7,10),V(0,7),V(-6,5),V(-12,2),V(-14,-1)};
                fingers.AddPolygon(outline.Select(p=>V(grip.X+p.X,grip.Y+p.Y)).ToArray());
                var s=g.Save();
                g.SetClip(fingers);
                g.ResetTransform();
                g.DrawImageUnscaled(original,0,0);
                g.Restore(s);
            }
            else if(rail<10)ForegroundFingers(g,original,rail);
        }
        b.Save(Output+(reference?"References/":"")+id+".png",ImageFormat.Png);
    }
    // Full-frame paintings are the production masters. Registration is to
    // the original ground line and the midpoint of the feet. Each correction
    // is RGB in sRGB levels for violet, leather, pale cloth/fur and warm
    // highlights. Cross-fade ranges to retain the original ink and shading.
    public static void Redraw(string id,float[] rect,float[] tone){
        if(rect.Length!=4 || tone.Length!=12)throw new InvalidDataException(id);
        using var src=new Bitmap(Root+"Redraw/"+id+".png");
        bool strike=id.EndsWith("-bash",StringComparison.Ordinal);
        int size=id.EndsWith("-shot",StringComparison.Ordinal)?1300:1728;
        using var frame=new Bitmap(size,size==1300?1300:1536,PixelFormat.Format32bppArgb);
        var data=src.LockBits(new Rectangle(0,0,src.Width,src.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
        try{
            var rgba=new byte[data.Stride*data.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0,rgba,0,rgba.Length);
            static float Ramp(float v)=>Math.Clamp(v,0,1);
            for(int y=0;y<data.Height;y++)for(int x=0;x<data.Width;x++){
                int i=y*data.Stride+x*4;
                if(rgba[i+3]==0)continue;
                int r=rgba[i+2],g=rgba[i+1],b=rgba[i];
                // The wind streak lives beyond the string. Keep the painted
                // trajectory and let the tip and dark contour remain opaque.
                if(strike && x>data.Width*.82f && y<data.Height*.88f && r>204 && g>189 && b>132){
                    float fade=Ramp((x-data.Width*.82f)/24)*Ramp((data.Height*.88f-y)/30);
                    rgba[i+3]=(byte)(rgba[i+3]*(1-.62f*fade));
                    continue;
                }
                float light=(r+2*g+b)*.25f;
                float violet=Ramp((b-r+9)/17f)*Ramp((b-g)/12f);
                float high=Ramp((light-91)/67f);
                float warm=Ramp((r-b-58)/45f);
                float strength=Ramp((light-12)/30f)*Ramp((255-light)/27f);
                for(int c=0;c<3;c++){
                    float pale=tone[6+c]*(1-warm)+tone[9+c]*warm;
                    float leather=tone[3+c]*(1-high)+pale*high;
                    float change=strength*(tone[c]*violet+leather*(1-violet));
                    int dst=i+2-c;
                    rgba[dst]=(byte)Math.Clamp((int)Math.Round(rgba[dst]+change),0,255);
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(rgba,0,data.Scan0,rgba.Length);
        }finally{src.UnlockBits(data);}
        using(var g=Graphics.FromImage(frame)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.DrawImage(src,new RectangleF(rect[0],rect[1],rect[2],rect[3]));
        }
        frame.Save(Output+id+".png",ImageFormat.Png);
    }
    // Command plates use the idle registration. Pin coordinates and the hand
    // silhouette are measured on each individual unarmed painting.
    public static void Command(string id,int n,float[] fit,float[] grip,float[] silhouette){
        using var body=new Bitmap(Root+"Command/"+id+".png");
        using var frame=new Bitmap(1728,1536,PixelFormat.Format32bppArgb);
        using var weapon=new Bitmap(frame.Width,frame.Height,PixelFormat.Format32bppArgb);
        float scale=fit[2]/body.Width;
        P Place(float x,float y)=>V(fit[0]+x*scale,fit[1]+y*scale);
        using(var g=Graphics.FromImage(weapon)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            // Outer spans include both rounded end caps. The horn tips taper to points.
            float rim=n%5==2?1.2f:n==3?1.4f:n==0?2.4f:2.9f;
            Bow(g,n,Place(grip[0],grip[1]),grip[2],(HalfSpan[n]-rim)*Pixels,(n>=5?23:15)*Pixels,Pixels,command:true);
            var mask=new P[silhouette.Length/2];
            for(int j=0;j<mask.Length;j++)mask[j]=Place(silhouette[2*j],silhouette[2*j+1]);
            g.CompositingMode=CompositingMode.SourceCopy;
            g.FillPolygon(Brushes.Transparent,mask);
        }
        using(var g=Graphics.FromImage(frame)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.DrawImage(body,new RectangleF(fit[0],fit[1],fit[2],scale*body.Height));
            g.DrawImageUnscaled(weapon,0,0);
        }
        frame.Save(Output+id+"-command.png",ImageFormat.Png);
    }
    public static void Bake(bool references){
        Directory.CreateDirectory(Output);
        var keys=File.ReadAllLines(Root+"Walk.csv").Skip(1).Select(line=>line.Split(',').Select(v=>float.Parse(v,CultureInfo.InvariantCulture)).ToArray()).ToArray();

        foreach(string pose in new[]{"Walk","shot"}){
            bool walking=pose=="Walk";
            if(walking==references)continue;
            using(var atlas=new Bitmap(Root+pose+"Atlas.png"))
            for(int n=0;n<10;n++)for(int f=0;f<(walking?4:1);f++){
                string id=(n>=5?"W":"H")+(n%5+1);
                string suffix=walking?"walk"+(f+1):pose;
                using(var b=new Bitmap(1300,1300,PixelFormat.Format32bppArgb)){
                    using(var g=Graphics.FromImage(b)){
                        g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                        g.ScaleTransform(2,2);g.TranslateTransform(115,145);
                        if(walking)Walk(g,atlas,n,f,keys[f]);
                        else Attack(g,atlas,n);
                    }
                    b.Save(Output+(references?"References/":"")+id+"-"+suffix+".png",ImageFormat.Png);
                }
            }
        }
    }
}




