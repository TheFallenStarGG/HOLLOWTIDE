using UnityEngine;

public static partial class World
{
    static ArchBuf Buf(Transform p, Material m)
    {
        var key = (p, m, true);
        ArchBuf q;
        if (!arch.TryGetValue(key, out q)) arch[key] = q = new ArchBuf();
        return q;
    }

    static void Tube(Transform p, Material m, Vector3 a, Vector3 b, float r0, float r1, int sides = 6)
    {
        var q = Buf(p, m);
        Quaternion rot = Quaternion.FromToRotation(Vector3.up, b - a);
        float tone = ARnd(0.75f, 1.15f);
        for (int i = 0; i < sides; i++)
        {
            float t0 = i * Mathf.PI * 2f / sides, t1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 d0 = rot * new Vector3(Mathf.Sin(t0), 0f, Mathf.Cos(t0)), d1 = rot * new Vector3(Mathf.Sin(t1), 0f, Mathf.Cos(t1));
            AFill(q, a + d0 * r0, a + d1 * r0, b + d1 * r1, b + d0 * r1, d0 + d1, tone, -99f);
        }
    }

    static void Crooked(Transform p, Material m, Vector3 a, Vector3 b, float r0, float r1, float wander)
    {
        Vector3 prev = a;
        for (int i = 1; i <= 4; i++)
        {
            Vector3 next = Vector3.Lerp(a, b, i / 4f);
            if (i < 4) next += new Vector3(ARnd(-wander, wander), ARnd(-wander, wander), ARnd(-wander, wander));
            Tube(p, m, prev, next, Mathf.Lerp(r0, r1, (i - 1) / 4f), Mathf.Lerp(r0, r1, i / 4f));
            prev = next;
        }
    }

    static void Rag(Transform p, Material m, Vector3 top, float len, float width, Vector3 face)
    {
        Vector3 side = Vector3.Cross(Vector3.up, face).normalized * width * 0.5f;
        Vector3 mid = top + Vector3.down * (len * 0.6f) + face * ARnd(0f, 0.08f);
        Vector3 tip = top + Vector3.down * len + side * ARnd(-1f, 1f) + face * ARnd(-0.03f, 0.1f);
        var q = Buf(p, m);
        float tone = ARnd(0.6f, 1.2f);
        AFill(q, top - side, top + side, mid + side * 0.7f, mid - side * 0.7f, face, tone, -99f);
        AFill(q, mid - side * 0.7f, mid + side * 0.7f, tip + side * 0.1f, tip - side * 0.1f, face, tone * 0.8f, -99f);
    }

    static void ArchFence(Transform g, Vector3 a, Vector3 b, bool broken)
    {
        Material m = Skin(mWoodDark);
        int n = broken ? 3 : 8;
        for (int i = 1; i < n; i++)
        {
            if (archRng.NextDouble() < 0.15) continue;
            float x = Mathf.Lerp(a.x, b.x, i / (float)n), z = Mathf.Lerp(a.z, b.z, i / (float)n);
            Vector3 foot = new Vector3(x, H(x, z) - 0.05f, z);
            Vector3 top = foot + new Vector3(ARnd(-0.1f, 0.1f), ARnd(0.75f, 1.1f), ARnd(-0.1f, 0.1f));
            Tube(g, m, foot, top, 0.035f, 0.028f, 5);
            Tube(g, m, top, top + Vector3.up * ARnd(0.07f, 0.2f), 0.028f, 0.001f, 5);
        }
    }

    static Mesh Headstone()
    {
        Mesh mesh;
        if (archMeshes.TryGetValue("grave", out mesh) && mesh != null) return mesh;
        var q = new ArchBuf();
        var pts = new Vector2[11];
        pts[0] = new Vector2(-0.5f, -0.5f); pts[10] = new Vector2(0.5f, -0.5f);
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.PI * (1f - i / 8f);
            pts[i + 1] = new Vector2(Mathf.Cos(a) * 0.5f, 0.22f + Mathf.Sin(a) * 0.3f - (i == 5 ? 0.09f : 0f));
        }
        Vector3 f = Vector3.forward * 0.5f;
        for (int i = 0; i < 11; i++)
        {
            Vector3 a = pts[i], b = pts[(i + 1) % 11];
            foreach (float s in new[] { -1f, 1f }) AFill(q, a + f * s, b + f * s, f * s, f * s, f * s, 1f, -99f);
            AFill(q, a - f, b - f, b + f, a + f, (a + b) * 0.5f, 0.75f, -99f);
        }
        return archMeshes["grave"] = ToArchMesh(q);
    }

    static void ArchLamp(Transform g)
    {
        foreach (float y in new[] { 0.45f, 0.75f, 2.35f }) Tube(g, mIron, Vector3.up * y, Vector3.up * (y + 0.07f), 0.11f, 0.075f, 10);
        foreach (float x in new[] { -0.14f, 0.14f })
            foreach (float z in new[] { -0.14f, 0.14f })
                Tube(g, mIron, new Vector3(x, 2.62f, z), new Vector3(x, 3.02f, z), 0.016f, 0.016f);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 prev = new Vector3(0f, 2.15f, 0f);
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                Vector3 next = new Vector3(s * Mathf.Sin(t * 2.2f) * 0.2f, 2.15f + t * 0.46f, 0f);
                Tube(g, mIron, prev, next, 0.015f, 0.015f);
                prev = next;
            }
        }
        Tube(g, mIron, Vector3.up * 3.16f, Vector3.up * 3.4f, 0.03f, 0.001f, 8);
    }

    static void ArchGateLeaf(Transform pivot, float w, float h)
    {
        foreach (float y in new[] { 0.12f, h * 0.5f, h - 0.3f, h - 0.08f })
            Tube(pivot, mIron, new Vector3(0f, y, 0f), new Vector3(0f, y, w), 0.035f, 0.035f);
        int bars = Mathf.RoundToInt(w / 0.17f);
        for (int i = 0; i <= bars; i++)
        {
            float z = Mathf.Clamp(i * w / bars, 0.04f, w - 0.04f);
            float top = h + 0.05f + Mathf.Sin(z / w * Mathf.PI * 0.5f) * 0.35f;
            Tube(pivot, mIron, new Vector3(0f, 0.04f, z), new Vector3(0f, top, z), 0.018f, 0.018f, 8);
            Tube(pivot, mRust, new Vector3(0f, top, z), new Vector3(0f, top + 0.07f, z), 0.018f, 0.045f, 4);
            Tube(pivot, mRust, new Vector3(0f, top + 0.07f, z), new Vector3(0f, top + 0.24f, z), 0.045f, 0.001f, 4);
            if (i < bars)
                for (int k = 0; k < 8; k++)
                {
                    System.Func<int, Vector3> ring = j => new Vector3(0f, h - 0.19f + Mathf.Sin(j * Mathf.PI / 4f) * 0.07f, z + w / bars * 0.5f + Mathf.Cos(j * Mathf.PI / 4f) * 0.07f);
                    Tube(pivot, mIron, ring(k), ring(k + 1), 0.01f, 0.01f, 4);
                }
        }
    }

    static void ArchLink(Transform p, Vector3 c, bool flat)
    {
        System.Func<int, Vector3> at = j => c + new Vector3(Mathf.Cos(j * Mathf.PI / 5f) * 0.09f,
            flat ? 0f : Mathf.Sin(j * Mathf.PI / 5f) * 0.05f, flat ? Mathf.Sin(j * Mathf.PI / 5f) * 0.05f : 0f);
        for (int j = 0; j < 10; j++) Tube(p, mRust, at(j), at(j + 1), 0.014f, 0.014f, 5);
    }
}
