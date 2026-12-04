using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Zone
{
    public string Name;
    public Bounds B;
    public float Dread;
    public System.Action OnEnter, OnExit;
    public bool Once, Fired, Inside;
}

public static partial class World
{
    public static Transform Root;
    public static Vector3 Spawn = new Vector3(0f, 0.93f, -14.6f);
    public static float SpawnYaw = 0f;

    static readonly List<Zone> zones = new List<Zone>();
    static readonly List<LampStation> lamps = new List<LampStation>();
    static readonly List<Vector4> walkSegs = new List<Vector4>();
    static System.Random rng;
    static Vector4[] pathBox;

    struct Pad { public float x, z, r, fall, y; public Pad(float x, float z, float r, float fall, float y) { this.x = x; this.z = z; this.r = r; this.fall = fall; this.y = y; } }
    struct PathDef { public Vector3[] p; public float w; public PathDef(float w, params Vector3[] p) { this.w = w; this.p = p; } }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    static readonly Pad[] pads =
    {
        new Pad(0f, 2f, 9f, 8f, 0.78f),
        new Pad(-11f, 4f, 5.2f, 4f, 1.2f),
        new Pad(0f, 30f, 6f, 5f, 4.1f),
        new Pad(0f, 53f, 10f, 8f, 3.9f),
        new Pad(31f, 57f, 12f, 6f, 4.2f),
        new Pad(-28f, 60f, 11f, 6f, 4.0f),
        new Pad(-38f, 22f, 7f, 5f, 1.05f),
        new Pad(6f, 98f, 13f, 8f, 11.5f),
        new Pad(2.5f, 64f, 5f, 4f, 5.3f),
        new Pad(-100f, 72f, 6f, 3f, 0.95f),
        new Pad(-114f, 96f, 9f, 3f, 0.9f),
        new Pad(98f, 84f, 19f, 6f, 1.0f),
        new Pad(56f, 81f, 3.5f, 3f, 4.0f),
        new Pad(-60f, 122f, 9f, 5f, 4.0f),
        new Pad(40f, 168f, 13f, 6f, 4.6f),
        new Pad(-34f, 166f, 10f, 5f, 4.4f),
        new Pad(62f, 194f, 12f, 4f, 2.0f),
    };

    static readonly PathDef[] paths =
    {
        new PathDef(1.7f, V(0f, .75f, -1f), V(0f, 1.0f, 7f), V(-2f, 1.6f, 13f), V(-5f, 2.5f, 20f), V(-3f, 3.4f, 26f), V(0f, 4.1f, 31f), V(1f, 4.0f, 38f), V(2f, 3.9f, 45f), V(0f, 3.9f, 52f)),
        new PathDef(1.2f, V(0f, .95f, 5f), V(-5f, 1.1f, 4.5f), V(-8.5f, 1.2f, 4f)),
        new PathDef(1.8f, V(0f, 3.9f, 52f), V(1f, 4.6f, 60f), V(4f, 6.0f, 68f), V(7f, 8.0f, 76f), V(6f, 10.0f, 84f), V(6f, 11.5f, 90f)),
        new PathDef(1.5f, V(0f, 3.9f, 52f), V(8f, 4.0f, 54f), V(16f, 4.1f, 56f), V(25f, 4.2f, 57f)),
        new PathDef(1.5f, V(0f, 3.9f, 52f), V(-8f, 3.95f, 55f), V(-16f, 4.0f, 58f), V(-22f, 4.0f, 60f)),
        new PathDef(1.3f, V(-8f, 3.85f, 48f), V(-16f, 3.5f, 43f), V(-22f, 2.8f, 38f), V(-28.5f, 1.9f, 30f), V(-32f, 1.1f, 22f)),
        new PathDef(1.6f, V(2.5f, 5.3f, 64f), V(14f, 5.0f, 70f), V(28f, 4.5f, 77f), V(46f, 4.2f, 81f), V(56f, 4.0f, 81f), V(68f, 3.4f, 80f), V(80f, 2.4f, 80f), V(88f, 1.4f, 80f)),
        new PathDef(1.6f, V(-11f, 3.9f, 51f), V(-30f, 3.7f, 46f), V(-48f, 3.4f, 50f), V(-62f, 2.4f, 58f), V(-72f, 1.5f, 66f), V(-80f, 1.0f, 70f)),
        new PathDef(1.5f, V(46f, 4.2f, 81f), V(44f, 4.4f, 92f), V(42f, 4.7f, 108f), V(40f, 4.8f, 124f), V(40f, 4.7f, 140f), V(40f, 4.6f, 154f), V(40f, 4.6f, 160f)),
        new PathDef(1.5f, V(-62f, 2.4f, 58f), V(-60f, 3.4f, 72f), V(-58f, 3.8f, 90f), V(-56f, 4.0f, 106f), V(-60f, 4.0f, 118f), V(-52f, 4.2f, 136f), V(-44f, 4.4f, 152f), V(-38f, 4.4f, 160f)),
        new PathDef(1.5f, V(40f, 4.6f, 176f), V(26f, 4.5f, 176f), V(10f, 4.4f, 178f), V(-12f, 4.4f, 174f), V(-26f, 4.4f, 170f)),
        new PathDef(1.5f, V(46f, 4.6f, 172f), V(54f, 4.0f, 180f), V(58f, 3.0f, 186f), V(60f, 2.2f, 190f)),
    };

