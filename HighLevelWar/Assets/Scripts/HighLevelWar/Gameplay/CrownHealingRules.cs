using System;
namespace HighLevelWar
{
    public readonly struct CrownHealingPreview
    {
        public readonly int Minimum,Maximum,AfterMinimum,AfterMaximum,Distance;
        public CrownHealingPreview(int minimum,int maximum,int hp,int distance)
        {Minimum=minimum;Maximum=maximum;AfterMinimum=hp+minimum;AfterMaximum=hp+maximum;Distance=distance;}
    }
    public static partial class CrownHealingRules
    {
        public static int ReceivedHealing(CrownUnitState target,int amount)
            =>(int)Math.Min(int.MaxValue,decimal.Round((decimal)amount*(100+CrownHeroRules.ModifierAmount(target,"HealingReceivedPercent"))/100,0,MidpointRounding.AwayFromZero));
        public static int Distance(CrownUnitState healer,CrownCell origin,CrownUnitState target)=>healer==target?0:CrownBoardRules.Distance(healer,origin,target);
        public static string Error(CrownBattleState state,CrownUnitState healer,CrownCell origin,CrownUnitState target,string attackId=null,bool skill=false,bool allowFull=false)
        {
            string problem=HealingProblem(state,healer,origin,target,attackId,out _,skill,allowFull);
            return problem==null?null:BbxCommon.LocApi.GetLocText(problem);
        }
        internal static string HealingProblem(CrownBattleState state,CrownUnitState healer,CrownCell origin,CrownUnitState target,string attackId,
            out CrownAttackProfile? selected,bool skill=false,bool allowFull=false)
        {
            selected=null;
            if(healer==null || healer.Hp<=0 || healer.Owner<0 || !skill && !CrownBoardRules.UnitData(healer).Healer)return "CROWN_TEXT_0220";
            if(!skill && healer.Acted)return "CROWN_TEXT_0221";
            if(target==null)return "CROWN_TEXT_0222";
            if(target.Hp<=0)return "CROWN_TEXT_0223";
            if(!CrownTeamRules.SameTeam(state,healer.Owner,target.Owner))return "CROWN_TEXT_0224";
            var data=CrownBoardRules.UnitData(healer);
            if(skill && !CrownSkillRules.OwnsPayload(healer,attackId))return "CROWN_SKILL_UNOWNED";
            selected=CrownAttackRules.Select(data,skill?new CrownAttackProfile(data,attackId).MinRange:Distance(healer,origin,target),true,attackId,allowSkill:skill);
            if(!selected.HasValue)return "CROWN_TEXT_0226";
            if(!allowFull && target.Hp>=CrownBoardRules.UnitData(target).Hp && !CrownBuffRules.IsBurning(target) &&
                !(CrownSkillRules.HasActiveSkill(target) && target.Sp<CrownBoardRules.UnitData(target).SpMax && CrownTechnologyRules.HasCapability(state,healer,"HealingSp")))return "CROWN_TEXT_0227";
            return null;
        }
        private static CrownAttackData HealingEstimate(CrownUnitState healer,CrownUnitState target,CrownAttackProfile attack,CrownCell origin)
            =>healer.ResourceState is { } state
                ?CrownAttackData.CreateForTarget(state,healer,target,attack,origin:origin)
                :CrownAttackData.Create(attack,CrownBoardRules.UnitData(target));

        public static CrownHealingPreview Preview(CrownUnitState healer,CrownCell origin,CrownUnitState target,string attackId=null)
        {
            var data=CrownBoardRules.UnitData(healer);int missing=Math.Max(0,CrownBoardRules.UnitData(target).Hp-target.Hp);
            var attack=CrownAttackRules.Select(data,Distance(healer,origin,target),true,attackId);
            if(!attack.HasValue)throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0228"));
            var payload=HealingEstimate(healer,target,attack.Value,origin);
            try{return new CrownHealingPreview(Math.Min(missing,ReceivedHealing(target,payload.Minimum)),Math.Min(missing,ReceivedHealing(target,payload.Maximum)),target.Hp,Distance(healer,origin,target));}finally{payload.CollectToPool();}
        }
        public static float Expected(CrownUnitState healer,CrownUnitState target,string attackId=null)
        {
            var stats=CrownBoardRules.UnitData(healer);
            if(attackId==null)foreach(var id in stats.AttackIds)if(BbxCommon.DataApi.GetData<CrownAttackCsvData>(id).IsHealing){attackId=id;break;}
            if(attackId==null)return 0;
            var payload=HealingEstimate(healer,target,new CrownAttackProfile(stats,attackId),healer.Cell);
            try
            {
                int missing=Math.Max(0,CrownBoardRules.UnitData(target).Hp-target.Hp),minimum=payload.Minimum,maximum=payload.Maximum;
                if(missing<=minimum)return missing;
                int upper=Math.Min(missing,maximum);double count=(long)upper-minimum+1;
                return (float)(((minimum+(double)upper)*count*.5+((long)maximum-upper)*missing)/((long)maximum-minimum+1));
            }
            finally{payload.CollectToPool();}
        }

        public static string Resolve(CrownBattleState state,CrownUnitState healer,CrownUnitState target,string attackId=null,bool skill=false,bool allowFull=false)
            =>Resolve(state,healer,target,attackId,skill,allowFull,out _);

