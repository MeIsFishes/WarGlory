using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BbxCommon;
using LitJson;

namespace HighLevelWar
{
    public sealed class CrownAiEntryDocument
    {
        public string RoleId,FrontPolicyKey,SquadsKey,TacticsKey,ResearchKey,RosterKey;
        public CrownAiRoleData Core;
    }
    public sealed class CrownAiRosterEntry
    {
        public string UnitId,RecruitScoreTask;
        public string[] Positions;
        public double RecruitBaseMultiplier=1;
        public double RecruitBias,GoldBonus,AffordableFoodBonus,EnemyInfantryBonus;
        public double EnemyInfantryThreshold=.5;
        public int MaxRecruitTier=3;
        public double AffordableRecruitBonus, TierTwoRecruitPenalty;

        public double AffordableRecruitAdjustment(int headquartersTier)
            => AffordableRecruitBonus - (headquartersTier >= 2 ? TierTwoRecruitPenalty : 0);
    }
    public sealed class CrownAiFormationsDocument { public string RoleId;public CrownAiSquadData[] Templates; }
    public sealed class CrownAiResearchDefaults { public Dictionary<string,string> Scores; }
    public sealed class CrownAiResearchDocument
    {
        public string SharedKey;
        public string[] Technologies;
        public Dictionary<string,string> ScoreOverrides;
        public Dictionary<string,double> Priorities=new();
    }

    /// <summary>Adapts JSON values to Task's existing typed injection parser.</summary>
    public sealed class CrownAiBlackboard
    {
        public Dictionary<string,int> Int;
        public Dictionary<string,long> Long;
        public Dictionary<string,float> Float;
        public Dictionary<string,double> Double;
        public Dictionary<string,bool> Bool;
        public Dictionary<string,string> String;
        public TaskBlackboardInjection Build()
        {
            var text=new StringBuilder();
            Append(Int,"int");Append(Long,"long");Append(Float,"float");Append(Double,"double");Append(Bool,"bool");Append(String,"string");
            if(!TaskBlackboardInjection.TryParse(text.ToString(),out var result,out string error))throw new ArgumentException("Invalid AI parameters: "+error);
            return result;
            void Append<T>(Dictionary<string,T> values,string type)
            {
                if(values==null)return;
                foreach(var item in values)
                {
                    if(text.Length>0)text.Append(';');object value=item.Value;
                    string encoded=value is double d?d.ToString("R",CultureInfo.InvariantCulture):
                        value is float f?f.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(value,CultureInfo.InvariantCulture);
                    text.Append(Escape(item.Key)).Append(',').Append(type).Append(',').Append(Escape(encoded));
                }
            }
        }
        private static string Escape(string value)=>(value??"").Replace("\\","\\\\").Replace(",","\\,").Replace(";","\\;");
    }

