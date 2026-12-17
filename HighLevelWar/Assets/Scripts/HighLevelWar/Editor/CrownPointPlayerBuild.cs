using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownPointPlayerBuild
    {
        public const string Output="Builds/CrownSimulatorForecast";

        [MenuItem("Tools/Crown/Build Windows Point Simulator")]
        public static void Build()
            =>BuildPlayer(Output,false);

        [MenuItem("Tools/Crown/Build Windows Expansion Match")]
        public static void BuildExpansion()
            =>BuildPlayer("Builds/CrownExpansion",true);

        private static void BuildPlayer(string output,bool expansion)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit play mode before building");
            Directory.CreateDirectory(output);
            string SourceHash()=>HashTree("Assets/Scripts",p=>p.EndsWith(".cs") && !p.Contains("/Editor/") && !p.Contains("~/"));
            string DataHash()=>HashTree("Assets/Resources/Crown",p=>(p.Contains("/Data/") || p.Contains("/AI/") || p.Contains("/Task/")) &&
                (p.EndsWith(".asset") || p.EndsWith(".csv") || p.EndsWith(".json") && !p.EndsWith(".editor.json")));
            string sources=SourceHash(),data=DataHash();
            // TMP's pre-build hook clears dynamic atlases in source assets. Keep the
            // packaged copy independent of authoring data in the working checkout.
            var fontSources=new Dictionary<string,byte[]>();
            foreach(string guid in AssetDatabase.FindAssets("t:TMP_FontAsset",new[]{"Assets"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
                if(font.atlasPopulationMode!=TMPro.AtlasPopulationMode.Dynamic)continue;
                AssetDatabase.SaveAssetIfDirty(font);
                fontSources[path]=File.ReadAllBytes(path);
            }
            BuildReport result;
            try
            {
                result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName=output+"/CrownSimulator.exe",
                    target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4,
                    extraScriptingDefines=expansion?new[]{"CROWN_POINT_WORKER","CROWN_EXPANSION"}:new[]{"CROWN_POINT_WORKER"}
                });
            }
            finally
            {
                foreach(var pair in fontSources)
                    if(!File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value))
                    {
                        File.WriteAllBytes(pair.Key,pair.Value);
                        AssetDatabase.ImportAsset(pair.Key,ImportAssetOptions.ForceSynchronousImport);
                    }
            }
            if(result.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException("CrownSimulator Windows build: "+result.summary.result+" ("+result.summary.totalErrors+" errors)");
            if(sources!=SourceHash() || data!=DataHash())
                throw new InvalidOperationException("Simulation sources or data changed during packaging; rebuild against a stable snapshot");
            var manifest=new{
                target=expansion?"CrownExpansion":"CrownSimulator",unity=Application.unityVersion,buildGuid=result.summary.guid.ToString(),
                sourcesSha256=sources,dataSha256=data,policyWorkerProtocol=3,policyWorkerLanes=expansion?1:4};
            string destination=Path.Combine(output,"simulation-build.json");
            string temporary=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllText(temporary,JsonConvert.SerializeObject(manifest,Formatting.Indented),new UTF8Encoding(false));
                if(File.Exists(destination))File.Replace(temporary,destination,null);
                else File.Move(temporary,destination);
            }
            finally{if(File.Exists(temporary))File.Delete(temporary);}
            Debug.Log("CrownSimulator built at "+Path.GetFullPath(output));
        }
        private static string HashTree(string root,Func<string,bool> include)
        {
            using var sha=SHA256.Create();
            var text=new StringBuilder();
            foreach(string file in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)
                .Select(p=>p.Replace('\\','/')).Where(include).OrderBy(p=>p,StringComparer.Ordinal))
            {
                using var stream=File.OpenRead(file);
                text.Append(file).Append('\t').Append(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")).Append('\n');
            }
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-","").ToLowerInvariant();
        }
    }
}
