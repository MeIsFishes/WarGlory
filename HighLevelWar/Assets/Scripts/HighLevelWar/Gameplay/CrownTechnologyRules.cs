using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    // Per army, in research order. No references to a battle or pooled unit.
    internal sealed class CrownTechnologyIndex
    {
        private readonly Dictionary<ECrownTaskResponse,List<CrownTechnologyCsvData>> responses=new();
        private readonly List<(string Kind,CrownTechnologyCsvData Source,CrownTechnologyModifier Value)> modifiers=new();
        private readonly int count;

        internal static CrownTechnologyIndex For(CrownArmyState army)
        {
            var progression=army.Progression;
            var completed=progression.CompletedTechnologies;
            if(progression.TechnologyIndex==null || progression.TechnologyIndex.count!=completed.Count)
                progression.TechnologyIndex=new CrownTechnologyIndex(completed);
            return progression.TechnologyIndex;
        }

        private CrownTechnologyIndex(List<string> completed)
        {
            count=completed.Count;
            foreach(var id in completed)
            {
                var data=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(data==null)continue;
                foreach(var target in data.Responses.Targets)
                {
                    if(!responses.TryGetValue(target,out var entries))responses.Add(target,entries=new());
                    entries.Add(data);
                }
                if(!data.Responses.Has(ECrownTaskResponse.UnitModifiers))continue;
                string kind=data.Responses.Blackboard.GetString("Kind");
                // Resolve values once. Equipment and tags can change eligibility independently.
                if(data.Modifier(kind) is { } modifier)modifiers.Add((kind,data,modifier));
            }
        }

        internal List<CrownTechnologyCsvData> Responders(ECrownTaskResponse target)
            =>responses.TryGetValue(target,out var entries)?entries:null;

        // The same modifier kind can have different beneficiaries. Preserve first matching source.
        internal sealed class UnitEffects
        {
            internal readonly CrownTechnologyIndex Index;
            internal readonly CrownIncomingDamageListeners Incoming;
            private readonly Dictionary<string,(CrownTechnologyCsvData Source,CrownTechnologyModifier Value)> modifiers=new();
            private readonly string id,model;
            private readonly ECrownUnitTag tags;
            private readonly string[] attacks,skills;

            internal UnitEffects(CrownTechnologyIndex index,ICrownUnitStats unit)
            {
                Index=index;
                id=unit.Id;model=unit.VisualId;tags=unit.Tags;
                // A summon's selected attack lives in a mutable single-element array.
                attacks=(string[])unit.AttackIds.Clone();
                skills=(unit as CrownUnitStats)?.SpawnSkillIds;
                Incoming=CrownIncomingDamageListeners.Create(index.Responders(ECrownTaskResponse.IncomingDamage),unit);
                foreach(var entry in index.modifiers)
                    if(!modifiers.ContainsKey(entry.Kind) && entry.Source.Applies(unit))
                        modifiers.Add(entry.Kind,(entry.Source,entry.Value));
            }

            internal bool Matches(CrownTechnologyIndex index,ICrownUnitStats unit)
            {
                if(Index!=index || id!=unit.Id || model!=unit.VisualId || tags!=unit.Tags ||
                    skills!=(unit as CrownUnitStats)?.SpawnSkillIds)return false;
                var current=unit.AttackIds;
                if(current.Length!=attacks.Length)return false;
                for(int i=0;i<current.Length;i++)if(current[i]!=attacks[i])return false;
                return true;
            }

            internal (CrownTechnologyCsvData Source,CrownTechnologyModifier Value)? Find(string kind)
                =>modifiers.TryGetValue(kind,out var entry)?entry:null;
        }

        internal (CrownTechnologyCsvData Source,CrownTechnologyModifier Value)? Find(ICrownUnitStats unit,string kind)
        {
            if(unit is CrownUnitStats stats && stats.Technology?.Index==this)return stats.Technology.Find(kind);
            // Player-wide queries and detached catalog projections have no bound unit.
            foreach(var entry in modifiers)
                if(entry.Kind==kind && (unit==null || entry.Source.Applies(unit)))return (entry.Source,entry.Value);
            return null;
        }
    }

    public static class CrownTechnologyRules
    {
        public const string SourcePrefix="technology:";
        internal const string CompletedKind=CrownEventKind.ResearchCompleted;
        public static bool HasCatalog(CrownFaction faction)
        {
            foreach(var data in DataApi.GetEnumerator<CrownTechnologyCsvData>())if(data.SupportsFaction(faction))return true;
            return false;
        }
        public static List<CrownTechnologyCsvData> Catalog(CrownFaction faction)
        {
            var result=new List<CrownTechnologyCsvData>();
            foreach(var data in DataApi.GetEnumerator<CrownTechnologyCsvData>())if(data.SupportsFaction(faction))result.Add(data);
            return result;
        }
        public static CrownBuildingState Headquarters(CrownBattleState state,int player)
        {
            foreach(var def in CrownBoardRules.Map(state).Buildings)
            {
                if(!def.Headquarters)continue;
                var building=CrownBoardRules.Building(state,def.Id);
                if(building?.Owner==player)return building;
            }
            return null;
        }
        public static bool Completed(CrownArmyState army,string id)=>army.Progression.CompletedTechnologies?.Contains(id)==true;
        // Orders, AI and UI share these queries. Descendants inherit their route's exclusions.
        public static bool DependsOn(CrownTechnologyCsvData technology,string ancestor)
        {
            if(technology==null)return false;
            if(technology.Id==ancestor)return true;
            foreach(var id in technology.Prerequisites)
            {
                var parent=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(parent!=null && DependsOn(parent,ancestor))return true;
            }
            return false;
        }
        public static bool Locks(CrownTechnologyCsvData source,CrownTechnologyCsvData target)
        {
            if(source==null || target==null || source.Id==target.Id)return false;
            foreach(var id in source.Excludes)if(DependsOn(target,id))return true;
            foreach(var id in source.Prerequisites)
            {
                var parent=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(parent!=null && Locks(parent,target))return true;
            }
            return false;
        }
        public static bool Locked(CrownArmyState army,CrownTechnologyCsvData technology)
        {
            if(army.Progression.CompletedTechnologies!=null)
                foreach(var id in army.Progression.CompletedTechnologies)
                    if(Locks(DataApi.GetData<CrownTechnologyCsvData>(id),technology))return true;
            var researching=army.Progression.Research.TechnologyId;
            return !string.IsNullOrEmpty(researching) && Locks(DataApi.GetData<CrownTechnologyCsvData>(researching),technology);
        }
        public static bool PrerequisitesMet(CrownArmyState army,CrownTechnologyCsvData technology)
        {
            foreach(var id in technology.Prerequisites)if(!Completed(army,id))return false;
            return true;
        }
        public static void ValidateCatalog()
        {
            var visiting=new HashSet<string>();
            var complete=new HashSet<string>();
            foreach(var data in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                ValidatePrerequisites(data,visiting,complete);
            foreach(var data in DataApi.GetEnumerator<CrownTechnologyCsvData>())
            {
                var references=new HashSet<string>();
                foreach(var id in data.Excludes)
                {
                    var other=DataApi.GetData<CrownTechnologyCsvData>(id);
                    if(other==null || other.Id==data.Id || !Array.TrueForAll(data.Factions,other.SupportsFaction) || DependsOn(data,id) || DependsOn(other,data.Id) || !references.Add(id))
                        throw new ArgumentException("Invalid technology exclusion: "+data.Id+" -> "+id);
                }
            }
        }
        private static void ValidatePrerequisites(CrownTechnologyCsvData data,HashSet<string> visiting,HashSet<string> complete)
        {
            if(complete.Contains(data.Id))return;
            foreach(var faction in data.Factions)
                if(Array.IndexOf(CrownFactionCsvData.Get(faction).TechnologyBuildingKeys,data.BuildingKey(faction))<0)
                    throw new ArgumentException("Technology building is not in the faction catalog: "+data.Id+"/"+faction);
            if(!visiting.Add(data.Id))throw new ArgumentException("Technology prerequisite cycle: "+data.Id);
            var references=new HashSet<string>();
            foreach(var id in data.Prerequisites)
            {
                var parent=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(parent==null || parent.Tier>data.Tier ||
                    !Array.TrueForAll(data.Factions,f=>parent.SupportsFaction(f) && parent.BuildingKey(f)==data.BuildingKey(f)) || !references.Add(id))
                    throw new ArgumentException("Invalid technology prerequisite: "+data.Id+" -> "+id);
                ValidatePrerequisites(parent,visiting,complete);
            }
            visiting.Remove(data.Id);
            complete.Add(data.Id);
        }

        public static string StatusLabel(CrownBattleState state,int player,CrownTechnologyCsvData technology)
        {
            if(technology.Placeholder)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0395");
            if(Completed(state.Armies[player],technology.Id))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0396");
            if(Locked(state.Armies[player],technology))return LocApi.GetLocText("CROWN_TECH_EXCLUDED");
            if(!PrerequisitesMet(state.Armies[player],technology))return LocApi.GetLocText("CROWN_TECH_PREREQUISITE");
            var home=Headquarters(state,player);
            var research=state.Armies[player].Progression.Research;
            if(research.TechnologyId==technology.Id)
                return (string.IsNullOrEmpty(research.PauseReason)?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0397"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0398"))+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0128")+research.Remaining+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0399");
            if(home==null || home.Tier<technology.Tier)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0400")+technology.Tier+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0401");
            if(!string.IsNullOrEmpty(research.TechnologyId))return BbxCommon.LocApi.GetLocText("CROWN_RESEARCH_BUSY");
            if(state.Armies[player].Economy.Food<technology.Food || state.Armies[player].Economy.Gold<technology.Gold)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0403");
            return Problems(state,player,technology).Count==0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0404"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0405");
        }
        public static List<string> Problems(CrownBattleState state,int player,CrownTechnologyCsvData technology)
            =>Problems(state,player,technology,out _);

        internal static List<string> Problems(CrownBattleState state,int player,CrownTechnologyCsvData technology,
            out bool resourcesMissing)
        {
            resourcesMissing=false;
            var errors=new List<string>();
            if(state==null || player<0 || player>=state.Armies.Length || technology==null){errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0406"));return errors;}
            var army=state.Armies[player];var home=Headquarters(state,player);
            if(player!=state.CurrentPlayer || state.Phase!=CrownPhase.Ready || state.Winner!=-2)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0407"));
            if(army.Info.Defeated || army.Info.Control==CrownPlayerControl.Closed)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0408"));
            if(!technology.SupportsFaction(army.Info.Faction))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0409"));
            if(technology.Placeholder)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0410"));
            if(Locked(army,technology))errors.Add(LocApi.GetLocText("CROWN_TECH_EXCLUDED"));
            foreach(var id in technology.Prerequisites)if(!Completed(army,id))errors.Add(LocApi.GetLocText("CROWN_TECH_REQUIRES",DataApi.GetData<CrownTechnologyCsvData>(id)?.DisplayName??id));
            if(Completed(army,technology.Id))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0396"));
            if(!string.IsNullOrEmpty(army.Progression.Research.TechnologyId))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_RESEARCH_BUSY"));
            if(home==null)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0411"));
            else
            {
                if(home.Tier<technology.Tier)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0412")+technology.Tier+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0188"));
                if(CrownEconomyRules.Blocked(state,home))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0414"));
            }
            int otherProblems=errors.Count;
            if(army.Economy.Food<technology.Food)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0192"));
            if(army.Economy.Gold<technology.Gold)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0193"));
            resourcesMissing=otherProblems==0 && errors.Count>0;
            return errors;
        }
        public static string Start(CrownBattleState state,CrownBuildingState building,string id)
        {
            using var resources=CrownResourceRules.Batch(state);
            var technology=DataApi.GetData<CrownTechnologyCsvData>(id);
            var errors=Problems(state,state.CurrentPlayer,technology);
            if(errors.Count>0)return string.Join("；",errors);
            var home=Headquarters(state,state.CurrentPlayer);
            if(building!=home)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0415");
            technology.Validate();
            var problem=ValidateEffect(technology);
            if(problem!=null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0416")+problem;
            var army=state.Armies[state.CurrentPlayer];
            army.Economy.Food-=technology.Food;army.Economy.Gold-=technology.Gold;
            CrownAiFiveLayers.PaidDevelopment(state,state.CurrentPlayer,technology.Food,technology.Gold);
            army.Progression.Research=new CrownResearchState{TechnologyId=id,Remaining=technology.Turns,SubmittedTurn=army.Info.OwnTurn};
            state.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0417")+technology.DisplayName+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0418");
            Record(state,home,technology,CrownEventKind.ResearchStarted);
            CrownResourceRules.Changed(state);
            UnityEngine.Debug.Log("[CrownFlow] research-start player="+state.CurrentPlayer+" technology="+id+" turn="+army.Info.OwnTurn+" paid="+technology.Food+"/"+technology.Gold);
            return null;
        }
        public static void Complete(CrownBattleState state,CrownBuildingState home)
        {
            using var resources=CrownResourceRules.Batch(state);
            var army=state.Armies[home.Owner];
            var technology=DataApi.GetData<CrownTechnologyCsvData>(army.Progression.Research.TechnologyId)??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0419"));
            if(technology.Placeholder || !technology.SupportsFaction(army.Info.Faction) || Completed(army,technology.Id))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0420"));
            InitializeCompletedTechnology(state,home.Owner,technology);
            army.Progression.Research=default;
            state.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0421")+technology.DisplayName;
            Record(state,home,technology,CompletedKind);
            UnityEngine.Debug.Log("[CrownFlow] research-complete player="+home.Owner+" technology="+technology.Id+" turn="+army.Info.OwnTurn);
        }
        public static void Advance(CrownBattleState state,int player)
        {
            var army=state.Armies[player];
            if(string.IsNullOrEmpty(army.Progression.Research.TechnologyId))return;
            var home=Headquarters(state,player);
            if(home==null || army.Info.Defeated){army.Progression.Research=default;return;}
            ref var research=ref army.Progression.Research;
            research.PauseReason=CrownEconomyRules.Blocked(state,home)?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0211"):null;
            if(research.PauseReason!=null || research.SubmittedTurn>=army.Info.OwnTurn)return;
            // Apply before clearing the final turn so invalid effects remain retryable.
            if(research.Remaining<=1)Complete(state,home);
            else research.Remaining--;
        }
        public static string Cancel(CrownBattleState state,string id)
        {
            var army=state.Armies[state.CurrentPlayer];
            if(string.IsNullOrEmpty(id) || army.Progression.Research.TechnologyId!=id)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0006");
            army.Progression.Research=default;
            CrownResourceRules.Changed(state);
            return null;
        }
        // Startup presets may own technology from both factions; normal research validates faction above.
        internal static void InitializeCompletedTechnology(CrownBattleState state,int player,CrownTechnologyCsvData technology)
        {
            using var resources=CrownResourceRules.Batch(state);
            var army=state.Armies[player];
            if(technology.Placeholder || Completed(army,technology.Id))return;
            technology.Validate();
            var problem=ValidateEffect(technology);
            if(problem!=null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0416")+problem);
            Apply(state,player,technology,null,ECrownTechnologyMode.Complete);
            army.Progression.CompletedTechnologies??=new List<string>();army.Progression.CompletedTechnologies.Add(technology.Id);
            CrownResourceRules.Changed(state);
            army.Progression.AttributeCache?.Clear();
            foreach(var unit in state.Units)if(unit.Owner==player)
            {
                unit.AttributesReady=false;
                CrownAttributeRules.ForUnit(unit);
            }
        }
        private static void Record(CrownBattleState state,CrownBuildingState home,CrownTechnologyCsvData technology,string kind)
        {
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=kind,Player=home.Owner,SubjectId=technology.Id,Actor=-1,Target=-1,
                Cell=CrownBoardRules.Map(state).Buildings.Find(def=>def.Id==home.Id).Anchor});
        }
        private static string ValidateEffect(CrownTechnologyCsvData technology)
        {
            return technology.Responses.Validate();
        }
        private static void Apply(CrownBattleState state,int player,CrownTechnologyCsvData technology,CrownUnitState unit,ECrownTechnologyMode mode)
        {
            var context=TaskApi.CreateContext<TaskContextCrownTechnology>();
            try
            {
                context.State=state;context.Player=player;context.SourceId=technology.Id;context.SourceName=technology.DisplayName;context.Unit=unit;context.Mode=mode;
                technology.Responses.Run(ECrownTaskResponse.Attributes,context);
            }
            finally{context.CollectToPool();}
        }
        public static void ApplyOwnedToUnit(CrownBattleState state,CrownUnitState unit)
        {
            if(unit.Owner<0)return;
            foreach(var id in state.Armies[unit.Owner].Progression.CompletedTechnologies)
                Apply(state,unit.Owner,DataApi.GetData<CrownTechnologyCsvData>(id),unit,ECrownTechnologyMode.Spawn);
        }

        internal static void RewardPlunder(CrownBattleState state,int player,int formerOwner,CrownBuildingDefinition building,int prosperityLost,int buildingsRemoved)
        {
            if(player<0 || formerOwner<0 || !CrownTeamRules.IsEnemy(state,formerOwner,player) ||
                prosperityLost<=0 && buildingsRemoved<=0)return;
            var modifier=Capability(state,player,null,"SettlementPlunder");
            if(!modifier.HasValue)return;
            var economy=state.Armies[player].Economy;
            int reward=(int)Math.Min((long)int.MaxValue-economy.Gold,
                (long)modifier.Value.EffectAmount*Math.Max(0,prosperityLost)+(long)modifier.Value.SecondaryAmount*Math.Max(0,buildingsRemoved));
            if(reward<=0)return;
            economy.Gold+=reward;
            CrownBattleLog.Add(state,new CrownBattleEvent{Kind=CrownEventKind.Plunder,GoldDelta=reward,Player=player,SubjectId=building.Id,Cell=building.Anchor});
            CrownResourceRules.Changed(state);
        }

        public static bool HasCapability(CrownBattleState state,CrownUnitState unit,string capability)
            =>unit.Owner>=0 && Capability(state,unit.Owner,CrownBoardRules.UnitData(unit),capability).HasValue;
        public static CrownTechnologyModifier? Capability(CrownBattleState state,int owner,ICrownUnitStats unit,string capability)
        {
            if(owner<0)return null;
            return CrownTechnologyIndex.For(state.Armies[owner]).Find(unit,capability)?.Value;
        }
        internal static void DispatchDeathRewards(TaskContextCrownBuff source)
        {
            var state=source.State;
            for(int player=0;player<state.Armies.Length;player++)
            {
                var army=state.Armies[player];
                if(army==null)continue;
                var listeners=CrownTechnologyIndex.For(army).Responders(ECrownTaskResponse.DeathsSettled);
                if(listeners==null)continue;
                foreach(var data in listeners)
                {
                    if(data.Placeholder)continue;
                    var c=TaskApi.CreateContext<TaskContextCrownBuff>();
                    try
                    {
                        c.State=state;c.Player=player;c.Event=source.Event;c.Deaths=source.Deaths;
                        c.SourceId=SourcePrefix+data.Id;c.SourceName=data.DisplayName;
                        data.Responses.Run(ECrownTaskResponse.DeathsSettled,c);
                    }
                    finally{c.CollectToPool();}
                }
            }
        }

        public static void DispatchEffects(TaskContextCrownBuff source)
        {
            if(source.Unit==null || source.Unit.Owner<0)return;
            if(!Enum.TryParse(source.Event.ToString(),out ECrownTaskResponse target))return;
            var listeners=CrownTechnologyIndex.For(source.State.Armies[source.Unit.Owner]).Responders(target);
            if(listeners==null)return;
            foreach(var data in listeners)
            {
                if(data.Placeholder)continue;
                var c=TaskApi.CreateContext<TaskContextCrownBuff>();
                try
                {
                    c.State=source.State;c.Unit=source.Unit;c.Target=source.Target;c.Player=source.Player;c.Event=source.Event;c.Deaths=source.Deaths;
                    c.HealingRoll=source.HealingRoll;c.PrimaryHealing=source.PrimaryHealing;c.AttackId=source.AttackId;c.AttackTags=source.AttackTags;c.SkillId=source.SkillId;
                    c.Settlement=source.Settlement;
                    c.SourceId="technology:"+data.Id;c.SourceName=data.DisplayName;
                    c.ApplyBlackBoardInjection(data.Responses.Blackboard);
                    if(CrownTaskInputs.Matches(c,CrownBoardRules.UnitData(c.Unit)) &&
                        (target is not (ECrownTaskResponse.AttackStarted or ECrownTaskResponse.AttackCompleted or ECrownTaskResponse.HealCompleted) ||
                         CrownTaskInputs.MatchesAttack(c,c.AttackId,c.AttackTags)))data.Responses.Run(target,c);
                }
                finally{c.CollectToPool();}
            }
        }
        public static string OrderLabel(CrownBuildingState building)
        {
            if(building?.Order==CrownOrderKind.Ritual)return CrownMythicRitualRules.OrderLabel(building);
            if(building==null || building.Order==CrownOrderKind.None)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0425");
            string name=building.Order==CrownOrderKind.Construction?BbxCommon.LocApi.GetLocText("CROWN_CONSTRUCTION_Order"):
                building.Order==CrownOrderKind.Upgrade?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0120"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0427")+DataApi.GetData<CrownUnitCsvData>(building.UnitId)?.DisplayName;
            if(building.HasPendingRecruitment && building.ProductionTotal>1)name+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0128")+building.ProductionRemaining+"/"+building.ProductionTotal+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0428");
            return name+" · "+(building.Remaining==0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0429"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0430")+building.Remaining+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0431"))+
                (string.IsNullOrEmpty(building.PauseReason)?"":BbxCommon.LocApi.GetLocText("CROWN_TEXT_0432")+building.PauseReason);
        }
    }
}
