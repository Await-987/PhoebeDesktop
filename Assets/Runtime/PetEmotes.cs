using UnityEngine;

namespace Phoebe
{
    // Root coordinates are fixed to the portrait, independent of the actor's facing.
    internal sealed partial class PetEmotes : System.IDisposable
    {
        enum Mark { Heart, Spark, Zed, Dust, Bang, Kiss, OrbitStar, Note, Duet, Puff }

        struct Particle
        {
            internal SpriteRenderer view;
            internal Mark mark;
            internal Vector2 start, travel;
            internal float age, life, size, tilt;
        }

        const int Tile = 48;
        readonly Sprite[] art = new Sprite[(int)Mark.Puff + 1];
        readonly Particle[] pool = new Particle[24];
        readonly Transform layer;
        readonly Texture2D atlas;
        int side = 1;
        int danceSide = 1;
        bool disposed;

        internal PetEmotes(Transform root)
        {
            layer = new GameObject("Emotes").transform;
            layer.SetParent(root, false);
            int width = art.Length * Tile;
            atlas = new Texture2D(width, Tile, TextureFormat.RGBA32, false)
            {
                name = "Emote ink", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[width * Tile];
            for (int y = 0; y < Tile; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = Paint((Mark)(x / Tile),
                    (x % Tile + .5f) * (2f / Tile) - 1f, (y + .5f) * (2f / Tile) - 1f);
            atlas.SetPixels32(pixels);
            atlas.Apply(false, true);
            for (int i = 0; i < art.Length; i++)
            {
                art[i] = Sprite.Create(atlas, new Rect(i * Tile, 0, Tile, Tile),
                    Vector2.one * .5f, Tile, 0, SpriteMeshType.FullRect);
                art[i].hideFlags = HideFlags.DontSave;
            }
        }

        internal void Burst(string name)
        {
            if (disposed || !layer) return;
            switch (name)
            {
                case "shy":
                    for(int i=0;i<pool.Length;i++)
                    {
                        if(pool[i].life==0)continue;
                        pool[i].life=0;
                        pool[i].view.enabled=false;
                    }
                    break;
                case "love":
                    side = -side;
                    Add(Mark.Heart, 98 * side, 53, 10 * side, 64, 34, 0, 1.24f, -14 * side);
                    Add(Mark.Heart, -98 * side, 67, -14 * side, 54, 23, .14f, 1.1f, 17 * side);
                    Add(Mark.Heart, 56 * side, 96, 8 * side, 36, 20, .29f, 1f, 8 * side);
                    Add(Mark.Spark, 114 * side, 69, 11 * side, 18, 13, .23f, .55f);
                    Add(Mark.Spark, -76 * side, 95, -6 * side, 12, 16, .34f, .6f);
                    break;
                case "kiss":
                    Add(Mark.Kiss, 2, -20, 105, 85, 36, 0, 1.35f, -11);
                    Add(Mark.Kiss, 4, -20, 122, 41, 22, .13f, 1.12f, 13);
                    Add(Mark.Kiss, 3, -20, 76, 102, 19, .29f, 1.27f, -6);
                    break;
                case "dizzy":
                    // One orbit even if a second spin interrupts the first.
                    Clear(Mark.OrbitStar);
                    for (int i = 0; i < 3; i++)
                        Add(Mark.OrbitStar, 0, 104, 61, 14, 27, 0, 2f, 120 * i);
                    break;
                case "dance":
                    danceSide = -danceSide;
                    Add(Mark.Note, danceSide * 91, 8, danceSide * 27, 63, 34, 0, 1.3f, -13 * danceSide);
                    Add(Mark.Duet, -danceSide * 91, 28, -danceSide * 23, 63, 38, 0, 1.3f, 14 * danceSide);
                    break;
                case "sneeze":
                    Add(Mark.Puff, 26, -24, 97, 13, 33, 0, .64f, -10);
                    Add(Mark.Puff, 27, -25, 79, -22, 25, .06f, .56f, 11);
                    Add(Mark.Puff, 30, -26, 61, 36, 22, .11f, .60f, 19);
                    break;
                case "stars":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float lag = s > 0 ? .12f : 0;
                        Add(Mark.Spark, s * 92, 46, s * 23, 23, 30, lag, .82f, -12 * s);
                        Add(Mark.Spark, s * 70, 86, s * 12, 20, 17, lag + .14f, .64f, 10 * s);
                        Add(Mark.Spark, s * 99, 20, s * 25, 9, 12, lag + .24f, .52f);
                    }
                    break;
                case "ready":
                    Add(Mark.Spark, 82, 61, 10, 12, 28, 0, .55f, -15);
                    Add(Mark.Spark, 100, 52, 8, 12, 14, .085f, .52f);
                    break;
                case "impact":
                    for(int s=-1;s<=1;s+=2)
                    {
                        Add(Mark.Dust,s*38,-110,s*54,11,27,0,.43f);
                        Add(Mark.Dust,s*54,-111,s*62,6,17,.045f,.42f);
                        Add(Mark.Spark,s*43,-102,s*52,47,22,.035f,.54f,-18*s);
                        Add(Mark.Spark,s*56,-102,s*65,23,13,.085f,.46f,10*s);
                    }
                    break;
                case "land":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Add(Mark.Dust, s * 26, -111, s * 46, 9, 21, 0, .38f);
                        Add(Mark.Dust, s * 36, -112, s * 54, 15, 13, .04f, .39f);
                        Add(Mark.Dust, s * 23, -113, s * 30, 5, 14, .07f, .31f);
                        Add(Mark.Spark, s * 50, -107, s * 23, 22, 11, .05f, .34f, -25 * s);
                    }
                    break;
                case "sleep":
                    Add(Mark.Zed, 84, 61, 32, 66, 30, 0, 2.45f, -9);
                    break;
                case "surprise":
                    // The last tap's hearts should not keep flying through a pout.
                    Clear(Mark.Heart);
                    Clear(Mark.Kiss);
                    Clear(Mark.Zed);
                    Add(Mark.Bang, 77, 80, 11, 22, 42, 0, .88f, -15);
                    Add(Mark.Spark, 95, 68, 18, 11, 17, .08f, .58f);
                    Add(Mark.Spark, 54, 99, 5, 17, 14, .12f, .55f);
                    break;
            }
        }

