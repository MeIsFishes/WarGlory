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
        private static readonly string[] DyeRegionProperties={"_DyeProtectRect0","_DyeProtectRect1","_DyeProtectRect2","_DyeProtectRect3"};
        public static CrownDyeExclusion DyeExclusion(string spriteName)=>DataApi.GetData<CrownPresentationData>()?.DyeExclusion(spriteName);
        public static void ConfigureSource(Material material,string spriteName,CrownDyeExclusion exclusion=null)
        {
            exclusion??=DyeExclusion(spriteName);
            material.SetFloat("_SourceProfile",SourceProfile(spriteName));
            int count=exclusion?.Regions?.Length??0;
            material.SetInt("_DyeProtectCount",count);
            for(int i=0;i<DyeRegionProperties.Length;i++)
            {
                var region=i<count?exclusion.Regions[i]:Rect.zero;
                material.SetVector(DyeRegionProperties[i],new Vector4(region.x,region.y,region.width,region.height));
            }
        }
        public static int SourceProfile(string spriteName)=>
            spriteName.StartsWith("Grizzik_L",System.StringComparison.Ordinal)?0:
            spriteName.StartsWith("Crown_Morgan_L",System.StringComparison.Ordinal)?8:
            spriteName.StartsWith("Crown_NOR_FWY_",System.StringComparison.Ordinal)?2:
            spriteName.StartsWith("Crown_Northern_Streltsy_",System.StringComparison.Ordinal)?7:
            spriteName.StartsWith("Crown_NOR_",System.StringComparison.Ordinal)?7:
            spriteName.StartsWith("Crown_GOB_GrizzikFusion_ExplosiveArcher_",System.StringComparison.Ordinal)?7:
            spriteName.StartsWith("Crown_GOB_GrizzikFusion_Outlaw_",System.StringComparison.Ordinal) ||
            spriteName=="Goblin_GrizzikFusion_Outlaw_Preview"?7:
            spriteName.StartsWith("Crown_GOB_GrizzikFusion_ArmoredOgre_",System.StringComparison.Ordinal)?7:
            spriteName.StartsWith("Crown_HQ_Northern_",System.StringComparison.Ordinal)?2:
            spriteName.StartsWith("Empire_OrderKnight_",System.StringComparison.Ordinal) ||
            spriteName=="Crown_Empire_OrderKnight_Preview" ||
            spriteName.StartsWith("Empire_SquireCavalry_",System.StringComparison.Ordinal) ||
            spriteName=="Crown_Empire_SquireCavalry_Preview" ||
            spriteName.StartsWith("Empire_George_Level",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_Empire_George_Level",System.StringComparison.Ordinal) ||
            spriteName.StartsWith("Crown_John_L",System.StringComparison.Ordinal)?0:
            spriteName.StartsWith("Crown_GOB_BOAR_",System.StringComparison.Ordinal)?6:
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
            spriteName.Contains("Teal") || spriteName.Contains("Flag_Republic")?1:2;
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
