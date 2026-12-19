using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownAssassinVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();var states=new List<CrownBattleState>();
            void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);records.Add("PASS "+text);}
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="assassin-verification",Width=12,Height=12};
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(state);return state;
            }
            try
            {
                var definition=DataApi.GetData<CrownUnitCsvData>("Republic_Assassin");
                var weapon=DataApi.GetData<CrownAttackCsvData>("Republic_Assassin_Daggers");
                Check(definition.Hp==20 && definition.Armor==0 && definition.Move==5 && definition.Food==20 && definition.Gold==50 && definition.Supply==3,"assassin cost, population and base attributes");
                Check(weapon.DamageMin==4 && weapon.DamageMax==12 && weapon.Strikes==2,"dagger damage and two strikes");
                Check(CrownFactionCsvData.Get(CrownFaction.Republic).UnitIds.Contains(definition.Id),"Republic recruitment contains assassin");
                foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
                    if(unit.AttackIds.Any(id=>DataApi.GetData<CrownAttackCsvData>(id).Strikes==2))
                    {
                        Check(unit.SkillIds.Count(id=>id=="double-strike")==1,"double strike notice: "+unit.Id);
                        var owner=CrownEconomyRules.AddUnit(State(),unit.Id,0,new CrownCell(4,5),false);
                        Check(owner.Skills.Count(s=>s.Id=="double-strike")==1,"notice granted at creation: "+unit.Id);
                        CrownSkillRules.Grant(owner,"double-strike");
                        Check(owner.Skills.Count(s=>s.Id=="double-strike")==1 &&
                            owner.AttributeSources.Single(x=>x.Id=="skill:double-strike").Changes.Count==0,
                            "notice is unique and has no modifiers: "+unit.Id);
                        foreach(var attackId in unit.AttackIds)
                            if(DataApi.GetData<CrownAttackCsvData>(attackId).Strikes==2)
                                Check(new CrownAttackProfile(CrownBoardRules.UnitData(owner),attackId).Strikes==2,
                                    "notice does not change strike count: "+attackId);
                    }
                var s=State();var actor=CrownEconomyRules.AddUnit(s,definition.Id,0,new CrownCell(4,5),false);
                var target=CrownEconomyRules.AddUnit(s,"Empire_Spearman",1,new CrownCell(5,5),false);
                Check(actor.Skills.Count==2 && !CrownSkillRules.HasActiveSkill(actor),"both innate abilities are passive");
                foreach(var id in new[]{"republic-backstab","double-strike"}){CrownSkillRules.Grant(actor,id);CrownSkillRules.Grant(actor,id);}
                Check(actor.Skills.Count==2 && actor.AttributeSources.Count(x=>x.Id=="skill:republic-backstab")==1,"repeated grants do not duplicate ownership or roll source");
                Check(actor.AttributeSources.Single(x=>x.Id=="skill:double-strike").Changes.Count==0 && CrownBoardRules.UnitData(actor).Strikes==2,"notice does not add strikes or attribute changes");
                s.AttackPreviewCache=ObjectPool<CrownAttackDataCache>.Alloc();s.AttackPreviewCache.Select(actor.Id);
                foreach(bool left in new[]{false,true})
                {
                    target.FacingLeft=left;actor.Cell=new CrownCell(left?6:4,5);
                    var back=CrownAttackData.Acquire(s,actor,target,weapon.Id,false);
                    Check(back.RollInfo.Mode==CrownAttackRollMode.Advantage && back.Factors.Any(f=>f.TargetFromBehind && back.FactorApplies(f)),"rear advantage and visible factor facing left="+left);
                    target.FacingLeft=!left;
                    var front=CrownAttackData.Acquire(s,actor,target,weapon.Id,false);
                    Check(front.RollInfo.Mode==CrownAttackRollMode.Normal,"turn-only cache invalidation facing left="+left);
                    foreach(int y in new[]{4,6})
                    {
                        actor.Cell=new CrownCell(5,y);
                        Check(!CrownAttackRollRules.FromBehind(actor,target),"same-column unit is neither in front nor behind, y="+y+" facing left="+target.FacingLeft);
                    }
                }
                var unknown=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(actor),weapon.Id));
                try{Check(unknown.RollInfo.Mode==CrownAttackRollMode.Normal && unknown.Factors.Any(f=>f.TargetFromBehind),"unknown position preserves declaration without granting advantage");}finally{unknown.CollectToPool();}
                var wide=CrownEconomyRules.AddUnit(s,"Goblin_Ogre",1,new CrownCell(8,6),false);
                actor.Cell=new CrownCell(8,5);
                Check(CrownAttackRollRules.FromBehind(actor,wide),"wide target rear uses footprint centre, not its leftmost column");
                foreach(bool left in new[]{false,true})
                {
                    var moveState=State();var mover=CrownEconomyRules.AddUnit(moveState,definition.Id,0,new CrownCell(5,5),false);
                    mover.FacingLeft=left;
                    var component=new CrownBattleComponent{State=moveState};
                    var destination=new CrownCell(5,6);
                    Check(CrownMovementRules.TryStart(component,new CrownAction{Kind=CrownActionKind.Wait,Player=0,Unit=mover.Id,
                        Revision=moveState.Revision,Destination=destination,Path=new List<CrownCell>{destination}}),"start same-column move facing left="+left);
                    try
                    {
                        Check(mover.FacingLeft==left && CrownPresentation.FacesLeft(component,mover.Id)==left,"same-column move keeps logical and displayed facing left="+left);
                        CrownMovementRules.Tick(component,.5f);
                        Check(component.MovementFor(mover.Id)==null && CrownPresentation.FacesLeft(component,mover.Id)==left,"arrival retains facing left="+left);
                    }
                    finally
                    {
                        foreach(var move in component.Movements)move.CollectToPool();
                        component.Movements.Clear();CrownPresentation.ClearAllSnapshots(component);
                    }

                    foreach(string defenderId in new[]{"Empire_Spearman","Empire_Catapult"})
                    {
                        var duel=State();
                        var assassin=CrownEconomyRules.AddUnit(duel,definition.Id,0,new CrownCell(left?6:4,5),false);
                        var defender=CrownEconomyRules.AddUnit(duel,defenderId,1,new CrownCell(5,5),false);
                        defender.FacingLeft=left;
                        uint rng=duel.RandomState;int hp=defender.Hp;bool attackerFacing=assassin.FacingLeft;
                        var forecast=CrownCombatRules.Preview(duel,assassin,assassin.Cell,defender);
                        var expected=forecast.Hits.Where(x=>x.Actor==assassin.Id).ToArray();
                        Check(forecast.Error==null && forecast.RollInfo.Mode==CrownAttackRollMode.Advantage && expected.Length==2 &&
                            expected.All(x=>x.AdvantageLayers==1),"both preview strikes get rear advantage against "+defenderId+" facing left="+left);
                        Check(duel.RandomState==rng && defender.Hp==hp && defender.FacingLeft==left && assassin.FacingLeft==attackerFacing,
                            "preview preserves live HP, facing and RNG");
                        Check(CrownCombatRules.Resolve(duel,assassin,defender,defender.Cell,false),"resolve backstab against "+defenderId);
                        var actual=duel.Events.Where(x=>x.Actor==assassin.Id && x.AttackId==weapon.Id && x.HasDamageRoll).ToArray();
                        Check(actual.Select(x=>(x.StrikeIndex,x.RollMode,x.AdvantageLayers,x.DisadvantageLayers))
                            .SequenceEqual(expected.Select(x=>(x.StrikeIndex,x.RollMode,x.AdvantageLayers,x.DisadvantageLayers))),
                            "preview and resolution agree on both strikes against "+defenderId+" facing left="+left);
                        Check(defender.FacingLeft!=left && actual.All(x=>x.TargetFacingLeft==defender.FacingLeft),
                            "first hit journals defender turn without changing either backstab roll");
                        Check(duel.Events.Any(x=>x.Kind=="反击" && x.Actor==defender.Id)==(defenderId=="Empire_Spearman"),
                            "defender turns on hit with or without a counterattack");
                    }
                }
                var route=State();
                var walker=CrownEconomyRules.AddUnit(route,definition.Id,0,new CrownCell(5,5),false);
                CrownEconomyRules.AddUnit(route,"Empire_Spearman",1,new CrownCell(9,9),false);
                var walking=new CrownBattleComponent{State=route};
                var path=new List<CrownCell>{new CrownCell(4,5),new CrownCell(4,6),new CrownCell(5,6)};
                Check(CrownMovementRules.TryStart(walking,new CrownAction{Kind=CrownActionKind.Wait,Player=0,Unit=walker.Id,
                    Revision=route.Revision,Destination=path[2],Path=path}),"start mixed horizontal and vertical move");
                try
                {
                    Check(!walker.FacingLeft && CrownPresentation.FacesLeft(walking,walker.Id),"display starts left while committed route ends right");
                    CrownMovementRules.Tick(walking,.42f);
                    Check(CrownPresentation.FacesLeft(walking,walker.Id),"vertical segment retains the preceding left facing");
                    CrownMovementRules.Tick(walking,.4f);
                    Check(!CrownPresentation.FacesLeft(walking,walker.Id),"last horizontal segment turns the display right");
                    CrownMovementRules.Tick(walking,.5f);
                    Check(walking.MovementFor(walker.Id)==null && CrownPresentation.FacesLeft(walking,walker.Id)==walker.FacingLeft,
                        "movement completion agrees with the committed facing");
                }
                finally
                {
                    foreach(var move in walking.Movements)move.CollectToPool();
                    walking.Movements.Clear();CrownPresentation.ClearAllSnapshots(walking);
                }

                var journal=State();
                var striker=CrownEconomyRules.AddUnit(journal,definition.Id,0,new CrownCell(4,5),false);
                var victim=CrownEconomyRules.AddUnit(journal,"Empire_Spearman",1,new CrownCell(5,5),false);
                var playback=new CrownBattleComponent{State=journal,AnnouncedTurnPlayer=journal.CurrentPlayer,
                    AnnouncedOwnTurn=journal.Armies[journal.CurrentPlayer].Info.OwnTurn};
                CrownPresentation.Capture(playback);
                try
                {
                    Check(CrownActionRules.Execute(journal,new CrownAction{Kind=CrownActionKind.Attack,AttackId=weapon.Id,Player=0,
                        Unit=striker.Id,Target=victim.Id,Revision=journal.Revision,Destination=striker.Cell,Path=new List<CrownCell>()})==null,
                        "commit backstab through the live action entry");
                    CrownActionScheduling.Seal(playback);
                    CrownPresentation.BeginEvent(playback);
                    Check(victim.FacingLeft && !CrownPresentation.FacesLeft(playback,victim.Id),"queued hit does not turn the victim on screen before impact");
                    var firstHit=playback.PresentationEvents.First(e=>e.Kind=="攻击" && e.StrikeIndex==1);
                    CrownPresentation.Tick(playback,CrownPresentation.ImpactAt(playback,firstHit)+.01f,false);
                    Check(CrownPresentation.FacesLeft(playback,victim.Id) && playback.VisualUnits.Find(u=>u.Id==victim.Id)?.Hp==firstHit.HpAfter,
                        "first impact applies the committed defender facing and HP");
                    CrownPresentation.Tick(playback,0,true);
                    Check(CrownPresentation.FacesLeft(playback,victim.Id)==victim.FacingLeft,"skipping remaining hits preserves the final facing");
                }
                finally{CrownPresentation.ClearAllSnapshots(playback);}
                var plain=State();var ordinary=CrownEconomyRules.AddUnit(plain,"Republic_SwordMilitia",0,new CrownCell(4,5),false);var enemy=CrownEconomyRules.AddUnit(plain,"Empire_Spearman",1,new CrownCell(5,5),false);
                var normal=CrownAttackData.Acquire(plain,ordinary,enemy,"Republic_SwordMilitia_PrimaryAttack");
                try{Check(normal.RollInfo.Mode==CrownAttackRollMode.Normal,"nonowners gain no rear advantage");}finally{normal.Release();}
                CrownUnitModelRules.ValidateCatalog();Check(true,"unit, model and animation catalog validates");
                string report=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/2026-11-07-RepublicAssassin-verification.txt",report);return report;
            }
            finally{foreach(var state in states){state.AttackPreviewCache?.CollectToPool();state.AttackPreviewCache=null;foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}}
        }
    }
}
