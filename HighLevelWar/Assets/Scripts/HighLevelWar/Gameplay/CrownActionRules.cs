using System;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownActionRules
    {
        private static readonly Unity.Profiling.ProfilerMarker executeMarker=new("HighLevelWar.Action.Execute");
        public static string Execute(CrownBattleState s,CrownAction action)
            =>Execute(s,action,false,null,null);
        internal static string Execute(CrownBattleState s,CrownAction action,bool fromPointCandidates,CrownAttackProfile? weapon,CrownSkillRules.CastTarget? cast)
        {
            using var profile=executeMarker.Auto();
            using var resources=CrownResourceRules.Batch(s);
            int revision=s.Revision;
            CrownRuleDiagnostics.Action(s,action,revision,"before",null);
            string result="exception";
            s.PendingAttackDeaths.Clear();
            try
            {
                string error=ExecuteCore(s,action,fromPointCandidates,weapon,cast);result=error??"accepted";
                if(error==null)CrownResourceRules.Changed(s);
                return error;
            }
            finally{s.PendingAttackDeaths.Clear();CrownRuleDiagnostics.Action(s,action,revision,"after",result);}
        }

        private static string ExecuteCore(CrownBattleState s,CrownAction action,bool fromPointCandidates,CrownAttackProfile? weapon,CrownSkillRules.CastTarget? cast)
        {
            if(action.Revision!=s.Revision || action.Player!=s.CurrentPlayer) return s.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0003");
            if(s.Phase!=CrownPhase.Ready || s.Winner!=-2)return s.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0005");
            // Start a fresh feedback cycle; the action may supply income or encounter information.
            s.LastMessage=null;
            s.HeroFeedbackMessage=null;
            s.Events.Clear();CrownBattleLog.Begin(s,action);string error;
            var actor=s.Units.Find(x=>x.Id==action.Unit && x.Owner==action.Player && x.Hp>0);
            bool trackUnit=actor!=null && actor.Strategy!=null && actor.Strategy.Kind!=ECrownStrategicTask.None &&
                (action.Kind<=CrownActionKind.Heal || action.Kind==CrownActionKind.AttackSettlementDefense);
            var originalCell=trackUnit?actor.Cell:default;
            int originalDistance=trackUnit?CrownAiUnitBehavior.Distance(s,actor):0;
            var b=CrownBoardRules.Building(s,action.Building);
            switch(action.Kind)
            {
                case CrownActionKind.Recruit:error=CrownEconomyRules.Recruit(s,b,action.RecruitId,action.HasRecruitPlacement?action.Destination:null);break;
                case CrownActionKind.ReviveHero:error=CrownHeroRules.Revive(s,b,action.Unit,action.HasRecruitPlacement?action.Destination:null);break;
                case CrownActionKind.BeginRitual:error=CrownMythicRitualRules.Start(s,b,action.RecruitId);break;
                case CrownActionKind.Research:error=CrownTechnologyRules.Start(s,b,action.TechnologyId);break;
                case CrownActionKind.Construction:error=CrownSettlementConstructionRules.Start(s,b,action.ConstructionStageId);break;
                case CrownActionKind.Upgrade:error=CrownEconomyRules.Upgrade(s,b);break;
                case CrownActionKind.Deploy:error=CrownEconomyRules.Deploy(s,b,action.Destination);break;
                case CrownActionKind.CancelOrder:
                    if(!string.IsNullOrEmpty(action.TechnologyId)){error=CrownTechnologyRules.Cancel(s,action.TechnologyId);break;}
                    error=b==null || b.Owner!=s.CurrentPlayer || b.Order==CrownOrderKind.None?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0006"):null;
                    if(error==null)
                    {
                        if(b.Order==CrownOrderKind.Construction)error=CrownSettlementConstructionRules.Cancel(s,b);
                        else if(b.Order==CrownOrderKind.Ritual)error=CrownMythicRitualRules.Cancel(s,b);
                        else CrownEconomyRules.ClearOrder(s,b);
                    }
                    break;
                case CrownActionKind.Command:error=Command(s);break;
                case CrownActionKind.Skill:error=CrownSkillRules.Execute(s,action,cast);break;
                case CrownActionKind.BuyHeroUpgrade:error=CrownHeroRules.BuyUpgrade(s,actor,action.HeroUpgradeId);break;
                case CrownActionKind.EndTurn:EndTurn(s);error=null;break;
                case CrownActionKind.Surrender:Surrender(s);error=null;break;
                default:error=UnitAction(s,action,actor,fromPointCandidates,weapon);break;
            }
            if(error!=null){CrownBattleLog.Abort(s);s.LastMessage=error;return error;}
            CrownChannelRules.Validate(s);
            CrownMythicRitualRules.InterruptOccupied(s);
            RefreshVillagePresence(s);
            CrownEconomyRules.DeployCompleted(s);
            s.Revision++;CheckVictory(s);
            if(s.Winner==-2 && s.Armies[s.CurrentPlayer].Info.Defeated)AdvanceTurn(s);
            CrownAiSquads.Prune(s);
            CrownBoardRules.UpdateVisibility(s);
            if(trackUnit)CrownAiUnitBehavior.RecordOutcome(s,action,originalCell,originalDistance);
            CrownBattleLog.PresentConstructionCompletions(s);
            if(s.Events.Count>0)CrownPresentation.RecordKnowledge(s,default);
            if(s.Events.Count>0)
            {
                // Local turn-start effects belong to the incoming player's existing knowledge view.
                s.PresentationPlayer=CrownObserver.IsSpectating(s) || action.Kind==CrownActionKind.EndTurn && CrownObserver.IsLocal(s,s.CurrentPlayer)?s.CurrentPlayer:action.Player;
                s.PhaseAfterPresentation=s.Phase;
                s.Phase=CrownPhase.Presenting;
            }
            else if(s.Winner!=-2)s.Phase=CrownPhase.Finished;
            CrownBattleLog.Commit(s,action);
            return null;
        }
        private static string UnitAction(CrownBattleState s,CrownAction a,CrownUnitState u,bool fromPointCandidates,CrownAttackProfile? weapon)
        {
            var target=s.Units.Find(x=>x.Id==a.Target);
            var fortification=a.Kind==CrownActionKind.AttackSettlementDefense
                ?CrownBoardRules.Map(s).Buildings.Find(site=>site.Id==a.Building):null;
            var center=a.Kind==CrownActionKind.Scatter?new CrownCell(a.Target%CrownBoardRules.Map(s).Width,a.Target/CrownBoardRules.Map(s).Width):default;
            if(!fromPointCandidates)
            {
                if(u==null || u.Acted)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0007");
                if(CrownChannelRules.BlocksActions(u) || CrownSummonRules.ActionBlocked(u))return BbxCommon.LocApi.GetLocText("CROWN_CHANNEL_BUSY");
                string error=CrownBoardRules.ValidatePath(s,u,a.Path,a.Destination);if(error!=null)return error;
                string problem=a.Kind switch
                {
                    CrownActionKind.Attack=>CrownCombatRules.AttackProblem(s,u,a.Destination,target,a.AttackId,out weapon,explain:true),
                    CrownActionKind.AttackSettlementDefense=>CrownSettlementDefenseRules.AttackProblem(s,u,a.Destination,fortification,a.AttackId,out weapon),
                    CrownActionKind.Scatter=>CrownCombatRules.ScatterProblem(s,u,a.Destination,center,a.AttackId,out weapon),
                    CrownActionKind.Heal=>CrownHealingRules.HealingProblem(s,u,a.Destination,target,a.AttackId,out weapon),
                    CrownActionKind.Wait=>null,
                    CrownActionKind.Capture=>"CROWN_TEXT_0008",
                    _=>"CROWN_TEXT_0009"
                };
                if(problem!=null)return BbxCommon.LocApi.GetLocText(problem);
            }
            if(u.Channel?.Kind==ECrownChannelKind.LifeDrain)CrownChannelRules.Cancel(s,u,"action");
            bool moving=a.Path.Count>0;
            if(!Move(s,u,a))return null;
            if(moving)CrownMythicRitualRules.InterruptOccupied(s);
            // Movement can dispatch effects and alter the weapon or its target before impact.
            if(moving)weapon=null;
            switch(a.Kind)
            {
                case CrownActionKind.Attack:CrownCombatRules.ResolveAttack(s,u,target,default,false,a.AttackId,weapon);return null;
                case CrownActionKind.AttackSettlementDefense:
                    if((!weapon.HasValue && CrownSettlementDefenseRules.AttackProblem(s,u,u.Cell,fortification,a.AttackId,out weapon)!=null) || u.Hp<=0)return null;
                    CrownSettlementDefenseRules.Resolve(s,u,fortification,weapon.Value);return null;
                case CrownActionKind.Scatter:
                    CrownCombatRules.ResolveAttack(s,u,null,center,true,a.AttackId,weapon);return null;
                case CrownActionKind.Heal:
                    return CrownHealingRules.Resolve(s,u,target,a.AttackId,false,false,out _,weapon:weapon);
            }
            u.Acted=a.Kind!=CrownActionKind.Wait || !moving;return null;
        }
        public static string HealError(CrownBattleState s,CrownUnitState healer,CrownCell origin,CrownUnitState target,string attackId=null)
            =>CrownHealingRules.Error(s,healer,origin,target,attackId);
        private static bool CaptureBlocked(CrownBattleState s,CrownBuildingDefinition village,int player,bool knownOnly)
        {
            foreach(var other in s.Units)
                if(other.Hp>0 && CrownTeamRules.IsEnemy(s,other.Owner,player) && CrownBoardRules.Footprint(other).Intersects(village) &&
                    (!knownOnly || CrownBoardRules.UnitVisible(s,player,other)))return true;
            return false;
        }
        public static CrownUnitState AlliedCapturer(CrownBattleState s,CrownBuildingDefinition village,int player,bool knownOnly=false)
        {
            if(village==null || CaptureBlocked(s,village,player,knownOnly))return null;
            int owner=knownOnly?s.Intel[player].BuildingOwners[CrownBoardRules.Map(s).Buildings.IndexOf(village)]:CrownBoardRules.Building(s,village.Id).Owner;
            var first=FirstResident(s,village,player,knownOnly);
            return first!=null && first.Owner!=player && !CrownTeamRules.SameTeam(s,owner,player)?first:null;
        }
        public static string CaptureError(CrownBattleState s,CrownUnitState unit,CrownCell cell,bool knownOnly=false)
        {
            if(CrownSummonRules.ActionBlocked(unit))return BbxCommon.LocApi.GetLocText("CROWN_CHANNEL_BUSY");
            var village=CrownBoardRules.BuildingUnder(s,unit,cell);
            if(unit==null || village==null)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0010");
            int index=CrownBoardRules.Map(s).Buildings.IndexOf(village);
            if(CrownSettlementDefenseRules.Blocks(s,unit.Owner,index,knownOnly))return LocApi.GetLocText(CrownSettlementDefenseRules.NoEntryKey);
            int owner=knownOnly?s.Intel[unit.Owner].BuildingOwners[index]:CrownBoardRules.Building(s,village.Id).Owner;
            if(CrownTeamRules.SameTeam(s,owner,unit.Owner))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0011");
            if(!village.Headquarters && owner>=0)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0012");
            if(CaptureBlocked(s,village,unit.Owner,knownOnly))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0013");
            var capturer=AlliedCapturer(s,village,unit.Owner,knownOnly);
            return capturer==null?null:BbxCommon.LocApi.GetLocText("CROWN_TEXT_0014")+(capturer.Owner+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0015");
        }
        private static bool Move(CrownBattleState s,CrownUnitState u,CrownAction action)
        {
            var original=u.Cell;var lastEmpty=u.Cell;
            bool canTraverse=CrownBoardRules.CanTraverseEnemyUnits(CrownBoardRules.UnitData(u));
            for(int i=0;i<action.Path.Count;i++)
            {
                var cell=action.Path[i];
                string entryProblem=CrownBoardRules.SettlementEntryProblem(s,u.Owner,CrownBoardRules.Footprint(u,cell));
                if(entryProblem!=null)
                {
                    u.Cell=lastEmpty;CrownUnitChanges.Notify(s,CrownUnitChangeKind.Position,u);u.Acted=true;CrownFormationRules.Refresh(s);
                    if(!u.Cell.Equals(original))CrownBuffRules.Dispatch(s,CrownCombatEventKind.MoveCompleted,u);
                    s.LastMessage=LocApi.GetLocText(entryProblem);CrownBoardRules.UpdateVisibility(s);return false;
                }
                u.Moved=true;u.MovementSpent+=CrownBoardRules.FootprintCost(s,CrownBoardRules.UnitData(u),cell);
                // The landing check includes hidden units and every cell of the mover's footprint.
                var other=canTraverse && i<action.Path.Count-1?null:CrownBoardRules.Occupant(s,u,cell,!canTraverse);
                if(other!=null)
                {
                    if(!s.Intel[u.Owner].RevealedUnits.Contains(other.Id))s.Intel[u.Owner].RevealedUnits.Add(other.Id);
                    u.Cell=lastEmpty;CrownUnitChanges.Notify(s,CrownUnitChangeKind.Position,u);u.Acted=true;CrownFormationRules.Refresh(s);
                    if(!u.Cell.Equals(original)){u.CaptureProgress=0;u.CaptureBuilding=null;CrownBuffRules.Dispatch(s,CrownCombatEventKind.MoveCompleted,u);}
                    CrownBattleLog.Add(s,new CrownBattleEvent{Kind="遭遇阻挡",Actor=u.Id,Target=other.Id,Cell=other.Cell});
                    s.LastMessage=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0017");CrownBoardRules.UpdateVisibility(s);return false;
                }
                CrownBoardRules.FaceHorizontally(u,cell.X-u.Cell.X);u.Cell=cell;CrownUnitChanges.Notify(s,CrownUnitChangeKind.Position,u);CrownFormationRules.Refresh(s);
                CrownFrontOperations.RecordMovementCell(s,u,cell);
                if(CrownBoardRules.Occupant(s,u,cell)==null)lastEmpty=cell;
                if(!original.Equals(cell)){u.CaptureProgress=0;u.CaptureBuilding=null;}
                if(!action.SkipMovementPresentation)CrownBattleLog.Add(s,new CrownBattleEvent{Kind="移动",Actor=u.Id,Target=u.Id,Cell=cell});
            }
            if(!original.Equals(u.Cell)){u.CaptureProgress=0;u.CaptureBuilding=null;CrownBuffRules.Dispatch(s,CrownCombatEventKind.MoveCompleted,u);}
            return true;
        }
        private static void Capture(CrownBattleState s,CrownUnitState u,CrownBuildingDefinition def)
        {
            var b=CrownBoardRules.Building(s,def.Id);
            if(b.CaptureOwner!=u.Owner){b.CaptureOwner=u.Owner;b.CapturePoints=0;}
            b.CapturePoints++;u.CaptureBuilding=b.Id;u.CaptureProgress=b.CapturePoints;
            if(b.CapturePoints>=3)
            {
                int former=b.Owner;
                int removed=b.CompletedConstruction.Count,prosperity=b.Prosperity;
                CrownSettlementConstructionRules.Clear(s,b,ECrownSettlementClearReason.Captured);
                CrownTechnologyRules.RewardPlunder(s,u.Owner,former,def,prosperity,removed);
                CrownSettlementChanges.Set(s,b,u.Owner,0);b.CapturePoints=0;b.CaptureOwner=-1;
                b.CaptureCelebration=!def.Headquarters;CrownEconomyRules.ClearOrder(s,b);
                foreach(var unit in s.Units)if(unit.CaptureBuilding==b.Id){unit.CaptureProgress=0;unit.CaptureBuilding=null;}
                s.Armies[u.Owner].Info.Captured++;
                if(def.Headquarters && former>=0 && CrownTeamRules.IsEnemy(s,former,u.Owner))Retire(s,former);
                CrownBattleLog.Add(s,new CrownBattleEvent{Kind="占领完成",Actor=u.Id,Cell=u.Cell,SubjectId=b.Id,Player=u.Owner});
                CrownBuffRules.Dispatch(s,CrownCombatEventKind.SettlementCaptured,u,settlement:b);
            }
            else CrownBattleLog.Add(s,new CrownBattleEvent{Kind="占领进度",Actor=u.Id,Cell=u.Cell,HpAfter=b.CapturePoints,SubjectId=b.Id,Player=u.Owner});
        }
        private static CrownUnitState FirstResident(CrownBattleState s,CrownBuildingDefinition village,int player,bool knownOnly)
        {
            CrownUnitState first=null;
            foreach(var u in s.Units)
            {
                if(u.Hp<=0 || u.Owner<0 || !CrownTeamRules.SameTeam(s,u.Owner,player) || CrownBoardRules.BuildingUnder(s,u,u.Cell)?.Id!=village.Id || knownOnly && !CrownBoardRules.UnitVisible(s,player,u))continue;
                long order=u.VillageArrival>0?u.VillageArrival:u.Id;
                long prior=first==null?long.MaxValue:first.VillageArrival>0?first.VillageArrival:first.Id;
                if(order<prior || order==prior && u.Id<first.Id)first=u;
            }
            return first;
        }
        public static void RefreshVillagePresence(CrownBattleState s)
        {
            
            foreach(var u in s.Units)
            {
                var village=CrownBoardRules.BuildingUnder(s,u,u.Cell);string id=village?.Id;
                if(u.ArrivalBuilding!=id){u.ArrivalBuilding=id;u.VillageArrival=id==null?0:s.NextVillageArrival++;}
                else if(id!=null && u.VillageArrival==0)u.VillageArrival=s.NextVillageArrival++;
                u.CaptureProgress=0;u.CaptureBuilding=null;
            }
            foreach(var def in CrownBoardRules.Map(s).Buildings)
            {
                var b=CrownBoardRules.Building(s,def.Id);
                var first=b.CaptureOwner<0?null:FirstResident(s,def,b.CaptureOwner,false);
                // Presence refreshes are also called during movement and combat. Only the
                // turn-start settlement may discard the building's accumulated progress.
                if(first==null || first.Owner!=b.CaptureOwner)continue;
                foreach(var unit in s.Units)
                    if(unit.Hp>0 && unit.Owner==b.CaptureOwner && CrownBoardRules.Footprint(unit).Intersects(def))
                    {unit.CaptureProgress=b.CapturePoints;unit.CaptureBuilding=b.Id;}
            }
        }
        private static int SettledProsperity(int prosperity,bool enemy)=>enemy?Math.Max(0,prosperity-1):Math.Min(3,prosperity+1);
        // A read-only next-own-turn projection. Hidden occupiers never enter an observer's forecast.
        public static (int Owner,int Prosperity,bool ClearConstruction) NextHolding(CrownBattleState s,CrownBuildingDefinition def,int player,bool knownOnly)
        {
            var b=CrownBoardRules.Building(s,def.Id);int index=CrownBoardRules.Map(s).Buildings.IndexOf(def);
            int owner=knownOnly?s.Intel[player].BuildingOwners[index]:b.Owner;
            int prosperity=knownOnly?s.Intel[player].Prosperity[index]:b.Prosperity;bool clear=false;
            if(!def.Headquarters && owner==player)
            {
                bool Visible(CrownUnitState u)=>!knownOnly || CrownBoardRules.UnitVisible(s,player,u);
                bool enemy=s.Units.Exists(u=>u.Hp>0 && CrownTeamRules.IsEnemy(s,u.Owner,player) && Visible(u) && CrownBoardRules.Footprint(u).Intersects(def));
                int previous=prosperity;prosperity=SettledProsperity(prosperity,enemy);
                clear=enemy && previous>0 && prosperity==0;
                bool friendly=s.Units.Exists(u=>u.Hp>0 && CrownTeamRules.SameTeam(s,u.Owner,player) && Visible(u) && CrownBoardRules.Footprint(u).Intersects(def));
                if(enemy && prosperity==0 && !friendly){owner=-1;clear=true;}
            }
            if(owner!=player)
            {
                var candidate=CaptureCandidate(s,def,player,knownOnly);
                if(candidate?.Owner==player && (b.CaptureOwner==player?b.CapturePoints:0)+1>=3)
                {owner=player;prosperity=0;clear=true;}
            }
            return (owner,Math.Max(0,prosperity),clear);
        }
        public static void SettleVillageProsperity(CrownBattleState s,int player)
        {
            using var resources=CrownResourceRules.Batch(s);
            foreach(var def in CrownBoardRules.Map(s).Buildings)
            {
                if(def.Headquarters)continue;var b=CrownBoardRules.Building(s,def.Id);if(b.Owner!=player)continue;
                CrownUnitState occupier=null;
                bool enemy=false;
                foreach(var unit in s.Units)
                {
                    if(unit.Hp<=0 || !CrownTeamRules.IsEnemy(s,unit.Owner,player) || !CrownBoardRules.Footprint(unit).Intersects(def))continue;
                    enemy=true;
                    if(unit.Owner<0)continue;
                    long arrival=unit.VillageArrival>0?unit.VillageArrival:unit.Id;
                    long first=occupier==null?long.MaxValue:occupier.VillageArrival>0?occupier.VillageArrival:occupier.Id;
                    if(occupier==null || arrival<first || arrival==first && unit.Id<occupier.Id)occupier=unit;
                }
                int previousProsperity=b.Prosperity,removed=0;
                CrownSettlementChanges.Set(s,b,b.Owner,SettledProsperity(b.Prosperity,enemy));
                if(enemy && previousProsperity>0 && b.Prosperity==0)
                {
                    removed=b.CompletedConstruction.Count;
                    CrownSettlementConstructionRules.Clear(s,b,ECrownSettlementClearReason.ProsperityLost);
                }
                bool friendly=s.Units.Exists(u=>u.Hp>0 && CrownTeamRules.SameTeam(s,u.Owner,player) && CrownBoardRules.Footprint(u).Intersects(def));
                if(enemy && b.Prosperity==0 && !friendly)
                {
                    removed+=b.CompletedConstruction.Count;
                    CrownSettlementConstructionRules.Clear(s,b,ECrownSettlementClearReason.Neutralized);
                    CrownSettlementChanges.Set(s,b,-1,b.Prosperity);b.CapturePoints=0;b.CaptureOwner=-1;b.CaptureCelebration=false;CrownEconomyRules.ClearOrder(s,b);
                    CrownBattleLog.Add(s,new CrownBattleEvent{Kind="村庄中立",Cell=def.Anchor,SubjectId=b.Id});
                }
                if(occupier!=null)CrownTechnologyRules.RewardPlunder(s,occupier.Owner,player,def,previousProsperity-b.Prosperity,removed);
            }
            CrownResourceRules.Changed(s);
        }

        private static string Command(CrownBattleState s)
        {
            return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0022");
        }
        public static void Retire(CrownBattleState s,int player)
        {
            using var resources=CrownResourceRules.Batch(s);
            if(!CrownTeamRules.IsAlive(s,player))return;
            s.Armies[player].Info.Defeated=true;
            s.Armies[player].Progression.Research=default;
            CrownDelayedAreaRules.Clear(s,player);
            s.Armies[player].Ai.Squads?.Clear();
            for(int i=s.Units.Count-1;i>=0;i--)
                if(s.Units[i].Owner==player)
                {
                    var unit=s.Units[i];
                    CrownBattleLog.Add(s,new CrownBattleEvent{Kind="撤离",Target=unit.Id,Cell=unit.Cell});
                    CrownUnitChanges.Notify(s,CrownUnitChangeKind.Removed,unit);s.Units.RemoveAt(i);
                    CrownHeroRules.SettleRemovedUnit(s,unit);
                }
            foreach(var building in s.Buildings)
                if(building.Owner==player)
                {
                    CrownSettlementConstructionRules.Clear(s,building,ECrownSettlementClearReason.Neutralized);
                    CrownSettlementChanges.Set(s,building,-1,0);building.CapturePoints=0;building.CaptureOwner=-1;building.CaptureCelebration=false;CrownEconomyRules.ClearOrder(s,building);
                }
            foreach(var building in s.Buildings)if(building.CaptureOwner==player){building.CaptureOwner=-1;building.CapturePoints=0;}
            s.Intel[player].RevealedUnits.Clear();CrownResourceRules.Changed(s);
        }
        private static void Surrender(CrownBattleState s)
        {
            int player=s.CurrentPlayer;Retire(s,player);CheckVictory(s);
            if(s.Winner!=-2)s.VictoryReason=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0024")+(player+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0025");
            else AdvanceTurn(s);
        }
        public static void SettleVillageCapture(CrownBattleState s)
        {
            using var resources=CrownResourceRules.Batch(s);
            RefreshVillagePresence(s);
            foreach(var village in CrownBoardRules.Map(s).Buildings)
            {
                var building=CrownBoardRules.Building(s,village.Id);
                if(building.CaptureOwner>=0 && FirstResident(s,village,building.CaptureOwner,false)==null)
                {building.CaptureOwner=-1;building.CapturePoints=0;}
                var chosen=CaptureCandidate(s,village,s.CurrentPlayer);
                if(chosen!=null)Capture(s,chosen,village);
                if(building.Owner==s.CurrentPlayer && building.CaptureCelebration)
                {
                    building.CaptureCelebration=false;
                    CrownBattleLog.Add(s,new CrownBattleEvent{Kind="村庄庆典",Cell=village.Anchor,SubjectId=building.Id,Player=s.CurrentPlayer});
                }
            }
            RefreshVillagePresence(s);
        }
        private static void EndTurn(CrownBattleState s)
        {
            CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnEnded,player:s.CurrentPlayer);
            CrownTerritoryRules.ResolveEndTurnHazards(s);
            CrownLifeDrainRules.OwnTurnEnded(s);
            RefreshVillagePresence(s);
            // The defender has had a complete turn, including its hazards, before the next side starts.
            if(s.PointScenario?.FinishTurn(s)==true)return;
            CheckVictory(s);if(s.Winner!=-2)return;
            AdvanceTurn(s,true);
        }
        private static void AdvanceTurn(CrownBattleState s,bool alreadyEnded=false)
        {
            if(!alreadyEnded)
            {
                CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnEnded,player:s.CurrentPlayer);
                CrownTerritoryRules.ResolveEndTurnHazards(s);
                CrownLifeDrainRules.OwnTurnEnded(s);
                RefreshVillagePresence(s);
                CheckVictory(s);if(s.Winner!=-2)return;
            }
            foreach(var u in s.Units)if(u.Owner==s.CurrentPlayer && u.TemporaryMove!=0){u.TemporaryMove=0;CrownUnitChanges.Detail(u);}
            int next=CrownSetupRules.NextPlayer(s,s.CurrentPlayer);
            int currentOrder=(s.CurrentPlayer-s.FirstPlayer+s.Armies.Length)%s.Armies.Length;
            int nextOrder=(next-s.FirstPlayer+s.Armies.Length)%s.Armies.Length;
            if(nextOrder<=currentOrder)
            {
                CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnEnded,player:-1);

                s.Round++;CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnStarted,player:-1);foreach(var u in s.Units)if(u.Owner<0){CrownTemporaryShieldRules.Expire(s,u);u.Shield=CrownBoardRules.UnitData(u).Shield;CrownUnitChanges.Detail(u);}
            }
            s.CurrentPlayer=next;CrownEconomyRules.BeginTurn(s);
        }
        public static CrownUnitState CaptureCandidate(CrownBattleState s,CrownBuildingDefinition village,int player,bool knownOnly=false)
        {
            var first=FirstResident(s,village,player,knownOnly);
            return first!=null && first.Owner==player && CaptureError(s,first,first.Cell,knownOnly)==null?first:null;
        }
        public static int CaptureGain(CrownUnitState unit)=>1;
        public static string CaptureExpectation(CrownBattleState s,CrownUnitState unit)
        {
            if(unit==null || unit.Owner<0)return "";
            var village=CrownBoardRules.BuildingUnder(s,unit,unit.Cell);if(village==null)return "";
            int observer=CrownObserver.Player(s),index=CrownBoardRules.Map(s).Buildings.IndexOf(village);
            if(s.Intel[observer].BuildingOwners[index]==unit.Owner)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0027");
            if(!CrownBoardRules.CellVisible(s,observer,village.Anchor) || !village.Members.TrueForAll(c=>CrownBoardRules.CellVisible(s,observer,c)))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0028");
            string error=CaptureError(s,unit,unit.Cell,true);
            if(error!=null)return error;
            var chosen=CaptureCandidate(s,village,unit.Owner,true);
            return chosen==null?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0028"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0029")+CrownBoardRules.UnitData(chosen).DisplayName+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0030")+CaptureGain(chosen);
        }
        public static void CheckVictory(CrownBattleState s)
        {
            if(s.Winner!=-2 || s.PointScenario!=null)return;
            // Complete every personal retirement before considering any team winner.
            for(int p=0;p<s.Armies.Length;p++)
                if(CrownTeamRules.IsAlive(s,p) && !s.Units.Exists(u=>u.Owner==p && u.Hp>0 && u.Summon==null))Retire(s,p);
            int survivor=-1,team=-1;bool multiple=false;
            for(int p=0;p<s.Armies.Length;p++)
            {
                if(!CrownTeamRules.IsAlive(s,p))continue;
                if(survivor<0){survivor=p;team=s.Armies[p].Info.Team;}
                else if(team!=s.Armies[p].Info.Team)multiple=true;
            }
            if(multiple)return;
            CrownTechnologyEffects.EndBattle(s);
            s.Winner=survivor;s.VictoryReason=survivor>=0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0031")+team+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0032"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0033");
        }
    }
}
