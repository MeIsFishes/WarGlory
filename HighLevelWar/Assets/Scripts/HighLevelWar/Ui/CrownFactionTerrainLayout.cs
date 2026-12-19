using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Map-owned derived influence texture and GPU palette; settlement ownership stays in the battle state.</summary>
    public sealed class CrownFactionTerrainLayout : IDisposable
    {
        private const int PackedFactionCount=4;
        // The border plane contributes two more channels to the shared shader palette.
        private const int FactionCount=PackedFactionCount+2;
        private const int TerrainCount=8;
        private const int ExtraWeightPlane=2;
        private readonly CrownMapDefinition map;
        private readonly CrownMapCatalogData catalog;
        private readonly int[] factions,prosperity,ownership;
        private readonly Color32[] pixels;
        private readonly Color[] borderPixels,borderTargets,borderCommitted;
        private readonly float[] previewWeights;
        private readonly Vector4[] playerFactions=new Vector4[2];
        private readonly Color[] borderFrom;
        private readonly int[] previewOwners;
        private int influenceRevision=-1;
        private Texture2D borders,fromBorders,toBorders;
        private readonly Vector4[] edgeStyles=new Vector4[FactionCount];
        private Vector4 borderLayers=new(-1,-1,-1,-1);
        private Vector4 extraBorderLayers=new(-1,-1,-1,-1);
        private Vector4 neutralEdgeStyle;
        private int neutralBorderLayer=-1;
        private CrownFactionTerrainDocument neutralDocument;
        private readonly Texture2D[] neutralTextures=new Texture2D[8];
        private readonly float[] neutralLayers=new float[8];
        private readonly Color[] transitionFrom;
        private readonly float[] transitionTime;
        private readonly int[] transitionStep;
        private readonly bool[] transitioning;
        private readonly int[] changedCells;
        private readonly List<int> activeTransitions=new();
        // Tint is applied after the cached surface blend. Its faster clock never holds up a capture.
        private readonly Color[] playerTints=new Color[CrownSetupRules.MaximumPlayers];
        private readonly TerrainWave[] waves=new TerrainWave[CrownSetupRules.MaximumPlayers];
        internal int StartedWaves {get;private set;}
        public bool UnitOrdersLocked {get;private set;}
        internal TerrainWave Wave(int player)=>player>=0 && player<waves.Length?waves[player]:null;

        // Freeze the reach for each direction before scheduling any arrivals.
        internal sealed class TerrainWave
        {
            internal const float CellSeconds=1f/2.5f,FormSeconds=1.5f;
            internal Vector2 Origin;
            internal string From,To;
            internal float Radius,Time,End;
            internal bool LockSource,Locked;
            internal bool Active=>Time<End;
            internal bool Returning=>string.IsNullOrEmpty(To);
            internal float Arrival(Vector2 position)
            {
                float distance=Vector2.Distance(position,Origin);
                return (Returning?Mathf.Max(0,Radius-distance):distance)*CellSeconds;
            }
            internal float FirstArrival(CrownUnitFootprint area)
            {
                float first=float.MaxValue;
                for(int i=0;i<area.Width*area.Height;i++)
                {
                    var cell=area.CellAt(i);
                    first=Mathf.Min(first,Arrival(new Vector2(cell.X,cell.Y)));
                }
                return first;
            }
        }
        private readonly List<int> tintCells=new();
        private struct TintTransition
        {
            public Color From,To;
            public float Time,Duration;
            public bool Active;
        }
        private TintTransition[] tintTransitions;
        private Color32[] tintPixels;
        private Texture2D tintTexture;
        public int TintRevision {get;private set;}
        internal Color DrawingTint(CrownCell cell)=>tintPixels==null?Color.white:
            (Color)tintPixels[(map.Height-1-cell.Y)*map.Width+cell.X];
        internal Texture TintTexture=>tintTexture!=null?tintTexture:Texture2D.whiteTexture;

        private bool liveInitialized;
        public bool IsTransitioning=>activeTransitions.Count>0;
        public float TransitionRemainingSeconds
        {
            get
            {
                float remaining=0,stepSeconds=CrownPresentation.TerritoryStepSeconds;
                foreach(int i in activeTransitions)
                    remaining=Mathf.Max(remaining,(transitionStep[i]+1)*stepSeconds-transitionTime[i]);
                return remaining;
            }
        }
        private readonly Vector4[] layers=new Vector4[TerrainCount*2];
        private readonly Vector4[] fieldScales=new Vector4[TerrainCount*2];
        private readonly float[] meadowSuppression=new float[FactionCount+1];
        private readonly Vector4[] roadStyles=new Vector4[FactionCount+1];
        private readonly float[] smoothRoadOutline=new float[FactionCount+1];
        private readonly Vector4[] roadCompaction=new Vector4[FactionCount+1];
        private readonly Vector4[] roadDetails=new Vector4[FactionCount+1];
        private readonly Vector4[] laneDetails=new Vector4[FactionCount+1];
        private readonly Vector4[] roadTextureDirections=new Vector4[FactionCount+1];
        private readonly Vector4[] surfacePaint=new Vector4[FactionCount+1];
        private readonly Vector4[] surfaceAccents=new Vector4[FactionCount+1];
        private readonly Vector4[] centerPigment=new Vector4[FactionCount+1];
        private readonly Vector4[] centerStrip=new Vector4[FactionCount+1];
        private readonly Vector4[] paintSources=new Vector4[FactionCount+1];
        private readonly Vector4[] roadRibbons=new Vector4[FactionCount+1];
        private Texture2D cells;
        private Texture2D fromCells,toCells;
        private Color32[] targetPixels;
        private Texture2DArray textures;
        private bool initialized;
        public int Revision {get;private set;}
        public int FactionAt(CrownCell cell)=>ownership[cell.Y*map.Width+cell.X];
        // Bit zero represents neutral, followed by one bit for each faction.
        internal float DrawingWeight(CrownCell cell,int mask)
        {
            int pixel=(map.Height-1-cell.Y)*map.Width+cell.X;
            Color weights=pixels[pixel];
            Color extra=borderPixels[ExtraWeightPlane*ownership.Length+pixel];
            float weight=(mask&1)!=0?Mathf.Max(0,1-weights.r-weights.g-weights.b-weights.a-extra.g-extra.b):0;
            for(int i=0;i<PackedFactionCount;i++)
                if((mask&(2<<i))!=0)weight+=weights[i];
            for(int i=PackedFactionCount;i<FactionCount;i++)
                if((mask&(2<<i))!=0)weight+=extra[i-PackedFactionCount+1];
            return Mathf.Clamp01(weight);
        }
        public CrownFaction PreviewFaction(int owner)
        {
            var headquarters=map.Buildings.Find(b=>b.Headquarters&&b.Owner==owner);
            return headquarters==null?CrownFaction.Empire:catalog.Template(headquarters.TemplateId).Faction;
        }
        public CrownFactionTerrainLayout(CrownMapDefinition source,CrownMapCatalogData definitions)
        {
            map=source;catalog=definitions;factions=new int[map.Buildings.Count];prosperity=new int[factions.Length];
            Array.Fill(factions,int.MinValue);Array.Fill(prosperity,int.MinValue);
            ownership=new int[map.Width*map.Height];pixels=new Color32[ownership.Length];
            borderPixels=new Color[ownership.Length*3];borderTargets=new Color[ownership.Length*3];
            borderCommitted=new Color[ownership.Length*3];
            borderFrom=new Color[ownership.Length*3];previewOwners=new int[ownership.Length];previewWeights=new float[ownership.Length*9];
            transitionFrom=new Color[ownership.Length];transitionTime=new float[ownership.Length];
            transitionStep=new int[ownership.Length];transitioning=new bool[ownership.Length];
            changedCells=new int[ownership.Length];
            cells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                {name="Crown faction influence",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            borders=new Texture2D(map.Width,map.Height*3,TextureFormat.RGBAFloat,false,true)
                {name="Crown player territory edges",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            Array.Fill(playerTints,Color.white);
            Update(null);
        }
        public void Update(CrownBattleState state,bool animate=false,List<CrownUnitState> displayedUnits=null)
        {
            CrownFactionInfluence influence;
            if(state==null)
            {
                // Static map preview is built once; live territory comes from the Stage listener.
                if(initialized)return;
                for(int i=0;i<factions.Length;i++)
                {
                    int owner=map.Buildings[i].Owner;
                    factions[i]=owner<0?-1:(int)PreviewFaction(owner);prosperity[i]=0;
                }
                var owners=SimplePool<List<int>>.Alloc();
                try
                {
                    owners.Clear();int competitors=0;
                    foreach(var building in map.Buildings){owners.Add(building.Owner);competitors=Math.Max(competitors,building.Owner+1);}
                    CrownTerritoryRules.Fill(map,owners,prosperity,competitors,previewOwners,null,previewWeights);
                    for(int i=0;i<ownership.Length;i++)ownership[i]=previewOwners[i]<0?-1:(int)PreviewFaction(previewOwners[i]);
                    for(int p=0;p<8;p++){var group=playerFactions[p/4];group[p%4]=p<competitors?TerrainStyleIndex(PreviewFaction(p)):-1;playerFactions[p/4]=group;}
                    BuildInfluenceTexture(previewWeights,ownership);
                }
                finally{owners.Clear();owners.CollectToPool();}
            }
            else
            {
                if(state.Territory==null)throw new InvalidOperationException("Territory must be prepared before rendering");
                influence=state.Territory.FactionInfluence;
                bool snap=!animate || !liveInitialized;
                UpdateTints(state,influence,snap,displayedUnits??state.Units);
                bool changed=!initialized || !liveInitialized || (!animate && IsTransitioning);
                if(influenceRevision!=influence.Revision || !liveInitialized)
                {BuildInfluenceTexture(influence.PlayerWeights,influence.Cells);influenceRevision=influence.Revision;
                    for(int p=0;p<8;p++){var group=playerFactions[p/4];group[p%4]=p<state.Armies.Length?TerrainStyleIndex(state.Armies[p].Info.Faction):-1;playerFactions[p/4]=group;}}
                for(int i=0;i<factions.Length;i++)
                    if(factions[i]!=influence.Factions[i] || prosperity[i]!=influence.Prosperity[i])
                    {factions[i]=influence.Factions[i];prosperity[i]=influence.Prosperity[i];changed=true;}
                for(int i=0;i<ownership.Length && !changed;i++)changed=ownership[i]!=influence.Cells[i];
                for(int i=0;i<ownership.Length && !changed;i++)
                {int pixel=(map.Height-1-i/map.Width)*map.Width+i%map.Width;changed=!SameBorders(pixel);}
                if(!changed)return;
                int changedCount=0;
                // First mark only the cells whose displayed ownership needs to change.
                for(int i=0;i<ownership.Length;i++)
                {
                    int pixel=(map.Height-1-i/map.Width)*map.Width+i%map.Width;
                    if(!snap && ownership[i]==influence.Cells[i] && SameBorders(pixel))continue;
                    for(int group=0;group<3;group++){int b=group*ownership.Length+pixel;borderCommitted[b]=borderTargets[b];}
                    if(!snap)
                    {
                        transitionFrom[i]=pixels[pixel];transitionTime[i]=0;
                        for(int group=0;group<3;group++){int b=group*ownership.Length+pixel;borderFrom[b]=borderPixels[b];}
                        changedCells[changedCount++]=i;
                        if(!transitioning[i]){transitioning[i]=true;activeTransitions.Add(i);}
                    }
                    else {pixels[pixel]=Weights(influence.Cells[i]);for(int group=0;group<3;group++){int b=group*ownership.Length+pixel;borderPixels[b]=borderTargets[b];}transitioning[i]=false;}
                    ownership[i]=influence.Cells[i];
                }
                // Cells in the same half-cell ring fade together before the next ring starts.
                for(int n=0;n<changedCount;n++)
                {
                    int i=changedCells[n];
                    transitionStep[i]=Mathf.FloorToInt(DistanceToSource(i,influence,influence.TransitionBuildingId)/CrownPresentation.TerritoryStepCells);
                }
                if(snap){activeTransitions.Clear();Array.Clear(transitioning,0,transitioning.Length);}
                liveInitialized=true;initialized=true;Revision++;
                Upload();return;
            }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                int faction=ownership[y*map.Width+x];
                pixels[(map.Height-1-y)*map.Width+x]=Weights(faction);
            }
            Array.Copy(borderTargets,borderPixels,borderPixels.Length);
            Array.Copy(borderTargets,borderCommitted,borderCommitted.Length);
            Upload();initialized=true;Revision++;
        }
        // The final plane holds neutral's score in R and the two extra faction weights in G/B.
        private void BuildInfluenceTexture(float[] weights,int[] cellFactions)
        {
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                int cell=y*map.Width+x,source=cell*9,pixel=(map.Height-1-y)*map.Width+x;
                for(int group=0;group<3;group++)
                {
                    Color value=Color.clear;
                    for(int c=0;c<4;c++){int p=group*4+c;value[c]=p<9?weights[source+p]:0;}
                    borderTargets[group*ownership.Length+pixel]=value;
                }
                int extra=ExtraWeightPlane*ownership.Length+pixel;
                var finalPlane=borderTargets[extra];
                for(int faction=PackedFactionCount;faction<FactionCount;faction++)
                    finalPlane[faction-PackedFactionCount+1]=cellFactions[cell]==faction?1:0;
                borderTargets[extra]=finalPlane;
            }
        }
        private bool SameBorders(int pixel)
        {
            for(int group=0;group<3;group++){int b=group*ownership.Length+pixel;if(borderCommitted[b]!=borderTargets[b])return false;}
            return true;
        }
        private static int TerrainStyleIndex(CrownFaction faction)=>(uint)faction<FactionCount?(int)faction:-1;

        // The first four faction channels occupy the original ownership texture.
        private static Color Weights(int faction)=>faction==0?new Color(1,0,0,0):faction==1?new Color(0,1,0,0):faction==2?new Color(0,0,1,0):faction==3?new Color(0,0,0,1):Color.clear;
        private float DistanceToSource(int index,CrownFactionInfluence influence,string immediate)
        {
            var cell=new CrownCell(index%map.Width,index/map.Width);float nearest=float.MaxValue;
            for(int b=0;b<map.Buildings.Count;b++)
            {
                if(immediate!=null?map.Buildings[b].Id!=immediate:influence.BuildingOwners[b]!=influence.PlayerCells[index])continue;
                nearest=Mathf.Min(nearest,Vector2.Distance(new Vector2(cell.X,cell.Y),map.Buildings[b].Centroid));
            }
            // A neutralized cell with no neutral settlement still fades from its nearest settlement.
            if(nearest==float.MaxValue)
                foreach(var building in map.Buildings)nearest=Mathf.Min(nearest,Vector2.Distance(new Vector2(cell.X,cell.Y),building.Centroid));
            return nearest==float.MaxValue?0:nearest;
        }
        private void MeasureWave(TerrainWave wave,int player,CrownFactionInfluence influence,List<CrownUnitState> units)
        {
            float farthest=-1;
            void Include(CrownCell cell)
            {
                var offset=new Vector2(cell.X,cell.Y)-wave.Origin;
                farthest=Mathf.Max(farthest,offset.sqrMagnitude);
            }
            for(int i=0;i<influence.PlayerCells.Length;i++)
                if(influence.PlayerCells[i]==player)Include(new CrownCell(i%map.Width,i/map.Width));

            foreach(var unit in units)
            {
                if(unit.Owner!=player || unit.Hp<=0)continue;
                var area=CrownBoardRules.Footprint(unit);
                for(int i=0;i<area.Width*area.Height;i++)Include(area.CellAt(i));
            }
            wave.Radius=Mathf.Sqrt(Mathf.Max(0,farthest));
            wave.End=farthest<0?0:(wave.Radius+1)*TerrainWave.CellSeconds;
        }

        private void UpdateTints(CrownBattleState state,CrownFactionInfluence influence,bool snap,List<CrownUnitState> units)
        {
            int changedPlayers=0;
            for(int p=0;p<state.Armies.Length;p++)
            {
                var army=state.Armies[p];
                var source=CrownFactionAbilityRules.TerrainSource(army);
                string terrain=source.TerrainState;
                Color next=terrain==null?Color.white:CrownFactionCsvData.Get(army.Info.Faction).TerrainDocument.TerrainTint(terrain);
                var wave=waves[p];
                if(terrain==wave?.To && next==playerTints[p])continue;
                wave??=waves[p]=new TerrainWave();
                wave.From=wave.To;wave.To=terrain;
                wave.Locked=wave.LockSource || source.LockUnitOrdersDuringTransition;
                wave.LockSource=source.LockUnitOrdersDuringTransition;
                playerTints[p]=next;
                changedPlayers|=1<<p;
                // On maps without a headquarters, use the first owned site.
                wave.Origin=new Vector2(map.Width-1,map.Height-1)*.5f;
                for(int b=map.Buildings.Count-1;b>=0;b--)
                {
                    if(influence.BuildingOwners[b]!=p)continue;
                    wave.Origin=map.Buildings[b].Centroid;
                    if(map.Buildings[b].Headquarters)break;
                }
                MeasureWave(wave,p,influence,units);
                wave.Time=snap?wave.End:0;
            }
            StartedWaves=snap?0:changedPlayers;
            if(changedPlayers!=0)AdvanceWaves(0,snap);
            if(changedPlayers==0 && (tintPixels==null || influenceRevision==influence.Revision))
            {
                if(snap)TickTints(0,true);
                return;
            }
            if(tintPixels==null)
            {
                tintPixels=new Color32[ownership.Length];
                Array.Fill(tintPixels,(Color32)Color.white);
                tintTransitions=new TintTransition[ownership.Length];
                for(int i=0;i<tintTransitions.Length;i++)tintTransitions[i].To=Color.white;
                tintTexture=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                    {name="Crown terrain tint",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                tintTexture.SetPixels32(tintPixels);tintTexture.Apply(false,false);
            }
            for(int i=0;i<ownership.Length;i++)
            {
                int p=influence.PlayerCells[i];
                Color next=p<0?Color.white:playerTints[p];
                int x=i%map.Width,y=i/map.Width,pixel=(map.Height-1-y)*map.Width+x;
                ref var fade=ref tintTransitions[pixel];
                if(fade.To==next)continue;
                if(!fade.Active)tintCells.Add(pixel);
                fade.Active=true;fade.From=tintPixels[pixel];fade.To=next;
                if(p>=0 && (changedPlayers & (1<<p))!=0)
                {
                    fade.Time=-waves[p].Arrival(new Vector2(x,y));
                    fade.Duration=TerrainWave.CellSeconds;
                }
                else
                {
                    // During an ordinary capture match the existing ownership rings.
                    fade.Duration=CrownPresentation.TerritoryStepSeconds;
                    fade.Time=-Mathf.Floor(DistanceToSource(i,influence,influence.TransitionBuildingId)/CrownPresentation.TerritoryStepCells)*fade.Duration;
                }
            }
            if(snap)TickTints(0,true);
        }

        private void AdvanceWaves(float seconds,bool finish)
        {
            UnitOrdersLocked=false;
            foreach(var wave in waves)
            {
                if(wave==null || !wave.Active)continue;
                wave.Time=finish?wave.End:wave.Time+Mathf.Max(0,seconds);
                UnitOrdersLocked|=wave.Active && wave.Locked;
            }
        }

        private bool TickTints(float seconds,bool finish)
        {
            AdvanceWaves(seconds,finish);
            if(tintCells.Count==0)return false;
            for(int n=tintCells.Count-1;n>=0;n--)
            {
                int pixel=tintCells[n];
                ref var fade=ref tintTransitions[pixel];
                fade.Time+=Mathf.Max(0,seconds);
                float t=finish?1:Mathf.Clamp01(fade.Time/fade.Duration);
                tintPixels[pixel]=Color.Lerp(fade.From,fade.To,Mathf.SmoothStep(0,1,t));
                if(t<1)continue;
                fade.Active=false;tintCells[n]=tintCells[tintCells.Count-1];tintCells.RemoveAt(tintCells.Count-1);
            }
            tintTexture.SetPixels32(tintPixels);tintTexture.Apply(false,false);TintRevision++;
            return true;
        }

        public bool TickTransition(float seconds,bool finish=false)
        {
            bool tinted=TickTints(seconds,finish);
            if(!IsTransitioning)return tinted;
            float stepSeconds=CrownPresentation.TerritoryStepSeconds;
            for(int n=activeTransitions.Count-1;n>=0;n--)
            {
                int i=activeTransitions[n];transitionTime[i]+=Mathf.Max(0,seconds);
                // Fade the whole ring over one step, rather than continuously moving the wave front.
                float t=finish?1:Mathf.Clamp01(transitionTime[i]/stepSeconds-transitionStep[i]);
                int pixel=(map.Height-1-i/map.Width)*map.Width+i%map.Width;
                pixels[pixel]=Color.Lerp(transitionFrom[i],Weights(ownership[i]),Mathf.SmoothStep(0,1,t));
                for(int group=0;group<3;group++){int b=group*ownership.Length+pixel;borderPixels[b]=Color.Lerp(borderFrom[b],borderTargets[b],Mathf.SmoothStep(0,1,t));}
                if(t<1)continue;
                transitioning[i]=false;activeTransitions[n]=activeTransitions[activeTransitions.Count-1];activeTransitions.RemoveAt(activeTransitions.Count-1);
            }
            Upload();return true;
        }
        private void Upload(){cells.SetPixels32(pixels);cells.Apply(false,false);borders.SetPixels(borderPixels);borders.Apply(false,false);}
        public void PrepareCachedTransition(Material material)
        {
            if(fromCells==null)
            {
                fromCells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                    {name="Crown transition source weights",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                toCells=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                    {name="Crown transition target weights",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                targetPixels=new Color32[pixels.Length];
                fromBorders=new Texture2D(map.Width,map.Height*3,TextureFormat.RGBAFloat,false,true)
                    {name="Crown source territory edges",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                toBorders=new Texture2D(map.Width,map.Height*3,TextureFormat.RGBAFloat,false,true)
                    {name="Crown target territory edges",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            }
            fromCells.SetPixels32(pixels);fromCells.Apply(false,false);
            for(int i=0;i<ownership.Length;i++)targetPixels[(map.Height-1-i/map.Width)*map.Width+i%map.Width]=Weights(ownership[i]);
            toCells.SetPixels32(targetPixels);toCells.Apply(false,false);
            fromBorders.SetPixels(borderPixels);fromBorders.Apply(false,false);
            toBorders.SetPixels(borderTargets);toBorders.Apply(false,false);
            material.SetTexture("_BorderFromCells",fromBorders);material.SetTexture("_BorderToCells",toBorders);
            material.SetTexture("_FactionFromCells",fromCells);material.SetTexture("_FactionToCells",toCells);
        }
        public void BindTransitionTarget(Material material)
        {Bind(material);material.SetTexture("_FactionCells",toCells);material.SetTexture("_BorderCells",toBorders);}
        public void Bind(Material material)
        {
            if(textures==null)BuildPalette();
            material.SetTexture("_TerrainTint",TintTexture);
            material.SetTexture("_GroundTex",neutralTextures[(int)CrownTerrain.Plain]);
            material.SetTexture("_RoadDirtTex",neutralTextures[(int)CrownTerrain.Road]);
            material.SetTexture("_RockTex",neutralTextures[(int)CrownTerrain.Hill]);
            material.SetTexture("_ShoalTex",neutralTextures[(int)CrownTerrain.Shoal]);
            material.SetTexture("_WaterTex",neutralTextures[(int)CrownTerrain.Water]);
            material.SetTexture("_BridgeTex",neutralTextures[(int)CrownTerrain.Bridge]);
            material.SetTexture("_FactionCells",cells);material.SetTexture("_FactionTextures",textures);
            material.SetVectorArray("_FactionLayers",layers);
            material.SetVectorArray("_FactionFieldScales",fieldScales);
            material.SetFloatArray("_FactionMeadowSuppression",meadowSuppression);
            material.SetVectorArray("_FactionRoadStyles",roadStyles);
            material.SetFloatArray("_FactionSmoothRoadOutline",smoothRoadOutline);
            material.SetVectorArray("_FactionRoadCompaction",roadCompaction);
            material.SetVectorArray("_FactionRoadDetails",roadDetails);
            material.SetVectorArray("_FactionLaneDetails",laneDetails);
            material.SetVectorArray("_FactionRoadTextureDirections",roadTextureDirections);
            material.SetVectorArray("_SurfacePaint",surfacePaint);
            material.SetVectorArray("_SurfaceAccents",surfaceAccents);
            material.SetVectorArray("_CenterPigment",centerPigment);
            material.SetVectorArray("_CenterStrip",centerStrip);
            material.SetVectorArray("_PaintSources",paintSources);
            material.SetVectorArray("_RoadRibbons",roadRibbons);
            material.SetFloatArray("_NeutralTerrainLayers",neutralLayers);
            material.SetFloat("_FactionTextureEdge",textures.width);
            material.SetTexture("_BorderCells",borders);material.SetVectorArray("_FactionEdgeStyles",edgeStyles);
            material.SetVector("_FactionBorderLayers",borderLayers);material.SetVectorArray("_PlayerFactions",playerFactions);
            material.SetVector("_ExtraFactionBorderLayers",extraBorderLayers);
            material.SetVector("_NeutralEdgeStyle",neutralEdgeStyle);material.SetFloat("_NeutralBorderLayer",neutralBorderLayer);
        }
        public CrownFactionTerrainTexture ResolveTexture(CrownTerrain type,CrownFaction? faction=null)
        {
            if(neutralDocument==null)
            {
                var text=ResourceApi.LoadTextAsset("CrownFactionTerrain_Neutral");
                if(text==null)throw new ArgumentException("Missing neutral terrain document");
                neutralDocument=JsonUtility.FromJson<CrownFactionTerrainDocument>(text.text);neutralDocument.Validate("Neutral");
            }
            return faction.HasValue?CrownFactionCsvData.Get(faction.Value).TerrainDocument.ResolveTexture(type,neutralDocument):neutralDocument.ResolveTexture(type);
        }
        private void SetBorderLayer(int faction,float layer)
        {
            if(faction<PackedFactionCount)borderLayers[faction]=layer;
            else extraBorderLayers[faction-PackedFactionCount]=layer;
        }
        private void BuildPalette()
        {
            var keys=SimplePool<List<string>>.Alloc();var sources=SimplePool<List<Texture2D>>.Alloc();
            try
            {
                keys.Clear();sources.Clear();for(int i=0;i<layers.Length;i++)
                {layers[i]=new Vector4(-1,-1,-1,-1);fieldScales[i]=Vector4.one;}
                foreach(CrownTerrain type in Enum.GetValues(typeof(CrownTerrain)))
                {
                    var entry=ResolveTexture(type);var sprite=ResourceApi.LoadSprite(entry.SpriteKey);
                    if(sprite==null)throw new ArgumentException("Missing neutral terrain texture: "+entry.SpriteKey);
                    neutralTextures[(int)type]=sprite.texture;
                    neutralLayers[(int)type]=-1;
                    if(type==CrownTerrain.Forest)continue;
                    int layer=keys.IndexOf(entry.SpriteKey);
                    if(layer<0){layer=keys.Count;keys.Add(entry.SpriteKey);sources.Add(sprite.texture);}
                    neutralLayers[(int)type]=layer;
                }
                for(int faction=0;faction<FactionCount;faction++)
                {
                    var style=CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument;
                    edgeStyles[faction]=new Vector4(style.BorderWidth,style.BorderOpacity,0,style.SnowCover);
                    meadowSuppression[faction]=style.SuppressMeadow || style.RoadStyle?.SandVerge>0?1:0;
                    roadStyles[faction]=style.RoadStyle?.Parameters??CrownFactionRoadStyle.DefaultParameters;
                    smoothRoadOutline[faction]=style.RoadStyle?.SmoothOutline==true?1:0;
                    roadCompaction[faction]=style.RoadStyle?.CompactionParameters??Vector4.zero;
                    roadDetails[faction]=style.RoadStyle?.SurfaceDetails??Vector4.zero;
                    laneDetails[faction]=style.RoadStyle?.LaneDetails??Vector4.zero;
                    roadTextureDirections[faction]=style.RoadStyle?.RoadTextureDirection??Vector4.zero;
                    if(!string.IsNullOrEmpty(style.BorderSpriteKey))
                    {
                        int borderLayer=keys.IndexOf(style.BorderSpriteKey);
                        if(borderLayer<0)
                        {
                            var border=ResourceApi.LoadSprite(style.BorderSpriteKey);
                            if(border==null)throw new ArgumentException("Missing border texture: "+style.BorderSpriteKey);
                            borderLayer=keys.Count;keys.Add(style.BorderSpriteKey);sources.Add(border.texture);
                        }
                        SetBorderLayer(faction,borderLayer);
                    }
                    foreach(var replacement in style.Textures)
                    {
                        var type=replacement.Type;
                        // Whole forest templates have a separate UV-aware composition layer.
                        if(type==CrownTerrain.Forest)continue;
                        int layer=keys.IndexOf(replacement.SpriteKey);
                        if(layer<0)
                        {
                            var sprite=ResourceApi.LoadSprite(replacement.SpriteKey);
                            if(sprite==null)throw new ArgumentException("Missing faction terrain texture: "+replacement.SpriteKey);
                            layer=keys.Count;keys.Add(replacement.SpriteKey);sources.Add(sprite.texture);
                        }
                        int row=(int)type+(faction/PackedFactionCount)*TerrainCount,channel=faction%PackedFactionCount;
                        var mapping=layers[row];mapping[channel]=layer;layers[row]=mapping;
                        var scale=fieldScales[row];scale[channel]=replacement.FieldScale;fieldScales[row]=scale;
                    }
                }
                var neutral=neutralDocument;
                roadStyles[FactionCount]=neutral.RoadStyle?.Parameters??CrownFactionRoadStyle.DefaultParameters;
                smoothRoadOutline[FactionCount]=neutral.RoadStyle?.SmoothOutline==true?1:0;
                roadCompaction[FactionCount]=neutral.RoadStyle?.CompactionParameters??Vector4.zero;
                roadDetails[FactionCount]=neutral.RoadStyle?.SurfaceDetails??Vector4.zero;
                laneDetails[FactionCount]=neutral.RoadStyle?.LaneDetails??Vector4.zero;
                roadTextureDirections[FactionCount]=neutral.RoadStyle?.RoadTextureDirection??Vector4.zero;
                meadowSuppression[FactionCount]=neutral.SuppressMeadow || roadDetails[FactionCount].x>0?1:0;
                neutralEdgeStyle=new Vector4(neutral.BorderWidth,neutral.BorderOpacity,0,neutral.SnowCover);
                neutralBorderLayer=-1;
                if(!string.IsNullOrEmpty(neutral.BorderSpriteKey))
                {
                    var border=ResourceApi.LoadSprite(neutral.BorderSpriteKey);
                    if(border==null)throw new ArgumentException("Missing neutral border texture: "+neutral.BorderSpriteKey);
                    neutralBorderLayer=keys.IndexOf(neutral.BorderSpriteKey);
                    if(neutralBorderLayer<0){neutralBorderLayer=keys.Count;keys.Add(neutral.BorderSpriteKey);sources.Add(border.texture);}
                }
                for(int faction=0;faction<edgeStyles.Length;faction++)
                    if(string.IsNullOrEmpty(CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument.BorderSpriteKey))
                    {
                        SetBorderLayer(faction,neutralBorderLayer);
                        edgeStyles[faction]=neutralEdgeStyle;
                    }
                for(int faction=0;faction<=FactionCount;faction++)
                {
                    var document=faction==FactionCount?neutral:CrownFactionCsvData.Get((CrownFaction)faction).TerrainDocument;
                    var paint=document.RoadStyle?.SurfacePaint;
                    if(paint==null)continue;
                    surfacePaint[faction]=new Vector4(paint.CenterStrength,paint.CenterChips,paint.RoadTextureRetention,paint.SlopeStrength);
                    surfaceAccents[faction]=new Vector4(paint.CoolCenter,paint.FineGravel,paint.TurfShoulderTint,paint.RoadsideSlope);
                    var tint=paint.CenterTint==Vector3.zero?Vector3.one:paint.CenterTint;
                    centerPigment[faction]=new Vector4(tint.x,tint.y,tint.z,paint.CenterRelief);
                    centerStrip[faction]=new Vector4(paint.CenterWidth,paint.CenterAlongScale>0?paint.CenterAlongScale:1,
                        paint.CenterAcrossScale>0?paint.CenterAcrossScale:1,paint.ShoulderScatter);
                    var road=document.ResolveTexture(CrownTerrain.Road,neutral);
                    var plain=document.ResolveTexture(CrownTerrain.Plain,neutral);
                    paintSources[faction]=new Vector4(keys.IndexOf(road.SpriteKey),road.FieldScale,keys.IndexOf(plain.SpriteKey),plain.FieldScale);
                    if(paint.RoadRibbonStrength<=0)continue;
                    int layer=keys.IndexOf(paint.RoadRibbonSpriteKey);
                    if(layer<0)
                    {
                        var sprite=ResourceApi.LoadSprite(paint.RoadRibbonSpriteKey);
                        if(sprite==null)throw new ArgumentException("Missing painted road ribbon: "+paint.RoadRibbonSpriteKey);
                        layer=keys.Count;keys.Add(paint.RoadRibbonSpriteKey);sources.Add(sprite.texture);
                    }
                    var ribbon=sources[layer];
                    roadRibbons[faction]=new Vector4(layer,1/paint.RoadRibbonLength,paint.RoadRibbonStrength,(float)ribbon.height/ribbon.width);
                }
                // One shared sampler for all overrides keeps the existing terrain shader within its sampler budget.
                int edge=4;foreach(var source in sources)edge=Math.Max(edge,Math.Max(source.width,source.height));
                textures=new Texture2DArray(edge,edge,Math.Max(1,sources.Count),TextureFormat.RGBA32,true,false)
                    {name="Crown faction terrain palette",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                textures.Apply(false,true);
                var descriptor=new RenderTextureDescriptor(edge,edge){graphicsFormat=textures.graphicsFormat,depthBufferBits=0,useMipMap=true,autoGenerateMips=false,msaaSamples=1};
                var target=RenderTexture.GetTemporary(descriptor);var active=RenderTexture.active;bool srgb=GL.sRGBWrite;
                try
                {
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    for(int layer=0;layer<sources.Count;layer++)
                    {
                        Graphics.Blit(sources[layer],target);target.GenerateMips();
                        for(int mip=0;mip<textures.mipmapCount;mip++)Graphics.CopyTexture(target,0,mip,textures,layer,mip);
                    }
                }
                finally{RenderTexture.active=active;GL.sRGBWrite=srgb;RenderTexture.ReleaseTemporary(target);}
            }
            catch{Destroy(textures);textures=null;throw;}
            finally{keys.CollectToPool();sources.CollectToPool();}
        }
        private static void Destroy(UnityEngine.Object value)
        {if(value==null)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){Destroy(tintTexture);Destroy(cells);Destroy(textures);Destroy(fromCells);Destroy(toCells);Destroy(borders);Destroy(fromBorders);Destroy(toBorders);cells=fromCells=toCells=borders=fromBorders=toBorders=null;textures=null;targetPixels=null;}
    }
}