    /// <summary>Loads the role index's JSON graph once and publishes ordinary DataApi data.</summary>
    public static class CrownAiJson
    {
        static CrownAiJson()
        {
            JsonMapper.RegisterImporter<string,CrownFaction>(ParseEnum<CrownFaction>);
            JsonMapper.RegisterImporter<string,ECrownSquadMission>(ParseEnum<ECrownSquadMission>);
            JsonMapper.RegisterImporter<string,ECrownAssemblyPolicy>(ParseEnum<ECrownAssemblyPolicy>);
            JsonMapper.RegisterImporter<string,ECrownSquadMemberRole>(ParseEnum<ECrownSquadMemberRole>);
            JsonMapper.RegisterImporter<string,ECrownSquadOrder>(ParseEnum<ECrownSquadOrder>);
        }
        private static T ParseEnum<T>(string text) where T:struct,Enum
        {if(!Enum.TryParse<T>(text,out var value) || !Enum.IsDefined(typeof(T),value))throw new ArgumentException("Invalid "+typeof(T).Name+": "+text);return value;}
        public static T Parse<T>(string text,string source) where T:class,new()
        {
            try
            {
                // Reject repeated dictionary properties before LitJson performs strict typed mapping.
                var objects=new Stack<HashSet<string>>();int roots=0;
                var check=new JsonReader(text){AllowComments=false,AllowSingleQuotedStrings=false};
                while(check.Read())
                {
                    if(check.Token==JsonToken.ObjectStart || check.Token==JsonToken.ArrayStart)
                    {if(objects.Count==0 && ++roots>1)throw new ArgumentException("Multiple JSON roots");objects.Push(check.Token==JsonToken.ObjectStart?new HashSet<string>():null);}
                    else if(check.Token==JsonToken.ObjectEnd || check.Token==JsonToken.ArrayEnd)objects.Pop();
                    else if(check.Token==JsonToken.PropertyName && !objects.Peek().Add((string)check.Value))throw new ArgumentException("Duplicate JSON property: "+check.Value);
                }
                if(roots!=1 || objects.Count!=0)throw new ArgumentException("Expected one JSON object");
                var reader=new JsonReader(text){SkipNonMembers=false,AllowComments=false,AllowSingleQuotedStrings=false};
                return JsonMapper.ToObject<T>(reader)??throw new ArgumentException("Null JSON document");
            }
            catch(Exception error){throw new ArgumentException("Invalid AI JSON "+source+": "+error.Message,error);}
        }
        public static T Load<T>(string key) where T:class,new()
        {
            if(string.IsNullOrWhiteSpace(key) || key.IndexOfAny(new[]{'/','\\','.'})>=0)throw new ArgumentException("AI JSON references require a resource key: "+key);
            if(string.IsNullOrEmpty(ResourceApi.GetFile(key).Path))throw new ArgumentException("Missing AI JSON: "+key);
            var asset=ResourceApi.LoadTextAsset(key)??throw new ArgumentException("Missing AI JSON text: "+key);
            return Parse<T>(asset.text,key);
        }
        public static CrownAiRoleData LoadRole(string roleId,string key)
        {
            var entry=Load<CrownAiEntryDocument>(key);var role=entry.Core;
            if(entry.RoleId!=roleId || role==null || role.Parameters==null || role.UnitBehaviors==null)
                throw new ArgumentException("Invalid AI entry or roster: "+key);
            foreach(string child in new[]{entry.FrontPolicyKey,entry.SquadsKey,entry.TacticsKey,entry.ResearchKey,entry.RosterKey})
                if(string.IsNullOrEmpty(child) || !child.StartsWith(key+"_",StringComparison.Ordinal))throw new ArgumentException("AI role child must use its entry key prefix: "+child);
            role.UnitRoster=Load<CrownAiRosterData>(entry.RosterKey);role.UnitRoster.Validate(roleId);role.Roster=role.UnitRoster.Units;
            role.Id=roleId;role.JsonKey=key;role.Blackboard=role.Parameters.Build();
            var research=Load<CrownAiResearchDocument>(entry.ResearchKey);
            if(research.Technologies==null || research.ScoreOverrides==null || research.SharedKey==null || !research.SharedKey.StartsWith("CrownAi_shared_",StringComparison.Ordinal))
                throw new ArgumentException("Invalid AI research document: "+entry.ResearchKey);
            var researchDefaults=Load<CrownAiResearchDefaults>(research.SharedKey);
            if(researchDefaults.Scores==null)throw new ArgumentException("Missing shared AI research scores: "+research.SharedKey);
            role.ResearchOrder=research.Technologies;role.ResearchScores=new Dictionary<string,string>();
            role.ResearchPriorities=research.Priorities??throw new ArgumentException("Missing AI research priorities: "+entry.ResearchKey);
            foreach(string id in role.ResearchOrder)
            {
                if(string.IsNullOrWhiteSpace(id) || role.ResearchScores.ContainsKey(id))throw new ArgumentException("Duplicate or empty AI research ID: "+id);
                if(!research.ScoreOverrides.TryGetValue(id,out string task) && !researchDefaults.Scores.TryGetValue(id,out task))throw new ArgumentException("Missing AI research score: "+id);
                RequireTask(task);role.ResearchScores.Add(id,task);
            }
            foreach(string id in research.ScoreOverrides.Keys)if(!role.ResearchScores.ContainsKey(id))throw new ArgumentException("AI research override outside technology list: "+id);
            foreach(var priority in role.ResearchPriorities)
                if(!role.ResearchScores.ContainsKey(priority.Key) || !double.IsFinite(priority.Value) || priority.Value<0)
                    throw new ArgumentException("Invalid AI research priority: "+priority.Key);
            if(role.UpgradeTechnologyTargets==null || role.UpgradeTechnologyTargets.Length!=2 || Array.Exists(role.UpgradeTechnologyTargets,n=>n<0))
                throw new ArgumentException("Invalid AI upgrade technology targets: "+key);
            role.AllowedUnits=new string[role.Roster.Length];role.RecruitScoreTasks=new string[role.Roster.Length];var ids=new HashSet<string>();
            for(int i=0;i<role.Roster.Length;i++)
            {
                var member=role.Roster[i];
                if(member==null || string.IsNullOrWhiteSpace(member.UnitId) || !ids.Add(member.UnitId))throw new ArgumentException("Invalid or repeated AI roster unit: "+key);
                role.AllowedUnits[i]=member.UnitId;role.RecruitScoreTasks[i]=member.RecruitScoreTask;RequireTask(member.RecruitScoreTask);
            }
            var overrides=new List<string>();var tasks=new List<string>();
            foreach(var item in role.UnitBehaviors)
            {if(!ids.Contains(item.Key))throw new ArgumentException("AI behavior override outside roster: "+item.Key);RequireTask(item.Value);overrides.Add(item.Key);tasks.Add(item.Value);}
            role.UnitOverrideIds=overrides.ToArray();role.UnitOverrideTasks=tasks.ToArray();
            string problem=role.BlackboardProblem();if(problem!=null)throw new ArgumentException(problem);
            problem=role.StrategicPoints?.Problem()??(role.StrategicPoints==null?"Missing strategic point policy":null);
            if(problem!=null)throw new ArgumentException(problem);
            if(!Enum.IsDefined(typeof(CrownFaction),role.Faction) || role.MaxBaseTier<1 || role.MaxBaseTier>3 || role.ResearchOrder==null ||
                role.CautiousRiskPercent<1 || role.AggressiveRiskPercent>100 || role.CautiousRiskPercent>role.AggressiveRiskPercent ||
                role.MaxWaitTurns<0 || role.StalledTurns<0 || role.MaxFlanks<0 ||
                role.TierThreeUpgradeBaseBonus<0 || role.TierThreeUpgradeBonusPerTurn<0 || role.TargetFoodParts<=0 || role.TargetGoldParts<=0 || role.DevelopmentIncomePercent<0 || role.DevelopmentIncomePercent>100 || role.DevelopmentFundFoodPerTurn<0 || role.DevelopmentFundGoldPerTurn<0)throw new ArgumentException("Invalid AI core: "+key);
            foreach(double number in new[]{role.DevelopmentTemperature,role.PointTemperature,role.RecruitTemperature,role.HeadquartersWeight,role.DefenseVictoryRatio-1})
                if(!double.IsFinite(number) || number<=0)throw new ArgumentException("Invalid AI sampling or reserve value: "+key);
            foreach(string task in new[]{role.ResourceTask,role.StrategyTask,role.UnitTask,role.DevelopmentTask,role.GrandStrategyTask,role.UpgradeScoreTask,role.PointScoreTask,role.GarrisonCapacityTask})RequireTask(task);
            role.FrontPolicy=Load<CrownAiFrontPolicyData>(entry.FrontPolicyKey);
            if(role.FrontPolicy.Id!=roleId || role.FrontPolicy.Parameters==null)throw new ArgumentException("AI front policy belongs to another role: "+entry.FrontPolicyKey);
            role.FrontPolicy.Blackboard=role.FrontPolicy.Parameters.Build();role.FrontPolicy.Validate();
            foreach(string task in new[]{role.FrontPolicy.PlanningTask,role.FrontPolicy.ValueTask,role.FrontPolicy.TargetTask,role.FrontPolicy.SourceTask,role.FrontPolicy.ProductionSupportTask,
                role.FrontPolicy.RouteCountTask,role.FrontPolicy.TemplateTask,role.FrontPolicy.DepartureTask})RequireTask(task);
            var squads=Load<CrownAiFormationsDocument>(entry.SquadsKey);
            if(squads.RoleId!=roleId || squads.Templates==null || squads.Templates.Length==0)throw new ArgumentException("Invalid AI formation document: "+entry.SquadsKey);
            role.Squads=squads.Templates;var templates=new HashSet<string>();
            foreach(var squad in role.Squads)
            {
                if(squad==null)throw new ArgumentException("Null AI formation: "+entry.SquadsKey);squad.Initialize(roleId);
                foreach(string position in squad.Base.Keys)if(!role.UnitRoster.Positions.ContainsKey(position) || !Array.Exists(role.Roster,u=>Array.IndexOf(u.Positions,position)>=0))throw new ArgumentException("Unfillable formation position: "+squad.Id+"/"+position);
                foreach(string position in squad.Optional.Keys)if(!role.UnitRoster.Positions.ContainsKey(position))throw new ArgumentException("Unknown optional position: "+position);
                if(!templates.Add(squad.Id))throw new ArgumentException("Duplicate AI formation ID: "+squad.Id);
                foreach(string task in new[]{squad.BehaviorTask,squad.CommandTask,squad.DecisionTask})RequireTask(task);
            }
            role.Tactics=Load<CrownAiTacticsDocument>(entry.TacticsKey);role.Tactics.Initialize();
            foreach(string unit in role.AllowedUnits)if(role.Tactics.Unit(unit)==null)throw new ArgumentException("Missing AI unit tactics: "+unit);
            return role;
        }
        public static void RequireTask(string key)
        {if(string.IsNullOrWhiteSpace(key) || string.IsNullOrEmpty(ResourceApi.GetFile(key).Path))throw new ArgumentException("Missing AI Task resource: "+key);}
        public static void Publish(CrownAiRoleData role)
        {
            foreach(var squad in role.Squads)
            {var existing=DataApi.GetData<CrownAiSquadData>(squad.Id);if(existing!=null && existing.RoleId!=role.Id)throw new ArgumentException("AI formation ID shared across roles: "+squad.Id);}
            var old=DataApi.GetData<CrownAiRoleData>(role.Id);
            if(old!=null)foreach(var squad in old.Squads)DataApi.ReleaseData<CrownAiSquadData>(squad.Id);
            foreach(var squad in role.Squads)if(squad.Enabled)DataApi.SetData(squad.Id,squad);
            DataApi.SetData(role.FrontPolicy.Id,role.FrontPolicy);DataApi.SetData(role.Id,role);
        }
    }
}
