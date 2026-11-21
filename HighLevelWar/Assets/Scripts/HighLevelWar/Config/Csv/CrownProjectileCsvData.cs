using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownProjectileCsvData : CsvDataBase<CrownProjectileCsvData>
    {
        public string Id,SpriteKey,AnimationId,StrongProjectileId;
        public string TetherKey;
        public float Speed,Size,ArcHeight,Gravity,FlightTimeScaleMin=1,FlightTimeScaleMax=1,BeamHoldSeconds,SpinSpeed;
        public bool Beam,ReturnProjectile;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownProjectileCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));SpriteKey=GetStringFromKey(nameof(SpriteKey));AnimationId=GetStringFromKey(nameof(AnimationId));StrongProjectileId=GetStringFromKey(nameof(StrongProjectileId));
            TetherKey=GetStringFromKey(nameof(TetherKey),"");
            Speed=ParseFloatFromKey(nameof(Speed));Size=ParseFloatFromKey(nameof(Size));ArcHeight=ParseFloatFromKey(nameof(ArcHeight));Gravity=ParseFloatFromKey(nameof(Gravity));
            FlightTimeScaleMin=ParseFloatFromKey(nameof(FlightTimeScaleMin),1);FlightTimeScaleMax=ParseFloatFromKey(nameof(FlightTimeScaleMax),1);
            BeamHoldSeconds=ParseFloatFromKey(nameof(BeamHoldSeconds));SpinSpeed=ParseFloatFromKey(nameof(SpinSpeed));
            int beam=ParseIntFromKey(nameof(Beam)),returns=ParseIntFromKey(nameof(ReturnProjectile));
            if(beam<0 || beam>1 || returns<0 || returns>1)throw new ArgumentException("Projectile flags must be zero or one: "+Id);
            Beam=beam==1;ReturnProjectile=returns==1;
            Validate();DataApi.SetData(Id,this);
        }
        public static CrownProjectileCsvData Require(string id)=>DataApi.GetData<CrownProjectileCsvData>(id)
            ??throw new InvalidOperationException("Missing projectile configuration: "+id);
        public CrownProjectileCsvData Strong=>string.IsNullOrEmpty(StrongProjectileId)?this:Require(StrongProjectileId);
        public void Validate()
        {
            bool Valid(float n)=>CrownProjectileStyle.Finite(n);
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(SpriteKey) || !Valid(Speed) || Speed<=0 || !Valid(Size) || Size<=0 ||
                !Valid(ArcHeight) || ArcHeight<0 || !Valid(Gravity) || Gravity<0 || !Valid(FlightTimeScaleMin) || FlightTimeScaleMin<1 ||
                !Valid(FlightTimeScaleMax) || FlightTimeScaleMax<FlightTimeScaleMin || !Valid(BeamHoldSeconds) || BeamHoldSeconds<0 || !Valid(SpinSpeed) ||
                Beam && (ReturnProjectile || ArcHeight!=0 || Gravity!=0))throw new ArgumentException("Invalid projectile configuration: "+Id);
        }
        public IEnumerable<FrameAnimationDependency> Dependencies()
        {
            yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Sprite,Key=SpriteKey};
            if(!string.IsNullOrEmpty(TetherKey))yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Sprite,Key=TetherKey};
            if(!string.IsNullOrEmpty(AnimationId))
            {
                var clip=DataApi.GetData<CrownAnimationData>(AnimationId)??throw new InvalidOperationException("Missing projectile animation: "+AnimationId);
                foreach(var frame in clip.Frames)yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Sprite,Key=frame.SpriteKey};
                foreach(var dependency in clip.Sequence.Dependencies)yield return dependency;
            }
        }
        public static void ValidateCatalog()
        {
            foreach(var row in DataApi.GetEnumerator<CrownProjectileCsvData>())
            {
                row.Validate();var strong=row.Strong;
                if(string.IsNullOrEmpty(ResourceApi.GetFile(row.SpriteKey).Path))throw new InvalidOperationException("Missing projectile sprite resource: "+row.SpriteKey);
                if(!string.IsNullOrEmpty(row.StrongProjectileId) && (ReferenceEquals(row,strong) || !string.IsNullOrEmpty(strong.StrongProjectileId)))
                    throw new InvalidOperationException("Projectile strong reference must be one step: "+row.Id);
                if(!string.IsNullOrEmpty(row.AnimationId))
                {
                    var clip=DataApi.GetData<CrownAnimationData>(row.AnimationId);
                    if(clip==null || clip.Kind!=CrownAnimationKind.Presentation)throw new InvalidOperationException("Invalid projectile animation: "+row.Id);
                    if(!string.IsNullOrEmpty(clip.ActionSettings.ProjectileId))throw new InvalidOperationException("Projectile animation cannot launch another projectile: "+row.Id);
                    foreach(var f in clip.Frames)if(f.Scale!=1 || f.Offset!=UnityEngine.Vector2.zero || f.SourceUv!=new UnityEngine.Rect(0,0,1,1))
                        throw new InvalidOperationException("Projectile animation must use full registered frames: "+row.Id);
                }
            }
            foreach(var clip in DataApi.GetEnumerator<CrownAnimationData>())
                if(!string.IsNullOrEmpty(clip.ActionSettings.ProjectileId))
                {
                    var row=Require(clip.ActionSettings.ProjectileId);
                    if((row.ReturnProjectile || row.Strong.ReturnProjectile) && clip.Frames.Length!=1)
                        throw new InvalidOperationException("Returning projectile requires one release pose: "+clip.Id);
                }
        }
    }
}
