using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    class ArchBuf
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();
    }

    static readonly Dictionary<(Transform, Material, bool), ArchBuf> arch = new Dictionary<(Transform, Material, bool), ArchBuf>();
    static System.Random archRng = new System.Random(77);
    static float ARnd(float a, float b) { return a + (b - a) * (float)archRng.NextDouble(); }

    static bool IsWood(Material m) { return m == mWoodDark || m == mWoodMid || m == mWoodPale || m == mFloorWood; }
    static bool IsStone(Material m) { return m == mStone || m == mStoneDark; }

    static Material Skin(Material m)
    {
        if (!IsWood(m) || !m.HasProperty("_Tint")) return m;
        return Surfaces.Surf("grain", m.GetColor("_Tint"), 0.18f, 0.9f, 1f, 0.02f);
    }

    static void AQuad(Transform p, Material m, bool shadow, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float tone, float baseY)
    {
        var key = (p, m, shadow);
        ArchBuf q;
        if (!arch.TryGetValue(key, out q)) arch[key] = q = new ArchBuf();
        AFill(q, a, b, c, d, outward, tone, baseY);
    }

    static Mesh ToArchMesh(ArchBuf q)
    {
        var mesh = new Mesh { name = "Arch", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(q.V); mesh.SetNormals(q.N); mesh.SetColors(q.C); mesh.SetTriangles(q.T, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AFill(ArchBuf q, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float tone, float baseY)
    {
        Vector3 n = Vector3.Cross(b - a, d - a).normalized;
        if (Vector3.Dot(n, outward) < 0f) { var t = b; b = d; d = t; n = -n; }
        int i = q.V.Count;
        foreach (var v in new[] { a, b, c, d })
        {
            float grime = Mathf.PerlinNoise(v.x * 1.3f + v.y * 0.4f, v.z * 1.3f + v.y * 0.9f);
            float damp = Mathf.Clamp01(1f - (v.y - baseY) / 0.9f) * (0.4f + grime);
            Color col = Color.white * (tone * (0.72f + 0.55f * grime));
            col = Color.Lerp(col, new Color(0.38f, 0.5f, 0.3f), Mathf.Clamp01(damp * 0.8f));
            col.a = 1f;
            q.V.Add(v); q.N.Add(n); q.C.Add(col);
        }
        q.T.Add(i); q.T.Add(i + 1); q.T.Add(i + 2); q.T.Add(i); q.T.Add(i + 2); q.T.Add(i + 3);
    }

    static void Slab(Transform p, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float d0, float d1, float bevel, float baseY, float tone)
    {
        Vector3 mid = (a + b + c + d) * 0.25f;
        System.Func<Vector3, float, Vector3> top = (v, depth) => Vector3.MoveTowards(v, mid, bevel) + n * depth;
        Vector3 a1 = top(a, d0), b1 = top(b, d0), c1 = top(c, d1), e1 = top(d, d1);
        AQuad(p, m, false, a1, b1, c1, e1, n, tone, baseY);
        AQuad(p, m, false, a, b, b1, a1, a - d + n * 0.1f, tone * 0.6f, baseY);
        AQuad(p, m, false, d, c, c1, e1, d - a + n * 0.1f, tone * 0.9f, baseY);
        AQuad(p, m, false, a, d, e1, a1, a - b + n * 0.1f, tone * 0.75f, baseY);
        AQuad(p, m, false, b, c, c1, b1, b - a + n * 0.1f, tone * 0.75f, baseY);
    }

    static void ABox(Transform p, Vector3 c, Vector3 s, Quaternion r, Material m, float baseY = -99f, bool shadow = true)
    {
        m = Skin(m);
        float tone = ARnd(0.8f, 1.1f);
        Vector3 x = r * Vector3.right * s.x * 0.5f, y = r * Vector3.up * s.y * 0.5f, z = r * Vector3.forward * s.z * 0.5f;
        foreach (var f in new[] { (x, y, z), (-x, y, z), (y, x, z), (-y, x, z), (z, x, y), (-z, x, y) })
        {
            var (n, u, v) = f;
            AQuad(p, m, shadow, c + n - u - v, c + n + u - v, c + n + u + v, c + n - u + v, n, tone, baseY);
        }
    }

    static void Courses(Transform p, Material m, Vector3 o, Vector3 d, Vector3 n, float len, float y0, float y1,
        float rowH, float minW, float maxW, float gap, float d0, float d1, float bevel, float baseY)
    {
        int row = Mathf.FloorToInt((y0 - 0f) / rowH);
        for (float y = y0; y < y1 - 0.02f; y += rowH, row++)
        {
            float top = Mathf.Min(y + rowH, y1) - gap;
            float x = 0f;
            float w = ARnd(minW, maxW) * ((row & 1) == 0 ? 1f : 0.55f);
            while (x < len - 0.02f)
            {
                float x1 = Mathf.Min(x + w, len);
                if (len - x1 < minW * 0.35f) x1 = len;
                Vector3 l = o + d * x, r = o + d * (x1 - gap), u = Vector3.up;
                Slab(p, m, l + u * y, r + u * y, r + u * top, l + u * top, n, d0 * ARnd(0.7f, 1f), d1, bevel, baseY, ARnd(0.7f, 1.15f));
                x = x1; w = ARnd(minW, maxW);
            }
        }
    }

    static void ArchClad(Transform p, Vector3 s, Vector3 e, float a, float b, float y0, float y1, float th, Material m)
    {
        Vector3 d = e - s; d.y = 0f; d.Normalize();
        Vector3 side = new Vector3(d.z, 0f, -d.x), o = s + d * a;
        float len = b - a, by = s.y;
        foreach (float sg in new[] { -1f, 1f })
        {
            Vector3 n = side * sg, f = o + n * (th * 0.5f);
            if (IsStone(m)) Courses(p, m, f, d, n, len, y0, y1, 0.32f, 0.4f, 0.8f, 0.025f, 0.016f, 0.014f, 0.03f, by);
            else if (IsWood(m)) Courses(p, Skin(m), f, d, n, len, y0, y1, 0.19f, 1.3f, 3f, 0.007f, 0.016f, 0.003f, 0.004f, by);
            else if (m == mRust) Courses(p, m, f, d, n, len, y0, y1, 1.7f, 0.13f, 0.13f, 0.012f, 0.016f, 0.016f, 0.045f, by);
            else
                for (int i = 0; i < len * (y1 - y0) * 0.22f; i++)
                {
                    float rx = ARnd(0.14f, 0.34f), ry = ARnd(0.09f, 0.2f);
                    if (len < rx * 2f + 0.1f || y1 - y0 < ry * 2f + 0.3f) continue;
                    float x = ARnd(rx, len - rx), y = ARnd(y0 + ry + 0.2f, y1 - ry - 0.1f), seed = ARnd(0f, 40f);
                    System.Func<int, Vector3> rim = k =>
                    {
                        float ang = k % 18 * Mathf.PI / 9f;
                        float j = 0.65f + 0.7f * Mathf.PerlinNoise(seed + k % 18 * 0.9f, seed);
                        return f + d * (x + Mathf.Cos(ang) * rx * j) + Vector3.up * (y + Mathf.Sin(ang) * ry * j) + n * 0.003f;
                    };
                    Vector3 mid0 = f + d * x + Vector3.up * y + n * 0.003f;
                    for (int k = 0; k < 18; k++) AQuad(p, mWoodDark, false, mid0, rim(k), rim(k + 1), mid0, n, 0.45f, -99f);
                    for (float v = -ry * 0.75f; v < ry * 0.7f; v += 0.055f)
                    {
                        float half = rx * 0.75f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - v * v / (ry * ry)));
                        ABox(p, mid0 + Vector3.up * v + n * 0.004f, new Vector3(0.006f, 0.026f, half * 2f), Quaternion.LookRotation(d), mWoodPale, -99f, false);
                    }
                    for (int k = 0; k < 18; k++) Tube(p, m, rim(k), rim(k + 1), 0.009f, 0.009f, 5);
                }
            Quaternion r = Quaternion.LookRotation(d);
            Vector3 mid = f + d * (len * 0.5f);
            if (y0 < 0.01f) ABox(p, mid + Vector3.up * 0.09f, new Vector3(0.07f, 0.18f, len), r, IsStone(m) ? mStoneDark : mWoodDark, by);
            if (y1 - y0 > 0.5f || y0 > 0.01f) ABox(p, mid + Vector3.up * (y1 - 0.05f), new Vector3(0.05f, 0.1f, len), r, mWoodDark, by);
        }
    }

    static void ArchCorner(Transform p, Vector3 at, float h, float th, Material m)
    {
        for (float y = 0f; y < h - 0.05f; y += 0.36f)
        {
            float k = IsStone(m) ? ARnd(0.07f, 0.13f) : 0.06f;
            ABox(p, at + Vector3.up * (y + 0.175f), new Vector3(th + k, IsStone(m) ? 0.33f : 0.36f, th + k), Quaternion.identity, IsStone(m) ? mStoneDark : mWoodDark, at.y);
        }
    }

    static void ArchRoof(Transform p, float w, float h, float l, Vector3 pos, Quaternion rot)
    {
        Material shingle = Surfaces.Surf("grain", new Color(0.17f, 0.17f, 0.18f), 0.3f, 1.4f, 1f, 0.03f);
        float slope = new Vector2(w * 0.5f, h).magnitude;
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 eave = pos + rot * new Vector3(s * w * 0.5f, 0.01f, -l * 0.5f);
            Vector3 up = rot * new Vector3(-s * w * 0.5f, h, 0f) / slope;
            Vector3 along = rot * Vector3.forward, n = rot * new Vector3(s * h, w * 0.5f, 0f).normalized;
            int row = 0;
            for (float v = 0f; v < slope - 0.05f; v += 0.27f, row++)
                for (float u = (row & 1) * -0.17f; u < l; )
                {
                    float sw = ARnd(0.24f, 0.44f), u0 = Mathf.Max(0f, u), u1 = Mathf.Min(l, u + sw);
                    u += sw;
                    if (archRng.NextDouble() < 0.025 || u1 - u0 < 0.05f) continue;
                    float v1 = Mathf.Min(slope, v + 0.3f), slip = ARnd(-0.025f, 0.02f);
                    Vector3 lo = eave + up * (v + slip), hi = eave + up * v1;
                    Slab(p, shingle, lo + along * u0, lo + along * (u1 - 0.012f), hi + along * (u1 - 0.012f), hi + along * u0, n, 0.05f, 0.012f, 0.008f, -99f, ARnd(0.65f, 1.3f));
                }
            Quaternion q = Quaternion.LookRotation(up, n);
            foreach (float z in new[] { 0f, l })
                ABox(p, eave + along * z + up * (slope * 0.5f), new Vector3(0.09f, 0.18f, slope), q, mWoodDark);
            ABox(p, eave + along * (l * 0.5f), new Vector3(0.12f, 0.1f, l), rot, mWoodDark);
            for (float z = 0.5f; z < l - 0.2f; z += 1.1f)
                ABox(p, eave + along * z + up * (slope * 0.5f) - n * 0.08f, new Vector3(0.1f, 0.12f, slope), q, mWoodDark, -99f, false);
        }
        for (float z = -l * 0.5f + 0.2f; z < l * 0.5f; z += 0.4f)
            ABox(p, pos + rot * new Vector3(0f, h + 0.05f, z), new Vector3(0.22f, 0.1f, 0.37f), rot * Quaternion.Euler(0f, 0f, ARnd(-5f, 5f)), mStoneDark);
        RoofSolid(p, w, h, l, pos, rot);
        for (float z = -l * 0.5f + 1.2f; z < l * 0.5f - 1f; z += 2.2f)
        {
            ABox(p, pos + rot * new Vector3(0f, -0.09f, z), new Vector3(w - 1.3f, 0.14f, 0.16f), rot, mWoodDark);
            ABox(p, pos + rot * new Vector3(0f, h * 0.45f, z), new Vector3(0.13f, h * 0.9f, 0.13f), rot, mWoodDark);
        }
    }

    static void RoofSolid(Transform p, float w, float h, float l, Vector3 pos, Quaternion rot)
    {
        float slope = new Vector2(w * 0.5f, h).magnitude;
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 up = new Vector3(-s * w * 0.5f, h, 0f) / slope, n = new Vector3(s * h, w * 0.5f, 0f) / slope;
            var go = new GameObject("RoofSolid");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos + rot * (new Vector3(s * w * 0.25f, h * 0.5f, 0f) + n * 0.15f);
            go.transform.localRotation = rot * Quaternion.LookRotation(Vector3.forward, n);
            go.AddComponent<BoxCollider>().size = new Vector3(slope, 0.3f, l);
            Tag(go, "wood");
        }
        const int steps = 6;
        foreach (float e in new[] { -1f, 1f })
            for (int i = 0; i < steps; i++)
            {
                var go = new GameObject("GableSolid");
                go.transform.SetParent(p, false);
                go.transform.localPosition = pos + rot * new Vector3(0f, h * (i + 0.5f) / steps, e * (l * 0.5f - 0.15f));
                go.transform.localRotation = rot;
                go.AddComponent<BoxCollider>().size = new Vector3(w * (1f - i / (float)steps), h / steps, 0.3f);
                Tag(go, "wood");
            }
    }

    static void ArchFloor(GameObject floor)
    {
        floor.name = "Floor";
        Transform p = floor.transform.parent;
        Vector3 c = floor.transform.localPosition, s = floor.transform.localScale;
        bool stone = IsStone(floor.GetComponent<Renderer>().sharedMaterial);
        Material m = Skin(stone ? mStone : mFloorWood);
        float y = c.y + s.y * 0.5f - 0.009f, row = stone ? 0.65f : 0.19f;
        for (float z = 0f; z < s.z - 0.02f; z += row)
            for (float x = 0f; x < s.x - 0.02f; )
            {
                float w = stone ? ARnd(0.5f, 1f) : ARnd(1f, 2.6f), x1 = Mathf.Min(s.x, x + w), z1 = Mathf.Min(s.z, z + row);
                Vector3 o = new Vector3(c.x - s.x * 0.5f, y, c.z - s.z * 0.5f);
                Slab(p, m, o + new Vector3(x, 0f, z), o + new Vector3(x1 - 0.012f, 0f, z), o + new Vector3(x1 - 0.012f, 0f, z1 - 0.012f), o + new Vector3(x, 0f, z1 - 0.012f),
                    Vector3.up, 0.013f, 0.013f, stone ? 0.025f : 0.004f, -99f, ARnd(0.6f, 1.1f));
                x = x1;
            }
        for (int i = 0; i < (s.x + s.z) * 4f; i++)
        {
            Vector3 at = new Vector3(c.x + ARnd(-0.47f, 0.47f) * s.x, y + 0.016f, c.z + ARnd(-0.47f, 0.47f) * s.z);
            if (i % 2 == 0) at.x = c.x + Mathf.Sign(at.x - c.x) * (s.x * 0.5f - ARnd(0.2f, 0.4f));
            else at.z = c.z + Mathf.Sign(at.z - c.z) * (s.z * 0.5f - ARnd(0.2f, 0.4f));
            ABox(p, at, new Vector3(ARnd(0.02f, 0.07f), 0.012f, ARnd(0.02f, 0.14f)), Quaternion.Euler(0f, ARnd(0f, 360f), 0f), i % 3 == 0 ? mStoneDark : mWoodPale, -99f, false);
        }
    }

    static void ArchWindow(Transform p, Vector3 c, Quaternion r, float w, float h, Material frame)
    {
        Vector3 z = r * Vector3.forward, y = Vector3.up;
        foreach (float k in new[] { -0.25f, 0.25f })
        {
            ABox(p, c + z * (w * k), new Vector3(0.065f, h, 0.025f), r, frame);
            ABox(p, c + y * (h * k), new Vector3(0.065f, 0.025f, w), r, frame);
        }
        ABox(p, c + y * (h * 0.5f + 0.08f), new Vector3(0.34f, 0.13f, w + 0.3f), r, mStoneDark);
        ABox(p, c - y * (h * 0.5f + 0.05f), new Vector3(0.4f, 0.06f, w + 0.24f), r, mStoneDark);
        foreach (float k in new[] { -1f, 1f })
            ABox(p, c + z * (k * (w * 0.5f + 0.03f)), new Vector3(0.3f, h, 0.07f), r, mWoodDark);
    }

    static void DoorModel(Transform pivot, float w, float h, Material m)
    {
        var f = NewForge();
        Material board = Grain(m);
        int count = Mathf.Max(3, Mathf.RoundToInt(w / 0.18f));
        float bw = (w - 0.04f) / count;
        for (int i = 0; i < count; i++)
            f.Box(board, new Vector3(0f, h * 0.5f, 0.02f + (i + 0.5f) * bw), new Vector3(0.062f, h - 0.02f, bw - 0.008f), Quaternion.identity, 0.012f);
        foreach (float s in new[] { -1f, 1f })
        {
            foreach (float y in new[] { h * 0.17f, h * 0.8f })
            {
                f.Box(mIron, new Vector3(s * 0.037f, y, w * 0.45f), new Vector3(0.014f, 0.085f, w * 0.82f), Quaternion.identity, 0.006f);
                f.Lathe(mIron, new Vector3(s * 0.037f, y, w * 0.86f), Quaternion.Euler(0f, 0f, -s * 90f), 10, P2(0.07f, 0f), P2(0.07f, 0.006f), P2(0f, 0.012f));
                for (float z = 0.1f; z < w * 0.85f; z += 0.16f) f.Ball(mRust, new Vector3(s * 0.047f, y, z), Vector3.one * 0.016f, 10);
            }
            Vector3 knob = new Vector3(s * 0.033f, h * 0.48f, w * 0.87f);
            f.Box(mBrass, knob, new Vector3(0.014f, 0.24f, 0.075f), Quaternion.identity, 0.006f);
            f.Lathe(mBrass, knob + new Vector3(0f, 0.035f, 0f), Quaternion.Euler(0f, 0f, -s * 90f), 18, P2(0.016f, 0f), P2(0.012f, 0.03f), P2(0.034f, 0.045f), P2(0.03f, 0.065f), P2(0f, 0.072f));
            f.Ball(mBlack, knob + new Vector3(s * 0.008f, -0.055f, 0f), new Vector3(0.004f, 0.017f, 0.01f), 10);
            f.Ring(mIron, new Vector3(s * 0.04f, h * 0.63f, w * 0.5f), Quaternion.Euler(0f, 0f, 90f), 0.065f, 0.008f, 24);
        }
        f.Build(pivot);
    }

    static void ArchTower(Transform tower, List<MeshKit.Cut> cuts)
    {
        for (int r = 0; r < 24; r++)
            for (int s = 0; s < 24; s++)
            {
                if (cuts.Exists(k => r >= k.Ring0 && r < k.Ring1 && s >= k.Seg0 && s < k.Seg1)) continue;
                Material m = r < 6 ? mStone : (r >= 12 && r < 18 ? mRed : mWhite);
                System.Func<float, float, Vector3> P = (seg, y) =>
                {
                    float ang = seg * Mathf.PI / 12f - Mathf.PI / 24f, rad = Mathf.Lerp(5.2f, 3.5f, y / 24f);
                    return new Vector3(Mathf.Sin(ang) * rad, y, Mathf.Cos(ang) * rad);
                };
                Vector3 n = new Vector3(Mathf.Sin(s * Mathf.PI / 12f), 0.07f, Mathf.Cos(s * Mathf.PI / 12f)).normalized;
                for (int half = 0; half < 2; half++)
                {
                    float y0 = r + half * 0.5f, y1 = y0 + 0.48f;
                    Slab(tower, m, P(s + 0.01f, y0), P(s + 0.99f, y0), P(s + 0.99f, y1), P(s + 0.01f, y1), n, 0.035f, 0.035f, 0.025f, 0f, ARnd(0.75f, 1.1f));
                }
            }
        foreach (int y in new[] { 6, 12, 18, 24 })
            for (int s = 0; s < 24; s++)
            {
                float a = s * 15f;
                Quaternion q = Quaternion.Euler(0f, a, 0f);
                ABox(tower, q * new Vector3(0f, y, Mathf.Lerp(5.2f, 3.5f, y / 24f)), new Vector3(Mathf.Lerp(1.4f, 0.95f, y / 24f), 0.22f, 0.3f), q, mStoneDark);
            }
    }

    static void ArchFlush()
    {
        foreach (var kv in arch)
        {
            var (parent, mat, shadow) = kv.Key;
            var mesh = ToArchMesh(kv.Value);
            var go = MeshObj(parent, mesh, Vector3.zero, Quaternion.identity, Vector3.one, mat, false);
            if (!shadow) NoShadow(go);
        }
        arch.Clear();
    }
}
