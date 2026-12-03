using System.Collections.Generic;
using UnityEngine;

// Every material in the game. Procedural detail textures are generated here (colour in RGB as a ~0.5 multiplier,
// height in alpha). ambientCG packs downloaded by tools/fetch_assets.sh override the rock and stone surfaces when present.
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

    // ------------------------------------------------------------------ the main surface material
    // kind: wood, stone, plaster, metal, rock, gravel, grass, cloth, water, none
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
            // fallback: plain URP Lit (no world-space texturing)
            m = new Material(litBase);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
        }
        mats[key] = m;
        return m;
    }

    public static Material Wood(Color tint, float smooth = 0.2f) { return Surf("wood", tint, smooth, 0.8f, 1f, 0.04f); }
    public static Material Stone(Color tint, float smooth = 0.12f) { return Surf("stone", tint, smooth, 0.5f, 1f, 0.05f); }
    public static Material Plaster(Color tint, float smooth = 0.08f) { return Surf("plaster", tint, smooth, 0.7f, 0.8f, 0.02f); }
    public static Material Metal(Color tint, float smooth = 0.4f) { return Surf("metal", tint, smooth, 1.1f, 0.9f, 0.02f); }
    public static Material Cloth(Color tint) { return Surf("cloth", tint, 0.03f, 2.5f, 1f, 0.02f); }
    public static Material Flat(Color tint, float smooth = 0.1f) { return Surf("none", tint, smooth, 1f, 0f, 0f); }

    // terrain: vertex colours carry the look, the detail texture adds grain and bump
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

    // self-lit colour for flames, windows, dials (HDR values bloom)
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

    // additive soft-textured light (beams, halos): colour * texture alpha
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

    // ------------------------------------------------------------------ optional downloaded texture packs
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

    // ------------------------------------------------------------------ procedural detail textures
    static Texture2D Detail(string kind)
    {
        LoadPacks();
        Texture2D t;
        if (texs.TryGetValue(kind, out t)) return t;
        switch (kind)
        {
            case "wood": t = Make(256, WoodPx); break;
            case "stone": t = Make(256, StonePx); break;
            case "plaster": t = Make(256, PlasterPx); break;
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

    // tileable noise: four shifted Perlin samples blended so the texture wraps without seams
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

    static Color WoodPx(int x, int y, int s)
    {
        int planks = 8, ph = s / planks;
        int pi = y / ph, py = y % ph;
        float tone = 0.78f + 0.4f * Hash(pi, 3);
        float grain = Mathf.PerlinNoise(x * 0.012f + pi * 7.3f, y * 0.35f + pi * 3.1f) * 0.6f + Mathf.PerlinNoise(x * 0.05f + pi, y * 0.9f) * 0.4f;
        float gap = (py < 2 || py > ph - 3) ? 0.35f : 1f;
        float seam = (Mathf.Abs(((x + pi * 83) % s) - s / 2) < 2) ? 0.5f : 1f;
        float v = 0.5f * tone * (0.7f + 0.6f * grain) * gap * seam;
        float h = (0.4f + 0.5f * grain) * gap * seam;
        return new Color(v, v * 0.97f, v * 0.93f, h);
    }

    static Color StonePx(int x, int y, int s)
    {
        int rows = 6, rh = s / rows;
        int ri = y / rh;
        int bw = s / 3;
        int ox = (ri % 2) * (bw / 2);
        int bx = (x + ox) % s;
        int bi = (x + ox) / bw;
        int lx = bx % bw, ly = y % rh;
        bool mortar = lx < 3 || ly < 3;
        float tone = 0.8f + 0.4f * Hash(ri * 13 + bi, 5);
        float n = Fbm(x, y, s, 6f, ri * 3f);
        float v = 0.5f * tone * (0.65f + 0.7f * n);
        float h = mortar ? 0.1f : 0.55f + 0.4f * n;
        if (mortar) v *= 0.55f;
        return new Color(v, v, v * 1.02f, h);
    }

    static Color PlasterPx(int x, int y, int s)
    {
        float n = Fbm(x, y, s, 3f, 2f);
        float f = Tile(x, y, s, 22f, 4f);
        float v = 0.5f * (0.7f + 0.6f * n) * (0.92f + 0.16f * f);
        return new Color(v, v, v * 0.98f, 0.3f + 0.7f * f);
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

    // ------------------------------------------------------------------ misc generated textures (cached)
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

    // wet footprint (shoe sole + heel) used by the footprint trail decals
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
