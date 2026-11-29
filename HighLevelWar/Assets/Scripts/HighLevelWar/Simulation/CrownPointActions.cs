using System;
using System.Collections.Generic;
using System.Linq;
using BbxCommon;

namespace HighLevelWar
{
    // The policy selects a landing. The same reachability query supplies its execution path.
    internal sealed class CrownPointActions
    {
        internal readonly struct Forecast
        {
            public readonly int aim,target,hpMin,hpMax,shieldMin,shieldMax,roll,expected;
            public readonly bool healing;
            public readonly double chance;

            internal Forecast(CrownBattleState state,CrownUnitState unit,CrownCell landing,CrownAttackProfile attack,
                CrownUnitState victim,int aim,double chance=1,bool singleStrike=false)
            {
                this.aim=aim;this.chance=chance;target=victim.Id;
                var data=CrownAttackData.CreateForTarget(state,unit,victim,attack,origin:landing);
                try
                {
                    var preview=new CrownAttackForecast(data,victim,singleStrike?1:data.Strikes);
                    healing=data.Healing;
                    hpMin=healing?preview.HealMinimum:preview.HpMinimum;hpMax=healing?preview.HealMaximum:preview.HpMaximum;
                    shieldMin=preview.TemporaryMinimum+preview.ShieldMinimum;shieldMax=preview.TemporaryMaximum+preview.ShieldMaximum;
                    roll=preview.RollMode==CrownAttackRollMode.Advantage?1:preview.RollMode==CrownAttackRollMode.Disadvantage?-1:0;
                    expected=preview.Expected;
                }
                finally{data.CollectToPool();}
            }
        }
        internal sealed class Attack
        {
            public string kind,id;
            internal CrownAttackProfile weapon;
            public List<int> targets=new();
            public List<Forecast> forecasts=new();
            internal Attack(CrownAttackProfile weapon)
            {
                this.weapon=weapon;id=weapon.Definition.Id;
                kind=weapon.Definition.IsHealing?"Heal":weapon.Definition.Scatter?"Scatter":"Attack";
            }
        }
        internal sealed class Move
        {
            public int unit,cell;
            public List<Attack> attacks=new();
        }
        internal sealed class Skill
        {
            public int unit,cell;
            public string id;
            [Newtonsoft.Json.JsonProperty(NullValueHandling=Newtonsoft.Json.NullValueHandling.Ignore)]
            public int[] destinations;
            internal int target;
            internal CrownSkillRules.CastTarget cast;
        }
        internal IEnumerable<object> PolicySkills()
        {
            foreach(var skill in skills)
            {
                if(skill.destinations==null)yield return skill;
                else yield return new{skill.unit,skill.id,skill.cell,followup=true};
            }
        }
        private Skill selectedSource;
        internal Skill SelectSkillSource(int unit,string id,int source)
        {
            selectedSource=revision==state.Revision
                ?skills.Find(x=>x.unit==unit && x.id==id && x.cell==source && x.destinations!=null):null;
            return selectedSource;
        }
        internal sealed class Routes
        {
            public int unit,start,budget;
            // Parallel arrays cover all traversable prefixes, including friendly-occupied transit cells.
            public int[] cells,costs;
        }
        public readonly bool endTurn=true;
        public readonly List<int> actors=new();
        public readonly List<Move> moves=new();
        public readonly List<Skill> skills=new();
        public readonly List<Routes> routes=new();
        private readonly CrownBattleState state;
        private readonly int revision;
        private readonly Dictionary<int,Dictionary<CrownCell,CrownCell>> paths;
        internal static int Cell(CrownCell c)=>c.Y*CrownPointScenario.Size+c.X;
        internal static bool CanAct(CrownUnitState unit)=>!unit.Acted && !CrownChannelRules.BlocksActions(unit) && !CrownSummonRules.ActionBlocked(unit);

