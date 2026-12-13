using System;
using System.Collections.Generic;
using System.Linq;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownMorganVerification
    {
        public static string Run()
        {
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            CrownHeroRules.ValidateCatalog();
            CrownUnitModelRules.ValidateCatalog();
            int checks=0;
            void Check(bool ok,string message)
            {
                if(!ok)throw new InvalidOperationException("Morgan: "+message);
                checks++;
            }
            var map=new CrownMapDefinition{Id="morgan-verification",Width=20,Height=20};
            foreach(var cell in new[]{new CrownCell(5,3),new CrownCell(6,4),new CrownCell(4,4),new CrownCell(5,5),new CrownCell(8,4)})
                map.Terrain.Add(new CrownTerrainPlacement{Cell=cell,Terrain=CrownTerrain.Forest});
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                var state=battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,
                    Phase=CrownPhase.Ready,RandomState=4242,Armies=new[]{
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                var caster=CrownEconomyRules.AddUnit(state,"Empire_Morgan",0,new CrownCell(2,2),false);
                var target=CrownEconomyRules.AddUnit(state,"Empire_Morgan",1,new CrownCell(5,2),false);
                var stats=CrownBoardRules.UnitData(caster);
                var attack=new CrownAttackProfile(stats,"Empire_Morgan_Primary");
                Check(stats.Hp==50 && stats.Armor==0 && attack.Minimum==7 && attack.Maximum==13 &&
                    attack.MaxRange==2 && attack.DamageType==CrownDamageType.Magical,"base damage and attributes");
                Check(CrownBoardRules.Footprint(caster).Width==2 && CrownBoardRules.Footprint(caster).Height==1 &&
                    CrownBattleSystem.IgnoresTerrain(stats),"2x1 flying footprint");
                Check(caster.Skills.Select(s=>s.Id).OrderBy(id=>id).SequenceEqual(
                    new[]{"hero-tenacity","morgan-life-drain","morgan-proficiency"}),"initial skill identities");
                var ordinary=new[]{"Empire_Morgan_Primary","Empire_Morgan_Bite"};
                var fireball=DataApi.GetData<CrownSkillCsvData>("morgan-fireball");
                Check(stats.AttackIds.SequenceEqual(ordinary) && CrownAttributeRules.ForPlayer(state,0,caster.UnitId).AttackIds.SequenceEqual(ordinary),
                    "unit and recruitment expose only ordinary attacks");
                Check(!CrownAttackRules.Available(state,caster,2,requestedId:fireball.AttackId,allowSkill:true).HasValue,
                    "an unlearned spell cannot supply a payload");
                var upgradeIds=CrownHeroRules.Definition(caster.UnitId).UpgradeIds;
                Check(upgradeIds.Length==12,"twelve upgrade options");
                int columns=CrownHeroUpgradeChoiceView.Columns;
                Check(CrownHeroUpgradeLayout.Size(upgradeIds)==new Vector2Int(columns,2),"default layout wraps after the first full row");
                Check(upgradeIds.Select((_,i)=>CrownHeroUpgradeLayout.Cell(upgradeIds,i)).SequenceEqual(
                    Enumerable.Range(0,12).Select(i=>new Vector2Int(i%columns,i/columns))),
                    "default layout uses registration order");
                var mixedRows=new[]{upgradeIds[0],"GRIZZIK-S1-WARRIOR","GRIZZIK-S2-WARRIOR",upgradeIds[1]};
                Check(mixedRows.Select((_,i)=>CrownHeroUpgradeLayout.Cell(mixedRows,i)).SequenceEqual(
                    new[]{new Vector2Int(0,0),new Vector2Int(1,0),new Vector2Int(0,1),new Vector2Int(2,0)}),
                    "blank and explicit zero share the first row in a configured layout");
                string Cast(string skill,CrownUnitState victim,CrownCell cell)
                    =>CrownSkillRules.Execute(state,new CrownAction{SkillId="morgan-"+skill,Unit=caster.Id,
                        Target=victim?.Id??-1,Destination=cell});
                string Buy(string suffix)=>CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,
                    Unit=caster.Id,Player=caster.Owner,Revision=state.Revision,HeroUpgradeId="MORGAN-"+suffix});
                void NextOwnTurn()
                {
                    CrownLifeDrainRules.OwnTurnEnded(state);
                    CrownEconomyRules.BeginTurn(state);
                }
                int Ready(string skill)=>caster.Skills.Single(s=>s.Id==skill).ReadyOwnTurn;
                int Progress()=>caster.Buffs.Find(b=>b.Kind==CrownBuffKind.LifeDrainProgress).Stacks;
                caster.HeroUpgradePoints=12;
                Check(Buy("ESSENCE")==null && Buy("FRAIL")==null && Buy("MANA")==null && Buy("BARRIER")==null,"four drain and casting upgrades purchased");
                caster.Hp=18;caster.Sp=0;target.Sp=9;
                int hp=target.Hp,move=CrownBoardRules.UnitData(target).Move;
                Check(Cast("life-drain",target,target.Cell)==null && caster.Sp==0 && !caster.Acted && CrownBoardRules.MovementRemaining(caster)>0 &&
                    caster.Channel?.Kind==ECrownChannelKind.LifeDrain && target.Hp==hp &&
                    Ready("morgan-life-drain")==5 && caster.TemporaryShield==5,"free cast starts channel, cooldown and shield");
                Check(CrownBoardRules.UnitData(target).Move==Math.Max(1,move-2) &&
                    target.AttributeSources.Any(s=>s.RollRules.Any(r=>r.Disadvantage==1)),"weakness while linked");
                CrownAttributeRules.SetTemporary(target,new CrownAttributeSource{Id="test-slow",
                    Changes={new CrownAttributeChange{Attribute=ECrownAttribute.Move,Flat=1-move,Multiplier=1}}});
                Check(CrownBoardRules.UnitData(target).Move==1,"weakness honors movement floor after another slow");
                CrownAttributeRules.RemoveTemporary(target,"test-slow");
                CrownPresentation.Capture(battle);
                try
                {
                    int first=state.Events.Count;
                    CrownLifeDrainRules.OwnTurnEnded(state);
                    Check(caster.Acted,"end of own turn consumes the action");
                    CrownActionScheduling.Seal(battle);
                    int index=battle.PresentationEvents.FindIndex(first,e=>e.Kind=="区域伤害" && e.Target==target.Id);
                    Check(index>=first,"drain records a health loss");
                    var hit=battle.PresentationEvents[index];
                    Check(hit.SuppressHitReaction && battle.PresentationEvents.Skip(index+1).Take(hit.AreaResultCount)
                        .Any(e=>e.Kind=="治疗" && e.Target==caster.Id && e.HpLoss==-hit.HpLoss),"same impact owns healing");
                    var visualCaster=battle.VisualUnits.Single(u=>u.Id==caster.Id);
                    var visualTarget=battle.VisualUnits.Single(u=>u.Id==target.Id);
                    battle.PresentationIndex=index;
                    state.Phase=CrownPhase.Presenting;
                    battle.AnnouncedTurnPlayer=state.CurrentPlayer;
                    battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                    Check(visualCaster.Hp==18 && visualTarget.Hp==hp,"both visual HP values precede the drain impact");
                    var heal=battle.PresentationEvents.Skip(index+1).Take(hit.AreaResultCount).Single(e=>e.Kind=="治疗" && e.Target==caster.Id);
                    var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                    try
                    {
                        CrownUnitController Bar(CrownUnitState unit,out CrownUnitView view)
                        {
                            var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab");
                            var root=(GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab,scene);
                            view=root.GetComponent<CrownUnitView>();
                            var ui=root.AddComponent<CrownUnitController>();ui.SetView(view);ui.Bind();ui.UnitStatus(unit,false);
                            return ui;
                        }
                        var casterBar=Bar(visualCaster,out var casterView);
                        var targetBar=Bar(visualTarget,out var targetView);
                        float beforeGain=casterView.HealthFill.rectTransform.rect.width;
                        float beforeLoss=targetView.HealthFill.rectTransform.rect.width;
                        CrownPresentation.Tick(battle,1f/60,false);
                        Check(battle.ImpactShown && visualCaster.Hp==heal.HpAfter && visualTarget.Hp==hit.HpAfter,
                            $"one presentation frame exposes both HP changes: caster={visualCaster.Hp}/{heal.HpAfter}, target={visualTarget.Hp}/{hit.HpAfter}");
                        casterBar.UnitStatus(visualCaster,false);targetBar.UnitStatus(visualTarget,false);
                        casterBar.ShowImmediateHealth(visualCaster);
                        casterBar.UpdateStatusBars(1f/60);targetBar.UpdateStatusBars(1f/60);
                        Check(casterView.HealthFill.rectTransform.rect.width>beforeGain && targetView.HealthFill.rectTransform.rect.width<beforeLoss,
                             $"both health fills start together: caster={beforeGain}/{casterView.HealthFill.rectTransform.rect.width}, target={beforeLoss}/{targetView.HealthFill.rectTransform.rect.width}");
                    }
                    finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
                }
                finally{CrownPresentation.ClearAllSnapshots(battle);state.Phase=CrownPhase.Ready;}
                Check(target.Hp==hp-5 && target.Sp==6 && caster.Hp>=23 && Progress()==0,"nonlethal drain steals HP and SP without advancing growth");
                caster.Channel=JsonUtility.FromJson<CrownChannelState>(JsonUtility.ToJson(caster.Channel));
                CrownLifeDrainRules.OwnTurnEnded(state);
                CrownEconomyRules.BeginTurn(state);
                Check(target.Hp==hp-5 && Progress()==0 && caster.Channel.RemainingTicks==2,
                    "serialized channel resumes without repeating the current tick");
                NextOwnTurn();
                NextOwnTurn();
                Check(target.Hp==hp-15 && target.Sp==0 && Progress()==0 && caster.Channel==null &&
                    CrownBoardRules.UnitData(target).Move==move,"third tick ends channel and removes weakness");
                Check(Cast("life-drain",target,target.Cell)!=null,"cooldown rejects premature cast");
                while(state.Armies[0].Info.OwnTurn<5)NextOwnTurn();
                target.Hp=4;
                Check(Cast("life-drain",target,target.Cell)==null,"drain can be cast after cooldown");
                NextOwnTurn();
                Check(!state.Units.Contains(target) && caster.Channel==null && Ready("morgan-life-drain")==state.Armies[0].Info.OwnTurn-1 &&
                    Progress()==1,"lethal drain credits one kill and refreshes cooldown immediately");
                caster.Buffs[caster.Buffs.FindIndex(b=>b.Kind==CrownBuffKind.LifeDrainProgress)]=
                    JsonUtility.FromJson<CrownUnitBuff>(JsonUtility.ToJson(caster.Buffs.Find(b=>b.Kind==CrownBuffKind.LifeDrainProgress)));
                var survivor=CrownEconomyRules.AddUnit(state,"Empire_WyvernKnight",1,new CrownCell(5,2),false);
                survivor.Sp=3;
                Check(!CrownSkillRules.HasSpResource(survivor),"test target has no SP resource");
                Check(Cast("life-drain",survivor,survivor.Cell)==null,"new target immediately available");
                NextOwnTurn();
                int survivorHp=survivor.Hp;
                Check(Progress()==1 && survivor.Sp==3,"serialized kill credit persists against a target without SP");
                NextOwnTurn();
                Check(survivor.Hp==survivorHp-5 && Progress()==1,"one kill and repeated drains still give base power");
                survivor.Cell=new CrownCell(9,2);
                CrownUnitChanges.Notify(state,CrownUnitChangeKind.Position,survivor);
                Check(caster.Channel==null && Ready("morgan-life-drain")==10 &&
                    !survivor.AttributeSources.Any(s=>s.Id.StartsWith("life-drain:",StringComparison.Ordinal)),
                    "out-of-range ends connection without granting death refresh");

                Check(Buy("FIREBALL")==null && Buy("BURN")==null && Buy("LIGHTNING")==null && Buy("THUNDER")==null,
                    "four spell upgrades grant abilities");
                Check(CrownBoardRules.UnitData(caster).AttackIds.SequenceEqual(ordinary) &&
                    !CrownAttackRules.Available(state,caster,2,requestedId:fireball.AttackId).HasValue &&
                    CrownAttackRules.Available(state,caster,2,requestedId:fireball.AttackId,allowSkill:true).HasValue,
                    "learned fireball remains a skill and cannot be used as an ordinary attack");
                var single=CrownEconomyRules.AddUnit(state,"Empire_WyvernKnight",1,new CrownCell(5,2),false);
                while(state.Armies[0].Info.OwnTurn<10)NextOwnTurn();
                Check(Cast("life-drain",single,single.Cell)==null,"start a link before a different spell");
                caster.Sp=29;
                Check(Cast("fireball",single,single.Cell)!=null && caster.Sp==29 && caster.Channel!=null,"rejected spell preserves the link");
                caster.Sp=50;
                hp=single.Hp;
                Check(Cast("fireball",single,single.Cell)==null && caster.Sp==20 && hp>single.Hp && caster.Channel==null,"fireball interrupts the link and pays once");
                caster.Acted=false;caster.Sp=50;hp=single.Hp;
                Check(Cast("lightning",single,single.Cell)==null && caster.Sp==20 && hp>single.Hp,"single lightning resolves");
                caster.Acted=false;caster.Sp=50;hp=single.Hp;
                Check(Cast("thunder",null,new CrownCell(4,2))==null && caster.Sp==0 && hp>single.Hp,"adjacent aim sweeps the chosen lane and hits");
                var forest=CrownEconomyRules.AddUnit(state,"Empire_WyvernKnight",1,new CrownCell(5,3),false);
                var diagonal=CrownEconomyRules.AddUnit(state,"Empire_Archer",1,new CrownCell(6,4),false);
                var isolated=CrownEconomyRules.AddUnit(state,"Empire_WyvernKnight",1,new CrownCell(8,4),false);
                caster.Acted=false;caster.Sp=50;
                Check(Cast("burn",null,new CrownCell(5,4))!=null && caster.Sp==50,"burn requires forest");
                var second=CrownEconomyRules.AddUnit(state,"Empire_Archer",1,new CrownCell(4,4),false);
                int secondId=second.Id;second.Hp=1;
                state.Events.Clear();
                CrownPresentation.Capture(battle);
                int forestHp=forest.Hp,diagonalHp=diagonal.Hp,isolatedHp=isolated.Hp;
                Check(Cast("burn",null,forest.Cell)==null && forest.Hp<forestHp && diagonal.Hp<diagonalHp &&
                    isolated.Hp==isolatedHp && caster.Sp==0,"fire crosses diagonal woods but not gaps");
                foreach(var id in new[]{"morgan-fireball","morgan-burn","morgan-lightning","morgan-thunder"})
                    Check(Ready(id)==state.Armies[0].Info.OwnTurn+3,id+" sets its own three-turn cooldown");
                var wave=state.Events.Last(e=>e.PropagationSkillId=="morgan-burn").PropagationCells;
                Check(wave.Length==4 && wave.Any(c=>c.Cell.Equals(new CrownCell(5,5)) && c.Depth==2)
                    && wave.All(c=>!c.Cell.Equals(isolated.Cell)),"burn visuals include reachable empty woods at the resolved depth");
                try
                {
                    CrownActionScheduling.Seal(battle);
                    battle.PresentationIndex=battle.PresentationEvents.FindIndex(e=>e.PropagationCells!=null);
                    state.Phase=CrownPhase.Presenting;
                    battle.AnnouncedTurnPlayer=state.CurrentPlayer;
                    battle.AnnouncedOwnTurn=state.Armies[0].Info.OwnTurn;
                    var originVisual=battle.VisualUnits.Single(u=>u.Id==forest.Id);
                    var adjacentVisual=battle.VisualUnits.Single(u=>u.Id==diagonal.Id);
                    var secondVisual=battle.VisualUnits.Single(u=>u.Id==secondId);
                    float step=DataApi.GetData<CrownPresentationData>().PropagationStyle("morgan-burn").SecondsPerLayer;
                    CrownPresentation.Tick(battle,step-.001f,false);
                    Check(originVisual.Hp==forest.Hp && adjacentVisual.Hp==diagonalHp && secondVisual.Hp==1,
                        "origin burns first and both neighboring targets wait for their cells");
                    CrownPresentation.Tick(battle,.002f,false);
                    Check(adjacentVisual.Hp==diagonal.Hp && secondVisual.Hp==0 && battle.PresentationTime<2*step,
                        "both neighboring targets take damage on arrival, including a fatal hit");
                    CrownPresentation.Tick(battle,0,true);
                    Check(!battle.VisualUnits.Any(u=>u.Id==secondId),"skipping finishes the fatal burn");
                }
                finally{CrownPresentation.ClearAllSnapshots(battle);state.Phase=CrownPhase.Ready;}
                Check(Buy("FIRE_MASTERY")==null && Buy("TRICK_MASTERY")==null && Buy("LIGHTNING_MASTERY")==null &&
                    Buy("WITCH_MASTERY")==null,"all four mastery options apply attribute sources");
                stats=CrownBoardRules.UnitData(caster);
                Check(new CrownAttackProfile(stats,"Empire_Morgan_Primary").Maximum==13 &&
                    new CrownAttackProfile(stats,"Empire_Morgan_Fireball").Maximum>16 &&
                    new CrownAttackProfile(stats,"Empire_Morgan_Burn").Maximum>22 &&
                    new CrownAttackProfile(stats,"Empire_Morgan_Lightning").Maximum>16 &&
                    new CrownAttackProfile(stats,"Empire_Morgan_Thunder").Maximum>16,"masteries filter and enhance spell payload variants only");
                for(int level=1;level<=5;level++)
                {
                    caster.HeroLevel=level;
                    var model=CrownUnitModelRules.Select(caster.UnitId,state.Armies[0],caster);
                    Check(model.VisualId=="Morgan_Level"+level,"correct art for level "+level);
                }
                caster.Acted=false;
                var reserve=CrownEconomyRules.AddUnit(state,"Empire_WyvernKnight",1,new CrownCell(4,1),false);
                while(state.Armies[0].Info.OwnTurn<14)NextOwnTurn();
                Check(Progress()==2,$"burn grants the second kill outside the channel, got {Progress()}");
                Check(Cast("life-drain",reserve,reserve.Cell)==null && caster.TemporaryShield==9,"level-five barrier grants nine shield");
                hp=reserve.Hp;
                NextOwnTurn();
                Check(Progress()==2 && reserve.Hp==hp-6,"two kills increase drain by one");
                NextOwnTurn();
                Check(Progress()==2 && reserve.Hp==hp-12,"the bonus persists across pulses");
                reserve.Hp=0;
                CrownChannelRules.Validate(state);
                Check(caster.Channel==null && Ready("morgan-life-drain")==16,"death from outside the effect refreshes the skill");
                void FinishEnemy(CrownUnitState attacker,int expected)
                {
                    var victim=CrownEconomyRules.AddUnit(state,"Empire_Archer",1,new CrownCell(2,4),false);
                    victim.Hp=1;
                    attacker.Acted=false;
                    Check(CrownCombatRules.Resolve(state,attacker,victim,victim.Cell,false) && victim.Hp==0 &&
                        Progress()==expected,$"kill by {attacker.UnitId}: expected {expected} credited, got {Progress()}");
                }
                var ally=CrownEconomyRules.AddUnit(state,"Empire_Archer",0,new CrownCell(0,4),false);
                FinishEnemy(ally,2);
                for(int kills=3;kills<=11;kills++)FinishEnemy(caster,Math.Min(10,kills));
                caster.Acted=false;
                var finalTarget=CrownEconomyRules.AddUnit(state,"Empire_Morgan",1,new CrownCell(3,3),false);
                Check(Cast("life-drain",finalTarget,finalTarget.Cell)==null,"new link for caster-death test");
                var destination=new CrownCell(1,2);
                int beforeMove=finalTarget.Hp;
                Check(CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Wait,Player=0,Revision=state.Revision,
                    Unit=caster.Id,Destination=destination,Path=new List<CrownCell>{destination}})==null &&
                    caster.Channel==null && caster.Cell.Equals(destination) && !caster.Acted,"moving voluntarily breaks the link");
                CrownLifeDrainRules.OwnTurnEnded(state);
                Check(finalTarget.Hp==beforeMove && !caster.Acted,"interrupted drain spends no action and deals no damage");
                state.Phase=CrownPhase.Ready;
                while(state.Armies[0].Info.OwnTurn<20)NextOwnTurn();
                Check(Cast("life-drain",finalTarget,finalTarget.Cell)==null,"resume link after moving");
                hp=finalTarget.Hp;
                CrownLifeDrainRules.OwnTurnEnded(state);
                Check(Progress()==10 && finalTarget.Hp==hp-10,"ten or more kills cap the bonus at five");
                caster.Hp=0;
                CrownChannelRules.Validate(state);
                Check(!finalTarget.AttributeSources.Any(s=>s.Id.StartsWith("life-drain:",StringComparison.Ordinal)),
                    "caster death clears weakness from the living target");
            }
            finally{battle.CollectToPool();}
            return checks+" Morgan and catalog checks passed";
        }
    }
}
