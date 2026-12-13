using System;
using BbxCommon;
namespace HighLevelWar
{
    public static class CrownSkillRecovery
    {
        public static bool ActionSpent(CrownUnitState unit)=>unit.Acted || unit.Moved || unit.MovementSpent>0;
    }
    [TaskComment("将指定攻击实际造成的生命与护盾损失按比例转为攻击者自疗")]
    public sealed class TaskOnceCrownAttackLifesteal : TaskOnceBase
    {
        protected override void RegisterFields() { }

        protected override EOnceState OnExecute()
        {
            var context = (TaskContextCrownBuff)TaskContext;
            var damage = context.Damage;
            var attacker = context.Unit;
            if (context.Event != CrownCombatEventKind.DamageCompleted || damage?.AttackRound == null ||
                attacker == null || attacker.Hp <= 0 || damage.Actor != attacker || damage.Target == null ||
                !CrownTeamRules.IsEnemy(context.State, attacker.Owner, damage.Target.Owner))
                return EOnceState.Succeeded;

            string attackId = CrownTaskInputs.Text(context, "AttackIdFilter");
            long percent = context.GetBlackBoardLongValue("RecoveryPercent");
            if (string.IsNullOrEmpty(attackId) || percent < 1 || percent > 100) return EOnceState.Failed;
            if (damage.AttackId != attackId) return EOnceState.Succeeded;

            var hit = damage.Loss;
            long loss = (long)hit.HpLoss + hit.ShieldLoss + hit.TemporaryShieldLoss;
            int recovery = (int)Math.Min(int.MaxValue, loss * percent / 100);
            if (recovery > 0)
                CrownHealingRules.ApplySingle(context.State, attacker, attacker, recovery, regeneration: true);
            return EOnceState.Succeeded;
        }

        protected override void OnTaskCollect() { }
    }

