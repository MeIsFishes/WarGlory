using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;

namespace HighLevelWar.Editor
{
    public static class CrownRobinHoodVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var checks=new List<string>();var states=new List<CrownBattleState>();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);checks.Add(text);}
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="robinhood-verification",Width=16,Height=16};
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(s);CrownEconomyRules.AddUnit(s,"Shared_Priest",1,new CrownCell(15,15),false);return s;
            }
            CrownUnitState Hero(CrownBattleState s,int x=2,int y=2)=>CrownEconomyRules.AddUnit(s,"Empire_RobinHood",0,new CrownCell(x,y),false);
            void Buy(CrownBattleState s,CrownUnitState u,string id)
            {u.HeroUpgradePoints=20;string error=CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,Revision=s.Revision,Unit=u.Id,HeroUpgradeId=id});Check(error==null,"purchase "+id+": "+error);}
            CrownAttackData Payload(CrownUnitState a,CrownUnitState t,string id="PrimaryAttack",bool counter=false)
                =>CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(a),"Empire_RobinHood_"+id),CrownBoardRules.UnitData(t),targetHp:t.Hp,counter:counter);
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                CrownHeroRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();
                var s=State();var hero=Hero(s);var other=Hero(s,9,9);
                var enemy=CrownEconomyRules.AddUnit(s,"Empire_Swordsman",1,new CrownCell(4,2),false);
                var basis=CrownBoardRules.UnitData(hero);int hp=basis.Hp,move=basis.Move;
                Check(hero.Skills.Any(x=>x.Id=="robinhood-aim"),"aim is innate");
                Check(CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId="robinhood-snipe",Target=enemy.Id,Destination=enemy.Cell})!=null,"unowned snipe rejected");
                Buy(s,hero,"ELLIOTT-ENDURANCE");Check(CrownBoardRules.UnitData(hero).Hp==hp+5 && CrownBoardRules.UnitData(hero).Move==move+1,"endurance exact deltas");
                Check(CrownBoardRules.UnitData(other).Hp==hp && CrownBoardRules.UnitData(other).Move==move,"instance isolation");
                Check(CrownHeroRules.UpgradeProblem(s,hero,"ELLIOTT-ENDURANCE")!=null,"duplicate upgrade rejected");
                hero.Sp=20;int beforeMove=CrownBoardRules.UnitData(hero).Move;
                Check(CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId="robinhood-aim",Destination=hero.Cell})==null,"aim casts");
                Check(hero.Sp==0 && !hero.Acted && CrownBuffRules.SkillStatusTurns(s,hero,"robinhood-aim")==2,"aim cost, no attack action, duration");
                var aimed=CrownBoardRules.UnitData(hero);
                Check(aimed.Move==beforeMove-2 && new CrownAttackProfile(aimed,"Empire_RobinHood_PrimaryAttack").MaxRange==4,"aim move/ranged reach");
                Check(new CrownAttackProfile(aimed,"Empire_RobinHood_MeleeAttack").MaxRange==1,"aim does not extend melee counter reach");
                Check(aimed.VisualId=="Empire_RobinHood_Level1_Aiming","aim model selected");
                var d=Payload(hero,enemy);try{Check(d.RollInfo.Mode==CrownAttackRollMode.Normal,"aim cancels shield disadvantage with one layer");}finally{d.CollectToPool();}
                Check(CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId="robinhood-aim",Destination=hero.Cell})!=null,"active aim cannot refresh");
                CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnEnded,player:0);
                Check(CrownBuffRules.SkillStatusTurns(s,hero,"robinhood-aim")==2,"aim persists first end");
                s.Armies[0].Info.OwnTurn=2;CrownBuffRules.Dispatch(s,CrownCombatEventKind.OwnTurnEnded,player:0);
                Check(CrownBuffRules.SkillStatusTurns(s,hero,"robinhood-aim")==0 && CrownBoardRules.UnitData(hero).Move==beforeMove && CrownBoardRules.UnitData(hero).VisualId=="Empire_RobinHood_Level1","aim expiry restores both sources/model");
                Buy(s,hero,"ROBINHOOD-GIANT_SLAYER");enemy.Hp=40;
                d=Payload(hero,enemy);try{Check(d.Bonus==2,"giant slayer uses current HP with common integer damage");}finally{d.CollectToPool();}
                enemy.Hp=10;d=Payload(hero,enemy);try{Check(d.Bonus==0,"giant slayer recalculates as target loses health");}finally{d.CollectToPool();}
                Buy(s,hero,"ROBINHOOD-BULLSEYE");
                var ranged=CrownEconomyRules.AddUnit(s,"Empire_Archer",1,new CrownCell(5,2),false);
                d=Payload(hero,ranged);try{Check(d.Bonus==CrownAttackDynamicRules.HealthBonus(ranged.Hp,6),"bullseye not applied without final advantage");}finally{d.CollectToPool();}
                Buy(s,hero,"ROBINHOOD-COUNTER_ARCHERY");
                d=Payload(hero,ranged);try{Check(d.RollInfo.Mode==CrownAttackRollMode.Advantage && d.Bonus==10+CrownAttackDynamicRules.HealthBonus(ranged.Hp,6),"counter archery and bullseye compose");}finally{d.CollectToPool();}
                Buy(s,hero,"ROBINHOOD-SNIPE");Buy(s,hero,"ROBINHOOD-VOLLEY");
                Check(hero.Skills.Count(x=>x.Id=="robinhood-snipe")==1 && hero.Skills.Count(x=>x.Id=="robinhood-volley")==1,"upgrades grant exactly one active skill");
                Check(CrownAttackDynamicRules.MissingHealthMultiplier(91,100,10,15)==1 && CrownAttackDynamicRules.MissingHealthMultiplier(90,100,10,15)==1.15 && CrownAttackDynamicRules.MissingHealthMultiplier(50,100,10,15)==1.75,"sniper full ten-percent steps without floating boundary drift");
                var volley=DataApi.GetData<CrownSkillCsvData>("robinhood-volley");
                uint rng=s.RandomState;int sp=hero.Sp;
                Check(CrownSkillRules.MaximumRange(s,hero,volley)==4,"volley cast range");
                Check(s.RandomState==rng && hero.Sp==sp,"query is read-only");
                var shot=State();var archer=Hero(shot);Buy(shot,archer,"ROBINHOOD-VOLLEY");
                var friend=CrownEconomyRules.AddUnit(shot,"Empire_Swordsman",0,new CrownCell(4,4),false);
                var foe=CrownEconomyRules.AddUnit(shot,"Empire_Swordsman",1,new CrownCell(5,4),false);
                int friendHp=friend.Hp,foeHp=foe.Hp;archer.Sp=30;
                string volleyError=CrownSkillRules.Execute(shot,new CrownAction{Unit=archer.Id,SkillId=volley.Id,Destination=friend.Cell});
                Check(volleyError==null,"volley permits allied center: "+volleyError);
                Check(friend.Hp<friendHp && foe.Hp<foeHp && archer.Sp==0 && archer.Acted,"volley damages both teams and pays action/SP");
                Check(shot.Events.Count(e=>e.Actor==archer.Id && e.AttackId=="Empire_RobinHood_Volley" && (e.Kind=="散射" || e.Kind=="散射落空"))==5,"volley emits all five arrows");
                var sniperState=State();var sniper=Hero(sniperState);Buy(sniperState,sniper,"ROBINHOOD-SNIPE");
                var wounded=CrownEconomyRules.AddUnit(sniperState,"Empire_Spearman",1,new CrownCell(6,2),false);wounded.Hp=15;
                d=Payload(sniper,wounded,"Snipe");
                try{Check(d.Minimum==14 && d.Maximum==32,"sniper payload scales normal attack using target missing HP");}finally{d.CollectToPool();}
                sniper.Sp=19;uint beforeRandom=sniperState.RandomState;
                Check(CrownSkillRules.Execute(sniperState,new CrownAction{Unit=sniper.Id,SkillId="robinhood-snipe",Target=wounded.Id,Destination=wounded.Cell})!=null && sniper.Sp==19 && sniperState.RandomState==beforeRandom,"SP failure leaves state/random unchanged");
                sniper.Sp=20;
                Check(CrownSkillRules.Execute(sniperState,new CrownAction{Unit=sniper.Id,SkillId="robinhood-snipe",Target=wounded.Id,Destination=wounded.Cell})==null && sniper.Sp==0 && sniper.Acted,"sniper real cast at range four pays action and SP");
                var preset=CrownEconomyRules.AddUnit(sniperState,"Empire_RobinHood",0,new CrownCell(8,8),false,startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"ROBINHOOD-GIANT_SLAYER","ROBINHOOD-SNIPE"}});
                Check(preset.Skills.Count(x=>x.Id=="robinhood-snipe")==1 && CrownBoardRules.UnitData(preset).CombatAttribute(ECrownAttribute.TargetHealthDamagePercent)==6,"startup grants skills and attributes once");
                var restored=UnityEngine.JsonUtility.FromJson<CrownUnitState>(UnityEngine.JsonUtility.ToJson(preset));restored.Id=999;sniperState.Units.Add(restored);CrownAttributeRules.Bind(sniperState,restored);
                Check(restored.HeroUpgrades.SequenceEqual(preset.HeroUpgrades) && CrownBoardRules.UnitData(restored).CombatAttribute(ECrownAttribute.TargetHealthDamagePercent)==6 && restored.Skills.Count(x=>x.Id=="robinhood-snipe")==1,"serialized upgrade restore retains one instance source/skill");
                var defense=State();var dodger=Hero(defense);Buy(defense,dodger,"ROBINHOOD-DODGE");
                var bow=CrownEconomyRules.AddUnit(defense,"Empire_Archer",1,new CrownCell(4,2),false);
                for(int i=0;i<3;i++)
                {
                    var incoming=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(bow),"Empire_Archer_PrimaryAttack"),CrownBoardRules.UnitData(dodger),targetHp:dodger.Hp);
                    try{Check((incoming.RollInfo.Mode==CrownAttackRollMode.Disadvantage)==(i<2),"dodge query attack group "+(i+1));}finally{incoming.CollectToPool();}
                    dodger.Hp=CrownBoardRules.UnitData(dodger).Hp;bow.Acted=false;
                    Check(CrownCombatRules.Resolve(defense,bow,dodger,dodger.Cell,false),"real dodge attack group "+(i+1));
                }
                CrownBuffRules.Dispatch(defense,CrownCombatEventKind.OwnTurnStarted,player:0);
                Check(CrownAttackRollRules.Incoming(ECrownAttackTag.Ranged,CrownBoardRules.UnitData(bow).Tags,CrownBoardRules.UnitData(dodger)).Mode==CrownAttackRollMode.Disadvantage,"dodge resets on own turn");
                Buy(defense,dodger,"ROBINHOOD-SWORDSMANSHIP");
                d=Payload(dodger,bow,"MeleeAttack",true);try{Check(d.Bonus==8,"first melee counter bonus");}finally{d.CollectToPool();}
                d=Payload(dodger,bow,"MeleeAttack");try{Check(d.Bonus==0,"ordinary melee attack gets no counter bonus");}finally{d.CollectToPool();}
                dodger.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.MeleeCounterRounds,ReceivedAttackRounds=1});
                d=Payload(dodger,bow,"MeleeAttack",true);try{Check(d.Bonus==0,"second melee counter gets no bonus");}finally{d.CollectToPool();}
                CrownBuffRules.Dispatch(defense,CrownCombatEventKind.OwnTurnStarted,player:0);
                d=Payload(dodger,bow,"MeleeAttack",true);try{Check(d.Bonus==8,"first counter resets");}finally{d.CollectToPool();}
                foreach(string lang in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(lang);
                    foreach(var id in DataApi.GetData<CrownHeroCsvData>("ROBINHOOD").UpgradeIds)
                    {var u=DataApi.GetData<CrownHeroUpgradeCsvData>(id);Check(!u.Description.Contains("{") && AssetDatabase.FindAssets(u.IconKey+" t:Texture2D").Length>0,lang+" upgrade description/icon "+id);}
                    foreach(string id in new[]{"robinhood-aim","robinhood-snipe","robinhood-volley"})Check(!CrownSkillRules.Description(DataApi.GetData<CrownSkillCsvData>(id)).Contains("{"),lang+" skill text "+id);
                }
                for(int level=1;level<=5;level++)
                {
                    var modelUnit=new CrownUnitState{UnitId="Empire_RobinHood",HeroLevel=level};
                    Check(CrownUnitModelRules.Select(modelUnit.UnitId,unit:modelUnit).Id=="Empire_RobinHood_Level"+level,"normal level model "+level);
                    modelUnit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.TimedAttributes,SourceId="skill-status:robinhood-aim"});
                    Check(CrownUnitModelRules.Select(modelUnit.UnitId,unit:modelUnit).Id=="Empire_RobinHood_Level"+level+"_Aiming","aim level model "+level);
                }
                string result="PASS "+checks.Count+" checks; Edit Mode only";
                File.WriteAllText("AutoDoc/Temp/2026-11-09-RobinHood-Rules-Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,checks},Newtonsoft.Json.Formatting.Indented));
                return result;
            }
            finally
            {
                foreach(var s in states){foreach(var u in s.Units)u.CollectToPool();s.Units.Clear();}
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
    }
}
