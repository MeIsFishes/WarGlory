using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public sealed class CrownChannelState
    {
        public string DefinitionId,SkillId;
        public int TargetUnitId,ReadyOwnTurn;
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
                    var tower=state.Units.Find(u=>u.Id==channel.TargetUnitId);
                    if(unit.Hp<=0 || !unit.Cell.Equals(channel.OriginCell) || tower==null || tower.Hp<=0)
                        Cancel(state,unit,"interrupted");
                }
            }
            finally{casters.Clear();casters.CollectToPool();}
        }
        public static void Copy(CrownUnitState source,CrownUnitState target)
        {target.Channel=source.Channel?.Copy();target.Summon=source.Summon?.Copy();}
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