    static void EnsurePaths()
    {
        if (pathBox != null) return;
        pathBox = new Vector4[paths.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
            foreach (var p in paths[i].p)
            {
                x0 = Mathf.Min(x0, p.x); z0 = Mathf.Min(z0, p.z);
                x1 = Mathf.Max(x1, p.x); z1 = Mathf.Max(z1, p.z);
            }
            float m = paths[i].w + 5f;
            pathBox[i] = new Vector4(x0 - m, z0 - m, x1 + m, z1 + m);
        }
    }

    static bool InBox(Vector4 b, float x, float z) { return x >= b.x && x <= b.z && z >= b.y && z <= b.w; }

    static float Gauss(float x, float z, float cx, float cz, float sx, float sz)
    {
        float dx = (x - cx) / sx, dz = (z - cz) / sz;
        return Mathf.Exp(-(dx * dx + dz * dz) * 0.5f);
    }

    static float PathDist(PathDef pd, float x, float z, out float py)
    {
        float best = 1e9f; py = 0f;
        for (int i = 0; i < pd.p.Length - 1; i++)
        {
            Vector2 a = new Vector2(pd.p[i].x, pd.p[i].z), b = new Vector2(pd.p[i + 1].x, pd.p[i + 1].z), q = new Vector2(x, z);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            float d = (q - (a + ab * t)).magnitude;
            if (d < best) { best = d; py = Mathf.Lerp(pd.p[i].y, pd.p[i + 1].y, t); }
        }
        return best;
    }

