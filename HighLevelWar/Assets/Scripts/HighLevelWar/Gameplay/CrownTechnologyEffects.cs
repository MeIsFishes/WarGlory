using System;
using System.Collections.Generic;
using BbxCommon;
namespace HighLevelWar
{
    public enum ECrownTechnologyEffect { Invalid=0, RewardDeaths=1, ApplySpawnMovement=2, InstantReload=5, HealingSplash=6, ApplyArmorShred=7, ExpireArmorShred=8, ConsumeSpawnMovement=9, RestoreSp=10, CaptureSpawn=11, TurnEndHeal=12, SkillCompletedAttributes=13 }
    public static class CrownTechnologyEffects
    {
        internal const string SpawnSource="technology:spawn-movement";
        public static int MovementNextOwnTurn(CrownBattleState state,CrownUnitState unit)
        {
            var stats=CrownAttributeRules.ForUnit(unit);
            if(unit.Owner<0)return stats.Move;
            foreach(var buff in unit.Buffs)
                if(buff.Kind==CrownBuffKind.SpawnMovement && buff.ExpiresOnOwnTurn<=state.Armies[unit.Owner].Info.OwnTurn)
                {
                    var source=unit.AttributeSources.Find(x=>x.Id==SpawnSource);
                    if(source==null)return stats.Move;
                    // Exclude this flat award while preserving all other modifiers and rounding.
                    var move=stats.Attribute(ECrownAttribute.Move);
                    return move.Value(baseValue:move.BaseValue-source.Changes[0].Flat);
                }
            return stats.Move;
        }
        internal static bool Execute(TaskContextCrownBuff context,ECrownTechnologyEffect operation)
        {
            var state=context.State;if(state==null)return false;
            switch(operation)
            {
                case ECrownTechnologyEffect.CaptureSpawn:
                    return SpawnAtCapturedSettlement(context);
                case ECrownTechnologyEffect.TurnEndHeal:
                    return HealAtTurnEnd(context);
                case ECrownTechnologyEffect.SkillCompletedAttributes:
                    return GrantSkillCompletionAttributes(context);
                case ECrownTechnologyEffect.ApplyArmorShred:
                    if(context.Event!=CrownCombatEventKind.AttackStarted || context.Unit==null)return false;
                    if(context.Target==null || context.Target.Hp<=0)return true;
                    int reduction=(int)context.GetBlackBoardValue<double>("Crown.ArmorShredAmount");
                    int duration=(int)context.GetBlackBoardValue<double>("Crown.ArmorShredTurns");
                    if(reduction<=0 || duration<=0 || state.NextTechnologyBuffId<1 || state.NextTechnologyBuffId==int.MaxValue)return false;
                    string sourceId="technology:armor-shred:"+state.NextTechnologyBuffId++;
                    CrownAttributeRules.SetTemporary(context.Target,new CrownAttributeSource{Id=sourceId,Description=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0377"),Duration=duration+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0378"),
                        Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Armor,Flat=-reduction,Multiplier=1}}});
                    CrownBuffRules.AddLayer(context.Target,new CrownUnitBuff{Kind=CrownBuffKind.ArmorShred,SourceId=sourceId,
                        SourceActorId=context.Unit.Id,SourcePlayer=context.Unit.Owner,EffectAmount=reduction,
                        ExpiresOnOwnTurn=checked(CrownBuffRules.OwnTurn(state,context.Target.Owner)+duration)});
                    return true;
                case ECrownTechnologyEffect.ExpireArmorShred:
                    if(context.Event!=CrownCombatEventKind.OwnTurnEnded || context.Player< -1 || context.Player>=state.Armies.Length)return false;
                    int ownTurn=CrownBuffRules.OwnTurn(state,context.Player);
                    foreach(var subject in state.Units)
                    {
                        if(subject.Owner!=context.Player)continue;
                        CrownBuffRules.Remove(subject,CrownBuffKind.ArmorShred,throughTurn:ownTurn);
                    }
                    return true;
                case ECrownTechnologyEffect.RestoreSp:
                    if(context.Event!=CrownCombatEventKind.HealCompleted || context.Target==null)return false;
                    int previousSp=context.Target.Sp;
                    CrownSkillRules.Restore(context.Target,(int)context.GetBlackBoardValue<long>("SpRestored"));
                    if(context.Target.Sp>previousSp)CrownBattleLog.Add(context.State,new CrownBattleEvent{Kind="SP恢复",Actor=context.Unit.Id,Target=context.Target.Id,Cell=context.Target.Cell,SpChange=context.Target.Sp-previousSp,SpAfter=context.Target.Sp});
                    return true;
                case ECrownTechnologyEffect.InstantReload:
                    if(context.Event!=CrownCombatEventKind.AttackCompleted || context.Unit==null)return false;
                    if(context.Unit.Hp<=0 || string.IsNullOrEmpty(context.AttackId))return true;
                    var fired=new CrownAttackProfile(CrownBoardRules.UnitData(context.Unit),context.AttackId);
                    if(!fired.Definition.Reload)return true;
                    bool blocked=false;
                    foreach(var buff in context.Unit.Buffs)if(buff.Kind==CrownBuffKind.AttackBlocked){blocked=true;break;}
                    if(!blocked)return true;
                    double chance=context.GetBlackBoardValue<double>("Crown.InstantReloadMultiplier");
                    if(chance<=0 || chance>1)return false;
                    if(CrownCombatRules.NextRandom(state,10000)<Math.Round(chance*10000,MidpointRounding.AwayFromZero))
                    {
                        CrownBuffRules.Remove(context.Unit,CrownBuffKind.AttackBlocked);
                        if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] instant-reload actor="+context.Unit.Id);
                    }
                    return true;
                case ECrownTechnologyEffect.HealingSplash:
                    if(context.Event!=CrownCombatEventKind.HealCompleted || context.Unit==null || context.Target==null || context.HealingRoll<0)return false;
                    double multiplier=context.GetBlackBoardValue<double>("Crown.HealingSplashMultiplier");
                    int range=(int)context.GetBlackBoardValue<double>("Crown.HealingSplashRange");
                    if(multiplier<=0 || multiplier>1 || range<1)return false;
                    int amount=(int)Math.Round(context.HealingRoll*multiplier,MidpointRounding.AwayFromZero);
                    if(amount==0)return true;
                    foreach(var subject in state.Units)
                    {
                        if(subject==context.Target || CrownBoardRules.Distance(context.Target,context.Target.Cell,subject)>range)continue;
                        CrownHealingRules.ApplySingle(state,context.Unit,subject,amount,multiplier,context.AttackId,splash:true);
                    }
                    return true;
                case ECrownTechnologyEffect.RewardDeaths:
                    if(context.Event==CrownCombatEventKind.DeathsSettled)
                    {
                        var owner=state.Armies[context.Player];
                        int food=checked((int)context.GetBlackBoardLongValue("FoodPerKill"));
                        string required=CrownTaskInputs.Text(context,"RequiredModelState");
                        if(food<=0 || required.Length>0 && owner.Progression.AbilityModelState!=required)return true;
                        for(int i=0;i<context.Deaths.Count;i++)
                        {
                            var kill=context.Deaths[i];
                            if(kill.ActorOwner!=context.Player || !CrownTeamRules.IsEnemy(state,context.Player,kill.TargetOwner) ||
                                !context.TryAffectTargetOnce(context.SourceId,kill.TargetId))continue;
                            int gain=Math.Min(food,int.MaxValue-owner.Economy.Food);
                            owner.Economy.Food+=gain;
                            if(gain!=0)CrownResourceRules.Changed(state);
                            CrownBattleLog.Add(state,new CrownBattleEvent{Kind="击杀军粮",Actor=kill.ActorId,Target=kill.ActorId,
                                Player=context.Player,Cell=kill.ActorCell,FoodDelta=gain});
                        }
                        return true;
                    }
                    if(context.Event!=CrownCombatEventKind.AttackCompleted || context.Unit==null || context.Unit.Owner<0 || context.Deaths==null)return false;
                    int reward=(int)context.GetBlackBoardValue<double>("Crown.AlchemyAmount");if(reward<=0)return false;
                    for(int i=0;i<context.Deaths.Count;i++)
                    {
                        var death=context.Deaths[i];
                        if(death.ActorId!=context.Unit.Id || death.ActorOwner!=context.Unit.Owner || !CrownTeamRules.IsEnemy(state,death.TargetOwner,death.ActorOwner))continue;
                        bool duplicate=false;for(int j=0;j<i;j++)if(context.Deaths[j].TargetId==death.TargetId){duplicate=true;break;}
                        if(duplicate)continue;
                        var army=state.Armies[death.ActorOwner];int actual=(int)Math.Min(reward,(long)int.MaxValue-army.Economy.Gold);army.Economy.Gold+=actual;
                        if(actual!=0)CrownResourceRules.Changed(state);
                        CrownBattleLog.Add(state,new CrownBattleEvent{Kind="炼金术",Actor=context.Unit.Id,Target=context.Unit.Id,Player=death.ActorOwner,Cell=context.Unit.Cell,GoldDelta=actual});
                        if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] alchemy actor="+death.ActorId+" target="+death.TargetId+" player="+death.ActorOwner+" gold="+actual);
                    }
                    return true;
                case ECrownTechnologyEffect.ApplySpawnMovement:
                    if(context.Event!=CrownCombatEventKind.UnitSpawned || context.Unit==null || context.Unit.Owner<0)return false;
                    var unit=context.Unit;
                    if(!unit.Buffs.Exists(b=>b.Kind==CrownBuffKind.ConsumeSpawnMovement))ApplyMovement(state,unit);
                    return true;
                case ECrownTechnologyEffect.ConsumeSpawnMovement:
                    if(context.Event!=CrownCombatEventKind.OwnTurnEnded || context.Player< -1 || context.Player>=state.Armies.Length)return false;
                    int completedTurn=CrownBuffRules.OwnTurn(state,context.Player);
                    foreach(var subject in state.Units)
                        if(subject.Owner==context.Player && subject.Buffs.Exists(b=>b.Kind==CrownBuffKind.ConsumeSpawnMovement && b.ExpiresOnOwnTurn<=completedTurn))ClearMovement(subject);
                    return true;
                default:return false;
            }
        }
        private static void ApplyMovement(CrownBattleState state,CrownUnitState unit)
        {
            var technology=CrownTechnologyRules.Capability(state,unit.Owner,CrownBoardRules.UnitData(unit),"SpawnMovement");
            if(technology==null || technology.Value.EffectAmount<=0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0379"));
            CrownAttributeRules.SetTemporary(unit,new CrownAttributeSource{Id=SpawnSource,Description=technology.Value.DisplayName,
                Duration=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0380"),Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Move,Flat=technology.Value.EffectAmount,Multiplier=1}}});
            // Newborns cannot act; their first actionable own turn is the following one.
            int expiry=Math.Max(1,state.Armies[unit.Owner].Info.OwnTurn+(unit.Acted || state.CurrentPlayer!=unit.Owner?1:0));
            CrownBuffRules.Apply(unit,CrownBuffKind.SpawnMovement,expiry);
            CrownBuffRules.Apply(unit,CrownBuffKind.ConsumeSpawnMovement,expiry);
        }
        private static void ClearMovement(CrownUnitState unit)
        {
            if(CrownBuffRules.Remove(unit,CrownBuffKind.SpawnMovement)==0)
                CrownAttributeRules.RemoveTemporary(unit,SpawnSource);
            CrownBuffRules.Remove(unit,CrownBuffKind.ConsumeSpawnMovement);
        }
        public static void EndBattle(CrownBattleState state)
        {CrownDelayedAreaRules.Clear(state);foreach(var unit in state.Units)ClearMovement(unit);}

        private static bool SpawnAtCapturedSettlement(TaskContextCrownBuff context)
        {
            var settlement=context.Settlement;
            if(context.Event!=CrownCombatEventKind.SettlementCaptured || settlement==null || settlement.Owner!=context.Player)return false;
            string ids=CrownTaskInputs.Text(context,"SpawnUnitIds");
            if(ids.Length==0)return false;
            var state=context.State;
            var candidates=SimplePool<List<(string Id,CrownCell Cell)>>.Alloc();
            try
            {
                foreach(string id in ids.Split('|'))
                {
                    var unit=DataApi.GetData<CrownUnitCsvData>(id);
                    if(unit==null)throw new ArgumentException("Unknown capture reward unit "+id);
                    if(CrownEconomyRules.LocalDeploymentCell(state,settlement,unit,out var cell,ritualDeployment:false))
                        candidates.Add((id,cell));
                }
                if(candidates.Count==0)return true;
                int index=candidates.Count==1?0:(int)CrownCombatRules.NextRandom(state,(uint)candidates.Count);
                var choice=candidates[index];
                var spawned=CrownEconomyRules.AddUnit(state,choice.Id,settlement.Owner,choice.Cell,true);
                var definition=CrownBoardRules.Map(state).Buildings.Find(site=>site.Id==settlement.Id);
                CrownPresentation.RecordRecruitment(state,spawned,definition.Name);
                return true;
            }
            finally{candidates.Clear();candidates.CollectToPool();}
        }

        private static bool HealAtTurnEnd(TaskContextCrownBuff context)
        {
            if(context.Event!=CrownCombatEventKind.OwnTurnEnded || context.Unit==null || context.DispatchScope==null)return false;
            int range=checked((int)context.GetBlackBoardLongValue("Range"));
            int amount=checked((int)context.GetBlackBoardLongValue("Amount"));
            if(range<0 || amount<=0)return false;
            var state=context.State;
            var source=context.Unit;
            foreach(var target in state.Units)
            {
                if(target.Hp<=0 || !CrownTeamRules.SameTeam(state,source.Owner,target.Owner) ||
                    CrownHealingRules.Distance(source,source.Cell,target)>range ||
                    target.Hp>=CrownBoardRules.UnitData(target).Hp ||
                    !context.DispatchScope.TryAffectTargetOnce(context.SourceId,target.Id))continue;
                CrownHealingRules.ApplySingle(state,source,target,amount,regeneration:true);
            }
            return true;
        }

        private static bool GrantSkillCompletionAttributes(TaskContextCrownBuff context)
        {
            var unit=context.Unit;
            if(context.Event!=CrownCombatEventKind.SkillCompleted || unit==null)return false;
            string ids=CrownTaskInputs.Text(context,"CompletedSkillIds");
            if(unit.Hp<=0 || Array.IndexOf(ids.Split('|'),context.SkillId)<0)return true;
            var source=CrownTaskInputs.Source(context,context.SourceId,context.SourceName);
            source.Id=context.SourceId;
            source.Duration=LocApi.GetLocText("CROWN_HERO_BUFF_CURRENT_TURN");
            CrownBuffRules.SetTimedAttributes(unit,source,unit.Owner,CrownBuffRules.OwnTurn(context.State,unit.Owner),sourceActorId:unit.Id);
            return true;
        }

        private static bool Unfiltered(CrownAttributeSource source)=>string.IsNullOrEmpty(source.UnitId) && string.IsNullOrEmpty(source.ExcludedUnitId) &&
            source.AllTags==0 && source.AnyTags==0 && source.ExcludedTags==0 && (source.AnyUnitIds==null || source.AnyUnitIds.Length==0);

    }
    public enum CrownHitStatusOperation { StunWithDamage, Bleed, Poison }

    [TaskComment("攻击准备时登记附伤和眩晕或反施中毒，实际命中后施加流血和中毒")]
    public sealed class TaskOnceCrownHitStatus : TaskOnceBase
    {
        private CrownHitStatusOperation operation;
        public enum EField { Operation }
        protected override void RegisterFields()
            =>RegisterField(EField.Operation,operation,(f,c)=>operation=ReadEnum<CrownHitStatusOperation>(f,c));
        protected override void OnTaskCollect()=>operation=default;

        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownBuff)TaskContext;
            var damage=c.Damage;var round=damage?.AttackRound;
            if(round==null)return EOnceState.Succeeded;
            bool incomingPoison=operation==CrownHitStatusOperation.Poison && c.Event==CrownCombatEventKind.DamagePreparing;
            var target=incomingPoison?damage.Actor:damage.Target;
            if(c.Unit!=(incomingPoison?damage.Target:damage.Actor) || target==null ||
                !CrownTeamRules.IsEnemy(c.State,c.Unit.Owner,target.Owner))return EOnceState.Succeeded;
            // The group records each target after its first strike, including fully blocked strikes.
            if(incomingPoison && ((damage.DamageTags&ECrownAttackTag.Melee)==0 || round.ReceivedAttackTargets.Contains(c.Unit.Id)))
                return EOnceState.Succeeded;
            string attackFilter=CrownTaskInputs.Text(c,"AttackIdFilter");
            if((operation!=CrownHitStatusOperation.Poison || attackFilter.Length>0) && damage.AttackId!=attackFilter)
                return EOnceState.Succeeded;
            int amount=checked((int)c.GetBlackBoardLongValue("Amount")),turns=checked((int)c.GetBlackBoardLongValue("Turns"));
            if(amount<=0 || turns<=0)return EOnceState.Failed;
            switch(operation)
            {
                case CrownHitStatusOperation.StunWithDamage:
                    if(c.Event!=CrownCombatEventKind.DamagePreparing || round.Counter || round.Skill || round.ForcedContact ||
                        round.HitStatusRolled || damage.Amount<1 || CrownBuffRules.HasMeleeGuard(c.State,target,damage.DamageTags))return EOnceState.Succeeded;
                    double chance=c.GetBlackBoardDoubleValue("Probability");
                    if(!double.IsFinite(chance) || chance<0 || chance>1)return EOnceState.Failed;
                    round.HitStatusRolled=true;
                    if(CrownCombatRules.NextRandom(c.State,10000)<Math.Round(chance*10000) && target.Hp>0)
                    {
                        damage.FlatAttackBonus+=amount;
                        damage.StunTurns=turns;
                    }
                    return EOnceState.Succeeded;
                case CrownHitStatusOperation.Bleed:
                case CrownHitStatusOperation.Poison:
                    if(!incomingPoison && (c.Event!=CrownCombatEventKind.DamageCompleted || damage.Loss.DamageRoll<=0))
                        return EOnceState.Succeeded;
                    int maximum=checked((int)c.GetBlackBoardLongValue("MaxLayers"));
                    if(maximum<=0)return EOnceState.Failed;
                    if(target.Hp>0)
                    {
                        var kind=operation==CrownHitStatusOperation.Poison?CrownBuffKind.Poisoned:CrownBuffKind.Bleeding;
                        if(kind==CrownBuffKind.Poisoned)
                            amount=CrownAttributeRules.ForUnit(c.Unit).Attribute(ECrownAttribute.PoisonDamage).Value(1,baseValue:amount);
                        CrownBuffRules.AddLifeLossLayer(kind,c.Unit,target,c.SkillId,amount,turns,maximum);
                    }
                    return EOnceState.Succeeded;
                default:return EOnceState.Failed;
            }
        }
    }

    [TaskComment("执行已具备科技能力的事件效果，参数来自本次事件黑板；错误事件或操作失败")]
    public sealed class TaskOnceCrownTechnologyEffect : TaskOnceBase
    {
        public ECrownTechnologyEffect Operation;
        public enum EField { Operation }
        protected override void RegisterFields()=>RegisterField(EField.Operation,Operation,(field,context)=>Operation=ReadEnum<ECrownTechnologyEffect>(field,context));
        protected override EOnceState OnExecute()=>CrownTechnologyEffects.Execute((TaskContextCrownBuff)TaskContext,Operation)?EOnceState.Succeeded:EOnceState.Failed;
        protected override void OnTaskCollect()=>Operation=ECrownTechnologyEffect.Invalid;
    }
}