        void Clear(Mark mark)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].life == 0 || pool[i].mark != mark) continue;
                pool[i].life = 0;
                pool[i].view.enabled = false;
            }
        }

        void Add(Mark mark, float x, float y, float dx, float dy, float size,
            float delay, float life, float tilt = 0)
        {
            int index = 0;
            float oldest = -1;
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].life == 0) { index = i; break; }
                float t = pool[i].age / pool[i].life;
                if (t > oldest) { index = i; oldest = t; }
            }
            ref Particle p = ref pool[index];
            if (!p.view)
            {
                p.view = new GameObject("Ink").AddComponent<SpriteRenderer>();
                p.view.transform.SetParent(layer, false);
            }
            p.view.enabled = false;
            p.view.sprite = art[(int)mark];
            p.view.sortingOrder = mark == Mark.Dust ? 50 : mark == Mark.Spark ? 52 : 51;
            p.mark = mark;
            p.start = new Vector2(x, y);
            p.travel = new Vector2(dx, dy);
            p.age = -delay;
            p.life = life;
            p.size = size;
            p.tilt = tilt;
        }

        internal void Tick(float dt)
        {
            if (disposed || !layer) return;
            for (int i = 0; i < pool.Length; i++)
            {
                ref Particle p = ref pool[i];
                if (p.life == 0) continue;
                p.age += dt;
                if (p.age < 0) continue;
                if (p.age >= p.life)
                {
                    p.life = 0;
                    p.view.enabled = false;
                    continue;
                }

                float t = p.age / p.life;
                float u = 1 - t;
                float wave = Mathf.Sin(t * Mathf.PI * 2);
                float fade = Mathf.SmoothStep(0, 1, u * 3.5f);
                float alpha = Mathf.Clamp01(t * 10) * fade;
                float pop = Mathf.Min(1, t * 4) - 1;
                float scale = (1 + pop * pop * (2.6f * pop + 1.6f)) * (.66f + .34f * fade);
                float angle = p.tilt;
                Vector2 pos = p.start + p.travel * (1 - u * u);
                switch (p.mark)
                {
                    case Mark.Heart:
                        pos = p.start + p.travel * t;
                        pos.x += 5 * wave;
                        angle += 8 * wave;
                        break;
                    case Mark.Kiss:
                        // Slip past the cheek at mouth height before opening up and floating away.
                        float rise = Mathf.Clamp01((t - .19f) / .81f);
                        pos.x = p.start.x + 58 * (1 - u * u * u * u) + (p.travel.x - 58) * t + 3 * wave;
                        pos.y = p.start.y - 8 * Mathf.Sin(Mathf.PI * Mathf.Min(1, t / .37f))
                            + p.travel.y * rise * (.55f + .45f * rise);
                        scale *= .22f + .78f * Mathf.SmoothStep(0, 1, (t - .14f) / .23f);
                        angle += 12 * wave;
                        break;
                    case Mark.OrbitStar:
                        // Tilt carries the initial phase. Near stars are larger and lower.
                        float theta = p.tilt * Mathf.Deg2Rad + 4 * Mathf.PI * t;
                        float near = Mathf.Cos(theta);
                        pos.x = p.start.x + p.travel.x * Mathf.Sin(theta);
                        pos.y = p.start.y - p.travel.y * near + 2 * wave;
                        angle = 18 * Mathf.Sin(theta) + 72 * t;
                        scale *= .93f + .17f * near;
                        break;
                    case Mark.Note:
                    case Mark.Duet:
                        float bounce = Mathf.Sin(4 * Mathf.PI * t + (p.mark == Mark.Note ? 0 : Mathf.PI));
                        pos.x += 5 * wave;
                        pos.y = p.start.y + p.travel.y * t + 6 * bounce;
                        angle += 13 * bounce;
                        scale *= 1 + .08f * bounce;
                        break;
                    case Mark.Puff:
                        pos.y = p.start.y + p.travel.y * t;
                        scale *= .32f + .88f * t;
                        angle += 9 * wave;
                        break;
                    case Mark.Spark:
                        angle += (t - .5f) * 52;
                        scale *= .86f + .14f * Mathf.Cos(4 * Mathf.PI * t);
                        break;
                    case Mark.Zed:
                        pos = p.start + p.travel * t;
                        pos.x += 6 * wave;
                        angle += 13 * wave;
                        scale = .42f + .58f * t;
                        break;
                    case Mark.Dust:
                        pos.y = p.start.y + p.travel.y * 4 * t * u;
                        scale *= 1 - .55f * t;
                        alpha *= .76f * u;
                        break;
                    case Mark.Bang:
                        angle += 11 * Mathf.Sin(t * 25) * u * u;
                        break;
                }
                Transform tr = p.view.transform;
                tr.localPosition = new Vector3(pos.x, pos.y, 0);
                tr.localRotation = Quaternion.Euler(0, 0, angle);
                tr.localScale = Vector3.one * (p.size * scale);
                p.view.color = new Color(1, 1, 1, alpha);
                p.view.enabled = true;
            }
        }

        static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

        static float Stroke(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Length(x - ax - t * dx, y - ay - t * dy);
        }

        static float NoteHead(float x, float y) => Length(x, (y - .29f * x) * 1.31f) - .246f;

        // Signed distances in tile space, with straight alpha for Sprites/Default.
        static Color Paint(Mark mark, float x, float y)
        {
            float a = Mathf.Abs(x), b = Mathf.Abs(y);
            float d;
            Color ink;
            Color cream = new Color(1, .985f, .92f);
            float rim = .062f;
            switch (mark)
            {
                case Mark.Heart:
                case Mark.Kiss:
                    float height = y + .69f;
                    d = y >= -.03f ? Length(a - .33f, y - .245f) - .39f
                        : (a - height * (1.02f - .155f * height)) * .74f;
                    ink = Color.Lerp(new Color(.91f, .22f, .39f), new Color(1, .66f, .71f), y + .45f);
                    float shine = Length(x + .44f, (y - .4f - .48f * (x + .44f)) * 1.45f);
                    ink = Color.Lerp(ink, cream, Mathf.Clamp01((.126f - shine) * 19));
                    break;
                case Mark.OrbitStar:
                    // Fold the sample into one half of a five-pointed star, then round its corners.
                    const float sector = 2 * Mathf.PI / 5;
                    float theta = Mathf.Round(Mathf.Atan2(x, y) / sector) * sector;
                    float sx = Mathf.Abs(x * Mathf.Cos(theta) - y * Mathf.Sin(theta));
                    float sy = x * Mathf.Sin(theta) + y * Mathf.Cos(theta);
                    float edge = Stroke(sx, sy, 0, .69f, .224f, .308f);
                    d = (.382f * sx + .224f * (sy - .69f) > 0 ? edge : -edge) - .038f;
                    ink = Color.Lerp(new Color(1, .62f, .05f), new Color(1, .96f, .36f), y + .55f);
                    cream = new Color(1, .68f, .16f);
                    break;
                case Mark.Note:
                    float q = Mathf.Clamp01((.59f - y) / .54f);
                    float flag = Length((x + .055f - .49f * q * (2 - q)) * .76f, y - .59f + q * .54f);
                    d = Mathf.Min(NoteHead(x + .23f, y + .43f),
                        Mathf.Min(flag, Stroke(x, y, -.055f, -.4f, -.055f, .59f)) - .102f);
                    ink = Color.Lerp(new Color(.12f, .59f, .82f), new Color(.39f, .95f, .8f), y + .54f);
                    break;
                case Mark.Duet:
                    float stems = Mathf.Min(Stroke(x, y, -.29f, -.42f, -.29f, .41f),
                        Stroke(x, y, .43f, -.27f, .43f, .56f));
                    float beam = Stroke(x, y, -.28f, .39f, .42f, .54f) - .118f;
                    d = Mathf.Min(Mathf.Min(stems - .087f, beam),
                        Mathf.Min(NoteHead(x + .46f, y + .45f), NoteHead(x - .26f, y + .30f)));
                    ink = Color.Lerp(new Color(.66f, .37f, .94f), new Color(1, .58f, .79f), y + .49f);
                    break;
                case Mark.Puff:
                    d = Mathf.Min(Mathf.Min(Length(x + .41f, y + .05f) - .30f, Length(x - .39f, y) - .34f),
                        Mathf.Min(Length(x + .04f, y - .17f) - .40f, Length(x - .06f, y + .19f) - .36f));
                    ink = Color.Lerp(new Color(.82f, .93f, 1), Color.white, y + .60f);
                    cream = new Color(.64f, .8f, .96f);
                    break;
                case Mark.Zed:
                    float bar = Length(Mathf.Max(a - .42f, 0), b - .47f);
                    float k = Mathf.Clamp((x * .42f + y * .47f) / (.42f * .42f + .47f * .47f), -1, 1);
                    d = Mathf.Min(bar, Length(x - k * .42f, y - k * .47f)) - .113f;
                    ink = Color.Lerp(new Color(.43f, .44f, .76f), new Color(.61f, .79f, .98f), y + .5f);
                    break;
                case Mark.Bang:
                    d = Mathf.Min(Length(x, y - Mathf.Clamp(y, .01f, .58f)) - .12f - .089f * y,
                        Length(x, y + .47f) - .153f);
                    ink = Color.Lerp(new Color(1, .43f, .14f), new Color(1, .84f, .23f), y + .44f);
                    break;
                case Mark.Dust:
                    d = Mathf.Min(Length(a - .34f, y + .1f) - .32f, Length(x, y - .06f) - .43f);
                    ink = Color.Lerp(new Color(.95f, .76f, .48f), cream, y + .67f);
                    ink.a = Mathf.SmoothStep(0, 1, (.12f - d) * 4);
                    return ink;
                default:
                    d = ((a + .18f) * (b + .24f) - .18f) / Length(a + .18f, b + .24f);
                    ink = Color.Lerp(new Color(1, .65f, .1f), cream, -.04f - d * 5);
                    rim = .046f;
                    break;
            }
            ink = Color.Lerp(ink, cream, Mathf.Clamp01(d * 18 + .5f));
            ink.a = Mathf.Clamp01((rim - d) * 16 + .5f);
            return ink;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (layer) Object.Destroy(layer.gameObject);
            foreach (var sprite in art) if (sprite) Object.Destroy(sprite);
            if (atlas) Object.Destroy(atlas);
        }
    }
}
