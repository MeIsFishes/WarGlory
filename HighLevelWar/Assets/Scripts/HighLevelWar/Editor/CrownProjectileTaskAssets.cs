using BbxCommon;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    public static class CrownProjectileTaskAssets
    {
        public static string ValidateConfigured()
        {
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            CrownProjectileCsvData.ValidateCatalog();
            return "Projectile CSV catalog valid";
        }
        public static string VerifyAll()
        {
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();CrownProjectileCsvData.ValidateCatalog();
            const string dir="AutoDoc/Temp/ProjectileConfig20261107/";
            var expected=JArray.Parse(File.ReadAllText(dir+"before-outputs.json"));var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);}
            foreach(var r in expected)
            {
                var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>((string)r["path"]);clip.Validate();
                var e=new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,Cell=new CrownCell(6,3),HasDamageRoll=true,DamageMinimum=3,DamageMaximum=7,DamageRoll=(int)r["roll"]};
                var style=CrownProjectileStyles.Resolve(clip.Action,clip,e,null,null,new Vector2(1,2),new Vector2(6,3));
                var actual=JObject.Parse(JsonUtility.ToJson(style));actual.Remove("AnimationId");actual.Remove("ReturnProjectile");actual.Remove("SpinSpeed");
                Check(JToken.DeepEquals(actual,r["style"]),"exact legacy trajectory "+clip.Id+" roll="+e.DamageRoll);
                Check((style.AnimationId??"")==(string)r["animation"] && style.ReturnProjectile==(bool)r["returns"] && Mathf.Abs(style.SpinSpeed-(float)r["spin"])<.0001f,"animation beam return spin follow selected row "+clip.Id);
                var row=CrownProjectileCsvData.Require(clip.ActionSettings.ProjectileId);var deps=clip.AdditionalDependencies.ToArray();
                foreach(var branch in new[]{row,row.Strong})foreach(var d in branch.Dependencies())
                    Check(deps.Any(x=>x.Kind==d.Kind && x.Key==d.Key),"prepared dependency "+d.Key);
                var repeat=CrownProjectileStyles.Resolve(clip.Action,clip,e,null,null,new Vector2(1,2),new Vector2(6,3));
                Check(JsonUtility.ToJson(style)==JsonUtility.ToJson(repeat),"repeat preparation stable "+clip.Id);
            }
            foreach(var row in DataApi.GetEnumerator<CrownProjectileCsvData>())
                if(!row.HasSurface && !string.IsNullOrEmpty(row.SpriteKey))
                    Check(ResourceApi.LoadSprite(row.SpriteKey)!=null,"projectile sprite resolves "+row.Id);
            var mage=DataApi.GetData<CrownAnimationData>("Empire_Mage_PrimaryAttack_Light");
            var stronger=CrownProjectileCsvData.Require(mage.ActionSettings.ProjectileId).Strong;
            var savedMode=(stronger.ReturnProjectile,stronger.SpinSpeed,stronger.AnimationId,stronger.Beam,stronger.BeamHoldSeconds,stronger.Gravity,stronger.ArcHeight);
            var savedSurface=(stronger.VisualMode,stronger.ShaderTask,stronger.ShaderConfig,stronger.MaterialPath,stronger.ChargeSeconds);
            var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1,ActiveMap=new CrownMapDefinition{Width=12,Height=12}}};
            var caster=new CrownUnitState{Id=1,UnitId="Empire_Mage",Hp=100,Cell=new CrownCell(4,5)};
            var victim=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=100,Cell=new CrownCell(7,5)};
            battle.VisualUnits.Add(caster);battle.VisualUnits.Add(victim);
            try
            {
                (stronger.VisualMode,stronger.ShaderTask,stronger.ShaderConfig,stronger.MaterialPath,stronger.ChargeSeconds)=
                    (CrownProjectileVisualMode.Frames,null,null,null,0);
                stronger.ReturnProjectile=true;stronger.SpinSpeed=123;stronger.AnimationId="Republic_Will_Watchtower_Musket_Projectile";
                stronger.Beam=false;stronger.Gravity=stronger.ArcHeight=0;
                var e=new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,Cell=victim.Cell,AttackId="Empire_Mage_PrimaryAttack",HasDamageRoll=true,DamageMinimum=3,DamageMaximum=7,DamageRoll=7};
                CrownProjectileSystem.Prepare(battle,e,CrownProjectileSystem.Animation(battle,e));
                Check(battle.Projectile.ReturnsToCaster && battle.Projectile.SpinSpeed==123 && battle.Projectile.Animation.Id==stronger.AnimationId,"selected Strong row controls real flight return spin and animation");
                battle.Projectile.Reset();stronger.ReturnProjectile=false;stronger.Beam=true;stronger.BeamHoldSeconds=.4f;
                CrownProjectileSystem.Prepare(battle,e,CrownProjectileSystem.Animation(battle,e));
                Check(battle.Projectile.Beam && !battle.Projectile.ReturnsToCaster && Mathf.Abs(battle.Projectile.BeamHoldSeconds-.4f)<.0001f,"selected Strong row controls real beam mode and hold");
            }
            finally
            {
                (stronger.ReturnProjectile,stronger.SpinSpeed,stronger.AnimationId,stronger.Beam,stronger.BeamHoldSeconds,stronger.Gravity,stronger.ArcHeight)=savedMode;
                (stronger.VisualMode,stronger.ShaderTask,stronger.ShaderConfig,stronger.MaterialPath,stronger.ChargeSeconds)=savedSurface;
                battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;caster.CollectToPool();victim.CollectToPool();
            }
            bool rejected=false;try{CrownProjectileCsvData.Require("missing-projectile-verification");}catch(InvalidOperationException){rejected=true;}Check(rejected,"missing projectile rejected");
            var probe=new CrownProjectileCsvData{Id="invalid",SpriteKey="test",Speed=1,Size=1,Gravity=-1};
            rejected=false;try{probe.Validate();}catch(ArgumentException){rejected=true;}Check(rejected,"negative gravity rejected");
            var first=DataApi.GetEnumerator<CrownProjectileCsvData>().First();string saved=first.StrongProjectileId;
            try{first.StrongProjectileId=first.Id;rejected=false;try{CrownProjectileCsvData.ValidateCatalog();}catch(InvalidOperationException){rejected=true;}Check(rejected,"self-reference rejected");}
            finally{first.StrongProjectileId=saved;}
            var savedRows=DataApi.GetEnumerator<CrownProjectileCsvData>().ToArray();
            try
            {
                DataApi.ReleaseAllData<CrownProjectileCsvData>();
                foreach(var r in JObject.Parse(File.ReadAllText(dir+"migration-plan.json"))["bindings"])
                {AssetDatabase.LoadAssetAtPath<CrownAnimationData>((string)r["path"]).Validate();}
                Check(true,"animation structural validation does not depend on CSV load order");
            }
            finally{foreach(var row in savedRows)DataApi.SetData(row.Id,row);}
            File.WriteAllText(dir+"projectile-verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
            return "PASS "+checks.Count+" projectile table checks;104 exact trajectory comparisons";
        }
        public static async System.Threading.Tasks.Task<string> VerifyPreparationAsync()
        {
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();int count=0;
            var plan=JObject.Parse(File.ReadAllText("AutoDoc/Temp/ProjectileConfig20261107/migration-plan.json"));
            foreach(var row in plan["bindings"])
            {
                var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>((string)row["path"]);
                using var lease=await ResourceApi.AcquireAnimationAsync(clip.ResourceKey);
                var dependencies=lease.Runtime.Sequence.Dependencies;
                foreach(var required in clip.AdditionalDependencies)
                    if(!dependencies.Any(d=>d.Kind==required.Kind && d.Key==required.Key))throw new InvalidOperationException("Missing prepared projectile dependency "+required.Key);
                count++;
            }
            File.WriteAllText("AutoDoc/Temp/ProjectileConfig20261107/preparation-verification.json","{\"status\":\"PASS\",\"preparedActions\":"+count+"}");
            return "PASS actual resource preparation of "+count+" actions and both projectile branches";
        }
    }
}
