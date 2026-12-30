using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    // Bottom row first, straight alpha. Bake once per size / score.
    internal static class StarArt
    {
        static readonly Color Ink = new Color32(52, 31, 54, 255);
        static readonly Color Cream = new Color32(255, 252, 218, 255);
        static readonly Color Amber = new Color32(255, 146, 55, 255);
        static readonly Color Gold = new Color32(255, 235, 102, 255);
        static readonly Color Navy = new Color32(37, 49, 99, 255);
        static readonly Color Ice = new Color32(166, 250, 255, 255);

        static float Length(float x, float y) => Sqrt(x*x + y*y);
        static Color Paint(Color under, Color ink, float distance, float scale) =>
            Color.Lerp(under, ink, .5f - distance * scale);

        internal static Color32[] Ball(int size)
        {
            var pixels = new Color32[size * size];
            float r = .31f * size;
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + .5f - size*.5f) / r, y = (j + .5f - size*.5f) / r;
                // Fold into one half point and measure from its rounded edge.
                const float sector = 2*PI / 5;
                float angle = Round(Atan2(x, y) / sector) * sector;
                float c = Cos(angle), s = Sin(angle);
                float u = Abs(x*c - y*s), v = .79f - x*s - y*c;
                float t = Clamp01((u*.27f + v*.42f) / (.27f*.27f + .42f*.42f));
                float edge = Length(u - t*.27f, v - t*.42f);
                float d = (u*.42f > v*.27f ? edge : -edge) - .21f;

                var col = Gold;
                col.a = .65f * SmoothStep(0, 1, (.55f - d)*2);
                col = Paint(col, Cream, d - .065f, r);
                col = Paint(col, Ink, d, r);
                col = Paint(col, Color.Lerp(Amber, Gold, y + .66f), d + .115f, r);
                col = Paint(col, Cream, Length((x + .09f)*1.6f, y - .55f) - .114f, r);

                float a = Abs(x);
                col = Paint(col, new Color(1, .48f, .38f), Length(a - .38f, (y + .13f)*1.75f) - .105f, r);
                col = Paint(col, Ink, Length(a - .255f, Max(0, Abs(y - .065f) - .065f)) - .078f, r);
                float smile = Length(x, y + .06f) - .123f;
                col = Paint(col, Ink, Max(Abs(smile) - .044f, y + .096f), r);

                float glint = Min(Abs(x + .83f)*1.55f + Abs(y - .8f), Abs(x - 1.09f)*1.55f + Abs(y + .32f));
                col = Paint(col, Gold, glint - .23f, r);
                pixels[j*size + i] = Paint(col, Cream, glint - .13f, r);
            }
            return pixels;
        }

        internal static Color32[] Glint(int size)
        {
            var pixels=new Color32[size*size];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                float x=Abs(i+.5f-size*.5f), y=Abs(j+.5f-size*.5f);
                float d=x+y+3*x*y/size;
                Color c=Color.Lerp(Cream,Amber,d/(size*.49f));
                c.a=Clamp01(.5f+size*.49f-d);
                pixels[j*size+i]=c;
            }
            return pixels;
        }

        internal static Color32[] Paddle(int width, int height, int score)
        {
            var pixels = new Color32[width * height];
            float h = height, cap = width / (2*h) - .5f, spacing = (cap - .27f) / 5;
            for (int j = 0; j < height; j++)
            for (int i = 0; i < width; i++)
            {
                float x = (i + .5f - width*.5f) / h, y = (j + .5f) / h - .5f;
                float end = Abs(x) - cap;
                float d = Length(Max(0, end), y) - .25f;
                var col = Ice;
                col.a = .55f * SmoothStep(0, 1, 1 - d*4);
                col = Paint(col, Navy, d, h);
                col = Paint(col, Color.white, d + .047f, h);
                col = Paint(col, Color.Lerp(new Color(.22f, .5f, .91f), Ice, (y + .18f)*3), d + .085f, h);

                // Ten jewel sockets between the two gold clasps, filled from left to right.
                int slot = Clamp(FloorToInt(x / spacing) + 5, 0, 9);
                float gem = Length(x - (slot - 4.5f)*spacing, y + .01f);
                bool lit = slot < score;
                col = Paint(col, Navy, gem - (lit ? .124f : .087f), h);
                col = Paint(col, lit ? Gold : Ice, gem - (lit ? .091f : .049f), h);
                float button = Length(end, y);
                col = Paint(col, Navy, button - .219f, h);
                col = Paint(col, Color.Lerp(Amber, Gold, .65f + y*4), button - .18f, h);
                col = Paint(col, Cream, Abs(end)*1.38f + Abs(y) - .132f, h);
                pixels[j*width + i] = col;
            }
            return pixels;
        }
    }
}
