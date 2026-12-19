#if CROWN_EXPANSION || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using Newtonsoft.Json;

namespace HighLevelWar
{
    internal sealed partial class CrownPointScenario
    {
        private const int FieldSize=21, FieldBudget=8500, DesertFieldBudget=8000, FieldSupplyPrice=80;
        private static readonly string[] Templates={"MRF","MMR","MRR","MF","RF"};

        public sealed class FieldUnit
        {
            public string UnitId,Class,Profile,Artillery;
            public CrownAiCoordination Coordination;
            public Dictionary<string,double> Weights;
        }
        public sealed class FieldRoster
        {
            public string BehaviorTask;
            public string[] Melee,Ranged;
            public FieldUnit[] Units;
        }

        // A recruitment order may produce several models. The field generator draws one at a time.
        private readonly struct FieldPrice
        {
            public readonly int Food,Gold,Tribute,ProductionCount,Supply,GoldUpkeep,Value;
            internal FieldPrice(CrownBattleState state,int player,string id)
            {
                var stats=CrownAttributeRules.ForPlayer(state,player,id);
                var cost=CrownEconomyRules.RecruitmentCost(state,null,stats);
                bool ritual=CrownMythicRitualRules.Candidate(id)!=null;
                Food=cost.Food;
                Gold=ritual?0:cost.Gold;
                var unit=DataApi.GetData<CrownUnitCsvData>(id);
                Tribute=ritual?0:unit.Tribute;
                GoldUpkeep=state.Armies[player].Info.Faction==CrownFaction.Northern
                    ?CrownEconomyRules.GoldUpkeep(state,player,unit):0;
                ProductionCount=ritual?1:stats.ProductionCount;
                Supply=stats.Supply;
                // The field surcharge applies to ritual food only. Keep the actual quote and population unchanged.
                int resources=ritual?checked((Food*11+9)/10):checked((Food+2*(Gold+Tribute)+ProductionCount-1)/ProductionCount);
                // Reserve six turns of Northern wages per model at the same exchange rate as recruitment gold.
                Value=checked(resources+Supply*FieldSupplyPrice+GoldUpkeep*6*2);
                if(Value<=0)throw new InvalidDataException("Missing recruitment price "+id);
            }
        }

        private sealed class FieldPool
        {
            private const int TradeLimit=2;
            private readonly Dictionary<string,ulong> exclusions=new();
            private readonly Dictionary<string,DrawNode> formations=new();
            internal readonly HashSet<string> Trades=new();
            internal readonly CrownFaction Faction;
            internal int Budget=>Faction==CrownFaction.DesertNomads?DesertFieldBudget:FieldBudget;
            internal readonly Dictionary<string,FieldPrice> Prices=new();
            internal readonly Dictionary<char,List<string>> Roles=new()
            {
                ['H']=new(),['M']=new(),['R']=new(),['F']=new()
            };

            internal FieldPool(FieldCatalog data,CrownFactionCsvData faction,bool baseline)
            {
                Faction=faction.Id;
                var ids=faction.UnitIds.AsEnumerable();
                // Northern ritual creatures are outside the ordinary recruitment roster.
                if(Faction==CrownFaction.Northern)
                    ids=ids.Concat(DataApi.GetEnumerator<CrownMythicRitualCsvData>().Select(r=>r.UnitId));
                var candidates=ids.Distinct().Where(id=>data.Classes.ContainsKey(id) &&
                    (!baseline || Array.IndexOf(Roster,id)>=0)).Select(id=>DataApi.GetData<CrownUnitCsvData>(id)).ToList();
                ulong uniqueBit=1;
                foreach(var unit in candidates)
                {
                    // All ritual creatures share one slot. Other unique units each get their own.
                    ulong mask=0;
                    if(CrownMythicRitualRules.Candidate(unit.Id)!=null)mask=1;
                    else if(unit.Unique)
                    {
                        uniqueBit<<=1;
                        if(uniqueBit==0)throw new InvalidDataException("Too many unique field units in "+Faction);
                        mask=uniqueBit;
                    }
                    exclusions.Add(unit.Id,mask);
                    if(unit.Healer)Roles['H'].Add(unit.Id);
                    if(Faction==CrownFaction.Werewolf && unit.SkillIds.Any(id=>
                        DataApi.GetData<CrownSkillCsvData>(id).PassiveBlackboard.GetString("EffectTask")=="CrownRecruitmentPriceSource"))
                        Trades.Add(unit.Id);
                }
                if(Roles['H'].Count==0)
                    foreach(var unit in candidates)
                        if(unit.SkillIds.Any(id=>DataApi.GetData<CrownSkillCsvData>(id) is
                            { IsPassive:false, SkillType:ECrownSkillType.Heal, CastMode:ECrownSkillCastMode.Default }))
                            Roles['H'].Add(unit.Id);
                foreach(var unit in candidates)
                    if(!Roles['H'].Contains(unit.Id))Roles[data.Classes[unit.Id][0]].Add(unit.Id);
            }

