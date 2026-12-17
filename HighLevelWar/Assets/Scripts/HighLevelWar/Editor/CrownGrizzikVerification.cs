using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;
using BbxCommon.Ui;

namespace HighLevelWar.Editor
{
    public static class CrownGrizzikVerification
    {
        public static string RenderFlightFrames()
        {
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            var previous=RenderTexture.active;Camera camera=null;RenderTexture target=null;Texture2D pixels=null;CrownCombatEffectsController effects=null;
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root=new GameObject("Flight verification",typeof(RectTransform));
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownCombatEffects.prefab").GetComponent<CrownCombatEffectsView>();
                effects=(CrownCombatEffectsController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownCombatEffectsController>(),root.transform);
                camera=new GameObject("Flight evidence",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=90;
                camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.10f,.14f,.18f);camera.cullingMask=1<<30;
                foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
                target=new RenderTexture(480,180,24);target.Create();camera.targetTexture=target;pixels=new Texture2D(480,180,TextureFormat.RGBA32,false);
                string folder="AutoDoc/Temp/Grizzik-FlightFrames";Directory.CreateDirectory(folder);var records=new List<string>();
                foreach(string name in new[]{"OgreBattleAnchor","Bomber","OgreArcher"})
                {
                    var clip=DataApi.GetEnumerator<CrownAnimationData>().Single(a=>a.VisualId=="Goblin_GrizzikFusion_"+name && a.Id.EndsWith("_PrimaryAttack"));
                    var style=CrownProjectileStyles.Resolve(clip.Action,clip,new CrownBattleEvent{AttackId="Goblin_GrizzikFusion_"+name+"_Ranged"},null,null,new Vector2(-2,0),new Vector2(2,0));
                    var flight=new CrownProjectileFlight{HasProjectile=true,SpriteKey=style.SpriteKey,Size=style.Size,TetherKey=style.TetherKey,ReturnsToCaster=style.ReturnProjectile};
                    flight.Configure(new Vector2(-2,0),new Vector2(2,0),style,0);
                    float[] times=style.ReturnProjectile?new[]{.02f,.25f,.5f,.9f,1.1f,1.5f,1.9f,2.1f}:new[]{.02f,.3f,.6f,.9f};
                    for(int frame=0;frame<times.Length;frame++)
                    {
                        effects.ClearImages();float seconds=flight.FlightSeconds*times[frame];flight.Advance(seconds);
                        if(flight.Visible)
                        {
                            var image=effects.Effects.Projectile;image.sprite=ResourceApi.LoadSprite(flight.SpriteKey);image.enabled=true;image.preserveAspect=true;
                            image.rectTransform.sizeDelta=Vector2.one*flight.Size;image.rectTransform.anchoredPosition=flight.Position*48;
                            image.rectTransform.localRotation=Quaternion.Euler(0,0,flight.RotationAt(seconds));image.color=Color.white;
                            if(!string.IsNullOrEmpty(flight.TetherKey))effects.DrawTether(flight,seconds,Vector2.zero,ResourceApi.LoadSprite(flight.TetherKey));
                        }
                        foreach(var visual in effects.GetComponentsInChildren<CrownSpriteVisual>(true))visual.Refresh();
                        UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,480,180),0,0);pixels.Apply();
                        File.WriteAllBytes(folder+"/"+name+"-"+frame+".png",pixels.EncodeToPNG());
                        records.Add(name+" frame="+frame+" x="+flight.Position.x+" visible="+flight.Visible+" links="+effects.Effects.TetherLinks.Count(l=>l.enabled));
                    }
                    flight.Reset();if(flight.TetherKey!=null || flight.Visible)throw new InvalidOperationException("Reused flight retained tether");
                }
                File.WriteAllLines(folder+"/states.txt",records);return records.Count+" actual flight samples and pooled tether reset verified";
            }
            finally
            {
                effects?.Close();if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(target!=null)UnityEngine.Object.DestroyImmediate(target);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }
        public static string RunUi()
        {
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;var previous=RenderTexture.active;
            var controllers=new List<CrownHeroUpgradeChoiceController>();var views=new List<CrownHeroUpgradeChoiceView>();
            GameObject root=null;Camera camera=null;RenderTexture target=null;Texture2D pixels=null;CrownAttributeTooltipController tooltip=null;
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                root=new GameObject("Hero upgrade verification",typeof(RectTransform),typeof(Canvas));
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                const int evidenceWidth=880,evidenceHeight=240;
                camera=new GameObject("Evidence camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=120;
                camera.transform.position=new Vector3(385,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.07f);camera.cullingMask=1<<30;canvas.worldCamera=camera;
                target=new RenderTexture(evidenceWidth,evidenceHeight,24);target.Create();camera.targetTexture=target;pixels=new Texture2D(evidenceWidth,evidenceHeight,TextureFormat.RGBA32,false);
                var events=new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
                var tooltipPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownAttributeTooltip.prefab").GetComponent<CrownAttributeTooltipView>();
                tooltip=(CrownAttributeTooltipController)UiApi.OpenUiController(tooltipPrefab,UiApi.GetUiControllerTypeId<CrownAttributeTooltipController>(),root.transform,false);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownHeroUpgradeChoice.prefab").GetComponent<CrownHeroUpgradeChoiceView>();
                var hero=CrownHeroRules.Definition("Goblin_Grizzik");var options=hero.UpgradeIds.Select(id=>DataApi.GetData<CrownHeroUpgradeCsvData>(id)).ToArray();int clicks=0;
                void Preview(int _,string id){var selected=options.FirstOrDefault(o=>o.Id==id);for(int i=0;i<controllers.Count;i++)controllers[i].SetLockPreview(CrownHeroRules.UpgradesConflict(selected,options[i]));}
                void Bind(int i,bool learned=false,bool locked=false)
                {var cell=CrownHeroUpgradeLayout.Cell(hero.UpgradeIds,i);controllers[i].Bind(options[i],1,i,options.Length,!learned&&!locked,learned,locked,(_,__)=>clicks++,Preview,cell.y,cell.x,2);}
                for(int i=0;i<options.Length;i++)
                {
                    var c=(CrownHeroUpgradeChoiceController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownHeroUpgradeChoiceController>(),root.transform);
                    controllers.Add(c);views.Add(c.GetComponentInChildren<CrownHeroUpgradeChoiceView>(true));Bind(i);
                    if(views[i].Name.text.StartsWith("CROWN_"))throw new InvalidOperationException("Unlocalized upgrade "+options[i].Id);
                }
                void Capture(string name)
                {
                    tooltip.Hide();foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
                    Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,evidenceWidth,evidenceHeight),0,0);pixels.Apply();
                    File.WriteAllBytes("AutoDoc/Temp/Grizzik-"+name+".png",pixels.EncodeToPNG());
                }
                Capture("Upgrades-TwoRows");
                int first=Array.FindIndex(options,option=>option.Id=="GRIZZIK-S1-WANDERER");
                int opposite=Array.FindIndex(options,option=>option.Id=="GRIZZIK-S2-WANDERER");
                if(first<0 || opposite<0 || !views[first].Name.text.Contains("Ⅰ") || !views[opposite].Name.text.Contains("Ⅱ"))throw new InvalidOperationException("Localized Wanderer upgrade slots are missing");
                var pointer=new UnityEngine.EventSystems.PointerEventData(events);
                views[first].Hover.OnHover?.Invoke(pointer);
                if(!views[opposite].Lock.gameObject.activeSelf || !views[opposite].LockMask.gameObject.activeSelf || views[1].Lock.gameObject.activeSelf)throw new InvalidOperationException("Icon hover must preview only the opposite same-type lock");
                Capture("Upgrades-LockPreview");
                UnityEngine.EventSystems.ExecuteEvents.Execute(views[first].Icon.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
                if(views[opposite].Lock.gameObject.activeSelf)throw new InvalidOperationException("Hover exit retained preview");
                views[first].Select.onClick.Invoke();if(clicks!=1)throw new InvalidOperationException("Upgrade callback did not fire exactly once");
                Bind(first,true);Bind(opposite,locked:true);Capture("Upgrades-Locked");
                controllers[opposite].Hide();controllers[opposite].Show();Bind(opposite,locked:true);
                if(!views[opposite].Lock.gameObject.activeSelf || views[opposite].Select.gameObject.activeSelf)throw new InvalidOperationException("Lock state lost across hide/show");
                return options.Length+" UI choices: row layout, localization, icon hover/exit, technology-style mask, click callback and hide/show passed";
            }
            finally
            {
                foreach(var c in controllers)c.Close();tooltip?.Close();if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(target!=null)UnityEngine.Object.DestroyImmediate(target);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();var states=new List<CrownBattleState>();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
            CrownBattleState State()
            {
                var map=new CrownMapDefinition{Id="grizzik-verification",Width=18,Height=18};
                var s=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Goblin,Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},
                    new CrownArmyState{Info={Faction=CrownFaction.Empire,Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                states.Add(s);CrownEconomyRules.AddUnit(s,"Shared_Priest",1,new CrownCell(17,17),false);return s;
            }
            CrownUnitState Hero(CrownBattleState s)=>CrownEconomyRules.AddUnit(s,"Goblin_Grizzik",0,new CrownCell(5,5),false);
            static CrownUnitSkillState[] Slots(CrownUnitState unit)=>unit.Skills.Where(skill=>skill.SlotKey is "GRIZZIK-S1" or "GRIZZIK-S2").ToArray();
            void Buy(CrownBattleState s,CrownUnitState hero,string suffix)
            {hero.HeroUpgradePoints=20;string error=CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,Revision=s.Revision,Unit=hero.Id,HeroUpgradeId="GRIZZIK-"+suffix});Check(error==null,"buy "+suffix+": "+error);}
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                CrownHeroRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();CrownSummonRules.ValidateCatalog();Check(true,"all production catalogs validate");
                var pursuer=DataApi.GetData<CrownAnimationData>("Goblin_GrizzikFusion_WandererPursuer_PrimaryAttack");
                var pursuerAttack=DataApi.GetData<CrownAttackCsvData>("Goblin_GrizzikFusion_WandererPursuer_Ranged");
                var javelin=CrownProjectileCsvData.Require("Projectile_GOB_JAV_Projectile");
                var start=Vector2.zero;
                var end=new Vector2(3,0);
                var style=CrownProjectileStyles.Resolve(pursuerAttack.ResolveProjectileId(pursuer.ActionSettings),
                    pursuer,new CrownBattleEvent{AttackId=pursuerAttack.Id},null,null,start,end);
                Check(javelin.Speed==7f && javelin.ArcHeight==.16f && style.SpriteKey==javelin.SpriteKey &&
                    Mathf.Approximately(style.Speed,javelin.Speed*.7f) &&
                    Mathf.Approximately(style.ArcHeight,javelin.ArcHeight+.06f),"Pursuer uses its own slower and slightly higher javelin");
                var originalFlight=new CrownProjectileFlight();
                originalFlight.Configure(start,end,javelin.ArcHeight,javelin.Speed,0);
                var pursuerFlight=new CrownProjectileFlight();
                pursuerFlight.Configure(start,end,style,0);
                Check(pursuerFlight.FlightSeconds>originalFlight.FlightSeconds &&
                    pursuerFlight.Point(.5f).y>originalFlight.Point(.5f).y,"Pursuer javelin travels longer and higher between the same endpoints");
                var definition=CrownHeroRules.Definition("Goblin_Grizzik");Check(definition!=null && CrownHeroRules.Roster(CrownFaction.Goblin).Contains(definition),"goblin roster contains Grizzik");
                var layout=CrownHeroUpgradeLayout.Size(definition.UpgradeIds);Check(layout.x==7 && layout.y==2,"two explicit rows of seven");
                for(int i=0;i<7;i++)Check(CrownHeroUpgradeLayout.Cell(definition.UpgradeIds,i)==new UnityEngine.Vector2Int(i,0) && CrownHeroUpgradeLayout.Cell(definition.UpgradeIds,i+7)==new UnityEngine.Vector2Int(i,1),"symmetric registered column "+i);
                var s=State();var hero=Hero(s);Check(Slots(hero).Length==0,"empty slots grant no summon");
                Buy(s,hero,"S1-WARRIOR");Check(Slots(hero).Single().Id=="grizzik-summon-warrior","first upgrade grants summon skill");
                Check(CrownHeroRules.UpgradeProblem(s,hero,"GRIZZIK-S2-WARRIOR")!=null,"cross-slot matching type locked");
                int before=s.Units.Count;var summon=DataApi.GetData<CrownSkillCsvData>(Slots(hero)[0].Id);
                uint rng=s.RandomState;
                Check(CrownSkillRules.MaximumRange(s,hero,summon)==1 && CrownSkillRules.Error(s,hero,summon,null,new CrownCell(6,5))==null &&
                    CrownSkillRules.Error(s,hero,summon,null,new CrownCell(6,6))!=null && CrownSkillRules.Error(s,hero,summon,null,hero.Cell)!=null,"summon range exactly one cardinal cell");
                Check(rng==s.RandomState,"preview does not consume randomness");
                var cell=new CrownCell(6,5);
                Check(CrownSkillRules.Execute(s,new CrownAction{Unit=hero.Id,SkillId=summon.Id,Destination=cell})==null,"formal skill summon succeeds");
                var troop=s.Units.Last();Check(s.Units.Count==before+1 && troop.UnitId=="Goblin_GrizzikFusion_Warrior" && !troop.Acted && !troop.Moved && troop.MovementSpent==0,"controlled unit can act immediately");
                Check(hero.Sp==30 && hero.Acted && Slots(hero)[0].ReadyOwnTurn==4,"summon pays SP/action and three-turn cooldown once");
                Check(s.Events.Any(e=>e.Spawn?.Id==troop.Id && !e.Spawn.Acted),"summon snapshot is ready for action");
                int cooldown=Slots(hero)[0].ReadyOwnTurn;
                Buy(s,hero,"S1-ARCHER");Check(Slots(hero).Length==1 && Slots(hero)[0].Id=="grizzik-summon-ranger" && Slots(hero)[0].ReadyOwnTurn==cooldown,"fusion replaces skill and preserves slot cooldown");
                Check(troop.UnitId=="Goblin_GrizzikFusion_Warrior","existing summon freezes its recipe");
                Buy(s,hero,"S2-SPEARMAN");Check(Slots(hero).Length==2 && Slots(hero)[1].ReadyOwnTurn==0,"second slot owns independent cooldown");
                var restoredHero=JsonUtility.FromJson<CrownUnitState>(JsonUtility.ToJson(hero));
                try{CrownHeroSummonRules.Synchronize(restoredHero);var slots=Slots(restoredHero);Check(slots.Length==2 && slots[0].ReadyOwnTurn==cooldown && slots[1].SlotKey=="GRIZZIK-S2","serialized hero synchronization retains two slots and cooldown");}
                finally{restoredHero.CollectToPool();}
                Buy(s,hero,"S1-BOAR");Check(CrownHeroRules.GroupFull(hero,DataApi.GetData<CrownHeroUpgradeCsvData>("GRIZZIK-S1-OGRE")) && CrownHeroRules.UpgradeProblem(s,hero,"GRIZZIK-S1-OGRE")!=null,"fourth component rejected");
                bool rejected=false;try{CrownHeroRules.ValidateUpgradeSelection(new[]{"GRIZZIK-S1-WARRIOR","GRIZZIK-S2-WARRIOR"});}catch(ArgumentException){rejected=true;}Check(rejected,"startup cross-slot conflict rejected");
                var recipes=DataApi.GetEnumerator<CrownSummonRecipeCsvData>().ToArray();Check(recipes.Length==63 && recipes.Count(r=>r.Components.Length==1)==7 && recipes.Count(r=>r.Components.Length==2)==21 && recipes.Count(r=>r.Components.Length==3)==35,"exactly 7+21+35 legal recipes");
                var wandererState=State();var wandererHero=Hero(wandererState);
                Buy(wandererState,wandererHero,"S1-WANDERER");Buy(wandererState,wandererHero,"S2-WARRIOR");
                var wandererSlot=DataApi.GetData<CrownSkillCsvData>(Slots(wandererHero)[0].Id);
                var otherSlot=DataApi.GetData<CrownSkillCsvData>(Slots(wandererHero)[1].Id);
                var farCell=new CrownCell(9,5);
                Check(CrownSkillRules.MaximumRange(wandererState,wandererHero,wandererSlot)==4 &&
                    CrownSkillRules.MaximumRange(wandererState,wandererHero,otherSlot)==1 &&
                    CrownSkillRules.Error(wandererState,wandererHero,wandererSlot,null,farCell)==null &&
                    CrownSkillRules.Error(wandererState,wandererHero,wandererSlot,null,new CrownCell(10,5))!=null &&
                    CrownSkillRules.Error(wandererState,wandererHero,otherSlot,null,farCell)!=null,
                    "Wanderer extends only its slot by three cells");
                Check(CrownSkillRules.Execute(wandererState,new CrownAction{Unit=wandererHero.Id,SkillId=wandererSlot.Id,Destination=farCell})==null &&
                    wandererHero.Sp==30,"Wanderer summons at four cells and pays 20 SP");
                var reversedState=State();var reversedHero=Hero(reversedState);Buy(reversedState,reversedHero,"S2-OGRE");Buy(reversedState,reversedHero,"S1-WARRIOR");
                Check(Slots(reversedHero).Select(skill=>skill.SlotKey).SequenceEqual(new[]{"GRIZZIK-S1","GRIZZIK-S2"}),"skill slots remain in registered order when second slot purchased first");
                var typeNames=new Dictionary<string,string>{{"W","WARRIOR"},{"S","SPEARMAN"},{"A","ARCHER"},{"B","BOMBER"},{"P","BOAR"},{"O","OGRE"},{"R","WANDERER"}};
                var tactics=CrownSetupRules.Role("goblin-captain").Tactics;
                foreach(var recipe in recipes)
                {
                    var test=State();var a=CrownEconomyRules.AddUnit(test,"Goblin_Grizzik",0,new CrownCell(5,5),false,startup:new CrownUnitStartupData{HeroLevel=recipe.Components.Length});var b=CrownEconomyRules.AddUnit(test,"Goblin_Grizzik",0,new CrownCell(10,10),false);
                    foreach(var token in recipe.Components)a.HeroUpgrades.Add("GRIZZIK-S1-"+typeNames[token]);
                    foreach(var token in recipe.Components.Reverse())b.HeroUpgrades.Add("GRIZZIK-S2-"+typeNames[token]);
                    CrownHeroSummonRules.Synchronize(a);CrownHeroSummonRules.Synchronize(b);
                    Check(Slots(a).Single().Id==recipe.SkillId && Slots(b).Single().Id==recipe.SkillId,"order-independent recipe in both slots "+recipe.Id);
                    var skill=DataApi.GetData<CrownSkillCsvData>(recipe.SkillId);var summonDef=DataApi.GetData<CrownSummonCsvData>(skill.SummonId);var unit=DataApi.GetData<CrownUnitCsvData>(summonDef.UnitId);
                    bool wanderer=recipe.Components.Contains("R"),warrior=recipe.Components.Contains("W"),
                        spear=recipe.Components.Contains("S"),boar=recipe.Components.Contains("P"),hasOgre=recipe.Components.Contains("O");
                    Check(tactics.Unit(unit.Id)?.PrimaryAttackId==unit.AttackIds[0] && tactics.Behavior(unit.Id)!=null,"AI summon tactics "+recipe.Id);
                    var attacks=unit.AttackIds.Select(id=>DataApi.GetData<CrownAttackCsvData>(id)).ToArray();
                    var melee=attacks.Single(attack=>(attack.Tags&ECrownAttackTag.Melee)!=0);
                    bool archer=recipe.Components.Contains("A"),bomber=recipe.Components.Contains("B");
                    int expectedHp=16+(wanderer?2:0)+(warrior?5:0)+(spear?5:0)+(archer?2:0)+(bomber?2:0)+(boar?8:0);
                    Check(unit.Hp==expectedHp,"fusion health "+recipe.Id);
                    int meleeMin=5+(wanderer?1:0)+(warrior?3:0)+(spear?2:0)+(boar?2:0)+(bomber?2:0);
                    int meleeMax=7+(wanderer?2:0)+(warrior?5:0)+(spear?3:0)+(boar?3:0)+(bomber?3:0);
                    int meleeMultiplier=hasOgre?3:1;
                    Check(melee.DamageMin==meleeMin && melee.DamageMax==meleeMax,"fusion melee "+recipe.Id);
                    var ranged=attacks.SingleOrDefault(attack=>(attack.Tags&ECrownAttackTag.Ranged)!=0);
                    Check((ranged!=null)==(archer || bomber && !warrior && !spear),"fusion ranged routes "+recipe.Id);
                    int rangedMin=0,rangedMax=0;
                    if(ranged!=null)
                    {
                        rangedMin=5+(archer?2:0)+(bomber?1:0)+(boar?1:0)+(wanderer?1:0);
                        rangedMax=8+(archer?3:0)+(boar?2:0)+(wanderer?2:0)+(bomber?2:0);
                        Check(ranged.MinRange==2 && ranged.MaxRange==(archer && recipe.Id!="WandererThunderRider"?3:2),"fusion ranged reach "+recipe.Id);
                        Check(ranged.DamageMin==rangedMin && ranged.DamageMax==rangedMax,"fusion base ranged damage "+recipe.Id);
                    }
                    int cost=20+(boar?5:0)+(hasOgre?30:0)+(bomber?5:0);
                    Check(skill.SpCost==cost && CrownSkillRules.MaximumRange(test,a,skill)==(wanderer?4:1) &&
                        unit.Armor==(warrior?3:0)+(spear?1:0) && unit.Move==(boar?5:4),"fusion summon cost and movement "+recipe.Id);
                    Check(!skill.Description.Contains("{") && !skill.DisplayName.StartsWith("CROWN_"),"configured description resolves "+recipe.Id);
                    Check(skill.IconKey!=unit.AvatarKey && ResourceApi.LoadSprite(skill.IconKey)!=null && ResourceApi.LoadSprite(unit.AvatarKey)!=null && unit.IsSummon && unit.Supply==0,"independent skill icon and transparent avatar for nonrecruitable summon "+recipe.Id);
                    int startSp=a.Sp;Check(CrownSkillRules.Execute(test,new CrownAction{Unit=a.Id,SkillId=skill.Id,Destination=new CrownCell(6,5)})==null && a.Sp==startSp-cost && a.Acted && Slots(a).Single().ReadyOwnTurn==4,"spawn recipe "+recipe.Id);
                    var spawned=test.Units.Last();Check(CrownSummonRules.Controlled(spawned) && CrownBoardRules.Footprint(spawned).Width==(recipe.Components.Contains("O")?2:1),"controlled footprint "+recipe.Id);
                    var stats=CrownBoardRules.UnitData(spawned);
                    int finalHp=(int)Math.Round(expectedHp*(hasOgre?2.5:1),MidpointRounding.AwayFromZero);
                    Check(stats.Hp==finalHp && spawned.Hp==finalHp,"fusion starting and maximum health "+recipe.Id);
                    var meleeProfile=new CrownAttackProfile(stats,melee.Id);
                    Check(CrownAttackRules.Bonus(meleeProfile,ECrownUnitTag.Flying)==(archer?3:0)+(spear?6:0),"melee flying bonus "+recipe.Id);
                    Check(meleeProfile.Minimum==meleeMin*meleeMultiplier && meleeProfile.Maximum==meleeMax*meleeMultiplier,"effective fusion melee "+recipe.Id);
                    if(ranged!=null)
                    {
                        var rangedProfile=new CrownAttackProfile(stats,ranged.Id);
                        Check(CrownAttackRules.Bonus(rangedProfile,ECrownUnitTag.Flying)==(archer?3:0),"ranged flying bonus "+recipe.Id);
                        double multiplier=hasOgre?2:1;
                        Check(rangedProfile.Minimum==Math.Round(rangedMin*multiplier,MidpointRounding.AwayFromZero) &&
                            rangedProfile.Maximum==Math.Round(rangedMax*multiplier,MidpointRounding.AwayFromZero),"effective fusion ranged "+recipe.Id);
                    }
                    Check(summonDef.CanActOnSpawn && !spawned.Acted && !spawned.Moved && spawned.MovementSpent==0 && CrownBoardRules.MovementRemaining(spawned)==stats.Move,"controlled movement "+recipe.Id);
                    Check(CrownAttackRules.Available(test,spawned,1,counter:true).HasValue,"controlled counterattack "+recipe.Id);
                    foreach(var subject in test.Units)subject.CollectToPool();test.Units.Clear();states.Remove(test);
                }
                var presentation=new CrownBattleComponent{State=s,AnnouncedTurnPlayer=s.CurrentPlayer,AnnouncedOwnTurn=s.Armies[s.CurrentPlayer].Info.OwnTurn};
                try
                {
                    CrownPresentation.SetResourcesEnabled(presentation,false);CrownPresentation.Capture(presentation);
                    var visual=presentation.VisualUnits.Single(u=>u.Id==hero.Id);
                    Check(visual.Skills.Count==hero.Skills.Count && visual.Skills.Select(x=>x.SlotKey+":"+x.SlotOrder+":"+x.ReadyOwnTurn).SequenceEqual(hero.Skills.Select(x=>x.SlotKey+":"+x.SlotOrder+":"+x.ReadyOwnTurn)),"presentation snapshot preserves slot identity, order and cooldown");
                    var destination=new CrownCell(7,5);
                    var target=CrownEconomyRules.AddUnit(s,"Shared_Priest",1,new CrownCell(8,5),false);
                    Check(CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.Wait,Unit=troop.Id,Player=0,Revision=s.Revision,
                        Destination=destination,Path=new List<CrownCell>{destination}})==null && troop.Moved && !troop.Acted,"move immediately after summon");
                    Check(CrownPresentation.Skip(presentation) && s.Phase==CrownPhase.Ready,"movement presentation completes");
                    int initialHp=target.Hp;
                    Check(CrownActionRules.Execute(s,new CrownAction{Kind=CrownActionKind.Attack,Unit=troop.Id,Player=0,Revision=s.Revision,
                        Destination=troop.Cell,Target=target.Id,Path=new List<CrownCell>()})==null && troop.Acted && target.Hp<initialHp,
                        "attack after moving on the summoning turn");
                }
                finally{CrownPresentation.ClearAllSnapshots(presentation);presentation.State=null;presentation.CollectToPool();}
                var cycle=State();
                var king=CrownEconomyRules.AddUnit(cycle,"Goblin_Grizzik",0,new CrownCell(5,5),false,
                    startup:new CrownUnitStartupData{HeroLevel=5,HeroUpgradeIds=new[]{"GRIZZIK-S1-OGRE","GRIZZIK-S1-BOAR",
                        "GRIZZIK-S1-BOMBER","GRIZZIK-S2-WARRIOR","GRIZZIK-S2-SPEARMAN"}});
                var pair=Slots(king);
                Check(king.Sp==70 && CrownSkillRules.Execute(cycle,new CrownAction{Unit=king.Id,SkillId=pair[0].Id,Destination=new CrownCell(6,5)})==null &&
                    king.Sp==10,"level five 60 SP fusion");
                var second=new CrownAction{Unit=king.Id,SkillId=pair[1].Id,Destination=new CrownCell(4,5)};
                CrownEconomyRules.BeginTurn(cycle);
                Check(king.Sp==19 && CrownSkillRules.Execute(cycle,second)!=null && !king.Acted && king.Sp==19,"second slot one SP short on turn two");
                CrownEconomyRules.BeginTurn(cycle);
                Check(king.Sp==28 && CrownSkillRules.Execute(cycle,second)==null && king.Sp==8 && Slots(king)[0].ReadyOwnTurn==4 &&
                    Slots(king)[1].ReadyOwnTurn==6,"second slot casts on turn three with independent cooldown");
                var largeState=State();var caster=Hero(largeState);Buy(largeState,caster,"S1-OGRE");
                var ogreSkill=DataApi.GetData<CrownSkillCsvData>(Slots(caster)[0].Id);var occupied=CrownEconomyRules.AddUnit(largeState,"Goblin_GoblinBoy",0,new CrownCell(7,4),false);
                Check(CrownSummonRules.PlacementProblem(largeState,caster,ogreSkill.SummonId,new CrownCell(3,5))==null &&
                    CrownSummonRules.PlacementProblem(largeState,caster,ogreSkill.SummonId,new CrownCell(5,7))==null,"2x2 can be placed on left and lower sides at footprint distance one");
                int units=largeState.Units.Count,sp=caster.Sp;uint random=largeState.RandomState;
                Check(CrownSkillRules.Execute(largeState,new CrownAction{Unit=caster.Id,SkillId=ogreSkill.Id,Destination=new CrownCell(6,5)})!=null,"2x2 far corner blocker rejects cast");
                Check(largeState.Units.Count==units && caster.Sp==sp && !caster.Acted && Slots(caster)[0].ReadyOwnTurn==0 && random==largeState.RandomState,"blocked summon has no side effects");
                Check(CrownSummonRules.PlacementProblem(largeState,caster,ogreSkill.SummonId,new CrownCell(17,0))!=null,"2x2 map edge rejected");
                largeState.RemoveUnitAt(largeState.Units.IndexOf(occupied));occupied.CollectToPool();
                Check(CrownSkillRules.Execute(largeState,new CrownAction{Unit=caster.Id,SkillId=ogreSkill.Id,Destination=new CrownCell(6,5)})==null,"2x2 succeeds when whole footprint free");
                var ogre=largeState.Units.Last();
                Check(CrownBoardRules.UnitData(ogre).CounterDamageReduction==50,"ogre retains half counterattack damage");
                largeState.Armies[0].Info.OwnTurn=3;CrownSummonRules.OwnTurnStarted(largeState);Check(largeState.Units.Contains(ogre),"summon survives before expiry");
                largeState.Armies[0].Info.OwnTurn=4;CrownSummonRules.OwnTurnStarted(largeState);Check(!largeState.Units.Contains(ogre),"summon expires after three own turns");
                var skState=State();var ranger=CrownEconomyRules.AddUnit(skState,"Goblin_GrizzikFusion_Ranger",0,new CrownCell(4,4),false);
                ranger.Hp=1000;
                var enemy=CrownEconomyRules.AddUnit(skState,"Goblin_Ogre",1,new CrownCell(5,4),false);enemy.Hp=1000;
                CrownAttackRollMode Roll(string id){var p=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(ranger),id),CrownBoardRules.UnitData(enemy));try{return p.RollInfo.Mode;}finally{p.CollectToPool();}}
                Check(Roll(ranger.UnitId+"_Melee")==CrownAttackRollMode.Advantage && Roll(ranger.UnitId+"_Ranged")==CrownAttackRollMode.Advantage,"skirmisher previews both first modes with advantage");
                Check(CrownCombatRules.Resolve(skState,ranger,enemy,enemy.Cell,false,ranger.UnitId+"_Melee"),"skirmisher actual melee attack");
                Check((ranger.UsedFirstAttackModes&1)!=0 && (ranger.UsedFirstAttackModes&2)==0,"melee consumes only melee first opportunity");
                Check(Roll(ranger.UnitId+"_Melee")==CrownAttackRollMode.Normal && Roll(ranger.UnitId+"_Ranged")==CrownAttackRollMode.Advantage,"ranged first opportunity remains");
                var json=UnityEngine.JsonUtility.ToJson(ranger);var copy=UnityEngine.JsonUtility.FromJson<CrownUnitState>(json);
                Check(copy.UsedFirstAttackModes==ranger.UsedFirstAttackModes,"first-use state serializes");copy.CollectToPool();
                for(int level=1;level<=5;level++){hero.HeroLevel=level;hero.AttributesReady=false;Check(CrownBoardRules.UnitData(hero).VisualId=="Goblin_Grizzik_L"+level,"hero level model "+level);}
                foreach(string lang in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(lang);
                    foreach(var recipe in recipes)
                    {
                        var skill=DataApi.GetData<CrownSkillCsvData>(recipe.SkillId);
                        string description=skill.Description;
                        Check(!description.Contains("{") && description.Contains(skill.SpCost+" SP") &&
                            description.Contains(lang=="zh_CN"?"即可移动":"immediately"),lang+" summon cost and timing "+recipe.Id);
                    }
                    foreach(string id in definition.UpgradeIds)
                    {
                        string description=DataApi.GetData<CrownHeroUpgradeCsvData>(id).Description;
                        Check(!description.Contains("{") && description.Contains(" SP"),lang+" upgrade description "+id);
                    }
                }
                File.WriteAllLines("AutoDoc/Temp/Grizzik-Verification.txt",checks);
                return checks.Count+" Grizzik checks passed";
            }
            finally
            {
                foreach(var state in states){foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
                LocApi.LoadCsvByNameFunction=loader;if(!string.IsNullOrEmpty(language))LocApi.SetCurrentLanguage(language);
            }
        }
    }
}
