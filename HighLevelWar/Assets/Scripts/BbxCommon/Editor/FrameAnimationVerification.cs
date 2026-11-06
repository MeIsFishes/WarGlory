#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace BbxCommon.Editor
{
    public static class FrameAnimationVerification
    {
        /// <summary>Checks complete-frame containment and stable framing without starting Play Mode.</summary>
        public static string VerifyPreviewLayout(FrameAnimationRuntime runtime = null)
        {
            Texture2D texture = null;
            Sprite tall = null, wide = null;
            int checks = 0;
            void Check(bool valid, string message)
            {
                if (!valid) throw new InvalidOperationException(message);
                checks++;
            }
            try
            {
                bool synthetic = runtime == null;
                if (synthetic)
                {
                    texture = new Texture2D(1024, 1024);
                    tall = Sprite.Create(texture, new Rect(0, 0, 400, 900), Vector2.one * .5f);
                    wide = Sprite.Create(texture, new Rect(0, 0, 900, 200), Vector2.one * .5f);
                    var sequence = new FrameAnimationSequence { Frames = new[]
                    {
                        new FrameAnimationFrame { SpriteKey = "tall", Scale = 2, Seconds = .1f,
                            Offset = new Vector2(0, -700), GroundMotion = new Vector2(30, -50) },
                        new FrameAnimationFrame { SpriteKey = "wide", Scale = .8f, Seconds = .1f,
                            Offset = new Vector2(-640, 360), GroundMotion = new Vector2(-15, 12) },
                        new FrameAnimationFrame { SpriteKey = "tall", Scale = .5f, Seconds = .1f,
                            Offset = new Vector2(950, 60), GroundMotion = new Vector2(-40, -12),
                            SourceUv = new Rect(.2f, .3f, .4f, .5f) }
                    } };
                    runtime = new FrameAnimationRuntime("preview-layout", "preview-layout", "verification", 0,
                        sequence, new[] { tall, wide, tall });
                }
                string before = JsonUtility.ToJson(runtime.Sequence);
                var bounds = FrameAnimationPreviewLayout.Bounds(runtime);
                if (synthetic)
                    Check((bounds.min - new Vector2(-1015, -452)).sqrMagnitude < .001f &&
                        (bounds.max - new Vector2(1010, 1650)).sqrMagnitude < .001f,
                        "Preview must include scale, both offset axes, ground motion and every frame.");
                foreach (var area in new[] { new Rect(0, 0, 460, 310), new Rect(17, 42, 140, 640),
                    new Rect(7, 9, 1000, 180), new Rect(0, 0, 320, 320), new Rect(0, 0, 32, 32) })
                {
                    var fit = new FrameAnimationPreviewLayout(area, bounds, 1, Vector2.zero);
                    Check((fit.Transform(bounds).center - area.center).sqrMagnitude < .001f,
                        "The entire animation must be centered in any viewport.");
                    for (int i = 0; i < runtime.FrameCount; i++)
                    {
                        var sprite = runtime.SpriteAt(i);
                        if (sprite == null) continue;
                        var frame = FrameAnimationPreviewLayout.FrameBounds(sprite.rect.size, runtime.Sequence.Frames[i]);
                        var image = fit.Transform(frame);
                        Check(image.xMin >= area.xMin + 11.99f && image.yMin >= area.yMin + 11.99f &&
                            image.xMax <= area.xMax - 11.99f && image.yMax <= area.yMax - 11.99f,
                            runtime.Id + ": frame " + i + " is cropped by the viewport.");
                        var pan = new Vector2(21, -37);
                        var moved = new FrameAnimationPreviewLayout(area, bounds, 1, pan).Transform(frame);
                        Check((moved.position - image.position - pan).sqrMagnitude < .001f && moved.size == image.size,
                            "Dragging must translate the fitted view without resizing frames.");
                        var enlarged = new FrameAnimationPreviewLayout(area, bounds, 2, Vector2.zero).Transform(frame);
                        Check((enlarged.size - image.size * 2).sqrMagnitude < .001f &&
                            (enlarged.center - area.center - (image.center - area.center) * 2).sqrMagnitude < .001f,
                            "Manual zoom must scale the complete view around its center.");
                    }
                }
                Check(before == JsonUtility.ToJson(runtime.Sequence), "Preview must not modify authoring data.");
                return "PASS " + runtime.Id + ": " + runtime.FrameCount + " frames, " + checks + " preview layout checks";
            }
            finally
            {
                if (tall != null) UnityEngine.Object.DestroyImmediate(tall);
                if (wide != null) UnityEngine.Object.DestroyImmediate(wide);
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        public static string Status { get; private set; } = "Not run";
        public static void Start()
        {
            if (Status == "Running") throw new InvalidOperationException("Animation verification is already running");
            Status = "Running"; Run().Forget();
        }
        private static async UniTaskVoid Run()
        {
            string report;
            try { report = await Internal.ResourceManager.VerifyFrameAnimations(); Status = "Passed"; }
            catch (Exception error) { report = File.ReadAllText("AutoDoc/Temp/FrameAnimationBaseline/verification.txt")+"\nFAIL " + error; Status = "Failed: " + error.Message; }
            Directory.CreateDirectory("AutoDoc/Temp/FrameAnimationBaseline");
            File.WriteAllText("AutoDoc/Temp/FrameAnimationBaseline/verification.txt", report);
        }
    }
}

namespace BbxCommon.Internal
{
    public static partial class ResourceManager
    {
        [Flags] private enum VerificationFlags { First=1,Second=4 }
        private sealed class VerificationAudio : IFrameAnimationAudioOutput
        {
            internal string Key;
            internal float Volume;
            internal int Count;
            public void PlayAnimationAudio(string key, float volume) { Key = key; Volume = volume; Count++; }
        }

        internal static async UniTask<string> VerifyFrameAnimations()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Verification requires Edit Mode");
            Init();
            Directory.CreateDirectory("AutoDoc/Temp/FrameAnimationBaseline");
            File.WriteAllText("AutoDoc/Temp/FrameAnimationBaseline/verification.txt","Running\n");
            var checks = new List<string>();
            void Check(bool valid, string message)
            {
                if (!valid) throw new InvalidOperationException(message);
                checks.Add("PASS " + message);
                File.AppendAllText("AutoDoc/Temp/FrameAnimationBaseline/verification.txt","PASS "+message+"\n");
            }
            Check(TaskDefinitionValidation.IsEnumValueValid(typeof(VerificationFlags),(VerificationFlags)5) &&
                !TaskDefinitionValidation.IsEnumValueValid(typeof(VerificationFlags),(VerificationFlags)3) &&
                !TaskDefinitionValidation.IsEnumValueValid(typeof(DayOfWeek),(DayOfWeek)999),
                "definition validation accepts declared flag combinations and rejects unknown bits or plain enum values");
            var sequence = new FrameAnimationSequence
            {
                Frames = new[] { new FrameAnimationFrame { SpriteKey = "a", Seconds = .08f },
                    new FrameAnimationFrame { SpriteKey = "b", Seconds = .07f }, new FrameAnimationFrame { SpriteKey = "c", Seconds = .06f } }
            };
            sequence.Validate("Timing");
            Check(sequence.FrameAt(.18f) == 2 && sequence.FrameAt(-1) == 0 && sequence.FrameAt(10) == 2, "variable duration and clamped sampling");
            Check(sequence.FrameAt(sequence.TimeAt(1)) == 1 && sequence.LoopFrameAt(2.1f) == 6, "boundary and looping data queries");
            bool invalid = false;
            sequence.Frames[0].Seconds = -1;
            try { sequence.Validate("Invalid"); } catch (ArgumentException) { invalid = true; }
            Check(invalid, "invalid durations rejected"); sequence.Frames[0].Seconds = .08f; sequence.Validate("Timing");
            invalid = false; sequence.Frames[0].SourceUv = new Rect(-1, 0, 1, 1);
            try { sequence.Validate("Invalid"); } catch (ArgumentException) { invalid = true; }
            Check(invalid, "invalid UV rejected"); sequence.Frames[0].SourceUv = new Rect(0, 0, 1, 1); sequence.Validate("Timing");
            var copy = sequence.Copy(); copy.Frames[0].Seconds = .5f;
            Check(sequence.Frames[0].Seconds == .08f, "prepared data is detached from authoring frame objects");

            var context = TaskApi.CreateContext<TaskContextFrameAnimationEvent>();
            var audio = new VerificationAudio();
            try
            {
                context.AudioOutput = audio;
                var entry = new FrameAnimationEvent { Frame = 1, TaskKey = "FrameAnimationSound",
                    Parameters = "Audio.Key,string,fallback;Audio.Volume,float,0.4",
                    RandomStrings = new[] { new FrameAnimationRandomString { Key = "Audio.Key", Values = new[] { "chosen" } } } };
                entry.Validate("Event", 3);
                Check(FrameAnimationEventInvoker.Invoke(entry, context, new System.Random(1)) == ETaskRunState.Succeeded &&
                    audio.Key == "chosen" && audio.Volume == .4f && context.Frame == 1, "generic Context and sound graph without Crown dependencies");
                FrameAnimationEventInvoker.Prepare(entry, context, new System.Random(1));
                context.SetBlackBoardDoubleValue("Audio.Volume", .2);
                FrameAnimationEventInvoker.InvokePrepared(entry, context);
                Check(audio.Volume == .2f, "caller values can be injected after asset parameters without a closure");
                Check(TaskApi.ValidateImmediateDefinition("CrownAnimationSound", typeof(TaskContextFrameAnimationEvent)) != null,
                    "a generic Context is not accepted by a graph bound to a business Context");
                context.AudioOutput = null; invalid = false;
                try { FrameAnimationEventInvoker.Invoke(entry, context); } catch (InvalidOperationException) { invalid = true; }
                Check(invalid, "missing audio output rejected");
            }
            finally { context.CollectToPool(); }
            var recycled = TaskApi.CreateContext<TaskContextFrameAnimationEvent>();
            Check(recycled.Animation == null && recycled.AudioOutput == null && recycled.Frame == 0, "pooled generic Context resets all owned fields");
            recycled.CollectToPool();

            var owned = new List<AnimationLease>();
            var saved = new Dictionary<string, List<FileInfo>>();
            long savedBudget = animationBudget; float savedRatio = trimRatio; int savedBatch = prepareBatch;
            string prefix = "__FrameAnimationVerify_" + Guid.NewGuid().ToString("N");
            string directory = "AutoDoc/Temp/FrameAnimationBaseline/resource-fixtures"; Directory.CreateDirectory(directory);
            string aliasA = prefix + "_ImageA", aliasB = prefix + "_ImageB", keyA = prefix + "_A", keyB = prefix + "_B", keyBad = prefix + "_Bad";
            var nativeAuthor = UnityEditor.AssetDatabase.LoadAssetAtPath<FrameAnimationAsset>("Assets/Resources/Crown/Data/Animations/Empire_PeasantLevy_PrimaryAttack_Light.asset");
            Check(nativeAuthor != null && nativeAuthor.Sequence.Frames != null && nativeAuthor.Sequence.Frames.Length > 0 &&
                !string.IsNullOrWhiteSpace(nativeAuthor.Sequence.Frames[0].SpriteKey), "current authored image fixture has a valid frame key");
            var native = GetFirstFile(nativeAuthor.Sequence.Frames[0].SpriteKey);
            Check(!string.IsNullOrEmpty(native.Path) && native.FileSource == EFileSource.Resources, "real Resources image fixture exists");
            void Set(string key, List<FileInfo> files)
            {
                if (!saved.ContainsKey(key)) saved[key] = m_FileDic.TryGetValue(key, out var old) ? old : null;
                m_FileDic[key] = files;
            }
            void Document(string key, params string[] images)
            {
                var frames = new FrameAnimationFrame[images.Length];
                for (int i = 0; i < frames.Length; i++) frames[i] = new FrameAnimationFrame { SpriteKey = images[i], Seconds = .1f };
                var doc = new FrameAnimationDocument { Id = key, Sequence = new FrameAnimationSequence { Frames = frames } };
                string path = Path.GetFullPath(directory + "/" + key + ".json");
                File.WriteAllText(path, JsonUtility.ToJson(doc));
                Set(key, new List<FileInfo> { new(path, EFileSource.Directory) });
            }
            AnimationLease Own(AnimationLease value) { owned.Add(value); return value; }
            try
            {
                TrimUnusedAnimations(true);
                while(maintenanceRunning)await NextAnimationTick();
                animationBudget = 0; prepareBatch = 1;
                Set(aliasA, new List<FileInfo> { native }); Set(aliasB, new List<FileInfo> { native });
                Document(keyA, aliasA, aliasA); Document(keyB, aliasB);
                // Exhaust this tick's prepare slot so both consumers join the same unfinished sprite load.
                await WaitAnimationPrepareSlot();
                var sharedFirst = AcquireSpriteRecordAsync(aliasA, animationGeneration);
                var sharedSecond = AcquireSpriteRecordAsync(aliasA, animationGeneration);
                bool sharedPending = spriteLoading.ContainsKey(SpriteIdentity(aliasA, animationGeneration));
                SpriteRecord sharedRecord = null, sharedOther = null;
                try
                {
                    sharedRecord = await sharedFirst;
                    sharedOther = await sharedSecond;
                    Check(sharedPending, "shared sprite fixture has an unfinished load before either waiter resumes");
                    Check(ReferenceEquals(sharedRecord, sharedOther) && sharedRecord.References >= 2,
                        "independent pending sprite consumers complete with the same record and separate references");
                }
                finally
                {
                    if (sharedRecord != null) ReleaseSpriteRecord(sharedRecord);
                    if (sharedOther != null) ReleaseSpriteRecord(sharedOther);
                }
                await NextAnimationTick();
                while(maintenanceRunning)await NextAnimationTick();
                var before = GetAnimationStats();
                using var cancel = new CancellationTokenSource();
                var first = AcquireAnimationAsync(keyA, cancel.Token);
                var second = AcquireAnimationAsync(keyA, default);
                cancel.Cancel();
                var a = Own(await second);
                invalid = false;
                try { Own(await first); } catch (OperationCanceledException) { invalid = true; }
                Check(invalid && GetAnimationStats().Loads == before.Loads + 1, "concurrent preparation is deduplicated and one consumer can cancel independently");
                var b = Own(await AcquireAnimationAsync(keyB, default));
                Check(a.Runtime.SpriteAt(0) == b.Runtime.SpriteAt(0) && GetAnimationStats().TextureRecords == before.TextureRecords + 1,
                    "same native Sprite and Texture are deduplicated across resource aliases and animations");
                Check(GetAnimationStats().OverBudget && GetAnimationStats().ActiveAnimations >= 2, "zero budget preserves active animations and reports soft overflow");
                var liveSprite = a.Runtime.SpriteAt(0);
                var liveTexture = liveSprite.texture;
                using var visible = RetainAnimationSprite(liveSprite);
                a.Dispose(); a.Dispose();
                Check(b.Runtime.SpriteAt(0) != null, "eviction and repeated Dispose cannot invalidate another animation");
                b.Dispose(); TrimUnusedAnimations(true);
                Check(liveSprite != null, "a static or paused visible frame survives eviction of its animation");
                visible.Dispose();
                while(maintenanceRunning)await NextAnimationTick();
                Check(GetAnimationStats().TextureRecords == before.TextureRecords, "last visible frame release removes unpinned native ownership records");
                checks.Add("MEASURE imported texture destroyed="+(liveTexture==null)+" pendingBytes="+GetAnimationStats().PendingReleaseBytes+" (Editor AssetDatabase may retain imported objects)");

                string png=Path.GetFullPath(directory+"/owned.png");
                var ownedTexture=new Texture2D(8,8);
                File.WriteAllBytes(png,ownedTexture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(ownedTexture);
                Set(aliasA,new List<FileInfo>{new(png,EFileSource.Directory)});
                var decoded=Own(await AcquireAnimationAsync(keyA,default));
                var decodedSprite=decoded.Runtime.SpriteAt(0);var decodedTexture=decodedSprite.texture;
                var decodedVisible=RetainAnimationSprite(decodedSprite);decoded.Dispose();
                await NextAnimationTick();
                Check(decodedTexture!=null,"directory PNG texture remains alive while its last static frame is visible");
                decodedVisible.Dispose();while(maintenanceRunning)await NextAnimationTick();
                Check(decodedSprite==null && decodedTexture==null,"last directory image lease actually destroys its Sprite and decoded Texture");
                Set(aliasA,new List<FileInfo>{native});

                var atlas=new Texture2D(8,8);
                var region1=Sprite.Create(atlas,new Rect(0,0,4,8),new Vector2(.5f,.5f));
                var region2=Sprite.Create(atlas,new Rect(4,0,4,8),new Vector2(.5f,.5f));
                var record1=RegisterSprite(prefix+"Atlas1",SpriteIdentity(prefix+"Atlas1",animationGeneration),region1,true,true);
                var record2=RegisterSprite(prefix+"Atlas2",SpriteIdentity(prefix+"Atlas2",animationGeneration),region2,true,true);
                TrackAnimationSprite(record1);TrackAnimationSprite(record2);record1.References++;record2.References++;
                ReleaseSpriteRecord(record1);
                Check(atlas!=null && region2!=null,"distinct sprites sharing one atlas keep the texture alive until the final sprite lease");
                ReleaseSpriteRecord(record2);
                Check(atlas==null && region1==null && region2==null,"final shared atlas lease destroys its owned texture exactly once");

                var c = Own(await AcquireAnimationAsync(keyA, default));
                float oldDuration = c.Runtime.Duration; int oldGeneration = c.Runtime.Generation;
                Document(keyA, aliasA, aliasA, aliasA);
                InvalidateAnimationIndex();
                var fresh = Own(await AcquireAnimationAsync(keyA, default));
                Check(c.Runtime.Generation == oldGeneration && fresh.Runtime.Generation != oldGeneration &&
                    c.Runtime.Duration == oldDuration && fresh.Runtime.FrameCount == 3, "index refresh creates a new immutable version while old leases remain valid");
                c.Dispose(); fresh.Dispose(); TrimUnusedAnimations(true);
                while(maintenanceRunning)await NextAnimationTick();

                Document(keyBad, aliasA, prefix + "_MissingImage"); invalid = false;
                try { Own(await AcquireAnimationAsync(keyBad, default)); } catch (InvalidOperationException) { invalid = true; }
                Check(invalid && !TryAcquirePreparedAnimation(keyBad, out _), "partial load failure removes the entry and releases acquired dependencies");
                Document(keyBad, aliasA);
                var retry = Own(await AcquireAnimationAsync(keyBad, default));
                Check(retry.Runtime.FrameCount == 1, "a failed resource can be repaired and retried"); retry.Dispose();
                while(maintenanceRunning)await NextAnimationTick();

                animationBudget = GetAnimationStats().PendingReleaseBytes + 64 * 1024 * 1024;
                var idle = Own(await AcquireAnimationAsync(keyB, default)); idle.Dispose();
                Check(TryAcquirePreparedAnimation(keyB, out var hit), "released animations are reusable from the idle cache");
                Own(hit).Dispose();
                long hits = animationHits; var warm = Own(await AcquireAnimationAsync(keyB, default));
                Check(animationHits == hits + 1, "a warm request uses the prepared memory artifact");
                warm.Dispose(); animationBudget = 0; TrimUnusedAnimations(false);
                while(maintenanceRunning)await NextAnimationTick();
                Check(!TryAcquirePreparedAnimation(keyB, out _), "lowering the budget trims only idle resources");

                animationBudget=long.MaxValue/4;
                var lruA=Own(await AcquireAnimationAsync(keyA,default));
                var lruB=Own(await AcquireAnimationAsync(keyB,default));
                lruA.Dispose();lruB.Dispose();
                Check(TryAcquirePreparedAnimation(keyA,out var recent),"an idle hit refreshes LRU order");Own(recent).Dispose();
                trimRatio=1;animationBudget=GetAnimationStats().UsedBytes-1;TrimUnusedAnimations(false);
                while(maintenanceRunning)await NextAnimationTick();
                bool oldestPresent=TryAcquirePreparedAnimation(keyB,out var oldest);
                bool recentPresent=TryAcquirePreparedAnimation(keyA,out var remaining);
                if(oldest!=null)Own(oldest).Dispose();
                if(remaining!=null)Own(remaining);
                Check(!oldestPresent && recentPresent,
                    "budget pressure evicts the oldest idle animation and preserves the recently used one");
                remaining.Dispose();TrimUnusedAnimations(true);while(maintenanceRunning)await NextAnimationTick();

                string badPath=GetFirstFile(keyBad).Path;
                File.WriteAllText(badPath,"{\"Format\":\"BbxCommon.FrameAnimation\",\"Version\":99,\"Id\":\"invalid\"}");
                invalid=false;try{Own(await AcquireAnimationAsync(keyBad,default));}catch(ArgumentException){invalid=true;}
                Check(invalid,"an invalid highest-priority directory definition fails instead of falling back silently");
                Document(keyBad,aliasA);

                var pinned = Own(await AcquireAnimationAsync(keyA, default));
                var pinRecord=spriteRecords[SpriteIdentity(aliasA,animationGeneration)];
                bool originallyPinned=pinRecord.Pinned, originallyTexturePinned=pinRecord.Texture.Pinned;
                var externalSprite = LoadSprite(aliasA); pinned.Dispose(); TrimUnusedAnimations(true);
                while(maintenanceRunning)await NextAnimationTick();
                Check(externalSprite != null && GetAnimationStats().ExternalBytes > 0, "legacy LoadSprite pins shared objects rather than invalidating external users");
                // Only undo this fixture's own external hold; never clear pre-existing callers' pins.
                pinRecord.Pinned=originallyPinned;pinRecord.Texture.Pinned=originallyTexturePinned;
                pinRecord.References++;ReleaseSpriteRecord(pinRecord);
            }
            finally
            {
                foreach (var value in owned) value.Dispose();
                TrimUnusedAnimations(true);
                while(maintenanceRunning)await NextAnimationTick();
                foreach (var pair in saved)
                    if (pair.Value == null) m_FileDic.Remove(pair.Key); else m_FileDic[pair.Key] = pair.Value;
                animationBudget = savedBudget; trimRatio = savedRatio; prepareBatch = savedBatch;
            }

            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<FrameAnimationAsset>("Assets/Resources/Crown/Data/Animations/Empire_PeasantLevy_PrimaryAttack_Light.asset");
            Check(asset != null, "current authored animation fixture exists");
            var preparationWatch=Stopwatch.StartNew();
            using (var measured = await AcquireAnimationAsync(asset.ResourceKey, default))
            {
                preparationWatch.Stop();checks.Add("MEASURE first prepared request milliseconds="+preparationWatch.Elapsed.TotalMilliseconds+" (Editor/native cache state, includes yielding)");
                var runtime = measured.Runtime;
                Check(ReferenceEquals(asset.PlaybackSequence,runtime.Sequence),"asset adapter binds the prepared snapshot without a hot resource lookup");
                var watch = Stopwatch.StartNew(); int checksum = 0;
                for (int i = 0; i < 100000; i++) checksum += runtime.FrameAt((i % 100) * runtime.Duration / 100);
                watch.Stop();
                checks.Add("MEASURE prepared sample100000Milliseconds=" + watch.Elapsed.TotalMilliseconds + " checksum=" + checksum);
                int authoredChecksum = 0;
                for (int i = 0; i < 100000; i++) authoredChecksum += asset.Sequence.FrameAt((i % 100) * asset.Sequence.Duration / 100);
                Check(checksum == authoredChecksum, "prepared time sampling matches the current authored sequence");
                watch.Restart();int businessChecksum=0;
                for(int i=0;i<100000;i++)businessChecksum+=asset.FrameAt((i%100)*asset.Duration/100);
                watch.Stop();checks.Add("MEASURE asset adapter sample100000Milliseconds="+watch.Elapsed.TotalMilliseconds+" checksum="+businessChecksum);
                Check(businessChecksum==checksum,"existing asset-based business sampling uses the same prepared result");
                long priorLoads = spriteLoads;
                for (int i = 0; i < 1000; i++) for (int f = 0; f < runtime.FrameCount; f++) _ = runtime.SpriteAt(f);
                Check(priorLoads == spriteLoads, (1000 * runtime.FrameCount) + " prepared frame reads perform no image loads");
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<100000;i++){_=runtime.FrameAt((i%100)*runtime.Duration/100);_=runtime.SpriteAt(i%runtime.FrameCount);}
                long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
                Check(bytes==0,"100000 hot sample and sprite reads allocate zero managed bytes on the calling thread");
            }
            TrimUnusedAnimations(true);while(maintenanceRunning)await NextAnimationTick();
            Check(ReferenceEquals(asset.PlaybackSequence,asset.Sequence),"eviction clears the asset adapter's runtime reference before releasing its sprites");
            await NextAnimationTick();
            checks.Add("STATS " + JsonUtility.ToJson(GetAnimationStats()));
            return string.Join("\n", checks);
        }
    }
}
#endif