            // Probability of finishing a legal army after this draw, under the original
            // uniform per-slot choices. Conditioning on success avoids rare retry failures.
            private sealed class DrawNode
            {
                internal double Probability;
                internal readonly List<(string Id,DrawNode Next)> Options=new();
            }

            internal bool CanFit(string recipe)
            {
                if(formations.TryGetValue(recipe,out var cached))return cached!=null;
                if(recipe.Any(role=>Roles[role].Count==0))return false;
                var memo=new Dictionary<(int,int,int,ulong),DrawNode>();
                var done=new DrawNode{Probability=1};
                DrawNode Build(int slot,int cost,int trades,ulong used)
                {
                    if(cost>Budget)return null;
                    if(slot==0 && cost>=Budget-50)return done;
                    var key=(slot,cost,trades,used);
                    if(memo.TryGetValue(key,out var known))return known;
                    DrawNode node=null;
                    int choices=0;
                    foreach(string id in Roles[slot<0?'H':recipe[slot]])
                    {
                        int count=trades+(Trades.Contains(id)?1:0);
                        ulong mask=exclusions[id];
                        if(count>TradeLimit || (used&mask)!=0)continue;
                        choices++;
                        var next=Build((slot+1)%recipe.Length,cost+Prices[id].Value,count,used|mask);
                        if(next==null)continue;
                        node??=new DrawNode();
                        node.Options.Add((id,next));
                        node.Probability+=next.Probability;
                    }
                    if(node!=null)node.Probability/=choices;
                    return memo[key]=node;
                }
                return (formations[recipe]=Build(Roles['H'].Count==0?0:-2,0,0,0))!=null;
            }

            internal List<string> Draw(string recipe,Random random)
            {
                var army=new List<string>();
                var node=formations[recipe];
                while(node.Options.Count>0)
                {
                    double sum=0;
                    foreach(var option in node.Options)sum+=option.Next.Probability;
                    double pick=random.NextDouble()*sum;
                    int i=0;
                    while(i<node.Options.Count-1 && (pick-=node.Options[i].Next.Probability)>=0)i++;
                    var chosen=node.Options[i];
                    army.Add(chosen.Id);
                    node=chosen.Next;
                }
                return army;
            }
        }

        private static string FieldRecipe(string pattern,int player)=>player==0?pattern:pattern switch {
            "MRF"=>"MR","MF"=>"MMMR","RF"=>"MRRR",_=>pattern
        };

        private sealed class FieldCatalog
        {
            internal readonly CrownAiTacticsDocument Baseline=CrownAiJson.Load<CrownAiTacticsDocument>(TacticsKey);
            internal readonly CrownAiTacticsDocument Document;
            internal readonly Dictionary<string,string> Classes=new();
            internal readonly ILookup<CrownFaction,CrownTechnologyCsvData> Technologies;
            internal readonly Dictionary<(int,string),FieldPool[]> Eligible=new();

