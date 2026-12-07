using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Capture knowledge when each event occurs; never reconstruct history from the current board.</summary>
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
            public int Visible,ActorKnown;
            public string Actor,Target;
        }
        public static void Begin(CrownBattleState s,CrownAction action)
        {
            Abort(s);s.PendingLog=ObjectPool<Pending>.Alloc();
            s.PendingLog.Record=new CrownActionLog{Round=s.Round,Player=action.Player,Action=ActionName(action.Kind)};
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
            CrownBoardRules.UpdateVisibility(s);
            var pending=s.PendingLog;
            var actor=s.Units.Find(u=>u.Id==e.Actor);var target=s.Units.Find(u=>u.Id==e.Target);
            var entry=new Entry{Event=e,Actor=Name(actor),Target=Name(target)};
            var settlement=e.Settlement==null?null:CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==e.Settlement.BuildingId);
            var firingSite=e.IsBuildingAttack?CrownBoardRules.Map(s).Buildings.Find(b=>b.Id==e.SubjectId):null;
            if(firingSite!=null)entry.Actor=firingSite.Name?.StartsWith("CROWN_",StringComparison.Ordinal)==true
                ?CrownLocalization.Token(firingSite.Name):firingSite.Name;
            bool clash=e.Kind=="攻击" || e.Kind=="反击" || e.Kind=="散射" || e.Kind=="遭遇阻挡";
            for(int p=0;p<s.Armies.Length;p++)
            {
                bool involved=clash && (actor!=null && CrownTeamRules.SameTeam(s,actor.Owner,p) || target!=null && CrownTeamRules.SameTeam(s,target.Owner,p));
                bool actorKnown=firingSite!=null ? CrownTeamRules.SameTeam(s,p,e.Player) || CrownBoardRules.CellVisible(s,p,firingSite.Anchor) :
                    actor!=null && CrownBoardRules.UnitVisible(s,p,actor);
                bool targetKnown=target!=null && CrownBoardRules.UnitVisible(s,p,target);
                bool placeVisible=CrownBoardRules.CellVisible(s,p,e.Cell) || settlement!=null && settlement.Members.Exists(c=>CrownBoardRules.CellVisible(s,p,c));
                bool visible=involved || (clash?actorKnown && targetKnown:e.Kind=="散射落空"?actor?.Owner==p || CrownBoardRules.CellVisible(s,p,e.Cell):
                    e.Kind=="开始研发" || e.Kind==CrownTechnologyRules.CompletedKind || e.Kind=="炼金术" || e.Kind=="掠夺"?e.Player==p:
                    e.Kind=="村庄庆典"?e.Player==p || CrownBoardRules.CellVisible(s,p,e.Cell):
                    e.Kind=="主城升级"?(!string.IsNullOrEmpty(e.SubjectId) && e.Player==p) || CrownBoardRules.CellVisible(s,p,e.Cell):e.Kind=="死亡" || e.Kind=="撤离" || e.Kind=="治疗"?targetKnown:actorKnown);
                if(e.Kind is CrownMythicRitualRules.StartedKind or CrownMythicRitualRules.InterruptedKind)visible=e.Player==p || placeVisible || actorKnown;
                if(e.Area!=null)visible=e.Player==p || placeVisible;
                if(e.Kind is "区域伤害" or "区域治疗" or "疆域伤害")visible=targetKnown || target?.Owner==p;
                if(e.Settlement!=null)
                    visible=e.Player==p || (e.Kind==CrownSettlementPresentation.CompletedKind || e.Kind=="建筑拆除") && placeVisible;
                if(e.IsSettlementDefenseAttack)
                    visible=involved || CrownTeamRules.SameTeam(s,p,e.Player) || placeVisible;
                // A lethal strike can remove the observer's last source of forest vision.
                if(e.Kind=="死亡")foreach(var prior in s.Events)
                    if(prior.Target==e.Target && (prior.Kind=="攻击" || prior.Kind=="反击" || prior.Kind=="散射" || prior.Kind=="区域伤害" || prior.Kind=="疆域伤害") && (prior.ObserverMask&(1<<p))!=0)visible=true;
                if(visible)entry.Visible|=1<<p;
                if(actorKnown || involved)entry.ActorKnown|=1<<p;
                if(targetKnown || involved || e.Kind=="死亡" && visible)e.TargetMask|=1<<p;
                if(placeVisible)e.CellMask|=1<<p;
            }
            e.KnowledgeCaptured=true;e.ObserverMask=entry.Visible;e.ActorMask=entry.ActorKnown;
            e.ActorFacingLeft=actor?.FacingLeft??false;e.TargetFacingLeft=target?.FacingLeft??false;
            entry.Event=e;pending?.Entries.Add(entry);
            if(present)Present(s,e);
            return e;
        }
        internal static void Present(CrownBattleState state,CrownBattleEvent entry)
        {
            state.Events.Add(entry);
            CrownPresentation.RecordKnowledge(state,entry);
        }
        internal static void PresentConstructionCompletions(CrownBattleState state)
        {
            foreach(var entry in state.PendingLog.Entries)
                if(entry.Event.Kind==CrownSettlementPresentation.CompletedKind)Present(state,entry.Event);
        }
        internal static void CompleteHealingImpactBatch(CrownBattleState state,int first,int pendingFirst,int firstSplash,int actor,int target,string attackId)
        {
            bool IsSplash(CrownBattleEvent e)=>(e.Kind is "区域伤害" or "治疗") && e.Actor==actor &&
                (e.HitPresentation&CrownHitPresentationOptions.Simultaneous)!=0;
            int hit=state.Events.FindIndex(firstSplash,IsSplash);
            if(hit<0)return;
            bool IsPrimaryHeal(CrownBattleEvent e)=>e.Kind=="治疗" && e.Actor==actor && e.Target==target && e.AttackId==attackId;
            int heal=state.Events.FindIndex(first,firstSplash-first,IsPrimaryHeal);
            if(heal<0)heal=state.Events.FindIndex(firstSplash,hit-firstSplash,e=>e.Kind=="SP恢复" && e.Actor==actor && e.Target==target);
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
        public static void Commit(CrownBattleState s,CrownAction action)
        {
            var pending=s.PendingLog;s.PendingLog=null;if(pending==null)return;
            var record=pending.Record;record.Revision=s.Revision;
            for(int p=0;p<s.Armies.Length;p++)
            {
                var lines=record.ForPlayer(p);
                for(int i=0;i<pending.Entries.Count;i++)
                {
                    var entry=pending.Entries[i];if((entry.Visible&(1<<p))==0)continue;
                    var e=entry.Event;string actor=(entry.ActorKnown&(1<<p))!=0?entry.Actor:CrownLocalization.Token("CROWN_TEXT_0121");
                    string cell="（"+e.Cell+"）";
                    if(e.IsSettlementDefenseAttack)
                    {
                        lines.Add(actor+cell+" · "+LocApi.GetLocText("CROWN_SETTLEMENT_DEFENSE_HIT",e.HpLoss,e.HpAfter));
                        continue;
                    }
                    switch(e.Kind)
                    {
                        case "开始建造":case "取消建造":case CrownSettlementPresentation.CompletedKind:case "建筑拆除":
                            lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+" · "+e.Settlement.BuildingName+
                                (string.IsNullOrEmpty(e.Settlement.StageName)?"":" / "+LocApi.GetLocText(e.Settlement.StageName))+cell+
                                (e.Kind=="建筑拆除"?" · "+CrownLocalization.Token(e.Settlement.ClearReason switch
                                {
                                    ECrownSettlementClearReason.Captured => "CROWN_CONSTRUCTION_ClearReason_Captured",
                                    ECrownSettlementClearReason.Destroyed => "CROWN_CONSTRUCTION_ClearReason_Destroyed",
                                    ECrownSettlementClearReason.Neutralized => "CROWN_CONSTRUCTION_ClearReason_Neutralized",
                                    ECrownSettlementClearReason.ProsperityLost => "CROWN_CONSTRUCTION_ClearReason_ProsperityLost",
                                    _ => throw new ArgumentOutOfRangeException(nameof(e.Settlement.ClearReason))
                                }):""));break;
                        case "开始研发":case CrownTechnologyRules.CompletedKind:
                            lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+" · "+CrownLocalization.Token(DataApi.GetData<CrownTechnologyCsvData>(e.SubjectId).DisplayNameKey)+cell);break;
                        case "区域创建":case "区域注入":case "区域爆炸":lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+cell);break;
                        case "掠夺":lines.Add(BbxCommon.LocApi.GetLocText("CROWN_TECH_GOBLIN_PLUNDER_LOG",e.GoldDelta));break;
                        case "炼金术":lines.Add(actor+CrownLocalization.Token("CROWN_TEXT_0122")+e.GoldDelta+CrownLocalization.Token("CROWN_TEXT_0123"));break;
                        case "主城升级":lines.Add(CrownLocalization.Token("CROWN_TEXT_0124")+e.HpAfter+CrownLocalization.Token("CROWN_TEXT_0125")+cell);break;
                        case "疆域伤害":
                            lines.Add(CrownLocalization.Token(e.SubjectId)+" · "+entry.Target+cell+" −"+e.HpLoss+" HP ("+e.HpAfter+")");break;
                        case "区域伤害":case "攻击":case "反击":case "散射":
                            lines.Add(CrownLocalization.Token(CrownLocalization.EventKey(e.Kind))+" "+e.StrikeIndex+"/"+e.StrikeCount+" · "+actor+" → "+entry.Target+cell+
                                CrownLocalization.Token("CROWN_TEMP_SHIELD_NAME")+" -"+e.TemporaryShieldLoss+" ("+e.TemporaryShieldAfter+") · "+CrownLocalization.Token("CROWN_TEXT_0126")+e.ShieldLoss+CrownLocalization.Token("CROWN_TEXT_0127")+e.HpLoss+CrownLocalization.Token("CROWN_TEXT_0128")+e.ShieldAfter+CrownLocalization.Token("CROWN_TEXT_0129")+e.HpAfter+CrownLocalization.Token("CROWN_TEXT_0130")+
                                (e.ShieldLoss>0 && e.ShieldAfter==0?CrownLocalization.Token("CROWN_TEXT_0131"):""));break;
                        case "散射落空":lines.Add(CrownLocalization.Token("CROWN_TEXT_0132")+e.StrikeIndex+"/"+e.StrikeCount+" · "+cell);break;
                        case "死亡":lines.Add(entry.Target+cell+CrownLocalization.Token("CROWN_TEXT_0133"));break;
                        case "撤离":lines.Add(entry.Target+cell+CrownLocalization.Token("CROWN_TEXT_0134"));break;
                        case "区域治疗":case "治疗":lines.Add(actor+" → "+entry.Target+cell+CrownLocalization.Token("CROWN_TEXT_0135")+(-e.HpLoss)+CrownLocalization.Token("CROWN_TEXT_0128")+e.HpAfter+CrownLocalization.Token("CROWN_TEXT_0130"));break;
                        case "临时护盾":lines.Add(entry.Target+" · "+CrownLocalization.Token("CROWN_TEMP_SHIELD_NAME")+" "+e.TemporaryShieldAfter);break;
                        case "临时护盾到期":lines.Add(entry.Target+" · "+CrownLocalization.Token("CROWN_TEMP_SHIELD_EXPIRED"));break;
                        case "SP恢复":lines.Add(actor+" → "+entry.Target+cell+" +"+e.SpChange+" SP");break;
                        case "移动":lines.Add(actor+CrownLocalization.Token("CROWN_TEXT_0136")+cell);break;
                        case "占领进度":lines.Add(actor+cell+CrownLocalization.Token("CROWN_TEXT_0137")+e.HpAfter+"/"+BbxCommon.DataApi.GetData<CrownRulesData>().CaptureThreshold);break;
                        case "占领完成":lines.Add(actor+cell+CrownLocalization.Token("CROWN_TEXT_0138"));break;
                        case "遭遇阻挡":lines.Add(actor+cell+CrownLocalization.Token("CROWN_TEXT_0139")+entry.Target+CrownLocalization.Token("CROWN_TEXT_0140"));break;
                        case "指挥能力":lines.Add(actor+CrownLocalization.Token("CROWN_TEXT_0142"));break;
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
