using System;
using System.Collections.Generic;
using System.Diagnostics;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Opt-in authoritative development evidence, never player-facing history.</summary>
    public static class CrownRuleDiagnostics
    {
        public static bool Enable(CrownBattleState state,bool enabled)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            state.RuleDiagnosticsEnabled=enabled;
            return true;
#else
            return false;
#endif
        }

        [Conditional("UNITY_EDITOR"),Conditional("DEVELOPMENT_BUILD")]
        internal static void Action(CrownBattleState state,CrownAction action,int revision,string point,string result)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!state.RuleDiagnosticsEnabled)return;
            UnityEngine.Debug.Log("[CrownRule] action="+action.Kind+" actionRevision="+revision+" requestedRevision="+action.Revision+
                " player="+action.Player+" point="+point+
                " result="+UnityEngine.JsonUtility.ToJson(new Result{value=result})+" state="+Capture(state));
            if(point!="after" || result!="accepted" || state.Revision<=revision)return;
            for(int i=0;i<state.Events.Count;i++)
            {
                var e=state.Events[i];
                UnityEngine.Debug.Log("[CrownRule] action="+action.Kind+" actionRevision="+revision+" committedRevision="+state.Revision+
                    " eventIndex="+i+" event="+UnityEngine.JsonUtility.ToJson(new Result{value=e.Kind})+
                    " player="+e.Player+" subject="+UnityEngine.JsonUtility.ToJson(new Result{value=e.SubjectId})+
                    " observerMask="+e.ObserverMask+" cellMask="+e.CellMask);
            }
#endif
        }

        [Conditional("UNITY_EDITOR"),Conditional("DEVELOPMENT_BUILD")]
        internal static void Settlement(CrownBattleState state,CrownBuildingState building,CrownSettlementEventSnapshot snapshot,string kind)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(state.RuleDiagnosticsEnabled)
                UnityEngine.Debug.Log("[CrownRule] settlement actionRevision="+(state.PendingLog==null?"none":state.Revision.ToString())+
                    " ruleRevision="+state.Revision+" direct="+(state.PendingLog==null)+" eventIndex="+(state.Events.Count-1)+
                    " event="+UnityEngine.JsonUtility.ToJson(new Result{value=kind})+" reason="+(kind=="建筑拆除"?snapshot.ClearReason.ToString():"none")+
                    " before="+snapshot.RuleBefore+" after="+Capture(state,building));
            snapshot.RuleBefore=null;
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Serializable] private sealed class Result {public string value;}
        [Serializable] private sealed class Building : PooledObject
        {
            public string id,order,constructionStageId,assignedBonusUnitId;
            public bool stagesMissing;
            public int owner,prosperity,used,reserved,submittedTurn,remaining,paidFood,paidGold;
            public List<CrownSettlementBuiltStage> stages=new();
            protected override void OnCollect(){id=order=constructionStageId=assignedBonusUnitId=null;stages.Clear();}
        }
        [Serializable] private sealed class Army : PooledObject
        {
            public int player,ownTurn,food,gold,incomeFood,incomeGold;
            public bool defeated;
            public bool sourcesMissing;
            public List<string> sourceIds=new();
            protected override void OnCollect(){sourceIds.Clear();}
        }
        [Serializable] private sealed class Frame : PooledObject
        {
            public string map,phase;
            public uint initialSeed;
            public bool buildingsMissing,armiesMissing;
            public int revision,round,currentPlayer;
            public List<Building> buildings=new();
            public List<Army> armies=new();
            protected override void OnCollect()
            {
                foreach(var b in buildings)b.CollectToPool();buildings.Clear();
                foreach(var a in armies)a.CollectToPool();armies.Clear();map=phase=null;
            }
        }

        // Serialize immediately, then release all borrowed references. This is not a second state store.
        internal static string Capture(CrownBattleState state,CrownBuildingState only=null)
        {
            if(!state.RuleDiagnosticsEnabled)return null;
            var frame=ObjectPool<Frame>.Alloc();
            try
            {
                frame.map=state.MapId;frame.initialSeed=state.InitialSeed;frame.revision=state.Revision;
                frame.round=state.Round;frame.currentPlayer=state.CurrentPlayer;frame.phase=state.Phase.ToString();
                frame.buildingsMissing=state.Buildings==null;frame.armiesMissing=state.Armies==null;
                if(state.Buildings!=null)foreach(var b in state.Buildings)
                {
                    if(b==null)continue;
                    if(only!=null && !ReferenceEquals(b,only))continue;
                    var row=ObjectPool<Building>.Alloc();frame.buildings.Add(row);
                    row.id=b.Id;row.owner=b.Owner;row.prosperity=b.Prosperity;row.order=b.Order.ToString();
                    row.assignedBonusUnitId=b.AssignedBonusUnitId;
                    row.used=b.UsedBuilds;row.reserved=CrownSettlementConstructionRules.ReservedBuilds(b);
                    row.constructionStageId=b.ConstructionStageId;row.submittedTurn=b.SubmittedTurn;row.remaining=b.Remaining;
                    row.paidFood=b.PaidFood;row.paidGold=b.PaidGold;row.stagesMissing=b.CompletedConstruction==null;
                    if(b.CompletedConstruction!=null)row.stages.AddRange(b.CompletedConstruction);
                }
                string prefix=only==null?null:CrownSettlementEffectRules.SourcePrefix(only.Id);
                for(int p=0;p<(state.Armies?.Length??0);p++)
                {
                    var a=state.Armies[p];if(a==null)continue;
                    var row=ObjectPool<Army>.Alloc();frame.armies.Add(row);
                    row.player=p;row.ownTurn=a.Info.OwnTurn;row.defeated=a.Info.Defeated;row.food=a.Economy.Food;row.gold=a.Economy.Gold;
                    row.incomeFood=a.Economy.IncomeFood;row.incomeGold=a.Economy.IncomeGold;
                    row.sourcesMissing=a.Progression.AttributeSources==null;
                    if(a.Progression.AttributeSources!=null)foreach(var source in a.Progression.AttributeSources)
                        if(source!=null && (prefix==null || source.Id?.StartsWith(prefix,StringComparison.Ordinal)==true))row.sourceIds.Add(source.Id);
                    row.sourceIds.Sort(StringComparer.Ordinal);
                }
                return UnityEngine.JsonUtility.ToJson(frame);
            }
            finally{frame.CollectToPool();}
        }
#endif
    }
}
