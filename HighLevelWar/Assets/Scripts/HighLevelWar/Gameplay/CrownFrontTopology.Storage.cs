using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HighLevelWar
{
    public sealed partial class CrownFrontTopology
    {
        private static string SnapshotKey(CrownNavigationCache navigation,CrownFrontTopology topology,int radius)
        {
            if(navigation.ContentKey==null)return null;
            using var memory=new MemoryStream();using(var writer=new BinaryWriter(memory,Encoding.UTF8,true))
            {
                writer.Write(navigation.ContentKey);writer.Write(radius);writer.Write(topology.UseArmyAverageCosts);writer.Write(topology.ArmyBlockedCostMultiplier);
                foreach(var site in navigation.MapInfo.Settlements){writer.Write(site.Id);writer.Write(topology.UpgradePotential[site.Id]);}
            }
            return CrownMapCacheStorage.Hash(memory.ToArray());
        }
        private static CrownFrontTopology ReadSnapshot(CrownNavigationCache navigation,CrownFrontTopology template,string key,CrownMapDefinition map)
        {
            if(key==null)return null;
            var bytes=CrownMapCacheStorage.Read(navigation.CacheDirectory,"front-topology",key);if(bytes==null)return null;
            try
            {
                var sites=new HashSet<string>();foreach(var b in map.Buildings)sites.Add(b.Id);
                var result=new CrownFrontTopology{UseArmyAverageCosts=template.UseArmyAverageCosts,ArmyBlockedCostMultiplier=template.ArmyBlockedCostMultiplier,LoadedFromDisk=true};
                foreach(var entry in template.UpgradePotential)result.UpgradePotential.Add(entry.Key,entry.Value);
                using var stream=new MemoryStream(bytes,false);using var reader=new BinaryReader(stream,Encoding.UTF8);
                int expected=checked(sites.Count*Math.Max(0,sites.Count-1));
                if(CrownMapCacheStorage.ReadCount(reader,expected)!=expected)return null;
                for(int i=0;i<expected;i++)
                {
                    var connection=new Connection{Source=reader.ReadString(),Target=reader.ReadString(),Cost=reader.ReadInt64(),ArmyCost9=reader.ReadInt64()};
                    if(!sites.Contains(connection.Source) || !sites.Contains(connection.Target) || connection.Source==connection.Target || connection.Cost<0 || connection.ArmyCost9<0)throw new InvalidDataException("Topology connection");
                    bool hasPath=reader.ReadBoolean();
                    if(hasPath)
                    {
                        int count=CrownMapCacheStorage.ReadCount(reader,checked(map.Width*map.Height));connection.Cells=new List<CrownCell>(count);
                        for(int c=0;c<count;c++)
                        {
                            var cell=new CrownCell(reader.ReadInt32(),reader.ReadInt32());
                            if(!map.InBounds(cell) || c>0 && cell.Distance(connection.Cells[c-1])!=1)throw new InvalidDataException("Topology path");connection.Cells.Add(cell);
                        }
                        if(count==0)throw new InvalidDataException("Empty topology path");result.PathCells+=count;
                    }
                    else if(connection.Cost!=long.MaxValue || connection.ArmyCost9!=long.MaxValue)throw new InvalidDataException("Disconnected G");
                    int contacts=CrownMapCacheStorage.ReadCount(reader,sites.Count);var unique=new HashSet<string>();
                    for(int c=0;c<contacts;c++)
                    {string contact=reader.ReadString();if(!sites.Contains(contact) || !unique.Add(contact))throw new InvalidDataException("Topology contact");connection.Contacts.Add(contact);}
                    if(hasPath && (contacts<2 || connection.Contacts[0]!=connection.Source || connection.Contacts[contacts-1]!=connection.Target))throw new InvalidDataException("Topology contact endpoints");
                    result.Pairs.Add((connection.Source,connection.Target),connection);
                    for(int c=1;c<contacts;c++)
                    {
                        var pair=connection.Contacts[c-1];
                        if(!result.Neighbors.TryGetValue(pair,out var neighbors))result.Neighbors[pair]=neighbors=new HashSet<string>();
                        neighbors.Add(connection.Contacts[c]);
                    }
                }
                if(stream.Position!=stream.Length)return null;result.Ready=true;return result;
            }
            catch(Exception error) when(CrownMapCacheStorage.Recoverable(error)){return null;}
        }
        private static void WriteSnapshot(CrownNavigationCache navigation,CrownFrontTopology topology,string key)
        {
            if(key==null)return;
            CrownMapCacheStorage.Write(navigation.CacheDirectory,"front-topology",key,writer=>
            {
                writer.Write(topology.Pairs.Count);
                foreach(var connection in topology.Pairs.Values)
                {
                    writer.Write(connection.Source);writer.Write(connection.Target);writer.Write(connection.Cost);writer.Write(connection.ArmyCost9);
                    writer.Write(connection.Cells!=null);
                    if(connection.Cells!=null){writer.Write(connection.Cells.Count);foreach(var cell in connection.Cells){writer.Write(cell.X);writer.Write(cell.Y);}}
                    writer.Write(connection.Contacts.Count);foreach(string contact in connection.Contacts)writer.Write(contact);
                }
            });
        }
    }
}
