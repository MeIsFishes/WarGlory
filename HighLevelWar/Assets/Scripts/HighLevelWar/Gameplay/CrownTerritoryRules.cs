using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class CrownFactionInfluence
    {
        internal int[] Factions=Array.Empty<int>(),Prosperity=Array.Empty<int>();
        public int[] Cells {get;internal set;}=Array.Empty<int>();
        public int Revision {get;internal set;}
        internal void CopyFrom(CrownFactionInfluence source)
        {
            if(Factions.Length!=source.Factions.Length){Factions=new int[source.Factions.Length];Prosperity=new int[Factions.Length];}
            if(Cells.Length!=source.Cells.Length)Cells=new int[source.Cells.Length];
            Array.Copy(source.Factions,Factions,Factions.Length);Array.Copy(source.Prosperity,Prosperity,Prosperity.Length);
            Array.Copy(source.Cells,Cells,Cells.Length);Revision=source.Revision;
        }
    }
    /// <summary>Battle-owned player territory. Faction influence is a separate presentation projection.</summary>
    public sealed class CrownTerritoryState
    {
        internal int[] Owners=Array.Empty<int>();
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
    public static class CrownTerritoryRules
    {
        // Competitors are player slots for territory, or faction enum values for visual influence.
        public static void Fill(CrownMapDefinition map,IReadOnlyList<int> owners,IReadOnlyList<int> prosperity,int competitors,int[] result)
        {
            if(owners.Count!=map.Buildings.Count || prosperity.Count!=owners.Count || result.Length!=map.Width*map.Height || competitors<0)
                throw new ArgumentException("Territory input dimensions differ");
            var totals=SimplePool<List<int>>.Alloc();var nearest=SimplePool<List<int>>.Alloc();
            try
            {
                totals.Clear();nearest.Clear();for(int i=0;i<=competitors;i++){totals.Add(0);nearest.Add(int.MaxValue);}
                for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
                {
                    for(int p=0;p<=competitors;p++){totals[p]=0;nearest[p]=int.MaxValue;}
                    var cell=new CrownCell(x,y);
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
                    result[y*map.Width+x]=winner==competitors?-1:winner;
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
                }
                RefreshInfluence(map,state,owners,prosperity,territory.ActualInfluence);
                while(territory.ObservedInfluence.Count<state.Intel.Length)territory.ObservedInfluence.Add(new CrownFactionInfluence());
                for(int p=0;p<state.Intel.Length;p++)
                    RefreshInfluence(map,state,state.Intel[p].BuildingOwners,state.Intel[p].Prosperity,territory.ObservedInfluence[p]);
            }
            finally{owners.Clear();prosperity.Clear();owners.CollectToPool();prosperity.CollectToPool();}
        }
        private static void RefreshInfluence(CrownMapDefinition map,CrownBattleState state,IReadOnlyList<int> owners,IReadOnlyList<int> prosperity,CrownFactionInfluence result)
        {
            bool changed=result.Revision==0;
            if(result.Factions.Length!=map.Buildings.Count){result.Factions=new int[map.Buildings.Count];result.Prosperity=new int[map.Buildings.Count];changed=true;}
            if(result.Cells.Length!=map.Width*map.Height){result.Cells=new int[map.Width*map.Height];changed=true;}
            for(int i=0;i<result.Factions.Length;i++)
            {
                int owner=i<owners.Count?owners[i]:-2;
                int faction=owner==-1?-1:owner>=0 && owner<state.Armies.Length?(int)state.Armies[owner].Info.Faction:-2;
                int points=i<prosperity.Count?prosperity[i]:0;
                if(result.Factions[i]!=faction || result.Prosperity[i]!=points){result.Factions[i]=faction;result.Prosperity[i]=points;changed=true;}
            }
            if(!changed)return;
            CrownFactionTerrainRules.Fill(map,result.Factions,result.Prosperity,result.Cells);result.Revision++;
        }
        public static void Capture(CrownBattleState source,CrownBattleState destination)
        {
            // Detached rule simulations have no Stage; capture their derived state at the snapshot boundary.
            if(source.Territory==null || source.TerritoryInitialized.Value==0)Refresh(source);
            var from=source.Territory;var to=destination.Territory??=new CrownTerritoryState();
            to.Width=from.Width;to.Height=from.Height;
            if(to.Owners.Length!=from.Owners.Length)to.Owners=new int[from.Owners.Length];
            Array.Copy(from.Owners,to.Owners,from.Owners.Length);to.Revision=from.Revision;
            to.ActualInfluence.CopyFrom(from.ActualInfluence);
            while(to.ObservedInfluence.Count<from.ObservedInfluence.Count)to.ObservedInfluence.Add(new CrownFactionInfluence());
            if(to.ObservedInfluence.Count>from.ObservedInfluence.Count)to.ObservedInfluence.RemoveRange(from.ObservedInfluence.Count,to.ObservedInfluence.Count-from.ObservedInfluence.Count);
            for(int p=0;p<from.ObservedInfluence.Count;p++)to.ObservedInfluence[p].CopyFrom(from.ObservedInfluence[p]);
        }
    }
}
