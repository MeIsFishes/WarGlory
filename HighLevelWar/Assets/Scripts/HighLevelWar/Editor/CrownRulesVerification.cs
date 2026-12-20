using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Configuration-driven positive smoke checks and optional AI match diagnostics.</summary>
    public static class CrownRulesVerification
    {
        public static string RunPowerStrike(bool registeredAnimationsOnly=true)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope(registeredAnimationsOnly);
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var northernCases=new (string UnitId,int Level,string Technology,string MeleeId)[]
            {
                ("Northern_Hunter",1,"northern-drill","Northern_Hunter_Axe"),
                ("Northern_BorderGuard",1,"northern-drill","Northern_BorderGuard_Spear"),
                ("Northern_Streltsy",1,"northern-drill","Northern_Streltsy_Axe"),
                ("Northern_VikingWarrior",1,"northern-viking-fury","Northern_VikingWarrior_Sword"),
                ("Northern_VikingAxeman",1,"northern-viking-fury","Northern_VikingAxeman_Axe"),
                ("Northern_Hunter",1,"northern-drill","Northern_Streltsy_Axe")
            };
            var cases=Enumerable.Range(1,5).Select(level=>("Republic_Elliott",level,(string)null,"Republic_Elliott_PrimaryAttack")).Concat(northernCases);
            const string overlayEventKind="单位叠层";
            var castEffect=DataApi.GetData<CrownAnimationData>("Shared_Effects_PowerStrikeCast");
            var impactEffect=DataApi.GetData<CrownAnimationData>("Shared_Effects_PowerStrikeImpact");
            foreach(var (unitId,level,technology,meleeId) in cases)
            {
                bool reordered=unitId=="Northern_Hunter" && meleeId=="Northern_Streltsy_Axe";
                string label=reordered?"hunter with reordered attack list":unitId+" level "+level;
                var skill=DataApi.GetData<CrownSkillCsvData>(technology==null?"elliott-power-strike":"northern-power-strike");
                Check(skill!=null && !skill.IsPassive && skill.SpCost==20 && skill.Cooldown==0 && skill.UsesAttackAction,label+" active contract");
                var unitDefinition=DataApi.GetData<CrownUnitCsvData>(unitId);
                var originalAttacks=unitDefinition.AttackIds;
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="power-strike-verification",Width=12,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                try
                {
                    if(reordered)unitDefinition.AttackIds=new[]{"Northern_Hunter_Bow",meleeId,"Northern_Hunter_Axe"};
                    var state=battle.State;
                    var actor=CrownEconomyRules.AddUnit(state,unitId,0,new CrownCell(2,2),false,
                        startup:technology==null?new CrownUnitStartupData{HeroLevel=level}:null);
                    var target=CrownEconomyRules.AddUnit(state,"Republic_Will",1,new CrownCell(3,2),false,shield:0);
                    var friend=CrownEconomyRules.AddUnit(state,"Shared_Priest",0,new CrownCell(2,3),false);
                    var distant=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(5,2),false);
                    if(technology!=null)
                    {
                        Check(!actor.Skills.Any(s=>s.Id==skill.Id),label+" skill unavailable before research");
                        var research=DataApi.GetData<CrownTechnologyCsvData>(technology);
                        CrownAttributeRules.SetPermanent(state,0,research.Source());
                        state.Armies[0].Progression.CompletedTechnologies.Add(technology);
                        CrownTechnologyRules.ApplyOwnedToUnit(state,actor);
                        actor.Sp=CrownBoardRules.UnitData(actor).SpMax;
                    }
                    Check(actor.Skills.Any(s=>s.Id==skill.Id),label+" skill granted");
                    var stats=CrownBoardRules.UnitData(actor);
                    var normal=new CrownAttackProfile(stats,meleeId);
                    var power=new CrownAttackProfile(stats,skill.AttackId);
                    int Scaled(int value)=>(int)Math.Round(value*power.Definition.DamageMultiplier,MidpointRounding.AwayFromZero);
                    Check(power.Definition.DamageMultiplier==1.4 &&
                        power.Minimum==Scaled(normal.Minimum) && power.Maximum==Scaled(normal.Maximum),label+" first ordinary melee supplies damage");
                    if(unitId=="Northern_BorderGuard")
                        Check(power.BonusForTag(ECrownUnitTag.CavalryOrFlying)==Scaled(normal.BonusForTag(ECrownUnitTag.CavalryOrFlying)),
                            label+" retains the spear target bonus");

                    uint random=state.RandomState;int sp=actor.Sp;
                    Check(CrownSkillRules.Error(state,actor,skill,target,target.Cell)==null,label+" adjacent enemy legal");
                    Check(CrownSkillRules.Error(state,actor,skill,friend,friend.Cell)!=null &&
                        CrownSkillRules.Error(state,actor,skill,distant,distant.Cell)!=null,label+" friendly and distant targets rejected");
                    var action=new CrownAction{Kind=CrownActionKind.Skill,Player=0,Revision=state.Revision,SkillId=skill.Id,
                        Unit=actor.Id,Target=target.Id,Destination=target.Cell};
                    actor.Sp=skill.SpCost-1;int rejectedEvents=state.Events.Count;
                    Check(CrownSkillRules.Execute(state,action)!=null && actor.Sp==skill.SpCost-1 &&
                        state.Events.Count==rejectedEvents,label+" insufficient SP leaves no flash or payment");
                    actor.Sp=sp;
                    Check(CrownSkillRules.Execute(state,new CrownAction{SkillId=skill.Id,Unit=actor.Id,Target=friend.Id,Destination=friend.Cell})!=null &&
                        actor.Sp==sp && state.Events.Count==rejectedEvents && state.RandomState==random,label+" invalid target leaves no flash, payment or RNG change");

                    battle.AnnouncedTurnPlayer=state.CurrentPlayer;
                    battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                    CrownPresentation.SetResourcesEnabled(battle,false);
                    CrownPresentation.Capture(battle);
                    Check(CrownActionRules.Execute(state,action)==null,label+" formal action succeeds");
                    var sequence=state.Events.Where(x=>x.Actor==actor.Id && (x.Kind==overlayEventKind || x.Kind=="攻击")).ToArray();
                    Check(sequence.Length==2 && sequence[0].Kind==overlayEventKind && sequence[0].SubjectId==castEffect.Id &&
                        sequence[0].Target==actor.Id && sequence[0].PresentationCaptured && sequence[1].Kind=="攻击" &&
                        sequence[1].AttackId==skill.AttackId && sequence[1].Target==target.Id,label+" caster VFX precedes one enemy hit");
                    Check(actor.Sp==sp-skill.SpCost && actor.Acted,label+" one payment and attack action consumed");
                    Check(CrownSkillRules.Error(state,actor,skill,target,target.Cell)!=null,label+" spent attack action blocks recast");

                    var visualActor=battle.VisualUnits.Find(u=>u.Id==actor.Id);
                    var visualTarget=battle.VisualUnits.Find(u=>u.Id==target.Id);
                    int initialVisualHp=visualTarget.Hp;
                    var castStyle=CrownPresentation.Style(battle,castEffect,sequence[0],visualActor,visualActor);
                    Check(castStyle.Overlay.Animation==castEffect && Mathf.Approximately(CrownPresentation.Duration(battle,sequence[0]),castEffect.Duration),
                        label+" shared cast effect uses the entire presentation span");
                    CrownPresentation.Tick(battle,castEffect.Duration*.5f,false);
                    Check(battle.PresentationEvents[battle.PresentationIndex].Kind==overlayEventKind &&
                        visualTarget.Hp==initialVisualHp,label+" target holds HP while caster VFX plays");
                    CrownPresentation.Tick(battle,castEffect.Duration*.5f,false);
                    var hit=battle.PresentationEvents[battle.PresentationIndex];
                    var clip=CrownAnimationRules.Action(battle,hit,visualActor);
                    var model=CrownUnitModelRules.ForVisual(CrownBoardRules.UnitData(visualActor).VisualId);
                    Check(hit.AttackId==skill.AttackId && clip.GroupId==model.Group(normal.Definition.AnimationGroupId) &&
                        visualTarget.Hp<initialVisualHp && CrownPresentation.ImpactAt(battle,hit)==0 && !battle.Projectile.HasProjectile &&
                        CrownAnimationRules.Select(power.Definition.ImpactAnimationGroupId,model.VisualId)==impactEffect,
                        label+" melee frame and target impact start together after the cast effect");
                }
                finally
                {
                    battle.CollectToPool();
                    unitDefinition.AttackIds=originalAttacks;
                }
            }
            foreach(var effect in new[]{castEffect,impactEffect})
            {
                effect.Validate();
                Check(effect.Frames.Length==8 && effect.Frames.Select(f=>f.SpriteKey).Distinct().Count()==8,"independent eight-frame sequence "+effect.Id);
                Check(effect.Frames.All(f=>ResourceApi.LoadSprite(f.SpriteKey)!=null),"all effect sprites resolve "+effect.Id);
            }
            Check(castEffect.Events.Any(e=>e.Frame==0 && e.TaskKey=="CrownAnimationSound"),"shared cast effect has the frame-zero cue");
            File.WriteAllLines("AutoDoc/Temp/2026-12-08-SharedPowerStrike-Verification.txt",checks);
            return "PASS "+checks.Count+" power strike checks";
        }

        public static string RunRegisteredStartup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope(true);
            CrownHeroRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();CrownSummonRules.ValidateCatalog();
            CrownCursor.Initialize();
            try
            {
                foreach(var key in new[]{"Crown_Cursor_Default","Crown_Cursor_Right","Crown_Cursor_Up","Crown_Cursor_Left","Crown_Cursor_Down"})
                {
                    var sprite=ResourceApi.LoadSprite(key);
                    if(sprite==null || !sprite.texture.isReadable || sprite.texture.format!=TextureFormat.RGBA32 || sprite.texture.mipmapCount!=1)
                        throw new InvalidOperationException("Invalid startup cursor: "+key);
                }
            }
            finally{CrownCursor.Shutdown();}
            var result="PASS registered startup hero/model/summon validation and all five native cursor textures";
            File.WriteAllText("AutoDoc/Temp/2026-11-18-PowerStrikeCursorFix-Startup.txt",result);
            return result;
        }

        public static string RunTowerUpgradeUi()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            GameObject root=null;CrownAttributeTooltipController tooltip=null;
            var choices=new List<CrownHeroUpgradeChoiceController>();var views=new List<CrownHeroUpgradeChoiceView>();
            Camera camera=null;RenderTexture target=null;Texture2D capture=null;var previous=RenderTexture.active;
            var records=new List<string>();
            void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",System.IO.File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                root=new GameObject("Upgrade interaction verification",typeof(RectTransform),typeof(Canvas));
                ((RectTransform)root.transform).sizeDelta=new Vector2(1024,600);
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                camera=new GameObject("UI evidence camera",typeof(Camera)).GetComponent<Camera>();
                camera.orthographic=true;camera.orthographicSize=90;camera.transform.position=new Vector3(110,0,-10);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.07f);camera.cullingMask=1<<30;
                canvas.worldCamera=camera;
                target=new RenderTexture(720,360,24);target.Create();camera.targetTexture=target;
                capture=new Texture2D(720,360,TextureFormat.RGBA32,false);
                void Capture(string name)
                {
                    tooltip.Hide();foreach(var item in root.GetComponentsInChildren<Transform>(true))item.gameObject.layer=30;
                    Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;
                    capture.ReadPixels(new Rect(0,0,720,360),0,0);capture.Apply();
                    System.IO.Directory.CreateDirectory("Assets/Resources/Editor/Crown/WillTowerUpgrades");
                    System.IO.File.WriteAllBytes("Assets/Resources/Editor/Crown/WillTowerUpgrades/"+name+".png",capture.EncodeToPNG());
                }
                var events=new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
                var tooltipSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownAttributeTooltip.prefab").GetComponent<CrownAttributeTooltipView>();
                tooltip=(CrownAttributeTooltipController)UiApi.OpenUiController(tooltipSource,UiApi.GetUiControllerTypeId<CrownAttributeTooltipController>(),root.transform,false);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownHeroUpgradeChoice.prefab").GetComponent<CrownHeroUpgradeChoiceView>();
                var options=new[]{DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-MUSKET"),DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-GREEK-FIRE")};
                void Preview(int unitId,string optionId)
                {
                    var selected=options.FirstOrDefault(o=>o.Id==optionId);
                    for(int i=0;i<choices.Count;i++)choices[i].SetLockPreview(CrownHeroRules.UpgradesConflict(selected,options[i]));
                }
                for(int i=0;i<2;i++)
                {
                    var controller=(CrownHeroUpgradeChoiceController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId<CrownHeroUpgradeChoiceController>(),root.transform);
                    choices.Add(controller);var view=controller.GetComponentInChildren<CrownHeroUpgradeChoiceView>(true);views.Add(view);
                    controller.Bind(options[i],1,i,2,true,false,false,(_,__)=>{},Preview);
                    Check(!view.Name.text.StartsWith("CROWN_"),"upgrade name is localized "+options[i].Id);
                }
                var pointer=new UnityEngine.EventSystems.PointerEventData(events);
                views[0].SelectHover.OnHover?.Invoke(pointer);
                Check(views[1].Lock.gameObject.activeSelf && !views[0].Lock.gameObject.activeSelf,"plus pointer enter previews only conflicting option lock");
                Capture("upgrade-lock-preview");
                UnityEngine.EventSystems.ExecuteEvents.Execute(views[0].Select.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
                Check(!views[1].Lock.gameObject.activeSelf,"plus pointer exit clears preview lock");
                views[0].Hover.OnHover?.Invoke(pointer);
                Check(views[1].Lock.gameObject.activeSelf,"icon hover previews conflicting purchase locks");
                UnityEngine.EventSystems.ExecuteEvents.Execute(views[0].Icon.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
                choices[0].Bind(options[0],1,0,2,false,true,false,(_,__)=>{},Preview);
                choices[1].Bind(options[1],1,1,2,false,false,true,(_,__)=>{},Preview);
                Check(views[1].Lock.gameObject.activeSelf && !views[1].Select.gameObject.activeSelf,"committed exclusion retains lock and removes purchase plus");
                choices[1].SetLockPreview(false);
                Check(views[1].Lock.gameObject.activeSelf,"clearing hover does not remove permanent lock");
                Capture("upgrade-lock-selected");
                return string.Join("\n",records);
            }
            finally
            {
                if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(capture!=null)UnityEngine.Object.DestroyImmediate(capture);
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                foreach(var choice in choices)if(choice!=null)UnityEngine.Object.DestroyImmediate(choice.gameObject);
                if(tooltip!=null)UnityEngine.Object.DestroyImmediate(tooltip.gameObject);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
                LocApi.SetCurrentLanguage(language);LocApi.LoadCsvByNameFunction=loader;
            }
        }

        public static string RunTowerUpgrades()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            try
            {
            if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",System.IO.File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
            LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
            var records=new List<string>();
            void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            CrownHeroRules.ValidateCatalog();CrownSummonRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();
            Check(true,"hero summon model and attack graph catalogs validate");
            var musket=DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-MUSKET");
            var greek=DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-GREEK-FIRE");
            Check(CrownHeroRules.UpgradesConflict(musket,greek),"configured firearm and Greek fire are exclusive in both directions");
            var multi=new CrownHeroUpgradeCsvData{Id="multi",DisabledUpgradeIds=new[]{musket.Id,greek.Id}};
            Check(CrownHeroRules.UpgradesConflict(multi,musket) && CrownHeroRules.UpgradesConflict(multi,greek),"one upgrade can disable multiple IDs");
            Check(musket.Description.Contains("<color=#EF7777>") && musket.Description.Contains(greek.DisplayName),"description appends localized red exclusion from configuration");
            LocApi.SetCurrentLanguage("en_US");
            Check(musket.Description.Contains(greek.DisplayName) && !musket.Description.Contains("CROWN_") && !musket.Description.Contains("{"),"English upgrade description and exclusions resolve");
            LocApi.SetCurrentLanguage("zh_CN");
            foreach(var choice in new[]{"",musket.Id,greek.Id})
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="tower-upgrade-verification",Width=16,Height=12};
                map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(6,5),Terrain=CrownTerrain.Forest});
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,
                    Armies=new[]{new CrownArmyState{Info={Team=0,OwnTurn=1,Control=CrownPlayerControl.Local,Faction=CrownFaction.Republic}},
                        new CrownArmyState{Info={Team=1,OwnTurn=1,Control=CrownPlayerControl.Local}}}};
                var state=battle.State;
                try
                {
                    var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                    if(choice.Length==0)
                    {
                        var skill=DataApi.GetData<CrownSkillCsvData>("will-build");
                        var summon=DataApi.GetData<CrownSummonCsvData>(skill.SummonId);
                        var originalCells=skill.CastCellBlackboard;
                        var originalTerrains=summon.AllowedTerrains;
                        var farther=new CrownCell(3,7);
                        try
                        {
                            Check(CrownSkillRules.Error(state,actor,skill,null,farther)!=null,"construction rejects a site outside configured range");
                            Check(TaskBlackboardInjection.TryParse("TargetType,int,3;MinRange,int,1;Range,int,2;GridColor,string,#3399FF4D",
                                out var expanded,out _),"expanded construction range parses");
                            skill.CastCellBlackboard=expanded;
                            Check(CrownSkillRules.Error(state,actor,skill,null,farther)==null,"construction follows a change to configured range");
                            summon.AllowedTerrains=new[]{CrownTerrain.Hill};
                            Check(CrownSkillRules.Error(state,actor,skill,null,farther)!=null,"construction follows a change to allowed terrains");
                        }
                        finally{skill.CastCellBlackboard=originalCells;summon.AllowedTerrains=originalTerrains;}
                    }
                    if(choice.Length>0)
                    {
                        var error=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,Revision=state.Revision,Unit=actor.Id,HeroUpgradeId=choice});
                        Check(error==null,"purchase accepted "+choice+": "+error);
                        string opposite=choice==musket.Id?greek.Id:musket.Id;
                        Check(CrownHeroRules.UpgradeBlockedBy(actor,opposite)?.Id==choice && CrownHeroRules.UpgradeProblem(state,actor,opposite)!=null,"opposing upgrade locks after purchase "+choice);
                    }
                    var problem=CrownSkillRules.Execute(state,new CrownAction{SkillId="will-build",Unit=actor.Id,Destination=new CrownCell(4,5),Target=-1});
                    Check(problem==null,"watchtower constructed by real skill "+choice+": "+problem);
                    var tower=state.Units.Single(u=>u.UnitId=="Republic_Will_Watchtower");
                    var enemy=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(6,5),false);
                    state.Armies[0].Info.OwnTurn=2;CrownSummonRules.OwnTurnStarted(state);
                    string suffix=choice.Length==0?"Arrow":choice==musket.Id?"Musket":"GreekFire";
                    string attackId="Republic_Will_Watchtower_"+suffix+"Shot";
                    Check(tower.Summon.Completed && tower.Summon.AttackId==attackId,"inherited weapon selects "+suffix);
                    Check(state.Events.Any(e=>e.Actor==tower.Id && e.Kind=="攻击" && e.AttackId==attackId),"selector branch settles real attack "+suffix+
                        "; legality="+CrownCombatRules.AttackError(state,tower,tower.Cell,enemy,attackId,true)+
                        "; enemy="+CrownTeamRules.IsEnemy(state,tower.Owner,enemy.Owner));
                    var stats=CrownBoardRules.UnitData(tower);var profile=new CrownAttackProfile(stats,attackId);
                    Check(stats.AttackIds.Length==1 && stats.AttackIds[0]==attackId,"unit inspection and AI expose only the inherited weapon "+suffix);
                    if(choice==musket.Id)Check(profile.Minimum==14 && profile.Maximum==21 && profile.MaxRange==4,"musket adds 2 to 4 damage and one range");
                    if(choice.Length>0)
                    {
                        Check(stats.VisualId=="Republic_Will_Watchtower_"+suffix+"Shot","weapon selects matching completed model "+suffix);
                        var action=CrownAnimationRules.Select("TowerShot",stats.VisualId);
                        bool greekFire=choice==greek.Id;
                        var projectile=greekFire?null:CrownAnimationRules.Select("Projectile",action.ActionSettings.ProjectileKey);
                        if(!greekFire)
                        {
                            Check(projectile.Frames.Length==4 && projectile.Kind==CrownAnimationKind.Presentation,"authored musket projectile selected");
                            foreach(var frame in projectile.Frames)Check(ResourceApi.LoadSprite(frame.SpriteKey)!=null,"projectile frame resolves "+frame.SpriteKey);
                        }
                        foreach(float direction in new[]{1f,-1f})
                        {
                            var flight=new CrownProjectileFlight{HasProjectile=true,Animation=projectile,SpriteKey=action.ActionSettings.ProjectileKey,Size=action.ActionSettings.ProjectileSize};
                            var style=CrownProjectileStyles.Resolve(action.Action,action,default,tower,enemy);
                            flight.Configure(Vector2.zero,new Vector2(3*direction,0),style,0);
                            float time=flight.FlightSeconds*.5f;flight.Advance(time);
                            bool visibleWeapon=greekFire?flight.SurfaceDefinition?.Surface!=null:
                                ResourceApi.LoadSprite(CrownProjectileSystem.SpriteKey(flight,time))!=null;
                            Check(flight.Visible && flight.Position.x*direction>0 && visibleWeapon,"projectile moves with its configured presentation in direction "+direction+" "+suffix);
                            flight.Advance(flight.FlightSeconds+1);
                            Check(flight.Arrived && !flight.Visible,"projectile retires after arrival "+suffix);
                            flight.Reset();Check(!flight.HasProjectile && flight.Animation==null,"reused flight clears authored animation "+suffix);
                        }
                        Check(greekFire
                            ?profile.Definition.HitType==CrownHitType.FireLight && string.IsNullOrEmpty(profile.Definition.ImpactAnimationGroupId)
                            :CrownAnimationRules.Select(profile.Definition.ImpactAnimationGroupId,stats.VisualId).Frames.Length==4,
                            "configured hit effect selected "+suffix);
                    }
                    if(choice==greek.Id)
                    {
                        Check(profile.Definition.Tags==ECrownAttackTag.Ranged,"Greek fire removes physical without adding magical classification");
                        var forest=CrownAttackData.Create(profile,CrownBoardRules.UnitData(enemy),50,1u<<(int)CrownTerrain.Forest);
                        var plain=CrownAttackData.Create(profile,CrownBoardRules.UnitData(enemy),50,1u<<(int)CrownTerrain.Plain);
                        try{Check(forest.Armor==0 && plain.Armor==0 && forest.RollInfo.Advantage==1 && plain.RollInfo.Advantage==0,"Greek fire ignores armor and forest alone grants advantage");}
                        finally{forest.Release();plain.Release();}
                        Check(state.Events.Any(e=>e.Actor==tower.Id && e.AttackId==attackId && e.AdvantageLayers==1),"authoritative forest strike records advantage");
                        var wide=DataApi.GetEnumerator<CrownUnitCsvData>().First(d=>d.FootprintWidth>1);
                        var wideTarget=CrownEconomyRules.AddUnit(state,wide.Id,1,new CrownCell(8,5),false);
                        map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(9,5),Terrain=CrownTerrain.Forest});
                        var widePayload=CrownAttackData.Create(profile,CrownBoardRules.UnitData(wideTarget),0,CrownAttackData.TerrainMask(state,wideTarget));
                        try{Check(widePayload.RollInfo.Advantage==1,"non-anchor forest cell grants one advantage to multi-cell target");}finally{widePayload.Release();}
                        map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(8,5),Terrain=CrownTerrain.Forest});
                        widePayload=CrownAttackData.Create(profile,CrownBoardRules.UnitData(wideTarget),0,CrownAttackData.TerrainMask(state,wideTarget));
                        try{Check(widePayload.RollInfo.Advantage==1,"multiple forest cells do not stack terrain advantage");}finally{widePayload.Release();}
                        var cache=ObjectPool<CrownAttackDataCache>.Alloc();
                        try
                        {
                            cache.Select(tower.Id);var cached=cache.Get(state,tower,enemy,attackId);
                            enemy.Cell=new CrownCell(6,6);var moved=cache.Get(state,tower,enemy,attackId);
                            Check(ReferenceEquals(cached,moved) && moved.RollInfo.Advantage==0,"preview cache refreshes terrain when target moves to plain");
                            enemy.Cell=new CrownCell(6,5);
                        }
                        finally{cache.CollectToPool();}
                        int minimum=profile.Minimum,maximum=profile.Maximum;
                        CrownAttributeRules.SetPermanent(state,0,DataApi.GetData<CrownTechnologyCsvData>("empire-bodkin-arrow").Source());
                        profile=new CrownAttackProfile(CrownBoardRules.UnitData(tower),attackId);
                        Check(profile.Minimum==minimum && profile.Maximum==maximum,"physical ranged technology does not strengthen Greek fire");
                        CrownAttributeRules.SetPermanent(state,0,DataApi.GetData<CrownTechnologyCsvData>("empire-court-mages").Source());
                        profile=new CrownAttackProfile(CrownBoardRules.UnitData(tower),attackId);
                        Check(profile.Minimum==minimum && profile.Maximum==maximum,"Greek fire does not gain unconfigured magical technology bonuses");
                        var projected=CrownAttackRollRules.Snapshot(profile);
                        Check(projected.Resolve(CrownBoardRules.UnitData(enemy).Tags,1u<<(int)CrownTerrain.Forest).Advantage==1,"observed weapon snapshot retains terrain condition");
                    }
                }
                finally{battle.CollectToPool();}
            }
            return string.Join("\n",records);
            }
            finally{LocApi.SetCurrentLanguage(language);LocApi.LoadCsvByNameFunction=loader;}
        }

        /// <summary>Every legal tower appearance through actual upgrade, construction and inheritance rules.</summary>
        public static string RunTowerCombinations(bool upgradesAfterCompletion=false)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            CrownHeroRules.ValidateCatalog();CrownSummonRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();
            var records=new List<string>();var visuals=new HashSet<string>();var bodies=new HashSet<string>();
            var arrow=new[]{"UpgradeCombination00","UpgradeCombination01","UpgradeCombination02","UpgradeCombination05","UpgradeCombination04","UpgradeCombination07","UpgradeCombination09","UpgradeCombination12"};
            var features=new[]{"WILL-LOOKOUT","WILL-PORTS","WILL-REINFORCE"};
            void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            var originalScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            GameObject previewRoot=null;
            try
            {
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            new GameObject("Tower verification camera",typeof(Camera));
            new GameObject("Directional Light",typeof(Light)).GetComponent<Light>().type=LightType.Directional;
            previewRoot=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
            var view=previewRoot.GetComponent<CrownUnitView>();
            var controller=previewRoot.AddComponent<CrownUnitController>();controller.SetView(view);controller.Bind();
            foreach(string weapon in new[]{"ARROW","MUSKET","GREEK-FIRE"})
            for(int mask=0;mask<8;mask++)
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="tower-combinations",Width=16,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,Phase=CrownPhase.Ready,
                    Armies=new[]{new CrownArmyState{Info={Team=0,OwnTurn=1,Control=CrownPlayerControl.Local,Faction=CrownFaction.Republic}},
                        new CrownArmyState{Info={Team=1,OwnTurn=1,Control=CrownPlayerControl.Local}}}};
                var state=battle.State;
                string weaponName=weapon=="ARROW"?"Arrow":weapon=="MUSKET"?"Musket":"GreekFire";
                string expected="Republic_Will_Watchtower_"+(weapon=="ARROW"?arrow[mask]:weaponName+(mask==0?"Shot":mask.ToString("00")));
                try
                {
                    var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false,
                        startup:new CrownUnitStartupData{HeroLevel=5});
                    CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(13,10),false);
                    var choices=new List<string>();
                    for(int bit=0;bit<3;bit++)if((mask&(1<<bit))!=0)choices.Add(features[bit]);
                    if(weapon!="ARROW")choices.Add("WILL-"+weapon);
                    void BuyChoices()
                    {
                    foreach(string id in choices)
                    {
                        CrownPresentation.Capture(battle);
                        string error=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,
                            Revision=state.Revision,Unit=actor.Id,HeroUpgradeId=id});
                        if(error!=null)throw new InvalidOperationException(expected+" purchase "+id+": "+error);
                        if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                    }
                    }
                    bool upgradeDuringConstruction=!upgradesAfterCompletion && weapon=="MUSKET" && mask==7;
                    if(!upgradesAfterCompletion && !upgradeDuringConstruction)BuyChoices();
                    string problem=CrownSkillRules.Execute(state,new CrownAction{SkillId="will-build",Unit=actor.Id,Destination=new CrownCell(4,5),Target=-1});
                    if(problem!=null)throw new InvalidOperationException(expected+" construction: "+problem);
                    var tower=state.Units.Single(u=>u.UnitId=="Republic_Will_Watchtower");
                    bool startsReinforced=!upgradesAfterCompletion && !upgradeDuringConstruction && (mask&4)!=0;
                    Check(CrownBoardRules.UnitData(tower).VisualId==(startsReinforced?"Republic_Will_Watchtower_SiteStone":"Republic_Will_Watchtower_Site"),"construction model "+expected);
                    if(upgradeDuringConstruction)
                    {
                        BuyChoices();
                        Check(CrownBoardRules.UnitData(tower).VisualId=="Republic_Will_Watchtower_SiteStone",
                            "construction inherits upgrades bought before completion");
                    }
                    state.Armies[0].Info.OwnTurn=2;CrownSummonRules.OwnTurnStarted(state);
                    if(upgradesAfterCompletion)
                    {
                        var before=CrownSummonEventSnapshot.Capture(tower);
                        BuyChoices();
                        var after=CrownSummonEventSnapshot.Capture(tower);
                        Check(after.Summon.Completed && after.Summon.ExpiresOwnTurn==before.Summon.ExpiresOwnTurn &&
                            after.Summon.AttackId==before.Summon.AttackId &&
                            after.Summon.InheritedUpgrades.SequenceEqual(before.Summon.InheritedUpgrades),
                            "completed tower retains its weapon, lifetime and inherited upgrades after "+expected);
                        var beforeAttack=new CrownAttackProfile(before.Stats,before.Summon.AttackId);
                        var afterAttack=new CrownAttackProfile(after.Stats,after.Summon.AttackId);
                        Check(after.Hp==before.Hp && after.Stats.Hp==before.Stats.Hp && after.Stats.Armor==before.Stats.Armor &&
                            after.Stats.VisualId==before.Stats.VisualId &&
                            afterAttack.Minimum==beforeAttack.Minimum && afterAttack.Maximum==beforeAttack.Maximum &&
                            afterAttack.MaxRange==beforeAttack.MaxRange && afterAttack.Strikes==beforeAttack.Strikes,
                            "completed tower retains its attributes and model after "+expected);
                        continue;
                    }
                    var stats=CrownBoardRules.UnitData(tower);
                    Check(tower.Summon.Completed && stats.VisualId==expected,"completed exact model "+expected);
                    Check(visuals.Add(stats.VisualId),"independent visual "+expected);
                    Check(stats.AttackIds.Length==1 && stats.AttackIds[0]=="Republic_Will_Watchtower_"+weaponName+"Shot","active weapon "+expected);
                    var attackProfile=new CrownAttackProfile(stats,stats.AttackIds[0]);
                    int penalty=(mask&2)!=0?6:0;
                    Check(attackProfile.Minimum==(weapon=="MUSKET"?14:12)-penalty && attackProfile.Maximum==(weapon=="MUSKET"?21:17)-penalty,
                        "weapon and firing ports determine per-shot damage "+expected);
                    Check(tower.Summon.ExpiresOwnTurn==2+((mask&1)!=0?4:3),"only lookout extends tower lifetime "+expected);
                    Check(attackProfile.Strikes==((mask&2)!=0?3:1) && attackProfile.MaxRange==3+((mask&1)!=0?1:0)+(weapon=="MUSKET"?1:0),"base and bonuses preserve strikes and range "+expected);
                    Check(Mathf.Abs(attackProfile.Definition.StrikeInterval-.2f)<.0001f,"base and bonuses preserve interval "+expected);
                    var idle=CrownAnimationRules.Select("Idle",expected);
                    Check(bodies.Add(idle.Frames[0].SpriteKey),"independent complete idle artwork "+expected);
                    controller.Paint(ResourceApi.LoadSprite(idle.Frames[0].SpriteKey),0);controller.UnitStatus(tower,false);
                    var animated=new HashSet<string>();
                    // This synchronous catalog check draws configured poses directly; prepared playback advances asynchronously.
                    foreach(var frame in idle.Frames)
                    {
                        controller.Pose(ResourceApi.LoadSprite(frame.SpriteKey),frame,false);animated.Add(view.Unit.sprite.name);
                    }
                    Check(idle.Frames.All(f=>animated.Contains(f.SpriteKey)),"native Pose displays every configured idle frame "+expected);
                    var layout=CrownUnitModelRules.Poses(expected);var idleSprite=ResourceApi.LoadSprite(idle.Frames[0].SpriteKey);
                    controller.Pose(idleSprite,idle.Frames[0],false);float right=view.Unit.rectTransform.anchoredPosition.x;
                    bool rightMirror=view.Unit.rectTransform.localScale.x<0;
                    controller.Pose(idleSprite,idle.Frames[0],true);float left=view.Unit.rectTransform.anchoredPosition.x;
                    Check(!layout.CanTurn && Mathf.Abs(right-left)<.001f && !rightMirror &&
                        view.Unit.rectTransform.localScale.x>0,"tower preserves its initial direction and registration "+expected);
                    Check(string.IsNullOrEmpty(CrownUnitModelRules.ForVisual(expected).MoveGroup),"tower has no movement animation route "+expected);
                    controller.UnitStatus(null,false);
                    foreach(string group in new[]{"Idle","TowerShot","Spawn","Departure"})
                    {
                        var clip=CrownAnimationRules.Select(group,expected);
                        foreach(var frame in clip.Frames)
                            if(ResourceApi.LoadSprite(frame.SpriteKey)==null)throw new InvalidOperationException(expected+" missing "+group+" sprite "+frame.SpriteKey);
                    }
                    Check(true,"complete animation resources resolve "+expected);
                    var shot=CrownAnimationRules.Select("TowerShot",expected);
                    Check(shot.Frames.Length==1 && shot.Frames[0].SpriteKey==idle.Frames[0].SpriteKey &&
                        shot.Frames[0].Offset==idle.Frames[0].Offset && shot.Frames[0].Scale==idle.Frames[0].Scale,
                        "firing holds the registered idle tower "+expected);
                    if(weapon!="ARROW")
                    {
                        var attack=new CrownAttackProfile(stats,stats.AttackIds[0]);
                        Check(shot.ActionSettings.FrameEffectOrigin(0)==shot.ActionSettings.LaunchOffset &&
                            shot.OverlayShader.Material.shader.name=="Crown/Effects/WatchtowerWeapon",
                            "muzzle shader and projectile start share the registered nozzle "+expected);
                        if(attack.Definition.HitType==CrownHitType.FireLight)
                        {
                            var projectile=CrownProjectileCsvData.Require(shot.ActionSettings.ProjectileId);
                            Check(projectile.HasSurface && projectile.Surface==shot.OverlayShader.Material &&
                                string.IsNullOrEmpty(attack.Definition.ImpactAnimationGroupId),"shader flight and fire light hit "+expected);
                        }
                        else
                            Check(CrownAnimationRules.Select("Projectile",shot.ActionSettings.ProjectileKey).Frames.Length==4 &&
                                CrownAnimationRules.Select(attack.Definition.ImpactAnimationGroupId,expected).Frames.Length==4,
                                "musket projectile and impact "+expected);
                    }
                    int hp=stats.Hp,armor=stats.Armor;
                    var baseTower=DataApi.GetData<CrownUnitCsvData>("Republic_Will_Watchtower");
                    bool reinforced=(mask&4)!=0;
                    Check(baseTower.Hp==30 && baseTower.Armor==4 && hp==baseTower.Hp+(reinforced?15:0) && armor==baseTower.Armor+(reinforced?5:0),
                        "reinforcement inheritance "+expected);
                    CrownPresentation.Capture(battle);
                    string mastery=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,
                        Revision=state.Revision,Unit=actor.Id,HeroUpgradeId="WILL-MASTERY"});
                    Check(mastery==null && CrownBoardRules.UnitData(tower).VisualId==expected,"cost-only mastery preserves appearance "+expected+": "+mastery);
                    if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                }
                finally{battle.CollectToPool();}
            }
            if(!upgradesAfterCompletion)
                Check(visuals.Count==24 && bodies.Count==24,"all 24 legal appearances have independent models and artwork; 48 including cost-only mastery");
            System.IO.File.WriteAllText("AutoDoc/Temp/GenericMultiStrike20261107/tower-combinations-"+(upgradesAfterCompletion?"after":"before")+".json",
                Newtonsoft.Json.JsonConvert.SerializeObject(records,Newtonsoft.Json.Formatting.Indented));
            return string.Join("\n",records);
            }
            finally
            {
                if(previewRoot!=null)UnityEngine.Object.DestroyImmediate(previewRoot);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(originalScene);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }

        /// <summary>Creation identity and technology eligibility, without entering Play Mode.</summary>
        public static string RunCreationTags()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            var technologies=new[]{"republic-enlistment","republic-professional-army"};
            foreach(var id in technologies)
            foreach(bool researchedFirst in new[]{false,true})
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="creation-tags-verification",Width=20,Height=20};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,
                    Armies=new[]{new CrownArmyState{Info={Team=0,Faction=CrownFaction.Republic,OwnTurn=1}},new CrownArmyState{Info={Team=1,OwnTurn=1}}}};
                var state=battle.State;
                try
                {
                    var technology=DataApi.GetData<CrownTechnologyCsvData>(id);
                    var source=technology.Source();
                    const ECrownUnitTag excludedTags=ECrownUnitTag.Militia|ECrownUnitTag.Construct|ECrownUnitTag.Hero|ECrownUnitTag.Summon;
                    Check(source.ExcludedTags==excludedTags,id+" excludes exactly militia, constructs, heroes and summons");
                    void Research()
                    {
                        CrownAttributeRules.SetPermanent(state,0,source);
                        state.Armies[0].Progression.CompletedTechnologies.Add(id);
                    }
                    if(researchedFirst)Research();
                    var units=new List<CrownUnitState>();
                    foreach(var unitId in new[]{"Republic_WarhammerInfantry","Republic_Will","Republic_Elliott","Republic_Will_Watchtower","Republic_SpearMilitia","Republic_Ballista","Shared_Falcon"})
                        units.Add(CrownEconomyRules.AddUnit(state,unitId,0,new CrownCell(2+units.Count*2,3),false));
                    if(!researchedFirst)Research();
                    foreach(var unit in units)
                    {
                        var stats=CrownAttributeRules.ForUnit(unit);
                        var data=DataApi.GetData<CrownUnitCsvData>(unit.UnitId);
                        bool excluded=unit.UnitId!="Republic_WarhammerInfantry" && unit.UnitId!="Shared_Falcon";
                        bool found=false;
                        for(int key=0;key<(int)ECrownAttribute.Count;key++)
                            found|=stats.Attribute((ECrownAttribute)key).Modifiers.Any(m=>m.SourceId==source.Id);
                        Check(found!=excluded,id+" eligibility "+unit.UnitId+" researchedFirst="+researchedFirst);
                        if(data.IsSummon)
                        {
                            Check((data.Tags&ECrownUnitTag.Summon)==0 && (stats.Tags&ECrownUnitTag.Summon)!=0,"summon identity is dynamic");
                            Check(unit.AttributeSources.Count(s=>s.Id=="identity:summon")==1,"one instance identity source");
                            CrownBuffRules.Dispatch(state,CrownCombatEventKind.UnitCreating,unit);
                            CrownAttributeRules.Bind(state,unit);
                            Check(unit.AttributeSources.Count(s=>s.Id=="identity:summon")==1 && (CrownAttributeRules.ForUnit(unit).Tags&ECrownUnitTag.Summon)!=0,"identity survives repeat initialization and rebinding");
                        }
                        else Check((stats.Tags&ECrownUnitTag.Summon)==0,"ordinary creation has no summon identity "+unit.UnitId);
                        if(!excluded)
                        {
                            if(id=="republic-enlistment")
                                Check(stats.Supply==(int)decimal.Floor(data.Supply*1.3m),"enlistment supply multiplier is 1.3");
                            else Check(stats.Supply==data.Supply && stats.Food>data.Food && stats.Gold>data.Gold,"professional army increases recruitment costs but not supply");
                            var preview=CrownAttributeRules.ForPlayer(state,0,unit.UnitId);
                            Check(preview.Supply==stats.Supply && preview.Hp==stats.Hp,"recruit preview agrees with ordinary spawned unit");
                        }
                    }
                    var neutral=CrownEconomyRules.AddUnit(state,"Republic_Will_Watchtower",-1,new CrownCell(15,15),false);
                    Check((CrownBoardRules.UnitData(neutral).Tags&ECrownUnitTag.Summon)!=0,"neutral summons receive creation identity");
                }
                finally{battle.CollectToPool();}
            }
            return string.Join("\n",records);
        }

        [Serializable] public sealed class AiMatchResult
        {
            public string Map,Error,Reason,Cpu,StopReason;
            public int First,LeftFaction,Winner,Round,Revision,Decisions,Turns;
            public uint Seed;
            public double TotalThinkMs,MaxDecisionMs,MaxTurnThinkMs;
            public long InitialManagedBytes,PeakManagedBytes,FinalManagedBytes,PlanningAllocatedBytes;
            public int Gc0,Gc1,Gc2;public bool AllocationCounterAvailable;
            // Action IDs have gaps. Keep the numeric ID as the report index.
            public int[] Actions=new int[Enum.GetValues(typeof(CrownActionKind)).Cast<CrownActionKind>().Max(kind=>(int)kind)+1];
            public int[] Recruited,Captured,Lost;
            public List<AiPurchaseSample> Purchases=new();
            public List<CrownBalanceSample> Balance;
        }
        [Serializable] public sealed class AiPurchaseSample
        {
            public int Round,Player,Food,Gold,IncomeFood,IncomeGold,HeadquartersTier,EnemyCount,MaxObservedCluster;
            public string Building,Selected;
            public List<string> Eligible=new();
        }
        /// <summary>Configuration-driven rule simulation, not a replacement for GameStage/UI validation.</summary>
        public static string RunAiMatch(CrownBattleStageStartupData startup,string output,int maxDecisions=10000,
            bool recordPurchases=false,int traceRound=0,bool recordBalance=false,bool recordFronts=false,int sampleRounds=0)
        {
            string result=null;
            foreach(bool step in RunAiMatchSteps(startup,output,json=>result=json,maxDecisions,recordPurchases,traceRound,recordBalance,recordFronts,sampleRounds)){}
            return result;
        }
        public static IEnumerable<bool> RunAiMatchSteps(CrownBattleStageStartupData startup,string output,Action<string> completed,
            int maxDecisions=10000,bool recordPurchases=false,int traceRound=0,bool recordBalance=false,bool recordFronts=false,int sampleRounds=0)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var input=startup.CreateSnapshot();
            CrownSetupRules.NormalizeInput(input);
            input.ValidateStructure();
            foreach(var player in input.Players)
            {
                if(!player.Enabled)continue;
                var role=CrownSetupRules.Role(player.RoleId) ??
                    CrownSetupRules.SelectableRoles().FirstOrDefault(row=>row.Faction==player.Faction);
                if(role==null)throw new ArgumentException("Select an authored AI role for "+player.Faction);
                player.RoleId=role.Id;
            }
            var report=new AiMatchResult
            {
                Map=input.MapId,First=input.FirstPlayer,LeftFaction=(int)input.Players[0].Faction,
                Seed=input.Seed,Cpu=SystemInfo.processorType,
                Recruited=new int[input.Players.Length],Captured=new int[input.Players.Length],
                Lost=new int[input.Players.Length]
            };
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                battle.State=CreateBattle(input);
                var s=battle.State;
                var map=s.ActiveMap;
                using var frontObservation=recordFronts?new CrownFrontMatchObservation(output,input,s):null;
                var timer=new System.Diagnostics.Stopwatch();double turnMs=0;
                report.InitialManagedBytes=report.PeakManagedBytes=GC.GetTotalMemory(false);
                int gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2);
                while(s.Winner==-2 && report.Decisions<maxDecisions && (sampleRounds<=0 || s.Round<=sampleRounds))
                {
                    s.Armies[s.CurrentPlayer].Info.Control=CrownPlayerControl.RoleAi;
                    uint combatRandom=s.RandomState;long beforeAllocated=GC.GetAllocatedBytesForCurrentThread();
                    timer.Restart();var action=CrownAiPlanner.Next(s);timer.Stop();
                    long allocated=GC.GetAllocatedBytesForCurrentThread()-beforeAllocated;
                    report.PlanningAllocatedBytes+=allocated;report.AllocationCounterAvailable|=allocated>0;
                    report.PeakManagedBytes=Math.Max(report.PeakManagedBytes,GC.GetTotalMemory(false));
                    if(s.RandomState!=combatRandom)throw new InvalidOperationException("AI planning consumed combat random");
                    double ms=timer.Elapsed.TotalMilliseconds;turnMs+=ms;report.TotalThinkMs+=ms;report.MaxDecisionMs=Math.Max(report.MaxDecisionMs,ms);
                    report.Decisions++;report.Actions[(int)action.Kind]++;
                    int revision=s.Revision;
                    if(traceRound>0 && s.Round==traceRound && action.Kind!=CrownActionKind.EndTurn)
                    {
                        System.IO.File.WriteAllText(output+"-trace-"+s.Revision+".json",JsonUtility.ToJson(new AiTacticalSample{State=s,Chosen=JsonUtility.ToJson(action)}));
                    }
                    if(recordPurchases && action.Kind==CrownActionKind.Recruit)
                    {
                        var army=s.Armies[s.CurrentPlayer];var building=CrownBoardRules.Building(s,action.Building);
                        var home=map.Buildings.Find(b=>b.Headquarters && CrownBoardRules.Building(s,b.Id).Owner==s.CurrentPlayer);
                        var sample=new AiPurchaseSample{Round=s.Round,Player=s.CurrentPlayer,Food=army.Economy.Food,Gold=army.Economy.Gold,IncomeFood=army.Economy.IncomeFood,IncomeGold=army.Economy.IncomeGold,HeadquartersTier=home==null?0:CrownBoardRules.Building(s,home.Id).Tier,Building=action.Building,Selected=action.RecruitId,EnemyCount=s.Units.FindAll(u=>u.Owner!=s.CurrentPlayer).Count};
                        foreach(var data in DataApi.GetEnumerator<CrownUnitCsvData>())
                            if(data.SupportsFaction(army.Info.Faction) && CrownEconomyRules.RecruitProblems(s,building,data).Count==0)sample.Eligible.Add(data.Id);
                        var seen=s.Units.FindAll(u=>u.Owner!=s.CurrentPlayer);
                        var centers=new HashSet<CrownCell>();
                        foreach(var target in seen)
                        {
                            var footprint=CrownBoardRules.Footprint(target);
                            foreach(var center in CrownCombatRules.ScatterArea(s,footprint.Anchor))centers.Add(center);
                        }
                        foreach(var center in centers)
                        {
                            var area=CrownCombatRules.ScatterArea(s,center);
                            int covered=seen.FindAll(unit=>area.Exists(cell=>CrownBoardRules.Footprint(unit).Contains(cell))).Count;
                            sample.MaxObservedCluster=Math.Max(sample.MaxObservedCluster,covered);
                        }
                        report.Purchases.Add(sample);
                    }
                    var balance=recordBalance?CrownBalanceObservation.Before(s,action):null;
                    var frontSample=frontObservation?.Before(s,action);
                    string error=CrownActionRules.Execute(s,action);
                    if(frontSample!=null)frontObservation.After(s,frontSample,error);
                    if(balance!=null){CrownBalanceObservation.After(s,action,balance);(report.Balance??=new()).Add(balance);}
                    if(error!=null || s.Revision<=revision){report.Error=(error??"未推进Revision")+" "+JsonUtility.ToJson(action);break;}
                    // Rule-only matches have no UI to complete the incoming turn banner.
                    battle.AnnouncedTurnPlayer=s.CurrentPlayer;battle.AnnouncedOwnTurn=s.Armies[s.CurrentPlayer].Info.OwnTurn;
                    if(s.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                    if(action.Kind==CrownActionKind.EndTurn){report.Turns++;report.MaxTurnThinkMs=Math.Max(report.MaxTurnThinkMs,turnMs);turnMs=0;}
                    yield return true;
                }
                report.MaxTurnThinkMs=Math.Max(report.MaxTurnThinkMs,turnMs);
                report.StopReason=report.Error!=null?"command-error":s.Winner!=-2?"finished":sampleRounds>0 && s.Round>sampleRounds?"sample-budget":"decision-budget";
                report.Winner=s.Winner;report.Reason=s.VictoryReason;report.Round=s.Round;report.Revision=s.Revision;
                report.FinalManagedBytes=GC.GetTotalMemory(false);report.Gc0=GC.CollectionCount(0)-gc0;report.Gc1=GC.CollectionCount(1)-gc1;report.Gc2=GC.CollectionCount(2)-gc2;
                for(int p=0;p<s.Armies.Length;p++){var a=s.Armies[p];report.Recruited[p]=a.Info.Recruited;report.Captured[p]=a.Info.Captured;report.Lost[p]=a.Info.Lost;}
                System.IO.File.WriteAllText(output+"-state.json",JsonUtility.ToJson(s,true));
                string json=JsonUtility.ToJson(report,true);System.IO.File.WriteAllText(output+".json",json);completed?.Invoke(json);
            }
            finally {battle.CollectToPool();}
        }

        [Serializable] public sealed class AiTacticalSample
        {
            public CrownBattleState State;
            public string Chosen;
        }

        /// <summary>Runs positive smoke checks against the current authored entry and public rule APIs.</summary>
        [MenuItem("Tools/HighLevelWar/Verify Current Rules")]
        public static void RunFromMenu() => Debug.Log(Run());

        public static async System.Threading.Tasks.Task<string> VerifyHeroHalo(string output="AutoDoc/Temp/hero-halo-preview.png",float pixelsPerUnit=4)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            var previous=RenderTexture.active;
            var unit=ObjectPool<CrownUnitState>.Alloc();
            var ordinary=ObjectPool<CrownUnitState>.Alloc();
            RenderTexture target=null;Texture2D pixels=null;Camera camera=null;
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                camera=new GameObject("Halo verification camera",typeof(Camera)).GetComponent<Camera>();
                camera.orthographic=true;camera.orthographicSize=192/pixelsPerUnit;camera.transform.position=new Vector3(0,0,-10);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.2f,.26f,.16f);camera.cullingMask=1<<30;
                var canvas=new GameObject("Halo verification canvas",typeof(Canvas)).GetComponent<Canvas>();
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;canvas.gameObject.layer=30;
                var viewport=new GameObject("Map viewport",typeof(RectTransform),typeof(UnityEngine.UI.RectMask2D));
                viewport.transform.SetParent(canvas.transform,false);((RectTransform)viewport.transform).sizeDelta=new Vector2(96,96);
                viewport.layer=30;
                var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                root.transform.SetParent(viewport.transform,false);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                var view=root.GetComponent<CrownUnitView>();var controller=root.AddComponent<CrownUnitController>();controller.SetView(view);controller.Bind();
                unit.Id=100;unit.UnitId="Republic_Elliott";unit.Owner=-1;unit.HeroLevel=1;unit.Hp=100;
                var stats=CrownBoardRules.UnitData(unit);var clip=CrownAnimationRules.Select("Idle",stats.VisualId);
                var sprite=ResourceApi.LoadSprite(clip.Frames[0].SpriteKey);
                controller.Paint(sprite,0);controller.UnitStatus(unit,false);
                await controller.PrepareIdleAnimationAsync();
                controller.Pose(sprite,clip.Frames[0],false);
                foreach(var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                    if(graphic!=view.Unit && graphic!=view.HeroHalo)graphic.enabled=false;
                controller.SetHeroHaloEligibility(true);
                if(!view.HeroHalo.enabled)throw new InvalidOperationException("Living visible hero halo is disabled");
                var idleAnchor=view.HeroHalo.rectTransform.anchoredPosition;
                var idleColor=view.HeroHalo.color;var ringColor=view.HeroRing.color;
                controller.Pose(ResourceApi.LoadSprite(clip.Frames[1].SpriteKey),clip.Frames[1],false);
                if(view.HeroHalo.rectTransform.anchoredPosition!=idleAnchor ||
                    view.HeroRing.rectTransform.anchoredPosition!=idleAnchor)
                    throw new InvalidOperationException("Switching idle frames moved the hero halo");
                var action=new FrameAnimationFrame{Offset=new Vector2(10,18),Scale=1.3f,GroundMotion=Vector2.one};
                controller.Pose(sprite,action,false);
                if(view.HeroHalo.rectTransform.anchoredPosition!=idleAnchor ||
                    view.HeroRing.rectTransform.anchoredPosition!=idleAnchor)
                    throw new InvalidOperationException("Action registration moved the hero halo away from idle frame one");
                controller.Pose(sprite,clip.Frames[0],true);
                var mirroredAnchor=view.HeroHalo.rectTransform.anchoredPosition;
                controller.Pose(sprite,action,true);
                if(view.HeroHalo.rectTransform.anchoredPosition!=mirroredAnchor)
                    throw new InvalidOperationException("Action registration moved the mirrored hero halo");
                controller.Pose(sprite,clip.Frames[0],false);
                target=new RenderTexture(384,384,24);target.Create();camera.targetTexture=target;
                pixels=new Texture2D(384,384,TextureFormat.RGB24,false);
                Canvas.ForceUpdateCanvases();viewport.GetComponent<UnityEngine.UI.RectMask2D>().PerformClipping();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,384,384),0,0);pixels.Apply();var withHalo=pixels.GetPixels32();
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));System.IO.File.WriteAllBytes(output,pixels.EncodeToPNG());
                view.HeroHalo.enabled=false;Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();
                pixels.ReadPixels(new Rect(0,0,384,384),0,0);pixels.Apply();var withoutHalo=pixels.GetPixels32();
                int litPixels=0;var backdrop=withoutHalo[0];
                for(int i=0;i<withHalo.Length;i++)
                {
                    var c=withoutHalo[i];
                    bool model=Math.Abs(c.r-backdrop.r)+Math.Abs(c.g-backdrop.g)+Math.Abs(c.b-backdrop.b)>15;
                    if(model && withHalo[i].r+withHalo[i].g+withHalo[i].b>c.r+c.g+c.b+6)litPixels++;
                }
                if(litPixels==0)throw new InvalidOperationException("Foreground aura does not brighten the model");
                if(view.GroundLayer.parent!=view.UnitLayer || view.GroundLayer.GetSiblingIndex()<=view.Unit.transform.GetSiblingIndex() || view.GroundLayer.GetSiblingIndex()>=view.HitFlash.transform.GetSiblingIndex())
                    throw new InvalidOperationException("Aura must draw above the model and below combat feedback");
                if(view.HeroRing.transform.parent!=view.UnitLayer || view.HeroRing.transform.GetSiblingIndex()>=view.Unit.transform.GetSiblingIndex())
                    throw new InvalidOperationException("Foot ring must draw below the model");
                if(view.HeroRing.material.GetVector("_FootEllipse")!=view.HeroHalo.material.GetVector("_FootEllipse"))
                    throw new InvalidOperationException("Ring and aura must share the same ellipse");
                int changed=0;
                for(int i=0;i<withHalo.Length;i++)
                    if(Math.Abs(withHalo[i].r-withoutHalo[i].r)+Math.Abs(withHalo[i].g-withoutHalo[i].g)+Math.Abs(withHalo[i].b-withoutHalo[i].b)>6)
                    changed++;
                view.HeroHalo.enabled=true;view.HeroRing.enabled=false;view.Unit.enabled=false;
                foreach(var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if(renderer!=view.HeroHalo.Renderer)renderer.enabled=false;
                Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();
                pixels.ReadPixels(new Rect(0,0,384,384),0,0);pixels.Apply();
                var origin=camera.WorldToScreenPoint(view.HeroHalo.rectTransform.position);
                var feet=pixels.GetPixel(Mathf.RoundToInt(origin.x),Mathf.RoundToInt(origin.y-18*pixelsPerUnit));
                var center=pixels.GetPixel(Mathf.RoundToInt(origin.x),Mathf.RoundToInt(origin.y));var upper=pixels.GetPixel(Mathf.RoundToInt(origin.x),Mathf.RoundToInt(origin.y+12*pixelsPerUnit));var background=pixels.GetPixel(0,0);
                if(feet.r+feet.g+feet.b<=center.r+center.g+center.b || center.r+center.g+center.b<=upper.r+upper.g+upper.b || upper.r+upper.g+upper.b<=background.r+background.g+background.b+.02f)
                    throw new InvalidOperationException("Hero aura must originate at the feet and fade upward");
                float middleLight=center.r+center.g+center.b-background.r-background.g-background.b;
                float upperLight=upper.r+upper.g+upper.b-background.r-background.g-background.b;
                if(upperLight>=middleLight*.4f)throw new InvalidOperationException("Upper aura must fade rapidly");
                // Sample beyond the one-screen-pixel antialias overlap at every preview scale.
                var ellipse=view.HeroHalo.material.GetVector("_FootEllipse");
                var extent=view.HeroHalo.rectTransform.rect.size*pixelsPerUnit;
                var foot=(Vector2)origin+Vector2.Scale(new Vector2(ellipse.x-.5f,ellipse.y-.5f),extent);
                var radii=Vector2.Scale(new Vector2(ellipse.z,ellipse.w),extent);
                // At x = 0.6 radii, the lower arc lies 0.8 radii below the centre.
                int arcX=Mathf.RoundToInt(foot.x+.6f*radii.x);
                float arcY=foot.y-.8f*radii.y;
                var belowArc=pixels.GetPixel(arcX,Mathf.FloorToInt(arcY)-2);
                var aboveArc=pixels.GetPixel(arcX,Mathf.CeilToInt(arcY)+2);
                if(Math.Abs(belowArc.r-background.r)+Math.Abs(belowArc.g-background.g)+Math.Abs(belowArc.b-background.b)>.02f || aboveArc.r+aboveArc.g+aboveArc.b<=background.r+background.g+background.b+.02f)
                    throw new InvalidOperationException($"Aura boundary mismatch at {arcX},{arcY}, foot={foot}, radii={radii}, below={belowArc}, above={aboveArc}, background={background}");
                foreach(int side in new[]{-1,1})
                {
                    var inside=pixels.GetPixel(Mathf.RoundToInt(foot.x+side*.88f*radii.x),Mathf.RoundToInt(foot.y));
                    var outside=pixels.GetPixel(Mathf.RoundToInt(foot.x+side*1.1f*radii.x),Mathf.RoundToInt(foot.y));
                    if(inside.r+inside.g+inside.b<=background.r+background.g+background.b+.02f ||
                        Math.Abs(outside.r-background.r)+Math.Abs(outside.g-background.g)+Math.Abs(outside.b-background.b)>.02f)
                        throw new InvalidOperationException("Aura base must meet the ellipse endpoints");
                }
                view.Unit.enabled=true;
                float steadyAlpha=view.HeroHalo.color.a;
                var update=typeof(CrownUnitController).GetMethod("OnCrownUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                update.Invoke(controller,new object[]{.37f});
                update.Invoke(controller,new object[]{.47f});
                float expectedAlpha=DataApi.GetData<CrownPresentationData>().HeroHaloColor.a*view.Unit.color.a*.8f;
                if(view.HeroHalo.color!=idleColor || view.HeroRing.color!=ringColor ||
                    !Mathf.Approximately(steadyAlpha,expectedAlpha))
                    throw new InvalidOperationException("Aura and ring must retain steady opacity while time advances");
                controller.SetHeroHaloEligibility(false);
                if(view.HeroHalo.enabled || view.HeroRing.enabled)throw new InvalidOperationException("Hidden hero halo is enabled");
                controller.SetHeroHaloEligibility(true);float readyAlpha=view.HeroHalo.color.a;
                controller.UnitStatus(unit,false,true);
                if(!view.HeroHalo.enabled || view.HeroHalo.color.a>=readyAlpha)
                    throw new InvalidOperationException("Unavailable hero halo should remain visible but dimmer");
                unit.Hp=0;controller.UnitStatus(unit,false);
                if(view.HeroHalo.enabled || view.HeroRing.enabled)throw new InvalidOperationException("Dead hero halo is enabled");
                ordinary.Id=101;ordinary.UnitId="Empire_Knight";ordinary.Owner=-1;ordinary.Hp=100;
                controller.UnitStatus(ordinary,false);
                if(view.HeroHalo.enabled || view.HeroRing.enabled)throw new InvalidOperationException("Ordinary unit halo is enabled");
                if(changed==0)throw new InvalidOperationException("Enabled hero halo produces no visible pixels");
                return "Hero aura visible pixels="+changed+"; unit lit pixels="+litPixels+
                    "; idle/action anchor, mirrored anchor, steady brightness, upward falloff, visibility and dimming passed; "+output;
            }
            finally
            {
                unit.CollectToPool();ordinary.CollectToPool();if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }

        public static string RunRoundProgression()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);records.Add("PASS "+label);}
            var input=CrownFrontVerification.StandardInput();
            foreach(var player in input.Players){player.InitialFood=100000;player.InitialGold=100000;}
            input.ValidateStructure();
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                battle.State=CreateBattle(input);var state=battle.State;
                Check(state.Winner==-2,"battle initializes without a round-cap setting");
                for(int i=0;i<210;i++)
                {
                    string error=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.EndTurn,Player=state.CurrentPlayer,Revision=state.Revision});
                    if(error!=null)throw new InvalidOperationException(error);
                    if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
                    Check(state.Winner==-2,"normal turn continues "+(i+1));
                }
                Check(state.Round==106,"round counter advances past former game caps");
                Check(state.Armies[0].Info.OwnTurn>100 && state.Armies[1].Info.OwnTurn>100,"per-player turn lifecycle continues");
                int surrendered=state.CurrentPlayer;
                string surrender=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Surrender,Player=surrendered,Revision=state.Revision});
                Check(surrender==null && state.Winner>=0 && state.Armies[surrendered].Info.Defeated,"surrender still ends the battle through normal victory rules");
            }
            finally{battle.CollectToPool();}
            System.IO.File.WriteAllLines("AutoDoc/Temp/2026-10-31-Remove-Turn-Limit-Verification.txt",records);
            return records.Count+" round progression checks passed";
        }

        public static string Run(string entryPath="Assets/Resources/Editor/UnitAnimationTest.asset")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var entry=AssetDatabase.LoadAssetAtPath<CrownBattleStageEntryAsset>(entryPath)
                ??throw new ArgumentException("Battle entry could not be loaded: "+entryPath);
            var input=entry.Startup.CreateSnapshot();
            input.FullTechnology=entry.FullTechnology;
            input.ValidateStructure();
            var records=new List<string>();
            var checks=0;

            void Check(bool succeeded,string description)
            {
                if(!succeeded)throw new InvalidOperationException(description);
                checks++;
                records.Add("PASS "+description);
            }
            void Execute(CrownBattleComponent battle,CrownAction action,string description)
            {
                var state=battle.State;
                action.Player=state.CurrentPlayer;
                action.Revision=state.Revision;
                string error=CrownActionRules.Execute(state,action);
                Check(error==null,description+(error==null?"":": "+error));
                if(state.Phase==CrownPhase.Presenting)CrownPresentation.Tick(battle,0,true);
            }
            void Scenario(Action<CrownBattleComponent> verify,bool fullTechnology,int? firstPlayer=null)
            {
                var configuration=input.CreateSnapshot();
                configuration.FullTechnology=fullTechnology;
                if(firstPlayer.HasValue)configuration.FirstPlayer=firstPlayer.Value;
                // The smoke fixture uses the entry's explicit roster; map guards belong to normal Stage loading.
                configuration.SpawnMapUnits=false;
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                try
                {
                    battle.State=CreateBattle(configuration);
                    verify(battle);
                }
                finally {battle.CollectToPool();}
            }

            Scenario(battle=>
            {
                var state=battle.State;
                for(int p=0;p<state.Armies.Length;p++)
                {
                    var army=state.Armies[p];if(army.Info.Control==CrownPlayerControl.Closed)continue;
                    Check(army.Info.Identity!=null && army.Info.Identity.Player==p && army.Info.Identity.Team==army.Info.Team &&
                        army.Info.Identity.ColorRgb==CrownPlayerColors.ForPlayer(state,p),"battle entry creates independent player identity "+p);
                    Check(!string.IsNullOrWhiteSpace(army.Info.Identity.Name) && (string.IsNullOrEmpty(army.Info.Identity.PortraitKey) || ResourceApi.LoadSprite(army.Info.Identity.PortraitKey)!=null),"identity has localized name and valid optional avatar "+p);
                }
                var profile=new CrownPreferenceData{PlayerName="  Local commander  ",PlayerPortraitKey="Crown_Role_Mayor"};
                var local=new CrownArmyState{Info={Control=CrownPlayerControl.Local,Faction=CrownFaction.Empire,Team=3,ColorRgb=0x497DCD}};
                var identity=CrownSetupRules.CreateIdentity(2,local,profile);
                Check(identity.Name=="Local commander" && identity.PortraitKey==profile.PlayerPortraitKey && identity.Team==3,"local identity uses personal settings");
                profile.PlayerName="Changed after entry";
                Check(identity.Name=="Local commander","identity retains entry snapshot after profile changes");
                profile.PlayerName=" ";profile.PlayerPortraitKey="missing-avatar";
                identity=CrownSetupRules.CreateIdentity(2,local,profile);
                Check(identity.Name==LocApi.GetLocText("CROWN_TURN_PLAYER",3) && identity.PortraitKey==null,"unset local profile uses player slot and empty avatar for black fill");
                local.Info.Control=CrownPlayerControl.Closed;
                Check(CrownSetupRules.CreateIdentity(2,local,profile)==null,"closed player has no battle identity");
                foreach(var role in CrownSetupRules.SelectableRoles())
                {
                    var ai=new CrownArmyState{Info={Control=CrownPlayerControl.RoleAi,RoleId=role.Id,Faction=role.Faction,Team=2}};
                    identity=CrownSetupRules.CreateIdentity(1,ai,profile);
                    Check(identity.Name==role.DisplayName && identity.PortraitKey==role.PortraitKey,"AI identity uses configured name and portrait "+role.Id);
                    string portrait=role.PortraitKey;
                    try
                    {
                        role.PortraitKey=null;profile.PlayerPortraitKey="Crown_Role_Mayor";
                        identity=CrownSetupRules.CreateIdentity(1,ai,profile);
                        Check(identity.PortraitKey==null && identity.Name==role.DisplayName,"AI without avatar stays empty instead of using personal avatar "+role.Id);
                        Check(CrownSetupRules.RoleProblem(role.Id)==null,"AI without avatar remains selectable "+role.Id);
                    }
                    finally {role.PortraitKey=portrait;}
                }
                Check(battle.TurnBannerPending,"first authored turn waits for banner");
                battle.AnnouncedTurnPlayer=state.CurrentPlayer;battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                Check(!battle.TurnBannerPending,"completed banner permits actions");
                Execute(battle,new CrownAction{Kind=CrownActionKind.EndTurn},"identity transition advances real turn rules");
                Check(state.Winner!=-2 || battle.TurnBannerPending,"incoming player waits for own banner");
                battle.AnnouncedTurnPlayer=state.CurrentPlayer;battle.AnnouncedOwnTurn=state.Armies[state.CurrentPlayer].Info.OwnTurn;
                Execute(battle,new CrownAction{Kind=CrownActionKind.EndTurn},"second identity transition advances real turn rules");
                Check(state.Winner!=-2 || battle.TurnBannerPending,"returning player's next own turn waits again");
                state.Winner=-1;
                Check(!battle.TurnBannerPending,"terminal battle never waits for another banner");
            },false);

            Scenario(battle=>
            {
                records.Add("PASS authored battle initialization");
                var state=battle.State;
                foreach(var unit in state.Units)
                {
                    if(unit.Owner!=state.CurrentPlayer || unit.Acted)continue;
                    var cells=CrownBoardRules.Reachable(state,unit,out _);
                    foreach(var destination in cells.Keys)
                    {
                        if(destination.Equals(unit.Cell))continue;
                    var path=CrownBoardRules.Path(state,unit,destination);
                    if(path==null)continue;
                        Execute(battle,new CrownAction{Kind=CrownActionKind.Wait,Unit=unit.Id,Destination=destination,Path=path,
                            SkipMovementPresentation=true},"legal movement accepted");
                        Check(unit.Cell.Equals(destination),"movement reaches the selected legal destination");
                        return;
                    }
                }
                records.Add("SKIP movement: entry has no movable current-player unit");
            },input.FullTechnology);

            Scenario(battle=>
            {
                var state=battle.State;
                var destinations=new HashSet<CrownCell>();
                foreach(var unit in state.Units)
                {
                    if(unit.Owner!=state.CurrentPlayer || unit.Acted)continue;
                    foreach(var cell in CrownBoardRules.Reachable(state,unit,out _).Keys)
                    {
                        if(cell.Equals(unit.Cell) || destinations.Contains(cell))continue;
                        var path=CrownBoardRules.Path(state,unit,cell);
                        if(path==null || path.Count==0)continue;
                        battle.QueueUnitIntent(new CrownAction{Kind=CrownActionKind.Wait,Player=unit.Owner,
                            Revision=state.Revision,Unit=unit.Id,Destination=cell,Path=path});
                        destinations.Add(cell);break;
                    }
                    if(battle.Commands.Count==2)break;
                }
                if(battle.Commands.Count<2)
                {records.Add("SKIP concurrent movement: entry needs two movable current-player units");return;}
                var first=battle.Commands.Dequeue();var second=battle.Commands.Dequeue();
                Check(CrownMovementRules.TryStart(battle,first),"first queued movement starts");
                Check(CrownMovementRules.TryStart(battle,second) && battle.Movements.Count==2,
                    "second movement starts before the first finishes");
                CrownMovementRules.Tick(battle,.01f);
                Check(battle.Movements.Count==2 && battle.Movements.TrueForAll(move=>move.Time>0),
                    "both movement clocks advance together");
            },input.FullTechnology);

            Scenario(battle=>
            {
                var state=battle.State;
                foreach(var building in state.Buildings)
                foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
                {
                    if(CrownEconomyRules.RecruitProblems(state,building,unit).Count>0)continue;
                    int reserved=CrownEconomyRules.ReservedUnits(state,state.CurrentPlayer);
                    Execute(battle,new CrownAction{Kind=CrownActionKind.Recruit,Building=building.Id,RecruitId=unit.Id},
                        "configured recruitment accepted");
                    Check(CrownEconomyRules.ReservedUnits(state,building.Owner)>reserved,
                        "recruitment produces or reserves the configured batch");
                    return;
                }
                records.Add("SKIP recruitment: entry has no available recruitment order");
            },input.FullTechnology);

            Scenario(battle=>
            {
                var state=battle.State;
                var home=CrownTechnologyRules.Headquarters(state,state.CurrentPlayer);
                foreach(var technology in CrownTechnologyRules.Catalog(state.Armies[state.CurrentPlayer].Info.Faction))
                {
                    if(CrownTechnologyRules.Problems(state,state.CurrentPlayer,technology).Count>0)continue;
                    Execute(battle,new CrownAction{Kind=CrownActionKind.Research,Building=home.Id,TechnologyId=technology.Id},
                        "configured research accepted");
                    Check(state.Armies[state.CurrentPlayer].Progression.Research.TechnologyId==technology.Id,
                        "research records the selected technology");
                    return;
                }
                records.Add("SKIP research: entry has no available research order");
            },false);


            Scenario(battle=>
            {
                var state=battle.State;
                foreach(var actor in state.Units)
                {
                    if(actor.Owner!=state.CurrentPlayer || actor.Acted)continue;
                    foreach(var attackId in CrownBoardRules.UnitData(actor).AttackIds)
                    foreach(var target in state.Units)
                    {
                        if(CrownCombatRules.AttackError(state,actor,actor.Cell,target,attackId)!=null)continue;
                        long health=(long)target.Hp+target.Shield;
                        Execute(battle,new CrownAction{Kind=CrownActionKind.Attack,Unit=actor.Id,Target=target.Id,
                            AttackId=attackId,Destination=actor.Cell,Path=new List<CrownCell>()},"configured attack accepted");
                        Check((long)target.Hp+target.Shield<health,"attack applies damage through the combat rules");
                        return;
                    }
                }
                records.Add("SKIP attack: entry has no current-player attack target");
            },input.FullTechnology);

            Scenario(battle=>
            {
                var state=battle.State;
                foreach(var healer in state.Units)
                {
                    if(healer.Owner!=state.CurrentPlayer || healer.Acted)continue;
                    foreach(var attackId in CrownBoardRules.UnitData(healer).AttackIds)
                    {
                        if(!DataApi.GetData<CrownAttackCsvData>(attackId).IsHealing)continue;
                        foreach(var target in state.Units)
                        {
                            if(target.Hp<=1)continue;
                            int original=target.Hp;
                            // Supply an injured fixture without asserting a particular healing amount.
                            target.Hp--;
                            if(CrownHealingRules.Error(state,healer,healer.Cell,target,attackId)!=null)
                            {
                                target.Hp=original;
                                continue;
                            }
                            int injured=target.Hp;
                            Execute(battle,new CrownAction{Kind=CrownActionKind.Heal,Unit=healer.Id,Target=target.Id,
                                AttackId=attackId,Destination=healer.Cell,Path=new List<CrownCell>()},"configured healing accepted");
                            Check(target.Hp>injured,"healing restores health through the configured response");
                            return;
                        }
                    }
                }
                records.Add("SKIP healing: entry has no available healing target");
            },input.FullTechnology);

            Scenario(battle=>
            {
                var state=battle.State;
                foreach(var unit in state.Units)
                {
                    if(unit.Owner!=state.CurrentPlayer)continue;
                    CrownSkillRules.Restore(unit,CrownBoardRules.UnitData(unit).SpMax);
                    foreach(var owned in unit.Skills)
                    {
                        var skill=DataApi.GetData<CrownSkillCsvData>(owned.Id);
                        foreach(var target in state.Units)
                        {
                            if(CrownSkillRules.Error(state,unit,skill,target,target.Cell)!=null)continue;
                            Execute(battle,new CrownAction{Kind=CrownActionKind.Skill,Unit=unit.Id,SkillId=skill.Id,
                                Target=target.Id,Destination=target.Cell},"configured skill effect resolves");
                            return;
                        }
                    }
                }
                records.Add("SKIP skill: entry has no available skill target");
            },input.FullTechnology);

            Scenario(battle=>
            {
                var state=battle.State;
                foreach(var definition in state.ActiveMap.Buildings)
                {
                    if(definition.SettlementMenu?.Routes==null)continue;
                    var building=CrownBoardRules.Building(state,definition.Id);
                    foreach(var route in definition.SettlementMenu.Routes)
                    foreach(var stage in route.Stages)
                    {
                        if(CrownSettlementConstructionRules.Problems(state,building,stage.Id).Count>0)continue;
                        Execute(battle,new CrownAction{Kind=CrownActionKind.Construction,Building=building.Id,
                            ConstructionStageId=stage.Id},"configured construction accepted");
                        Check(building.Order==CrownOrderKind.None && building.CompletedConstruction.Exists(x=>x.StageId==stage.Id),
                            "construction completes the selected stage immediately");
                        return;
                    }
                }
                records.Add("SKIP construction: entry has no available construction stage");
            },input.FullTechnology);


            int aiPlayer=Array.FindIndex(input.Players,row=>row.Enabled &&
                CrownSetupRules.SelectableRoles().Any(role=>role.Faction==row.Faction));
            if(aiPlayer>=0)Scenario(battle=>
            {
                var state=battle.State;
                var army=state.Armies[state.CurrentPlayer];
                var role=CrownSetupRules.SelectableRoles().FirstOrDefault(row=>row.Faction==army.Info.Faction);
                army.Info.Control=CrownPlayerControl.RoleAi;
                army.Info.RoleId=role.Id;
                Execute(battle,CrownAiPlanner.Next(state),"AI command accepted by ordinary action rules");
            },input.FullTechnology,aiPlayer);
            else records.Add("SKIP AI: entry factions have no selectable role");

            Scenario(battle=>
            {
                var state=battle.State;
                int ownTurns=state.Armies.Sum(army=>army.Info.OwnTurn);
                Execute(battle,new CrownAction{Kind=CrownActionKind.EndTurn},"end turn accepted");
                Check(state.Armies.Sum(army=>army.Info.OwnTurn)>ownTurns,"end turn advances a player's turn");
            },input.FullTechnology);

            return checks+" positive checks passed\n"+string.Join("\n",records);
        }

        /// <summary>Checks skill, technology and upgrade translations against their CSV inputs.</summary>
        public static string RunCombatDescriptions()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            string originalLanguage=LocApi.GetCurrentLanguage();var originalLoader=LocApi.LoadCsvByNameFunction;
            try
            {
                if(LocApi.GetLanguageList().Count==0)
                    new LocLanguageCsvData().ReadFromString("LocLanguageList",System.IO.File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;
                LocApi.SetCurrentLanguage(null);
                foreach(string language in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(language);
                    void Description(string id,string key,string text)
                    {
                        Check(!string.IsNullOrWhiteSpace(text) && text!=key && !text.Contains('{') && !text.Contains('}'),language+" "+id+" formats");
                        records.Add(id+": "+text);
                    }
                    foreach(var upgrade in DataApi.GetEnumerator<CrownHeroUpgradeCsvData>())Description(upgrade.Id,upgrade.DescriptionKey,upgrade.Description);
                    foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>())Description(skill.Id,skill.DescriptionKey,skill.Description);
                    foreach(var skill in DataApi.GetEnumerator<CrownFactionSkillCsvData>())
                        Description(skill.Id,skill.DescriptionKey,LocApi.GetLocText(skill.DescriptionKey,skill.Duration,skill.Cooldown));
                    foreach(var technology in DataApi.GetEnumerator<CrownTechnologyCsvData>())
                    {
                        var text=technology.Description;
                        Check(!string.IsNullOrWhiteSpace(text) && text!=technology.DescriptionKey && !text.Contains('{') && !text.Contains('}'),
                            language+" technology "+technology.Id+" still formats");
                    }
                    var tough=DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-TOUGH");var inputs=tough.Responses.Blackboard;
                    try
                    {
                        if(!TaskBlackboardInjection.TryParse("Changes,string,Shield:23:1",out var changed,out var error))throw new ArgumentException(error);
                        tough.Responses.Blackboard=changed;
                        Check(tough.Description.Contains("23") && tough.Source("Republic_Will").Changes.Any(x=>x.Attribute==ECrownAttribute.Shield && x.Flat==23),
                            language+" shield description and effect follow the same changed input");
                    }
                    finally{tough.Responses.Blackboard=inputs;}
                    var reload=DataApi.GetData<CrownSkillCsvData>("reload");int cost=reload.SpCost;
                    string reloadText=reload.Description;
                    var caster=ObjectPool<CrownUnitState>.Alloc();
                    try
                    {
                        reload.SpCost=cost+1;
                        Check(CrownSkillRules.Cost(caster,reload)==cost+1 && reload.Description==reloadText && !reloadText.Contains("SP"),
                            language+" reload cost changes independently of the tooltip text");
                    }
                    finally{reload.SpCost=cost;caster.CollectToPool();}
                    var hammer=DataApi.GetData<CrownSkillCsvData>("will-hammer");var callback=hammer.EffectBlackboard;
                    try
                    {
                        if(!TaskBlackboardInjection.TryParse("CallbackBlackboard,string,SelfRestoreSp\\,int\\,17",out var changed,out var error))throw new ArgumentException(error);
                        hammer.EffectBlackboard=changed;
                        Check(DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-STRONG_THROW").Description.Contains("17"),
                            language+" upgrade description follows the referenced skill callback input");
                    }
                    finally{hammer.EffectBlackboard=callback;}
                    var hammerAttack=DataApi.GetData<CrownAttackCsvData>(hammer.AttackId);double multiplier=hammerAttack.DamageMultiplier;
                    try
                    {
                        hammerAttack.DamageMultiplier=2;
                        Check(hammer.Description.Contains("200%") && DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-HAMMER").Description.Contains("200%"),
                            language+" hammer and unlock descriptions follow the attack multiplier");
                    }
                    finally{hammerAttack.DamageMultiplier=multiplier;}
                }
            }
            finally
            {
                LocApi.SetCurrentLanguage(originalLanguage);
                LocApi.LoadCsvByNameFunction=originalLoader;
            }
            return string.Join("\n",records);
        }

        /// <summary>Runs configuration and skill integration regressions without entering Play Mode.</summary>
        public static string RunSkillCasting()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            TaskBlackboardInjection Inputs(string text)
            {
                if(!TaskBlackboardInjection.TryParse(text,out var value,out var error))throw new ArgumentException(error);
                return value;
            }
            void Scenario(Action<CrownBattleState> verify)
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="skill-casting-verification",Width=12,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,RandomState=12345,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                try{verify(battle.State);}finally{battle.CollectToPool();}
            }
            CrownSummonRules.ValidateCatalog();CrownHeroRules.ValidateCatalog();
            Check(true,"configured phase graphs and hero tag sources validate");
            Scenario(state=>
            {
                state.Armies[0].Info.Faction=CrownFaction.Werewolf;
                state.Armies[0].Progression.GlobalSkills.Add(new CrownFactionSkillState{ModelState="Wolf"});
                var launcher=CrownEconomyRules.AddUnit(state,"Werewolf_Trebuchet",0,new CrownCell(2,5),false);
                CrownAttributeRules.SetTemporary(launcher,new CrownAttributeSource{Id="werewolf.trebuchet.assembled"});
                var wolf=CrownEconomyRules.AddUnit(state,"Werewolf_Farmer",0,new CrownCell(4,5),false);
                int before=wolf.Hp;
                CrownUnitState Guard(int x,int y,int owner=1)=>CrownEconomyRules.AddUnit(state,"Empire_Swordsman",owner,new CrownCell(x,y),false,hp:30,shield:0);
                var neighbors=new[]{Guard(6,5),Guard(8,5),Guard(7,4,0),Guard(7,6)};
                CrownTemporaryShieldRules.Add(state,neighbors[0],10,type:CrownDamageType.Physical);
                CrownTemporaryShieldRules.Add(state,neighbors[1],10,type:CrownDamageType.Magical);
                var diagonal=Guard(6,4);
                var action=new CrownAction{Kind=CrownActionKind.Skill,Unit=launcher.Id,Target=wolf.Id,SkillId="werewolf-throw",Destination=new CrownCell(7,5)};
                string error=CrownSkillRules.Execute(state,action);
                Check(error==null && launcher.Acted && wolf.Cell.Equals(action.Destination),"werewolf throw relocates and spends the attack action "+error);
                Check(wolf.Hp==before && diagonal.Hp==30,"landing spares the passenger and diagonals");
                Check(neighbors.All(u=>u.Hp==23) && state.Events.Count(e=>e.Kind==CrownEventKind.AreaDamage)==4,
                    "landing deals seven damage once to each orthogonal ally or enemy");
                Check(neighbors[0].PhysicalBarrier==10 && neighbors[1].MagicalBarrier==10,
                    "type-specific barriers do not absorb landing true damage");
            });
            Scenario(state=>
            {
                var will=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                var elliott=CrownEconomyRules.AddUnit(state,"Republic_Elliott",0,new CrownCell(4,5),false);
                var w=CrownBoardRules.UnitData(will);var e=CrownBoardRules.UnitData(elliott);
                var ordinary=new CrownAttackProfile(w,"Republic_Will_PrimaryAttack");var hammer=new CrownAttackProfile(w,"Republic_Will_Hammer");
                var sword=new CrownAttackProfile(e,"Republic_Elliott_PrimaryAttack");
                Check(w.Hp==50 && w.Armor==2 && ordinary.Minimum==6 && ordinary.Maximum==18,"Will uses requested base health armor and attack");
                Check(e.Hp==60 && e.Armor==4 && sword.Minimum==12 && sword.Maximum==23,"Elliott uses requested base health armor and attack");
                Check(hammer.Minimum==9 && hammer.Maximum==27,"hammer deals configured 150 percent of ordinary attack");
                CrownAttributeRules.SetTemporary(will,new CrownAttributeSource{Id="verification:ordinary-damage",Description="verification",
                    AttackAllTags=ECrownAttackTag.Melee|ECrownAttackTag.Physical,
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.DamageMin,Flat=2,Multiplier=1},
                        new CrownAttributeChange{Attribute=ECrownAttribute.DamageMax,Flat=2,Multiplier=1}}});
                w=CrownBoardRules.UnitData(will);ordinary=new CrownAttackProfile(w,"Republic_Will_PrimaryAttack");hammer=new CrownAttackProfile(w,"Republic_Will_Hammer");
                Check(ordinary.Minimum==8 && ordinary.Maximum==20 && hammer.Minimum==12 && hammer.Maximum==30,
                    "hammer scales the ordinary attack with its melee modifiers rather than an independent ranged base");
                var target=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(5,5),false,hp:1000,shield:0);
                var preview=CrownAttackData.Create(hammer,CrownBoardRules.UnitData(target),0);
                try{Check(preview.Minimum==12 && preview.Maximum==30,"common attack builder receives the scaled projected interval");}
                finally{preview.Release();}
                CrownAttributeRules.SetTemporary(will,new CrownAttributeSource{Id="verification:hero-growth",Description="verification",
                    Layer=ECrownAttributeLayer.Growth,
                    Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.DamageMin,Multiplier=1.5},
                        new CrownAttributeChange{Attribute=ECrownAttribute.DamageMax,Multiplier=1.5}}});
                w=CrownBoardRules.UnitData(will);ordinary=new CrownAttackProfile(w,"Republic_Will_PrimaryAttack");hammer=new CrownAttackProfile(w,"Republic_Will_Hammer");
                Check(ordinary.Minimum==12 && ordinary.Maximum==30 && hammer.Minimum==18 && hammer.Maximum==45,
                    "hero base growth and flat bonuses are applied once before the hammer damage multiplier");
            });
            Scenario(state=>
            {
                state.Phase=CrownPhase.Ready;
                var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(8,5),false);
                int maximum=CrownBoardRules.UnitData(actor).Shield;
                var purchaseError=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=state.CurrentPlayer,
                    Revision=state.Revision,Unit=actor.Id,HeroUpgradeId="WILL-TOUGH"});
                Check(purchaseError==null,"thick skinned purchase succeeds: "+purchaseError);
                Check(CrownBoardRules.UnitData(actor).Shield==maximum+10 && actor.Shield==maximum+10 && actor.GrantedShieldRemaining==0,
                    "thick skinned raises recurring shield maximum rather than one-time granted shield");
                actor.Shield=0;CrownEconomyRules.BeginTurn(state);
                Check(actor.Shield==maximum+10,"thick skinned shield regenerates at owner turn start");
                var initial=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(4,5),false,
                    startup:new CrownUnitStartupData{HeroUpgradeIds=new[]{"WILL-TOUGH"}});
                Check(CrownBoardRules.UnitData(initial).Shield==maximum+10 && initial.Shield==maximum+10 && initial.GrantedShieldCapacity==0,
                    "startup upgrade uses the same recurring shield source");
            });
            Scenario(state=>
            {
                var actor=CrownEconomyRules.AddUnit(state,"Empire_Catapult",0,new CrownCell(2,5),false);
                var skill=DataApi.GetData<CrownSkillCsvData>("catapult");
                var center=new CrownCell(7,5);
                Check(CrownBoardRules.UnitData(actor).AttackIds.Length==0 &&
                    !CrownAttackRules.Available(state,actor,3,requestedId:skill.AttackId).HasValue,
                    "catapult has no ordinary attack even with an explicit skill payload ID");
                for(int y=4;y<=6;y++)for(int x=6;x<=8;x++)CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(x,y),false);
                uint before=state.RandomState;
                Check(!CrownSkillRules.IsInstant(state,actor,skill) && CrownSkillRules.MaximumRange(state,actor,skill)>0,"catapult cast-cell graph supplies targeting mode and range");
                var target=CrownBoardRules.UnitAt(state,center);
                Check(CrownSkillRules.Error(state,actor,skill,target,center)==null,"catapult accepts configured center");
                var preview=CrownCombatPreviewDisplay.Build(state,actor,target,new CrownAttackProfile(CrownBoardRules.UnitData(actor),skill.AttackId));
                Check(!string.IsNullOrEmpty(preview.Calculation) && state.RandomState==before,"cell validation and attack preview do not consume battle randomness");
                Check(CrownSkillRules.Execute(state,new CrownAction{SkillId=skill.Id,Unit=actor.Id,Target=target.Id,Destination=center})==null,"catapult target and common effect tasks resolve");
                var hits=state.Events.Where(e=>e.Kind=="散射" || e.Kind=="散射落空").ToList();
                Check(hits.Count==3 && hits.Select(e=>e.Cell).Distinct().Count()==3 && hits.All(e=>Math.Abs(e.Cell.X-center.X)<=1 && Math.Abs(e.Cell.Y-center.Y)<=1),"catapult selects three distinct configured area cells exactly once");
                Check(actor.Acted && CrownBuffRules.CannotAttack(state,actor),"catapult preserves attack consumption and reload callback");
            });
            foreach(bool tagged in new[]{false,true})foreach(bool lethal in new[]{false,true})
                Scenario(state=>
                {
                    var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                    CrownSkillRules.Grant(actor,"will-hammer");actor.Sp=0;
                    if(tagged)CrownAttributeRules.SetTemporary(actor,DataApi.GetData<CrownHeroUpgradeCsvData>("WILL-STRONG_THROW").Source(actor.UnitId));
                    var target=CrownEconomyRules.AddUnit(state,lethal?"Shared_Priest":"Republic_Will",1,new CrownCell(5,5),false,hp:lethal?1:-1,shield:0);
                    int targetId=target.Id;
                    Check(CrownSkillRules.Execute(state,new CrownAction{SkillId="will-hammer",Unit=actor.Id,Target=targetId,Destination=target.Cell})==null,"hammer default target resolves tagged="+tagged+" lethal="+lethal);
                    int expected=tagged && lethal?10:0;
                    Check(actor.Sp==expected,"hammer scoped death callback obeys tag and actual kill tagged="+tagged+" lethal="+lethal);
                    Check(state.Events.Count(e=>e.Kind=="SP恢复")== (expected>0?1:0),"hammer never duplicates SP reward");
                    if(lethal)
                    {
                        var another=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(4,5),false,hp:1,shield:0);
                        actor.Acted=false;CrownCombatRules.Resolve(state,actor,another,another.Cell,false,"Republic_Will_PrimaryAttack");
                        Check(actor.Sp==expected,"completed skill leaves no death listener on subsequent attacks");
                    }
                });
            Scenario(state=>
            {
                var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                var build=DataApi.GetData<CrownSkillCsvData>("will-build");
                Check(CrownSkillRules.Execute(state,new CrownAction{SkillId=build.Id,Unit=actor.Id,Destination=new CrownCell(4,5),Target=-1})==null && actor.Channel!=null,
                    "other skill uses cell and effect tasks without attack target selection");
                var tower=state.Units.Single(u=>u.UnitId=="Republic_Will_Watchtower");
                Check(tower.Summon!=null && (CrownBoardRules.UnitData(tower).Tags&ECrownUnitTag.Summon)!=0,
                    "Will build skill creates watchtower with dynamic summon identity before inheritance");
            });
            Scenario(state=>
            {
                var actor=CrownEconomyRules.AddUnit(state,"Shared_Priest",0,new CrownCell(3,5),false);
                var target=CrownEconomyRules.AddUnit(state,"Shared_Priest",0,new CrownCell(4,5),false,hp:1);
                var skill=new CrownSkillCsvData{Id="verification-heal",NameKey="verify",DescriptionKey="verify",IconKey="verify",SkillType=ECrownSkillType.Heal,
                    CastCellTask="CrownSkillCastCells",CastCellBlackboard=Inputs("TargetType,int,2;MinRange,int,0;Range,int,4;AreaRadius,int,0;GridColor,string,#40D9664D"),
                    EffectTask="CrownSkillCatapult",EffectBlackboard=Inputs(""),AttackId="Shared_Priest_Healing"};
                DataApi.SetData(skill.Id,skill);CrownSkillRules.Grant(actor,skill.Id);actor.Acted=true;
                uint before=state.RandomState;int hp=target.Hp;
                Check(CrownSkillRules.Error(state,actor,skill,target,target.Cell)==null,"free healing skill is independent of spent ordinary attack action");
                var preview=CrownCombatPreviewDisplay.Build(state,actor,target,new CrownAttackProfile(CrownBoardRules.UnitData(actor),skill.AttackId));
                Check(!string.IsNullOrEmpty(preview.Calculation) && state.RandomState==before,"healing skill shares preview panel without random sampling");
                Check(CrownSkillRules.Execute(state,new CrownAction{SkillId=skill.Id,Unit=actor.Id,Target=target.Id,Destination=target.Cell})==null && target.Hp>hp,
                    "common effect task applies configured healing payload");
            });
            var shared=DataApi.GetData<CrownSkillCsvData>("empire-charge");
            Check(shared.CastCellBlackboard.GetDouble("Range")==shared.EffectBlackboard.GetDouble("Range") &&
                shared.CastEffectBlackboard.GetDouble("Range")>0,"one charge range feeds both stages");
            var chain=DataApi.GetData<CrownSkillCsvData>("martin-healing-wave");
            Check(chain.TargetBlackboard.Count>0 && ReferenceEquals(chain.PreviewTargetBlackboard,chain.TargetBlackboard),
                "same deterministic task reuses immutable target inputs for preview");
            Scenario(state=>
            {
                var priest=CrownEconomyRules.AddUnit(state,"Northern_OrthodoxPriest",0,new CrownCell(5,5),false);
                var ally=CrownEconomyRules.AddUnit(state,"Empire_Archer",0,new CrownCell(6,5),false,hp:1);
                var prayer=DataApi.GetData<CrownSkillCsvData>("northern-prayer");
                prayer.EffectBlackboard=Inputs("DelayOwnTurns,int,3");
                priest.Sp=100;
                string problem=CrownSkillRules.Execute(state,new CrownAction{Unit=priest.Id,SkillId=prayer.Id,Target=ally.Id,Destination=ally.Cell});
                Check(problem==null && priest.Channel.ReadyOwnTurn==state.Armies[0].Info.OwnTurn+3,"channel delay follows effect input");
            });
            Scenario(state=>
            {
                var unit=CrownEconomyRules.AddUnit(state,"Empire_Knight",0,new CrownCell(4,5),false);
                var victim=CrownEconomyRules.AddUnit(state,"Empire_Archer",1,new CrownCell(8,5),false);
                var skill=DataApi.GetData<CrownSkillCsvData>("nomad-scavenge");
                skill.PassiveBlackboard=Inputs("Event,int,"+(int)CrownCombatEventKind.DeathsSettled+
                    ";EffectTask,string,CrownNearbyDeathHeal;DeathRadius,int,4;SelfHeal,int,9");
                CrownSkillRules.Grant(unit,skill.Id);CrownSkillRules.Grant(unit,skill.Id);
                unit.Hp=10;victim.Hp=0;
                var death=new CrownAttackDeath{TargetId=victim.Id,TargetOwner=victim.Owner};
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.DeathsSettled,unit,deaths:new List<CrownAttackDeath>{death,death});
                Check(unit.Hp==19,"configured death radius and heal apply once across duplicate grants and deaths");
            });
            return records.Count+" skill checks passed\n"+string.Join("\n",records);
        }

        /// <summary>Pure build, policy, cache ownership and Process integration checks in Edit Mode.</summary>
        public static string RunCounterattacks()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())foreach(var id in unit.AttackIds)
            {
                var attack=new CrownAttackProfile(unit,id);
                if(attack.MaxRange<2)continue;
                Check(!CrownAttackRules.Select(unit,2,healing:attack.Definition.IsHealing,requestedId:id,counter:true,allowSkill:true).HasValue,
                    "no counter at distance two: "+id);
            }
            void Scenario(string defenderId,int distance,string counterId, bool reduceMinRange=false,string skillId=null)
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();
                var map=new CrownMapDefinition{Id="counter-verification",Width=12,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,RandomState=71231,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                try
                {
                    var state=battle.State;
                    var actorId=skillId switch
                    {
                        "will-hammer"=>"Republic_Will",
                        "goblin-chain-lightning"=>"Goblin_GoblinShaman",
                        _=>distance==1?"Empire_Spearman":"Empire_Mage"
                    };
                    var actor=CrownEconomyRules.AddUnit(state,actorId,0,new CrownCell(3,3),false);
                    var defender=CrownEconomyRules.AddUnit(state,defenderId,1,new CrownCell(3+distance,3),false);
                    if(reduceMinRange)
                        CrownAttributeRules.SetTemporary(defender,new CrownAttributeSource{Id="verification:range",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.MinRange,Flat=-1,Multiplier=1}}});
                    CrownAttributeRules.SetTemporary(defender,new CrownAttributeSource{Id="verification:survive",Changes=new List<CrownAttributeChange>{new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=1000,Multiplier=1}}});
                    defender.Hp=CrownBoardRules.UnitData(defender).Hp;
                    if(skillId!=null)
                    {
                        if(skillId=="will-hammer")CrownSkillRules.Grant(actor,skillId);
                        var bounce=skillId=="goblin-chain-lightning"
                            ?CrownEconomyRules.AddUnit(state,defenderId,1,new CrownCell(3,4),false):null;
                        actor.Sp=CrownBoardRules.UnitData(actor).SpMax;
                        var action=new CrownAction{Kind=CrownActionKind.Skill,Unit=actor.Id,SkillId=skillId,
                            Target=defender.Id,Destination=defender.Cell,Revision=state.Revision};
                        Check(CrownSkillRules.Execute(state,action)==null && actor.Acted,skillId+" consumes attack action");
                        Check(state.Events.Any(e=>e.Kind=="攻击" && e.Target==defender.Id) && defender.Hp>0 &&
                            (bounce==null || bounce.Hp>0 && state.Events.Any(e=>e.ChainIndex==2 && e.Target==bounce.Id)),
                            skillId+" hits surviving adjacent defenders");
                        Check(!state.Events.Any(e=>e.Kind=="反击"),skillId+" cannot trigger counterattacks");
                        return;
                    }
                    uint rng=state.RandomState;int hp=defender.Hp,actorHp=actor.Hp,events=state.Events.Count;
                    var preview=CrownCombatRules.Preview(state,actor,actor.Cell,defender,new List<CrownCell>());
                    Check(preview.Error==null,"valid preview for "+defenderId+" at distance "+distance);
                    Check(preview.Hits.Any(e=>e.Kind=="反击")== (counterId!=null) &&
                        preview.Hits.Where(e=>e.Kind=="反击").All(e=>e.AttackId==counterId),"preview counter weapon for "+defenderId+" at distance "+distance);
                    Check(state.RandomState==rng && defender.Hp==hp && actor.Hp==actorHp && state.Events.Count==events,"preview preserves live battle for "+defenderId);
                    CrownCombatRules.Resolve(state,actor,defender,defender.Cell,false);
                    Check(state.Events.Any(e=>e.Kind=="攻击" && e.Actor==actor.Id) && defender.Hp>0,"active attack resolves against surviving "+defenderId);
                    Check(state.Events.Any(e=>e.Kind=="反击")== (counterId!=null) &&
                        state.Events.Where(e=>e.Kind=="反击").All(e=>e.AttackId==counterId),"resolved counter weapon for "+defenderId+" at distance "+distance);
                }
                finally{battle.CollectToPool();}
            }
            Scenario("Shared_Priest",2,null);
            Scenario("Shared_Priest",1,"Shared_Staff_MeleeAttack");
            Scenario("Empire_Mage",2,null);
            Scenario("Empire_Mage",1,"Shared_Staff_MeleeAttack");
            Scenario("Empire_Mage",1,"Empire_Mage_PrimaryAttack",reduceMinRange:true);
            Scenario("Northern_FrostDragon",1,"Northern_FrostDragon_Breath");
            Scenario("Northern_FrostDragon",2,null);
            Scenario("Northern_FrostWyvern",1,"Northern_FrostWyvern_Breath");
            Scenario("Northern_FrostWyvern",2,null);
            Scenario("Empire_Archer",2,null);
            Scenario("Republic_PistolCavalry",2,null);
            Scenario("Republic_PistolCavalry",1,"Republic_PistolCavalry_Sabre");
            Scenario("Goblin_GoblinShaman",1,"Shared_Staff_MeleeAttack");
            Scenario("Empire_Catapult",1,null);
            Scenario("Empire_Spearman",1,"Empire_Spearman_PrimaryAttack");
            Scenario("Empire_Spearman",1,null,skillId:"will-hammer");
            Scenario("Empire_Spearman",1,null,skillId:"goblin-chain-lightning");
            return records.Count+" counterattack checks passed\n"+string.Join("\n",records);
        }

        public static string RunRobinHood(string output="AutoDoc/Temp/2026-11-05-RobinHood-Validation.txt")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var rows=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);rows.Add("PASS "+label);}
            var unit=DataApi.GetData<CrownUnitCsvData>("Empire_RobinHood");
            var hero=DataApi.GetData<CrownHeroCsvData>("ROBINHOOD");
            Check(unit!=null && hero!=null && hero.UnitId==unit.Id && hero.Faction==CrownFaction.Empire,"hero identity links to Empire unit");
            Check(unit.Hp==35 && unit.Shield==0 && unit.Armor==0,"authored base health and armor");
            Check(CrownHeroRules.IsHero(unit) && unit.SupportsFaction(CrownFaction.Empire),"hero tag and recruitment faction");
            var ranged=unit.AttackDefinition("Empire_RobinHood_PrimaryAttack");
            var melee=unit.AttackDefinition("Empire_RobinHood_MeleeAttack");
            Check(ranged.DamageMin==8 && ranged.DamageMax==18 && ranged.MinRange==2 && ranged.MaxRange==3 && ranged.Indirect,"longbow damage and range");
            Check(melee.DamageMin==7 && melee.DamageMax==14 && melee.MinRange==1 && melee.MaxRange==1 && !melee.Indirect,"sword damage and adjacent range");
            Check(unit.AttackIds.Length==2 && hero.UpgradeIds.Length==0 && unit.SkillIds.Length==0,"base hero has only the requested ordinary attacks");
            CrownHeroRules.ValidateCatalog();CrownUnitModelRules.ValidateCatalog();
            var art=DataApi.GetData<CrownPresentationData>();
            var all=new List<CrownAnimationData>(DataApi.GetEnumerator<CrownAnimationData>());
            for(int level=1;level<=5;level++)
            {
                string visual="Empire_RobinHood_Level"+level;
                var state=new CrownUnitState{UnitId=unit.Id,HeroLevel=level};
                var model=CrownUnitModelRules.Select(unit.Id,null,state);
                Check(model.Id==visual && model.VisualId==visual,"level "+level+" selects unique matching visual");
                var layout=art.Find(visual);Check(layout!=null,"level "+level+" has fixed native layout");
                int frames=0,meleeCandidates=0;
                foreach(var clip in all)
                {
                    if(clip.VisualId!=visual)continue;
                    clip.Validate();frames+=clip.Sequence.Frames.Length;
                    if(clip.GroupId==model.ActionGroups["Melee"])meleeCandidates+=clip.Sequence.Frames.Length;
                    if(clip.Kind==CrownAnimationKind.Move)
                        Check(clip.Sequence.Frames.Length==2 && clip.Sequence.Frames[0].SpriteKey!=clip.Sequence.Frames[1].SpriteKey &&
                            Mathf.Approximately(clip.Sequence.Frames[0].Seconds,.6f) && Mathf.Approximately(clip.Sequence.Frames[1].Seconds,.6f),"level "+level+" has distinct 0.6 second movement pair");
                    foreach(var frame in clip.Sequence.Frames)
                    {
                        string path=CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey);
                        Check(AssetDatabase.LoadAssetAtPath<Sprite>(path)!=null && File.Exists(CrownAnimationResolutionAssets.SourcePath(frame.SpriteKey)),"source and runtime resolve: "+frame.SpriteKey);
                    }
                    if(clip.Kind==CrownAnimationKind.Action && clip.GroupId==model.ActionGroups["Primary"])
                        Check(clip.ActionSettings.ProjectileTaskKey=="CrownProjectileStyle" && !string.IsNullOrEmpty(clip.ActionSettings.ProjectileKey),"level "+level+" arrow uses existing projectile Task");
                }
                Check(frames==9 && meleeCandidates==2,"level "+level+" has all nine poses and two sword candidates");
            }
            Check(AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(hero.PortraitKey))!=null,"hero-table recruitment portrait resolves");
            Check(AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(CrownUnitPortrait.AvatarKey(hero.UnitId)))!=null,"unit-table simplified hero avatar resolves");
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllLines(output,rows);return string.Join("\n",rows);
        }

        public static string RunCompactStorage()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            void Check(bool ok,string reason){if(!ok)throw new InvalidOperationException("Compact roster: "+reason);}
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            var restored=ObjectPool<CrownBattleComponent>.Alloc();
            try
            {
                var state=battle.State=new CrownBattleState();
                var hp=new Dictionary<int,CrownAttribute>();
                var order=new List<int>();
                for(int id=1;id<=70;id++)
                {
                    var unit=ObjectPool<CrownUnitState>.Alloc();
                    unit.UnitId="Empire_Spearman";unit.Owner=id%2;unit.Id=id;
                    unit.AttributeSources.Add(new CrownAttributeSource{Id="storage-test",
                        Changes={new CrownAttributeChange{Attribute=ECrownAttribute.Hp,Flat=id,Multiplier=1}}});
                    CrownAttributeRules.Bind(state,unit);
                    hp.Add(id,unit.Attributes.Attribute(ECrownAttribute.Hp));
                    unit.Cell=new CrownCell(id,3);unit.Hp=id;unit.Sp=id+1;unit.MovementSpent=5000000000L+id;
                    unit.Acted=id%2==0;unit.FacingLeft=!unit.Acted;
                    state.AddUnit(unit);order.Add(id);
                    for(int j=0;j<id%11;j++)unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.Burning,Stacks=id+j});
                }
                void Verify(CrownBattleState s)
                {
                    Check(s.Units.Count==order.Count,"count");
                    for(int i=0;i<order.Count;i++)
                    {
                        var u=s.Units[i];int id=order[i];
                        Check(u.Id==id && s.UnitById(id)==u && u.Owner==id%2 && u.Hp==id && u.Sp==id+1,"identity and vitals "+id);
                        Check(u.Cell.Equals(new CrownCell(id,3)) && u.MovementSpent==5000000000L+id &&
                            u.Acted==(id%2==0) && u.FacingLeft!=u.Acted,"position and actions "+id);
                        Check(u.Buffs.Count==id%11 && u.Buffs.Select((b,j)=>b.Stacks==id+j).All(match=>match),"buffs "+id);
                        if(s==state)Check(u.Attributes.Attribute(ECrownAttribute.Hp)==hp[id] &&
                            u.Attributes.Hp==hp[id].BaseValue+id,"modifier binding "+id);
                    }
                }
                Verify(state);
                foreach(int slot in new[]{31,0,69})
                {
                    var removed=state.Units[slot];
                    state.RemoveUnitAt(slot);order.RemoveAt(slot);
                    Verify(state);
                    state.AddUnit(removed);order.Add(removed.Id);
                    Verify(state);
                }
                var snapshot=JsonUtility.ToJson(state);
                restored.State=JsonUtility.FromJson<CrownBattleState>(snapshot);
                Verify(restored.State);
                restored.State.Units[0].Hp=0;restored.State.Units[0].Buffs.Clear();
                Verify(state);
                JsonUtility.FromJsonOverwrite(snapshot,restored.State);
                Verify(restored.State);
                var legacy=JsonUtility.FromJson<CrownUnitState>("{\"Id\":42,\"Owner\":1,\"Hp\":23,\"Shield\":5,\"Sp\":7,\"Moved\":true,\"Buffs\":[{\"Stacks\":6}]}");
                Check(legacy.Id==42 && legacy.Owner==1 && legacy.Hp==23 && legacy.Shield==5 &&
                    legacy.Sp==7 && legacy.Moved && legacy.Buffs.Single().Stacks==6,"legacy unit fields");
                legacy.CollectToPool();
                return "PASS 70 units, ordered removal/re-entry, attributes, buffs, JSON load/overwrite and isolation";
            }
            finally{restored.CollectToPool();battle.CollectToPool();}
        }

        public static string RunAttackData()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var records=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);records.Add("PASS "+message);}
            void Scenario(Action<CrownBattleState> verify)
            {
                var battle=ObjectPool<CrownBattleComponent>.Alloc();var map=new CrownMapDefinition{Id="attack-data-verification",Width=12,Height=12};
                battle.State=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,RandomState=71231,
                    Armies=new[]{new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=0,OwnTurn=1}},new CrownArmyState{Info={Control=CrownPlayerControl.Local,Team=1,OwnTurn=1}}}};
                try{verify(battle.State);}finally{battle.CollectToPool();}
            }
            CrownSummonRules.ValidateCatalog();
            Scenario(state=>
            {
                var unit=CrownEconomyRules.AddUnit(state,"Werewolf_MarketVendor",0,new CrownCell(3,3),false);
                var visible=new List<CrownUnitBuff>();
                var stall=DataApi.GetData<CrownSkillCsvData>("werewolf-stall");
                var forge=DataApi.GetData<CrownSkillCsvData>("werewolf-fine-weapons");
                var sourceId=stall.EffectBlackboard.GetString("SourceId");
                CrownAttributeRules.SetTemporary(unit,new CrownAttributeSource{Id=sourceId,Description=stall.DisplayName,
                    Changes={new CrownAttributeChange{Attribute=ECrownAttribute.Armor,Flat=6,Multiplier=1}}});
                unit.Buffs.Add(new CrownUnitBuff{Kind=CrownBuffKind.TimedAttributes,SourceId="weapon:"+forge.Id,ExpiresOnOwnTurn=3});
                int count=unit.Buffs.Count;
                for(int pass=0;pass<2;pass++)
                {
                    CrownBuffRules.CollectVisible(unit,visible,state);
                    Check(visible.Count(b=>b.IconKey=="Crown_Buff_Stall")==1 && visible.Count(b=>b.IconKey=="Crown_Buff_Forged")==1 &&
                        unit.Buffs.Count==count,"linked and timed status displays are independent and read-only");
                }
            });
            Scenario(state=>
            {
                var target=CrownEconomyRules.AddUnit(state,"Goblin_OgreWarrior",0,new CrownCell(3,3),false);
                var actor=CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(6,3),false);
                int hp=target.Hp;
                void Add(CrownBuffKind kind,int amount,int turns)=>target.Buffs.Add(new CrownUnitBuff
                {
                    Kind=kind,EffectAmount=amount,Stacks=turns,SourceActorId=actor.Id,SourcePlayer=actor.Owner,
                    SourceId=kind==CrownBuffKind.Poisoned?"nomad-poison":"technology-goblin-barbed-javelin"
                });
                Add(CrownBuffKind.Poisoned,2,1);
                Add(CrownBuffKind.Bleeding,1,1);
                Add(CrownBuffKind.Poisoned,4,2);
                Add(CrownBuffKind.Bleeding,2,1);
                var rows=new List<CrownUnitBuff>();
                CrownBuffRules.CollectVisible(target,rows,state);
                var poison=rows.First(b=>b.Kind==CrownBuffKind.Poisoned);
                Check(CrownBuffRules.DescribeStatus(state,target,poison,rows)==
                    LocApi.GetLocText("CROWN_BUFF_BAD")+"  "+LocApi.GetLocText("CROWN_BUFF_LAYERS",2)+"\n"+
                    LocApi.GetLocText("CROWN_BUFF_Poison_DESC",6),"stacked poison shows one total without layer details");
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnStarted,player:0);
                int[] Losses()=>state.Events.Where(e=>e.Target==target.Id && e.Kind==CrownEventKind.AreaDamage).Select(e=>e.HpLoss).ToArray();
                Check(target.Hp==hp-9 && Losses().SequenceEqual(new[]{6,3}),"interleaved poison and bleeding resolve once each");
                CrownBuffRules.CollectVisible(target,rows,state);
                Check(rows.Single(b=>b.Kind==CrownBuffKind.Poisoned).EffectAmount==4 && !rows.Any(b=>b.Kind==CrownBuffKind.Bleeding),
                    "only unexpired effects contribute to the next turn");
                state.Armies[0].Info.OwnTurn++;
                CrownBuffRules.Dispatch(state,CrownCombatEventKind.OwnTurnStarted,player:0);
                Check(target.Hp==hp-13 && Losses().SequenceEqual(new[]{6,3,4}) && !target.Buffs.Exists(b=>b.Kind==CrownBuffKind.Poisoned),
                    "last poison tick expires the status");
            });
            Check(CrownEventKind.IsDamage("攻击") && CrownEventKind.IsCombatDamage("区域伤害") &&
                CrownEventKind.IsDamage("疆域伤害") && !CrownEventKind.IsCombatDamage("疆域伤害") &&
                !CrownEventKind.IsDamage("散射落空") && CrownProjectileSystem.IsAttack(new CrownBattleEvent{Kind="散射落空"}),
                "stored journal values retain distinct projectile and damage semantics");
            Scenario(state=>
            {
                state.Armies[0].Info.Faction=CrownFaction.Werewolf;
                var actor=CrownEconomyRules.AddUnit(state,"Werewolf_Blake",0,new CrownCell(2,2),false);
                var target=CrownEconomyRules.AddUnit(state,"Empire_Morgan",1,new CrownCell(4,2),false);
                var mark=DataApi.GetData<CrownSkillCsvData>("blake-whistle");
                var problem=CrownSkillRules.Execute(state,new CrownAction{Unit=actor.Id,SkillId=mark.Id,Target=target.Id,Destination=target.Cell});
                Check(problem==null && target.Buffs.Exists(b=>b.MarkSkillId==mark.Id && b.SourceActorId==actor.Id && b.EffectAmount==5),
                    "attack applies the configured mark: "+problem);
                actor.Acted=false;
                actor.HeroUpgrades.Add("BLAKE-POUNCE");
                var forecast=CrownCombatRules.Preview(state,actor,actor.Cell,target,new List<CrownCell>());
                Check(forecast.Error==null && forecast.Hits.Exists(e=>e.AttackId=="Blake_Bow" && e.ActorModuleId=="Hunter") &&
                    forecast.Hits.Exists(e=>e.AttackId=="Blake_Hound" && e.ActorModuleId=="Companion") &&
                    target.Buffs.Exists(b=>b.MarkSkillId==mark.Id && b.EffectAmount==5),"follow-up preview leaves live mark intact");
                CrownCombatRules.Resolve(state,actor,target,target.Cell,false,"Blake_Bow");
                Check(state.Events.Exists(e=>e.AttackId=="Blake_Whistle" && e.ActorModuleId=="Hunter") &&
                    state.Events.Exists(e=>e.AttackId=="Blake_Hound" && e.ActorModuleId=="Companion" && (e.HitPresentation&CrownHitPresentationOptions.Pounce)!=0) &&
                    target.Buffs.Exists(b=>b.MarkSkillId==mark.Id && b.EffectAmount==0),"follow-up consumes the matching mark");
            });
            foreach(int shield in new[]{1,99})
            Scenario(state=>
            {
                state.Armies[0].Info.Faction=CrownFaction.Werewolf;
                var owner=CrownEconomyRules.AddUnit(state,"Werewolf_Blake",0,new CrownCell(2,2),false);
                var target=CrownEconomyRules.AddUnit(state,"Empire_Morgan",1,new CrownCell(4,2),false);
                owner.HeroUpgrades.Add("BLAKE-POUNCE");
                target.Shield=shield;
                int hp=target.Hp;
                CrownCombatRules.Resolve(state,owner,target,target.Cell,false,"Blake_Bow");
                var hits=state.Events.Where(e=>e.Actor==owner.Id && e.Kind==CrownEventKind.Attack).ToArray();
                Check(hits.Length==2 && hits[0].ActorModuleId=="Hunter" && hits[1].ActorModuleId=="Companion" &&
                    hits[0].ShieldLoss>0 && hits[1].ShieldAfter==shield-hits[0].ShieldLoss-hits[1].ShieldLoss &&
                    hits[1].HpAfter==hp-hits[0].HpLoss-hits[1].HpLoss &&
                    (shield==1?hits[1].HpLoss>0 && hits[1].ShieldLoss==0:
                        hits[0].HpLoss==0 && hits[1].HpLoss==0 && hits[1].ShieldLoss>0),"module shield "+shield);
                var saved=UnityEngine.JsonUtility.FromJson<CrownBattleEvent>(UnityEngine.JsonUtility.ToJson(hits[1]));
                Check(saved.ActorModuleId=="Companion" && saved.ActorModelId==hits[1].ActorModelId &&
                    saved.HpAfter==hits[1].HpAfter,"module event round trip");
            });
            foreach(bool pounce in new[]{false,true})
            foreach(int distance in new[]{1,2,3})
            Scenario(state=>
            {
                state.Armies[0].Info.Faction=CrownFaction.Werewolf;
                var owner=CrownEconomyRules.AddUnit(state,"Werewolf_Blake",0,new CrownCell(2,2),false);
                var target=CrownEconomyRules.AddUnit(state,"Empire_Morgan",1,new CrownCell(2+distance,2),false);
                if(pounce)owner.HeroUpgrades.Add("BLAKE-POUNCE");
                var forecast=CrownCombatRules.Preview(state,owner,owner.Cell,target,new List<CrownCell>());
                string first=distance==1 && !pounce?"Companion":"Hunter";
                var expected=pounce && distance<=2?new[]{first,"Companion"}:new[]{first};
                Check(forecast.Error==null && !owner.Acted && forecast.Hits.Where(e=>e.Actor==owner.Id)
                    .Select(e=>e.ActorModuleId).SequenceEqual(expected),"module forecast "+distance+"/"+pounce);
                CrownCombatRules.Resolve(state,owner,target,target.Cell,false,distance==1?"Blake_Hound":"Blake_Bow");
                var hits=state.Events.Where(e=>e.Kind==CrownEventKind.Attack && e.Actor==owner.Id).ToArray();
                Check(owner.Acted && hits.Select(e=>e.ActorModuleId).SequenceEqual(expected) &&
                    hits.All(e=>e.ActorModelId=="Werewolf_Blake_Human1" && e.HasDamageRoll) &&
                    state.Events.Count(e=>e.Kind==CrownEventKind.Counter)<=1,"module strikes "+distance+"/"+pounce);
            });
            Scenario(state=>
            {
                var mage=CrownEconomyRules.AddUnit(state,"Empire_Mage",0,new CrownCell(2,2),false);
                var target=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(4,2),false);
                var enemies=new List<CrownAiUnitInfo>();
                CrownAiObservation.ReadEnemies(state,enemies);
                var attacker=CrownBoardRules.UnitData(mage);
                int normal=CrownAiObservation.ExpectedGroupDamage(attacker,enemies.Single(),"Empire_Mage_PrimaryAttack");
                int physical=CrownAiObservation.ExpectedGroupDamage(attacker,enemies.Single(),"Shared_Staff_MeleeAttack");
                Check(normal>0,"observed unprotected target takes magical damage");
                foreach(int percent in new[]{50,100})
                {
                    CrownAttributeRules.SetTemporary(target,new CrownAttributeSource{Id="test:magic",Layer=ECrownAttributeLayer.Growth,
                        Changes={new CrownAttributeChange{Attribute=ECrownAttribute.MagicalDamageReduction,Flat=percent,Multiplier=1}}});
                    CrownAiObservation.ReadEnemies(state,enemies);
                    var info=enemies.Single();
                    Check(info.MagicalReduction==percent && info.MagicalReduction==CrownIncomingDamageListeners.Reduction(ECrownAttackTag.Magical,CrownBoardRules.UnitData(target)),
                        "observed magic reduction agrees with combat");
                    int predicted=CrownAiObservation.ExpectedGroupDamage(attacker,info,"Empire_Mage_PrimaryAttack");
                    Check(physical>0 && CrownAiObservation.ExpectedGroupDamage(attacker,info,"Shared_Staff_MeleeAttack")==physical,
                        "magic resistance leaves the physical staff attack unchanged");
                    Check(percent==100?predicted==0:predicted>0 && predicted<normal,"observed magic damage applies resistance");
                    CrownAttributeRules.RemoveTemporary(target,"test:magic");
                }
            });
            Scenario(state=>
            {
                var skill=DataApi.GetData<CrownSkillCsvData>("werewolf-throw");
                var accepts=typeof(CrownSkillCsvData).GetMethod("AllowsRelocationModel",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                string[] allowed=skill.EffectBlackboard.GetString("RelocationTargetModels").Split('|');
                Check(allowed.Length>1 && allowed.All(id=>(bool)accepts.Invoke(skill,new object[]{id})),"all configured throw models match");
                Check(!(bool)accepts.Invoke(skill,new object[]{allowed[0].Substring(0,allowed[0].Length-1)}),"partial throw model rejected");
                var vendor=CrownEconomyRules.AddUnit(state,"Werewolf_MarketVendor",0,new CrownCell(2,2),false);
                Check(CrownDeliveryEffects.Stock(vendor,1)==CrownPotionStock.All,"potion stock follows delivery inputs");
            });
            Scenario(state=>
            {
                var tech=DataApi.GetData<CrownTechnologyCsvData>("republic-smith-guild");
                state.ActiveMap.Buildings.Add(new CrownBuildingDefinition{Id="home",Headquarters=true,Anchor=new CrownCell(10,10)});
                state.Armies[0].Info.Faction=tech.Factions[0];
                var halberd=CrownEconomyRules.AddUnit(state,"Republic_Halberdier",0,new CrownCell(2,2),false);
                var hero=CrownEconomyRules.AddUnit(state,"Republic_Elliott",0,new CrownCell(3,2),false);
                var enemy=CrownEconomyRules.AddUnit(state,"Republic_Halberdier",1,new CrownCell(4,2),false);
                CrownAttributeRules.SetTemporary(hero,new CrownAttributeSource{Id="verification:armor",
                    Changes={new CrownAttributeChange{Attribute=ECrownAttribute.Armor,Flat=2,Multiplier=1}}});
                Check(CrownBoardRules.UnitData(halberd).Armor==5 && CrownBoardRules.UnitData(hero).Armor==6,"base and temporary armor before research");
                state.Armies[0].Progression.Research.TechnologyId=tech.Id;
                CrownTechnologyRules.Complete(state,new CrownBuildingState{Id="home",Owner=0});
                var hammer=CrownEconomyRules.AddUnit(state,"Republic_WarhammerInfantry",0,new CrownCell(5,2),false);
                Check(CrownBoardRules.UnitData(halberd).Armor==7 && CrownBoardRules.UnitData(hammer).Armor==7,"guild applies to existing and newly recruited troops");
                Check(CrownBoardRules.UnitData(hero).Armor==6 && CrownBoardRules.UnitData(enemy).Armor==5,"temporary armor and opponents do not qualify");
                var source=tech.Source();
                foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())
                    Check(source.Applies(unit)==(unit.Armor>=5),"guild uses base armor for "+unit.Id);
            });
            Scenario(state=>
            {
                var hammer=CrownEconomyRules.AddUnit(state,"Republic_WarhammerInfantry",0,new CrownCell(3,3),false);
                var target=CrownEconomyRules.AddUnit(state,"Empire_Swordsman",1,new CrownCell(4,3),false);
                var profile=new CrownAttackProfile(CrownBoardRules.UnitData(hammer),"Republic_WarhammerInfantry_PrimaryAttack");
                var payload=CrownAttackData.Create(profile,CrownBoardRules.UnitData(target),9);
                try
                {
                    Check(payload.IgnoreArmorPercent==50 && payload.Armor==5 && payload.Bonus==0,"hammer ignores half armor with upward effective-armor rounding and no extra damage bonus");
                    Check(payload.Explanations.Count==1 && payload.Explanations[0].LocKey=="CROWN_ATTACK_IGNORE_HALF_ARMOR","half-armor explanation is separately registered");
                    int damage=payload.DamageMinimum;var roll=payload.RollInfo;
                    payload.Explanations.Add(new CrownAttackExplanation{LocKey="CROWN_ATTACK_IGNORE_ARMOR",Tone=ECrownAttackExplanationTone.Penalty});
                    payload.Explanations.Add(new CrownAttackExplanation{LocKey="CROWN_ATTACK_IGNORE_ARMOR",Tone=ECrownAttackExplanationTone.Neutral});
                    string text=CrownCombatPreviewDisplay.Build(payload,target).Calculation;
                    Check(text.Contains("<color=#567B34>") && text.Contains("<color=#984D35>") && text.Contains("<color=#68563E>"),"registered explanations support bonus penalty and neutral colors");
                    Check(payload.DamageMinimum==damage && payload.RollInfo.Mode==roll.Mode,"explanations do not modify damage or roll mode");
                    CrownSkillRules.Grant(hammer,"technology-republic-armor-shred");
                    profile=new CrownAttackProfile(CrownBoardRules.UnitData(hammer),"Republic_WarhammerInfantry_PrimaryAttack");payload.Build(profile);
                    Check(payload.RollAgainst(ECrownUnitTag.ShieldBearer,targetBaseArmor:4).Advantage==0 &&
                        payload.RollAgainst(ECrownUnitTag.Infantry,targetBaseArmor:5).Advantage==1 &&
                        payload.RollAgainst(ECrownUnitTag.ShieldBearer,targetBaseArmor:6).Advantage==1,
                        "hammer technology checks original armor independently of shield tags");
                    Check(payload.Factors.Any(f=>f.SourceId=="skill:technology-republic-armor-shred"),"hammer passive preserves its explanation source");
                }
                finally{payload.CollectToPool();}
                var catapult=CrownEconomyRules.AddUnit(state,"Empire_Catapult",0,new CrownCell(2,3),false);
                CrownAttributeRules.SetTemporary(target,new CrownAttributeSource{Id="verify:shield",AddedTags=ECrownUnitTag.ShieldBearer});
                payload=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(catapult),"Empire_Catapult_PrimaryAttack"),CrownBoardRules.UnitData(target),9);
                try{Check(payload.Armor==9 && payload.RollInfo.Disadvantage==0,"catapult uses common physical task without shield disadvantage");}
                finally{payload.CollectToPool();}
                var definition=profile.Definition;var tags=definition.Tags;
                try{definition.Tags=ECrownAttackTag.Ranged|ECrownAttackTag.Magical;definition.Validate();
                    payload=CrownAttackData.Create(profile,CrownBoardRules.UnitData(target),9);
                    try{Check(payload.IgnoreArmorPercent==50 && payload.Armor==5 && payload.RollInfo.Disadvantage==0,"changing classification tags does not change the configured settlement policy");}
                    finally{payload.CollectToPool();}
                }finally{definition.Tags=tags;}
                var pooled=ObjectPool<CrownAttackData>.Alloc();
                try{Check(pooled.Explanations.Count==0 && pooled.IgnoreArmorPercent==0,"pooled payload clears explanation references and armor policy");}finally{pooled.CollectToPool();}
            });
            Scenario(state=>
            {
                var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                var target=CrownEconomyRules.AddUnit(state,"Republic_WarhammerInfantry",1,new CrownCell(5,5),false);
                CrownAttributeRules.SetTemporary(target,new CrownAttributeSource{Id="verification:target-tags",AddedTags=ECrownUnitTag.ShieldBearer});
                uint rng=state.RandomState;int hp=target.Hp,shield=target.Shield,events=state.Events.Count,sp=actor.Sp;
                void VerifyPayload(ICrownUnitStats owner,string id,bool skill)
                {
                    var attack=new CrownAttackProfile(owner,id);
                    Check(attack.Definition.SkillOnly==skill,"correct ownership for "+id);
                    var data=CrownAttackData.Create(attack,CrownBoardRules.UnitData(target),40);
                    try{Check(data.Initialized && data.DamageMinimum<=data.DamageMaximum,"attack task builds "+id);}finally{data.CollectToPool();}
                }
                foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())foreach(var id in unit.AttackIds)
                    VerifyPayload(CrownAttributeRules.ForPlayer(state,0,unit.Id),id,false);
                foreach(var skill in DataApi.GetEnumerator<CrownSkillCsvData>())
                {
                    if(string.IsNullOrEmpty(skill.PayloadId))continue;
                    // Project the payload without granting it. Derived attacks require the matching weapon.
                    var basis=DataApi.GetData<CrownAttackCsvData>(skill.PayloadId).DamageSourceAttackId;
                    var owner=string.IsNullOrEmpty(basis) || basis==CrownAttackCsvData.OwnMeleeDamageSource?actor.UnitId:
                        basis==CrownAttackCsvData.OwnRangedDamageSource?
                        DataApi.GetEnumerator<CrownUnitCsvData>().First(u=>Array.IndexOf(u.SkillIds,skill.Id)>=0).Id:
                        DataApi.GetEnumerator<CrownUnitCsvData>().FirstOrDefault(u=>Array.IndexOf(u.AttackIds,basis)>=0)?.Id;
                    if(owner!=null)VerifyPayload(CrownAttributeRules.ForPlayer(state,0,owner),skill.PayloadId,true);
                    else Scenario(formState=>
                    {
                        var model=DataApi.GetEnumerator<CrownUnitModelCsvData>().First(m=>m.AttackIdsOverride!=null && Array.IndexOf(m.AttackIdsOverride,basis)>=0);
                        var form=CrownEconomyRules.AddUnit(formState,model.UnitId,0,new CrownCell(2,2),false);
                        CrownAttributeRules.SetTemporary(form,new CrownAttributeSource{Id="verification:form",AttackIdsOverride=model.AttackIdsOverride});
                        VerifyPayload(CrownBoardRules.UnitData(form),skill.PayloadId,true);
                    });
                }
                CrownSkillRules.Grant(actor,"will-hammer");
                Check(state.RandomState==rng && target.Hp==hp && target.Shield==shield && actor.Sp==sp && state.Events.Count==events,
                    "all attack builders are pure and do not consume combat randomness");
                var profile=new CrownAttackProfile(CrownBoardRules.UnitData(actor),"Republic_Will_Hammer");
                var payload=CrownAttackData.Create(profile,CrownBoardRules.UnitData(target),40);
                try
                {
                    Check(payload.RollInfo.Disadvantage==1 && payload.Factors.Any(f=>f.Kind==ECrownAttackFactorKind.Disadvantage && f.LocKey=="CROWN_COMBAT_RANGED_SHIELD"),
                        "ranged task supplies shield disadvantage and its localization key");
                    var definition=profile.Definition;string original=definition.BuildTask;
                    try
                    {
                        definition.BuildTask="CrownAttackMeleePhysical";payload.Build(profile,CrownBoardRules.UnitData(target),40);
                        Check(payload.RollInfo.Disadvantage==0,"changing configured task removes shield rule without code changes");
                        definition.BuildTask="CrownAttackMagical";payload.Build(profile,CrownBoardRules.UnitData(target),40);
                        Check(payload.IgnoreArmor && payload.Armor==0 && payload.Explanations.Any(f=>f.LocKey=="CROWN_ATTACK_IGNORE_ARMOR" && f.Tone==ECrownAttackExplanationTone.Bonus),
                            "magic task writes ignore-armor policy and explanation into payload");
                        Check(payload.RollInfo.Disadvantage==0,"magic task does not register shield disadvantage");
                        definition.BuildTask="CrownAttackMeleePhysical";payload.Build(profile,CrownBoardRules.UnitData(target),40);
                        Check(payload.IgnoreArmorPercent==50 && payload.Armor==20 && payload.Explanations.Count==1 && payload.Explanations[0].LocKey=="CROWN_ATTACK_IGNORE_ARMOR_PERCENT","physical task restores innate piercing and replaces the magic explanation");
                    }
                    finally{definition.BuildTask=original;}
                }
                finally{payload.CollectToPool();}
                Check(actor.Skills.Count(x=>x.Id=="will-armor-piercing")==1,"Will has one innate piercing passive");
                payload=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(actor),"Republic_Will_PrimaryAttack"),CrownBoardRules.UnitData(target),9);
                try{Check(payload.Armor==5 && payload.RollInfo.Advantage==0,"unupgraded melee ignores half armor without an advantage against heavy armor");}
                finally{payload.CollectToPool();}
                var enemies=new List<CrownAiUnitInfo>();CrownAiObservation.ReadEnemies(state,enemies);
                var observed=enemies.Single(e=>e.Id==target.Id).Attacks;
                Check(observed.Count>0 && observed.Array[observed.Offset].IgnoreArmorPercent==50,"AI observes innate piercing");
                state.Phase=CrownPhase.Ready;actor.HeroUpgradePoints=1;
                var purchase=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.BuyHeroUpgrade,Player=0,Revision=state.Revision,
                    Unit=actor.Id,HeroUpgradeId="WILL-ARMOR_BREAK"});
                Check(purchase==null && actor.Skills.Count(x=>x.Id=="technology-republic-armor-shred")==1,"Will learns the shared armor break passive "+purchase);
                payload=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(actor),"Republic_Will_Hammer"),CrownBoardRules.UnitData(target),40);
                try
                {
                    Check(payload.RollInfo.Advantage==1 && payload.RollInfo.Disadvantage==1 && payload.RollInfo.Mode==CrownAttackRollMode.Normal,
                        "source factors combine with graph factors in a single roll result");
                    Check(payload.Factors.Any(f=>f.Kind==ECrownAttackFactorKind.Advantage && f.LocKey=="CROWN_ATTACK_FACTOR_SOURCE" && f.SourceLocKey=="CROWN_TECH_REPUBLIC_ARMOR_SHRED_NAME"),
                        "upgrade factor keeps node localization key and localized source key");
                }
                finally{payload.CollectToPool();}
                payload=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(actor),"Republic_Will_PrimaryAttack"));
                try{Check(payload.RollAgainst(ECrownUnitTag.ShieldBearer,targetBaseArmor:4).Advantage==0 && payload.RollAgainst(ECrownUnitTag.Infantry,targetBaseArmor:5).Advantage==1,
                    "Will gains exactly one melee advantage from the same base armor condition");}
                finally{payload.CollectToPool();}
                state.AttackPreviewCache=ObjectPool<CrownAttackDataCache>.Alloc();var cache=state.AttackPreviewCache;cache.Select(actor.Id);
                var first=cache.Get(state,actor,target,"Republic_Will_Hammer");
                var other=CrownEconomyRules.AddUnit(state,"Shared_Priest",1,new CrownCell(4,5),false);
                var second=cache.Get(state,actor,other,"Republic_Will_Hammer");
                Check(cache.Count==2 && !ReferenceEquals(first,second) && ReferenceEquals(first,cache.Get(state,actor,target,"Republic_Will_Hammer")),
                    "hover target switching retains and reuses both cached payload identities");
                Check(second.RollInfo.Disadvantage==0 && second.RollInfo.Advantage==0,"new target does not inherit previous shield factors");
                state.Revision++;var refreshed=cache.Get(state,actor,target,"Republic_Will_Hammer");
                Check(ReferenceEquals(first,refreshed) && cache.Count==2,"state revision rebuilds cached contents without recycling objects");
                var context=TaskApi.CreateContext<TaskContextCrownAttackBuild>();context.AttackData=first;
                try{Check(TaskApi.RunImmediate(first.Profile.Definition.BuildTask,context)==ETaskRunState.Succeeded,"attack payload is supplied through registered context field");}
                finally{context.CollectToPool();}
                Check(first.Initialized,"build context recycling does not recycle borrowed attack data");
                // Rebuild before processing; the graph above was deliberately invoked directly for the context contract.
                var attack=first.Profile.Definition;
                var damageBasis=attack.DamageBasis;int basisMin=damageBasis.DamageMin,basisMax=damageBasis.DamageMax;
                try
                {
                    damageBasis.DamageMin=damageBasis.DamageMax=basisMin;first=cache.Get(state,actor,target,attack.Id,true);
                    var preview=CrownCombatPreviewDisplay.Build(first,target);int beforeHp=target.Hp,beforeShield=target.Shield;
                    CrownCombatRules.Resolve(state,actor,target,target.Cell,false,attack.Id,true);
                    var hit=state.Events.Last(e=>e.Actor==actor.Id && e.Target==target.Id && e.Kind=="攻击");
                    Check(beforeHp-target.Hp==preview.HpMinimum && beforeShield-target.Shield==preview.ShieldMinimum && hit.DamageRoll==hit.DamageMinimum,
                        "preview and authoritative Process use identical fixed payload damage and shield accounting");
                    Check(ReferenceEquals(first,cache.Get(state,actor,target,attack.Id)),"actual attack refreshes and processes the cached payload object");
                }
                finally{damageBasis.DamageMin=basisMin;damageBasis.DamageMax=basisMax;}
                cache.Select(other.Id);Check(cache.Count==0 && cache.SelectedUnit==other.Id,"changing selected actor releases the complete cached payload set");
            });
            Scenario(state=>
            {
                var actor=CrownEconomyRules.AddUnit(state,"Republic_Will",0,new CrownCell(3,5),false);
                var target=CrownEconomyRules.AddUnit(state,"Republic_Elliott",1,new CrownCell(4,5),false);
                CrownAttributeRules.SetTemporary(actor,new CrownAttributeSource{Id="verification:cavalry",AddedTags=ECrownUnitTag.Cavalry});
                var upgrade=DataApi.GetData<CrownHeroUpgradeCsvData>("ELLIOTT-UNYIELDING");CrownAttributeRules.SetTemporary(target,upgrade.Source(target.UnitId));
                var payload=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(actor),"Republic_Will_PrimaryAttack"),CrownBoardRules.UnitData(target));
                try{Check(payload.RollInfo.Disadvantage==1 && payload.Factors.Any(f=>f.SourceLocKey==upgrade.NameKey),"incoming defensive rules become localized attack data factors");}
                finally{payload.CollectToPool();}
            });
            return records.Count+" attack data checks passed\n"+string.Join("\n",records);
        }

        internal static CrownBattleState CreateBattle(CrownBattleStageStartupData input)
        {
            var rules=DataApi.GetData<CrownRulesData>();
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            var map=catalog.Find(input.MapId)??throw new ArgumentException("Map could not be loaded: "+input.MapId);
            catalog.ValidateMap(map);
            CrownSetupRules.NormalizeInput(input);
            var state=new CrownBattleState
            {
                MapId=map.Id,CurrentPlayer=input.FirstPlayer,FirstPlayer=input.FirstPlayer,
                HumanPlayer=input.HumanPlayer,LocalMultiplayer=input.LocalMultiplayer,AiEnabled=input.AiEnabled,
                RandomState=input.Seed,InitialSeed=input.Seed,FullTechnology=input.FullTechnology,
                Armies=new CrownArmyState[input.Players.Length]
            };
            try
            {
                for(int player=0;player<state.Armies.Length;player++)
                {
                    var row=input.Players[player];
                    state.Armies[player]=new CrownArmyState
                    {Info={Control=row.Control,RoleId=row.RoleId,AiResourceLevel=row.EffectiveAiResourceLevel,LastLocalFaction=row.LastLocalFaction,HasLocalFaction=row.HasLocalFaction,Team=row.Team,Faction=row.Faction,ColorRgb=row.ColorRgb},Economy={Food=row.Enabled?rules.InitialFood:0,Gold=row.Enabled?rules.InitialGold:0
}};
                }
                state.ActiveMap=CrownSetupRules.ActiveMap(map,state.Armies);
                foreach(var building in state.ActiveMap.Buildings)
                    state.Buildings.Add(new CrownBuildingState{Id=building.Id,Owner=building.Owner,Tier=building.Tier});
                CrownStages.InitializeBattle.InitializeConfiguredPlayers(state,input);
                CrownStages.InitializeBattle.InitializeMapUnits(state,input);
                CrownStages.InitializeBattle.InitializeConfiguredUnits(state,input);
                CrownEconomyRules.BeginTurn(state);
                CrownFrontTopology.Initialize(state);
                return state;
            }
            catch
            {
                CrownBattleLog.Abort(state);
                foreach(var unit in state.Units)unit.CollectToPool();
                throw;
            }
        }

    }
    /// <summary>Edit Mode rule and path benchmarks using the existing isolated configuration scope.</summary>
    public static class CrownNavigationVerification
    {
        private static CrownBattleState State(int width,int height)
        {
            var map=new CrownMapDefinition{Id="navigation-verification",Width=width,Height=height};
            var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,Phase=CrownPhase.Ready};
            state.Armies[0].Info.Team=1;state.Armies[1].Info.Team=2;return state;
        }
        private static void Release(CrownBattleState state)
        {foreach(var unit in state.Units)unit.CollectToPool();state.Units.Clear();}
        private static long Cost(CrownBattleState s,CrownUnitState u,List<CrownCell> path)
        {long total=0;if(path==null)return -1;foreach(var at in path)total+=CrownBoardRules.FootprintCost(s,CrownBoardRules.UnitData(u),at);return total;}
        private static void VerifyOccupancy(Action<bool,string> check)
        {
            var s=State(16,12);
            try
            {
                var mammoth=CrownEconomyRules.AddUnit(s,"Northern_HalfMammoth",0,new CrownCell(6,6),false);
                var origin=new CrownCell(8,6);
                var victim=CrownEconomyRules.AddUnit(s,"Empire_Spearman",1,origin,false);
                victim.Hp=100;
                mammoth.Sp=CrownBoardRules.UnitData(mammoth).SpMax;
                check(CrownBoardRules.UnitAt(s,origin)==victim,"initial occupant");
                string error=CrownSkillRules.Execute(s,new CrownAction{Kind=CrownActionKind.Skill,SkillId="northern-horn-toss",
                    Unit=mammoth.Id,Player=0,Target=victim.Id,Destination=origin,Revision=s.Revision});
                check(error==null && victim.Hp>0 && !victim.Cell.Equals(origin) && CrownBoardRules.UnitAt(s,origin)==null &&
                    CrownBoardRules.UnitAt(s,victim.Cell)==victim,"toss moves occupancy before revision changes: "+error);
                var ally=CrownEconomyRules.AddUnit(s,"Empire_Spearman",0,new CrownCell(4,6),false);
                check(CrownBoardRules.Occupant(s,mammoth,ally.Cell)==victim &&
                    CrownBoardRules.Occupant(s,mammoth,ally.Cell,true)==victim,"multi-cell collision retains unit order and team filter");
                var landing=victim.Cell;
                ally.Cell=landing;CrownUnitChanges.Notify(s,CrownUnitChangeKind.Position,ally);
                check(CrownBoardRules.UnitAt(s,landing)==victim && CrownBoardRules.Occupant(s,victim,landing)==ally &&
                    CrownBoardRules.Occupant(s,ally,landing,true)==victim,"transit overlap respects self exclusion");
                CrownTemporaryShieldRules.Absorb(victim,1000,true);
                check(victim.Hp==0 && CrownBoardRules.UnitAt(s,landing)==ally,"dead unit vacates before removal");
                ally.Cell=origin;CrownUnitChanges.Notify(s,CrownUnitChangeKind.Position,ally);
                check(CrownBoardRules.UnitAt(s,landing)==null && CrownBoardRules.UnitAt(s,origin)==ally &&
                    CrownBoardRules.UnitAt(s,new CrownCell(-1,1))==null,"same-revision movement and out-of-board query");
            }
            finally{Release(s);}
        }
        private static void VerifyFlyingTransit(Action<bool,string> check)
        {
            var goal=new CrownCell(5,0);
            foreach(string id in new[]{"Shared_Falcon","Northern_FrostWyvern","Empire_Spearman"})
            {
                var state=State(8,1);
                try
                {
                    var mover=CrownEconomyRules.AddUnit(state,id,0,new CrownCell(0,0),false);
                    mover.TemporaryMove=8;
                    var ally=CrownEconomyRules.AddUnit(state,"Empire_Spearman",0,new CrownCell(2,0),false);
                    var enemy=CrownEconomyRules.AddUnit(state,"Empire_Spearman",1,new CrownCell(4,0),false);
                    var path=Enumerable.Range(1,5).Select(x=>new CrownCell(x,0)).ToList();
                    bool flying=id!="Empire_Spearman";
                    check(CrownBoardRules.Reachable(state,mover,out _).ContainsKey(goal)==flying,
                        id+" reachability across allies and enemies");
                    check((CrownBoardRules.Path(state,mover,goal)!=null)==flying && (CrownBoardRules.PathAStar(state,mover,goal)!=null)==flying,
                        id+" B* and A* transit");
                    check((CrownBoardRules.ValidatePath(state,mover,path,goal)==null)==flying,id+" authoritative path validation");
                    var landing=CrownBoardRules.Footprint(mover).Width>1?new CrownCell(1,0):ally.Cell;
                    var landingPath=path.GetRange(0,landing.X);
                    check(CrownBoardRules.Path(state,mover,landing)==null && CrownBoardRules.PathAStar(state,mover,landing)==null &&
                        CrownBoardRules.ValidatePath(state,mover,landingPath,landing)!=null,id+" cannot land on an ally");
                    if(flying)
                    {
                        var enemyLanding=new CrownCell(enemy.Cell.X-CrownBoardRules.Footprint(mover).Width+1,0);
                        check(CrownBoardRules.Path(state,mover,enemyLanding)==null && CrownBoardRules.PathAStar(state,mover,enemyLanding)==null &&
                            CrownBoardRules.ValidatePath(state,mover,path.GetRange(0,enemyLanding.X),enemyLanding)!=null,
                            id+" cannot land with any footprint cell overlapping an enemy");
                        var error=CrownActionRules.Execute(state,new CrownAction{Kind=CrownActionKind.Wait,Unit=mover.Id,Player=0,
                            Revision=state.Revision,Path=path,Destination=goal});
                        check(error==null && mover.Cell.Equals(goal) && mover.MovementSpent==path.Count &&
                            !state.Events.Exists(e=>e.Kind=="遭遇阻挡"),id+" committed flight reaches the free landing");
                    }
                    else
                    {
                        var beforeEnemy=new CrownCell(3,0);
                        check(CrownBoardRules.Path(state,mover,beforeEnemy)!=null &&
                            CrownBoardRules.ValidatePath(state,mover,path.GetRange(0,beforeEnemy.X),beforeEnemy)==null,
                            "ground transit can still cross an ally and stop before the enemy");
                    }
                }
                finally{Release(state);}
            }

        }
        public static string Run(string output="AutoDoc/Temp/2026-10-19-BStar-rules.txt")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();var records=new List<string>();int compared=0,moreExpensive=0;double largestCostRatio=1;
            void Check(bool value,string name){if(!value)throw new InvalidOperationException(name);records.Add("PASS "+name);}
            VerifyOccupancy(Check);
            VerifyFlyingTransit(Check);
            var rectangle=new CrownUnitFootprint(new CrownCell(3,4),2,2);
            Check(rectangle.Contains(new CrownCell(4,3)) && !rectangle.Contains(new CrownCell(3,5)) && rectangle.Center==new Vector2(3.5f,3.5f),"lower-left anchor and geometric center for general rectangles");
            Check(rectangle.DistanceTo(new CrownCell(6,4))==2 && rectangle.DistanceTo(new CrownUnitFootprint(new CrownCell(1,3),2,1))==1,"rectangle distances extend from every occupied cell");
            Check(DataApi.GetData<CrownUnitCsvData>("Empire_WyvernKnight").FootprintWidth==2 && DataApi.GetData<CrownUnitCsvData>("Republic_PegasusKnight").FootprintWidth==2,"authored flying cavalry footprints");
            var s=State(12,10);
            try
            {
                var u=CrownEconomyRules.AddUnit(s,"Empire_WyvernKnight",0,new CrownCell(1,4),false);
                var data=CrownBoardRules.UnitData(u);
                Check(CrownBoardRules.UnitAt(s,new CrownCell(2,4))==u,"right occupied cell selects the same unit");
                var target=CrownEconomyRules.AddUnit(s,"Republic_PegasusKnight",1,new CrownCell(5,4),false);
                Check(CrownBoardRules.Distance(u,u.Cell,target)==3,"combat distance between two wide units");
                var grid=new Dictionary<CrownCell,CrownAttackCsvData>();CrownAttackRules.Grid(s,u,new[]{u.Cell},grid);
                Check(grid.ContainsKey(new CrownCell(3,4)),"attack preview extends beyond the right occupied cell");
                Check(CrownBoardRules.Occupant(s,u,new CrownCell(4,4))==target,"collision detects overlap through the non-anchor cell");
                var building=new CrownBuildingDefinition{Id="region-a",Anchor=new CrownCell(2,4),Owner=0};
                var second=new CrownBuildingDefinition{Id="region-b",Anchor=new CrownCell(1,4),Owner=0};
                s.ActiveMap.Buildings.Add(building);s.ActiveMap.Buildings.Add(second);
                s.Buildings.Add(new CrownBuildingState{Id=building.Id,Owner=0});s.Buildings.Add(new CrownBuildingState{Id=second.Id,Owner=0});s.Revision++;
                Check(CrownBoardRules.AreaRegeneration(s,u)==DataApi.GetData<CrownRulesData>().VillageRegeneration,"overlapping regeneration areas grant the benefit once");
                s.Buildings[1].Owner=1;
                Check(CrownBoardRules.AreaRegeneration(s,u)>0,"area benefit reaches the non-anchor occupied cell");
                Check(CrownBoardRules.TerrainArmor(s,u)==0 && CrownBoardRules.BuildingArmor(s,u)==0,"wide units receive no terrain or settlement armor");
                var foot=new CrownUnitCsvData{FootprintWidth=2,FootprintHeight=1,Movement=CrownMovement.Foot};
                s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(4,7),Terrain=CrownTerrain.Forest});s.Revision++;
                Check(CrownBoardRules.FootprintCost(s.ActiveMap,foot,new CrownCell(3,7))==2 && CrownBoardRules.FootprintCost(s,foot,new CrownCell(3,7))==2,"wide ground footprint uses maximum terrain entry cost in both code paths");
                var mounted=new CrownUnitCsvData{FootprintWidth=2,FootprintHeight=2,Movement=CrownMovement.Mounted};
                Check(CrownBoardRules.FootprintCost(s,mounted,new CrownCell(3,7))==3,"wide mounted footprint retains mounted terrain costs");
                Check(CrownBattleSystem.TerrainBonus(foot,7)==0 && CrownBattleSystem.TerrainBonus(mounted,7)==0,"multi-cell ground units receive no terrain bonus");
                Check(CrownBoardRules.FootprintCost(s,foot,new CrownCell(11,7))<0 && CrownBoardRules.FootprintCost(s,mounted,new CrownCell(3,0))<0,"wide footprints reject right and top map edges");
                s.ActiveMap.Terrain[0].Terrain=CrownTerrain.Water;s.Revision++;
                Check(CrownBoardRules.FootprintCost(s,foot,new CrownCell(3,7))<0,"blocked non-anchor terrain blocks an entire ground footprint");
                Check(CrownBoardRules.FootprintCost(s,data,new CrownCell(3,7))==1,"flying footprint crosses water at its normal entry cost");
                var navigation=CrownNavigationCache.For(s);var goals=new List<CrownCell>{new(3,7)};
                var walking=navigation.FootDistances(goals);
                Check(ReferenceEquals(walking,navigation.FootDistances(goals)) && walking[7*12+3]==0,"single walking target reuses its distance field");
                Check(navigation.FootDistances(goals,true,1,2)[7*12+3]!=0,"walking firing range has a separate field");
                var distances=navigation.Distances(data,goals,false);
                Check(distances[7*12+2]==0,"G fields seed intersecting wide anchors");
                Check(navigation.MapInfo.MovementLayers.Count==3,"large-unit queries never allocate footprint layers");
                var cacheA=navigation.BuildingField(0);var cacheB=navigation.BuildingField(0);
                Check(ReferenceEquals(cacheA,cacheB),"single walking building G cache reused");
                int searches=navigation.SearchCount;
                Check(navigation.CachedLowerBounds(data,building.Anchor)==null && CrownBoardRules.Path(s,u,building.Anchor,5)!=null && navigation.SearchCount==searches,"wide flying B* does not borrow an incompatible walking G field or rebuild a field");
                var infantry=CrownEconomyRules.AddUnit(s,"Empire_Spearman",0,new CrownCell(7,7),false);
                s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=infantry.Cell,Terrain=CrownTerrain.Forest});s.Revision++;
                Check(CrownBoardRules.TerrainArmor(s,infantry)>0,"single ground unit keeps terrain armor");
                Check(!ReferenceEquals(walking,CrownNavigationCache.For(s).FootDistances(goals)),"terrain edits invalidate walking target fields");
                s.ActiveMap.Buildings.Clear();s.Buildings.Clear();s.Revision++;
                var tiny=new CrownBuildingDefinition{Id="tiny",Anchor=new CrownCell(11,8),Owner=0};s.ActiveMap.Buildings.Add(tiny);
                var order=new CrownBuildingState{Id=tiny.Id,Owner=0,UnitId="Empire_WyvernKnight",Order=CrownOrderKind.Recruit,Remaining=0,ProductionRemaining=1};s.Buildings.Add(order);s.Revision++;
                Check(CrownEconomyRules.DeploymentCell(s,order,out var spawn) && CrownBoardRules.FootprintCost(s,data,spawn)>=0 && !CrownBoardRules.Footprint(u,spawn).Fits(tiny),"undersized edge settlement extrudes wide production to a legal anchor");
                Check(CrownEconomyRules.Deploy(s,order,default)==null && s.Units.Exists(x=>x!=u && x.UnitId=="Empire_WyvernKnight" && x.Cell.Equals(spawn)),"wide production commits through normal Deploy");
            }
            finally{Release(s);}
            var random=new System.Random(20261019);
            for(int sample=0;sample<100;sample++)
            {
                s=State(18,14);
                try
                {
                    for(int y=0;y<14;y++)for(int x=0;x<18;x++)
                    {
                        int value=random.Next(100);if(value<28)s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=value<17?CrownTerrain.Water:CrownTerrain.Forest});
                    }
                    var u=CrownEconomyRules.AddUnit(s,sample%3==0?"Empire_WyvernKnight":"Empire_Spearman",0,new CrownCell(1,1),false);
                    s.ActiveMap.Terrain.RemoveAll(t=>CrownBoardRules.Footprint(u).Contains(t.Cell));
                    var goal=new CrownCell(random.Next(18),random.Next(14));int budget=sample%2==0?12:60;
                    u.TemporaryMove=budget;
                    var a=CrownBoardRules.PathAStar(s,u,goal,budget);var b=CrownBoardRules.Path(s,u,goal,budget);
                    Check((a==null)==(b==null),"random route reachability "+sample);
                    if(b!=null)
                    {
                        Check(Cost(s,u,b)<=budget && CrownBoardRules.ValidatePath(s,u,b,goal)==null,"random route validity/budget "+sample);
                        long ca=Cost(s,u,a),cb=Cost(s,u,b);if(ca>0){compared++;if(cb>ca)moreExpensive++;largestCostRatio=Math.Max(largestCostRatio,(double)cb/ca);}
                    }
                    a=CrownBoardRules.PathAStar(s,u,goal,budget,nearestReachable:true);b=CrownBoardRules.Path(s,u,goal,budget,nearestReachable:true);
                    var endA=a.Count>0?a[a.Count-1]:u.Cell;var endB=b.Count>0?b[b.Count-1]:u.Cell;
                    // Strategic queries retain exhaustive nearest-endpoint semantics.
                    // Immediate distant orders intentionally stop at the first legal movement frontier.
                    var exhaustive=CrownBoardRules.PathBStarQuery(s,u,u.Cell,goal,budget,nearestReachable:true);
                    var endExact=exhaustive.Count>0?exhaustive[exhaustive.Count-1]:u.Cell;
                    Check(endA.Equals(endExact) && (endExact.Equals(goal) || Cost(s,u,a)==Cost(s,u,exhaustive)),"strategic nearest reachable endpoint "+sample);
                    Check(!endA.Equals(goal) || endB.Equals(goal),"immediate query reaches an affordable exact target "+sample);
                    Check(Cost(s,u,b)<=budget && CrownBoardRules.ValidatePath(s,u,b,endB)==null,"nearest path validity "+sample);
                }
                finally{Release(s);}
            }
            for(int sample=0;sample<40;sample++)
            {
                s=State(20,16);
                try
                {
                    var u=CrownEconomyRules.AddUnit(s,sample%2==0?"Empire_WyvernKnight":"Empire_Spearman",0,new CrownCell(2,2),false);u.TemporaryMove=60;
                    for(int i=0;i<30;i++)
                    {var at=new CrownCell(random.Next(4,19),random.Next(1,15));if(CrownBoardRules.UnitAt(s,at)==null)CrownEconomyRules.AddUnit(s,"Empire_Spearman",i%2,at,false);}
                    var reserved=new HashSet<CrownCell>();for(int i=0;i<6;i++)reserved.Add(new CrownCell(random.Next(4,19),random.Next(1,15)));
                    var goal=new CrownCell(17,12);var a=CrownBoardRules.PathAStar(s,u,goal,40,reserved);var b=CrownBoardRules.Path(s,u,goal,40,reserved);
                    Check((a==null)==(b==null),"dynamic occupancy and reservations reachability "+sample);
                    if(b!=null)Check(CrownBoardRules.ValidatePath(s,u,b,goal)==null && !b.Exists(at=>CrownBoardRules.Footprint(u,at).Intersects(reserved)),"dynamic path validation "+sample);
                }
                finally{Release(s);}
            }
            var catalog=DataApi.GetData<CrownMapCatalogData>();
            foreach(var map in catalog.Maps){catalog.ValidateMap(map);Check(true,"authored map validates with current footprints: "+map.Id);}
            var text=records.Count+" checks passed\n"+string.Join("\n",records)+"\nPATH_QUALITY comparable="+compared+" moreExpensive="+moreExpensive+" maxCostRatio="+largestCostRatio.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);System.IO.File.WriteAllText(output,text);return text;
        }
        public static string Preview(string output="AutoDoc/Temp/2026-10-19-BStar-multicell-preview.png")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            var previous=RenderTexture.active;RenderTexture target=null;Texture2D pixels=null;Camera camera=null;
            var units=new List<CrownUnitState>();var errors=new List<string>();
            Application.LogCallback log=(message,trace,type)=>{if(type is LogType.Error or LogType.Exception or LogType.Assert)errors.Add(message);};
            Application.logMessageReceived+=log;
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                camera=new GameObject("Footprint verification",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=160;
                camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.10f,.14f,.18f);camera.cullingMask=1<<30;
                var canvas=new GameObject("Footprint canvas",typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;canvas.gameObject.layer=30;
                void Rect(string name,Vector2 position,Vector2 size,Color color)
                {
                    var root=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));root.transform.SetParent(canvas.transform,false);root.layer=30;
                    var rect=(RectTransform)root.transform;rect.anchoredPosition=position;rect.sizeDelta=size;root.GetComponent<UnityEngine.UI.Image>().color=color;
                }
                for(int i=0;i<4;i++)
                {
                    string id=i<2?"Empire_WyvernKnight":"Republic_PegasusKnight";bool left=i%2==1;float x=(i-1.5f)*176;
                    var unit=ObjectPool<CrownUnitState>.Alloc();units.Add(unit);unit.Id=100+i;unit.UnitId=id;unit.Owner=-1;unit.Hp=100;
                    var data=CrownBoardRules.UnitData(unit);var footprint=CrownBoardRules.Footprint(unit);var layout=DataApi.GetData<CrownPresentationData>().Find(data.VisualId);
                    foreach(float y in new[]{36f,-88f})
                    {
                        var anchor=new Vector2(x-24,y);var center=anchor+new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24);
                        for(int tile=0;tile<2;tile++)
                        {var at=anchor+new Vector2(tile*48,0);Rect("Cell",at,new Vector2(46,46),new Color(.15f,.30f,.35f,.65f));}
                        Rect("Geometry center",center,new Vector2(2,12),Color.yellow);Rect("Geometry center",center,new Vector2(12,2),Color.yellow);
                        Rect("Lower left anchor",anchor,new Vector2(5,5),Color.red);
                        if(y>0)
                        {
                            var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"));root.transform.SetParent(canvas.transform,false);
                            var view=root.GetComponent<CrownUnitView>();var controller=root.AddComponent<CrownUnitController>();controller.SetView(view);controller.Bind();
                            controller.AttachLayers((RectTransform)canvas.transform,(RectTransform)canvas.transform,center,null);
                            var clip=CrownAnimationRules.Select("Idle",data.VisualId);var sprite=ResourceApi.LoadSprite(clip.Frames[0].SpriteKey);
                            controller.Paint(sprite,0);controller.SetPoseLayout(layout);controller.Pose(sprite,clip.Frames[0],left);
                            foreach(var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))if(graphic!=view.Unit)graphic.enabled=false;
                            if(controller.DrawPosition!=center)throw new InvalidOperationException("Model center drift");
                        }
                        else
                        {
                            var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownCellHint.prefab"));root.transform.SetParent(canvas.transform,false);
                            var view=root.GetComponent<CrownCellHintView>();var controller=root.AddComponent<CrownCellHintController>();controller.SetView(view);controller.Bind(anchor);
                            controller.Preview(ResourceApi.LoadSprite(data.PortraitKey),0,0,id,data.VisualId,ghostLeft:left);
                            var expected=layout.MapOffset;
                            if(layout.PreviewSpriteKey==data.PortraitKey)expected+=layout.PreviewOffset*(layout.MapSize/46);
                            if(layout.MirrorForFacing(left))expected.x=2*layout.FacingCenterX-expected.x;
                            expected+=center-anchor;
                            if(Vector2.Distance(expected,view.Ghost.rectTransform.anchoredPosition)>.001f)throw new InvalidOperationException("Ghost center drift");
                            if(!view.DestinationFrame.enabled || view.DestinationEdgesRoot.gameObject.activeSelf ||
                                Vector2.Distance(view.DestinationFrame.size*view.DestinationFrame.transform.localScale.x,
                                    new Vector2(footprint.Width*48,footprint.Height*48))>.001f)
                                throw new InvalidOperationException("Destination bounds must span the complete footprint from its lower-left anchor");
                        }
                    }
                }
                foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                target=new RenderTexture(1408,640,24);target.Create();camera.targetTexture=target;pixels=new Texture2D(1408,640,TextureFormat.RGB24,false);
                Canvas.ForceUpdateCanvases();UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1408,640),0,0);pixels.Apply();System.IO.File.WriteAllBytes(output,pixels.EncodeToPNG());
                if(errors.Count>0)throw new InvalidOperationException(string.Join("; ",errors));
                System.IO.File.WriteAllText(output+".txt","PASS both unit types and facings; geometric model/ghost centers; destination bounds; new error logs="+errors.Count);
                return "PASS native unit and destination ghost centers; both flying unit types keep fixed artwork orientation; "+output;
            }
            finally
            {
                Application.logMessageReceived-=log;foreach(var unit in units)unit.CollectToPool();if(camera!=null)camera.targetTexture=null;RenderTexture.active=previous;
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }
        [Serializable] public sealed class BenchmarkRow
        {
            public string Scenario,Unit;public bool Nearest;public int Crowd;public int Width,Height,Budget,Repeats,LengthA,LengthB;public long CostA,CostB;
            public double AStarMedianMs,BStarMedianMs,Speedup,ColdAStarMs,ColdBStarMs;
        }
        [Serializable] public sealed class BenchmarkReport
        {public string Cpu,Unity,Runtime;public List<BenchmarkRow> Rows=new();}
        public static string Benchmark(string output="AutoDoc/Temp/2026-10-19-BStar-benchmark.json")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            var report=new BenchmarkReport{Cpu=SystemInfo.processorType,Unity=Application.unityVersion,Runtime="Unity Editor Edit Mode; same current footprint rules; Stopwatch; median of 7 batches"};
            void Case(string name,int width,int height,string id,CrownCell from,CrownCell to,int budget,bool wall=false,int repeat=10,bool nearest=false,CrownMapDefinition authored=null,int crowd=0)
            {
                var s=State(width,height);
                try
                {
                    if(authored!=null){s.ActiveMap=JsonUtility.FromJson<CrownMapDefinition>(JsonUtility.ToJson(authored));s.MapId=s.ActiveMap.Id;}
                    if(wall)for(int y=0;y<height-3;y++)s.ActiveMap.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(width/2,y),Terrain=CrownTerrain.Water});
                    var unit=CrownEconomyRules.AddUnit(s,id,0,from,false);unit.TemporaryMove=budget;
                    for(int y=height-2;y>1 && s.Units.Count<=crowd;y--)for(int x=2;x<width-2 && s.Units.Count<=crowd;x+=2)
                    {var cell=new CrownCell(x,y);if(cell.Distance(from)<3 || cell.Distance(to)<3 || CrownBoardRules.FootprintCost(s,CrownBoardRules.UnitData(unit),cell)<0 || CrownBoardRules.UnitAt(s,cell)!=null)continue;CrownEconomyRules.AddUnit(s,"Empire_Spearman",s.Units.Count%2,cell,false);}
                    var row=new BenchmarkRow{Scenario=name,Unit=id,Width=width,Height=height,Budget=budget,Repeats=repeat,Nearest=nearest,Crowd=s.Units.Count-1};var clock=new System.Diagnostics.Stopwatch();
                    s.Navigation=null;clock.Start();var a=CrownBoardRules.PathAStar(s,unit,to,budget,nearestReachable:nearest);clock.Stop();row.ColdAStarMs=clock.Elapsed.TotalMilliseconds;
                    s.Navigation=null;clock.Restart();var b=CrownBoardRules.Path(s,unit,to,budget,nearestReachable:nearest);clock.Stop();row.ColdBStarMs=clock.Elapsed.TotalMilliseconds;
                    if(a==null || b==null || CrownBoardRules.ValidatePath(s,unit,b,b.Count>0?b[b.Count-1]:unit.Cell)!=null)throw new InvalidOperationException("Invalid benchmark path: "+name);
                    row.LengthA=a.Count;row.LengthB=b.Count;row.CostA=Cost(s,unit,a);row.CostB=Cost(s,unit,b);
                    for(int warm=0;warm<3;warm++){CrownBoardRules.PathAStar(s,unit,to,budget,nearestReachable:nearest);CrownBoardRules.Path(s,unit,to,budget,nearestReachable:nearest);}
                    var timesA=new double[7];var timesB=new double[7];
                    for(int sample=0;sample<7;sample++)
                    {
                        // Alternate ordering to reduce systematic hot-cache / editor scheduling bias.
                        for(int pass=0;pass<2;pass++)
                        {
                            bool useA=(sample+pass)%2==0;clock.Restart();
                            for(int i=0;i<repeat;i++){if(useA)CrownBoardRules.PathAStar(s,unit,to,budget,nearestReachable:nearest);else CrownBoardRules.Path(s,unit,to,budget,nearestReachable:nearest);}
                            clock.Stop();if(useA)timesA[sample]=clock.Elapsed.TotalMilliseconds/repeat;else timesB[sample]=clock.Elapsed.TotalMilliseconds/repeat;
                        }
                    }
                    Array.Sort(timesA);Array.Sort(timesB);row.AStarMedianMs=timesA[3];row.BStarMedianMs=timesB[3];row.Speedup=row.AStarMedianMs/row.BStarMedianMs;report.Rows.Add(row);
                }
                finally{Release(s);}
            }
            Case("short-open",32,32,"Empire_Spearman",new(1,1),new(4,4),6,repeat:100);
            Case("medium-open",64,64,"Empire_Spearman",new(1,1),new(30,30),60,repeat:10);
            Case("long-open",128,128,"Empire_Spearman",new(1,1),new(120,120),250,repeat:3);
            Case("long-wide-flying",128,128,"Empire_WyvernKnight",new(1,1),new(120,120),250,repeat:3);
            Case("long-obstacle-detour",64,64,"Empire_Spearman",new(1,1),new(60,1),200,true,3);
            Case("wide-terrain-flight",64,64,"Republic_PegasusKnight",new(1,1),new(60,1),100,true,10);
            Case("short-nearest-unreachable-this-turn",32,32,"Empire_Spearman",new(1,1),new(26,26),4,repeat:100,nearest:true);
            Case("crowded-nearest-wide",64,64,"Empire_WyvernKnight",new(1,1),new(50,50),8,repeat:30,nearest:true,crowd:60);
            var map=DataApi.GetData<CrownMapCatalogData>().Find("forest-ridges");
            Case("authored-forest-ridges-wide",map.Width,map.Height,"Empire_WyvernKnight",new(10,15),new(18,8),40,repeat:30,authored:map,crowd:30);
            Case("authored-forest-ridges-nearest",map.Width,map.Height,"Empire_WyvernKnight",new(10,15),new(18,8),6,repeat:50,nearest:true,authored:map,crowd:30);
            var json=JsonUtility.ToJson(report,true);System.IO.File.WriteAllText(output,json);return json;
        }
    }

}

