using BbxCommon;
using System;
using UnityEngine;

namespace HighLevelWar
{
    [Serializable] public struct CrownSettlementBodyPose
    {
        public float Growth,Breakup,Drop,Opacity;
        public static CrownSettlementBodyPose Lerp(CrownSettlementBodyPose a,CrownSettlementBodyPose b,float t)
            =>new(){Growth=Mathf.Lerp(a.Growth,b.Growth,t),Breakup=Mathf.Lerp(a.Breakup,b.Breakup,t),
                Drop=Mathf.Lerp(a.Drop,b.Drop,t),Opacity=Mathf.Lerp(a.Opacity,b.Opacity,t)};
    }

    /// <summary>Complete-model subject motion sampled on the existing animation sequence.</summary>
    [Serializable] public sealed class CrownSettlementBodyTrack
    {
        public string FromModelId,ToModelId,BaseModelId;
        public string UpgradeAnimationId;
        public Vector2 UpgradePoint;
        public float UpgradeSize;
        public Rect UpgradeRoofRegion;
        public int UpgradeTintProfile;
        public ECrownSettlementTransitionKind Kind;
        public Rect Region;
        public Rect[] Subjects=Array.Empty<Rect>();
        public Vector2[] Outline0=Array.Empty<Vector2>(),Outline1=Array.Empty<Vector2>();
        public CrownSettlementBodyPose[] Poses=Array.Empty<CrownSettlementBodyPose>();
        public void Validate(string id,int count)
        {
            if(UpgradeTintProfile<0 || UpgradeTintProfile>2)throw new ArgumentException("Invalid construction tint profile: "+id);
            if(!string.IsNullOrEmpty(UpgradeAnimationId) && (Kind!=ECrownSettlementTransitionKind.Build ||
                !Unit(UpgradePoint.x)||!Unit(UpgradePoint.y)||!float.IsFinite(UpgradeSize)||UpgradeSize<=0||UpgradeSize>1))
                throw new ArgumentException("Invalid authored settlement upgrade placement: "+id);
            if(!string.IsNullOrEmpty(UpgradeAnimationId) && (!Unit(UpgradeRoofRegion.x)||!Unit(UpgradeRoofRegion.y)||
                !float.IsFinite(UpgradeRoofRegion.width)||!float.IsFinite(UpgradeRoofRegion.height)||UpgradeRoofRegion.width<=0||UpgradeRoofRegion.height<=0||
                UpgradeRoofRegion.xMax>1||UpgradeRoofRegion.yMax>1))
                throw new ArgumentException("Invalid authored upgrade roof tint region: "+id);
            if(string.IsNullOrWhiteSpace(FromModelId)||string.IsNullOrWhiteSpace(ToModelId)||string.IsNullOrWhiteSpace(BaseModelId)||!Enum.IsDefined(typeof(ECrownSettlementTransitionKind),Kind)||
                Subjects==null||Subjects.Length<1||Subjects.Length>2||count<1||Poses==null||Poses.Length!=count||!float.IsFinite(Region.x)||!float.IsFinite(Region.y)||!float.IsFinite(Region.width)||!float.IsFinite(Region.height)||
                Region.x<0||Region.y<0||Region.xMax>1||Region.yMax>1||Region.width<=0||Region.height<=0)
                throw new ArgumentException("Invalid complete settlement body track: "+id);
            foreach(var r in Subjects)
                // Rect unions reconstruct xMax/yMax from width; allow only floating-point roundoff.
                if(!float.IsFinite(r.x)||!float.IsFinite(r.y)||!float.IsFinite(r.width)||!float.IsFinite(r.height)||r.width<=0||r.height<=0||
                    r.xMin<Region.xMin-0.000001f||r.yMin<Region.yMin-0.000001f||r.xMax>Region.xMax+0.000001f||r.yMax>Region.yMax+0.000001f)
                    throw new ArgumentException("Invalid settlement subject bounds: "+id);
            ValidateOutline(Outline0,Subjects[0],id);
            if(Subjects.Length==2)ValidateOutline(Outline1,Subjects[1],id);
            else if(Outline1==null||Outline1.Length!=0)throw new ArgumentException("Unexpected settlement second outline: "+id);
            foreach(var p in Poses)
                if(!Unit(p.Growth)||!Unit(p.Breakup)||!Unit(p.Drop)||!Unit(p.Opacity))throw new ArgumentException("Invalid settlement body pose: "+id);
            var first=Poses[0];var last=Poses[Poses.Length-1];
            if(first.Breakup!=0||first.Drop!=0||first.Opacity!=1||
                Kind==ECrownSettlementTransitionKind.Build && (first.Growth!=0||last.Growth!=1||last.Opacity!=1)||
                Kind==ECrownSettlementTransitionKind.Demolish && (last.Drop<=0||last.Breakup<=0||last.Opacity!=0))
                throw new ArgumentException("Invalid settlement body endpoints: "+id);
        }
        private static bool Unit(float value)=>float.IsFinite(value)&&value>=0&&value<=1;
        private static void ValidateOutline(Vector2[] points,Rect bounds,string id)
        {
            if(points==null||points.Length<3||points.Length>8)throw new ArgumentException("Invalid settlement subject outline: "+id);
            float area=0;
            for(int i=0;i<points.Length;i++)
            {
                var a=points[i];var b=points[(i+1)%points.Length];
                if(!Unit(a.x)||!Unit(a.y)||a.x<bounds.xMin-.000001f||a.x>bounds.xMax+.000001f||a.y<bounds.yMin-.000001f||a.y>bounds.yMax+.000001f||
                    (a-b).sqrMagnitude<.00000001f)throw new ArgumentException("Invalid settlement outline vertex: "+id);
                area+=a.x*b.y-b.x*a.y;
                for(int j=i+2;j<points.Length;j++)
                {
                    if(i==0&&j==points.Length-1)continue;
                    var c=points[j];var d=points[(j+1)%points.Length];
                    if(Cross(a,b,c)*Cross(a,b,d)<0&&Cross(c,d,a)*Cross(c,d,b)<0||
                        OnSegment(a,b,c)||OnSegment(a,b,d)||OnSegment(c,d,a)||OnSegment(c,d,b))
                        throw new ArgumentException("Self-intersecting settlement subject outline: "+id);
                }
            }
            if(Mathf.Abs(area)<.000001f)throw new ArgumentException("Empty settlement subject outline: "+id);
        }
        private static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        private static bool OnSegment(Vector2 a,Vector2 b,Vector2 p)=>Mathf.Abs(Cross(a,b,p))<.00000001f&&
            p.x>=Mathf.Min(a.x,b.x)&&p.x<=Mathf.Max(a.x,b.x)&&p.y>=Mathf.Min(a.y,b.y)&&p.y<=Mathf.Max(a.y,b.y);
        public CrownSettlementBodyPose Sample(FrameAnimationSequence sequence,float seconds)
        {
            int frame=sequence.FrameAt(seconds);
            if(frame>=Poses.Length-1)return Poses[Poses.Length-1];
            float start=sequence.TimeAt(frame),end=sequence.TimeAt(frame+1);
            return CrownSettlementBodyPose.Lerp(Poses[frame],Poses[frame+1],Mathf.Clamp01((seconds-start)/(end-start)));
        }
    }
}
