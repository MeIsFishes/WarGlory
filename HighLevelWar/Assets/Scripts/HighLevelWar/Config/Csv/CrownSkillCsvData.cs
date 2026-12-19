using System;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public enum ECrownSkillTarget { Instant, Enemy, Friendly, Cell }
    public enum ECrownSkillType { Attack, Heal, Other }
    public enum ECrownSkillActivation { Active, Passive }
    public enum ECrownSkillCastMode { Default, Self, SelfCell }
    public enum ECrownSkillAiPolicy
    {
        Default, SiegeShot, ThrowAlly, Spirits, ScatterShot, Hunt, Pounce, Charge, ContactCharge, Prayer,
        PowerStrike, FrostBreath, HornToss, ChaosOrb, Ward, Outpost, Blunderbuss, Poison, Meal,
        SharedRecovery, RefreshAlly, Drink, Fanaticism, Reload, Assemble, Disassemble, Stall, Forge,
        Barricade, HolyWater, HealPotion, PowerPotion, FatiguePotion, GuardedVolley, ThreatVolley, MobileChain
    }
    public enum ECrownStatusValue { None, Primary, Move, MoveText, Damage, Armor, Promotion }

    public sealed class CrownSkillCsvData : CsvDataBase<CrownSkillCsvData>
    {
        public CrownDelayedAreaSpec DelayedArea;
        private System.Collections.Generic.Dictionary<string,string> loadoutModels;
        internal bool SupportsLoadout(string unitId)=>loadoutModels?.ContainsKey(unitId)==true;
        internal string LoadoutModel(string unitId,string models)
        {
            var lookup=models==EffectBlackboard.GetString("Models") && loadoutModels!=null?loadoutModels:ParseLoadouts(models);
            return lookup.TryGetValue(unitId,out string visual)?visual:null;
        }
        private static System.Collections.Generic.Dictionary<string,string> ParseLoadouts(string models)
        {
            var result=new System.Collections.Generic.Dictionary<string,string>(StringComparer.Ordinal);
            foreach(string pair in models.Split('|',StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts=pair.Split('=');
                if(parts.Length!=2 || !result.TryAdd(parts[0],parts[1]))throw new ArgumentException("Invalid loadout: "+pair);
            }
            return result;
        }
        private string[] relocationModels=Array.Empty<string>();
        internal bool AllowsRelocationModel(string visualId)
            =>relocationModels.Length==0 || Array.IndexOf(relocationModels,visualId)>=0;

        public string Id,NameKey,DescriptionKey,IconKey,CastCellTask,TargetTask,EffectTask,AttackId,AnimationGroup;
        public string RequiredBuff,SummonId,SpCostModifier;
        public string[] ModelIds=Array.Empty<string>();
        public string ChannelTask,ChannelAnimationGroup;
        public string ChannelStartAudioKey;
        public float ChannelStartAudioVolume=1;
        public bool ChannelHealing=>SkillType==ECrownSkillType.Heal && !string.IsNullOrWhiteSpace(ChannelTask);
        public string PreviewTargetTask;
        public ECrownSkillCastMode CastMode;
        public string CastConditionTask;
        public TaskBlackboardInjection CastConditionBlackboard=TaskBlackboardInjection.Empty;
        public TaskBlackboardInjection PreviewTargetBlackboard=TaskBlackboardInjection.Empty;
        public ECrownSkillActivation Activation;
        public string PassiveTask,LevelChangedTask;
        public TaskBlackboardInjection PassiveBlackboard=TaskBlackboardInjection.Empty;
        public bool IsPassive=>Activation==ECrownSkillActivation.Passive;
        public Vector4 IconUv=new Vector4(0,0,1,1);
        public bool CancelChannel,UsesAttackAction;
        public bool FreeAttackActionOnSelf=>UsesAttackAction && CastCellBlackboard.GetLong("FreeAttackActionOnSelf")!=0;
        public ECrownSkillType SkillType;
        public int SpCost,Cooldown,GoldCost,FoodCost;
        public TaskBlackboardInjection CastTargetBlackboard=TaskBlackboardInjection.Empty,CastEffectBlackboard=TaskBlackboardInjection.Empty;
        public TaskBlackboardInjection CastCellBlackboard=TaskBlackboardInjection.Empty,TargetBlackboard=TaskBlackboardInjection.Empty,EffectBlackboard=TaskBlackboardInjection.Empty;
        // Custom effects carry their own payload in the task input. Normal weapon impacts (charge)
        // keep using the equipped attack and are not a second skill attack.
        public string PayloadId
        {
            get
            {
                if(IsPassive)return null;
                if(!string.IsNullOrEmpty(AttackId))return AttackId;
                foreach(var entry in EffectBlackboard.Entries)
                    if(entry.Key is "AttackId" or "HealingAttackId" or "TossImpactAttackId" or "RelocationHealAttackId")
                        return entry.StringValue;
                return null;
            }
        }
        public ECrownSkillAiPolicy AiPolicy;
        public string StatusDisplay;
        public ECrownStatusValue StatusValue;
        public bool StatusNegative;
        public string DisplayName=>LocApi.GetLocText(NameKey);
        public string Description=>CrownTechnologyText.Get(DescriptionKey,IsPassive?PassiveBlackboard:EffectBlackboard,this);
        public override string GetDataGroup()=>"Crown";
        public override string[] GetTableNames()=>new[]{"CrownSkillCsvData"};
        public override EDataLoad GetDataLoadType()=>EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id));NameKey=GetStringFromKey(nameof(NameKey));DescriptionKey=GetStringFromKey(nameof(DescriptionKey));
            ModelIds=GetStringFromKey(nameof(ModelIds),"").Split(';',StringSplitOptions.RemoveEmptyEntries);
            AiPolicy=ParseEnumFromKey<ECrownSkillAiPolicy>(nameof(AiPolicy),ECrownSkillAiPolicy.Default);
            StatusDisplay=GetStringFromKey(nameof(StatusDisplay),"");
            StatusValue=ParseEnumFromKey<ECrownStatusValue>(nameof(StatusValue),ECrownStatusValue.None);
            StatusNegative=ParseIntFromKey(nameof(StatusNegative),0)!=0;
            Activation=ParseEnumFromKey<ECrownSkillActivation>(nameof(Activation),ECrownSkillActivation.Active);
            PassiveTask=GetStringFromKey(nameof(PassiveTask),"");
            LevelChangedTask=GetStringFromKey(nameof(LevelChangedTask),"");
            PassiveBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(PassiveBlackboard));
            IconKey=GetStringFromKey(nameof(IconKey));CastCellTask=GetStringFromKey(nameof(CastCellTask));
            if(!string.IsNullOrEmpty(GetStringFromKey(nameof(CastMode),"")))
                CastMode=ParseEnumFromKey<ECrownSkillCastMode>(nameof(CastMode));
            CastConditionTask=GetStringFromKey(nameof(CastConditionTask),"");
            if(!string.IsNullOrEmpty(GetStringFromKey(nameof(CastConditionBlackboard),"")))
                CastConditionBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(CastConditionBlackboard));
            IconUv=ParseVector4FromKey(nameof(IconUv),new Vector4(0,0,1,1));
            TargetTask=GetStringFromKey(nameof(TargetTask));EffectTask=GetStringFromKey(nameof(EffectTask));AttackId=GetStringFromKey(nameof(AttackId));
            PreviewTargetTask=GetStringFromKey(nameof(PreviewTargetTask),"");
            PreviewTargetBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(PreviewTargetBlackboard));
            AnimationGroup=GetStringFromKey(nameof(AnimationGroup));RequiredBuff=GetStringFromKey(nameof(RequiredBuff));
            SummonId=GetStringFromKey(nameof(SummonId));SpCostModifier=GetStringFromKey(nameof(SpCostModifier));
            ChannelTask=GetStringFromKey(nameof(ChannelTask));ChannelAnimationGroup=GetStringFromKey(nameof(ChannelAnimationGroup));
            ChannelStartAudioKey=GetStringFromKey(nameof(ChannelStartAudioKey),"");
            ChannelStartAudioVolume=ParseFloatFromKey(nameof(ChannelStartAudioVolume),1);
            CancelChannel=ParseIntFromKey(nameof(CancelChannel),0)!=0;
            SkillType=IsPassive?ECrownSkillType.Other:ParseEnumFromKey<ECrownSkillType>(nameof(SkillType));
            if(!IsPassive && SkillType!=ECrownSkillType.Other && string.IsNullOrEmpty(EffectTask))
                EffectTask="CrownSkillCatapult";
            GoldCost=ParseIntFromKey(nameof(GoldCost),0);
            FoodCost=string.IsNullOrWhiteSpace(GetStringFromKey(nameof(FoodCost),""))?0:ParseIntFromKey(nameof(FoodCost));
            SpCost=ParseIntFromKey(nameof(SpCost));Cooldown=ParseIntFromKey(nameof(Cooldown),0);UsesAttackAction=ParseIntFromKey(nameof(UsesAttackAction))!=0;
            CastTargetBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(CastTargetBlackboard));
            CastEffectBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(CastEffectBlackboard));
            CastCellBlackboard=StageInputs(nameof(CastCellBlackboard),CastTargetBlackboard,CastEffectBlackboard);
            TargetBlackboard=StageInputs(nameof(TargetBlackboard),CastTargetBlackboard);
            EffectBlackboard=StageInputs(nameof(EffectBlackboard),CastEffectBlackboard);
            if(!string.IsNullOrEmpty(PreviewTargetTask) && PreviewTargetTask==TargetTask && PreviewTargetBlackboard.Count==0)
                PreviewTargetBlackboard=TargetBlackboard;
            if(EffectTask=="CrownSkillWeaponLoadout")loadoutModels=ParseLoadouts(EffectBlackboard.GetString("Models"));
            string models=EffectBlackboard.GetString("RelocationTargetModels");
            relocationModels=string.IsNullOrEmpty(models)?Array.Empty<string>():models.Split('|');
            Validate();DelayedArea=CrownDelayedAreaSpec.Parse(EffectBlackboard);DataApi.SetData(Id,this);
        }
        // Combine immutable inputs once at load. Execution contexts never share mutable entries.
        private TaskBlackboardInjection StageInputs(string column,TaskBlackboardInjection shared,TaskBlackboardInjection extra=null)
        {
            string text=GetStringFromKey(column,"");
            if(shared.Count>0)text=text.Length==0?shared.Serialize():shared.Serialize()+";"+text;
            if(extra!=null && extra.Count>0)text=text.Length==0?extra.Serialize():extra.Serialize()+";"+text;
            if(!TaskBlackboardInjection.TryParse(text,out var result,out var error))
                throw new ArgumentException($"{Id} {column}: {error}");
            return result;
        }
        public void Validate()
        {
            if(string.IsNullOrWhiteSpace(ChannelTask)!=string.IsNullOrWhiteSpace(ChannelAnimationGroup) ||
                IsPassive && !string.IsNullOrEmpty(ChannelTask))throw new ArgumentException("Invalid channel Task definition: "+Id);
            if(!string.IsNullOrWhiteSpace(ChannelStartAudioKey) && (string.IsNullOrWhiteSpace(ChannelTask) ||
                !(ChannelStartAudioVolume>=0 && ChannelStartAudioVolume<=1)))
                throw new ArgumentException("Invalid channel start sound: "+Id);
            if(float.IsNaN(IconUv.x) || float.IsNaN(IconUv.y) || float.IsNaN(IconUv.z) || float.IsNaN(IconUv.w) ||
                IconUv.x<0 || IconUv.y<0 || IconUv.z<=0 || IconUv.w<=0 || IconUv.x+IconUv.z>1.00001f || IconUv.y+IconUv.w>1.00001f)
                throw new ArgumentException("Invalid skill icon crop: "+Id);
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(NameKey) || string.IsNullOrWhiteSpace(DescriptionKey) ||
                string.IsNullOrWhiteSpace(IconKey) || !Enum.IsDefined(typeof(ECrownSkillActivation),Activation) ||
                !Enum.IsDefined(typeof(ECrownSkillCastMode),CastMode))
                throw new ArgumentException("Invalid skill identity: "+Id);
            if(CastTargetBlackboard.Count>0 && string.IsNullOrEmpty(TargetTask))
                throw new ArgumentException("Shared targeting inputs require a target task: "+Id);
            if(IsPassive)
            {
                if(PassiveBlackboard.GetString("EffectTask")=="CrownNearbyDeathHeal" &&
                    (PassiveBlackboard.GetLong("DeathRadius",-1)<0 || PassiveBlackboard.GetLong("SelfHeal",-1)<0))
                    throw new ArgumentException("Invalid nearby death inputs: "+Id);
                if(string.IsNullOrWhiteSpace(PassiveTask) || !string.IsNullOrEmpty(CastCellTask) || !string.IsNullOrEmpty(TargetTask) ||
                    !string.IsNullOrEmpty(EffectTask) || !string.IsNullOrEmpty(AttackId) || SpCost!=0 || GoldCost!=0 || FoodCost!=0 || Cooldown!=0 || UsesAttackAction ||
                    !string.IsNullOrEmpty(RequiredBuff) || !string.IsNullOrEmpty(AnimationGroup) || !string.IsNullOrEmpty(SummonId) ||
                    !string.IsNullOrEmpty(SpCostModifier) || CancelChannel || CastCellBlackboard.Entries.Count>0 ||
                    TargetBlackboard.Entries.Count>0 || EffectBlackboard.Entries.Count>0 ||
                    !string.IsNullOrEmpty(PreviewTargetTask) || PreviewTargetBlackboard.Entries.Count>0 ||
                    CastMode!=ECrownSkillCastMode.Default || !string.IsNullOrEmpty(CastConditionTask) || CastConditionBlackboard.Entries.Count>0)
                    throw new ArgumentException("Passive skill requires only its mount task and blackboard: "+Id);
                return;
            }
            if(!string.IsNullOrEmpty(PassiveTask) || !string.IsNullOrEmpty(LevelChangedTask) || PassiveBlackboard.Entries.Count>0 ||
                string.IsNullOrWhiteSpace(CastCellTask) || string.IsNullOrWhiteSpace(EffectTask) ||
                !Enum.IsDefined(typeof(ECrownSkillType),SkillType) || SpCost<0 || GoldCost<0 || FoodCost<0 || Cooldown<0 ||
                SkillType!=ECrownSkillType.Other && string.IsNullOrWhiteSpace(AttackId) ||
                SkillType==ECrownSkillType.Other && (!string.IsNullOrEmpty(AttackId) || !string.IsNullOrEmpty(TargetTask)))
                throw new ArgumentException("Invalid skill: "+Id);
            foreach(var input in EffectBlackboard.Entries)
                if(input.Key is "SummonId" or "RequiredBuff")
                    throw new ArgumentException($"Use the {input.Key} column for {Id}");
            CrownSkillRules.ValidateInputs(this);
            if(!string.IsNullOrEmpty(RequiredBuff) && (!Enum.TryParse<CrownBuffKind>(RequiredBuff,out var kind) || !Enum.IsDefined(typeof(CrownBuffKind),kind)))
                throw new ArgumentException("Invalid skill buff: "+Id);
            if(string.IsNullOrEmpty(PreviewTargetTask) && PreviewTargetBlackboard.Entries.Count>0 ||
                !string.IsNullOrEmpty(PreviewTargetTask) && (SkillType==ECrownSkillType.Other || string.IsNullOrEmpty(TargetTask)))
                throw new ArgumentException("Invalid skill target preview: "+Id);
            if(string.IsNullOrWhiteSpace(CastConditionTask) && CastConditionBlackboard.Entries.Count>0)
                throw new ArgumentException("Skill condition parameters require a Task: "+Id);
        }
    }
}
