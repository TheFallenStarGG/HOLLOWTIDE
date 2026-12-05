using System.Collections;
using UnityEngine;

public class FogDirector : MonoBehaviour
{
    public static FogDirector I;

    public static readonly Color HorizonColor = new Color(0.16f, 0.21f, 0.29f);

    public float density = 0.14f;
    public float groundFalloff = 0.5f;
    public float altitudeFalloff = 0.3f;
    public float pooling = 0.3f;
    public float maxDistance = 70f;
    public float noiseScaleA = 0.026f;
    public float noiseScaleB = 0.065f;
    public Vector2 wind = new Vector2(0.55f, 0.3f);
    public float thinnest = 0.15f;
    public float thickest = 1.6f;
    public Color color = HorizonColor;
    public float fadeInSeconds = 4f;

    public float lightScatter = 1f;
    public float beamStrength = 0.14f;
    public float handGlowStrength = 0.35f;
    public float poolGlowStrength = 0.18f;
    public float lampGlowStrength = 0.4f;
    public float lampReach = 45f;

    const int MapW = 256, MapH = 224;
    const float MapX0 = -168f, MapZ0 = -28f, MapSX = 336f, MapSZ = 280f;
    const int NoiseSize = 128;
    const int LightSlots = 5;

    static readonly int idA = Shader.PropertyToID("_HFogA");
    static readonly int idB = Shader.PropertyToID("_HFogB");
    static readonly int idC = Shader.PropertyToID("_HFogC");
    static readonly int idD = Shader.PropertyToID("_HFogD");
    static readonly int idColor = Shader.PropertyToID("_HFogColor");
    static readonly int idNoise = Shader.PropertyToID("_HollowFogNoise");
    static readonly int idHeight = Shader.PropertyToID("_HollowHeightTex");
    static readonly int idLP = Shader.PropertyToID("_HFogLP");
    static readonly int idLC = Shader.PropertyToID("_HFogLC");
    static readonly int idLD = Shader.PropertyToID("_HFogLD");

    readonly Vector4[] lp = new Vector4[LightSlots];
    readonly Vector4[] lc = new Vector4[LightSlots];
    readonly Vector4[] ld = new Vector4[LightSlots];

    Texture2D noiseTex, heightTex;
    bool baked;
    float ready;
    Light spotL, fillL, poolL;
    float nextPlayerFind, nextLampFind;
    LampStation[] lamps = new LampStation[0];

    public static void Ensure()
    {
        if (I != null) return;
        var go = new GameObject("FogDirector");
        I = go.AddComponent<FogDirector>();
    }

    void Awake()
    {
        I = this;
        Shader.SetGlobalVector(idA, Vector4.zero);
        ClearLights();
        PushLights();
    }

    void Start()
    {
        StartCoroutine(Bake());
    }

    void OnDestroy()
    {
        Shader.SetGlobalVector(idA, Vector4.zero);
        if (I == this) I = null;
    }

    IEnumerator Bake()
    {
        noiseTex = new Texture2D(NoiseSize, NoiseSize, TextureFormat.RGBA32, false, true);
        var np = new Color32[NoiseSize * NoiseSize];
        float t0 = Time.realtimeSinceStartup;
        for (int y = 0; y < NoiseSize; y++)
        {
            for (int x = 0; x < NoiseSize; x++)
            {
                float r = Stretch(Fbm(x, y, NoiseSize, 4f, 0f));
                float g = Stretch(Fbm(x, y, NoiseSize, 6f, 31f));
                np[y * NoiseSize + x] = new Color32((byte)(r * 255f), (byte)(g * 255f), 0, 255);
            }
            if (Time.realtimeSinceStartup - t0 > 0.006f) { yield return null; t0 = Time.realtimeSinceStartup; }
        }
        noiseTex.SetPixels32(np);
        noiseTex.wrapMode = TextureWrapMode.Repeat;
        noiseTex.filterMode = FilterMode.Bilinear;
        noiseTex.Apply(false, true);

        heightTex = new Texture2D(MapW, MapH, TextureFormat.RGBA32, false, true);
        var hp = new Color32[MapW * MapH];
        t0 = Time.realtimeSinceStartup;
        for (int y = 0; y < MapH; y++)
        {
            float wz = MapZ0 + (y + 0.5f) / MapH * MapSZ;
            for (int x = 0; x < MapW; x++)
            {
                float wx = MapX0 + (x + 0.5f) / MapW * MapSX;
                float h = World.H(wx, wz);
                byte v = (byte)(Mathf.Clamp01((h + 4f) / 20f) * 255f);
                hp[y * MapW + x] = new Color32(v, v, v, 255);
            }
            if (Time.realtimeSinceStartup - t0 > 0.006f) { yield return null; t0 = Time.realtimeSinceStartup; }
        }
        heightTex.SetPixels32(hp);
        heightTex.wrapMode = TextureWrapMode.Clamp;
        heightTex.filterMode = FilterMode.Bilinear;
        heightTex.Apply(false, true);

        Shader.SetGlobalTexture(idNoise, noiseTex);
        Shader.SetGlobalTexture(idHeight, heightTex);
        baked = true;
    }

