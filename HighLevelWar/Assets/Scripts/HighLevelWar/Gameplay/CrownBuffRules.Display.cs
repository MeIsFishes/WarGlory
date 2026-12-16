using System;
using System.Collections.Generic;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    public static partial class CrownBuffRules
    {
        // Only display copies are enriched. Custom buffs can share artwork without sharing a stack.
        public static bool SameStatus(CrownUnitBuff a,CrownUnitBuff b)
            =>a.IconKey==b.IconKey && a.Negative==b.Negative &&
              (a.SourceId==b.SourceId || !(Custom(a) || Custom(b)));
        private static bool Custom(CrownUnitBuff b)=>b.SourceId?.StartsWith("buff:",StringComparison.Ordinal)==true;

        // Damage-over-time records use Stacks for ticks, with one independent record per layer.
        public static int DisplayStacks(CrownUnitBuff buff)
            =>buff.Kind==CrownBuffKind.TimedAttributes?Math.Max(1,buff.Stacks):1;

        public static void CollectVisible(CrownUnitState unit,List<CrownUnitBuff> result,CrownBattleState state=null)
        {
            if(ReferenceEquals(result,unit.Buffs))throw new ArgumentException("A separate display buffer is required.");
            result.Clear();
            state??=unit.ResourceState;
            int turn=state==null?0:OwnTurn(state,unit.Owner);
            foreach(var raw in unit.Buffs)
            {
                var b=raw;
                switch(b.Kind)
                {
                    case CrownBuffKind.AttackBlocked when b.ExpiresOnOwnTurn>turn: Add(b,"Reload",true,b.ExpiresOnOwnTurn);break;
                    case CrownBuffKind.SpawnMovement: Technology(b,"empire-forced-march");break;
                    case CrownBuffKind.ArmorShred: Technology(b,"republic-armor-shred");break;
                    case CrownBuffKind.DelayedDamage:
                        Add(b,"Example",false,LocApi.GetLocText(turn<b.StartsOnOwnTurn?"CROWN_HERO_BUFF_PENDING":"CROWN_HERO_BUFF_ACTIVE",
                            b.DisplayName,(b.DamagePercent*100).ToString("0.#")));break;
                    case CrownBuffKind.Arrears: Add(b,"Debt",true,DataApi.GetData<CrownUnitCsvData>(unit.UnitId).GoldUpkeep);break;
                    case CrownBuffKind.Frozen: Add(b,"Frozen",true);break;
                    case CrownBuffKind.Fatigue when b.ReceivedAttackRounds>=FatigueAttackRounds: Add(b,"Fatigue",true);break;
                    case CrownBuffKind.NextAttackMagical: Add(b,"HolyLance");break;
                    case CrownBuffKind.Stunned: Add(b,"Stun",true);break;
                    case CrownBuffKind.Burning: Add(b,"Fire",true,b.EffectAmount);break;
                    case CrownBuffKind.Bleeding: Add(b,"Bleed",true,b.EffectAmount);break;
                    case CrownBuffKind.Poisoned: Add(b,"Poison",true,b.EffectAmount);break;
                    case CrownBuffKind.Bloodlust:
                        Add(b,"Bloodlust",false,b.EffectAmount);
                        break;
                    case CrownBuffKind.PendingAttributeSource: Add(b,b.ScheduledSource!=null?"Assemble":"Pack");break;
                    case CrownBuffKind.TimedAttributes:
                        if(Custom(b)){result.Add(b);break;}
                        if(b.SourceId=="weapon:werewolf-fine-weapons"){Add(b,"Forged");break;}
                        if(b.SourceId=="technology:desert-everlasting-youth"){Technology(b,"desert-everlasting-youth");break;}
                        var source=unit.AttributeSources.Find(s=>s.Id==raw.SourceId);
                        switch(SkillId(b.SourceId))
                        {
                            case "northern-fanaticism": Add(b,"Faith");break;
                            case "robinhood-aim":
                                // The weapon and movement changes are two halves of a single cast.
                                if(b.SourceId==SkillStatusPrefix+"robinhood-aim" ||
                                   !unit.Buffs.Exists(x=>x.SourceId==SkillStatusPrefix+"robinhood-aim"))Add(b,"Aim");
                                break;
                            case "martin-tracer":
                                int penalty=MovePenalty(source);
                                Add(b,"Tracer",true,penalty>0?LocApi.GetLocText("CROWN_BUFF_MOVE",penalty):"");break;
                            case "anna-nova": Add(b,"Chill",true,MovePenalty(source));break;
                            case "northern-holy-water": Add(b,"Water");break;
                            case "werewolf-stall": Add(b,"Root",true);break;
                            case "werewolf-clear-stock": Add(b,"Stock",false,DamageBonus(source));break;
                            case "werewolf-power-potion": Add(b,"Potion",false,DamageBonus(source));break;
                            case "werewolf-feast": Add(b,"Feast",false,DamageBonus(source));break;
                            default:
                                if(!string.IsNullOrEmpty(b.IconKey))result.Add(b);
                                break;
                        }
                        break;
                }
            }

            // Derived effects keep the existing authoritative lifetime, including shield absorption
            // and channel interruption. Never write them into the simulation or start a second timer.
            foreach(var source in unit.AttributeSources)
            {
                var b=Linked(source.Id);
                switch(source.Id)
                {
                    case CrownFormationRules.SourceId: Technology(b,"republic-pike-formation");break;
                    case "werewolf.vendor.stall": Add(b,"Stall",false,source.Changes.Find(x=>x.Attribute==ECrownAttribute.Armor).Flat);break;
                    case "status:knighthood": Add(b,"Knight",false,Promotion(unit,source));break;
                    case "werewolf.trebuchet.assembled": Add(b,"Siege");break;
                    default:
                        if(source.Id?.StartsWith("life-drain:",StringComparison.Ordinal)==true)
                        {
                            int.TryParse(source.Id.Substring("life-drain:".Length),out b.SourceActorId);
                            Add(b,"Frail",true,MovePenalty(source));
                        }
                        break;
                }
            }
            Shield("Guard",unit.TemporaryShield-unit.PhysicalBarrier-unit.MagicalBarrier);
            Shield("Plate",unit.PhysicalBarrier);
            Shield("Ward",unit.MagicalBarrier);
            var channel=unit.Channel;
            if(channel!=null)
            {
                int remaining=Math.Max(0,channel.ReadyOwnTurn-turn);
                if(channel.Kind==ECrownChannelKind.Prayer)
                {
                    var target=state?.Units.Find(x=>x.Id==channel.TargetUnitId);
                    Add(Linked("Prayer"),"Prayer",false,LocApi.GetLocText("CROWN_PRAYER_PROGRESS",
                        target==null?"?":CrownBoardRules.UnitData(target).DisplayName,remaining,CrownChannelRules.PrayerRange(unit,DataApi.GetData<CrownSkillCsvData>(channel.SkillId))));
                }
                else if(channel.Kind==ECrownChannelKind.LifeDrain)
                    Add(Linked("Drain"),"Drain",false,LocApi.GetLocText("CROWN_MORGAN_DRAIN_PROGRESS",channel.RemainingTicks,channel.BreakDistance));
                else Add(Linked("Build"),"Build",false,LocApi.GetLocText("CROWN_CHANNEL_PROGRESS",remaining));
            }
            var summon=unit.Summon;
            if(summon!=null)
            {
                bool done=summon.Completed;
                Add(Linked("Summon"),done?"Summon":"Build",false,LocApi.GetLocText(done?"CROWN_SUMMON_LIFETIME":"CROWN_CHANNEL_PROGRESS",
                    Math.Max(0,(done?summon.ExpiresOwnTurn:summon.ReadyOwnTurn)-turn)));
            }

            void Add(CrownUnitBuff b,string id,bool negative=false,object value=null)
            {
                b.IconKey="Crown_Buff_"+id;
                b.Negative=negative;
                b.DisplayName=LocApi.GetLocText("CROWN_BUFF_"+id);
                string key="CROWN_BUFF_"+id+"_DESC";
                b.EffectDescription=value==null?LocApi.GetLocText(key):LocApi.GetLocText(key,value);
                result.Add(b);
            }
            void Technology(CrownUnitBuff b,string id)
            {
                var tech=DataApi.GetData<CrownTechnologyCsvData>(id);
                b.IconKey=tech.IconKey;b.DisplayName=tech.DisplayName;
                b.Negative=b.Kind==CrownBuffKind.ArmorShred;
                b.EffectDescription=b.Negative?LocApi.GetLocText("CROWN_BUFF_SHRED",b.EffectAmount):tech.Description;
                result.Add(b);
            }
            void Shield(string name,int amount)
            {
                if(amount>0)Add(Linked(name),name,false,amount);
            }
        }

        private static CrownUnitBuff Linked(string id)
            =>new(){Kind=CrownBuffKind.TimedAttributes,SourceId=id,ExpiresOnOwnTurn=int.MaxValue};
        private static int MovePenalty(CrownAttributeSource source)
            =>source==null?0:-source.Changes.Find(x=>x.Attribute==ECrownAttribute.Move).Flat;
        private static string DamageBonus(CrownAttributeSource source)
            =>source==null?"?":((source.Changes.Find(x=>x.Attribute==ECrownAttribute.DamageMin).Multiplier-1)*100).ToString("0.#");
        private static string SkillId(string source)
        {
            if(source?.StartsWith(SkillStatusPrefix,StringComparison.Ordinal)!=true)return null;
            int from=SkillStatusPrefix.Length,end=source.IndexOf(':',from);
            return end<0?source.Substring(from):source.Substring(from,end-from);
        }

        private static string Promotion(CrownUnitState unit,CrownAttributeSource source)
        {
            var text=new StringBuilder();
            foreach(var change in source.Changes)
            {
                text.Append('\n').Append(CrownAttributeRules.AttributeName(change.Attribute));
                if(change.Flat!=0)text.Append(change.Flat.ToString(" +0; -0"));
                if(change.Multiplier!=1)text.Append(change.Multiplier.ToString(" ×0.##"));
            }
            if(source.RollRules?.Length>0)text.Append('\n').Append(LocApi.GetLocText("CROWN_GEORGE_LEGEND_DESC"));
            if(unit.AttributeSources.Exists(s=>s.Id=="CROWN_GEORGE_SHIELD"))text.Append('\n').Append(LocApi.GetLocText("CROWN_GEORGE_SHIELD_DESC"));
            return text.ToString();
        }

        public static string DescribeStatus(CrownBattleState state,CrownUnitState target,CrownUnitBuff row,List<CrownUnitBuff> rows)
        {
            var text=new StringBuilder(LocApi.GetLocText(row.Negative?"CROWN_BUFF_BAD":"CROWN_BUFF_GOOD"));
            int layers=0;
            foreach(var b in rows)if(SameStatus(row,b))layers+=DisplayStacks(b);
            if(layers>1)text.Append("  ").Append(LocApi.GetLocText("CROWN_BUFF_LAYERS",layers));
            bool separateTicks=layers>1 && row.Kind is CrownBuffKind.Bleeding or CrownBuffKind.Poisoned;
            int layer=0;
            foreach(var b in rows)
            {
                if(!SameStatus(row,b))continue;
                if(separateTicks)
                    text.Append('\n').Append(LocApi.GetLocText("CROWN_BUFF_LAYER_TICK",++layer,b.EffectAmount,b.Stacks));
                else text.Append('\n').Append(b.EffectDescription);
                if(b.SourceActorId>0)
                {
                    var actor=state.Units.Find(x=>x.Id==b.SourceActorId);
                    if(actor!=null)text.Append('\n').Append(LocApi.GetLocText("CROWN_BUFF_SOURCE",CrownBoardRules.UnitData(actor).DisplayName));
                }
                if(separateTicks)continue;
                int? left=RemainingTurns(state,target,b);
                if(!left.HasValue)continue;
                string key=b.Kind switch
                {
                    CrownBuffKind.Bleeding or CrownBuffKind.Poisoned or CrownBuffKind.Burning=>"CROWN_BUFF_TICKS",
                    CrownBuffKind.PendingAttributeSource=>"CROWN_BUFF_READY",
                    CrownBuffKind.Bloodlust=>"CROWN_BLOODLUST_REMAINING",
                    CrownBuffKind.TimedAttributes when b.ExpiresAtSourceTurnStart=>left.Value>1?"CROWN_SKILL_CASTER_TURNS":"CROWN_SKILL_UNTIL_CASTER_TURN",
                    CrownBuffKind.TimedAttributes or CrownBuffKind.ArmorShred or CrownBuffKind.Frozen or CrownBuffKind.Stunned=>"CROWN_BUFF_OWN_END",
                    _=>null
                };
                if(key!=null)text.Append('\n').Append(LocApi.GetLocText(key,left.Value));
            }
            return text.ToString();
        }
    }
}
