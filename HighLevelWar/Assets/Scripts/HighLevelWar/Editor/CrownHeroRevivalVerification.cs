using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownHeroRevivalVerification
    {
        private static void Check(bool condition,string label)
        {
            if(!condition)throw new InvalidOperationException("Hero revival: "+label);
        }

        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var oldLanguage=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            var original=ObjectPool<CrownBattleComponent>.Alloc();
            var restored=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                var state=original.State=Fixture();
                var home=state.Buildings[0];
                var startGold=state.Armies[0].Economy.Gold;
                Check(Execute(original,new CrownAction{Kind=CrownActionKind.Recruit,RecruitId="Empire_Morgan",Building=home.Id,
                    Destination=new CrownCell(2,2),HasRecruitPlacement=true})==null,"recruit via normal action");
                var hero=state.Units.Single(u=>u.UnitId=="Empire_Morgan");int id=hero.Id;
                Check(state.Armies[0].Economy.Gold==startGold-50 && home.RecruitmentUsedThisTurn,"first recruitment cost and quota");
                var second=CrownEconomyRules.AddUnit(state,"Empire_RobinHood",0,new CrownCell(15,2),false);
                typeof(CrownHeroRules).GetMethod("GrantExperience",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)
                    .Invoke(null,new object[]{hero,341L});
                Check(Execute(original,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Unit=id,HeroUpgradeId="MORGAN-ESSENCE"})==null,"purchase real upgrade");
                hero.Sp=17;hero.UsedFirstAttackModes=1;
                int slot=hero.Skills.FindIndex(x=>x.Id=="morgan-life-drain");var skill=hero.Skills[slot];skill.ReadyOwnTurn=9;hero.Skills[slot]=skill;
                hero.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.LifeDrainProgress,Stacks=13,ExpiresOnOwnTurn=int.MaxValue});
                hero.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.MeleeCounterRounds,ReceivedAttackRounds=1});
                state.Intel[1].RevealedUnits.Add(id);
                CrownAttributeRules.SetTemporary(hero,new CrownAttributeSource{Id="revival-test:permanent",Changes={
                    new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=7,Multiplier=1}}});
                var growth=(hero.HeroLevel,hero.HeroExperience,hero.HeroUpgradePoints);
                int maxHealth=CrownBoardRules.UnitData(hero).Hp;
                string skills=string.Join("|",hero.Skills.Select(x=>x.Id+"/"+x.SlotKey+"/"+x.SlotOrder+"/"+x.ReadyOwnTurn));
                int nextId=state.NextUnitId;
                CrownBuffRules.ApplyFrozen(state,hero);CrownTemporaryShieldRules.Add(state,hero,10);
                Kill(state,hero);
                Check(!state.Units.Contains(hero) && state.FallenHeroes.Single()==hero && state.NextUnitId==nextId,"death transfers original instance once");
                Check(CrownHeroRules.HeroInSlot(state,0,0,out _)==hero && CrownHeroRules.HeroInSlot(state,0,1,out _)==second,"first and second slots stable");
                Check(CrownHeroRules.OccupiedSlots(state,0)==2 && CrownHeroRules.OwnedOrPending(state,0,hero.UnitId) &&
                    !CrownHeroRules.OwnedOrPending(state,1,hero.UnitId) && CrownHeroRules.RecruitProblem(state,home,"Empire_George")!=null,"permanent slots, identity and owner isolation");
                Check(CrownHeroRules.RevivalCost(state,hero)==300,"initial price");
                Check(hero.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeCounterRounds) && !state.Intel[1].RevealedUnits.Contains(id),"turn use retained, previous reveal released");
                var legacy=JsonUtility.FromJson<CrownBattleState>("{\"Units\":[{\"Id\":42,\"UnitId\":\"Empire_Morgan\",\"Owner\":1,\"Hp\":10,\"HeroLevel\":2}],\"Buildings\":[]}");
                Check(legacy.FallenHeroes.Count==0 && CrownHeroRules.HeroInSlot(legacy,1,0,out _)?.Id==42,"legacy living roster with no revival fields");
                legacy.Units[0].CollectToPool();
                Check(!CrownBuffRules.IsFrozen(hero) && !hero.AttributeSources.Exists(a=>a.Id==CrownBuffRules.FrozenSourceId) &&
                    hero.TemporaryShield==0 && hero.Channel==null && hero.Hp==0,"previous life cleared");
                CheckGrowth(hero);
                Check(CrownHeroRules.CanChooseRevival(state,hero),"fallen tab can select with full slots");
                VerifyCard(state,hero,second);

                // Battle snapshots omit map asset and derived caches, like the existing snapshot reader.
                var saved=JsonUtility.ToJson(state);
                var copy=restored.State=JsonUtility.FromJson<CrownBattleState>(saved);copy.ActiveMap=state.ActiveMap;
                foreach(var living in copy.Units)CrownAttributeRules.Bind(copy,living);
                var returned=copy.FallenHeroes.Single();CheckGrowth(returned);
                Check(CrownHeroRules.RevivalCost(copy,returned)==300 && CrownHeroRules.HeroInSlot(copy,0,0,out _)==returned,"dead snapshot round trip");
                var settlement=copy.Buildings[1];var area=copy.ActiveMap.Buildings[1];
                settlement.RecruitmentUsedThisTurn=true;
                var cell=new CrownCell(9,8);var legal=new HashSet<CrownCell>();
                Check(CrownHeroRules.CollectRevivalPlacements(copy,returned,settlement,area,legal) && legal.Contains(cell)
                    && !legal.Contains(new CrownCell(8,8)),"only free footprints at own village, independent of recruitment quota");
                int before=copy.Armies[0].Economy.Gold;
                string Revive(CrownCell at,string site)=>Execute(restored,new CrownAction{Kind=CrownActionKind.ReviveHero,Unit=id,Building=site,Destination=at,HasRecruitPlacement=true});
                Check(Revive(new CrownCell(2,12),settlement.Id)!=null && Revive(new CrownCell(8,8),settlement.Id)!=null &&
                    Revive(copy.ActiveMap.Buildings[2].Anchor,copy.Buildings[2].Id)!=null && copy.Armies[0].Economy.Gold==before,"outside, occupied and foreign targets cost nothing");
                copy.Armies[0].Economy.Gold=299;
                Check(!CrownHeroRules.CanChooseRevival(copy,returned) && Revive(cell,settlement.Id)!=null && copy.Armies[0].Economy.Gold==299,"revalidate funds at commit");
                copy.Armies[0].Economy.Gold=before;
                Check(Execute(restored,new CrownAction{Kind=CrownActionKind.EndTurn})==null && CrownHeroRules.RevivalCost(copy,returned)==300,"opponent turn does not discount");
                Check(Revive(cell,settlement.Id)!=null && copy.FallenHeroes.Contains(returned),"opponent cannot revive this hero");
                Check(Execute(restored,new CrownAction{Kind=CrownActionKind.EndTurn})==null && CrownHeroRules.RevivalCost(copy,returned)==240,"owner turn discounts once");
                Check(!returned.Buffs.Exists(b=>b.Kind==CrownBuffKind.MeleeCounterRounds),"turn use resets on normal own-turn boundary while fallen");
                var army=copy.Armies[0];before=army.Economy.Gold;int recruited=army.Info.Recruited;
                CrownAttributeRules.SetPermanent(copy,0,new CrownAttributeSource{Id="revival-test:research",Changes={
                    new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=9,Multiplier=1}}});
                int revision=copy.Revision;
                var command=new CrownAction{Kind=CrownActionKind.ReviveHero,Revision=revision,Player=0,Unit=id,
                    Building=settlement.Id,Destination=cell,HasRecruitPlacement=true};
                restored.AnnouncedTurnPlayer=0;restored.AnnouncedOwnTurn=army.Info.OwnTurn;
                restored.Commands.Enqueue(command);CrownBattleSystem.TickCommands(restored,0);
                Check(copy.Units.Contains(returned) && copy.FallenHeroes.Count==0 && returned.Cell.Equals(cell) && returned.Acted &&
                    returned.Hp==CrownBoardRules.UnitData(returned).Hp && returned.Hp>maxHealth && copy.NextUnitId==nextId && army.Economy.Gold==before-240 &&
                    army.Info.Recruited==recruited && copy.Events.Exists(e=>e.Spawn?.Id==id && e.Spawn.HeroLevel==returned.HeroLevel),"queued action returns original hero and emits one deployment");
                if(copy.Phase==CrownPhase.Presenting)CrownPresentation.Tick(restored,0,true);
                CheckGrowth(returned);
                Check(CrownActionRules.Execute(copy,command)!=null && Revive(cell,settlement.Id)!=null && army.Economy.Gold==before-240,"stale and repeated commands cannot charge twice");
                Check(CrownHeroRules.HeroInSlot(copy,0,0,out _)==returned && CrownHeroRules.UnitInSlot(copy,0,1)==second.UnitId,"revival preserves slot order");
                var savedLiving=JsonUtility.FromJson<CrownUnitState>(JsonUtility.ToJson(returned));
                try{CheckGrowth(savedLiving);}finally{savedLiving.CollectToPool();}
                Kill(copy,returned);
                Check(CrownHeroRules.RevivalCost(copy,returned)==300 && copy.FallenHeroes.Count==1,"repeat death restarts timer once");
                for(int turn=1;turn<=6;turn++)
                {
                    Check(Execute(restored,new CrownAction{Kind=CrownActionKind.EndTurn})==null &&
                        Execute(restored,new CrownAction{Kind=CrownActionKind.EndTurn})==null,"advance real turns");
                    Check(CrownHeroRules.RevivalCost(copy,returned)==Math.Max(0,300-turn*60),"discount and floor on turn "+turn);
                }
                army.Economy.Gold=0;
                Check(Revive(new CrownCell(2,2),home.Id)==null && army.Economy.Gold==0 && copy.Units.FindAll(u=>u.Id==id).Count==1,"free at zero, choose another stronghold");
                CheckGrowth(returned);
                var otherHero=CrownHeroRules.HeroInSlot(copy,0,1,out _);
                CrownUnitChanges.ChangeOwner(copy,otherHero,1);
                CrownActionRules.Retire(copy,1);
                Check(copy.FallenHeroes.Contains(otherHero) && otherHero.Hp==0 && otherHero.Owner==0 &&
                    CrownHeroRules.HeroInSlot(copy,0,1,out _)==otherHero && CrownHeroRules.RevivalCost(copy,otherHero)==300,
                    "withdrawal under another controller retains the recruiter's slot and hero");
                return "PASS recruitment, retained growth and identity, two slots, full-card binding, legal footprint, cancellation without payment, command revalidation, owner turns, snapshot round trips, repeat death and free revival";

                void CheckGrowth(CrownUnitState subject)
                {
                    Check(subject.Id==id && (subject.HeroLevel,subject.HeroExperience,subject.HeroUpgradePoints)==growth &&
                        subject.HeroUpgrades.SequenceEqual(new[]{"MORGAN-ESSENCE"}) && subject.Sp==17 && subject.UsedFirstAttackModes==1 &&
                        subject.Buffs.Single(b=>b.Kind==CrownBuffKind.LifeDrainProgress).Stacks==13 &&
                        subject.AttributeSources.Count(a=>a.Id=="revival-test:permanent")==1 &&
                        string.Join("|",subject.Skills.Select(x=>x.Id+"/"+x.SlotKey+"/"+x.SlotOrder+"/"+x.ReadyOwnTurn))==skills,"levels, XP, points, upgrade, permanent source, SP, counters and skill cooldowns retained");
                }
            }
            finally
            {
                restored.CollectToPool();original.CollectToPool();
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(oldLanguage))LocApi.SetCurrentLanguage(oldLanguage);
            }
        }

        private static string Execute(CrownBattleComponent battle,CrownAction action)
        {
            action.Player=battle.State.CurrentPlayer;action.Revision=battle.State.Revision;
            string error=CrownActionRules.Execute(battle.State,action);
            battle.AnnouncedTurnPlayer=battle.State.CurrentPlayer;battle.AnnouncedOwnTurn=battle.State.Armies[battle.State.CurrentPlayer].Info.OwnTurn;
            if(battle.State.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
            return error;
        }

        private static void Kill(CrownBattleState state,CrownUnitState hero)
        {
            var enemy=state.Units.Find(u=>u.Owner==1);
            var origin=enemy.Cell;
            enemy.Cell=new CrownCell(hero.Cell.X,hero.Cell.Y+2);enemy.Acted=false;
            try{Check(CrownCombatRules.Resolve(state,enemy,hero,default,false,damageScale:100),"lethal combat resolves");}
            finally{enemy.Cell=origin;}
        }

        private static CrownBattleState Fixture()
        {
            var map=new CrownMapDefinition{Id="hero-revival",Width=24,Height=20};
            map.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Owner=0,Tier=3,Anchor=new CrownCell(2,2)});
            map.Buildings.Add(new CrownBuildingDefinition{Id="village",Owner=0,Tier=1,Anchor=new CrownCell(8,8),Members={new CrownCell(9,8),new CrownCell(10,8)}});
            map.Buildings.Add(new CrownBuildingDefinition{Id="enemy",Headquarters=true,Owner=1,Tier=1,Anchor=new CrownCell(19,16)});
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready,Fog=false,RandomState=42,LocalMultiplayer=true};
            for(int p=0;p<2;p++)
            {
                var army=state.Armies[p];army.Info.Team=p;army.Info.Control=CrownPlayerControl.Local;army.Info.Faction=CrownFaction.Empire;
                army.Info.OwnTurn=1;army.Economy.Gold=army.Economy.Food=2000;
            }
            foreach(var b in map.Buildings)state.Buildings.Add(new CrownBuildingState{Id=b.Id,Owner=b.Owner,Tier=b.Tier});
            CrownEconomyRules.AddUnit(state,"Shared_Priest",0,new CrownCell(8,8),false);
            CrownEconomyRules.AddUnit(state,"Empire_LongbowGuard",1,new CrownCell(19,15),false);
            return state;
        }

        private static void VerifyCard(CrownBattleState state,CrownUnitState fallen,CrownUnitState living)
        {
            var root=new GameObject("Hero roster verification",typeof(RectTransform),typeof(Canvas));
            CrownHeroRosterCardController card=null;
            try
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownHeroRosterCard.prefab").GetComponent<CrownHeroRosterCardView>();
                card=(CrownHeroRosterCardController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownHeroRosterCardController>(),root.transform);
                var view=card.GetComponentInChildren<CrownHeroRosterCardView>(true);int clicked=0;
                card.BindSlot(state,0,0,id=>clicked=id,null);
                Check(view.Select.interactable && ((RectTransform)view.Select.transform).sizeDelta==new Vector2(392,80) &&
                    view.DeathOverlay.gameObject.activeSelf && !view.DeathOverlay.raycastTarget && view.DeathOverlay.texture.width==68 &&
                    view.RevivalPrice.text=="复活 300" && view.Title.text.Contains(fallen.HeroLevel.ToString()) &&
                    view.Name.rectTransform.anchoredPosition.y==0 && !view.Status.gameObject.activeSelf,"fallen card uses approved asset, layout and price");
                view.Select.onClick.Invoke();Check(clicked==fallen.Id && state.FallenHeroes.Contains(fallen),"entire card chooses without paying");
                card.BindSlot(state,0,1,id=>clicked=id,null);view.Select.onClick.Invoke();
                Check(clicked==living.Id && view.Select.interactable && !view.DeathOverlay.gameObject.activeSelf && !view.RevivalCost.gameObject.activeSelf &&
                    !view.Status.gameObject.activeSelf,"rebound card targets live hero with no stale overlay or callback");
            }
            finally{card?.Close();UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
