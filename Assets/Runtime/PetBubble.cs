using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Phoebe
{
    // Portrait-local units. The background and glyphs both use Sprites/Default:
    // each pass premultiplies once before the window compositor reads the pixels.
    internal sealed class PetBubble : IDisposable
    {
        const int MaxChars = 10, FontPx = 32, Ppu = 2;
        const int W = 224 * Ppu, H = 56 * Ppu;
        const float FeetOffset = 114, SideLimit = 160;
        readonly SpriteRenderer card;
        readonly MeshRenderer letters;
        readonly Font font;
        readonly Texture2D paper;
        readonly Sprite sprite;
        readonly Mesh mesh;
        readonly Material ink;
        readonly Color32[] pixels = new Color32[W * H];
        readonly Vector3[] points = new Vector3[MaxChars * 4];
        readonly Vector2[] uv = new Vector2[MaxChars * 4];
        readonly int[] indices = new int[MaxChars * 6];
        string phrase;
        float age, lifetime;
        int halfWidth;
        bool stale, disposed;

        internal PetBubble(Transform actor)
        {
            card = new GameObject("Phoebe • speech").AddComponent<SpriteRenderer>();
            card.transform.SetParent(actor, false);
            card.sortingOrder = 60;
            paper = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "Speech paper", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            sprite = Sprite.Create(paper, new Rect(0, 0, W, H), Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            card.sprite = sprite;

            var text = new GameObject("Lettering");
            text.transform.SetParent(card.transform, false);
            mesh = new Mesh { name = "Speech glyphs", hideFlags = HideFlags.DontSave };
            text.AddComponent<MeshFilter>().sharedMesh = mesh;
            letters = text.AddComponent<MeshRenderer>();
            letters.sortingOrder = 61;
            ink = new Material(card.sharedMaterial) { name = "Speech ink", hideFlags = HideFlags.DontSave };
            letters.sharedMaterial = ink;
            Hide();

            font = Font.CreateDynamicFontFromOSFont(new[] {
                "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑", "DengXian",
                "SimHei", "SimSun", "PingFang SC", "Noto Sans CJK SC", "Source Han Sans SC"
            }, FontPx);
            Font.textureRebuilt += OnRebuild;
        }

        void OnRebuild(Font changed)
        {
            if (changed == font) stale = true;
        }

        internal void Say(string line, float seconds = 3f)
        {
            if (disposed) return;
            if (!font || string.IsNullOrWhiteSpace(line) || seconds <= 0) { Hide(); return; }
            line = line.Trim().Replace('\n', ' ').Replace('\r', ' ');
            if (line.Length > MaxChars) line = line.Substring(0, MaxChars - 1) + "…";
            stale |= line != phrase;
            phrase = line;
            lifetime = seconds;
            age = 0;
        }

        internal void Hide()
        {
            lifetime = 0;
            if (card) card.enabled = false;
            if (letters) letters.enabled = false;
        }

        internal void Tick(float dt, float roomAboveFeet, float roomLeft, float roomRight)
        {
            if (disposed || lifetime <= 0 || !card) return;
            age += dt;
            if (age >= lifetime) { Hide(); return; }
            if (stale && !Layout()) { stale = true; Hide(); return; }

            float left = halfWidth + 5 - Mathf.Min(SideLimit, roomLeft);
            float right = Mathf.Min(SideLimit, roomRight) - halfWidth - 5;
            float ceiling = roomAboveFeet - FeetOffset - 22;
            // Keep the pointer over the hat and reserve space for the outline/shadow.
            bool fits = ceiling >= 119 && left <= right && left <= 58 && right >= -58;
            card.enabled = letters.enabled = fits;
            if (!fits) return;

            float enter = Mathf.SmoothStep(0, 1, age / .16f);
            float alpha = enter * Mathf.SmoothStep(0, 1, (lifetime - age) / .23f);
            float x = Mathf.Clamp(0, left, right);
            float y = Mathf.Min(ceiling, 121 + 5 * enter);
            card.transform.localPosition = new Vector3(Mathf.Round(x), Mathf.Round(y), 0);
            card.color = new Color(1, 1, 1, alpha);
            ink.color = new Color(.23f, .23f, .35f, alpha);
        }

        // Use the font atlas at double resolution and align the visible glyph bounds
        // rather than the font's baseline, which differs across CJK fallback fonts.
        bool Layout()
        {
            font.RequestCharactersInTexture(phrase, FontPx, FontStyle.Normal);
            stale = false;
            int pen = 0, count = 0;
            int bottom = int.MaxValue, top = int.MinValue;
            foreach (char ch in phrase)
            {
                if (!font.GetCharacterInfo(ch, out var g, FontPx, FontStyle.Normal)) return false;
                if (g.maxX > g.minX && g.maxY > g.minY)
                {
                    int i = count * 4, k = count * 6;
                    points[i] = new Vector3(pen + g.minX, g.minY);
                    points[i + 1] = new Vector3(pen + g.minX, g.maxY);
                    points[i + 2] = new Vector3(pen + g.maxX, g.maxY);
                    points[i + 3] = new Vector3(pen + g.maxX, g.minY);
                    uv[i] = g.uvBottomLeft;
                    uv[i + 1] = g.uvTopLeft;
                    uv[i + 2] = g.uvTopRight;
                    uv[i + 3] = g.uvBottomRight;
                    indices[k] = i; indices[k + 1] = i + 1; indices[k + 2] = i + 2;
                    indices[k + 3] = i; indices[k + 4] = i + 2; indices[k + 5] = i + 3;
                    top = Mathf.Max(top, g.maxY);
                    bottom = Mathf.Min(bottom, g.minY);
                    count++;
                }
                pen += g.advance;
            }
            if (count == 0 || !font.material || !font.material.mainTexture) return false;
            float scale = Mathf.Min(1f / Ppu, 164f / Mathf.Max(1, pen));
            int width = Mathf.Max(38, Mathf.CeilToInt((pen * scale + 44) * .5f));
            if (width != halfWidth) Paint(width);
            Vector3 origin = new Vector3(8 - Mathf.Round(pen * scale * .5f),
                                         -Mathf.Round((top + bottom) * scale * .5f));
            for (int i = 0; i < count * 4; ++i) points[i] = points[i] * scale + origin;
            mesh.Clear();
            mesh.SetVertices(points, 0, count * 4);
            mesh.SetUVs(0, uv, 0, count * 4);
            mesh.SetTriangles(indices, 0, count * 6, 0);
            ink.mainTexture = font.material.mainTexture;
            return true;
        }

        static float Distance(float x, float y, float half)
        {
            float dx = Mathf.Abs(x) - half + 15, dy = Mathf.Abs(y) - 3;
            float ax = Mathf.Max(dx, 0), ay = Mathf.Max(dy, 0);
            float box = Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(dx, dy), 0) - 15;
            float tip = Mathf.Max(y + 10, (Mathf.Abs(x) - y - 24) * .7071f);
            return Mathf.Min(box, tip);
        }

        // Only repaint when the measured width changes. Keep straight-alpha colors
        // in the texture, including the translucent soft edge and the small pointer.
        void Paint(int width)
        {
            halfWidth = width;
            var rim = new Color(.90f, .74f, .56f);
            var gold = new Color(1, .66f, .20f);
            for (int row = 0; row < H; row++)
            {
                float y = (row + .5f - H * .5f) / Ppu;
                var baseColor = Color.Lerp(new Color(1, .947f, .883f), new Color(1, .997f, .974f), (y + 18) / 36);
                for (int col = 0; col < W; col++)
                {
                    float x = (col + .5f - W * .5f) / Ppu;
                    float d = Distance(x, y, width);
                    Color c;
                    if (d > .45f)
                    {
                        float a = Mathf.Clamp01(1 - Distance(x, y + 1.3f, width) * .25f);
                        c = new Color(.22f, .16f, .32f, .23f * a * a);
                    }
                    else
                    {
                        c = Color.Lerp(baseColor, rim, Mathf.Clamp01(d + 1.15f));
                        c.a = Mathf.Clamp01(.55f - d);
                        float sx = x + width - 16;
                        if (Mathf.Abs(sx) < 10 && Mathf.Abs(y) < 10)
                        {
                            float glint = (Mathf.Abs(sx) + 1.45f) * (Mathf.Abs(y) + 1.8f);
                            c = Color.Lerp(c, gold, (12.8f - glint) * .35f);
                            float rx = sx - 4.8f, ry = y - 4.7f;
                            c = Color.Lerp(c, new Color(1, .78f, .47f), 1.8f - rx * rx - ry * ry);
                        }
                    }
                    pixels[row * W + col] = c;
                }
            }
            paper.SetPixels32(pixels);
            paper.Apply(false, false);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Font.textureRebuilt -= OnRebuild;
            Hide();
            if (card) Object.Destroy(card.gameObject);
            if (mesh) Object.Destroy(mesh);
            if (ink) Object.Destroy(ink);
            if (sprite) Object.Destroy(sprite);
            if (paper) Object.Destroy(paper);
            if (font) Object.Destroy(font);
        }
    }
}