    [TaskComment("扣减选中敌军的现有技能点，可按实际扣减量返还施法者")]
    public sealed class TaskOnceCrownSkillDrainSp : TaskOnceBase
    {
        protected override void RegisterFields(){}
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(c.Target==null || c.Target.Hp<=0 || !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,c.Target.Owner))
                return EOnceState.Failed;
            int amount=checked((int)c.GetBlackBoardLongValue("DrainSp"));
            int percent=CrownHeroRules.ModifierAmount(c.Unit,CrownTaskInputs.Text(c,"DrainSpRefundModifier"));
            if(amount<=0 || percent<0 || percent>100)throw new ArgumentException("Invalid SP drain parameters");
            int drained=Math.Min(amount,c.Target.Sp);
            c.Target.Sp-=drained;
            CrownSkillRules.Restore(c.Unit,(int)((long)drained*percent/100));
            CrownResourceRules.Changed(c.State);
            CrownSkillUtility.RequestAnimation(c);
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){}
    }
    [TaskComment("只读检查施法者存活且生命低于当前上限")]
    public sealed class TaskOnceCrownRequireWounded : TaskOnceBase
    {
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var unit=((TaskContextCrownSkill)TaskContext).Unit;
            return unit.Hp>0 && unit.Hp<CrownBoardRules.UnitData(unit).Hp?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect() { }
    }
    [TaskComment("只读检查施法者本回合是否消耗过移动或攻击行动")]
    public sealed class TaskOnceCrownRequireSpentAction : TaskOnceBase
    {
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
            =>CrownSkillRecovery.ActionSpent(((TaskContextCrownSkill)TaskContext).Unit)?EOnceState.Succeeded:EOnceState.Failed;
        protected override void OnTaskCollect() { }
    }
    [TaskComment("恢复自身生命或本回合行动；失败不标记生效，费用与冷却由技能入口统一处理")]
    public sealed class TaskOnceCrownSkillRestore : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownSkill)TaskContext;
            if(c.Unit.Hp<=0)return EOnceState.Failed;
            if(c.GetBlackBoardLongValue("RestoreAction")!=0)
            {
                if(!CrownSkillRecovery.ActionSpent(c.Unit))return EOnceState.Failed;
                c.Unit.Acted=c.Unit.Moved=false;c.Unit.MovementSpent=0;
                CrownBattleLog.Add(c.State,new CrownBattleEvent{Kind="技能动画",Actor=c.Unit.Id,Target=c.Unit.Id,Cell=c.Unit.Cell,SubjectId=c.Skill.AnimationGroup});
            }
            else
            {
                if(c.Unit.Hp>=CrownBoardRules.UnitData(c.Unit).Hp)return EOnceState.Failed;
                int min=checked((int)c.GetBlackBoardLongValue("Minimum")),max=checked((int)c.GetBlackBoardLongValue("Maximum"));
                string rangeModifier=CrownTaskInputs.Text(c,"HealingRangeModifier");
                if(rangeModifier.Length>0)
                {
                    var modifier=CrownTechnologyRules.Capability(c.State,c.Unit.Owner,CrownBoardRules.UnitData(c.Unit),rangeModifier);
                    min=checked(min+(modifier?.EffectAmount??0));
                    max=checked(max+(modifier?.SecondaryAmount??0));
                }
                if(min<0 || max<min)throw new ArgumentException("Invalid recovery range");
                string attack=CrownTaskInputs.Text(c,"HealingAttackId");
                string dewStyle=CrownTaskInputs.Text(c,"DewHealingStyleId");
                string dewAudio=CrownTaskInputs.Text(c,"DewHealingAudioKey");
                if(dewStyle.Length>0 && (attack.Length>0 || BbxCommon.DataApi.GetData<CrownAttackCsvData>(dewStyle) is not { IsHealing: true } style ||
                    string.IsNullOrEmpty(style.ImpactAnimationGroupId)))
                    throw new ArgumentException("Invalid dew healing presentation: "+dewStyle);
                int roll=CrownCombatRules.RollDamage(c.State,min,max);
                if(CrownHealingRules.ApplySingle(c.State,c.Unit,c.Unit,roll,attackId:attack.Length==0?null:attack,
                    dewHealing:dewStyle.Length==0?null:(dewStyle,min,max,dewAudio))<=0)return EOnceState.Failed;
            }
            c.Resolved=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
    [TaskComment("护甲及减伤后对本次伤害独立判定倍率与强化显示；不产生第二次命中")]
    public sealed class TaskOnceCrownDamageCritical : TaskOnceBase
    {
        public double Probability,Multiplier;
        public enum EField { Probability,Multiplier }
        protected override void RegisterFields()
        {
            RegisterField(EField.Probability,Probability,(f,c)=>Probability=ReadDouble(f,c));
            RegisterField(EField.Multiplier,Multiplier,(f,c)=>Multiplier=ReadDouble(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;var damage=c.Damage;
            if(Probability<0 || Probability>1 || double.IsNaN(Probability) || Multiplier<1 || double.IsInfinity(Multiplier) || double.IsNaN(Multiplier))
                throw new ArgumentException("Invalid critical parameters");
            if(c.Event!=CrownCombatEventKind.DamagePreparing || damage==null || damage.Actor!=c.Unit)return EOnceState.Succeeded;
            if(CrownCombatRules.NextRandom(c.State,1000000)<Probability*1000000)
            {damage.Amount*= (decimal)Multiplier;damage.Empowered=true;}
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Probability=Multiplier=0;}
    }
    [TaskComment("攻击命中后，按本击税前伤害溅射；连环爆炸模式包含友军，各单位独立减伤且不递归")]
    public sealed class TaskOnceCrownDamageSplash : TaskOnceBase
    {
        public int Radius;
        public double Multiplier;
        public bool UseAttackArea;
        private CrownHitType hitType=CrownHitType.Inherit;
        public enum EField { Radius,Multiplier,HitType,UseAttackArea }
        protected override void RegisterFields()
        {
            RegisterField(EField.Radius,Radius,(f,c)=>Radius=ReadInt(f,c));
            RegisterField(EField.Multiplier,Multiplier,(f,c)=>Multiplier=ReadDouble(f,c));
            RegisterField(EField.HitType,hitType,(f,c)=>hitType=ReadEnum<CrownHitType>(f,c));
            RegisterField(EField.UseAttackArea,UseAttackArea,(f,c)=>UseAttackArea=ReadBool(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Radius<0 || Multiplier<=0 || double.IsNaN(Multiplier) || double.IsInfinity(Multiplier))
                throw new ArgumentException("Invalid damage splash parameters");
            var c=(TaskContextCrownBuff)TaskContext;var damage=c.Damage;
            if(c.Event!=CrownCombatEventKind.DamageCompleted || damage==null || damage.Actor!=c.Unit ||
                damage.Target==null || damage.PreMitigationAmount<=0 || string.IsNullOrEmpty(damage.AttackId))return EOnceState.Succeeded;
            if(!CrownTaskInputs.MatchesAttack(c,damage.AttackId))return EOnceState.Succeeded;
            string attackId=CrownTaskInputs.Text(c,"AttackId");
            if(attackId.Length>0 && attackId!=damage.AttackId)return EOnceState.Succeeded;
            var area=damage.DirectionalArea;
            if(UseAttackArea && area.Width==0)return EOnceState.Succeeded;
            bool chainBlast=c.GetBlackBoardLongValue("ChainBlast")!=0;
            bool behind=c.GetBlackBoardLongValue("BehindPrimary")!=0;
            bool fan=c.GetBlackBoardLongValue("FanBehindPrimary")!=0;
            var primary=CrownBoardRules.Footprint(damage.Target);
            var actor=CrownBoardRules.Footprint(c.Unit);
            var center=primary.CellAt(0);int nearest=actor.DistanceTo(center);
            // Keep CellAt order as the deterministic tie-breaker for equally near cells.
            for(int i=1;(!UseAttackArea || chainBlast) && i<primary.Width*primary.Height;i++)
            {
                var cell=primary.CellAt(i);int distance=actor.DistanceTo(cell);
                if(distance<nearest){center=cell;nearest=distance;}
            }
            decimal amount=damage.PreMitigationAmount*(decimal)Multiplier;
            var direction=CrownSkillAreaRules.Cardinal(c.Unit.Cell,center);
            var exit=primary.Anchor;
            if(direction.X>0)exit=new CrownCell(primary.Right,center.Y);
            else if(direction.X<0)exit=new CrownCell(primary.Anchor.X,center.Y);
            else if(direction.Y>0)exit=new CrownCell(center.X,primary.Bottom);
            else exit=new CrownCell(center.X,primary.Top);
            var beyond=new CrownCell(exit.X+direction.X,exit.Y+direction.Y);
            int firstSplash=c.State.Events.Count;
            // Iterate units rather than occupied cells so large secondary targets are hit only once.
            foreach(var target in c.State.Units)
            {
                if(target==damage.Target || target==c.Unit || target.Hp<=0 ||
                    !chainBlast && !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))continue;
                var footprint=CrownBoardRules.Footprint(target);
                if(behind || fan)
                {
                    bool next=footprint.DistanceTo(beyond)==0;
                    if(fan)
                    {
                        var left=new CrownCell(beyond.X-direction.Y,beyond.Y+direction.X);
                        var right=new CrownCell(beyond.X+direction.Y,beyond.Y-direction.X);
                        next|=footprint.DistanceTo(left)==0 || footprint.DistanceTo(right)==0;
                    }
                    if(!next)continue;
                }
                else if(UseAttackArea ? !footprint.Overlaps(area) : footprint.DistanceTo(center)>Radius)continue;
                var payload=CrownAttackData.Acquire(c.State,c.Unit,target,damage.AttackId);
                try
                {
                    CrownCombatRules.ApplyEffectDamage(c.State,c.Unit.Id,c.Unit.Owner,target,amount,c.SkillId,
                        payload.Profile.Tags,payload.Armor,prepareDamage:false,hitType:hitType==CrownHitType.Inherit?damage.HitType:hitType,
                        presentation:chainBlast?CrownHitPresentationOptions.MuteSound|CrownHitPresentationOptions.ReplaceImpactEffect:
                            CrownHitPresentationOptions.None,respectMeleeGuard:UseAttackArea);
                    damage.AttackRound?.ReceivedAttackTargets.Add(target.Id);
                }
                finally{payload.Release();}
            }
            if(chainBlast || c.State.Events.Count>firstSplash)
            {
                bool IsPrimary(CrownBattleEvent e)=>e.Kind==damage.Loss.Kind && e.Actor==c.Unit.Id &&
                    e.Target==damage.Target.Id && e.AttackId==damage.AttackId &&
                    e.StrikeIndex==damage.Loss.StrikeIndex && e.ChainIndex==damage.Loss.ChainIndex;
                int first=c.State.Events.FindLastIndex(firstSplash-1,IsPrimary);
                int pendingFirst=c.State.PendingLog?.Entries.FindLastIndex(entry=>IsPrimary(entry.Event))??-1;
                if(first>=0)
                {
                    if(chainBlast)
                        CrownBattleLog.MarkChainBlast(c.State,first,pendingFirst,center,
                            CrownChainBlast.BlockedDirections(CrownBoardRules.Map(c.State),actor,center));
                    CrownBattleLog.CompleteAreaBurst(c.State,first,pendingFirst);
                }
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Radius=0;Multiplier=0;hitType=CrownHitType.Inherit;UseAttackArea=false;}
    }
    [TaskComment("在配置的伤害或技能完成事件给予临时盾；技能实例持有触发冷却")]
    public sealed class TaskOnceCrownDamageShield : TaskOnceBase
    {
        public enum EField { }
        protected override void RegisterFields() { }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;var damage=c.Damage;var unit=c.Unit;
            if(c.Event==CrownCombatEventKind.SkillCompleted)
            {
                string allowed=CrownTaskInputs.Text(c,"CompletedSkillIds");
                if(unit.Hp>0 && !string.IsNullOrEmpty(c.TriggerSkillId) &&
                    Array.IndexOf(allowed.Split('|'),c.TriggerSkillId)>=0)
                {
                    int spellAmount=checked((int)c.GetBlackBoardLongValue("Amount")+
                        Math.Max(1,unit.HeroLevel)*(int)c.GetBlackBoardLongValue("AmountPerHeroLevel"));
                    var type=CrownTaskInputs.Text(c,"BarrierType");
                    CrownTemporaryShieldRules.Add(c.State,unit,spellAmount,c.SkillId,
                        string.IsNullOrEmpty(type)?CrownDamageType.Other:Enum.Parse<CrownDamageType>(type));
                }
                return EOnceState.Succeeded;
            }
            if(c.Event!=CrownCombatEventKind.DamageCompleted || damage==null || unit.Hp<=0)return EOnceState.Succeeded;
            double threshold=c.GetBlackBoardDoubleValue("Threshold");
            if(threshold<0 || threshold>1 || double.IsNaN(threshold))throw new ArgumentException("Invalid shield threshold");
            string filter=CrownTaskInputs.Text(c,"AttackIdFilter");
            if(threshold>0)
            {
                if(damage.Target!=unit || damage.Loss.HpLoss+damage.Loss.ShieldLoss+damage.Loss.TemporaryShieldLoss<=0 ||
                    unit.Hp>=(decimal)CrownBoardRules.UnitData(unit).Hp*(decimal)threshold)return EOnceState.Succeeded;
            }
            else if(damage.Actor!=unit || filter.Length>0 && damage.AttackId!=filter)return EOnceState.Succeeded;
            int index=unit.Skills.FindIndex(x=>x.Id==c.SkillId);
            if(index<0)return EOnceState.Succeeded;
            int turn=CrownBuffRules.OwnTurn(c.State,unit.Owner);var owned=unit.Skills[index];
            if(owned.ReadyOwnTurn>turn)return EOnceState.Succeeded;
            int amount=checked((int)c.GetBlackBoardLongValue("Amount")),cooldown=checked((int)c.GetBlackBoardLongValue("TriggerCooldown"));
            if(amount<0 || cooldown<0)throw new ArgumentException("Invalid shield reward");
            CrownTemporaryShieldRules.Add(c.State,unit,amount,c.SkillId);
            owned.ReadyOwnTurn=checked(turn+cooldown);CrownSkillRules.SetCooldown(unit,index,owned);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect() { }
    }
    [TaskComment("致死净损失提交前保留配置生命，消费监听拥有者的技能冷却")]
    public sealed class TaskOnceCrownRetainHealth : TaskOnceBase
    {
        public int MinimumHp,RecoveryTurns;
        public enum EField { MinimumHp,RecoveryTurns }
        protected override void RegisterFields()
        {
            RegisterField(EField.MinimumHp,MinimumHp,(f,c)=>MinimumHp=ReadInt(f,c));
            RegisterField(EField.RecoveryTurns,RecoveryTurns,(f,c)=>RecoveryTurns=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;
            var hit=c.Damage;
            if(MinimumHp<1 || RecoveryTurns<0)throw new ArgumentException("Invalid survival parameters");
            if(c.Event!=CrownCombatEventKind.LethalDamagePending || hit==null || hit.Target!=c.Unit ||
                 hit.PendingHpLoss<hit.HpBefore)return EOnceState.Succeeded;
            var skills=hit.ForecastSkills??c.Unit.Skills;
            for(int i=0;i<skills.Count;i++)
            {
                var owned=skills[i];
                if(owned.Id!=c.SkillId)continue;
                int turn=CrownBuffRules.OwnTurn(c.State,c.Unit.Owner);
                if(owned.ReadyOwnTurn>turn)break;
                owned.ReadyOwnTurn=checked(turn+RecoveryTurns);
                hit.PendingHpLoss=Math.Max(0,hit.HpBefore-MinimumHp);
                if(hit.ForecastSkills!=null)skills[i]=owned;
                else CrownSkillRules.SetCooldown(c.Unit,i,owned);
                c.EffectTriggered=true;
                break;
            }
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){MinimumHp=RecoveryTurns=0;}
    }

    [TaskComment("为已触发的本次命中登记目标表现图，预测不发出演出")]
    public sealed class TaskOnceCrownQueueImpact : TaskOnceBase
    {
        public string PresentationTask;
        public enum EField { PresentationTask }
        protected override void RegisterFields()=>RegisterField(EField.PresentationTask,PresentationTask,(f,c)=>PresentationTask=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;
            if(c.EffectTriggered && c.Damage.ForecastSkills==null)c.Damage.Loss.ImpactTask=PresentationTask;
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>PresentationTask=null;
    }
}
