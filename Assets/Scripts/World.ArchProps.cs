using System.Collections.Generic;
using UnityEngine;

public static partial class World
{
    static readonly Dictionary<string, Mesh> archMeshes = new Dictionary<string, Mesh>();

    static Mesh BevelBox(Vector3 s)
    {
        string key = "B" + s.ToString("F3");
        Mesh mesh;
        if (archMeshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
        var q = new ArchBuf();
        Vector3 h = s * 0.5f;
        float b = Mathf.Min(0.018f, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.25f);
        System.Func<int, int, int, int, Vector3> P = (x, y, z, axis) => new Vector3(
            x * (h.x - (axis == 0 ? 0f : b)), y * (h.y - (axis == 1 ? 0f : b)), z * (h.z - (axis == 2 ? 0f : b)));
        System.Action<Vector3, Vector3, Vector3, Vector3> F = (p0, p1, p2, p3) =>
            AFill(q, p0, p1, p2, p3, p0 + p1 + p2 + p3, 1f, -99f);
        foreach (int i in new[] { -1, 1 })
        {
            F(P(i, -1, -1, 0), P(i, 1, -1, 0), P(i, 1, 1, 0), P(i, -1, 1, 0));
            F(P(-1, i, -1, 1), P(1, i, -1, 1), P(1, i, 1, 1), P(-1, i, 1, 1));
            F(P(-1, -1, i, 2), P(1, -1, i, 2), P(1, 1, i, 2), P(-1, 1, i, 2));
            foreach (int j in new[] { -1, 1 })
            {
                F(P(-1, i, j, 1), P(1, i, j, 1), P(1, i, j, 2), P(-1, i, j, 2));
                F(P(i, -1, j, 0), P(i, 1, j, 0), P(i, 1, j, 2), P(i, -1, j, 2));
                F(P(i, j, -1, 0), P(i, j, 1, 0), P(i, j, 1, 1), P(i, j, -1, 1));
                foreach (int k in new[] { -1, 1 }) F(P(i, j, k, 0), P(i, j, k, 1), P(i, j, k, 2), P(i, j, k, 2));
            }
        }
        // Back into unit-cube space, so the object's own scale restores the true size.
        for (int i = 0; i < q.V.Count; i++)
        {
            q.V[i] = new Vector3(q.V[i].x / s.x, q.V[i].y / s.y, q.V[i].z / s.z);
            q.N[i] = Vector3.Scale(q.N[i], s).normalized;
        }
        return archMeshes[key] = ToArchMesh(q);
    }

    // Turned cylinder with rimmed ends; barrels bulge at the middle.
    static Mesh Turned(bool barrel)
    {
        string key = barrel ? "barrel" : "turned";
        Mesh mesh;
        if (archMeshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
        var q = new ArchBuf();
        Vector2[] prof = barrel
            ? new[] { new Vector2(0f, -0.96f), new Vector2(0.42f, -0.96f), new Vector2(0.44f, -1f), new Vector2(0.52f, -0.5f), new Vector2(0.55f, 0f), new Vector2(0.52f, 0.5f), new Vector2(0.44f, 1f), new Vector2(0.42f, 0.96f), new Vector2(0f, 0.96f) }
            : new[] { new Vector2(0f, -1f), new Vector2(0.45f, -1f), new Vector2(0.5f, -0.96f), new Vector2(0.5f, 0.96f), new Vector2(0.45f, 1f), new Vector2(0f, 1f) };
        for (int i = 0; i < 18; i++)
        {
            float a0 = i * Mathf.PI / 9f, a1 = (i + 1) * Mathf.PI / 9f, tone = barrel && i % 2 == 0 ? 0.82f : 1f;
            Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
            for (int k = 0; k + 1 < prof.Length; k++)
            {
                Vector2 u = prof[k], v = prof[k + 1];
                Vector3 n = (d0 + d1) * 0.5f * (v.y - u.y) + Vector3.up * (u.x - v.x);
                AFill(q, d0 * u.x + Vector3.up * u.y, d1 * u.x + Vector3.up * u.y, d1 * v.x + Vector3.up * v.y, d0 * v.x + Vector3.up * v.y, n, tone, -99f);
            }
        }
        return archMeshes[key] = ToArchMesh(q);
    }

    static void ArchProps()
    {
        foreach (var name in new[] { "Chapel", "Cottage", "Boathouse", "RadioHut", "School", "Cannery", "Quarry", "Marsh", "Lighthouse", "Hub", "Landmarks", "Gate" })
        {
            var group = Root.Find(name);
            if (group == null) continue;
            foreach (var mf in group.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                Transform t = mf.transform, p = t.parent;
                if (r == null || !r.enabled || mf.sharedMesh == null || mf.GetComponentInParent<Interactable>() != null) continue;
                Vector3 s = t.localScale, c = t.localPosition;
                Quaternion q = t.localRotation;
                Material m = r.sharedMaterial;
                if (mf.sharedMesh.name.StartsWith("Cylinder"))
                {
                    float rad = s.x * 0.5f, h = s.y * 2f;
                    bool barrel = (IsWood(m) || m == mRust) && rad >= 0.25f && rad < 0.5f && h < 1.1f;
                    mf.sharedMesh = Turned(barrel);
                    if (barrel || (m == mRust && rad >= 0.8f))
                        foreach (float k in new[] { -0.36f, -0.2f, 0.2f, 0.36f })
                            for (int i = 0; i < 18; i++)
                            {
                                Quaternion a = q * Quaternion.Euler(0f, i * 20f + 10f, 0f);
                                float rr = rad * (barrel ? 1.12f - k * k * 0.5f : 1.01f);
                                ABox(p, c + a * new Vector3(0f, h * k, rr), new Vector3(rr * 0.36f, 0.045f, 0.02f), a, mIron, -99f, false);
                                if (!barrel) ABox(p, c + a * new Vector3(0f, h * k + 0.08f, rr), Vector3.one * 0.05f, a, mIron, -99f, false);
                            }
                    if (IsStone(m) && rad >= 0.9f)
                        for (int i = 0; i < 16; i++)
                        {
                            Quaternion a = Quaternion.Euler(0f, i * 22.5f, 0f);
                            for (int k = 0; k < 3; k++)
                                ABox(p, c + a * Quaternion.Euler(0f, k * 8f, 0f) * new Vector3(0f, h * (k - 1) / 3f, rad), new Vector3(rad * 0.37f, h * 0.3f, 0.08f), a * Quaternion.Euler(0f, k * 8f, 0f), mStone);
                        }
                    continue;
                }
                if (!mf.sharedMesh.name.StartsWith("Cube") || t.name == "Wall" || t.name == "Floor" || p.name == "Wall" || m.shader == null) continue;
                mf.sharedMesh = BevelBox(s);
                float low = Mathf.Min(s.x, s.z), big = Mathf.Max(s.x, s.z), bottom = c.y - s.y * 0.5f;
                Vector3 x = q * Vector3.right, z = q * Vector3.forward, up = Vector3.up;
                Vector3 along = s.x > s.z ? x : z, across = s.x > s.z ? z : x;

                if (name == "Marsh" && IsWood(m) && low > 0.15f && low < 0.2f && s.y >= 0.75f)
                    ArchClad(p, c - along * (big * 0.5f) - up * (s.y * 0.5f), c + along * (big * 0.5f) - up * (s.y * 0.5f), 0f, big, 0f, s.y, low, m);
                else if (IsWood(m) && s.y <= 0.075f && low >= 0.4f && big < 2.5f)
                {
                    foreach (float k in new[] { -1f, 1f })
                    {
                        ABox(p, c + across * (k * (low * 0.5f - 0.06f)) - up * 0.07f, new Vector3(0.025f, 0.08f, big - 0.12f), Quaternion.LookRotation(along), mWoodDark);
                        ABox(p, c + along * (k * (big * 0.5f - 0.06f)) - up * 0.07f, new Vector3(0.025f, 0.08f, low - 0.12f), Quaternion.LookRotation(across), mWoodDark);
                    }
                }
                else if (m == mBlanket && s.y <= 0.16f && low >= 0.65f)
                {
                    foreach (float e in new[] { -1f, 1f })
                    {
                        Vector3 end = c + along * (e * (big * 0.5f + 0.06f));
                        foreach (float k in new[] { -1f, 1f }) ABox(p, end + across * (k * low * 0.5f), new Vector3(0.08f, 0.8f, 0.08f), q, mWoodDark);
                        for (int i = 0; i < 3; i++) ABox(p, end + up * (i * 0.11f), new Vector3(0.03f, 0.07f, low), Quaternion.LookRotation(across), mWoodMid);
                    }
                    for (int i = 0; i < 7; i++)
                        ABox(p, c + along * ARnd(-0.4f, 0.4f) * big + up * (s.y * 0.5f - 0.008f), new Vector3(low * ARnd(0.5f, 0.95f), 0.025f, 0.05f), Quaternion.LookRotation(along) * Quaternion.Euler(0f, ARnd(-25f, 25f), 0f), mBlanket, -99f, false);
                }
                else if (m == mIron && s.y >= 0.9f && s.y <= 1.1f && low >= 0.5f && big <= 0.75f)
                {
                    foreach (var n in new[] { x, -x, z, -z })
                    {
                        float d = Mathf.Abs(Vector3.Dot(n, x)) > 0.5f ? s.x : s.z;
                        Quaternion a = Quaternion.LookRotation(n);
                        ABox(p, c + n * (d * 0.5f) + up * 0.1f, new Vector3(0.36f, 0.3f, 0.025f), a, mRust);
                        for (int i = -2; i <= 2; i++) ABox(p, c + n * (d * 0.5f) + a * new Vector3(i * 0.07f, -0.25f, 0f), new Vector3(0.025f, 0.16f, 0.02f), a, mBlack);
                    }
                    ABox(p, c + up * (s.y * 0.5f), new Vector3(s.x + 0.08f, 0.05f, s.z + 0.08f), q, mRust);
                }
                else if (IsWood(m) && s.y >= 1.8f && low >= 0.3f && low <= 0.45f && big >= 0.9f)
                {
                    foreach (float side in new[] { -1f, 1f })
                        foreach (float k in new[] { -0.25f, 0.25f })
                            foreach (float v in new[] { -0.24f, 0.24f })
                            {
                                Vector3 face = c + across * (side * (low * 0.5f + 0.008f)) + along * (big * k) + up * (s.y * v);
                                ABox(p, face, new Vector3(0.016f, s.y * 0.42f, big * 0.42f), Quaternion.LookRotation(along), mWoodMid);
                                ABox(p, face + across * (side * 0.02f) - along * (big * k * 0.6f), Vector3.one * 0.035f, q, mBrass);
                            }
                    ABox(p, c + up * (s.y * 0.5f - 0.05f), new Vector3(s.x + 0.08f, 0.08f, s.z + 0.08f), q, mWoodDark);
                }
                else if (IsWood(m) && low >= 0.4f && big <= 1.25f && s.y >= 0.4f && s.y <= 1.25f)
                {
                    foreach (var n in new[] { x, -x, z, -z })
                    {
                        bool onX = Mathf.Abs(Vector3.Dot(n, x)) > 0.5f;
                        float d = onX ? s.x : s.z, w = onX ? s.z : s.x;
                        Quaternion a = Quaternion.LookRotation(n);
                        Vector3 f = c + n * (d * 0.5f);
                        foreach (float k in new[] { -1f, 1f })
                        {
                            ABox(p, f + a * new Vector3(k * (w * 0.5f - 0.035f), 0f, 0f), new Vector3(0.07f, s.y, 0.025f), a, mWoodDark, bottom);
                            ABox(p, f + up * (k * (s.y * 0.5f - 0.035f)), new Vector3(w, 0.07f, 0.025f), a, mWoodDark, bottom);
                        }
                        ABox(p, f, new Vector3(Mathf.Sqrt(w * w + s.y * s.y) - 0.14f, 0.065f, 0.018f), a * Quaternion.Euler(0f, 0f, Mathf.Atan2(s.y, w) * Mathf.Rad2Deg), mWoodDark, bottom);
                    }
                }
                else if (IsStone(m) && s.y >= 0.8f && s.y <= 5f && low >= 0.8f && big <= 2.5f)
                {
                    foreach (var n in new[] { x, -x, z, -z })
                    {
                        bool onX = Mathf.Abs(Vector3.Dot(n, x)) > 0.5f;
                        float d = onX ? s.x : s.z, w = onX ? s.z : s.x;
                        Vector3 dir = Vector3.Cross(up, n);
                        Courses(p, m, c + n * (d * 0.5f) - dir * (w * 0.5f) - up * c.y, dir, n, w, bottom, c.y + s.y * 0.5f, 0.28f, 0.3f, 0.6f, 0.022f, 0.016f, 0.014f, 0.028f, bottom);
                    }
                }
                else if (m == mIron && big > 5f && s.y > 0.5f)
                {
                    for (float u = -big * 0.5f + 0.2f; u < big * 0.5f; u += 0.5f)
                        foreach (float k in new[] { -1f, 1f })
                        {
                            Vector3 f = c + along * u + across * (k * (low * 0.5f + 0.02f));
                            ABox(p, f, new Vector3(0.07f, s.y, 0.04f), Quaternion.LookRotation(across), mRust);
                            ABox(p, f + up * (s.y * 0.35f) + across * (k * 0.02f), Vector3.one * 0.1f, q * Quaternion.Euler(0f, 0f, 45f), mIron, -99f, false);
                        }
                }
            }
        }
    }

    static void ArchSpire(Transform p, Vector3 basePos, float half, float h)
    {
        Material m = Surfaces.Surf("grain", new Color(0.17f, 0.17f, 0.18f), 0.3f, 1.4f, 1f, 0.03f);
        int rows = Mathf.CeilToInt(new Vector2(half, h).magnitude / 0.26f);
        for (int side = 0; side < 4; side++)
        {
            Quaternion a = Quaternion.Euler(0f, side * 90f, 0f);
            Vector3 n = a * new Vector3(0f, half, h).normalized;
            for (int i = 0; i < rows; i++)
            {
                float t0 = i / (float)rows, t1 = (i + 1f) / rows, w0 = half * (1f - t0), w1 = half * (1f - t1);
                int count = Mathf.Max(1, Mathf.RoundToInt(w0 * 2f / 0.32f));
                for (int k = 0; k < count; k++)
                {
                    float u0 = k / (float)count * 2f - 1f, u1 = (k + 0.94f) / count * 2f - 1f;
                    System.Func<float, float, float, Vector3> P = (u, w, f) => basePos + a * new Vector3(u * w, h * f, w);
                    Slab(p, m, P(u0, w0, t0), P(u1, w0, t0), P(u1, w1, t1), P(u0, w1, t1), n, 0.05f, 0.014f, 0.006f, -99f, ARnd(0.65f, 1.3f));
                }
            }
        }
        ABox(p, basePos + Vector3.up * (h + 0.25f), new Vector3(0.05f, 0.6f, 0.05f), Quaternion.identity, mIron);
        ABox(p, basePos + Vector3.up * (h + 0.38f), new Vector3(0.28f, 0.05f, 0.05f), Quaternion.identity, mIron);
    }

    static void ArchStick(Transform p, Vector3 a, Vector3 b, float w, Material m)
    {
        ABox(p, (a + b) * 0.5f, new Vector3(w, w, (b - a).magnitude), Quaternion.LookRotation(b - a), m, -99f, false);
    }

    static void ArchTowerInside(Transform tower, List<MeshKit.Cut> cuts)
    {
        System.Func<float, float, float, Vector3> At = (deg, rad, y) => Quaternion.Euler(0f, deg, 0f) * new Vector3(0f, y, rad);
        // Inner masonry.
        for (int r = 0; r < 24; r++)
            for (int s = 0; s < 24; s++)
            {
                if (cuts.Exists(k => r >= k.Ring0 && r < k.Ring1 && s >= k.Seg0 && s < k.Seg1)) continue;
                for (int half = 0; half < 2; half++)
                {
                    float y0 = r + half * 0.5f, y1 = y0 + 0.47f, a0 = s * 15f - 7.3f, a1 = s * 15f + 7.3f;
                    float r0 = Mathf.Lerp(5.2f, 3.5f, y0 / 24f) - 0.85f, r1 = Mathf.Lerp(5.2f, 3.5f, y1 / 24f) - 0.85f;
                    Slab(tower, mStone, At(a0, r0, y0), At(a1, r0, y0), At(a1, r1, y1), At(a0, r1, y1), -At(s * 15f, 1f, 0f), 0.018f, 0.018f, 0.025f, 0f, ARnd(0.7f, 1.2f));
                }
            }
        // Outer balusters and handrail up the spiral.
        for (int i = 0; i < TowerSteps; i++)
        {
            float a = TowerTheta0 + 18f * i, y = 0.25f * (i + 1);
            Vector3 foot = At(a, 2.42f, y), head = foot + Vector3.up * 0.9f;
            ArchStick(tower, foot, head, 0.025f, mIron);
            if (i < TowerSteps - 1) ArchStick(tower, head, At(a + 18f, 2.42f, y + 1.15f), 0.05f, mWoodDark);
        }
        for (float y = 0.6f; y < 24f; y += 1.2f)
            for (int i = 0; i < 12; i++) ABox(tower, At(i * 30f, 0.51f, y), new Vector3(0.27f, 0.07f, 0.04f), Quaternion.Euler(0f, i * 30f, 0f), mIron, -99f, false);
        // Gallery rails, lantern glazing bars and dome ribs.
        for (int i = 0; i < 24; i++)
        {
            float a = i * 15f, b = a + 15f;
            foreach (float y in new[] { 24.55f, 25f }) ArchStick(tower, At(a, 4.3f, y), At(b, 4.3f, y), 0.04f, mIron);
            foreach (float y in new[] { 24.9f, 26.4f }) ArchStick(tower, At(a, 2.75f, y), At(b, 2.75f, y), 0.045f, mIron);
            ArchStick(tower, At(a, 3.2f, 27.58f), At(a, 0.05f, 29.97f), 0.05f, mIron);
        }
    }

    static void ArchQuarryRoof(Transform p)
    {
        for (float x = 85.5f; x < 110.4f; x += 1f)
            for (float z = 85.5f; z < 96.4f; z += 0.9f)
                Slab(p, mStone, new Vector3(x, 4.3f, z), new Vector3(x + 0.96f, 4.3f, z), new Vector3(x + 0.96f, 4.3f, z + 0.86f), new Vector3(x, 4.3f, z + 0.86f), Vector3.up, 0.04f, 0.04f, 0.04f, -99f, ARnd(0.7f, 1.15f));
        for (float x = 86f; x < 110.5f; x += 1.2f)
            foreach (float z in new[] { 85.7f, 96.3f }) ABox(p, new Vector3(x, 4.55f, z), new Vector3(1.15f, ARnd(0.3f, 0.55f), 0.4f), Quaternion.Euler(0f, ARnd(-3f, 3f), 0f), mStone);
    }
}
