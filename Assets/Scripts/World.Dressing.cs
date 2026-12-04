using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    static Mesh stickMesh;

    static Mesh StickMesh()
    {
        if (stickMesh != null) return stickMesh;
        const int sides = 6;
        var v = new Vector3[sides * 2];
        var n = new Vector3[sides * 2];
        var t = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float s = Mathf.Sin(a), c = Mathf.Cos(a);
            v[i * 2] = new Vector3(s * 0.5f, -1f, c * 0.5f);
            v[i * 2 + 1] = new Vector3(s * 0.5f, 1f, c * 0.5f);
            n[i * 2] = new Vector3(s, 0f, c); n[i * 2 + 1] = new Vector3(s, 0f, c);
            int j = (i + 1) % sides;
            int a0 = i * 2, a1 = i * 2 + 1, b0 = j * 2, b1 = j * 2 + 1;
            t.Add(a0); t.Add(a1); t.Add(b0);
            t.Add(b0); t.Add(a1); t.Add(b1);
        }
        stickMesh = new Mesh { name = "Stick" };
        stickMesh.vertices = v; stickMesh.normals = n; stickMesh.triangles = t.ToArray();
        stickMesh.RecalculateBounds();
        return stickMesh;
    }

    static GameObject Stick(Transform p, Vector3 a, Vector3 b, float r, Material m, bool col = false)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        return MeshObj(p, StickMesh(), (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / Mathf.Max(0.001f, len)), new Vector3(r * 2f, len * 0.5f, r * 2f), m, col);
    }

    static Transform CellGroup(Dictionary<int, Transform> map, Transform parent, float x, float z)
    {
        int key = (Mathf.FloorToInt(x / 36f) + 20) * 100 + (Mathf.FloorToInt(z / 36f) + 20);
        Transform t;
        if (!map.TryGetValue(key, out t)) { t = Grp("Cell", parent); map[key] = t; }
        return t;
    }

    static void CombineChildren(Transform parent)
    {
        var kids = new List<Transform>();
        foreach (Transform c in parent) kids.Add(c);
        foreach (var c in kids) StaticBatchingUtility.Combine(c.gameObject);
    }

    static void BuildDressing()
    {
        var g = Grp("Dressing", Root);
        var rocks = Grp("Rocks", g);
        var trees = Grp("Trees", g);
        BuildRocks(rocks);
        BuildTrees(trees);
        BuildGrass(Grp("Grass", g));
        BuildGraves(Grp("Graves", g));
        BuildFences(Grp("Fences", g));
        BuildWreck(Grp("Wreck", g));
        CombineChildren(rocks);
        CombineChildren(trees);
        foreach (var n in new[] { "Fences", "Graves", "Wreck" })
        {
            var t = g.Find(n);
            if (t != null) StaticBatchingUtility.Combine(t.gameObject);
        }
    }

    static void BuildRocks(Transform g)
    {
        var cells = new Dictionary<int, Transform>();
        var meshes = new Mesh[7];
        for (int i = 0; i < meshes.Length; i++) meshes[i] = MeshKit.Rock(100 + i * 13, 0.75f);
        var rockMat = Surfaces.Surf("rock", new Color(0.30f, 0.30f, 0.315f), 0.18f, 0.6f, 1f, 0.07f);
        int placed = 0, tries = 0;
        while (placed < 300 && tries < 9000)
        {
            tries++;
            float x = Rnd(-150f, 150f), z = Rnd(-26f, 228f);
            float h = H(x, z);
            if (h < -0.9f || h > 13f) continue;
            bool shore = h < 1.4f;
            float slope = Mathf.Abs(H(x + 1f, z) - h) + Mathf.Abs(H(x, z + 1f) - h);
            bool take = (shore && Rnd() < 0.5f) || (slope > 0.7f && Rnd() < 0.7f) || Rnd() < 0.04f;
            if (!take || !OpenGround(x, z, 0.8f)) continue;
            if (MarshAt(x, z) > 0.4f && Rnd() < 0.7f) continue;
            float s = Rnd(0.35f, shore ? 1.7f : 1.1f);
            if (slope > 1.0f) s *= 1.5f;
            var go = MeshObj(CellGroup(cells, g, x, z), meshes[rng.Next(meshes.Length)], new Vector3(x, h - 0.12f * s, z),
                Quaternion.Euler(Rnd(-8f, 8f), Rnd(0f, 360f), Rnd(-8f, 8f)), new Vector3(s, s * Rnd(0.7f, 1.1f), s), rockMat, true);
            Tag(go, "stone");
            placed++;
        }
        float[] st = { -58, 22, 4.5f, 54, 30, 3.6f, -62, 84, 5f, 44, 118, 4f, -34, 126, 4.8f, 20, -24, 3.2f, -22, -22, 3.8f, 62, 70, 4.4f, -50, 112, 3.4f, 10, 138, 5f, 72, 8, 3.8f, -66, -6, 3.5f,
                       -140, 60, 4.2f, -142, 110, 4.8f, 142, 60, 4.5f, 140, 112, 4.2f, -70, 170, 4.4f, 92, 214, 4.6f, 20, 234, 5f, -34, 220, 4f, 80, 158, 4.2f };
        var far = Grp("Far", g);
        for (int i = 0; i + 2 < st.Length; i += 3)
            MeshObj(far, meshes[(i / 3) % meshes.Length], new Vector3(st[i], -0.6f, st[i + 1]), Quaternion.Euler(0f, Rnd(0f, 360f), 0f), new Vector3(st[i + 2], st[i + 2] * 1.6f, st[i + 2]), rockMat, false);
    }

    static void Tree(Transform p, Vector3 pos, float h, int seed)
    {
        var r = new System.Random(seed);
        System.Func<float> R = () => (float)r.NextDouble();
        var t = Grp("Tree", p);
        t.position = pos;
        t.rotation = Quaternion.Euler(Mathf.Lerp(-6f, 6f, R()), R() * 360f, Mathf.Lerp(-6f, 6f, R()));
        var bark = mWoodDark;
        Stick(t, Vector3.zero, new Vector3(0f, h * 0.55f, 0f), 0.2f, bark, true);
        Stick(t, new Vector3(0f, h * 0.55f, 0f), new Vector3(0.1f, h, 0.05f), 0.11f, bark);
        int branches = 6 + (int)(R() * 4f);
        for (int i = 0; i < branches; i++)
        {
            float y = h * Mathf.Lerp(0.4f, 0.95f, R());
            float yaw = R() * 360f * Mathf.Deg2Rad;
            float len = Mathf.Lerp(0.8f, 2.0f, R()) * (1.2f - y / (h * 1.4f));
            float pitch = Mathf.Lerp(15f, 55f, R()) * Mathf.Deg2Rad;
            Vector3 a = new Vector3(0f, y, 0f);
            Vector3 dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
            Vector3 b = a + dir * len;
            Stick(t, a, b, 0.045f, bark);
            for (int k = 0; k < 2; k++)
            {
                float yw2 = yaw + (k == 0 ? 0.7f : -0.7f);
                Vector3 d2 = new Vector3(Mathf.Sin(yw2) * 0.8f, 0.6f, Mathf.Cos(yw2) * 0.8f).normalized;
                Stick(t, Vector3.Lerp(a, b, 0.6f), Vector3.Lerp(a, b, 0.6f) + d2 * len * 0.5f, 0.025f, bark);
            }
        }
    }

    static void BuildTrees(Transform g)
    {
        var cells = new Dictionary<int, Transform>();
        float[] fixedTrees = { 10, 47, 4.6f, -12, 50, 4.2f, 22, 40, 4.4f, -20, 66, 4.8f, 38, 70, 3.8f, -36, 50, 4.2f, 14, 78, 5f, -10, 74, 4.6f, 20, 100, 4f, -4, 24, 3.6f, 9, 15, 3.8f };
        int seed = 1;
        for (int i = 0; i + 2 < fixedTrees.Length; i += 3)
            Tree(CellGroup(cells, g, fixedTrees[i], fixedTrees[i + 1]), Ground(fixedTrees[i], fixedTrees[i + 1]), fixedTrees[i + 2], seed++);
        int placed = 0, tries = 0;
        while (placed < 130 && tries < 7000)
        {
            tries++;
            float x = Rnd(-140f, 140f), z = Rnd(-5f, 228f);
            float h = H(x, z);
            if (h < 1.8f || h > 12f || !OpenGround(x, z, 2.5f)) continue;
            if (MarshAt(x, z) > 0.2f) continue;
            float qx = x - 98f, qz = z - 84f;
            if (qx * qx + qz * qz < 900f) continue;
            if (Mathf.Abs(H(x + 1f, z) - h) + Mathf.Abs(H(x, z + 1f) - h) > 0.6f) continue;
            Tree(CellGroup(cells, g, x, z), new Vector3(x, h - 0.1f, z), Rnd(3f, 5.6f), seed++);
            placed++;
        }
    }

    static void BuildGrass(Transform g)
    {
        var lists = new Dictionary<int, List<Vector3>>();
        int n = 0, tries = 0;
        while (n < 11000 && tries < 60000)
        {
            tries++;
            float x = Rnd(-150f, 150f), z = Rnd(-26f, 228f);
            float h = H(x, z);
            if (h < 0.9f || !OpenGround(x, z, 0.9f)) continue;
            if (MarshAt(x, z) > 0.25f) continue;
            float qx = x - 98f, qz = z - 84f;
            if (qx * qx + qz * qz < 729f) continue;
            if (Mathf.Abs(H(x + 1f, z) - h) + Mathf.Abs(H(x, z + 1f) - h) > 0.9f) continue;
            float noise = Mathf.PerlinNoise(x * 0.09f + 5f, z * 0.09f + 1f);
            if (noise < 0.25f && Rnd() < 0.7f) continue;
            int dry = Mathf.PerlinNoise(x * 0.05f + 20f, z * 0.05f) > 0.5f ? 1 : 0;
            int key = ((Mathf.FloorToInt(x / 30f) + 20) * 100 + (Mathf.FloorToInt(z / 30f) + 20)) * 2 + dry;
            List<Vector3> l;
            if (!lists.TryGetValue(key, out l)) { l = new List<Vector3>(); lists[key] = l; }
            l.Add(new Vector3(x, h - 0.03f, z));
            n++;
        }
        var mat = Surfaces.Grass(Color.white);
        foreach (var kv in lists)
        {
            bool dry = (kv.Key % 2) == 1;
            var mesh = MeshKit.Tufts(kv.Value, dry ? new Color(0.10f, 0.09f, 0.05f) : new Color(0.04f, 0.07f, 0.045f),
                                     dry ? new Color(0.34f, 0.30f, 0.17f) : new Color(0.16f, 0.22f, 0.13f), 500 + kv.Key, 0.35f, 0.85f);
            var go = MeshObj(g, mesh, Vector3.zero, Quaternion.identity, Vector3.one, mat, false);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static void BuildGraves(Transform g)
    {
        float[] rows = { 41.5f, 44.5f, 47.5f, 65.5f, 68.5f, 71.5f };
        var dirt = Surfaces.Flat(new Color(0.07f, 0.055f, 0.045f), 0.05f);
        foreach (float gz in rows)
            for (float gx = 21f; gx < 44f; gx += 3.1f)
            {
                if (Rnd() < 0.18f) continue;
                float x = gx + Rnd(-0.5f, 0.5f), z = gz + Rnd(-0.5f, 0.5f);
                float y = H(x, z);
                float yaw = Rnd(-10f, 10f);
                if (OpenGround(x, z, 0.3f) == false) continue;
                BoxR(g, new Vector3(x, y + 0.03f, z - 0.9f), new Vector3(0.75f, 0.12f, 1.6f), yaw, dirt, false);
                if (Rnd() < 0.3f)
                {
                    BoxE(g, new Vector3(x, y + 0.6f, z), new Vector3(0.1f, 1.2f, 0.1f), new Vector3(Rnd(-6f, 6f), yaw, Rnd(-8f, 8f)), mStone, true);
                    BoxE(g, new Vector3(x, y + 0.85f, z), new Vector3(0.6f, 0.1f, 0.1f), new Vector3(Rnd(-6f, 6f), yaw, Rnd(-8f, 8f)), mStone, false);
                }
                else
                {
                    BoxE(g, new Vector3(x, y + 0.4f, z), new Vector3(0.55f, 0.85f, 0.13f), new Vector3(Rnd(-5f, 5f), yaw, Rnd(-9f, 9f)), mStone, true);
                    BoxE(g, new Vector3(x, y + 0.86f, z), new Vector3(0.62f, 0.1f, 0.17f), new Vector3(Rnd(-5f, 5f), yaw, Rnd(-9f, 9f)), mStone, false);
                }
            }
        float ox = 24f, oz = 68f, oy = H(ox, oz);
        Box(g, new Vector3(ox, oy + 0.025f, oz), new Vector3(1.0f, 0.04f, 2.1f), mBlack, false);
        var mound = Sph(g, new Vector3(ox + 1.0f, oy, oz), 0.7f, dirt);
        mound.transform.localScale = new Vector3(1.0f, 0.55f, 1.8f);
        Stick(g, new Vector3(ox + 1.5f, oy + 0.1f, oz - 0.8f), new Vector3(ox + 1.1f, oy + 1.15f, oz - 0.7f), 0.03f, mWoodDark);
        Box(g, new Vector3(ox + 1.5f, oy + 0.06f, oz - 0.85f), new Vector3(0.22f, 0.03f, 0.3f), mIron, false);
    }

    static void Fence(Transform g, Vector3 a, Vector3 b, float breakChance)
    {
        float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.9f));
        Vector3 prev = Vector3.zero; bool hasPrev = false;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            float x = Mathf.Lerp(a.x, b.x, t), z = Mathf.Lerp(a.z, b.z, t);
            float y = H(x, z);
            Vector3 top = new Vector3(x, y + 1.1f, z);
            Box(g, new Vector3(x, y + 0.55f, z), new Vector3(0.1f, 1.2f, 0.1f), mWoodDark, false).transform.rotation = Quaternion.Euler(Rnd(-5f, 5f), 0f, Rnd(-5f, 5f));
            if (hasPrev && Rnd() > breakChance)
            {
                foreach (float hh in new[] { 0.35f, 0.85f })
                {
                    Vector3 p0 = new Vector3(prev.x, prev.y - 1.1f + hh, prev.z), p1 = new Vector3(x, y + hh, z);
                    Prim(PrimitiveType.Cube, g, (p0 + p1) * 0.5f, new Vector3(0.05f, 0.09f, (p1 - p0).magnitude), Quaternion.LookRotation(p1 - p0), mWoodMid, false);
                }
            }
            prev = top; hasPrev = true;
        }
    }

    static void BuildFences(Transform g)
    {
        Fence(g, new Vector3(19f, 0f, 46f), new Vector3(45f, 0f, 46f), 0.15f);
        Fence(g, new Vector3(45f, 0f, 46f), new Vector3(45f, 0f, 64f), 0.2f);
        Fence(g, new Vector3(45f, 0f, 64f), new Vector3(19f, 0f, 64f), 0.15f);
        Fence(g, new Vector3(19f, 0f, 64f), new Vector3(19f, 0f, 60f), 0.1f);
        Fence(g, new Vector3(19f, 0f, 54f), new Vector3(19f, 0f, 46f), 0.1f);
        Fence(g, new Vector3(-19f, 0f, 52f), new Vector3(-19f, 0f, 57.5f), 0.15f);
        Fence(g, new Vector3(-19f, 0f, 62.5f), new Vector3(-19f, 0f, 68f), 0.15f);
        Fence(g, new Vector3(-19f, 0f, 68f), new Vector3(-36f, 0f, 68f), 0.25f);
        Fence(g, new Vector3(-36f, 0f, 68f), new Vector3(-36f, 0f, 52f), 0.2f);
        Fence(g, new Vector3(-36f, 0f, 52f), new Vector3(-19f, 0f, 52f), 0.2f);
    }

    static void BuildWreck(Transform g)
    {
        float cx = 24f;
        Stick(g, new Vector3(cx, H(cx, 3.4f) + 0.15f, 3.4f), new Vector3(cx, H(cx, 10.2f) + 0.25f, 10.2f), 0.14f, mWoodDark, true);
        for (int i = 0; i < 8; i++)
        {
            if (i == 3 || i == 6) continue;
            float zc = 4f + i * 0.9f;
            float y = H(cx, zc) + 0.1f;
            Vector3[] arch = { new Vector3(-1.6f, 0f, 0f), new Vector3(-1.9f, 0.9f, 0f), new Vector3(-1.4f, 1.75f, 0f), new Vector3(-0.5f, 2.2f, 0f) };
            float cut = i == 2 || i == 5 ? 0.55f : 1f;
            for (int side = -1; side <= 1; side += 2)
            {
                if (side == 1 && i % 2 == 1) continue;
                for (int k = 0; k < arch.Length - 1; k++)
                {
                    if (k > 0 && cut < 1f && Rnd() < 0.7f) break;
                    Vector3 a = new Vector3(cx - side * arch[k].x * -1f, y + arch[k].y, zc);
                    Vector3 b = new Vector3(cx - side * arch[k + 1].x * -1f, y + arch[k + 1].y, zc);
                    Stick(g, a, b, 0.07f, mWoodDark);
                }
            }
        }
        int logs = 0, tries = 0;
        while (logs < 30 && tries < 2000)
        {
            tries++;
            float x = Rnd(-140f, 140f), z = Rnd(-10f, 225f);
            float h = H(x, z);
            if (h < 0.25f || h > 0.9f) continue;
            float th = Rnd(0f, 6.28f), len = Rnd(1.4f, 3.4f);
            Vector3 a = new Vector3(x, h + 0.08f, z), b = a + new Vector3(Mathf.Cos(th) * len, 0.05f, Mathf.Sin(th) * len);
            Stick(g, a, b, Rnd(0.06f, 0.13f), mWoodPale, false);
            logs++;
        }
    }

    static Transform Wicker(Transform p, Vector3 pos, float yaw, float scale)
    {
        var w = Grp("Wicker", p);
        w.position = pos; w.rotation = Quaternion.Euler(0f, yaw, 0f); w.localScale = Vector3.one * scale;
        Stick(w, Vector3.zero, new Vector3(0f, 2.25f, 0f), 0.04f, mWoodDark);
        Cyl(w, new Vector3(0f, 1.0f, 0f), 0.2f, 1.1f, mRope, true);
        MeshObj(w, MeshKit.Cone(0.45f, 1.0f, 10), new Vector3(0f, 0.05f, 0f), Quaternion.identity, Vector3.one, mRope, false);
        BoxE(w, new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 0.05f, 0.05f), new Vector3(0f, 0f, 7f), mWoodMid, false);
        for (int i = -2; i <= 2; i++)
            Box(w, new Vector3(i * 0.3f, 1.2f - Mathf.Abs(i) * 0.04f, 0.03f), new Vector3(0.035f, 0.55f + (i % 2) * 0.1f, 0.02f), mRope, false);
        Sph(w, new Vector3(0f, 1.95f, 0f), 0.17f, mBone);
        Sph(w, new Vector3(-0.06f, 1.97f, 0.14f), 0.032f, mBlack);
        Sph(w, new Vector3(0.06f, 1.97f, 0.14f), 0.032f, mBlack);
        BoxE(w, new Vector3(0f, 2.12f, 0f), new Vector3(0.3f, 0.04f, 0.3f), new Vector3(0f, 45f, 0f), mWoodDark, false);
        return w;
    }

    static float FaceYaw(Vector3 from, Vector3 to)
    {
        return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
    }

    static void MakeWatcher(Transform g, float[] xz)
    {
        var pts = new Vector3[xz.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = Ground(xz[i * 2], xz[i * 2 + 1]);
        var w = Wicker(g, pts[0], 0f, 1f);
        var wt = w.gameObject.AddComponent<Watcher>();
        wt.points = pts; wt.index = 0;
    }

    static void BuildWatchers()
    {
        var g = Grp("Watchers", Root);
        MakeWatcher(g, new float[] { -12, 15, -8.6f, 17.2f, -6.8f, 18.8f });
        MakeWatcher(g, new float[] { 9, 12, 6.8f, 15, 4.4f, 17.5f });
        MakeWatcher(g, new float[] { 8, 40, 5.8f, 42.2f, 4.4f, 44f });
        MakeWatcher(g, new float[] { 10, 62, 7.5f, 59f, 4.8f, 56.4f });
        MakeWatcher(g, new float[] { -11, 46, -8.2f, 48.4f, -5.2f, 50.2f });
        MakeWatcher(g, new float[] { 13, 80, 10.5f, 84f, 9f, 87.5f });
        MakeWatcher(g, new float[] { 30, 46, 30.5f, 49f, 29.6f, 51.4f });
        MakeWatcher(g, new float[] { 26, 74, 22.5f, 72.2f, 19, 70.5f });
        MakeWatcher(g, new float[] { 50, 86, 48, 84, 46, 83 });
        MakeWatcher(g, new float[] { -45, 44, -42, 46.5f, -40, 48.5f });
        MakeWatcher(g, new float[] { -55, 100, -56, 97, -57, 94 });
        MakeWatcher(g, new float[] { 36, 130, 38.5f, 127.5f, 40, 125 });
        MakeWatcher(g, new float[] { 20, 176, 17, 175, 14, 174 });
        MakeWatcher(g, new float[] { -8, 150, -10, 147, -12, 144 });
        Wicker(g, Ground(-20.6f, 57.3f), 270f, 1f);
        Wicker(g, Ground(-20.2f, 62.6f), 260f, 1.05f);
        Wicker(g, Ground(-19.6f, 60.0f), 275f, 0.95f);
        Wicker(g, Ground(-4f, 32.6f), 180f, 1f);
        Wicker(g, Ground(4.2f, 32.8f), 175f, 1f);
        Vector3 cc = new Vector3(2.5f, 0f, 64f);
        Vector3[] ring = { new Vector3(-3f, 0f, 61f), new Vector3(8f, 0f, 61.5f), new Vector3(-2f, 0f, 69f), new Vector3(7.5f, 0f, 69.5f), new Vector3(-5.5f, 0f, 65f) };
        for (int i = 0; i < ring.Length; i++)
            Wicker(g, Ground(ring[i].x, ring[i].z), FaceYaw(ring[i], cc) + Rnd(-8f, 8f), Rnd(0.95f, 1.08f));
        var post = Grp("LanternPost", g);
        Vector3 pp = Ground(-18f, 41f);
        Stick(post, pp, pp + new Vector3(0.3f, 3.4f, 0f), 0.07f, mWoodDark);
        for (int i = 0; i < 5; i++)
        {
            Box(post, pp + new Vector3(0.4f + i * 0.04f, 3.0f - i * 0.45f, 0f), new Vector3(0.012f, 0.25f, 0.012f), mRope, false);
            Box(post, pp + new Vector3(0.4f + i * 0.04f, 2.75f - i * 0.45f, 0f), new Vector3(0.14f, 0.2f, 0.14f), mDeadGlass, false);
        }
    }

    static Texture2D mistTex;
    static Texture2D MistTexture()
    {
        if (mistTex != null) return mistTex;
        const int n = 128;
        mistTex = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float fx = x / (float)n, fy = y / (float)n;
                float a = 0f, amp = 0.55f, fq = 3f;
                for (int o = 0; o < 4; o++)
                {
                    float p00 = Mathf.PerlinNoise(fx * fq + 100f + o * 17f, fy * fq + 100f);
                    float p10 = Mathf.PerlinNoise((fx - 1f) * fq + 100f + o * 17f, fy * fq + 100f);
                    float p11 = Mathf.PerlinNoise((fx - 1f) * fq + 100f + o * 17f, (fy - 1f) * fq + 100f);
                    float p01 = Mathf.PerlinNoise(fx * fq + 100f + o * 17f, (fy - 1f) * fq + 100f);
                    a += amp * (p00 * (1f - fx) * (1f - fy) + p10 * fx * (1f - fy) + p11 * fx * fy + p01 * (1f - fx) * fy);
                    amp *= 0.5f; fq *= 2f;
                }
                a = Mathf.Clamp01((a - 0.28f) * 2.2f);
                mistTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        mistTex.wrapMode = TextureWrapMode.Repeat;
        mistTex.Apply();
        return mistTex;
    }

    static void BuildMist()
    {
        var g = Grp("Mist", Root);
        float[] off = { 0.15f, 0.7f, 1.35f };
        float[] spd = { 0.010f, -0.007f, 0.005f };
        for (int i = 0; i < 3; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(g, false);
            q.transform.localScale = new Vector3(170f, 170f, 1f);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = Surfaces.Alpha(MistTexture(), new Color(0.50f, 0.62f, 0.72f, 0.20f - i * 0.04f));
            r.shadowCastingMode = ShadowCastingMode.Off;
            var m = q.AddComponent<MistLayer>();
            m.heightOffset = off[i]; m.speed = new Vector2(spd[i], spd[i] * 0.6f); m.tiles = 6f + i;
        }
    }
}

public class MistLayer : MonoBehaviour
{
    public float heightOffset = 0.3f, tiles = 6f;
    public Vector2 speed;
    Material mat;
    void Start() { mat = GetComponent<Renderer>().material; mat.SetTextureScale("_BaseMap", new Vector2(tiles, tiles)); }
    void LateUpdate()
    {
        var c = Camera.main;
        if (c == null || mat == null) return;
        Vector3 p = c.transform.position;
        float gy = Mathf.Max(0.1f, World.H(p.x, p.z));
        transform.position = new Vector3(p.x, gy + heightOffset, p.z);
        float inv = tiles / 170f;
        mat.SetTextureOffset("_BaseMap", new Vector2(p.x * inv + Time.time * speed.x, p.z * inv + Time.time * speed.y));
    }
}
