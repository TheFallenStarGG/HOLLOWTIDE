using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Zone
{
    public string Name;
    public Bounds B;
    public float Dread;                 // unease per second contribution while inside
    public System.Action OnEnter, OnExit;
    public bool Once, Fired, Inside;
}

// Level one: Gull's End. Core of the world builder: height field, paths, zones, geometry helpers.
// Buildings live in World.Sites.cs, the lighthouse in World.Lighthouse.cs, scattered dressing in World.Dressing.cs.
public static partial class World
{
    public static Transform Root;
    public static Vector3 Spawn = new Vector3(0f, 0.93f, -14.6f);
    public static float SpawnYaw = 0f;

    static readonly List<Zone> zones = new List<Zone>();
    static readonly List<LampStation> lamps = new List<LampStation>();
    static System.Random rng;

    // ------------------------------------------------------------------ terrain definition
    struct Pad { public float x, z, r, fall, y; public Pad(float x, float z, float r, float fall, float y) { this.x = x; this.z = z; this.r = r; this.fall = fall; this.y = y; } }
    struct PathDef { public Vector3[] p; public float w; public PathDef(float w, params Vector3[] p) { this.w = w; this.p = p; } }

    static readonly Pad[] pads =
    {
        new Pad(0f, 2f, 9f, 8f, 0.78f),          // beach by the dock
        new Pad(-11f, 4f, 5.2f, 4f, 1.2f),       // radio hut
        new Pad(0f, 30f, 6f, 5f, 4.1f),          // gate saddle
        new Pad(0f, 53f, 10f, 8f, 3.9f),         // crossroads
        new Pad(31f, 57f, 12f, 6f, 4.2f),        // chapel
        new Pad(-28f, 60f, 11f, 6f, 4.0f),       // cottage
        new Pad(-38f, 22f, 7f, 5f, 1.05f),       // boathouse
        new Pad(6f, 98f, 13f, 8f, 11.5f),        // lighthouse
    };

    // path points are (x, height, z)
    static readonly PathDef[] paths =
    {
        new PathDef(1.7f, new Vector3(0f, .75f, -1f), new Vector3(0f, 1.0f, 7f), new Vector3(-2f, 1.6f, 13f), new Vector3(-5f, 2.5f, 20f), new Vector3(-3f, 3.4f, 26f), new Vector3(0f, 4.1f, 31f), new Vector3(1f, 4.0f, 38f), new Vector3(2f, 3.9f, 45f), new Vector3(0f, 3.9f, 52f)),
        new PathDef(1.2f, new Vector3(0f, .95f, 5f), new Vector3(-5f, 1.1f, 4.5f), new Vector3(-8.5f, 1.2f, 4f)),
        new PathDef(1.8f, new Vector3(0f, 3.9f, 52f), new Vector3(1f, 4.6f, 60f), new Vector3(4f, 6.0f, 68f), new Vector3(7f, 8.0f, 76f), new Vector3(6f, 10.0f, 84f), new Vector3(6f, 11.5f, 90f)),
        new PathDef(1.5f, new Vector3(0f, 3.9f, 52f), new Vector3(8f, 4.0f, 54f), new Vector3(16f, 4.1f, 56f), new Vector3(25f, 4.2f, 57f)),
        new PathDef(1.5f, new Vector3(0f, 3.9f, 52f), new Vector3(-8f, 3.95f, 55f), new Vector3(-16f, 4.0f, 58f), new Vector3(-22f, 4.0f, 60f)),
        new PathDef(1.3f, new Vector3(-8f, 3.85f, 48f), new Vector3(-16f, 3.5f, 43f), new Vector3(-22f, 2.8f, 38f), new Vector3(-28.5f, 1.9f, 30f), new Vector3(-32f, 1.1f, 22f)),
    };

