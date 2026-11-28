using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;

namespace BbxCommon.Internal
{
    public static partial class ResourceManager
    {
        private sealed class AnimationEntry
        {
            internal string Key;
            internal int Generation, References;
            internal bool Retired;
            internal long Bytes;
            internal FrameAnimationRuntime Runtime;
            internal FrameAnimationAsset Author;
            internal readonly UniTaskCompletionSource<FrameAnimationRuntime> Completion = new();
            internal readonly List<SpriteRecord> Sprites = new();
            internal LinkedListNode<AnimationEntry> Idle;
        }
        private sealed class TextureRecord
        {
            internal Texture2D Texture;
            internal int Records, AnimationRecords;
            internal long Bytes;
            internal bool Owned, Pinned;
            internal readonly List<Sprite> UnusedImportedSprites=new();
        }
        private sealed class SpriteRecord
        {
            internal string Key, Identity;
            internal Sprite Sprite;
            internal TextureRecord Texture;
            internal int References;
            internal bool Owned, Pinned, AnimationTracked;
            internal readonly List<string> Aliases=new();
        }
        private sealed class PendingDestroy
        {
            internal UnityEngine.Object Object;
            internal long Bytes;
        }

        private static readonly Dictionary<string, AnimationEntry> animations = new(StringComparer.Ordinal);
        private static readonly HashSet<AnimationEntry> animationEntries = new();
        private static readonly LinkedList<AnimationEntry> idleAnimations = new();
        // This replaces the original Sprite cache, and is shared by legacy LoadSprite and animation leases.
        private static readonly Dictionary<string, SpriteRecord> spriteRecords = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, UniTaskCompletionSource<SpriteRecord>> spriteLoading = new(StringComparer.Ordinal);
        private static readonly Dictionary<int, SpriteRecord> spriteInstances = new();
        private static readonly Dictionary<int, TextureRecord> textureRecords = new();
        private static readonly List<PendingDestroy> pendingDestruction = new();
        private static readonly Dictionary<string, FrameAnimationAsset> animationDefinitions = new(StringComparer.Ordinal);
        private static readonly HashSet<string> retiredAnimationKeys=new(StringComparer.Ordinal);
        private static readonly HashSet<string> animationSpriteKeys = new(StringComparer.Ordinal);
        private static int animationGeneration;
        private static long runtimeBytes, textureBytes, spriteBytes, reservedBytes, pendingBytes;
        private static long animationHits, animationLoads, animationEvictions, spriteLoads;
        private static long animationBudget = 256L * 1024 * 1024;
        private static float trimRatio = .8f;
        private static int prepareBatch = 4;
        private static bool lowMemoryRegistered, trimming;
        private static readonly Queue<SpriteRecord> animationReleaseQueue=new();
        private static bool maintenanceRunning, trimAllRequested, trimToTargetRequested;
        private static int prepareOperations;
        private static bool prepareResetScheduled;
        private static readonly ProfilerMarker animationBudgetMarker=new("BbxCommon.Animation.Budget");
        private static readonly ProfilerMarker animationDecodeMarker=new("BbxCommon.Animation.Decode");
        private static readonly ProfilerMarker animationReleaseMarker=new("BbxCommon.Animation.Release");

