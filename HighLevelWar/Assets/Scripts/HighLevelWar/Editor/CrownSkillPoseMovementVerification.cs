using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownSkillPoseMovementVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);}
            CrownSummonRules.ValidateCatalog();CrownHeroRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();
            Check(true,"catalogs and passive Describe validate without subscriptions");
            var bank=DataApi.GetData<CrownAnimationData>("Republic_Will_Caravan_Movement");
            Check(bank.Frames.Length==4 && bank.Frames.Select(f=>f.SpriteKey).Distinct().Count()==4 && Mathf.Abs(bank.Duration-1.2f)<.00001f,"caravan contains four distinct complete wheel-phase poses within the original cycle");
            for(int level=1;level<=5;level++)
            {
                foreach(string action in new[]{"SecondWind","ActionSurge","FlyingHammer"})
                {
                    var id=(action=="FlyingHammer"?"Republic_Will":"Empire_Karl")+"_Level"+level+"_"+action;
                    var clip=DataApi.GetData<CrownAnimationData>(id);clip.Validate();
                    Check(clip.Frames.Length==1 && clip.Action.ContactTime==0,id+" has one immediate effect/release pose");
                    Check(clip.Frames[0].SpriteKey.EndsWith(action=="FlyingHammer"?"_08":"_Rigid_SecondWind"),id+" uses selected authored pose");
                    if(action=="FlyingHammer")
                    {
                        Check(clip.ActionSettings.ReturnProjectile && clip.ActionSettings.ProjectileKey.EndsWith("_L"+level),id+" preserves returning tool and equipment tier");
                    }
                }
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="pose-movement-verification",Width=12,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}},
                    Intel=new[]{new CrownIntel(),new CrownIntel()}};
                var state=battle.State;
                battle.AnnouncedTurnPlayer=state.CurrentPlayer;battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                try
                {
                    CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(10,10),false);
                    var owner=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(2,2),false,
                        startup:new CrownUnitStartupData{HeroLevel=level,HeroUpgradeIds=new[]{"WILL-CARAVAN"}});
                    Check(owner.Skills.Count(s=>s.Id=="will-caravan")==1,"level "+level+" upgrade grants owned movement listener");
                    CrownSkillRules.Grant(owner,"will-caravan");
                    Check(owner.Skills.Count(s=>s.Id=="will-caravan")==1,"duplicate upgrade grant preserves one owned passive");
                    uint random=state.RandomState;
                    Check(!CrownMovementPresentation.UsesMovementModel(owner) && CrownUnitModelRules.MovementPoses(owner).UnitId=="Republic_Will_Level"+level,"stopped unit resolves current tier body");
                    long first=CrownMovementPresentation.Begin(owner);
                    Check(CrownMovementPresentation.UsesMovementModel(owner) && CrownUnitModelRules.MovementPoses(owner).UnitId=="Republic_Will_Caravan","start event activates configured movement model");
                    Check(CrownAnimationRules.Movement(owner)==bank,"Task output routes the fixed caravan pair");
                    long second=CrownMovementPresentation.Begin(owner);CrownMovementPresentation.End(owner,first);
                    Check(CrownMovementPresentation.UsesMovementModel(owner),"stale completion cannot clear newer operation");
                    var plain=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(2,4),false,startup:new CrownUnitStartupData{HeroLevel=level});
                    long parallel=CrownMovementPresentation.Begin(plain);
                    Check(!CrownMovementPresentation.UsesMovementModel(plain) && CrownAnimationRules.Movement(plain)!=bank,"unit without upgrade retains normal movement");
                    CrownMovementPresentation.End(plain,parallel);
                    plain.HeroUpgradePoints=1;
                    CrownPresentation.Capture(battle);
                    string purchase=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,Revision=state.Revision,Unit=plain.Id,HeroUpgradeId="WILL-CARAVAN"});
                    Check(purchase==null && plain.Skills.Count(s=>s.Id=="will-caravan")==1,"real upgrade purchase grants the listener");
                    CrownPresentation.RevealParticipants(battle);CrownPresentation.Tick(battle,100,1,true);
                    var restored=JsonUtility.FromJson<CrownUnitState>(JsonUtility.ToJson(plain));
                    try
                    {
                        long replay=CrownMovementPresentation.Begin(restored);
                        Check(CrownMovementPresentation.UsesMovementModel(restored),"restored skill identity rebuilds the nonserialized movement listener");
                        CrownMovementPresentation.End(restored,replay);
                    }
                    finally{restored.CollectToPool();}
                    var late=ObjectPool<CrownUnitState>.Alloc();late.UnitId="Republic_Will";late.HeroLevel=level;late.Hp=10;late.HeroUpgrades.Add("WILL-CARAVAN");
                    try
                    {
                        long operation=CrownMovementPresentation.Begin(late);
                        Check(!CrownMovementPresentation.UsesMovementModel(late) && CrownAnimationRules.Movement(late)!=bank,"configured model does not activate without its Task output");
                        CrownSkillRules.Grant(late,"will-caravan");
                        Check(CrownMovementPresentation.UsesMovementModel(late) && CrownAnimationRules.Movement(late)==bank,"late listener mount synchronizes active operation");
                        CrownMovementPresentation.End(late,operation);
                    }
                    finally{late.CollectToPool();}
                    Check(!CrownMovementPresentation.UsesMovementModel(late),"recycle retracts its model output");
                    Check(CrownMovementPresentation.UsesMovementModel(owner),"another upgraded unit finishing does not clear this unit model");
                    CrownMovementPresentation.End(owner,second);
                    Check(!CrownMovementPresentation.UsesMovementModel(owner) && CrownUnitModelRules.MovementPoses(owner).UnitId=="Republic_Will_Level"+level,"end event restores current level without cached old model");
                    var path=new List<CrownCell>{new CrownCell(3,2),new CrownCell(4,2),new CrownCell(5,2)};
                    var order=new CrownAction{Kind=CrownActionKind.Wait,Unit=owner.Id,Player=0,Revision=state.Revision,Destination=path[path.Count-1],Path=path};
                    Check(CrownMovementRules.TryStart(battle,order),"real movement starts level "+level);
                    Check(CrownMovementPresentation.UsesMovementModel(owner),"real start delivers model listener event");
                    CrownMovementRules.Tick(battle,.01f);
                    Check(battle.Movements.Single().Animation==bank,"real movement prepares Task-selected caravan pose");
                    var moving=battle.Movements.Single();float before=moving.Time;
                    var parallelPath=new List<CrownCell>{new CrownCell(3,4),new CrownCell(4,4),new CrownCell(5,4)};
                    Check(CrownMovementRules.TryStart(battle,new CrownAction{Kind=CrownActionKind.Wait,Unit=plain.Id,Player=0,
                        Revision=state.Revision,Destination=parallelPath[parallelPath.Count-1],Path=parallelPath}) && battle.Movements.Count==2,
                        "independent second movement starts during the first");
                    var otherMove=battle.Movements.Single(m=>m.Action.Unit==plain.Id);
                    CrownMovementRules.Tick(battle,0);CrownMovementRules.Tick(battle,-1);
                    Check(moving.Time==before && otherMove.Time==0,"zero and negative delta do not advance either movement");
                    battle.UiBlockers=1;CrownBattleSystem.TickCommands(battle,.8f);battle.UiBlockers=0;
                    Check(moving.Time==before,"modal pause freezes the existing movement clock");
                    CrownMovementRules.Tick(battle,.62f);
                    Check(CrownAnimationRules.MovementFrameAt(moving.Animation,moving.Time)==2 && moving.Distance>1,
                        "continuous movement crosses a cell and the .6 second frame boundary without resetting");
                    Check(CrownAnimationRules.MovementFrameAt(otherMove.Animation,otherMove.Time)==2 && Mathf.Abs(moving.Time-otherMove.Time-.01f)<.00001f,
                        "parallel movements retain independent starting phases on the same sampler");
                    plain.Hp=0;CrownMovementRules.Tick(battle,0);
                    Check(battle.Movements.Count==1 && !CrownMovementPresentation.UsesMovementModel(plain) && otherMove.Animation==null && otherMove.AnimationResources==null,
                        "death cancels only its own movement and releases the old bank");
                    CrownMovementPresentation.End(owner,moving.PresentationOperation);
                    float phase=moving.Time;CrownMovementRules.Tick(battle,0);
                    Check(moving.Time==phase && moving.Animation.VisualId=="Republic_Will_Level"+level && moving.SoundFrame==1,
                        "active model change releases old bank and preserves clock without replaying past cues");
                    CrownMovementRules.Tick(battle,10);
                    Check(battle.Movements.Count==0 && !CrownMovementPresentation.UsesMovementModel(owner),"real arrival restores body and releases movement");
                    Check(moving.Animation==null && moving.AnimationResources==null && moving.Time==0 && moving.SoundFrame==-1,
                        "flight collection releases resources and resets phase and event cursor");
                    Check(state.RandomState==random,"presentation model switching never consumes battle RNG");
                    state.Phase=CrownPhase.Ready;state.Events.Clear();CrownPresentation.Capture(battle);
                    state.Events.Add(new CrownBattleEvent{Kind="移动",Actor=owner.Id,Target=owner.Id,Cell=new CrownCell(6,2)});
                    state.Events.Add(new CrownBattleEvent{Kind="移动",Actor=owner.Id,Target=owner.Id,Cell=new CrownCell(7,2)});
                    state.Phase=CrownPhase.Presenting;
                    battle.PresentationIndex=0;CrownPresentation.RevealParticipants(battle);
                    var visual=battle.VisualUnits.Single(u=>u.Id==owner.Id);
                    Check(CrownMovementPresentation.UsesMovementModel(visual) && !CrownMovementPresentation.UsesMovementModel(owner),"journal movement belongs to snapshot and leaves authority unchanged");
                    CrownPresentation.Tick(battle,.63f,1,false);
                    Check(battle.PresentationIndex==1 && Mathf.Abs(battle.CompletedMoveSeconds-.4f)<.00001f &&
                        CrownAnimationRules.MovementFrameAt(bank,battle.CompletedMoveSeconds+battle.PresentationTime)==2,
                        "per-cell journal accumulates real seconds and retains the alternating phase");
                    float held=battle.PresentationTime;battle.UiBlockers=1;CrownPresentation.Tick(battle,.5f,1,false);battle.UiBlockers=0;
                    Check(battle.PresentationTime==held,"modal pause freezes per-cell presentation time");
                    var currentEvent=battle.PresentationEvents[battle.PresentationIndex];
                    Check(battle.Animations.Event(battle,"Move",CrownBoardRules.UnitData(visual).VisualId,currentEvent)==bank,
                        "current journal event caches the active caravan pair");
                    long replacement=CrownMovementPresentation.Begin(visual);CrownMovementPresentation.End(visual,replacement);
                    var changed=battle.Animations.Event(battle,"Move",CrownBoardRules.UnitData(visual).VisualId,currentEvent);
                    Check(changed.VisualId=="Republic_Will_Level"+level && battle.PresentationTime==held && battle.CompletedMoveSeconds>0,
                        "same journal event drops old model resources without resetting its seconds");
                    CrownPresentation.ClearSnapshot(battle);
                    Check(!CrownMovementPresentation.UsesMovementModel(visual) && visual.Skills.Count==0 && battle.CompletedMoveSeconds==0,"snapshot recycle releases its model listener, output and phase");
                    long dead=CrownMovementPresentation.Begin(owner);owner.Hp=0;CrownMovementPresentation.End(owner,dead);
                    Check(!CrownMovementPresentation.UsesMovementModel(owner),"death/cancel completion clears model output");
                }
                finally{battle.CollectToPool();}
            }
            var pooled=ObjectPool<CrownPresentationTrack>.Alloc();pooled.CompletedMoveSeconds=1.2f;pooled.CollectToPool();
            var reused=ObjectPool<CrownPresentationTrack>.Alloc();
            try{Check(reused.CompletedMoveSeconds==0 && reused.PresentationTime==0 && reused.MovingActor==-1,"reused presentation track has no previous movement phase");}
            finally{reused.CollectToPool();}
            var flight=new CrownProjectileFlight{HasProjectile=true,ReturnsToCaster=true};
            flight.Configure(Vector2.zero,new Vector2(2,0),.35f,7,0);float seconds=flight.FlightSeconds;
            flight.Advance(seconds*.5f);Check(flight.Visible && !flight.Arrived,"outward projectile remains independently animated");
            flight.Advance(seconds*1.5f);Check(flight.Visible && flight.Arrived,"return flight remains visible after impact");
            flight.Advance(seconds*2+.01f);Check(!flight.Visible,"return flight finishes independently of pose frame count");
            string result="PASS "+checks.Count+" checks; five levels; no Play Mode";
            File.WriteAllText("AutoDoc/Temp/2026-10-29-SkillPosesCaravan-Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,checks},Newtonsoft.Json.Formatting.Indented));
            return result;
        }
    }
}
