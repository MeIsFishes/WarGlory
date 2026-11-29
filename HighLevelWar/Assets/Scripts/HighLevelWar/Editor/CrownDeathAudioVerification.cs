using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownDeathAudioVerification
    {
        private sealed class Output : IFrameAnimationAudioOptionsOutput
        {
            public readonly List<(string key,AudioPlayOptions options)> Requests=new();
            public void PlayAnimationAudio(string key,float volume)
            {var options=AudioPlayOptions.Default;options.Volume=volume;PlayAnimationAudio(key,options);}
            public AudioHandle PlayAnimationAudio(string key,AudioPlayOptions options)
            {Requests.Add((key,options));return default;}
            public void StopAnimationAudio(AudioHandle handle) { }
        }

        public static async Task<string> Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required");
            ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
            var checks=new List<string>();
            void Check(bool value,string label)
            {if(!value)throw new InvalidOperationException(label);checks.Add("PASS "+label);}
            CrownUnitModelRules.ValidateCatalog();
            var models=DataApi.GetEnumerator<CrownUnitModelCsvData>().ToArray();
            Check(models.Length==151,"all 151 model rows parse and validate with death keys");
            foreach(var pair in new[]{("Empire_Spearman","Crown_Death_Human"),("Empire_Knight","Crown_HorseWhinny"),
                ("Republic_PegasusKnight","Crown_HorseWhinny"),("Empire_WyvernKnight","Crown_Death_Wyvern"),
                ("Northern_FrostWyvern","Crown_Death_Wyvern"),("Northern_FrostDragon","Crown_Death_Dragon"),
                ("Goblin_GoblinBoy","Crown_Death_Goblin"),("Goblin_BoarRider","Crown_Death_Goblin"),
                ("Goblin_Ogre","Crown_Death_Ogre"),("Goblin_GrizzikFusion_BoarKingCavalry","Crown_Death_Ogre"),
                ("Goblin_GrizzikFusion_BlastFist","Crown_Death_Ogre"),("Northern_BearCavalry","Crown_Death_Human")})
                Check(models.Where(m=>m.UnitId==pair.Item1).All(m=>m.DeathSoundKeys.SequenceEqual(new[]{pair.Item2})) &&
                    models.Any(m=>m.UnitId==pair.Item1),pair.Item1+" all model variants map to "+pair.Item2);
            foreach(var pair in new[]{("Empire_Catapult","Crown_Death_WoodMachine"),("Republic_Ballista","Crown_Death_WoodMachine"),
                ("Shared_Falcon","Crown_Death_Falcon"),("Goblin_Bat","Crown_Death_Bat"),("Northern_HalfMammoth","Crown_Death_Mammoth"),
                ("Northern_PolarBear","Crown_Death_Bear"),("Goblin_GoblinMortar","Crown_Death_Mortar"),("Goblin_GrizzikFusion_Boar","Crown_Death_Boar")})
                Check(models.Any(m=>m.UnitId==pair.Item1)&&models.Where(m=>m.UnitId==pair.Item1).All(m=>m.DeathSoundKeys.SequenceEqual(new[]{pair.Item2})),
                    pair.Item1+" selected remaining death sound "+pair.Item2);
            var towerModels=models.Where(m=>m.UnitId=="Republic_Will_Watchtower").ToArray();
            foreach(var model in towerModels)
            {
                string suffix=model.Id.Substring("Republic_Will_Watchtower_".Length);
                bool stone=suffix=="SiteStone" || new[]{"UpgradeCombination04","UpgradeCombination07","UpgradeCombination09","UpgradeCombination12",
                    "Musket04","Musket05","Musket06","Musket07","GreekFire04","GreekFire05","GreekFire06","GreekFire07"}.Contains(suffix);
                string expected=stone?"Crown_Death_StoneBuilding":"Crown_Death_WoodBuilding";
                Check(model.DeathSoundKeys.SequenceEqual(new[]{expected}),model.Id+" correct wood/stone death sound");
            }
            Check(towerModels.Length==26&&towerModels.Count(m=>m.DeathSoundKeys.Contains("Crown_Death_StoneBuilding"))==13,"26 towers split into 13 wood and 13 stone");
            Check(models.All(m=>m.DeathSoundKeys.Length==1),"all 151 models have exactly one configured death cue");
            foreach(string key in models.SelectMany(m=>m.DeathSoundKeys).Distinct())
            {
                Check(ResourceApi.GetAllFile(key)?.Count==1,key+" unique public resource key");
                var clip=await ResourceApi.LoadAudio(key);
                if(clip!=null && clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                for(int frame=0;clip!=null && clip.loadState==AudioDataLoadState.Loading && frame<120;frame++)
                    await Cysharp.Threading.Tasks.UniTask.Yield();
                Check(clip!=null && clip.length>0 && clip.loadState==AudioDataLoadState.Loaded,key+" ready decompressed audio");
            }
            Check(TaskApi.ValidateImmediateDefinition("CrownAnimationSound",typeof(TaskContextCrownAnimationEvent))==null,
                "existing pooled-context sound Task is valid");
            var battle=ObjectPool<CrownBattleComponent>.Alloc();
            var actor=ObjectPool<CrownUnitState>.Alloc();var target=ObjectPool<CrownUnitState>.Alloc();
            actor.Id=1;actor.UnitId="Empire_Knight";actor.Hp=100;actor.Cell=new CrownCell(5,5);
            target.Id=2;target.UnitId="Empire_Archer";target.Hp=1;target.Cell=new CrownCell(6,5);
            battle.State=new CrownBattleState{ActiveMap=new CrownMapDefinition{Width=12,Height=12}};
            battle.VisualUnits.Add(actor);battle.VisualUnits.Add(target);
            try
            {
                foreach(string kind in new[]{"攻击","反击","散射","区域伤害","疆域伤害"})
                foreach(bool suppressed in new[]{false,true})
                {
                    var e=new CrownBattleEvent{Kind=kind,Actor=kind=="疆域伤害"?-1:actor.Id,Target=target.Id,Cell=target.Cell,
                        HpLoss=1,HpAfter=0,AttackId=kind=="疆域伤害"?null:"Empire_Knight_PrimaryAttack",SuppressHitReaction=suppressed};
                    var reaction=CrownPresentation.ResolveHitReaction(battle,e,target,kind=="疆域伤害"?null:actor);
                    var output=new Output();var played=new HashSet<int>();
                    Check(reaction.Enabled && reaction.Fatal && reaction.Duration>=CrownPresentation.DeathSoundDelay,
                        kind+" fatal shared reaction survives suppression="+suppressed);
                    foreach(float t in new[]{-1f,0,.2999f,float.NaN,float.PositiveInfinity})
                        Check(!CrownPresentation.PlayDeathAudio(reaction,target.Id,t,played,output),kind+" no premature cue at "+t);
                    Check(CrownPresentation.PlayDeathAudio(reaction,target.Id,.3f,played,output),kind+" cue exactly at fade plus .3s");
                    for(int i=0;i<30;i++)CrownPresentation.PlayDeathAudio(reaction,target.Id,1,played,output);
                    Check(output.Requests.Count==1 && output.Requests[0].key=="Crown_Death_Human",kind+" repeated redraws emit once");
                    var options=output.Requests[0].options;
                    Check(options.GroupKey=="CrownEffects" && !options.Loop && options.Pitch==1 && options.MaxConcurrent==0 && options.ConcurrencyVolumeFalloff==0,
                        kind+" retains framework audio policy without loop or pitch changes");
                    played.Clear();output.Requests.Clear();
                    Check(CrownPresentation.PlayDeathAudio(reaction,target.Id,reaction.Duration,played,output),kind+" long-frame final sample catches cue");
                    Check(CrownPresentation.PlayDeathAudio(reaction,target.Id+1,reaction.Duration,played,output) && output.Requests.Count==2,
                        kind+" independent victims each emit once");
                    e.HpAfter=10;var living=CrownPresentation.ResolveHitReaction(battle,e,target,kind=="疆域伤害"?null:actor);
                    Check(!CrownPresentation.PlayDeathAudio(living,9,2,played,output),kind+" surviving hit never emits death cue");
                }
                var marker=new CrownBattleEvent{Kind="死亡",Actor=actor.Id,Target=target.Id};
                Check(!CrownPresentation.PlayDeathAudio(CrownPresentation.ResolveHitReaction(battle,marker,target,actor),2,5,new HashSet<int>(),new Output()),
                    "death journal marker cannot emit another cry");
                var cursor=new CrownCombatEffectsController.Cursor();cursor.DeathSoundUnits.Add(42);cursor.Clear();
                Check(cursor.DeathSoundUnits.Count==0,"reused combat cursor clears death deduplication state");
                var silent=new CrownPresentation.HitReaction(DataApi.GetEnumerator<CrownAnimationData>().First(),default,1,true,
                    new CrownUnitModelCsvData{Id="verification-blank"});
                Check(!CrownPresentation.PlayDeathAudio(silent,10,1,new HashSet<int>(),new Output()),"blank model key remains silent");
                foreach(var model in models.Where(m=>m.DeathSoundKeys.Any(k=>k is "Crown_Death_WoodBuilding" or "Crown_Death_StoneBuilding" or
                    "Crown_Death_WoodMachine" or "Crown_Death_Mortar" or "Crown_Death_Falcon" or "Crown_Death_Bat" or
                    "Crown_Death_Mammoth" or "Crown_Death_Bear" or "Crown_Death_Boar")))
                {
                    var selected=new CrownPresentation.HitReaction(DataApi.GetEnumerator<CrownAnimationData>().First(),default,1.2f,true,model);
                    var selectedOutput=new Output();var selectedCursor=new HashSet<int>();
                    Check(!CrownPresentation.PlayDeathAudio(selected,20,.299f,selectedCursor,selectedOutput)&&
                        CrownPresentation.PlayDeathAudio(selected,20,.3f,selectedCursor,selectedOutput),model.Id+" new cue starts at 0.3 seconds");
                    for(int n=0;n<8;n++)CrownPresentation.PlayDeathAudio(selected,20,.8f,selectedCursor,selectedOutput);
                    Check(selectedOutput.Requests.Count==1&&selectedOutput.Requests[0].key==model.DeathSoundKeys[0],model.Id+" redraws never repeat its single selected cue");
                }
                var multi=new CrownUnitModelCsvData{Id="verification-multi",DeathSoundKeys=new[]{"Crown_Death_Human","Crown_HorseWhinny"}};
                var multiple=new Output();CrownAudio.PlayModelDeath(multi,multiple);
                Check(multiple.Requests.Select(x=>x.key).SequenceEqual(multi.DeathSoundKeys),"semicolon model keys support ordered simultaneous cues");
            }
            finally{battle.VisualUnits.Clear();battle.Animations.Clear();battle.State=null;battle.CollectToPool();actor.CollectToPool();target.CollectToPool();}
            File.WriteAllLines("AutoDoc/Temp/UnitDeathAudio-20261116/verification.txt",checks);
            return checks.Count+" death audio checks passed";
        }
    }
}
