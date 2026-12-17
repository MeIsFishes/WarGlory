using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Exercises real attack groups on isolated battles, without entering Play Mode.</summary>
    public static class CrownFatigueVerification
    {
        public static async System.Threading.Tasks.Task<string> RunAnimationRouting()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            var map=new CrownMapDefinition{Id="fatigue-routing",Width=12,Height=12};
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=71231,
                Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
            var battle=ObjectPool<CrownBattleComponent>.Alloc();battle.State=state;
            battle.AnnouncedTurnPlayer=0;battle.AnnouncedOwnTurn=1;
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();GameObject root=null;CrownUnitController controller=null;
            try
            {
                var actor=CrownEconomyRules.AddUnit(state,"Republic_Assassin",0,new CrownCell(4,5),false);
                var target=CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(5,5),false);
                foreach(var unit in state.Units)CrownTemporaryShieldRules.Add(state,unit,10000,"verification");
                Check(CrownAnimationRules.IdleGroup(target)=="Idle","fresh unit selects normal idle");
                for(int i=0;i<2;i++){actor.Acted=false;target.FacingLeft=true;CrownCombatRules.Resolve(state,actor,target,target.Cell,false,"Republic_Assassin_Daggers");}
                state.Events.Clear();actor.Acted=false;target.FacingLeft=true;
                CrownPresentation.Capture(battle);
                Check(CrownCombatRules.Resolve(state,actor,target,target.Cell,false,"Republic_Assassin_Daggers"),"third real attack group resolves");
                CrownPresentation.RecordFrame(state,default);
                state.Phase=CrownPhase.Presenting;state.PhaseAfterPresentation=CrownPhase.Ready;
                Check(CrownAnimationRules.IdleGroup(target)=="Fatigue","authoritative third-round state selects fatigue mapping");
                var visual=battle.VisualUnits.Single(u=>u.Id==target.Id);
                Check(!CrownBuffRules.IsFatigued(visual) && CrownAnimationRules.IdleGroup(visual)=="Idle","third-round presentation snapshot retains pre-round idle");
                CrownPresentation.Tick(battle,.05f,false);
                Check(CrownAnimationRules.IdleGroup(visual)=="Idle","fatigue idle does not appear before third combo finishes");
                uint random=state.RandomState;int hp=target.Hp;
                for(int tick=0;tick<200 && battle.VisualSnapshot;tick++)CrownPresentation.Tick(battle,.1f,false);
                Check(!battle.VisualSnapshot && state.Phase==CrownPhase.Ready,"normal presentation playback completes and releases snapshot");
                Check(state.RandomState==random && target.Hp==hp && CrownAnimationRules.IdleGroup(target)=="Fatigue","playback keeps committed fatigue and never resolves combat again");

                root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                var view=root.GetComponent<CrownUnitView>();controller=root.AddComponent<CrownUnitController>();controller.SetView(view);controller.Bind();
                controller.Paint(ResourceApi.LoadSprite(CrownBoardRules.UnitData(target).PortraitKey),0);controller.UnitStatus(target,false);
                await controller.PrepareIdleAnimationAsync();controller.Breathe(0,false,target);
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var clipField=typeof(CrownUnitController).GetField("breathingClip",flags);var frameField=typeof(CrownUnitController).GetField("breathingFrame",flags);
                CrownAnimationData Clip()=>(CrownAnimationData)clipField.GetValue(controller);
                int Frame()=>(int)frameField.GetValue(controller);
                Check(Clip()?.Id=="Empire_Spearman_Fatigue" && Frame()==0,"production controller prepares and draws fatigue frame A");
                controller.Breathe(.81f,false,target);
                Check(Frame()==1 && Clip().Frames[Frame()].SpriteKey=="Crown_IMP_SPR_Fatigue_02","production idle clock advances to distinct fatigue frame B");
                controller.Breathe(.8f,false,target);Check(Frame()==0,"production idle clock loops back to frame A");
                controller.Breathe(.3f,true,target);controller.Breathe(0,false,target);
                Check(Clip()?.Id=="Empire_Spearman_Fatigue" && Frame()==0,"action interruption resumes the authored fatigue idle");
                string model=CrownBoardRules.UnitData(target).VisualId;var entry=state.Events.First(e=>e.Target==target.Id && e.HasDamageRoll);
                var recovery=battle.Animations.Event(battle,CrownAnimationRules.IdleGroup(target),model,entry);
                Check(recovery.Id=="Empire_Spearman_Fatigue","reaction recovery resolves through the same fatigue request group");
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnStarted,player:1);
                controller.UnitStatus(target,false);await controller.PrepareIdleAnimationAsync();controller.Breathe(0,false,target);
                Check(CrownAnimationRules.IdleGroup(target)=="Idle" && Clip()?.Id=="Empire_Spearman_Idle","owner-turn recovery replaces fatigue resources with normal idle");
                target.Hp=0;Check(CrownAnimationRules.IdleGroup(target)=="Idle","dead unit never requests fatigue idle");
                controller.UnitStatus(null,false);Check(clipField.GetValue(controller)==null,"hiding the unit releases idle animation references");
                var catalogArcher=CrownEconomyRules.AddUnit(state,"Empire_Archer",0,new CrownCell(6,8),false);
                CrownTemporaryShieldRules.Add(state,catalogArcher,10000,"verification");
                foreach(var modelRow in DataApi.GetEnumerator<CrownUnitModelCsvData>().ToArray())
                {
                    var requiredUpgrades=modelRow.Blackboard.Entries.Where(f=>f.Key=="Upgrade").SelectMany(f=>f.StringValue.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries)).ToArray();
                    int requiredLevel=Math.Max(1,(int)modelRow.Blackboard.Entries.Where(f=>f.Key=="MinimumLevel").Select(f=>f.DoubleValue).DefaultIfEmpty(1).Max());
                    var startup=CrownHeroRules.Definition(modelRow.UnitId)==null?null:new CrownUnitStartupData{HeroLevel=requiredLevel,HeroUpgradeIds=requiredUpgrades};
                    var subject=CrownEconomyRules.AddUnit(state,modelRow.UnitId,1,new CrownCell(8,8),false,startup:startup);
                    if(DataApi.GetData<CrownUnitCsvData>(modelRow.UnitId).IsSummon)
                    {
                        string summonState=modelRow.Blackboard.Entries.Where(f=>f.Key=="State").Select(f=>f.StringValue).FirstOrDefault();
                        subject.Summon=new CrownSummonState{Completed=summonState=="Completed"};
                        subject.Summon.InheritedUpgrades.AddRange(requiredUpgrades);
                    }
                    var technologies=state.Armies[subject.Owner].Progression.CompletedTechnologies;
                    var previousTechnologies=technologies.ToArray();
                    try
                    {
                        foreach(var fact in modelRow.Blackboard.Entries)
                        {
                            if(fact.Key=="Technology" && !string.IsNullOrEmpty(fact.StringValue) && !technologies.Contains(fact.StringValue))technologies.Add(fact.StringValue);
                            if(fact.Key=="MinimumLevel")subject.HeroLevel=Math.Max(subject.HeroLevel,(int)fact.DoubleValue);
                        }
                        CrownAttributeRules.Bind(state,subject);
                        Check(CrownUnitModelRules.Select(subject.UnitId,state.Armies[subject.Owner],subject).Id==modelRow.Id,"fixture selects configured model through production conditions: "+modelRow.Id);
                        CrownTemporaryShieldRules.Add(state,subject,10000,"verification");
                        for(int i=0;i<3;i++)
                        {
                            catalogArcher.Acted=false;subject.FacingLeft=true;
                            if(!CrownCombatRules.Resolve(state,catalogArcher,subject,subject.Cell,false,"Empire_Archer_PrimaryAttack"))throw new InvalidOperationException("Catalog shot failed: "+modelRow.Id);
                        }
                        controller.Paint(ResourceApi.LoadSprite(CrownBoardRules.UnitData(subject).PortraitKey),0);controller.UnitStatus(subject,false);await controller.PrepareIdleAnimationAsync();controller.Breathe(0,false,subject);
                        if(CrownBuffRules.IsFatigueImmune(subject))
                        {
                            Check(CrownBuffRules.ReceivedAttackRounds(subject)==0 && !CrownBuffRules.IsFatigued(subject),"construct model ignores received attack rounds: "+modelRow.Id);
                            Check(string.IsNullOrEmpty(modelRow.Group("Fatigue",true)) && CrownAnimationRules.IdleGroup(subject)=="Idle" && Clip().GroupId==modelRow.IdleGroup,"construct model draws ordinary idle without fatigue mapping: "+modelRow.Id);
                            controller.Breathe(.01f,true,subject);controller.Breathe(0,false,subject);
                            var constructHit=state.Events.Last(e=>e.Target==subject.Id && e.HasDamageRoll);
                            var constructRecovery=battle.Animations.Event(battle,CrownAnimationRules.IdleGroup(subject),modelRow.Id,constructHit);
                            Check(Clip().GroupId==modelRow.IdleGroup && constructRecovery.GroupId==modelRow.IdleGroup,"construct action and reaction recover to ordinary idle: "+modelRow.Id);
                            continue;
                        }
                        Check(CrownAnimationRules.IdleGroup(subject)=="Fatigue" && Clip().GroupId==modelRow.Group("Fatigue"),"configured model draws its own fatigue bank: "+modelRow.Id);
                        string first=Clip().Frames[Frame()].SpriteKey;controller.Breathe(Clip().IdleFrameInterval.y+.01f,false,subject);
                        Check(Frame()==1 && Clip().Frames[Frame()].SpriteKey!=first,"configured model advances to distinct fatigue B: "+modelRow.Id);
                        controller.Breathe(.01f,true,subject);controller.Breathe(0,false,subject);
                        Check(Clip().GroupId==modelRow.Group("Fatigue") && Frame()==0,"configured model resumes fatigue after action interruption: "+modelRow.Id);
                        var hit=state.Events.Last(e=>e.Target==subject.Id && e.HasDamageRoll);
                        var reactionRecovery=battle.Animations.Event(battle,CrownAnimationRules.IdleGroup(subject),modelRow.Id,hit);
                        Check(reactionRecovery.GroupId==modelRow.Group("Fatigue"),"configured model reaction recovery uses its fatigue bank: "+modelRow.Id);
                        if(!string.IsNullOrEmpty(modelRow.MoveVisualId))
                        {
                            long operation=CrownMovementPresentation.Begin(subject);
                            try
                            {
                                var moving=CrownAnimationRules.Movement(subject);
                                Check(CrownMovementPresentation.UsesMovementModel(subject) && moving.VisualId==modelRow.MoveVisualId,"fatigued unit activates its configured moving model: "+modelRow.Id);
                                using var resources=new FrameAnimationResourceScope();await resources.PrepareAsync(moving);var prepared=resources.Get(moving);
                                for(int frame=0;frame<prepared.FrameCount;frame++)controller.Pose(prepared.SpriteAt(frame),prepared.Sequence.Frames[frame],false);
                                Check(prepared.FrameCount==4 && view.Unit.sprite==prepared.SpriteAt(3),"production controller draws prepared caravan movement cycle: "+modelRow.Id);
                            }
                            finally{CrownMovementPresentation.End(subject,operation);}
                            controller.UnitStatus(subject,false);await controller.PrepareIdleAnimationAsync();controller.Breathe(0,false,subject);
                            Check(!CrownMovementPresentation.UsesMovementModel(subject) && CrownBuffRules.IsFatigued(subject) && Clip().GroupId==modelRow.Group("Fatigue"),"movement end restores the same fatigued person: "+modelRow.Id);
                        }
                        CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnStarted,player:1);controller.UnitStatus(subject,false);await controller.PrepareIdleAnimationAsync();controller.Breathe(0,false,subject);
                        Check(Clip().GroupId==modelRow.IdleGroup,"configured model restores its normal idle: "+modelRow.Id);
                    }
                    finally{controller.UnitStatus(null,false);technologies.Clear();technologies.AddRange(previousTechnologies);state.RemoveUnitAt(state.Units.IndexOf(subject));subject.CollectToPool();}
                }
                CrownUnitModelRules.ValidateCatalog();Check(true,"all model mappings and configured fatigue double frames validate");
                string report=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/2026-11-08-Fatigue-AnimationRouting-verification.txt",report);return report;
            }
            finally
            {
                if(controller!=null)controller.UnitStatus(null,false);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                CrownPresentation.ClearAllSnapshots(battle);battle.State=null;battle.CollectToPool();
                foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
            }
        }

        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();var states=new List<CrownBattleState>();
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="fatigue-verification",Width=16,Height=16};
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(s);return s;
            }
            CrownUnitState Unit(CrownBattleState s,string id,int owner,int x,int y)
            {
                var u=CrownEconomyRules.AddUnit(s,id,owner,new CrownCell(x,y),false);
                CrownAttributeRules.SetTemporary(u,new CrownAttributeSource{Id="verification:survive",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=10000,Multiplier=1}}});
                u.Hp=CrownBoardRules.UnitData(u).Hp;
                CrownTemporaryShieldRules.Add(s,u,10000,"verification");return u;
            }
            try
            {
                var s=State();var actor=Unit(s,"Republic_Assassin",0,4,5);var target=Unit(s,"Empire_Spearman",1,5,5);
                target.FacingLeft=true;string attack="Republic_Assassin_Daggers";
                s.AttackPreviewCache=ObjectPool<CrownAttackDataCache>.Alloc();s.AttackPreviewCache.Select(actor.Id);
                var cached=CrownAttackData.Acquire(s,actor,target,attack,false);
                Check(cached.RollInfo.Mode==CrownAttackRollMode.Normal,"fresh target starts without fatigue advantage");
                for(int round=1;round<=4;round++)
                {
                    actor.Acted=false;target.FacingLeft=true;
                    string before=JsonUtility.ToJson(s);uint rng=s.RandomState;
                    var forecast=CrownCombatRules.Preview(s,actor,actor.Cell,target,new List<CrownCell>(),attack);
                    Check(forecast.Error==null && forecast.Hits.Count(h=>h.Actor==actor.Id)==2,"preview includes both strikes in round "+round);
                    Check(forecast.Hits.Where(h=>h.Actor==actor.Id).All(h=>h.AdvantageLayers==(round==4?1:0)),"preview fatigue boundary in round "+round);
                    Check(JsonUtility.ToJson(s)==before && s.RandomState==rng,"preview preserves live serialized state and RNG in round "+round);
                    int start=s.Events.Count;
                    Check(CrownCombatRules.Resolve(s,actor,target,target.Cell,false,attack),"real attack group resolves in round "+round);
                    var hits=s.Events.Skip(start).Where(e=>e.Actor==actor.Id && e.HasDamageRoll).ToArray();
                    Check(hits.Length==2 && hits.All(e=>e.AdvantageLayers==(round==4?1:0)),"third whole double strike remains normal; fourth gains advantage: "+round);
                    Check(CrownBuffRules.ReceivedAttackRounds(target)==Math.Min(3,round),"double strike counts once in round "+round);
                    Check(CrownBuffRules.ReceivedAttackRounds(actor)==Math.Min(3,round),"counterattack counts as a separate received round "+round);
                    Check(target.Hp==CrownBoardRules.UnitData(target).Hp && hits.All(e=>e.HpLoss==0),"temporary shield absorbs HP damage without suppressing fatigue count "+round);
                }
                Check(CrownBuffRules.IsFatigued(target) && target.AttributeSources.Count(x=>x.Id==CrownBuffRules.FatigueSourceId)==1,"fatigue contributes exactly one incoming source after repeated rounds");
                var refreshed=CrownAttackData.Acquire(s,actor,target,attack,false);
                Check(ReferenceEquals(cached,refreshed) && refreshed.RollInfo.Advantage==1,"cached preview refreshes fatigue with unchanged HP, shield and battle revision");
                Check(refreshed.Factors.Any(f=>f.SourceId==CrownBuffRules.FatigueSourceId && f.SourceLocKey==CrownBuffRules.FatigueSourceId),"advantage explanation identifies fatigue");
                CrownAttributeRules.SetTemporary(actor,new CrownAttributeSource{Id="verification:disadvantage",RollRules=new[]{new CrownAttackRollModifier{Disadvantage=1}}});
                var balanced=CrownAttackData.Acquire(s,actor,target,attack);
                Check(balanced.RollInfo.Advantage==1 && balanced.RollInfo.Disadvantage==1 && balanced.RollInfo.Mode==CrownAttackRollMode.Normal,"fatigue uses existing advantage/disadvantage cancellation");
                CrownAttributeRules.RemoveTemporary(actor,"verification:disadvantage");

                CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnStarted,player:0);
                Check(!CrownBuffRules.IsFatigued(actor) && CrownBuffRules.ReceivedAttackRounds(actor)==0 && CrownBuffRules.IsFatigued(target),"owner turn clears only that owner's fatigue and counts");
                CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnStarted,player:-1);
                Check(CrownBuffRules.IsFatigued(target),"neutral/global-round boundary does not clear another owner's fatigue");
                s.CurrentPlayer=1;CrownEconomyRules.BeginTurn(s);
                Check(CrownBuffRules.ReceivedAttackRounds(target)==0 && !target.AttributeSources.Any(x=>x.Id==CrownBuffRules.FatigueSourceId),"target owner turn clears fatigue source and count");
                Check(CrownAttackData.Acquire(s,actor,target,attack,false).RollInfo.Advantage==0,"cached preview drops cleared fatigue");

                actor.Acted=false;CrownCombatRules.Resolve(s,actor,target,target.Cell,false,attack);
                Check(CrownBuffRules.ReceivedAttackRounds(target)==1,"new owner cycle starts counting at one");
                var priest=Unit(s,"Shared_Priest",1,5,6);target.Hp--;
                int countBefore=CrownBuffRules.ReceivedAttackRounds(target);
                Check(CrownHealingRules.Resolve(s,priest,target)==null && CrownBuffRules.ReceivedAttackRounds(target)==countBefore,"healing never counts as an attack round");
                CrownCombatRules.ApplyEffectDamage(s,actor.Id,actor.Owner,target,1,"verification:environment",ECrownAttackTag.Magical);
                Check(CrownBuffRules.ReceivedAttackRounds(target)==countBefore,"environmental effect damage does not create an attack round");

                var scatter=State();var catapult=Unit(scatter,"Empire_Catapult",0,3,3);var wide=Unit(scatter,"Northern_HalfMammoth",1,6,6);var other=Unit(scatter,"Empire_Spearman",1,6,8);
                CrownSkillRules.Grant(catapult,"mammoth-splash");
                var cells=new[]{new CrownCell(6,6),new CrownCell(7,6),new CrownCell(6,8)};
                Check(CrownCombatRules.Resolve(scatter,catapult,null,new CrownCell(6,6),true,"Empire_Catapult_PrimaryAttack",true,cells),"directed area attack group resolves");
                Check(CrownBuffRules.ReceivedAttackRounds(wide)==1 && CrownBuffRules.ReceivedAttackRounds(other)==1 && CrownBuffRules.ReceivedAttackRounds(catapult)==0,"multi-cell target and multiple victims each count once per volley");

                var splashes=State();var doubleStriker=Unit(splashes,"Republic_Assassin",0,4,5);var primary=Unit(splashes,"Empire_Spearman",1,5,5);var secondary=Unit(splashes,"Empire_Spearman",1,5,6);
                // Daggers have no directional attack area. Exercise both hits with the radius-based melee passive.
                CrownSkillRules.Grant(doubleStriker,"grizzik-chain-blast");
                for(int round=1;round<=3;round++)
                {
                    doubleStriker.Acted=false;primary.FacingLeft=true;int start=splashes.Events.Count;
                    Check(CrownCombatRules.Resolve(splashes,doubleStriker,primary,primary.Cell,false,attack),"double-strike splash round resolves "+round);
                    Check(splashes.Events.Skip(start).Count(e=>e.Kind=="区域伤害" && e.Target==secondary.Id)==2,"both strikes independently splash the same secondary target "+round);
                    Check(CrownBuffRules.ReceivedAttackRounds(secondary)==round && CrownBuffRules.IsFatigued(secondary)==(round==3),"repeated splash counts once and fatigues only after the whole third round "+round);
                }

                var skillState=State();var mammoth=Unit(skillState,"Northern_HalfMammoth",0,6,6);var tossed=Unit(skillState,"Empire_Spearman",1,8,6);
                for(int round=1;round<=4;round++)
                {
                    tossed.Cell=new CrownCell(8,6);mammoth.Acted=false;mammoth.Sp=CrownBoardRules.UnitData(mammoth).SpMax;
                    int start=skillState.Events.Count;
                    string error=CrownSkillRules.Execute(skillState,new CrownAction{Kind=CrownActionKind.Skill,SkillId="northern-horn-toss",Unit=mammoth.Id,Player=0,Target=tossed.Id,Destination=tossed.Cell,Revision=skillState.Revision});
                    Check(error==null,"standalone skill impact executes through horn toss round "+round+": "+error);
                    var hit=skillState.Events.Skip(start).Single(e=>e.HasDamageRoll && e.Target==tossed.Id);
                    Check(CrownBuffRules.ReceivedAttackRounds(tossed)==Math.Min(3,round) && hit.AdvantageLayers==(round==4?1:0),"standalone skill impact observes complete-round fatigue boundary "+round);
                }

                foreach(var definition in DataApi.GetEnumerator<CrownUnitCsvData>().ToArray())
                {
                    var catalog=State();var archer=Unit(catalog,"Empire_Archer",0,3,3);var subject=Unit(catalog,definition.Id,1,5,3);
                    bool granted=definition.SkillIds.Contains("construct");
                    bool construct=granted || (definition.Tags&ECrownUnitTag.Construct)!=0;
                    Check(CrownBuffRules.IsFatigueImmune(subject)==construct,"CSV innate construct identity: "+definition.Id);
                    for(int round=0;round<(construct?4:3);round++)
                    {
                        archer.Acted=false;subject.FacingLeft=true;
                        if(!CrownCombatRules.Resolve(catalog,archer,subject,subject.Cell,false,"Empire_Archer_PrimaryAttack"))throw new InvalidOperationException("Catalog shot failed: "+definition.Id);
                        if(construct)Check(CrownBuffRules.ReceivedAttackRounds(subject)==0 && !CrownBuffRules.IsFatigued(subject) && !subject.AttributeSources.Any(x=>x.Id==CrownBuffRules.FatigueSourceId),"construct never counts or gains fatigue after real round "+(round+1)+": "+definition.Id);
                    }
                    Check(construct?!CrownBuffRules.IsFatigued(subject):CrownBuffRules.IsFatigued(subject) && subject.AttributeSources.Count(x=>x.Id==CrownBuffRules.FatigueSourceId)==1,"generic fatigue respects unit identity "+definition.Id);
                    if(construct)
                    {
                        Check(subject.Skills.Count(x=>x.Id=="construct")==(granted?1:0) && subject.AttributeSources.Count(x=>x.Id=="skill:construct")==(granted?1:0),"construct passive is only mounted when granted: "+definition.Id);
                        Check(CrownAnimationRules.IdleGroup(subject)=="Idle","construct stays in ordinary idle: "+definition.Id);
                        archer.Acted=false;
                        string constructBefore=JsonUtility.ToJson(catalog);uint constructRng=catalog.RandomState;
                        var constructForecast=CrownCombatRules.Preview(catalog,archer,archer.Cell,subject,new List<CrownCell>(),"Empire_Archer_PrimaryAttack");
                        Check(constructForecast.Error==null && constructForecast.Hits.Any(h=>h.Actor==archer.Id) && constructForecast.Hits.Where(h=>h.Actor==archer.Id).All(h=>h.AdvantageLayers==0),"construct preview has no fatigue advantage after four rounds: "+definition.Id);
                        Check(JsonUtility.ToJson(catalog)==constructBefore && catalog.RandomState==constructRng,"construct preview preserves live state and RNG: "+definition.Id);
                    }
                }

                var grantState=State();var grantActor=Unit(grantState,"Empire_Archer",0,3,3);var late=Unit(grantState,"Empire_Spearman",1,5,3);
                for(int i=0;i<3;i++){grantActor.Acted=false;CrownCombatRules.Resolve(grantState,grantActor,late,late.Cell,false,"Empire_Archer_PrimaryAttack");}
                Check(CrownBuffRules.IsFatigued(late),"late grant fixture begins fatigued");
                var constructSkill=DataApi.GetData<CrownSkillCsvData>("construct");
                grantState.CurrentPlayer=late.Owner;
                Check(constructSkill.IsPassive && CrownSkillRules.AvailabilityProblem(grantState,late,constructSkill)!=null,"construct cannot be cast as an active skill");
                CrownSkillRules.Grant(late,"construct");CrownSkillRules.Grant(late,"construct");
                Check(CrownBuffRules.IsFatigueImmune(late) && CrownBuffRules.ReceivedAttackRounds(late)==0 && !late.Buffs.Any(b=>b.Kind==CrownBuffKind.Fatigue) && !late.AttributeSources.Any(x=>x.Id==CrownBuffRules.FatigueSourceId),"late construct grant clears old fatigue and advantage source");
                Check(late.Skills.Count(x=>x.Id=="construct")==1 && late.AttributeSources.Count(x=>x.Id=="skill:construct")==1,"repeated construct grant is idempotent");
                var retired=ObjectPool<CrownUnitState>.Alloc();
                retired.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.Fatigue,SourceId=CrownBuffRules.FatigueSourceId,ReceivedAttackRounds=3});
                retired.AttributeSources.Add(new CrownAttributeSource{Id=CrownBuffRules.FatigueSourceId});retired.CollectToPool();
                var pooled=ObjectPool<CrownUnitState>.Alloc();
                try{Check(CrownBuffRules.ReceivedAttackRounds(pooled)==0 && !pooled.AttributeSources.Any(x=>x.Id==CrownBuffRules.FatigueSourceId),"unit pool clears stored fatigue and source");}finally{pooled.CollectToPool();}
                string report=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/2026-11-08-Fatigue-Mechanic-verification.txt",report);return report;
            }
            finally
            {
                foreach(var state in states)
                {
                    state.AttackPreviewCache?.CollectToPool();state.AttackPreviewCache=null;
                    foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();
                }
            }
        }
    }
}
