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
        // Full-body frames and previews. Channels: warm ink, brush relief, contour, matte highlights.
        public static Vector4 UnitFinish(string spriteName)
        {
            const System.StringComparison ordinal=System.StringComparison.Ordinal;
            if(string.IsNullOrEmpty(spriteName) || spriteName.EndsWith("_Portrait",ordinal))return Vector4.zero;
            if(spriteName.StartsWith("Crown_IMP_KARL_L",ordinal) || spriteName.StartsWith("Crown_IdlePreview_Empire_Karl_Level",ordinal))
                return new Vector4(.82f,.82f,0,1);
            if(spriteName.StartsWith("Crown_IMP_ROBINHOOD_L",ordinal) || spriteName.StartsWith("Crown_Empire_RobinHood_Level",ordinal) ||
               spriteName.StartsWith("Crown_IdlePreview_Empire_RobinHood_Level",ordinal))
                return new Vector4(.92f,.96f,0,0);
            if(spriteName.StartsWith("Crown_REP_ASN_",ordinal) || spriteName=="Crown_IdlePreview_Republic_Assassin" ||
               spriteName.StartsWith("Crown_REP_MARTIN_L",ordinal) || spriteName.StartsWith("Crown_Republic_Martin_Level",ordinal) ||
               spriteName.StartsWith("Crown_Martin_Level",ordinal))
                return new Vector4(0,.32f,.94f,0);
            // The hooded Anna levels have their own art, including their movement in-betweens.
            if(spriteName.StartsWith("Crown_NOR_ASC_",ordinal) || spriteName.StartsWith("Crown_NOR_WMK_",ordinal) ||
               spriteName.StartsWith("Crown_NOR_WIT_",ordinal) || spriteName.StartsWith("Crown_Northern_Ascetic_",ordinal) ||
               spriteName.StartsWith("Crown_Northern_WarriorMonk_",ordinal) ||
               (spriteName.StartsWith("Crown_Northern_IceWitch_",ordinal) && !spriteName.StartsWith("Crown_Northern_IceWitch_Anna_",ordinal)) ||
               spriteName=="Crown_IdlePreview_Northern_Ascetic" || spriteName=="Crown_IdlePreview_Northern_WarriorMonk" ||
               spriteName=="Crown_IdlePreview_Northern_IceWitch")
                return new Vector4(0,.77f,.54f,0);
            if(spriteName.StartsWith("Crown_NOR_MAM_",ordinal) || spriteName.StartsWith("Crown_NOR_PBR_",ordinal) ||
               spriteName.StartsWith("Crown_Northern_HalfMammoth_",ordinal) || spriteName.StartsWith("Crown_Northern_PolarBear_",ordinal) ||
               spriteName=="Crown_IdlePreview_Northern_HalfMammoth" || spriteName=="Crown_IdlePreview_Northern_PolarBear")
                return new Vector4(0,.96f,.46f,0);
            if(spriteName.StartsWith("Crown_GOB_GrizzikFusion_",ordinal) || spriteName.StartsWith("Crown_Goblin_GrizzikFusion_",ordinal) ||
               spriteName.StartsWith("Goblin_GrizzikFusion_",ordinal))
            {
                if(spriteName.EndsWith("_GroundImpact",ordinal) || spriteName.EndsWith("_Bomb",ordinal))return Vector4.zero;
                if(spriteName.Contains("_WandererOgreAssassin_") || spriteName.Contains("_WandererOgreAssault_") ||
                   spriteName.Contains("_WandererOgreSpearman_") || spriteName.Contains("_WandererOgreBomber_"))
                    return new Vector4(.65f,.86f,0,0);
                if(spriteName.Contains("_ArmoredOgre_") || spriteName.Contains("_OgreBomber_") || spriteName.Contains("_BoarKingCavalry_") ||
                   spriteName.Contains("_RocketOgre_") || spriteName.Contains("_OgreHunter_") || spriteName.Contains("_GrenadierHunter_"))
                    return new Vector4(1,1,0,0);
            }
            return Vector4.zero;
        }
        public static int SourceProfile(string spriteName)
        {
            const System.StringComparison ordinal=System.StringComparison.Ordinal;
            // Previews use the layout's sprite key, which need not contain the animation prefix.
            if(spriteName.StartsWith("Crown_IdlePreview_Empire_",ordinal) ||
               spriteName.StartsWith("Crown_IdlePreview_Goblin_Geori_",ordinal) ||
               spriteName=="Crown_IdlePreview_Shared_Priest" ||
               spriteName=="Crown_IdlePreview_Goblin_ArmoredBoarRider" ||
               spriteName=="Crown_IdlePreview_Goblin_OgreWarrior" ||
               spriteName=="Crown_IdlePreview_Goblin_GoblinHighPriest" ||
               spriteName=="Crown_IdlePreview_Goblin_ArmoredGoblin" ||
               spriteName=="Crown_IdlePreview_Goblin_Ogre" ||
               spriteName=="Crown_IdlePreview_Goblin_GoblinShaman")return 0;
            if(spriteName.StartsWith("Crown_GOB_GrizzikFusion_",ordinal) ||
               spriteName.StartsWith("Crown_Goblin_GrizzikFusion_",ordinal) ||
               spriteName.StartsWith("Goblin_GrizzikFusion_",ordinal))
                return FusionProfile(spriteName);
            if(spriteName.StartsWith("Crown_GOB_BOY_",ordinal) || spriteName.StartsWith("Crown_GOB_JAV_",ordinal) ||
               spriteName.StartsWith("Crown_GOB_MORTAR_",ordinal) || spriteName.StartsWith("Crown_Goblin_GoblinMortar_",ordinal) ||
               spriteName=="Crown_IdlePreview_Goblin_GoblinBoy" || spriteName=="Crown_IdlePreview_Goblin_GoblinJavelinThrower" ||
               spriteName=="Crown_IdlePreview_Goblin_GoblinMortar" || spriteName=="Crown_IdlePreview_Goblin_BoarRider" ||
               spriteName.StartsWith("Crown_GOB_BOAR_",ordinal) && !spriteName.StartsWith("Crown_GOB_BOAR_GrizzikFusion_",ordinal))
                return Ochre;
            if(spriteName.StartsWith("Crown_GOB_BOAR_GrizzikFusion_",ordinal) || spriteName.StartsWith("Crown_GOB_BAT_",ordinal) ||
               spriteName.StartsWith("Crown_FALCON_",ordinal) || spriteName=="Crown_IdlePreview_Goblin_Bat" ||
               spriteName=="Crown_IdlePreview_Shared_Falcon")return BrownMarkings;
            if(spriteName.StartsWith("Crown_REP_WILL_TOWER_",ordinal) || spriteName.Contains("_Will_Watchtower_") ||
               spriteName.StartsWith("Crown_Will_Support_",ordinal))return Slate;
            if(spriteName.StartsWith("Crown_REP_WILL_",ordinal) || spriteName.StartsWith("Crown_Will_L",ordinal) ||
               spriteName.StartsWith("Crown_WillSturdy_L",ordinal) || spriteName.Contains("_Republic_Will_Level") ||
               spriteName.Contains("_REP_PEG_") || spriteName=="Crown_IdlePreview_Republic_PegasusKnight" ||
               spriteName.StartsWith("Crown_DNM_DAB_",ordinal) || spriteName.StartsWith("Crown_DNM_TRB_",ordinal) ||
               spriteName.StartsWith("Crown_DNM_SCO_",ordinal) ||
               spriteName.StartsWith("nun-wolf-",ordinal) || spriteName.StartsWith("carpenter-wolf-",ordinal) ||
               spriteName.Contains("_Werewolf_Nun_Wolf") || spriteName.Contains("_Werewolf_Carpenter_Wolf"))
                return MutedBlue;
            // Some movement frames use full model names instead of the idle sprite prefixes.
            return spriteName.StartsWith("Grizzik_L",ordinal) ||
            spriteName.StartsWith("Crown_Goblin_Grizzik_L",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Goblin_Geori_L",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Goblin_GoblinHighPriest_Movement_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Goblin_Ogre_Movement_",System.StringComparison.Ordinal)?0:
            spriteName.StartsWith("Crown_Morgan_L",System.StringComparison.Ordinal)?8:
            spriteName=="Crown_NOR_FWY_Portrait"?2:
            spriteName=="Crown_IdlePreview_Northern_FrostWyvern" ||
            spriteName.StartsWith("Crown_NOR_FWY_",System.StringComparison.Ordinal)?0:
            (spriteName.StartsWith("Crown_NOR_HUN_",System.StringComparison.Ordinal) && spriteName!="Crown_NOR_HUN_Portrait") ||
            spriteName.StartsWith("Crown_Northern_Hunter_",System.StringComparison.Ordinal) ||
            spriteName=="Crown_IdlePreview_Northern_Hunter"?QuiltedCoat:
            IsNorthernCloth(spriteName)?NorthernCloth:
            spriteName.StartsWith("Crown_Northern_",System.StringComparison.Ordinal) &&
            spriteName.Contains("_Movement_F")?7:
            spriteName.StartsWith("Crown_Northern_Streltsy_",System.StringComparison.Ordinal)?7:
            spriteName.StartsWith("Crown_NOR_",System.StringComparison.Ordinal)?7:
            spriteName.StartsWith("Crown_HQ_Northern_",System.StringComparison.Ordinal)?2:
            spriteName.StartsWith("Empire_OrderKnight_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Empire_OrderKnight_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Empire_SquireCavalry_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Empire_SquireCavalry_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Empire_RobinHood_Level",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Empire_George_Level",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Empire_George_Level",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_John_L",System.StringComparison.Ordinal)?0:
            spriteName.StartsWith("Crown_GOB_ABR_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_GOB_OGW_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_GOB_HPR_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_GOB_ARM_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_GOB_OGR_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_GOB_SHM_",System.StringComparison.Ordinal)?0:
            spriteName.Contains("Goblin") && (spriteName.StartsWith("Crown_HQ_",System.StringComparison.Ordinal) || spriteName.Contains("Flag_Goblin"))?5:
            spriteName.StartsWith("Crown_HQ_Republic_",System.StringComparison.Ordinal)?4:
            spriteName.Contains("IMP_") || spriteName.Contains("Flag_Empire") || spriteName.StartsWith("Crown_HQ_",System.StringComparison.Ordinal)?0:
            spriteName.StartsWith("Crown_REP_MARTIN_",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Republic_Martin_Level",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Martin_Level",ordinal)?1:
            spriteName.Contains("Teal") || spriteName.Contains("Flag_Republic")?FlagTeal:2;
        }
        private static int FusionProfile(string name)
        {
            if(name.Contains("_Wanderer"))
            {
                if(name.Contains("_WandererBlastRaider_") || name.Contains("_WandererNightFlower_") ||
                   name.Contains("_WandererOutlaw_"))return 2;
                if(name.Contains("_WandererOgreArcher_"))return Leaves;
                if(name.Contains("_WandererOgreShapeshifter_"))return Ochre;
                if(name.Contains("_WandererOgre") || name.Contains("_WandererBounty_") ||
                   name.Contains("_WandererThunderRider_"))return 0;
                return DarkCloth;
            }
            if(name.Contains("_Boar_"))return BrownMarkings;
            if(name.Contains("_Ogre_"))return 0;
            if(name.Contains("_ExplosiveArcher_") || name.Contains("_Outlaw_") || name.Contains("_ArmoredOgre_") ||
               name.Contains("_BoarSwordsman_") || name.Contains("_HalberdCavalry_") ||
               name.Contains("_ExplosiveHammerCavalry_") || name.Contains("_RovingCavalry_") ||
               name.Contains("_Warrior_") || name.Contains("_Samurai_") || name.Contains("_BurstSamurai_") ||
               name.Contains("_WarfireRanger_") || name.Contains("_BoarLancer_"))return MutedBlue;
            return 2;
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
