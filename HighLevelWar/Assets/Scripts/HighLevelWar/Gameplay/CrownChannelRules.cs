using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownChannelKind { Construction, Prayer, LifeDrain }
    [Serializable] public sealed class CrownChannelState
    {
        public ECrownChannelKind Kind;
        public int CasterOwner,TargetOwner,PaidSp;
        public string AttackId;
        public string DefinitionId,SkillId;
        public int TargetUnitId,ReadyOwnTurn;
        public int RemainingTicks,LastTickOwnTurn,BreakDistance;
        public CrownCell OriginCell;
        public CrownChannelState Copy()=>(CrownChannelState)MemberwiseClone();
    }
    [Serializable] public sealed class CrownSummonState
    {
        public string DefinitionId,AttackId;
        public int SummonerId,ReadyOwnTurn,ExpiresOwnTurn,LastActedOwnTurn=-1,LifetimeBonus;
        public bool Completed;
        public List<string> InheritedUpgrades=new();
        public CrownSummonState Copy()
        {
            var copy=(CrownSummonState)MemberwiseClone();copy.InheritedUpgrades=new List<string>(InheritedUpgrades);return copy;
        }
    }
    public static class CrownChannelRules
    {
        public static int PrayerRange(CrownUnitState caster,string attackId)
            =>new CrownAttackProfile(CrownBoardRules.UnitData(caster),attackId).MaxRange;
        internal static bool BeginPrayer(CrownBattleState state,CrownUnitState caster,CrownUnitState target,CrownSkillCsvData skill)
        {
            if(state==null || caster==null || target==null || skill?.ChannelHealing!=true || caster.Channel!=null ||
                caster.Acted || caster.Hp<=0 || target.Hp<=0 || caster.Owner!=state.CurrentPlayer ||
                !state.Units.Contains(caster) || !state.Units.Contains(target) ||
                !CrownTeamRules.SameTeam(state,caster.Owner,target.Owner) ||
                CrownBoardRules.Distance(caster,caster.Cell,target)>PrayerRange(caster,skill.AttackId))return false;
            int cost=CrownSkillRules.Cost(caster,skill);
            if(caster.Sp<cost)return false;
            caster.Channel=new CrownChannelState{Kind=ECrownChannelKind.Prayer,SkillId=skill.Id,AttackId=skill.AttackId,
                TargetUnitId=target.Id,CasterOwner=caster.Owner,TargetOwner=target.Owner,PaidSp=cost,
                OriginCell=caster.Cell,ReadyOwnTurn=checked(state.Armies[caster.Owner].Info.OwnTurn+1)};
            caster.Acted=caster.Moved=true;
            Capture(state,caster);
            UnityEngine.Debug.Log("[CrownFlow] prayer-start caster="+caster.Id+" target="+target.Id+" paid="+cost+" ready="+caster.Channel.ReadyOwnTurn);
            return true;
        }
        private static bool PrayerValid(CrownBattleState state,CrownUnitState caster,CrownChannelState channel,CrownUnitState target)
            =>caster.Hp>0 && caster.Owner==channel.CasterOwner && caster.Cell.Equals(channel.OriginCell) &&
              target!=null && target.Hp>0 && CrownTeamRules.SameTeam(state,caster.Owner,target.Owner) &&
              CrownBoardRules.Distance(caster,caster.Cell,target)<=PrayerRange(caster,channel.AttackId);
        internal static void Capture(CrownBattleState state,CrownUnitState caster)
            =>CrownBattleLog.Add(state,new CrownBattleEvent{Kind="持续施法",Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                ChannelStateCaptured=true,ChannelAfter=caster.Channel?.Copy()});
        public static void CompletePrayers(CrownBattleState state)
        {
            Validate(state);
            var due=SimplePool<List<CrownUnitState>>.Alloc();due.Clear();
            try
            {
                int player=state.CurrentPlayer,turn=state.Armies[player].Info.OwnTurn;
                foreach(var unit in state.Units)
                    if(unit.Owner==player && unit.Channel?.Kind==ECrownChannelKind.Prayer && unit.Channel.ReadyOwnTurn<=turn)due.Add(unit);
                foreach(var caster in due)
                {
                    var channel=caster.Channel;
                    if(channel?.Kind!=ECrownChannelKind.Prayer)continue;
                    var target=state.Units.Find(u=>u.Id==channel.TargetUnitId);
                    if(!PrayerValid(state,caster,channel,target)){Cancel(state,caster,"interrupted");continue;}
                    string error=CrownHealingRules.Resolve(state,caster,target,channel.AttackId,true,true);
                    if(error!=null){Cancel(state,caster,"invalid-target");continue;}
                    caster.SpRecoveryBlockedOwnTurn=turn;caster.Channel=null;Capture(state,caster);
                    UnityEngine.Debug.Log("[CrownFlow] prayer-complete caster="+caster.Id+" target="+target.Id+" ownTurn="+turn+" hp="+target.Hp+" sp="+caster.Sp);
                }
            }
            finally{due.Clear();due.CollectToPool();}
        }
        public static bool HasPlacement(CrownBattleState state,CrownUnitState caster,string summonId)
        {
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                if(Math.Abs(x)+Math.Abs(y)==1 && PlacementProblem(state,caster,summonId,new CrownCell(caster.Cell.X+x,caster.Cell.Y+y))==null)return true;
            return false;
        }
        public static string PlacementProblem(CrownBattleState state,CrownUnitState caster,string summonId,CrownCell cell)
        {
            var definition=DataApi.GetData<CrownSummonCsvData>(summonId);
            var map=CrownBoardRules.Map(state);
            if(definition==null || caster.Channel!=null || caster.Summon!=null || caster.Acted || !map.InBounds(cell) ||
                caster.Cell.Distance(cell)!=1 || !CrownBoardRules.CellVisible(state,caster.Owner,cell) ||
                CrownBoardRules.UnitAt(state,cell)!=null || CrownBoardRules.BuildingAt(state,cell)!=null)
                return LocApi.GetLocText("CROWN_CHANNEL_INVALID_SITE");
            var terrain=map.BaseTerrain(cell);
            if(terrain is not (CrownTerrain.Plain or CrownTerrain.Road or CrownTerrain.Forest or CrownTerrain.Hill))
                return LocApi.GetLocText("CROWN_CHANNEL_INVALID_SITE");
            return null;
        }
        internal static bool Begin(CrownBattleState state,CrownUnitState caster,string summonId,CrownCell cell,CrownSkillCsvData skill)
        {
            if(PlacementProblem(state,caster,summonId,cell)!=null)return false;
            if(skill==null || string.IsNullOrWhiteSpace(skill.ChannelTask) || string.IsNullOrWhiteSpace(skill.ChannelAnimationGroup))
                throw new InvalidOperationException("A channeling skill requires its own animation Task");
            var definition=DataApi.GetData<CrownSummonCsvData>(summonId);
            int ready=checked(state.Armies[caster.Owner].Info.OwnTurn+definition.ConstructionTurns);
            var tower=CrownEconomyRules.AddUnit(state,definition.UnitId,caster.Owner,cell,true);
            tower.Summon=new CrownSummonState{DefinitionId=summonId,SummonerId=caster.Id,ReadyOwnTurn=ready,AttackId=definition.AttackId};
            caster.Channel=new CrownChannelState{DefinitionId=summonId,SkillId=skill.Id,TargetUnitId=tower.Id,OriginCell=caster.Cell,ReadyOwnTurn=ready};
            CrownSummonRules.Inherit(state,caster,tower);
            tower.Hp=CrownBoardRules.UnitData(tower).Hp;
            caster.Acted=caster.Moved=true;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="持续施法",Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                ChannelStateCaptured=true,ChannelAfter=caster.Channel.Copy()});
            CrownSummonRules.RecordSpawn(state,tower);
            UnityEngine.Debug.Log("[CrownFlow] channel-start caster="+caster.Id+" summon="+tower.Id+" ready="+ready+" cell="+cell);
            return true;
        }
        public static void Cancel(CrownBattleState state,CrownUnitState caster,string reason)
        {
            var channel=caster.Channel;if(channel==null)return;
            caster.Channel=null;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="持续施法",Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                ChannelStateCaptured=true});
            if(channel.Kind==ECrownChannelKind.LifeDrain)
            {
                CrownLifeDrainRules.End(state,caster,channel);
                return;
            }
            if(channel.Kind==ECrownChannelKind.Prayer)
            {
                if(caster.Hp>0)
                {
                    int before=caster.Sp;
                    caster.Sp=(int)Math.Min(CrownBoardRules.UnitData(caster).SpMax,(long)before+channel.PaidSp);
                    caster.SpRecoveryBlockedOwnTurn=state.Armies[caster.Owner].Info.OwnTurn;
                    CrownBattleLog.Add(state,new CrownBattleEvent{Kind="SP恢复",Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,
                        SpChange=caster.Sp-before,SpAfter=caster.Sp,SpFeedbackLocKey="CROWN_PRAYER_INTERRUPTED"});
                    state.LastMessage=LocApi.GetLocText("CROWN_PRAYER_INTERRUPTED",caster.Sp-before);
                }
                CrownResourceRules.Changed(state);
                UnityEngine.Debug.Log("[CrownFlow] prayer-cancel caster="+caster.Id+" reason="+reason+" alive="+(caster.Hp>0)+" sp="+caster.Sp);
                return;
            }
            var tower=state.Units.Find(u=>u.Id==channel.TargetUnitId && u.Summon?.Completed==false);
            if(tower!=null)CrownSummonRules.Remove(state,tower,reason);
            UnityEngine.Debug.Log("[CrownFlow] channel-cancel caster="+caster.Id+" reason="+reason);
        }
        public static void Validate(CrownBattleState state)
        {
            // Cancel can remove a scaffold. Do not enumerate the mutable unit list directly.
            var casters=SimplePool<List<CrownUnitState>>.Alloc();casters.Clear();
            try
            {
                foreach(var unit in state.Units)if(unit.Channel!=null)casters.Add(unit);
                foreach(var unit in casters)
                {
                    var channel=unit.Channel;
                    if(channel==null)continue;
                    var tower=state.Units.Find(u=>u.Id==channel.TargetUnitId);
                    if(channel.Kind==ECrownChannelKind.LifeDrain)
                    {
                        if(!CrownLifeDrainRules.Valid(state,unit,channel,tower))Cancel(state,unit,"interrupted");
                        continue;
                    }
                    if(channel.Kind==ECrownChannelKind.Prayer)
                    {
                        if(!PrayerValid(state,unit,channel,tower))Cancel(state,unit,"interrupted");
                        continue;
                    }
                    if(unit.Hp<=0 || !unit.Cell.Equals(channel.OriginCell) || tower==null || tower.Hp<=0)
                        Cancel(state,unit,"interrupted");
                }
            }
            finally{casters.Clear();casters.CollectToPool();}
        }
        public static void Copy(CrownUnitState source,CrownUnitState target)
        {target.Channel=source.Channel?.Copy();target.Summon=source.Summon?.Copy();target.SpRecoveryBlockedOwnTurn=source.SpRecoveryBlockedOwnTurn;target.UsedFirstAttackModes=source.UsedFirstAttackModes;}
    }

    [TaskComment("同步登记单体祷告；跨回合治疗和退款由单位Channel维护，不在Task等待或重复扣费")]
    public sealed class TaskOnceCrownPrayer : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            c.Resolved=CrownChannelRules.BeginPrayer(c.State,c.Unit,c.Target,c.Skill);
            return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect() { }
    }

    [TaskComment("同步登记或取消持续施法；跨回合状态由单位持有")]
    public sealed class TaskOnceCrownSummon : TaskOnceBase
    {
        public string SummonId;
        public bool Cancel;
        public enum EField{SummonId,Cancel}
        protected override void RegisterFields()
        {
            RegisterField(EField.SummonId,SummonId,(f,c)=>SummonId=ReadString(f,c));
            RegisterField(EField.Cancel,Cancel,(f,c)=>Cancel=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(Cancel){if(c.Unit.Channel==null)return EOnceState.Failed;CrownChannelRules.Cancel(c.State,c.Unit,"player");c.Resolved=true;}
            else c.Resolved=CrownChannelRules.Begin(c.State,c.Unit,SummonId,c.Cell,c.Skill);
            return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect(){SummonId=null;Cancel=false;}
    }
}
