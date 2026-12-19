using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Record event participants and action results when each event occurs.</summary>
    public static class CrownBattleLog
    {
        public sealed class Pending : PooledObject
        {
            public CrownActionLog Record;
            public readonly List<Entry> Entries=new();
            protected override void OnCollect(){Record=null;Entries.Clear();}
        }
        public struct Entry
        {
            public CrownBattleEvent Event;
            public string Actor,Target;
        }
        // The worker suppresses informational messages. Check before formatting or boxing values.
        internal static bool FlowEnabled=>UnityEngine.Debug.unityLogger.IsLogTypeAllowed(UnityEngine.LogType.Log);

        public static void Begin(CrownBattleState s,CrownAction action)
        {
            Abort(s);
            if(s.PointScenario!=null)return;
            s.PendingLog=ObjectPool<Pending>.Alloc();
            string name=action.Kind==CrownActionKind.FactionAbility &&
                !string.IsNullOrEmpty(action.SkillId) && DataApi.GetData<CrownFactionSkillCsvData>(action.SkillId) is {} skill
                ?CrownLocalization.Token(skill.NameKey):ActionName(action.Kind);
            s.PendingLog.Record=new CrownActionLog{Round=s.Round,Player=action.Player,Action=name};
            s.PendingLog.Record.Observers=new List<CrownPlayerLog>();
            for(int p=0;p<s.Armies.Length;p++)s.PendingLog.Record.Observers.Add(new CrownPlayerLog());
        }
        public static void Abort(CrownBattleState s){s.PendingLog?.CollectToPool();s.PendingLog=null;}
        internal static void CompletePoseVolley(CrownBattleState state,int first,int pendingFirst,int actor,string attack,int count,float endTime)
        {
            CrownBattleEvent Update(CrownBattleEvent value)
            {
                if(value.Actor==actor && value.AttackId==attack && value.Pose.Enabled)
                {value.StrikeCount=count;value.ActionDuration=endTime;}
                return value;
            }
            for(int i=first;i<state.Events.Count;i++)state.Events[i]=Update(state.Events[i]);
            var entries=state.PendingLog?.Entries;
            if(entries==null)return;
            for(int i=pendingFirst;i<entries.Count;i++){var entry=entries[i];entry.Event=Update(entry.Event);entries[i]=entry;}
        }
        public static void Add(CrownBattleState s,CrownBattleEvent e,bool present=true)
            =>Record(s,e,present);

        internal static CrownBattleEvent Record(CrownBattleState s,CrownBattleEvent e,bool present)
        {
            // Simulation reads the ordered rule events directly, without localized observers or presentation.
            if(s.PointScenario!=null)
            {
                if(present)s.Events.Add(e);
                return e;
            }
            var pending=s.PendingLog;
            var actor=s.Units.Find(u=>u.Id==e.Actor);var target=s.Units.Find(u=>u.Id==e.Target);
            var entry=new Entry{Event=e,Actor=Name(actor),Target=Name(target)};
            var firingSite=e.IsBuildingAttack?CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==e.SubjectId):null;
            if(firingSite!=null)entry.Actor=firingSite.Name?.StartsWith("CROWN_",StringComparison.Ordinal)==true
                ?CrownLocalization.Token(firingSite.Name):firingSite.Name;
            e.PresentationCaptured=true;
            e.ActorFacingLeft=actor?.FacingLeft??false;e.TargetFacingLeft=target?.FacingLeft??false;
            entry.Event=e;pending?.Entries.Add(entry);
            if(present)Present(s,e);
            return e;
        }
        internal static void Present(CrownBattleState state,CrownBattleEvent entry)
        {
            state.Events.Add(entry);
            if(state.PointScenario==null)CrownPresentation.RecordFrame(state,entry);
        }
        internal static void PresentConstructionCompletions(CrownBattleState state)
        {
            if(state.PendingLog==null)return;
            foreach(var entry in state.PendingLog.Entries)
                if(entry.Event.Kind==CrownSettlementPresentation.CompletedKind)Present(state,entry.Event);
        }
        internal static void CompleteFatalFlight(CrownBattleState state,CrownAttackDeath death,CrownCell travel)
        {
            for(int i=state.Events.Count-1;i>=0;i--)
            {
                var hit=state.Events[i];
                if(hit.Actor!=death.ActorId || hit.Target!=death.TargetId || !CrownPresentation.IsFatalImpact(hit))continue;
                hit.FatalTravel=travel;
                state.Events[i]=hit;
                var entries=state.PendingLog?.Entries;
                if(entries==null)return;
                for(int j=entries.Count-1;j>=0;j--)
                {
                    var entry=entries[j];
                    if(entry.Event.Actor!=hit.Actor || entry.Event.Target!=hit.Target || !CrownPresentation.IsFatalImpact(entry.Event))continue;
                    entry.Event.FatalTravel=travel;
                    entries[j]=entry;
                    break;
                }
                return;
            }
        }
        internal static void CompleteHealingImpactBatch(CrownBattleState state,int first,int pendingFirst,int firstSplash,int actor,int target,string attackId)
        {
            bool IsSplash(CrownBattleEvent e)=>(e.Kind is CrownEventKind.AreaDamage or CrownEventKind.Heal) && e.Actor==actor &&
                (e.HitPresentation&CrownHitPresentationOptions.Simultaneous)!=0;
            int hit=state.Events.FindIndex(firstSplash,IsSplash);
            if(hit<0)return;
            bool IsPrimaryHeal(CrownBattleEvent e)=>e.Kind==CrownEventKind.Heal && e.Actor==actor && e.Target==target && e.AttackId==attackId;
            int heal=state.Events.FindIndex(first,firstSplash-first,IsPrimaryHeal);
            if(heal<0)heal=state.Events.FindIndex(firstSplash,hit-firstSplash,e=>e.Kind==CrownEventKind.SpRestore && e.Actor==actor && e.Target==target);
            first=heal<0?hit:heal;
            var entries=state.PendingLog?.Entries;
            if(entries!=null)
            {
                var anchor=state.Events[first];
                pendingFirst=entries.FindIndex(pendingFirst,entry=>entry.Event.Equals(anchor));
            }
            CompleteAreaBurst(state,first,pendingFirst);
        }
        internal static void CompleteAreaBurst(CrownBattleState state,int first,int pendingFirst)
        {
            int end=state.Events.Count;
            // Unit overlays follow the area results on their own presentation clock.
            while(end>first+1 && state.Events[end-1].Kind==CrownPresentation.UnitOverlayEventKind)end--;
            var burst=state.Events[first];burst.AreaResultCount=end-first-1;state.Events[first]=burst;
            var entries=state.PendingLog?.Entries;
            if(entries==null || pendingFirst<0)return;
            var entry=entries[pendingFirst];entry.Event.AreaResultCount=burst.AreaResultCount;entries[pendingFirst]=entry;
        }
        internal static void MarkChainBlast(CrownBattleState state,int first,int pendingFirst,CrownCell center,int blocked)
        {
            var hit=state.Events[first];
            hit.ChainBlast=true;
            hit.ChainBlastCenter=center;
            hit.ChainBlastBlockedDirections=blocked;
            hit.HitPresentation|=CrownHitPresentationOptions.MuteSound|CrownHitPresentationOptions.ReplaceImpactEffect;
            state.Events[first]=hit;
            if(pendingFirst<0)return;
            var entry=state.PendingLog.Entries[pendingFirst];
            entry.Event=hit;
            state.PendingLog.Entries[pendingFirst]=entry;
        }
        internal static void CaptureFrozenHit(CrownBattleState state,int index,int expiry)
        {
            var hit=state.Events[index];
            var entries=state.PendingLog?.Entries;
            int logged=entries?.FindLastIndex(entry=>entry.Event.Equals(hit))??-1;
            hit.FrozenUntilOwnTurn=expiry;
            state.Events[index]=hit;
            if(logged<0)return;
            var record=entries[logged];record.Event=hit;entries[logged]=record;
        }
        internal static bool CanRead(CrownBattleEvent entry,int player)
        {
            bool privateOrder=entry.Kind is CrownEventKind.ResearchStarted or CrownTechnologyRules.CompletedKind or CrownEventKind.Alchemy or CrownEventKind.Plunder ||
                entry.Settlement!=null && entry.Kind is not (CrownSettlementPresentation.CompletedKind or CrownEventKind.Demolish);
            return !privateOrder || entry.Player==player;
        }
        public static void Commit(CrownBattleState s,CrownAction action)
        {
            var pending=s.PendingLog;s.PendingLog=null;if(pending==null)return;
            var record=pending.Record;record.Revision=s.Revision;
            for(int p=0;p<s.Armies.Length;p++)
            {
                var lines=record.ForPlayer(p);
                for(int i=0;i<pending.Entries.Count;i++)
                {
                    var entry=pending.Entries[i];var e=entry.Event;if(!CanRead(e,p))continue;
                    string actor=entry.Actor;
                    string cell="（"+e.Cell+"）";
                    if(e.IsSettlementDefenseAttack)
                    {
                        lines.Add(actor+cell+" · "+LocApi.GetLocText("CROWN_SETTLEMENT_DEFENSE_HIT",e.HpLoss,e.HpAfter));
                        continue;
                    }
                    switch(e.Kind)
                    {
                        case CrownEventKind.BuildStarted:case CrownEventKind.BuildCancelled:case CrownSettlementPresentation.CompletedKind:case CrownEventKind.Demolish:
                            lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+" · "+e.Settlement.BuildingName+
                                (string.IsNullOrEmpty(e.Settlement.StageName)?"":" / "+LocApi.GetLocText(e.Settlement.StageName))+cell+
                                (e.Kind==CrownEventKind.Demolish?" · "+CrownLocalization.Token(e.Settlement.ClearReason switch
                                {
                                    ECrownSettlementClearReason.Captured => "CROWN_CONSTRUCTION_ClearReason_Captured",
                                    ECrownSettlementClearReason.Destroyed => "CROWN_CONSTRUCTION_ClearReason_Destroyed",
                                    ECrownSettlementClearReason.Neutralized => "CROWN_CONSTRUCTION_ClearReason_Neutralized",
                                    ECrownSettlementClearReason.ProsperityLost => "CROWN_CONSTRUCTION_ClearReason_ProsperityLost",
                                    _ => throw new ArgumentOutOfRangeException(nameof(e.Settlement.ClearReason))
                                }):""));break;
                        case CrownEventKind.ResearchStarted:case CrownTechnologyRules.CompletedKind:
                            lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+" · "+CrownLocalization.Token(DataApi.GetData<CrownTechnologyCsvData>(e.SubjectId).DisplayNameKey)+cell);break;
                        case CrownEventKind.AreaCreated:case CrownEventKind.AreaInjected:case CrownEventKind.AreaBurst:lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+cell);break;
                        case CrownEventKind.Plunder:lines.Add(BbxCommon.LocApi.GetLocText("CROWN_TECH_GOBLIN_PLUNDER_LOG",e.GoldDelta));break;
                        case CrownEventKind.KillFood:lines.Add(BbxCommon.LocApi.GetLocText("CROWN_WOLF_FOOD_LOG",e.FoodDelta));break;
                        case CrownEventKind.Alchemy:lines.Add(actor+CrownLocalization.Token("CROWN_TEXT_0122")+e.GoldDelta+CrownLocalization.Token("CROWN_TEXT_0123"));break;
                        case CrownEventKind.CapitalUpgrade:lines.Add(CrownLocalization.Token("CROWN_TEXT_0124")+e.HpAfter+CrownLocalization.Token("CROWN_TEXT_0125")+cell);break;
                        case CrownEventKind.TerritoryDamage:
                            lines.Add(CrownLocalization.Token(e.SubjectId)+" · "+entry.Target+cell+" −"+e.HpLoss+" HP ("+e.HpAfter+")");break;
                        case CrownEventKind.AreaDamage:case CrownEventKind.Attack:case CrownEventKind.Counter:case CrownEventKind.Scatter:
                            lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+" "+e.StrikeIndex+"/"+e.StrikeCount+" · "+actor+" → "+entry.Target+cell+
                                CrownLocalization.Token("CROWN_TEMP_SHIELD_NAME")+" -"+e.TemporaryShieldLoss+" ("+e.TemporaryShieldAfter+") · "+CrownLocalization.Token("CROWN_TEXT_0126")+e.ShieldLoss+CrownLocalization.Token("CROWN_TEXT_0127")+e.HpLoss+CrownLocalization.Token("CROWN_TEXT_0128")+e.ShieldAfter+CrownLocalization.Token("CROWN_TEXT_0129")+e.HpAfter+CrownLocalization.Token("CROWN_TEXT_0130")+
                                (e.ShieldLoss>0 && e.ShieldAfter==0?CrownLocalization.Token("CROWN_TEXT_0131"):""));break;
                        case CrownEventKind.ScatterMiss:lines.Add(CrownLocalization.Token("CROWN_TEXT_0132")+e.StrikeIndex+"/"+e.StrikeCount+" · "+cell);break;
                        case CrownEventKind.Death:lines.Add(entry.Target+cell+CrownLocalization.Token("CROWN_TEXT_0133"));break;
                        case CrownEventKind.Depart:lines.Add(entry.Target+cell+CrownLocalization.Token("CROWN_TEXT_0134"));break;
                        case CrownEventKind.AreaHeal:case CrownEventKind.Heal:lines.Add(actor+" → "+entry.Target+cell+CrownLocalization.Token("CROWN_TEXT_0135")+(-e.HpLoss)+CrownLocalization.Token("CROWN_TEXT_0128")+e.HpAfter+CrownLocalization.Token("CROWN_TEXT_0130"));break;
                        case CrownEventKind.TemporaryShield:lines.Add(entry.Target+" · "+CrownLocalization.Token("CROWN_TEMP_SHIELD_NAME")+" "+e.TemporaryShieldAfter);break;
                        case CrownEventKind.ShieldExpired:lines.Add(entry.Target+" · "+CrownLocalization.Token("CROWN_TEMP_SHIELD_EXPIRED"));break;
                        case CrownEventKind.SpRestore:lines.Add(actor+" → "+entry.Target+cell+" +"+e.SpChange+" SP");break;
                        case CrownEventKind.Move:lines.Add(actor+CrownLocalization.Token("CROWN_TEXT_0136")+cell);break;
                        case CrownEventKind.CaptureProgress:lines.Add(actor+cell+CrownLocalization.Token("CROWN_TEXT_0137")+e.HpAfter+"/"+BbxCommon.DataApi.GetData<CrownRulesData>().CaptureThreshold);break;
                        case CrownEventKind.Captured:lines.Add(actor+cell+CrownLocalization.Token("CROWN_TEXT_0138"));break;
                        case CrownEventKind.Blocked:lines.Add(actor+cell+CrownLocalization.Token("CROWN_TEXT_0139")+entry.Target+CrownLocalization.Token("CROWN_TEXT_0140"));break;
                        case CrownEventKind.Command:lines.Add(actor+CrownLocalization.Token("CROWN_TEXT_0142"));break;
                    }
                }
                if(lines.Count==0 && (p==record.Player || action.Kind==CrownActionKind.EndTurn || action.Kind==CrownActionKind.Surrender))
                    lines.Add(record.Action);
            }
            if(record.Observers.Exists(o=>o.Lines.Count>0))(s.History??=new List<CrownActionLog>()).Add(record);
            pending.CollectToPool();
        }
        private static string Name(CrownUnitState unit)
        {
            if(unit==null)return CrownLocalization.Token("CROWN_TEXT_0121");
            string key=CrownBoardRules.UnitData(unit).ModelDisplayNameKey??DataApi.GetData<CrownUnitCsvData>(unit.UnitId).DisplayNameKey;
            return CrownLocalization.Token(key)+" #"+unit.Id;
        }
        public static string ActionName(CrownActionKind kind)
        {
            switch(kind)
            {
                case CrownActionKind.Attack:return CrownLocalization.Token("CROWN_TEXT_0112");case CrownActionKind.Scatter:return CrownLocalization.Token("CROWN_TEXT_0114");
                case CrownActionKind.AttackSettlementDefense:return CrownLocalization.Token("CROWN_SETTLEMENT_DEFENSE_ATTACK");
                case CrownActionKind.Wait:return CrownLocalization.Token("CROWN_TEXT_0143");case CrownActionKind.Heal:return CrownLocalization.Token("CROWN_TEXT_0061");
                case CrownActionKind.Capture:return CrownLocalization.Token("CROWN_TEXT_0144");case CrownActionKind.Command:return CrownLocalization.Token("CROWN_TEXT_0141");
                case CrownActionKind.Recruit:return CrownLocalization.Token("CROWN_TEXT_0145");case CrownActionKind.Upgrade:return CrownLocalization.Token("CROWN_TEXT_0146");
                case CrownActionKind.BeginRitual:return CrownLocalization.Token("CROWN_RITUAL_TITLE");
                case CrownActionKind.ReviveHero:return CrownLocalization.Token("CROWN_HERO_REVIVE_ACTION");
                case CrownActionKind.Research:return CrownLocalization.Token("CROWN_TEXT_0147");
                case CrownActionKind.Construction:return CrownLocalization.Token("CROWN_CONSTRUCTION_Order");
                case CrownActionKind.Deploy:return CrownLocalization.Token("CROWN_TEXT_0148");case CrownActionKind.CancelOrder:return CrownLocalization.Token("CROWN_TEXT_0149");
                case CrownActionKind.EndTurn:return CrownLocalization.Token("CROWN_TEXT_0150");case CrownActionKind.Surrender:return CrownLocalization.Token("CROWN_TEXT_0151");
                default:return CrownLocalization.Token("CROWN_TEXT_0152");
            }
        }
        public static void Validate(CrownBattleState s)
        {
            int previous=0;
            foreach(var record in s.History)
            {
                if(record==null || record.Player<0 || record.Player>=s.Armies.Length || record.Round<1 || record.Round>s.Round ||
                    record.Revision<=previous || record.Revision>s.Revision || string.IsNullOrEmpty(record.Action) || record.Action.Length>40 ||
                    record.Left==null || record.Right==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0153"));
                if(record.Observers==null)
                {
                    if(s.Armies.Length!=2)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0154"));
                    record.Observers=new List<CrownPlayerLog>{new CrownPlayerLog{Lines=record.Left},new CrownPlayerLog{Lines=record.Right}};
                    record.Left=new List<string>();record.Right=new List<string>();
                }
                if(record.Observers.Count!=s.Armies.Length)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0155"));
                foreach(var observer in record.Observers)
                {
                    if(observer?.Lines==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0156"));
                    foreach(var line in observer.Lines)ValidateLine(line);
                }
                previous=record.Revision;
            }
        }
        private static void ValidateLine(string line)
        {if(string.IsNullOrEmpty(line) || line.Length>1000)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0157"));}
    }
}