            internal FieldCatalog()
            {
                var config=CrownAiJson.Load<FieldRoster>("CrownAi_expansion");
                Baseline.Initialize();
                Document=new CrownAiTacticsDocument{SharedKey=Baseline.SharedKey,Orders=Baseline.Orders};
                var rows=new List<CrownAiUnitTacticsData>(config.Units.Length);
                var behaviors=new List<CrownAiUnitBehaviorData>(config.Units.Length);
                foreach(var entry in config.Units)
                {
                    string id=entry.UnitId;
                    Classes.Add(id,entry.Class);
                    var unit=DataApi.GetData<CrownUnitCsvData>(id);
                    var template=Baseline.Unit(entry.Profile)??throw new InvalidDataException("Missing profile "+entry.Profile);
                    var weights=new Dictionary<string,double>(template.Parameters.Double);
                    if(entry.Weights!=null)foreach(var change in entry.Weights)
                    {
                        string key="Tactics.Unit."+change.Key;
                        if(!weights.ContainsKey(key))throw new InvalidDataException(id+" unknown weight "+key);
                        weights[key]=change.Value;
                    }
                    rows.Add(new CrownAiUnitTacticsData{
                        UnitId=id,CoordinateAttacks=true,Coordination=entry.Coordination,PrimaryAttackId=unit.HealingAttack?.Id??unit.PrimaryAttack?.Id??"",
                        TargetTask=template.TargetTask,PositionTask=template.PositionTask,
                        Parameters=new CrownAiBlackboard{Double=weights},StandoffSkill=entry.Artillery,
                        ChainSkillWeights=template.ChainSkillWeights
                    });
                    behaviors.Add(new CrownAiUnitBehaviorData{UnitId=id,BehaviorTask=config.BehaviorTask,
                        MarchScoreTask=template.MarchScoreTask,AfterMarchAttackTask=template.AfterMarchAttackTask});
                }
                Document.Units=rows.ToArray();Document.Behaviors=behaviors.ToArray();Document.Initialize();
                if(config.Melee.Length+config.Ranged.Length!=Roster.Length ||
                    !new HashSet<string>(Roster).SetEquals(config.Melee.Concat(config.Ranged)))
                    throw new InvalidDataException("Baseline differs from training roster");
                foreach(string id in Roster)
                {
                    string role=Array.IndexOf(config.Melee,id)>=0?"M":"R";
                    if(!Classes.TryGetValue(id,out var tag) || tag!=role ||
                        Baseline.Unit(id)?.CoordinateAttacks!=false || Document.Unit(id)?.CoordinateAttacks!=true ||
                        Baseline.Behavior(id).BehaviorTask==Document.Behavior(id).BehaviorTask)
                        throw new InvalidDataException("Invalid baseline or expansion tactics "+id);
                }
                int unitCount=0;
                foreach(var d in DataApi.GetEnumerator<CrownUnitCsvData>())
                {
                    if(d.IsSummon || (d.Tags&(ECrownUnitTag.Summon|ECrownUnitTag.Hero))!=0)continue;
                    if(!Classes.TryGetValue(d.Id,out string tag) || tag is not ("M" or "R" or "F") ||
                        (tag=="F")!=((d.Tags&ECrownUnitTag.Flying)!=0) || Document.Unit(d.Id)==null)
                        throw new InvalidDataException("Missing or invalid class/tactics "+d.Id);
                    unitCount++;
                }
                if(unitCount!=Classes.Count)throw new InvalidDataException("Unexpected units in competition");
                Technologies=DataApi.GetEnumerator<CrownTechnologyCsvData>().Where(t=>!t.Placeholder)
                    .SelectMany(t=>t.Factions,(tech,faction)=>(tech,faction)).ToLookup(pair=>pair.faction,pair=>pair.tech);
                var factions=DataApi.GetEnumerator<CrownFactionCsvData>().OrderBy(f=>f.Id).ToArray();
                var pools=new[]{new List<FieldPool>(),new List<FieldPool>()};
                foreach(var faction in factions)
                {
                    // Eligibility is needed before the match has players. Project each faction once
                    // on an empty field with the same startup technologies as the live match.
                    var map=new CrownMapDefinition{Id="field-21",Width=FieldSize,Height=FieldSize};
                    var projection=new CrownBattleState{ActiveMap=map,MapId=map.Id,Phase=CrownPhase.Ready};
                    projection.Armies[0].Info.Faction=faction.Id;
                    projection.Armies[1].Info.Team=1;
                    CrownResourceRules.Initialize(projection);
                    try
                    {
                        using var batch=CrownResourceRules.Batch(projection);
                        ApplyTechnologies(projection,0);
                        for(int p=0;p<2;p++)
                        {
                            var pool=new FieldPool(this,faction,p==1);
                            foreach(string id in pool.Roles.Values.SelectMany(ids=>ids))
                                pool.Prices.Add(id,new FieldPrice(projection,0,id));
                            pools[p].Add(pool);
                        }
                    }
                    finally{CrownResourceRules.Release(projection);}
                }
                for(int p=0;p<2;p++)foreach(string pattern in Templates)
                {
                    var eligible=pools[p].Where(pool=>pool.CanFit(FieldRecipe(pattern,p))).ToArray();
                    if(eligible.Length==0)throw new InvalidDataException($"No eligible faction for {p} / {pattern}");
                    Eligible.Add((p,pattern),eligible);
                }
            }
            internal void ApplyTechnologies(CrownBattleState state,int player)
            {
                foreach(var tech in Technologies[state.Armies[player].Info.Faction])
                    CrownTechnologyRules.InitializeCompletedTechnology(state,player,tech);
            }
        }

