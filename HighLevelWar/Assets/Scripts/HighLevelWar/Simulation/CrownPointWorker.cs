using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using BbxCommon;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HighLevelWar
{
    internal static class CrownPointWorker
    {
        internal const int Schema=12;
        private static readonly UTF8Encoding Utf8=new(false);
        private sealed class Options
        {
            public int Seed=-1,Episodes=1,MaxRounds=120,MaxActions=10000,MaxSeconds=900;
            public int ZoneSize=7,ProtectedRounds=3,PolicyPort,PolicySide;
            public bool PolicyBoth,MirrorOpening,Worker;
            public string Output;
#if CROWN_EXPANSION
            public CrownFaction[] Matchup;
#endif
            public Options(string[] args,string root)
            {
                for(int i=1;i<args.Length;i++)
                {
                    string key=args[i];
                    if(!key.StartsWith("--",StringComparison.Ordinal))continue;
                    if(i+1>=args.Length)throw new ArgumentException("Missing value for "+key);
                    string value=args[++i];
                    if(key=="--output"){Output=Path.GetFullPath(value);continue;}
#if CROWN_EXPANSION
                    if(key=="--matchup")
                    {
                        var names=value.Split(',');
                        if(names.Length!=2 || names[0]==names[1] || names.Any(name=>!Enum.IsDefined(typeof(CrownFaction),name)))
                            throw new ArgumentException("Expected two distinct faction names for --matchup");
                        Matchup=names.Select(name=>Enum.Parse<CrownFaction>(name)).ToArray();
                        continue;
                    }
#endif
                    if(!int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out int n) || n<0)
                        throw new ArgumentException("Expected a nonnegative integer for "+key);
                    switch(key)
                    {
                        case "--seed":Seed=n;break;
                        case "--episodes":Episodes=n;break;
                        case "--mirror-opening":
                            if(n>1)throw new ArgumentOutOfRangeException(nameof(MirrorOpening));
                            MirrorOpening=n==1;
                            break;
                        case "--protected-rounds":ProtectedRounds=n;break;
                        case "--policy-port":
                            if(n<1 || n>65535)throw new ArgumentOutOfRangeException(nameof(PolicyPort));
                            PolicyPort=n;
                            break;
                        case "--policy-side":
                            if(n>1)throw new ArgumentOutOfRangeException(nameof(PolicySide));
                            PolicySide=n;
                            break;
                        case "--policy-both":
                            if(n>1)throw new ArgumentOutOfRangeException(nameof(PolicyBoth));
                            PolicyBoth=n==1;
                            break;
                        case "--policy-worker":
                            if(n!=1)throw new ArgumentOutOfRangeException(nameof(Worker));
                            Worker=true;
                            break;
                        case "--zone-size":
                            if(n!=3 && n!=5 && n!=7)throw new ArgumentOutOfRangeException(nameof(ZoneSize),"--zone-size must be 3, 5 or 7");
                            ZoneSize=n;
                            break;
                        case "--max-rounds":MaxRounds=n;break;
                        case "--max-actions":MaxActions=n;break;
                        case "--max-seconds":MaxSeconds=n;break;
                        default:throw new ArgumentException("Unknown argument "+key);
                    }
                }
                if(PolicyBoth && PolicyPort==0)throw new ArgumentException("--policy-both requires --policy-port");
                if(Worker && !PolicyBoth)throw new ArgumentException("--policy-worker requires both policies");
                if(Episodes<1 || MaxRounds<1 || MaxActions<1 || MaxSeconds<1 || (long)Seed+Episodes-1>int.MaxValue)
                    throw new ArgumentOutOfRangeException(nameof(args),"Invalid episode range or cutoff");
                if(Seed<0)Seed=System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue-Episodes+1);
                Output??=Path.Combine(root,"Episodes",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff",CultureInfo.InvariantCulture));
            }
        }
        // Only the standalone simulation worker uses this synchronous, loopback-only transport.
        private sealed class PolicyClient : IDisposable,IMessageListener<int>
        {
            // Wire row families. Named skill cooldowns can be invalidated individually.
            private const int Root=1,Attacks=2,Layout=4,Footprint=8;
            private sealed class Edit
            {
                public int id,mask;
                public List<string> skills;
            }
            private readonly Dictionary<int,Edit> entries=new();
            private readonly HashSet<int> dirty=new();
            private readonly Dictionary<int,JObject> snapshot=new();
            private int sentRevision;
            private CrownBattleState observed;
            internal readonly Dictionary<int,Dictionary<CrownCell,CrownCell>> Paths=new();
            private readonly TcpClient client;
            private readonly NetworkStream stream;
            internal string ModelSha256 {get;private set;}
            internal string OpponentSha256 {get;private set;}
            internal PolicyClient(int port,bool both,bool worker)
            {
                client=new TcpClient { NoDelay=true, SendTimeout=60000, ReceiveTimeout=60000 };
                try
                {
                    client.Connect(IPAddress.Loopback,port);
                    stream=client.GetStream();
                    var hello=new{type="hello",protocol=worker?3:both?2:1,schema=Schema,tokenEvents=1};
                    if(worker)Send(hello);
                    else SetModels(Exchange(hello,"ready"),both);
                }
                catch { client.Dispose();throw; }
            }
            public void Dispose()=>client.Dispose();
            private void SetModels(JObject message,bool both)
            {
                ModelSha256=Digest(message,"modelSha256");
                OpponentSha256=both?Digest(message,"opponentSha256"):null;
            }
            private static string Digest(JObject reply,string field)
            {
                string value=(string)reply[field];
                if(value?.Length!=64 || !value.All(Uri.IsHexDigit))throw new InvalidDataException("Invalid "+field);
                return value;
            }
            private byte[] ReadExactly(int count)
            {
                var data=new byte[count];
                for(int offset=0;offset<count;)
                {
                    int read=stream.Read(data,offset,count-offset);
                    if(read==0)throw new EndOfStreamException("Policy disconnected");
                    offset+=read;
                }
                return data;
            }
            private void Send(object message)
            {
                byte[] data=Utf8.GetBytes(JsonConvert.SerializeObject(message));
                byte[] length=BitConverter.GetBytes(IPAddress.HostToNetworkOrder(data.Length));
                stream.Write(length,0,length.Length);
                stream.Write(data,0,data.Length);
            }
            private JObject Receive()
            {
                int count=IPAddress.NetworkToHostOrder(BitConverter.ToInt32(ReadExactly(4),0));
                if(count<2 || count>1024*1024)throw new InvalidDataException("Invalid policy response size");
                return JObject.Parse(Utf8.GetString(ReadExactly(count)));
            }
            private JObject Exchange(object message,string response,string alternate=null)
            {
                Send(message);
                var reply=Receive();
                string type=(string)reply["type"];
                if(type!=response && (alternate==null || type!=alternate))throw new InvalidDataException("Unexpected policy reply: "+type);
                return reply;
            }
            internal bool NextEpisode(Options options)
            {
                // Training and checkpoint publication can take arbitrarily long between jobs.
                client.ReceiveTimeout=0;
                JObject job;
                try{job=Receive();}
                finally{client.ReceiveTimeout=60000;}
                if((string)job["type"]=="stop")return false;
                if((string)job["type"]!="play" || job["seed"]?.Type!=JTokenType.Integer ||
                    job["side"]?.Type!=JTokenType.Integer || job["output"]?.Type!=JTokenType.String)
                    throw new InvalidDataException("Invalid simulation job");
                options.Seed=(int)job["seed"];options.PolicySide=(int)job["side"];
                if(options.Seed<0 || options.PolicySide<0 || options.PolicySide>1)
                    throw new InvalidDataException("Invalid simulation seed or side");
                options.Output=Path.GetFullPath((string)job["output"]);
                SetModels(job,true);
                return true;
            }
            internal void Published(int seed,int side)=>Send(new{type="published",seed,side});
            private static void CheckDecision(JObject reply,int seed,int revision)
            {
                if((int?)reply["seed"]!=seed || (int?)reply["revision"]!=revision)
                    throw new InvalidDataException("Stale policy command");
            }
            // The replay already serializes each live unit once. Retain its current
            // immutable row for direct lookup by a notified ID until the next snapshot.
            internal void StartSnapshot()=>snapshot.Clear();
            internal void Index(int id,JObject row)=>snapshot[id]=row;
            internal void Begin(int seed,int side,object initial,JObject observation,CrownBattleState state)
            {
                observed=state;
                state.ObserveUnitDetails=true;
                state.UnitChanges.MessageDispatcher.AddListener((int)EListenableVariableEvent.Dirty,this);
                sentRevision=(int)observation["revision"];
                var reply=Exchange(new{type="begin",seed,side,initial},"ok");
                if((int?)reply["seed"]!=seed)throw new InvalidDataException("Policy episode mismatch");
            }
            private void Mark(int id,int mask,string skill=null)
            {
                if(id<=0)return;
                if(!entries.TryGetValue(id,out var entry))entries.Add(id,entry=new Edit{id=id});
                dirty.Add(id);entry.mask|=mask;
                if(skill==null)return;
                entry.skills??=new List<string>();
                if(!entry.skills.Contains(skill))entry.skills.Add(skill);
            }
            void IMessageListener<int>.OnRespond(int key,MessageData message)
            {
                var change=observed.UnitChanges.Value;
                if((change.Kind&(CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Ownership|CrownUnitChangeKind.SkillSet))!=0)
                    Mark(change.UnitId,Layout);
                else if((change.Kind&CrownUnitChangeKind.AttackProfile)!=0)Mark(change.UnitId,Root|Attacks);
                else if((change.Kind&CrownUnitChangeKind.SkillCooldown)!=0)Mark(change.UnitId,0,change.SkillId);
                else if((change.Kind&CrownUnitChangeKind.Position)!=0)Mark(change.UnitId,Root|Footprint);
                else if((change.Kind&(CrownUnitChangeKind.Stats|CrownUnitChangeKind.Removed|CrownUnitChangeKind.Died))!=0)
                    Mark(change.UnitId,Root);
            }
            internal void EndEpisode()
            {
                if(observed!=null)
                {
                    observed.UnitChanges.MessageDispatcher.RemoveListener((int)EListenableVariableEvent.Dirty,this);
                    observed.ObserveUnitDetails=false;
                }
                observed=null;snapshot.Clear();entries.Clear();dirty.Clear();sentRevision=-1;
                foreach(var parents in Paths.Values){parents.Clear();parents.CollectToPool();}
                Paths.Clear();
            }
            private static CrownCell DecodeCell(JToken token)
            {
                int size=CrownPointScenario.Size;
                if(token?.Type!=JTokenType.Integer || (long)token<0 || (long)token>=size*size)
                    throw new InvalidDataException("Policy cell outside the board");
                int cell=(int)token;
                return new CrownCell(cell%size,cell/size);
            }
            internal void Commit(CrownAction action)
            {
                // The action and its committed combat events identify the actual
                // participants, including counters, splash targets and turn effects.
                Mark(action.Unit,Root);
                foreach(var e in observed.Events){Mark(e.Actor,Root);Mark(e.Target,Root);}
            }
            internal CrownAction Choose(int seed,CrownBattleState state,CrownPointActions legal,JObject committed,out int? source)
            {
                source=null;
                var present=dirty.Where(snapshot.ContainsKey);
                var delta=new{baseRevision=sentRevision,revision=state.Revision,player=state.CurrentPlayer,ownTurns=committed["ownTurns"],
                    changedUnits=present.Select(id=>snapshot[id]),tokenChanges=present.Select(id=>entries[id]),
                    removedUnits=dirty.Where(id=>!snapshot.ContainsKey(id))};
                var reply=Exchange(new{type="decide",seed,revision=state.Revision,observation=delta,
                    legal=new{legal.endTurn,legal.actors,legal.moves,skills=legal.PolicySkills()}},"command","skillSource");
                sentRevision=state.Revision;
                foreach(int id in dirty){entries[id].mask=0;entries[id].skills?.Clear();}
                dirty.Clear();
                CheckDecision(reply,seed,state.Revision);
                if((string)reply["type"]=="skillSource")
                {
                    int first=CrownPointActions.Cell(DecodeCell(reply["source"]));
                    var pending=legal.SelectSkillSource((int)reply["unit"],(string)reply["mode"],first);
                    if(pending==null)throw new InvalidDataException("Unlisted first skill point");
                    reply=Exchange(new{type="skillDestinations",seed,revision=state.Revision,pending.unit,mode=pending.id,
                        source=first,points=pending.destinations},"command");
                    CheckDecision(reply,seed,state.Revision);
                }
                var fields=(JObject)reply["action"];
                var release=(JObject)fields["release"];
                if(!Enum.TryParse((string)release["kind"],out CrownActionKind kind) ||
                    !(kind is CrownActionKind.EndTurn or CrownActionKind.Skill or CrownActionKind.Wait or
                      CrownActionKind.Attack or CrownActionKind.Heal or CrownActionKind.Scatter))
                    throw new InvalidDataException("Unsupported point policy command");
                int unit=(int)fields["unit"];
                var destination=kind==CrownActionKind.EndTurn?default:DecodeCell(fields["landing"]);
                if(kind==CrownActionKind.Skill)
                {
                    if(!state.Units.Exists(u=>u.Id==unit && u.Cell.Equals(destination)))
                        throw new InvalidDataException("Skill landing differs from the caster's square");
                    destination=DecodeCell(release["cell"]);
                    if(release["source"] is JToken first && first.Type!=JTokenType.Null)
                        source=CrownPointActions.Cell(DecodeCell(first));
                }
                return new CrownAction{Kind=kind,Player=state.CurrentPlayer,Revision=state.Revision,
                    Unit=unit,Target=kind==CrownActionKind.Skill?-1:(int)release["target"],Destination=destination,
                    AttackId=kind is CrownActionKind.Attack or CrownActionKind.Heal or CrownActionKind.Scatter?(string)release["mode"]:null,
                    SkillId=kind==CrownActionKind.Skill?(string)release["mode"]:null};
            }
        }
        internal static int Run()
        {
            try
            {
                string root=Directory.GetParent(Application.dataPath).FullName;
                var options=new Options(Environment.GetCommandLineArgs(),root);
                var build=JObject.Parse(File.ReadAllText(Path.Combine(root,"simulation-build.json"),Utf8));
                if(!Guid.TryParse(Application.buildGUID,out var playerId) ||
                    !Guid.TryParse((string)build["buildGuid"],out var manifestId) || playerId!=manifestId)
                    throw new InvalidDataException("simulation-build.json belongs to a different Player build");
#if CROWN_EXPANSION
                Directory.CreateDirectory(options.Output);
                for(int i=0;i<options.Episodes;i++)
                    CrownPointScenario.PlayExpansion(options.Seed+i,options.Output,options.MaxRounds,options.MaxActions,options.Matchup);
                return 0;
#else
                using var policy=options.PolicyPort>0?new PolicyClient(options.PolicyPort,options.PolicyBoth,options.Worker):null;
                if(options.Worker)
                {
                    while(policy.NextEpisode(options))
                    {
                        RunEpisode(options.Seed,options,build,policy);
                        policy.Published(options.Seed,options.PolicySide);
                    }
                }
                else
                {
                    Directory.CreateDirectory(options.Output);
                    for(int episode=0;episode<options.Episodes;episode++)
                        RunEpisode(options.Seed+episode,options,build,policy);
                }
                return 0;
#endif
            }
            catch(Exception error){UnityEngine.Debug.LogException(error);return 1;}
        }
        private static void RunEpisode(int seed,Options options,JObject build,PolicyClient policy)
        {
            string stem=Path.Combine(options.Output,"episode-"+seed.ToString(CultureInfo.InvariantCulture));
            string final=stem+".jsonl.gz",partial=stem+".partial",failed=stem+".failed.jsonl.gz";
            var timer=Stopwatch.StartNew();
            long rawBytes=0;int actions=0,turns=0,rounds=0;
            int? winner=null;
            string status="failed",reason=null;
            // An exclusive reservation and same-directory rename keep concurrent attempts and crashes distinct.
            using(var file=new FileStream(partial,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                if(File.Exists(final) || File.Exists(failed))
                {
                    file.Close();File.Delete(partial);
                    throw new IOException("Episode already exists: "+stem);
                }
                using var gzip=new GZipStream(file,System.IO.Compression.CompressionLevel.Optimal,true);
                using var writer=new StreamWriter(gzip,Utf8,65536);
                void Write(object entry)
                {
                    string json=JsonConvert.SerializeObject(entry,Formatting.None);
                    writer.Write(json);writer.Write('\n');
                    rawBytes+=Utf8.GetByteCount(json)+1;
                }
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    var header=JObject.FromObject(new{type="header",schema=Schema,trainingRewardVersion=3,seed,build,unity=Application.unityVersion,
                        rulesAssembly=typeof(CrownActionRules).Assembly.ManifestModule.ModuleVersionId,
                        frameworkAssembly=typeof(TaskApi).Assembly.ManifestModule.ModuleVersionId,
                        maxRounds=options.MaxRounds,maxActions=options.MaxActions,maxSeconds=options.MaxSeconds});
                    if(policy!=null)
                    {
                        var provenance=JObject.FromObject(new{side=options.PolicySide,modelSha256=policy.ModelSha256});
                        if(options.PolicyBoth)provenance["opponentSha256"]=policy.OpponentSha256;
                        header["policy"]=provenance;
                    }
                    if(options.MirrorOpening)header["mirroredOpening"]=true;
                    Write(header);
                    var scenario=new CrownPointScenario(seed,options.MirrorOpening);
                    scenario.SetUp(battle,options.ZoneSize,options.ProtectedRounds);
                    var s=battle.State;
                    var committed=Observation(s,policy);
                    var initial=new{type="initial",size=CrownPointScenario.Size,orientation=scenario.Vertical?"vertical":"horizontal",
                        lowSide=scenario.LowSide,first=s.FirstPlayer,combatSeed=s.InitialSeed,center=CrownPointActions.Cell(scenario.Center),
                        zoneSize=scenario.Zone.Width,protectedRounds=scenario.ProtectedRounds,
                        requiredOpponentTurns=CrownPointScenario.RequiredOpponentTurns,
                        terrain=s.ActiveMap.Terrain.Select(t=>new{cell=CrownPointActions.Cell(t.Cell),kind=t.Terrain.ToString()}),
                        armyBudgetRange=new{min=CrownPointScenario.MinimumArmy,max=CrownPointScenario.MaximumArmy,
                            maxDifference=CrownPointScenario.MaximumDifference},
                        armyComposition=new{minRangedPercent=CrownPointScenario.MinRangedPercent,
                            maxRangedPercent=CrownPointScenario.MaxRangedPercent,targetRangedPercents=scenario.TargetRangedPercents},
                        budget=scenario.Budget,armyValues=scenario.InitialValues,prices=scenario.Prices,catalog=CrownPointScenario.Roster.Select(UnitDefinition),
                        factions=s.Armies.Select(a=>a.Info.Faction.ToString()),roleIds=s.Armies.Select(a=>a.Info.RoleId),
                        tactics=CrownPointScenario.TacticsKey,frontParameters=CrownPointScenario.FrontKey,
                        killRewardCap=CrownPointScenario.KillRewardCap,rangeBonus=CrownPointScenario.RangeBonus,
                        unitScores=scenario.UnitScores,armyScores=scenario.InitialScores,
                        observation=committed};
                    Write(initial);
                    policy?.Begin(seed,options.PolicySide,initial,committed,s);
                    while(s.Winner<0)
                    {
                        if(turns/2>=options.MaxRounds){reason="round_limit";break;}
                        if(actions>=options.MaxActions){reason="action_limit";break;}
                        if(timer.Elapsed.TotalSeconds>=options.MaxSeconds){reason="time_limit";break;}
                        if(!s.Units.Any(u=>u.Hp>0)){reason="empty_battlefield";break;}
                        int before=s.Revision,actor=s.CurrentPlayer;
                        Array.Clear(scenario.StepRewards,0,scenario.StepRewards.Length);
                        rounds=s.Round;
                        bool modelTurn=policy!=null && (options.PolicyBoth || actor==options.PolicySide);
                        var legal=new CrownPointActions(s,modelTurn?policy.Paths:null);
                        int? source=null;
                        var action=modelTurn?policy.Choose(seed,s,legal,committed,out source):CrownAiPlanner.NextPointAction(s);
                        string error=legal.Execute(ref action,ref source);
                        if(error!=null || s.Revision!=before+1)
                            throw new InvalidOperationException("Rejected command at revision "+before+": "+error);
                        policy?.Commit(action);
                        actions++;
                        if(action.Kind==CrownActionKind.EndTurn)
                        {
                            turns++;
                            if(s.Winner<0)scenario.BeginTurn(s);
                        }
                        else scenario.Observe(s);
                        // Effects have committed synchronously. The isolated state has no animation tracks.
                        if(s.Phase==CrownPhase.Presenting)s.Phase=s.Winner>=0?CrownPhase.Finished:s.PhaseAfterPresentation;
                        committed=Observation(s,policy);
                        Write(new{type="step",before,player=actor,legal,rewards=scenario.StepRewards,action=Command(action,source),events=s.Events.Select(e=>new{
                            kind=e.Kind,e.Actor,e.Target,cell=CrownPointActions.Cell(e.Cell),e.SubjectId,e.AttackId,
                            e.ShieldLoss,e.HpLoss,e.HpAfter,e.ShieldAfter,e.TemporaryShieldLoss,e.TemporaryShieldAfter,
                            e.SpChange,e.SpAfter,e.StrikeIndex,e.StrikeCount,e.HasDamageRoll,e.DamageRoll,e.DamageMinimum,e.DamageMaximum}),
                            turnEndEventCount=action.Kind==CrownActionKind.EndTurn?(int?)scenario.TurnEndEventCount:null,
                            after=committed});
                    }
                    if(s.Winner>=0){winner=s.Winner;reason=s.VictoryReason;}
                    status=winner.HasValue?"completed":"truncated";
                    var survivingValues=new int[2];
                    foreach(var unit in s.Units)
                    {
                        if(unit.Hp<=0)continue;
                        int price=scenario.Prices[unit.UnitId];
                        survivingValues[unit.Owner]+=price;
                    }
                    var lostValues=new[]{scenario.InitialValues[0]-survivingValues[0],scenario.InitialValues[1]-survivingValues[1]};
                    int[] rewards=winner.HasValue?new[]{winner==0?1:-1,winner==1?1:-1}:null;
                    Write(new{type="end",status,reason,winner,actions,playerTurns=turns,completedRounds=turns/2,
                        roundsStarted=rounds,
                        ownTurns=s.Armies.Select(a=>a.Info.OwnTurn),survivingValues,lostValues,
                        survivors=s.Units.Where(u=>u.Hp>0).Select(u=>new{u.Id,u.UnitId,u.Owner,u.Hp,price=scenario.Prices[u.UnitId]}),
                        rewards,revision=s.Revision});
                }
                catch(Exception error)
                {
                    reason=error.ToString();
                    Write(new{type="end",status="failed",reason,winner=(int?)null,actions,playerTurns=turns,rewards=(double[])null});
                    status="failed";
                }
                finally{policy?.EndEpisode();battle.CollectToPool();}
            }
            string published=status=="failed"?failed:final;
            File.Move(partial,published);
            string summary=JsonConvert.SerializeObject(new{seed,status,reason,winner,actions,
                playerTurns=turns,rawBytes,bytes=new FileInfo(published).Length,seconds=timer.Elapsed.TotalSeconds,path=published});
            UnityEngine.Debug.unityLogger.logHandler.LogFormat(LogType.Log,null,"CrownPoint {0}",summary);
            if(status=="failed")throw new InvalidOperationException("Episode failed; see "+published+"\n"+reason);
        }
        private static object Command(CrownAction a,int? source)
        {
            var command=new{kind=a.Kind.ToString(),unit=a.Unit,target=a.Target,cell=CrownPointActions.Cell(a.Destination),
                attack=a.AttackId,skill=a.SkillId,path=a.Path?.Select(CrownPointActions.Cell)};
            if(!source.HasValue)return command;
            var row=JObject.FromObject(command);row["source"]=source.Value;return row;
        }
        private static object UnitDefinition(string id)
        {
            var d=DataApi.GetData<CrownUnitCsvData>(id);
            return new{id,d.Food,d.Gold,d.Hp,d.Shield,d.Armor,d.Move,d.SpMax,d.SpRecovery,d.Supply,
                d.FootprintWidth,d.FootprintHeight,tags=d.Tags.ToString(),movement=d.Movement.ToString(),
                attacks=d.AttackIds.Select(key=>{
                    var a=new CrownAttackProfile(d,key);
                    return new{id=key,a.Minimum,a.Maximum,a.Strikes,a.MinRange,a.MaxRange,a.ScatterCount,
                        tags=a.EffectiveTags.ToString(),damageType=a.DamageType.ToString(),a.Definition.ReloadTurns,
                        a.Definition.Scatter,a.Definition.SkillOnly,a.Definition.Indirect,
                        bonuses=a.BonusKinds.Where(t=>a.BonusForTag(t)!=0).Select(t=>new{tag=t.ToString(),value=a.BonusForTag(t)})};
                }),skills=d.SkillIds.Select(key=>{
                    var skill=DataApi.GetData<CrownSkillCsvData>(key);
                    var result=JObject.FromObject(new{id=key,type=skill.SkillType.ToString(),mode=skill.CastMode.ToString(),
                        skill.IsPassive,skill.AttackId,skill.SpCost,skill.Cooldown,skill.UsesAttackAction});
                    if(!skill.IsPassive)
                    {
                        var cells=skill.CastCellBlackboard;
                        result["cast"]=JObject.FromObject(new{targetType=cells.GetLong("TargetType",-1),
                            minRange=cells.GetLong("MinRange"),range=cells.GetLong("Range"),radius=cells.GetLong("AreaRadius"),
                            count=skill.TargetBlackboard.GetLong("Count"),relocation=CrownSkillRelocationRules.Range(skill),
                            ownerOnly=cells.GetLong("OwnerOnly")!=0,woundedOnly=cells.GetLong("WoundedOnly")!=0});
                    }
                    return result;
                })};
        }
        private static JObject Observation(CrownBattleState state,PolicyClient policy)
        {
            var observation=JObject.FromObject(new{
                revision=state.Revision,player=state.CurrentPlayer,round=state.Round,random=state.RandomState,
                ownTurns=state.Armies.Select(a=>a.Info.OwnTurn),occupants=state.PointScenario.Occupants(state),eligible=state.PointScenario.EligibleHolder,
                holdOwner=state.PointScenario.HoldOwner,heldOpponentTurns=state.PointScenario.HeldOpponentTurns,
                areas=state.DelayedAreas,resources=state.Armies.Select(a=>new{a.Economy.Food,a.Economy.Gold,a.Economy.Tribute})});
            var units=new JArray();
            policy?.StartSnapshot();
            foreach(var unit in state.Units)
            {
                if(unit.Hp<=0)continue;
                var row=JObject.FromObject(UnitObservation(state,unit));
                units.Add(row);policy?.Index(unit.Id,row);
            }
            observation["units"]=units;
            return observation;
        }
        private static object UnitObservation(CrownBattleState state,CrownUnitState u)
        {
            var d=CrownBoardRules.UnitData(u);
            return new{
                id=u.Id,type=u.UnitId,side=u.Owner,cell=CrownPointActions.Cell(u.Cell),hp=u.Hp,shield=u.Shield,sp=u.Sp,
                maxHp=d.Hp,maxShield=d.Shield,maxSp=d.SpMax,move=d.Move,remainingMove=CrownBoardRules.MovementRemaining(u),
                armor=CrownCombatRules.Armor(state,u),tags=d.Tags.ToString(),u.NextAttackTurn,
                attacks=d.AttackIds.Select(key=>{
                    var a=new CrownAttackProfile(d,key);
                    return new{id=key,a.Minimum,a.Maximum,a.Strikes,a.MinRange,a.MaxRange,damageType=a.DamageType.ToString()};
                }),
                attacksReceivedThisTurn=state.PointScenario.AttacksReceived(u.Id),acted=u.Acted,
                moved=u.Moved,u.Healed,u.MovementSpent,u.FacingLeft,u.TemporaryArmor,u.TemporaryMove,
                u.TemporaryShield,u.TemporaryShieldExpiresOnOwnTurn,u.GrantedShieldRemaining,u.GrantedShieldCapacity,
                u.FormationShieldRemaining,u.FormationShieldGrantedTurn,u.UsedFirstAttackModes,u.SpRecoveryBlockedOwnTurn,
                u.Skills,u.Buffs,u.Channel,u.Summon,u.AttributeSources,goal=CrownPointActions.Cell(u.Strategy.Destination)};
        }
    }
}
