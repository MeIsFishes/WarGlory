#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Read-only observer of ordinary planner calls and rule execution. No data flows back to the AI.</summary>
    internal sealed class CrownFrontMatchObservation : IDisposable
    {
        private readonly StreamWriter actions,scores,batches;
        private readonly Dictionary<int,string> prior=new();
        private readonly List<int> owners=new();
        private readonly long initialAllocated;
        public CrownFrontMatchObservation(string output,CrownBattleStageStartupData input,CrownBattleState state)
        {
            actions=new StreamWriter(output+"-actions.jsonl",false,System.Text.Encoding.UTF8);
            scores=new StreamWriter(new System.IO.Compression.GZipStream(File.Create(output+"-scores.jsonl.gz"),System.IO.Compression.CompressionLevel.Fastest),System.Text.Encoding.UTF8);
            batches=new StreamWriter(output+"-batches.jsonl",false,System.Text.Encoding.UTF8);
            initialAllocated=GC.GetAllocatedBytesForCurrentThread();
            File.WriteAllText(output+"-input.json",JsonUtility.ToJson(input,true));
            File.WriteAllText(output+"-map.json",JsonUtility.ToJson(state.ActiveMap,true));
            foreach(var b in state.Buildings)owners.Add(b.Owner);
        }
        internal Sample Before(CrownBattleState state,CrownAction action)
        {
            var unit=state.Units.Find(u=>u.Id==action.Unit && u.Owner==action.Player && u.Hp>0);
            var army=state.Armies[action.Player];
            var squad=unit==null?null:army.Ai.Squads.Find(q=>q.Members.Contains(unit.Id));
            var sample=new Sample{Round=state.Round,Player=action.Player,Revision=state.Revision,Action=action,
                UnitId=unit?.UnitId,Width=unit==null?1:CrownBoardRules.UnitData(unit).FootprintWidth,Height=unit==null?1:CrownBoardRules.UnitData(unit).FootprintHeight,Ground=unit!=null && (CrownBoardRules.UnitData(unit).Tags&ECrownUnitTag.Flying)==0,Before=unit?.Cell??default,OperationId=squad?.OperationId??0,Route=squad?.OperationRoute??0,
                Waypoint=unit?.Strategy.WaypointIndex??0,Kind=(int)action.Kind,Unit=action.Unit,Target=action.Target,Path=action.Path,AttackId=action.AttackId,Population=CrownEconomyRules.SupplyUsed(state,action.Player),
                Capacity=CrownEconomyRules.SupplyCapacity(state,action.Player),
                TargetCell=state.Units.Find(u=>u.Id==action.Target && u.Hp>0)?.Cell??default,
                Reserve=CrownFrontOperations.DefenseReserve(state,action.Player)};
            foreach(var record in army.Ai.AiPlan.Trace)if(record.Revision==state.Revision)scores.WriteLine(JsonUtility.ToJson(record));
            foreach(var batch in army.Ai.AiCampaign.Operations)
            {
                string json=JsonUtility.ToJson(batch);int key=action.Player*1000000+batch.Id;
                if(!prior.TryGetValue(key,out string previous) || previous!=json)
                {batches.WriteLine(JsonUtility.ToJson(new BatchSample{Round=state.Round,Revision=state.Revision,Player=action.Player,Batch=batch}));prior[key]=json;}
            }
            return sample;
        }
        internal void After(CrownBattleState state,Sample sample,string error)
        {
            sample.Error=error;var unit=state.Units.Find(u=>u.Id==sample.Action.Unit && u.Owner==sample.Player && u.Hp>0);
            sample.After=unit?.Cell??sample.Before;sample.AfterRound=state.Round;
            foreach(var ev in state.Events)sample.Events.Add(new EventSample{Kind=ev.Kind,Actor=ev.Actor,Target=ev.Target,HpLoss=ev.HpLoss,ShieldLoss=ev.ShieldLoss,Cell=ev.Cell,Player=ev.Player,SubjectId=ev.SubjectId});
            for(int i=0;i<state.Buildings.Count;i++)if(owners[i]!=state.Buildings[i].Owner)
            {sample.Ownership.Add(new OwnershipSample{Building=state.Buildings[i].Id,Before=owners[i],After=state.Buildings[i].Owner});owners[i]=state.Buildings[i].Owner;}
            sample.AllocatedBytes=GC.GetAllocatedBytesForCurrentThread()-initialAllocated;
            actions.WriteLine(JsonUtility.ToJson(sample));
        }
        public void Dispose(){actions.Dispose();scores.Dispose();batches.Dispose();}
        [Serializable] internal sealed class Sample
        {
            public int Round,AfterRound,Player,Revision,OperationId,Route,Waypoint,Kind,Unit,Target;
            public string AttackId;
            public List<CrownCell> Path;
            public string UnitId,Error;
            public CrownCell Before,After,TargetCell;
            public CrownAction Action;
            public long Population,Capacity,Reserve,AllocatedBytes;
            public int Width,Height;public bool Ground;
            public List<EventSample> Events=new();
            public List<OwnershipSample> Ownership=new();
        }
        [Serializable] internal sealed class EventSample {public string Kind,SubjectId;public int Actor,Target,HpLoss,ShieldLoss,Player;public CrownCell Cell;}
        [Serializable] internal sealed class OwnershipSample {public string Building;public int Before,After;}
        [Serializable] private sealed class BatchSample {public int Round,Revision,Player;public CrownFrontOperation Batch;}
    }
}
#endif