        private static FieldCatalog catalog;
        private readonly string template;
        private readonly CrownFaction[] matchup;
        private CrownPointScenario(int seed,FieldCatalog data,CrownFaction[] matchup)
        {
            IsExpansion=true;Seed=seed;random=new Random(seed);Budget=FieldBudget;
            this.matchup=matchup;
            // In a named match both sides need to be able to field the same complete recipe.
            var patterns=matchup==null?Templates:Templates.Where(pattern=>
                matchup.All(f=>data.Eligible[(0,pattern)].Any(pool=>pool.Faction==f))).ToArray();
            if(patterns.Length==0)throw new InvalidDataException("No common formation for "+string.Join(",",matchup));
            template=patterns[random.Next(patterns.Length)];
            Vertical=random.Next(2)==0;LowSide=random.Next(2);
            Tactics=matchup==null?data.Baseline:data.Document;expansionTactics=data.Document;
            FrontParameters=DataApi.GetData<CrownAiFrontPolicyData>(FrontKey);
        }

        private List<string> DrawFieldArmy(int player,FieldPool pool)
        {
            var army=pool.Draw(FieldRecipe(template,matchup==null?player:0),random);
            InitialValues[player]=army.Sum(id=>pool.Prices[id].Value);
            for(int i=army.Count-1;i>0;i--)
            {
                int j=random.Next(i+1);
                (army[i],army[j])=(army[j],army[i]);
            }
            return army;
        }

        private void Deploy(CrownMapDefinition map,List<string>[] armies,CrownCell[][] cells)
        {
            var deck=Enumerable.Range(0,FieldSize*FieldSize).ToArray();
            for(int attempt=0;attempt<256;attempt++)
            {
                map.Terrain.Clear();
                const int rocks=30,trees=120;
                for(int i=0;i<rocks+trees;i++)
                {
                    int j=random.Next(i,deck.Length);
                    (deck[i],deck[j])=(deck[j],deck[i]);
                    map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(deck[i]%FieldSize,deck[i]/FieldSize),
                        Terrain=i<rocks?CrownTerrain.Mountain:CrownTerrain.Forest});
                }
                if(CrownBoardRules.Cost(map,Center,CrownMovement.Foot)<0)continue;
                var bands=ReachableBands(map,Center);
                if(Place(0) && Place(1))return;

