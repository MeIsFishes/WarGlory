using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    [Serializable] public struct CrownDelayedAreaStage
    {
        public int Injections,Radius;
        public bool Square;
        public string SpriteKey;
    }
    [Serializable] public sealed class CrownDelayedAreaSpec
    {
        public int Delay,Damage,Healing,DamageStep,HealingStep,MaxInjections;
        public string DropKey;
        public CrownDelayedAreaStage[] Stages;
        public CrownDelayedAreaSpec Copy()
        {var copy=(CrownDelayedAreaSpec)MemberwiseClone();copy.Stages=(CrownDelayedAreaStage[])Stages.Clone();return copy;}
        public CrownDelayedAreaStage Stage(int injections)
        {var result=Stages[0];foreach(var stage in Stages){if(stage.Injections>injections)break;result=stage;}return result;}
        public static CrownDelayedAreaSpec Parse(TaskBlackboardInjection inputs)
        {
            bool found=false;foreach(var entry in inputs.Entries)if(entry.Key=="AreaStages")found=true;
            if(!found)return null;
            var c=TaskApi.CreateContext<TaskContextCrownSkill>();
            try
            {
                c.ApplyBlackBoardInjection(inputs);
                int Number(string key)=>checked((int)c.GetBlackBoardLongValue(key));
                var spec=new CrownDelayedAreaSpec{Delay=Number("AreaDelay"),Damage=Number("AreaDamage"),Healing=Number("AreaHealing"),
                    DamageStep=Number("AreaDamageStep"),HealingStep=Number("AreaHealingStep"),MaxInjections=Number("AreaMaxInjections"),
                    DropKey=CrownTaskInputs.Text(c,"AreaDrop")};
                var stages=CrownTaskInputs.Text(c,"AreaStages").Split('|');spec.Stages=new CrownDelayedAreaStage[stages.Length];
                int previous=-1;
                for(int i=0;i<stages.Length;i++)
                {
                    var parts=stages[i].Split(':');
                    if(parts.Length!=4 || !int.TryParse(parts[0],out int level) || !int.TryParse(parts[2],out int radius) ||
                        level<=previous || level<0 || level>spec.MaxInjections || radius<0 || radius>64 ||
                        parts[1]!="Diamond" && parts[1]!="Square" || string.IsNullOrWhiteSpace(parts[3]))throw new ArgumentException("Invalid delayed area stage");
                    spec.Stages[i]=new CrownDelayedAreaStage{Injections=level,Radius=radius,Square=parts[1]=="Square",SpriteKey=parts[3]};previous=level;
                }
                if(spec.Delay<1 || spec.Damage<0 || spec.Healing<0 || spec.DamageStep<0 || spec.HealingStep<0 ||
                    spec.MaxInjections<0 || spec.MaxInjections>32 || spec.Stages[0].Injections!=0 || string.IsNullOrWhiteSpace(spec.DropKey))
                    throw new ArgumentException("Invalid delayed area specification");
                checked{_ = spec.Damage+spec.DamageStep*spec.MaxInjections;_ = spec.Healing+spec.HealingStep*spec.MaxInjections;}
                return spec;
            }
            finally{c.CollectToPool();}
        }
    }
    [Serializable] public sealed class CrownDelayedAreaState
    {
        public int Id,Owner,CreatorId,CreatedOwnTurn,ReadyOwnTurn,Injections;
        public string SkillId;
        public CrownCell Cell;
        public CrownDelayedAreaSpec Spec;
        public int Damage=>checked(Spec.Damage+Injections*Spec.DamageStep);
        public int Healing=>checked(Spec.Healing+Injections*Spec.HealingStep);
        public CrownDelayedAreaState Copy()
        {var copy=(CrownDelayedAreaState)MemberwiseClone();copy.Spec=Spec.Copy();return copy;}
    }
    [Serializable] public struct CrownDelayedAreaDrop
    {
        public CrownCell Cell;
        // -1 healing, 1 damage, 0 empty or unaffected. No unit identity is exposed to the view.
        public int Kind,KnownMask;
    }
    public static class CrownDelayedAreaRules
    {
        public static bool Eligible(CrownUnitState unit)=>unit!=null && unit.Hp>0 && unit.Owner>=0 && (CrownBoardRules.UnitData(unit).Tags&ECrownUnitTag.Building)==0;
        public static CrownDelayedAreaState At(CrownBattleState state,CrownCell cell)
            =>state.DelayedAreas.Find(x=>x.Cell.Equals(cell));
        public static void Cells(CrownMapDefinition map,CrownCell center,CrownDelayedAreaSpec spec,int injections,List<CrownCell> output)
        {
            output.Clear();var stage=spec.Stage(injections);int radius=stage.Radius;
            for(int y=Math.Max(0,center.Y-radius);y<=Math.Min(map.Height-1,center.Y+radius);y++)
                for(int x=Math.Max(0,center.X-radius);x<=Math.Min(map.Width-1,center.X+radius);x++)
                    if(stage.Square || Math.Abs(x-center.X)+Math.Abs(y-center.Y)<=radius)output.Add(new CrownCell(x,y));
        }
        public static string Problem(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,CrownCell cell)
        {
            if(skill?.DelayedArea==null || caster==null || state.Winner!=-2 || !CrownBoardRules.Map(state).InBounds(cell) ||
                !CrownBoardRules.CellVisible(state,caster.Owner,cell))return LocApi.GetLocText("CROWN_SKILL_INVALID_TARGET");
            var existing=At(state,cell);if(existing==null)return null;
            if(existing.Owner!=caster.Owner || existing.SkillId!=skill.Id)return LocApi.GetLocText("CROWN_AREA_FOREIGN");
            if(existing.CreatorId==caster.Id)return LocApi.GetLocText("CROWN_AREA_CREATOR");
            if(existing.ReadyOwnTurn<=state.Armies[existing.Owner].Info.OwnTurn)return LocApi.GetLocText("CROWN_AREA_DUE");
            return existing.Injections>=existing.Spec.MaxInjections?LocApi.GetLocText("CROWN_AREA_FULL"):null;
        }
        public static void Preview(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,CrownCell cell,List<CrownCell> output)
        {
            var existing=At(state,cell);var spec=existing?.Spec??skill.DelayedArea;
            Cells(CrownBoardRules.Map(state),cell,spec,existing==null?0:Math.Min(spec.MaxInjections,existing.Injections+1),output);
        }
        public static bool Commit(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,CrownCell cell)
        {
            if(Problem(state,caster,skill,cell)!=null)return false;
            var area=At(state,cell);bool created=area==null;
            if(created)
            {
                int id=Math.Max(1,state.NextAreaId),next=checked(id+1),ready=checked(state.Armies[caster.Owner].Info.OwnTurn+skill.DelayedArea.Delay);
                area=new CrownDelayedAreaState{Id=id,Owner=caster.Owner,CreatorId=caster.Id,SkillId=skill.Id,Cell=cell,
                    CreatedOwnTurn=state.Armies[caster.Owner].Info.OwnTurn,ReadyOwnTurn=ready,Spec=skill.DelayedArea.Copy()};
                state.DelayedAreas.Add(area);state.NextAreaId=next;
            }
            else area.Injections++;
            if(!string.IsNullOrEmpty(skill.AnimationGroup))CrownBattleLog.Add(state,new CrownBattleEvent{Kind="技能动画",Actor=caster.Id,Target=caster.Id,Cell=caster.Cell,SubjectId=skill.AnimationGroup});
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=created?"区域创建":"区域注入",Actor=caster.Id,Target=-1,Player=caster.Owner,Cell=cell,
                Area=area.Copy(),HasEffectOrigin=true,EffectOrigin=CrownBoardRules.Footprint(caster).Center});
            return true;
        }
        public static string Summary(CrownBattleState state,CrownDelayedAreaState area,bool preview=false)
        {
            int injections=preview?Math.Min(area.Spec.MaxInjections,area.Injections+1):area.Injections;
            return LocApi.GetLocText("CROWN_AREA_SUMMARY",Math.Max(0,area.ReadyOwnTurn-state.Armies[area.Owner].Info.OwnTurn),
                injections,area.Spec.MaxInjections,area.Spec.Damage+injections*area.Spec.DamageStep,area.Spec.Healing+injections*area.Spec.HealingStep);
        }
        public static string PreviewSummary(CrownBattleState state,CrownSkillCsvData skill,CrownCell cell)
        {
            var existing=At(state,cell);
            var area=existing??new CrownDelayedAreaState{Owner=state.CurrentPlayer,Cell=cell,ReadyOwnTurn=checked(state.Armies[state.CurrentPlayer].Info.OwnTurn+skill.DelayedArea.Delay),Spec=skill.DelayedArea};
            return LocApi.GetLocText(existing==null?"CROWN_AREA_CREATE":"CROWN_AREA_INJECT")+"\n"+Summary(state,area,existing!=null);
        }
        public static int NextTurnHp(CrownBattleState state,CrownUnitState unit,int hp)
        {
            if(state.Winner!=-2 || !Eligible(unit) || !CrownTeamRules.IsAlive(state,unit.Owner))return hp;
            int maximum=CrownBoardRules.UnitData(unit).Hp;
            var footprint=CrownBoardRules.Footprint(unit);
            foreach(var area in state.DelayedAreas)
            {
                if(area.Owner!=unit.Owner || area.ReadyOwnTurn>state.Armies[unit.Owner].Info.OwnTurn+1 || area.Healing<=0)continue;
                var stage=area.Spec.Stage(area.Injections);bool intersects=false;
                for(int i=0;i<footprint.Width*footprint.Height;i++)
                {
                    var cell=footprint.CellAt(i);int x=Math.Abs(cell.X-area.Cell.X),y=Math.Abs(cell.Y-area.Cell.Y);
                    if(stage.Square?Math.Max(x,y)<=stage.Radius:x+y<=stage.Radius){intersects=true;break;}
                }
                if(intersects)hp=(int)Math.Min(maximum,(long)hp+CrownHealingRules.ReceivedHealing(unit,area.Healing));
            }
            return hp;
        }
        public static void OwnTurnStarted(CrownBattleState state)
        {
            if(state.Winner!=-2){Clear(state);return;}
            var due=SimplePool<List<CrownDelayedAreaState>>.Alloc();due.Clear();
            try
            {
                foreach(var area in state.DelayedAreas)if(area.Owner==state.CurrentPlayer && area.ReadyOwnTurn<=state.Armies[area.Owner].Info.OwnTurn)due.Add(area);
                due.Sort((a,b)=>a.Id.CompareTo(b.Id));
                foreach(var area in due)
                {
                    if(state.Winner!=-2 || !CrownTeamRules.IsAlive(state,area.Owner))continue;
                    if(!state.DelayedAreas.Remove(area))continue;
                    Burst(state,area);
                }
            }
            finally{due.Clear();due.CollectToPool();}
        }
        private static void Burst(CrownBattleState state,CrownDelayedAreaState area)
        {
            var cells=SimplePool<List<CrownCell>>.Alloc();var units=SimplePool<List<CrownUnitState>>.Alloc();cells.Clear();units.Clear();
            try
            {
                Cells(CrownBoardRules.Map(state),area.Cell,area.Spec,area.Injections,cells);
                var drops=new CrownDelayedAreaDrop[cells.Count];
                for(int i=0;i<cells.Count;i++)
                {
                    var at=CrownBoardRules.UnitAt(state,cells[i]);
                    int known=0;for(int p=0;p<state.Armies.Length;p++)if(at!=null && CrownBoardRules.UnitVisible(state,p,at))known|=1<<p;
                    drops[i]=new CrownDelayedAreaDrop{Cell=cells[i],KnownMask=known,Kind=Eligible(at)?(at.Owner==area.Owner?-1:at.Owner>=0 && CrownTeamRules.IsEnemy(state,area.Owner,at.Owner)?1:0):0};
                }
                CrownBattleLog.Add(state,new CrownBattleEvent{Kind="区域爆炸",Actor=area.CreatorId,Target=-1,Player=area.Owner,Cell=area.Cell,Area=area.Copy(),AreaDrops=drops});
                foreach(var unit in state.Units)
                {
                    if(!Eligible(unit) || unit.Owner!=area.Owner && !CrownTeamRules.IsEnemy(state,area.Owner,unit.Owner))continue;
                    var footprint=CrownBoardRules.Footprint(unit);
                    foreach(var cell in cells)if(footprint.Contains(cell)){units.Add(unit);break;}
                }
                foreach(var unit in units)
                {
                    if(unit.Hp<=0)continue;
                    if(unit.Owner==area.Owner)CrownHealingRules.ApplyArea(state,area.CreatorId,unit,area.Healing);
                    else CrownCombatRules.ApplyAreaDamage(state,area.CreatorId,area.Owner,unit,area.Damage,area.SkillId);
                }
                CrownCombatRules.CollectDead(state);
            }
            finally{cells.Clear();cells.CollectToPool();units.Clear();units.CollectToPool();}
        }
        public static void Clear(CrownBattleState state,int owner=-1)
        {if(state==null)return;if(owner<0)state.DelayedAreas.Clear();else state.DelayedAreas.RemoveAll(x=>x.Owner==owner);}
        public static void Copy(CrownBattleState source,CrownBattleState target)
        {target.NextAreaId=source.NextAreaId;target.DelayedAreas.Clear();foreach(var area in source.DelayedAreas)target.DelayedAreas.Add(area.Copy());}
    }
    public enum ECrownDelayedAreaMode { Preview,Commit }
    [TaskComment("只读查询或同步登记可注入的延迟区域，跨回合状态归战局")]
    public sealed class TaskOnceCrownDelayedArea : TaskOnceBase
    {
        public ECrownDelayedAreaMode Mode;
        public enum EField { Mode }
        protected override void RegisterFields()=>RegisterField(EField.Mode,Mode,(f,c)=>Mode=ReadEnum<ECrownDelayedAreaMode>(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(Mode==ECrownDelayedAreaMode.Commit){c.Resolved=CrownDelayedAreaRules.Commit(c.State,c.Unit,c.Skill,c.Cell);return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;}
            if(Mode!=ECrownDelayedAreaMode.Preview)throw new ArgumentException("Invalid delayed area mode");
            CrownDelayedAreaRules.Preview(c.State,c.Unit,c.Skill,c.Cell,c.HintCells);
            if(c.CheckTargetCell)c.Problem??=CrownDelayedAreaRules.Problem(c.State,c.Unit,c.Skill,c.Cell);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Mode=default;}
    }
}
