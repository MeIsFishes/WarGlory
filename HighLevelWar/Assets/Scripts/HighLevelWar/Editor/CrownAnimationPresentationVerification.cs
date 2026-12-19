using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownAnimationPresentationVerification
    {
        public static string RunHealthTrail()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                var view=root.GetComponent<CrownUnitView>();var controller=root.AddComponent<CrownUnitController>();
                controller.SetView(view);controller.Bind();
                var unit=new CrownUnitState{Id=1,UnitId="Empire_Spearman",Hp=100};
                int maximum=CrownBoardRules.UnitData(unit).Hp;unit.Hp=maximum;
                float Width()=>view.HealthTrail.rectTransform.rect.width;
                float Fill()=>view.HealthFill.rectTransform.rect.width;
                var green=view.HealthFill.color;
                Check(green.g>green.r && green.a==1 && view.HealthTrail.color.a>0 && view.HealthTrail.color.a<1,"opaque green fill and translucent green trail");
                Check(view.HealthTrail.Renderer.sortingOrder<view.HealthFill.Renderer.sortingOrder && view.HealthTrail.GetComponentInChildren<UnityEngine.UI.Graphic>(true)==null && view.HealthTrail.GetComponentInChildren<Collider2D>(true)==null,"trail behind fill without input interception");
                controller.UnitStatus(unit,false);float full=Fill();
                Check(!view.HealthTrail.enabled,"initial display has no damage trail");
                unit.Hp=maximum/2;controller.UnitStatus(unit,false);
                Check(view.HealthTrail.enabled && Mathf.Approximately(Width(),full) && Fill()<full,"HP drops immediately and old health remains in trail");
                controller.UpdateStatusBars(.2f);float first=Width();
                Check(first<full && first>Fill(),"trail shrinks at intermediate time");
                controller.UnitStatus(unit,false);controller.UpdateStatusBars(0);
                Check(Mathf.Approximately(Width(),first),"unchanged status and zero time preserve animation progress");
                unit.Hp=maximum/4;controller.UnitStatus(unit,false);
                Check(Mathf.Approximately(Width(),first),"consecutive hit starts at current displayed trail");
                controller.UpdateStatusBars(.3f);
                Check(Width()<first && Width()>Fill() && view.HealthFill.color==green,"low HP stays green during gradual loss");
                controller.UpdateStatusBars(.3f);
                Check(!view.HealthTrail.enabled && Mathf.Approximately(Width(),Fill()),"trail reaches current HP and finishes");
                unit.Hp=maximum;controller.UnitStatus(unit,false);
                Check(!view.HealthTrail.enabled && Fill()<full,"healing starts growth without damage residue");
                controller.UpdateStatusBars(.6f);
                Check(Mathf.Approximately(Fill(),full),"healing finishes at current HP");
                unit.Shield=3;controller.UnitStatus(unit,false);unit.Shield=0;controller.UnitStatus(unit,false);
                Check(!view.HealthTrail.enabled,"shield-only changes create no health trail");
                unit.Hp=0;controller.UnitStatus(unit,false);controller.UpdateStatusBars(.2f);
                Check(view.HealthTrail.enabled && Width()>0 && Fill()==0,"fatal damage has one trail toward zero");
                controller.UpdateStatusBars(0,true);
                Check(!view.HealthTrail.enabled && Width()==0,"skip snaps to committed HP");
                unit.Hp=maximum;controller.UnitStatus(unit,false);unit.Hp=0;controller.UnitStatus(unit,false);
                unit.Id=2;unit.Hp=maximum/2;controller.UnitStatus(unit,false);
                Check(!view.HealthTrail.enabled && Mathf.Approximately(Width(),Fill()),"rebinding another unit discards previous damage");
                unit.Hp=0;controller.UnitStatus(unit,false);controller.Bind();controller.UnitStatus(unit,false);
                Check(!view.HealthTrail.enabled,"pooled rebind clears trail");
                controller.UnitStatus(null,false);controller.UpdateStatusBars(1);
                Check(!view.HealthTrail.enabled && !view.HealthTrack.gameObject.activeSelf,"empty status clears and hides trail");
                File.WriteAllLines("AutoDoc/Temp/2026-11-15-HealthTrail-Verification.txt",checks);
                return string.Join("\n",checks);
            }
            finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
        }
        public static string RunStatusBars()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var initialMode=CrownPreferences.Current.BattleDisplayMode;
            try
            {
                CrownPreferences.Current.BattleDisplayMode=CrownBattleDisplayMode.Standard;
                var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                var view=root.GetComponent<CrownUnitView>();var ui=root.AddComponent<CrownUnitController>();ui.SetView(view);
                var unit=new CrownUnitState{Id=7,UnitId="Empire_Karl",GrantedShieldCapacity=40};
                var stats=CrownBoardRules.UnitData(unit);
                var maxima=new[]{stats.Hp,stats.Shield+unit.GrantedShieldCapacity,stats.SpMax};
                var fills=new[]{view.HealthFill,view.ShieldFill,view.SpFill};var trails=new[]{view.HealthTrail,view.ShieldTrail,view.SpTrail};
                var tracks=new[]{view.HealthTrack,view.ShieldTrack,view.SpTrack};
                void Set(int row,int amount){if(row==0)unit.Hp=amount;else if(row==1)unit.Shield=amount;else unit.Sp=amount;}
                void Refresh()=>ui.UnitStatus(unit,false);
                float Fill(int row)=>fills[row].rectTransform.rect.width;
                float Trail(int row)=>trails[row].rectTransform.rect.width;
                for(int row=0;row<3;row++)
                {
                    string name=new[]{"health","shield","SP"}[row];
                    Check(maxima[row]>=4,name+" test has valid capacity");
                    for(int i=0;i<3;i++)Set(i,maxima[i]);ui.Bind();Refresh();
                    float full=Fill(row);var color=fills[row].color;var translucent=trails[row].color;
                    var trailColor=row==1?CrownShieldBar.Universal:color;
                    Check(Mathf.Approximately(trailColor.r,translucent.r) && Mathf.Approximately(trailColor.g,translucent.g) && Mathf.Approximately(trailColor.b,translucent.b) && translucent.a>0 && translucent.a<1,name+" trail uses its configured color with lower alpha");
                    Check(trails[row].Renderer.sortingOrder<fills[row].Renderer.sortingOrder && trails[row].GetComponentInChildren<UnityEngine.UI.Graphic>(true)==null && trails[row].GetComponentInChildren<Collider2D>(true)==null && trails[row].Renderer.sharedMaterial==fills[row].Renderer.sharedMaterial,name+" serialized trail order material and input");
                    Check(!trails[row].enabled && tracks[row].gameObject.activeSelf,name+" initial display is settled");
                    Set(row,maxima[row]/2);Refresh();float half=Fill(row);
                    Check(half<full && Mathf.Approximately(Trail(row),full) && trails[row].enabled,name+" loss immediate with retained trail");
                    ui.UpdateStatusBars(.2f);float first=Trail(row);
                    Check(first<full && first>half,name+" loss intermediate sample");
                    Refresh();ui.UpdateStatusBars(0);
                    Check(Mathf.Approximately(Trail(row),first),name+" unchanged refresh and pause preserve progress");
                    Set(row,maxima[row]/4);Refresh();
                    Check(Mathf.Approximately(Trail(row),first),name+" repeated loss continues current trail");
                    ui.UpdateStatusBars(.6f);float quarter=Fill(row);
                    Check(!trails[row].enabled && Mathf.Approximately(Trail(row),quarter),name+" loss completes");
                    Set(row,maxima[row]/2);Refresh();
                    Check(Mathf.Approximately(Fill(row),quarter) && !trails[row].enabled,name+" gain starts at visible fill");
                    ui.UpdateStatusBars(.3f);float growing=Fill(row);
                    Check(growing>quarter && growing<half && !trails[row].enabled,name+" gain intermediate sample without loss trail");
                    Set(row,0);Refresh();
                    Check(Fill(row)==0 && trails[row].enabled && tracks[row].gameObject.activeSelf,name+" gain reversed to zero retains visible loss until finished");
                    ui.UpdateStatusBars(.6f);
                    Check(!trails[row].enabled && Fill(row)==0 && tracks[row].gameObject.activeSelf==(row!=1),name+" zero completion and shield row collapse");
                    Set(row,maxima[row]);Refresh();ui.UpdateStatusBars(.15f);float increase=Fill(row);
                    Set(row,maxima[row]*3/4);Refresh();
                    Check(Mathf.Approximately(Fill(row),increase),name+" changed gain target continues from visible width");
                    ui.UpdateStatusBars(.6f);
                    Check(Mathf.Abs(Fill(row)-full*(maxima[row]*3/4)/maxima[row])<.001f && fills[row].color==color,name+" gain completes with fixed original color");
                    Set(row,0);Refresh();ui.UpdateStatusBars(0,true);
                    Check(Fill(row)==0 && !trails[row].enabled,name+" skip settles pending loss");
                    Set(row,maxima[row]);Refresh();ui.UpdateStatusBars(0,true);
                    Check(Mathf.Approximately(Fill(row),full) && !trails[row].enabled,name+" skip settles pending gain");
                }
                unit.GrantedShieldCapacity=0;unit.Shield=0;Refresh();
                unit.GrantedShieldCapacity=40;unit.Shield=40;Refresh();
                Check(Fill(1)==0 && tracks[1].gameObject.activeSelf,"new shield capacity grows from zero");
                ui.UpdateStatusBars(.3f);float grant=Fill(1);
                Check(grant>0 && grant<30,"granted shield intermediate sample");
                ui.UpdateStatusBars(.3f);unit.GrantedShieldCapacity=80;Refresh();
                Check(Mathf.Abs(Fill(1)-15)<.001f,"capacity change preserves displayed amount");
                unit.Shield=0;Refresh();unit.Id=8;unit.Shield=20;Refresh();
                Check(!trails[1].enabled && Mathf.Abs(Fill(1)-7.5f)<.001f,"unit change discards all old transitions");
                unit.Shield=0;Refresh();ui.Bind();Refresh();
                Check(!trails[1].enabled && !tracks[1].gameObject.activeSelf,"pooled bind settles current snapshot");
                ui.UnitStatus(null,false);ui.UpdateStatusBars(1);
                Check(trails.All(t=>!t.enabled) && tracks.All(t=>!t.gameObject.activeSelf),"empty status clears all three bars");
                var preferences=CrownPreferences.Current;
                var previousMode=preferences.BattleDisplayMode;
                try
                {
                    foreach(var mode in new[]{CrownBattleDisplayMode.HideUnitUi,CrownBattleDisplayMode.HideUnitUiAndGrid})
                    {
                        preferences.BattleDisplayMode=mode;
                        ui.Bind();unit.Hp=maxima[0]/2;Refresh();
                        Check(!tracks[0].gameObject.activeInHierarchy,"hidden mode starts with health concealed");
                        unit.Hp--;Refresh();ui.Animate(Vector2.zero,1,"-1",.2f);
                        Check(tracks[0].gameObject.activeInHierarchy && trails[0].enabled && view.Feedback.isActiveAndEnabled,"hidden mode reveals damage bar and caption");
                        ui.UpdateStatusBars(1);float before=Fill(0);
                        unit.Hp++;Refresh();ui.ShowImmediateHealth(unit);ui.Animate(Vector2.zero,1,"+1",.2f);
                        Check(tracks[0].gameObject.activeInHierarchy && Mathf.Approximately(before,Fill(0)) && view.Feedback.isActiveAndEnabled,"hidden mode starts healing animation and caption");
                        ui.UpdateStatusBars(.3f);
                        Check(Fill(0)>before,"healing fill grows while temporarily visible");
                        ui.UpdateStatusBars(.71f);
                        Check(!tracks[0].gameObject.activeInHierarchy,"health hides after the last change");
                    }
                }
                finally{preferences.BattleDisplayMode=previousMode;}
                File.WriteAllLines("AutoDoc/Temp/2026-11-15-StatusBarTransitions-Verification.txt",checks);
                return checks.Count+" status bar checks passed";
            }
            finally{CrownPreferences.Current.BattleDisplayMode=initialMode;UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
        }
        public static string RunNormalPlayback()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            Check(typeof(CrownPreferenceData).GetField("AnimationMode")==null,"no animation mode in persisted preferences");
            foreach(int legacy in new[]{0,1,2,99})
            {
                var preferences=JsonUtility.FromJson<CrownPreferenceData>("{\"AnimationMode\":"+legacy+",\"Master\":0.42,\"Resolution\":2}");
                CrownPreferences.Normalize(preferences);
                Check(Mathf.Abs(preferences.Master-.42f)<.0001f && preferences.Resolution==2 && !JsonUtility.ToJson(preferences).Contains("AnimationMode"),"legacy mode ignored without changing other preferences: "+legacy);
            }
            var settings=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownSettings.prefab").GetComponent<CrownSettingsView>();
            Check(settings.Options[3]==null && settings.transform.Find("Option3")==null,"settings has no animation mode control");
            Check(settings.Options[8]!=null && settings.Values[9]!=null,"shake and flash settings remain bound");
            Check(typeof(CrownPresentation).GetMethod(nameof(CrownPresentation.Tick)).GetParameters().Length==3,"presentation tick exposes no speed or detail argument");
            var state=new CrownBattleState{Phase=CrownPhase.Presenting,CurrentPlayer=0,RandomState=1234,
                ActiveMap=new CrownMapDefinition{Width=4,Height=4},Armies=new[]{new CrownArmyState()}};
            var battle=new CrownBattleComponent{State=state};
            var unit=ObjectPool<CrownUnitState>.Alloc();var move=ObjectPool<CrownMoveFlight>.Alloc();
            try
            {
                battle.PresentationEvents.Add(new CrownBattleEvent{Kind="播放时钟验证",Actor=-1,Target=-1});
                CrownProjectileSystem.TickPresentation(battle,.05f);
                Check(Mathf.Abs(battle.PresentationTime-.05f)<.0001f,"projectile system uses elapsed time without acceleration");
                CrownPresentation.Tick(battle,.05f,false);
                Check(Mathf.Abs(battle.PresentationTime-.1f)<.0001f,"direct presentation uses the same normal clock");
                CrownPresentation.Tick(battle,-1,false);
                Check(Mathf.Abs(battle.PresentationTime-.1f)<.0001f,"negative elapsed time does not advance playback");
                battle.UiBlockers=1;CrownProjectileSystem.TickPresentation(battle,.1f);CrownPresentation.Tick(battle,.1f,false);
                Check(Mathf.Abs(battle.PresentationTime-.1f)<.0001f,"modal blocking still freezes playback");
                battle.UiBlockers=0;Check(CrownPresentation.Skip(battle) && state.Phase==CrownPhase.Ready,"skip still consumes the committed presentation");
                Check(state.RandomState==1234,"playback and skip preserve battle RNG");
                unit.Id=1;unit.UnitId="Empire_Spearman";unit.Owner=0;unit.Hp=10;state.Units.Add(unit);
                move.Action=new CrownAction{Kind=CrownActionKind.Wait,Unit=1};move.Speed=1;move.Path.Add(new CrownCell(1,0));battle.Movements.Add(move);
                CrownBattleSystem.TickCommands(battle,.1f);
                Check(Mathf.Abs(move.Time-.1f)<.0001f,"movement clock uses elapsed time without a preference multiplier");
                battle.UiBlockers=1;CrownBattleSystem.TickCommands(battle,.1f);
                Check(Mathf.Abs(move.Time-.1f)<.0001f,"modal blocking still freezes movement");
                File.WriteAllLines("AutoDoc/Temp/2026-11-09-NormalPlayback-Verification.txt",checks);
                return string.Join("\n",checks);
            }
            finally
            {
                battle.Movements.Clear();move.CollectToPool();state.Units.Clear();unit.CollectToPool();CrownPresentation.ClearAllSnapshots(battle);
            }
        }
        public static string RunTowerTemplates()=>CrownProjectileTaskAssets.VerifyAll();
        public static string RunConcurrentCast()
        {
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            for(int level=1;level<=5;level++)
            {
                var battle=new CrownBattleComponent{State=new CrownBattleState{Phase=CrownPhase.Presenting,
                    ActiveMap=new CrownMapDefinition{Width=12,Height=12}}};
                battle.AnnouncedTurnPlayer=battle.State.CurrentPlayer;
                battle.AnnouncedOwnTurn=battle.State.Armies[battle.State.CurrentPlayer].Info.OwnTurn;
                var actor=new CrownUnitState{Id=1,UnitId="Empire_Morgan",HeroLevel=level,Hp=50,Cell=new CrownCell(3,4)};
                var target=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=50,Cell=new CrownCell(5,4)};
                battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
                try
                {
                    foreach(string attack in new[]{"Fireball","Lightning","Thunder"})
                    {
                        var strike=new CrownBattleEvent{Kind="散射",Actor=1,Target=2,Cell=target.Cell,
                            AttackId="Empire_Morgan_"+attack,StrikeCount=1,StrikeIndex=1};
                        var before=CrownPresentation.SampleActionPose(battle,strike,actor,1.199f);
                        var after=CrownPresentation.SampleActionPose(battle,strike,actor,1.201f);
                        if(before.Clip!=CrownAnimationRules.Action(battle,strike,actor) || ReferenceEquals(before.Clip,after.Clip) ||
                            !before.Style.Overlay.Sample(1.199f,out _) || before.Style.Overlay.Sample(1.201f,out _))
                            throw new InvalidOperationException("Incorrect pose or staff lifetime: "+attack+", level "+level);
                    }
                    var cast=new CrownBattleEvent{Kind="技能动画",SubjectId="MorganCast",Actor=1,Target=1,Cell=target.Cell};
                    battle.PresentationEvents.Add(cast);
                    battle.PresentationEvents.Add(new CrownBattleEvent{Kind="区域伤害",Actor=1,Target=2,Cell=target.Cell,
                        HitType=CrownHitType.FireHeavy,HpAfter=45,HpLoss=5,AttackId="Empire_Morgan_Burn"});
                    if(Mathf.Abs(CrownPresentation.Duration(battle,cast)-.6f)>.0001f)
                        throw new InvalidOperationException("Burn propagation moved from original cast time");
                    CrownPresentation.Tick(battle,.599f,false);
                    if(target.Hp!=50 || battle.PresentationIndex!=0)throw new InvalidOperationException("Early burn");
                    CrownPresentation.Tick(battle,.002f,false);
                    if(target.Hp!=45 || battle.PresentationIndex!=1 || battle.ContinuingPose.Clip==null ||
                        Mathf.Abs(battle.ContinuingPose.Seconds-.601f)>.0001f)
                        throw new InvalidOperationException("Burn impact and casting tail did not overlap");
                    CrownPresentation.Tick(battle,.598f,false);
                    if(!battle.ContinuingPose.Style.Overlay.Sample(battle.ContinuingPose.Seconds,out _))
                        throw new InvalidOperationException("Burn lost its staff overlay before 1.2 s");
                    CrownPresentation.Tick(battle,.002f,false);
                    if(battle.ContinuingPose.Clip!=null)throw new InvalidOperationException("Burn pose outlived 1.2 s");
                }
                finally{battle.Animations.Clear();battle.VisualUnits.Clear();}
            }
            return "20 cast poses and staff overlays: 1.2 s. Burn impact: 0.6 s at levels 1–5.";
        }
        public static string RunMultiStrikeEcho()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            int checks=0,strikes=0,activeSamples=0,disabledSamples=0;
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks++;}
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                new GameObject("Strike echo verification camera",typeof(Camera));
                new GameObject("Strike echo verification light",typeof(Light));
                var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                var view=root.GetComponent<CrownUnitView>();var controller=root.AddComponent<CrownUnitController>();
                controller.SetView(view);controller.Bind();controller.UnitStatus(null,false);
                foreach(int level in Enumerable.Range(1,5))foreach(int count in new[]{1,2,3})
                foreach(float interval in new[]{.2f,.6f,1f})foreach(bool counter in new[]{false,true})
                    Verify("Empire_Karl","Empire_Karl_PrimaryAttack",level,count,interval,counter,null);
                foreach(string weapon in new[]{"Arrow","Musket","GreekFire"})
                    Verify("Republic_Will_Watchtower","Republic_Will_Watchtower_"+weapon+"Shot",1,3,.2f,false,weapon);

                void Verify(string unitId,string attackId,int level,int count,float interval,bool counter,string weapon)
                {
                    var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1,RandomState=12345,ActiveMap=new CrownMapDefinition{Width=12,Height=12}}};
                    var actor=new CrownUnitState{Id=1,UnitId=unitId,HeroLevel=level,Hp=100,Cell=new CrownCell(4,5)};
                    var target=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=100,Cell=new CrownCell(5,5)};
                    if(weapon!=null)
                    {
                        actor.Summon=new CrownSummonState{DefinitionId="WillWatchtower",Completed=true,AttackId=attackId};
                        actor.Summon.InheritedUpgrades.Add("WILL-PORTS");
                        if(weapon!="Arrow")actor.Summon.InheritedUpgrades.Add(weapon=="Musket"?"WILL-MUSKET":"WILL-GREEK-FIRE");
                    }
                    battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
                    try
                    {
                        for(int i=1;i<=count;i++)battle.PresentationEvents.Add(new CrownBattleEvent{Kind=counter?"反击":"攻击",Actor=1,Target=2,Cell=target.Cell,HpLoss=1,HpAfter=100-i,AttackId=attackId,StrikeIndex=i,StrikeCount=count,VolleyInterval=interval});
                        var first=battle.PresentationEvents[0];CrownProjectileSystem.Prepare(battle,first,CrownProjectileSystem.Animation(battle,first));
                        float groupEnd=0;
                        CrownActionPoseSample last=default;
                        for(int i=0;i<count;i++)
                        {
                            var action=CrownAnimationRules.Action(battle,battle.PresentationEvents[i],actor);
                            bool configured=action.PresentationInjection.Entries.Any(x=>x.Key=="Echo.Enabled" && x.LongValue!=0);
                            foreach(float local in new[]{.001f,.1f})
                            {
                                var sample=CrownPresentation.SampleActionPose(battle,first,actor,i*interval+local);
                                string at=$"{action.Id} strike {i+1} at {local}s";
                                Check(sample.Event.StrikeIndex==i+1 && Mathf.Abs(sample.Seconds-local)<.0001f,at+" local clock");
                                var echo=sample.Style.Echo;
                                Check(echo.Enabled==configured,at+" echo switch differs from action configuration");
                                last=sample;
                                groupEnd=Mathf.Max(groupEnd,i*interval+(configured?Mathf.Max(local,echo.Delay+echo.Duration):local));
                                var frame=sample.Clip.Frames[sample.Frame];
                                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey));
                                Check(sprite!=null,at+" missing sprite "+frame.SpriteKey);
                                controller.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find(sample.Clip.VisualId));
                                controller.Paint(sprite,0);controller.Animate(Vector2.zero,1,"",0);controller.Pose(sprite,frame,false);
                                controller.Present(sample.Style,sample.Seconds,actor,target);
                                bool active=configured && sample.Seconds>=echo.Delay && sample.Seconds<echo.Delay+echo.Duration;
                                Check(echo.Sample(sample.Seconds,out float scale,out float alpha)==active,at+" echo timing");
                                if(!active)
                                {
                                    if(!configured)disabledSamples++;
                                    Check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null && view.PoseEcho.material==null,at+" inactive echo retained a visual");
                                    continue;
                                }
                                activeSamples++;
                                Check(view.PoseEcho.enabled && view.PoseEcho.sprite==sprite,at+" echo sprite");
                                Check(Mathf.Abs(view.PoseEcho.color.a-view.Unit.color.a*alpha)<.0001f,at+" echo opacity");
                                Check(Mathf.Abs(view.PoseEcho.rectTransform.localScale.x-view.Unit.rectTransform.localScale.x*scale)<.0001f,at+" echo scale");
                            }
                            strikes++;
                        }
                        // Advance past all strike windows only after sampling the whole volley in order.
                        controller.Present(last.Style,groupEnd-(count-1)*interval+.001f,actor,target);
                        Check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null && view.PoseEcho.material==null,attackId+" echo not released after volley");
                        Check(battle.State.RandomState==12345,"echo sampling preserves battle RNG");
                    }
                    finally
                    {
                        controller.ClearPoseEcho();battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;
                        actor.CollectToPool();target.CollectToPool();
                    }
                }
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
            string result=$"PASS {checks} checks, {strikes} strikes, {activeSamples} active and {disabledSamples} disabled echo samples. Karl levels 1-5 normal/counter and all tower weapons.";
            File.WriteAllText("AutoDoc/Temp/2026-11-07-multi-strike-echo-Verification.txt",result);
            return result;
        }
        public static string RunMultiStrike()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();var checks=new List<string>();
            void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);}
            var karl=DataApi.GetData<CrownAttackCsvData>("Empire_Karl_PrimaryAttack");
            Check(karl.DamageMin==8 && karl.DamageMax==15 && karl.Strikes==2 && Mathf.Abs(karl.StrikeInterval-.6f)<.0001f,"Karl configured 8-15x2 and default interval");
            var saved=UnityEngine.Random.state;
            try
            {
                foreach(int count in new[]{1,2,3,64})foreach(float interval in new[]{.6f,.35f})foreach(bool counter in new[]{false,true})
                {
                    var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1,RandomState=12345,ActiveMap=new CrownMapDefinition{Width=12,Height=12}}};
                    var actor=new CrownUnitState{Id=1,UnitId="Empire_Karl",HeroLevel=1,Hp=100,Cell=new CrownCell(4,5)};
                    var target=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=100,Cell=new CrownCell(5,5)};
                    battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
                    try
                    {
                        for(int i=1;i<=count;i++)battle.PresentationEvents.Add(new CrownBattleEvent{Kind=counter?"反击":"攻击",Actor=1,Target=2,Cell=target.Cell,HpLoss=1,HpAfter=100-i,AttackId=karl.Id,StrikeIndex=i,StrikeCount=count,VolleyInterval=interval});
                        var first=battle.PresentationEvents[0];CrownProjectileSystem.Prepare(battle,first,CrownProjectileSystem.Animation(battle,first));
                        Check(count==1 || battle.ScatterEventIndices.Count==count,"group count "+count+" interval "+interval+" counter "+counter);
                        int prior=-1;
                        for(int i=0;i<count;i++)
                        {
                            var e=battle.PresentationEvents[i];float start=i*interval;
                            var sample=CrownPresentation.SampleActionPose(battle,first,actor,start+.001f);
                            Check(sample.Event.StrikeIndex==i+1 && sample.Frame>=0 && sample.Frame<4,"sample actual strike "+i);
                            Check(i==0 || sample.Frame!=prior,"adjacent attacks do not repeat "+i);prior=sample.Frame;
                            var again=CrownPresentation.SampleActionPose(battle,first,actor,start+.01f);
                            Check(again.Frame==prior,"redraw retains frame "+i);
                            Check(Mathf.Abs(sample.Style.HoldSeconds-(i==count-1?1.2f:interval))<.0001f,"per-strike hold "+i);
                            if(count>1)
                            {
                                Check(Mathf.Abs(CrownPresentation.ScatterImpactAt(battle,i)-start)<.0001f,"melee strike contact timing "+i);
                                var clip=battle.Animations.Event(battle,"Hit",CrownBoardRules.UnitData(target).VisualId,e,100);
                                Check(clip.Id.EndsWith(i==count-1?"Heavy":"Light"),"nonfinal light and final heavy "+i);
                                var style=CrownPresentation.Style(battle,clip,e,target,actor);
                                Check(Mathf.Abs(style.Motion.Duration-((count-1)*interval+1.2f))<.0001f,"reaction curve covers full combo "+i);
                                Check(style.Motion.ToDistance<=1,"reaction distance is not multiplied "+i);
                            }
                        }
                        var last=CrownPresentation.SampleActionPose(battle,first,actor,(count-1)*interval+1.199f);
                        Check(last.Clip.Kind==CrownAnimationKind.Action,"final pose retained until1.2");
                        var idle=CrownPresentation.SampleActionPose(battle,first,actor,(count-1)*interval+1.201f);
                        Check(idle.Clip.Kind==CrownAnimationKind.Idle,"idle after final hold");
                        if(count>1)Check(Mathf.Abs(CrownPresentation.ScatterDuration(battle,count-1)-((count-1)*interval+1.2f))<.0001f,"no duplicate whole reaction duration");
                        Check(battle.State.RandomState==12345,"visual selection leaves combat RNG unchanged");
                    }
                    finally{battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;actor.CollectToPool();target.CollectToPool();}
                }
                foreach(string weapon in new[]{"Arrow","Musket","GreekFire"})
                {
                    var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1,ActiveMap=new CrownMapDefinition{Width=12,Height=12}}};
                    string model=weapon=="Arrow"?"Republic_Will_Watchtower_UpgradeCombination02":"Republic_Will_Watchtower_"+weapon+"02";
                    string attackId="Republic_Will_Watchtower_"+weapon+"Shot";
                    var actor=new CrownUnitState{Id=1,UnitId="Republic_Will_Watchtower",Hp=15,Cell=new CrownCell(4,5),Summon=new CrownSummonState{DefinitionId="WillWatchtower",Completed=true,AttackId=attackId}};
                    actor.Summon.InheritedUpgrades.Add("WILL-PORTS");if(weapon!="Arrow")actor.Summon.InheritedUpgrades.Add(weapon=="Musket"?"WILL-MUSKET":"WILL-GREEK-FIRE");
                    var target=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=100,Cell=new CrownCell(7,5)};
                    battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
                    try
                    {
                        for(int i=1;i<=3;i++)battle.PresentationEvents.Add(new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,Cell=target.Cell,HpLoss=1,HpAfter=100-i,AttackId=attackId,StrikeIndex=i,StrikeCount=3,VolleyInterval=.2f});
                        var first=battle.PresentationEvents[0];CrownProjectileSystem.Prepare(battle,first,CrownProjectileSystem.Animation(battle,first));
                        Check(battle.ScatterEventIndices.Count==3,"tower uses same three-strike group "+weapon);
                        float firstRelease=battle.ScatterProjectiles[0].ReleaseTime;
                        for(int i=0;i<3;i++)
                        {
                            Check(battle.ScatterProjectiles[i].HasProjectile,"tower projectile prepared "+weapon+i);
                            var flight=battle.ScatterProjectiles[i];
                            // A moving contact point can change the path length between shots.
                            float release=firstRelease+i*first.VolleyInterval;
                            Check(Mathf.Abs(flight.ReleaseTime-release)<.0001f,"tower release interval "+weapon+i);
                            Check(flight.FlightSeconds>0 && Mathf.Abs(CrownPresentation.ScatterImpactAt(battle,i)-release-flight.FlightSeconds)<.0001f,
                                "tower impact follows the actual flight "+weapon+i);
                            var sample=CrownPresentation.SampleActionPose(battle,first,actor,i*.2f+.001f);
                            Check(sample.Event.StrikeIndex==i+1 && sample.Frame==0,"single tower frame repeats per shot "+weapon+i);
                        }
                    }
                    finally{battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;actor.CollectToPool();target.CollectToPool();}
                }
                foreach(int hp in new[]{110,1})
                {
                    var map=new CrownMapDefinition{Id="multi-strike-rules",Width=12,Height=12};
                    var state=new CrownBattleState{MapId=map.Id,ActiveMap=map,CurrentPlayer=0,RandomState=12345,
                        Armies=new[]{new CrownArmyState{Info={Team=0,OwnTurn=1}},new CrownArmyState{Info={Team=1,OwnTurn=1}}}};
                    var battle=new CrownBattleComponent{State=state};
                    try
                    {
                        var actor=CrownEconomyRules.AddUnit(state,"Empire_Karl",0,new CrownCell(4,5),false);
                        var target=CrownEconomyRules.AddUnit(state,"Goblin_OgreWarrior",1,new CrownCell(5,5),false);target.Hp=hp;
                        Check(CrownCombatRules.Resolve(state,actor,target,target.Cell,false,karl.Id,true),"authoritative Karl attack executes");
                        var hits=state.Events.Where(e=>e.Kind=="攻击" && e.Actor==actor.Id).ToArray();
                        Check(hits.Length==(hp==1?1:2),"authoritative two strikes or lethal early exit");
                        Check(hits.All(e=>Mathf.Abs(e.VolleyInterval-.6f)<.0001f),"CSV interval reaches committed journal");
                        var hit=hits[hits.Length-1];Check(hit.HpAfter>0 || CrownPresentation.IsFatalImpact(hit),"lethal strike retains fatal reaction");
                    }
                    finally{foreach(var u in state.Units)u.CollectToPool();state.Units.Clear();battle.State=null;}
                }
                var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                try
                {
                    var clip=DataApi.GetData<CrownAnimationData>("Empire_Karl_Level1_PrimaryAttack_Light");
                    var probe=UnityEngine.Object.Instantiate(clip);
                    try
                    {
                        probe.Sequence.Frames=new[]{probe.Sequence.Frames[0]};
                        var a=CrownAnimationPresentationStyles.Resolve(probe,default,null,null,false,false,clip.PresentationTaskKey,clip.PresentationInjection,0,0);
                        Check(a.Frame==0,"single candidate permits repetition");
                    }
                    finally{UnityEngine.Object.DestroyImmediate(probe);}
                    context.PreviousCandidateFrame=2;context.ReactionDuration=3;context.AttackHoldSeconds=1;
                }
                finally{context.CollectToPool();}
                context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();Check(context.PreviousCandidateFrame==-1 && context.AttackHoldSeconds==0 && context.ReactionDuration==0,"pooled timing and exclusion reset");context.CollectToPool();
            }
            finally{UnityEngine.Random.state=saved;}
            File.WriteAllText("AutoDoc/Temp/GenericMultiStrike20261107/multi-strike-verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
            return "PASS "+checks.Count+" multi-strike checks";
        }
        public static string RunAttackFrameLists()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool passed,string label){if(!passed)throw new InvalidOperationException(label);checks.Add(label);}
            var clips=AssetDatabase.FindAssets("t:CrownAnimationData",new[]{"Assets/Resources/Crown/Data/Animations"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a=>a.Kind==CrownAnimationKind.Action).ToArray();
            foreach(var group in clips.GroupBy(a=>(a.GroupId,a.VisualId)))
                Check(group.Count()==1,"one authoritative candidate list: "+group.Key);
            foreach(var clip in clips)
            {
                clip.Validate();
                for(int i=0;i<clip.Frames.Length;i++)
                    Check(clip.Frames[i].SpriteKey.EndsWith("_"+(i+1).ToString("D2"),StringComparison.Ordinal),
                        "numbered attack frame follows candidate order: "+clip.Id+" frame "+i);
            }
            var randomState=UnityEngine.Random.state;var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1,RandomState=12345}};
            var actor=new CrownUnitState{Id=1,UnitId="Empire_Karl",HeroLevel=1,Hp=100,Cell=new CrownCell(0,0)};
            var target=new CrownUnitState{Id=2,UnitId="Empire_Spearman",Hp=100,Cell=new CrownCell(1,0)};
            battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
            var entry=new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,HpLoss=1,HpAfter=99,AttackId="Empire_Karl_PrimaryAttack"};
            try
            {
                UnityEngine.Random.InitState(20261107);
                foreach(var clip in clips)
                {
                    var selected=CrownAnimationPresentationStyles.Resolve(clip,entry,actor,target,true,true);
                    Check(clip.Frames.Length==1?(!selected.HasFrame || selected.Frame==0):
                        selected.HasFrame && selected.Frame>=0 && selected.Frame<clip.Frames.Length,
                        "default Task supports configured candidate count: "+clip.Id);
                }
                foreach(int level in Enumerable.Range(1,5))
                {
                    actor.HeroLevel=level;actor.AttributesReady=false;battle.Animations.Clear();
                    var clip=clips.Single(a=>a.VisualId=="Empire_Karl_Level"+level && a.GroupId.EndsWith("_PrimaryAttack"));
                    Check(clip.Frames.Length>=4,"Karl level "+level+" includes the expanded attack candidate list");
                    Check(clip.Frames[2].SpriteKey.EndsWith("_03"),"Karl level "+level+" retains downward thrust as candidate 03");
                    Check(clip.Frames[3].SpriteKey.EndsWith("_04"),"Karl level "+level+" retains horizontal slash as candidate 04");
                    var seen=new HashSet<int>();
                    for(int n=0;n<64;n++)
                    {
                        battle.PresentationIndex++;var style=CrownPresentation.Style(battle,clip,entry,actor,target);seen.Add(style.Frame);
                        Check(style.HasFrame && style.Frame>=0 && style.Frame<clip.Frames.Length,"Task chooses a valid frame at level "+level+" event "+n);
                        var again=CrownPresentation.Style(battle,clip,entry,actor,target);
                        Check(again.Frame==style.Frame,"same attack keeps its frame at level "+level+" event "+n);
                        var sample=CrownPresentation.SampleActionPose(battle,entry,actor,.1f);
                        Check(sample.Clip==clip && sample.Frame==style.Frame,"playback uses cached choice at level "+level+" event "+n);
                    }
                    Check(seen.Count==clip.Frames.Length,"every candidate is reachable at level "+level);
                    var skill=DataApi.GetEnumerator<CrownAnimationData>().Single(a=>a.VisualId==clip.VisualId && a.Kind==CrownAnimationKind.SkillAction && a.Frames.Length==16);
                    var explicitEntry=entry;explicitEntry.Pose=new CrownActionPose{AnimationGroup=skill.GroupId,Frame=15,Seconds=.5f};
                    var fixedStyle=CrownAnimationPresentationStyles.Resolve(skill,explicitEntry,actor,target,true,true,clip.PresentationTaskKey,clip.PresentationInjection);
                    Check(fixedStyle.HasFrame && fixedStyle.Frame==15,"explicit skill pose remains fixed at level "+level);
                }
                Check(battle.State.RandomState==12345,"frame choice does not advance battle RNG");
                var probe=UnityEngine.Object.Instantiate(clips.First(c=>c.Frames.Length>1));
                try
                {
                    for(int i=0;i<probe.Sequence.Frames.Length;i++)probe.Sequence.Frames[i].Seconds=2+i;
                    battle.Animations.Clear();var style=CrownPresentation.Style(battle,probe,entry,actor,target);
                    Check(Mathf.Abs(CrownPresentation.PoseDuration(battle,probe,entry,actor,target)-Mathf.Max(1.2f,style.Duration))<.0001f,"ordinary attack hold comes from presentation Task rather than summed candidate list");
                }
                finally{UnityEngine.Object.DestroyImmediate(probe);}
                var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();context.FirstCandidateFrame=2;context.LastCandidateFrame=3;context.PresentationStyle=new CrownAnimationPresentationStyle{HasFrame=true,Frame=2};context.CollectToPool();
                context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                Check(context.FirstCandidateFrame==0 && context.LastCandidateFrame==0 && !context.PresentationStyle.HasFrame,"pooled context clears candidate range and output");context.CollectToPool();
            }
            finally{UnityEngine.Random.state=randomState;battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;actor.CollectToPool();target.CollectToPool();}
            string path="AutoDoc/Temp/2026-11-07-AttackFrameLists-Verification.json";
            File.WriteAllText(path,Newtonsoft.Json.JsonConvert.SerializeObject(new{status="passed",actions=clips.Length,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented));
            return "PASS "+checks.Count+" checks across "+clips.Length+" attack lists; "+path;
        }

        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool passed,string label)
            {
                if(!passed)throw new InvalidOperationException(label);
                checks.Add(label);
            }
            bool Near(float a,float b)=>Mathf.Abs(a-b)<.0001f;
            var e=new CrownBattleEvent{Kind="攻击",Actor=1,Target=2,HpLoss=2,HpAfter=8,AttackId="Shared_Dagger_MeleeAttack"};
            var actor=new CrownUnitState{Id=1,UnitId="Empire_Archer",Hp=10,Cell=new CrownCell(0,0)};
            var target=new CrownUnitState{Id=2,UnitId="Empire_LongbowGuard",Hp=10,Cell=new CrownCell(2,0)};
            var clips=AssetDatabase.FindAssets("t:CrownAnimationData",new[]{"Assets/Resources/Crown/Data/Animations"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            int actionCount=0,hitCount=0,skillCount=0;
            foreach(var clip in clips)
            {
                clip.Validate();
                if(clip.Kind!=CrownAnimationKind.Action && clip.Kind!=CrownAnimationKind.Hit && string.IsNullOrEmpty(clip.PresentationTaskKey))continue;
                var style=CrownAnimationPresentationStyles.Resolve(clip,e,actor,target,true,true);
                if(string.IsNullOrEmpty(clip.PresentationTaskKey))
                {Check(!style.Motion.Enabled && !style.Echo.Enabled,clip.Id+" has no configured presentation effects");continue;}
                if(clip.Kind==CrownAnimationKind.SkillAction)skillCount++;
                if(style.Overlay.Animation!=null)
                {
                    Check(clip.Frames.Length==1 && style.Duration>=style.Overlay.Duration,clip.Id+" independent effect preserves a single actor pose and full effect duration");
                    continue;
                }
                bool echoConfigured=clip.PresentationInjection.Entries.Any(x=>x.Key=="Echo.Enabled" && x.LongValue!=0);
                bool motionConfigured=clip.PresentationInjection.Entries.Any(x=>x.Key=="Motion.Enabled" && x.LongValue!=0);
                Check(style.Echo.Enabled==echoConfigured && style.Motion.Enabled==motionConfigured,clip.Id+" configured effects");
                if(clip.Kind==CrownAnimationKind.Action)
                {
                    actionCount++;
                    style=CrownAnimationPresentationStyles.Resolve(clip,e,actor,target,true,false);
                    Check(!style.Motion.Enabled && style.Echo.Enabled==echoConfigured,clip.Id+" ranged stays in place");
                }
                if(clip.Kind==CrownAnimationKind.Hit)
                {
                    hitCount++;
                    var fatal=e;fatal.HpAfter=0;
                    style=CrownAnimationPresentationStyles.Resolve(clip,fatal,target,actor,true,false);
                    Check(style.Motion.Enabled==motionConfigured && !style.Echo.Enabled,clip.Id+" fatal echo controlled by Task condition");
                    style=CrownAnimationPresentationStyles.Resolve(clip,e,target,actor,false,false);
                    Check(!style.Motion.Enabled && style.Echo.Enabled==echoConfigured,clip.Id+" noncontact hit follows its configured push gate");
                }
            }
            Check(actionCount>0 && hitCount>0 && skillCount==clips.Count(c=>c.Kind==CrownAnimationKind.SkillAction && !string.IsNullOrEmpty(c.PresentationTaskKey)),"all configured action/hit/skill pose styles covered");
            var source=clips.First(c=>c.Id=="Empire_Archer_MeleeAttack_Light");
            var sample=UnityEngine.Object.Instantiate(source);
            var battle=new CrownBattleComponent{State=new CrownBattleState{Revision=1}};
            battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
            battle.State.Events.Add(e);
            try
            {
                sample.PresentationTaskParameters=source.PresentationTaskParameters
                    .Replace("Motion.ToDistance,float,0.4","Motion.ToDistance,float,0.9")
                    .Replace("Motion.Delay,float,0","Motion.Delay,float,0.25")
                    .Replace("Motion.Duration,float,1.2","Motion.Duration,float,2")
                    .Replace("Echo.FromScale,float,1;","Echo.FromScale,float,1.8;")
                    .Replace("Echo.ToScale,float,1.2;","Echo.ToScale,float,0.7;")
                    .Replace("Echo.Delay,float,0","Echo.Delay,float,0.5")
                    .Replace("Echo.Duration,float,0.6","Echo.Duration,float,3");
                var custom=CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true);
                Check(Near(custom.Duration,3.5f),"configured delay and duration form full presentation tail");
                Check(custom.Motion.At(.1f,false,actor,target)==Vector2.zero,"motion respects delay");
                Check(Near(custom.Motion.At(2.25f,false,actor,target).x,.9f),"configured motion distance applied");
                Check(custom.Motion.Direction==ECrownAnimationDirection.TowardInteraction,"melee motion uses interaction direction");
                Check(Near(custom.Motion.At(2.25f,true,actor,target).x,.9f),"facing does not override target direction");
                var targetCell=target.Cell;
                foreach(var cell in new[]{new CrownCell(0,-2),new CrownCell(0,2),new CrownCell(-2,0),new CrownCell(2,0),
                    new CrownCell(-2,-2),new CrownCell(2,-2),new CrownCell(-2,2),new CrownCell(2,2)})
                {
                    target.Cell=cell;
                    var expected=new Vector2(cell.X,-cell.Y).normalized*.9f;
                    Check(Vector2.Distance(custom.Motion.At(2.25f,false,actor,target),expected)<.0001f &&
                        Vector2.Distance(custom.Motion.At(2.25f,true,actor,target),expected)<.0001f,
                        "melee motion follows target at "+cell.X+","+cell.Y+" for either facing");
                }
                target.Cell=targetCell;
                var motion=custom.Motion;motion.HoldEnd=false;
                Check(motion.At(2.26f,false,actor,target)==Vector2.zero,"HoldEnd false restores base position");
                motion.Direction=ECrownAnimationDirection.AwayFromInteraction;motion.HoldEnd=true;
                Check(motion.At(2.25f,false,actor,target).x<0,"push points away from interaction");
                motion.Direction=ECrownAnimationDirection.TowardInteraction;
                Check(motion.At(2.25f,false,actor,target).x>0,"forward can point toward interaction");
                Check(motion.At(2.25f,false,actor,actor)==Vector2.zero,"self interaction has defined zero displacement");
                Check(!custom.Echo.Sample(.49f,out _,out _),"echo respects delay");
                Check(custom.Echo.Sample(.5f,out float scale,out float alpha) && Near(scale,1.8f) && Near(alpha,1),"inward echo starts at authored scale and opacity");
                Check(custom.Echo.Sample(2,out scale,out alpha) && scale<1.8f && scale>.7f && Near(alpha,.5f),"inward echo samples configured interval");
                Check(!custom.Echo.Sample(3.5f,out _,out _),"expired echo releases its visual");
                Check(Near(CrownPresentation.PoseDuration(battle,sample,e,actor,target),3.5f),"business duration includes configured effect tail");
                battle.Animations.Clear();
                var selected=CrownAnimationRules.Action(battle,e,actor);
                string originalParameters=selected.PresentationTaskParameters;
                try
                {
                    selected.PresentationTaskParameters=sample.PresentationTaskParameters;
                    Check(CrownPresentation.Duration(battle,e)>=3.5f,"ordinary attack business clock includes configured tail");
                }
                finally{selected.PresentationTaskParameters=originalParameters;battle.Animations.Clear();}
                VerifyController(custom,source,actor,target,Check);
                var outward=custom.Echo;outward.FromScale=.5f;outward.ToScale=2;outward.FromAlpha=.2f;outward.ToAlpha=.9f;
                Check(outward.Sample(2,out scale,out alpha) && scale>.5f && scale<2 && alpha>.2f && alpha<.9f,"outward and fade-in are independently configurable");
                outward.Ease=ECrownAnimationEase.Linear;outward.AlphaEase=ECrownAnimationEase.InCubic;
                Check(outward.Sample(2,out scale,out alpha) && Near(scale,1.25f) && alpha<.3f,"scale and opacity easing are independent");
                sample.PresentationTaskParameters=sample.PresentationTaskParameters
                    .Replace("Motion.Enabled,bool,true","Motion.Enabled,bool,false")
                    .Replace("Echo.Enabled,bool,true","Echo.Enabled,bool,false");
                var disabled=CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true);
                Check(!disabled.Motion.Enabled && !disabled.Echo.Enabled && disabled.Duration==0,"disabled nodes do not gain fallback effects");
                sample.PresentationTaskKey=null;sample.PresentationTaskParameters=null;
                Check(CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true).Duration==0,"missing presentation graph means no effects");
                sample.PresentationTaskKey=source.PresentationTaskKey;
                sample.PresentationTaskParameters=source.PresentationTaskParameters.Replace("Echo.Duration,float,0.6","Echo.Duration,float,-1");
                bool rejected=false;
                try{CrownAnimationPresentationStyles.Resolve(sample,e,actor,target,true,true);}catch(Exception){rejected=true;}
                Check(rejected,"invalid configured duration rejected");
                var hit=clips.First(c=>c.Id=="Empire_LongbowGuard_HitReaction_Heavy");
                var light=battle.Animations.Style(battle,hit,e,target,actor,true,false);
                var fatal=e;fatal.HpAfter=0;
                var lethal=battle.Animations.Style(battle,hit,fatal,target,actor,true,false);
                Check(light.Echo.Enabled && !lethal.Echo.Enabled,"same-event fatal cache does not reuse living echo");
                battle.PresentationIndex++;
                Check(!battle.Animations.Style(battle,hit,e,target,actor,false,false).Motion.Enabled,"next event does not retain prior motion");
                var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                context.PresentationStyle=custom;context.HasMotion=context.HasEcho=true;context.CollectToPool();
                context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
                Check(!context.HasMotion && !context.HasEcho && context.PresentationStyle.Duration==0,"pooled context clears all submitted effects");
                context.CollectToPool();
                var motionBefore=actor.Cell;
                _=custom.Motion.At(1,false,actor,target);
                Check(actor.Cell.Equals(motionBefore),"presentation never mutates board cells");
            }
            finally
            {
                battle.Animations.Clear();battle.VisualUnits.Clear();battle.State=null;
                actor.CollectToPool();target.CollectToPool();UnityEngine.Object.DestroyImmediate(sample);
            }
            string path="AutoDoc/Temp/2026-10-29-CrownAttackPresentationTasks-Verification.json";
            File.WriteAllText(path,Newtonsoft.Json.JsonConvert.SerializeObject(new {status="passed",count=checks.Count,actions=actionCount,hits=hitCount,skills=skillCount,checks},Newtonsoft.Json.Formatting.Indented));
            return "PASS "+checks.Count+" checks; "+actionCount+" actions, "+hitCount+" hits, "+skillCount+" skills; "+path;
        }
        private static void VerifyController(CrownAnimationPresentationStyle style,CrownAnimationData clip,
            CrownUnitState actor,CrownUnitState target,Action<bool,string> check)
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                new GameObject("Presentation verification camera",typeof(Camera));
                new GameObject("Presentation verification light",typeof(Light));
                var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Crown/UI/CrownUnit.prefab"),scene);
                var view=root.GetComponent<CrownUnitView>();var controller=root.AddComponent<CrownUnitController>();
                controller.SetView(view);controller.Bind();controller.UnitStatus(null,false);
                var frame=clip.Frames[0];var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey));
                controller.SetPoseLayout(DataApi.GetData<CrownPresentationData>().Find(clip.VisualId));
                controller.Paint(sprite,0);controller.Animate(Vector2.zero,1,"",0);controller.Pose(sprite,frame,false);
                var basePosition=view.Unit.rectTransform.anchoredPosition;
                controller.Present(style,2,actor,target);
                style.Echo.Sample(2,out float scale,out float alpha);
                check(view.PoseEcho.enabled && Mathf.Abs(view.PoseEcho.rectTransform.localScale.x-view.Unit.rectTransform.localScale.x*scale)<.0001f,"production controller applies configured echo scale");
                check(Mathf.Abs(view.PoseEcho.color.a-view.Unit.color.a*alpha)<.0001f,"production controller applies configured echo opacity");
                check(Vector2.Distance(view.Unit.rectTransform.anchoredPosition-basePosition,style.Motion.At(2,false,actor,target)*48)<.0001f,"production controller applies configured displacement");
                check(view.HitFlash.rectTransform.anchoredPosition==view.Unit.rectTransform.anchoredPosition,"hit flash follows configured displacement");
                controller.Present(style,.6f,actor,target,2);
                style.Echo.Sample(.6f,out scale,out alpha);
                check(Vector2.Distance(view.Unit.rectTransform.anchoredPosition-basePosition,style.Motion.At(2,false,actor,target)*48)<.0001f,"production motion uses whole-combo clock");
                check(view.PoseEcho.enabled && Mathf.Abs(view.PoseEcho.color.a-view.Unit.color.a*alpha)<.0001f,"production echo retains per-hit clock");
                controller.Present(default,2,actor,target);
                check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null && view.Unit.rectTransform.anchoredPosition==basePosition,"disabled style clears production visual and motion");
                controller.Present(style,2,actor,target);controller.Animate(Vector2.zero,1,"",0);controller.ClearPoseEcho();
                check(!view.PoseEcho.enabled && view.PoseEcho.sprite==null,"event reset clears production echo reference");
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
