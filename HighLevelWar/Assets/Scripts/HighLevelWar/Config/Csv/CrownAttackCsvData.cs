using System;
using System.Globalization;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public enum CrownAttackTarget { Enemy, Friendly }
    public enum CrownDamageType { Physical, Magical, Healing, Other }
    public enum CrownHitType { Inherit=-1, Physical=0, FireLight, FireHeavy, FrostLight, FrostHeavy, LightningLight, LightningHeavy, HolyLight, HealingLight }

    /// <summary>One selectable attack or treatment. Units reference ordered attack IDs.</summary>
    public sealed class CrownAttackCsvData : CsvDataBase<CrownAttackCsvData>
    {
        public string Id,AnimationGroupId,ImpactAnimationGroupId,BuildTask;
        public string AttackEffectTask,ProjectileId,ReactionShaderConfig;
        public TaskBlackboardInjection AttackEffectBlackboard=TaskBlackboardInjection.Empty;
        public const string OwnMeleeDamageSource="@melee", OwnRangedDamageSource="@ranged";
        public string DamageSourceAttackId;
        public string FollowUpModifier,CloseOpeningId,MarkSkillId,ConsumeMarkId,KillHealModifier;
        public bool BlockFollowUp;
        public enum Cue { None, Sand, Whistle }
        public Cue VisualCue;
        public readonly struct Sound
        {
            public readonly string Key;
            public readonly float Volume;
            internal Sound(string value)
            {
                var parts=value.Split(';');
                if(parts.Length!=2 || string.IsNullOrWhiteSpace(parts[0]) ||
                   !float.TryParse(parts[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float volume) ||
                   !(volume>=0 && volume<=1))throw new ArgumentException("Invalid attack sound: "+value);
                Key=parts[0];Volume=volume;
            }
        }
        public Sound ReleaseSound,BounceSound,ContactSound,BounceContactSound;
        internal static CrownAttackCsvData Find(string id)=>string.IsNullOrEmpty(id)?null:DataApi.GetData<CrownAttackCsvData>(id);
        internal static bool HasCue(string id,Cue cue)=>Find(id)?.VisualCue==cue;
        public double DamageMultiplier=1;
        public TaskBlackboardInjection BuildBlackboard;
        public string DisplayNameKey,IconKey;
        public string DisplayName { get => LocApi.GetLocText(DisplayNameKey); set => DisplayNameKey=value; }
        public CrownAttackTarget Target;
        public CrownDamageType DamageType;
        public CrownHitType HitType;
        public ECrownAttackTag Tags;
        public int DamageMin, DamageMax, Strikes, MinRange, MaxRange, ScatterCount;
        public int ReloadTurns;
        public float StrikeInterval=CrownAttackTimeline.DefaultStrikeInterval;
        public float VolleyInterval=>StrikeInterval;
        public ECrownUnitTag[] BonusTags=Array.Empty<ECrownUnitTag>();
        public int[] BonusValues=Array.Empty<int>();
        // Known modifier channels plus configured OR groups; rebuilt only during validation.
        public ECrownUnitTag[] BonusKinds { get; private set; }=CrownAttackRules.BonusTagKinds;
        public bool Indirect, Scatter, Reload, SkillOnly;
        public bool ReceivesAttackTech;
        public bool ImpactAtTargetCenter,MuteHitSound;
        public string ReactionShaderTask,ReactionAudioTask,ReactionAudioKey;
        public float ReactionAudioVolume=1;
        private CrownShaderPresentation reactionShader;
        public CrownShaderPresentation ReactionShader=>reactionShader??=CrownShaderPresentation.Resolve(ReactionShaderTask,ReactionShaderConfig);
        public string ResolveProjectileId(CrownAnimationActionSettings action)
            =>InheritsProjectile?action?.ProjectileId:ProjectileId;
        public bool InheritsProjectile=>ProjectileId==null || ProjectileId=="Inherit";
        public Color GridColor;
        public bool IsHealing => DamageType == CrownDamageType.Healing;
        internal ECrownAttackTag ContextTags => (SkillOnly ? ECrownAttackTag.Skill : 0) |
            (ReceivesAttackTech ? ECrownAttackTag.WeaponUpgrade : 0);
        public ECrownAttackTag EffectiveTags => Tags | ContextTags;
        public CrownAttackCsvData DamageBasis
        {
            get
            {
                if(string.IsNullOrEmpty(DamageSourceAttackId) || DamageSourceAttackId is OwnMeleeDamageSource or OwnRangedDamageSource)return this;
                var source=DataApi.GetData<CrownAttackCsvData>(DamageSourceAttackId);
                if(source==null || source.IsHealing || source.SkillOnly || !string.IsNullOrEmpty(source.DamageSourceAttackId))
                    throw new ArgumentException("Invalid ordinary damage source: "+Id);
                return source;
            }
        }
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownAttackCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;

        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id)); DisplayName=GetStringFromKey(nameof(DisplayName));
            IconKey=GetStringFromKey(nameof(IconKey));
            if(string.IsNullOrWhiteSpace(IconKey))throw new ArgumentException("Missing attack icon: "+Id);
            FollowUpModifier=GetStringFromKey(nameof(FollowUpModifier),"");
            CloseOpeningId=GetStringFromKey(nameof(CloseOpeningId),"");
            MarkSkillId=GetStringFromKey(nameof(MarkSkillId),"");
            ConsumeMarkId=GetStringFromKey(nameof(ConsumeMarkId),"");
            KillHealModifier=GetStringFromKey(nameof(KillHealModifier),"");
            BlockFollowUp=ParseIntFromKey(nameof(BlockFollowUp),0)!=0;
            VisualCue=ParseEnumFromKey<Cue>(nameof(VisualCue),Cue.None);
            Sound ReadSound(string column)
            {
                string value=GetStringFromKey(column,"");
                return string.IsNullOrEmpty(value)?default:new Sound(value);
            }
            ReleaseSound=ReadSound(nameof(ReleaseSound));
            BounceSound=ReadSound(nameof(BounceSound));
            ContactSound=ReadSound(nameof(ContactSound));
            BounceContactSound=ReadSound(nameof(BounceContactSound));
            DamageSourceAttackId=GetStringFromKey(nameof(DamageSourceAttackId),"");
            string multiplier=GetStringFromKey(nameof(DamageMultiplier),"");
            DamageMultiplier=multiplier.Length==0?1:double.Parse(multiplier,CultureInfo.InvariantCulture);
            BuildTask=GetStringFromKey(nameof(BuildTask));BuildBlackboard=ParseTaskBlackboardInjectionFromKey(nameof(BuildBlackboard));
            AnimationGroupId=GetStringFromKey(nameof(AnimationGroupId));
            ImpactAnimationGroupId=GetStringFromKey(nameof(ImpactAnimationGroupId));
            ProjectileId=GetStringFromKey(nameof(ProjectileId),null);
            AttackEffectTask=GetStringFromKey(nameof(AttackEffectTask),null);
            if(!TaskBlackboardInjection.TryParse(GetStringFromKey(nameof(AttackEffectBlackboard),""),out AttackEffectBlackboard,out var effectError))
                throw new ArgumentException(Id+": "+effectError);
            ReactionShaderTask=GetStringFromKey(nameof(ReactionShaderTask),"");
            ReactionShaderConfig=GetStringFromKey(nameof(ReactionShaderConfig),"");
            ReactionAudioTask=GetStringFromKey(nameof(ReactionAudioTask),"");
            ReactionAudioKey=GetStringFromKey(nameof(ReactionAudioKey),"");
            ReactionAudioVolume=ParseFloatFromKey(nameof(ReactionAudioVolume),1);
            MuteHitSound=GetStringFromKey(nameof(MuteHitSound),"") switch
            {
                "" or "0"=>false,
                "1"=>true,
                _=>throw new ArgumentException("Invalid hit sound setting: "+Id)
            };
            ImpactAtTargetCenter=GetStringFromKey(nameof(ImpactAtTargetCenter),"") switch
            {
                "" or "0"=>false,
                "1"=>true,
                _=>throw new ArgumentException("Invalid impact placement: "+Id)
            };
            Target=ParseEnumFromKey<CrownAttackTarget>(nameof(Target));
            DamageType=ParseEnumFromKey<CrownDamageType>(nameof(DamageType));
            string hitType=GetStringFromKey(nameof(HitType),"");
            HitType=hitType.Length==0?CrownHitType.Physical:Enum.Parse<CrownHitType>(hitType);
            if(!Enum.IsDefined(typeof(CrownHitType),HitType) || HitType==CrownHitType.Inherit)
                throw new ArgumentException("Invalid attack hit type: "+Id);
            Tags=CrownTaskInputs.AttackTags(GetStringFromKey(nameof(Tags)).Replace(';','|'));
            DamageMin=ParseIntFromKey(nameof(DamageMin)); DamageMax=ParseIntFromKey(nameof(DamageMax));
            Strikes=ParseIntFromKey(nameof(Strikes)); MinRange=ParseIntFromKey(nameof(MinRange));
            MaxRange=ParseIntFromKey(nameof(MaxRange)); ScatterCount=ParseIntFromKey(nameof(ScatterCount));
            Indirect=ParseIntFromKey(nameof(Indirect))==1; Scatter=ParseIntFromKey(nameof(Scatter))==1;
            Reload=ParseIntFromKey(nameof(Reload))==1;SkillOnly=ParseIntFromKey(nameof(SkillOnly))==1;
            ReceivesAttackTech=GetStringFromKey(nameof(ReceivesAttackTech)) switch
            {
                "1"=>true,
                "0"=>false,
                _=>throw new ArgumentException("Invalid ReceivesAttackTech: "+Id)
            };
            ReloadTurns=ParseIntFromKey(nameof(ReloadTurns));
            StrikeInterval=ParseFloatFromKey(nameof(StrikeInterval),CrownAttackTimeline.DefaultStrikeInterval);
            if(StrikeInterval==0 && !Scatter)StrikeInterval=CrownAttackTimeline.DefaultStrikeInterval;
            if(StrikeInterval<0 || float.IsNaN(StrikeInterval) || float.IsInfinity(StrikeInterval))throw new ArgumentException("Invalid strike interval: "+Id);
            GridColor=ParseColorFromKey(nameof(GridColor),Color.red);
            string bonusTags=GetStringFromKey(nameof(BonusTags));
            var groups=string.IsNullOrWhiteSpace(bonusTags)?Array.Empty<string>():bonusTags.Split(';');
            BonusTags=new ECrownUnitTag[groups.Length];
            for(int i=0;i<groups.Length;i++)
                foreach(var name in groups[i].Split(','))
                {
                    if(!Enum.TryParse(name.Trim(),out ECrownUnitTag tag) || tag==ECrownUnitTag.None ||
                        !Enum.IsDefined(typeof(ECrownUnitTag),tag) || (BonusTags[i]&tag)!=0)
                        throw new ArgumentException("Invalid or duplicate attack bonus tag: "+Id+" / "+name);
                    BonusTags[i]|=tag;
                }
            BonusValues=string.IsNullOrWhiteSpace(GetStringFromKey(nameof(BonusValues)))?Array.Empty<int>():ParseIntArrayFromKey(nameof(BonusValues));
            // Array parsers report malformed cells and return empty arrays; reject them as rows too.
            if(BonusTags.Length==0 && !string.IsNullOrWhiteSpace(GetStringFromKey(nameof(BonusTags))) ||
                BonusValues.Length==0 && !string.IsNullOrWhiteSpace(GetStringFromKey(nameof(BonusValues))))
                throw new ArgumentException("Invalid attack bonus arrays: "+Id);
            Validate(); DataApi.SetData(Id,this);
        }

        public void Validate()
        {
            if(!(ReactionAudioVolume>=0 && ReactionAudioVolume<=1))
                throw new ArgumentException("Invalid reaction sound volume: "+Id);
            CrownAnimationData.ValidateEffectParameters(Id,AttackEffectBlackboard,
                !string.IsNullOrWhiteSpace(AttackEffectTask) && AttackEffectTask!="Inherit");
            if(DamageMultiplier<=0 || double.IsNaN(DamageMultiplier) || double.IsInfinity(DamageMultiplier) ||
                DamageSourceAttackId==Id || IsHealing && !string.IsNullOrEmpty(DamageSourceAttackId) ||
                AnimationGroupId==OwnMeleeDamageSource && DamageSourceAttackId!=OwnMeleeDamageSource)
                throw new ArgumentException("Invalid attack damage source or multiplier: "+Id);
            CrownTaskInputs.ValidateAttackTags(Tags);
            if((Tags&ECrownAttackTag.WeaponUpgrade)!=0 || IsHealing && ReceivesAttackTech)
                throw new ArgumentException("Weapon upgrades require an eligible damage attack: "+Id);
            if(BonusTags==null || BonusValues==null || BonusTags.Length!=BonusValues.Length || IsHealing && BonusTags.Length!=0)
                throw new ArgumentException("Attack bonus arrays must match and belong to a damaging attack: "+Id);
            for(int i=0;i<BonusTags.Length;i++)
            {
                var tag=BonusTags[i];
                CrownTaskInputs.ValidateUnitTags(tag);
                if(tag==ECrownUnitTag.None || BonusValues[i]<0)
                    throw new ArgumentException("Invalid attack bonus tag or value: "+Id+" / "+i);
                for(int j=0;j<i;j++)if(BonusTags[j]==tag)throw new ArgumentException("Duplicate attack bonus tag: "+Id+" / "+tag);
            }
            int kindCount=CrownAttackRules.BonusTagKinds.Length;
            foreach(var tag in BonusTags)if(Array.IndexOf(CrownAttackRules.BonusTagKinds,tag)<0)kindCount++;
            BonusKinds=CrownAttackRules.BonusTagKinds;
            if(kindCount>BonusKinds.Length)
            {
                BonusKinds=new ECrownUnitTag[kindCount];
                Array.Copy(CrownAttackRules.BonusTagKinds,BonusKinds,CrownAttackRules.BonusTagKinds.Length);
                int index=CrownAttackRules.BonusTagKinds.Length;
                foreach(var tag in BonusTags)if(Array.IndexOf(CrownAttackRules.BonusTagKinds,tag)<0)BonusKinds[index++]=tag;
            }
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(BuildTask) || string.IsNullOrWhiteSpace(DisplayName) ||
                string.IsNullOrWhiteSpace(AnimationGroupId) || !Enum.IsDefined(typeof(CrownAttackTarget),Target) ||
                !Enum.IsDefined(typeof(CrownDamageType),DamageType) || DamageMin<0 || DamageMax<DamageMin ||
                Strikes<1 || MinRange<0 || MaxRange<MinRange || ScatterCount<1 ||
                ReloadTurns<0 || Reload!=(ReloadTurns>0) ||
                IsHealing && (Target!=CrownAttackTarget.Friendly || Scatter || Reload) ||
                !IsHealing && Target!=CrownAttackTarget.Enemy)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0470")+Id);
        }
    }
}
