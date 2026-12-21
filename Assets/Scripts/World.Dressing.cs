using System.Collections;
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

    static IEnumerator BuildDressing()
    {
        var g = Grp("Dressing", Root);
        yield return BuildFlora(g);
        BuildGraves(Grp("Graves", g));
        BuildFences(Grp("Fences", g));
        BuildWreck(Grp("Wreck", g));
        foreach (var n in new[] { "Fences", "Graves", "Wreck" })
        {
            var t = g.Find(n);
            if (t != null) StaticBatchingUtility.Combine(t.gameObject);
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

    static void BuildMist()
    {
        FogDirector.Ensure();
    }
}
