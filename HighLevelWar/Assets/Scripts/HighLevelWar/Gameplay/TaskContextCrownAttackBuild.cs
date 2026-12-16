using System;
using BbxCommon;
namespace HighLevelWar
{
    public sealed class TaskContextCrownAttackBuild : TaskContextBase
    {
        public CrownAttackData AttackData;
        public enum EField { AttackData }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields()=>RegisterObject(EField.AttackData,AttackData);
        protected override void OnContextCollect()=>AttackData=null;
    }
    [TaskComment("纯构建攻击数值与护甲策略，不执行伤害或随机抽样")]
    public sealed class TaskOnceCrownAttackBuild : TaskOnceBase
    {
        public CrownAttackData Data;
        public bool Healing,IgnoreArmor;
        public int IgnoreArmorPercent;
        public string BonusLocKey,ArmorLocKey,ReductionLocKey;
        public int DirectionalDepth;
        public string DirectionalUp,DirectionalDown,DirectionalSide;
        public bool DirectionalMirrorLeft;
        public enum EField { Data,Healing,IgnoreArmor,BonusLocKey,ArmorLocKey,ReductionLocKey,IgnoreArmorPercent,
            DirectionalDepth,DirectionalUp,DirectionalDown,DirectionalSide,DirectionalMirrorLeft }
        protected override void RegisterFields()
        {
            RegisterField(EField.Data,Data,(f,c)=>Data=ReadValue<CrownAttackData>(f,c));
            RegisterField(EField.DirectionalDepth,DirectionalDepth,(f,c)=>DirectionalDepth=ReadInt(f,c));
            RegisterField(EField.DirectionalUp,DirectionalUp,(f,c)=>DirectionalUp=ReadString(f,c));
            RegisterField(EField.DirectionalDown,DirectionalDown,(f,c)=>DirectionalDown=ReadString(f,c));
            RegisterField(EField.DirectionalSide,DirectionalSide,(f,c)=>DirectionalSide=ReadString(f,c));
            RegisterField(EField.DirectionalMirrorLeft,DirectionalMirrorLeft,(f,c)=>DirectionalMirrorLeft=ReadBool(f,c));
            RegisterField(EField.IgnoreArmorPercent,IgnoreArmorPercent,(f,c)=>IgnoreArmorPercent=ReadInt(f,c));
            RegisterField(EField.Healing,Healing,(f,c)=>Healing=ReadBool(f,c));RegisterField(EField.IgnoreArmor,IgnoreArmor,(f,c)=>IgnoreArmor=ReadBool(f,c));
            RegisterField(EField.BonusLocKey,BonusLocKey,(f,c)=>BonusLocKey=ReadString(f,c));RegisterField(EField.ArmorLocKey,ArmorLocKey,(f,c)=>ArmorLocKey=ReadString(f,c));
            RegisterField(EField.ReductionLocKey,ReductionLocKey,(f,c)=>ReductionLocKey=ReadString(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Data==null || Healing!=Data.Profile.Definition.IsHealing || IgnoreArmorPercent<0 || IgnoreArmorPercent>100)return EOnceState.Failed;
            var attack=Data.Profile;var target=Data.TargetStats;Data.Factors.Clear();Data.Explanations.Clear();Data.Bonus=Data.Reduction=Data.LastRoll=0;
            Data.Minimum=attack.Minimum;Data.Maximum=attack.Maximum;Data.Strikes=attack.Strikes;Data.Healing=Healing;
            Data.IgnoreArmorPercent=IgnoreArmor?100:IgnoreArmorPercent;
            int penetration=Healing || Data.IgnoreArmorPercent==100?0:attack.ArmorPenetration;
            if(penetration>Data.IgnoreArmorPercent)
            {
                Data.IgnoreArmorPercent=penetration;
                Data.Explanations.Add(new CrownAttackExplanation{LocKey="CROWN_ATTACK_IGNORE_ARMOR_PERCENT",
                    Amount=Data.IgnoreArmorPercent,Tone=ECrownAttackExplanationTone.Bonus});
            }
            Data.Armor=Data.ArmorAgainst(Data.InputArmor);
            if(!Healing && Data.HasTarget)
            {
                var targetTags=Data.TargetTags;
                Data.Bonus=CrownAttackRules.Bonus(attack,targetTags);Data.Reduction=CrownCombatRules.SourceReduction(attack,target);
                foreach(var tag in attack.BonusKinds)
                {
                    if(!CrownAttackRules.MatchesBonusTag(tag,targetTags))continue;
                    int value=attack.BonusForTag(tag);if(value==0)continue;
                    var label=tag&targetTags;
                    if((tag&ECrownUnitTag.Archer)!=0 && (targetTags&ECrownUnitTag.Crossbow)!=0)label|=ECrownUnitTag.Archer;
                    if((label&ECrownUnitTag.Archer)!=0)label&=~ECrownUnitTag.Crossbow;
                    Data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.DamageBonus,Amount=value,LocKey=BonusLocKey,LabelTags=label});
                }
                if(Data.Armor>0)Data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.Armor,Amount=Data.Armor,LocKey=ArmorLocKey});
                if(Data.Reduction>0)Data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.Reduction,Amount=Data.Reduction,LocKey=ReductionLocKey,AttackTags=attack.Tags});
            }
            if(DirectionalDepth!=0 || DirectionalUp!=null || DirectionalDown!=null || DirectionalSide!=null || DirectionalMirrorLeft)
            {
                if(Healing || DirectionalDepth<1 ||
                    string.IsNullOrWhiteSpace(DirectionalUp) || string.IsNullOrWhiteSpace(DirectionalDown) ||
                    string.IsNullOrWhiteSpace(DirectionalSide))return EOnceState.Failed;
                Data.Directional=new CrownDirectionalAttack(DirectionalDepth,DirectionalUp,DirectionalDown,DirectionalSide,DirectionalMirrorLeft);
            }
            Data.MuteDefaultHitSound=TaskContext.GetBlackBoardLongValue("MuteDefaultHitSound")!=0;
            Data.Initialized=true;return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()
        {
            Data=null;Healing=IgnoreArmor=false;IgnoreArmorPercent=0;BonusLocKey=ArmorLocKey=ReductionLocKey=null;
            DirectionalDepth=0;DirectionalUp=DirectionalDown=DirectionalSide=null;DirectionalMirrorLeft=false;
        }
    }
    [TaskComment("仅注册带颜色的本地化攻击说明，不修改结算数值或优劣势")]
    public sealed class TaskOnceCrownAttackExplanation : TaskOnceBase
    {
        public CrownAttackData Data;
        public string LocKey;
        public ECrownAttackExplanationTone Tone;
        public enum EField { Data,LocKey,Tone }
        protected override void RegisterFields()
        {
            RegisterField(EField.Data,Data,(f,c)=>Data=ReadValue<CrownAttackData>(f,c));
            RegisterField(EField.LocKey,LocKey,(f,c)=>LocKey=ReadString(f,c));
            RegisterField(EField.Tone,Tone,(f,c)=>Tone=ReadEnum<ECrownAttackExplanationTone>(f,c));
        }
        protected override EOnceState OnExecute()
        {
            if(Data==null || string.IsNullOrWhiteSpace(LocKey) || !Enum.IsDefined(typeof(ECrownAttackExplanationTone),Tone))return EOnceState.Failed;
            Data.Explanations.Add(new CrownAttackExplanation{LocKey=LocKey,Tone=Tone});
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Data=null;LocKey=null;Tone=default;}
    }
    [TaskComment("向攻击数据声明带本地化键的条件因素，不执行结算")]
    public sealed class TaskOnceCrownAttackFactor : TaskOnceBase
    {
        public CrownAttackData Data;
        public ECrownAttackFactorKind Kind;
        public int Amount;
        public string LocKey;
        public ECrownUnitTag TargetAnyTags,TargetAllTags,TargetExcludedTags;
        public System.Collections.Generic.List<CrownTerrain> TargetTerrains=new();
        public enum EField { Data,Kind,Amount,LocKey,TargetAnyTags,TargetAllTags,TargetExcludedTags,TargetTerrains }
        protected override void RegisterFields()
        {
            RegisterField(EField.Data,Data,(f,c)=>Data=ReadValue<CrownAttackData>(f,c));RegisterField(EField.Kind,Kind,(f,c)=>Kind=ReadEnum<ECrownAttackFactorKind>(f,c));
            RegisterField(EField.Amount,Amount,(f,c)=>Amount=ReadInt(f,c));RegisterField(EField.LocKey,LocKey,(f,c)=>LocKey=ReadString(f,c));
            RegisterField(EField.TargetAnyTags,TargetAnyTags,(f,c)=>TargetAnyTags=ReadEnum<ECrownUnitTag>(f,c));RegisterField(EField.TargetAllTags,TargetAllTags,(f,c)=>TargetAllTags=ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.TargetExcludedTags,TargetExcludedTags,(f,c)=>TargetExcludedTags=ReadEnum<ECrownUnitTag>(f,c));
            RegisterField(EField.TargetTerrains,TargetTerrains,(f,c)=>{TargetTerrains.Clear();ReadList(f,c,TargetTerrains);});
        }
        protected override EOnceState OnExecute()
        {
            if(Data==null || Amount<0 || Kind is not (ECrownAttackFactorKind.Advantage or ECrownAttackFactorKind.Disadvantage))return EOnceState.Failed;
            uint mask=0;
            foreach(var terrain in TargetTerrains)
            {
                if(!Enum.IsDefined(typeof(CrownTerrain),terrain))return EOnceState.Failed;
                mask|=1u<<(int)terrain;
            }
            Data.AddFactor(new CrownAttackFactor{Kind=Kind,Amount=Amount,LocKey=LocKey,TargetAnyTags=TargetAnyTags,TargetAllTags=TargetAllTags,TargetExcludedTags=TargetExcludedTags,TargetTerrainMask=mask});
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){Data=null;Kind=default;Amount=0;LocKey=null;TargetAnyTags=TargetAllTags=TargetExcludedTags=0;TargetTerrains.Clear();}
    }
    [TaskComment("读取现有属性投影的攻防规则并追加同一种结构化因素")]
    public sealed class TaskOnceCrownAttackSourceFactors : TaskOnceBase
    {
        public CrownAttackData Data;
        public string LocKey;
        public enum EField { Data,LocKey }
        protected override void RegisterFields()
        {RegisterField(EField.Data,Data,(f,c)=>Data=ReadValue<CrownAttackData>(f,c));RegisterField(EField.LocKey,LocKey,(f,c)=>LocKey=ReadString(f,c));}
        protected override EOnceState OnExecute()
        {
            if(Data==null)return EOnceState.Failed;
            if(!Data.Healing && Data.Profile.Unit is CrownUnitStats first)
            {
                bool melee=(Data.Profile.Definition.Tags&ECrownAttackTag.Melee)!=0;
                int mask=melee?1:2;
                if((first.UsedFirstAttackModes&mask)==0 && first.CombatAttribute(melee?ECrownAttribute.FirstMeleeAdvantage:ECrownAttribute.FirstRangedAdvantage)>0)
                    Data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.Advantage,Amount=1,LocKey=LocKey,SourceLocKey="CROWN_SKILL_GRIZZIK_SKIRMISHER_NAME"});
            }
            if(Data.Profile.Unit is CrownUnitStats actor)foreach(var entry in actor.RollEntries)
                if(entry.MatchesAttack(Data.Profile))Append(entry,false);
            if(Data.TargetStats is CrownUnitStats target)foreach(var entry in target.IncomingRollEntries)
                if(entry.MatchesIncoming(Data.Profile.Tags,Data.Profile.Unit?.Tags ?? ECrownUnitTag.Building))Append(entry,true);
            if(!Data.Healing && Data.TargetStats is CrownUnitStats defender && defender.HasDodge)
                Data.AddFactor(new CrownAttackFactor{Kind=ECrownAttackFactorKind.Disadvantage,Amount=1,
                    LocKey=LocKey,SourceLocKey="CROWN_ATTRIBUTE_DODGE_ATTACK_ROUNDS"});
            return EOnceState.Succeeded;
        }
        private void Append(CrownAttackRollEntry entry,bool incoming)
        {
            var rule=entry.TargetRule();string source=entry.SourceId;string key=source;
            if(source!=null && source.StartsWith("technology:",StringComparison.Ordinal))key=DataApi.GetData<CrownTechnologyCsvData>(source.Substring(11))?.DisplayNameKey??source;
            else if(source!=null && source.StartsWith("hero-upgrade:",StringComparison.Ordinal))key=DataApi.GetData<CrownHeroUpgradeCsvData>(source.Substring(13))?.NameKey??source;
            else if(source!=null && source.StartsWith("skill:",StringComparison.Ordinal))key=DataApi.GetData<CrownSkillCsvData>(source.Substring(6))?.NameKey??source;
            for(int i=0;i<2;i++)
            {
                var kind=i==0?ECrownAttackFactorKind.Advantage:ECrownAttackFactorKind.Disadvantage;
                int amount=kind==ECrownAttackFactorKind.Advantage?entry.Advantage:entry.Disadvantage;if(amount==0)continue;
                Data.AddFactor(new CrownAttackFactor{Kind=kind,Amount=amount,LocKey=LocKey,SourceId=source,SourceLocKey=key,
                    TargetHpBelowPercent=rule.TargetHpBelowPercent,TargetMinBaseArmor=rule.TargetMinBaseArmor,
                    TargetFromBehind=rule.TargetFromBehind,
                    TargetAnyTags=incoming?0:rule.TargetAnyTags,TargetAllTags=incoming?0:rule.TargetAllTags,TargetExcludedTags=incoming?0:rule.TargetExcludedTags});
            }
        }
        protected override void OnTaskCollect(){Data=null;LocKey=null;}
    }
}
