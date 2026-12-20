using System;
using System.Collections.Generic;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    // Built on the first status query and discarded with the battle. Never mutate a live buff for display.
    internal sealed class CrownStatusCatalog
    {
        internal readonly Dictionary<string,string> Technologies=new();
        internal readonly Dictionary<string,(string icon,ECrownStatusValue value,bool negative,string upgrades)> Linked=new();
        internal readonly List<(string prefix,string key)> ByActor=new();

        internal CrownStatusCatalog()
        {
            foreach(var tech in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                if(!string.IsNullOrEmpty(tech.StatusSource))Technologies.Add(tech.StatusSource,tech.Id);
            foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>())
            {
                var inputs=skill.EffectBlackboard;
                string icon=inputs?.GetString("SourceDisplay");
                if(string.IsNullOrEmpty(icon))continue;
                string prefix=inputs.GetString("SourcePrefix");
                string key=prefix.Length>0?prefix:inputs.GetString("SourceId",skill.CastCellBlackboard.GetString("ExcludedTargetSourceId"));
                if(string.IsNullOrEmpty(key) || !Enum.TryParse<ECrownStatusValue>(inputs.GetString("SourceValue","None"),out var value))
                    throw new ArgumentException("Invalid source display: "+skill.Id);
                var spec=(icon,value,inputs.GetLong("SourceNegative")!=0,inputs.GetString("UpgradePrefix"));
                if(Linked.TryGetValue(key,out var existing) && existing!=spec)
                    throw new ArgumentException("Conflicting source display: "+key);
                if(prefix.Length>0 && !Linked.ContainsKey(key))ByActor.Add((prefix+":",key));
                Linked[key]=spec;
            }
        }
    }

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
            var catalog=state==null?new CrownStatusCatalog():(state.StatusCatalog??=new CrownStatusCatalog());
            int turn=state==null?0:OwnTurn(state,unit.Owner);
            foreach(var raw in unit.Buffs)
            {
                var b=raw;
                switch(b.Kind)
                {
                    case CrownBuffKind.AttackBlocked when b.ExpiresOnOwnTurn>turn: Add(b,"Reload",true,b.ExpiresOnOwnTurn);break;
                    case CrownBuffKind.SpawnMovement:
                    case CrownBuffKind.ArmorShred: Technology(b,catalog.Technologies[b.Kind.ToString()]);break;
                    case CrownBuffKind.DelayedDamage:
                        Add(b,"Example",false,LocApi.GetLocText(turn<b.StartsOnOwnTurn?"CROWN_HERO_BUFF_PENDING":"CROWN_HERO_BUFF_ACTIVE",
                            b.DisplayName,(b.DamagePercent*100).ToString("0.#")));break;
                    case CrownBuffKind.Arrears: Add(b,"Debt",true,DataApi.GetData<CrownUnitCsvData>(unit.UnitId).GoldUpkeep);break;
                    case CrownBuffKind.Frozen: Add(b,"Frozen",true);break;
                    case CrownBuffKind.Fatigue when b.ReceivedAttackRounds>=FatigueAttackRounds: Add(b,"Fatigue",true);break;
                    case CrownBuffKind.DeathWard:
                    case CrownBuffKind.FatiguingStrike: result.Add(b);break;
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
                        if(b.SourceId?.StartsWith("technology:",StringComparison.Ordinal)==true)
                        {
                            string technology=b.SourceId.Substring("technology:".Length);
                            if(DataApi.GetData<CrownTechnologyCsvData>(technology)!=null){Technology(b,technology);break;}
                        }
                        var source=unit.AttributeSources.Find(s=>s.Id==raw.SourceId);
                        string id=SkillId(b.SourceId);
                        var skill=string.IsNullOrEmpty(id)?null:DataApi.GetData<CrownSkillCsvData>(id);
                        if(string.IsNullOrEmpty(skill?.StatusDisplay))
                        {
                            if(!string.IsNullOrEmpty(b.IconKey))result.Add(b);
                            break;
                        }
                        object value=null;
                        switch(skill.StatusValue)
                        {
                            case ECrownStatusValue.Primary:
                                // One cast may create both a primary buff and a movement modifier.
                                string primary=SkillStatusPrefix+id;
                                if(b.SourceId!=primary && unit.Buffs.Exists(x=>x.SourceId==primary))continue;
                                break;
                            case ECrownStatusValue.MoveText:
                                int penalty=MovePenalty(source);
                                value=penalty>0?LocApi.GetLocText("CROWN_BUFF_MOVE",penalty):"";
                                break;
                            case ECrownStatusValue.Move:value=MovePenalty(source);break;
                            case ECrownStatusValue.Damage:value=DamageBonus(source);break;
                        }
                        Add(b,skill.StatusDisplay,skill.StatusNegative,value);
                        break;
                }
            }

            // Derived effects keep the existing authoritative lifetime, including shield absorption
            // and channel interruption. Never write them into the simulation or start a second timer.
            foreach(var source in unit.AttributeSources)
            {
                var b=Linked(source.Id);
                var key=source.Id;
                if(string.IsNullOrEmpty(key))continue;
                if(catalog.Technologies.TryGetValue(key,out var technology)){Technology(b,technology);continue;}
                foreach(var pair in catalog.ByActor)
                    if(key.StartsWith(pair.prefix,StringComparison.Ordinal) && int.TryParse(key.Substring(pair.prefix.Length),out b.SourceActorId))
                    {key=pair.key;break;}
                if(!catalog.Linked.TryGetValue(key,out var spec))continue;
                object value=spec.value switch
                {
                    ECrownStatusValue.Armor=>source.Changes.Find(x=>x.Attribute==ECrownAttribute.Armor).Flat,
                    ECrownStatusValue.Promotion=>Promotion(unit,source,spec.upgrades),
                    ECrownStatusValue.Move=>MovePenalty(source),
                    ECrownStatusValue.Damage=>DamageBonus(source),
                    _=>null
                };
                Add(b,spec.icon,spec.negative,value);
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
            if(source?.StartsWith("weapon:",StringComparison.Ordinal)==true)return source.Substring("weapon:".Length);
            if(source?.StartsWith(SkillStatusPrefix,StringComparison.Ordinal)!=true)return null;
            int from=SkillStatusPrefix.Length,end=source.IndexOf(':',from);
            return end<0?source.Substring(from):source.Substring(from,end-from);
        }

        private static string Promotion(CrownUnitState unit,CrownAttributeSource source,string prefix)
        {
            var text=new StringBuilder();
            foreach(var change in source.Changes)
            {
                text.Append('\n').Append(CrownAttributeRules.AttributeName(change.Attribute));
                if(change.Flat!=0)text.Append(change.Flat.ToString(" +0; -0"));
                if(change.Multiplier!=1)text.Append(change.Multiplier.ToString(" ×0.##"));
            }
            foreach(var upgrade in DataApi.GetEnumerator<CrownHeroUpgradeCsvData>())
            {
                var inputs=upgrade.Responses?.Blackboard;
                if(inputs==null)continue;
                if(source.RollRules?.Length>0 && inputs.GetLong(prefix+"ShareRollRules")!=0 ||
                   inputs.GetLong(prefix+"ShareDefense")!=0 && unit.AttributeSources.Exists(s=>s.Id==upgrade.NameKey))
                    text.Append('\n').Append(LocApi.GetLocText(upgrade.DescriptionKey));
            }
            return text.ToString();
        }

        public static string DescribeStatus(CrownBattleState state,CrownUnitState target,CrownUnitBuff row,List<CrownUnitBuff> rows)
        {
            var text=new StringBuilder(LocApi.GetLocText(row.Negative?"CROWN_BUFF_BAD":"CROWN_BUFF_GOOD"));
            int layers=0;
            long total=0;
            foreach(var b in rows)
            {
                if(!SameStatus(row,b))continue;
                layers+=DisplayStacks(b);
                total+=b.EffectAmount;
            }
            if(layers>1)
            {
                text.Append("  ").Append(LocApi.GetLocText("CROWN_BUFF_LAYERS",layers));
                string effect=row.Kind switch
                {
                    CrownBuffKind.Bleeding=>LocApi.GetLocText("CROWN_BUFF_Bleed_DESC",Math.Min(int.MaxValue,total)),
                    CrownBuffKind.Poisoned=>LocApi.GetLocText("CROWN_BUFF_Poison_DESC",Math.Min(int.MaxValue,total)),
                    _=>row.EffectDescription
                };
                return text.Append('\n').Append(effect).ToString();
            }
            text.Append('\n').Append(row.EffectDescription);
            if(row.SourceActorId>0)
            {
                var actor=state.Units.Find(x=>x.Id==row.SourceActorId);
                if(actor!=null)text.Append('\n').Append(LocApi.GetLocText("CROWN_BUFF_SOURCE",CrownBoardRules.UnitData(actor).DisplayName));
            }
            int? left=RemainingTurns(state,target,row);
            if(!left.HasValue)return text.ToString();
            string key=row.Kind switch
            {
                CrownBuffKind.Bleeding or CrownBuffKind.Poisoned or CrownBuffKind.Burning=>"CROWN_BUFF_TICKS",
                CrownBuffKind.PendingAttributeSource=>"CROWN_BUFF_READY",
                CrownBuffKind.Bloodlust=>"CROWN_BLOODLUST_REMAINING",
                CrownBuffKind.TimedAttributes when row.ExpiresAtSourceTurnStart=>left.Value>1?"CROWN_SKILL_CASTER_TURNS":"CROWN_SKILL_UNTIL_CASTER_TURN",
                CrownBuffKind.TimedAttributes or CrownBuffKind.ArmorShred or CrownBuffKind.Frozen or CrownBuffKind.Stunned=>"CROWN_BUFF_OWN_END",
                _=>null
            };
            if(key!=null)text.Append('\n').Append(LocApi.GetLocText(key,left.Value));
            return text.ToString();
        }
    }
}
