using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BbxCommon;
using UnityEngine;
using static HighLevelWar.CrownTerrainNoise;

namespace HighLevelWar
{
    /// <summary>Projected mountain relief for one terrain layout or a sequence of map previews.</summary>
    internal sealed class CrownMountainSurface : IDisposable
    {
        private Texture2D texture;
        private RectInt bounds;
        private int mapWidth;
        private readonly List<int> mountains = new();

        // Compare the actual mountain indices. Edits to roads, units and buildings don't change the relief.
        public void Bind(Material material, CrownTerrainDrawing[] cells, int width, int height)
        {
            int count = 0;
            bool same = width == mapWidth;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].Terrain != CrownTerrain.Mountain) continue;
                if (count >= mountains.Count || mountains[count] != i) same = false;
                count++;
            }
            if (!same || count != mountains.Count || (count != 0 && texture == null))
            {
                Dispose();
                mapWidth = width;
                int left = width, top = height, right = 0, bottom = 0;
                for (int i = 0; i < cells.Length; i++)
                {
                    if (cells[i].Terrain != CrownTerrain.Mountain) continue;
                    mountains.Add(i);
                    int x = i % width, y = i / width;
                    left = Math.Min(left, x); top = Math.Min(top, y);
                    right = Math.Max(right, x + 1); bottom = Math.Max(bottom, y + 1);
                }
                if (count != 0)
                {
                    bounds = new RectInt(left, top, right - left, bottom - top);
                    var baker = SimplePool<Baker>.Alloc();
                    try { texture = baker.Build(mountains, width, height, bounds); }
                    finally { baker.Release(); SimplePool<Baker>.Collect(baker); }
                }
            }
            material.SetVector("_RangeBounds", texture == null ? Vector4.zero :
                new Vector4(bounds.x, height - bounds.yMax, bounds.width, bounds.height));
            material.SetTexture("_RangeTex", texture);
        }

        public void Dispose()
        {
            mountains.Clear();
            if (texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
            else UnityEngine.Object.DestroyImmediate(texture);
            texture = null;
        }

        private const float Relief = .97f, Crags = 1f, SnowLine = 1.89f;

        private struct Peak
        {
            public float X, Y, Radius, Rank, Phase, Height, ReachScale;
        }

        // Scratch storage belongs to a single synchronous bake. Workers only access numeric arrays.
        private sealed class Baker
        {
            private const int DistanceScale = 16;
            private readonly List<int> group = new();
            private const int BinSize = 2;
            private readonly List<Peak> candidates = new();
            private readonly List<List<Peak>> bins = new();
            private int binsWide;
            private bool[] pending, inside;
            private float[] distance, temp, elevation, foot, light, slope;
            private Color32[] pixels;
            private int cellCount, pixelScale, pixelWidth, pixelHeight, stride, step, columns, rows;
            private int left, top, startX, startY, groupWidth, groupHeight;
            private float narrow;

            private static void Ensure<T>(ref T[] buffer, int length)
            {
                if (buffer == null || buffer.Length < length) buffer = new T[length];
                else Array.Clear(buffer, 0, length);
            }

            public void Release()
            {
                group.Clear(); candidates.Clear();
                if (bins.Count > 128) bins.Clear();
                // Avoid retaining a worst-case editor canvas after returning to normal maps.
                if (pixels?.Length > 2097152) pixels = null;
                if (elevation?.Length > 524288) elevation = foot = light = slope = null;
                if (distance?.Length > 262144) { inside = null; distance = temp = null; }
            }

            public Texture2D Build(List<int> ids, int width, int height, RectInt bounds)
            {
                Rasterize(ids, width, height, bounds, Math.Min(4096, SystemInfo.maxTextureSize));
                return Upload();
            }

            private void Rasterize(List<int> ids, int width, int height, RectInt bounds, int maxSize)
            {
                pixelScale = Math.Min((int)(CrownMapZoom.CellPixels * CrownMapZoom.ArtResolutionZoom),
                    maxSize / Math.Max(bounds.width, bounds.height));
                step = pixelScale / 2;
                pixelWidth = bounds.width * pixelScale;
                pixelHeight = bounds.height * pixelScale;
                Ensure(ref pixels, pixelWidth * pixelHeight);
                cellCount = width * height;
                Ensure(ref pending, cellCount);
                foreach (int id in ids) pending[id] = true;
                foreach (int id in ids)
                {
                    if (!pending[id]) continue;
                    CollectGroup(id, width);
                    startX = (left - bounds.x) * pixelScale;
                    startY = (top - bounds.y) * pixelScale;
                    BuildDistance(width);
                    ChoosePeaks(width);
                    columns = groupWidth * step + 1;
                    rows = groupHeight * step + 1;
                    int size = columns * rows;
                    Ensure(ref elevation, size); Ensure(ref foot, size);
                    Ensure(ref light, size); Ensure(ref slope, size);
                    Run(rows, HeightRow);
                    Run(rows, ShadeRow);
                    Run(groupWidth * pixelScale, ProjectColumn);
                }
            }

            private Texture2D Upload()
            {
                var result = new Texture2D(pixelWidth, pixelHeight, TextureFormat.RGBA32, true, false)
                {
                    name = "Crown generated mountains", hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, mipMapBias = 0
                };
                try
                {
                    result.SetPixelData(pixels, 0);
                    result.Apply(true, true);
                    return result;
                }
                catch
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(result);
                    else UnityEngine.Object.DestroyImmediate(result);
                    throw;
                }
            }

            private void Run(int count, Action<int> row)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                if (rows * columns >= 24000 && Environment.ProcessorCount > 1)
                {
                    Parallel.For(0, count, row);
                    return;
                }
#endif
                for (int i = 0; i < count; i++) row(i);
            }

            private void CollectGroup(int first, int width)
            {
                group.Clear();
                void Add(int id)
                {
                    if ((uint)id >= cellCount || !pending[id]) return;
                    pending[id] = false;
                    group.Add(id);
                }
                Add(first);
                left = width; top = int.MaxValue;
                int right = 0, bottom = 0;
                for (int i = 0; i < group.Count; i++)
                {
                    int id = group[i], x = id % width, y = id / width;
                    left = Math.Min(left, x); top = Math.Min(top, y);
                    right = Math.Max(right, x); bottom = Math.Max(bottom, y);
                    if (x > 0) Add(id - 1);
                    if (x + 1 < width) Add(id + 1);
                    Add(id - width); Add(id + width);
                }
                groupWidth = right - left + 1;
                groupHeight = bottom - top + 1;
            }

            // Chamfer distance from the union of all occupied cells. A one-cell margin
            // keeps the north and east map edges equivalent to an interior edge.
            private void BuildDistance(int width)
            {
                const int d = DistanceScale;
                stride = (groupWidth + 2) * d;
                int height = (groupHeight + 2) * d, length = stride * height;
                Ensure(ref inside, length); Ensure(ref distance, length); Ensure(ref temp, length);
                foreach (int id in group)
                {
                    int cell = ((id / width - top + 1) * stride + id % width - left + 1) * d;
                    for (int j = 0; j < d; j++) Array.Fill(inside, true, cell + j * stride, d);
                }
                Array.Fill(distance, (float)(stride + height), 0, length);
                for (int i = stride; i < length - stride; i++)
                    if (inside[i] != inside[i - 1] || inside[i] != inside[i + 1] ||
                        inside[i] != inside[i - stride] || inside[i] != inside[i + stride]) distance[i] = .5f;
                for (int dir = 1; dir >= -1; dir -= 2)
                {
                    int row = stride * dir;
                    for (int i = dir > 0 ? stride + 1 : length - stride - 2; i > stride && i < length - stride - 1; i += dir)
                    {
                        float along = Math.Min(distance[i - dir], distance[i - row]) + 1;
                        float diag = Math.Min(distance[i - row - dir], distance[i - row + dir]) + 1.4142f;
                        distance[i] = Math.Min(distance[i], Math.Min(along, diag));
                    }
                }
                for (int i = 0; i < length; i++) distance[i] *= (inside[i] ? 1f : -1f) / d;
                int passes = Math.Min(groupWidth, groupHeight) == 1 ? 1 : 4;
                for (int pass = 0; pass < passes * 2; pass++)
                {
                    int offset = (pass & 1) == 0 ? 1 : stride;
                    for (int j = 3; j < height - 3; j++)
                        for (int i = j * stride + 3; i < (j + 1) * stride - 3; i++)
                        {
                            float sum = 0;
                            for (int k = -3; k <= 3; k++) sum += distance[i + offset * k];
                            temp[i] = sum / 7;
                        }
                    (distance, temp) = (temp, distance);
                }
            }

            private float Distance(float x, float y)
            {
                float u = (x + 1) * DistanceScale - .5f, v = (y + 1) * DistanceScale - .5f;
                int a = (int)u + (int)v * stride;
                float t = u - (int)u;
                return Mix(Mix(distance[a], distance[a + 1], t),
                    Mix(distance[a + stride], distance[a + stride + 1], t), v - (int)v);
            }

            private void ChoosePeaks(int width)
            {
                candidates.Clear();
                foreach (int id in group)
                {
                    float x = id % width - left + .5f, y = id / width - top + .5f;
                    float radius = Distance(x, y);
                    candidates.Add(new Peak { X = x, Y = y, Radius = radius,
                        Rank = radius + Noise(x + left, y + top) * .23f });
                }
                candidates.Sort((a, b) => b.Rank.CompareTo(a.Rank));
                narrow = 1 - Smooth(.46f, 1.32f, candidates[0].Radius);
                // Keep the smaller summits that form the workbench's ridgelines. Index
                // them by footprint so each height sample only considers nearby peaks.
                binsWide = (groupWidth + BinSize - 1) / BinSize;
                int binsHigh = (groupHeight + BinSize - 1) / BinSize;
                int count = binsWide * binsHigh;
                while (bins.Count < count) bins.Add(new List<Peak>());
                for (int i = 0; i < count; i++) bins[i].Clear();
                for (int i = 0; i < candidates.Count; i++)
                {
                    var p = candidates[i];
                    p.Phase = 13 * Noise(p.X + left, p.Y + top);
                    float sin = MathF.Sin(p.Phase), drift = Math.Min(.11f, .12f * p.Radius);
                    p.Height = (.77f + 1.12f * p.Radius) * (i == 0 ? 1 : .73f + .095f * sin);
                    p.X += drift * sin; p.Y += drift * MathF.Cos(p.Phase);
                    // Minimum spur factor is 1 - .147 - .09 - .057. Include the
                    // smooth maximum's .25 blend interval and the noise displacement.
                    p.ReachScale = 1 / (.706f * (1.17f + .115f * p.Height));
                    float reach = Math.Min(p.Height + .5f, (p.Height + .25f) * p.ReachScale) + .17f;
                    int x0 = Math.Max(0, (int)((p.X - reach) / BinSize));
                    int x1 = Math.Min(binsWide - 1, (int)((p.X + reach) / BinSize));
                    int y0 = Math.Max(0, (int)((p.Y - reach) / BinSize));
                    int y1 = Math.Min(binsHigh - 1, (int)((p.Y + reach) / BinSize));
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++) bins[y * binsWide + x].Add(p);
                }
            }

            private void HeightRow(int row)
            {
                float y = (float)row / step, worldY = y + top;
                int binRow = Math.Min(row / step, groupHeight - 1) / BinSize * binsWide;
                for (int i = 0; i < columns; i++)
                {
                    int index = row * columns + i;
                    float x = (float)i / step, worldX = x + left;
                    float warp = Noise(worldX * 1.45f, worldY * 1.31f);
                    float dx = x - .5f, dy = (y - .5f) * .99f;
                    float outline = group.Count == 1 ? .47f - MathF.Sqrt(dx * dx + dy * dy) : Distance(x, y);
                    float edge = outline - .049f + .026f * narrow + (1 - .46f * narrow) *
                        (.096f * warp + .063f * Noise(4 * worldX, 4 * worldY) + .032f * Noise(13 * worldX, 13 * worldY));
                    foot[index] = edge;
                    if (edge <= 0) continue;
                    float a = x + .114f * warp, b = y + .116f * Noise(worldX * 1.27f + 9, worldY * 1.6f);
                    float summit = 0;
                    var peaks = bins[binRow + Math.Min(i / step, groupWidth - 1) / BinSize];
                    foreach (var p in peaks)
                    {
                        dx = a - p.X; dy = (b - p.Y) * 1.08f;
                        float reach = Math.Min(p.Height + .5f, (p.Height + .25f - summit) * p.ReachScale);
                        float squared = dx * dx + dy * dy;
                        if (reach <= 0 || squared > reach * reach) continue;
                        float angle = MathF.Atan2(dy, dx) + p.Phase;
                        float spur = 1 + .147f * MathF.Sin(5 * angle) + .09f * MathF.Sin(8 * angle) + .057f * MathF.Cos(13 * angle);
                        float value = p.Height - MathF.Sqrt(squared) * (1.17f + .115f * p.Height) * spur;
                        summit = Math.Max(summit, value) + .053f * Clamp(1 - Math.Abs(value - summit) * 4);
                    }
                    float ridge = Math.Max(0, Distance(a, b)) * .56f + .075f;
                    float massif = Math.Max(ridge, summit) + .075f * Clamp(1 - Math.Abs(summit - ridge) * 3);
                    float rock = 0, amplitude = .243f;
                    for (float f = 1.34f; f < 46; f *= 2.12f)
                    {
                        rock += amplitude * (.39f - Math.Abs(Noise((a + left) * f + 11, (b + top) * f)));
                        amplitude *= .565f;
                    }
                    elevation[index] = Relief * Smooth(0, .66f - .26f * narrow, edge) *
                        Math.Max(.028f, massif * (1 - .26f * narrow) + rock * Crags + .065f * warp);
                }
            }

            // North-west light, with the neighbouring ridgeline occluding the sun.
            private void ShadeRow(int row)
            {
                if (row == 0 || row == rows - 1) return;
                for (int i = 1; i < columns - 1; i++)
                {
                    int k = row * columns + i;
                    if (elevation[k] <= 0) continue;
                    float gx = (elevation[k + 1] - elevation[k - 1]) * step * .5f;
                    float gy = (elevation[k + columns] - elevation[k - columns]) * step * .5f;
                    float nz = 1 / MathF.Sqrt(1 + gx * gx + gy * gy);
                    slope[k] = nz;
                    float shadow = 0;
                    for (float r = 3; r < step * 2.7f; r *= 1.52f)
                    {
                        int u = i - (int)(.81f * r + .5f), v = row - (int)(.59f * r + .5f);
                        if (u < 0 || v < 0) break;
                        shadow = Math.Max(shadow, (elevation[v * columns + u] - elevation[k]) * step / r - .82f);
                    }
                    light[k] = Clamp(.40f + (.69f * gx + .24f * gy + .39f) * nz) * (.97f - .65f * Clamp(shadow * 1.9f));
                }
            }

            // South-to-north traversal makes the last visible row a depth limit. Clip
            // to the unprojected footprint so neither a pass nor an interior hole fills in.
            private void ProjectColumn(int i)
            {
                float x = (i + .5f) / pixelScale, u = x * step;
                int a = (int)u;
                float t = u - a;
                float Sample(float[] values, int k) => Mix(values[k], values[k + 1], t);
                int limit = groupHeight * pixelScale;
                float bottom = limit;
                float rise = (.50f - .26f * narrow) / (1 + .52f * Math.Max(0, Relief - 1));
                for (int j = rows - 2; j >= 0 && limit > 0; j--)
                {
                    int k = j * columns + a;
                    float z = Sample(elevation, k), nextZ = Sample(elevation, k + columns);
                    float high = ((float)j / step - rise * z) * pixelScale;
                    int end = Math.Max(0, (int)MathF.Ceiling(high - .5f));
                    int start = Math.Min(limit, (int)MathF.Ceiling(bottom - .5f));
                    if ((z > 0 || nextZ > 0) && start > end)
                    {
                        float l = Sample(light, k), nextL = Sample(light, k + columns);
                        float n = Sample(slope, k), nextN = Sample(slope, k + columns);
                        for (int q = end; q < start; q++)
                        {
                            float y = (q + .5f) / pixelScale, groundY = y * step;
                            int b = (int)groundY * columns + a;
                            float e = Mix(Sample(foot, b), Sample(foot, b + columns), groundY - (int)groundY);
                            if (e <= 0) continue;
                            float blend = Clamp((q + .5f - high) / (bottom - high));
                            float height = Mix(z, nextZ, blend), nz = Mix(n, nextN, blend);
                            float worldX = x + left, worldY = y + top;
                            float grit = Noise(worldX * 25, worldY * 23), grain = Lattice[(i * 71 + q * 131) & 65535];
                            float strata = Noise(worldX * 6, (worldY + worldX * .32f + height * .6f) * 38);
                            float lum = Mix(l, nextL, blend) * (.9f + .17f * strata) + .091f * grain + .11f * grit + .103f * strata;
                            float snow = Smooth(SnowLine - .28f, SnowLine + .22f, height + .116f * grit + .32f * nz - .072f * strata)
                                * Smooth(.06f, .5f, nz + .065f * Noise(worldX * 7, worldY * 8));
                            float turf = Clamp((.61f - height - .22f * grit + .08f * grain - .25f * narrow) * 1.65f) * (.46f + .48f * nz);
                            int dst = (pixelHeight - 1 - startY - q) * pixelWidth + startX + i;
                            byte alpha = Byte(255 * Smooth(.009f, .147f - .045f * narrow, e - .044f * grit - .027f * grain));
                            if (pixels[dst].a >= alpha) continue;
                            pixels[dst] = new Color32(
                                Byte(Mix(Mix(48 + lum * 133, 150 + lum * 102, snow), 78 + lum * 85, turf)),
                                Byte(Mix(Mix(57 + lum * 114, 171 + lum * 82, snow), 79 + lum * 85, turf)),
                                Byte(Mix(Mix(69 + lum * 88, 191 + lum * 63, snow), 50 + lum * 48, turf)), alpha);
                        }
                    }
                    limit = Math.Min(limit, end);
                    bottom = high;
                }
            }

            private static byte Byte(float value) => (byte)(Clamp(value / 255f) * 255 + .5f);
        }
    }

    internal static class CrownTerrainNoise
    {
        // Match the Fold Bay workbench's seeded noise. Never use battle RNG.
        internal static readonly float[] Lattice = MakeLattice();
        private static float[] MakeLattice()
        {
            var table = new float[65536];
            uint seed = 74181;
            for (int i = 0; i < table.Length; i++)
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                table[i] = (float)(seed / 2147483648.0 - 1);
            }
            return table;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float Mix(float a, float b, float t) => a + (b - a) * t;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float Clamp(float t) => t < 0 ? 0 : t > 1 ? 1 : t;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float Ease(float t) => t * t * (3 - 2 * t);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float Smooth(float a, float b, float t) => Ease(Clamp((t - a) / (b - a)));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float Noise(float x, float y)
        {
            int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), k = i + j * 256;
            float t = Ease(x - i);
            return Mix(Mix(Lattice[k & 65535], Lattice[(k + 1) & 65535], t),
                Mix(Lattice[(k + 256) & 65535], Lattice[(k + 257) & 65535], t), Ease(y - j));
        }
    }
}
