using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownGlobalSkillVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope(true);
            var checks=new List<string>();
            void Check(bool ok,string name)
            {
                if(!ok)throw new InvalidOperationException(name);
                checks.Add(name);
            }

            var faction=CrownFactionCsvData.Get(CrownFaction.Werewolf);
            var moon=DataApi.GetData<CrownFactionSkillCsvData>("full-moon");
            Check(Array.IndexOf(faction.GlobalSkillIds,moon.Id)>=0 && ResourceApi.LoadSprite(moon.IconKey)!=null,"faction and icon");
            Check(TaskApi.ValidateImmediateDefinition(moon.CastCellTask,typeof(TaskContextCrownFactionCells))==null &&
                TaskApi.ValidateImmediateDefinition(moon.EffectTask,typeof(TaskContextCrownFactionAbility))==null &&
                TaskApi.ValidateImmediateDefinition(moon.EndTask,typeof(TaskContextCrownFactionAbility))==null,"three immediate graphs");
            var view=ResourceApi.LoadGameObject("CrownGlobalSkill").GetComponent<CrownGlobalSkillView>();
            Check(view.Icon.transform.parent.GetComponent<UnityEngine.UI.Mask>()!=null &&
                view.Rim.raycastTarget && view.Hover!=null && view.Select.targetGraphic==view.Rim,"masked interactive prefab");

            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                var map=new CrownMapDefinition{Id="global-skills",Width=12,Height=12};
                var army=new CrownArmyState{Info={Control=CrownPlayerControl.Local,Faction=CrownFaction.Werewolf,Team=1,OwnTurn=1}};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=1,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Faction=CrownFaction.Empire,Team=0,OwnTurn=1}},army}};
                var state=battle.State;
                var wolf=CrownEconomyRules.AddUnit(state,"Werewolf_Farmer",1,new CrownCell(2,2),false);
                var enemy=CrownEconomyRules.AddUnit(state,"Empire_Spearman",0,new CrownCell(5,5),false);
                var pigeon=CrownEconomyRules.AddUnit(state,"Werewolf_Pigeon",1,new CrownCell(7,2),false);
                var engine=CrownEconomyRules.AddUnit(state,"Werewolf_Trebuchet",1,new CrownCell(7,8),false);
                var hunter=CrownEconomyRules.AddUnit(state,"Werewolf_Blake",1,new CrownCell(2,7),false);
                var human=CrownBoardRules.UnitData(wolf).VisualId;
                var cells=new List<CrownCell>();
                string Cast(string id,CrownCell cell=default,int target=-1)=>CrownActionRules.Execute(state,
                    new CrownAction{Kind=CrownActionKind.FactionAbility,Unit=-1,Player=1,Revision=state.Revision,SkillId=id,Destination=cell,Target=target});
                Check(CrownFactionAbilityRules.QueryCells(state,1,moon,cells)==ECrownSkillTarget.Instant &&
                    army.Progression.GlobalSkills.Count==0 && state.RandomState==12345,"read-only instant query");
                Check(Cast("missing")!=null && state.Revision==0,"unowned rejected");
                Check(Cast(moon.Id)==null && army.Progression.AbilityModelState=="Wolf" &&
                    CrownBoardRules.UnitData(wolf).VisualId!=human && !wolf.Acted,"second seat transforms without unit action");
                Check(CrownFactionAbilityRules.Status(army,moon.Id).LockUnitOrdersDuringTransition,"moon requests a transition-only order lock");
                Check(CrownFactionAbilityRules.Status(army,moon.Id).TerrainState=="FullMoon" &&
                    string.IsNullOrEmpty(CrownFactionAbilityRules.Status(state.Armies[0],moon.Id).TerrainState),"terrain variant belongs to caster");
                Check(Cast(moon.Id)!=null && state.Revision==1 && CrownFactionAbilityRules.Status(army,moon.Id).SuppressesIncome,"active recast blocked");

                // Use the end graph on another slot to check both targeted fatigue and isolation of the first slot.
                var other=new CrownFactionSkillCsvData{Id="test-target",CastCellTask=moon.CastCellTask,
                    EffectTask=moon.EndTask,EffectBlackboard=moon.EndBlackboard,Cooldown=1};
                DataApi.SetData(other.Id,other);
                faction.GlobalSkillIds=new[]{moon.Id,other.Id};
                ECrownSkillTarget Query(ECrownSkillTarget mode,CrownCell? aim=null)
                {
                    if(!TaskBlackboardInjection.TryParse("TargetType,int,"+(int)mode,out other.CastCellBlackboard,out var error))
                        throw new InvalidOperationException(error);
                    return CrownFactionAbilityRules.QueryCells(state,1,other,cells,aim);
                }
                Check(Query(ECrownSkillTarget.Cell,new CrownCell(-1,0))==ECrownSkillTarget.Cell && cells.Count==0 &&
                    Query(ECrownSkillTarget.Cell,new CrownCell(3,3))==ECrownSkillTarget.Cell && cells.Count==1,"ground bounds");
                Check(Query(ECrownSkillTarget.Friendly)==ECrownSkillTarget.Friendly && cells.Contains(wolf.Cell) && !cells.Contains(enemy.Cell),"friendly filter");
                Check(Query(ECrownSkillTarget.Enemy)==ECrownSkillTarget.Enemy && cells.Contains(enemy.Cell) && !cells.Contains(wolf.Cell),"enemy filter");
                Check(Cast(other.Id,wolf.Cell,wolf.Id)!=null && Cast(other.Id,enemy.Cell,wolf.Id)!=null &&
                    army.Progression.GlobalSkills.Count==1 && state.Revision==1,"team and stale target rejected");
                Check(Cast(other.Id,enemy.Cell,enemy.Id)==null && CrownBuffRules.IsFatigued(enemy) &&
                    !CrownBuffRules.IsFatigued(wolf) && army.Progression.AbilityModelState=="Wolf" &&
                    CrownFactionAbilityRules.Status(army,moon.Id).SuppressesIncome,"targeted effect and independent sources");
                void Turn(int ownTurn)
                {
                    army.Info.OwnTurn=ownTurn;
                    CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnStarted,player:1);
                }
                Turn(2);
                Check(CrownFactionAbilityRules.Problem(army,other.Id)==null && CrownFactionAbilityRules.Problem(army,moon.Id)!=null,"independent cooldown");
                var release=DataApi.GetData<CrownSkillCsvData>("blake-release");
                var prey=CrownEconomyRules.AddUnit(state,"Empire_PeasantLevy",0,new CrownCell(4,7),false);
                prey.Hp=1;
                hunter.HeroUpgrades.Add("BLAKE-POUNCE");
                CrownCombatRules.Resolve(state,hunter,prey,prey.Cell,false,"Blake_GreatBow");
                Check(state.Events.Exists(e=>e.Actor==hunter.Id && e.ActorModuleId=="Hunter" && e.AttackId=="Blake_GreatBow") &&
                    !state.Events.Exists(e=>e.Actor==hunter.Id && e.ActorModuleId=="Companion"),"lethal opening skips the bite");
                var definition=DataApi.GetData<CrownSummonCsvData>(release.SummonId);
                var releaseError=CrownSkillRules.Execute(state,new CrownAction{SkillId=release.Id,Unit=hunter.Id,Target=-1,Destination=new CrownCell(3,7)});
                Check(releaseError==null,"release companion during transformation: "+releaseError);
                var companion=state.Units.Find(u=>u.Summon?.SummonerId==hunter.Id);
                Check(companion!=null && companion.HeroLevel==hunter.HeroLevel &&
                    companion.Acted && companion.Moved &&
                    CrownUnitModelRules.ForVisual(CrownBoardRules.UnitData(hunter).VisualId).Modules.Length==0 &&
                    CrownUnitModelRules.ForVisual(CrownBoardRules.UnitData(companion).VisualId).Modules.Length==0 &&
                    hunter.AttributeSources.Exists(x=>x.Id==definition.SeparationSource) &&
                    Array.TrueForAll(definition.SeparatedAttacks,id=>Array.IndexOf(CrownBoardRules.UnitData(hunter).AttackIds,id)>=0),
                    "companion inherits level and replaces owner weapons");
                var wolfModel=CrownBoardRules.UnitData(wolf).VisualId;
                var batModel=CrownBoardRules.UnitData(pigeon).VisualId;
                Turn(1+moon.Duration);
                Check(!state.Units.Contains(companion) && !hunter.AttributeSources.Exists(x=>x.Id==definition.SeparationSource) &&
                    CrownUnitModelRules.ForVisual(CrownBoardRules.UnitData(hunter).VisualId).Modules.Length==2,
                    "companion recalled and original loadout restored");
                foreach(var (unit,source) in new[]{(wolf,wolfModel),(pigeon,batModel)})
                {
                    var target=CrownBoardRules.UnitData(unit).VisualId;
                    Check(source!=target && CrownAnimationRules.IdleGroup(unit,source)=="Fatigue" &&
                        CrownAnimationRules.IdleGroup(unit)=="Fatigue","tired before and after return: "+source);
                    Check(CrownAnimationRules.Select("Fatigue",source).VisualId==source &&
                        CrownAnimationRules.Select("Fatigue",target).VisualId==target,"both fatigue banks: "+source);
                }
                Check(CrownBuffRules.IsFatigued(engine) && CrownAnimationRules.IdleGroup(engine)=="Idle",
                    "expiry bypasses construct immunity without inventing a fatigue clip");
                Check(string.IsNullOrEmpty(CrownFactionAbilityRules.Status(army,moon.Id).TerrainState),"terrain variant expires");
                Check(CrownBoardRules.UnitData(wolf).VisualId==human && CrownBuffRules.IsFatigued(wolf) &&
                    !CrownFactionAbilityRules.Status(army,moon.Id).SuppressesIncome && Cast(moon.Id)!=null,"expiry fatigue and cooldown");
                Turn(1+moon.Cooldown);
                Check(!CrownBuffRules.IsFatigued(wolf) && !CrownBuffRules.IsFatigued(pigeon) && !CrownBuffRules.IsFatigued(engine) && Cast(moon.Id)==null,"ready again");
                return string.Join(", ",checks);
            }
            finally{battle.CollectToPool();}
        }
    }
}
