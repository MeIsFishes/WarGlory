using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    public sealed partial class CrownNavigationCache
    {
        private bool dirty;
        private string storageRoot;
        private bool persistent;
        public string CacheDirectory {get;private set;}
        public string ContentKey {get;private set;}
        public bool LoadedFromDisk {get;private set;}
        public int DiskWriteCount {get;private set;}

        public static CrownNavigationCache Prepare(CrownBattleState state,string cacheRoot=null)
        {
            // Called once from map loading, before initial deployment can query navigation.
            // Ordinary For() calls and simulations never opt themselves into filesystem work.
            var navigation=state.Navigation??=new CrownNavigationCache();
            navigation.persistent=true;navigation.storageRoot=cacheRoot;
            navigation.Ensure(CrownBoardRules.Map(state),state.Revision,true);
            if(navigation.CacheDirectory==null)
            {string content=CrownMapCacheStorage.ContentFingerprint(navigation.map);navigation.CacheDirectory=CrownMapCacheStorage.DirectoryForContent(content,cacheRoot);navigation.ContentKey=Fingerprint(content);navigation.dirty=true;}
            navigation.Save();return navigation;
        }
        private static string Fingerprint(string mapContent)
        {
            using var stream=new MemoryStream();using(var writer=new BinaryWriter(stream,Encoding.UTF8,true))
            {
                writer.Write(CrownMapCacheStorage.LogicVersion);writer.Write(mapContent);
                foreach(CrownTerrain value in Enum.GetValues(typeof(CrownTerrain)))
                    for(int movement=0;movement<TerrainProfileCount;movement++)writer.Write(CrownBoardRules.Cost(value,(CrownMovement)movement));
            }
            return CrownMapCacheStorage.Hash(stream.ToArray());
        }
        private bool TryRestore(CrownMapDefinition source)
        {
            if(!persistent)return false;
            string content=CrownMapCacheStorage.ContentFingerprint(source);
            CacheDirectory=CrownMapCacheStorage.DirectoryForContent(content,storageRoot);ContentKey=Fingerprint(content);
            var bytes=CrownMapCacheStorage.Read(CacheDirectory,"navigation",ContentKey);if(bytes==null)return false;
            try
            {
                using var stream=new MemoryStream(bytes,false);using var reader=new BinaryReader(stream,Encoding.UTF8);
                int w=reader.ReadInt32(),h=reader.ReadInt32();if(w!=source.Width || h!=source.Height)return false;
                int count=checked(w*h);var restored=new CrownMapRuntimeInfo{Width=w,Height=h,Cells=new CrownCellRuntimeInfo[count]};
                for(int i=0;i<count;i++)
                {
                    var terrainType=(CrownTerrain)reader.ReadInt32();int settlement=reader.ReadInt32();
                    if(!Enum.IsDefined(typeof(CrownTerrain),terrainType) || settlement<-1 || settlement>=source.Buildings.Count)throw new InvalidDataException("Cell cache");
                    int x=i%w,y=i/w;
                    restored.Cells[i]=new CrownCellRuntimeInfo{Position=new CrownCell(x,y),Terrain=terrainType,SettlementIndex=settlement,
                        Right=x+1<w?i+1:-1,Left=x>0?i-1:-1,Down=y+1<h?i+w:-1,Up=y>0?i-w:-1};
                    int order=reader.ReadInt32(),nearbyCount=CrownMapCacheStorage.ReadCount(reader,15);
                    if(order!=CrownSpriteOrder.UnitCell(x,y,w))throw new InvalidDataException("Cell drawing order");
                    var nearby=nearbyCount==0?Array.Empty<int>():new int[nearbyCount];
                    for(int n=0;n<nearbyCount;n++)
                    {nearby[n]=reader.ReadInt32();if(nearby[n]<0 || nearby[n]>=source.Buildings.Count)throw new InvalidDataException("Cell occluder");}
                    restored.Cells[i].DrawOrder=order;restored.Cells[i].OcclusionSettlements=nearby;
                }
                int layerCount=CrownMapCacheStorage.ReadCount(reader,TerrainProfileCount+1);if(layerCount!=TerrainProfileCount+1)return false;
                for(int i=0;i<layerCount;i++)
                {
                    var layer=new CrownCellNavigationLayer{MaximumCost=reader.ReadInt32()};
                    if(layer.MaximumCost<1)throw new InvalidDataException("Movement layer");
                    layer.Costs=CrownMapCacheStorage.ReadArray(reader,count);layer.NearestAvailable=CrownMapCacheStorage.ReadArray(reader,count);layer.Regions=CrownMapCacheStorage.ReadArray(reader,count);
                    for(int c=0;c<count;c++)
                    {
                        int near=layer.NearestAvailable[c],cost=layer.Costs[c],region=layer.Regions[c];
                        if(cost<-1 || cost>layer.MaximumCost || near<-1 || near>=count || near>=0 && layer.Costs[near]<0 ||
                            cost>=0 && (near!=c || region<0 || region>=count) || cost<0 && region!=-1)throw new InvalidDataException("Cell layer entry");
                    }
                    int armyCount=CrownMapCacheStorage.ReadCount(reader,64);
                    for(int a=0;a<armyCount;a++){int multiplier=reader.ReadInt32();if(multiplier<1)throw new InvalidDataException("Army multiplier");layer.ArmyCosts9.Add(multiplier,CrownMapCacheStorage.ReadArray(reader,count));}
                    restored.MovementLayers.Add(layer);
                }
                if(CrownMapCacheStorage.ReadCount(reader,source.Buildings.Count)!=source.Buildings.Count)return false;
                for(int b=0;b<source.Buildings.Count;b++)
                {
                    var definition=source.Buildings[b];string id=reader.ReadString();if(id!=definition.Id)return false;
                    var site=new CrownSettlementNavigationInfo{Id=id,Cells=new CrownCell[definition.Members.Count+1]};site.Cells[0]=definition.Anchor;definition.Members.CopyTo(site.Cells,1);
                    if(reader.ReadBoolean())
                    {
                        site.GField=CrownMapCacheStorage.ReadArray(reader,count);
                        foreach(int value in site.GField)if(value<0)throw new InvalidDataException("Negative G");
                    }
                    if(reader.ReadBoolean())
                    {
                        if(site.GField==null)throw new InvalidDataException("Missing G field");
                        var row=new CrownSettlementConnections{Distances=CrownMapCacheStorage.ReadArray(reader,source.Buildings.Count),Order=CrownMapCacheStorage.ReadArray(reader,source.Buildings.Count)};
                        var seen=new HashSet<int>();foreach(int index in row.Order)if(index<0 || index>=source.Buildings.Count || !seen.Add(index))throw new InvalidDataException("Connection order");
                        foreach(int value in row.Distances)if(value<0)throw new InvalidDataException("Connection G");site.Connections=row;
                    }
                    restored.Settlements.Add(site);
                }
                if(stream.Position!=stream.Length)return false;
                MapInfo=restored;map=source;width=w;height=h;
                terrain.Clear();foreach(var placement in source.Terrain)terrain.Add(placement==null?(false,default,default):(true,placement.Cell,placement.Terrain));
                for(int i=0;i<count;i++)MapInfo.Cells[i].NearestLandIndex=layers[(int)CrownMovement.Foot].NearestAvailable[i];
                dirty=false;LoadedFromDisk=true;return true;
            }
            catch(Exception error) when(CrownMapCacheStorage.Recoverable(error)){return false;}
        }
        public void Save()
        {
            if(!persistent || !dirty || MapInfo==null || ContentKey==null)return;
            if(CrownMapCacheStorage.Write(CacheDirectory,"navigation",ContentKey,writer=>
            {
                writer.Write(width);writer.Write(height);
                foreach(var cell in MapInfo.Cells)
                {
                    writer.Write((int)cell.Terrain);writer.Write(cell.SettlementIndex);writer.Write(cell.DrawOrder);
                    writer.Write(cell.OcclusionSettlements.Length);foreach(int index in cell.OcclusionSettlements)writer.Write(index);
                }
                writer.Write(layers.Count);
                foreach(var layer in layers)
                {
                    writer.Write(layer.MaximumCost);
                    CrownMapCacheStorage.WriteArray(writer,layer.Costs);CrownMapCacheStorage.WriteArray(writer,layer.NearestAvailable);CrownMapCacheStorage.WriteArray(writer,layer.Regions);
                    writer.Write(layer.ArmyCosts9.Count);foreach(var entry in layer.ArmyCosts9){writer.Write(entry.Key);CrownMapCacheStorage.WriteArray(writer,entry.Value);}
                }
                writer.Write(buildings.Count);
                foreach(var site in buildings)
                {
                    writer.Write(site.Id);writer.Write(site.GField!=null);if(site.GField!=null)CrownMapCacheStorage.WriteArray(writer,site.GField);
                    writer.Write(site.Connections!=null);if(site.Connections!=null){CrownMapCacheStorage.WriteArray(writer,site.Connections.Distances);CrownMapCacheStorage.WriteArray(writer,site.Connections.Order);}
                }
            })){dirty=false;DiskWriteCount++;}
        }
    }
}
