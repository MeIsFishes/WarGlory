#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Schedules the existing rule simulation one action at a time; never enters Play Mode.</summary>
    public static class CrownFrontBatchJob
    {
        private static IEnumerator<bool> running;
        private static Status status;
        private static string directory;
        private static readonly List<CrownBattleStageStartupData> inputs=new();
        private static StackTraceLogType priorLogStack;
        private static DateTime nextInputCheck;
        [Serializable] private sealed class Status
        {
            public string State,Error,Directory,RuleManifestHash;
            public int Completed,Total,Actions,SeedCount,Rounds,MatchLimit;
            public uint FirstSeed;
            public List<string> Results=new(),InterruptedAttempts=new();
        }
        [Serializable] private sealed class RuleManifest {public List<RuleFile> Files;}
        [Serializable] private sealed class RuleFile {public string Path,Sha256;}
        private static string RunDirectory(string run)
        {
            if(string.IsNullOrWhiteSpace(run) || run=="." || run==".." || run.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new ArgumentException("Invalid run");
            return "AutoDoc/Temp/2026-10-29-front-rework/"+run;
        }
        private static void PrepareInputs(int seeds,uint firstSeed,int matchLimit)
        {
            if(seeds<1 || seeds>32)throw new ArgumentException("Invalid seed count");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            inputs.Clear();string[] roles={"republic-mayor","republic-consul"};
            foreach(string left in roles)foreach(string right in roles)for(int first=0;first<2;first++)for(int seed=0;seed<seeds;seed++)
            {
                var input=CrownFrontVerification.StandardInput(left:left,right:right,seed:unchecked(firstSeed+(uint)seed*747796405u),first:first);
                CrownSetupRules.NormalizeInput(input);inputs.Add(input);
            }
            if(matchLimit<0 || matchLimit>inputs.Count)throw new ArgumentException("Invalid fixture match limit");
            if(matchLimit>0)inputs.RemoveRange(matchLimit,inputs.Count-matchLimit);
        }
        private static string Hash(byte[] bytes)
        {using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        private static void CheckRuleInputs()
        {
            if(string.IsNullOrEmpty(status.RuleManifestHash))return;
            byte[] bytes=File.ReadAllBytes(directory+"/rule-inputs.json");
            if(Hash(bytes)!=status.RuleManifestHash)throw new InvalidOperationException("Frozen rule manifest changed");
            var manifest=JsonUtility.FromJson<RuleManifest>(System.Text.Encoding.UTF8.GetString(bytes));
            if(manifest?.Files==null || manifest.Files.Count==0)throw new InvalidOperationException("Empty rule manifest");
            foreach(var file in manifest.Files)
                if(string.IsNullOrEmpty(file.Path) || !File.Exists(file.Path) || Hash(File.ReadAllBytes(file.Path))!=file.Sha256)
                    throw new InvalidOperationException("Frozen rule input changed: "+file.Path);
            nextInputCheck=DateTime.UtcNow.AddSeconds(5);
        }
        private static void Bind()
        {
            priorLogStack=Application.GetStackTraceLogType(LogType.Log);Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            AssemblyReloadEvents.beforeAssemblyReload+=CancelForReload;EditorApplication.update+=Tick;Save();
        }
        public static string Start(string run="tuning01",int seeds=4,uint firstSeed=2026102901,int rounds=50,int matchLimit=0)
        {
            if(running!=null || status?.State=="running")return JsonUtility.ToJson(status);
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            if(seeds<1 || seeds>32)throw new ArgumentException("Invalid seed count");
            directory=RunDirectory(run);
            // Repeated tool delivery never overwrites a completed or partial experiment.
            if(File.Exists(directory+"/status.json"))return File.ReadAllText(directory+"/status.json");
            Directory.CreateDirectory(directory);
            string manifest=directory+"/rule-inputs.json";
            status=new Status{State="initializing",Directory=directory,SeedCount=seeds,FirstSeed=firstSeed,Rounds=rounds,MatchLimit=matchLimit,
                RuleManifestHash=File.Exists(manifest)?Hash(File.ReadAllBytes(manifest)):null};
            CheckRuleInputs();PrepareInputs(seeds,firstSeed,matchLimit);status.Total=inputs.Count;CheckRuleInputs();
            status.State="running";Bind();return JsonUtility.ToJson(status);
        }
        /// <summary>Only infrastructure interruptions may retry the same deterministic matrix cell.
        /// Completed outcomes are immutable; unfinished logs and the previous status are archived.</summary>
        public static string Resume(string run)
        {
            if(running!=null || status?.State=="running")return JsonUtility.ToJson(status);
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            string target=RunDirectory(run),saved=File.ReadAllText(target+"/status.json");
            var prior=JsonUtility.FromJson<Status>(saved);
            if(prior.State=="complete")return saved;
            if(prior.State!="cancelled-reload" && prior.State!="interrupted")throw new InvalidOperationException("Only infrastructure interruptions may resume");
            if(string.IsNullOrEmpty(prior.RuleManifestHash))throw new InvalidOperationException("Legacy run has no immutable rule manifest; cannot resume");
            directory=target;status=prior;CheckRuleInputs();PrepareInputs(status.SeedCount,status.FirstSeed,status.MatchLimit);
            if(status.Total!=inputs.Count || status.Completed<0 || status.Completed>inputs.Count || status.Results.Count!=status.Completed)
                throw new InvalidOperationException("Interrupted matrix metadata differs");
            for(int i=0;i<status.Completed;i++)
            {
                string prefix=directory+"/match-"+i.ToString("D3");
                var result=JsonUtility.FromJson<CrownRulesVerification.AiMatchResult>(File.ReadAllText(prefix+".json"));
                var input=JsonUtility.FromJson<CrownBattleStageStartupData>(File.ReadAllText(prefix+"-input.json"));
                if(result.StopReason!="finished" || !string.IsNullOrEmpty(result.Error) || JsonUtility.ToJson(input)!=JsonUtility.ToJson(inputs[i]) || status.Results[i]!=prefix)
                    throw new InvalidOperationException("Completed result or input differs: "+prefix);
            }
            string stem="match-"+status.Completed.ToString("D3");
            if(File.Exists(directory+"/"+stem+".json"))throw new InvalidOperationException("Never retry a recorded outcome");
            string archive=directory+"/interruption-"+(status.InterruptedAttempts.Count+1).ToString("D3");
            if(Directory.Exists(archive))throw new InvalidOperationException("Interruption archive already exists");
            Directory.CreateDirectory(archive);File.WriteAllText(archive+"/status.json",saved);
            string root=Path.GetFullPath(directory)+Path.DirectorySeparatorChar;
            foreach(string file in Directory.GetFiles(directory,stem+"*"))
            {
                string from=Path.GetFullPath(file),to=Path.GetFullPath(Path.Combine(archive,Path.GetFileName(file)));
                if(!from.StartsWith(root,StringComparison.OrdinalIgnoreCase) || !to.StartsWith(root,StringComparison.OrdinalIgnoreCase) || file.EndsWith(".meta",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Invalid interruption archive path");
                File.Move(from,to);
            }
            status.InterruptedAttempts.Add(archive);status.State="running";status.Error="";CheckRuleInputs();Bind();
            return JsonUtility.ToJson(status);
        }
        public static string Interrupt()
        {
            if(status?.State=="running")
            {status.State="interrupted";status.Error="Verification infrastructure interrupt; unfinished attempt retained.";Finish();}
            return ReadStatus();
        }
        public static string ReadStatus()=>status==null?"No active batch":JsonUtility.ToJson(status);
        private static void Tick()
        {
            if(status?.State!="running")return;
            try
            {
                if(DateTime.UtcNow>=nextInputCheck)CheckRuleInputs();
                if(running==null)
                {
                    if(status.Completed>=inputs.Count){status.State="complete";Finish();return;}
                    string output=directory+"/match-"+status.Completed.ToString("D3");
                    running=CrownRulesVerification.RunAiMatchSteps(inputs[status.Completed],output,json=>status.Results.Add(output),recordFronts:true,sampleRounds:status.Rounds).GetEnumerator();
                }
                // A bounded slice reduces Editor idle overhead while retaining tool responsiveness.
                // This changes scheduling only: the same iterator still advances one formal action at a time.
                var timer=System.Diagnostics.Stopwatch.StartNew();
                do
                {
                    if(!running.MoveNext()){running.Dispose();running=null;CheckRuleInputs();status.Completed++;Save();break;}
                    status.Actions++;if(status.Actions%20==0)Save();
                }while(timer.ElapsedMilliseconds<500);
            }
            catch(Exception error){status.State="failed";status.Error=error.ToString();Finish();}
        }
        private static void Save()=>File.WriteAllText(directory+"/status.json",JsonUtility.ToJson(status,true));
        private static void Finish()
        {
            running?.Dispose();running=null;Application.SetStackTraceLogType(LogType.Log,priorLogStack);EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=CancelForReload;Save();
        }
        private static void CancelForReload(){status.State="cancelled-reload";status.Error="Assembly reload interrupted the experiment; partial matches remain failures.";Finish();}
    }
}
#endif