    void LateUpdate()
    {
        RenderSettings.fogColor = color;
        if (!baked) return;
        ready = Mathf.MoveTowards(ready, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInSeconds));
        float mul = 1f;
        var gm = GameManager.I;
        if (gm != null && gm.baseFog > 0.0001f) mul = Mathf.Clamp(RenderSettings.fogDensity / gm.baseFog, 0f, 3f);
        Shader.SetGlobalVector(idA, new Vector4(density * mul * ready, groundFalloff, altitudeFalloff, pooling));
        Shader.SetGlobalVector(idB, new Vector4(MapX0, MapZ0, 1f / MapSX, 1f / MapSZ));
        Shader.SetGlobalVector(idC, new Vector4(wind.x, wind.y, thinnest, thickest));
        Shader.SetGlobalVector(idD, new Vector4(maxDistance, noiseScaleA, noiseScaleB, lightScatter));
        Vector3 fc = Lin(color);
        Shader.SetGlobalVector(idColor, new Vector4(fc.x, fc.y, fc.z, 1f));
        GatherLights();
        PushLights();
    }

    void FindPlayerLights()
    {
        if (spotL != null && fillL != null && poolL != null) return;
        if (PlayerController.I == null || Time.unscaledTime < nextPlayerFind) return;
        nextPlayerFind = Time.unscaledTime + 1f;
        foreach (var l in PlayerController.I.GetComponentsInChildren<Light>(true))
        {
            if (l.name == "LanternSpot") spotL = l;
            else if (l.name == "LanternFill") fillL = l;
            else if (l.name == "LanternPool") poolL = l;
        }
    }

    void FindLamps()
    {
        if (Time.unscaledTime < nextLampFind) return;
        nextLampFind = Time.unscaledTime + 8f;
        lamps = FindObjectsOfType<LampStation>();
    }

    static bool Live(Light l)
    {
        return l != null && l.enabled && l.gameObject.activeInHierarchy && l.intensity > 0.001f;
    }

    static Vector3 Lin(Color c)
    {
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
        return new Vector3(c.r, c.g, c.b);
    }

    void ClearLights()
    {
        for (int i = 0; i < LightSlots; i++)
        {
            lp[i] = Vector4.zero;
            lc[i] = new Vector4(0f, 0f, 0f, -2f);
            ld[i] = new Vector4(0f, 0f, 1f, 0f);
        }
    }

    void SetPoint(int slot, Light l, float k)
    {
        Vector3 pos = l.transform.position;
        Vector3 col = Lin(l.color) * (l.intensity * k);
        lp[slot] = new Vector4(pos.x, pos.y, pos.z, l.range);
        lc[slot] = new Vector4(col.x, col.y, col.z, -2f);
        ld[slot] = new Vector4(0f, 0f, 1f, 0f);
    }

    void SetSpot(int slot, Light l, float k)
    {
        Vector3 pos = l.transform.position;
        Vector3 fwd = l.transform.forward;
        Vector3 col = Lin(l.color) * (l.intensity * k);
        float cosOuter = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad);
        lp[slot] = new Vector4(pos.x, pos.y, pos.z, l.range);
        lc[slot] = new Vector4(col.x, col.y, col.z, cosOuter);
        ld[slot] = new Vector4(fwd.x, fwd.y, fwd.z, 0f);
    }

    void GatherLights()
    {
        ClearLights();
        FindPlayerLights();
        FindLamps();

        if (Live(spotL)) SetSpot(0, spotL, beamStrength);
        if (Live(fillL)) SetPoint(1, fillL, handGlowStrength);
        if (Live(poolL)) SetPoint(2, poolL, poolGlowStrength);

        var cam = Camera.main;
        if (cam == null) return;
        Vector3 cp = cam.transform.position;
        float reach2 = lampReach * lampReach;
        Light best1 = null, best2 = null;
        float d1 = float.MaxValue, d2 = float.MaxValue;
        for (int i = 0; i < lamps.Length; i++)
        {
            var ls = lamps[i];
            if (ls == null) continue;
            var l = ls.lampLight;
            if (!Live(l)) continue;
            float d = (l.transform.position - cp).sqrMagnitude;
            if (d > reach2) continue;
            if (d < d1) { best2 = best1; d2 = d1; best1 = l; d1 = d; }
            else if (d < d2) { best2 = l; d2 = d; }
        }
        if (best1 != null) SetPoint(3, best1, lampGlowStrength);
        if (best2 != null) SetPoint(4, best2, lampGlowStrength);
    }

    void PushLights()
    {
        Shader.SetGlobalVectorArray(idLP, lp);
        Shader.SetGlobalVectorArray(idLC, lc);
        Shader.SetGlobalVectorArray(idLD, ld);
    }

    static float Stretch(float v)
    {
        return Mathf.Clamp01((v - 0.5f) * 2.2f + 0.5f);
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
}
