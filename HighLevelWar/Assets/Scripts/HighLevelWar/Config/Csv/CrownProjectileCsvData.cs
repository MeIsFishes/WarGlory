using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownProjectileVisualMode { Auto, Frames, Shader, Fan }

    public sealed class CrownProjectileCsvData : CsvDataBase<CrownProjectileCsvData>
    {
        public string Id,SpriteKey,AnimationId,StrongProjectileId;
        public string TetherKey,MaterialPath,ShaderTask,ShaderConfig;
        public CrownProjectileVisualMode VisualMode;
        public float LaunchClearance,TrailOffset,MistTail;
        public float SurfaceHeight,GroundOffset,DescentSeconds,HoldSeconds,AfterglowSeconds,ChargeSeconds;
        private UnityEngine.Material surface;
        private CrownShaderPresentation shader;
        private bool HasShaderConfig=>!string.IsNullOrWhiteSpace(ShaderTask) || !string.IsNullOrWhiteSpace(ShaderConfig);
        public bool HasSurface=>VisualMode==CrownProjectileVisualMode.Shader || VisualMode==CrownProjectileVisualMode.Fan ||
            VisualMode==CrownProjectileVisualMode.Auto && (HasShaderConfig || !string.IsNullOrWhiteSpace(MaterialPath));
        public CrownShaderPresentation Shader=>shader??=CrownShaderPresentation.Resolve(ShaderTask,ShaderConfig);
        public float SurfaceCharge=>Shader?.ChargeSeconds??ChargeSeconds;
        public float SurfaceAfterglow=>Shader?.AfterglowSeconds??AfterglowSeconds;
        public bool DescendAtTarget;
        public bool HasDescent=>DescentSeconds>0;
        public bool SweepsGround=>HasDescent && !DescendAtTarget;
        public UnityEngine.Material Surface
        {
            get
            {
                if(HasShaderConfig)return Shader.Material;
                if(string.IsNullOrEmpty(MaterialPath) || surface!=null)return surface;
                int separator=MaterialPath.LastIndexOf('/');
                if(separator<=0)throw new InvalidOperationException("Invalid material path: "+MaterialPath);
                string name=MaterialPath.Substring(separator+1);
                surface=Array.Find(ResourceApi.LoadNativeMaterials(MaterialPath.Substring(0,separator)),m=>m.name==name);
                return surface!=null?surface:throw new InvalidOperationException("Missing projectile material: "+MaterialPath);
            }
        }
        public float Speed,Size,ArcHeight,Gravity,FlightTimeScaleMin=1,FlightTimeScaleMax=1,BeamHoldSeconds,SpinSpeed;
        public bool Beam,ReturnProjectile;
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownProjectileCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));SpriteKey=GetStringFromKey(nameof(SpriteKey));AnimationId=GetStringFromKey(nameof(AnimationId));StrongProjectileId=GetStringFromKey(nameof(StrongProjectileId));
            TetherKey=GetStringFromKey(nameof(TetherKey),"");
            MaterialPath=GetStringFromKey(nameof(MaterialPath),"");
            ShaderTask=GetStringFromKey(nameof(ShaderTask),"");
            ShaderConfig=GetStringFromKey(nameof(ShaderConfig),"");
            string visualMode=GetStringFromKey(nameof(VisualMode),"");
            VisualMode=visualMode.Length==0?CrownProjectileVisualMode.Auto:Enum.Parse<CrownProjectileVisualMode>(visualMode);
            LaunchClearance=OptionalFloat(nameof(LaunchClearance));
            TrailOffset=OptionalFloat(nameof(TrailOffset));
            MistTail=OptionalFloat(nameof(MistTail));
            SurfaceHeight=OptionalFloat(nameof(SurfaceHeight));GroundOffset=OptionalFloat(nameof(GroundOffset));
            DescentSeconds=OptionalFloat(nameof(DescentSeconds));HoldSeconds=OptionalFloat(nameof(HoldSeconds));
            DescendAtTarget=GetStringFromKey(nameof(DescendAtTarget),"") switch
            {
                "1"=>true,
                "" or "0"=>false,
                _=>throw new ArgumentException("Invalid descent placement flag: "+Id)
            };
            AfterglowSeconds=OptionalFloat(nameof(AfterglowSeconds));
            ChargeSeconds=OptionalFloat(nameof(ChargeSeconds));
            Speed=ParseFloatFromKey(nameof(Speed));Size=ParseFloatFromKey(nameof(Size));ArcHeight=ParseFloatFromKey(nameof(ArcHeight));Gravity=ParseFloatFromKey(nameof(Gravity));
            FlightTimeScaleMin=ParseFloatFromKey(nameof(FlightTimeScaleMin),1);FlightTimeScaleMax=ParseFloatFromKey(nameof(FlightTimeScaleMax),1);
            BeamHoldSeconds=ParseFloatFromKey(nameof(BeamHoldSeconds));SpinSpeed=ParseFloatFromKey(nameof(SpinSpeed));
            int beam=ParseIntFromKey(nameof(Beam)),returns=ParseIntFromKey(nameof(ReturnProjectile));
            if(beam<0 || beam>1 || returns<0 || returns>1)throw new ArgumentException("Projectile flags must be zero or one: "+Id);
            Beam=beam==1;ReturnProjectile=returns==1;
            Validate();DataApi.SetData(Id,this);
        }
        private float OptionalFloat(string key)=>GetStringFromKey(key,null)==null?0:ParseFloatFromKey(key);
        public static CrownProjectileCsvData Require(string id)=>DataApi.GetData<CrownProjectileCsvData>(id)
            ??throw new InvalidOperationException("Missing projectile configuration: "+id);
        public CrownProjectileCsvData Strong=>string.IsNullOrEmpty(StrongProjectileId)?this:Require(StrongProjectileId);
        public void Validate()
        {
            bool Valid(float n)=>CrownProjectileStyle.Finite(n);
            bool hasMaterial=!string.IsNullOrWhiteSpace(MaterialPath);
            if(string.IsNullOrWhiteSpace(Id) || !Enum.IsDefined(typeof(CrownProjectileVisualMode),VisualMode) ||
                !HasSurface && string.IsNullOrWhiteSpace(SpriteKey) && string.IsNullOrWhiteSpace(AnimationId) ||
                VisualMode==CrownProjectileVisualMode.Fan && (!Beam || BeamHoldSeconds<=0 || HasDescent || !string.IsNullOrEmpty(TetherKey)) ||
                VisualMode==CrownProjectileVisualMode.Frames && (HasShaderConfig || hasMaterial) ||
                HasSurface && (HasShaderConfig==hasMaterial || !string.IsNullOrWhiteSpace(AnimationId)) ||
                !Valid(Speed) || Speed<=0 || !Valid(Size) || Size<=0 ||
                !Valid(ArcHeight) || ArcHeight<0 || !Valid(Gravity) || Gravity<0 || !Valid(FlightTimeScaleMin) || FlightTimeScaleMin<1 ||
                !Valid(FlightTimeScaleMax) || FlightTimeScaleMax<FlightTimeScaleMin || !Valid(BeamHoldSeconds) || BeamHoldSeconds<0 || !Valid(SpinSpeed) ||
                !Valid(SurfaceHeight) || SurfaceHeight<0 || !Valid(GroundOffset) || !Valid(DescentSeconds) || DescentSeconds<0 ||
                !Valid(HoldSeconds) || HoldSeconds<0 || !Valid(AfterglowSeconds) || AfterglowSeconds<0 ||
                !Valid(ChargeSeconds) || ChargeSeconds<0 || ChargeSeconds>0 && !HasSurface ||
                HasDescent && (!HasSurface || SurfaceHeight<=0 || !Beam) || DescendAtTarget && !HasDescent ||
                Beam && (ReturnProjectile || ArcHeight!=0 || Gravity!=0))throw new ArgumentException("Invalid projectile configuration: "+Id);
        }
        public IEnumerable<FrameAnimationDependency> Dependencies()
        {
            if(HasShaderConfig)yield return new FrameAnimationDependency{Kind=FrameAnimationDependencyKind.Task,
                Key=string.IsNullOrWhiteSpace(ShaderTask)?CrownShaderPresentation.ConfigTaskKey:ShaderTask};
            if(!HasSurface && !string.IsNullOrEmpty(SpriteKey))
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
                if(row.HasSurface)_ = row.Surface;
                if(!row.HasSurface && !string.IsNullOrEmpty(row.SpriteKey) && string.IsNullOrEmpty(ResourceApi.GetFile(row.SpriteKey).Path))
                    throw new InvalidOperationException("Missing projectile sprite resource: "+row.SpriteKey);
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
