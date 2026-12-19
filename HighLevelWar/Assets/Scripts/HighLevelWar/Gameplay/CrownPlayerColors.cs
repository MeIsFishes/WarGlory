using BbxCommon;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public enum CrownDyePass { Default, WorldUnit, OccludedUnit }
    // Zero means the faction default.
    public static class CrownPlayerColors
    {
        public static readonly int[] Presets={0xA83248,0x299E91,0x497DCD,0xA567CC,0xD5AD43,0xDB7842,0xC7CED7,0x526070};
        public const int Neutral=0x9A917C;
        private const int QuiltedCoat=9,NorthernCloth=10;
        // Keep profiles below 16. DyeMaterial packs them between the RGB and acted bits.
        private const int BrownMarkings=6,MutedBlue=7,DarkCloth=11,Ochre=12,Leaves=13,Slate=14,FlagTeal=15;
        private static readonly string[] DyeRegionProperties={"_DyeProtectRect0","_DyeProtectRect1","_DyeProtectRect2","_DyeProtectRect3"};
        public static CrownDyeExclusion DyeExclusion(string spriteName)=>DataApi.GetData<CrownPresentationData>()?.DyeExclusion(spriteName);
        public static void ConfigureSource(Material material,string spriteName,CrownDyeExclusion exclusion=null)
        {
            exclusion??=DyeExclusion(spriteName);
            material.SetFloat("_SourceProfile",SourceProfile(spriteName));
            material.SetVector("_UnitFinish",UnitFinish(spriteName));
            int count=exclusion?.Regions?.Length??0;
            material.SetInt("_DyeProtectCount",count);
            for(int i=0;i<DyeRegionProperties.Length;i++)
            {
                var region=i<count?exclusion.Regions[i]:Rect.zero;
                material.SetVector(DyeRegionProperties[i],new Vector4(region.x,region.y,region.width,region.height));
            }
        }
        // First matching row wins. Alternatives within one column share the same treatment.
        private readonly struct SpriteRule<T>
        {
            public readonly T Value;
            private readonly string[] prefixes, names, parts;
            private readonly string except;
            public SpriteRule(T value,string[] prefixes=null,string[] names=null,string[] parts=null,string except=null)
            {
                Value=value;
                this.prefixes=prefixes;
                this.names=names;
                this.parts=parts;
                this.except=except;
            }
            public bool Matches(string key)
            {
                if(except!=null && key.StartsWith(except,System.StringComparison.Ordinal))return false;
                if(names!=null && System.Array.IndexOf(names,key)>=0)return true;
                if(prefixes!=null)
                    foreach(var prefix in prefixes)
                        if(key.StartsWith(prefix,System.StringComparison.Ordinal))return true;
                if(parts!=null)
                    foreach(var part in parts)
                        if(key.Contains(part))return true;
                return false;
            }
        }

        private static T Lookup<T>(string key,SpriteRule<T>[] rules,T fallback)
        {
            foreach(var rule in rules)
                if(rule.Matches(key))return rule.Value;
            return fallback;
        }

        private static readonly string[] MusaFrames={"Crown_Musa_L","Crown_IdlePreview_DesertNomads_Musa_L"};
        private static readonly SpriteRule<bool> Fusion=new(true,new[]{"Crown_GOB_GrizzikFusion_","Crown_Goblin_GrizzikFusion_","Goblin_GrizzikFusion_"});
        // Full-body frames and previews. Channels: warm ink, brush relief, contour, matte highlights.
        private static readonly SpriteRule<Vector4>[] Finishes=
        {
            new(new Vector4(.18f,.44f,.44f,.7f),MusaFrames),
            new(new Vector4(.82f,.82f,0,1),new[]{"Crown_IMP_KARL_L","Crown_IdlePreview_Empire_Karl_Level"}),
            new(new Vector4(.92f,.96f,0,0),new[]{"Crown_IMP_ROBINHOOD_L","Crown_Empire_RobinHood_Level","Crown_IdlePreview_Empire_RobinHood_Level"}),
            new(new Vector4(0,.32f,.94f,0),new[]{"Crown_REP_ASN_","Crown_REP_MARTIN_L","Crown_Republic_Martin_Level","Crown_Martin_Level"},
                new[]{"Crown_IdlePreview_Republic_Assassin"}),
            new(new Vector4(0,.77f,.54f,0),new[]{"Crown_NOR_ASC_","Crown_NOR_WMK_","Crown_NOR_WIT_","Crown_Northern_Ascetic_",
                "Crown_Northern_WarriorMonk_","Crown_Northern_IceWitch_"},
                new[]{"Crown_IdlePreview_Northern_Ascetic","Crown_IdlePreview_Northern_WarriorMonk","Crown_IdlePreview_Northern_IceWitch"},
                except:"Crown_Northern_IceWitch_Anna_"),
            new(new Vector4(0,.96f,.46f,0),new[]{"Crown_NOR_MAM_","Crown_NOR_PBR_","Crown_Northern_HalfMammoth_","Crown_Northern_PolarBear_"},
                new[]{"Crown_IdlePreview_Northern_HalfMammoth","Crown_IdlePreview_Northern_PolarBear"})
        };
        private static readonly SpriteRule<Vector4>[] FusionFinishes=
        {
            new(new Vector4(.65f,.86f,0,0),parts:new[]{"_WandererOgreAssassin_","_WandererOgreAssault_","_WandererOgreSpearman_","_WandererOgreBomber_"}),
            new(new Vector4(1,1,0,0),parts:new[]{"_ArmoredOgre_","_OgreBomber_","_BoarKingCavalry_","_RocketOgre_","_OgreHunter_","_GrenadierHunter_"})
        };
        public static Vector4 UnitFinish(string spriteName)
        {
            const System.StringComparison ordinal=System.StringComparison.Ordinal;
            if(string.IsNullOrEmpty(spriteName) || spriteName.EndsWith("_Portrait",ordinal))return Vector4.zero;
            if(!Fusion.Matches(spriteName))return Lookup(spriteName,Finishes,Vector4.zero);
            if(spriteName.EndsWith("_GroundImpact",ordinal) || spriteName.EndsWith("_Bomb",ordinal))return Vector4.zero;
            return Lookup(spriteName,FusionFinishes,Vector4.zero);
        }

        private static readonly SpriteRule<int>[] FusionProfiles=
        {
            new(2,parts:new[]{"_WandererBlastRaider_","_WandererNightFlower_","_WandererOutlaw_"}),
            new(Leaves,parts:new[]{"_WandererOgreArcher_"}),
            new(Ochre,parts:new[]{"_WandererOgreShapeshifter_"}),
            new(0,parts:new[]{"_WandererOgre","_WandererBounty_","_WandererThunderRider_"}),
            new(DarkCloth,parts:new[]{"_Wanderer"}),
            new(BrownMarkings,parts:new[]{"_Boar_"}),
            new(0,parts:new[]{"_Ogre_"}),
            new(MutedBlue,parts:new[]{"_ExplosiveArcher_","_Outlaw_","_ArmoredOgre_","_BoarSwordsman_","_HalberdCavalry_",
                "_ExplosiveHammerCavalry_","_RovingCavalry_","_Warrior_","_Samurai_","_BurstSamurai_","_WarfireRanger_","_BoarLancer_"})
        };
        private static readonly SpriteRule<int>[] Profiles=
        {
            new(0,new[]{"Crown_IdlePreview_Empire_","Crown_IdlePreview_Goblin_Geori_"},
                new[]{"Crown_IdlePreview_Shared_Priest","Crown_IdlePreview_Goblin_ArmoredBoarRider","Crown_IdlePreview_Goblin_OgreWarrior",
                    "Crown_IdlePreview_Goblin_GoblinHighPriest","Crown_IdlePreview_Goblin_ArmoredGoblin","Crown_IdlePreview_Goblin_Ogre","Crown_IdlePreview_Goblin_GoblinShaman"}),
            new(Ochre,new[]{"Crown_GOB_BOY_","Crown_GOB_JAV_","Crown_GOB_MORTAR_","Crown_Goblin_GoblinMortar_","Crown_GOB_BOAR_"},
                new[]{"Crown_IdlePreview_Goblin_GoblinBoy","Crown_IdlePreview_Goblin_GoblinJavelinThrower","Crown_IdlePreview_Goblin_GoblinMortar","Crown_IdlePreview_Goblin_BoarRider"},
                except:"Crown_GOB_BOAR_GrizzikFusion_"),
            new(BrownMarkings,new[]{"Crown_GOB_BOAR_GrizzikFusion_","Crown_GOB_BAT_","Crown_FALCON_"},
                new[]{"Crown_IdlePreview_Goblin_Bat","Crown_IdlePreview_Shared_Falcon"}),
            new(Slate,new[]{"Crown_REP_WILL_TOWER_","Crown_Will_Support_"},parts:new[]{"_Will_Watchtower_"}),
            new(MutedBlue,MusaFrames),
            new(MutedBlue,new[]{"Crown_REP_WILL_","Crown_Will_L","Crown_WillSturdy_L","Crown_DNM_DAB_","Crown_DNM_TRB_","Crown_DNM_SCO_",
                "Werewolf_Blake_","Crown_IdlePreview_Werewolf_Blake_","Werewolf_GreyWolf-","nun-wolf-","carpenter-wolf-"},
                new[]{"Crown_IdlePreview_Republic_PegasusKnight","Crown_IdlePreview_Werewolf_GreyWolf"},
                new[]{"_Republic_Will_Level","_REP_PEG_","_Werewolf_Nun_Wolf","_Werewolf_Carpenter_Wolf"}),
            new(0,new[]{"Grizzik_L","Crown_Goblin_Grizzik_L","Crown_Goblin_Geori_L","Crown_Goblin_GoblinHighPriest_Movement_","Crown_Goblin_Ogre_Movement_"}),
            new(8,new[]{"Crown_Morgan_L"}),
            new(2,names:new[]{"Crown_NOR_FWY_Portrait"}),
            new(0,new[]{"Crown_NOR_FWY_"},new[]{"Crown_IdlePreview_Northern_FrostWyvern"}),
            new(7,names:new[]{"Crown_NOR_HUN_Portrait"}),
            new(QuiltedCoat,new[]{"Crown_NOR_HUN_","Crown_Northern_Hunter_"},new[]{"Crown_IdlePreview_Northern_Hunter"})
        };
        private static readonly SpriteRule<int>[] DefaultProfiles=
        {
            new(7,new[]{"Crown_Northern_Streltsy_","Crown_NOR_"}),
            new(2,new[]{"Crown_HQ_Northern_"}),
            new(0,new[]{"Empire_OrderKnight_","Crown_Empire_OrderKnight_","Empire_SquireCavalry_","Crown_Empire_SquireCavalry_",
                "Crown_Empire_RobinHood_Level","Empire_George_Level","Crown_Empire_George_Level","Crown_John_L",
                "Crown_GOB_ABR_","Crown_GOB_OGW_","Crown_GOB_HPR_","Crown_GOB_ARM_","Crown_GOB_OGR_","Crown_GOB_SHM_"}),
            new(5,parts:new[]{"Flag_Goblin"}),
            new(4,new[]{"Crown_HQ_Republic_"}),
            new(0,new[]{"Crown_HQ_"},parts:new[]{"IMP_","Flag_Empire"}),
            new(1,new[]{"Crown_REP_MARTIN_","Crown_Republic_Martin_Level","Crown_Martin_Level"}),
            new(FlagTeal,parts:new[]{"Teal","Flag_Republic"})
        };

        public static int SourceProfile(string spriteName)
        {
            const System.StringComparison ordinal=System.StringComparison.Ordinal;
            if(Fusion.Matches(spriteName))return Lookup(spriteName,FusionProfiles,2);
            int profile=Lookup(spriteName,Profiles,-1);
            if(profile>=0)return profile;
            if(IsNorthernCloth(spriteName))return NorthernCloth;
            if(spriteName.StartsWith("Crown_Northern_",ordinal) && spriteName.Contains("_Movement_F"))return 7;
            if(spriteName.StartsWith("Crown_HQ_",ordinal) && spriteName.Contains("Goblin") && !spriteName.StartsWith("Crown_HQ_Northern_",ordinal))return 5;
            return Lookup(spriteName,DefaultProfiles,2);
        }
        // Quilted coats, wool and violet robes share a cool undertone, even on the darkest folds.
        private static bool IsNorthernCloth(string name)
        {
            const System.StringComparison ordinal=System.StringComparison.Ordinal;
            if(name.EndsWith("_Portrait",ordinal))return false;
            if(name.StartsWith("Crown_NOR_",ordinal))
                return name.StartsWith("Crown_NOR_BDG_",ordinal) ||
                       name.StartsWith("Crown_NOR_VKW_",ordinal) || name.StartsWith("Crown_NOR_VKA_",ordinal) ||
                       name.StartsWith("Crown_NOR_WMK_",ordinal) || name.StartsWith("Crown_NOR_WIT_",ordinal);
            if(name.StartsWith("Crown_Anna_L",ordinal))return true;
            if(!name.StartsWith("Crown_Northern_",ordinal) && !name.StartsWith("Crown_IdlePreview_Northern_",ordinal))return false;
            return name.Contains("_BorderGuard") || name.Contains("_VikingWarrior") ||
                   name.Contains("_VikingAxeman") || name.Contains("_WarriorMonk") || name.Contains("_IceWitch");
        }
        public static bool Valid(int rgb)=>rgb>=0 && rgb<=0xFFFFFF;
        public static int Resolve(int rgb,CrownFaction faction)=>rgb==0?
            (faction==CrownFaction.Goblin?0x6C8537:Presets[faction==CrownFaction.Empire?0:faction==CrownFaction.Northern?2:1]):rgb;
        public static Color Color(int rgb)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1);
        public static void ConfigureVillage(Material material,CrownBuildingTemplate template)
        {
            CrownBuildingRoadProfile.BindArchitecture(material,template);
            material.SetFloat("_ClothBrightness",template.ClothBrightness);
            material.SetFloat("_BannerProfile",template.Headquarters?(template.Faction==CrownFaction.Northern?4:template.Faction==CrownFaction.Goblin?3:template.Faction==CrownFaction.Republic?2:1):0);
            material.SetFloat("_RoofStraw",template.OwnershipTintStraw?1:0);
            for(int i=0;i<8;i++)
            {
                var r=template.OwnershipTintRegions!=null && i<template.OwnershipTintRegions.Count?template.OwnershipTintRegions[i]:Rect.zero;
                material.SetVector("_Roof"+i,new Vector4(r.xMin,r.yMin,r.xMax,r.yMax));
            }
        }
        public static void ApplyVillage(Material material,int rgb,bool owned)
        {material.SetColor("_OwnershipColor",Color(rgb));material.SetFloat("_OwnershipTint",owned?1:0);}
        public static int Next(int rgb,CrownFaction faction){int i=System.Array.IndexOf(Presets,Resolve(rgb,faction));return Presets[(i+1)%Presets.Length];}
        public static int ForPlayer(CrownBattleState state,int owner)=>owner<0?Neutral:Resolve(state.Armies[owner].Info.ColorRgb,state.Armies[owner].Info.Faction);
        public static int ForFaction(CrownFaction faction)
        {
            var state=EcsApi.GetSingletonRawComponent<CrownBattleComponent>()?.State;
            if(state!=null)for(int i=0;i<state.Armies.Length;i++)if(state.Armies[i].Info.Faction==faction && state.Armies[i].Info.Control!=CrownPlayerControl.Closed)return ForPlayer(state,i);
            var setup=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()?.Setup;
            if(setup?.Players!=null)foreach(var player in setup.Players)if(player.Enabled && player.Faction==faction)return player.ColorRgb;
            return Resolve(setup==null?0:setup.LeftFaction==faction?setup.LeftColorRgb:setup.RightColorRgb,faction);
        }
        public static void Apply(CrownSpriteVisual image,int rgb,bool acted=false,CrownDyePass pass=CrownDyePass.Default)
        {
            if(image==null)return;
            var front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            image.material=rgb==0 && pass==CrownDyePass.Default || image.sprite==null || front==null?null:front.DyeMaterial(image.sprite.name,rgb,acted,pass);
        }
        public static void Apply(Image image,int rgb,bool acted=false,CrownDyePass pass=CrownDyePass.Default)
        {
            if(image==null)return;
            var front=EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>();
            image.material=rgb==0 && pass==CrownDyePass.Default || image.sprite==null || front==null?CrownWorldCanvas.DefaultFor(image):front.DyeMaterial(image.sprite.name,rgb,acted,pass);
        }
    }
}
