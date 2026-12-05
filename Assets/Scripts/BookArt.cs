using System.Collections.Generic;
using UnityEngine;

public static class BookArt
{
    public static readonly Color Ink = new Color(0.10f, 0.075f, 0.05f, 1f);
    public static readonly Color InkSoft = new Color(0.10f, 0.075f, 0.05f, 0.62f);
    public static readonly Color InkFaint = new Color(0.10f, 0.075f, 0.05f, 0.30f);
    public static readonly Color Gold = new Color(0.82f, 0.70f, 0.40f, 1f);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1274126177;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    public static float Fbm(float x, float y, float s)
    {
        float a = Mathf.PerlinNoise(x + s * 17.13f, y + s * 9.71f);
        float b = Mathf.PerlinNoise(x * 2.1f + s * 3.7f, y * 2.1f + s * 5.3f);
        float c = Mathf.PerlinNoise(x * 4.3f + s * 11.9f, y * 4.3f + s * 2.9f);
        return a * 0.55f + b * 0.3f + c * 0.15f;
    }

    public static float Sm(float a, float b, float x)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
    }

    public static Color Mul(Color c, float s)
    {
        return new Color(c.r * s, c.g * s, c.b * s, 1f);
    }

    public static byte B(float f)
    {
        return (byte)(Mathf.Clamp01(f) * 255f);
    }

    public static float CovP(float d, float w)
    {
        return Mathf.Clamp01(w - d + 0.5f);
    }

    public static Sprite Finish(Color32[] px, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, w, h), Mid, 100f);
    }

    public static Sprite PageSprite(bool left)
    {
        string key = left ? "pageL" : "pageR";
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;
        const int W = 256, H = 336;
        var px = new Color32[W * H];
        float seed = left ? 1f : 2f;
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                float dSpine = left ? 1f - u : u;
                float dOuter = left ? u : 1f - u;
                float dTop = Mathf.Min(v, 1f - v);
                float n = Fbm(u * 3f, v * 4f, seed);
                float g = Hash(x, y, 3) * 0.05f;
                float sh = 0.90f + n * 0.12f - g;
                Color c = new Color(0.86f * sh, 0.79f * sh, 0.64f * sh, 1f);
                float gutter = 1f - Sm(0f, 0.2f, dSpine);
                c = Color.Lerp(c, new Color(0.30f, 0.21f, 0.12f, 1f), gutter * gutter * 0.55f + gutter * 0.08f);
                float burn = 1f - Sm(0f, 0.05f, Mathf.Min(dOuter, dTop));
                c = Color.Lerp(c, new Color(0.45f, 0.32f, 0.17f, 1f), burn * 0.45f);
                float f2 = Mathf.PerlinNoise(u * 9f + seed * 4f, v * 12f + seed);
                if (f2 > 0.72f) c = Color.Lerp(c, new Color(0.55f, 0.38f, 0.18f, 1f), Mathf.Clamp01((f2 - 0.72f) * 1.6f) * 0.5f);
                px[y * W + x] = new Color32(B(c.r), B(c.g), B(c.b), 255);
            }
        }
        s = Finish(px, W, H);
        cache[key] = s;
        return s;
    }

    static float Lighthouse(float dx, float dy)
    {
        float ax = Mathf.Abs(dx);
        float m = 0f;
        float hw = Mathf.Lerp(0.44f, 0.26f, Mathf.InverseLerp(-1.1f, 0.5f, dy));
        float tower = (1f - Sm(0f, 0.05f, ax - hw)) * Sm(-1.12f, -1.08f, dy) * (1f - Sm(0.48f, 0.52f, dy));
        m = Mathf.Max(m, tower * 0.9f);
        float gal = (1f - Sm(0f, 0.04f, ax - 0.40f)) * Sm(0.49f, 0.51f, dy) * (1f - Sm(0.58f, 0.60f, dy));
        m = Mathf.Max(m, gal);
        float lantern = (1f - Sm(0f, 0.04f, ax - 0.2f)) * Sm(0.59f, 0.61f, dy) * (1f - Sm(0.94f, 0.96f, dy));
        float hollow = (1f - Sm(0f, 0.04f, ax - 0.12f)) * Sm(0.66f, 0.68f, dy) * (1f - Sm(0.88f, 0.9f, dy));
        m = Mathf.Max(m, lantern * (1f - hollow));
        float rh = Mathf.Lerp(0.3f, 0f, Mathf.InverseLerp(0.95f, 1.28f, dy));
        float roof = (1f - Sm(0f, 0.04f, ax - rh)) * Sm(0.94f, 0.96f, dy) * (1f - Sm(1.27f, 1.29f, dy));
        m = Mathf.Max(m, roof);
        float bd = Mathf.Abs(dy - 0.77f);
        float beam = 0f;
        if (ax > 0.28f && ax < 1.9f) beam = (1f - Sm(0f, 0.03f, bd - (ax - 0.2f) * 0.2f)) * 0.55f * (1f - Sm(1.2f, 1.9f, ax));
        m = Mathf.Max(m, beam);
        float wave = Mathf.Abs(dy + 1.2f - 0.035f * Mathf.Sin(dx * 8f));
        m = Mathf.Max(m, (1f - Sm(0.02f, 0.05f, wave)) * (1f - Sm(1.2f, 1.8f, ax)));
        return m;
    }

    public static Sprite Leather(bool front, bool mirrored)
    {
        string key = "leather" + (front ? "F" : "B") + (mirrored ? "M" : "N");
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;
        const int W = 256, H = 336;
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int xs = mirrored ? W - 1 - x : x;
                float u = (xs + 0.5f) / W, v = (y + 0.5f) / H;
                float grain = Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                float mott = Fbm(u * 4f, v * 5f, 5f);
                float sh = 0.62f + mott * 0.6f + (grain - 0.5f) * 0.2f;
                Color c = new Color(0.085f * sh, 0.13f * sh, 0.12f * sh, 1f);
                float edge = Mathf.Min(Mathf.Min(xs, W - 1 - xs), Mathf.Min(y, H - 1 - y));
                float wear = (1f - Sm(0f, 16f, edge)) * Mathf.Clamp01(Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 1.8f - 0.25f);
                c = Color.Lerp(c, new Color(0.36f, 0.30f, 0.20f, 1f), wear * 0.6f);
                float spine = 1f - Sm(0f, 0.10f, u);
                c = Mul(c, 1f - spine * 0.55f);
                if (front)
                {
                    float i1 = Mathf.Abs(edge - 24f), i2 = Mathf.Abs(edge - 31f);
                    float line = Mathf.Max(CovP(i1, 1.1f), CovP(i2, 0.7f) * 0.6f);
                    c = Color.Lerp(c, new Color(0.62f, 0.52f, 0.30f, 1f), line * 0.55f * (0.6f + 0.4f * grain));
                    float dx = (xs - 0.55f * W) / 58f, dy = (y - 0.56f * H) / 58f;
                    float m = Lighthouse(dx, dy);
                    c = Color.Lerp(c, new Color(0.70f, 0.58f, 0.32f, 1f), m * (0.72f + 0.28f * grain));
                }
                px[y * W + x] = new Color32(B(c.r), B(c.g), B(c.b), 255);
            }
        }
        s = Finish(px, W, H);
        cache[key] = s;
        return s;
    }

    public static Sprite Rule()
    {
        const string key = "rule";
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;
        const int W = 256, H = 8;
        var px = new Color32[W * H];
        for (int x = 0; x < W; x++)
        {
            float pressure = 0.55f + 0.45f * Mathf.PerlinNoise(x * 0.04f, 3.3f);
            float thick = 1.1f + pressure * 1.4f;
            float wobble = (Mathf.PerlinNoise(x * 0.02f, 7.7f) - 0.5f) * 1.6f;
            float taper = Sm(0f, 16f, x) * Sm(0f, 16f, W - 1 - x);
            for (int y = 0; y < H; y++)
            {
                float d = Mathf.Abs(y + 0.5f - H * 0.5f - wobble);
                float a = CovP(d, thick) * (0.55f + 0.45f * pressure) * taper;
                px[y * W + x] = new Color32(255, 255, 255, B(a));
            }
        }
        s = Finish(px, W, H);
        cache[key] = s;
        return s;
    }

    const float PXI = 48f;

    static float CovU(float d, float w)
    {
        return Mathf.Clamp01((w - d) * PXI + 0.5f);
    }

    static float SegU(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.00001f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }

    static float LineU(Vector2 p, float w, params Vector2[] pts)
    {
        float d = 1e9f;
        for (int i = 0; i < pts.Length - 1; i++) d = Mathf.Min(d, SegU(p, pts[i], pts[i + 1]));
        return CovU(d, w);
    }

    static float RingU(Vector2 p, float r, float w)
    {
        return CovU(Mathf.Abs(p.magnitude - r), w);
    }

    static float DiscU(Vector2 p, float r)
    {
        return CovU(p.magnitude - r, 0f);
    }

    static Vector2 V(float x, float y)
    {
        return new Vector2(x, y);
    }

    static Vector2 Rot(Vector2 p, float deg)
    {
        float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
    }

    static float IcoKey(Vector2 p0, float bow, int teeth, bool square, float shaft)
    {
        Vector2 p = Rot(p0, 45f);
        float a;
        if (square)
        {
            float cx = -0.52f;
            a = LineU(p, 0.065f, V(cx - bow, -bow), V(cx + bow, -bow), V(cx + bow, bow), V(cx - bow, bow), V(cx - bow, -bow));
        }
        else
        {
            a = RingU(p - V(-0.52f, 0f), bow, 0.065f);
        }
        a = Mathf.Max(a, LineU(p, 0.065f, V(-0.52f + bow, 0f), V(shaft, 0f)));
        for (int i = 0; i < teeth; i++)
        {
            float tx = shaft - 0.14f * i;
            a = Mathf.Max(a, LineU(p, 0.06f, V(tx, 0f), V(tx, -0.26f + 0.04f * i)));
        }
        return a;
    }

    static float IcoCrowbar(Vector2 p)
    {
        float a = LineU(p, 0.07f, V(-0.6f, 0.6f), V(0.35f, -0.35f), V(0.5f, -0.42f), V(0.62f, -0.3f), V(0.62f, -0.14f));
        a = Mathf.Max(a, LineU(p, 0.06f, V(-0.6f, 0.6f), V(-0.78f, 0.5f)));
        a = Mathf.Max(a, LineU(p, 0.06f, V(-0.6f, 0.6f), V(-0.5f, 0.78f)));
        return a;
    }

    static float IcoOil(Vector2 p)
    {
        float a = LineU(p, 0.05f, V(-0.18f, 0.8f), V(-0.18f, 0.45f), V(-0.5f, 0.1f), V(-0.5f, -0.7f), V(0.5f, -0.7f), V(0.5f, 0.1f), V(0.18f, 0.45f), V(0.18f, 0.8f), V(-0.18f, 0.8f));
        a = Mathf.Max(a, LineU(p, 0.05f, V(-0.5f, -0.1f), V(0.5f, -0.1f)));
        a = Mathf.Max(a, DiscU(p - V(0f, -0.4f), 0.13f));
        a = Mathf.Max(a, LineU(p, 0.08f, V(-0.2f, 0.88f), V(0.2f, 0.88f)));
        return a;
    }

    static float IcoMantle(Vector2 p)
    {
        Vector2 q = new Vector2(p.x * 1.25f, (p.y + 0.1f) * 0.9f);
        float a = RingU(q, 0.62f, 0.055f);
        if (q.magnitude < 0.6f)
        {
            float h1 = Mathf.Abs(Mathf.Repeat((p.x + p.y) * 4f, 1f) - 0.5f) * 0.25f;
            float h2 = Mathf.Abs(Mathf.Repeat((p.x - p.y) * 4f, 1f) - 0.5f) * 0.25f;
            a = Mathf.Max(a, Mathf.Max(CovU(h1, 0.02f), CovU(h2, 0.02f)) * 0.6f);
        }
        a = Mathf.Max(a, RingU(p - V(0f, 0.72f), 0.12f, 0.04f));
        return a;
    }

    static float IcoCrank(Vector2 p)
    {
        float a = Mathf.Max(RingU(p - V(-0.35f, 0.35f), 0.2f, 0.06f), DiscU(p - V(-0.35f, 0.35f), 0.07f));
        a = Mathf.Max(a, LineU(p, 0.07f, V(-0.35f, 0.35f), V(0.35f, -0.35f)));
        a = Mathf.Max(a, LineU(p, 0.07f, V(0.35f, -0.35f), V(0.62f, -0.08f)));
        a = Mathf.Max(a, DiscU(p - V(0.65f, -0.05f), 0.12f));
        return a;
    }

    static float IcoLens(Vector2 p)
    {
        float a = RingU(p, 0.8f, 0.05f);
        a = Mathf.Max(a, RingU(p, 0.58f, 0.045f));
        a = Mathf.Max(a, RingU(p, 0.36f, 0.04f));
        a = Mathf.Max(a, DiscU(p, 0.14f));
        a = Mathf.Max(a, LineU(p, 0.06f, V(0.57f, -0.57f), V(0.9f, -0.9f)));
        return a;
    }

    static float IcoWeight(Vector2 p)
    {
        float a = LineU(p, 0.06f, V(-0.5f, -0.75f), V(0.5f, -0.75f), V(0.32f, 0.05f), V(-0.32f, 0.05f), V(-0.5f, -0.75f));
        a = Mathf.Max(a, RingU(p - V(0f, 0.3f), 0.17f, 0.055f));
        a = Mathf.Max(a, LineU(p, 0.05f, V(0f, 0.47f), V(0f, 0.85f)));
        a = Mathf.Max(a, LineU(p, 0.04f, V(-0.4f, -0.3f), V(0.4f, -0.3f)));
        return a;
    }

    static float IcoLantern(Vector2 p)
    {
        float a = LineU(p, 0.05f, V(-0.22f, 0.55f), V(-0.17f, 0.82f), V(0.17f, 0.82f), V(0.22f, 0.55f));
        a = Mathf.Max(a, LineU(p, 0.07f, V(-0.36f, 0.55f), V(0.36f, 0.55f)));
        a = Mathf.Max(a, LineU(p, 0.07f, V(-0.36f, -0.6f), V(0.36f, -0.6f)));
        a = Mathf.Max(a, LineU(p, 0.05f, V(-0.3f, 0.55f), V(-0.3f, -0.6f)));
        a = Mathf.Max(a, LineU(p, 0.05f, V(0.3f, 0.55f), V(0.3f, -0.6f)));
        a = Mathf.Max(a, DiscU(p - V(0f, -0.02f), 0.15f));
        a = Mathf.Max(a, LineU(p, 0.05f, V(0f, 0.12f), V(0f, 0.3f)));
        return a;
    }

    static float IconAt(string id, Vector2 p)
    {
        switch (id)
        {
            case "lantern": return IcoLantern(p);
            case "gatekey": return IcoKey(p, 0.26f, 2, false, 0.85f);
            case "cottagekey": return IcoKey(p, 0.2f, 1, false, 0.7f);
            case "towerkey": return IcoKey(p, 0.3f, 3, false, 0.9f);
            case "schoolkey": return IcoKey(p, 0.22f, 2, true, 0.75f);
            case "hollowkey": return IcoKey(p, 0.26f, 3, true, 0.9f);
            case "crowbar": return IcoCrowbar(p);
            case "oil": return IcoOil(p);
            case "mantle": return IcoMantle(p);
            case "crank": return IcoCrank(p);
            case "lens": return IcoLens(p);
            case "weight": return IcoWeight(p);
            default: return RingU(p, 0.5f, 0.05f);
        }
    }

    public static Sprite ItemIcon(string id)
    {
        string key = "item_" + id;
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;
        const int S = 96;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                var pt = new Vector2((x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f);
                pt.x += (Mathf.PerlinNoise(pt.x * 5f + 3f, pt.y * 5f) - 0.5f) * 0.03f;
                pt.y += (Mathf.PerlinNoise(pt.x * 5f, pt.y * 5f + 8f) - 0.5f) * 0.03f;
                float a = Mathf.Clamp01(IconAt(id, pt));
                px[y * S + x] = new Color32(255, 255, 255, B(a));
            }
        }
        s = Finish(px, S, S);
        cache[key] = s;
        return s;
    }
}
