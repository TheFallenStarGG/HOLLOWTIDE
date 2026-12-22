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

    // Tapered round member. A radius near zero makes a point.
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

    // A bent, knotted branch or rope made of short segments.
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

    // Torn strip of cloth that narrows to a ragged tip.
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

    static void Scarecrow(Transform w)
    {
        Material wood = Skin(mWoodDark), bone = mBone, black = mBlack, straw = mRope;
        Material sack = Surfaces.Surf("cloth", new Color(0.3f, 0.24f, 0.16f), 0.03f, 3f, 1f, 0.02f, true);
        Material coat = Surfaces.Surf("cloth", new Color(0.045f, 0.04f, 0.038f), 0.03f, 2.5f, 1f, 0.02f, true);

        // Crooked post and a lopsided, broken-looking crossbar.
        Crooked(w, wood, Vector3.zero, new Vector3(0.03f, 1.8f, -0.03f), 0.06f, 0.035f, 0.035f);
        Vector3 neck = new Vector3(0.02f, 1.68f, 0f), lh = new Vector3(-0.92f, 1.3f, 0.12f), rh = new Vector3(0.86f, 1.72f, 0.2f);
        Vector3 le = new Vector3(-0.5f, 1.62f, 0f), re = new Vector3(0.5f, 1.55f, -0.02f);
        Crooked(w, wood, neck, le, 0.04f, 0.028f, 0.02f); Crooked(w, wood, le, lh, 0.028f, 0.018f, 0.02f);
        Crooked(w, wood, neck, re, 0.04f, 0.028f, 0.02f); Crooked(w, wood, re, rh, 0.028f, 0.018f, 0.02f);

        // Long, clawed twig fingers and straw bursting from the cuffs.
        foreach (var hand in new[] { lh, rh })
        {
            float s = Mathf.Sign(hand.x);
            for (int i = 0; i < 4; i++)
            {
                Vector3 knuckle = hand + new Vector3(s * ARnd(0.07f, 0.13f), ARnd(-0.02f, 0.05f), (i - 1.5f) * 0.05f);
                Tube(w, wood, hand, knuckle, 0.012f, 0.009f);
                Tube(w, wood, knuckle, knuckle + new Vector3(s * ARnd(0f, 0.08f), -ARnd(0.12f, 0.24f), ARnd(-0.02f, 0.08f)), 0.009f, 0.001f);
            }
            for (int i = 0; i < 18; i++)
                Tube(w, straw, hand, hand + new Vector3(s * ARnd(-0.02f, 0.1f), -ARnd(0.04f, 0.3f), ARnd(-0.1f, 0.1f)), 0.005f, 0.001f, 3);
        }

        // Exposed rib cage under a shredded coat.
        for (int i = 0; i < 5; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                float y = 1.5f - i * 0.11f;
                Vector3 side = new Vector3(s * (0.2f - i * 0.012f), y - 0.05f, 0.07f);
                Tube(w, bone, new Vector3(0f, y, -0.05f), side, 0.014f, 0.012f);
                Tube(w, bone, side, new Vector3(s * 0.035f, y - 0.1f, 0.15f), 0.012f, 0.004f);
            }
        for (int i = 0; i < 26; i++)
        {
            float a = i / 26f * Mathf.PI * 2f;
            Vector3 face = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            bool open = face.z > 0.75f;
            Vector3 top = new Vector3(face.x * 0.24f, open ? 1.05f : 1.62f - Mathf.Abs(face.x) * 0.08f, face.z * 0.15f);
            Rag(w, coat, top, ARnd(0.6f, open ? 0.85f : 1.35f), ARnd(0.09f, 0.15f), face);
        }
        foreach (var arm in new[] { (le, lh), (re, rh) })
            for (int i = 0; i < 10; i++)
                Rag(w, coat, Vector3.Lerp(neck, i < 4 ? arm.Item1 : arm.Item2, i < 4 ? i / 4f : (i - 3) / 8f), ARnd(0.15f, 0.55f), 0.13f, Vector3.forward);

        // Sagging sack head, tipped to one side.
        Vector3 c = new Vector3(0.05f, 1.92f, 0.04f);
        Quaternion tilt = Quaternion.Euler(14f, -6f, 19f);
        System.Func<int, int, Vector3> P = (ring, seg) =>
        {
            float v = ring / 9f, a = seg % 16 * Mathf.PI / 8f;
            float rad = Mathf.Sin(Mathf.Lerp(0.1f, 1f, v) * Mathf.PI) * 0.19f + 0.025f;
            rad *= 0.85f + 0.3f * Mathf.PerlinNoise(seg % 16 * 0.9f, ring * 0.8f);
            return c + tilt * new Vector3(Mathf.Sin(a) * rad, (v - 0.5f) * 0.48f, Mathf.Cos(a) * rad);
        };
        var q = Buf(w, sack);
        for (int r = 0; r < 9; r++)
            for (int s = 0; s < 16; s++)
                AFill(q, P(r, s), P(r, s + 1), P(r + 1, s + 1), P(r + 1, s), P(r, s) - c, 0.9f + 0.2f * Mathf.PerlinNoise(s, r), -99f);

        System.Func<float, float, float, Vector3> F = (x, y, z) => c + tilt * new Vector3(x, y, z);
        // Uneven hollow eyes with a faint pinprick deep inside.
        Tube(w, black, F(-0.072f, 0.035f, 0.14f), F(-0.072f, 0.035f, 0.205f), 0.05f, 0.04f, 8);
        Tube(w, black, F(0.07f, 0.015f, 0.14f), F(0.07f, 0.015f, 0.205f), 0.038f, 0.03f, 8);
        Material ember = Surfaces.Glow(new Color(0.9f, 0.55f, 0.2f));
        Tube(w, ember, F(-0.072f, 0.035f, 0.204f), F(-0.072f, 0.035f, 0.212f), 0.008f, 0.001f);
        Tube(w, ember, F(0.07f, 0.015f, 0.204f), F(0.07f, 0.015f, 0.212f), 0.006f, 0.001f);
        // Wide stitched grin.
        for (int i = 0; i < 10; i++)
        {
            float x0 = -0.12f + i * 0.024f, x1 = x0 + 0.024f;
            System.Func<float, float> y = x => -0.11f + x * x * 4f + (Mathf.RoundToInt((x + 0.12f) / 0.024f) % 2) * 0.018f;
            Tube(w, black, F(x0, y(x0), 0.2f - x0 * x0 * 4f), F(x1, y(x1), 0.2f - x1 * x1 * 4f), 0.008f, 0.008f, 4);
            Tube(w, black, F(x0, y(x0) + 0.028f, 0.2f - x0 * x0 * 4f), F(x0, y(x0) - 0.028f, 0.2f - x0 * x0 * 4f), 0.004f, 0.004f, 4);
        }
        // Noose at the throat and a torn, wide-brimmed hat.
        for (int i = 0; i < 12; i++)
        {
            System.Func<int, Vector3> ring = k => F(Mathf.Sin(k * Mathf.PI / 6f) * 0.11f, -0.21f, Mathf.Cos(k * Mathf.PI / 6f) * 0.11f);
            Tube(w, straw, ring(i), ring(i + 1), 0.022f, 0.022f);
        }
        Crooked(w, straw, F(0.06f, -0.21f, 0.1f), F(0.1f, -0.75f, 0.2f), 0.018f, 0.014f, 0.02f);
        Tube(w, coat, F(0f, 0.15f, 0f), F(0f, 0.17f, 0f), 0.36f, 0.34f, 14);
        Tube(w, coat, F(0f, 0.17f, 0f), F(0.02f, 0.3f, -0.02f), 0.16f, 0.12f, 14);
        Tube(w, coat, F(0.02f, 0.3f, -0.02f), F(0.14f, 0.46f, -0.08f), 0.12f, 0.005f, 14);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f;
            Rag(w, coat, F(Mathf.Sin(a) * 0.33f, 0.16f, Mathf.Cos(a) * 0.33f), ARnd(0.04f, 0.17f), 0.11f, tilt * new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
        }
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
