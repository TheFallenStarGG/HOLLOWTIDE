using System.Collections.Generic;
using UnityEngine;

public static class Surfaces
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
    static Material hollowBase, litBase, addBase, alphaBase;
    static bool hollowOk;
    static bool init;

    public static bool UsingCustomShader { get { Init(); return hollowOk; } }

    static void Init()
    {
        if (init) return;
        init = true;
        hollowBase = Resources.Load<Material>("HollowVertex");
        if (hollowBase == null)
        {
            var sh = Shader.Find("Hollow/Vertex");
            if (sh != null) hollowBase = new Material(sh);
        }
        hollowOk = hollowBase != null && hollowBase.shader != null && hollowBase.shader.isSupported;
        litBase = Resources.Load<Material>("BaseLit");
        addBase = Resources.Load<Material>("FxAdd");
        alphaBase = Resources.Load<Material>("FxAlpha");
        if (litBase == null) litBase = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (addBase == null) addBase = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        if (alphaBase == null) alphaBase = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
    }

    public static Material Surf(string kind, Color tint, float smooth = 0.15f, float tiling = 0.5f, float detail = 1f, float bump = 0.03f, bool doubleSided = false)
    {
        Init();
        string key = "S|" + kind + "|" + tint.r.ToString("0.00") + tint.g.ToString("0.00") + tint.b.ToString("0.00") + "|" + smooth + "|" + tiling + "|" + detail + "|" + bump + "|" + doubleSided;
        Material m;
        if (mats.TryGetValue(key, out m)) return m;
        Texture2D t = Detail(kind);
        float gain = PackFor(kind) != null && packTex.ContainsKey(kind) ? 1.15f : 2f;
        if (packTex.ContainsKey(kind)) t = packTex[kind];
        if (hollowOk)
        {
            m = new Material(hollowBase);
            m.SetTexture("_BaseMap", t);
            m.SetColor("_Tint", tint);
            m.SetFloat("_Tiling", tiling);
            m.SetFloat("_DetailAmt", detail);
            m.SetFloat("_DetailGain", gain);
            m.SetFloat("_Bump", packTex.ContainsKey(kind) ? 0f : bump);
            m.SetFloat("_Smooth", smooth);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
        }
        else
        {
            m = new Material(litBase);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
        }
        mats[key] = m;
        return m;
    }

    public static Material Wood(Color tint, float smooth = 0.2f) { return Surf("wood", tint, smooth, 0.8f, 1f, 0.01f); }
    public static Material Grained(Color tint)
    {
        Init();
        string key = "U|" + tint.r.ToString("0.00") + tint.g.ToString("0.00") + tint.b.ToString("0.00");
        Material m;
        if (mats.TryGetValue(key, out m)) return m;
        m = new Material(Surf("grain", tint, 0.2f, 1.1f, 1f, 0.006f));
        if (hollowOk) m.SetFloat("_UseUV", 1f);
        mats[key] = m;
        return m;
    }

    public static Material Stone(Color tint, float smooth = 0.12f) { return Surf("stone", tint, smooth, 0.5f, 1f, 0.03f); }
    public static Material Plaster(Color tint, float smooth = 0.08f) { return Surf("plaster", tint, smooth, 0.7f, 0.8f, 0.008f); }
    public static Material Metal(Color tint, float smooth = 0.4f) { return Surf("metal", tint, smooth, 1.1f, 0.9f, 0.02f); }
    public static Material Cloth(Color tint) { return Surf("cloth", tint, 0.03f, 2.5f, 1f, 0.02f); }
    public static Material Flat(Color tint, float smooth = 0.1f) { return Surf("none", tint, smooth, 1f, 0f, 0f); }

    public static Material Terrain()
    {
        var m = Surf("ground", Color.white, 0.10f, 0.35f, 1.1f, 0.10f);
        return m;
    }

    public static Material Water()
    {
        Init();
        Material m;
        if (mats.TryGetValue("water", out m)) return m;
        var sea = Resources.Load<Material>("HollowWater");
        if (sea == null)
        {
            var sh = Shader.Find("Hollow/Water");
            if (sh != null) sea = new Material(sh);
        }
        if (sea != null && sea.shader != null && sea.shader.isSupported)
        {
            mats["water"] = sea;
            return sea;
        }
        if (hollowOk)
        {
            m = new Material(hollowBase);
            m.SetTexture("_BaseMap", Detail("water"));
            m.SetColor("_Tint", new Color(0.015f, 0.03f, 0.045f));
            m.SetFloat("_Tiling", 0.16f);
            m.SetFloat("_DetailAmt", 0.6f);
            m.SetFloat("_DetailGain", 2f);
            m.SetFloat("_Bump", 0.12f);
            m.SetFloat("_Smooth", 0.93f);
            m.SetVector("_Scroll", new Vector4(0.012f, 0.007f, 0f, 0f));
            m.SetColor("_Refl", new Color(0.10f, 0.15f, 0.24f, 1f));
        }
        else
        {
            m = new Material(litBase);
            m.SetColor("_BaseColor", new Color(0.02f, 0.04f, 0.06f));
            m.SetFloat("_Smoothness", 0.9f);
        }
        mats["water"] = m;
        return m;
    }

    public static Material Grass(Color tint)
    {
        Init();
        string key = "G" + tint.r.ToString("0.00") + tint.g.ToString("0.00");
        Material m;
        if (mats.TryGetValue(key, out m)) return m;
        if (hollowOk)
        {
            m = new Material(hollowBase);
            m.SetTexture("_BaseMap", Detail("none"));
            m.SetColor("_Tint", tint);
            m.SetFloat("_DetailAmt", 0f);
            m.SetFloat("_Bump", 0f);
            m.SetFloat("_Smooth", 0.05f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_Sway", 0.18f);
        }
        else
        {
            m = new Material(litBase);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Cull", 0f);
        }
        mats[key] = m;
        return m;
    }

    public static Material Glow(Color hdr)
    {
        Init();
        string key = "E" + hdr.r.ToString("0.0") + hdr.g.ToString("0.0") + hdr.b.ToString("0.0");
        Material m;
        if (mats.TryGetValue(key, out m)) return m;
        m = new Material(Resources.Load<Material>("BaseUnlit") ?? new Material(Shader.Find("Universal Render Pipeline/Unlit")));
        m.SetColor("_BaseColor", hdr);
        mats[key] = m;
        return m;
    }

    public static Material Additive(Texture tex, Color c)
    {
        Init();
        var m = new Material(addBase);
        m.SetColor("_BaseColor", c);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        return m;
    }

    public static Material Alpha(Texture tex, Color c)
    {
        Init();
        var m = new Material(alphaBase);
        m.SetColor("_BaseColor", c);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        return m;
    }

    static readonly Dictionary<string, Texture2D> packTex = new Dictionary<string, Texture2D>();
    static bool packsLoaded;

    static string PackFor(string kind)
    {
        switch (kind) { case "rock": return "tex-rock"; case "stone": return "tex-stone"; default: return null; }
    }

    static void LoadPacks()
    {
        if (packsLoaded) return;
        packsLoaded = true;
        foreach (var kind in new[] { "rock", "stone" })
        {
            string pack = PackFor(kind);
            try
            {
                var all = Resources.LoadAll<Texture2D>("Downloaded/" + pack);
                foreach (var t in all)
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("color") || n.Contains("albedo") || n.Contains("diffuse")) { packTex[kind] = t; break; }
                }
            }
            catch (System.Exception) { }
        }
    }

    static Texture2D Detail(string kind)
    {
        LoadPacks();
        Texture2D t;
        if (texs.TryGetValue(kind, out t)) return t;
        switch (kind)
        {
            case "wood": t = Make(512, WoodPx); break;
            case "stone": t = Make(512, StonePx); break;
            case "grain": t = Make(512, GrainPx); break;
            case "plaster": t = Make(512, PlasterPx); break;
            case "metal": t = Make(256, MetalPx); break;
            case "rock": t = Make(256, RockPx); break;
            case "cloth": t = Make(128, ClothPx); break;
            case "ground": t = Make(256, GroundPx); break;
            case "water": t = Make(256, WaterPx); break;
            default: t = Make(4, (x, y, s) => new Color(0.5f, 0.5f, 0.5f, 0.5f)); break;
        }
        texs[kind] = t;
        return t;
    }

    static Texture2D Make(int size, System.Func<int, int, int, Color> f)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) px[y * size + x] = f(x, y, size);
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }

    static float Tile(int x, int y, int size, float freq, float off)
    {
        off += 100f;
        float fx = x / (float)size, fy = y / (float)size;
        float a = Mathf.PerlinNoise(fx * freq + off, fy * freq + off);
        float b = Mathf.PerlinNoise((fx - 1f) * freq + off, fy * freq + off);
        float c = Mathf.PerlinNoise((fx - 1f) * freq + off, (fy - 1f) * freq + off);
        float d = Mathf.PerlinNoise(fx * freq + off, (fy - 1f) * freq + off);
        return a * (1f - fx) * (1f - fy) + b * fx * (1f - fy) + c * fx * fy + d * (1f - fx) * fy;
    }

    static float Fbm(int x, int y, int size, float f0, float off)
    {
        return Tile(x, y, size, f0, off) * 0.55f + Tile(x, y, size, f0 * 2.1f, off + 5f) * 0.3f + Tile(x, y, size, f0 * 4.3f, off + 9f) * 0.15f;
    }

    static float Lattice(int x, int y, int px, int py, int seed)
    {
        x = ((x % px) + px) % px; y = ((y % py) + py) % py;
        return Hash(x + seed * 131, y + seed * 17);
    }

    static float Periodic(float u, float v, int px, int py, int seed)
    {
        float x = u * px, y = v * py;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        return Mathf.Lerp(
            Mathf.Lerp(Lattice(xi, yi, px, py, seed), Lattice(xi + 1, yi, px, py, seed), fx),
            Mathf.Lerp(Lattice(xi, yi + 1, px, py, seed), Lattice(xi + 1, yi + 1, px, py, seed), fx), fy);
    }

    static float GrainValue(float u, float v, int seed)
    {
        float warp = Periodic(u, v, 3, 5, seed) * 0.09f;
        float fibre = Periodic(u, v + warp, 6, 72, seed + 1) * 0.55f + Periodic(u, v + warp, 14, 144, seed + 2) * 0.25f;
        return fibre + Periodic(u, v, 5, 9, seed + 3) * 0.2f;
    }

    static Color WoodPx(int x, int y, int s)
    {
        float u = x / (float)s, v = y / (float)s;
        int plank = Mathf.Min(7, (int)(v * 8f));
        float py = v * 8f - plank;
        float g = GrainValue(Mathf.Repeat(u + Hash(plank, 9), 1f), v, plank + 3);
        float edge = Mathf.Clamp01(Mathf.Min(py, 1f - py) * 16f);
        float c = 0.5f * (0.86f + 0.28f * Hash(plank, 3)) * (0.74f + 0.52f * g) * Mathf.Lerp(0.6f, 1f, edge);
        return new Color(c, c * 0.97f, c * 0.93f, (0.45f + 0.25f * g) * edge);
    }

    static Color GrainPx(int x, int y, int s)
    {
        float u = x / (float)s, v = y / (float)s;
        float g = GrainValue(u, v, 40);
        float c = 0.5f * (0.72f + 0.56f * g) * (0.92f + 0.16f * Periodic(u, v, 7, 7, 44));
        return new Color(c, c * 0.97f, c * 0.93f, 0.4f + 0.3f * g);
    }

    static Color StonePx(int x, int y, int s)
    {
        float u = x / (float)s, v = y / (float)s;
        float wu = u + (Periodic(u, v, 12, 12, 61) - 0.5f) * 0.035f, wv = v + (Periodic(u, v, 12, 12, 62) - 0.5f) * 0.035f;
        int row = Mathf.FloorToInt(wv * 6f);
        float shifted = wu * 3f + (((row % 2) + 2) % 2) * 0.5f;
        int block = Mathf.FloorToInt(shifted);
        float lx = shifted - block, ly = wv * 6f - row;
        float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(lx, 1f - lx) * 22f, Mathf.Min(ly, 1f - ly) * 11f));
        float n = Periodic(u, v, 9, 9, 63) * 0.5f + Periodic(u, v, 27, 27, 64) * 0.3f + Periodic(u, v, 90, 90, 65) * 0.2f;
        float tone = 0.82f + 0.36f * Hash(((row % 6) + 6) % 6 * 13 + ((block % 3) + 3) % 3, 5);
        float c = 0.5f * tone * (0.65f + 0.7f * n) * Mathf.Lerp(0.58f, 1f, edge);
        return new Color(c, c, c * 1.02f, Mathf.Lerp(0.15f, 0.55f + 0.35f * n, edge));
    }

    static Color PlasterPx(int x, int y, int s)
    {
        float u = x / (float)s, v = y / (float)s;
        float n = Periodic(u, v, 4, 4, 71) * 0.55f + Periodic(u, v, 11, 11, 72) * 0.3f + Periodic(u, v, 31, 31, 73) * 0.15f;
        float grit = Periodic(u, v, 110, 110, 74);
        float crack = Mathf.Clamp01(1f - Mathf.Abs(Periodic(u, v, 6, 6, 75) - 0.5f) * 40f) * Mathf.Clamp01((Periodic(u, v, 3, 3, 76) - 0.55f) * 5f);
        float c = 0.5f * (0.74f + 0.52f * n) * (0.94f + 0.12f * grit) * (1f - crack * 0.35f);
        return new Color(c, c, c * 0.98f, 0.4f + 0.3f * n + 0.2f * grit - crack * 0.3f);
    }

    static Color MetalPx(int x, int y, int s)
    {
        float n = Fbm(x, y, s, 4f, 11f);
        float rust = Mathf.Clamp01((n - 0.42f) * 3.5f);
        float streak = Mathf.PerlinNoise(x * 0.4f, y * 0.02f);
        float v = 0.5f * (0.75f + 0.5f * streak);
        return new Color(Mathf.Lerp(v, v * 1.35f, rust), Mathf.Lerp(v, v * 0.78f, rust), Mathf.Lerp(v, v * 0.55f, rust), 0.5f + 0.4f * rust);
    }

    static Color RockPx(int x, int y, int s)
    {
        float n = Fbm(x, y, s, 4f, 21f);
        float ridge = 1f - Mathf.Abs(Tile(x, y, s, 7f, 33f) * 2f - 1f);
        float v = 0.5f * (0.6f + 0.8f * n) * (0.85f + 0.3f * ridge);
        return new Color(v, v * 1.01f, v * 1.03f, 0.25f + 0.75f * ridge * n);
    }

    static Color ClothPx(int x, int y, int s)
    {
        float wx = 0.5f + 0.5f * Mathf.Sin(x * 1.6f), wy = 0.5f + 0.5f * Mathf.Sin(y * 1.6f);
        float v = 0.5f * (0.8f + 0.4f * (wx * wy));
        return new Color(v, v, v, 0.5f);
    }

    static Color GroundPx(int x, int y, int s)
    {
        float n = Fbm(x, y, s, 8f, 41f);
        float speck = Mathf.PerlinNoise(x * 0.9f, y * 0.9f);
        float v = 0.5f * (0.65f + 0.7f * n) * (0.9f + 0.2f * speck);
        return new Color(v, v, v, 0.2f + 0.8f * (n * 0.6f + speck * 0.4f));
    }

    static Color WaterPx(int x, int y, int s)
    {
        float a = Tile(x, y, s, 5f, 51f), b = Tile(x, y, s, 11f, 61f);
        float h = a * 0.65f + b * 0.35f;
        return new Color(0.5f, 0.5f, 0.5f, h);
    }

    static float Hash(int a, int b)
    {
        unchecked
        {
            int h = a * 73856093 ^ b * 19349663;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    public static Texture2D BeamGradient()
    {
        Texture2D t;
        if (texs.TryGetValue("beam", out t)) return t;
        t = new Texture2D(4, 128, TextureFormat.RGBA32, false, true);
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            float a = Mathf.Pow(1f - v, 1.6f) * Mathf.SmoothStep(0f, 1f, v * 14f);
            for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        t.wrapMode = TextureWrapMode.Clamp;
        t.Apply();
        texs["beam"] = t;
        return t;
    }

    public static Texture2D SoftDisc()
    {
        Texture2D t;
        if (texs.TryGetValue("disc", out t)) return t;
        const int n = 64;
        t = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = (1f - d) * (1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.wrapMode = TextureWrapMode.Clamp;
        t.Apply();
        texs["disc"] = t;
        return t;
    }

    public static Texture2D Footprint()
    {
        Texture2D t;
        if (texs.TryGetValue("foot", out t)) return t;
        const int n = 64;
        t = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float sole = 1f - Mathf.Clamp01((Mathf.Pow(u / 0.42f, 2f) + Mathf.Pow((v - 0.35f) / 0.5f, 2f)) - 0.85f) * 6f;
                float heel = 1f - Mathf.Clamp01((Mathf.Pow(u / 0.34f, 2f) + Mathf.Pow((v + 0.62f) / 0.28f, 2f)) - 0.85f) * 6f;
                float a = Mathf.Clamp01(Mathf.Max(sole, heel)) * 0.85f;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.wrapMode = TextureWrapMode.Clamp;
        t.Apply();
        texs["foot"] = t;
        return t;
    }
}
