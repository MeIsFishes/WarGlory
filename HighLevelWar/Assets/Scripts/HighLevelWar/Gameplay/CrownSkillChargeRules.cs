using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public enum ECrownScanStop { Range,Boundary,BlockedTerrain,Terrain,Unit,Impassable,InvalidOrigin }
    public enum ECrownScanRelation { Any,Enemy,Friendly }
    public enum ECrownSkillDamageMode { Validate,Impact,Roll,Fixed }

    [TaskComment("选择距施法者最近的目标外沿合法邻格，等距按行列排序")]
    public sealed class TaskOnceCrownAdjacentLanding : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields(){ }
        internal static CrownCell? Find(TaskContextCrownSkill c,CrownUnitState target)
        {
            if(target==null || target.Hp<=0 || target==c.Unit || !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))return null;
            var area=CrownBoardRules.Footprint(target);
            var origin=CrownBoardRules.Footprint(c.Unit);
            var stats=CrownBoardRules.UnitData(c.Unit);
            CrownCell? result=null;
            int best=int.MaxValue;
            for(int y=area.Top-1;y<=area.Bottom+origin.Height;y++)
                for(int x=area.Anchor.X-origin.Width;x<=area.Right+1;x++)
                {
                    var cell=new CrownCell(x,y);
                    var landing=CrownBoardRules.Footprint(c.Unit,cell);
                    // The moving footprint may overlap itself after a one-tile shift.
                    int distance=origin.Anchor.Distance(cell);
                    if(distance==0 || distance>=best || landing.DistanceTo(area)!=1 ||
                        !CrownSummonRules.CanPlaceUnit(c.State,c.Unit.Owner,stats,landing,c.Unit) ||
                        CrownBoardRules.SettlementEntryProblem(c.State,c.Unit.Owner,landing)!=null ||
                        CrownMythicRitualRules.BlocksEntry(c.State,c.Unit.Owner,landing))continue;
                    best=distance;result=cell;
                }
            return result;
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            var cell=Find(c,c.Target);
            if(!cell.HasValue)return EOnceState.Failed;
            c.SetBlackBoardDoubleValue("Landing.X",cell.Value.X);
            c.SetBlackBoardDoubleValue("Landing.Y",cell.Value.Y);
            return EOnceState.Succeeded;
        }
    }

    public static class CrownScanRules
    {
        internal static readonly CrownCell[] Directions={new(0,-1),new(1,0),new(0,1),new(-1,0)};
        internal static int Integer(double value,string field)
        {
            if(!double.IsFinite(value) || value!=Math.Truncate(value) || value<int.MinValue || value>int.MaxValue)
                throw new ArgumentException("Expected an int32 value: "+field);
            return (int)value;
        }
        internal static CrownUnitState Unit(TaskContextCrownSkill c,double id)
        {
            int key=Integer(id,nameof(id));
            if(key< -1)throw new ArgumentException("Invalid unit identity");
            return key==-1?c.Unit:c.State.Units.Find(u=>u.Id==key);
        }
        internal static bool Tags(CrownUnitState unit,ECrownUnitTag tags,ECrownTagMatch match)
        {
            if(unit==null || tags==ECrownUnitTag.None)return false;
            var found=CrownBoardRules.UnitData(unit).Tags&tags;
            return match==ECrownTagMatch.All?found==tags:found!=0;
        }
        internal static double Number(TaskContextCrownSkill c,string prefix,string name)=>c.GetBlackBoardDoubleValue(prefix+"."+name);
        internal static void Move(CrownBattleState state,CrownUnitState unit,CrownCell cell)
        {
            if(unit.Cell.Equals(cell))return;
            var previous=unit.Cell;unit.Cell=cell;unit.Moved=true;unit.CaptureBuilding=null;unit.CaptureProgress=0;
            CrownUnitChanges.Notify(state,CrownUnitChangeKind.Position,unit);
            state.NotifyEntry(unit,previous);
        }
        internal static void RequireEffect(TaskContextCrownSkill c)
        {if(c.ScanPreview)throw new InvalidOperationException("A preview graph cannot submit effects");}
    }

    [TaskComment("只读扫描正交路线，按地形、单位标签与队伍停止，输出距离和命中事实")]
    public sealed class TaskOnceCrownScan : TaskOnceBase
    {
        public double Range=5,UnitId=-1,DirectionX,DirectionY;
        public bool UseSelectedDirection=true,RequireAllowedOrigin,RequireSingleCell,RespectPassability,StopOnUnits=true;
        public List<CrownTerrain> AllowedTerrains=new(),StopTerrains=new();
        public ECrownUnitTag StopUnitTags,TestUnitTags;
        public ECrownTagMatch TagMatch;
        public ECrownScanRelation UnitRelation;
        public string OutputPrefix;
        private static readonly string[] ResultNames={"Valid","Distance","TravelDistance","OriginX","OriginY","EndX","EndY","DirectionX","DirectionY","HitCellX","HitCellY","HitId","HitEnemy","HitMatchesTags","HitTags","UnitHit","TerrainHit","Terrain","StopReason"};
        private readonly string[] outputKeys=new string[ResultNames.Length];
        private string cachedPrefix;
        public enum EField { Range,UnitId,DirectionX,DirectionY,UseSelectedDirection,RequireAllowedOrigin,RequireSingleCell,RespectPassability,StopOnUnits,AllowedTerrains,StopTerrains,StopUnitTags,TestUnitTags,TagMatch,UnitRelation,OutputPrefix }
        protected override void RegisterFields()
        {
            RegisterField(EField.Range,Range,(f,c)=>Range=ReadDouble(f,c));
            RegisterField(EField.UnitId,UnitId,(f,c)=>UnitId=ReadDouble(f,c));
            RegisterField(EField.DirectionX,DirectionX,(f,c)=>DirectionX=ReadDouble(f,c));
            RegisterField(EField.DirectionY,DirectionY,(f,c)=>DirectionY=ReadDouble(f,c));
            RegisterField(EField.UseSelectedDirection,UseSelectedDirection,(f,c)=>UseSelectedDirection=ReadBool(f,c));
            RegisterField(EField.RequireAllowedOrigin,RequireAllowedOrigin,(f,c)=>RequireAllowedOrigin=ReadBool(f,c));
            RegisterField(EField.RequireSingleCell,RequireSingleCell,(f,c)=>RequireSingleCell=ReadBool(f,c));
            RegisterField(EField.RespectPassability,RespectPassability,(f,c)=>RespectPassability=ReadBool(f,c));
            RegisterField(EField.StopOnUnits,StopOnUnits,(f,c)=>StopOnUnits=ReadBool(f,c));
            RegisterField(EField.AllowedTerrains,AllowedTerrains,(f,c)=>ReadList(f,c,AllowedTerrains));
            RegisterField(EField.StopTerrains,StopTerrains,(f,c)=>ReadList(f,c,StopTerrains));
            RegisterField(EField.StopUnitTags,StopUnitTags,(f,c)=>StopUnitTags=ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.TestUnitTags,TestUnitTags,(f,c)=>TestUnitTags=ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.TagMatch,TagMatch,(f,c)=>TagMatch=ReadEnum<ECrownTagMatch>(f,c));
            RegisterField(EField.UnitRelation,UnitRelation,(f,c)=>UnitRelation=ReadEnum<ECrownScanRelation>(f,c));
            RegisterField(EField.OutputPrefix,OutputPrefix,(f,c)=>OutputPrefix=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(string.IsNullOrWhiteSpace(OutputPrefix) || !double.IsFinite(Range) || Range<0 ||
                !Enum.IsDefined(typeof(ECrownScanRelation),UnitRelation) || !Enum.IsDefined(typeof(ECrownTagMatch),TagMatch))
                throw new ArgumentException("Invalid scan configuration");
            foreach(var item in AllowedTerrains)if(!Enum.IsDefined(typeof(CrownTerrain),item))throw new ArgumentException("Invalid allowed terrain");
            foreach(var item in StopTerrains)if(!Enum.IsDefined(typeof(CrownTerrain),item))throw new ArgumentException("Invalid stop terrain");
            var map=CrownBoardRules.Map(c.State);var subject=CrownScanRules.Unit(c,UnitId);
            var origin=subject?.Cell??c.Unit.Cell;var end=origin;var hitCell=origin;CrownUnitState hit=null;
            int dx=UseSelectedDirection?c.Cell.X-origin.X:CrownScanRules.Integer(DirectionX,nameof(DirectionX));
            int dy=UseSelectedDirection?c.Cell.Y-origin.Y:CrownScanRules.Integer(DirectionY,nameof(DirectionY));
            int distance=0;
            bool valid=subject!=null && Math.Abs((long)dx)+Math.Abs((long)dy)==1 && map.InBounds(origin) &&
                (!RequireSingleCell || !CrownBoardRules.Footprint(subject).IsMultiCell) &&
                (!RequireAllowedOrigin || AllowedTerrains==null || AllowedTerrains.Count==0 || AllowedTerrains.Contains(map.BaseTerrain(origin)));
            var reason=valid?ECrownScanStop.Range:ECrownScanStop.InvalidOrigin;
            CrownTerrain terrain=map.InBounds(origin)?map.BaseTerrain(origin):default;
            int limit=(int)Math.Min(Math.Floor(Range),Math.Max(map.Width,map.Height));
            if(valid)for(int n=1;n<=limit;n++)
            {
                var cell=new CrownCell(origin.X+dx*n,origin.Y+dy*n);
                if(!map.InBounds(cell)){reason=ECrownScanStop.Boundary;break;}
                terrain=map.BaseTerrain(cell);hitCell=cell;
                if(StopTerrains?.Contains(terrain)==true){distance=n;reason=ECrownScanStop.Terrain;break;}
                if(AllowedTerrains!=null && AllowedTerrains.Count>0 && !AllowedTerrains.Contains(terrain))
                {reason=ECrownScanStop.BlockedTerrain;break;}
                if(RespectPassability && (!CrownBoardRules.Footprint(subject,cell).InBounds(map) ||
                    CrownBoardRules.SettlementEntryProblem(c.State,subject.Owner,CrownBoardRules.Footprint(subject,cell))!=null || CrownBoardRules.FootprintCost(c.State,CrownBoardRules.UnitData(subject),cell)<0))
                {reason=ECrownScanStop.Impassable;break;}
                var other=RespectPassability?CrownBoardRules.Occupant(c.State,subject,cell):CrownBoardRules.UnitAt(c.State,cell);
                // Unseen units cannot alter preview outputs or disclose an identity.
                if(StopOnUnits && other!=null && other!=subject && other.Hp>0 &&
                    (StopUnitTags==ECrownUnitTag.None || CrownScanRules.Tags(other,StopUnitTags,TagMatch)) &&
                    (UnitRelation==ECrownScanRelation.Any || (UnitRelation==ECrownScanRelation.Enemy
                        ?CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,other.Owner):CrownTeamRules.SameTeam(c.State,c.Unit.Owner,other.Owner))))
                {hit=other;distance=n;reason=ECrownScanStop.Unit;break;}
                end=cell;distance=n;
            }
            if(cachedPrefix!=OutputPrefix)
            {
                cachedPrefix=OutputPrefix;
                for(int i=0;i<ResultNames.Length;i++)outputKeys[i]=OutputPrefix+"."+ResultNames[i];
            }
            void Write(int index,double value)=>c.SetBlackBoardDoubleValue(outputKeys[index],value);
            Write(0,valid?1:0);Write(1,distance);Write(2,Math.Abs(end.X-origin.X)+Math.Abs(end.Y-origin.Y));
            Write(3,origin.X);Write(4,origin.Y);Write(5,end.X);Write(6,end.Y);
            Write(7,dx);Write(8,dy);Write(9,hitCell.X);Write(10,hitCell.Y);
            Write(11,hit?.Id??-1);Write(12,hit!=null && CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,hit.Owner)?1:0);
            Write(13,CrownScanRules.Tags(hit,TestUnitTags,TagMatch)?1:0);Write(14,hit==null?0:(int)CrownBoardRules.UnitData(hit).Tags);
            Write(15,hit!=null?1:0);Write(16,reason==ECrownScanStop.Terrain?1:0);Write(17,(int)terrain);Write(18,(int)reason);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()
        {
            Range=5;UnitId=-1;DirectionX=DirectionY=0;UseSelectedDirection=StopOnUnits=true;
            RequireAllowedOrigin=RequireSingleCell=RespectPassability=false;AllowedTerrains.Clear();StopTerrains.Clear();
            StopUnitTags=TestUnitTags=default;TagMatch=default;UnitRelation=default;OutputPrefix=null;
        }
    }

    [TaskComment("枚举可见四向施放格，调用共享Scan子图生成路线、提示及AI候选")]
    public sealed class TaskOnceCrownScanDirections : TaskOnceBase
    {
        public string ScanTaskKey,OutputPrefix,ProblemLocKey="CROWN_SKILL_INVALID_TARGET";
        public double MinDistance=1;
        public bool AiRequireEnemy;
        public enum EField { ScanTaskKey,OutputPrefix,MinDistance,AiRequireEnemy,ProblemLocKey }
        protected override void RegisterFields()
        {
            RegisterField(EField.ScanTaskKey,ScanTaskKey,(f,c)=>ScanTaskKey=ReadString(f,c));
            RegisterField(EField.OutputPrefix,OutputPrefix,(f,c)=>OutputPrefix=ReadString(f,c));
            RegisterField(EField.MinDistance,MinDistance,(f,c)=>MinDistance=ReadDouble(f,c));
            RegisterField(EField.AiRequireEnemy,AiRequireEnemy,(f,c)=>AiRequireEnemy=ReadBool(f,c));
            RegisterField(EField.ProblemLocKey,ProblemLocKey,(f,c)=>ProblemLocKey=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;var selected=c.Cell;bool preview=c.ScanPreview;
            if(string.IsNullOrWhiteSpace(ScanTaskKey) || string.IsNullOrWhiteSpace(OutputPrefix) || !double.IsFinite(MinDistance) || MinDistance<0)
                throw new ArgumentException("Invalid scan direction query");
            c.TargetType=ECrownSkillTarget.Cell;c.MinimumRange=c.MaximumRange=1;c.GridColor=new Color(1,.65f,.1f,.45f);
            c.Cells.Clear();c.HintCells.Clear();c.AiCells.Clear();c.FilterAiCells=AiRequireEnemy;
            try
            {
                c.ScanPreview=true;
                foreach(var d in CrownScanRules.Directions)
                {
                    c.Cell=new CrownCell(c.Unit.Cell.X+d.X,c.Unit.Cell.Y+d.Y);
                    if(!CrownBoardRules.Map(c.State).InBounds(c.Cell))continue;
                    if(TaskApi.RunImmediate(ScanTaskKey,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Scan query failed: "+ScanTaskKey);
                    double distance=CrownScanRules.Number(c,OutputPrefix,"Distance");
                    if(CrownScanRules.Number(c,OutputPrefix,"Valid")==0 || distance<MinDistance)continue;
                    c.Cells.Add(c.Cell);
                    if(!AiRequireEnemy || CrownScanRules.Number(c,OutputPrefix,"HitEnemy")>0)c.AiCells.Add(c.Cell);
                    if(c.CheckTargetCell && c.Cell.Equals(selected))for(int n=1;n<=distance;n++)
                        c.HintCells.Add(new CrownCell(c.Unit.Cell.X+d.X*n,c.Unit.Cell.Y+d.Y*n));
                }
                c.Cell=selected;
                if(TaskApi.RunImmediate(ScanTaskKey,c)!=ETaskRunState.Succeeded)throw new InvalidOperationException("Selected scan query failed");
            }
            finally{c.Cell=selected;c.ScanPreview=preview;}
            if(c.Cells.Count==0 || c.CheckTargetCell && !c.Cells.Contains(selected))c.Problem=LocApi.GetLocText(ProblemLocKey);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){ScanTaskKey=OutputPrefix=null;MinDistance=1;AiRequireEnemy=false;ProblemLocKey="CROWN_SKILL_INVALID_TARGET";}
    }

    [TaskComment("复验完整占位后提交指定单位位移及正式动画，不包含路线或碰撞策略")]
    public sealed class TaskOnceCrownSkillMove : TaskOnceBase
    {
        public double UnitId=-1,X,Y;
        public string AnimationGroup,PresentationValueKey;
        public enum EField { UnitId,X,Y,AnimationGroup,PresentationValueKey }
        protected override void RegisterFields()
        {
            RegisterField(EField.UnitId,UnitId,(f,c)=>UnitId=ReadDouble(f,c));
            RegisterField(EField.X,X,(f,c)=>X=ReadDouble(f,c));RegisterField(EField.Y,Y,(f,c)=>Y=ReadDouble(f,c));
            RegisterField(EField.AnimationGroup,AnimationGroup,(f,c)=>AnimationGroup=ReadString(f,c));
            RegisterField(EField.PresentationValueKey,PresentationValueKey,(f,c)=>PresentationValueKey=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;CrownScanRules.RequireEffect(c);
            bool hasValue=!string.IsNullOrWhiteSpace(PresentationValueKey);
            double value=hasValue?c.GetBlackBoardValue<double>(PresentationValueKey):0;
            if(!double.IsFinite(value))throw new ArgumentException("Presentation value must be finite");
            var unit=CrownScanRules.Unit(c,UnitId);if(unit==null || unit.Hp<=0)return EOnceState.Failed;
            var cell=new CrownCell(CrownScanRules.Integer(X,nameof(X)),CrownScanRules.Integer(Y,nameof(Y)));
            if(!CrownBoardRules.Footprint(unit,cell).InBounds(CrownBoardRules.Map(c.State)) ||
                CrownBoardRules.SettlementEntryProblem(c.State,unit.Owner,CrownBoardRules.Footprint(unit,cell))!=null || CrownBoardRules.FootprintCost(c.State,CrownBoardRules.UnitData(unit),cell)<0 || CrownBoardRules.Occupant(c.State,unit,cell)!=null)return EOnceState.Failed;
            if(!string.IsNullOrEmpty(AnimationGroup))CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind=CrownEventKind.SkillAnimation,Actor=c.Unit.Id,Target=unit.Id,SubjectId=AnimationGroup,
                HasDisplacement=true,DisplacementOrigin=unit.Cell,Cell=cell,HasAimCell=true,AimCell=c.Cell,
                HasPresentationValue=hasValue,PresentationValue=value});
            bool changed=!unit.Cell.Equals(cell);CrownScanRules.Move(c.State,unit,cell);
            c.Resolved|=changed || !string.IsNullOrEmpty(AnimationGroup);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){UnitId=-1;X=Y=0;AnimationGroup=PresentationValueKey=null;}
    }

    [TaskComment("沿可通行正交路线冲锋，每个单位只参与一次交锋")]
    public sealed class TaskOnceCrownSkillContactCharge : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            CrownScanRules.RequireEffect(c);
            var origin=c.Unit.Cell;
            int dx=c.Cell.X-origin.X,dy=c.Cell.Y-origin.Y;
            int range=CrownScanRules.Integer(c.GetBlackBoardDoubleValue("Range"),"Range");
            if(Math.Abs(dx)+Math.Abs(dy)!=1 || range<1)return EOnceState.Failed;
            var state=c.State;var unit=c.Unit;var map=CrownBoardRules.Map(state);
            var visited=SimplePool<HashSet<int>>.Alloc();
            int traveledCells=0;
            float runSeconds=0;
            try
            {
                for(int step=1;step<=range && unit.Hp>0;step++)
                {
                    var cell=new CrownCell(origin.X+dx*step,origin.Y+dy*step);
                    var footprint=CrownBoardRules.Footprint(unit,cell);
                    if(!footprint.InBounds(map) || CrownBoardRules.SettlementEntryProblem(state,unit.Owner,footprint)!=null || CrownBoardRules.FootprintCost(state,CrownBoardRules.UnitData(unit),cell)<0)break;
                    c.Resolved=true;
                    for(int i=0;i<footprint.Width*footprint.Height && unit.Hp>0;i++)
                    {
                        var target=CrownBoardRules.UnitAt(state,footprint.CellAt(i));
                        if(target==null || target==unit || target.Hp<=0 || !visited.Add(target.Id))continue;
                        int start=state.Events.Count;
                        int pendingStart=state.PendingLog?.Entries.Count??-1;
                        CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownPresentation.ChargeContactKind,
                            Actor=unit.Id,Target=target.Id,Cell=cell,PresentationValue=runSeconds});
                        CrownCombatRules.ResolveContactExchange(state,unit,target);
                        CrownBattleLog.CompleteAreaBurst(state,start,pendingStart);
                    }
                    if(unit.Hp>0 && CrownBoardRules.Occupant(state,unit,cell)==null && !unit.Cell.Equals(cell))
                    {
                        traveledCells+=Math.Abs(cell.X-unit.Cell.X)+Math.Abs(cell.Y-unit.Cell.Y);
                        float arrival=CrownPresentation.ChargeArrivalTime(traveledCells);
                        float duration=arrival-runSeconds;
                        CrownBoardRules.FaceHorizontally(unit,dx);
                        CrownScanRules.Move(state,unit,cell);
                        CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Move,Actor=unit.Id,Target=unit.Id,Cell=cell,
                            SubjectId=CrownPresentation.ChargeRunGroup,ActionDuration=duration,PresentationValue=runSeconds});
                        runSeconds=arrival;
                    }
                }
                return c.Resolved?EOnceState.Succeeded:EOnceState.Failed;
            }
            finally{visited.Clear();visited.CollectToPool();}
        }
    }

    [TaskComment("验证或提交攻击载荷、抽样载荷或固定效果伤害，输出伤害供图计算")]
    public sealed class TaskOnceCrownSkillDamage : TaskOnceBase
    {
        public ECrownSkillDamageMode Mode;
        public string AttackId,OutputKey;
        public double TargetId=-1,SourceId=-1,Scale=1,Amount;
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { Mode,AttackId,OutputKey,TargetId,SourceId,Scale,Amount,HitType }
        protected override void RegisterFields()
        {
            RegisterField(EField.Mode,Mode,(f,c)=>Mode=ReadEnum<ECrownSkillDamageMode>(f,c));
            RegisterField(EField.AttackId,AttackId,(f,c)=>AttackId=ReadString(f,c));RegisterField(EField.OutputKey,OutputKey,(f,c)=>OutputKey=ReadString(f,c));
            RegisterField(EField.TargetId,TargetId,(f,c)=>TargetId=ReadDouble(f,c));RegisterField(EField.SourceId,SourceId,(f,c)=>SourceId=ReadDouble(f,c));
            RegisterField(EField.Scale,Scale,(f,c)=>Scale=ReadDouble(f,c));RegisterField(EField.Amount,Amount,(f,c)=>Amount=ReadDouble(f,c));
            RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(!Enum.IsDefined(typeof(ECrownSkillDamageMode),Mode) || !double.IsFinite(Scale) || Scale<0 || !double.IsFinite(Amount) || Amount<0)
                throw new ArgumentException("Invalid skill damage parameters");
            CrownScanRules.Integer(TargetId,nameof(TargetId));CrownScanRules.Integer(SourceId,nameof(SourceId));
            var profile=Mode==ECrownSkillDamageMode.Fixed?default:new CrownAttackProfile(CrownBoardRules.UnitData(c.Unit),AttackId);
            if(Mode==ECrownSkillDamageMode.Validate)return EOnceState.Succeeded;
            CrownScanRules.RequireEffect(c);int damage=0;
            if(Mode==ECrownSkillDamageMode.Roll)
                damage=(int)Math.Min(int.MaxValue,Math.Floor(CrownCombatRules.RollDamage(c.State,profile.Minimum,profile.Maximum)*Scale));
            else
            {
                var target=CrownScanRules.Unit(c,TargetId);if(target==null)return EOnceState.Failed;
                if(target.Hp>0)
                {
                    if(Mode==ECrownSkillDamageMode.Impact)damage=CrownCombatRules.SkillImpact(c.State,c.Unit,target,AttackId,Scale,hitType);
                    else
                    {
                        int sourceId=CrownScanRules.Integer(SourceId,nameof(SourceId));var source=c.State.Units.Find(u=>u.Id==sourceId);
                        damage=(int)Math.Min(int.MaxValue,Math.Floor(Amount));
                        CrownCombatRules.ApplyEffectDamage(c.State,sourceId,source?.Owner??-1,target,damage,c.Skill.Id,ECrownAttackTag.None,
                            hitType==CrownHitType.Inherit?CrownHitType.Physical:hitType);
                    }
                    c.Resolved=true;
                }
            }
            if(!string.IsNullOrEmpty(OutputKey))c.SetBlackBoardDoubleValue(OutputKey,damage);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Mode=default;AttackId=OutputKey=null;TargetId=SourceId=-1;Scale=1;Amount=0;hitType=CrownHitType.Inherit;}
    }
}