        internal static async UniTask NextAnimationTick()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                var source = new UniTaskCompletionSource();
                UnityEditor.EditorApplication.CallbackFunction resume=null;
                resume=()=>{UnityEditor.EditorApplication.update-=resume;source.TrySetResult();};
                UnityEditor.EditorApplication.update+=resume;
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
                await source.Task;
                return;
            }
#endif
            await UniTask.Yield();
        }

        // Edit Mode does not continuously drain UnitySynchronizationContext's Task continuations.
        // Poll completed worker I/O from the same Editor/player-loop channel instead of awaiting a Task on that context.
        private static async UniTask<T> ReadAnimationFile<T>(Func<T> read)
        {
            var work=Task.Run(read);
            while(!work.IsCompleted)await NextAnimationTick();
            return work.GetAwaiter().GetResult();
        }
        private static async UniTask WaitAnimationPrepareSlot()
        {
            while(prepareOperations>=prepareBatch)await NextAnimationTick();
            prepareOperations++;
            if(!prepareResetScheduled)ResetAnimationPrepareSlots().Forget();
        }
        private static async UniTaskVoid ResetAnimationPrepareSlots()
        {
            prepareResetScheduled=true;await NextAnimationTick();
            prepareOperations=0;prepareResetScheduled=false;
        }

        internal static void RegisterAnimationDefinition(FrameAnimationAsset asset)
        {
            retiredAnimationKeys.Remove(asset.ResourceKey);
            animationDefinitions[asset.ResourceKey] = asset;
            foreach (var frame in asset.Sequence.Frames) animationSpriteKeys.Add(frame.SpriteKey);
        }

        internal static bool IsAnimationSprite(string key) => key != null && animationSpriteKeys.Contains(key);

        internal static void ConfigureAnimationCache(FrameAnimationCacheSettings settings)
        {
            settings.Validate(); animationBudget = settings.BudgetBytes; trimRatio = settings.TrimTargetRatio;
            prepareBatch = settings.MaxPrepareOperationsPerTick;
            TrimUnusedAnimations(false);
        }

        internal static void RetireAnimation(string key)
        {
            retiredAnimationKeys.Add(key);
            animationDefinitions.Remove(key);
            if (animations.TryGetValue(key, out var entry))
            {
                animations.Remove(key); entry.Retired = true;
                if (entry.References == 0 && entry.Runtime != null) EvictAnimation(entry);
            }
        }

        private static void InvalidateAnimationIndex()
        {
            animationGeneration++;
            foreach (var entry in animations.Values) entry.Retired = true;
            animations.Clear();
            TrimUnusedAnimations(true);
        }

        internal static bool TryGetAnimationSequence(string key, out FrameAnimationSequence sequence)
        {
            if (animations.TryGetValue(key, out var entry) && entry.Runtime != null && !entry.Retired)
            { sequence = entry.Runtime.Sequence; return true; }
            sequence = null; return false;
        }

        internal static bool TryAcquirePreparedAnimation(string key, out AnimationLease lease)
        {
            if(Application.isPlaying && retiredAnimationKeys.Contains(key)){lease=null;return false;}
            if (animations.TryGetValue(key, out var entry) && entry.Runtime != null && !entry.Retired)
            {
                RetainAnimation(entry); animationHits++;
                lease = new AnimationLease(entry.Runtime, () => ReleaseAnimation(entry)); return true;
            }
            lease = null; return false;
        }

        internal static async UniTask<AnimationLease> AcquireAnimationAsync(string key, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested(); Init();
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Empty animation resource key");
            if(Application.isPlaying && retiredAnimationKeys.Contains(key))throw new InvalidOperationException("Animation data group is unloaded: "+key);
            if (!lowMemoryRegistered) { Application.lowMemory += OnAnimationLowMemory; lowMemoryRegistered = true; }
            if (!animations.TryGetValue(key, out var entry))
            {
                entry = new AnimationEntry { Key = key, Generation = animationGeneration, References = 1 };
                animations.Add(key, entry); animationEntries.Add(entry);
                PrepareAnimation(entry).Forget();
            }
            else { RetainAnimation(entry); animationHits++; }
            try
            {
                var value = await entry.Completion.Task.AttachExternalCancellation(cancellation);
                cancellation.ThrowIfCancellationRequested();
                return new AnimationLease(value, () => ReleaseAnimation(entry));
            }
            catch { ReleaseAnimation(entry); throw; }
        }

        private static void RetainAnimation(AnimationEntry entry)
        {
            entry.References++;
            if (entry.Idle != null) { idleAnimations.Remove(entry.Idle); entry.Idle = null; }
        }
        private static void ReleaseAnimation(AnimationEntry entry)
        {
            if (entry.References <= 0) throw new InvalidOperationException("Animation lease underflow");
            entry.References--;
            if (entry.References != 0 || entry.Runtime == null) return;
            if (entry.Retired || animationBudget == 0 || entry.Bytes > animationBudget) EvictAnimation(entry);
            else entry.Idle = idleAnimations.AddLast(entry);
            TrimUnusedAnimations(false);
        }

        private static async UniTaskVoid PrepareAnimation(AnimationEntry entry)
        {
            const long reservation = 1024;
            reservedBytes += reservation;
            try
            {
                TrimUnusedAnimations(false);
                if (!m_FileDic.TryGetValue(entry.Key, out var files) || files.Count == 0)
                    throw new InvalidOperationException("Missing animation: " + entry.Key);
                var file = files[0];
                FrameAnimationAsset author = null;
                if (!animationDefinitions.TryGetValue(entry.Key, out author))
                {
                    foreach (var candidate in files)
                        if (candidate.FileSource == EFileSource.Resources)
                        {
                            var request=Resources.LoadAsync<FrameAnimationAsset>(candidate.Path);
                            while(!request.isDone)await NextAnimationTick();
                            author=request.asset as FrameAnimationAsset;
                            if(author!=null)break;
                        }
                }
                FrameAnimationSequence source;
                string id;
                if (file.FileSource == EFileSource.Directory)
                {
                    if (!file.Path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Directory animations require a FrameAnimation JSON document: " + file.Path);
                    string json = await ReadAnimationFile(() => File.ReadAllText(file.Path, System.Text.Encoding.UTF8));
                    var document = JsonUtility.FromJson<FrameAnimationDocument>(json); document.Validate();
                    source = document.Sequence; id = document.Id;
                    author?.ValidatePreparedSequence(source);
                }
                else
                {
                    if (author == null)
                    {
                        var request = Resources.LoadAsync<FrameAnimationAsset>(file.Path);
                        while (!request.isDone) await NextAnimationTick();
                        author = request.asset as FrameAnimationAsset;
                    }
                    if (author == null) throw new InvalidOperationException("Not a frame animation asset: " + entry.Key);
                    author.Validate(); source = author.Sequence; id = author.Id;
                }
                var sequence = source.Copy(); sequence.Validate(id);
                List<FrameAnimationDependency> extendedDependencies=null;
                if(author!=null)foreach(var dependency in author.AdditionalDependencies)
                {
                    extendedDependencies??=new List<FrameAnimationDependency>(sequence.Dependencies);
                    extendedDependencies.Add(dependency);
                }
                if(extendedDependencies!=null){sequence.Dependencies=extendedDependencies.ToArray();sequence.Validate(id);}
                var sprites = new Sprite[sequence.Frames.Length];
                var unique = new Dictionary<string, SpriteRecord>(StringComparer.Ordinal);
                for (int i = 0; i < sprites.Length; i++)
                {
                    string key = sequence.Frames[i].SpriteKey;
                    animationSpriteKeys.Add(key);
                    if (!unique.TryGetValue(key, out var record))
                    {
                        record = await AcquireSpriteRecordAsync(key, entry.Generation);
                        unique.Add(key, record); entry.Sprites.Add(record);
                    }
                    sprites[i] = record.Sprite;
                    if ((i + 1) % prepareBatch == 0) await NextAnimationTick();
                }
                var taskKeys = new HashSet<string>(StringComparer.Ordinal);
                var sounds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var evt in sequence.Events)
                {
                    if (taskKeys.Add(evt.TaskKey) && !TaskApi.PreloadTaskDefinition(evt.TaskKey))
                        throw new InvalidOperationException("Missing animation Task: " + evt.TaskKey);
                    var error = TaskApi.ValidateImmediateDefinition(evt.TaskKey, author?.EventContextType ?? typeof(TaskContextFrameAnimationEvent),
                        (type,fields)=>
                        {
                            if(type==typeof(TaskOnceFrameAnimationSound))
                                foreach(var field in fields)
                                    if(field.FieldName==nameof(TaskOnceFrameAnimationSound.Key))
                                    {
                                        if(field.ValueSource==ETaskFieldValueSource.Value && !string.IsNullOrWhiteSpace(field.Value))sounds.Add(field.Value);
                                        else if(field.ValueSource==ETaskFieldValueSource.Blackboard)AddAnimationAudioDependencies(evt,field.Value,sounds);
                                    }
                            return null;
                        });
                    if (error != null) throw new InvalidOperationException(id + ": " + error);
                }
                foreach(var dependency in sequence.Dependencies)
                {
                    switch(dependency.Kind)
                    {
                        case FrameAnimationDependencyKind.Audio:sounds.Add(dependency.Key);break;
                        case FrameAnimationDependencyKind.Task:
                            if(!TaskApi.PreloadTaskDefinition(dependency.Key))throw new InvalidOperationException("Missing animation dependency Task: "+dependency.Key);
                            break;
                        case FrameAnimationDependencyKind.Sprite:
                            if(!unique.ContainsKey(dependency.Key))
                            {
                                var record=await AcquireSpriteRecordAsync(dependency.Key,entry.Generation);
                                unique.Add(dependency.Key,record);entry.Sprites.Add(record);
                            }
                            break;
                    }
                }
                foreach (var key in sounds)
                {
                    var audio = await LoadAudio(key);
                    if (audio == null) throw new InvalidOperationException("Missing animation sound: " + key);
                    if (audio.loadState == AudioDataLoadState.Unloaded && !audio.LoadAudioData())
                        throw new InvalidOperationException("Cannot load animation audio data: " + key);
                    while (audio.loadState == AudioDataLoadState.Loading) await NextAnimationTick();
                    if (audio.loadState == AudioDataLoadState.Failed) throw new InvalidOperationException("Animation audio failed: " + key);
                }
                if(entry.Generation!=animationGeneration)throw new InvalidOperationException("Animation resource index changed during preparation: "+entry.Key);
                entry.Bytes = 256L + sprites.Length * 96L + sequence.Events.Length * 128L;
                runtimeBytes += entry.Bytes;
                entry.Runtime = new FrameAnimationRuntime(entry.Key, id, file.Path, entry.Generation, sequence, sprites);
                entry.Author=author;author?.BindPreparedRuntime(entry.Runtime);
                animationLoads++;
                entry.Completion.TrySetResult(entry.Runtime);
                if (entry.References == 0 && entry.Runtime!=null && entry.Idle==null && animationEntries.Contains(entry))
                {
                    if (entry.Retired || animationBudget==0) EvictAnimation(entry);
                    else entry.Idle = idleAnimations.AddLast(entry);
                }
            }
            catch (Exception error)
            {
                foreach (var sprite in entry.Sprites) animationReleaseQueue.Enqueue(sprite);
                entry.Sprites.Clear(); animationEntries.Remove(entry);
                EnsureAnimationMaintenance();
                if (animations.TryGetValue(entry.Key, out var current) && ReferenceEquals(current, entry)) animations.Remove(entry.Key);
                entry.Completion.TrySetException(error);
            }
            finally { reservedBytes -= reservation; TrimUnusedAnimations(false); }
        }

        private static void AddAnimationAudioDependencies(FrameAnimationEvent evt,string name, HashSet<string> sounds)
        {
                string key = evt.Injection.GetString(name);
                if (!string.IsNullOrEmpty(key)) sounds.Add(key);
                foreach (var pool in evt.RandomStrings)
                    if (pool.Key == name && pool.Values != null)
                        foreach (string value in pool.Values) sounds.Add(value);
        }

        private static void OnAnimationLowMemory() => TrimUnusedAnimations(true);
        internal static void TrimUnusedAnimations(bool all)
        {
            using var measure=animationBudgetMarker.Auto();
            trimAllRequested|=all;
            if (trimming) return;
            trimming = true;
            try
            {
                PrunePendingDestruction();
                long used = runtimeBytes + textureBytes + spriteBytes + pendingBytes;
                if(animationReleaseQueue.Count>0){EnsureAnimationMaintenance();return;}
                if(used+reservedBytes>animationBudget || animationBudget==0)trimToTargetRequested=true;
                if (!trimAllRequested && !trimToTargetRequested) return;
                long target = trimAllRequested ? 0 : (long)(animationBudget * trimRatio);
                while (idleAnimations.First != null && (trimAllRequested || runtimeBytes + textureBytes + spriteBytes + pendingBytes + reservedBytes > target))
                {
                    EvictAnimation(idleAnimations.First.Value);
                    if(animationReleaseQueue.Count>0)break;
                }
                if(idleAnimations.First==null)trimAllRequested=false;
                if(runtimeBytes+textureBytes+spriteBytes+pendingBytes+reservedBytes<=target)trimToTargetRequested=false;
            }
            finally { trimming = false; }
        }
        private static void EvictAnimation(AnimationEntry entry)
        {
            if (entry.References != 0 || entry.Runtime == null) return;
            if (entry.Idle != null) { idleAnimations.Remove(entry.Idle); entry.Idle = null; }
            if (animations.TryGetValue(entry.Key, out var current) && ReferenceEquals(current, entry)) animations.Remove(entry.Key);
            animationEntries.Remove(entry);
            entry.Author?.ClearPreparedRuntime(entry.Runtime);entry.Author=null;
            runtimeBytes -= entry.Bytes; entry.Runtime = null;
            foreach (var sprite in entry.Sprites) animationReleaseQueue.Enqueue(sprite);
            entry.Sprites.Clear(); animationEvictions++;
            EnsureAnimationMaintenance();
        }

        private static void EnsureAnimationMaintenance()
        {
            if(!maintenanceRunning)DrainAnimationReleases().Forget();
        }
        private static async UniTaskVoid DrainAnimationReleases()
        {
            maintenanceRunning=true;
            try
            {
                do
                {
                    await NextAnimationTick();
                    for(int i=0;i<prepareBatch && animationReleaseQueue.Count>0;i++)
                        ReleaseSpriteRecord(animationReleaseQueue.Dequeue());
                    if(animationReleaseQueue.Count==0)TrimUnusedAnimations(false);
                }while(animationReleaseQueue.Count>0);
            }
            finally{maintenanceRunning=false;}
        }

        internal static AnimationCacheStats GetAnimationStats()
        {
            PrunePendingDestruction();
            long external = 0; foreach (var texture in textureRecords.Values) if (texture.Pinned && texture.AnimationRecords>0) external += texture.Bytes;
            int active = 0; foreach (var entry in animationEntries) if (entry.References > 0) active++;
            return new AnimationCacheStats { BudgetBytes = animationBudget, UsedBytes = runtimeBytes + textureBytes + spriteBytes + pendingBytes,
                ReservedBytes = reservedBytes, PendingReleaseBytes = pendingBytes, ExternalBytes = external,
                Animations = animationEntries.Count, ActiveAnimations = active, IdleAnimations = idleAnimations.Count,
                SpriteRecords = spriteInstances.Count, TextureRecords = textureRecords.Count,
                Hits = animationHits, Loads = animationLoads, Evictions = animationEvictions, SpriteLoads = spriteLoads };
        }

        private static string SpriteIdentity(string key, int generation) => generation + ":" + key;

        internal static Sprite LoadSprite(string key)
        {
            Init();
            if (string.IsNullOrEmpty(key)) return null;
            string identity = SpriteIdentity(key, animationGeneration);
            if (!spriteRecords.TryGetValue(identity, out var record))
            {
                if (!m_FileDic.TryGetValue(key, out var files) || files.Count == 0) return null;
                var file = files[0]; Sprite sprite = null; Texture2D texture = null; bool ownTexture = false, ownSprite = false;
                if (file.FileSource == EFileSource.Resources)
                { sprite = Resources.Load<Sprite>(file.Path); if (sprite == null) texture = Resources.Load<Texture2D>(file.Path); }
                else
                {
                    texture = DecodeAnimationTexture(File.ReadAllBytes(file.Path), key); ownTexture = true;
                }
                if (sprite == null && texture != null)
                { sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f)); sprite.name = key; ownSprite = true; }
                if (sprite == null) return null;
                record = RegisterSprite(key, identity, sprite, ownSprite, ownTexture);
            }
            record.Pinned = true; record.Texture.Pinned = true;
            return record.Sprite;
        }

        internal static bool TryGetPreparedAnimationSprite(string key, out Sprite sprite)
        {
            if (key != null && spriteRecords.TryGetValue(SpriteIdentity(key, animationGeneration), out var record) && record.Sprite != null)
            { sprite = record.Sprite; return true; }
            sprite = null; return false;
        }
        internal static AnimationSpriteLease RetainAnimationSprite(Sprite sprite)
        {
            if (sprite == null || !spriteInstances.TryGetValue(sprite.GetInstanceID(), out var record)) return null;
            record.References++;
            return new AnimationSpriteLease(sprite, () => ReleaseSpriteRecord(record));
        }

        internal static async UniTask<AnimationSpriteLease> AcquireAnimationSpriteAsync(string key)
        {
            Init();
            var record=await AcquireSpriteRecordAsync(key,animationGeneration);
            return new AnimationSpriteLease(record.Sprite,()=>ReleaseSpriteRecord(record));
        }

        private static async UniTask<SpriteRecord> AcquireSpriteRecordAsync(string key, int generation)
        {
            string identity = SpriteIdentity(key, generation);
            if (spriteRecords.TryGetValue(identity, out var record)) { TrackAnimationSprite(record);record.References++; return record; }
            if (!spriteLoading.TryGetValue(identity, out var loading))
            {
                loading = new UniTaskCompletionSource<SpriteRecord>();
                spriteLoading.Add(identity, loading);
                CompleteSpriteLoad(key, identity, loading).Forget();
            }
            try { record = await loading.Task; TrackAnimationSprite(record);record.References++; return record; }
            finally
            {
                if(spriteLoading.TryGetValue(identity,out var current) && current.Equals(loading))spriteLoading.Remove(identity);
            }
        }

        private static async UniTask CompleteSpriteLoad(string key, string identity, UniTaskCompletionSource<SpriteRecord> completion)
        {
            try { completion.TrySetResult(await LoadSpriteRecord(key, identity)); }
            catch (OperationCanceledException error) { completion.TrySetCanceled(error.CancellationToken); }
            catch (Exception error) { completion.TrySetException(error); }
        }

        private static async UniTask<SpriteRecord> LoadSpriteRecord(string key, string identity)
        {
            if (!m_FileDic.TryGetValue(key, out var files) || files.Count == 0) throw new InvalidOperationException("Missing animation sprite: " + key);
            var file = files[0]; Sprite sprite = null; Texture2D texture = null;
            bool ownTexture = false, ownSprite = false;
            try
            {
                if (file.FileSource == EFileSource.Resources)
                {
                    await WaitAnimationPrepareSlot();
                    var request = Resources.LoadAsync<Sprite>(file.Path);
                    while (!request.isDone) await NextAnimationTick();
                    sprite = request.asset as Sprite;
                    if (sprite == null)
                    {
                        await WaitAnimationPrepareSlot();
                        var textureRequest = Resources.LoadAsync<Texture2D>(file.Path);
                        while (!textureRequest.isDone) await NextAnimationTick();
                        texture = textureRequest.asset as Texture2D;
                    }
                }
                else
                {
                    byte[] data = await ReadAnimationFile(() => File.ReadAllBytes(file.Path));
                    await WaitAnimationPrepareSlot();
                    texture = DecodeAnimationTexture(data, key); ownTexture = true;
                }
                if (sprite == null && texture != null)
                { sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f)); sprite.name = key; ownSprite = true; }
                if (sprite == null) throw new InvalidOperationException("Cannot load animation sprite: " + key);
                // Legacy LoadSprite can have completed while an async load was pending.
                if (spriteRecords.TryGetValue(identity, out var existing))
                {
                    if (ownSprite && sprite != existing.Sprite) DestroyAnimationObject(sprite, 0, true);
                    if (ownTexture && texture != existing.Texture.Texture) DestroyAnimationObject(texture, 0, true);
                    return HoldSpriteUntilWaitersResume(existing);
                }
                return HoldSpriteUntilWaitersResume(RegisterSprite(key, identity, sprite, ownSprite, ownTexture));
            }
            catch
            {
                if (ownSprite && sprite != null) DestroyAnimationObject(sprite, 0, true);
                if (ownTexture && texture != null) DestroyAnimationObject(texture, 0, true);
                throw;
            }
        }

        private static SpriteRecord HoldSpriteUntilWaitersResume(SpriteRecord record)
        {
            record.References++;
            ReleaseSpriteLoadHold(record).Forget();
            return record;
        }
        private static async UniTaskVoid ReleaseSpriteLoadHold(SpriteRecord record)
        {
            await NextAnimationTick();
            ReleaseSpriteRecord(record);
        }

        private static Texture2D DecodeAnimationTexture(byte[] data, string key)
        {
            using var measure=animationDecodeMarker.Auto();
            var texture = new Texture2D(2, 2) { name = key };
            if (texture.LoadImage(data)) return texture;
            DestroyAnimationObject(texture, 0, true); throw new InvalidOperationException("Invalid animation image: " + key);
        }

        private static SpriteRecord RegisterSprite(string key, string identity, Sprite sprite, bool ownSprite, bool ownTexture)
        {
            CancelPendingAssetUnload(sprite);
            CancelPendingAssetUnload(sprite.texture);
            // Different keys/versions can resolve to the same imported Sprite/Texture instance.
            if (spriteInstances.TryGetValue(sprite.GetInstanceID(), out var same))
            {spriteRecords[identity]=same;if(!same.Aliases.Contains(identity))same.Aliases.Add(identity);return same;}
            var texture = sprite.texture; int textureId = texture.GetInstanceID();
            if (!textureRecords.TryGetValue(textureId, out var dependency))
            {
                dependency = new TextureRecord { Texture = texture, Owned = ownTexture,
                    Bytes = AnimationTextureCost(texture) };
                textureRecords.Add(textureId, dependency);
            }
            dependency.Records++;
            dependency.UnusedImportedSprites.RemoveAll(value=>value==sprite);
            var record = new SpriteRecord { Key = key, Identity = identity, Sprite = sprite, Texture = dependency, Owned = ownSprite };
            record.Aliases.Add(identity);
            spriteRecords[identity] = record; spriteInstances.Add(sprite.GetInstanceID(), record);
            spriteLoads++;
            return record;
        }

        private static long AnimationTextureCost(Texture2D texture)
        {
            long storage=UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipChainSize(
                texture.width,texture.height,texture.graphicsFormat,texture.mipmapCount);
            // The Editor can materialize another native copy after the first async
            // load reports completion. Reserve it up front instead of rescanning per frame.
            long estimate=storage*(Application.isEditor || texture.isReadable?2L:1L)+512;
            return Math.Max(estimate,Math.Max(1,Profiler.GetRuntimeMemorySizeLong(texture)));
        }

        private static void TrackAnimationSprite(SpriteRecord record)
        {
            if(record.AnimationTracked)return;
            record.AnimationTracked=true;spriteBytes+=256;
            if(record.Texture.AnimationRecords++==0)textureBytes+=record.Texture.Bytes;
        }

        private static void ReleaseSpriteRecord(SpriteRecord record)
        {
            using var measure=animationReleaseMarker.Auto();
            if (record.References <= 0) throw new InvalidOperationException("Animation sprite lease underflow");
            record.References--;
            if (record.References != 0 || record.Pinned) return;
            foreach(var alias in record.Aliases)spriteRecords.Remove(alias);
            record.Aliases.Clear();
            spriteInstances.Remove(record.Sprite.GetInstanceID());
            if(record.AnimationTracked)spriteBytes-=256;
            var texture = record.Texture;
            if(record.Owned)DestroyAnimationObject(record.Sprite,record.AnimationTracked?256:0,true);
            else texture.UnusedImportedSprites.Add(record.Sprite);
            if(record.AnimationTracked && --texture.AnimationRecords==0)textureBytes-=texture.Bytes;
            if (--texture.Records == 0 && !texture.Pinned)
            {
                // An imported sprite can be a sub-asset of the same atlas as another
                // live sprite. Unload its imported objects only after the whole texture is idle.
                foreach(var sprite in texture.UnusedImportedSprites)DestroyAnimationObject(sprite,0,false);
                texture.UnusedImportedSprites.Clear();
                textureRecords.Remove(texture.Texture.GetInstanceID());
                DestroyAnimationObject(texture.Texture, texture.Bytes, texture.Owned);
            }
        }
        private static void DestroyAnimationObject(UnityEngine.Object value, long bytes, bool owned)
        {
            if (value == null) return;
            if (!owned)
            {
                Resources.UnloadAsset(value);
                // In the Editor the AssetDatabase can keep imported objects alive. Do not
                // report these native bytes as reclaimed until the object is actually gone.
                if(value!=null && bytes>0)
                {pendingDestruction.Add(new PendingDestroy{Object=value,Bytes=bytes});pendingBytes+=bytes;}
                return;
            }
#if UNITY_EDITOR
            if (!Application.isPlaying) { UnityEngine.Object.DestroyImmediate(value); return; }
#endif
            UnityEngine.Object.Destroy(value);
            pendingDestruction.Add(new PendingDestroy { Object = value, Bytes = bytes }); pendingBytes += bytes;
        }
        private static void PrunePendingDestruction()
        {
            for (int i = pendingDestruction.Count - 1; i >= 0; i--)
                if (pendingDestruction[i].Object == null)
                { pendingBytes -= pendingDestruction[i].Bytes; pendingDestruction.RemoveAt(i); }
        }
        private static void CancelPendingAssetUnload(UnityEngine.Object value)
        {
            // A native asset can be requested again before its unload completes.
            for(int i=pendingDestruction.Count-1;i>=0;i--)
                if(pendingDestruction[i].Object==value)
                {pendingBytes-=pendingDestruction[i].Bytes;pendingDestruction.RemoveAt(i);}
        }
    }
}
