using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownProjectileTaskAssets
    {
        private const string Folder="Assets/Resources/Crown/Data/Animations/";
        private const string Evidence="AutoDoc/Temp/2026-09-27-ProjectileTask";
        private static IEnumerable<CrownAnimationData> Clips()
        {
            foreach(string group in new[]{"Empire_Archer_PrimaryAttack","Empire_Mage_PrimaryAttack","Shared_Priest_HolyBolt"})
                foreach(string strength in new[]{"Light","Heavy"})
                    yield return AssetDatabase.LoadAssetAtPath<CrownAnimationData>(Folder+group+"_"+strength+".asset")
                        ??throw new InvalidOperationException("Missing ranged animation "+group+" "+strength);
        }
        private static string Escape(string s)=>s.Replace("\\","\\\\").Replace(",","\\,").Replace(";","\\;");
        private static string Parameters(CrownAnimationActionSettings settings,float gravity=0,float strongArc=0,float timeScaleMin=1,float timeScaleMax=1)
        {
            string Branch(string name,float arc)
            {
                string prefix="Crown.Projectile."+name+".";
                return prefix+"SpriteKey,string,"+Escape(settings.ProjectileKey)+";"+
                    prefix+"Speed,float,"+settings.ProjectileSpeed.ToString("R",CultureInfo.InvariantCulture)+";"+
                    prefix+"Size,float,"+settings.ProjectileSize.ToString("R",CultureInfo.InvariantCulture)+";"+
                    prefix+"ArcHeight,float,"+arc.ToString("R",CultureInfo.InvariantCulture)+";"+
                    prefix+"Gravity,float,"+gravity.ToString("R",CultureInfo.InvariantCulture)+";"+
                    prefix+"FlightTimeScaleMin,float,"+timeScaleMin.ToString("R",CultureInfo.InvariantCulture)+";"+
                    prefix+"FlightTimeScaleMax,float,"+timeScaleMax.ToString("R",CultureInfo.InvariantCulture);
            }
            return Branch("Normal",settings.ArcHeight)+";"+Branch("Strong",strongArc);
        }
        public static string ConfigureCatapult()
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>(Folder+"Empire_Catapult_PrimaryAttack.asset")
                ??throw new InvalidOperationException("Missing catapult attack animation");
            clip.Validate();
            if(string.IsNullOrWhiteSpace(clip.ActionSettings.ProjectileKey))throw new InvalidOperationException("Missing stone projectile");
            clip.ActionSettings.ProjectileTaskKey="CrownProjectileStyle";
            clip.ActionSettings.ProjectileTaskParameters=Parameters(clip.ActionSettings,12.5f,clip.ActionSettings.ArcHeight,1,1.25f);
            clip.Validate();EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
            ResourceApi.EditorOperation.RefreshResourcesIndex();return "Catapult uses per-projectile ballistic Task";
        }
        public static string Configure()
        {
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            var clips=Clips().ToArray();
            foreach(var clip in clips)
            {
                clip.Validate();
                if(string.IsNullOrWhiteSpace(clip.ActionSettings.ProjectileKey))throw new InvalidOperationException("No projectile: "+clip.Id);
                if(!string.IsNullOrEmpty(clip.ActionSettings.ProjectileTaskKey) && clip.ActionSettings.ProjectileTaskKey!="CrownProjectileStyle")
                    throw new InvalidOperationException("Unexpected existing projectile Task: "+clip.Id);
            }
            Directory.CreateDirectory(Evidence);
            foreach(var clip in clips)
            {
                string snapshot=Evidence+"/"+clip.Id+"-before.json";
                if(!File.Exists(snapshot))File.WriteAllText(snapshot,JsonUtility.ToJson(clip.ActionSettings,true));
                clip.ActionSettings.ProjectileTaskKey="CrownProjectileStyle";
                clip.ActionSettings.ProjectileTaskParameters=Parameters(clip.ActionSettings);
                clip.Validate();EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
            }
            ResourcesDictionaryBuilder.BuildResourcesDictionary();ResourceApi.EditorOperation.RefreshResourcesIndex();
            return clips.Length+" ranged animation assets configured; projectile speed and contact frames preserved";
        }
    }
}
