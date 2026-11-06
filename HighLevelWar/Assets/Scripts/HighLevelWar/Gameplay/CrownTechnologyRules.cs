using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownTechnologyRules
    {
        public const string SourcePrefix="technology:";
        public static bool HasCatalog(CrownFaction faction)
        {
            foreach(var data in DataApi.GetEnumerator<CrownTechnologyCsvData>())if(data.Faction==faction)return true;
            return false;
        }
        public static List<CrownTechnologyCsvData> Catalog(CrownFaction faction)
        {
            var result=new List<CrownTechnologyCsvData>();
            foreach(var data in DataApi.GetEnumerator<CrownTechnologyCsvData>())if(data.Faction==faction)result.Add(data);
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
        public static string StatusLabel(CrownBattleState state,int player,CrownTechnologyCsvData technology)
        {
            if(technology.Placeholder)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0395");
            if(Completed(state.Armies[player],technology.Id))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0396");
            var home=Headquarters(state,player);
            var research=state.Armies[player].Progression.Research;
            if(research.TechnologyId==technology.Id)
                return (string.IsNullOrEmpty(research.PauseReason)?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0397"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0398"))+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0128")+research.Remaining+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0399");
            if(home==null || home.Tier<technology.Tier)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0400")+technology.Tier+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0401");
            if(!string.IsNullOrEmpty(research.TechnologyId))return BbxCommon.LocApi.GetLocText("CROWN_RESEARCH_BUSY");
            if(state.Armies[player].Economy.Food<technology.Food || state.Armies[player].Economy.Gold<technology.Gold)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0403");
            return Problems(state,player,technology).Count==0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0404"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0405");
        }
        public static List<string> Problems(CrownBattleState state,int player,CrownTechnologyCsvData technology,bool revealBlockers=false)
        {
            var errors=new List<string>();
            if(state==null || player<0 || player>=state.Armies.Length || technology==null){errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0406"));return errors;}
            var army=state.Armies[player];var home=Headquarters(state,player);
            if(player!=state.CurrentPlayer || state.Phase!=CrownPhase.Ready || state.Winner!=-2)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0407"));
            if(army.Info.Defeated || army.Info.Control==CrownPlayerControl.Closed)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0408"));
            if(technology.Faction!=army.Info.Faction)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0409"));
            if(technology.Placeholder)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0410"));
            if(Completed(army,technology.Id))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0396"));
            if(!string.IsNullOrEmpty(army.Progression.Research.TechnologyId))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_RESEARCH_BUSY"));
            if(home==null)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0411"));
            else
            {
                if(home.Tier<technology.Tier)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0412")+technology.Tier+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0188"));
                if(CrownEconomyRules.Blocked(state,home,revealBlockers))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0414"));
            }
            if(army.Economy.Food<technology.Food)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0192"));
            if(army.Economy.Gold<technology.Gold)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0193"));
            return errors;
        }
        public static string Start(CrownBattleState state,CrownBuildingState building,string id)
        {
            using var resources=CrownResourceRules.Batch(state);
            var technology=DataApi.GetData<CrownTechnologyCsvData>(id);
            // A submitted order discovers a real blocker just like recruitment/upgrade.
            // Read-only UI queries keep revealBlockers false.
            var errors=Problems(state,state.CurrentPlayer,technology,true);
            if(errors.Count>0)return string.Join("；",errors);
            var home=Headquarters(state,state.CurrentPlayer);
            if(building!=home)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0415");
            technology.Validate();
            var problem=ValidateEffect(technology);
            if(problem!=null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0416")+problem;
            var army=state.Armies[state.CurrentPlayer];
            army.Economy.Food-=technology.Food;army.Economy.Gold-=technology.Gold;
            CrownAiFiveLayers.PaidDevelopment(state,state.CurrentPlayer);
            army.Progression.Research=new CrownResearchState{TechnologyId=id,Remaining=technology.Turns,SubmittedTurn=army.Info.OwnTurn};
            state.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0417")+technology.DisplayName+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0418");
            Record(state,home,technology,BbxCommon.LocApi.GetLocText("CROWN_TEXT_0116"));
            CrownResourceRules.Changed(state);
            UnityEngine.Debug.Log("[CrownFlow] research-start player="+state.CurrentPlayer+" technology="+id+" turn="+army.Info.OwnTurn+" paid="+technology.Food+"/"+technology.Gold);
            return null;
        }
        public static void Complete(CrownBattleState state,CrownBuildingState home)
        {
            using var resources=CrownResourceRules.Batch(state);
            var army=state.Armies[home.Owner];
            var technology=DataApi.GetData<CrownTechnologyCsvData>(army.Progression.Research.TechnologyId)??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0419"));
            if(technology.Placeholder || technology.Faction!=army.Info.Faction || Completed(army,technology.Id))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0420"));
            InitializeCompletedTechnology(state,home.Owner,technology);
            army.Progression.Research=default;
            state.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0421")+technology.DisplayName;
            Record(state,home,technology,BbxCommon.LocApi.GetLocText("CROWN_TEXT_0117"));
            UnityEngine.Debug.Log("[CrownFlow] research-complete player="+home.Owner+" technology="+technology.Id+" turn="+army.Info.OwnTurn);
        }
        public static void Advance(CrownBattleState state,int player)
        {
            var army=state.Armies[player];
            if(string.IsNullOrEmpty(army.Progression.Research.TechnologyId))return;
            var home=Headquarters(state,player);
            if(home==null || army.Info.Defeated){army.Progression.Research=default;return;}
            ref var research=ref army.Progression.Research;
            research.PauseReason=CrownEconomyRules.Blocked(state,home,true)?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0211"):null;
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
            foreach(var unit in state.Units)if(unit.Owner==player)unit.AttributesReady=false;
            CrownFormationRules.Refresh(state);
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

        public static bool HasCapability(CrownBattleState state,CrownUnitState unit,string capability)
            =>unit.Owner>=0 && Capability(state,unit.Owner,CrownBoardRules.UnitData(unit),capability).HasValue;
        public static CrownTechnologyModifier? Capability(CrownBattleState state,int owner,ICrownUnitStats unit,string capability)
        {
            if(owner<0)return null;
            foreach(var id in state.Armies[owner].Progression.CompletedTechnologies)
            {
                var technology=DataApi.GetData<CrownTechnologyCsvData>(id);
                var result=technology?.Modifier(capability,unit);
                if(result.HasValue)return result;
            }
            return null;
        }
        public static void DispatchEffects(TaskContextCrownBuff source)
        {
            if(source.Unit==null || source.Unit.Owner<0)return;
            if(!Enum.TryParse(source.Event.ToString(),out ECrownTaskResponse target))return;
            foreach(var id in source.State.Armies[source.Unit.Owner].Progression.CompletedTechnologies)
            {
                var data=DataApi.GetData<CrownTechnologyCsvData>(id);
                if(data==null || data.Placeholder || !data.Responses.Has(target))continue;
                var c=TaskApi.CreateContext<TaskContextCrownBuff>();
                try
                {
                    c.State=source.State;c.Unit=source.Unit;c.Target=source.Target;c.Player=source.Player;c.Event=source.Event;c.Deaths=source.Deaths;
                    c.HealingRoll=source.HealingRoll;c.PrimaryHealing=source.PrimaryHealing;c.AttackId=source.AttackId;c.SkillId=source.SkillId;
                    c.SourceId="technology:"+data.Id;c.SourceName=data.DisplayName;
                    c.ApplyBlackBoardInjection(data.Responses.Blackboard);
                    if(CrownTaskInputs.Matches(c,CrownBoardRules.UnitData(c.Unit)) &&
                        (target is not (ECrownTaskResponse.AttackStarted or ECrownTaskResponse.AttackCompleted or ECrownTaskResponse.HealCompleted) ||
                         CrownTaskInputs.MatchesAttack(c,c.AttackId)))data.Responses.Run(target,c);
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
            if(building.Order==CrownOrderKind.Recruit && building.ProductionTotal>1)name+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0128")+building.ProductionRemaining+"/"+building.ProductionTotal+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0428");
            return name+" · "+(building.Remaining==0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0429"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0430")+building.Remaining+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0431"))+
                (string.IsNullOrEmpty(building.PauseReason)?"":BbxCommon.LocApi.GetLocText("CROWN_TEXT_0432")+building.PauseReason);
        }
    }
}