        internal static string Resolve(CrownBattleState state,CrownUnitState healer,CrownUnitState target,string attackId,bool skill,bool allowFull,
            out int actual,double scale=1,CrownAttackProfile? weapon=null)
        {
            actual=0;
            using var resources=CrownResourceRules.Batch(state);
            if(!weapon.HasValue)
            {
                var problem=HealingProblem(state,healer,healer==null?default:healer.Cell,target,attackId,out weapon,skill,allowFull);
                if(problem!=null)return BbxCommon.LocApi.GetLocText(problem);
            }
            uint randomBefore=state.RandomState;
            var attack=weapon.Value;
            CrownBoardRules.FaceToward(healer,target);
            var payload=scale==1?CrownAttackData.Acquire(state,healer,target,attack.Definition.Id):
                CrownAttackData.CreateForTarget(state,healer,target,attack);
            int roll, first=state.Events.Count, pendingFirst=state.PendingLog?.Entries.Count??0;
            try
            {
                if(scale!=1)
                {
                    payload.Minimum=CrownAttackDynamicRules.Scale(payload.Minimum,scale);
                    payload.Maximum=CrownAttackDynamicRules.Scale(payload.Maximum,scale);
                }
                actual=payload.Process(state,healer,target);roll=payload.LastRoll;
            }
            finally{payload.Release();}
            if(!skill)healer.Acted=true;
            int firstFollowup=state.Events.Count;
            int callbacks=CrownBuffRules.Dispatch(state,CrownCombatEventKind.HealCompleted,healer,target:target,healingRoll:roll,primaryHealing:actual,attackId:attack.Definition.Id);
            CrownBattleLog.CompleteHealingImpactBatch(state,first,pendingFirst,firstFollowup,healer.Id,target.Id,attack.Definition.Id);
            if(CrownBattleLog.FlowEnabled)UnityEngine.Debug.Log("[CrownFlow] heal player="+healer.Owner+" turn="+state.Armies[healer.Owner].Info.OwnTurn+" actor="+healer.Id+" target="+target.Id+
                " distance="+CrownBoardRules.Distance(healer,healer.Cell,target)+" raw="+roll+" actual="+actual+" hp="+target.Hp+" callbacks="+callbacks+" rng="+randomBefore+"->"+state.RandomState);
            return null;
        }
        public static string SplashPreview(CrownBattleState state,CrownUnitState healer)
        {
            var stats=CrownBoardRules.UnitData(healer);var technology=CrownTechnologyRules.Capability(state,healer.Owner,stats,"HealingSplash");
            if(technology==null)return "";
            int minimum=(int)Math.Round(stats.HealMin*technology.Value.EffectMultiplier,MidpointRounding.AwayFromZero);
            int maximum=(int)Math.Round(stats.HealMax*technology.Value.EffectMultiplier,MidpointRounding.AwayFromZero);
            return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0229")+technology.Value.EffectRange+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0230")+minimum+"～"+maximum+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0231")+(technology.Value.EffectMultiplier*100).ToString("0.#")+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0232");
        }
        // Secondary effects call this leaf; it never dispatches another HealCompleted event.
        internal static int ApplySingle(CrownBattleState state,CrownUnitState healer,CrownUnitState target,int amount,double multiplier=1,string attackId=null,bool regeneration=false,CrownAttackData payload=null,bool splash=false,
            (string StyleId,int Minimum,int Maximum,string AudioKey)? dewHealing=null,bool fetch=false,CrownHitPresentationOptions presentation=default)
        {
            if(amount<0 || target==null || target.Hp<=0 || !CrownTeamRules.SameTeam(state,healer.Owner,target.Owner))return 0;
            bool dispelsFire=!regeneration && amount>0 && CrownBuffRules.IsBurning(target);
            if(dispelsFire)CrownBuffRules.DispelBurning(target);
            if(!regeneration)amount=ReceivedHealing(target,amount);
            if(amount<=0)return 0;
            int missing=Math.Max(0,CrownBoardRules.UnitData(target).Hp-target.Hp);
            int applied=Math.Min(amount,missing);
            target.Hp+=applied;
            if(missing>0)target.Healed=true;
            var stats=CrownBoardRules.UnitData(healer);
            var attack=regeneration || dewHealing.HasValue?(CrownAttackProfile?)null:CrownAttackRules.Select(stats,Distance(healer,healer.Cell,target),true,attackId);
            if(!regeneration && !attack.HasValue && attackId!=null)attack=new CrownAttackProfile(stats,attackId);
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Heal,AttackId=attack?.Definition.Id,Actor=healer.Id,Target=target.Id,Cell=target.Cell,
                DewHealingStyleId=dewHealing?.StyleId,DewHealingAudioKey=dewHealing?.AudioKey,
                HpLoss=-(dewHealing.HasValue?applied:amount),HpAfter=target.Hp,ShieldAfter=target.Shield,
                HitPresentation=presentation|(fetch && applied>0?CrownHitPresentationOptions.Fetch:CrownHitPresentationOptions.None)|
                    (splash?CrownHitPresentationOptions.Simultaneous|CrownHitPresentationOptions.MuteSound:CrownHitPresentationOptions.None)|
                    (dispelsFire?CrownHitPresentationOptions.DispelBurning:CrownHitPresentationOptions.None),
                HasDamageRoll=!regeneration,DamageRoll=amount,
                DamageMinimum=regeneration?amount:ReceivedHealing(target,dewHealing?.Minimum??payload?.DamageMinimum??(int)Math.Round((attack?.Minimum??stats.HealMin)*multiplier,MidpointRounding.AwayFromZero)),
                DamageMaximum=regeneration?amount:ReceivedHealing(target,dewHealing?.Maximum??payload?.DamageMaximum??(int)Math.Round((attack?.Maximum??stats.HealMax)*multiplier,MidpointRounding.AwayFromZero))});
            CrownResourceRules.RepairsChanged(state);
            return amount;
        }
    }
}