    static float Gauss(float x, float z, float cx, float cz, float sx, float sz)
    {
        float dx = (x - cx) / sx, dz = (z - cz) / sz;
        return Mathf.Exp(-(dx * dx + dz * dz) * 0.5f);
    }

    // returns distance to the path centre line and writes the path height there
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

    public static float H(float x, float z)
    {
        float dx = x / 60f, dz = (z - 55f) / 72f;
        float d = Mathf.Sqrt(dx * dx + dz * dz);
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
        for (int i = 0; i < pads.Length; i++)
        {
            float pdx = x - pads[i].x, pdz = z - pads[i].z;
            float dist = Mathf.Sqrt(pdx * pdx + pdz * pdz);
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pads[i].r, pads[i].r + pads[i].fall, dist));
            if (w > 0f) h = Mathf.Lerp(h, pads[i].y, w);
        }
        for (int i = 0; i < paths.Length; i++)
        {
            float py;
            float dist = PathDist(paths[i], x, z, out py);
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(paths[i].w, paths[i].w + 2.6f, dist));
            if (w > 0f) h = Mathf.Lerp(h, py, w);
        }
        return h;
    }

    static float PathMask(float x, float z)
    {
        float m = 0f;
        for (int i = 0; i < paths.Length; i++)
        {
            float py;
            float dist = PathDist(paths[i], x, z, out py);
            m = Mathf.Max(m, 1f - Mathf.InverseLerp(paths[i].w * 0.7f, paths[i].w * 1.35f, dist));
        }
        return m;
    }

    // true if x,z is far enough from paths and building pads to take dressing (grass, rocks, trees)
    static bool OpenGround(float x, float z, float pathClear)
    {
        for (int i = 0; i < paths.Length; i++)
        {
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

    public static string TerrainSurface(float x, float z)
    {
        if (PathMask(x, z) > 0.45f) return "gravel";
        float h = H(x, z);
        if (h < 1.3f) return "gravel";
        return "grass";
    }

    static Color TerrainColor(float x, float z, float h, Vector3 n)
    {
        float noise = Mathf.PerlinNoise(x * 0.11f + 4f, z * 0.11f + 7f);
        float fine = Mathf.PerlinNoise(x * 0.9f, z * 0.9f);
        Color grassDark = new Color(0.075f, 0.12f, 0.085f);
        Color grassDry = new Color(0.20f, 0.19f, 0.11f);
        Color c = Color.Lerp(grassDark, grassDry, Mathf.SmoothStep(0.35f, 0.8f, noise));
        c *= 0.8f + 0.4f * fine;
        // beach and wet sand
        float sand = 1f - Mathf.InverseLerp(0.5f, 1.7f, h + (noise - 0.5f) * 0.8f);
        c = Color.Lerp(c, new Color(0.26f, 0.235f, 0.19f) * (0.85f + 0.3f * fine), Mathf.Clamp01(sand));
        float wet = 1f - Mathf.InverseLerp(-0.2f, 0.45f, h);
        c = Color.Lerp(c, new Color(0.07f, 0.075f, 0.085f), Mathf.Clamp01(wet));
        // rock on steep ground
        float slope = 1f - n.y;
        float rock = Mathf.SmoothStep(0.16f, 0.34f, slope);
        c = Color.Lerp(c, new Color(0.17f, 0.17f, 0.18f) * (0.8f + 0.4f * noise), rock);
        // worn paths
        float pm = PathMask(x, z);
        if (pm > 0f) c = Color.Lerp(c, new Color(0.21f, 0.18f, 0.145f) * (0.8f + 0.4f * fine), Mathf.SmoothStep(0f, 1f, pm));
        return c;
    }

    // ------------------------------------------------------------------ zones
    public static Zone AddZone(string name, Vector3 center, Vector3 size, float dread, System.Action onEnter = null, System.Action onExit = null, bool once = false)
    {
        var z = new Zone { Name = name, B = new Bounds(center, size), Dread = dread, OnEnter = onEnter, OnExit = onExit, Once = once };
        zones.Add(z);
        return z;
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

    // ------------------------------------------------------------------ geometry helpers
    static Material mWoodDark, mWoodMid, mWoodPale, mPlaster, mPlasterBlue, mStone, mStoneDark, mRoof, mIron, mRust, mRope, mBlanket,
                    mPaper, mWhite, mRed, mBone, mBlack, mGlass, mWarm, mBrass, mFloorWood, mCloth, mShroud;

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
        mRope = Surfaces.Cloth(new Color(0.28f, 0.22f, 0.14f));
        mBlanket = Surfaces.Cloth(new Color(0.36f, 0.11f, 0.10f));
        mCloth = Surfaces.Cloth(new Color(0.22f, 0.24f, 0.26f));
        mShroud = Surfaces.Cloth(new Color(0.06f, 0.06f, 0.07f));
        mPaper = Surfaces.Flat(new Color(0.78f, 0.72f, 0.56f), 0.05f);
        mWhite = Surfaces.Plaster(new Color(0.74f, 0.73f, 0.68f));
        mRed = Surfaces.Plaster(new Color(0.46f, 0.07f, 0.055f));
        mBone = Surfaces.Cloth(new Color(0.62f, 0.58f, 0.49f));
        mBlack = Surfaces.Flat(new Color(0.01f, 0.01f, 0.012f), 0f);
        mGlass = Surfaces.Glow(new Color(0.035f, 0.07f, 0.12f));
        mWarm = Surfaces.Glow(new Color(1.5f, 0.85f, 0.35f));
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

    // wall from s to e (base y = s.y) with rectangular openings measured along the wall from s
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

    // dark glass pane + frame inside an opening (the pane blocks movement)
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

    // hinged door; the pivot is the Door component. hinge = floor position of the hinge edge, along = unit direction
    // from the hinge across the closed door, inward = any point inside the room (the door swings towards it).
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

    // ------------------------------------------------------------------ pickups and notes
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

    // iron lamp post. lightable = the player can light it with the lantern (checkpoint).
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
        lg.type = LightType.Point; lg.range = 13f; lg.intensity = 2.6f; lg.color = new Color(1f, 0.62f, 0.3f); lg.shadows = LightShadows.None;
        var fl = lg.gameObject.AddComponent<Flicker>(); fl.target = lg; fl.baseIntensity = 2.6f; fl.amount = 0.25f;
        flame.SetActive(false); halo.SetActive(false); lg.enabled = false;
        ls.lampLight = lg; ls.flame = flame; ls.halo = halo; ls.respawn = respawn; ls.respawnYaw = respawnYaw;
        var bc = g.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.7f, 3.2f, 0.7f); bc.center = new Vector3(0f, 1.6f, 0f);
        lamps.Add(ls);
        return ls;
    }

    // ------------------------------------------------------------------ build
    public static IEnumerator Build(System.Action<string> status)
    {
        if (Root != null) Object.Destroy(Root.gameObject);
        zones.Clear(); lamps.Clear();
        rng = new System.Random(20261201);
        Root = new GameObject("World").transform;
        Root.gameObject.isStatic = false;
        InitMaterials();
        yield return null;

        if (status != null) status("Raising the island");
        BuildTerrain();
        yield return null;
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
        if (status != null) status("Raising the light");
        BuildLighthouse(); yield return null;
        if (status != null) status("Planting the dead");
        BuildDressing(); yield return null;
        BuildWatchers(); yield return null;
        BuildMist();
        yield return null;
    }

    static void BuildTerrain()
    {
        var mesh = MeshKit.Terrain(-76f, 76f, -30f, 135f, 1.2f, H, TerrainColor);
        mesh.name = "TerrainMesh";
        var go = new GameObject("Terrain");
        go.transform.SetParent(Root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Surfaces.Terrain();
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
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

// keeps the (huge) sea sheet centred under the player so it never ends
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
