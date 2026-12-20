using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownBuffRules
    {
        internal static bool ValidFreeze(CrownSkillCsvData skill)=>skill.EffectBlackboard.GetLong("FreezeOwnTurns") is >=1 and <=int.MaxValue;
        private const string StunnedSource = "status:stunned";
        private const string BloodlustSource = "status:bloodlust";
        private const string BloodlustAttackSource = BloodlustSource + ":attack";

        public static bool IsStunned(CrownUnitState unit)
            => unit != null && unit.Buffs.Exists(buff => buff.Kind == CrownBuffKind.Stunned);

        public static bool IsBurning(CrownUnitState unit)
            => unit != null && unit.Buffs.Exists(buff => buff.Kind == CrownBuffKind.Burning);

        internal static void DispelBurning(CrownUnitState unit)
            {if(unit.Buffs.RemoveAll(buff => buff.Kind == CrownBuffKind.Burning)>0)CrownUnitChanges.Detail(unit);}

        internal static void Stun(CrownBattleState state, CrownUnitState target, int turns, CrownUnitState caster=null)
        {
            CrownAttributeRules.SetTemporary(target, new CrownAttributeSource
            {
                Id = StunnedSource,
                Description = LocApi.GetLocText("CROWN_STATUS_STUNNED"),
                AttackExcludedTags = ECrownAttackTag.Healing,
                IncomingRollRules = new[] { new CrownAttackRollModifier { Advantage = 1 } }
            });
            StoreStatus(target, new CrownUnitBuff
            {
                Kind = CrownBuffKind.Stunned,
                SourceId = StunnedSource, SourceActorId = caster?.Id??0, SourcePlayer = caster?.Owner??-1,
                ExpiresOnOwnTurn = checked(OwnTurn(state, target.Owner) + turns -
                    (target.Owner == state.CurrentPlayer ? 1 : 0))
            });
        }

        internal static void Ignite(CrownUnitState caster, CrownUnitState target, string skillId, int amount, int turns)
        {
            StoreStatus(target, new CrownUnitBuff
            {
                Kind = CrownBuffKind.Burning, SourceId = skillId, SourcePlayer = caster.Owner,
                SourceActorId = caster.Id, EffectAmount = amount, Stacks = turns
            });
        }

        private static void TickBurning(CrownBattleState state, int player)
        {
            bool resolved = false;
            foreach (var unit in state.Units)
            {
                if (unit.Owner != player || unit.Hp <= 0) continue;
                int index = unit.Buffs.FindIndex(buff => buff.Kind == CrownBuffKind.Burning);
                if (index < 0) continue;
                var burn = unit.Buffs[index];
                if (--burn.Stacks <= 0) unit.Buffs.RemoveAt(index);
                else unit.Buffs[index] = burn;
                CrownCombatRules.ApplyAreaDamage(state, burn.SourceActorId, burn.SourcePlayer, unit,
                    burn.EffectAmount, burn.SourceId, CrownHitType.FireLight,
                    CrownHitPresentationOptions.KeepFacing | CrownHitPresentationOptions.KeepPosition |
                    CrownHitPresentationOptions.BurningTick);
                resolved = true;
            }
            if (resolved) CrownCombatRules.CollectDead(state);
        }

        internal static void AddLifeLossLayer(CrownBuffKind kind,CrownUnitState source,CrownUnitState target,string skillId,int amount,int turns,int maximumLayers)
        {
            if(kind is not (CrownBuffKind.Bleeding or CrownBuffKind.Poisoned) || maximumLayers<1 || turns<1 || amount<1)
                throw new System.ArgumentException("Invalid life loss layer");
            int count;
            do
            {
                count=0;
                int earliest=-1;
                for(int i=0;i<target.Buffs.Count;i++)
                {
                    var layer=target.Buffs[i];
                    if(layer.Kind!=kind)continue;
                    count++;
                    if(earliest<0 || layer.Stacks<target.Buffs[earliest].Stacks)earliest=i;
                }
                // An older snapshot may already exceed the current cap.
                if(count>=maximumLayers)target.Buffs.RemoveAt(earliest);
            }
            while(count>maximumLayers);
            target.Buffs.Add(new CrownUnitBuff{Kind=kind,SourceId=skillId,SourceActorId=source.Id,
                SourcePlayer=source.Owner,EffectAmount=amount,Stacks=turns});
            CrownUnitChanges.Detail(target);
        }

        private static void TickLifeLossLayers(CrownBattleState state,int player)
        {
            bool resolved=false;
            foreach(var unit in state.Units)
            {
                if(unit.Owner!=player || unit.Hp<=0)continue;
                // Resolve each kind once, in order of first appearance, even with interleaved stacks.
                CrownBuffKind? settled=null;
                for(int i=0;i<unit.Buffs.Count && unit.Hp>0;i++)
                {
                    var kind=unit.Buffs[i].Kind;
                    if(kind==settled || kind is not (CrownBuffKind.Bleeding or CrownBuffKind.Poisoned))continue;
                    long total=0;
                    var source=unit.Buffs[i];
                    for(int j=i;j<unit.Buffs.Count;)
                    {
                        var layer=unit.Buffs[j];
                        if(layer.Kind!=kind){j++;continue;}
                        // Credit the last contributor, stopping at the lethal threshold.
                        if(total<unit.Hp)source=layer;
                        total+=layer.EffectAmount;
                        if(--layer.Stacks<=0)unit.Buffs.RemoveAt(j);
                        else unit.Buffs[j++]=layer;
                    }
                    CrownUnitChanges.Detail(unit);
                    CrownCombatRules.ApplyEffectLifeLoss(state,source.SourceActorId,source.SourcePlayer,unit,
                        (int)System.Math.Min(int.MaxValue,total),source.SourceId);
                    resolved=true;
                    if(settled.HasValue)break;
                    settled=kind;
                    i--; // The next kind may have shifted into this slot.
                }
            }
            if(resolved)CrownCombatRules.CollectDead(state);
        }

        internal static void Bloodlust(CrownBattleState state, CrownUnitState caster, CrownUnitState target, int move, int advantage, int turns)
        {
            string name = LocApi.GetLocText("CROWN_GEORI_BLOODLUST_NAME");
            int expiry = checked(OwnTurn(state,caster.Owner) + turns - 1);
            string duration = turns == 1 ? LocApi.GetLocText("CROWN_HERO_BUFF_CURRENT_TURN") :
                LocApi.GetLocText("CROWN_BLOODLUST_EXPIRY",expiry);
            var movement = new CrownAttributeSource
            {
                Id = BloodlustSource,
                Description = name,
                Duration = duration
            };
            movement.Changes.Add(new CrownAttributeChange { Attribute = ECrownAttribute.Move, Flat = move, Multiplier = 1 });
            CrownAttributeRules.SetTemporary(target, movement);
            CrownAttributeRules.SetTemporary(target, new CrownAttributeSource
            {
                Id = BloodlustAttackSource,
                Description = name,
                Duration = duration,
                AttackExcludedTags = ECrownAttackTag.Healing,
                RollRules = new[] { new CrownAttackRollModifier { Advantage = advantage } }
            });
            StoreStatus(target, new CrownUnitBuff { Kind = CrownBuffKind.Bloodlust, SourceId = BloodlustSource, SourcePlayer = caster.Owner, SourceActorId = caster.Id, EffectAmount = move, ExpiresOnOwnTurn = expiry });
        }

        internal static void StoreStatus(CrownUnitState unit, CrownUnitBuff status)
        {
            int index = unit.Buffs.FindIndex(buff => buff.Kind == status.Kind &&
                (status.Kind!=CrownBuffKind.LifeDrainProgress || buff.SourceId==status.SourceId));
            if (index < 0) unit.Buffs.Add(status);
            else unit.Buffs[index] = status;
            unit.CombatStatus=default;
            CrownUnitChanges.Detail(unit);
        }
    }
}