    static float Ell(float x, float z, float cx, float cz, float rx, float rz)
    {
        float dx = (x - cx) / rx, dz = (z - cz) / rz;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float SMin(float a, float b, float k)
    {
        float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
        return Mathf.Min(a, b) - h * h * k * 0.25f;
    }

    static float CoastD(float x, float z)
    {
        float d = Ell(x, z, 0f, 55f, 60f, 72f);
        d = SMin(d, Ell(x, z, -90f, 76f, 46f, 52f), 0.4f);
        d = SMin(d, Ell(x, z, 100f, 82f, 42f, 56f), 0.4f);
        d = SMin(d, Ell(x, z, 6f, 160f, 74f, 58f), 0.4f);
        return d;
    }

    public static float H(float x, float z)
    {
        EnsurePaths();
        float d = CoastD(x, z);
        d += (Mathf.PerlinNoise(x * 0.04f + 50f, z * 0.04f + 50f) * 2f - 1f) * 0.09f;
        float land = Mathf.Clamp01((1f - d) / 0.38f);
        land = land * land * (3f - 2f * land);
        float h = Mathf.Lerp(-2.4f, 3.2f, land);
        h += (Mathf.PerlinNoise(x * 0.07f + 9f, z * 0.07f + 3f) - 0.5f) * 2.4f * land;
        h += (Mathf.PerlinNoise(x * 0.23f + 2f, z * 0.23f + 8f) - 0.5f) * 0.5f * land;
        h += Gauss(x, z, 0f, 30f, 16f, 8f) * 2.5f;
        h += Gauss(x, z, 6f, 98f, 16f, 15f) * 8.5f;
        h += Gauss(x, z, -34f, 36f, 9f, 12f) * 3f;
        h += Gauss(x, z, 34f, 22f, 8f, 10f) * 2.2f;
        h += Gauss(x, z, -60f, 120f, 14f, 10f) * 3.5f;
        h += Gauss(x, z, 70f, 140f, 16f, 12f) * 3f;
        h += Gauss(x, z, 98f, 114f, 20f, 8f) * 9f;
        h += Gauss(x, z, 128f, 84f, 8f, 22f) * 8f;
        h += Gauss(x, z, 68f, 84f, 8f, 22f) * 6f;
        float marsh = Gauss(x, z, -96f, 78f, 26f, 30f);
        h = Mathf.Lerp(h, 0.5f + (Mathf.PerlinNoise(x * 0.13f + 31f, z * 0.13f + 17f) - 0.5f) * 1.1f, marsh * 0.9f);
        float tr = (Mathf.Sqrt((x + 114f) * (x + 114f) + (z - 96f) * (z - 96f)) - 17f) / 4.2f;
        h -= Mathf.Exp(-tr * tr) * 3.4f * Mathf.Clamp01(marsh * 3f);
        for (int i = 0; i < pads.Length; i++)
        {
            float pdx = x - pads[i].x, pdz = z - pads[i].z;
            float lim = pads[i].r + pads[i].fall;
            if (pdx > lim || pdx < -lim || pdz > lim || pdz < -lim) continue;
            float dist = Mathf.Sqrt(pdx * pdx + pdz * pdz);
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pads[i].r, pads[i].r + pads[i].fall, dist));
            if (w > 0f) h = Mathf.Lerp(h, pads[i].y, w);
        }
        for (int i = 0; i < paths.Length; i++)
        {
            if (!InBox(pathBox[i], x, z)) continue;
            float py;
            float dist = PathDist(paths[i], x, z, out py);
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(paths[i].w, paths[i].w + 2.6f, dist));
            if (w > 0f) h = Mathf.Lerp(h, py, w);
        }
        return h;
    }

    static float PathMask(float x, float z)
    {
        EnsurePaths();
        float m = 0f;
        for (int i = 0; i < paths.Length; i++)
        {
            if (!InBox(pathBox[i], x, z)) continue;
            float py;
            float dist = PathDist(paths[i], x, z, out py);
            m = Mathf.Max(m, 1f - Mathf.InverseLerp(paths[i].w * 0.7f, paths[i].w * 1.35f, dist));
        }
        return m;
    }

    static bool OpenGround(float x, float z, float pathClear)
    {
        EnsurePaths();
        for (int i = 0; i < paths.Length; i++)
        {
            if (!InBox(pathBox[i], x, z)) continue;
            float py;
            if (PathDist(paths[i], x, z, out py) < paths[i].w + pathClear) return false;
        }
        for (int i = 0; i < pads.Length; i++)
        {
            float dx = x - pads[i].x, dz = z - pads[i].z;
            if (dx * dx + dz * dz < (pads[i].r + 1.5f) * (pads[i].r + 1.5f)) return false;
        }
        return true;
    }

    public static float MarshAt(float x, float z) { return Gauss(x, z, -96f, 78f, 28f, 32f); }

    public static string TerrainSurface(float x, float z)
    {
        if (PathMask(x, z) > 0.45f) return "gravel";
        float h = H(x, z);
        if (h < 1.3f && MarshAt(x, z) > 0.35f) return "water";
        float qx = x - 98f, qz = z - 84f;
        if (qx * qx + qz * qz < 400f) return "stone";
        if (h < 1.3f) return "gravel";
        return "grass";
    }

    static Color TerrainColor(float x, float z, float h, Vector3 n)
    {
        float noise = Mathf.PerlinNoise(x * 0.11f + 4f, z * 0.11f + 7f);
        float fine = Mathf.PerlinNoise(x * 0.9f, z * 0.9f);
        Color grassDark = new Color(0.10f, 0.15f, 0.105f);
        Color grassDry = new Color(0.26f, 0.24f, 0.14f);
        Color c = Color.Lerp(grassDark, grassDry, Mathf.SmoothStep(0.35f, 0.8f, noise));
        c *= 0.8f + 0.4f * fine;
        float moor = Mathf.SmoothStep(120f, 175f, z);
        c = Color.Lerp(c, new Color(0.23f, 0.21f, 0.14f) * (0.8f + 0.4f * fine), moor * 0.5f);
        float sand = 1f - Mathf.InverseLerp(0.5f, 1.7f, h + (noise - 0.5f) * 0.8f);
        c = Color.Lerp(c, new Color(0.30f, 0.27f, 0.22f) * (0.85f + 0.3f * fine), Mathf.Clamp01(sand));
        float wet = 1f - Mathf.InverseLerp(-0.2f, 0.45f, h);
        c = Color.Lerp(c, new Color(0.09f, 0.10f, 0.11f), Mathf.Clamp01(wet));
        float mud = MarshAt(x, z);
        c = Color.Lerp(c, new Color(0.07f, 0.09f, 0.065f) * (0.8f + 0.5f * fine), Mathf.Clamp01(mud * 1.4f) * 0.85f);
        float slope = 1f - n.y;
        float rock = Mathf.SmoothStep(0.16f, 0.34f, slope);
        c = Color.Lerp(c, new Color(0.20f, 0.20f, 0.21f) * (0.8f + 0.4f * noise), rock);
        float qd = Mathf.Sqrt((x - 98f) * (x - 98f) + (z - 84f) * (z - 84f));
        c = Color.Lerp(new Color(0.28f, 0.27f, 0.26f) * (0.85f + 0.3f * fine), c, Mathf.SmoothStep(17f, 26f, qd));
        float pm = PathMask(x, z);
        if (pm > 0f) c = Color.Lerp(c, new Color(0.30f, 0.26f, 0.20f) * (0.8f + 0.4f * fine), Mathf.SmoothStep(0f, 1f, pm));
        return c;
    }

    public static Zone AddZone(string name, Vector3 center, Vector3 size, float dread, System.Action onEnter = null, System.Action onExit = null, bool once = false)
    {
        var z = new Zone { Name = name, B = new Bounds(center, size), Dread = dread, OnEnter = onEnter, OnExit = onExit, Once = once };
        zones.Add(z);
        return z;
    }

    static System.Action Thought(string s, float dur = 4.5f)
    {
        return () => { if (GameManager.I != null) GameManager.I.Say(s, dur); };
    }

    public static void TickZones(Vector3 p, bool playing)
    {
        if (!playing) return;
        for (int i = 0; i < zones.Count; i++)
        {
            var z = zones[i];
            bool inside = z.B.Contains(p);
            if (inside && !z.Inside)
            {
                z.Inside = true;
                if (z.OnEnter != null && (!z.Once || !z.Fired)) { z.Fired = true; z.OnEnter(); }
            }
            else if (!inside && z.Inside)
            {
                z.Inside = false;
                if (z.OnExit != null) z.OnExit();
            }
        }
    }

    public static float DreadAt(Vector3 p)
    {
        float d = 0f;
        for (int i = 0; i < zones.Count; i++)
            if (zones[i].Dread > d && zones[i].B.Contains(p)) d = zones[i].Dread;
        return d;
    }

    public static bool NearLitLamp(Vector3 p)
    {
        for (int i = 0; i < lamps.Count; i++)
            if (lamps[i] != null && lamps[i].lit && (lamps[i].transform.position - p).sqrMagnitude < 64f) return true;
        return false;
    }

    public static void SnuffUnseenLamps(Vector3 p, float minDist, float chance)
    {
        var cam = Camera.main;
        for (int i = 0; i < lamps.Count; i++)
        {
            var l = lamps[i];
            if (l == null || !l.lit) continue;
            Vector3 lp = l.transform.position + Vector3.up * 2.7f;
            if ((lp - p).sqrMagnitude < minDist * minDist) continue;
            if (cam != null && LookCheck.Seen(cam, lp, 120f)) continue;
            if (Random.value < chance) l.Snuff();
        }
    }

    public static void LightAllLamps()
    {
        for (int i = 0; i < lamps.Count; i++)
            if (lamps[i] != null && !lamps[i].lit) lamps[i].Ignite(true);
    }

    static Material mWoodDark, mWoodMid, mWoodPale, mPlaster, mPlasterBlue, mStone, mStoneDark, mRoof, mIron, mRust, mRope, mBlanket,
                    mPaper, mWhite, mRed, mBone, mBlack, mGlass, mWarm, mBrass, mFloorWood, mCloth, mShroud,
                    mTin, mSlate, mChalk, mGlowPaint, mLens, mEyeOff, mEyeOn, mDeadGlass;

    static void InitMaterials()
    {
        mWoodDark = Surfaces.Wood(new Color(0.20f, 0.155f, 0.115f), 0.18f);
        mWoodMid = Surfaces.Wood(new Color(0.30f, 0.225f, 0.155f), 0.2f);
        mWoodPale = Surfaces.Wood(new Color(0.42f, 0.37f, 0.30f), 0.2f);
        mFloorWood = Surfaces.Wood(new Color(0.26f, 0.19f, 0.13f), 0.3f);
        mPlaster = Surfaces.Plaster(new Color(0.50f, 0.49f, 0.44f));
        mPlasterBlue = Surfaces.Plaster(new Color(0.26f, 0.34f, 0.36f));
        mStone = Surfaces.Stone(new Color(0.34f, 0.35f, 0.35f));
        mStoneDark = Surfaces.Stone(new Color(0.20f, 0.21f, 0.22f));
        mRoof = Surfaces.Surf("wood", new Color(0.10f, 0.10f, 0.115f), 0.25f, 0.8f, 1f, 0.05f, true);
        mIron = Surfaces.Metal(new Color(0.09f, 0.09f, 0.10f), 0.45f);
        mRust = Surfaces.Metal(new Color(0.34f, 0.21f, 0.14f), 0.25f);
        mBrass = Surfaces.Metal(new Color(0.55f, 0.42f, 0.16f), 0.55f);
        mTin = Surfaces.Metal(new Color(0.45f, 0.46f, 0.48f), 0.5f);
        mRope = Surfaces.Cloth(new Color(0.28f, 0.22f, 0.14f));
        mBlanket = Surfaces.Cloth(new Color(0.36f, 0.11f, 0.10f));
        mCloth = Surfaces.Cloth(new Color(0.22f, 0.24f, 0.26f));
        mShroud = Surfaces.Cloth(new Color(0.06f, 0.06f, 0.07f));
        mPaper = Surfaces.Flat(new Color(0.78f, 0.72f, 0.56f), 0.05f);
        mWhite = Surfaces.Plaster(new Color(0.74f, 0.73f, 0.68f));
        mRed = Surfaces.Plaster(new Color(0.46f, 0.07f, 0.055f));
        mBone = Surfaces.Cloth(new Color(0.62f, 0.58f, 0.49f));
        mBlack = Surfaces.Flat(new Color(0.01f, 0.01f, 0.012f), 0f);
        mSlate = Surfaces.Flat(new Color(0.035f, 0.05f, 0.045f), 0.15f);
        mChalk = Surfaces.Flat(new Color(0.72f, 0.72f, 0.66f), 0.05f);
        mGlass = Surfaces.Glow(new Color(0.035f, 0.07f, 0.12f));
        mWarm = Surfaces.Glow(new Color(1.5f, 0.85f, 0.35f));
        mGlowPaint = Surfaces.Glow(new Color(0.35f, 1.5f, 1.0f));
        mEyeOff = Surfaces.Glow(new Color(0.02f, 0.045f, 0.05f));
        mEyeOn = Surfaces.Glow(new Color(0.5f, 1.7f, 1.4f));
        mDeadGlass = Surfaces.Glow(new Color(0.05f, 0.05f, 0.05f));
        mLens = Surfaces.Alpha(null, new Color(0.7f, 0.9f, 1f, 0.35f));
    }

    static Transform Grp(string n, Transform p)
    {
        var g = new GameObject(n).transform;
        g.SetParent(p, false);
        return g;
    }

    static GameObject Prim(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool col)
    {
        var go = GameObject.CreatePrimitive(t);
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!col) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Box(Transform p, Vector3 c, Vector3 s, Material m, bool col = true) { return Prim(PrimitiveType.Cube, p, c, s, Quaternion.identity, m, col); }
    static GameObject BoxR(Transform p, Vector3 c, Vector3 s, float yaw, Material m, bool col = true) { return Prim(PrimitiveType.Cube, p, c, s, Quaternion.Euler(0f, yaw, 0f), m, col); }
    static GameObject BoxE(Transform p, Vector3 c, Vector3 s, Vector3 euler, Material m, bool col = true) { return Prim(PrimitiveType.Cube, p, c, s, Quaternion.Euler(euler), m, col); }
    static GameObject Cyl(Transform p, Vector3 c, float r, float h, Material m, bool col = false) { return Prim(PrimitiveType.Cylinder, p, c, new Vector3(r * 2f, h * 0.5f, r * 2f), Quaternion.identity, m, col); }
    static GameObject Sph(Transform p, Vector3 c, float r, Material m, bool col = false) { return Prim(PrimitiveType.Sphere, p, c, Vector3.one * r * 2f, Quaternion.identity, m, col); }

    static GameObject MeshObj(Transform p, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material m, bool col)
    {
        var go = new GameObject(mesh.name);
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (col) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static void Tag(GameObject go, string kind) { go.AddComponent<SurfaceTag>().kind = kind; }
    static void NoShadow(GameObject go) { var r = go.GetComponent<Renderer>(); if (r != null) r.shadowCastingMode = ShadowCastingMode.Off; }
    static float Rnd() { return (float)rng.NextDouble(); }
    static float Rnd(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }
    static Vector3 Ground(float x, float z, float up = 0f) { return new Vector3(x, H(x, z) + up, z); }

    struct Op
    {
        public float a, b, y0, y1;
        public Op(float a, float b, float y0, float y1) { this.a = a; this.b = b; this.y0 = y0; this.y1 = y1; }
    }

    static void Wall(Transform p, Vector3 s, Vector3 e, float h, float th, Material m, params Op[] ops)
    {
        Vector3 d = e - s; d.y = 0f;
        float len = d.magnitude; d /= len;
        Quaternion rot = Quaternion.LookRotation(d);
        var list = new List<Op>(ops);
        list.Sort((u, v) => u.a.CompareTo(v.a));
        System.Action<float, float, float, float> seg = (a, b, y0, y1) =>
        {
            if (b - a < 0.01f || y1 - y0 < 0.01f) return;
            Vector3 c = s + d * ((a + b) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
            var go = Prim(PrimitiveType.Cube, p, c, new Vector3(th, y1 - y0, b - a), rot, m, true);
            Tag(go, "stone");
        };
        float cur = 0f;
        foreach (var o in list)
        {
            seg(cur, o.a, 0f, h);
            seg(o.a, o.b, 0f, o.y0);
            seg(o.a, o.b, o.y1, h);
            cur = o.b;
        }
        seg(cur, len, 0f, h);
    }

    static void Window(Transform p, Vector3 s, Vector3 e, float a, float b, float y0, float y1, Material frame, Material glass = null)
    {
        Vector3 d = e - s; d.y = 0f; d.Normalize();
        Quaternion rot = Quaternion.LookRotation(d);
        float w = b - a, h = y1 - y0;
        Vector3 c = s + d * ((a + b) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
        var g = Prim(PrimitiveType.Cube, p, c, new Vector3(0.04f, h, w), rot, glass != null ? glass : mGlass, true);
        NoShadow(g);
        Prim(PrimitiveType.Cube, p, c, new Vector3(0.07f, 0.05f, w), rot, frame, false);
        Prim(PrimitiveType.Cube, p, c, new Vector3(0.07f, h, 0.05f), rot, frame, false);
        Prim(PrimitiveType.Cube, p, c + Vector3.up * (h * 0.5f), new Vector3(0.09f, 0.07f, w + 0.1f), rot, frame, false);
        Prim(PrimitiveType.Cube, p, c - Vector3.up * (h * 0.5f), new Vector3(0.12f, 0.07f, w + 0.12f), rot, frame, false);
    }

    static Door MakeDoor(Transform p, Vector3 hinge, Vector3 along, float w, float h, Material m, string key, string lockedText, Vector3 inward)
    {
        along.y = 0f; along.Normalize();
        var pivot = Grp("Door", p);
        pivot.position = hinge;
        pivot.rotation = Quaternion.LookRotation(along);
        var panel = Prim(PrimitiveType.Cube, pivot, new Vector3(0f, h * 0.5f, w * 0.5f), new Vector3(0.07f, h, w - 0.04f), Quaternion.identity, m, true);
        Tag(panel, "wood");
        Prim(PrimitiveType.Cube, pivot, new Vector3(0f, h * 0.55f, w * 0.5f), new Vector3(0.1f, 0.12f, w - 0.1f), Quaternion.identity, mIron, false);
        Prim(PrimitiveType.Cube, pivot, new Vector3(0f, h * 0.2f, w * 0.5f), new Vector3(0.1f, 0.12f, w - 0.1f), Quaternion.identity, mIron, false);
        Prim(PrimitiveType.Sphere, pivot, new Vector3(0.07f, h * 0.48f, w * 0.88f), Vector3.one * 0.07f, Quaternion.identity, mBrass, false);
        Prim(PrimitiveType.Sphere, pivot, new Vector3(-0.07f, h * 0.48f, w * 0.88f), Vector3.one * 0.07f, Quaternion.identity, mBrass, false);
        var door = pivot.gameObject.AddComponent<Door>();
        door.leafA = pivot;
        Vector3 nPlus = new Vector3(along.z, 0f, -along.x);
        door.signA = Vector3.Dot(nPlus, inward - hinge) > 0f ? 1f : -1f;
        door.keyId = string.IsNullOrEmpty(key) ? null : key;
        door.lockedText = lockedText;
        return door;
    }

    static GameObject Glint(Transform p, Vector3 localPos, Color c, float size)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = Vector3.one * size;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = Surfaces.Additive(Surfaces.SoftDisc(), c);
        r.shadowCastingMode = ShadowCastingMode.Off;
        g.AddComponent<Billboard>();
        var pu = g.AddComponent<Pulse>(); pu.speed = 1.3f; pu.min = 0.65f; pu.max = 1.1f;
        return g;
    }

    static ItemPickup MakePickup(Transform p, string id, Vector3 pos, float yaw)
    {
        var go = new GameObject("Pickup_" + id);
        go.transform.SetParent(p, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var t = go.transform;
        var pick = go.AddComponent<ItemPickup>();
        pick.itemId = id; pick.itemName = Story.ItemName(id);
        float cs = 0.35f;
        Color glint = new Color(0.45f, 0.75f, 1f, 0.30f);
        switch (id)
        {
            case "lantern":
                LanternModel.Build(t, true).root.localScale = Vector3.one * 1.1f;
                var ll = new GameObject("Light").AddComponent<Light>();
                ll.transform.SetParent(t, false); ll.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                ll.type = LightType.Point; ll.range = 7f; ll.intensity = 1.5f; ll.color = new Color(1f, 0.6f, 0.28f);
                var fl = ll.gameObject.AddComponent<Flicker>(); fl.target = ll; fl.baseIntensity = 1.5f; fl.amount = 0.3f;
                glint = new Color(1f, 0.6f, 0.25f, 0.35f); cs = 0.5f;
                pick.prompt = "TAKE LANTERN";
                break;
            case "gatekey":
            case "cottagekey":
            case "towerkey":
            case "schoolkey":
            case "hollowkey":
                Cyl(t, new Vector3(0f, 0.01f, 0f), 0.05f, 0.012f, mBrass).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Box(t, new Vector3(0f, 0.01f, -0.1f), new Vector3(0.018f, 0.014f, 0.15f), mBrass, false);
                Box(t, new Vector3(0.02f, 0.01f, -0.16f), new Vector3(0.04f, 0.014f, 0.02f), mBrass, false);
                Box(t, new Vector3(0.02f, 0.01f, -0.12f), new Vector3(0.03f, 0.014f, 0.02f), mBrass, false);
                pick.prompt = "TAKE " + Story.ItemName(id);
                break;
            case "oil":
                Box(t, new Vector3(0f, 0.17f, 0f), new Vector3(0.26f, 0.34f, 0.16f), Surfaces.Metal(new Color(0.40f, 0.10f, 0.07f), 0.3f), false);
                Cyl(t, new Vector3(0.09f, 0.38f, 0f), 0.03f, 0.12f, mIron);
                Box(t, new Vector3(0f, 0.36f, 0f), new Vector3(0.2f, 0.02f, 0.08f), mIron, false);
                glint = new Color(1f, 0.65f, 0.3f, 0.3f); cs = 0.55f;
                pick.prompt = "TAKE LAMP OIL";
                break;
            case "mantle":
                Sph(t, new Vector3(0f, 0.07f, 0f), 0.07f, Surfaces.Cloth(new Color(0.55f, 0.5f, 0.42f)));
                Box(t, new Vector3(0f, 0.01f, 0f), new Vector3(0.26f, 0.015f, 0.26f), mBlanket, false);
                pick.prompt = "TAKE MANTLE";
                break;
            case "crank":
                Box(t, new Vector3(0f, 0.02f, 0f), new Vector3(0.05f, 0.04f, 0.34f), mIron, false);
                Box(t, new Vector3(0f, 0.08f, 0.17f), new Vector3(0.05f, 0.14f, 0.05f), mIron, false);
                Box(t, new Vector3(0f, 0.15f, 0.12f), new Vector3(0.05f, 0.04f, 0.14f), mRust, false);
                glint = new Color(0.7f, 0.85f, 1f, 0.3f);
                pick.prompt = "TAKE LENS CRANK";
                break;
            case "crowbar":
                Box(t, new Vector3(0f, 0.03f, 0f), new Vector3(0.04f, 0.04f, 0.7f), mIron, false);
                BoxE(t, new Vector3(0f, 0.07f, 0.35f), new Vector3(0.04f, 0.04f, 0.18f), new Vector3(35f, 0f, 0f), mIron, false);
                BoxE(t, new Vector3(0f, 0.04f, -0.34f), new Vector3(0.04f, 0.04f, 0.14f), new Vector3(-30f, 0f, 0f), mIron, false);
                cs = 0.55f;
                pick.prompt = "TAKE CROWBAR";
                break;
            case "lens":
                Cyl(t, new Vector3(0f, 0.12f, 0f), 0.2f, 0.03f, mLens);
                Cyl(t, new Vector3(0f, 0.12f, 0f), 0.22f, 0.02f, mBrass);
                glint = new Color(0.7f, 0.9f, 1f, 0.4f); cs = 0.5f;
                pick.prompt = "TAKE LENS";
                break;
            case "weight":
                Box(t, new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.28f, 0.24f), mIron, false);
                Cyl(t, new Vector3(0f, 0.3f, 0f), 0.06f, 0.03f, mRust);
                glint = new Color(0.8f, 0.8f, 0.9f, 0.3f); cs = 0.5f;
                pick.prompt = "TAKE COUNTERWEIGHT";
                break;
        }
        var bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(cs, cs, cs); bc.center = new Vector3(0f, cs * 0.4f, 0f);
        Glint(t, new Vector3(0f, cs * 0.45f, 0f), glint, id == "lantern" ? 0.9f : 0.55f);
        return pick;
    }

    static ItemPickup MakeFlask(Transform p, Vector3 pos)
    {
        var go = new GameObject("OilFlask");
        go.transform.SetParent(p, false);
        go.transform.position = pos;
        var t = go.transform;
        Cyl(t, new Vector3(0f, 0.09f, 0f), 0.045f, 0.18f, Surfaces.Glow(new Color(0.55f, 0.22f, 0.04f)));
        Cyl(t, new Vector3(0f, 0.2f, 0f), 0.02f, 0.05f, mWoodDark);
        var pick = go.AddComponent<ItemPickup>();
        pick.itemId = "flask"; pick.itemName = "OIL FLASK"; pick.oil = 38f; pick.prompt = "TAKE OIL FLASK";
        var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(0.3f, 0.3f, 0.3f); bc.center = new Vector3(0f, 0.12f, 0f);
        Glint(t, new Vector3(0f, 0.2f, 0f), new Color(1f, 0.6f, 0.25f, 0.28f), 0.5f);
        return pick;
    }

    static NoteItem MakeNote(Transform p, string id, Vector3 pos, float yaw, float tiltX = 0f)
    {
        var go = new GameObject("Note_" + id);
        go.transform.SetParent(p, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(tiltX, yaw, 0f);
        var sheet = Box(go.transform, Vector3.zero, new Vector3(0.22f, 0.008f, 0.3f), mPaper, false);
        Box(go.transform, new Vector3(-0.03f, 0.006f, 0.05f), new Vector3(0.12f, 0.002f, 0.012f), mBlack, false);
        Box(go.transform, new Vector3(-0.02f, 0.006f, 0.0f), new Vector3(0.14f, 0.002f, 0.012f), mBlack, false);
        Box(go.transform, new Vector3(-0.04f, 0.006f, -0.05f), new Vector3(0.10f, 0.002f, 0.012f), mBlack, false);
        var n = go.AddComponent<NoteItem>();
        n.note = Story.Get(id); n.prompt = "READ NOTE";
        var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(0.36f, 0.12f, 0.4f);
        Glint(go.transform, new Vector3(0f, 0.12f, 0f), new Color(0.9f, 0.85f, 0.6f, 0.22f), 0.45f);
        return n;
    }

    static LampStation MakeLampPost(Transform p, Vector3 pos, bool lightable, Vector3 respawn, float respawnYaw)
    {
        var g = Grp("LampPost", p);
        g.position = pos;
        Box(g, new Vector3(0f, 0.2f, 0f), new Vector3(0.4f, 0.4f, 0.4f), mStoneDark, false);
        Cyl(g, new Vector3(0f, 1.4f, 0f), 0.05f, 2.4f, mIron);
        Cyl(g, new Vector3(0f, 0.55f, 0f), 0.09f, 0.3f, mIron);
        Box(g, new Vector3(0f, 2.62f, 0f), new Vector3(0.34f, 0.04f, 0.34f), mIron, false);
        var glass = Box(g, new Vector3(0f, 2.82f, 0f), new Vector3(0.26f, 0.36f, 0.26f), Surfaces.Glow(new Color(0.04f, 0.045f, 0.05f)), false);
        NoShadow(glass);
        var roof = new GameObject("Roof");
        roof.transform.SetParent(g, false); roof.transform.localPosition = new Vector3(0f, 3.0f, 0f);
        roof.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cone(0.26f, 0.2f, 4);
        roof.AddComponent<MeshRenderer>().sharedMaterial = mIron;
        roof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        var ls = g.gameObject.AddComponent<LampStation>();
        if (!lightable) { ls.interactEnabled = false; ls.lit = false; return ls; }

        var flame = Sph(g, new Vector3(0f, 2.82f, 0f), 0.09f, Surfaces.Glow(new Color(4f, 2.2f, 0.6f)));
        flame.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
        var halo = Glint(g, new Vector3(0f, 2.82f, 0f), new Color(1f, 0.6f, 0.25f, 0.55f), 2.6f);
        var lg = new GameObject("Light").AddComponent<Light>();
        lg.transform.SetParent(g, false); lg.transform.localPosition = new Vector3(0f, 2.7f, 0f);
        lg.type = LightType.Point; lg.range = 14f; lg.intensity = 3.2f; lg.color = new Color(1f, 0.62f, 0.3f); lg.shadows = LightShadows.None;
        var fl = lg.gameObject.AddComponent<Flicker>(); fl.target = lg; fl.baseIntensity = 3.2f; fl.amount = 0.25f;
        flame.SetActive(false); halo.SetActive(false); lg.enabled = false;
        ls.lampLight = lg; ls.flame = flame; ls.halo = halo; ls.respawn = respawn; ls.respawnYaw = respawnYaw;
        var bc = g.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.7f, 3.2f, 0.7f); bc.center = new Vector3(0f, 1.6f, 0f);
        lamps.Add(ls);
        return ls;
    }

    public static IEnumerator Build(System.Action<string> status)
    {
        if (Root != null) Object.Destroy(Root.gameObject);
        zones.Clear(); lamps.Clear(); walkSegs.Clear();
        rng = new System.Random(20261203);
        Root = new GameObject("World").transform;
        Root.gameObject.isStatic = false;
        InitMaterials();
        yield return null;

        if (status != null) status("Raising the island");
        yield return BuildTerrain();
        BuildSea();
        yield return null;
        if (status != null) status("Building the landing");
        BuildDock(); yield return null;
        BuildRadioHut(); yield return null;
        BuildGate(); yield return null;
        if (status != null) status("Building Keepers' Row");
        BuildHub(); yield return null;
        BuildChapel(); yield return null;
        BuildCottage(); yield return null;
        BuildBoathouse(); yield return null;
        BuildBoathouseBarricade(); yield return null;
        if (status != null) status("Draining the marsh");
        BuildMarsh(); yield return null;
        if (status != null) status("Setting the stones");
        BuildTideCircle(); yield return null;
        if (status != null) status("Opening the school");
        BuildSchool(); yield return null;
        if (status != null) status("Cutting the Hollow");
        BuildQuarry(); yield return null;
        if (status != null) status("Lighting the cannery");
        BuildCannery(); yield return null;
        if (status != null) status("Marking the roads");
        BuildLandmarks(); yield return null;
        if (status != null) status("Raising the light");
        BuildLighthouse(); yield return null;
        if (status != null) status("Planting the dead");
        BuildDressing(); yield return null;
        BuildWatchers(); yield return null;
        if (status != null) status("Calling the tide");
        BuildAtmosphere(); yield return null;
        BuildMist();
        yield return null;
    }

    static bool ChunkHasLand(float ax, float az, float cs)
    {
        for (int i = 0; i <= 4; i++)
            for (int k = 0; k <= 4; k++)
                if (H(ax + cs * i / 4f, az + cs * k / 4f) > -0.7f) return true;
        return false;
    }

    static IEnumerator BuildTerrain()
    {
        var grp = Grp("Terrain", Root);
        var mat = Surfaces.Terrain();
        const float x0 = -168f, z0 = -28f, cs = 28f, step = 1.4f;
        for (int cz = 0; cz < 10; cz++)
        {
            for (int cx = 0; cx < 12; cx++)
            {
                float ax = x0 + cx * cs, az = z0 + cz * cs;
                if (!ChunkHasLand(ax, az, cs)) continue;
                var mesh = MeshKit.Terrain(ax, ax + cs, az, az + cs, step, H, TerrainColor);
                mesh.name = "TerrainChunk";
                var go = new GameObject("Chunk_" + cx + "_" + cz);
                go.transform.SetParent(grp, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            yield return null;
        }
    }

    static void BuildSea()
    {
        var go = new GameObject("Sea");
        go.transform.SetParent(Root, false);
        go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Sheet(420f, 40, 0f);
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Surfaces.Water();
        r.shadowCastingMode = ShadowCastingMode.Off;
        go.AddComponent<SeaFollow>();
    }
}

public class SeaFollow : MonoBehaviour
{
    void LateUpdate()
    {
        var c = Camera.main;
        if (c == null) return;
        Vector3 p = c.transform.position;
        transform.position = new Vector3(Mathf.Round(p.x / 20f) * 20f, 0f, Mathf.Round(p.z / 20f) * 20f);
    }
}
