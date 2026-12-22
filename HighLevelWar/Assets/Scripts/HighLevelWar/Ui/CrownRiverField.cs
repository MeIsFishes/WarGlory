using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
using static HighLevelWar.CrownTerrainNoise;

namespace HighLevelWar
{
    // Board coordinates from the upper left. RGB store signed distance, bed variation and deck clearance.
    internal sealed class CrownRiverField
    {
        private const float Bend = .50f, Props = .61f;
        private readonly CrownBankDetails details = new();
        private const int Scale = 20;
        private int width, height, stride, rows;
        private float[] distance, temp, bridge, pier, roots;
        private Color32[] data;
        private readonly List<(float x, float y, int u, int v)> banks = new();

        public static Texture2D Build(CrownMapDefinition map, CrownTerrainDrawing[] cells,
            IReadOnlyList<CrownForestTemplatePlacement> trees, out Texture2D atlas, out int tileSize)
        {
            atlas = null; tileSize = 0;
            if (!Array.Exists(cells, c => CrownTerrainAdapter.Wet(c.Terrain))) return Texture2D.blackTexture;
            var field = SimplePool<CrownRiverField>.Alloc();
            try
            {
                field.Initialize(map.Width, map.Height, cells);
                foreach (var site in map.Buildings)
                {
                    var art = CrownSettlementLayoutCsvData.Find(map.Id, site.TemplateId)?.Document;
                    if (art?.PierMouths == null) continue;
                    foreach (var point in art.PierMouths)
                    {
                        float x = site.Anchor.X + .5f + art.DrawOffset.x + (point.x - .5f) * art.DrawSize.x;
                        float y = site.Anchor.Y + .5f + art.DrawOffset.y + (point.y - .5f) * art.DrawSize.y;
                        if (field.At(x, y) > -.65f) field.Stamp(field.pier, x, y, 0, 0, .8f);
                    }
                }
                foreach (var tree in trees)
                    if (field.At(tree.Foot.x, tree.Foot.y) > -.65f)
                        field.Stamp(field.roots, tree.Foot.x, tree.Foot.y, 0, 0, .9f);
                field.Erode();
                field.details.Begin(map.Width, map.Height, Math.Min(4096, SystemInfo.maxTextureSize));
                field.Scatter();
                atlas = field.details.Upload();
                tileSize = field.details.TileSize;
                return field.Upload();
            }
            finally
            {
                field.banks.Clear();
                field.details.Release();
                if (field.data?.Length > 524288)
                {
                    field.data = null;
                    field.distance = field.temp = field.bridge = field.pier = field.roots = null;
                }
                SimplePool<CrownRiverField>.Collect(field);
            }
        }

