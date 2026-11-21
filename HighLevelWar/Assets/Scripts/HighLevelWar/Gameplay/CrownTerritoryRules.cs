using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownFactionInfluence
    {
        internal int[] Factions=Array.Empty<int>(),Prosperity=Array.Empty<int>();
        internal int[] BuildingOwners=Array.Empty<int>();
        public int[] PlayerCells {get;internal set;}=Array.Empty<int>();
        internal float[] PlayerWeights=Array.Empty<float>();
        internal readonly HashSet<int> DirtyCells=new();
        internal string TransitionBuildingId;
        public int[] Cells {get;internal set;}=Array.Empty<int>();
        public int Revision {get;internal set;}
        internal void CopyFrom(CrownFactionInfluence source)
        {
            if(Factions.Length!=source.Factions.Length){Factions=new int[source.Factions.Length];Prosperity=new int[Factions.Length];}
            if(Cells.Length!=source.Cells.Length)Cells=new int[source.Cells.Length];
            if(BuildingOwners.Length!=source.BuildingOwners.Length)BuildingOwners=new int[source.BuildingOwners.Length];
            if(PlayerCells.Length!=source.PlayerCells.Length)PlayerCells=new int[source.PlayerCells.Length];
            Array.Copy(source.BuildingOwners,BuildingOwners,BuildingOwners.Length);
            Array.Copy(source.PlayerCells,PlayerCells,PlayerCells.Length);
            if(PlayerWeights.Length!=source.PlayerWeights.Length)PlayerWeights=new float[source.PlayerWeights.Length];
            Array.Copy(source.PlayerWeights,PlayerWeights,PlayerWeights.Length);
            Array.Copy(source.Factions,Factions,Factions.Length);Array.Copy(source.Prosperity,Prosperity,Prosperity.Length);
            Array.Copy(source.Cells,Cells,Cells.Length);Revision=source.Revision;
            DirtyCells.Clear();DirtyCells.UnionWith(source.DirtyCells);
            TransitionBuildingId=source.TransitionBuildingId;
        }
    }
    /// <summary>Battle-owned player territory. Faction influence is a separate presentation projection.</summary>
    public sealed class CrownTerritoryState
    {
        internal int[] Owners=Array.Empty<int>();
        public readonly HashSet<int> DirtyCells=new();
        internal readonly List<(int Index,int PreviousOwner)> RecalculatedCells=new();
        public IReadOnlyList<int> CellOwners=>Owners;
        public int Width {get;internal set;}
        public int Height {get;internal set;}
        public int Revision {get;internal set;}
        public readonly ListenableVariable<int> Changed=new(0);
        internal readonly CrownFactionInfluence ActualInfluence=new();
        internal readonly List<CrownFactionInfluence> ObservedInfluence=new();
        public int OwnerAt(CrownCell cell)
        {
            if(cell.X<0 || cell.Y<0 || cell.X>=Width || cell.Y>=Height)throw new ArgumentOutOfRangeException(nameof(cell));
            return Owners[cell.Y*Width+cell.X];
        }
        public CrownFactionInfluence InfluenceFor(int observer,bool fog)
            =>fog && observer>=0 && observer<ObservedInfluence.Count?ObservedInfluence[observer]:ActualInfluence;
    }
    public static partial class CrownTerritoryRules
    {
        // Competitors are player slots. The optional continuous scores only drive presentation.
        public const int MaximumInfluenceDistance=7;
        public static void Fill(CrownMapDefinition map,IReadOnlyList<int> owners,IReadOnlyList<int> prosperity,int competitors,int[] result,IEnumerable<int> dirty=null,float[] presentationWeights=null)
        {
            if(owners.Count!=map.Buildings.Count || prosperity.Count!=owners.Count || result.Length!=map.Width*map.Height || competitors<0)
                throw new ArgumentException("Territory input dimensions differ");
            if(presentationWeights!=null && (competitors>CrownSetupRules.MaximumPlayers || presentationWeights.Length!=result.Length*(CrownSetupRules.MaximumPlayers+1)))
                throw new ArgumentException("Presentation influence dimensions differ");
            var totals=SimplePool<List<int>>.Alloc();var nearest=SimplePool<List<int>>.Alloc();
            try
            {
                totals.Clear();nearest.Clear();for(int i=0;i<=competitors;i++){totals.Add(0);nearest.Add(int.MaxValue);}
                if(dirty==null)
                    for(int index=0;index<result.Length;index++)Calculate(index);
                else foreach(int index in dirty)Calculate(index);
                void Calculate(int index)
                {
                    for(int p=0;p<=competitors;p++){totals[p]=0;nearest[p]=int.MaxValue;}
                    var cell=new CrownCell(index%map.Width,index/map.Width);
                    for(int i=0;i<owners.Count;i++)
                    {
                        int owner=owners[i];if(owner < -1 || owner>=competitors)continue;
                        int distance=CrownFactionTerrainRules.Distance(cell,map.Buildings[i]);
                        int radius=CrownFactionTerrainRules.Radius(map.Buildings[i],owner,prosperity[i]);if(distance>radius)continue;
                        if(owner==-1)owner=competitors;
                        totals[owner]=checked(totals[owner]+radius-distance+1);nearest[owner]=Math.Min(nearest[owner],distance);
                    }
                    int winner=-1,best=0,closest=int.MaxValue;
                    for(int p=0;p<=competitors;p++)if(totals[p]>best || totals[p]>0 && totals[p]==best && nearest[p]<closest)
                    {winner=p;best=totals[p];closest=nearest[p];}
                    result[index]=winner==competitors?-1:winner;
                    if(presentationWeights!=null)
                    {
                        int offset=index*(CrownSetupRules.MaximumPlayers+1);
                        for(int p=0;p<=CrownSetupRules.MaximumPlayers;p++)presentationWeights[offset+p]=0;
                        for(int p=0;p<=competitors;p++)
                        {
                            int channel=p==competitors?CrownSetupRules.MaximumPlayers:p;
                            // Keep tie-breaks continuous without changing the authoritative integer winner.
                            presentationWeights[offset+channel]=totals[p]>0?totals[p]+.01f/(1+nearest[p])+(competitors-p)*.00001f:0;
                        }
                        presentationWeights[offset+CrownSetupRules.MaximumPlayers]=Math.Max(.5f,presentationWeights[offset+CrownSetupRules.MaximumPlayers]);
                    }
                }
            }
            finally{totals.Clear();nearest.Clear();totals.CollectToPool();nearest.CollectToPool();}
        }
        public static void Refresh(CrownBattleState state,bool ownership=true)
        {
            var map=CrownBoardRules.Map(state);var territory=state.Territory??=new CrownTerritoryState();
            territory.Width=map.Width;territory.Height=map.Height;
            var owners=SimplePool<List<int>>.Alloc();var prosperity=SimplePool<List<int>>.Alloc();
            try
            {
                owners.Clear();prosperity.Clear();
                foreach(var definition in map.Buildings)
                {
                    var building=CrownBoardRules.Building(state,definition.Id);
                    owners.Add(building?.Owner??-1);prosperity.Add(building?.Prosperity??0);
                }
                if(ownership)
                {
                    if(territory.Owners.Length!=map.Width*map.Height)territory.Owners=new int[map.Width*map.Height];
                    Fill(map,owners,prosperity,state.Armies.Length,territory.Owners);territory.Revision++;
                    territory.DirtyCells.Clear();
                }
                RefreshInfluence(map,state,owners,prosperity,territory.ActualInfluence);
                while(territory.ObservedInfluence.Count<state.Intel.Length)territory.ObservedInfluence.Add(new CrownFactionInfluence());
                for(int p=0;p<state.Intel.Length;p++)
                    RefreshInfluence(map,state,state.Intel[p].BuildingOwners,state.Intel[p].Prosperity,territory.ObservedInfluence[p]);
            }
            finally{owners.Clear();prosperity.Clear();owners.CollectToPool();prosperity.CollectToPool();}
        }
        public static void MarkDirty(CrownBattleState state,CrownBuildingDefinition building)
        {
            if(state.Territory==null)return;
            MarkNearby(CrownBoardRules.Map(state),building,state.Territory.DirtyCells);
        }
        private static void MarkNearby(CrownMapDefinition map,CrownBuildingDefinition building,HashSet<int> dirty)
        {
            int left=building.Anchor.X,right=left,top=building.Anchor.Y,bottom=top;
            foreach(var member in building.Members)
            {left=Math.Min(left,member.X);right=Math.Max(right,member.X);top=Math.Min(top,member.Y);bottom=Math.Max(bottom,member.Y);}
            for(int y=Math.Max(0,top-MaximumInfluenceDistance);y<=Math.Min(map.Height-1,bottom+MaximumInfluenceDistance);y++)
                for(int x=Math.Max(0,left-MaximumInfluenceDistance);x<=Math.Min(map.Width-1,right+MaximumInfluenceDistance);x++)
                    if(CrownFactionTerrainRules.Distance(new CrownCell(x,y),building)<=MaximumInfluenceDistance)dirty.Add(y*map.Width+x);
        }
        /// <summary>Commit only the union of marked cells, or immediately commit one settlement's reach.</summary>
        public static bool FlushDirty(CrownBattleState state,CrownBuildingDefinition immediate=null)
        {
            var territory=state.Territory;if(territory==null)return false;
            var map=CrownBoardRules.Map(state);var region=SimplePool<HashSet<int>>.Alloc();
            var owners=SimplePool<List<int>>.Alloc();var prosperity=SimplePool<List<int>>.Alloc();
            try
            {
                region.Clear();owners.Clear();prosperity.Clear();
                if(immediate==null)region.UnionWith(territory.DirtyCells);else MarkNearby(map,immediate,region);
                territory.RecalculatedCells.Clear();
                foreach(int index in region)territory.RecalculatedCells.Add((index,territory.Owners[index]));
                foreach(var definition in map.Buildings)
                {var building=CrownBoardRules.Building(state,definition.Id);owners.Add(building?.Owner??-1);prosperity.Add(building?.Prosperity??0);}
                if(region.Count>0)
                {
                    Fill(map,owners,prosperity,state.Armies.Length,territory.Owners,region);
                    territory.DirtyCells.ExceptWith(region);territory.Revision++;
                }
                bool changed=UpdateInfluence(map,state,owners,prosperity,territory.ActualInfluence,immediate);
                for(int p=0;p<territory.ObservedInfluence.Count;p++)
                    changed|=UpdateInfluence(map,state,state.Intel[p].BuildingOwners,state.Intel[p].Prosperity,territory.ObservedInfluence[p],immediate);
                return region.Count>0 || changed;
            }
            finally{region.Clear();owners.Clear();prosperity.Clear();region.CollectToPool();owners.CollectToPool();prosperity.CollectToPool();}
        }
        private static bool UpdateInfluence(CrownMapDefinition map,CrownBattleState state,IReadOnlyList<int> owners,IReadOnlyList<int> prosperity,CrownFactionInfluence result,CrownBuildingDefinition immediate)
        {
            // Metadata is staged; committed cells remain untouched until their playback boundary.
            StageInfluence(map,state,owners,prosperity,result);
            var region=SimplePool<HashSet<int>>.Alloc();
            try
            {
                region.Clear();
                if(immediate==null)region.UnionWith(result.DirtyCells);
                else
                {MarkNearby(map,immediate,region);region.IntersectWith(result.DirtyCells);}
                if(region.Count==0)return false;
                Fill(map,result.BuildingOwners,result.Prosperity,state.Armies.Length,result.PlayerCells,region,result.PlayerWeights);
                foreach(int index in region)
                {int owner=result.PlayerCells[index];result.Cells[index]=owner<0?-1:(int)state.Armies[owner].Info.Faction;}
                result.DirtyCells.ExceptWith(region);
                result.TransitionBuildingId=immediate?.Id;result.Revision++;return true;
            }
            finally{region.Clear();region.CollectToPool();}
        }
        private static void StageInfluence(CrownMapDefinition map,CrownBattleState state,IReadOnlyList<int> owners,IReadOnlyList<int> prosperity,CrownFactionInfluence result)
        {
            for(int i=0;i<result.Factions.Length;i++)
            {
                int owner=i<owners.Count?owners[i]:-2;
                int faction=owner==-1?-1:owner>=0 && owner<state.Armies.Length?(int)state.Armies[owner].Info.Faction:-2;
                int points=i<prosperity.Count?prosperity[i]:0;
                if(result.Factions[i]==faction && result.Prosperity[i]==points && result.BuildingOwners[i]==owner)continue;
                result.BuildingOwners[i]=owner;result.Factions[i]=faction;result.Prosperity[i]=points;MarkNearby(map,map.Buildings[i],result.DirtyCells);
            }
        }
        public static void RefreshObserved(CrownBattleState state)
        {
            if(state.Territory==null)return;
            var map=CrownBoardRules.Map(state);
            for(int p=0;p<state.Territory.ObservedInfluence.Count;p++)
            {
                var result=state.Territory.ObservedInfluence[p];
                StageInfluence(map,state,state.Intel[p].BuildingOwners,state.Intel[p].Prosperity,result);
                // Sight-only movement updates remain responsive; settlement changes wait for playback.
                if(state.Territory.DirtyCells.Count==0)UpdateInfluence(map,state,state.Intel[p].BuildingOwners,state.Intel[p].Prosperity,result,null);
            }
        }
        private static void RefreshInfluence(CrownMapDefinition map,CrownBattleState state,IReadOnlyList<int> owners,IReadOnlyList<int> prosperity,CrownFactionInfluence result)
        {
            bool changed=result.Revision==0;
            if(result.Factions.Length!=map.Buildings.Count){result.Factions=new int[map.Buildings.Count];result.Prosperity=new int[map.Buildings.Count];changed=true;}
            if(result.Cells.Length!=map.Width*map.Height){result.Cells=new int[map.Width*map.Height];changed=true;}
            if(result.BuildingOwners.Length!=map.Buildings.Count){result.BuildingOwners=new int[map.Buildings.Count];changed=true;}
            if(result.PlayerCells.Length!=map.Width*map.Height){result.PlayerCells=new int[map.Width*map.Height];changed=true;}
            if(result.PlayerWeights.Length!=map.Width*map.Height*(CrownSetupRules.MaximumPlayers+1))
            {result.PlayerWeights=new float[map.Width*map.Height*(CrownSetupRules.MaximumPlayers+1)];changed=true;}
            for(int i=0;i<result.Factions.Length;i++)
            {
                int owner=i<owners.Count?owners[i]:-2;
                int faction=owner==-1?-1:owner>=0 && owner<state.Armies.Length?(int)state.Armies[owner].Info.Faction:-2;
                int points=i<prosperity.Count?prosperity[i]:0;
                if(result.Factions[i]!=faction || result.Prosperity[i]!=points || result.BuildingOwners[i]!=owner)
                {result.BuildingOwners[i]=owner;result.Factions[i]=faction;result.Prosperity[i]=points;changed=true;}
            }
            if(!changed)return;
            Fill(map,result.BuildingOwners,result.Prosperity,state.Armies.Length,result.PlayerCells,null,result.PlayerWeights);
            for(int index=0;index<result.Cells.Length;index++)
            {int owner=result.PlayerCells[index];result.Cells[index]=owner<0?-1:(int)state.Armies[owner].Info.Faction;}
            result.Revision++;result.DirtyCells.Clear();result.TransitionBuildingId=null;
        }
        public static void Capture(CrownBattleState source,CrownBattleState destination)
        {
            // Detached rule simulations have no Stage; capture their derived state at the snapshot boundary.
            if(source.Territory==null || source.TerritoryInitialized.Value==0)Refresh(source);
            CopyCommitted(source,destination);
        }
        public static void CopyCommitted(CrownBattleState source,CrownBattleState destination)
        {
            var from=source.Territory;var to=destination.Territory??=new CrownTerritoryState();
            to.Width=from.Width;to.Height=from.Height;
            if(to.Owners.Length!=from.Owners.Length)to.Owners=new int[from.Owners.Length];
            Array.Copy(from.Owners,to.Owners,from.Owners.Length);to.Revision=from.Revision;
            to.DirtyCells.Clear();to.DirtyCells.UnionWith(from.DirtyCells);
            to.ActualInfluence.CopyFrom(from.ActualInfluence);
            while(to.ObservedInfluence.Count<from.ObservedInfluence.Count)to.ObservedInfluence.Add(new CrownFactionInfluence());
            if(to.ObservedInfluence.Count>from.ObservedInfluence.Count)to.ObservedInfluence.RemoveRange(from.ObservedInfluence.Count,to.ObservedInfluence.Count-from.ObservedInfluence.Count);
            for(int p=0;p<from.ObservedInfluence.Count;p++)to.ObservedInfluence[p].CopyFrom(from.ObservedInfluence[p]);
        }
    }
}
