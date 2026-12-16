using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;

namespace HighLevelWar.Editor
{
    public static class CrownDamageSplashVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();var states=new List<CrownBattleState>();
            var weapon=DataApi.GetData<CrownAttackCsvData>("Northern_HalfMammoth_Spear");
            int oldMin=weapon.DamageMin,oldMax=weapon.DamageMax,oldStrikes=weapon.Strikes;
            void Check(bool condition,string text)
            {if(!condition)throw new InvalidOperationException(text);records.Add("PASS "+text);}
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="splash-verification",Width=20,Height=20};
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1,Faction=CrownFaction.Northern}},
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=2,OwnTurn=1}},
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(state);return state;
            }
            CrownUnitState Unit(CrownBattleState s,string id,int owner,int x,int y)
                =>CrownEconomyRules.AddUnit(s,id,owner,new CrownCell(x,y),false,shield:0);
            void ReleaseState(CrownBattleState state)
            {
                state.AttackPreviewCache?.CollectToPool();state.AttackPreviewCache=null;
                foreach(var unit in state.Units)unit.CollectToPool();
                state.Units.Clear();
            }
            void Strike(CrownBattleState s,CrownUnitState actor,CrownUnitState target,bool counter=false,string attackId=null)
            {
                attackId??=weapon.Id;
                var context=TaskApi.CreateContext<TaskContextCrownAttack>();
                var payload=CrownAttackData.Acquire(s,actor,target,attackId);
                try
                {
                    void Input(string name,object value)=>typeof(TaskContextCrownAttack).GetField(name,
                        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(context,value);
                    Input("State",s);Input("Attacker",actor);Input("Target",target);Input("AttackId",attackId);Input("Counter",counter);
                    payload.Process(context,target,target.Cell,counter?"反击":"攻击",1,1);
                }
                finally{payload.Release();context.CollectToPool();}
            }
            try
            {
                Check(oldMin==22 && oldMax==30,"half-mammoth spear damage");
                Check(DataApi.GetData<CrownAttackCsvData>("Northern_HalfMammoth_HornImpact") is { DamageMin:18, DamageMax:26, SkillOnly:true },"horn toss impact damage");
                Check(DataApi.GetData<CrownAttackCsvData>("Northern_FrostDragon_FrostBreath") is { DamageMin:20, DamageMax:32, SkillOnly:true },"frost breath area damage");
                weapon.DamageMin=weapon.DamageMax=40;weapon.Strikes=1;
                var skill=DataApi.GetData<CrownSkillCsvData>("mammoth-splash");
                Check(skill!=null && skill.IsPassive && skill.PassiveTask=="CrownPassiveDamage","splash uses the unit-owned passive mount");
                var swordAttack=DataApi.GetData<CrownAttackCsvData>("Werewolf_SwordSergeant_Wolf_Primary");
                Check(weapon.BuildTask==swordAttack.BuildTask &&
                    TaskApi.ValidateImmediateDefinition(weapon.BuildTask,typeof(TaskContextCrownAttackBuild))==null,
                    "half-mammoth and sword sergeant use the same valid sweep build graph");
                Check(TaskApi.ValidateImmediateDefinition("CrownDamageSplash",typeof(TaskContextCrownBuff))==null,"splash effect graph validates");
                Check(ResourceApi.LoadSprite(skill.IconKey)!=null,"sweep icon resolves through the resource API");
                void CheckFusionSplash(string recipe,bool ranged,bool expected)
                {
                    var arena=State();
                    string id="Goblin_GrizzikFusion_"+recipe;
                    var attacker=Unit(arena,id,0,3,4);
                    int x=ranged?5:4;
                    var main=Unit(arena,"Shared_Priest",1,x,4);
                    var nearby=Unit(arena,"Shared_Priest",1,x,5);
                    int hp=nearby.Hp;
                    Strike(arena,attacker,main,attackId:id+(ranged?"_Ranged":"_Melee"));
                    Check((nearby.Hp<hp)==expected,recipe+(ranged?" ranged":" melee")+(expected?" splashes":" hits only its target"));
                }
                foreach(string recipe in new[]{"Bomber","ExplosiveArcher","WandererSaboteur","WandererNightFlower"})
                {
                    CheckFusionSplash(recipe,false,false);
                    CheckFusionSplash(recipe,true,true);
                }
                CheckFusionSplash("BurstBlade",false,true);
                CheckFusionSplash("FireLancer",false,true);
                CheckFusionSplash("WandererBlastRaider",false,true);
                CheckFusionSplash("WandererArsonist",false,true);
                CheckFusionSplash("WandererOutlaw",false,true);
                CheckFusionSplash("WandererOutlaw",true,true);
                CheckFusionSplash("WandererThunderRider",false,false);
                CheckFusionSplash("WandererThunderRider",true,false);
                var blast=State();
                var bomber=Unit(blast,"Goblin_GrizzikFusion_Bomber",0,1,0);
                var blastTarget=Unit(blast,"Shared_Priest",1,3,0);
                var allyTarget=Unit(blast,"Shared_Priest",2,3,1);
                var enemyTarget=Unit(blast,"Shared_Priest",1,4,0);
                var offAxis=Unit(blast,"Shared_Priest",1,4,1);
                allyTarget.Hp=enemyTarget.Hp=blastTarget.Hp=60;
                blastTarget.TemporaryArmor=100;allyTarget.TemporaryArmor=5;
                int diagonalHpBefore=offAxis.Hp;
                var battle=new CrownBattleComponent{State=blast,AnnouncedTurnPlayer=0,AnnouncedOwnTurn=1};
                var bomb=DataApi.GetData<CrownAttackCsvData>("Goblin_GrizzikFusion_Bomber_Ranged");
                int bombMin=bomb.DamageMin,bombMax=bomb.DamageMax;
                try
                {
                    CrownNavigationCache.For(blast);CrownResourceRules.Initialize(blast);
                    CrownPresentation.Capture(battle);
                    bomb.DamageMin=bomb.DamageMax=40;
                    Strike(blast,bomber,blastTarget,attackId:bomb.Id);
                    var header=blast.Events[0];
                    Check(header.ChainBlast && header.ChainBlastCenter.Equals(blastTarget.Cell) && header.AreaResultCount==2,
                        "the ranged blast records center and both orthogonal secondary results");
                    Check(blastTarget.Hp==59 && allyTarget.Hp==37 && enemyTarget.Hp==32 && offAxis.Hp==diagonalHpBefore,
                        "blast applies 70 percent pre-mitigation damage to enemy and allied targets, each with their own armor");
                    Check(blast.Events.Take(3).All(e=>(e.HitPresentation&CrownHitPresentationOptions.MuteSound)!=0),
                        "the primary and both delayed hits suppress ordinary impact sound");
                    Check(header.ChainBlastBlockedDirections==8,"the blast marks the off-board direction without affecting other branches");
                    blast.Phase=CrownPhase.Presenting;blast.PhaseAfterPresentation=CrownPhase.Ready;
                    float impact=CrownPresentation.ImpactAt(battle,header);
                    CrownPresentation.Tick(battle,impact+.01f,false);
                    int VisualHp(int id)=>battle.VisualUnits.Single(u=>u.Id==id).Hp;
                    Check(VisualHp(blastTarget.Id)==59 && VisualHp(allyTarget.Id)==60 && VisualHp(enemyTarget.Id)==60,
                        "projectile impact reveals only the primary damage");
                    CrownPresentation.Tick(battle,.58f,false);
                    Check(VisualHp(allyTarget.Id)==60 && VisualHp(enemyTarget.Id)==60,"secondary health waits the full independent delay");
                    CrownPresentation.Tick(battle,.02f,false);
                    Check(VisualHp(allyTarget.Id)==37 && VisualHp(enemyTarget.Id)==32,"both secondary targets react after 0.6 seconds");
                }
                finally
                {
                    bomb.DamageMin=bombMin;bomb.DamageMax=bombMax;
                    CrownPresentation.ClearSnapshot(battle);
                }
                int covered=0,explosions=0;
                foreach(var definition in DataApi.GetEnumerator<CrownUnitCsvData>().Where(u=>u.Id.StartsWith("Goblin_GrizzikFusion_",StringComparison.Ordinal)))
                    foreach(string attackId in definition.AttackIds)
                    {
                        var arena=State();
                        try
                        {
                            var attacker=Unit(arena,definition.Id,0,2,5);
                            var main=Unit(arena,"Shared_Priest",1,6,5);
                            var adjacentAlly=Unit(arena,"Shared_Priest",2,7,5);
                            var tags=DataApi.GetData<CrownAttackCsvData>(attackId).EffectiveTags;
                            bool expected=(tags&ECrownAttackTag.Melee)!=0 && definition.SkillIds.Contains("grizzik-chain-blast") ||
                                (tags&ECrownAttackTag.Ranged)!=0 && definition.SkillIds.Contains("grizzik-ranged-splash");
                            Strike(arena,attacker,main,attackId:attackId);
                            Check(arena.Events.Any(e=>e.AttackId==attackId && e.ChainBlast)==expected &&
                                arena.Events.Count(e=>e.Kind=="区域伤害" && e.Target==adjacentAlly.Id)==(expected?1:0),
                                attackId+" fires its matching blast exactly once");
                            covered++;if(expected)explosions++;
                        }
                        finally{states.RemoveAt(states.Count-1);ReleaseState(arena);}
                    }
                Check(covered==92 && explosions==30,"all 92 fusion attacks route exactly 30 chain blasts");
                foreach(string recipe in new[]{"WandererSaboteur","WandererNightFlower","WandererOutlaw"})
                {
                    var savedBattle=State();
                    var definition=DataApi.GetData<CrownUnitCsvData>("Goblin_GrizzikFusion_"+recipe);
                    var innateSkills=definition.SkillIds;
                    CrownUnitState restored;
                    try
                    {
                        definition.SkillIds=innateSkills.Where(id=>id!="grizzik-ranged-splash").ToArray();
                        restored=Unit(savedBattle,definition.Id,0,2,5);
                    }
                    finally{definition.SkillIds=innateSkills;}
                    var target=Unit(savedBattle,"Shared_Priest",1,4,5);
                    var adjacentAlly=Unit(savedBattle,"Shared_Priest",2,4,6);
                    Strike(savedBattle,restored,target,attackId:definition.Id+"_Ranged");
                    Check(restored.Skills.Count(s=>s.Id=="grizzik-ranged-splash")==1 &&
                        restored.Skills.Any(s=>s.Id=="grizzik-chain-blast")==innateSkills.Contains("grizzik-chain-blast") &&
                        savedBattle.Events.Count(e=>e.Kind=="区域伤害" && e.Target==adjacentAlly.Id)==1,
                        "restored "+recipe+" recovers the configured demolition routes");
                }
                var obsolete=State();
                var wanderer=Unit(obsolete,"Goblin_GrizzikFusion_WandererPursuer",0,2,5);
                var wandererTarget=Unit(obsolete,"Shared_Priest",1,6,5);
                var wandererNeighbor=Unit(obsolete,"Shared_Priest",2,7,5);
                CrownSkillRules.Grant(wanderer,"grizzik-ranged-splash");
                Strike(obsolete,wanderer,wandererTarget,attackId:"Goblin_GrizzikFusion_WandererPursuer_Ranged");
                Check(!wanderer.Skills.Any(s=>s.Id=="grizzik-ranged-splash") &&
                    !obsolete.Events.Any(e=>e.Kind=="区域伤害" && e.Target==wandererNeighbor.Id),
                    "restored Wanderer summon discards obsolete ranged demolition");
                var obsoleteMelee=State();
                var fieldSkirmisher=Unit(obsoleteMelee,"Goblin_GrizzikFusion_WandererThunderRider",0,3,4);
                var fieldTarget=Unit(obsoleteMelee,"Shared_Priest",1,4,4);
                var fieldNeighbor=Unit(obsoleteMelee,"Shared_Priest",1,4,5);
                CrownSkillRules.Grant(fieldSkirmisher,"grizzik-chain-blast");
                Strike(obsoleteMelee,fieldSkirmisher,fieldTarget,attackId:"Goblin_GrizzikFusion_WandererThunderRider_Melee");
                Check(!fieldSkirmisher.Skills.Any(s=>s.Id=="grizzik-chain-blast") &&
                    !obsoleteMelee.Events.Any(e=>e.Kind=="区域伤害" && e.Target==fieldNeighbor.Id),
                    "restored Battlefield Skirmisher discards obsolete melee demolition");
                var dual=DataApi.GetData<CrownUnitCsvData>("Goblin_GrizzikFusion_BoarBomber");
                var currentSkills=dual.SkillIds;
                foreach(string oldId in new[]{"mammoth-splash","grizzik-chain-blast"})
                {
                    var restored=State();
                    CrownUnitState attacker;
                    try
                    {
                        dual.SkillIds=new[]{oldId};
                        attacker=Unit(restored,dual.Id,0,2,5);
                    }
                    finally{dual.SkillIds=currentSkills;}
                    var main=Unit(restored,"Shared_Priest",1,6,5);
                    var restoredAlly=Unit(restored,"Shared_Priest",2,7,5);
                    Strike(restored,attacker,main,attackId:dual.Id+"_Ranged");
                    Check(!attacker.Skills.Any(s=>s.Id=="mammoth-splash") &&
                        attacker.Skills.Count(s=>s.Id=="grizzik-chain-blast")==1 &&
                        attacker.Skills.Count(s=>s.Id=="grizzik-ranged-splash")==1 &&
                        restored.Events.Count(e=>e.Kind=="区域伤害" && e.Target==restoredAlly.Id)==1,
                        oldId+" restores both demolition passives and one ranged blast");
                }
                var large=DataApi.GetEnumerator<CrownUnitCsvData>().Where(u=>u.FootprintWidth==2 && u.FootprintHeight==2).ToArray();
                Check(large.Length>0 && large.All(u=>u.SkillIds.Count(id=>id=="goblin-poor-defense")==1),"all 2x2 unit definitions have exactly one existing poor-defense skill");
                foreach(var definition in large)
                {
                    var born=Unit(State(),definition.Id,0,2,12);
                    Check(CrownBoardRules.UnitData(born).CounterDamageReduction==50,"innate poor-defense applies on birth: "+definition.Id);
                }
                var s=State();var actor=Unit(s,"Northern_HalfMammoth",0,3,4);var primary=Unit(s,"Shared_Priest",1,5,4);primary.TemporaryArmor=100;
                var armored=Unit(s,"Shared_Priest",1,5,5);armored.TemporaryArmor=5;armored.Hp=100;
                var diagonal=Unit(s,"Shared_Priest",1,6,5);var ally=Unit(s,"Shared_Priest",2,5,3);
                var far=Unit(s,"Shared_Priest",1,7,4);var big=Unit(s,"Goblin_Ogre",1,5,2);var chain=Unit(s,"Shared_Priest",1,8,3);
                int primaryHp=primary.Hp,armoredHp=armored.Hp,diagonalHp=diagonal.Hp,allyHp=ally.Hp,farHp=far.Hp,chainHp=chain.Hp;
                CrownSkillRules.Grant(actor,skill.Id);CrownSkillRules.Grant(actor,skill.Id);
                Check(actor.Skills.Count(x=>x.Id==skill.Id)==1,"repeated grant keeps one splash skill");
                uint rng=s.RandomState;int events=s.Events.Count;int skills=actor.Skills.Count;
                var preview=CrownCombatRules.Preview(s,actor,actor.Cell,primary);
                Check(preview.Error==null && s.RandomState==rng && primary.Hp==primaryHp && armored.Hp==armoredHp && s.Events.Count==events && actor.Skills.Count==skills,
                    "ordinary single-target preview leaves HP, events, RNG and skill ownership unchanged");
                var randomProbe=new CrownBattleState{RandomState=rng};CrownCombatRules.RollDamage(randomProbe,40,40);
                Strike(s,actor,primary);
                var mainHit=s.Events[events];
                Check(mainHit.Kind=="攻击" && mainHit.AreaResultCount==2 &&
                    s.Events.Skip(events+1).Take(mainHit.AreaResultCount).All(e=>e.Kind=="区域伤害"),
                    "the primary hit owns both splash results on its impact clock");
                Check(primaryHp-primary.Hp==1,"primary armor can reduce the hit to the normal minimum");
                Check(armoredHp-armored.Hp==35 && diagonal.Hp==diagonalHp,"sweep uses all 40 damage before each target armor and excludes the second column");
                Check(ally.Hp==allyHp && far.Hp==farHp && chain.Hp==chainHp,"same-team allies, distant enemies and chained neighbors are untouched");
                Check(s.Events.Count(e=>e.Kind=="区域伤害" && e.Target==big.Id)==1,"a 2x2 secondary touching the sweep is hit once");
                Check(s.Events.Count(e=>e.Kind=="区域伤害" && e.Target==primary.Id)==0,"primary target is not splashed again");
                Check(s.RandomState==randomProbe.RandomState,"secondary targets do not reroll attack damage");

                var guards=State();guards.Armies[2].Info.Team=3;
                var sweeper=Unit(guards,"Northern_HalfMammoth",0,3,4);
                var guardedMain=Unit(guards,"Republic_Martin",1,5,4);guardedMain.HeroUpgrades.Add("MARTIN-BLESSING");
                var guardedSecondary=Unit(guards,"Republic_Martin",2,5,5);guardedSecondary.HeroUpgrades.Add("MARTIN-BLESSING");
                var unguarded=Unit(guards,"Shared_Priest",1,5,3);
                int mainBefore=guardedMain.Hp,secondaryBefore=guardedSecondary.Hp,unguardedBefore=unguarded.Hp;
                Strike(guards,sweeper,guardedMain);
                Check(guardedMain.Hp==mainBefore && guardedSecondary.Hp==secondaryBefore && unguarded.Hp<unguardedBefore &&
                    guardedMain.Buffs.Any(b=>b.Kind==CrownBuffKind.MeleeGuardSpent) &&
                    guardedSecondary.Buffs.Any(b=>b.Kind==CrownBuffKind.MeleeGuardSpent),
                    "each target resolves its own melee guard without cancelling the rest of the sweep");

                void ResolveSweep(CrownBattleState arena,CrownUnitState attacker,CrownUnitState main,int targets,bool counterHit=false,int strikes=1)
                {
                    arena.Events.Clear();
                    var playback=new CrownBattleComponent{State=arena,AnnouncedTurnPlayer=0,AnnouncedOwnTurn=1};
                    CrownNavigationCache.For(arena);CrownResourceRules.Initialize(arena);
                    var initialHp=arena.Units.ToDictionary(u=>u.Id,u=>u.Hp);
                    int mainId=main.Id; // A lethal hit returns the unit to the pool before playback.
                    CrownPresentation.Capture(playback);
                    try
                    {
                        if(counterHit)Strike(arena,attacker,main,true);
                        else CrownCombatRules.Resolve(arena,attacker,main,main.Cell,false);
                        arena.Phase=CrownPhase.Presenting;arena.PhaseAfterPresentation=CrownPhase.Ready;
                        int first=0;
                        for(int n=0;n<strikes;n++)
                        {
                            var hit=arena.Events[first];
                            var results=arena.Events.Skip(first).Take(1+hit.AreaResultCount).Where(CrownPresentation.IsDamage).ToArray();
                            string label=attacker.UnitId+" "+hit.Kind+" "+hit.AttackPoseGroup+" strike "+(n+1);
                            Check(hit.Target==mainId && !hit.ChainBlast && results.Select(r=>r.Target).Distinct().Count()==targets,
                                label+" groups all sweep targets under the primary impact");
                            int Hp(int id)=>playback.VisualUnits.Single(u=>u.Id==id).Hp;
                            if(n==0)Check(results.All(r=>Hp(r.Target)==initialHp[r.Target]),label+" starts with pre-impact health");
                            float impact=CrownPresentation.ImpactAt(playback,hit);
                            CrownPresentation.Tick(playback,Math.Max(0,impact-playback.PresentationTime),false);
                            Check(playback.PresentationIndex==first && playback.ImpactShown && playback.ScatterEventIndices.Count==0 &&
                                results.All(r=>Hp(r.Target)==r.HpAfter),label+" updates all health on the same tick without a separate volley");
                            first+=1+hit.AreaResultCount;
                            if(n+1<strikes)
                                CrownPresentation.Tick(playback,CrownPresentation.Duration(playback,hit)-playback.PresentationTime,false);
                        }
                    }
                    finally{CrownPresentation.ClearAllSnapshots(playback);}
                }

                void CheckSweepDirection(CrownCell aim,CrownCell anchor,int width,int height,string group,string sprite,bool mirror)
                {
                    var arena=State();
                    var mammoth=Unit(arena,"Northern_HalfMammoth",0,8,8);
                    mammoth.FacingLeft=!mirror;
                    bool previousFacing=mammoth.FacingLeft;
                    var main=Unit(arena,"Shared_Priest",1,aim.X,aim.Y);main.TemporaryArmor=100;
                    var expected=new CrownUnitFootprint(anchor,width,height);
                    var secondaries=new HashSet<int>();
                    for(int i=0;i<4;i++)
                    {
                        var cell=expected.CellAt(i);
                        if(!cell.Equals(aim))secondaries.Add(Unit(arena,"Shared_Priest",1,cell.X,cell.Y).Id);
                    }
                    var payload=CrownAttackData.Acquire(arena,mammoth,main,weapon.Id);
                    try
                    {
                        Check(payload.Directional.TryResolve(CrownBoardRules.Footprint(mammoth,mammoth.Cell),CrownBoardRules.Footprint(main),
                            out var area,out var key,out bool flip) && area.Anchor.Equals(anchor) &&
                            area.Width==width && area.Height==height && key==group && flip==mirror,
                            sprite+" preview resolves the four expected cells and configured animation group");
                    }
                    finally{payload.Release();}
                    ResolveSweep(arena,mammoth,main,4);
                    var hit=arena.Events.First(e=>e.Kind=="攻击" && e.Actor==mammoth.Id);
                    var burst=arena.Events.Where(e=>e.Kind=="区域伤害" && e.Actor==mammoth.Id).ToArray();
                    Check(hit.AttackPoseGroup==group && hit.AttackPoseMirror==mirror && mammoth.FacingLeft==previousFacing,
                        sprite+" uses transient presentation facing and retains the original battle facing");
                    Check(burst.Length==3 && secondaries.SetEquals(burst.Select(e=>e.Target)),
                        sprite+" hits the same cells as the preview exactly once");
                    var battle=new CrownBattleComponent{State=arena};
                    var clip=CrownAnimationRules.Action(battle,hit,mammoth);
                    Check(clip!=null && clip.Frames.Length==1 && clip.Frames[0].SpriteKey==sprite && ResourceApi.LoadSprite(sprite)!=null,
                        sprite+" resolves to the imported animation and sprite");
                    var active=CrownPresentation.SampleActionPose(battle,hit,mammoth,0);
                    var recovery=CrownPresentation.SampleActionPose(battle,hit,mammoth,2);
                    Check(active.Clip==clip && recovery.Clip.Kind==CrownAnimationKind.Idle &&
                        CrownPresentation.FacesLeft(battle,mammoth.Id)==previousFacing,
                        sprite+" samples the attack frame then returns to idle in the original direction");
                }
                CheckSweepDirection(new CrownCell(8,6),new CrownCell(7,6),4,1,"SweepUp","Crown_NOR_MAM_Sweep_Up",false);
                CheckSweepDirection(new CrownCell(10,8),new CrownCell(10,9),1,4,"Primary","Crown_NOR_MAM_Sweep_Right",false);
                CheckSweepDirection(new CrownCell(8,9),new CrownCell(7,9),4,1,"SweepDown","Crown_NOR_MAM_Sweep_Down",false);
                CheckSweepDirection(new CrownCell(7,8),new CrownCell(7,9),1,4,"Primary","Crown_NOR_MAM_Sweep_Right",true);

                void CheckSergeantSweep(bool wolf,int dy,string key,string sprite)
                {
                    var arena=State();arena.Armies[0].Info.Faction=CrownFaction.Werewolf;
                    var sword=Unit(arena,"Werewolf_SwordSergeant",0,8,8);
                    if(wolf)
                        Check(CrownActionRules.Execute(arena,new CrownAction{Kind=CrownActionKind.FactionAbility,Player=0,
                            Unit=-1,Target=-1,Revision=arena.Revision,SkillId="full-moon"})==null,"full moon activates the sword sweep");
                    else
                    {
                        var smith=Unit(arena,"Werewolf_Blacksmith",0,6,8);smith.Sp=20;
                        Check(CrownSkillRules.Execute(arena,new CrownAction{Kind=CrownActionKind.Skill,Player=0,Unit=smith.Id,
                            SkillId="werewolf-fine-weapons",Target=sword.Id,Destination=sword.Cell})==null,"forging activates the sword sweep");
                    }
                    var main=Unit(arena,"Shared_Priest",1,8,8+dy);main.TemporaryArmor=100;
                    Unit(arena,"Shared_Priest",1,7,8+dy);Unit(arena,"Shared_Priest",1,9,8+dy);
                    var preview=CrownAttackData.Acquire(arena,sword,main,swordAttack.Id);
                    try
                    {
                        Check(preview.Directional.TryResolve(CrownBoardRules.Footprint(sword,sword.Cell),CrownBoardRules.Footprint(main),
                            out var area,out var poseKey,out _) && area.Anchor.Equals(new CrownCell(7,8+dy)) &&
                            area.Width==3 && area.Height==1 && poseKey==key,sprite+" previews exactly three cells on the shared graph");
                    }
                    finally{preview.Release();}
                    ResolveSweep(arena,sword,main,3);
                    var hit=arena.Events.First(e=>e.Kind=="攻击" && e.Actor==sword.Id);
                    Check(hit.AttackPoseGroup==key && arena.Events.Count(e=>e.Kind=="区域伤害" && e.Actor==sword.Id)==2,
                        sprite+" matches the three-cell sweep");
                    var battle=new CrownBattleComponent{State=arena};
                    battle.VisualUnits.Add(sword);battle.VisualUnits.Add(main);
                    var pose=CrownPresentation.SampleActionPose(battle,hit,sword,0);
                    Check(CrownPresentation.PoseAttack(battle,hit) && pose.Clip.Frames[pose.Frame].SpriteKey==sprite &&
                        ResourceApi.LoadSprite(sprite)!=null && CrownPresentation.SampleActionPose(battle,hit,sword,2).Clip.Kind==CrownAnimationKind.Idle,
                        sprite+" plays as an attack then returns to idle");
                    var normal=hit;normal.AttackPoseGroup=null;
                    var fallback=CrownAnimationRules.Action(battle,normal,sword);
                    foreach(string invalid in new[]{"MissingKey","Fatigue","Move"})
                    {
                        var other=hit;other.AttackPoseGroup=invalid;
                        Check(CrownAnimationRules.Action(battle,other,sword)==fallback,sprite+" falls back for "+invalid);
                    }
                    battle.Animations.Clear();
                }
                CheckSergeantSweep(false,-1,"SweepUp","Crown_Werewolf_SwordSergeant_Forged_PrimaryB");
                CheckSergeantSweep(false,1,"SweepDown","Crown_Werewolf_SwordSergeant_Forged_SweepDown");
                CheckSergeantSweep(true,-1,"SweepUp","sword-sergeant-wolf-sweep-up");
                CheckSergeantSweep(true,1,"SweepDown","sword-sergeant-wolf-sweep-down");

                var edge=State();var edgeActor=Unit(edge,"Northern_HalfMammoth",0,0,2);var edgeTarget=Unit(edge,"Shared_Priest",1,0,0);
                var edgeAttack=CrownAttackData.Acquire(edge,edgeActor,edgeTarget,weapon.Id);
                try
                {
                    Check(edgeAttack.Directional.TryResolve(CrownBoardRules.Footprint(edgeActor),CrownBoardRules.Footprint(edgeTarget),
                        out var edgeArea,out _,out _) && Enumerable.Range(0,4).Select(edgeArea.CellAt).Count(edge.ActiveMap.InBounds)==3,
                        "a map-edge sweep retains the footprint span with three in-bounds preview cells");
                    var rectangle=new CrownUnitFootprint(new CrownCell(5,7),3,2);
                    Check(edgeAttack.Directional.TryResolve(rectangle,new CrownUnitFootprint(new CrownCell(6,5)),
                        out var above,out _,out _) && above.Anchor.Equals(new CrownCell(4,5)) && above.Width==5 && above.Height==1,
                        "vertical sweep extends one cell past each end of a three-cell edge");
                    Check(edgeAttack.Directional.TryResolve(rectangle,new CrownUnitFootprint(new CrownCell(8,7)),
                        out var right,out _,out _) && right.Anchor.Equals(new CrownCell(8,8)) && right.Width==1 && right.Height==4,
                        "horizontal sweep extends one cell past each end of a two-cell edge");
                }
                finally{edgeAttack.Release();}

                var counter=State();var counterActor=Unit(counter,"Northern_HalfMammoth",0,3,4);var counterPrimary=Unit(counter,"Shared_Priest",1,5,4);
                var counterNeighbor=Unit(counter,"Shared_Priest",1,5,5);int counterHp=counterNeighbor.Hp;
                Check(CrownBoardRules.UnitData(counterActor).CounterDamageReduction==50,"newly born mammoth gets the existing counterattack penalty");
                ResolveSweep(counter,counterActor,counterPrimary,2,counterHit:true);
                Check(counterHp-counterNeighbor.Hp==20,"counterattack splash uses the reduced outgoing pre-mitigation base");

                var critical=State();var criticalActor=Unit(critical,"Northern_HalfMammoth",0,3,4);var criticalPrimary=Unit(critical,"Shared_Priest",1,5,4);criticalPrimary.TemporaryArmor=100;
                var criticalNeighbor=Unit(critical,"Shared_Priest",1,5,5);criticalNeighbor.Hp=100;int criticalHp=criticalNeighbor.Hp;
                var criticalSkill=DataApi.GetData<CrownSkillCsvData>("karl-devastate");var savedBlackboard=criticalSkill.PassiveBlackboard;
                try
                {
                    if(!TaskBlackboardInjection.TryParse("Event,int,11;EffectTask,string,CrownDamageCritical;Probability,double,1;Multiplier,double,1.5",out var forced,out var error))throw new InvalidOperationException(error);
                    criticalSkill.PassiveBlackboard=forced;CrownSkillRules.Grant(criticalActor,criticalSkill.Id);
                    var criticalProbe=new CrownBattleState{RandomState=critical.RandomState};CrownCombatRules.RollDamage(criticalProbe,40,40);CrownCombatRules.NextRandom(criticalProbe,1000000);
                    Strike(critical,criticalActor,criticalPrimary);
                    Check(criticalHp-criticalNeighbor.Hp==60 && critical.RandomState==criticalProbe.RandomState,"splash carries primary empowerment once without independently rolling another critical");
                }
                finally{criticalSkill.PassiveBlackboard=savedBlackboard;}

                var shield=State();var shieldActor=Unit(shield,"Northern_HalfMammoth",0,3,4);var shieldPrimary=Unit(shield,"Shared_Priest",1,5,4);
                var protectedUnit=Unit(shield,"Shared_Priest",1,5,5);protectedUnit.Hp=100;protectedUnit.TemporaryShield=5;protectedUnit.Shield=3;int protectedHp=protectedUnit.Hp;
                Strike(shield,shieldActor,shieldPrimary);
                Check(protectedUnit.TemporaryShield==0 && protectedUnit.Shield==0 && protectedHp-protectedUnit.Hp==32,"splash follows ordinary temporary shield, shield and HP absorption");
                int count=shield.Events.Count(e=>e.Kind=="区域伤害");
                CrownCombatRules.ApplyEffectDamage(shield,shieldActor.Id,0,protectedUnit,1,"verification-effect",ECrownAttackTag.Physical);
                Check(shield.Events.Count(e=>e.Kind=="区域伤害")==count+1,"fixed secondary effects do not recursively trigger splash");

                weapon.Strikes=2;
                var multiple=State();var multiActor=Unit(multiple,"Northern_HalfMammoth",0,3,4);var multiPrimary=Unit(multiple,"Shared_Priest",1,5,4);multiPrimary.TemporaryArmor=100;
                var multiNeighbor=Unit(multiple,"Northern_PolarBear",1,5,6);
                int multiNeighborId=multiNeighbor.Id;
                ResolveSweep(multiple,multiActor,multiPrimary,2,strikes:2);
                Check(multiple.Events.Count(e=>e.Kind=="区域伤害" && e.Actor==multiActor.Id && e.Target==multiNeighborId)==2,"each strike of a multiple-hit ordinary attack splashes exactly once");
                weapon.Strikes=1;

                var deaths=State();var killer=Unit(deaths,"Northern_HalfMammoth",0,3,4);var victim=Unit(deaths,"Shared_Priest",1,5,4);victim.Hp=1;
                var collateral=Unit(deaths,"Shared_Priest",1,5,5);collateral.Hp=1;int victimId=victim.Id,collateralId=collateral.Id;
                ResolveSweep(deaths,killer,victim,2);
                Check(deaths.Units.All(u=>u.Id!=victimId && u.Id!=collateralId) && deaths.Armies[1].Info.Lost==2 && deaths.PendingAttackDeaths.Count==0,
                    "lethal primary and splash hits share ordinary loss and deferred death settlement");
                var recycled=ObjectPool<CrownDamageEvent>.Alloc();recycled.PreMitigationAmount=123;recycled.CollectToPool();recycled=ObjectPool<CrownDamageEvent>.Alloc();
                try{Check(recycled.PreMitigationAmount==0,"pooled damage events clear the borrowed pre-mitigation amount");}finally{recycled.CollectToPool();}
                Directory.CreateDirectory("AutoDoc/Temp/MammothSplash");string report=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/MammothSplash/verification.txt",report);return report;
            }
            finally
            {
                weapon.DamageMin=oldMin;weapon.DamageMax=oldMax;weapon.Strikes=oldStrikes;
                foreach(var state in states)ReleaseState(state);
            }
        }
    }
}