                bool Place(int p)
                {
                    var free=new HashSet<CrownCell>(bands[p]);
                    var options=new List<CrownCell>();
                    var army=armies[p];
                    var stats=army.Select(id=>DataApi.GetData<CrownUnitCsvData>(id)).ToArray();
                    foreach(int i in Enumerable.Range(0,army.Count).OrderByDescending(k=>stats[k].FootprintWidth*stats[k].FootprintHeight))
                    {
                        var data=stats[i];options.Clear();
                        foreach(var anchor in bands[p])
                        {
                            if(!free.Contains(anchor) || CrownBoardRules.FootprintCost(map,data,anchor)<0)continue;
                            var footprint=new CrownUnitFootprint(anchor,data);
                            int k=0;
                            while(k<footprint.Width*footprint.Height && free.Contains(footprint.CellAt(k)))k++;
                            if(k==footprint.Width*footprint.Height)options.Add(anchor);
                        }
                        if(options.Count==0)return false;
                        var placed=new CrownUnitFootprint(cells[p][i]=options[random.Next(options.Count)],data);
                        for(int k=0;k<placed.Width*placed.Height;k++)free.Remove(placed.CellAt(k));
                    }
                    return true;
                }
            }
            throw new InvalidOperationException("No deployment at seed "+Seed);
        }

        private void PlayField(CrownBattleComponent battle,string output,int maxRounds,int maxActions)
        {
            var armies=new List<string>[2];
            var pools=new FieldPool[2];
            var technologies=new string[2][];
            var mythicArmor=new Dictionary<string,int>();
            CrownCell[][] cells;
            var ritualFood=new Dictionary<string,int>();
            Center=new CrownCell(FieldSize/2,FieldSize/2);
            Zone=new CrownUnitFootprint(new CrownCell(Center.X-3,Center.Y+3),7,7);
            ProtectedRounds=3;
            var map=new CrownMapDefinition{Id="field-21",Width=FieldSize,Height=FieldSize};
            int first=Seed%2;
            uint combatSeed=(uint)random.Next(1,int.MaxValue);
            var s=new CrownBattleState{ActiveMap=map,MapId=map.Id,PointScenario=this,Phase=CrownPhase.Ready,
                CurrentPlayer=first,FirstPlayer=first,InitialSeed=combatSeed,RandomState=combatSeed,SpawnMapUnits=false};
            battle.State=s;
            for(int p=0;p<2;p++)
            {
                var info=s.Armies[p].Info;
                var eligible=catalog.Eligible[(matchup==null?p:0,template)];
                pools[p]=matchup==null?eligible[random.Next(eligible.Length)]:eligible.Single(pool=>pool.Faction==matchup[p]);
                info.Team=p;info.Control=CrownPlayerControl.Local;info.Faction=pools[p].Faction;
                // No settlements on this field. Fund wages and nectar once, before the first turn.
                if(info.Faction==CrownFaction.Northern)s.Armies[p].Economy.Gold=1000;
                else if(info.Faction==CrownFaction.DesertNomads)s.Armies[p].Economy.Gold=300;
            }
            var initialGold=s.Armies.Select(a=>a.Economy.Gold).ToArray();
            CrownResourceRules.Initialize(s);
            using(CrownResourceRules.Batch(s))
            {
                for(int p=0;p<2;p++)
                {
                    var techs=catalog.Technologies[pools[p].Faction];
                    catalog.ApplyTechnologies(s,p);
                    technologies[p]=s.Armies[p].Progression.CompletedTechnologies.ToArray();
                    if(!technologies[p].SequenceEqual(techs.Select(t=>t.Id)))
                        throw new InvalidDataException("Unexpected faction technologies");
                    if(pools[p].Faction==CrownFaction.Northern)
                        foreach(var ritual in DataApi.GetEnumerator<CrownMythicRitualCsvData>())
                        {
                            var stats=CrownAttributeRules.ForPlayer(s,p,ritual.UnitId);
                            ritualFood[ritual.UnitId]=CrownEconomyRules.RecruitmentCost(s,null,stats).Food;
                            mythicArmor[ritual.UnitId]=stats.Armor;
                        }
                    armies[p]=DrawFieldArmy(p,pools[p]);
                    foreach(string id in armies[p].Distinct())
                        if(new FieldPrice(s,p,id).Value!=pools[p].Prices[id].Value)
                            throw new InvalidDataException($"Recruitment projection differs from match for {p} / {id}");
                }
                cells=armies.Select(a=>new CrownCell[a.Count]).ToArray();
                Deploy(map,armies,cells);
                CrownNavigationCache.For(s,true);
                for(int p=0;p<2;p++)
                    for(int i=0;i<armies[p].Count;i++)
                    {
                        var unit=CrownEconomyRules.AddUnit(s,armies[p][i],p,cells[p][i],false);
                        unit.Strategy.Owner=p;unit.Strategy.Kind=ECrownStrategicTask.Attack;
                        unit.Strategy.Stance=ECrownBattleStance.Hurry;unit.Strategy.Destination=Center;
                    }
            }
            CrownNavigationCache.For(s,true);
            observedState=s;
            s.UnitChanges.MessageDispatcher.AddListener((int)EListenableVariableEvent.Dirty,this);
            var moonTurns=new List<int>();
            CrownEconomyRules.BeginTurn(s);BeginTurn(s);
            var casts=new[]{new Dictionary<string,int>(),new Dictionary<string,int>()};
            int northern=s.Armies[1].Info.Faction==CrownFaction.Northern?1:0;
            var allies=new HashSet<int>(s.Units.Where(u=>u.Owner==northern).Select(u=>u.Id));
            var tossed=new HashSet<int>();
            int breathHits=0,breathAllies=0,breathGroups=0,tossTargets=0,followUps=0;
            var sergeantActions=new List<object>();
            var unitActions=new List<object>();
            int prayersCompleted=0,orbBursts=0,orbDamagingBursts=0,orbHits=0,orbDamage=0;
            int turns=0,huntRefreshes=0;
            var hunters=RefreshedHunters=new HashSet<int>();
            int huntFollowUps=0,huntRearAttacks=0,huntDoubleKills=0;
            while(s.Winner<0 && turns/2<maxRounds && s.Revision<maxActions && s.Units.Any(u=>u.Hp>0))
            {
                int before=s.Revision;
                var action=CrownAiPlanner.NextPointAction(s);
                bool follow=action.Kind==CrownActionKind.Attack && hunters.Contains(action.Unit);
                bool rear=follow && CrownAttackRollRules.FromBehind(
                    CrownBoardRules.Footprint(s.UnitById(action.Unit),action.Destination),
                    s.UnitById(action.Target));
                // Collect attacks only, excluding counters and the gunner's ordinary melee strike.
                var actor=action.Kind is CrownActionKind.EndTurn or CrownActionKind.FactionAbility
                    ?null:s.UnitById(action.Unit);
                string unitId=actor?.UnitId;
                var origin=actor?.Cell??default;
                var sergeant=action.Kind==CrownActionKind.Attack || action.SkillId=="werewolf-shotgun"?actor:null;
                var splash=sergeant==null?null:CrownSkillRules.SergeantSplash(sergeant);
                if(splash?.Id=="werewolf-shotgun-spread" && action.SkillId!="werewolf-shotgun")splash=null;
                string form=splash==null?null:CrownBoardRules.UnitData(sergeant).VisualId;
                string error=CrownActionRules.Execute(s,action);
                if(error!=null || s.Revision!=before+1)
                    throw new InvalidOperationException($"Rejected seed {Seed} rev {before} unit {action.Unit} {action.Kind} {action.SkillId} {action.AttackId} at {action.Destination}: {error}");
                if(action.Kind is CrownActionKind.Skill or CrownActionKind.FactionAbility)
                {
                    var tally=casts[action.Player];
                    tally.TryGetValue(action.SkillId,out int n);tally[action.SkillId]=n+1;
                    if(action.SkillId=="full-moon")moonTurns.Add(s.Armies[action.Player].Info.OwnTurn);
                    if(action.SkillId=="empire-hunt" && s.Units.Exists(u=>u.Id==action.Unit && u.Hp>0 && !u.Acted))
                    {
                        huntRefreshes++;
                        hunters.Add(action.Unit);
                    }
                }
                // Record only events credited to the acting unit. Exclude retaliation and end-turn effects.
                if(unitId!=null)
                {
                    int hits=0,damage=0,healingRoll=0,extra=0,loss=0;
                    foreach(var hit in s.Events)
                    {
                        if(hit.Actor!=action.Unit)continue;
                        if(hit.HpLoss<0){healingRoll-=hit.HpLoss;continue;}
                        int amount=hit.HpLoss+hit.ShieldLoss+hit.TemporaryShieldLoss;
                        if(amount<=0)continue;
                        hits++;damage+=amount;
                        if(splash!=null && hit.Kind==CrownEventKind.AreaDamage && hit.Target!=action.Target)
                        {extra++;loss+=amount;}
                    }
                    int turn=s.Armies[action.Player].Info.OwnTurn;
                    unitActions.Add(new{side=action.Player,actor=action.Unit,unitId,turn,kind=action.Kind.ToString(),
                        skill=action.SkillId,attack=action.AttackId,target=action.Target,from=origin.Y*FieldSize+origin.X,
                        to=action.Destination.Y*FieldSize+action.Destination.X,hits,damage,healingRoll});
                    if(splash!=null)sergeantActions.Add(new{actor=action.Unit,turn,form,skill=splash.Id,extra,loss});
                }
                // Observe resolved events only. Count at most one follow-up per thrown target.
                if(action.Player==0 || matchup!=null)
                {
                    int victims=0;
                    foreach(var hit in s.Events)
                    {
                        if(hit.Kind==CrownSkillTossRules.FlightKind && action.SkillId=="northern-horn-toss")
                        {
                            tossed.Add(hit.Target);tossTargets++;
                        }
                        if(!hit.HasDamageRoll || hit.Actor!=action.Unit)continue;
                        if(follow && hit.Target==action.Target && hunters.Remove(action.Unit))
                        {
                            huntFollowUps++;
                            if(rear)huntRearAttacks++;
                            if(hit.HpLoss>0 && hit.HpAfter==0)huntDoubleKills++;
                        }
                        if(hit.AttackId=="Northern_FrostDragon_FrostBreath")
                        {
                            if(allies.Contains(hit.Target))breathAllies++;
                            else {breathHits++;victims++;}
                        }
                        if(action.SkillId!="northern-horn-toss" && tossed.Remove(hit.Target))followUps++;
                    }
                    if(victims>=2)breathGroups++;
                }
                if(action.Kind==CrownActionKind.EndTurn)
                {
                    // Delayed skills settle on the next owner's turn, outside the cast action.
                    for(int i=0;i<s.Events.Count;i++)
                    {
                        var entry=s.Events[i];
                        if(entry.Kind==CrownEventKind.Heal && entry.AttackId=="Northern_OrthodoxPriest_Prayer")prayersCompleted++;
                        if(entry.Kind!=CrownEventKind.AreaBurst || entry.Area?.SkillId!="goblin-chaos-orb")continue;
                        orbBursts++;
                        int beforeBurst=orbDamage;
                        for(int j=1;j<=entry.AreaResultCount;j++)
                        {
                            var hit=s.Events[i+j];
                            if(hit.Actor!=entry.Actor || hit.Kind!=CrownEventKind.AreaDamage)continue;
                            int loss=hit.HpLoss+hit.ShieldLoss+hit.TemporaryShieldLoss;
                            if(loss>0){orbHits++;orbDamage+=loss;}
                        }
                        if(orbDamage>beforeBurst)orbDamagingBursts++;
                    }
                    tossed.Clear();
                    hunters.Clear();
                    turns++;
                    if(s.Winner<0)BeginTurn(s);
                }
                else Observe(s);
                if(s.Phase==CrownPhase.Presenting)s.Phase=s.Winner>=0?CrownPhase.Finished:s.PhaseAfterPresentation;
            }
            var result=new {Seed,template,first,Vertical,LowSide,combatSeed,size=FieldSize,Budget,InitialValues,
                budgets=pools.Select(pool=>pool.Budget),
                factions=s.Armies.Select(a=>a.Info.Faction.ToString()),technologies,ritualFood,mythicArmor,armies,
                recruitment=pools.Select(pool=>pool.Prices),
                positions=cells.Select(side=>side.Select(c=>c.Y*FieldSize+c.X)),
                terrain=map.Terrain.Select(t=>new{cell=t.Cell.Y*FieldSize+t.Cell.X,kind=t.Terrain.ToString()}),
                casts,unitActions,sergeantActions,huntRefreshes,huntFollowUps,huntRearAttacks,huntDoubleKills,
                delayedSkills=new{prayersCompleted,orbBursts,orbDamagingBursts,orbHits,orbDamage},
                moonTurns,initialGold,ownTurns=s.Armies.Select(a=>a.Info.OwnTurn),
                remainingGold=s.Armies.Select(a=>a.Economy.Gold),mythicActions=new{breathHits,breathAllies,breathGroups,tossTargets,followUps},
                turns,actions=s.Revision,survivors=s.Units.Count(u=>u.Hp>0),winner=s.Winner,
                reason=s.VictoryReason??(turns/2>=maxRounds?"round_limit":s.Revision>=maxActions?"action_limit":"empty")};
            string path=Path.Combine(output,$"match-{Seed}.json");
            File.WriteAllText(path+".partial",JsonConvert.SerializeObject(result));
            File.Move(path+".partial",path);
        }

        internal static void PlayExpansion(int seed,string output,int maxRounds,int maxActions,CrownFaction[] matchup=null)
        {
            catalog??=new FieldCatalog();
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try{new CrownPointScenario(seed,catalog,matchup).PlayField(battle,output,maxRounds,maxActions);}
            finally{battle.CollectToPool();}
        }
    }
}
#endif
