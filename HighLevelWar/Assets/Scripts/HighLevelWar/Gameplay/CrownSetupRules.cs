using System;
using System.Collections.Generic;
using System.Linq;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Shared setup operations. The caller owns the draft and publishes its change.</summary>
    public static class CrownSetupRules
    {
        public const int MaximumPlayers=8;
        public const int MaxAiResourceLevel=5;

        public static IEnumerable<CrownAiRoleData> SelectableRoles()
            =>DataApi.GetEnumerator<CrownAiRoleData>().Where(role=>role.Enabled).OrderBy(role=>role.DisplayOrder);

        public static CrownPlayerSetup DefaultPlayer(int slot)
        {
            var role=slot==1?SelectableRoles().FirstOrDefault():null;
            return new CrownPlayerSetup
            {
                Control=slot>1?CrownPlayerControl.Closed:role==null?CrownPlayerControl.Local:CrownPlayerControl.RoleAi,
                RoleId=role?.Id,
                Faction=role?.Faction??(slot%2==0?CrownFaction.Empire:CrownFaction.Republic),
                ColorRgb=CrownPlayerColors.Presets[slot],Team=slot+1
            };
        }

        public static CrownBattleStageStartupData CreateDefault()=>new CrownBattleStageStartupData
        {MapId="forest-ridges",Players=new[]{DefaultPlayer(0),DefaultPlayer(1)}};

        public static CrownAiRoleData Role(string id)=>string.IsNullOrEmpty(id)?null:DataApi.GetData<CrownAiRoleData>(id);

        public static void ApplyAiCheat(CrownBattleState state,int player)
        {
            var army=state.Armies[player];
            if(army.Info.Control!=CrownPlayerControl.RoleAi || army.Ai.AiCheatApplied)return;
            var role=Role(army.Info.RoleId)??throw new ArgumentException("Missing AI startup role: "+army.Info.RoleId);
            if(!string.IsNullOrWhiteSpace(role.CheatTask))
            {
                var context=TaskApi.CreateContext<TaskContextCrownTechnology>();
                try
                {
                    context.State=state;context.Player=player;context.SourceId="ai-cheat:"+role.Id;
                    context.SourceName=role.DisplayName;context.Mode=ECrownTechnologyMode.Complete;
                    context.ApplyBlackBoardInjection(role.CheatBlackboard);
                    if(TaskApi.RunImmediate(role.CheatTask,context)!=ETaskRunState.Succeeded)
                        throw new InvalidOperationException("AI startup cheat task failed: "+role.CheatTask);
                }
                finally{context.CollectToPool();}
            }
            army.Ai.AiCheatApplied=true;
        }

        public static CrownPlayerIdentity CreateIdentity(int slot,CrownArmyState army,CrownPreferenceData profile)
        {
            if(army.Info.Control==CrownPlayerControl.Closed)return null;
            var role=army.Info.Control==CrownPlayerControl.RoleAi?Role(army.Info.RoleId):null;
            if(army.Info.Control==CrownPlayerControl.RoleAi && role==null)
                throw new ArgumentException("Missing AI identity role: "+army.Info.RoleId);
            string portrait=role!=null?role.PortraitKey:profile.PlayerPortraitKey;
            if(string.IsNullOrWhiteSpace(portrait) || ResourceApi.LoadSprite(portrait)==null)
                portrait=null;
            return new CrownPlayerIdentity
            {
                Player=slot,Team=army.Info.Team,ColorRgb=CrownPlayerColors.Resolve(army.Info.ColorRgb,army.Info.Faction),
                Name=role!=null?role.DisplayName:string.IsNullOrWhiteSpace(profile.PlayerName)
                    ?LocApi.GetLocText("CROWN_TURN_PLAYER",slot+1):profile.PlayerName.Trim(),
                PortraitKey=portrait
            };
        }

        public static string RoleProblem(string id,bool validateContent=true)
        {
            var role=Role(id);
            if(role==null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0301");
            if(!role.Enabled)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0302");
            if(!Enum.IsDefined(typeof(CrownFaction),role.Faction))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0303");
            if(!validateContent)return null;
            if(!string.IsNullOrWhiteSpace(role.CheatTask))
            {
                string problem=TaskApi.ValidateImmediateDefinition(role.CheatTask,typeof(TaskContextCrownTechnology));
                if(problem!=null)return "Invalid AI startup cheat: "+problem;
            }
            string personalityProblem=role.BlackboardProblem();if(personalityProblem!=null)return personalityProblem;
            if(string.IsNullOrWhiteSpace(role.DisplayName) || string.IsNullOrWhiteSpace(role.RosterText) ||
                string.IsNullOrWhiteSpace(role.Summary) || string.IsNullOrWhiteSpace(role.Biography))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0304");
            if(role.AllowedUnits==null || role.AllowedUnits.Length==0)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0306");
            foreach(string unitId in role.AllowedUnits)
            {
                var unit=DataApi.GetData<CrownUnitCsvData>(unitId);
                if(unit==null || !unit.SupportsFaction(role.Faction))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0307");
            }
            if(role.MaxBaseTier<1 || role.MaxBaseTier>3)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0309");
            if(string.IsNullOrEmpty(role.GrandStrategyTask) || ResourceApi.LoadTextAsset(role.GrandStrategyTask)==null)return "Missing AI grand strategy tree";
            var researchProblem=CrownAiRecruitment.ResearchProblem(role);if(researchProblem!=null)return researchProblem;
            if(CrownAiRecruitment.InitialInfantry(role)==null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0313");
            if(role.RecruitScoreTasks==null || role.RecruitScoreTasks.Length!=role.AllowedUnits.Length ||
                role.UnitOverrideIds==null || role.UnitOverrideTasks==null || role.UnitOverrideIds.Length!=role.UnitOverrideTasks.Length)
                return "AI unit/task arrays must have matching lengths";
            if(role.DevelopmentTemperature<=0 || role.PointTemperature<=0 || role.RecruitTemperature<=0 || role.HeadquartersWeight<=0 || role.DefenseVictoryRatio<=1)
                return "Invalid five-layer AI sampling or reserve policy";
            foreach(double value in new[]{role.DevelopmentTemperature,role.PointTemperature,role.RecruitTemperature,role.HeadquartersWeight,role.DefenseVictoryRatio})
                if(double.IsNaN(value) || double.IsInfinity(value))return "AI policy requires finite values";
            foreach(string key in role.RecruitScoreTasks)if(string.IsNullOrEmpty(key) || ResourceApi.LoadTextAsset(key)==null)return "Missing recruitment score tree: "+key;
            foreach(string key in new[]{role.UpgradeScoreTask,role.PointScoreTask,role.GarrisonCapacityTask})if(string.IsNullOrEmpty(key) || ResourceApi.LoadTextAsset(key)==null)return "Missing AI score tree: "+key;
            return CrownAiUnitBehavior.ContentProblem(role);
        }

        public static string SetRole(CrownBattleStageStartupData input,int slot,string roleId,bool validateContent=true)
        {
            string problem=RoleProblem(roleId,validateContent);if(problem!=null)throw new ArgumentException(problem);
            var row=Row(input,slot);var role=Role(roleId);
            if(row.Control==CrownPlayerControl.Local){row.LastLocalFaction=row.Faction;row.HasLocalFaction=true;}
            string notice=SetControl(input,slot,CrownPlayerControl.RoleAi);
            row.RoleId=role.Id;row.Faction=role.Faction;return notice;
        }

        public static bool SetFaction(CrownBattleStageStartupData input,int slot,CrownFaction faction)
        {
            var row=Row(input,slot);
            if(row.Control!=CrownPlayerControl.Local || !Enum.IsDefined(typeof(CrownFaction),faction))return false;
            row.Faction=row.LastLocalFaction=faction;row.HasLocalFaction=true;return true;
        }

        // Legacy fields are accepted at the input boundary; explicit rows never derive faction from another row.
        public static void NormalizeInput(CrownBattleStageStartupData input)
        {
            if(input.Players!=null)return;
            input.Players=new[]{DefaultPlayer(0),DefaultPlayer(1)};
            for(int p=0;p<2;p++)
            {
                var row=input.Players[p];
                row.Faction=p==0?input.LeftFaction:input.LeftFaction==CrownFaction.Empire?CrownFaction.Republic:CrownFaction.Empire;
                row.ColorRgb=CrownPlayerColors.Resolve(p==0?input.LeftColorRgb:input.RightColorRgb,row.Faction);
                row.Control=input.LocalMultiplayer || p==input.HumanPlayer || !input.AiEnabled
                    ?CrownPlayerControl.Local:CrownPlayerControl.RoleAi;
                row.RoleId=null;
            }
        }

        public static int EnabledCount(CrownBattleStageStartupData input)
        {
            int count=0;if(input?.Players!=null)foreach(var row in input.Players)if(row?.Enabled==true)count++;
            return count;
        }

        public static int ColorOwner(CrownBattleStageStartupData input,int rgb,int except=-1)
        {
            if(input?.Players==null)return -1;
            for(int i=0;i<input.Players.Length;i++)
                if(i!=except && input.Players[i]?.Enabled==true && input.Players[i].ColorRgb==rgb)return i;
            return -1;
        }

        public static string SetControl(CrownBattleStageStartupData input,int slot,CrownPlayerControl control)
        {
            if(!Enum.IsDefined(typeof(CrownPlayerControl),control))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0314"));
            var row=Row(input,slot);bool enabling=!row.Enabled && control!=CrownPlayerControl.Closed;
            if(row.Control==CrownPlayerControl.Local){row.LastLocalFaction=row.Faction;row.HasLocalFaction=true;}
            row.Control=control;
            if(control==CrownPlayerControl.Local && row.HasLocalFaction)row.Faction=row.LastLocalFaction;
            if(!enabling || ColorOwner(input,row.ColorRgb,slot)<0)return null;
            foreach(int rgb in CrownPlayerColors.Presets)
            {
                if(ColorOwner(input,rgb,slot)>=0)continue;
                row.ColorRgb=rgb;
                return null;
            }
            throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0316"));
        }

        public static bool SetColor(CrownBattleStageStartupData input,int slot,int rgb)
        {
            var row=Row(input,slot);
            if(!row.Enabled || Array.IndexOf(CrownPlayerColors.Presets,rgb)<0)return false;
            int owner=ColorOwner(input,rgb,slot);
            if(owner>=0)input.Players[owner].ColorRgb=row.ColorRgb;
            row.ColorRgb=rgb;return true;
        }

        public static List<int> RemovedEnabledPlayers(CrownBattleStageStartupData input,CrownMapDefinition map)
        {
            var result=new List<int>();if(input?.Players==null || map==null)return result;
            for(int i=Math.Max(0,map.MaxPlayers);i<input.Players.Length;i++)if(input.Players[i]?.Enabled==true)result.Add(i);
            return result;
        }

        // Call only after confirmation, if RemovedEnabledPlayers returned any slots.
        public static string ChangeMap(CrownBattleStageStartupData input,CrownMapDefinition map)
        {
            if(map==null || map.MaxPlayers<2 || map.MaxPlayers>MaximumPlayers)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0317"));
            NormalizeInput(input);
            var rows=new CrownPlayerSetup[map.MaxPlayers];
            for(int i=0;i<rows.Length;i++)rows[i]=i<input.Players.Length?input.Players[i]:DefaultPlayer(i);
            bool changing=input.MapId!=map.Id || input.Players.Length!=rows.Length;
            input.Players=rows;input.MapId=map.Id;
            if(changing && map.DefaultTeams?.Length==rows.Length)
            {
                input.FirstPlayer=0;
                var roles=SelectableRoles().OrderBy(role=>!string.IsNullOrWhiteSpace(role.CheatTask)).ToArray();
                for(int i=0;i<rows.Length;i++)
                {
                    var row=rows[i];
                    row.Team=map.DefaultTeams[i];
                    if(row.Enabled)continue;
                    var role=i==0 || roles.Length==0?null:roles[(i-1)%roles.Length];
                    SetControl(input,i,role==null?CrownPlayerControl.Local:CrownPlayerControl.RoleAi);
                    if(role!=null){row.RoleId=role.Id;row.Faction=role.Faction;}
                }
            }
            if(input.FirstPlayer>=0 && input.FirstPlayer<rows.Length && rows[input.FirstPlayer]?.Enabled==true)return null;
            for(int i=0;i<rows.Length;i++)if(rows[i]?.Enabled==true)
            {
                input.FirstPlayer=i;return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0318")+(i+1)+"。";
            }
            return null;
        }

        public static List<string> StructureProblems(CrownBattleStageStartupData input,bool validateRoleContent=true)
        {
            var errors=new List<string>();
            if(input==null){errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0319"));return errors;}
            if(string.IsNullOrWhiteSpace(input.MapId))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0320"));
            if(input.Seed==0)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0321"));

            if(input.Players==null || input.Players.Length<2 || input.Players.Length>MaximumPlayers)
            {errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0323"));return errors;}
            int enabled=0;var teams=new HashSet<int>();var colors=new Dictionary<int,int>();
            for(int i=0;i<input.Players.Length;i++)
            {
                var row=input.Players[i];string prefix=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(i+1)+"：";
                if(row==null){errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0324"));continue;}
                if(!Enum.IsDefined(typeof(CrownPlayerControl),row.Control)){errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0314"));continue;}
                if(!row.Enabled)continue;
                enabled++;
                if(row.Control==CrownPlayerControl.RoleAi)
                {
                    string problem=RoleProblem(row.RoleId,validateRoleContent);
                    if(problem!=null)errors.Add(prefix+problem);
                    else if(row.Faction!=Role(row.RoleId).Faction)errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0326"));
                }
                if(!Enum.IsDefined(typeof(CrownFaction),row.Faction))errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0327"));
                if(row.Team<1 || row.Team>MaximumPlayers)errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0328"));else teams.Add(row.Team);
                if(!CrownPlayerColors.Valid(row.ColorRgb) || row.ColorRgb==0)errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0329"));
                else if(colors.TryGetValue(row.ColorRgb,out int owner))errors.Add(prefix+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0330")+(owner+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0331"));
                else colors.Add(row.ColorRgb,i);
            }
            if(enabled<2)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0332"));
            if(teams.Count<2)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0333"));
            if(input.FirstPlayer<0 || input.FirstPlayer>=input.Players.Length || input.Players[input.FirstPlayer]?.Enabled!=true)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0334"));
            return errors;
        }

        public static List<string> Problems(CrownBattleStageStartupData input,CrownMapDefinition map)
        {
            var errors=StructureProblems(input);
            if(map==null){if(!errors.Contains(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0320")))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0335"));return errors;}
            if(map.MaxPlayers<2 || map.MaxPlayers>MaximumPlayers)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0317"));
            if(input?.Players!=null && input.Players.Length!=map.MaxPlayers)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0336"));
            try
            {
                var catalog=DataApi.GetData<CrownMapCatalogData>();
                if(catalog!=null)catalog.ValidateMap(map);else map.Validate();
            }
            catch(ArgumentException e){errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0337")+e.Message);}
            return errors;
        }

        public static CrownBuildingDefinition Spawn(CrownMapDefinition map,int slot)
            =>map?.Buildings?.Find(b=>b!=null && (b.SpawnPoint || b.Headquarters) && b.Owner==slot);

        public static CrownPlayerSetup Row(CrownBattleStageStartupData input,int slot)
        {
            if(input?.Players==null || slot<0 || slot>=input.Players.Length || input.Players[slot]==null)throw new ArgumentOutOfRangeException(nameof(slot));
            return input.Players[slot];
        }

        public static CrownMapDefinition ActiveMap(CrownMapDefinition source,CrownArmyState[] players)
        {
            if(source==null || players==null)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0338"));
            // The battle owns a deep snapshot; no mutable lists or future building menus leak back to the catalog.
            var result=CrownMapEditingRules.Clone(source);
            result.Buildings.RemoveAll(b=>!b.SpawnPoint && !b.Headquarters && b.Owner>=0 && players[b.Owner].Info.Control==CrownPlayerControl.Closed);
            foreach(var placed in result.Buildings)
            {
                if(!placed.SpawnPoint && !placed.Headquarters)continue;
                bool closed=placed.Owner>=0 && players[placed.Owner].Info.Control==CrownPlayerControl.Closed;
                placed.SpawnPoint=false;
                placed.Headquarters=!closed;
                if(closed)
                {
                    placed.Owner=-1;
                    placed.Guards.Clear();
                }
                else
                {
                    var faction=players[placed.Owner].Info.Faction;
                    placed.Tier=1;
                    var headquarters=CrownHeadquartersCsvData.Get(faction,placed.Tier);
                    placed.Name=headquarters.DisplayName;
                    placed.TemplateId=headquarters.TemplateId;
                    placed.SettlementTemplateId=null;
                    placed.SettlementMenu=new CrownSettlementMenuDefinition();
                    var rules=DataApi.GetData<CrownRulesData>();placed.Food=rules.HeadquartersFood;placed.Gold=rules.HeadquartersGold;
                }
            }
            result.Units.RemoveAll(unit=>unit.Owner>=0 && players[unit.Owner].Info.Control==CrownPlayerControl.Closed);
            return result;
        }

        public static CrownPlayerSetup[] PlayersFromState(CrownBattleState state)
        {
            var result=new CrownPlayerSetup[state.Armies.Length];
            for(int i=0;i<result.Length;i++)
            {
                var army=state.Armies[i];result[i]=new CrownPlayerSetup{Control=army.Info.Control,RoleId=army.Info.RoleId,AiResourceLevel=army.Info.AiResourceLevel,LastLocalFaction=army.Info.LastLocalFaction,HasLocalFaction=army.Info.HasLocalFaction,Faction=army.Info.Faction,ColorRgb=army.Info.ColorRgb,Team=army.Info.Team};
                if(state.InitialPlayers!=null)
                {
                    var initial=state.InitialPlayers[i];
                    result[i].Units=initial.Units?.ConvertAll(unit=>unit.CreateSnapshot());
                    result[i].InitialFood=initial.InitialFood;result[i].InitialGold=initial.InitialGold;result[i].BuildingTier=initial.BuildingTier;
                }
            }
            return result;
        }

        public static int NextPlayer(CrownBattleState state,int current)
        {
            for(int step=1;step<=state.Armies.Length;step++)
            {
                int next=(current+step)%state.Armies.Length;
                if(state.Armies[next].Info.Control!=CrownPlayerControl.Closed && !state.Armies[next].Info.Defeated)return next;
            }
            throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0342"));
        }
    }
}
