using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Influence, fog, fallback and cached-surface regression using the actual renderer in Edit Mode.</summary>
    public static class CrownFactionTerrainVerification
    {
        public const string Output="AutoDoc/Temp/FactionTerrain/Validation/";
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            Directory.CreateDirectory(Output);var records=new List<string>();
            void Check(bool value,string message){records.Add((value?"PASS ":"FAIL ")+message);if(!value)throw new InvalidOperationException(message);}
            try
            {
                Check(CrownFactionTerrainRules.Radius(0)==3&&CrownFactionTerrainRules.Radius(1)==4&&CrownFactionTerrainRules.Radius(2)==5&&CrownFactionTerrainRules.Radius(3)==7,"prosperity radii including full bonus");
                var rules=new CrownMapDefinition{Width=16,Height=1};
                rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(0,0),Members=new List<CrownCell>{new(1,0),new(2,0),new(3,0),new(4,0)}});
                var winners=new int[16];CrownFactionTerrainRules.Fill(rules,new[]{0},new[]{0},winners);
                Check(winners[7]==0&&winners[8]==-1,"expansion measured from nearest occupied footprint edge");
                rules.Buildings.Clear();foreach(int x in new[]{0,4,8})rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(x,0)});
                CrownFactionTerrainRules.Fill(rules,new[]{0,0,1},new[]{3,3,3},winners);Check(winners[6]==0,"same-faction contributions accumulate");
                rules.Buildings.RemoveAt(2);CrownFactionTerrainRules.Fill(rules,new[]{0,1},new[]{3,0},winners);
                Check(winners[6]==1,"equal contribution resolves to nearest settlement");
                CrownFactionTerrainRules.Fill(rules,new[]{0,1},new[]{0,0},winners);Check(winners[2]==0,"fully equal result uses stable faction order");
                rules.Buildings.Reverse();CrownFactionTerrainRules.Fill(rules,new[]{1,0},new[]{0,0},winners);Check(winners[2]==0,"iteration order does not change exact ties");
                CrownFactionTerrainRules.Fill(rules,new[]{-1,-1},new[]{3,3},winners);Check(Array.TrueForAll(winners,f=>f==-1),"neutral-only influence retains default terrain");
                rules.Buildings.Clear();rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(0,0),Headquarters=true});
                CrownFactionTerrainRules.Fill(rules,new[]{0},new[]{0},winners);
                Check(winners[7]==0&&winners[8]==-1,"headquarters starts with seven-cell influence without prosperity");
                rules.Buildings.Add(new CrownBuildingDefinition{Anchor=new CrownCell(5,0)});
                CrownFactionTerrainRules.Fill(rules,new[]{0,-1},new[]{0,3},winners);
                Check(winners[5]==-1&&winners[7]==-1&&winners[2]==0,"neutral village competes with fixed three-cell influence independently of prosperity");
                CrownFactionTerrainRules.Fill(rules,new[]{0,-2},new[]{0,3},winners);
                Check(winners[5]==0&&winners[7]==0,"unknown village does not create a neutral influence pocket");
                ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
                foreach(CrownFaction faction in Enum.GetValues(typeof(CrownFaction)))
                {
                    var document=CrownFactionCsvData.Get(faction).TerrainDocument;document.Validate(faction);
                    foreach(var texture in document.Textures)
                        Check(ResourceApi.LoadSprite(texture.SpriteKey)!=null,"configured faction terrain imports as Sprite: "+texture.SpriteKey);
                }
                var republic=CrownFactionCsvData.Get(CrownFaction.Republic).TerrainDocument;
                Check(Array.Exists(republic.Textures,t=>t.Type==CrownTerrain.Plain && t.SpriteKey=="Crown_Terrain_Faction_Republic_Grass"),"Republic meadow uses dedicated verdant grass");
                var scaleProof=JsonUtility.FromJson<CrownFactionTerrainDocument>("{\"Version\":1,\"Faction\":\"Republic\",\"Textures\":[{\"Terrain\":\"Road\",\"SpriteKey\":\"proof\"}]}");
                scaleProof.Validate(CrownFaction.Republic);
                Check(scaleProof.Textures[0].FieldScale==1,"legacy terrain documents retain original field sampling density");
                foreach(float invalid in new[]{0f,float.NaN,float.PositiveInfinity,5f})
                {
                    scaleProof.Textures[0].FieldScale=invalid;bool rejected=false;
                    try{scaleProof.Validate(CrownFaction.Republic);}catch(ArgumentException){rejected=true;}
                    Check(rejected,"invalid field scale rejected: "+invalid);
                }
                scaleProof.Textures[0].Terrain="Forest";scaleProof.Textures[0].FieldScale=2;
                bool atlasRejected=false;
                try{scaleProof.Validate(CrownFaction.Republic);}catch(ArgumentException){atlasRejected=true;}
                Check(atlasRejected,"field sampling scale cannot change forest atlas coordinates");
                var catalog=DataApi.GetData<CrownMapCatalogData>();
                var map=new CrownMapDefinition{Id="faction-terrain-proof",Width=30,Height=16};
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    var type=y==8?CrownTerrain.Road:y>=3&&y<=5?CrownTerrain.Forest:y==14?CrownTerrain.Water:CrownTerrain.Plain;
                    if(type!=CrownTerrain.Plain)map.Terrain.Add(new CrownTerrainPlacement{Cell=new CrownCell(x,y),Terrain=type});
                }
                for(int p=0;p<3;p++)map.Buildings.Add(new CrownBuildingDefinition{Id="proof-"+p,TemplateId="village-spawn-4",Anchor=new CrownCell(4+p*10,8),Owner=p});
                var state=new CrownBattleState{ActiveMap=map,MapId=map.Id,Armies=new[]{new CrownArmyState{Info={Faction=CrownFaction.Empire}},new CrownArmyState{Info={Faction=CrownFaction.Republic}},new CrownArmyState{Info={Faction=CrownFaction.Goblin}}}};
                for(int p=0;p<3;p++)state.Buildings.Add(new CrownBuildingState{Id="proof-"+p,Owner=p,Prosperity=3});
                using var layout=CrownTerrainAdapter.Build(map,catalog);
                var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat"));
                try
                {
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"three-factions",96);
                    Check(material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road].y==Array.Find(republic.Textures,t=>t.Type==CrownTerrain.Road).FieldScale,
                        "Republic road density reaches the actual terrain material");
                    Check(material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road].x==1 && material.GetVectorArray("_FactionFieldScales")[(int)CrownTerrain.Road].z==1,
                        "other factions retain original road sampling density");
                    Check(layout.Forests.Placements.Count>0,"individual trees are assembled into the terrain material");
                    Capture(material,map,"three-factions-1x",48);Capture(material,map,"three-factions-6x",288);
                    layout.PrepareSurface(material);int baked=layout.BakeCount;layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked,"unchanged territory and roads reuse GPU surface");
                    state.Buildings[1].Prosperity=0;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                    Check(layout.BakeCount==baked+1,"prosperity invalidates cached terrain exactly once");
                    state.Buildings[1].Owner=2;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.PrepareSurface(material);
                    Check(layout.Factions.FactionAt(new CrownCell(14,8))==2&&layout.BakeCount==baked+2,"capture updates faction and cached terrain");
                    state.Fog=true;state.Intel=new[]{new CrownIntel{BuildingOwners=new List<int>{0,-2,-2},Prosperity=new List<int>{3,0,0}}};
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);int knownRevision=layout.Factions.Revision;
                    Check(layout.Factions.FactionAt(new CrownCell(24,8))==-1,"unknown settlements do not leak territory through fog");
                    state.Buildings[2].Owner=1;state.Buildings[2].Prosperity=0;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);
                    Check(layout.Factions.Revision==knownRevision,"hidden ownership/prosperity changes do not update observed terrain");
                    state.Intel[0].BuildingOwners[1]=-1;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);knownRevision=layout.Factions.Revision;
                    state.Buildings[1].Owner=0;state.Buildings[1].Prosperity=3;CrownTerritoryRules.Refresh(state);layout.Factions.Update(state,0);
                    Check(layout.Factions.Revision==knownRevision,"last-known neutral village ignores hidden capture and prosperity changes");
                    state.Fog=false;foreach(var building in state.Buildings)building.Owner=-1;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"neutral-default",96);
                    foreach(var building in state.Buildings){building.Owner=2;building.Prosperity=3;}
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"goblin-continuous",96);
                    foreach(var building in state.Buildings)building.Owner=1;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"republic-continuous",96);
                    foreach(var building in state.Buildings)building.Owner=0;
                    CrownTerritoryRules.Refresh(state);layout.Factions.Update(state);layout.Bind(material);Capture(material,map,"empire-continuous",96);
                    Check(!ShaderUtil.ShaderHasError(material.shader),"terrain shader compiles with faction texture array");
                }
                finally{UnityEngine.Object.DestroyImmediate(material);}
                records.Add("PASS complete faction terrain Edit Mode verification");
            }
            catch(Exception error){records.Add("FAIL "+error);throw;}
            finally{File.WriteAllLines(Output+"verification.txt",records);}
            return string.Join("\n",records);
        }
        private static void Capture(Material material,CrownMapDefinition map,string name,int pixelsPerCell)
        {
            int width=map.Width*pixelsPerCell,height=map.Height*pixelsPerCell;
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;bool srgb=GL.sRGBWrite;
            var image=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                material.SetFloat("_UseBakedSurface",0);material.SetVector("_PreviewCell",new Vector4(0,0,0,2));material.SetColor("_Color",Color.white);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(Texture2D.whiteTexture,target,material);
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}
