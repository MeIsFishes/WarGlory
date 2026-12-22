using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownSkillRules
    {
        // Evaluate only the acting unit's legal casts. The selector handles conventional combat.
        internal static CrownAction? BestSkill(TaskContextCrownAi planner,CrownUnitState unit)
        {
            var state=planner.State;
            if(!HasActiveSkill(unit) || CrownChannelRules.BlocksActions(unit))return null;
            var row=UnitTactics(state,unit);
            CrownAction? stone=null;
            if(row?.StandoffSkill!=null)
            {
                var standoff=DataApi.GetData<CrownSkillCsvData>(row.StandoffSkill);
                var shot=PlanBombardment(state,unit,standoff,row.CoordinateAttacks);
                if(shot.HasValue && (standoff.AiPolicy!=ECrownSkillAiPolicy.SiegeShot || !row.CoordinateAttacks))return shot;
                stone=shot;
            }
            if(row?.ChainSkillWeights!=null)
            {
                var spell=PlanChainSpell(state,unit,row.ChainSkillWeights,row.CoordinateAttacks?planner:null);
                if(spell.HasValue)return spell;
            }
            CrownAction? best=null;
            double high=0;
            int closest=int.MaxValue;
            var body=CrownBoardRules.Footprint(unit);
            foreach(var other in state.Units)
                if(other.Hp>0 && CrownTeamRules.IsEnemy(state,unit.Owner,other.Owner))
                    closest=Math.Min(closest,body.DistanceTo(CrownBoardRules.Footprint(other)));
            foreach(var owned in unit.Skills)
            {
                var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                if(stone.HasValue && skill.AiPolicy!=ECrownSkillAiPolicy.ThrowAlly)continue;
                if(!GeneralCandidate(skill,row) ||
                    AvailableCells(state,unit,skill,out var range)!=null)continue;
                try
                {
                    if(row?.CoordinateAttacks==true && skill.AiPolicy==ECrownSkillAiPolicy.Spirits && !unit.Moved)
                    {
                        var gather=PlanSpiritsApproach(planner,unit,skill);
                        if(gather.HasValue)return gather;
                    }
                    if(row?.CoordinateAttacks==true && skill.AiPolicy==ECrownSkillAiPolicy.ThrowAlly)
                    {
                        if(closest>CrownSkillRelocationRules.Range(skill)+1+(unit.Moved?0:CrownBoardRules.MovementRemaining(unit)))continue;
                        var assist=PlanWolfThrow(planner,unit,skill,stone.HasValue);
                        if(assist.HasValue)return assist;
                        continue;
                    }
                    if(row?.CoordinateAttacks==true && skill.AiPolicy==ECrownSkillAiPolicy.ScatterShot)
                    {
                        if(closest<=range.MaximumRange+(unit.Moved?0:CrownBoardRules.MovementRemaining(unit)))
                        {
                            var shot=PlanShotgun(planner,unit,skill);
                            if(shot.HasValue)return shot;
                        }
                        continue;
                    }
                    if(row?.CoordinateAttacks==true && (skill.AiPolicy is ECrownSkillAiPolicy.Hunt or ECrownSkillAiPolicy.Pounce))
                    {
                        if(closest<=range.MaximumRange+(unit.Moved?0:CrownBoardRules.MovementRemaining(unit)))
                        {
                            var leap=PlanLeap(planner,unit,skill);
                            if(leap.HasValue)return leap;
                        }
                        continue;
                    }
                    if((skill.AiPolicy is ECrownSkillAiPolicy.Charge or ECrownSkillAiPolicy.ContactCharge) && row?.CoordinateAttacks==true && !unit.Moved &&
                        closest<=CrownBoardRules.MovementRemaining(unit)+skill.CastCellBlackboard.GetDouble("Range"))
                    {
                        var approach=PlanChargeApproach(planner,unit,skill);
                        if(approach.HasValue)return approach;
                    }
                    if(skill.AiPolicy==ECrownSkillAiPolicy.Prayer && row?.CoordinateAttacks==true)
                    {
                        var prayer=PlanPrayer(planner,unit,range,ref high);
                        if(prayer.HasValue)best=prayer;
                        continue;
                    }
                    if(row?.CoordinateAttacks==true && skill.AiPolicy==ECrownSkillAiPolicy.PowerStrike)
                    {
                        if(closest<=1+(unit.Moved?0:CrownBoardRules.MovementRemaining(unit)))
                        {
                            var strike=PlanPowerStrike(planner,unit,skill);
                            if(strike.HasValue)return strike;
                        }
                        continue;
                    }
                    if(skill.AiPolicy is ECrownSkillAiPolicy.FrostBreath or ECrownSkillAiPolicy.HornToss)
                    {
                        if(closest<=range.MaximumRange+(unit.Moved?0:CrownBoardRules.MovementRemaining(unit)))
                        {
                            var plan=PlanFieldArea(planner,unit,range);
                            if(plan.HasValue)return plan;
                        }
                        continue;
                    }
                    // An orb spends the priest's attack and detonates two turns later.
                    if(skill.AiPolicy==ECrownSkillAiPolicy.ChaosOrb && row?.CoordinateAttacks==true)
                    {
                        using var reachable=ObjectPool<CrownReachableSearch>.Alloc();
                        high=Math.Max(high,FieldDirectAttackValue(state,unit,reachable));
                    }
                    void Consider(CrownCell cell,CrownUnitState target)
                    {
                        var query=QueryCells(state,unit,skill,cell,range:range);
                        try
                        {
                            if(TargetError(query,target)!=null)return;
                            if(skill.AiPolicy==ECrownSkillAiPolicy.Charge && !ChargeLandingAllowed(query))return;
                            var destination=cell;
                            double score=skill.AiPolicy==ECrownSkillAiPolicy.ThrowAlly ? ThrowValue(planner,unit,skill,target,out destination)
                                :skill.AiPolicy==ECrownSkillAiPolicy.ContactCharge && row?.CoordinateAttacks==true ? ContactValue(planner,unit,query)
                                :skill.AiPolicy==ECrownSkillAiPolicy.Charge && row?.CoordinateAttacks==true ? ChargeValue(query)
                                :skill.AiPolicy==ECrownSkillAiPolicy.Ward && row?.CoordinateAttacks==true ? WardValue(planner,unit,target,skill)
                                :skill.AiPolicy==ECrownSkillAiPolicy.Spirits ? SpiritsValue(planner,unit,skill)
                                :skill.AiPolicy==ECrownSkillAiPolicy.Outpost && row?.CoordinateAttacks==true ? OutpostValue(planner,cell)
                                :CastValue(state,unit,skill,query,target,closest,row?.CoordinateAttacks==true);
                            if(score<=high)return;
                            high=score;
                            best=new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,
                                Unit=unit.Id,Target=target?.Id??-1,Destination=destination};
                        }
                        finally{query.CollectToPool();}
                    }
                    if(skill.CastMode!=ECrownSkillCastMode.Default || range.TargetType==ECrownSkillTarget.Instant)
                        Consider(unit.Cell,skill.CastMode==ECrownSkillCastMode.Self?unit:null);
                    else foreach(var cell in range.Cells)
                    {
                        if(range.FilterAiCells && !range.AiCells.Contains(cell))continue;
                        var target=CrownBoardRules.UnitAt(state,cell);
                        if(target==null && (range.TargetType is ECrownSkillTarget.Enemy or ECrownSkillTarget.Friendly))continue;
                        Consider(cell,target);
                    }
                }
                finally{range.CollectToPool();}
            }
            return best??stone;
        }

        internal static CrownSkillCsvData SergeantSplash(CrownUnitState unit)
        {
            foreach(var passive in unit.PassiveSkills)
                if(passive.Skill.PassiveBlackboard.GetString("EffectTask")=="CrownDamageSplash" &&
                    (passive.Skill.PassiveBlackboard.GetLong("UseAttackArea")!=0 ||
                     passive.Skill.PassiveBlackboard.GetLong("BehindPrimary")!=0 ||
                     passive.Skill.PassiveBlackboard.GetLong("FanBehindPrimary")!=0) &&
                    MatchesModel(unit,passive.Skill))return passive.Skill;
            return null;
        }

        // Secondary hits share the primary roll and its tag bonus, then use each victim's armor.
        internal static double SecondaryDamage(TaskContextCrownAi planner,CrownAttackProfile attack,
            CrownUnitState target,CrownUnitFootprint area,CrownSkillCsvData passive)
        {
            decimal amount=((attack.Minimum+(decimal)attack.Maximum)/2+CrownAttackRules.Bonus(attack,CrownBoardRules.UnitData(target)))*
                (decimal)passive.PassiveBlackboard.GetDouble("Multiplier");
            double total=0;
            foreach(var enemy in planner.Enemies)
            {
                if(enemy.Id==target.Id || enemy.Hp<=0 || !enemy.Footprint.Overlaps(area))continue;
                int reduction=enemy.SourceReduction(attack.EffectiveTags);
                total+=Math.Min(enemy.Hp+enemy.Shield,(int)CrownCombatRules.MitigatedAmount(amount,enemy.EffectiveArmor,reduction));
            }
            return total;
        }

        private static CrownAction? PlanShotgun(TaskContextCrownAi planner,CrownUnitState unit,CrownSkillCsvData skill)
        {
            var state=planner.State;
            var spread=SergeantSplash(unit);
            var snapshot=ObjectPool<CrownCombatRules.PreviewSnapshot>.Alloc();
            try
            {
                snapshot.Read(state);
                var preview=snapshot.State;
                var actor=preview.Units.Find(u=>u.Id==unit.Id);
                var attack=new CrownAttackProfile(CrownBoardRules.UnitData(actor),skill.AttackId);
                CrownCell origin=unit.Cell,aim=default;
                int victim=-1;
                double best=double.NegativeInfinity;
                using var reachableCells=CrownBoardRules.ReachableCells(state,unit,movementBudget:unit.Moved?0:(int?)null);
                foreach(var pair in reachableCells)
                {
                    if(CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                    actor.Cell=pair.Key;
                    var body=CrownBoardRules.Footprint(actor);
                    foreach(var enemy in planner.Enemies)
                    {
                        if(enemy.Hp<=0 || body.DistanceTo(enemy.Footprint)!=1)continue;
                        var cell=CrownSkillAreaRules.NearestCell(body,enemy.Footprint);
                        var target=CrownBoardRules.UnitAt(preview,cell);
                        if(target==null || Error(preview,actor,skill,target,cell)!=null)continue;
                        var area=CrownSkillAreaRules.BehindPrimary(actor.Cell,enemy.Footprint,cell,true);
                        double splash=spread==null?0:SecondaryDamage(planner,attack,target,area,spread);
                        var hit=CrownAttackData.CreateForTarget(preview,actor,target,attack);
                        try
                        {
                            int shield=target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                            double kill=CrownCombatRules.KillProbability(hit.Minimum,hit.Maximum,1,target.Hp,shield,
                                hit.Bonus,hit.Armor,0,hit.Reduction,hit.RollInfo.Mode);
                            // A kill also shortens the cooldown with blunderbuss. Prefer a covered firing cell.
                            double score=Math.Min(target.Hp+shield,hit.ExpectedDamage)+2*splash+
                                (FindPolicy(unit,ECrownSkillAiPolicy.Blunderbuss)!=null?26:14)*kill-pair.Value*.5;
                            score+=2*CrownBoardRules.TerrainArmor(state,unit,pair.Key);
                            foreach(var foe in planner.Enemies)
                                if(foe.Hp>0 && foe.Id!=target.Id && body.DistanceTo(foe.Footprint)==1)
                                    score-=Math.Min(10,foe.Attack*.4);
                            if(score<=best)continue;
                            best=score;origin=actor.Cell;aim=cell;victim=target.Id;
                        }
                        finally{hit.Release();}
                    }
                }
                if(victim<0)return null;
                if(origin.Equals(unit.Cell))
                    return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Unit=unit.Id,Target=victim,
                        Player=unit.Owner,Revision=state.Revision,Destination=aim};
                var path=CrownBoardRules.Path(state,unit,origin);
                if(path==null || CrownBoardRules.ValidatePath(state,unit,path,origin)!=null)return null;
                return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=origin,Path=path};
            }
            finally{snapshot.CollectToPool();}
        }

        private static CrownAiPressure IncomingAt(TaskContextCrownAi planner,CrownUnitState ally,CrownCell cell)
        {
            var state=planner.State;
            var stats=CrownBoardRules.UnitData(ally);
            var body=CrownBoardRules.Footprint(ally,cell);
            int armor=CrownCombatRules.Armor(state,ally,cell);
            var incoming=new CrownAiPressure();
            foreach(var foe in planner.Enemies)
            {
                int gap=body.DistanceTo(foe.Footprint);
                if(foe.Hp<=0 || gap>foe.MaxRange+foe.Move)continue;
                var enemy=CrownBoardRules.UnitAt(state,foe.Footprint.Anchor);
                if(enemy==null || CrownBuffRules.IsFrozen(enemy) || CrownBuffRules.IsStunned(enemy))continue;
                int damage=CrownAiObservation.ExpectedGroupDamage(foe,stats,armor,0,ally.Hp,out var tags);
                incoming.Add(damage*(gap<=foe.MaxRange?1:.35),tags);
            }
            return incoming;
        }

        // Prayer resolves on the following own turn. Prefer a settled recipient and
        // a protected channeling cell. A move is followed by the usual fresh query.
        private static CrownAction? PlanPrayer(TaskContextCrownAi planner,CrownUnitState caster,TaskContextCrownSkill range,ref double high)
        {
            var state=planner.State;
            var skill=range.Skill;
            var origin=caster.Cell;
            CrownUnitState recipient=null;
            double best=high;
            using var reachable=ObjectPool<CrownReachableSearch>.Alloc();
            double Danger(CrownUnitState ally,CrownCell cell)
            {
                var incoming=IncomingAt(planner,ally,cell);
                return incoming.Total/Math.Max(1,ally.Hp+incoming.Protection(ally));
            }
            foreach(var target in planner.TeamSupport)
            {
                if(target.Hp<=0 || CrownHealingRules.Distance(caster,caster.Cell,target)>range.MaximumRange+
                    (caster.Moved?0:CrownBoardRules.MovementRemaining(caster)))continue;
                double value=CastValue(state,caster,skill,range,target,0,true);
                if(value<=best)continue;
                bool mobile=target!=caster && !target.Moved && !target.Acted && !CrownChannelRules.BlocksActions(target);
                if(target!=caster)value/=1+Math.Max(0,Danger(target,target.Cell)-.6);
                if(value<=best)continue;
                if(reachable.Count==0)CrownBoardRules.FillReachable(reachable,state,caster,movementBudget:caster.Moved?0:(int?)null);
                foreach(var pair in reachable)
                {
                    int gap=CrownHealingRules.Distance(caster,pair.Key,target);
                    if(gap>range.MaximumRange || CrownBoardRules.Occupant(state,caster,pair.Key)!=null)continue;
                    double score=value*(mobile ? .8-.1*gap : 1)-.65*pair.Value;
                    if(score<=best)continue;
                    score/=1+Danger(caster,pair.Key);
                    if(score<=best || pair.Key.Equals(caster.Cell) && Error(state,caster,skill,target,
                        CrownSkillAreaRules.NearestCell(CrownBoardRules.Footprint(caster),CrownBoardRules.Footprint(target)))!=null)continue;
                    best=score;origin=pair.Key;recipient=target;
                }
            }
            if(recipient==null || best<6)return null;
            var path=origin.Equals(caster.Cell)?null:CrownBoardRules.Path(state,caster,origin);
            if(!origin.Equals(caster.Cell) && (path==null || CrownBoardRules.ValidatePath(state,caster,path,origin)!=null))return null;
            high=best;
            if(path!=null)return new CrownAction{Kind=CrownActionKind.Wait,Player=caster.Owner,Revision=state.Revision,
                Unit=caster.Id,Destination=origin,Path=path};
            return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Unit=caster.Id,Player=caster.Owner,
                Revision=state.Revision,Target=recipient.Id,Destination=CrownSkillAreaRules.NearestCell(
                    CrownBoardRules.Footprint(caster),CrownBoardRules.Footprint(recipient))};
        }

        // A ready bow or musket keeps its range. Melee troops can approach and recheck the cast after moving.
        private static CrownAction? PlanPowerStrike(TaskContextCrownAi planner,CrownUnitState unit,CrownSkillCsvData skill)
        {
            var state=planner.State;
            var attack=new CrownAttackProfile(CrownBoardRules.UnitData(unit),skill.AttackId);
            bool ranged=CrownAttackRules.Available(state,unit,2,scatter:false).HasValue;
            var origin=unit.Cell;
            CrownUnitState victim=null;
            double best=0;
            using var reachableCells=CrownBoardRules.ReachableCells(state,unit,movementBudget:unit.Moved || ranged?0:(int?)null);
            foreach(var pair in reachableCells)
            {
                if(CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                var body=CrownBoardRules.Footprint(unit,pair.Key);
                int neighbors=0;
                foreach(var foe in planner.Enemies)
                    if(foe.Hp>0 && body.DistanceTo(foe.Footprint)==1)neighbors++;
                foreach(var foe in planner.Enemies)
                {
                    if(foe.Hp<=0 || body.DistanceTo(foe.Footprint)!=1)continue;
                    var target=CrownBoardRules.UnitAt(state,foe.Footprint.Anchor);
                    if(target==null || CrownCombatRules.AttackTargetProblem(state,unit,target)!=null)continue;
                    var hit=CrownAttackData.CreateForTarget(state,unit,target,attack,origin:pair.Key);
                    try
                    {
                        int shield=target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                        double kill=SingleHitKillProbability(hit,target);
                        double value=Math.Min(target.Hp+shield,hit.ExpectedDamage)+30*kill+
                            2*CrownBoardRules.TerrainArmor(state,unit,pair.Key)-5*(neighbors-1)-pair.Value-(ranged?8:0);
                        if(CrownBuffRules.IsFrozen(target) || CrownBuffRules.IsStunned(target))value-=16;
                        if(value<=best)continue;
                        best=value;origin=pair.Key;victim=target;
                    }
                    finally{hit.Release();}
                }
            }
            if(victim==null)return null;
            if(origin.Equals(unit.Cell))
            {
                var aim=CrownSkillAreaRules.NearestCell(CrownBoardRules.Footprint(unit),CrownBoardRules.Footprint(victim));
                if(Error(state,unit,skill,victim,aim)!=null)return null;
                return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=aim,Target=victim.Id};
            }
            var path=CrownBoardRules.Path(state,unit,origin);
            if(path==null || CrownBoardRules.ValidatePath(state,unit,path,origin)!=null)return null;
            return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,
                Unit=unit.Id,Destination=origin,Path=path};
        }

        // Contact exchanges include allies and even a defeated opponent's committed reply.
        private static double ContactValue(TaskContextCrownAi planner,CrownUnitState unit,TaskContextCrownSkill query)
        {
            var state=query.State;
            var attack=CrownAttackRules.Available(state,unit,1,scatter:false);
            if(!attack.HasValue)return 0;
            bool OnRoute(CrownUnitFootprint footprint)
            {
                foreach(var cell in query.HintCells)if(footprint.Contains(cell))return true;
                return false;
            }
            foreach(var ally in planner.TeamSupport)
                if(ally.Id!=unit.Id && ally.Hp>0 && OnRoute(CrownBoardRules.Footprint(ally)))return 0;
            double value=0,loss=0;
            int contacts=0;
            var end=unit.Cell;
            foreach(var cell in query.HintCells)
                if(CrownBoardRules.Occupant(state,unit,cell)==null && end.Distance(unit.Cell)<cell.Distance(unit.Cell))end=cell;
            double danger=0;
            foreach(var foe in planner.Enemies)
            {
                if(foe.Hp<=0)continue;
                var target=CrownBoardRules.UnitAt(state,foe.Footprint.Anchor);
                if(target==null)continue;
                double survival=1;
                if(OnRoute(foe.Footprint))
                {
                    contacts++;
                    var hit=CrownAttackData.CreateForTarget(state,unit,target,attack.Value);
                    try
                    {
                        int hp=target.Hp+target.Shield+CrownTemporaryShieldRules.Available(target,attack.Value.EffectiveTags);
                        double kill=SingleHitKillProbability(hit,target);
                        survival-=kill;
                        value+=Math.Min(hp,hit.ExpectedDamage)+22*kill;
                    }
                    finally{hit.Release();}
                    // Contact uses the defender's melee weapon before trying a ranged fallback.
                    var reply=CrownAttackRules.Available(state,target,1,scatter:false)
                        ??CrownAttackRules.Available(state,target,foe.MinRange,scatter:false);
                    if(reply.HasValue)
                    {
                        var counter=CrownAttackData.CreateForTarget(state,target,unit,reply.Value);
                        try{loss+=counter.ExpectedDamage*counter.Strikes;}
                        finally{counter.Release();}
                    }
                }
                int gap=foe.Footprint.DistanceTo(end);
                if(gap<=foe.MaxRange+foe.Move && !CrownBuffRules.IsFrozen(target) && !CrownBuffRules.IsStunned(target))
                    danger+=survival*CrownAiObservation.ExpectedGroupDamage(foe,attack.Value.Unit,
                        CrownCombatRules.Armor(state,unit,end),0,unit.Hp)*(gap<=foe.MaxRange?1:.35);
            }
            int durability=unit.Hp+unit.Shield+unit.TemporaryShield;
            if(contacts==0 || loss>=durability)return 0;
            return value-loss-.3*danger-.55*Math.Max(0,danger+loss-durability)-(contacts==1?14:0);
        }

        // Poison bypasses armor and ticks at the victim's turn start. Only count the
        // incremental layers, discounting the second tick and crediting expiring refreshes.
        internal static double PoisonValue(CrownUnitState actor,CrownUnitState target)
        {
            foreach(var passive in actor.PassiveSkills)
            {
                if(passive.Skill.AiPolicy!=ECrownSkillAiPolicy.Poison || !MatchesModel(actor,passive.Skill))continue;
                var inputs=passive.Skill.PassiveBlackboard;
                int amount=CrownAttributeRules.ForUnit(actor).Attribute(ECrownAttribute.PoisonDamage)
                    .Value(1,baseValue:checked((int)inputs.GetLong("Amount")));
                int room=checked((int)inputs.GetLong("MaxLayers")),expiring=0,pending=0;
                foreach(var layer in target.Buffs)
                {
                    if(layer.Kind!=CrownBuffKind.Poisoned)continue;
                    room--;
                    pending+=layer.EffectAmount;
                    if(layer.Stacks==1)expiring++;
                }
                int strikes=CrownBoardRules.UnitData(actor).Strikes;
                int added=Math.Clamp(room,0,strikes);
                int refreshed=Math.Min(expiring,strikes-added);
                double gain=amount*(added+.4*(added+refreshed));
                return Math.Min(Math.Max(0,target.Hp-pending),gain);
            }
            return 0;
        }

        private static double SpiritsBenefit(TaskContextCrownAi planner,CrownUnitState ally,int amount,bool dispel)
        {
            var incoming=IncomingAt(planner,ally,ally.Cell);
            if(incoming.Total<=0)return 0;
            double exposed=Math.Max(0,incoming.Total-incoming.Protection(ally));
            double saved=Math.Min(amount,Math.Min(ally.Hp,exposed));
            if(exposed>=ally.Hp && exposed-amount<ally.Hp)saved+=10;
            if(dispel && CrownBuffRules.IsFatigued(ally))saved+=10;
            return saved;
        }

        private static double SpiritsValue(TaskContextCrownAi planner,CrownUnitState caster,CrownSkillCsvData skill)
        {
            bool dispel=CrownTechnologyRules.HasCapability(planner.State,caster,"BarrierDispelFatigue");
            int amount=checked((int)skill.EffectBlackboard.GetLong("Amount"));
            long radius=skill.EffectBlackboard.GetLong("AreaRadius");
            double value=0;
            foreach(var ally in planner.TeamSupport)
                if(ally.Hp>0 && CrownBoardRules.Distance(caster,caster.Cell,ally)<=radius)
                    value+=SpiritsBenefit(planner,ally,amount,dispel);
            return value;
        }

        private static CrownAction? PlanSpiritsApproach(TaskContextCrownAi planner,CrownUnitState caster,CrownSkillCsvData skill)
        {
            var state=planner.State;
            int radius=checked((int)skill.EffectBlackboard.GetLong("AreaRadius"));
            bool dispel=CrownTechnologyRules.HasCapability(state,caster,"BarrierDispelFatigue");
            int amount=checked((int)skill.EffectBlackboard.GetLong("Amount"));
            using var lease=UnityEngine.Pool.ListPool<(CrownUnitFootprint body,double value)>.Get(out var recipients);
            foreach(var ally in planner.TeamSupport)
            {
                if(ally==caster || ally.Hp<=0)continue;
                var body=CrownBoardRules.Footprint(ally);
                double value=SpiritsBenefit(planner,ally,amount,dispel);
                if(value>0)recipients.Add((body,value));
            }
            if(recipients.Count<2)return null;
            var origin=caster.Cell;
            double best=0,here=0;
            using var reachableCells=CrownBoardRules.ReachableCells(state,caster);
            foreach(var pair in reachableCells)
            {
                if(CrownBoardRules.Occupant(state,caster,pair.Key)!=null)continue;
                var body=CrownBoardRules.Footprint(caster,pair.Key);
                double value=0;
                foreach(var ally in recipients)
                    if(body.DistanceTo(ally.body)<=radius)value+=ally.value;
                if(value==0)continue;
                value-=pair.Value;
                int adjacent=0;
                foreach(var foe in planner.Enemies)
                    if(foe.Hp>0 && body.DistanceTo(foe.Footprint)==1)adjacent++;
                // Preserve the innkeeper's own attack when one is available.
                if(adjacent>0)value+=24-6*(adjacent-1);
                if(pair.Key.Equals(caster.Cell))here=value;
                if(value>best){best=value;origin=pair.Key;}
            }
            if(origin.Equals(caster.Cell) || best<here+8)return null;
            var path=CrownBoardRules.Path(state,caster,origin);
            if(path==null || CrownBoardRules.ValidatePath(state,caster,path,origin)!=null)return null;
            return new CrownAction{Kind=CrownActionKind.Wait,Player=caster.Owner,Revision=state.Revision,
                Unit=caster.Id,Destination=origin,Path=path};
        }

        private static double PotionFatigue(CrownBattleState state,CrownUnitState target,bool enemy)
        {
            if(CrownBuffRules.IsFatigued(target))return 0;
            var defender=CrownBoardRules.UnitData(target);
            bool losesDodge=defender.HasDodge &&
                defender.CombatAttribute(ECrownAttribute.DodgeAttackRounds)<=CrownBuffRules.FatigueAttackRounds;
            // Fatigue clears at the start of the recipient's turn. Enemy targets
            // need an allied follow-up now. Friends remain vulnerable next turn.
            double score=0;
            foreach(var attacker in state.Units)
            {
                if(attacker.Hp<=0 || !CrownTeamRules.IsEnemy(state,target.Owner,attacker.Owner) ||
                    CrownBuffRules.IsFrozen(attacker) || CrownBuffRules.IsStunned(attacker) ||
                    enemy && (attacker.Acted || attacker.Owner!=state.CurrentPlayer))continue;
                var stats=CrownBoardRules.UnitData(attacker);
                int move=enemy?(attacker.Moved?0:CrownBoardRules.MovementRemaining(attacker)):stats.Move;
                int distance=CrownBoardRules.Distance(attacker,attacker.Cell,target);
                // The potion bypasses construct immunity and raises the received-round
                // count to the fatigue threshold, which may also end initial dodge.
                double gain=0;
                foreach(var id in stats.AttackIds)
                {
                    var attack=new CrownAttackProfile(stats,id);
                    if(attack.Definition.IsHealing || attack.Definition.SkillOnly ||
                        attack.MinRange>distance+move || distance>attack.MaxRange+move ||
                        enemy && attack.Definition.Reload && CrownBuffRules.CannotAttack(state,attacker))continue;
                    var hit=CrownAttackData.CreateForTarget(state,attacker,target,attack);
                    try
                    {
                        var roll=hit.RollInfo;
                        var improved=new CrownAttackRollInfo(roll.Advantage+1,roll.Disadvantage-(losesDodge?1:0)).Mode;
                        if(improved==roll.Mode)continue;
                        long life=(long)target.Hp+target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                        if(life<=(long)hit.DamageMinimum*hit.Strikes)continue;
                        int bonus=improved==CrownAttackRollMode.Advantage?
                            stats.CombatAttribute(ECrownAttribute.AdvantageDamage,attack.EffectiveTags):0;
                        if(hit.Minimum==hit.Maximum && bonus==0)continue;
                        gain=Math.Max(gain,(CrownAttackRules.InRange(distance,attack.MinRange,attack.MaxRange)?9:5)+bonus);
                    }
                    finally{hit.Release();}
                }
                score+=gain;
                if(score>=18)break;
            }
            return enemy?Math.Min(18,score):-Math.Max(6,score);
        }

        private static double PotionPower(CrownBattleState state,CrownUnitState recipient,bool enemy)
        {
            // The same area buff applies to both teams. Only our remaining attacks can benefit this turn.
            if(!enemy && recipient.Acted || CrownBuffRules.IsFrozen(recipient) || CrownBuffRules.IsStunned(recipient) ||
                CrownChannelRules.BlocksActions(recipient) || CrownSummonRules.ActionBlocked(recipient))return 0;
            var stats=CrownBoardRules.UnitData(recipient);
            if(stats.AttackIds.Length==0)return 0;
            int movement=enemy?stats.Move:recipient.Moved?0:CrownBoardRules.MovementRemaining(recipient);
            foreach(var other in state.Units)
                if(other.Hp>0 && CrownTeamRules.IsEnemy(state,recipient.Owner,other.Owner) &&
                    CrownBoardRules.Distance(recipient,recipient.Cell,other)<=movement+stats.MaxRange)
                    return (enemy?-1:1)*stats.DamageMax*stats.Strikes;
            return 0;
        }

        private static double WardValue(TaskContextCrownAi planner,CrownUnitState caster,CrownUnitState target,CrownSkillCsvData skill)
        {
            var state=planner.State;
            if(target==null || target==caster || CrownBuffRules.SkillStatusTurns(state,target,skill.Id)>0)return 0;
            var body=CrownBoardRules.Footprint(target);
            var stats=CrownBoardRules.UnitData(target);
            int armor=CrownCombatRules.Armor(state,target);
            var incoming=new CrownAiPressure();
            var protectedIncoming=new CrownAiPressure();
            foreach(var foe in planner.Enemies)
            {
                int gap=body.DistanceTo(foe.Footprint);
                if(foe.Hp<=0 || gap>foe.Move+foe.MaxRange)continue;
                var attacker=CrownBoardRules.UnitAt(state,foe.Footprint.Anchor);
                if(attacker==null || CrownBuffRules.IsFrozen(attacker) || CrownBuffRules.IsStunned(attacker))continue;
                double weight=gap<=foe.MaxRange?1:.5;
                int damage=CrownAiObservation.ExpectedGroupDamage(foe,stats,armor,0,target.Hp,out var tags);
                // Ward grants five armor. Armor-piercing damage can make the actual saving much smaller.
                int guarded=CrownAiObservation.ExpectedGroupDamage(foe,stats,armor+5,0,target.Hp,out var guardedTags);
                incoming.Add(weight*damage,tags);
                protectedIncoming.Add(weight*guarded,guardedTags);
            }
            double exposed=Math.Max(0,incoming.Total-incoming.Protection(target));
            double guardedExposure=Math.Max(0,protectedIncoming.Total-protectedIncoming.Protection(target));
            double prevented=exposed-guardedExposure;
            if(prevented<=0)return 0;
            return 3*Math.Min(target.Hp,prevented)+.4*stats.Attack*stats.Strikes+
                (exposed>=target.Hp && guardedExposure<target.Hp?18:0);
        }

        private static int OutpostValue(TaskContextCrownAi planner,CrownCell cell)
        {
            int score=0;
            foreach(var foe in planner.Enemies)
            {
                int gap=foe.Footprint.DistanceTo(cell);
                if(foe.Hp<=0 || gap>3)continue;
                score+=gap==1?6:12;
                if(foe.Hp+foe.Shield<=Math.Max(1,10-foe.EffectiveArmor))score+=5;
                if(gap==1 && foe.MaxRange==1)score-=Math.Min(5,foe.Attack/4);
                if((foe.Tags&ECrownUnitTag.Flying)!=0)score+=4;
            }
            return score;
        }

        // Compare take-off cells on a copy. The movement and the cast are separate
        // commands, so an intervening change never commits an obsolete target.
        private static CrownAction? PlanLeap(TaskContextCrownAi planner,CrownUnitState unit,CrownSkillCsvData skill)
        {
            var state=planner.State;
            var snapshot=ObjectPool<CrownCombatRules.PreviewSnapshot>.Alloc();
            var threats=ObjectPool<CrownThreatMap>.Alloc();
            var scores=SimplePool<Dictionary<(int,CrownCell),double>>.Alloc();
            scores.Clear();
            try
            {
                snapshot.Read(state);
                var preview=snapshot.State;
                var actor=preview.Units.Find(u=>u.Id==unit.Id);
                var attack=new CrownAttackProfile(CrownBoardRules.UnitData(actor),skill.AttackId);
                bool hunt=skill.AiPolicy==ECrownSkillAiPolicy.Hunt;
                threats.Read(state,planner.Enemies);
                CrownCell origin=unit.Cell,aim=default;
                double best=0;
                int victim=-1;
                using var reachableCells=CrownBoardRules.ReachableCells(state,unit,movementBudget:unit.Moved?0:(int?)null);
                foreach(var pair in reachableCells)
                {
                    if(CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                    actor.Cell=pair.Key;
                    var range=QueryCells(preview,actor,skill,actor.Cell,false);
                    try
                    {
                        foreach(var cell in range.Cells)
                        {
                            var target=CrownBoardRules.UnitAt(preview,cell);
                            if(target==null || TaskOnceCrownAdjacentLanding.Find(range,target) is not CrownCell landing)continue;
                            // Several take-off cells can lead to exactly the same landing.
                            var key=(target.Id,landing);
                            if(!scores.TryGetValue(key,out double score))
                            {
                                var live=CrownBoardRules.UnitAt(state,cell);
                                score=LeapValue(planner,unit,attack,live,landing,hunt,threats,out double kill);
                                if(hunt && kill>=.4)
                                    score+=kill*HuntFollowUp(state,preview,actor,target,landing);
                                scores.Add(key,score);
                            }
                            score-=pair.Value;
                            if(score<=best)continue;
                            var query=QueryCells(preview,actor,skill,cell,range:range);
                            try{if(TargetError(query,target)!=null)continue;}
                            finally{query.CollectToPool();}
                            best=score;origin=pair.Key;aim=cell;victim=target.Id;
                        }
                    }
                    finally{range.CollectToPool();}
                }
                if(victim<0)return null;
                if(origin.Equals(unit.Cell))
                    return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Unit=unit.Id,Target=victim,
                        Player=unit.Owner,Revision=state.Revision,Destination=aim};
                var path=CrownBoardRules.Path(state,unit,origin);
                if(path==null || CrownBoardRules.ValidatePath(state,unit,path,origin)!=null)return null;
                return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=origin,Path=path};
            }
            finally{scores.Clear();scores.CollectToPool();snapshot.CollectToPool();threats.CollectToPool();}
        }

        // Only the isolated board loses the first victim. Score one ordinary
        // attack from the refreshed position, including the newly freed cells.
        private static double HuntFollowUp(CrownBattleState state,CrownBattleState preview,CrownUnitState actor,
            CrownUnitState victim,CrownCell landing)
        {
            var origin=actor.Cell;
            int hp=victim.Hp;
            try
            {
                actor.Cell=landing;
                victim.Hp=0;
                var stats=CrownBoardRules.UnitData(actor);
                int movement=CrownBoardRules.MovementTotal(actor);
                using var reachable=CrownBoardRules.ReachableCells(preview,actor,movementBudget:movement);
                var attack=new CrownAttackProfile(stats,stats.AttackIds[0]);
                double best=0;
                foreach(var target in state.Units)
                {
                    if(target.Id==victim.Id || target.Hp<=0 || !CrownTeamRules.IsEnemy(state,actor.Owner,target.Owner) ||
                        CrownBoardRules.Distance(actor,landing,target)>movement+attack.MaxRange)continue;
                    var enemy=CrownBoardRules.UnitData(target);
                    foreach(var cell in reachable.Keys)
                    {
                        if(CrownBoardRules.Distance(actor,cell,target)>attack.MaxRange ||
                            CrownBoardRules.Occupant(preview,actor,cell)!=null ||
                            CrownCombatRules.AttackProblem(state,actor,cell,target,attack.Definition.Id,out _)!=null)continue;
                        var hit=CrownAttackData.CreateForTarget(state,actor,target,attack,origin:cell);
                        try
                        {
                            double kill=SingleHitKillProbability(hit,target);
                            int hpLeft=target.Hp+target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                            double value=110*kill+Math.Min(hpLeft,hit.ExpectedDamage)
                                -MeleeCounterCost(state,actor,target,cell,kill);
                            if(enemy.MaxRange>1)value+=15+15*kill;
                            if(hit.TargetFromBehindFact)value+=6;
                            best=Math.Max(best,value);
                        }
                        finally{hit.Release();}
                    }
                }
                return best;
            }
            finally{actor.Cell=origin;victim.Hp=hp;}
        }

        private static double SingleHitKillProbability(CrownAttackData hit,CrownUnitState target)
        {
            int shield=target.Shield+CrownTemporaryShieldRules.Available(target,hit.Profile.EffectiveTags);
            return CrownCombatRules.KillProbability(hit.Minimum,hit.Maximum,1,target.Hp,shield,
                hit.Bonus,hit.Armor,0,hit.Reduction,hit.RollInfo.Mode);
        }

        // A surviving defender can counter immediately, even when the landing is safe next turn.
        private static double MeleeCounterCost(CrownBattleState state,CrownUnitState unit,CrownUnitState target,
            CrownCell landing,double kill)
        {
            if(kill>=1)return 0;
            var counter=CrownAttackRules.Available(state,target,1,counter:true,scatter:false);
            if(!counter.HasValue)return 0;
            var reply=counter.Value;
            var hit=CrownAttackData.Create(reply,CrownBoardRules.UnitData(unit),CrownCombatRules.Armor(state,unit,landing),
                targetTerrainMask:CrownAttackData.TerrainMask(state,unit,landing),targetHp:unit.Hp,counter:true);
            try
            {
                int shield=unit.Shield+CrownTemporaryShieldRules.Available(unit,reply.EffectiveTags);
                int reduction=reply.Unit.CounterDamageReduction;
                int loss=CrownCombatRules.ExpectedDamage(hit.Minimum,hit.Maximum,hit.Bonus,hit.Armor,
                    reduction,hit.Reduction,hit.RollInfo.Mode,hit.Strikes);
                double fatal=CrownCombatRules.KillProbability(hit.Minimum,hit.Maximum,hit.Strikes,unit.Hp,shield,
                    hit.Bonus,hit.Armor,reduction,hit.Reduction,hit.RollInfo.Mode);
                return (1-kill)*(Math.Min(unit.Hp+shield,loss)+65*fatal);
            }
            finally{hit.Release();}
        }

        private static double LeapValue(TaskContextCrownAi planner,CrownUnitState unit,CrownAttackProfile attack,
            CrownUnitState target,CrownCell landing,bool hunt,CrownThreatMap threats,out double kill)
        {
            var state=planner.State;
            var hit=CrownAttackData.CreateForTarget(state,unit,target,attack,origin:landing);
            try
            {
                int shield=target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                kill=SingleHitKillProbability(hit,target);
                // A normal attack preserves SP for a later refresh.
                if(hunt && kill<.4)return 0;
                var body=CrownBoardRules.Footprint(unit,landing);
                int armor=CrownCombatRules.Armor(state,unit,landing);
                var incoming=new CrownAiPressure();
                for(int row=0;row<planner.Enemies.Count;row++)
                {
                    var foe=planner.Enemies[row];
                    if(foe.Hp<=0 || !threats.Intersects(row,body))continue;
                    int damage=CrownAiObservation.ExpectedGroupDamage(foe,attack.Unit,armor,0,unit.Hp,out var tags);
                    incoming.Add(damage*(foe.Id==target.Id?1-kill:1),tags);
                }
                // A successful hunt allows immediate repositioning. Pounce does not.
                int support=0;
                foreach(var ally in planner.TeamSupport)
                    if(ally!=unit && ally.Hp>0 && body.DistanceTo(CrownBoardRules.Footprint(ally))<=2)support++;
                double risk=incoming.Total/Math.Max(1,unit.Hp+incoming.Protection(unit));
                if(hunt)risk*=1-.9*kill;
                var stats=CrownBoardRules.UnitData(target);
                return Math.Min(target.Hp+shield,hit.ExpectedDamage)+(hunt?135:55)*kill+
                    .6*stats.Attack*stats.Strikes-12*risk-12*Math.Max(0,risk-1)+
                    (hunt?1-kill:1)*(4*Math.Min(2,support)-(support==0?8*Math.Min(2,risk):0))+
                    (hunt && stats.MaxRange>1?35*kill:0)+(hunt && hit.TargetFromBehindFact?9:0);
            }
            finally{hit.Release();}
        }

        // Use the same score before and after moving. A move preserves the attack and
        // the next decision rechecks ownership, SP, cooldown, targets and occupied cells.
        private static CrownAction? PlanFieldArea(TaskContextCrownAi planner,CrownUnitState unit,TaskContextCrownSkill range)
        {
            var state=planner.State;
            var skill=range.Skill;
            bool toss=skill.AiPolicy==ECrownSkillAiPolicy.HornToss;
            int width=checked((int)skill.CastCellBlackboard.GetLong("AreaWidth"));
            var stats=CrownBoardRules.UnitData(unit);
            var attack=new CrownAttackProfile(stats,skill.PayloadId);
            var origin=unit.Cell;
            CrownCell aim=default;
            double best=0;
            var targets=toss?SimplePool<List<CrownSkillTossRules.Toss>>.Alloc():null;
            var approaches=toss?SimplePool<Dictionary<int,CrownReachableSearch>>.Alloc():null;
            var threats=toss?null:ObjectPool<CrownThreatMap>.Alloc();
            approaches?.Clear();
            try
            {
                if(!toss)threats.Read(state,planner.Enemies);
                using var reachable=CrownBoardRules.ReachableCells(state,unit,movementBudget:unit.Moved?0:(int?)null);
                foreach(var pair in reachable)
                {
                    if(CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                    var body=CrownBoardRules.Footprint(unit,pair.Key);
                    for(int side=0;side<4;side++)
                    {
                        var area=toss?CrownSkillTossRules.Grab(body,side,skill):CrownSkillAreaRules.Side(body,side,width,range.MaximumRange);
                        // A cell occupied by an enemy always identifies the intended side, including at map edges.
                        CrownCell? cell=null;
                        foreach(var e in planner.Enemies)
                        {
                            if(e.Hp<=0 || !area.Overlaps(e.Footprint))continue;
                            cell=new CrownCell(Math.Max(area.Anchor.X,e.Footprint.Anchor.X),Math.Max(area.Top,e.Footprint.Top));
                            break;
                        }
                        if(!cell.HasValue)continue;
                        double value;
                        if(toss)
                        {
                            if(CrownSkillTossRules.PlanFrom(state,unit,body,side,targets,skill)!=null)continue;
                            value=TossValue(planner,unit,body,attack,targets,approaches);
                        }
                        else value=BreathValue(planner,unit,body,attack,area,threats);
                        value-=pair.Value;
                        if(value<=best)continue;
                        best=value;origin=pair.Key;aim=cell.Value;
                    }
                }
                if(best<=0)return null;
                if(!origin.Equals(unit.Cell))
                {
                    var path=CrownBoardRules.Path(state,unit,origin);
                    if(path==null || CrownBoardRules.ValidatePath(state,unit,path,origin)!=null)return null;
                    return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,Unit=unit.Id,Destination=origin,Path=path};
                }
                var target=CrownBoardRules.UnitAt(state,aim);
                var query=QueryCells(state,unit,skill,aim,range:range);
                try{if(TargetError(query,target)!=null)return null;}
                finally{query.CollectToPool();}
                return new CrownAction{Kind=CrownActionKind.Skill,SkillId=skill.Id,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=aim,Target=target?.Id??-1};
            }
            finally
            {
                if(targets!=null){targets.Clear();targets.CollectToPool();}
                if(approaches!=null){foreach(var rangeCells in approaches.Values)rangeCells.Dispose();approaches.Clear();approaches.CollectToPool();}
                if(threats!=null)threats.CollectToPool();
            }
        }

        private static double BreathValue(TaskContextCrownAi planner,CrownUnitState unit,CrownUnitFootprint body,
            CrownAttackProfile attack,CrownUnitFootprint area,CrownThreatMap threats)
        {
            var state=planner.State;
            var stats=attack.Unit;
            int armor=CrownCombatRules.Armor(state,unit,body.Anchor),victims=0,support=0;
            double value=0;
            var incoming=new CrownAiPressure();
            foreach(var ally in planner.TeamSupport)
            {
                if(ally==unit || ally.Hp<=0)continue;
                var allyBody=CrownBoardRules.Footprint(ally);
                if(area.Overlaps(allyBody))return 0;
                if(body.DistanceTo(allyBody)<=3)support++;
            }
            for(int row=0;row<planner.Enemies.Count;row++)
            {
                var enemy=planner.Enemies[row];
                int gap=body.DistanceTo(enemy.Footprint);
                int reach=enemy.Move+enemy.MaxRange;
                bool hit=area.Overlaps(enemy.Footprint);
                if(enemy.Hp<=0 || !hit && !threats.Intersects(row,body))continue;
                var target=CrownBoardRules.UnitAt(state,enemy.Footprint.Anchor);
                if(target==null)continue;
                bool active=!CrownBuffRules.IsFrozen(target) && !CrownBuffRules.IsStunned(target);
                ECrownAttackTag tags=default;
                int threat=active?CrownAiObservation.ExpectedGroupDamage(enemy,stats,armor,0,unit.Hp,out tags):0;
                if(!hit)
                {
                    incoming.Add(threat*(gap<=enemy.MaxRange?1:gap==reach?.4:.75),tags);
                    continue;
                }
                var payload=CrownAttackData.CreateForTarget(state,unit,target,attack,origin:body.Anchor);
                try
                {
                    int hp=target.Hp+target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                    double kill=SingleHitKillProbability(payload,target);
                    value+=Math.Min(hp,payload.ExpectedDamage)+18*kill+
                        (active?(1-kill)*(12+threat):0);
                    victims++;
                }
                finally{payload.Release();}
            }
            double pressure=incoming.Total,durability=unit.Hp+incoming.Protection(unit);
            if(victims==0 || victims==1 && (planner.Enemies.Count>4 && unit.Hp>stats.Hp/2 && value<65 || pressure>durability*.2))return 0;
            // Keep enough health for another cast. A large area alone does not justify isolation.
            return value+20*(victims-1)+4*Math.Min(3,support)-.85*pressure-1.5*Math.Max(0,pressure-.8*durability);
        }

        private static double TossValue(TaskContextCrownAi planner,CrownUnitState caster,CrownUnitFootprint body,
            CrownAttackProfile impact,List<CrownSkillTossRules.Toss> targets,Dictionary<int,CrownReachableSearch> approaches)
        {
            var state=planner.State;
            foreach(var item in targets)
                if(!CrownTeamRules.IsEnemy(state,caster.Owner,item.Unit.Owner))return 0;

            // Keep a lethal spear strike or a wider sweep. Compare actual projected damage after armor.
            var spear=CrownAttackRules.Available(state,caster,1,scatter:false);
            if(!spear.HasValue)return 0;
            var primary=CrownAttackData.CreateForTarget(state,caster,targets[0].Unit,spear.Value,origin:body.Anchor);
            try
            {
                if(primary.Directional.TryResolve(body,CrownBoardRules.Footprint(targets[0].Unit),out var sweep,out _,out _))
                    foreach(var enemy in planner.Enemies)
                        if(enemy.Hp>0 && sweep.Overlaps(enemy.Footprint) && !targets.Exists(t=>t.Unit.Id==enemy.Id))return 0;
            }
            finally{primary.Release();}

            double value=0,focus=0;
            foreach(var item in targets)
            {
                var target=item.Unit;
                var landing=CrownBoardRules.Footprint(target,item.Landing);
                int hp=target.Hp+target.Shield+CrownTemporaryShieldRules.Available(target,impact.EffectiveTags);
                int armor=CrownCombatRules.Armor(state,target,item.Landing);
                var hit=CrownAttackData.Create(impact,CrownBoardRules.UnitData(target),armor,targetHp:target.Hp);
                int damage;
                try{damage=hit.ExpectedDamage;}
                finally{hit.Release();}
                var normal=CrownAttackData.CreateForTarget(state,caster,target,spear.Value,origin:body.Anchor);
                try
                {
                    if(normal.ExpectedDamage>=hp && damage<hp)return 0;
                    value+=Math.Min(hp,damage)-Math.Min(hp,normal.ExpectedDamage);
                }
                finally{normal.Release();}
                var counter=CrownAttackRules.Available(state,target,1,counter:true,scatter:false);
                if(counter.HasValue)
                {
                    var reply=CrownAttackData.Create(counter.Value,impact.Unit,CrownCombatRules.Armor(state,caster,body.Anchor),targetHp:caster.Hp,counter:true);
                    try
                    {
                        var amount=CrownCombatRules.CounterAmount(reply.ExpectedDamage,counter.Value.Unit,true);
                        value+=Math.Min(caster.Hp,(double)amount*reply.Strikes)*.65;
                    }
                    finally{reply.Release();}
                }
                if(damage>=hp)continue;

                int support=0,gained=0;
                double follow=0;
                foreach(var ally in planner.Friendly)
                {
                    if(ally==caster || ally.Acted || ally.Hp<=0 || CrownBuffRules.IsFrozen(ally) || CrownBuffRules.IsStunned(ally) ||
                        CrownChannelRules.BlocksActions(ally) || CrownSummonRules.ActionBlocked(ally))continue;
                    var stats=CrownBoardRules.UnitData(ally);
                    var current=CrownBoardRules.Footprint(ally);
                    int gap=current.DistanceTo(landing);
                    if(gap>stats.MaxRange+(ally.Moved?0:CrownBoardRules.MovementRemaining(ally)))continue;
                    var attack=CrownAttackRules.Available(state,ally,gap,scatter:false);
                    bool stationary=attack.HasValue;
                    if(!stationary && !ally.Moved)
                    {
                        if(!approaches.TryGetValue(ally.Id,out var cells))
                            approaches.Add(ally.Id,cells=CrownBoardRules.ReachableCells(state,ally));
                        foreach(var cell in cells.Keys)
                        {
                            var from=CrownBoardRules.Footprint(ally,cell);
                            if(body.Overlaps(from) || CrownBoardRules.Occupant(state,ally,cell)!=null)continue;
                            bool blocked=false;
                            foreach(var t in targets)
                                if(from.Overlaps(CrownBoardRules.Footprint(t.Unit,t.Landing))){blocked=true;break;}
                            if(blocked)continue;
                            attack=CrownAttackRules.Available(state,ally,from.DistanceTo(landing),scatter:false);
                            if(attack.HasValue)break;
                        }
                    }
                    if(!attack.HasValue)continue;
                    var shot=CrownAttackData.Create(attack.Value,CrownBoardRules.UnitData(target),armor,targetHp:target.Hp);
                    try{follow+=shot.ExpectedDamage*shot.Strikes*(stationary?1:.7);}
                    finally{shot.Release();}
                    support++;
                    if(!CrownAttackRules.Available(state,ally,current.DistanceTo(CrownBoardRules.Footprint(target)),scatter:false).HasValue)gained++;
                }
                // Reward a new finish or a crossfire. The same allies cannot spend their actions twice.
                if(gained>0 && (support>=2 || follow>=hp-damage))
                    focus=Math.Max(focus,Math.Min(hp-damage,follow)+Math.Min(3,gained)*8+(follow>=hp-damage?20:0));
            }
            return focus>0?focus+value:0;
        }

        // Preview each chain once per first target. A moving shaman may change its
        // own place in a healing chain, so do not bank on that hop or its successors.
        // Recheck the cast on arrival, after normal movement validation.
        private static CrownAction? ChainApproach(TaskContextCrownAi planner,CrownUnitState unit,CrownSkillCsvData skill,
            TaskContextCrownSkill range,CrownAttackProfile attack,double weight,ref double bestScore,CrownReachableSearch reachable)
        {
            var state=planner.State;
            int reach=CrownBoardRules.MovementRemaining(unit)+range.MaximumRange;
            var inputs=skill.PreviewTargetBlackboard;
            var spec=new CrownSkillChainSpec((int)inputs.GetLong("MaxTargets"),(int)inputs.GetLong("BounceRange"),
                (ECrownSkillChainPolicy)inputs.GetLong("Policy"));
            var steps=SimplePool<List<CrownSkillChainStep>>.Alloc();
            try
            {
                var destination=unit.Cell;
                double high=bestScore;
                foreach(var first in state.Units)
                {
                    if(!CrownSkillChainRules.Eligible(state,unit,first,spec,first:true))continue;
                    var footprint=CrownBoardRules.Footprint(first);
                    int distance=footprint.DistanceTo(unit.Cell);
                    if(distance<=range.MaximumRange || distance>reach)continue;
                    CrownSkillChainRules.Preview(state,unit,first,spec,steps);
                    double value=0;
                    foreach(var step in steps)
                    {
                        if(step.TargetId==unit.Id)break;
                        var recipient=CrownBoardRules.UnitAt(state,step.Footprint.Anchor);
                        value+=spec.Healing?CrownHealingRules.Expected(unit,recipient,skill.AttackId)
                            :FieldHitValue(state,unit,recipient,attack);
                    }
                    value*=weight;
                    if(value<=high)continue;
                    if(reachable.Count==0)CrownBoardRules.FillReachable(reachable,state,unit);
                    foreach(var pair in reachable)
                    {
                        int gap=footprint.DistanceTo(pair.Key);
                        if(gap<range.MinimumRange || gap>range.MaximumRange || CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                        double score=value-.3*pair.Value;
                        foreach(var foe in planner.Enemies)
                        {
                            if(foe.Hp<=0)continue;
                            int separation=foe.Footprint.DistanceTo(pair.Key);
                            if(separation<=1)score-=12;
                            else if(separation<=2)score-=2;
                        }
                        if(score<=high)continue;
                        high=score;destination=pair.Key;
                    }
                }
                if(destination.Equals(unit.Cell))return null;
                var path=CrownBoardRules.Path(state,unit,destination);
                if(path==null || CrownBoardRules.ValidatePath(state,unit,path,destination)!=null)return null;
                bestScore=high;
                return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=destination,Path=path};
            }
            finally{steps.Clear();steps.CollectToPool();}
        }

        private static double FieldHitValue(CrownBattleState state,CrownUnitState caster,CrownUnitState target,CrownAttackProfile attack,CrownCell? origin=null)
        {
            var hit=CrownAttackData.CreateForTarget(state,caster,target,attack,origin:origin);
            try
            {
                int shield=target.Shield+CrownTemporaryShieldRules.Available(target,attack.EffectiveTags);
                double kill=CrownCombatRules.KillProbability(hit.Minimum,hit.Maximum,1,target.Hp,shield,
                    hit.Bonus,hit.Armor,0,hit.Reduction,hit.RollInfo.Mode);
                return Math.Min(target.Hp+shield,hit.ExpectedDamage)+12*kill;
            }
            finally{hit.Release();}
        }

        private static double FieldDirectAttackValue(CrownBattleState state,CrownUnitState caster,CrownReachableSearch reachable)
        {
            double best=0;
            var stats=CrownBoardRules.UnitData(caster);
            int move=caster.Moved?0:CrownBoardRules.MovementRemaining(caster);
            foreach(var target in state.Units)
            {
                if(target.Hp<=0 || !CrownTeamRules.IsEnemy(state,caster.Owner,target.Owner))continue;
                int distance=CrownBoardRules.Distance(caster,caster.Cell,target);
                if(distance>move+stats.MaxRange)continue;
                if(CrownCombatRules.AttackProblem(state,caster,caster.Cell,target,null,out var attack)==null && attack.HasValue)
                {
                    best=Math.Max(best,FieldHitValue(state,caster,target,attack.Value));
                    if(attack.Value.MaxRange>1)continue;
                }
                // Both mages can retreat from staff range or step forward to cast a
                // normal ranged attack without spending their full skill reserve.
                if(move==0)continue;
                if(reachable.Count==0)CrownBoardRules.FillReachable(reachable,state,caster);
                int cost=int.MaxValue;
                var origin=caster.Cell;
                foreach(var pair in reachable)
                {
                    if(pair.Value>=cost || !CrownAttackRules.InRange(CrownBoardRules.Distance(caster,pair.Key,target),stats.MinRange,stats.MaxRange) ||
                        CrownBoardRules.Occupant(state,caster,pair.Key)!=null)continue;
                    cost=pair.Value;origin=pair.Key;
                }
                if(cost<int.MaxValue && CrownCombatRules.AttackProblem(state,caster,origin,target,null,out attack)==null && attack.HasValue)
                    best=Math.Max(best,FieldHitValue(state,caster,target,attack.Value,origin)-.3*cost);
            }
            return best;
        }

        private static double OrbValue(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,TaskContextCrownSkill query,bool coordinated)
        {
            var existing=CrownDelayedAreaRules.At(state,query.Cell);
            var spec=existing?.Spec??skill.DelayedArea;
            int level=existing==null?0:existing.Injections+1;
            int damage=spec.Damage+level*spec.DamageStep,healing=spec.Healing+level*spec.HealingStep;
            int delay=existing==null?spec.Delay:existing.ReadyOwnTurn-state.Armies[caster.Owner].Info.OwnTurn;
            double value=0;
            foreach(var other in state.Units)
            {
                if(!CrownDelayedAreaRules.Eligible(other))continue;
                bool enemy=CrownTeamRules.IsEnemy(state,caster.Owner,other.Owner);
                if(!enemy && other.Owner!=caster.Owner)continue;
                var body=CrownBoardRules.Footprint(other);
                bool hit=false;
                foreach(var cell in query.HintCells)if(body.Contains(cell)){hit=true;break;}
                if(!hit)continue;
                int cap=enemy?other.Hp+other.Shield:CrownBoardRules.UnitData(other).Hp-other.Hp;
                int gain=Math.Min(cap,enemy?damage:healing);
                // An injection earns only the additional effect on the original footprint.
                if(existing!=null)
                {
                    var old=spec.Stage(existing.Injections);
                    int dx=Math.Max(0,Math.Max(body.Anchor.X-query.Cell.X,query.Cell.X-body.Right));
                    int dy=Math.Max(0,Math.Max(body.Top-query.Cell.Y,query.Cell.Y-body.Bottom));
                    if((old.Square?Math.Max(dx,dy):dx+dy)<=old.Radius)
                        gain-=Math.Min(cap,enemy?existing.Damage:existing.Healing);
                }
                // Give a moving front less credit than a melee already tied down
                // next to an ally. Immediate attacks compete with this delayed value.
                double retention=body.Contains(query.Cell)?1:.8;
                if(coordinated && enemy && delay>0 && !CrownBuffRules.IsFrozen(other))
                {
                    var stats=CrownBoardRules.UnitData(other);
                    if(stats.Move>0)
                    {
                        bool engaged=false;
                        foreach(var ally in state.Units)
                            if(ally.Hp>0 && ally.Owner==caster.Owner && body.DistanceTo(CrownBoardRules.Footprint(ally))==1)
                            {engaged=true;break;}
                        if(!engaged && stats.MaxRange<=1)retention*=stats.Move>=5?.45:.65;
                    }
                }
                value+=gain*retention;
            }
            return value<5?0:value/(1+.25*delay);
        }

        private static CrownAction? PlanWolfThrow(TaskContextCrownAi planner,CrownUnitState unit,CrownSkillCsvData skill,bool hasStone)
        {
            var state=planner.State;
            int reach=1+(unit.Moved?0:CrownBoardRules.MovementRemaining(unit));
            bool nearby=false;
            foreach(var ally in planner.TeamSupport)
                if(ally!=unit && !ally.Acted && ally.Hp>0 && ally.Owner==unit.Owner && ally.Channel==null &&
                    CrownBoardRules.Distance(unit,unit.Cell,ally)<=reach &&
                    skill.AllowsRelocationModel(CrownBoardRules.UnitData(ally).VisualId))
                {nearby=true;break;}
            if(!nearby)return null;
            var snapshot=ObjectPool<CrownCombatRules.PreviewSnapshot>.Alloc();
            try
            {
                snapshot.Read(state);
                var preview=snapshot.State;
                var actor=preview.Units.Find(u=>u.Id==unit.Id);
                CrownCell origin=unit.Cell,landing=default;
                int recipient=-1;
                double best=hasStone?9:0;
                using var reachableCells=CrownBoardRules.ReachableCells(state,unit,movementBudget:unit.Moved?0:(int?)null);
                foreach(var pair in reachableCells)
                {
                    if(CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                    actor.Cell=pair.Key;
                    for(int i=0;i<preview.Units.Count;i++)
                    {
                        var ally=preview.Units[i];
                        if(ally==actor || ally.Hp<=0 || ally.Owner!=actor.Owner || ally.Acted || state.Units[i].Channel!=null ||
                            CrownBoardRules.Distance(actor,actor.Cell,ally)!=1 ||
                            Error(preview,actor,skill,ally,ally.Cell)!=null)continue;
                        double value=ThrowValue(planner,actor,skill,ally,out var cell,preview)-pair.Value;
                        if(value<=best)continue;
                        best=value;origin=pair.Key;landing=cell;recipient=ally.Id;
                    }
                }
                if(recipient<0)return null;
                if(origin.Equals(unit.Cell))
                    return new CrownAction{Kind=CrownActionKind.Skill,Player=unit.Owner,Revision=state.Revision,
                        Unit=unit.Id,SkillId=skill.Id,Target=recipient,Destination=landing};
                // Re-evaluate the ally, landing and shot after the move, on the live board.
                var path=CrownBoardRules.Path(state,unit,origin);
                if(path==null || CrownBoardRules.ValidatePath(state,unit,path,origin)!=null)return null;
                return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=origin,Path=path};
            }
            finally{snapshot.CollectToPool();}
        }

        private static double ThrowValue(TaskContextCrownAi planner,CrownUnitState caster,CrownSkillCsvData skill,
            CrownUnitState target,out CrownCell destination,CrownBattleState preview=null)
        {
            var state=preview??planner.State;
            destination=default;
            int damage=checked((int)skill.EffectBlackboard.GetLong("Damage"));
            if(target==null || target.Acted || target.Channel!=null || target.Hp<=damage*2 ||
                CrownBuffRules.IsFrozen(target) || CrownBuffRules.IsStunned(target) || CrownBuffRules.CannotAttack(state,target))return 0;
            var stats=CrownBoardRules.UnitData(target);
            if(!skill.AllowsRelocationModel(stats.VisualId))return 0;
            // Compare the best attack already in reach against the new follow-up.
            double baseline=0;
            foreach(var foe in planner.Enemies)
                if(foe.Hp>0 && foe.Footprint.DistanceTo(target.Cell)<=stats.MaxRange+
                    (target.Moved?0:CrownBoardRules.MovementRemaining(target)))
                    baseline=Math.Max(baseline,Math.Min(foe.Hp+foe.Shield,CrownAiObservation.ExpectedGroupDamage(stats,foe)));
            double best=0;
            // Only cells touching an enemy can produce the required impact and melee follow-up.
            int range=CrownSkillRelocationRules.Range(skill);
            var map=CrownBoardRules.Map(state);
            foreach(var victim in planner.Enemies)
            for(int i=0;i<victim.Footprint.Width*victim.Footprint.Height;i++)
            for(int direction=0;direction<4;direction++)
            {
                var cell=CrownBoardRules.Neighbor(victim.Footprint.CellAt(i),direction);
                if(victim.Hp<=0 || !map.InBounds(cell) || CrownBoardRules.Footprint(caster).DistanceTo(cell)>range ||
                    !CrownSkillRelocationRules.IsDestination(state,caster,target,cell,range,skill))continue;
                // The thrown ally also takes the impact. Reject collateral damage and exposed landings.
                int hits=0,impact=0;
                double follow=0,pressure=0;
                int armor=CrownCombatRules.Armor(state,target,cell);
                foreach(var foe in planner.Enemies)
                {
                    int gap=foe.Footprint.DistanceTo(cell);
                    if(foe.Hp<=0 || gap>Math.Max(stats.MaxRange,foe.MaxRange+foe.Move))continue;
                    bool adjacent=gap<=skill.EffectBlackboard.GetLong("Radius");
                    int remaining=foe.Hp+foe.Shield;
                    if(adjacent)
                    {
                        hits++;
                        impact+=Math.Min(damage,remaining);
                        remaining-=damage;
                        if(remaining<=0){impact+=12;continue;}
                    }
                    if(gap<=foe.MaxRange+foe.Move)
                        pressure+=CrownAiObservation.ExpectedGroupDamage(foe,stats,armor,0,target.Hp-damage)*(gap<=foe.MaxRange?1:.5);
                    var attack=CrownAttackRules.Available(state,target,gap,scatter:false);
                    if(attack.HasValue)
                    {
                        int expected=CrownAiObservation.ExpectedGroupDamage(stats,foe,attack.Value.Definition.Id);
                        follow=Math.Max(follow,Math.Min(remaining,expected)+(expected>=remaining?9:0));
                    }
                }
                if(hits==0 || follow<=0 || pressure>=target.Hp+target.Shield-damage)continue;
                bool collateral=false;
                foreach(var ally in planner.TeamSupport)
                    if(ally.Id!=target.Id && ally.Id!=caster.Id && ally.Hp>0 && CrownBoardRules.Footprint(ally).DistanceTo(cell)<=skill.EffectBlackboard.GetLong("Radius"))
                    {collateral=true;break;}
                if(collateral)continue;
                double value=follow-baseline+impact-damage-.5*pressure;
                if(value>best){destination=cell;best=value;}
            }
            return best;
        }

        // Compare lanes on an isolated board. Only the move is submitted here.
        // The next decision scans again from the actual cell before spending the attack.
        private static CrownAction? PlanChargeApproach(TaskContextCrownAi planner,CrownUnitState unit,CrownSkillCsvData skill)
        {
            var state=planner.State;
            var snapshot=ObjectPool<CrownCombatRules.PreviewSnapshot>.Alloc();
            try
            {
                snapshot.Read(state);
                var actor=snapshot.State.Units.Find(u=>u.Id==unit.Id);
                var destination=unit.Cell;
                double best=0,range=skill.CastCellBlackboard.GetDouble("Range");
                bool contact=skill.AiPolicy==ECrownSkillAiPolicy.ContactCharge;
                using var reachableCells=CrownBoardRules.ReachableCells(state,unit);
                foreach(var pair in reachableCells)
                {
                    if(CrownBoardRules.Occupant(state,unit,pair.Key)!=null)continue;
                    actor.Cell=pair.Key;
                    int directions=0;
                    foreach(var enemy in planner.Enemies)
                    {
                        if(enemy.Hp<=0 || enemy.Footprint.DistanceTo(actor.Cell)>range)continue;
                        var body=enemy.Footprint;
                        int dx=Math.Sign(Math.Clamp(actor.Cell.X,body.Anchor.X,body.Right)-actor.Cell.X);
                        int dy=Math.Sign(Math.Clamp(actor.Cell.Y,body.Top,body.Bottom)-actor.Cell.Y);
                        if(Math.Abs(dx)+Math.Abs(dy)!=1)continue;
                        // Several enemies can share a lane. The scan already covers the entire direction.
                        int direction=dx>0?1:dx<0?2:dy>0?4:8;
                        if((directions&direction)!=0)continue;
                        directions|=direction;
                        var aim=new CrownCell(actor.Cell.X+dx,actor.Cell.Y+dy);
                        var query=QueryCells(snapshot.State,actor,skill,aim);
                        try
                        {
                            if(query.Problem!=null)continue;
                            if(!contact && !ChargeLandingAllowed(query))continue;
                            double score=(contact?ContactValue(planner,actor,query):ChargeValue(query))-pair.Value;
                            if(score<=best)continue;
                            best=score;destination=actor.Cell;
                        }
                        finally{query.CollectToPool();}
                    }
                }
                if(destination.Equals(unit.Cell))return null;
                var path=CrownBoardRules.Path(state,unit,destination);
                if(path==null || CrownBoardRules.ValidatePath(state,unit,path,destination)!=null)return null;
                return new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,Revision=state.Revision,
                    Unit=unit.Id,Destination=destination,Path=path};
            }
            finally{snapshot.CollectToPool();}
        }

        // A straight terrain scan can end inside a fort whose defenses have recovered.
        // Match the displacement task's restriction before scoring either a cast or its approach.
        private static bool ChargeLandingAllowed(TaskContextCrownSkill query)
        {
            var end=new CrownCell((int)query.GetBlackBoardDoubleValue("Charge.EndX"),(int)query.GetBlackBoardDoubleValue("Charge.EndY"));
            return CrownBoardRules.SettlementEntryProblem(query.State,query.Unit.Owner,CrownBoardRules.Footprint(query.Unit,end))==null;
        }

        private static double ChargeValue(TaskContextCrownSkill query)
        {
            // The selected cell is a direction. Score the first collision reported by the skill scan.
            if(query.GetBlackBoardDoubleValue("Charge.HitEnemy")==0 ||
                query.GetBlackBoardDoubleValue("Charge.HitMatchesTags")!=0)return 0;
            var victim=CrownScanRules.Unit(query,query.GetBlackBoardDoubleValue("Charge.HitId"));
            if(victim==null || victim.Hp<=0)return 0;
            var effect=query.Skill.EffectBlackboard;
            var attacker=CrownBoardRules.UnitData(query.Unit);
            var attack=new CrownAttackProfile(attacker,CrownAttackProfile.ResolveAttackId(attacker,effect.GetString("ImpactAttackId")));
            var end=new CrownCell((int)query.GetBlackBoardDoubleValue("Charge.EndX"),(int)query.GetBlackBoardDoubleValue("Charge.EndY"));
            var payload=CrownAttackData.CreateForTarget(query.State,query.Unit,victim,attack,origin:end);
            try
            {
                // Scale the raw roll before armor. A mean just above remaining HP is not a guaranteed kill.
                decimal scale=(decimal)(1+query.GetBlackBoardDoubleValue("Charge.Distance")*effect.GetDouble("DamagePerCell"));
                int hp=victim.Hp+victim.Shield+CrownTemporaryShieldRules.Available(victim,attack.EffectiveTags);
                double total=0,lethal=0,weight=0;
                for(long roll=payload.Minimum;roll<=payload.Maximum;roll++)
                {
                    double chance=payload.RollInfo.Mode switch
                    {
                        CrownAttackRollMode.Advantage=>2*(roll-payload.Minimum)+1,
                        CrownAttackRollMode.Disadvantage=>2*(payload.Maximum-roll)+1,
                        _=>1
                    };
                    decimal damage=CrownCombatRules.MitigatedAmount((roll+payload.Bonus)*scale,payload.Armor,payload.Reduction);
                    total+=chance*(int)Math.Min(hp,damage);
                    if(damage>=hp)lethal+=chance;
                    weight+=chance;
                }
                double kill=lethal/weight;
                int threats=0,support=0;
                foreach(var other in query.State.Units)
                {
                    if(other.Hp<=0 || other==victim || other==query.Unit)continue;
                    int gap=CrownBoardRules.Footprint(other).DistanceTo(end);
                    if(CrownTeamRules.IsEnemy(query.State,query.Unit.Owner,other.Owner))
                    {
                        if(gap<=CrownBoardRules.UnitData(other).MaxRange && !CrownBuffRules.IsFrozen(other))threats++;
                    }
                    else if(gap<=2)support++;
                }
                double exposure=Math.Max(0,threats-.5*support);
                var stats=CrownBoardRules.UnitData(victim);
                return total/weight+kill*(45+.5*stats.Attack*stats.Strikes)-Math.Min(16,4*exposure);
            }
            finally{payload.Release();}
        }

        private static double CastValue(CrownBattleState state,CrownUnitState caster,CrownSkillCsvData skill,
            TaskContextCrownSkill query,CrownUnitState target,int closest,bool coordinated=false)
        {
            int Wounds(CrownUnitState u)=>CrownBoardRules.UnitData(u).Hp-u.Hp;
            bool Enemy(CrownUnitState u)=>CrownTeamRules.IsEnemy(state,caster.Owner,u.Owner);
            if(skill.SkillType==ECrownSkillType.Heal)
            {
                if(target==null || Wounds(target)<(skill.ChannelHealing?7:3))return 0;
                if(skill.ChannelHealing)
                    foreach(var ally in state.Units)
                        if(ally.Channel?.Kind==ECrownChannelKind.Prayer && ally.Channel.TargetUnitId==target.Id)return 0;
                if(skill.AiPolicy is ECrownSkillAiPolicy.Prayer or ECrownSkillAiPolicy.Meal)
                {
                    double healing=CrownHealingRules.Expected(caster,target,skill.AttackId);
                    double fraction=(double)Wounds(target)/Math.Max(1,CrownBoardRules.UnitData(target).Hp);
                    if(coordinated && skill.AiPolicy==ECrownSkillAiPolicy.Meal)
                    {
                        if(healing<7 && fraction<.3)return 0;
                        foreach(var enemy in state.Units)
                        {
                            if(enemy.Hp<=0 || !Enemy(enemy) || CrownBuffRules.IsStunned(enemy) || CrownBuffRules.IsFrozen(enemy))continue;
                            var data=CrownBoardRules.UnitData(enemy);
                            if(data.AttackIds.Length==0 || CrownBoardRules.Distance(enemy,enemy.Cell,target)>data.Move+data.MaxRange)continue;
                            int danger=data.DamageMax*data.Strikes;
                            int life=target.Hp+target.Shield+target.TemporaryShield;
                            if(danger>=life && danger<life+healing)return healing*(1+fraction)+10;
                        }
                    }
                    return healing*(1+fraction);
                }
                return Math.Min(20,Wounds(target))*2;
            }
            switch(skill.AiPolicy)
            {
                case ECrownSkillAiPolicy.SharedRecovery:
                    int radius = (int)skill.EffectBlackboard.GetLong("AreaRadius");
                    var nectar = DataApi.GetData<CrownSkillCsvData>(skill.EffectBlackboard.GetString("RecoverySkillId"));
                    double mean = (nectar.EffectBlackboard.GetLong("Minimum") + nectar.EffectBlackboard.GetLong("Maximum")) * .5;
                    double healed = 0;
                    foreach (var ally in state.Units)
                        if (CrownSharedRecovery.Wounded(state, caster, ally, query.Cell, radius))
                            healed += Math.Min(mean, Wounds(ally));
                    return healed / (1 + skill.GoldCost * .005);
                case ECrownSkillAiPolicy.RefreshAlly:
                    if (!CrownSharedRecovery.CanRefresh(state, caster, target)) return 0;
                    var recipient = CrownBoardRules.UnitData(target);
                    return (target.Acted ? recipient.Attack * recipient.Strikes : 0) + target.MovementSpent;
                case ECrownSkillAiPolicy.Drink:
                    int missing=Wounds(caster);
                    // Both drinks refresh the same attack buff. Save the second cooldown on a
                    // small remainder unless an immediate threat could make that healing decisive.
                    bool second=false;
                    foreach(var drink in caster.Skills)
                        if(drink.Id!=skill.Id && DataApi.GetData<CrownSkillCsvData>(drink.Id).AiPolicy==ECrownSkillAiPolicy.Drink &&
                            drink.ReadyOwnTurn==state.Armies[caster.Owner].Info.OwnTurn+DataApi.GetData<CrownSkillCsvData>(drink.Id).Cooldown)
                        {second=true;break;}
                    if(missing<5 && closest>CrownBoardRules.MovementRemaining(caster)+CrownBoardRules.UnitData(caster).MaxRange)return 0;
                    var modifier=CrownTechnologyRules.Capability(state,caster.Owner,CrownBoardRules.UnitData(caster),
                        skill.EffectBlackboard.GetString("HealingRangeModifier"));
                    int minimum=checked((int)skill.EffectBlackboard.GetLong("Minimum")+(modifier?.EffectAmount??0));
                    int maximum=checked((int)skill.EffectBlackboard.GetLong("Maximum")+(modifier?.SecondaryAmount??0));
                    if(!coordinated)return Math.Min(missing,(minimum+maximum)*.5)/(1+skill.GoldCost*.005);
                    if(second && missing<minimum*.7 && closest>1)return 0;
                    double effective=0;
                    for(int roll=minimum;roll<=maximum;roll++)effective+=Math.Min(missing,roll);
                    effective/=maximum-minimum+1;
                    double scarcity=state.Armies[caster.Owner].Economy.Gold<100?.01:.005;
                    return effective/(1+skill.GoldCost*scarcity);
                case ECrownSkillAiPolicy.ChaosOrb:return OrbValue(state,caster,skill,query,coordinated);
                case ECrownSkillAiPolicy.Fanaticism:return closest<=CrownBoardRules.MovementRemaining(caster)+1?5:0;
                case ECrownSkillAiPolicy.Reload:
                    if(caster.Acted || !CrownBuffRules.CannotAttack(state,caster))return 0;
                    var gun=CrownBoardRules.UnitData(caster);
                    if(closest>gun.MaxRange+(caster.Moved?0:CrownBoardRules.MovementRemaining(caster)))return 0;
                    // Save SP if a melee fallback can reliably finish an isolated enemy.
                    var melee=coordinated?CrownAttackRules.Available(state,caster,1):null;
                    bool shotAvailable=false;
                    // Spend SP only for a reachable shot, including a step back from minimum range.
                    using(var reachableCells=CrownBoardRules.ReachableCells(state,caster,movementBudget:caster.Moved?0:(int?)null))
                    foreach(var point in reachableCells.Keys)
                    {
                        if(CrownBoardRules.Occupant(state,caster,point)!=null)continue;
                        int neighbors=0;
                        CrownUnitState adjacent=null;
                        foreach(var foe in state.Units)
                        {
                            if(foe.Hp<=0 || !Enemy(foe))continue;
                            int gap=CrownBoardRules.Distance(caster,point,foe);
                            if(CrownAttackRules.InRange(gap,gun.MinRange,gun.MaxRange))
                            {
                                if(!melee.HasValue)return 10;
                                shotAvailable=true;
                            }
                            if(gap==1){neighbors++;adjacent=foe;}
                        }
                        if(neighbors==1 && melee.HasValue && adjacent.Hp+adjacent.Shield<=melee.Value.Maximum &&
                            CrownCombatRules.KillProbability(state,caster,adjacent,melee.Value.Definition.Id,melee.Value.Strikes)>=.95)
                            return 0;
                    }
                    return shotAvailable?10:0;
                // Assembly takes effect next turn and retains the same movement budget.
                case ECrownSkillAiPolicy.Assemble:return closest<=7 || coordinated && (closest<=10 || caster.Moved)?10:0;
                case ECrownSkillAiPolicy.Disassemble:return !coordinated && closest>8?5:0;
                case ECrownSkillAiPolicy.Stall:return closest<=5 && !caster.AttributeSources.Exists(s=>s.Id==skill.EffectBlackboard.GetString("SourceId"))?5:0;
                case ECrownSkillAiPolicy.Forge:
                    if(target==null || !skill.SupportsLoadout(target.UnitId) ||
                        target.AttributeSources.Exists(s=>s.Id=="weapon:"+skill.Id) ||
                        CrownBuffRules.IsFrozen(target) || CrownBuffRules.IsStunned(target))return 0;
                    int reach=(target.Moved || target.Acted?0:CrownBoardRules.MovementRemaining(target))+1;
                    int contacts=0;
                    foreach(var foe in state.Units)
                        if(foe.Hp>0 && Enemy(foe) && CrownBoardRules.Distance(target,target.Cell,foe)<=reach)contacts++;
                    if(contacts==0)return 0;
                    return .5*target.Hp+(target.Acted?0:24)+6*Math.Min(3,contacts);
                case ECrownSkillAiPolicy.Outpost:
                    if(target!=null)return 0;
                    foreach(var enemy in state.Units)
                        if(enemy.Hp>0 && Enemy(enemy) && CrownBoardRules.Footprint(enemy).DistanceTo(query.Cell)<=3)return 16;
                    return 0;
                case ECrownSkillAiPolicy.Ward:
                    if(target==null || target==caster || CrownBuffRules.SkillStatusTurns(state,target,skill.Id)>0)return 0;
                    foreach(var threat in state.Units)
                        if(threat.Hp>0 && Enemy(threat) && CrownBoardRules.Distance(threat,threat.Cell,target)<=5)return 8+Wounds(target);
                    return 0;
                case ECrownSkillAiPolicy.Hunt:
                case ECrownSkillAiPolicy.Pounce:
                    if(TaskOnceCrownAdjacentLanding.Find(query,target) is not CrownCell end)return 0;
                    int danger=0;
                    foreach(var threat in state.Units)
                        if(threat.Hp>0 && Enemy(threat) && CrownBoardRules.Footprint(threat).DistanceTo(end)<=1)danger++;
                    var leap=new CrownAttackProfile(CrownBoardRules.UnitData(caster),skill.AttackId);
                    var leapHit=CrownAttackData.CreateForTarget(state,caster,target,leap,origin:end);
                    try{return Math.Max(0,19+16*SingleHitKillProbability(leapHit,target)-danger*4);}
                    finally{leapHit.Release();}
                case ECrownSkillAiPolicy.Barricade:
                    if(closest>3 || closest<2 || target!=null)return 0;
                    int blocked=0;
                    foreach(var foe in state.Units)
                        if(foe.Hp>0 && Enemy(foe) && CrownBoardRules.Footprint(foe).DistanceTo(query.Cell)<closest &&
                            CrownBoardRules.UnitData(foe).MaxRange==1)blocked++;
                    return Math.Min(5,blocked*3);
                case ECrownSkillAiPolicy.HolyWater:
                    if(target==null || CrownBuffRules.SkillStatusTurns(state,target,skill.Id)>0)return 0;
                    double magic=0;
                    foreach(var foe in state.Units)
                    {
                        if(foe.Hp<=0 || !Enemy(foe) || CrownBuffRules.IsFrozen(foe) || CrownBuffRules.IsStunned(foe))continue;
                        var stats=CrownBoardRules.UnitData(foe);
                        int gap=CrownBoardRules.Distance(foe,foe.Cell,target);
                        if(gap>stats.Move+stats.MaxRange)continue;
                        double strongest=0;
                        foreach(var id in stats.AttackIds)
                        {
                            var attack=new CrownAttackProfile(stats,id);
                            if((attack.EffectiveTags&ECrownAttackTag.Magical)==0 || gap>stats.Move+attack.MaxRange)continue;
                            var hit=CrownAttackData.CreateForTarget(state,foe,target,attack);
                            try{strongest=Math.Max(strongest,hit.ExpectedDamage*hit.Strikes*(gap<=attack.MaxRange?1:.5));}
                            finally{hit.Release();}
                        }
                        magic+=strongest;
                    }
                    int hp=target.Hp+target.Shield+CrownTemporaryShieldRules.Available(target,ECrownAttackTag.Magical);
                    double saved=Math.Min(magic*.5,hp)+(magic>=hp && magic*.5<hp?12:0);
                    return coordinated && saved<5?0:saved;
            }
            if(query.TargetType==ECrownSkillTarget.Enemy && target!=null)
                return 20+Math.Max(0,25-target.Hp)+CrownBoardRules.UnitData(target).DamageMax;
            double value=0;
            foreach(var other in state.Units)
            {
                if(other.Hp<=0)continue;
                var footprint=CrownBoardRules.Footprint(other);
                bool hit=footprint.Contains(query.Cell);
                if(!hit)foreach(var c in query.HintCells)if(footprint.Contains(c)){hit=true;break;}
                if(!hit)continue;
                bool enemy=Enemy(other);
                value+=skill.AiPolicy switch {
                    ECrownSkillAiPolicy.HealPotion=>(enemy?-1:1)*Math.Min(10,Wounds(other)),
                    ECrownSkillAiPolicy.PowerPotion=>PotionPower(state,other,enemy),
                    ECrownSkillAiPolicy.FatiguePotion=>PotionFatigue(state,other,enemy),
                    _=>enemy?12:other==caster?0:-14
                };
            }
            return value;
        }
    }
}
