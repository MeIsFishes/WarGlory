using System;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownCompanionRules
    {
        internal const float LeapSeconds=.4f;
        internal static bool Release(CrownUnitState owner,CrownUnitState companion,CrownSummonCsvData definition,CrownSkillCsvData skill)
        {
            if(definition.InheritLevel)
            {
                companion.HeroLevel=owner.HeroLevel;
                CrownSkillRules.LevelChanged(companion);
                var stats=CrownBoardRules.UnitData(companion);
                companion.Hp=stats.Hp;
                companion.Sp=stats.SpMax;
            }
            if(string.IsNullOrEmpty(definition.SeparationSource))return false;
            if(CrownFollowUpRules.Used(owner))
            {
                companion.Acted=companion.Moved=true;
                companion.MovementSpent=CrownBoardRules.UnitData(companion).Move;
            }
            // The owner remains separated until the ability ends, even if the companion dies.
            CrownAttributeRules.SetTemporary(owner,new CrownAttributeSource{
                Id=definition.SeparationSource,Description=skill.DisplayName,
                AttackIdsOverride=definition.SeparatedAttacks});
            CrownUnitChanges.Detail(owner);
            return true;
        }

        internal static void Recall(CrownBattleState state,int player)
        {
            for(int i=state.Units.Count-1;i>=0;i--)
            {
                var unit=state.Units[i];
                if(unit.Summon==null || unit.Hp<=0 || player>=0 && unit.Owner!=player)continue;
                var definition=DataApi.GetData<CrownSummonCsvData>(unit.Summon.DefinitionId);
                if(string.IsNullOrEmpty(definition?.OwnerState))continue;
                var owner=state.UnitById(unit.Summon.SummonerId);
                if(owner==null || owner.Hp<=0 || owner.Owner!=unit.Owner ||
                    state.Armies[owner.Owner].Progression.AbilityModelState!=definition.OwnerState)
                    CrownSummonRules.Remove(state,unit,"owner state ended");
            }
        }

        internal static void Settle(CrownBattleState state)
        {
            foreach(var death in state.PendingAttackDeaths)
            {
                var modifier=CrownAttackCsvData.Find(death.AttackId)?.KillHealModifier;
                if(string.IsNullOrEmpty(modifier))continue;
                var actor=state.UnitById(death.ActorId);
                if(actor==null || !death.IsEnemyKillBy(state,actor))continue;
                var owner=actor.Summon==null?actor:state.UnitById(actor.Summon.SummonerId);
                if(owner==null)continue;
                int heal=CrownHeroRules.ModifierAmount(owner,modifier);
                if(heal<=0)continue;
                if(actor.Hp>0)CrownHealingRules.ApplySingle(state,actor,actor,heal,regeneration:true,fetch:true);
                if(owner!=actor && owner.Hp>0)CrownHealingRules.ApplySingle(state,owner,owner,heal,regeneration:true,fetch:true);
            }
            bool recall=false;
            foreach(var unit in state.Units)
            {
                if(unit.Hp>0)continue;
                foreach(var owned in unit.Skills)
                {
                    var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                    if(skill==null)continue;
                    if(CrownAttackCsvData.Find(skill.AttackId)?.MarkSkillId==owned.Id)CrownMarkRules.ClearMark(state,unit.Id);
                    if(string.IsNullOrEmpty(skill.SummonId))continue;
                    var definition=DataApi.GetData<CrownSummonCsvData>(skill.SummonId);
                    if(!string.IsNullOrEmpty(definition.SeparationSource))CrownBuffRules.ClearSource(unit,definition.SeparationSource);
                    recall|=!string.IsNullOrEmpty(definition.OwnerState);
                }
            }
            if(recall)Recall(state,-1);
        }
    }

    internal static class CrownFollowUpRules
    {
        internal const float PounceSeconds=.16f;
        const int Followed=4; // Lower bits track ordinary melee and ranged use.
        internal static bool Used(CrownUnitState unit)=>(unit.UsedFirstAttackModes&Followed)!=0;
        internal static void Reset(CrownUnitState unit)=>unit.UsedFirstAttackModes&=~Followed;
        internal static void Record(CrownUnitState unit)=>unit.UsedFirstAttackModes|=Followed;

        internal static string Resolve(CrownUnitState unit,CrownUnitState target,ref string opening)
        {
            if(CrownAttackCsvData.Find(opening)?.BlockFollowUp==true)return null;
            foreach(var id in CrownBoardRules.UnitData(unit).AttackIds)
            {
                var attack=CrownAttackCsvData.Find(id);
                if(string.IsNullOrEmpty(attack?.FollowUpModifier))continue;
                int range=CrownHeroRules.ModifierAmount(unit,attack.FollowUpModifier);
                if(range<=0)continue;
                int distance=CrownBoardRules.Distance(unit,unit.Cell,target);
                if(distance>range)continue;
                if(distance==1 && !string.IsNullOrEmpty(attack.CloseOpeningId))opening=attack.CloseOpeningId;
                return id;
            }
            return null;
        }
    }

    internal static class CrownMarkRules
    {
        // Stable attribute source for saved marks. One active target per actor.
        const string MarkPrefix="buff:blake.prey:";
        internal static bool Applies(string id)=>!string.IsNullOrEmpty(CrownAttackCsvData.Find(id)?.MarkSkillId);
        static string SourceSkill(CrownUnitBuff mark)=>string.IsNullOrEmpty(mark.MarkSkillId)?CrownBattleMigration.LegacyMarkSkill:mark.MarkSkillId;

        internal static void ClearMark(CrownBattleState state,int id)
        {
            string key=MarkPrefix+id;
            foreach(var target in state.Units)
                for(int i=0;i<target.Buffs.Count;i++)
                    if(target.Buffs[i].SourceId==key){CrownBuffRules.ClearSource(target,key);break;}
        }

        internal static CrownUnitBuff OnHit(CrownBattleState state,CrownUnitState actor,CrownUnitState target,CrownAttackCsvData attack)
        {
            if(!string.IsNullOrEmpty(attack.MarkSkillId))
            {
                ClearMark(state,actor.Id);
                if(target.Hp<=0 || actor.Hp<=0)return default;
                var skill=DataApi.GetData<CrownSkillCsvData>(attack.MarkSkillId);
                int bonus=CrownHeroRules.ModifierAmount(actor,skill.EffectBlackboard.GetString("MarkModifier"));
                if(bonus==0)bonus=(int)skill.EffectBlackboard.GetLong("BiteBonus");
                var source=new CrownAttributeSource{Id=MarkPrefix+actor.Id,Description=skill.DisplayName};
                CrownBuffRules.SetTimedAttributes(target,source,actor.Owner,CrownBuffRules.OwnTurn(state,actor.Owner)+1,
                    atSourceTurnStart:true,sourceActorId:actor.Id,iconKey:skill.IconKey,negative:true,
                    description:LocApi.GetLocText(skill.EffectBlackboard.GetString("MarkDescription"),bonus));
                int index=target.Buffs.FindIndex(b=>b.SourceId==source.Id);
                var mark=target.Buffs[index];mark.MarkSkillId=skill.Id;mark.EffectAmount=bonus;target.Buffs[index]=mark;return mark;
            }
            else if(!string.IsNullOrEmpty(attack.ConsumeMarkId))
            {
                int id=actor.Summon?.SummonerId??actor.Id;
                for(int i=0;i<target.Buffs.Count;i++)
                {
                    var mark=target.Buffs[i];
                    if(mark.SourceActorId!=id || mark.EffectAmount<=0 || !IsMark(mark) || SourceSkill(mark)!=attack.ConsumeMarkId)continue;
                    mark.EffectAmount=0;
                    mark.EffectDescription=LocApi.GetLocText(DataApi.GetData<CrownSkillCsvData>(attack.ConsumeMarkId).EffectBlackboard.GetString("SpentDescription"));
                    target.Buffs[i]=mark;
                    CrownUnitChanges.Detail(target);
                    return mark;
                }
            }
            return default;
        }

        internal static bool IsMark(CrownUnitBuff buff)=>buff.SourceId?.StartsWith(MarkPrefix,StringComparison.Ordinal)==true;

        // Change only the presenting copies. A later order may already have changed the live target.
        internal static void PresentMark(CrownBattleComponent battle,CrownBattleEvent hit,CrownUnitState target)
        {
            var mark=hit.SpellStatus;
            if(Applies(hit.AttackId))
                foreach(var unit in battle.VisualUnits)
                    for(int i=unit.Buffs.Count-1;i>=0;i--)
                        if(unit.Buffs[i].SourceActorId==hit.Actor && IsMark(unit.Buffs[i]))unit.Buffs.RemoveAt(i);
            if(target==null || hit.HpAfter<=0 || !IsMark(mark))return;
            for(int i=0;i<target.Buffs.Count;i++)
                if(target.Buffs[i].SourceId==mark.SourceId){target.Buffs[i]=mark;return;}
            target.Buffs.Add(mark);
        }

        internal static void ApplyMark(CrownBattleState state,CrownUnitState actor,CrownUnitState target,CrownAttackData data)
        {
            if((data.Profile.EffectiveTags&ECrownAttackTag.Melee)==0)return;
            int bonus=0;string sourceKey=null;
            foreach(var mark in target.Buffs)
            {
                if(!IsMark(mark))continue;
                var hunter=state.UnitById(mark.SourceActorId);
                if(hunter==null || hunter.Hp<=0 || hunter.Owner!=mark.SourcePlayer)continue;
                var skill=DataApi.GetData<CrownSkillCsvData>(SourceSkill(mark));
                if(skill==null)continue;
                int amount=0;
                if(actor==hunter || actor.Summon?.SummonerId==hunter.Id)
                {
                    if(data.Profile.Definition.ConsumeMarkId==skill.Id)amount=mark.EffectAmount;
                }
                else if(actor.Owner>=0 && (actor.Summon==null || string.IsNullOrEmpty(DataApi.GetData<CrownSummonCsvData>(actor.Summon.DefinitionId)?.SeparationSource)) &&
                    CrownTeamRules.SameTeam(state,hunter.Owner,actor.Owner) &&
                    CrownUnitModelRules.ForVisual(CrownBoardRules.UnitData(actor).VisualId).Blackboard?.GetString("OwnerAbilityState")==skill.EffectBlackboard.GetString("AllyState"))
                {
                    int pack=CrownHeroRules.ModifierAmount(hunter,skill.EffectBlackboard.GetString("AllyModifier"));
                    if(pack>0)data.PackHunt=true;
                    amount=pack;
                }
                if(amount>bonus){bonus=amount;sourceKey=skill.NameKey;}
            }
            if(bonus==0)return;
            data.Bonus+=bonus;
            data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.DamageBonus,Amount=bonus,
                LocKey="CROWN_ATTACK_FACTOR_SOURCE",SourceLocKey=sourceKey});
        }
    }
}