        internal CrownPointActions(CrownBattleState state,Dictionary<int,Dictionary<CrownCell,CrownCell>> paths)
        {
            this.state=state;this.paths=paths;revision=state.Revision;
            foreach(var unit in state.Units)
            {
                if(unit.Owner!=state.CurrentPlayer || unit.Hp<=0)continue;
                int firstSkill=skills.Count;
                ReadSkills(unit);
                if(!CanAct(unit))
                {
                    if(skills.Count>firstSkill)actors.Add(unit.Id);
                    continue;
                }
                int firstMove=moves.Count;
                Dictionary<CrownCell,CrownCell> parents=null;
                if(paths!=null)
                {
                    if(!paths.TryGetValue(unit.Id,out parents))
                        paths.Add(unit.Id,parents=SimplePool<Dictionary<CrownCell,CrownCell>>.Alloc());
                    parents.Clear();
                }
                var reachable=CrownBoardRules.ReachableCosts(state,unit,parents:parents);
                var cells=reachable.Keys.OrderBy(Cell).ToArray();
                var data=CrownBoardRules.UnitData(unit);
                routes.Add(new Routes{unit=unit.Id,start=Cell(unit.Cell),budget=CrownBoardRules.MovementRemaining(unit),
                    cells=cells.Select(Cell).ToArray(),costs=cells.Select(at=>CrownBoardRules.FootprintCost(state,data,at)).ToArray()});
                foreach(var cell in cells)
                {
                    if(CrownBoardRules.Occupant(state,unit,cell)!=null)continue;
                    moves.Add(new Move{unit=unit.Id,cell=Cell(cell)});
                }
                ReadAttacks(unit,firstMove);
                if(moves.Count>firstMove || skills.Count>firstSkill)actors.Add(unit.Id);
            }
        }
        private void ReadAttacks(CrownUnitState unit,int firstMove)
        {
            var data=CrownBoardRules.UnitData(unit);
            foreach(string id in data.AttackIds)
            {
                var attack=new CrownAttackProfile(data,id);
                if(attack.Definition.SkillOnly)continue;
                int minimum=attack.MinRange,maximum=attack.MaxRange;
                bool direct=!attack.Definition.IsHealing && !attack.Definition.Scatter;
                if(direct && (data.Strikes<=0 || !CrownAttackRules.Available(state,unit,minimum,requestedId:id,scatter:false).HasValue))continue;
                for(int i=firstMove;i<moves.Count;i++)
                {
                    var move=moves[i];
                    var cell=new CrownCell(move.cell%CrownPointScenario.Size,move.cell/CrownPointScenario.Size);
                    Attack row=null;
                    if(attack.Definition.Scatter)
                    {
                        var map=CrownBoardRules.Map(state);
                        var origin=CrownBoardRules.Footprint(unit,cell);
                        for(int y=Math.Max(0,origin.Top-maximum);y<=Math.Min(map.Height-1,origin.Bottom+maximum);y++)
                        for(int x=Math.Max(0,cell.X-maximum);x<=Math.Min(map.Width-1,origin.Right+maximum);x++)
                        {
                            var target=new CrownCell(x,y);
                            if(CrownCombatRules.ScatterProblem(state,unit,cell,target,id,out _)!=null)continue;
                            row??=new Attack(attack);
                            int aim=Cell(target);
                            row.targets.Add(aim);
                            var area=CrownCombatRules.ScatterArea(state,target);
                            foreach(var victim in state.Units)
                            {
                                if(victim.Hp<=0 || !CrownBoardRules.UnitVisible(state,unit.Owner,victim))continue;
                                var footprint=victim==unit?origin:CrownBoardRules.Footprint(victim);
                                int occupied=0;
                                foreach(var square in area)if(footprint.Contains(square))occupied++;
                                if(occupied==0)continue;
                                // Cells are drawn without replacement, and a volley hits each unit at most once.
                                double miss=1;
                                for(int draw=0;draw<Math.Min(attack.ScatterCount,area.Count) && miss>0;draw++)
                                    miss*=Math.Max(0,area.Count-occupied-draw)/(double)(area.Count-draw);
                                row.forecasts.Add(new Forecast(state,unit,cell,attack,victim,aim,1-miss,true));
                            }
                        }
                    }
                    else foreach(var target in state.Units)
                    {
                        if(direct)
                        {
                            if(CrownCombatRules.AttackTargetProblem(state,unit,cell,target)!=null ||
                                !CrownAttackRules.InRange(CrownBoardRules.Distance(unit,cell,target),minimum,maximum))continue;
                        }
                        else if(CrownHealingRules.HealingProblem(state,unit,cell,target,id,out _)!=null)continue;
                        row??=new Attack(attack);
                        row.targets.Add(target.Id);
                        row.forecasts.Add(new Forecast(state,unit,cell,attack,target,target.Id));
                    }
                    if(row!=null)move.attacks.Add(row);
                }
            }
        }
        private void ReadSkills(CrownUnitState unit)
        {
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(skill.IsPassive || CrownSkillRules.AvailableCells(state,unit,skill,out var query)!=null)continue;
                try
                {
                    int range=CrownSkillRelocationRules.Range(skill);
                    if(skill.CastMode!=ECrownSkillCastMode.Default || query.TargetType==ECrownSkillTarget.Instant)
                    {
                        AddSkillTargets(query,unit.Cell,skill.CastMode==ECrownSkillCastMode.Self?unit:null,range);
                        continue;
                    }
                    var relocationTargets=range>0?SimplePool<HashSet<int>>.Alloc():null;
                    try
                    {
                        foreach(var cell in query.Cells.OrderBy(Cell))
                        {
                            var target=CrownBoardRules.UnitAt(state,cell);
                            if(range>0 && (target==null || !relocationTargets.Add(target.Id)))continue;
                            AddSkillTargets(query,range>0?target.Cell:cell,target,range);
                        }
                    }
                    finally{if(relocationTargets!=null){relocationTargets.Clear();relocationTargets.CollectToPool();}}
                }
                finally{query.CollectToPool();}
            }
        }
        private void AddSkillTargets(TaskContextCrownSkill range,CrownCell cell,CrownUnitState target,int relocation)
        {
            var unit=range.Unit;var skill=range.Skill;
            if(CrownSkillTossRules.Enabled(skill) && CrownBoardRules.UnitAt(state,cell)!=target)return;
            var query=CrownSkillRules.QueryCells(state,unit,skill,cell,range:range);
            try
            {
                if(CrownSkillRules.TargetError(query,target)!=null)return;
                var destinations=relocation>0
                    ?CrownSkillRelocationRules.Destinations(state,unit,target,relocation).Select(Cell).ToArray():null;
                if(destinations!=null && destinations.Length==0)return;
                skills.Add(new Skill{unit=unit.Id,id=skill.Id,cell=Cell(cell),destinations=destinations,target=target?.Id??-1,
                    cast=paths==null?default:new CrownSkillRules.CastTarget(query,target,true)});
            }
            finally{query.CollectToPool();}
        }
        private bool Find(CrownAction action,int? source,out Attack attack,out Skill skill)
        {
            attack=null;skill=null;
            if(selectedSource!=null && action.Kind!=CrownActionKind.Skill)return false;
            if(action.Kind==CrownActionKind.EndTurn)return endTurn && (paths==null || action.Unit==0 && action.Target==0);
            if(!CrownBoardRules.Map(state).InBounds(action.Destination))return false;
            int cell=Cell(action.Destination);
            if(action.Kind==CrownActionKind.Skill)
            {
                if(paths!=null && (source.HasValue || selectedSource!=null))
                {
                    skill=selectedSource;
                    return skill!=null && skill.unit==action.Unit && skill.id==action.SkillId && skill.cell==source &&
                        Array.IndexOf(skill.destinations,cell)>=0;
                }
                skill=skills.Find(x=>x.unit==action.Unit && x.id==action.SkillId &&
                    (paths!=null || x.target==action.Target) && (x.destinations==null
                        ?x.cell==cell:paths==null && Array.IndexOf(x.destinations,cell)>=0));
                return skill!=null;
            }
            var move=moves.Find(x=>x.unit==action.Unit && x.cell==cell);
            if(move==null)return false;
            if(action.Kind==CrownActionKind.Wait)return paths==null || action.Target==0;
            string kind=action.Kind.ToString();
            attack=move.attacks.Find(a=>a.kind==kind && a.id==action.AttackId && a.targets.Contains(action.Target));
            return attack!=null;
        }
        internal string Execute(ref CrownAction action,ref int? source)
        {
            if(revision!=state.Revision || !Find(action,source,out var attack,out var skill))
                throw new InvalidOperationException("Command outside current point candidates: "+action.Kind+" at "+action.Destination);
            if(skill!=null){action.Target=skill.target;source=skill.destinations==null?(int?)null:skill.cell;}
            // Teacher paths are supplied independently. Model paths are reconstructed solely from the offered tree.
            if(paths==null)return CrownActionRules.Execute(state,action);
            if(action.Kind!=CrownActionKind.EndTurn && skill==null)
            {
                int id=action.Unit;
                var start=state.Units.Find(u=>u.Id==id).Cell;
                var parents=paths[id];
                var path=new List<CrownCell>();
                for(var cell=action.Destination;!cell.Equals(start);cell=parents[cell])path.Add(cell);
                path.Reverse();action.Path=path;
            }
            return CrownActionRules.Execute(state,action,true,attack?.weapon,skill?.cast);
        }
    }
}
