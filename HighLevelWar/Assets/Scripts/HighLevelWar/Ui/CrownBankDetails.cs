using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighLevelWar
{
    // Canvas paths from FoldBayTerrainWorkbench/terrain.js, in map coordinates.
    // Rasterize only the occupied squares. The first rows of the atlas map each
    // board cell to its square. Transparent cells need no color storage.
    internal sealed class CrownBankDetails
    {
        private const int Samples = 3;
        private readonly Vector2[] path = new Vector2[64];
        private readonly float[] intersections = new float[64];
        private static readonly uint[] Blades = { 0x473e1e, 0x635c26, 0x8b8336, 0xb4a251, 0xd1b465 };
        private readonly List<Color32[]> tiles = new();
        private int[] slots;
        private int width, height, size, active;
        private Color32[] canvas;
        private int side;
        private float sx, sy, cos, sin;
        private uint seed;
        private float Next() => (seed = unchecked(seed * 1664525u + 1013904223u)) / 4294967296f;

        public void Begin(int w, int h, int maxEdge)
        {
            width = w; height = h; active = 0;
            size = Math.Min((int)(CrownMapZoom.CellPixels * CrownMapZoom.ArtResolutionZoom),
                (maxEdge - h) / (int)Math.Ceiling(Math.Sqrt(w * h)));
            side = 2 * size * Samples;
            if (canvas == null || canvas.Length < side*side) canvas = new Color32[side*side];
            if (slots == null || slots.Length < w*h) slots = new int[w*h];
            Array.Fill(slots, -1, 0, w*h);
        }

        public void Release()
        {
            if (tiles.Count > 96) tiles.Clear();
        }

        public void Cluster(float x, float y, int u, int v, float type, float scale, uint state)
        {
            seed = state;
            Array.Clear(canvas, 0, side*side);
            if (type > .51f) Rushes(.048f*u, .048f*v, .35f*scale);
            if (type < .78f)
            {
                for (int j = 0; j < 6; j++)
                {
                    float l = (Next() - .5f)*.55f, h = .04f + Next()*.23f;
                    Rock(v*l-u*h, -u*l-v*h, (.023f+Next()*.053f)*scale, h > .17f);
                }
                if (type < .53f) Rock(-.073f*u, -.073f*v, .122f*scale, false);
            }
            Composite(x, y);
        }

        private Vector2 Point(float x, float y) => new(sx + cos*x - sin*y, sy + (.63f * (sin*x + cos*y)));

        private void Rock(float x, float y, float radius, bool under)
        {
            float angle = Next()*.5f - .25f;
            sx = x; sy = y; cos = MathF.Cos(angle)*radius; sin = MathF.Sin(angle)*radius;
            float alpha = under ? .48f : 1;
            Ellipse(.08f, .52f, 1.23f, .78f, 0x112a2e, alpha*128/255);
            float q = .19f*Next();
            path[0]=Point(-1,.31f); path[1]=Point(-.83f,-.6f); path[2]=Point(.29f,-.98f);
            path[3]=Point(.96f,-.36f); path[4]=Point(1,.37f); path[5]=Point(.34f,.92f); path[6]=Point(-.57f,.82f);
            Fill(7, under ? 0x293f3bu : 0x493d32u, alpha);
            path[0]=Point(-.97f,.14f); path[1]=Point(-.8f,-.54f); path[2]=Point(.27f,-.96f);
            path[3]=Point(.95f,-.32f); path[4]=Point(.57f,.22f+q); path[5]=Point(-.54f,.48f);
            Fill(6, under ? 0x657668u : 0x8f806bu, alpha);
            path[0]=Point(-.83f,-.29f); path[1]=Point(-.68f,-.56f); path[2]=Point(.22f,-.89f);
            path[3]=Point(.64f,-.5f); path[4]=Point(-.17f,-.28f); path[5]=Point(-.63f,.13f);
            Fill(6, under ? 0x869284u : 0xc9b99au, alpha);
            path[0]=Point(-.63f,-.56f); path[1]=Point(.03f,-.82f); path[2]=Point(.39f,-.66f); path[3]=Point(-.45f,-.44f);
            Fill(4, 0xffffff, alpha*66/255);
        }

        private void Rushes(float x, float y, float h)
        {
            sx = x; sy = y; cos = h; sin = 0;
            Ellipse(.04f, 0, .51f, .103f/.63f, 0x30280e, 136f/255);
            Vector2 Leaf(float u, float v) => new(x + h*u, y + h*v);
            for (int i = 0; i < 17; i++)
            {
                float a = Next()-.5f, b = a*1.21f+Next()*.48f-.18f, c = -.26f-Next()*.89f;
                var tip = Leaf(b,c);
                path[0] = Leaf(a*.59f,.034f);
                Curve(0, Leaf(b*.69f,c*.78f), tip);
                Curve(12, Leaf(b*.72f-.05f,c*.62f), Leaf(a*.59f-.065f,0));
                Fill(25, Blades[i%5], 1);
                for (int j = 0; j < 24; j++) Stroke(path[j], path[j+1], .015f*h, 0x3a301c, 170f/255);
                if (i%6 == 0) Stroke(tip, Leaf(b*.94f,c+.14f), .049f*h, 0x724624, 1);
            }
        }

        private void Curve(int start, Vector2 control, Vector2 end)
        {
            for (int i = 1; i <= 12; i++)
            {
                float t = i/12f, u = 1-t;
                path[start+i] = u*u*path[start] + (2*u*t)*control + t*t*end;
            }
        }

        private void Ellipse(float x, float y, float rx, float ry, uint rgb, float opacity)
        {
            for (int i = 0; i < 32; i++)
            {
                float a = i*MathF.PI/16;
                path[i] = Point(x+rx*MathF.Cos(a), y+ry*MathF.Sin(a));
            }
            Fill(32, rgb, opacity);
        }

        private static Color32 Over(Color32 bottom, Color32 top)
        {
            int t = 255-top.a;
            return new Color32((byte)(top.r+(bottom.r*t+127)/255), (byte)(top.g+(bottom.g*t+127)/255),
                (byte)(top.b+(bottom.b*t+127)/255), (byte)(top.a+(bottom.a*t+127)/255));
        }

        private static Color32 Ink(uint rgb, float a) => new((byte)((rgb>>16)*a+.5f),
            (byte)(((rgb>>8)&255)*a+.5f), (byte)((rgb&255)*a+.5f), (byte)(255*a+.5f));

        private void Stroke(Vector2 a, Vector2 b, float width, uint color, float opacity)
        {
            var axis = b-a;
            float len = MathF.Sqrt(axis.x*axis.x + axis.y*axis.y);
            if (len <= 0) return;
            var n = new Vector2(-axis.y,axis.x)*(.5f*width/len);
            path[25]=a-n; path[26]=a+n; path[27]=b+n; path[28]=b-n;
            Fill(4, color, opacity, 25);
        }

        private void Fill(int count, uint rgb, float opacity, int start = 0)
        {
            var ink = Ink(rgb, opacity);
            float s = side*.5f, low = 1, high = -1;
            for (int i = start; i < start+count; i++)
            {
                low = Math.Min(low,path[i].y);
                high = Math.Max(high,path[i].y);
            }
            for (int y = Math.Max(0,(int)((low+1)*s)); y < side && y+.5f < (high+1)*s; y++)
            {
                float v = (y+.5f)/s-1;
                int n = 0;
                var a = path[start+count-1];
                for (int i = start; i < start+count; i++)
                {
                    var b = path[i];
                    if ((a.y > v) != (b.y > v))
                    {
                        float p = a.x+(v-a.y)*(b.x-a.x)/(b.y-a.y);
                        int j = n++;
                        while (j > 0 && intersections[j-1] > p) { intersections[j] = intersections[j-1]; j--; }
                        intersections[j] = p;
                    }
                    a = b;
                }
                for (int j = 0; j+1 < n; j += 2)
                {
                    int left = Math.Max(0,(int)MathF.Ceiling((1+intersections[j])*s-.5f));
                    float right = (1+intersections[j+1])*s;
                    for (int x = left; x < side && x+.5f < right; x++)
                    {
                        int k = y*side+x;
                        canvas[k] = Over(canvas[k], ink);
                    }
                }
            }
        }

        private void Composite(float x, float y)
        {
            int left = (int)MathF.Round(x*size)-size, top = (int)MathF.Round(y*size)-size;
            const int area = Samples*Samples;
            for (int j = size/3; j < 5*size/3; j++)
                for (int i = size/3; i < 5*size/3; i++)
                {
                    int u = left+i, v = top+j;
                    if ((uint)u >= width*size || (uint)v >= height*size) continue;
                    int r=0,g=0,b=0,a=0;
                    for (int iy = 0; iy < Samples; iy++)
                        for (int ix = 0; ix < Samples; ix++)
                        {
                            var p = canvas[(j*Samples+iy)*side+i*Samples+ix];
                            r+=p.r; g+=p.g; b+=p.b; a+=p.a;
                        }
                    if (a == 0) continue;
                    ref int index = ref slots[(v/size)*width+u/size];
                    if (index < 0)
                    {
                        index = active++;
                        if (tiles.Count == index) tiles.Add(new Color32[size*size]);
                        else if (tiles[index].Length < size*size) tiles[index] = new Color32[size*size];
                        else Array.Clear(tiles[index], 0, size*size);
                    }
                    int k = (v%size)*size + u%size;
                    var pixel = new Color32((byte)(r/area),(byte)(g/area),(byte)(b/area),(byte)(a/area));
                    tiles[index][k] = Over(tiles[index][k], pixel);
                }
        }

        public Texture2D Upload()
        {
            if (active == 0) return null;
            int columns = (int)Math.Ceiling(Math.Sqrt(active));
            int w = Math.Max(width,columns*size), h = height+size*((active+columns-1)/columns);
            var atlas = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "Crown generated bank details", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            try
            {
                var pixels = atlas.GetRawTextureData<Color32>();
                for (int i = 0; i < width*height; i++)
                {
                    int slot = slots[i];
                    pixels[(i/width)*w+i%width] = slot < 0 ? default :
                        new Color32((byte)(slot%columns), (byte)(slot/columns), 0, 255);
                }
                for (int i = 0; i < active; i++)
                {
                    int origin = (height+(i/columns)*size)*w+(i%columns)*size;
                    for (int j = 0; j < size; j++)
                        Unity.Collections.NativeArray<Color32>.Copy(tiles[i], j*size, pixels, origin+j*w, size);
                }
                atlas.Apply(false,true);
                return atlas;
            }
            catch
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(atlas);
                else UnityEngine.Object.DestroyImmediate(atlas);
                throw;
            }
        }

        public int TileSize => active == 0 ? 0 : size;
    }
}
