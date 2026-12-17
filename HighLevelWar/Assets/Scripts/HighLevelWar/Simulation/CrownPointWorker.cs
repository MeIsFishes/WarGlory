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
using System.Runtime.InteropServices;
using BbxCommon;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Task = System.Threading.Tasks.Task;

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
            public int Lanes=1;
            public Options Fork()=>(Options)MemberwiseClone();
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
                        case "--policy-lanes":
                            if(n<1 || n>8)throw new ArgumentOutOfRangeException(nameof(Lanes));
                            Lanes=n;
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
                if(Lanes>1 && !Worker)throw new ArgumentException("--policy-lanes requires a worker");
                if(Worker && !PolicyBoth)throw new ArgumentException("--policy-worker requires both policies");
                if(Episodes<1 || MaxRounds<1 || MaxActions<1 || MaxSeconds<1 || (long)Seed+Episodes-1>int.MaxValue)
                    throw new ArgumentOutOfRangeException(nameof(args),"Invalid episode range or cutoff");
                if(Seed<0)Seed=System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue-Episodes+1);
                Output??=Path.Combine(root,"Episodes",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff",CultureInfo.InvariantCulture));
            }
        }
        // A lane owns its socket, feature deltas and battle. Only the worker thread
        // resumes it, and only between sending a decision and reading the reply.
        private sealed class PolicyClient : IDisposable,IMessageListener<int>,System.Runtime.CompilerServices.INotifyCompletion
        {
            // Wire row families. Named skill cooldowns can be invalidated individually.
            private const int Root=1,Attacks=2,Layout=4,Footprint=8;
            private sealed class Edit
            {
                public int id,mask;
                public List<string> skills;
                [JsonIgnore] internal int index=-1,cell=-1,turn,offset=-1,bytes,header;
                [JsonIgnore] internal bool pending;
                [JsonIgnore] internal JRaw json;
                [JsonIgnore] internal string[] attacks;
                [JsonIgnore] internal readonly float[] root=new float[25];
            }
            private readonly Dictionary<int,Edit> entries=new();
            private readonly List<int> dirty=new();
            private int sentRevision;
            private CrownBattleState observed;
            internal readonly CrownPointPaths Paths=new();
            private readonly TcpClient client;
            private readonly NetworkStream stream;
            internal string ModelSha256 {get;private set;}
            internal string OpponentSha256 {get;private set;}
            internal Socket Socket=>client.Client;
            private Action resume;
            private readonly bool multiplex;
            public PolicyClient GetAwaiter()=>this;
            public bool IsCompleted=>!multiplex;
            public void OnCompleted(Action continuation)=>resume=continuation;
            public void GetResult() {}
            internal void Resume()
            {
                var continuation=resume;
                resume=null;
                continuation();
            }
            internal PolicyClient(int port,bool both,bool worker,bool multiplex=false)
            {
                this.both=both;
                this.multiplex=multiplex;
                tokenWriter=new BinaryWriter(tokens);
                storeActions=frame.Store;
                featureWriter=new BinaryWriter(features);
                spareWriter=new BinaryWriter(spare);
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
            public void Dispose()
            {
                frame.Dispose();featureWriter.Dispose();spareWriter.Dispose();
                tokenWriter.Dispose();client.Dispose();
            }
            private void SetModels(JObject message,bool both)
            {
                packed=(int?)message["tokenRows"]==1;
                packedActions=(int?)message["actionRows"]==1;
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
                return Reply(response,alternate);
            }
            private JObject Reply(string response,string alternate=null)
            {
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
                shared=packed && frame.Open((string)job["sharedRows"]);
                modelRows=shared && (int?)job["featureWidth"]==FeatureWidth;
                shareActions=shared && packedActions && (bool?)job["sharedActions"]==true;
                return true;
            }
            internal void Published(int seed,int side)=>Send(new{type="published",seed,side});
            private static void CheckDecision(JObject reply,int seed,int revision)
            {
                if((int?)reply["seed"]!=seed || (int?)reply["revision"]!=revision)
                    throw new InvalidDataException("Stale policy command");
            }
            // A full replay line is still self contained. Store the serialized rows in
            // roster order, separate from the edits accumulated since the last decision.
            private readonly List<JRaw> rows=new();
            private bool rosterChanged;
            private readonly bool both;
            private Edit Entry(int id)
            {
                if(!entries.TryGetValue(id,out var edit))entries.Add(id,edit=new Edit{id=id});
                return edit;
            }
            internal int Count=>rows.Count;
            internal JRaw[] Snapshot(CrownBattleState state)
            {
                // A teacher may change strategy goals outside the combat event stream.
                bool full=observed==null || !both;
                if(full || rosterChanged)
                {
                    rows.Clear();
                    foreach(var edit in entries.Values)edit.index=-1;
                    foreach(var unit in state.Units)
                    {
                        if(unit.Hp<=0)continue;
                        var edit=Entry(unit.Id);
                        if(full || !edit.pending && edit.json==null)
                            edit.json=new JRaw(JsonConvert.SerializeObject(UnitObservation(state,unit)));
                        if(observed==null && packed)ResetLayout(edit,state,unit);
                        edit.index=rows.Count;
                        rows.Add(edit.json);
                    }
                    foreach(var edit in entries.Values)if(edit.index<0)edit.json=null;
                    if(shared)repack=true;
                    rosterChanged=false;
                }
                if(!full)
                {
                    // Resolving attributes can issue more detail notifications.
                    for(int i=0;i<dirty.Count;i++)
                    {
                        var edit=entries[dirty[i]];
                        if(edit.index<0)continue;
                        var unit=state.UnitById(edit.id);
                        string json=JsonConvert.SerializeObject(UnitObservation(state,unit));
                        if((string)rows[edit.index]?.Value==json)continue;
                        edit.json=new JRaw(json);
                        rows[edit.index]=edit.json;
                    }
                }
                // Rows are replaced, never edited. Retain only immutable references
                // for the background writer instead of rebuilding a full JSON string.
                return rows.ToArray();
            }
            // BinaryWriter uses little endian. The JSON envelope carries one byte array per
            // decision. Root blocks have 25 floats, attacks 6, cooldowns 1. See LiveEpisode.
            private readonly MemoryStream tokens=new(1024);
            private readonly BinaryWriter tokenWriter;
            private readonly float[] root=new float[25];
            private bool packed,packedActions;
            private readonly CrownPointActions.ActionRows actions=new();
            private static int Turn(CrownBattleState state,CrownUnitState unit)
                =>unit.Owner<0?0:state.Armies[unit.Owner].Info.OwnTurn;

            private sealed class SharedFrame : IDisposable
            {
                // The trainer owns one named section per worker. Only the simulator
                // writes. The command reply releases the entire frame for reuse.
                private const int Capacity=1024*1024;
                private IntPtr view;
                private int cursor;
                [System.Runtime.InteropServices.DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
                private static extern IntPtr OpenFileMappingW(uint access,bool inherit,string name);
                [System.Runtime.InteropServices.DllImport("kernel32.dll")]
                private static extern IntPtr MapViewOfFile(IntPtr file,uint access,uint high,uint low,UIntPtr length);
                [System.Runtime.InteropServices.DllImport("kernel32.dll")]
                private static extern bool UnmapViewOfFile(IntPtr address);
                [System.Runtime.InteropServices.DllImport("kernel32.dll")]
                private static extern bool CloseHandle(IntPtr file);

                internal bool Open(string name)
                {
                    if(Application.platform!=RuntimePlatform.WindowsPlayer || !Guid.TryParseExact(name,"N",out _))return false;
                    const uint Write=2;
                    var handle=OpenFileMappingW(Write,false,"CrownRows-"+name);
                    if(handle==IntPtr.Zero)return false;
                    try{view=MapViewOfFile(handle,Write,0,0,(UIntPtr)Capacity);}
                    finally{CloseHandle(handle);}
                    return view!=IntPtr.Zero;
                }
                public void Dispose()
                {
                    if(view!=IntPtr.Zero)UnmapViewOfFile(view);
                    view=IntPtr.Zero;
                }
                internal void Begin(int seed,int revision)
                {
                    Marshal.WriteInt32(view,seed);
                    Marshal.WriteInt32(view,4,revision);
                    cursor=8;
                }
                internal object Store(MemoryStream block)
                {
                    int size=checked((int)block.Length);
                    if(size>Capacity-cursor)return block.ToArray();
                    Marshal.Copy(block.GetBuffer(),0,IntPtr.Add(view,cursor),size);
                    cursor+=size;
                    return size;
                }
            }
            private readonly SharedFrame frame=new();
            private readonly Func<MemoryStream,object> storeActions;
            private bool shared,shareActions,repack,modelRows;
            // id, cell, 25 root floats, 6 floats per attack and one per skill.
            // Only roster/layout edits move blocks. Surviving blocks are copied as-is.
            private MemoryStream features=new(),spare=new();
            private BinaryWriter featureWriter,spareWriter;
            private readonly List<Edit> active=new();
            // Model format: [id,cell] int32 pairs, then contiguous little-endian
            // half rows grouped by unit (root, weapons, skills). See encoding.py.
            private const int FeatureWidth=40,RowBytes=FeatureWidth*sizeof(ushort);
            private static ushort Half(float value)=>Mathf.FloatToHalf(value);
            private static ushort Flag(bool value)=>value?(ushort)0x3c00:(ushort)0;

            private static void WriteSkillDefinition(Span<ushort> row,string id)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(id);
                row[3]=Flag(skill.IsPassive);row[4]=Half(skill.Cooldown/5f);row[5]=Half(skill.SpCost/10f);
                if(skill.IsPassive)return;
                var cells=skill.CastCellBlackboard;
                row[32]=Half((cells.GetLong("TargetType",-1)+1)/4f);
                row[33]=Half(cells.GetLong("MinRange")/8f);
                row[34]=Half(cells.GetLong("Range")/8f);
                row[35]=Half(cells.GetLong("AreaRadius")/10f);
                row[36]=Half(skill.TargetBlackboard.GetLong("Count")/8f);
                row[37]=Half(CrownSkillRelocationRules.Range(skill)/8f);
                row[38]=Flag(cells.GetLong("OwnerOnly")!=0);
                row[39]=Flag(cells.GetLong("WoundedOnly")!=0);
            }

            private void Repack()
            {
                active.Clear();
                foreach(var edit in entries.Values)if(edit.index>=0)active.Add(edit);
                active.Sort((x,y)=>x.id.CompareTo(y.id));
                spare.SetLength(0);
                if(modelRows)
                {
                    foreach(var edit in active)
                    {
                        edit.header=(int)spare.Position;
                        spareWriter.Write(edit.id);
                        spareWriter.Write(edit.cell);
                    }
                }
                foreach(var edit in active)
                {
                    int offset=(int)spare.Position;
                    if(edit.offset<0)
                    {
                        var unit=observed.UnitById(edit.id);
                        edit.bytes=modelRows?RowBytes*(1+edit.attacks.Length+unit.Skills.Count):
                            4*(27+6*edit.attacks.Length+unit.Skills.Count);
                        edit.offset=offset;
                        spare.SetLength(offset+edit.bytes);
                        WriteTokens(edit,unit,true);
                        spare.Position=offset+edit.bytes;
                    }
                    else
                    {
                        spare.Write(features.GetBuffer(),edit.offset,edit.bytes);
                        edit.offset=offset;
                    }
                }
                (features,spare)=(spare,features);
                (featureWriter,spareWriter)=(spareWriter,featureWriter);
                repack=false;
            }

            private void WriteTokens(Edit edit,CrownUnitState u,bool initialize=false)
            {
                // Slots can move when the roster shrinks. Resolve them again at each commit.
                int slot=u.Slot;
                ref readonly var h=ref u.Table.Health[slot];
                ref readonly var a=ref u.Table.Actions[slot];
                ref readonly var p=ref u.Table.Positions[slot];
                var stats=CrownBoardRules.UnitData(u);
                var writer=shared?(initialize?spareWriter:featureWriter):tokenWriter;
                Span<ushort> rows40=default;
                if(modelRows)
                {
                    var stream=(MemoryStream)writer.BaseStream;
                    rows40=MemoryMarshal.Cast<byte,ushort>(stream.GetBuffer().AsSpan(edit.offset,edit.bytes));
                    if(initialize)
                    {
                        // Reused storage must not leak any reserved or unused columns.
                        rows40.Clear();
                        ushort side=Half(u.Owner<0?0:u.Owner==0?1:-1);
                        for(int j=0;j<rows40.Length;j+=FeatureWidth)rows40[j]=side;
                    }
                }
                int turn=Turn(observed,u),cell=CrownPointActions.Cell(p.Cell);
                if(initialize || (edit.mask&(Root|Footprint))!=0 || turn!=edit.turn)
                {
                    // encoding.py::write_root, columns [4,29). Keep rules-derived values
                    // on the same accessors as the replay, including attribute modifiers.
                    root[0]=(float)h.Hp/Math.Max(1,stats.Hp);
                    root[1]=h.Hp/64f;root[2]=stats.Hp/64f;
                    root[3]=h.Shield/32f;root[4]=stats.Shield/32f;
                    root[5]=CrownCombatRules.Armor(observed,u)/16f;
                    root[6]=(float)h.Sp/Math.Max(1,stats.SpMax);
                    root[7]=stats.Move/8f;root[8]=CrownBoardRules.MovementRemaining(u)/8f;
                    root[9]=a.Acted?1:0;root[10]=a.Moved?1:0;root[11]=a.Healed?1:0;
                    root[12]=Math.Max(0,u.NextAttackTurn-turn)/5f;
                    root[13]=a.MovementSpent/8f;root[14]=a.TemporaryArmor/16f;
                    root[15]=a.TemporaryMove/8f;root[16]=h.TemporaryShield/32f;
                    root[17]=p.FacingLeft?1:0;root[18]=a.UsedFirstAttackModes/8f;
                    root[19]=u.Buffs.Count/8f;root[20]=u.FormationShieldRemaining/32f;
                    root[21]=u.GrantedShieldRemaining/32f;
                    root[22]=observed.PointScenario.AttacksReceived(h.Id)/8f;
                    root[23]=(stats.Tags&ECrownUnitTag.Flying)!=0?1:0;
                    root[24]=(stats.Tags&ECrownUnitTag.Cavalry)!=0?1:0;
                    if(modelRows)
                    {
                        if(edit.cell!=cell)
                        {
                            edit.cell=cell;
                            writer.BaseStream.Position=edit.header+4;
                            writer.Write(cell);
                        }
                        for(int j=0;j<root.Length;j++)rows40[4+j]=Half(root[j]);
                    }
                    else if(shared || cell!=edit.cell || !root.AsSpan().SequenceEqual(edit.root))
                    {
                        if(shared)writer.BaseStream.Position=edit.offset;
                        writer.Write(h.Id);
                        if(!shared)writer.Write(0);
                        writer.Write(cell);
                        foreach(float value in root)writer.Write(value);
                        if(!shared){root.CopyTo(edit.root,0);edit.cell=cell;}
                    }
                }
                if(initialize || (edit.mask&Attacks)!=0)
                {
                    if(shared && !modelRows)writer.BaseStream.Position=edit.offset+27*4;
                    for(int i=0;i<edit.attacks.Length;i++)
                    {
                        var attack=new CrownAttackProfile(stats,edit.attacks[i]);
                        if(modelRows)
                        {
                            var row=rows40.Slice((i+1)*FeatureWidth,FeatureWidth);
                            row[3]=Half(attack.Minimum/32f);row[4]=Half(attack.Maximum/32f);
                            row[5]=Half(attack.Strikes/4f);row[6]=Half(attack.MinRange/8f);
                            row[7]=Half(attack.MaxRange/8f);
                            row[29]=Flag(attack.DamageType==CrownDamageType.Magical);
                            if(initialize)
                            {
                                var definition=attack.Definition;
                                row[8]=Half(definition.ReloadTurns/5f);
                                row[9]=Flag(definition.Scatter);row[10]=Flag(definition.Indirect);
                                row[11]=Flag(definition.SkillOnly);
                            }
                            continue;
                        }
                        if(!shared){writer.Write(h.Id);writer.Write(i+1);}
                        writer.Write(attack.Minimum/32f);writer.Write(attack.Maximum/32f);
                        writer.Write(attack.Strikes/4f);writer.Write(attack.MinRange/8f);
                        writer.Write(attack.MaxRange/8f);
                        writer.Write(attack.DamageType==CrownDamageType.Magical?1f:0f);
                    }
                }
                if(initialize || turn!=edit.turn || edit.skills?.Count>0)
                {
                    for(int i=0;i<u.Skills.Count;i++)
                    {
                        var skill=u.Skills[i];
                        if(!initialize && edit.skills?.Contains(skill.Id)!=true &&
                            (turn==edit.turn || skill.ReadyOwnTurn<=edit.turn))continue;
                        float remaining=Math.Max(0,skill.ReadyOwnTurn-turn)/5f;
                        if(modelRows)
                        {
                            var row=rows40.Slice((1+edit.attacks.Length+i)*FeatureWidth,FeatureWidth);
                            if(initialize)WriteSkillDefinition(row,skill.Id);
                            row[6]=Half(remaining);
                            continue;
                        }
                        if(shared)writer.BaseStream.Position=edit.offset+4*(27+6*edit.attacks.Length+i);
                        else{writer.Write(h.Id);writer.Write(-(1+edit.attacks.Length+i));}
                        writer.Write(remaining);
                    }
                }
                edit.turn=turn;
            }
            private void ResetLayout(Edit edit,CrownBattleState state,CrownUnitState unit)
            {
                edit.turn=Turn(state,unit);
                edit.cell=-1;
                if(shared){edit.offset=-1;repack=true;}
                edit.attacks=(string[])CrownBoardRules.UnitData(unit).AttackIds.Clone();
            }
            private object Pack()
            {
                tokens.SetLength(0);
                for(int i=0;i<dirty.Count;i++)
                {
                    int id=dirty[i];
                    var edit=entries[id];
                    if(edit.json==null)continue;
                    var unit=observed.UnitById(id);
                    if(edit.attacks==null || ((edit.mask&Attacks)!=0 &&
                        !edit.attacks.SequenceEqual(CrownBoardRules.UnitData(unit).AttackIds)))
                        edit.mask|=Layout;
                    if((edit.mask&Layout)!=0)ResetLayout(edit,observed,unit);
                    else WriteTokens(edit,unit);
                }
                if(!shared)return tokens.ToArray();
                if(repack)Repack();
                return frame.Store(features);
            }
            internal void Begin(int seed,int side,object initial,CrownBattleState state)
            {
                observed=state;
                state.ObserveUnitDetails=true;
                state.UnitChanges.MessageDispatcher.AddListener((int)EListenableVariableEvent.Dirty,this);
                sentRevision=state.Revision;
                var reply=Exchange(new{type="begin",seed,side,initial,featureWidth=modelRows?FeatureWidth:0},"ok");
                if((int?)reply["seed"]!=seed)throw new InvalidDataException("Policy episode mismatch");
            }
            private void Mark(int id,int mask,string skill=null)
            {
                if(id<=0)return;
                var entry=Entry(id);
                if(!entry.pending){dirty.Add(id);entry.pending=true;}
                entry.mask|=mask;
                if(skill==null)return;
                entry.skills??=new List<string>();
                if(!entry.skills.Contains(skill))entry.skills.Add(skill);
            }
            void IMessageListener<int>.OnRespond(int key,MessageData message)
            {
                var change=observed.UnitChanges.Value;
                if((change.Kind&(CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Removed|CrownUnitChangeKind.Died))!=0)
                    rosterChanged=true;
                if((change.Kind&(CrownUnitChangeKind.Spawned|CrownUnitChangeKind.Ownership|CrownUnitChangeKind.SkillSet))!=0)
                    Mark(change.UnitId,Layout);
                if((change.Kind&CrownUnitChangeKind.AttackProfile)!=0)Mark(change.UnitId,Root|Attacks);
                if((change.Kind&CrownUnitChangeKind.SkillCooldown)!=0)
                    Mark(change.UnitId,change.SkillId==null?Layout:0,change.SkillId);
                if((change.Kind&CrownUnitChangeKind.Position)!=0)Mark(change.UnitId,Root|Footprint);
                if((change.Kind&(CrownUnitChangeKind.Stats|CrownUnitChangeKind.Removed|CrownUnitChangeKind.Died))!=0)
                    Mark(change.UnitId,Root);
            }
            internal void EndEpisode()
            {
                if(observed!=null)
                {
                    observed.UnitChanges.MessageDispatcher.RemoveListener((int)EListenableVariableEvent.Dirty,this);
                    observed.ObserveUnitDetails=false;
                }
                frame.Dispose();
                shared=shareActions=repack=modelRows=false;
                features.SetLength(0);spare.SetLength(0);active.Clear();
                observed=null;rows.Clear();rosterChanged=false;entries.Clear();dirty.Clear();sentRevision=-1;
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
            internal void Request(int seed,CrownBattleState state,CrownPointActions legal)
            {
                if(shared)frame.Begin(seed,state.Revision);
                object tokenRows=packed?Pack():null;
                var present=dirty.Select(id=>entries[id]).Where(e=>e.json!=null);
                var removedUnits=dirty.Where(id=>entries[id].json==null);
                object delta=packed
                    ? new{baseRevision=sentRevision,revision=state.Revision,player=state.CurrentPlayer,ownTurns=state.Armies.Select(a=>a.Info.OwnTurn),
                        changedUnits=present.Where(e=>(e.mask&Layout)!=0).Select(e=>e.json),removedUnits,tokenRows,sharedRows=shared,featureWidth=modelRows?FeatureWidth:0}
                    : new{baseRevision=sentRevision,revision=state.Revision,player=state.CurrentPlayer,ownTurns=state.Armies.Select(a=>a.Info.OwnTurn),
                        changedUnits=present.Select(e=>e.json),tokenChanges=present,removedUnits};
                Send(new{type="decide",seed,revision=state.Revision,observation=delta,
                    legal=packedActions?actions.Pack(legal,tokenWriter,shareActions?storeActions:null):
                        new{legal.endTurn,legal.actors,legal.moves,skills=legal.PolicySkills()}});
                sentRevision=state.Revision;
                foreach(int id in dirty){entries[id].pending=false;entries[id].mask=0;entries[id].skills?.Clear();}
                dirty.Clear();
            }
            internal CrownAction Decision(int seed,CrownBattleState state,CrownPointActions legal,out int? source)
            {
                source=null;
                var reply=Reply("command","skillSource");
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
                    if(state.UnitById(unit)?.Cell.Equals(destination)!=true)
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
        private static void RunLanes(Options options,JObject build)
        {
            var clients=new PolicyClient[options.Lanes];
            var jobs=new Options[clients.Length];
            var episodes=new Task[clients.Length];
            var ready=new List<Socket>(clients.Length);
            try
            {
                for(int i=0;i<clients.Length;i++)
                {
                    clients[i]=new PolicyClient(options.PolicyPort,true,true,true);
                    jobs[i]=options.Fork();
                }
                while(true)
                {
                    ready.Clear();
                    foreach(var c in clients)if(c!=null)ready.Add(c.Socket);
                    if(ready.Count==0)return;
                    Socket.Select(ready,null,null,60000000);
                    if(ready.Count==0 && episodes.Any(e=>e!=null))throw new TimeoutException("No policy reply");
                    for(int i=0;i<clients.Length;i++)
                    {
                        var policy=clients[i];
                        if(policy==null || !ready.Contains(policy.Socket))continue;
                        var job=jobs[i];
                        if(episodes[i]!=null)policy.Resume();
                        else if(policy.NextEpisode(job))episodes[i]=RunEpisode(job.Seed,job,build,policy);
                        else {policy.Dispose();clients[i]=null;continue;}
                        if(!episodes[i].IsCompleted)continue;
                        episodes[i].GetAwaiter().GetResult();
                        episodes[i]=null;
                        policy.Published(job.Seed,job.PolicySide);
                    }
                }
            }
            finally
            {
                // A sibling may have failed while another battle was suspended.
                // Close its socket before resuming to unwind the replay and pool.
                for(int i=0;i<clients.Length;i++)
                {
                    var policy=clients[i];
                    if(policy==null)continue;
                    if(episodes[i]!=null && !episodes[i].IsCompleted)
                    {
                        policy.Socket.Close();
                        policy.Resume();
                        _=episodes[i].Exception;
                    }
                    policy.Dispose();
                }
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
                int totalCollections=0,warmCollections=0;
                for(int i=0;i<options.Episodes;i++)
                {
                    int start=GC.CollectionCount(0);
                    CrownPointScenario.PlayExpansion(options.Seed+i,options.Output,options.MaxRounds,options.MaxActions,options.Matchup);
                    int delta=GC.CollectionCount(0)-start;
                    totalCollections+=delta;
                    if(i>0)warmCollections+=delta;
                }
                // Optional batch metrics stay outside the deterministic per-match protocol.
                if(Environment.GetEnvironmentVariable("CROWN_SIM_METRICS")=="1")
                    File.WriteAllText(Path.Combine(options.Output,$"gc-{options.Seed}.csv"),
                        $"episodes,collections,afterFirst\n{options.Episodes},{totalCollections},{warmCollections}\n");
                return 0;
#else
                if(options.Lanes>1){RunLanes(options,build);return 0;}
                using var policy=options.PolicyPort>0?new PolicyClient(options.PolicyPort,options.PolicyBoth,options.Worker):null;
                if(options.Worker)
                {
                    while(policy.NextEpisode(options))
                    {
                        RunEpisode(options.Seed,options,build,policy).GetAwaiter().GetResult();
                        policy.Published(options.Seed,options.PolicySide);
                    }
                }
                else
                {
                    Directory.CreateDirectory(options.Output);
                    for(int episode=0;episode<options.Episodes;episode++)
                        RunEpisode(options.Seed+episode,options,build,policy).GetAwaiter().GetResult();
                }
                return 0;
#endif
            }
            catch(Exception error){UnityEngine.Debug.LogException(error);return 1;}
        }
        private static async Task RunEpisode(int seed,Options options,JObject build,PolicyClient policy)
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
                // One outstanding block per episode. Only that block may touch
                // the writer until it has joined, including failure and shutdown.
                var steps=options.Worker?new List<object>(8):null;
                Task pending=null;
                void FlushSteps()
                {
                    pending?.GetAwaiter().GetResult();
                    pending=null;
                    if(steps==null)return;
                    foreach(var row in steps)Write(row);
                    steps.Clear();
                }
                void Record(object row)
                {
                    if(steps==null){Write(row);return;}
                    steps.Add(row);
                    if(steps.Count<8)return;
                    pending?.GetAwaiter().GetResult();
                    var block=steps.ToArray();
                    steps.Clear();
                    pending=Task.Run(()=>{foreach(var item in block)Write(item);});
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
                    policy?.Begin(seed,options.PolicySide,initial,s);
                    while(s.Winner<0)
                    {
                        if(turns/2>=options.MaxRounds){reason="round_limit";break;}
                        if(actions>=options.MaxActions){reason="action_limit";break;}
                        if(timer.Elapsed.TotalSeconds>=options.MaxSeconds){reason="time_limit";break;}
                        if(policy!=null?policy.Count==0:!s.Units.Any(u=>u.Hp>0)){reason="empty_battlefield";break;}
                        int before=s.Revision,actor=s.CurrentPlayer;
                        Array.Clear(scenario.StepRewards,0,scenario.StepRewards.Length);
                        rounds=s.Round;
                        bool modelTurn=policy!=null && (options.PolicyBoth || actor==options.PolicySide);
                        var legal=new CrownPointActions(s,modelTurn?policy.Paths:null);
                        int? source=null;
                        if(modelTurn)
                        {
                            policy.Request(seed,s,legal);
                            await policy;
                        }
                        var action=modelTurn?policy.Decision(seed,s,legal,out source):CrownAiPlanner.NextPointAction(s);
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
                        Record(new{type="step",before,player=actor,
                            legal=new{legal.endTurn,legal.actors,legal.moves,legal.skills,legal.routes},
                            rewards=(double[])scenario.StepRewards.Clone(),action=Command(action,source),events=s.Events.Select(e=>new{
                            kind=e.Kind,e.Actor,e.Target,cell=CrownPointActions.Cell(e.Cell),e.SubjectId,e.AttackId,
                            e.ShieldLoss,e.HpLoss,e.HpAfter,e.ShieldAfter,e.TemporaryShieldLoss,e.TemporaryShieldAfter,
                            e.SpChange,e.SpAfter,e.StrikeIndex,e.StrikeCount,e.HasDamageRoll,e.DamageRoll,e.DamageMinimum,e.DamageMaximum}).ToArray(),
                            turnEndEventCount=action.Kind==CrownActionKind.EndTurn?(int?)scenario.TurnEndEventCount:null,
                            after=committed});
                    }
                    FlushSteps();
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
                    FlushSteps();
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
                attack=a.AttackId,skill=a.SkillId,path=a.Path?.Select(CrownPointActions.Cell).ToArray()};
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
        private static object Observation(CrownBattleState state,PolicyClient policy)
        {
            // Freeze mutable lists on the simulation thread before handing off the row.
            return new{
                revision=state.Revision,player=state.CurrentPlayer,round=state.Round,random=state.RandomState,
                ownTurns=state.Armies.Select(a=>a.Info.OwnTurn).ToArray(),occupants=state.PointScenario.Occupants(state),eligible=state.PointScenario.EligibleHolder,
                holdOwner=state.PointScenario.HoldOwner,heldOpponentTurns=state.PointScenario.HeldOpponentTurns,
                areas=state.DelayedAreas.Count==0?(object)Array.Empty<object>():JArray.FromObject(state.DelayedAreas),
                resources=state.Armies.Select(a=>new{a.Economy.Food,a.Economy.Gold,a.Economy.Tribute}).ToArray(),
                units=policy!=null?(object)policy.Snapshot(state):
                    new JArray(state.Units.Where(u=>u.Hp>0).Select(u=>JObject.FromObject(UnitObservation(state,u))))};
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
