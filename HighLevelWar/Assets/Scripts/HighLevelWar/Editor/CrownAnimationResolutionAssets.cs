using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BbxCommon;
using UnityEditor;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace HighLevelWar.Editor
{
    /// <summary>Offline derivative export; runtime resources still use the existing ResourceApi.</summary>
    public static class CrownAnimationResolutionAssets
    {
        public const string AnimationFolder="Assets/Resources/Crown/Data/Animations/";
        public const string SourceRoot="ArtSources/Animations/";
        public const string GeneralSourceRoot="ArtSources/General/Originals/";
        public const string ManifestPath=SourceRoot+"manifest.json";
        private const string ProgressPath="AutoDoc/Temp/2026-10-25-AnimationResolution-Progress.json";
        [Serializable] public sealed class Entry
        {
            public string Key,RuntimePath,SourcePath,SourceHash,OutputHash,OutputSourceHash,OutputGrassHash,Guid,PreserveReason;
            public int SourceWidth,SourceHeight,Width,Height;
            public float RequiredLongEdge;
            public long SourceBytes,OutputBytes;
            public bool Complete;
        }
        [Serializable] public sealed class Manifest
        {
            public int Version=1;
            public int ReferenceWidth=1920,ReferenceHeight=1080;
            public float MaximumZoom=CrownMapZoom.Maximum;
            public List<Entry> Entries=new();
            public List<CanvasTransform> CanvasTransforms=new();
        }
        [Serializable] public sealed class CanvasTransform
        {
            public string Guid;
            public float Scale=1;
            public Vector2 OffsetUv;
            public float Padding;
            public bool Pending;
            public float RasterExtent=>1+2*Padding;
        }
        private static Manifest manifest;
        private static List<Entry> exportEntries;
        private static int next;
        private static int lastSaved;
        private static bool running;
        private static Material downsample;
        private static Dictionary<string,string> sourceFiles;
        private static Dictionary<string,GrassRegions> grassRegions;
        [Serializable] private sealed class GrassRegion { public Rect Uv;public Vector2 Feather; }
        [Serializable] private sealed class GrassRegions { public List<GrassRegion> Regions=new(); }
        [Serializable] private sealed class GroundAnnotation
        {
            public int Version=1,Width,Height;
            public string SpriteKey,SourceHash,RecipeHash;
        }

        public static string AssetPath(string id)
        {
            string path=AnimationFolder+id+".asset";
            return File.Exists(path)?path:AnimationFolder+"CrownAnimation_"+id.Replace('-','_')+".asset";
        }
        public static string SourcePath(string key)
        {
            string original=FindOriginal(key);
            if(original!=null)
            {
                if(!File.Exists(original))throw new FileNotFoundException("Known animation original is missing",original);
                return original;
            }
            return RuntimePath(key);
        }
        public static string RuntimePath(string key)
        {
            var path=AssetDatabase.FindAssets(key+" t:Texture2D",new[]{"Assets/Resources/Crown"})
                .Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==key).OrderBy(p=>p,StringComparer.Ordinal).FirstOrDefault();
            return path??throw new FileNotFoundException("Missing runtime sprite: "+key);
        }
        public static void ImportSprite(string path)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            CaptureOriginal(path);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Missing PNG importer: "+path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;
            importer.alphaIsTransparency=true;
            if(!path.StartsWith("Assets/Resources/Crown/Art/Terrain/",StringComparison.Ordinal))
            {importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;}
            importer.npotScale=TextureImporterNPOTScale.None;importer.isReadable=false;importer.wrapMode=TextureWrapMode.Clamp;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Center;
            settings.spritePivot=Vector2.one*.5f;settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            ConfigureUnitSampling(importer);ConfigureSettlementSampling(importer);CrownTerrainAssets.ConfigureTerrainSampling(importer);importer.SaveAndReimport();
        }
        public static void ConfigureUnitSampling(TextureImporter importer)
        {
            if(!importer.assetPath.StartsWith("Assets/Resources/Crown/Art/Units/",StringComparison.Ordinal))return;
            importer.mipmapEnabled=true;importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            importer.mipMapBias=-.5f;importer.filterMode=FilterMode.Trilinear;
        }

        /// <summary>Records explicitly imported, unscaled shared sprites without re-exporting unrelated animations.</summary>
        public static string RecordFullResolutionImports(string[] paths)
        {
            if(running || EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Idle Edit Mode required");
            if(paths==null || paths.Length==0)throw new ArgumentException("Imported PNG paths required");
            var data=ReadManifest();var pending=new List<Entry>();
            foreach(string path in paths.Select(p=>p?.Replace('\\','/')).Distinct(StringComparer.Ordinal))
            {
                if(string.IsNullOrEmpty(path) || !path.StartsWith("Assets/Resources/Crown/",StringComparison.Ordinal) || path.Contains("..") ||
                    !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Invalid imported PNG path: "+path);
                string original=data.Entries.FirstOrDefault(e=>e.RuntimePath==path)?.SourcePath??OriginalPath(path);
                if(!File.Exists(original) || Hash(path)!=Hash(original))
                    throw new InvalidOperationException("ImportSprite must capture the complete source first: "+path);
                var size=ReadSize(path);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                string guid=AssetDatabase.AssetPathToGUID(path);
                if(texture==null || string.IsNullOrEmpty(guid) || texture.width!=size.x || texture.height!=size.y)
                    throw new InvalidOperationException("Imported texture must retain full source dimensions: "+path);
                string hash=Hash(path);
                pending.Add(new Entry{Key=Path.GetFileNameWithoutExtension(path),RuntimePath=path,SourcePath=original,
                    SourceHash=hash,OutputHash=hash,OutputSourceHash=hash,Guid=guid,SourceWidth=size.x,SourceHeight=size.y,
                    Width=size.x,Height=size.y,SourceBytes=new FileInfo(original).Length,OutputBytes=new FileInfo(path).Length,
                    Complete=true,PreserveReason="Explicit full-resolution shared sprite import"});
            }
            foreach(var entry in pending)
            {
                data.Entries.RemoveAll(e=>e.RuntimePath.Replace('\\','/')==entry.RuntimePath);data.Entries.Add(entry);
                var transform=data.CanvasTransforms.Find(t=>t.Guid==entry.Guid);
                if(transform!=null)transform.Pending=true;
            }
            data.Entries.Sort((a,b)=>StringComparer.Ordinal.Compare(a.RuntimePath,b.RuntimePath));
            manifest=data;sourceFiles=null;Save();
            return "Recorded "+pending.Count+" full-resolution imports; unrelated entries preserved";
        }
        public static void ConfigureSettlementSampling(TextureImporter importer)
        {
            const string art="Assets/Resources/Crown/Art/";
            bool model=importer.assetPath.StartsWith(art+"Buildings/Crown_Settlement_",StringComparison.Ordinal)||importer.assetPath.StartsWith(art+"Buildings/SettlementFactions/",StringComparison.Ordinal);
            if(!model && !importer.assetPath.StartsWith(art+"Effects/Crown_Settlement_",StringComparison.Ordinal))return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=100;importer.spriteBorder=Vector4.zero;importer.alphaIsTransparency=true;
            importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Center;
            settings.spritePivot=Vector2.one*.5f;settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.mipmapEnabled=model;importer.filterMode=model?FilterMode.Trilinear:FilterMode.Bilinear;
        }

        /// <summary>Removes only explicit, already-deleted source/runtime pairs from the derived export record.</summary>
        public static string ForgetRemovedSprites(string[] paths)
        {
            if(running || EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Idle Edit Mode required");
            if(paths==null || paths.Length==0)throw new ArgumentException("Removed PNG paths required");
            var data=ReadManifest();var removed=new HashSet<string>(StringComparer.Ordinal);
            foreach(string path in paths.Select(p=>p?.Replace('\\','/')))
            {
                if(string.IsNullOrEmpty(path) || !path.StartsWith("Assets/Resources/Crown/",StringComparison.Ordinal) ||
                    path.Contains("..") || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Invalid removed PNG path: "+path);
                string original=data.Entries.FirstOrDefault(e=>e.RuntimePath==path)?.SourcePath??OriginalPath(path);
                if(File.Exists(path) || File.Exists(original))
                    throw new InvalidOperationException("Source and runtime must both be removed first: "+path);
                removed.Add(path);
            }
            var removedGuids=data.Entries.Where(e=>removed.Contains(e.RuntimePath.Replace('\\','/'))).Select(e=>e.Guid).ToHashSet();
            int count=data.Entries.RemoveAll(e=>removed.Contains(e.RuntimePath.Replace('\\','/')));
            data.CanvasTransforms.RemoveAll(t=>removedGuids.Contains(t.Guid));
            manifest=data;sourceFiles=null;Save();return "Forgot "+count+" removed sprite records";
        }

        /// <summary>Renames registered PNG pairs without recapturing a derivative or changing its pixels/GUID.</summary>
        public static string RenameSprites(IReadOnlyDictionary<string,string> renames)
        {
            if(running || EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Idle Edit Mode required");
            if(renames==null || renames.Count==0)throw new ArgumentException("Sprite key renames required");
            var data=ReadManifest();
            var targets=new HashSet<string>(StringComparer.Ordinal);
            var plans=new List<(Entry entry,string oldKey,string oldRuntime,string oldSource,string key,string runtime,string source)>();
            foreach(var pair in renames)
            {
                if(string.IsNullOrWhiteSpace(pair.Value) || pair.Value.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                    pair.Value.Contains('/') || pair.Value.Contains('\\') || pair.Value.Contains("..") || !targets.Add(pair.Value))
                    throw new ArgumentException("Unique filename-safe sprite keys required");
                var entry=data.Entries.SingleOrDefault(e=>e.Key==pair.Key)??throw new ArgumentException("Unregistered sprite: "+pair.Key);
                if(pair.Key==pair.Value)continue;
                if(data.Entries.Any(e=>e.Key==pair.Value))throw new IOException("Sprite key already exists: "+pair.Value);
                string runtime=Path.GetDirectoryName(entry.RuntimePath).Replace('\\','/')+"/"+pair.Value+".png";
                string source=Path.GetDirectoryName(entry.SourcePath).Replace('\\','/')+"/"+pair.Value+".png";
                if(!entry.RuntimePath.StartsWith("Assets/Resources/Crown/",StringComparison.Ordinal) ||
                    !entry.SourcePath.StartsWith("ArtSources/",StringComparison.Ordinal) || entry.SourcePath.Contains("..") ||
                    !entry.RuntimePath.EndsWith(".png",StringComparison.OrdinalIgnoreCase) ||
                    File.Exists(runtime) || File.Exists(source) || File.Exists(runtime+".meta") ||
                    !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(runtime,AssetPathToGUIDOptions.OnlyExistingAssets)))
                    throw new IOException("Invalid or occupied sprite rename target: "+runtime);
                if(!entry.Complete || !File.Exists(entry.SourcePath) || !File.Exists(entry.RuntimePath) ||
                    Hash(entry.SourcePath)!=entry.SourceHash || Hash(entry.RuntimePath)!=entry.OutputHash ||
                    AssetDatabase.AssetPathToGUID(entry.RuntimePath)!=entry.Guid)
                    throw new IOException("Verify current source/runtime binding before renaming: "+entry.Key);
                plans.Add((entry,pair.Key,entry.RuntimePath,entry.SourcePath,pair.Value,runtime,source));
            }
            var moved=new List<(Entry entry,string oldKey,string oldRuntime,string oldSource,string key,string runtime,string source)>();
            // MoveAsset must finish its import before GUID checks or rollback moves.
            try
            {
                try
                {
                    foreach(var plan in plans)
                    {
                        moved.Add(plan);
                        File.Move(plan.oldSource,plan.source);
                        string error=AssetDatabase.MoveAsset(plan.oldRuntime,plan.runtime);
                        if(!string.IsNullOrEmpty(error))throw new IOException(error);
                        if(AssetDatabase.AssetPathToGUID(plan.runtime)!=plan.entry.Guid)
                            throw new IOException("GUID changed while renaming: "+plan.key);
                    }
                    foreach(var plan in plans)
                    {plan.entry.Key=plan.key;plan.entry.RuntimePath=plan.runtime;plan.entry.SourcePath=plan.source;}
                    manifest=data;Save();
                }
                catch
                {
                    foreach(var plan in moved.AsEnumerable().Reverse())
                    {
                        if(File.Exists(plan.runtime))
                        {
                            string error=AssetDatabase.MoveAsset(plan.runtime,plan.oldRuntime);
                            if(!string.IsNullOrEmpty(error))UnityEngine.Debug.LogError("Sprite rename rollback: "+error);
                        }
                        if(File.Exists(plan.source) && !File.Exists(plan.oldSource))File.Move(plan.source,plan.oldSource);
                    }
                    foreach(var plan in plans)
                    {plan.entry.Key=plan.oldKey;plan.entry.RuntimePath=plan.oldRuntime;plan.entry.SourcePath=plan.oldSource;}
                    manifest=null;sourceFiles=null;
                    throw;
                }
            }
            finally{sourceFiles=null;}
            return "Renamed "+plans.Count+" registered PNG pairs; pixels, GUIDs and export hashes retained";
        }

        public static Vector2Int ReadSize(string path)
        {
            using var stream=File.OpenRead(path);
            var header=new byte[24];if(stream.Read(header,0,24)!=24 || header[0]!=137 || header[1]!=80)
                throw new InvalidOperationException("Expected PNG: "+path);
            int Read(int i)=>(header[i]<<24)|(header[i+1]<<16)|(header[i+2]<<8)|header[i+3];
            return new Vector2Int(Read(16),Read(20));
        }
        public static string OriginalPath(string runtimePath)
        {
            string relative=runtimePath.Substring("Assets/Resources/".Length);
            string general=GeneralSourceRoot+relative;
            // Static UI/effect originals have their own canonical archive. Never replace a complete
            // existing General original with its smaller runtime derivative or duplicate it under Animations.
            return File.Exists(general)?general:SourceRoot+"Originals/"+relative;
        }
        public static string FindOriginal(string key)
        {
            if(sourceFiles==null)
            {
                sourceFiles=new Dictionary<string,string>(StringComparer.Ordinal);
                foreach(var entry in ReadManifest().Entries)
                    if(!string.IsNullOrEmpty(entry.SourceHash))sourceFiles.TryAdd(entry.Key,entry.SourcePath);
                foreach(string root in new[]{SourceRoot+"Originals/",GeneralSourceRoot})
                    if(Directory.Exists(root))
                        foreach(var path in Directory.GetFiles(root,"*.png",SearchOption.AllDirectories).OrderBy(p=>p,StringComparer.Ordinal))
                            sourceFiles.TryAdd(Path.GetFileNameWithoutExtension(path),path.Replace('\\','/'));
            }
            return sourceFiles.TryGetValue(key,out string found)?found:null;
        }
        private static string Hash(string path)
        {
            using var sha=SHA256.Create();using var stream=File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
        private static void Save()
        {
            Directory.CreateDirectory(SourceRoot);
            // Readers can memory-map this large manifest on Windows. Publish the complete file in one operation.
            string temporary=ManifestPath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllText(temporary,JsonUtility.ToJson(manifest,true));
                if(File.Exists(ManifestPath))File.Replace(temporary,ManifestPath,null);
                else File.Move(temporary,ManifestPath);
            }
            finally
            {
                if(File.Exists(temporary))File.Delete(temporary);
            }
            sourceFiles=null;
        }
        internal static Manifest ReadManifest()
        {
            var data=File.Exists(ManifestPath)?JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath)):new Manifest();
            data.CanvasTransforms??=new();
            foreach(var e in data.Entries)
                if(string.IsNullOrEmpty(e.OutputSourceHash) && !string.IsNullOrEmpty(e.OutputHash))e.OutputSourceHash=e.SourceHash;
            return data;
        }

        /// <summary>Registers source-pixel bakes. The original PNGs are read-only.</summary>
        public static void SetCanvasTransforms(IReadOnlyDictionary<string,Vector4> bakes)
        {
            if(running || EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Idle Edit Mode required");
            var data=ReadManifest();
            var entries=data.Entries.Where(e=>bakes.ContainsKey(e.Key)).ToDictionary(e=>e.Key,StringComparer.Ordinal);
            if(entries.Count!=bakes.Count)throw new ArgumentException("All canvas bakes require registered source sprites");
            foreach(var row in bakes)
            {
                var value=row.Value;
                if(!float.IsFinite(value.z) || value.z<=0 || !float.IsFinite(value.x) || !float.IsFinite(value.y) ||
                    !float.IsFinite(value.w) || value.w<0)
                    throw new ArgumentException("Invalid source-pixel bake: "+row.Key);
                var guid=entries[row.Key].Guid;
                var transform=data.CanvasTransforms.Find(t=>t.Guid==guid);
                if(transform==null){transform=new CanvasTransform{Guid=guid};data.CanvasTransforms.Add(transform);}
                var offset=new Vector2(value.x,value.y);
                if(transform.Scale==value.z && transform.OffsetUv.Equals(offset) && transform.Padding==value.w)continue;
                transform.Scale=value.z;transform.OffsetUv=offset;transform.Padding=value.w;transform.Pending=true;
            }
            manifest=data;Save();
        }
        public static void SetCanvasTransform(string spriteKey,float scale,Vector2 offsetUv)
            =>SetCanvasTransforms(new Dictionary<string,Vector4>{{spriteKey,new Vector4(offsetUv.x,offsetUv.y,scale,0)}});

        // Explicitly called by authoring importers before they import a newly generated full-resolution PNG.
        public static void CaptureOriginal(string path)
        {
            if(running || !path.StartsWith("Assets/Resources/Crown/",StringComparison.Ordinal) || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return;
            var previous=ReadManifest().Entries.FirstOrDefault(e=>e.RuntimePath==path);
            string original=previous?.SourcePath??OriginalPath(path);
            if(!File.Exists(original) && previous!=null && (!string.IsNullOrEmpty(previous.SourceHash)||!string.IsNullOrEmpty(previous.OutputHash)))
                throw new FileNotFoundException("Known original is missing; refusing to capture its runtime derivative",original);
            if(File.Exists(original))
            {
                string hash=Hash(path);
                if(hash==Hash(original))return;
                if(previous!=null && hash==previous.OutputHash)return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(original));
            File.Copy(path,original,true);
            if(sourceFiles!=null)sourceFiles[Path.GetFileNameWithoutExtension(path)]=original;
        }

        /// <summary>Scoped plan for measured UV/RawImage consumers. Reuses the same original, hash, export and manifest pipeline.</summary>
        public static string PlanSharedSprites(string[] spriteKeys,float[] requiredLongEdges,bool archiveUntracked=false,Vector2Int[] pixelGrids=null)
        {
            if(running||EditorApplication.isPlaying||EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            if(spriteKeys==null||requiredLongEdges==null||spriteKeys.Length==0||spriteKeys.Length!=requiredLongEdges.Length||spriteKeys.Distinct(StringComparer.Ordinal).Count()!=spriteKeys.Length)throw new ArgumentException("Unique shared sprite keys and measured dimensions required");
            if(pixelGrids!=null && (pixelGrids.Length!=spriteKeys.Length || pixelGrids.Any(g=>g.x<1 || g.y<1)))throw new ArgumentException("One positive pixel grid per shared sprite required");
            manifest=ReadManifest();var entries=new List<Entry>();
            for(int i=0;i<spriteKeys.Length;i++)
            {
                float required=requiredLongEdges[i];if(!float.IsFinite(required)||required<4)throw new ArgumentException("Invalid measured shared sprite size: "+spriteKeys[i]);
                string path=RuntimePath(spriteKeys[i]);
                var previous=manifest.Entries.FirstOrDefault(e=>e.RuntimePath==path);
                string source=previous?.SourcePath??OriginalPath(path);
                if(previous==null && archiveUntracked && !File.Exists(source))
                {
                    source=GeneralSourceRoot+path.Substring("Assets/Resources/".Length);
                    if(!File.Exists(source))
                    {Directory.CreateDirectory(Path.GetDirectoryName(source));File.Copy(path,source,false);}
                }
                if(!File.Exists(source))throw new FileNotFoundException("Capture the full original before planning shared art",source);
                string sourceHash=Hash(source),runtimeHash=Hash(path);
                if(previous!=null&&runtimeHash!=previous.OutputHash&&runtimeHash!=sourceHash)throw new InvalidOperationException("Unrecorded runtime image change: "+path);
                var size=ReadSize(source);int sourceEdge=Mathf.Max(size.x,size.y);
                // Floor the measured cap rather than introducing an extra oversampling multiplier.
                int edge=Mathf.Min(sourceEdge,Mathf.Max(4,Mathf.FloorToInt(required/4)*4));float ratio=edge/(float)sourceEdge;
                int width=Mathf.Max(1,Mathf.RoundToInt(size.x*ratio)),height=Mathf.Max(1,Mathf.RoundToInt(size.y*ratio));
                if(pixelGrids!=null)
                {
                    var grid=pixelGrids[i];
                    // A non-aligned source cap must not leave half-pixel atlas cells.
                    if(size.x<grid.x || size.y<grid.y)throw new ArgumentException("Source is smaller than its pixel grid: "+spriteKeys[i]);
                    width=Mathf.Min(size.x/grid.x,Mathf.CeilToInt(width/(float)grid.x))*grid.x;
                    height=Mathf.Min(size.y/grid.y,Mathf.CeilToInt(height/(float)grid.y))*grid.y;
                }
                entries.Add(new Entry{Key=spriteKeys[i],RuntimePath=path,SourcePath=source,SourceHash=sourceHash,Guid=AssetDatabase.AssetPathToGUID(path),SourceWidth=size.x,SourceHeight=size.y,
                    Width=width,Height=height,RequiredLongEdge=required,
                    PreserveReason=sourceEdge<required?"Source below measured shared-consumer requirement; retain original without upscaling":null,
                    OutputHash=previous?.OutputHash,OutputSourceHash=previous?.OutputSourceHash,OutputGrassHash=previous?.OutputGrassHash});
            }
            foreach(var entry in entries){manifest.Entries.RemoveAll(e=>e.RuntimePath==entry.RuntimePath);manifest.Entries.Add(entry);}
            manifest.Entries.Sort((a,b)=>StringComparer.Ordinal.Compare(a.RuntimePath,b.RuntimePath));exportEntries=null;next=0;Save();Progress("planned",null);
            return "Planned "+entries.Count+" measured shared sprites; unrelated entries preserved";
        }
        public static string Plan(string[] visuals=null,string[] spriteKeys=null)
        {
            if(running || EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            using var projectileDataScope=new CrownVerificationDataScope();
            manifest=ReadManifest();exportEntries=null;next=0;Progress("planning",null);
            try
            {
                string result=BuildPlan(visuals,spriteKeys);Progress("planned",null);return result;
            }
            catch(Exception error){Progress("failed",error.ToString());throw;}
        }
        private static string BuildPlan(string[] visuals,string[] spriteKeys)
        {
            manifest.MaximumZoom=CrownMapZoom.Maximum;
            var old=manifest.Entries.ToDictionary(e=>e.RuntimePath,StringComparer.Ordinal);
            var paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/Resources/Crown/",StringComparison.Ordinal)&&p.EndsWith(".png",StringComparison.OrdinalIgnoreCase))
                .OrderBy(p=>p,StringComparer.Ordinal).GroupBy(Path.GetFileNameWithoutExtension).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.Ordinal);
            var art=AssetDatabase.LoadAssetAtPath<CrownPresentationData>("Assets/Resources/Crown/Data/CrownPresentationData.asset");
            var layouts=art.Units.ToDictionary(u=>u.UnitId,StringComparer.Ordinal);
            var requested=visuals==null?null:new HashSet<string>(visuals,StringComparer.Ordinal);
            if(requested!=null && (requested.Count==0 || requested.Any(v=>string.IsNullOrWhiteSpace(v) || !layouts.ContainsKey(v))))
                throw new ArgumentException("Registered visual IDs required for a scoped export");
            var entries=new Dictionary<string,Entry>(StringComparer.Ordinal);
            var currentNeeds=new Dictionary<string,float>(StringComparer.Ordinal);
            var projectileKeys=new HashSet<string>(StringComparer.Ordinal);
            Entry Require(string key,float size,string preserve=null)
            {
                if(string.IsNullOrEmpty(key))return null;
                if(!paths.TryGetValue(key,out string path))throw new InvalidOperationException("Missing runtime PNG: "+key);
                if(!entries.TryGetValue(key,out var e))
                {
                    string original=old.TryGetValue(path,out var recorded)?recorded.SourcePath:OriginalPath(path);bool archived=File.Exists(original);
                    if(!archived && old.TryGetValue(path,out var known) && (!string.IsNullOrEmpty(known.SourceHash)||!string.IsNullOrEmpty(known.OutputHash)))
                        throw new FileNotFoundException("Known original is missing; restore it before planning",original);
                    var sourceSize=ReadSize(archived?original:path);
                    e=new Entry{Key=key,RuntimePath=path,SourcePath=original,SourceWidth=sourceSize.x,SourceHeight=sourceSize.y,Guid=AssetDatabase.AssetPathToGUID(path)};
                    if(archived)e.SourceHash=Hash(original);
                    if(old.TryGetValue(path,out var previous))
                    {
                        e.OutputHash=previous.OutputHash;
                        e.OutputSourceHash=previous.OutputSourceHash;
                        e.OutputGrassHash=previous.OutputGrassHash;
                        // A scoped plan must not lower precision required by an unselected use of the same image.
                        if(requested!=null)
                        {
                            e.RequiredLongEdge=previous.RequiredLongEdge;
                            e.PreserveReason=previous.PreserveReason;
                        }
                        // A newly authored image must be captured explicitly; never silently replace the original with a derivative.
                        if(archived && !string.IsNullOrEmpty(previous.OutputHash) && Hash(path)!=previous.OutputHash && Hash(path)!=Hash(original))
                            throw new InvalidOperationException("Runtime changed since export; inspect and CaptureOriginal before re-planning: "+path);
                    }
                    entries.Add(key,e);
                }
                e.RequiredLongEdge=Mathf.Max(e.RequiredLongEdge,size);
                currentNeeds.TryGetValue(key,out float currentNeed);
                currentNeeds[key]=Mathf.Max(currentNeed,size);
                if(preserve!=null)e.PreserveReason=preserve;
                return e;
            }
            var animationGuids=requested==null?AssetDatabase.FindAssets("t:CrownAnimationData",new[]{AnimationFolder}):
                requested.SelectMany(v=>AssetDatabase.FindAssets(v+" t:CrownAnimationData",new[]{AnimationFolder})).Distinct().ToArray();
            foreach(var guid in animationGuids)
            {
                var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(guid));
                if(requested!=null && !requested.Contains(clip.VisualId))continue;
                bool unit=(int)clip.Kind<=(int)CrownAnimationKind.Move || clip.Kind is CrownAnimationKind.SkillAction or CrownAnimationKind.Death;
                layouts.TryGetValue(clip.VisualId,out var layout);
                void RequireFrame(string key,FrameAnimationFrame frame)
                {
                    float edge=unit&&layout!=null?layout.MapSize*frame.Scale*CrownMapZoom.Maximum:0;
                    // Presentation frames may be sampled by RawImage or settlement shaders. Their UV and display contracts differ.
                    string preserve=!unit?"Non-unit presentation/effect: preserve source precision":layout==null?"Unregistered unit layout":frame.SourceUv!=new Rect(0,0,1,1)?"Cropped source UV: preserve atlas precision":null;
                    Require(key,edge,preserve);
                }
                foreach(var frame in clip.Frames)RequireFrame(frame.SpriteKey,frame);
                foreach(var part in clip.ModuleSprites())RequireFrame(part.Key,part.Frame);
                // Dependencies and projectiles may be rendered independently of the body frame registration.
                if(!string.IsNullOrEmpty(clip.ActionSettings?.ProjectileKey))projectileKeys.Add(clip.ActionSettings.ProjectileKey);
                foreach(var dependency in clip.Sequence.Dependencies.Concat(clip.EffectDependencies))
                    if(dependency.Kind==FrameAnimationDependencyKind.Sprite)Require(dependency.Key,0,"Explicit sprite dependency: preserve independent display precision");
            }
            foreach(string key in projectileKeys)if(entries.TryGetValue(key,out var projectile))projectile.PreserveReason="Shared projectile";
            // Whole static models (including neutral variants) are direct JSON consumers, not necessarily animation frames.
            if(requested==null)
                foreach(var path in AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/Resources/Crown/Data/SettlementLayouts/",StringComparison.Ordinal)&&p.EndsWith(".json",StringComparison.Ordinal)))
                {
                    var document=JsonUtility.FromJson<CrownSettlementLayoutDocument>(File.ReadAllText(path));document.Validate(path);
                    foreach(var model in document.Models.Concat(document.UnoccupiedModels))Require(model.ModelSpriteKey,0,"Shared complete settlement model: preserve source precision");
                }
            // A frame reused by static UI/model data or another serialized asset must satisfy that use as well.
            foreach(var path in Directory.GetFiles("Assets/Resources/Crown","*.csv",SearchOption.AllDirectories))
                foreach(var token in File.ReadAllText(path).Split(new[]{',',';','\r','\n'},StringSplitOptions.RemoveEmptyEntries))
                    if(entries.TryGetValue(token.Trim(),out var e))e.PreserveReason="Shared CSV/UI/model sprite";
            foreach(var layout in art.Units)
                if(layout.PreviewSpriteKey!=null && entries.TryGetValue(layout.PreviewSpriteKey,out var e))e.PreserveReason="Shared unit preview";
            var referenced=new HashSet<string>(AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/Resources/Crown/",StringComparison.Ordinal)&&
                (p.EndsWith(".prefab")||p.EndsWith(".mat"))).SelectMany(p=>AssetDatabase.GetDependencies(p,true)),StringComparer.Ordinal);
            // An exclusively selected image can shrink after its authored scale is corrected.
            // Keep the historical maximum when an unselected animation may still need it.
            var unselectedUses=new HashSet<string>(StringComparer.Ordinal);
            if(requested!=null)
                foreach(var guid in AssetDatabase.FindAssets("t:CrownAnimationData",new[]{AnimationFolder}))
                {
                    var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(guid));
                    if(requested.Contains(clip.VisualId))continue;
                    foreach(var frame in clip.Frames)
                        if(entries.ContainsKey(frame.SpriteKey))unselectedUses.Add(frame.SpriteKey);
                    foreach(var dependency in clip.Sequence.Dependencies.Concat(clip.AdditionalDependencies))
                        if(dependency.Kind==FrameAnimationDependencyKind.Sprite && entries.ContainsKey(dependency.Key))unselectedUses.Add(dependency.Key);
                    string projectile=clip.ActionSettings?.ProjectileKey;
                    if(!string.IsNullOrEmpty(projectile) && entries.ContainsKey(projectile))unselectedUses.Add(projectile);
                }
            var outputKeys=spriteKeys==null?null:new HashSet<string>(spriteKeys,StringComparer.Ordinal);
            if(outputKeys!=null && (requested==null || outputKeys.Count==0 || outputKeys.Any(k=>!entries.ContainsKey(k))))
                throw new ArgumentException("Scoped sprites must be used by the requested visuals");
            manifest=new Manifest{CanvasTransforms=manifest.CanvasTransforms};
            if(requested!=null)manifest.Entries.AddRange(old.Values.Where(e=>!entries.ContainsKey(e.Key) || outputKeys!=null && !outputKeys.Contains(e.Key)));
            else manifest.Entries.AddRange(old.Values.Where(e=>e.SourcePath.StartsWith(GeneralSourceRoot,StringComparison.Ordinal)&&!entries.ContainsKey(e.Key)));
            foreach(var entry in entries.Values)
                if(referenced.Contains(entry.RuntimePath))entry.PreserveReason="Referenced by runtime prefab/material";
            // A shared full-resolution frame must not alternate with a blurrier derivative.
            // Match texel density within a full-frame Move sequence, capped by each original below.
            foreach(var guid in animationGuids)
            {
                var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetDatabase.GUIDToAssetPath(guid));
                if(clip.Kind!=CrownAnimationKind.Move || requested!=null && !requested.Contains(clip.VisualId) ||
                    clip.Frames.Any(f=>f.SourceUv!=new Rect(0,0,1,1) || !entries.ContainsKey(f.SpriteKey)))continue;
                float density=clip.Frames.Max(f=>Mathf.Max(currentNeeds[f.SpriteKey],
                    string.IsNullOrEmpty(entries[f.SpriteKey].PreserveReason)?0:
                    Mathf.Max(entries[f.SpriteKey].SourceWidth,entries[f.SpriteKey].SourceHeight))/f.Scale);
                foreach(var frame in clip.Frames)Require(frame.SpriteKey,density*frame.Scale);
            }
            foreach(var e in entries.Values.OrderBy(e=>e.RuntimePath,StringComparer.Ordinal))
            {
                if(outputKeys!=null && !outputKeys.Contains(e.Key))continue;
                if(requested!=null && string.IsNullOrEmpty(e.PreserveReason) && !unselectedUses.Contains(e.Key))
                    e.RequiredLongEdge=currentNeeds[e.Key];
                float factor=!string.IsNullOrEmpty(e.PreserveReason)?1:Mathf.Min(1,e.RequiredLongEdge/Mathf.Max(e.SourceWidth,e.SourceHeight));
                // Round the long edge, then preserve aspect to the nearest pixel. Never crop or normalize alpha bounds.
                int edge=Mathf.Min(Mathf.Max(e.SourceWidth,e.SourceHeight),Mathf.CeilToInt(Mathf.Max(e.SourceWidth,e.SourceHeight)*factor/4)*4);
                float ratio=edge/(float)Mathf.Max(e.SourceWidth,e.SourceHeight);
                float extent=manifest.CanvasTransforms.Find(t=>t.Guid==e.Guid)?.RasterExtent??1;
                e.Width=Mathf.Max(1,Mathf.RoundToInt(e.SourceWidth*ratio*extent));
                e.Height=Mathf.Max(1,Mathf.RoundToInt(e.SourceHeight*ratio*extent));
                manifest.Entries.Add(e);
            }
            manifest.Entries.Sort((a,b)=>StringComparer.Ordinal.Compare(a.RuntimePath,b.RuntimePath));
            Save();return Summary("planned");
        }
        public static string Start(bool background=true,string[] spriteKeys=null)
        {
            if(running)throw new InvalidOperationException("Export already running");
            if(EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            manifest=ReadManifest();if(manifest.Entries.Count==0)throw new InvalidOperationException("Call Plan first");
            var requested=spriteKeys==null?null:new HashSet<string>(spriteKeys,StringComparer.Ordinal);
            exportEntries=requested==null?manifest.Entries:manifest.Entries.Where(e=>requested.Contains(e.Key)).ToList();
            if(exportEntries.Count==0 || requested!=null && exportEntries.Count!=requested.Count)
                throw new ArgumentException("All requested sprite keys must have a planned export entry");
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/HighLevelWar/Editor/CrownAnimationDownsample.shader");
            if(shader==null || !shader.isSupported)throw new InvalidOperationException("Downsample shader unavailable");
            grassRegions=SettlementGrassRegions(requested);
            AddForestGroundAnnotations();
            // Formal exports require explicit per-image annotations; never silently regenerate an edited mask.
            foreach(var e in exportEntries)
                if(grassRegions.TryGetValue(e.Key,out var grass))ReadGroundAnnotation(e,grass,Hash(e.SourcePath),out _);
            downsample=new Material(shader);next=lastSaved=0;running=true;
            AssetDatabase.DisallowAutoRefresh();if(background)EditorApplication.update+=Tick;AssemblyReloadEvents.beforeAssemblyReload+=BeforeReload;
            Progress("exporting",null);return Summary("started");
        }
        public static string Continue(int count=32)
        {
            if(!running)throw new InvalidOperationException("Call Start first");
            if(EditorApplication.isPlaying){Stop("interrupted","Editor entered Play Mode");throw new InvalidOperationException("Edit Mode only");}
            try
            {
                int end=Mathf.Min(next+count,exportEntries.Count);var watch=Stopwatch.StartNew();
                while(next<end && watch.ElapsedMilliseconds<15000)Export(exportEntries[next++]);
                if(next==exportEntries.Count)Stop("generated",null);
                else{Save();Progress("exporting",null);}
                return next+" / "+exportEntries.Count;
            }
            catch(Exception error){Stop("failed",error.ToString());throw;}
        }
        private static void Tick()
        {
            if(EditorApplication.isCompiling)return;
            try
            {
                if(EditorApplication.isPlaying)throw new InvalidOperationException("Editor entered Play Mode; export stopped");
                var watch=Stopwatch.StartNew();
                do
                {
                    if(next==exportEntries.Count){Stop("generated",null);return;}
                    Export(exportEntries[next++]);
                }while(watch.ElapsedMilliseconds<150);
                if(next-lastSaved>=100){Save();lastSaved=next;}
                Progress("exporting",null);
            }
            catch(Exception error){Stop("failed",error.ToString());Debug.LogException(error);}
        }
        private static void Export(Entry e)
        {
            if(AssetDatabase.AssetPathToGUID(e.RuntimePath)!=e.Guid)throw new InvalidOperationException("GUID changed: "+e.RuntimePath);
            string runtimeHash=Hash(e.RuntimePath);
            if(!File.Exists(e.SourcePath))
            {
                if(!string.IsNullOrEmpty(e.SourceHash)||!string.IsNullOrEmpty(e.OutputHash))
                    throw new FileNotFoundException("Known original is missing; refusing to archive a derivative",e.SourcePath);
                Directory.CreateDirectory(Path.GetDirectoryName(e.SourcePath));File.Copy(e.RuntimePath,e.SourcePath,false);
                if(Hash(e.SourcePath)!=runtimeHash)throw new IOException("Source copy mismatch: "+e.SourcePath);
            }
            string sourceHash=Hash(e.SourcePath);
            if(!string.IsNullOrEmpty(e.SourceHash) && sourceHash!=e.SourceHash)throw new IOException("Original changed after planning: "+e.SourcePath);
            e.SourceHash=sourceHash;e.SourceBytes=new FileInfo(e.SourcePath).Length;
            string grassHash=string.Empty,annotationPath=null;
            if(grassRegions.TryGetValue(e.Key,out var grass))annotationPath=ReadGroundAnnotation(e,grass,sourceHash,out grassHash);
            var transform=manifest.CanvasTransforms.Find(t=>t.Guid==e.Guid);
            bool transformCanvas=transform!=null && (transform.Scale!=1 || transform.OffsetUv!=Vector2.zero || transform.Padding!=0);
            var current=ReadSize(e.RuntimePath);
            if(transform?.Pending!=true && sourceHash==e.OutputSourceHash && runtimeHash==e.OutputHash &&
                current.x==e.Width && current.y==e.Height && string.Equals(grassHash,e.OutputGrassHash??string.Empty,StringComparison.Ordinal))
            {e.Complete=true;e.OutputBytes=new FileInfo(e.RuntimePath).Length;return;}
            if(runtimeHash!=sourceHash && runtimeHash!=e.OutputHash)throw new IOException("Concurrent runtime edit: "+e.RuntimePath);
            bool sameCanvas=e.Width==e.SourceWidth && e.Height==e.SourceHeight && !transformCanvas;
            if(sameCanvas && annotationPath==null)
            {
                if(runtimeHash!=sourceHash)File.Copy(e.SourcePath,e.RuntimePath,true);
            }
            else
            {
                var source=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                Texture2D result=null;
                try
                {
                    if(!source.LoadImage(File.ReadAllBytes(e.SourcePath)))throw new IOException("Cannot decode "+e.SourcePath);
                    if(annotationPath!=null)BakeGroundAnnotation(source,annotationPath);
                    if(!sameCanvas || grass!=null)result=BakeCanvas(source,downsample,e.Width,e.Height,transform);
                    // Write only after the complete derivative exists; original bytes are already verified outside Assets.
                    File.WriteAllBytes(e.RuntimePath,(result??source).EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(source);if(result!=null)UnityEngine.Object.DestroyImmediate(result);
                }
            }
            e.OutputHash=Hash(e.RuntimePath);e.OutputSourceHash=sourceHash;e.OutputGrassHash=grassHash;e.OutputBytes=new FileInfo(e.RuntimePath).Length;e.Complete=true;
            if(transform!=null)transform.Pending=false;
        }

        internal static Texture2D LoadPreviewSource(string key,Manifest data)
        {
            var entry=data.Entries.Find(e=>e.Key==key);
            var transform=data.CanvasTransforms.Find(t=>t.Guid==entry?.Guid);
            byte[] bytes=File.ReadAllBytes(SourcePath(key));
            var result=new Texture2D(2,2,TextureFormat.RGBA32,false);
            Texture2D original=null,baked=null;
            Material material=null;
            try
            {
                if(transform==null)
                {
                    if(!result.LoadImage(bytes))throw new IOException("Invalid preview source "+key);
                    return result;
                }
                original=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                if(!original.LoadImage(bytes))throw new IOException("Invalid preview source "+key);
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/HighLevelWar/Editor/CrownAnimationDownsample.shader");
                if(shader==null || !shader.isSupported)throw new InvalidOperationException("Canvas bake shader unavailable");
                material=new Material(shader);
                float extent=transform.RasterExtent;
                int width=Mathf.RoundToInt(original.width*extent),height=Mathf.RoundToInt(original.height*extent);
                baked=BakeCanvas(original,material,width,height,transform);
                result.Reinitialize(width,height,TextureFormat.RGBA32,false);
                result.LoadRawTextureData(baked.GetRawTextureData<byte>());
                result.Apply(false);
                return result;
            }
            catch{UnityEngine.Object.DestroyImmediate(result);throw;}
            finally
            {
                if(original!=null)UnityEngine.Object.DestroyImmediate(original);
                if(baked!=null)UnityEngine.Object.DestroyImmediate(baked);
                if(material!=null)UnityEngine.Object.DestroyImmediate(material);
            }
        }

        private static Texture2D BakeCanvas(Texture2D source,Material material,int width,int height,CanvasTransform transform)
        {
            float extent=transform?.RasterExtent??1;
            float scale=(transform?.Scale??1)/extent;
            Vector2 offset=(transform?.OffsetUv??Vector2.zero)/extent;
            var previous=RenderTexture.active;
            RenderTexture full=null,small=null;
            Texture2D result=null;
            try
            {
                source.wrapMode=TextureWrapMode.Clamp;
                full=RenderTexture.GetTemporary(new RenderTextureDescriptor(source.width,source.height,RenderTextureFormat.ARGBHalf,0)
                    {useMipMap=true,autoGenerateMips=false,sRGB=false});
                full.filterMode=FilterMode.Trilinear;full.wrapMode=TextureWrapMode.Clamp;
                Graphics.Blit(source,full,material,0);full.GenerateMips();
                small=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                float footprint=Mathf.Max(source.width/(float)width,source.height/(float)height)/scale;
                material.SetFloat("_SourceLod",Mathf.Max(0,Mathf.Log(footprint,2)));
                material.SetVector("_CanvasTransform",new Vector4(offset.x,offset.y,scale,0));
                Graphics.Blit(full,small,material,1);RenderTexture.active=small;
                result=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                result.ReadPixels(new Rect(0,0,width,height),0,0);result.Apply(false);
                return result;
            }
            catch{if(result!=null)UnityEngine.Object.DestroyImmediate(result);throw;}
            finally
            {
                RenderTexture.active=previous;
                if(full!=null)RenderTexture.ReleaseTemporary(full);
                if(small!=null)RenderTexture.ReleaseTemporary(small);
            }
        }

        /// <summary>The same scoped export includes static models and every referenced construction atlas.</summary>
        public static string[] SettlementGrassSpriteKeys()=>SettlementGrassRegions().Keys.OrderBy(k=>k,StringComparer.Ordinal).ToArray();

        // Use the same mask validation and alpha bake as settlements. Forest masks are optional.
        private static void AddForestGroundAnnotations()
        {
            if(!exportEntries.Any(e=>e.RuntimePath.StartsWith("Assets/Resources/Crown/Art/Terrain/",StringComparison.Ordinal)))return;
            var forestKeys=new HashSet<string>(StringComparer.Ordinal);
            foreach(string path in Directory.EnumerateFiles("Assets/Resources/Crown/Data/FactionTerrain","CrownFactionTerrain_*.json"))
            {
                var doc=JsonUtility.FromJson<CrownFactionTerrainDocument>(File.ReadAllText(path));
                var key=doc.ForestTemplates?.AtlasSpriteKey??Array.Find(doc.Textures,t=>t.Type==CrownTerrain.Forest)?.SpriteKey;
                if(!string.IsNullOrEmpty(key))forestKeys.Add(key);
            }
            foreach(var e in exportEntries)
            {
                if(!forestKeys.Contains(e.Key))continue;
                string mask=GroundAnnotationPath(e);
                // A null recipe creates an all-black template for manual painting, with no grass detection.
                if(File.Exists(mask)||File.Exists(Path.ChangeExtension(mask,"json")))grassRegions.TryAdd(e.Key,null);
            }
        }

        private static string GroundAnnotationPath(Entry e)=>SourceRoot+"GroundAnnotations/"+e.RuntimePath.Substring("Assets/Resources/".Length);
        private static string GrassRecipeHash(GrassRegions regions)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("ground-annotation-v1:"+JsonUtility.ToJson(regions)))).Replace("-","").ToLowerInvariant();
        }
        private static string ReadGroundAnnotation(Entry entry,GrassRegions regions,string sourceHash,out string processingHash)
        {
            string path=GroundAnnotationPath(entry),info=Path.ChangeExtension(path,"json");
            if(!File.Exists(path)||!File.Exists(info))throw new FileNotFoundException("Generate the per-image ground annotation before exporting: "+entry.Key,path);
            var annotation=JsonUtility.FromJson<GroundAnnotation>(File.ReadAllText(info));
            var sourceSize=ReadSize(entry.SourcePath);var maskSize=ReadSize(path);
            if(annotation==null || annotation.Version!=1 || annotation.SpriteKey!=entry.Key || annotation.SourceHash!=sourceHash ||
                annotation.RecipeHash!=GrassRecipeHash(regions) || annotation.Width!=sourceSize.x || annotation.Height!=sourceSize.y || maskSize!=sourceSize)
                throw new InvalidOperationException("Stale or mismatched ground annotation; regenerate/review this image: "+entry.Key);
            // The edited mask itself, rather than the automatic colour guess, is the export input.
            processingHash=annotation.RecipeHash+":"+Hash(path);
            return path;
        }

        /// <summary>Creates editable source-sized ground masks. Existing annotations are retained unless explicitly replaced.</summary>
        public static string GenerateSettlementGroundAnnotations(string[] spriteKeys,bool overwrite=false)
        {
            if(running || EditorApplication.isPlaying || EditorApplication.isCompiling)throw new InvalidOperationException("Idle Edit Mode required");
            if(spriteKeys==null || spriteKeys.Length==0 || spriteKeys.Any(string.IsNullOrWhiteSpace) || spriteKeys.Distinct(StringComparer.Ordinal).Count()!=spriteKeys.Length)
                throw new ArgumentException("Unique source sprite keys required");
            var data=ReadManifest();var entries=data.Entries.Where(e=>spriteKeys.Contains(e.Key,StringComparer.Ordinal)).ToList();
            if(entries.Count!=spriteKeys.Length)throw new ArgumentException("Plan/capture all source images before generating annotations");
            var regions=SettlementGrassRegions(new HashSet<string>(spriteKeys,StringComparer.Ordinal));
            int created=0,retained=0;
            // Validate the complete selection before writing any annotation.
            foreach(var entry in entries)
            {
                if(!File.Exists(entry.SourcePath))throw new FileNotFoundException("Full original required for ground annotation",entry.SourcePath);
                string path=GroundAnnotationPath(entry);
                if(!overwrite && (File.Exists(path)||File.Exists(Path.ChangeExtension(path,"json")) ))
                {regions.TryGetValue(entry.Key,out var grass);ReadGroundAnnotation(entry,grass,Hash(entry.SourcePath),out _);}
            }
            foreach(var entry in entries)
            {
                string path=GroundAnnotationPath(entry);if(!overwrite && File.Exists(path)){retained++;continue;}
                var source=new Texture2D(2,2,TextureFormat.RGBA32,false,true);Texture2D mask=null;
                try
                {
                    if(!source.LoadImage(File.ReadAllBytes(entry.SourcePath)))throw new IOException("Cannot decode "+entry.SourcePath);
                    regions.TryGetValue(entry.Key,out var grass);
                    mask=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,true);
                    mask.SetPixels32(GenerateGrassMask(source,grass));mask.Apply(false);
                    var annotation=new GroundAnnotation{SpriteKey=entry.Key,Width=source.width,Height=source.height,
                        SourceHash=Hash(entry.SourcePath),RecipeHash=GrassRecipeHash(grass)};
                    Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,mask.EncodeToPNG());
                    File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(annotation,true));created++;
                }
                finally{UnityEngine.Object.DestroyImmediate(source);if(mask!=null)UnityEngine.Object.DestroyImmediate(mask);}
            }
            return "Ground annotations generated="+created+", retained="+retained;
        }

        private static void BakeGroundAnnotation(Texture2D source,string path)
        {
            var mask=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if(!mask.LoadImage(File.ReadAllBytes(path)) || mask.width!=source.width || mask.height!=source.height)
                    throw new InvalidOperationException("Ground annotation must match the full source canvas: "+path);
                var pixels=source.GetPixels32();var weights=mask.GetPixels32();
                for(int i=0;i<pixels.Length;i++)
                {
                    var weight=weights[i];
                    if(weight.a!=255 || weight.r!=weight.g || weight.r!=weight.b)
                        throw new InvalidOperationException("Ground annotation must be opaque grayscale (black preserves, white clears): "+path);
                    pixels[i].a=(byte)Mathf.RoundToInt(pixels[i].a*(1-weight.r/255f));
                }
                source.SetPixels32(pixels);source.Apply(false);
            }
            finally{UnityEngine.Object.DestroyImmediate(mask);}
        }

        private static Dictionary<string,GrassRegions> SettlementGrassRegions(HashSet<string> spriteKeys=null)
        {
            var result=new Dictionary<string,GrassRegions>(StringComparer.Ordinal);
            var unprocessed=new HashSet<string>(StringComparer.Ordinal);
            var oldRows=new List<CrownSettlementLayoutCsvData>(DataApi.GetEnumerator<CrownSettlementLayoutCsvData>());
            var catalog=AssetDatabase.LoadAssetAtPath<CrownMapCatalogData>("Assets/Resources/Crown/Data/CrownMapCatalogData.asset");
            void Add(string key,Rect uv,Vector2 size)
            {
                if(!CrownSettlementLayoutDocument.Finite(size) || size.x<=0 || size.y<=0 ||
                    !float.IsFinite(uv.x) || !float.IsFinite(uv.y) || !float.IsFinite(uv.width) || !float.IsFinite(uv.height) ||
                    uv.xMin<0 || uv.yMin<0 || uv.width<=0 || uv.height<=0 || uv.xMax>1.00001f || uv.yMax>1.00001f)
                    throw new InvalidOperationException("Invalid grass mask canvas: "+key);
                if(!result.TryGetValue(key,out var regions))result.Add(key,regions=new GrassRegions());
                var feather=new Vector2(4/(size.x*48)*uv.width,4/(size.y*48)*uv.height);
                var region=regions.Regions.Find(r=>r.Uv==uv);
                if(region!=null){region.Feather=Vector2.Max(region.Feather,feather);return;}
                if(regions.Regions.Any(r=>r.Uv.Overlaps(uv)))throw new InvalidOperationException("Overlapping grass mask atlas cells: "+key);
                regions.Regions.Add(new GrassRegion{Uv=uv,Feather=feather});
            }
            try
            {
                DataApi.ReleaseAllData<CrownSettlementLayoutCsvData>();
                new CrownSettlementLayoutCsvData().ReadFromString("CrownSettlementLayoutCsvData",File.ReadAllText("Assets/Resources/Crown/Data/CrownSettlementLayoutCsvData.csv"));
                foreach(var row in DataApi.GetEnumerator<CrownSettlementLayoutCsvData>())
                {
                    var text=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Crown/Data/SettlementLayouts/"+row.JsonKey+".json");
                    if(text==null)throw new InvalidOperationException("Missing grass layout source: "+row.JsonKey);
                    var document=JsonUtility.FromJson<CrownSettlementLayoutDocument>(text.text);document.Validate(row.JsonKey);
                    CrownBuildingTemplate model=null;
                    Vector2 Size(CrownWholeSettlementAppearance appearance)
                    {
                        model??=catalog.Template(row.TemplateId)
                            ??throw new InvalidOperationException("Missing grass model template: "+row.TemplateId);
                        return document.Size(model,appearance);
                    }
                    foreach(var appearance in document.Models)
                    {
                        bool bodySelected=spriteKeys==null || spriteKeys.Contains(appearance.ModelSpriteKey);
                        if(!document.SharedGrassEdges && !appearance.AnnotatedGround)
                        {
                            if(bodySelected)unprocessed.Add(appearance.ModelSpriteKey);
                            continue;
                        }
                        if(bodySelected)Add(appearance.ModelSpriteKey,new Rect(0,0,1,1),Size(appearance));
                        if(string.IsNullOrEmpty(appearance.ConstructionAnimationId))continue;
                        var clip=AssetDatabase.LoadAssetAtPath<CrownAnimationData>(AssetPath(appearance.ConstructionAnimationId));
                        if(clip==null)throw new InvalidOperationException("Missing grass construction source: "+appearance.ConstructionAnimationId);
                        foreach(var frame in clip.Frames)
                            if(spriteKeys==null || spriteKeys.Contains(frame.SpriteKey))
                                Add(frame.SpriteKey,frame.SourceUv,Size(appearance)*frame.Scale);
                    }
                    foreach(var appearance in document.UnoccupiedModels)
                    {
                        if(appearance.TemplateId!="*"&&appearance.TemplateId!=row.TemplateId)continue;
                        // Neutral artwork has its own source-sized annotation, including any dry grass/soil contact edge.
                        if(spriteKeys==null || spriteKeys.Contains(appearance.ModelSpriteKey))
                            Add(appearance.ModelSpriteKey,new Rect(0,0,1,1),Size(appearance));
                    }
                }
                if(result.Keys.Any(unprocessed.Contains))throw new InvalidOperationException("A shared sprite cannot have both baked and unprocessed grass consumers");
                foreach(var regions in result.Values)regions.Regions=regions.Regions.OrderBy(r=>r.Uv.y).ThenBy(r=>r.Uv.x).ToList();
                return result;
            }
            finally
            {
                DataApi.ReleaseAllData<CrownSettlementLayoutCsvData>();
                foreach(var row in oldRows)DataApi.SetData(row.Id,row);
            }
        }

        // Initial annotation only: artists can correct each source-sized mask independently before export.
        // Atlas cells sample only their own original alpha. The formal export never calls this colour classifier.
        private static Color32[] GenerateGrassMask(Texture2D source,GrassRegions regions)
        {
            int width=source.width,height=source.height;var pixels=source.GetPixels32();var output=new Color32[pixels.Length];
            for(int i=0;i<output.Length;i++)output[i]=new Color32(0,0,0,255);
            if(regions==null)return output;
            float Smooth(float a,float b,float value){float t=Mathf.Clamp01((value-a)/(b-a));return t*t*(3-2*t);}
            foreach(var region in regions.Regions)
            {
                int left=Mathf.RoundToInt(region.Uv.xMin*width),bottom=Mathf.RoundToInt(region.Uv.yMin*height);
                int right=Mathf.RoundToInt(region.Uv.xMax*width)-1,top=Mathf.RoundToInt(region.Uv.yMax*height)-1;
                float rx=region.Feather.x*width,ry=region.Feather.y*height;
                float Alpha(float x,float y)
                {
                    x=Mathf.Clamp(x,left,right);y=Mathf.Clamp(y,bottom,top);
                    int x0=Mathf.FloorToInt(x),y0=Mathf.FloorToInt(y),x1=Mathf.Min(x0+1,right),y1=Mathf.Min(y0+1,top);
                    return Mathf.Lerp(Mathf.Lerp(pixels[y0*width+x0].a,pixels[y0*width+x1].a,x-x0),
                        Mathf.Lerp(pixels[y1*width+x0].a,pixels[y1*width+x1].a,x-x0),y-y0)/255f;
                }
                for(int y=bottom;y<=top;y++)for(int x=left;x<=right;x++)
                {
                    int index=y*width+x;var p=pixels[index];if(p.a==0)continue;
                    // PNG RGB is gamma encoded. Keep roofs, straw, timber and dark/saturated foliage intact.
                    float r=p.r/255f,g=p.g/255f,b=p.b/255f,hi=Mathf.Max(r,Mathf.Max(g,b)),scale=Mathf.Max(.03f,hi);
                    float grass=Smooth(.10f,.24f,(g-b)/scale)*Smooth(-.15f,-.035f,(g-r)/scale)*Smooth(.32f,.50f,hi)*(1-Smooth(.14f,.38f,(g-r)/scale));
                    if(grass<=0)continue;
                    float surround=(Alpha(x+rx,y)+Alpha(x-rx,y)+Alpha(x,y+ry)+Alpha(x,y-ry)+
                        Alpha(x+rx*.707f,y+ry*.707f)+Alpha(x-rx*.707f,y-ry*.707f)+Alpha(x+rx*.707f,y-ry*.707f)+Alpha(x-rx*.707f,y+ry*.707f))*.125f;
                    grass*=1-Smooth(.60f,.98f,surround);
                    byte weight=(byte)Mathf.RoundToInt(255*(1-(1-grass*.72f)*Mathf.Lerp(1,Smooth(0,.85f,surround),grass)));
                    output[index]=new Color32(weight,weight,weight,255);
                }
            }
            return output;
        }
        private static void Stop(string state,string error)
        {
            // Save can throw during teardown. Release each export's refresh lock only once.
            if(!running)return;
            EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=BeforeReload;running=false;
            try{Save();Progress(state,error);sourceFiles=null;}
            finally
            {
                if(downsample!=null)UnityEngine.Object.DestroyImmediate(downsample);downsample=null;
                AssetDatabase.AllowAutoRefresh();
            }
        }
        private static void BeforeReload(){if(running)Stop("interrupted","Assembly reload interrupted the export; re-plan before resuming");}
        public static string Cancel()
        {
            if(running)Stop("interrupted","Export cancelled; originals retained");
            return "Stopped";
        }
        private static void Progress(string state,string error)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ProgressPath));
            File.WriteAllText(ProgressPath,JsonUtility.ToJson(new ProgressData{State=state,Done=next,Total=exportEntries?.Count??manifest.Entries.Count,Error=error},true));
        }
        [Serializable] private sealed class ProgressData { public string State,Error;public int Done,Total; }
        private static string Summary(string state)=>state+": "+manifest.Entries.Count+" PNGs, "+manifest.Entries.Count(e=>!string.IsNullOrEmpty(e.PreserveReason))+" shared/non-unit originals retained";

        public static string ConfigureImports(int start,int count)
        {
            if(running || EditorApplication.isPlaying)throw new InvalidOperationException("Finish export in Edit Mode first");
            manifest=ReadManifest();int changed=0;
            foreach(var e in manifest.Entries.Skip(start).Take(count))
            {
                if(!e.Complete)throw new InvalidOperationException("Incomplete derivative: "+e.RuntimePath);
                var importer=AssetImporter.GetAtPath(e.RuntimePath) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("No importer: "+e.RuntimePath);
                bool mip=string.IsNullOrEmpty(e.PreserveReason) || e.RuntimePath.Contains("/Units/");
                bool needs=importer.isReadable || mip&&(!importer.mipmapEnabled || importer.filterMode!=FilterMode.Trilinear) || importer.npotScale!=TextureImporterNPOTScale.None;
                importer.isReadable=false;importer.npotScale=TextureImporterNPOTScale.None;
                if(mip){importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;}
                needs|=CrownTerrainAssets.ConfigureTerrainSampling(importer);
                if(needs){importer.SaveAndReimport();changed++;}
                if(AssetDatabase.AssetPathToGUID(e.RuntimePath)!=e.Guid)throw new InvalidOperationException("GUID changed: "+e.RuntimePath);
            }
            return "Checked "+Mathf.Min(count,manifest.Entries.Count-start)+" importers; updated "+changed;
        }
        public static string Finish(string[] spriteKeys=null)
        {
            if(running || EditorApplication.isPlaying)throw new InvalidOperationException("Idle Edit Mode required");
            manifest=ReadManifest();
            var requested=spriteKeys==null?null:new HashSet<string>(spriteKeys,StringComparer.Ordinal);
            var completed=requested==null?manifest.Entries:manifest.Entries.Where(e=>requested.Contains(e.Key)).ToList();
            if(completed.Count==0 || requested!=null && completed.Count!=requested.Count)
                throw new ArgumentException("All requested sprite keys must have a planned export entry");
            if(completed.Any(e=>!e.Complete))throw new InvalidOperationException("Incomplete export");
            ResourcesDictionaryBuilder.BuildResourcesDictionary();ResourceApi.EditorOperation.RefreshResourcesIndex();
            return (requested==null?Summary("complete"):"Scoped export complete: "+completed.Count+" PNGs")+
                "; source PNG bytes="+completed.Sum(e=>e.SourceBytes)+"; runtime PNG bytes="+completed.Sum(e=>e.OutputBytes);
        }
        [Serializable] private sealed class ImportCheck
        {
            public string Key,Guid,Format,Error;
            public int Width,Height,MipCount;
            public long TextureBytes;
            public bool Readable;
        }
        [Serializable] private sealed class Checks { public List<ImportCheck> Entries=new(); }
        public static string VerifyImports(int start,int count)
        {
            if(running || EditorApplication.isPlaying)throw new InvalidOperationException("Idle Edit Mode required");
            var data=ReadManifest();var checks=new Checks();
            foreach(var e in data.Entries.Skip(start).Take(count))
            {
                var check=new ImportCheck{Key=e.Key,Guid=AssetDatabase.AssetPathToGUID(e.RuntimePath)};
                bool loaded=AssetDatabase.IsMainAssetAtPathLoaded(e.RuntimePath);
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(e.RuntimePath);
                try
                {
                    if(texture==null)throw new InvalidOperationException("Missing imported texture");
                    var size=ReadSize(e.RuntimePath);
                    if(size.x!=e.Width || size.y!=e.Height || check.Guid!=e.Guid)throw new InvalidOperationException("PNG size or GUID mismatch");
                    check.Width=texture.width;check.Height=texture.height;check.MipCount=texture.mipmapCount;
                    check.Format=texture.format.ToString();check.Readable=texture.isReadable;
                    check.TextureBytes=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
                    if(string.IsNullOrEmpty(e.PreserveReason) && (texture.width!=e.Width || texture.height!=e.Height))throw new InvalidOperationException("Importer changed derivative dimensions");
                    if(check.Readable)throw new InvalidOperationException("Unexpected CPU-readable texture copy");
                }
                catch(Exception error){check.Error=error.Message;}
                finally{if(!loaded && texture!=null)Resources.UnloadAsset(texture);}
                checks.Entries.Add(check);
            }
            string folder="AutoDoc/Temp/AnimationResolution20261025/";Directory.CreateDirectory(folder);
            File.WriteAllText(folder+"imports-"+start.ToString("D5")+".json",JsonUtility.ToJson(checks,true));
            return checks.Entries.Count+" imports verified; failures="+checks.Entries.Count(c=>c.Error!=null);
        }
    }
}
