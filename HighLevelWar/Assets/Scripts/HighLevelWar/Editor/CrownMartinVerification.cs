using System;
using System.Collections.Generic;
using System.Linq;
using BbxCommon;

namespace HighLevelWar.Editor
{
    public static class CrownMartinVerification
    {
        public static string Run()
        {
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool condition,string message)
            {
                if(!condition)throw new InvalidOperationException(message);
                checks.Add(message);
            }
            string Buy(CrownBattleState state,CrownUnitState actor,string upgrade)
                =>CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Unit=actor.Id,
                    Player=actor.Owner,Revision=state.Revision,HeroUpgradeId="MARTIN-"+upgrade});
            string Cast(CrownBattleState state,CrownUnitState actor,CrownUnitState target,string skill,CrownCell? landing=null)
            {
                actor.Acted=false;
                return CrownSkillRules.Execute(state,new CrownAction{SkillId="martin-"+skill,Unit=actor.Id,
                    Target=target.Id,Destination=landing??target.Cell});
            }
            var martins=DataApi.GetData<CrownHeroCsvData>("MARTIN");
            Check(martins?.UpgradeIds.Length==12,"twelve configured hero upgrades");
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                var map=new CrownMapDefinition{Id="martin-verification",Width=16,Height=16};
                var state=battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,
                    RandomState=12345,Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                var actor=CrownEconomyRules.AddUnit(state,"Republic_Martin",0,new CrownCell(3,3),false);
                var friend=CrownEconomyRules.AddUnit(state,"Republic_Elliott",0,new CrownCell(4,3),false);
                var low=CrownEconomyRules.AddUnit(state,"Empire_PeasantLevy",0,new CrownCell(5,3),false);
                var third=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(5,4),false);
                var enemy=CrownEconomyRules.AddUnit(state,"Republic_Will",1,new CrownCell(6,3),false);
                var stats=CrownBoardRules.UnitData(actor);
                var kick=new CrownAttackProfile(stats,"Republic_Martin_Kick");
                var bolt=new CrownAttackProfile(stats,"Republic_Martin_PrimaryAttack");
                Check(stats.Hp==40 && stats.Armor==0 && kick.Minimum==6 && kick.Maximum==12 && bolt.Minimum==6 && bolt.Maximum==12 && bolt.MaxRange==2,
                    "base stats and both attack modes");
                Check(CrownAttackRules.Select(stats,1)?.Definition.Id==kick.Definition.Id &&
                    CrownAttackRules.Select(stats,2)?.Definition.Id==bolt.Definition.Id &&
                    kick.EffectiveTags.HasFlag(ECrownAttackTag.Melee) && bolt.EffectiveTags.HasFlag(ECrownAttackTag.Ranged),
                    "adjacent attacks select the kick and distance two selects the spell");
                Check(actor.Skills.Select(s=>s.Id).OrderBy(x=>x).SequenceEqual(new[]{"hero-tenacity","martin-healing-wave","morgan-proficiency"}),
                    "initial skills");
                friend.Hp=12;low.Hp=3;third.Hp=8;
                Check(stats.SpMax==50 && actor.Sp==50,"proficiency adds ten starting SP");
                int start=state.Events.Count;
                Check(Cast(state,actor,friend,"healing-wave")==null && actor.Sp==20,"healing wave casts and pays once");
                var healed=state.Events.Skip(start).Where(e=>e.Kind=="治疗" && e.Actor==actor.Id).ToArray();
                Check(healed.Length==3 && healed[0].Target==friend.Id && healed[1].Target==low.Id && healed[2].Target==third.Id &&
                    healed[0].DamageMinimum==14 && healed[1].DamageMinimum==10 && healed[2].DamageMinimum==7,
                    "healing wave absolute HP priority and compounded scaling");
                Check(Buy(state,actor,"GUIDANCE")!=null && actor.HeroUpgradePoints==1,"prerequisite blocks purchase");
                Check(Buy(state,actor,"SERMON")==null &&
                    CrownSkillRules.Cost(actor,DataApi.GetData<CrownSkillCsvData>("martin-healing-wave"))==25,
                    "sermon modifies healing cost");

                var healer=CrownEconomyRules.AddUnit(state,"Republic_Martin",0,new CrownCell(10,11),false,
                    startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"MARTIN-SERMON","MARTIN-GRACE",
                        "MARTIN-LAMB","MARTIN-LIGHT","MARTIN-TRACER"}});
                var patients=new CrownUnitState[4];
                for(int i=0;i<patients.Length;i++)
                {
                    patients[i]=CrownEconomyRules.AddUnit(state,"Republic_Elliott",0,new CrownCell(11+i,11),false);
                    patients[i].Hp=2+i;
                }
                start=state.Events.Count;
                int healerSp=healer.Sp;
                Check(Cast(state,healer,patients[0],"healing-wave")==null && healer.Sp==healerSp-25 &&
                    CrownSkillRules.Cost(healer,DataApi.GetData<CrownSkillCsvData>("martin-tracer"))==15,
                    "sermon reduces both spell costs");
                var enhanced=state.Events.Skip(start).Where(e=>e.Kind=="治疗" && e.Actor==healer.Id).ToArray();
                Check(enhanced.Select(e=>e.Target).SequenceEqual(patients.Select(p=>p.Id)) &&
                    enhanced.Select(e=>e.DamageMinimum).SequenceEqual(new[]{17,14,12,10}) &&
                    enhanced.Select(e=>e.DamageMaximum).SequenceEqual(new[]{27,23,20,17}),
                    "grace, lamb and light combine on all four healing wave targets");

                var support=CrownEconomyRules.AddUnit(state,"Republic_Martin",0,new CrownCell(3,6),false,
                    startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"MARTIN-TELEPORT","MARTIN-GUIDANCE",
                        "MARTIN-TRACER","MARTIN-PENANCE","MARTIN-BLESSING"}});
                friend.Hp=2;
                var landing=new CrownCell(4,4);
                Check(Cast(state,support,friend,"teleport",enemy.Cell)!=null &&
                    friend.Cell.Equals(new CrownCell(4,3)),"illegal relocation changes nothing");
                Check(Cast(state,support,friend,"teleport",landing)==null && friend.Cell.Equals(landing) &&
                    friend.Hp>=8 && friend.Hp<=12,"teleport moves and heals");
                Check(Cast(state,support,friend,"teleport",new CrownCell(4,5))!=null,"teleport cooldown");
                enemy.Cell=new CrownCell(5,6);enemy.Hp=50;
                string tracerResult=Cast(state,support,enemy,"tracer");
                var tracedStats=CrownBoardRules.UnitData(enemy);
                var tracedRoll=CrownAttackRollRules.Incoming(ECrownAttackTag.Melee,ECrownUnitTag.Infantry,tracedStats);
                Check(tracerResult==null && tracedStats.Move==2 && tracedRoll.Mode==CrownAttackRollMode.Advantage,
                    $"tracer makes target vulnerable and slows (result: {tracerResult}, move: {tracedStats.Move}, roll: {tracedRoll.Mode}, statuses: {string.Join(",",enemy.Buffs.Select(b=>b.SourceId))})");
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnEnded,player:1);
                Check(CrownBoardRules.UnitData(enemy).Move==2,"tracer survives until the next enemy turn");
                state.Armies[1].Info.OwnTurn++;
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnEnded,player:1);
                Check(CrownBoardRules.UnitData(enemy).Move==4,"tracer expires at end of the next enemy turn");
                enemy.Cell=new CrownCell(4,6);support.Hp=40;
                Check(CrownCombatRules.DamageBound(state,enemy,support,true)==0,"guard preview is read only");
                Check(CrownCombatRules.Resolve(state,enemy,support,support.Cell,false,skill:true) && support.Hp==40,
                    "first near hit is fully blocked");
                Check(CrownCombatRules.Resolve(state,enemy,support,support.Cell,false,skill:true) && support.Hp<40,
                    "second near hit deals damage");
                state.Round++;
                int hp=support.Hp;
                Check(CrownCombatRules.Resolve(state,enemy,support,support.Cell,false,skill:true) && support.Hp==hp,
                    "guard resets in the next round");

                var debater=CrownEconomyRules.AddUnit(state,"Republic_Martin",0,new CrownCell(6,7),false,
                    startup:new CrownUnitStartupData{HeroLevel=3,HeroUpgradeIds=new[]{"MARTIN-DEBATE","MARTIN-QUESTION"}});
                var listener=CrownEconomyRules.AddUnit(state,"Republic_Elliott",1,new CrownCell(9,7),false);
                debater.Sp=1;listener.Sp=11;
                string debateResult=Cast(state,debater,listener,"debate");
                Check(debateResult==null && debater.Sp==6 && listener.Sp==0,
                    $"debate refunds half of actual drain, rounded down (result: {debateResult}, caster SP: {debater.Sp}, target SP: {listener.Sp})");
                Check(Cast(state,debater,listener,"debate")!=null,"debate cooldown");

                var pegasus=CrownEconomyRules.AddUnit(state,"Republic_PegasusKnight",0,new CrownCell(4,8),false);
                CrownEconomyRules.AddUnit(state,"Republic_Elliott",0,new CrownCell(6,9),false);
                var teleport=DataApi.GetData<CrownSkillCsvData>("martin-teleport");
                int relocationRange=CrownSkillRelocationRules.Range(teleport);
                Check(relocationRange==2 && !CrownSkillRelocationRules.IsDestination(state,support,pegasus,new CrownCell(5,9),relocationRange) &&
                    CrownSkillRelocationRules.IsDestination(state,support,pegasus,new CrownCell(4,9),relocationRange),
                    "relocation validates the second tile of a two-cell unit");
                Check(CrownPlayerColors.SourceProfile("Crown_REP_MARTIN_L5_KickA")==1 &&
                    CrownPlayerColors.SourceProfile("Crown_Martin_Level5_Teal_Preview")==1,
                    "runtime poses and preview use the teal dye profile");
                return string.Join("\n",checks);
            }
            finally{battle.CollectToPool();}
        }
    }
}