        private void Initialize(int w, int h, CrownTerrainDrawing[] cells)
        {
            width = w; height = h; stride = width * Scale + 1; rows = height * Scale + 1;
            int count = stride * rows;
            if (data == null || data.Length < count)
            {
                data = new Color32[count];
                distance = new float[count]; temp = new float[count];
                bridge = new float[count]; pier = new float[count]; roots = new float[count];
            }
            Array.Fill(distance, 4f, 0, count);
            Array.Fill(bridge, 1f, 0, count);
            Array.Fill(pier, 1f, 0, count);
            Array.Fill(roots, 1f, 0, count);
            bool Wet(int x, int y) => CrownTerrainAdapter.Wet(cells[y * width + x].Terrain);
            void Bank(int x, int y, int u, int v)
            {
                if ((uint)(x + u) >= width || (uint)(y + v) >= height || Wet(x + u, y + v)) return;
                float cx = x + .5f + .5f * u, cy = y + .5f + .5f * v;
                banks.Add((cx, cy, u, v));
                Stamp(distance, cx, cy, .5f * Math.Abs(v), .5f * Math.Abs(u), 2);
            }
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!Wet(x, y)) continue;
                    if (cells[y * width + x].Terrain == CrownTerrain.Bridge)
                        Stamp(bridge, x + .5f, y + .5f, .5f, .5f, .6f);
                    Bank(x, y, 0, 1); Bank(x, y, 0, -1); Bank(x, y, 1, 0); Bank(x, y, -1, 0);
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < stride; i++)
                {
                    int k = j * stride + i;
                    bool wet = Wet(Math.Min(width - 1, i / Scale), Math.Min(height - 1, j / Scale));
                    distance[k] = MathF.Sqrt(distance[k]) * (wet ? 1 : -1);
                }
            for (int pass = 0; pass < 5; pass++)
            {
                Blur(rows, stride, stride, 1);
                Blur(stride, rows, 1, stride);
            }
        }

        // Distance to a point, segment or rectangle, restricted to its area of influence.
        private void Stamp(float[] buffer, float x, float y, float rx, float ry, float radius)
        {
            int x0 = Math.Max(0, (int)((x - rx - radius) * Scale)), x1 = Math.Min(stride - 1, (int)((x + rx + radius) * Scale));
            int y0 = Math.Max(0, (int)((y - ry - radius) * Scale)), y1 = Math.Min(rows - 1, (int)((y + ry + radius) * Scale));
            for (int j = y0; j <= y1; j++)
            {
                float dy = Math.Max(0, Math.Abs((float)j / Scale - y) - ry);
                for (int i = x0; i <= x1; i++)
                {
                    float dx = Math.Max(0, Math.Abs((float)i / Scale - x) - rx);
                    int k = j * stride + i;
                    buffer[k] = Math.Min(buffer[k], dx * dx + dy * dy);
                }
            }
        }

        private void Blur(int lines, int length, int pitch, int step)
        {
            for (int line = 0; line < lines; line++)
            {
                int first = line * pitch;
                float sum = 5 * distance[first];
                for (int i = 1; i <= 4; i++) sum += distance[first + i * step];
                for (int i = 0; i < length; i++)
                {
                    temp[first + i * step] = sum / 9;
                    sum += distance[first + Math.Min(length - 1, i + 5) * step] - distance[first + Math.Max(0, i - 4) * step];
                }
            }
            (distance, temp) = (temp, distance);
        }

        private int Index(float x, float y) => Math.Clamp((int)(y * Scale + .5f), 0, rows - 1) * stride +
            Math.Clamp((int)(x * Scale + .5f), 0, stride - 1);
        private float At(float x, float y) => distance[Index(x, y)];
        private static byte Byte(float value) => (byte)(Clamp(value) * 255 + .5f);

        private void Erode()
        {
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < stride; i++)
                {
                    int k = j * stride + i;
                    float d = distance[k], roughness = 1, shade = 1;
                    if (d > -.74f)
                    {
                        float x = (float)i / Scale, y = (float)j / Scale;
                        float deck = MathF.Sqrt(bridge[k]), port = MathF.Sqrt(pier[k]);
                        float freedom = Smooth(.02f, .56f, deck) * Smooth(.06f, .54f, port);
                        float mid = Noise(x * 2.38f, y * 2.38f + 2), grit = Noise(x * 11, y * 11);
                        float warp = .258f * Noise(x * .94f + 3, y * .94f) + .074f * mid + .033f * Noise(5*x, 5*y) + .014f * grit;
                        d += .57f * Smooth(.78f, 0, port) + Bend * freedom * warp;
                        float root = MathF.Sqrt(roots[k]), shelf = root - .2f;
                        float blend = Smooth(.9f, .32f, root) * Smooth(.86f, .28f, distance[k]);
                        float t = Clamp(1 - Math.Abs(d - shelf) / .22f);
                        d = Mix(d, Math.Min(d, shelf) - .055f * t * t, blend);
                        roughness += .21f * mid + .22f * Noise(x * 1.37f, y * 1.37f) + .06f * grit;
                        shade = Smooth(0, .19f, deck);
                        distance[k] = d;
                    }
                    data[k] = new Color32(Byte(.5f + .5f*d), Byte(.5f*roughness), Byte(shade), 0);
                }
        }

        private void Scatter()
        {
            foreach (var (cx, cy, u, v) in banks)
            {
                uint seed = unchecked((uint)((int)(cx*2 + cy*1536 + u*143 + v*635) * 2720273));
                float Next() => (seed = unchecked(seed * 1664525u + 1013904223u)) / 4294967296f;
                float pos = Next() - .5f;
                if (Next() > Props) continue;
                float type = Next(), scale = .72f + .55f * Next();
                float x = cx + v * pos, y = cy - u * pos;
                for (int pass = 0; pass < 4; pass++)
                {
                    float delta = Math.Clamp(At(x, y), -.18f, .18f);
                    x += u * delta; y += v * delta;
                }
                int k = Index(x, y);
                if (bridge[k] < .45f*.45f || pier[k] < .49f*.49f || Math.Abs(distance[k]) > .08f) continue;
                details.Cluster(x, y, u, v, type, scale, seed);
            }
        }

        private Texture2D Upload()
        {
            var field = new Texture2D(stride, rows, TextureFormat.RGBA32, false, true)
            {
                name = "Crown river distances", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            try
            {
                field.SetPixelData(data, 0);
                field.Apply(false, true);
                return field;
            }
            catch
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(field);
                else UnityEngine.Object.DestroyImmediate(field);
                throw;
            }
        }
    }
}
