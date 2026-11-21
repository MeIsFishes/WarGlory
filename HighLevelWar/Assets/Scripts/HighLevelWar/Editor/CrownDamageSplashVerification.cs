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
                var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Fog=false,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1,Faction=CrownFaction.Northern}},
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=2,OwnTurn=1}},
                        new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}},
                    Intel=new[]{new CrownIntel(),new CrownIntel(),new CrownIntel()}};
                states.Add(state);return state;
            }
            CrownUnitState Unit(CrownBattleState s,string id,int owner,int x,int y)
                =>CrownEconomyRules.AddUnit(s,id,owner,new CrownCell(x,y),false,shield:0);
            void Strike(CrownBattleState s,CrownUnitState actor,CrownUnitState target,bool counter=false)
            {
                var context=TaskApi.CreateContext<TaskContextCrownAttack>();
                var payload=CrownAttackData.Acquire(s,actor,target,weapon.Id);
                try
                {
                    void Input(string name,object value)=>typeof(TaskContextCrownAttack).GetField(name,
                        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(context,value);
                    Input("State",s);Input("Attacker",actor);Input("Target",target);Input("AttackId",weapon.Id);Input("Counter",counter);
                    payload.Process(context,target,target.Cell,counter?"反击":"攻击",1,1);
                }
                finally{payload.Release();context.CollectToPool();}
            }
            try
            {
                weapon.DamageMin=weapon.DamageMax=40;weapon.Strikes=1;
                var skill=DataApi.GetData<CrownSkillCsvData>("mammoth-splash");
                Check(skill!=null && skill.IsPassive && skill.PassiveTask=="CrownPassiveDamage","splash uses the unit-owned passive mount");
                Check(TaskApi.ValidateImmediateDefinition("CrownDamageSplash",typeof(TaskContextCrownBuff))==null,"splash effect graph validates");
                Check(ResourceApi.LoadSprite(skill.IconKey)!=null,"explosion icon resolves through the resource API");
                var large=DataApi.GetEnumerator<CrownUnitCsvData>().Where(u=>u.FootprintWidth==2 && u.FootprintHeight==2).ToArray();
                Check(large.Length==5 && large.All(u=>u.SkillIds.Count(id=>id=="goblin-poor-defense")==1),"all five 2x2 unit definitions have exactly one existing poor-defense skill");
                var roster=State();
                for(int i=0;i<large.Length;i++)
                {
                    var born=Unit(roster,large[i].Id,0,2+i*3,12);
                    Check(CrownBoardRules.UnitData(born).CounterDamageReduction==50,"innate poor-defense applies on birth: "+large[i].Id);
                }
                var s=State();var actor=Unit(s,"Northern_HalfMammoth",0,3,4);var primary=Unit(s,"Shared_Priest",1,5,4);primary.TemporaryArmor=100;
                var armored=Unit(s,"Shared_Priest",1,6,4);armored.TemporaryArmor=5;
                var diagonal=Unit(s,"Shared_Priest",1,6,5);var ally=Unit(s,"Shared_Priest",2,5,5);
                var far=Unit(s,"Shared_Priest",1,7,4);var big=Unit(s,"Goblin_Ogre",1,5,3);var chain=Unit(s,"Shared_Priest",1,8,3);
                int primaryHp=primary.Hp,armoredHp=armored.Hp,diagonalHp=diagonal.Hp,allyHp=ally.Hp,farHp=far.Hp,chainHp=chain.Hp;
                CrownSkillRules.Grant(actor,skill.Id);CrownSkillRules.Grant(actor,skill.Id);
                Check(actor.Skills.Count(x=>x.Id==skill.Id)==1,"repeated grant keeps one splash skill");
                uint rng=s.RandomState;int events=s.Events.Count;int skills=actor.Skills.Count;
                var preview=CrownCombatRules.Preview(s,actor,actor.Cell,primary);
                Check(preview.Error==null && s.RandomState==rng && primary.Hp==primaryHp && armored.Hp==armoredHp && s.Events.Count==events && actor.Skills.Count==skills,
                    "ordinary single-target preview leaves HP, events, RNG and skill ownership unchanged");
                var randomProbe=new CrownBattleState{RandomState=rng};CrownCombatRules.RollDamage(randomProbe,40,40);
                Strike(s,actor,primary);
                Check(primaryHp-primary.Hp==1,"primary armor can reduce the hit to the normal minimum");
                Check(armoredHp-armored.Hp==9 && diagonal.Hp==diagonalHp,"splash uses 40 x 35 percent before each target armor and excludes diagonal neighbors");
                Check(ally.Hp==allyHp && far.Hp==farHp && chain.Hp==chainHp,"same-team allies, distant enemies and chained neighbors are untouched");
                Check(s.Events.Count(e=>e.Kind=="区域伤害" && e.Target==big.Id)==1,"a 2x2 secondary touching the cross is hit once");
                Check(s.Events.Count(e=>e.Kind=="区域伤害" && e.Target==primary.Id)==0,"primary target is not splashed again");
                Check(s.RandomState==randomProbe.RandomState,"secondary targets do not reroll attack damage");

                var cross=State();var crossActor=Unit(cross,"Northern_HalfMammoth",0,3,8);var crossPrimary=Unit(cross,"Shared_Priest",1,8,8);
                var cardinal=new[]{Unit(cross,"Shared_Priest",1,7,8),Unit(cross,"Shared_Priest",1,9,8),Unit(cross,"Shared_Priest",1,8,7),Unit(cross,"Shared_Priest",1,8,9)};
                var corners=new[]{Unit(cross,"Shared_Priest",1,7,7),Unit(cross,"Shared_Priest",1,9,7),Unit(cross,"Shared_Priest",1,7,9),Unit(cross,"Shared_Priest",1,9,9)};
                Strike(cross,crossActor,crossPrimary);
                Check(cardinal.All(u=>cross.Events.Count(e=>e.Kind=="区域伤害" && e.Target==u.Id)==1),"all four cardinal neighbors are splashed exactly once");
                Check(corners.All(u=>!cross.Events.Any(e=>e.Kind=="区域伤害" && e.Target==u.Id)),"all four diagonal neighbors are excluded");

                var nearest=State();var nearActor=Unit(nearest,"Northern_HalfMammoth",0,3,6);var largePrimary=Unit(nearest,"Northern_PolarBear",1,6,6);
                var nearSide=Unit(nearest,"Shared_Priest",1,5,6);var tiedSide=Unit(nearest,"Shared_Priest",1,5,5);
                var farSide=Unit(nearest,"Shared_Priest",1,8,6);var below=Unit(nearest,"Shared_Priest",1,6,7);
                Strike(nearest,nearActor,largePrimary);
                Check(nearest.Events.Any(e=>e.Kind=="区域伤害" && e.Target==nearSide.Id) && nearest.Events.Any(e=>e.Kind=="区域伤害" && e.Target==below.Id),
                    "large primary uses its nearest cell to the attacker's complete footprint");
                Check(!nearest.Events.Any(e=>e.Kind=="区域伤害" && (e.Target==tiedSide.Id || e.Target==farSide.Id)),
                    "equidistant primary cells use stable CellAt order and do not expand around the whole primary");

                var above=State();var aboveActor=Unit(above,"Northern_HalfMammoth",0,6,3);var abovePrimary=Unit(above,"Northern_PolarBear",1,6,6);
                var aboveNeighbor=Unit(above,"Shared_Priest",1,6,4);var belowNeighbor=Unit(above,"Shared_Priest",1,6,7);
                Strike(above,aboveActor,abovePrimary);
                Check(above.Events.Any(e=>e.Kind=="区域伤害" && e.Target==aboveNeighbor.Id) && !above.Events.Any(e=>e.Kind=="区域伤害" && e.Target==belowNeighbor.Id),
                    "attacking from above selects the primary's top row rather than its anchor");

                var right=State();var rightActor=Unit(right,"Northern_HalfMammoth",0,9,6);var rightPrimary=Unit(right,"Northern_PolarBear",1,6,6);
                var rightNeighbor=Unit(right,"Shared_Priest",1,8,6);var leftNeighbor=Unit(right,"Shared_Priest",1,5,6);
                Strike(right,rightActor,rightPrimary);
                Check(right.Events.Any(e=>e.Kind=="区域伤害" && e.Target==rightNeighbor.Id) && !right.Events.Any(e=>e.Kind=="区域伤害" && e.Target==leftNeighbor.Id),
                    "attacking from the right selects the primary's right column");

                var counter=State();var counterActor=Unit(counter,"Northern_HalfMammoth",0,3,4);var counterPrimary=Unit(counter,"Shared_Priest",1,5,4);
                var counterNeighbor=Unit(counter,"Shared_Priest",1,6,4);int counterHp=counterNeighbor.Hp;
                Check(CrownBoardRules.UnitData(counterActor).CounterDamageReduction==50,"newly born mammoth gets the existing counterattack penalty");
                Strike(counter,counterActor,counterPrimary,true);
                Check(counterHp-counterNeighbor.Hp==7,"counterattack splash uses the reduced outgoing pre-mitigation base");

                var critical=State();var criticalActor=Unit(critical,"Northern_HalfMammoth",0,3,4);var criticalPrimary=Unit(critical,"Shared_Priest",1,5,4);criticalPrimary.TemporaryArmor=100;
                var criticalNeighbor=Unit(critical,"Shared_Priest",1,6,4);int criticalHp=criticalNeighbor.Hp;
                var criticalSkill=DataApi.GetData<CrownSkillCsvData>("karl-devastate");var savedBlackboard=criticalSkill.PassiveBlackboard;
                try
                {
                    if(!TaskBlackboardInjection.TryParse("Event,int,11;EffectTask,string,CrownDamageCritical;Probability,double,1;Multiplier,double,1.5",out var forced,out var error))throw new InvalidOperationException(error);
                    criticalSkill.PassiveBlackboard=forced;CrownSkillRules.Grant(criticalActor,criticalSkill.Id);
                    var criticalProbe=new CrownBattleState{RandomState=critical.RandomState};CrownCombatRules.RollDamage(criticalProbe,40,40);CrownCombatRules.NextRandom(criticalProbe,1000000);
                    Strike(critical,criticalActor,criticalPrimary);
                    Check(criticalHp-criticalNeighbor.Hp==21 && critical.RandomState==criticalProbe.RandomState,"splash carries primary empowerment once without independently rolling another critical");
                }
                finally{criticalSkill.PassiveBlackboard=savedBlackboard;}

                var shield=State();var shieldActor=Unit(shield,"Northern_HalfMammoth",0,3,4);var shieldPrimary=Unit(shield,"Shared_Priest",1,5,4);
                var protectedUnit=Unit(shield,"Shared_Priest",1,6,4);protectedUnit.TemporaryShield=5;protectedUnit.Shield=3;int protectedHp=protectedUnit.Hp;
                Strike(shield,shieldActor,shieldPrimary);
                Check(protectedUnit.TemporaryShield==0 && protectedUnit.Shield==0 && protectedHp-protectedUnit.Hp==6,"splash follows ordinary temporary shield, shield and HP absorption");
                int count=shield.Events.Count(e=>e.Kind=="区域伤害");
                CrownCombatRules.ApplyEffectDamage(shield,shieldActor.Id,0,protectedUnit,1,"verification-effect",ECrownAttackTag.Physical);
                Check(shield.Events.Count(e=>e.Kind=="区域伤害")==count+1,"fixed secondary effects do not recursively trigger splash");

                weapon.Strikes=2;
                var multiple=State();var multiActor=Unit(multiple,"Northern_HalfMammoth",0,3,4);var multiPrimary=Unit(multiple,"Shared_Priest",1,5,4);multiPrimary.TemporaryArmor=100;
                var multiNeighbor=Unit(multiple,"Northern_PolarBear",1,5,6);
                int multiNeighborId=multiNeighbor.Id;
                CrownCombatRules.Resolve(multiple,multiActor,multiPrimary,multiPrimary.Cell,false);
                Check(multiple.Events.Count(e=>e.Kind=="区域伤害" && e.Actor==multiActor.Id && e.Target==multiNeighborId)==2,"each strike of a multiple-hit ordinary attack splashes exactly once");
                weapon.Strikes=1;

                var deaths=State();var killer=Unit(deaths,"Northern_HalfMammoth",0,3,4);var victim=Unit(deaths,"Shared_Priest",1,5,4);victim.Hp=1;
                var collateral=Unit(deaths,"Shared_Priest",1,6,4);collateral.Hp=1;int victimId=victim.Id,collateralId=collateral.Id;
                CrownCombatRules.Resolve(deaths,killer,victim,victim.Cell,false);
                Check(deaths.Units.All(u=>u.Id!=victimId && u.Id!=collateralId) && deaths.Armies[1].Info.Lost==2 && deaths.PendingAttackDeaths.Count==0,
                    "lethal primary and splash hits share ordinary loss and deferred death settlement");
                var recycled=ObjectPool<CrownDamageEvent>.Alloc();recycled.PreMitigationAmount=123;recycled.CollectToPool();recycled=ObjectPool<CrownDamageEvent>.Alloc();
                try{Check(recycled.PreMitigationAmount==0,"pooled damage events clear the borrowed pre-mitigation amount");}finally{recycled.CollectToPool();}
                string report=string.Join("\n",records);File.WriteAllText("AutoDoc/Temp/MammothSplash/verification.txt",report);return report;
            }
            finally
            {
                weapon.DamageMin=oldMin;weapon.DamageMax=oldMax;weapon.Strikes=oldStrikes;
                foreach(var state in states){state.AttackPreviewCache?.CollectToPool();state.AttackPreviewCache=null;foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
            }
        }
    }
}
