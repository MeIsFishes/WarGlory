using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    // One reusable surface per owner. The scroll viewport clips the entire diagram as a single image.
    internal sealed class CrownSkillDiagram
    {
        private readonly CrownSkillRangePreview board = new();
        private Texture2D surface;
        private const int Step = 64;
        private static readonly Color32 Ink = new(68, 44, 28, 255);
        private static readonly Color32 Gold = new(255, 212, 98, 255);
        private static readonly Color32 Ivory = new(255, 243, 199, 255);

        internal void Bind(RawImage image, CrownSkillCsvData skill, CrownUnitStats stats, CrownUnitState caster = null)
        {
            board.Build(skill, stats, caster);
            image.gameObject.SetActive(board.Width > 0);
            if (board.Width == 0) return;
            int rise = board.Range == 0 ? 0 : Mathf.RoundToInt(Step * Mathf.Min(1.25f, .35f + .19f * board.Range));
            int extra = Mathf.Max(0, rise + 8 - (Step / 2 - board.Top * Step));
            int width = Step * board.Width, height = Step * board.Height + extra;
            if (surface == null)
                surface = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    { name = "Skill range", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            else if (surface.width != width || surface.height != height)
                surface.Reinitialize(width, height, TextureFormat.RGBA32, false);
            var pixels = surface.GetRawTextureData<Color32>();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = default;

            void Box(int x, int y, int w, int h, Color32 color)
            {
                for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) pixels[j * width + i] = color;
            }
            void Disc(int x, int y, int radius, Color32 color)
            {
                for (int j = -radius; j <= radius; j++)
                for (int i = -radius; i <= radius; i++)
                    if (i * i + j * j <= radius * radius) pixels[(y + j) * width + x + i] = color;
            }

            int start = Step / 2 - board.Left * Step;
            int baseline = (board.Height + board.Top) * Step - Step / 2;
            int end = start + board.Range * Step;
            for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
            {
                int left = x * Step, bottom = y * Step;
                Box(left + 1, bottom + 1, Step - 2, Step - 2, new Color32(106, 78, 48, 200));
                Box(left + 4, bottom + 4, Step - 8, Step - 8, new Color32(250, 229, 182, 220));
            }
            foreach (var cell in board.Effects)
            {
                int x = start + cell.X * Step - Step / 2, y = baseline - cell.Y * Step - Step / 2;
                Box(x + 1, y + 1, Step - 2, Step - 2, new Color32(135, 37, 27, 255));
                Box(x + 4, y + 4, Step - 8, Step - 8, new Color32(215, 62, 46, 255));
            }
            if (end > start)
            {
                // The derivative of 4h·t(1-t) at the target is -4h. Keep the shaft behind the tip.
                var tangent = new Vector2(end - start, -4 * rise).normalized;
                for (int pass = 0; pass < 2; pass++)
                for (int x = start; x <= end; x++)
                {
                    float t = (float)(x - start) / (end - start);
                    int y = baseline + Mathf.RoundToInt(4 * rise * t * (1 - t));
                    if ((end - x) * tangent.x + (baseline - y) * tangent.y < 16) break;
                    Disc(x, y, pass == 0 ? 5 : 2, pass == 0 ? Ink : Gold);
                }
                for (int y = -30; y <= 30; y++)
                for (int x = -30; x <= 30; x++)
                {
                    float along = -x * tangent.x - y * tangent.y;
                    float across = Mathf.Abs(x * tangent.y - y * tangent.x);
                    if (along > 26 || across > along * .56f) continue;
                    bool fill = along <= 23 && across <= along * .56f - 3;
                    pixels[(baseline + y) * width + end + x] = fill ? Gold : Ink;
                }
            }
            // A pawn distinguishes the caster even when its cell is affected.
            Disc(start, baseline, 25, Ink);
            Disc(start, baseline, 22, new Color32(35, 80, 113, 255));
            Disc(start, baseline + 8, 7, Ivory);
            Box(start - 5, baseline - 8, 11, 11, Ivory);
            Box(start - 10, baseline - 12, 21, 5, Ivory);
            surface.Apply(false, false);
            image.texture = surface;
        }

        internal static float Place(RawImage image, float center, float top, float width, float cellSize)
        {
            if (!image.gameObject.activeSelf) return 0;
            var texture = image.texture;
            float scale = Mathf.Min(cellSize / Step, Mathf.Min(width / texture.width, 144f / texture.height));
            var rect = image.rectTransform;
            rect.sizeDelta = new Vector2(texture.width, texture.height) * scale;
            rect.anchoredPosition = new Vector2(center, -top);
            return rect.sizeDelta.y;
        }

        internal void Release()
        {
            if (surface == null) return;
            if (Application.isPlaying) Object.Destroy(surface);
            else Object.DestroyImmediate(surface);
            surface = null;
        }
    }
}
