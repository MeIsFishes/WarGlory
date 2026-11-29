using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Disposable, checksummed snapshots. Increment LogicVersion when derived map algorithms change.</summary>
    public static class CrownMapCacheStorage
    {
        public const int LogicVersion=4;
        private const uint Magic=0x43524E56;
        private const int MaximumFileBytes=512*1024*1024;
        public static string DirectoryFor(CrownMapDefinition map,string root=null)
            =>DirectoryForContent(ContentFingerprint(map),root);
        public static string ContentFingerprint(CrownMapDefinition map)
        {
            if(map==null)throw new ArgumentNullException(nameof(map));
            // Normalize a detached snapshot; never temporarily mutate a live map/asset.
            // Map IDs are lookup metadata and are not required for cache identity.
            var snapshot=JsonUtility.FromJson<CrownMapDefinition>(JsonUtility.ToJson(map));
            snapshot.Id="";
            return Hash(JsonUtility.ToJson(snapshot));
        }
        internal static string DirectoryForContent(string fingerprint,string root=null)
            =>Path.Combine(root??Path.Combine(CrownUserFiles.Root,"Cache","Maps"),fingerprint);
        public static string Hash(string value)=>Hash(Encoding.UTF8.GetBytes(value));
        internal static string Hash(byte[] value)
        {using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(value)).Replace("-","").ToLowerInvariant();}
        internal static bool Recoverable(Exception error)=>error is InvalidDataException || error is IOException || error is UnauthorizedAccessException || error is ArgumentException || error is OverflowException;
        internal static byte[] Read(string directory,string kind,string key)
        {
            try
            {
                string path=Path.Combine(directory,kind+".bin");var file=new FileInfo(path);
                if(!file.Exists || file.Length<64 || file.Length>MaximumFileBytes)return null;
                using var stream=File.OpenRead(path);using var reader=new BinaryReader(stream,Encoding.UTF8);
                if(reader.ReadUInt32()!=Magic || reader.ReadInt32()!=LogicVersion || reader.ReadString()!=kind || reader.ReadString()!=key)return null;
                int count=reader.ReadInt32();string hash=reader.ReadString();
                if(count<0 || count>MaximumFileBytes || stream.Length-stream.Position!=count)return null;
                var bytes=reader.ReadBytes(count);return Hash(bytes)==hash?bytes:null;
            }
            catch(Exception error) when(Recoverable(error)){return null;}
        }
        internal static bool Write(string directory,string kind,string key,Action<BinaryWriter> write)
        {
            string temporary=null;
            try
            {
                using var memory=new MemoryStream();using(var payload=new BinaryWriter(memory,Encoding.UTF8,true))write(payload);
                if(memory.Length>MaximumFileBytes-256)return false;
                var bytes=memory.ToArray();string path=Path.Combine(directory,kind+".bin");
                FileApi.CreateAbsoluteDirectory(path);temporary=Path.Combine(directory,Guid.NewGuid().ToString("N")+".tmp");
                using(var stream=File.Create(temporary))using(var writer=new BinaryWriter(stream,Encoding.UTF8))
                {writer.Write(Magic);writer.Write(LogicVersion);writer.Write(kind);writer.Write(key);writer.Write(bytes.Length);writer.Write(Hash(bytes));writer.Write(bytes);}
                if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
                return true;
            }
            catch(Exception error) when(Recoverable(error)){return false;}
            finally
            {
                try{if(temporary!=null && File.Exists(temporary))File.Delete(temporary);}
                catch(Exception error) when(Recoverable(error)){}
            }
        }
        internal static void WriteArray(BinaryWriter writer,int[] values)
        {writer.Write(values.Length);foreach(int value in values)writer.Write(value);}
        internal static int[] ReadArray(BinaryReader reader,int expected)
        {
            if(reader.ReadInt32()!=expected || (long)expected*4>reader.BaseStream.Length-reader.BaseStream.Position)throw new InvalidDataException("Map cache array size");
            var result=new int[expected];for(int i=0;i<expected;i++)result[i]=reader.ReadInt32();return result;
        }
        internal static int ReadCount(BinaryReader reader,int maximum)
        {int count=reader.ReadInt32();if(count<0 || count>maximum)throw new InvalidDataException("Map cache count");return count;}
    }
}
