using System.Collections.Generic;
using UnityEngine;

public static partial class World
{
    static int forgeSeed = 500;

    static Forge NewForge() { return new Forge(forgeSeed++); }

    static Vector2 P2(float r, float y) { return new Vector2(r, y); }

    static Vector3 Y(float y) { return new Vector3(0f, y, 0f); }

    static Transform At(string name, Transform p, Vector3 pos, float yaw)
    {
        var t = Grp(name, p);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    static void Solid(Transform p, Vector3 c, Vector3 s, string kind = "wood")
    {
        var go = new GameObject("Solid");
        go.transform.SetParent(p, false);
        go.transform.localPosition = c;
        go.AddComponent<BoxCollider>().size = s;
        Tag(go, kind);
    }

    static Material Grain(Material m)
    {
        if (!IsWood(m) || !m.HasProperty("_Tint")) return m;
        return Surfaces.Grained(m.GetColor("_Tint"));
    }

    static void TurnedLeg(Forge f, Material m, Vector3 at, float h, float r)
    {
        f.Lathe(m, at, Quaternion.identity, 12,
            P2(0f, 0f), P2(r * 0.7f, 0f), P2(r * 0.95f, h * 0.05f), P2(r * 0.6f, h * 0.11f), P2(r * 0.8f, h * 0.2f), P2(r * 1.1f, h * 0.45f),
            P2(r * 0.65f, h * 0.66f), P2(r, h * 0.7f), P2(r * 0.7f, h * 0.73f), P2(r * 1.15f, h * 0.76f), P2(r * 1.15f, h), P2(0f, h));
    }

    static Transform Chair(Transform p, Vector3 pos, float yaw, float seat)
    {
        var t = At("Chair", p, pos, yaw);
        var f = NewForge();
        Material a = Grain(mWoodMid), b = Grain(mWoodDark);
        for (int i = 0; i < 4; i++) f.Box(a, new Vector3(-0.155f + i * 0.103f, seat, 0f), new Vector3(0.099f, 0.038f, 0.42f), Quaternion.identity, 0.01f);
        foreach (float x in new[] { -0.175f, 0.175f })
        {
            TurnedLeg(f, b, new Vector3(x, 0f, 0.175f), seat - 0.015f, 0.026f);
            f.Path(b, new[] { new Vector3(x, 0f, -0.2f), new Vector3(x, seat, -0.175f), new Vector3(x, seat + 0.25f, -0.195f), new Vector3(x, seat + 0.52f, -0.245f) }, new[] { 0.022f, 0.027f, 0.022f, 0.018f }, 10);
            f.Ball(b, new Vector3(x, seat + 0.535f, -0.248f), Vector3.one * 0.026f, 10);
            f.Rod(b, new Vector3(x, seat * 0.32f, -0.19f), new Vector3(x, seat * 0.32f, 0.175f), 0.011f, 0.011f);
            f.Box(b, new Vector3(x, seat - 0.055f, 0f), new Vector3(0.025f, 0.06f, 0.36f), Quaternion.identity, 0.006f);
        }
        f.Rod(b, new Vector3(-0.175f, seat * 0.45f, 0.175f), new Vector3(0.175f, seat * 0.45f, 0.175f), 0.011f, 0.011f);
        for (int i = -1; i <= 1; i++)
            f.Path(a, new[] { new Vector3(i * 0.09f, seat, -0.18f), new Vector3(i * 0.09f, seat + 0.2f, -0.2f), new Vector3(i * 0.09f, seat + 0.42f, -0.232f) }, new[] { 0.012f, 0.019f, 0.011f }, 8);
        f.Box(a, new Vector3(0f, seat + 0.45f, -0.234f), new Vector3(0.37f, 0.1f, 0.028f), Quaternion.Euler(-8f, 0f, 0f), 0.013f);
        f.Build(t);
        Solid(t, new Vector3(0f, (seat + 0.02f) * 0.5f, 0f), new Vector3(0.42f, seat + 0.02f, 0.42f));
        return t;
    }

    static Transform Table(Transform p, Vector3 floor, float yaw, float w, float d, float h)
    {
        var t = At("Table", p, floor, yaw);
        var f = NewForge();
        Material top = Grain(mWoodMid), leg = Grain(mWoodDark);
        int n = Mathf.Max(3, Mathf.RoundToInt(d / 0.17f));
        float bw = d / n;
        for (int i = 0; i < n; i++)
            f.Box(top, new Vector3(f.Rnd(-0.008f, 0.008f), h - 0.025f, -d * 0.5f + bw * (i + 0.5f)), new Vector3(w, 0.05f, bw - 0.006f), Quaternion.identity, 0.012f);
        float lx = w * 0.5f - 0.08f, lz = d * 0.5f - 0.08f;
        foreach (float x in new[] { -lx, lx })
        {
            foreach (float z in new[] { -lz, lz }) TurnedLeg(f, leg, new Vector3(x, 0f, z), h - 0.05f, 0.042f);
            f.Box(leg, new Vector3(x, h - 0.11f, 0f), new Vector3(0.03f, 0.11f, lz * 2f - 0.06f), Quaternion.identity, 0.008f);
            f.Rod(leg, new Vector3(x, 0.16f, -lz), new Vector3(x, 0.16f, lz), 0.016f, 0.016f);
            foreach (float z in new[] { -d * 0.3f, d * 0.3f }) f.Ball(mIron, new Vector3(x, h, z), new Vector3(0.011f, 0.005f, 0.011f), 8);
        }
        foreach (float z in new[] { -lz, lz }) f.Box(leg, new Vector3(0f, h - 0.11f, z), new Vector3(lx * 2f - 0.06f, 0.11f, 0.03f), Quaternion.identity, 0.008f);
        f.Rod(leg, new Vector3(-lx, 0.16f, 0f), new Vector3(lx, 0.16f, 0f), 0.018f, 0.018f);
        f.Build(t);
        Solid(t, new Vector3(0f, (h - 0.02f) * 0.5f, 0f), new Vector3(w, h - 0.02f, d));
        return t;
    }

    static void Cloth(Forge f, Material m, Vector3 c, float w, float l, float drop, float fold)
    {
        const int nu = 28, nv = 36;
        f.Grid(m, nu, nv, (i, j) =>
        {
            float u = i / (float)nu * 2f - 1f, v = j / (float)nv * 2f - 1f;
            float side = Mathf.Max(0f, Mathf.Abs(u) - 0.8f) / 0.2f, end = Mathf.Max(0f, Mathf.Abs(v) - 0.92f) / 0.08f;
            float wr = (Mathf.PerlinNoise(u * 3.3f + c.x, v * 5.1f + c.z) - 0.5f) * fold + Mathf.Sin(v * 17f + u * 6f) * fold * 0.18f;
            float x = u * w * 0.5f * (1f - side * 0.04f);
            float y = wr * (1f - side * 0.6f) - side * side * drop - end * end * drop * 0.5f;
            return c + new Vector3(x + side * Mathf.Sin(v * 23f) * 0.012f, y, v * l * 0.5f);
        }, (i, j) => new Vector2(i / (float)nu * w, j / (float)nv * l), c + Y(-2f), 1f);
    }

    static void Pillow(Forge f, Material m, Vector3 c, float w, float h, float l)
    {
        const int nu = 20, nv = 14;
        foreach (float s in new[] { 1f, -0.45f })
            f.Grid(m, nu, nv, (i, j) =>
            {
                float u = i / (float)nu * 2f - 1f, v = j / (float)nv * 2f - 1f;
                float puff = Mathf.Pow(Mathf.Max(0f, (1f - u * u * u * u) * (1f - v * v * v * v)), 0.45f);
                float dent = 1f - 0.35f * Mathf.Exp(-(u * u * 5f + v * v * 3f));
                return c + new Vector3(u * w * 0.5f * (1f - 0.08f * v * v), s * h * puff * (s > 0f ? dent : 1f), v * l * 0.5f * (1f - 0.08f * u * u));
            }, (i, j) => new Vector2(i * 0.04f, j * 0.04f), c, 1.1f);
    }

    static void Bed(Transform p, Vector3 floor, float yaw, float w, float l, float head)
    {
        var t = At("Bed", p, floor, yaw);
        var f = NewForge();
        Material wood = Grain(mWoodDark), pale = Grain(mWoodMid);
        foreach (float x in new[] { -w * 0.5f, w * 0.5f })
        {
            foreach (float z in new[] { -l * 0.5f, l * 0.5f })
            {
                float hh = z * head > 0f ? 0.95f : 0.62f;
                TurnedLeg(f, wood, new Vector3(x, 0f, z), hh, 0.045f);
                f.Ball(wood, new Vector3(x, hh + 0.04f, z), Vector3.one * 0.048f, 14);
            }
            f.Box(wood, new Vector3(x, 0.3f, 0f), new Vector3(0.05f, 0.16f, l - 0.06f), Quaternion.identity);
        }
        foreach (float z in new[] { -l * 0.5f, l * 0.5f })
        {
            float hh = z * head > 0f ? 0.85f : 0.52f;
            f.Box(pale, new Vector3(0f, hh, z), new Vector3(w - 0.07f, 0.09f, 0.04f), Quaternion.identity);
            f.Box(wood, new Vector3(0f, 0.3f, z), new Vector3(w - 0.07f, 0.14f, 0.04f), Quaternion.identity);
            for (int i = 1; i < 6; i++) f.Rod(wood, new Vector3(-w * 0.5f + i * w / 6f, 0.36f, z), new Vector3(-w * 0.5f + i * w / 6f, hh - 0.04f, z), 0.016f, 0.012f);
        }
        f.Box(mBone, new Vector3(0f, 0.43f, 0f), new Vector3(w - 0.07f, 0.15f, l - 0.07f), Quaternion.identity, 0.06f, 0.006f);
        Cloth(f, mBlanket, new Vector3(0f, 0.53f, -head * l * 0.13f), w + 0.05f, l * 0.7f, 0.2f, 0.055f);
        f.Box(mBone, new Vector3(0f, 0.545f, head * l * 0.2f), new Vector3(w, 0.04f, 0.14f), Quaternion.identity, 0.02f, 0.008f);
        Pillow(f, mBone, new Vector3(0f, 0.55f, head * l * 0.36f), w * 0.66f, 0.09f, 0.34f);
        f.Build(t);
        Solid(t, new Vector3(0f, 0.27f, 0f), new Vector3(w + 0.08f, 0.54f, l + 0.06f));
    }

    static void Crate(Transform p, Vector3 centre, Vector3 s, float yaw, bool solid)
    {
        var t = At("Crate", p, centre, yaw);
        var f = NewForge();
        Material board = Grain(mWoodMid), frame = Grain(mWoodDark);
        f.Box(frame, Vector3.zero, s * 0.9f, Quaternion.identity);
        for (int face = 0; face < 6; face++)
        {
            Quaternion q = face < 4 ? Quaternion.Euler(0f, face * 90f, 0f) : Quaternion.Euler(face == 4 ? -90f : 90f, 0f, 0f);
            float w = face < 4 ? (face % 2 == 0 ? s.x : s.z) : s.x;
            float h = face < 4 ? s.y : s.z;
            float d = face < 4 ? (face % 2 == 0 ? s.z : s.x) : s.y;
            Vector3 n = q * Vector3.forward * (d * 0.5f - 0.025f);
            int rows = Mathf.Max(3, Mathf.RoundToInt(h / 0.14f));
            for (int i = 0; i < rows; i++)
                f.Box(board, n + q * new Vector3(0f, -h * 0.5f + (i + 0.5f) * h / rows, 0f), new Vector3(w - 0.02f, h / rows - 0.008f, 0.025f), q, 0.006f);
            Vector3 o = n + q * new Vector3(0f, 0f, 0.022f);
            foreach (float k in new[] { -1f, 1f })
            {
                f.Box(frame, o + q * new Vector3(k * (w * 0.5f - 0.035f), 0f, 0f), new Vector3(0.065f, h, 0.026f), q, 0.008f);
                f.Box(frame, o + q * new Vector3(0f, k * (h * 0.5f - 0.035f), 0f), new Vector3(w - 0.13f, 0.065f, 0.026f), q, 0.008f);
                foreach (float e in new[] { -1f, 1f }) f.Ball(mRust, o + q * new Vector3(k * (w * 0.5f - 0.035f), e * (h * 0.5f - 0.035f), 0.015f), Vector3.one * 0.009f, 8);
            }
            if (face < 4)
                f.Box(frame, o, new Vector3(Mathf.Sqrt((w - 0.13f) * (w - 0.13f) + (h - 0.13f) * (h - 0.13f)) - 0.04f, 0.055f, 0.018f), q * Quaternion.Euler(0f, 0f, Mathf.Atan2(h - 0.13f, w - 0.13f) * Mathf.Rad2Deg), 0.006f);
        }
        f.Build(t);
        if (solid) Solid(t, Vector3.zero, s);
    }

    static void Cabinet(Transform p, Vector3 floor, float yaw, float w, float h, float d)
    {
        var t = At("Cabinet", p, floor, yaw);
        var f = NewForge();
        Material a = Grain(mWoodDark), b = Grain(mWoodMid);
        foreach (float x in new[] { -w * 0.5f + 0.025f, w * 0.5f - 0.025f }) f.Box(a, new Vector3(x, h * 0.5f, 0f), new Vector3(0.05f, h, d), Quaternion.identity);
        f.Box(a, new Vector3(0f, h * 0.5f, d * 0.5f - 0.015f), new Vector3(w - 0.08f, h - 0.04f, 0.025f), Quaternion.identity);
        foreach (float y in new[] { 0.09f, h * 0.45f, h * 0.72f, h - 0.04f }) f.Box(b, new Vector3(0f, y, 0f), new Vector3(w - 0.07f, 0.035f, d - 0.02f), Quaternion.identity);
        f.Box(b, new Vector3(0f, h + 0.02f, -0.01f), new Vector3(w + 0.09f, 0.055f, d + 0.06f), Quaternion.identity, 0.022f);
        foreach (float k in new[] { -1f, 1f })
        {
            float x = k * w * 0.245f, z = -d * 0.5f;
            f.Box(b, new Vector3(x, h * 0.27f, z), new Vector3(w * 0.47f, h * 0.34f, 0.025f), Quaternion.identity);
            f.Box(a, new Vector3(x, h * 0.27f, z - 0.018f), new Vector3(w * 0.34f, h * 0.24f, 0.016f), Quaternion.identity, 0.008f);
            f.Lathe(mBrass, new Vector3(k * 0.045f, h * 0.29f, z - 0.02f), Quaternion.Euler(-90f, 0f, 0f), 12, P2(0.008f, 0f), P2(0.008f, 0.02f), P2(0.022f, 0.028f), P2(0.018f, 0.043f), P2(0f, 0.047f));
        }
        for (float x = -w * 0.38f; x < w * 0.36f; x += 0.075f)
        {
            float bh = f.Rnd(0.18f, 0.3f);
            f.Box(f.Rnd(0f, 1f) < 0.5f ? mBlanket : mCloth, new Vector3(x, h * 0.45f + 0.02f + bh * 0.5f, 0f), new Vector3(0.05f, bh, d * 0.55f), Quaternion.Euler(0f, 0f, f.Rnd(-6f, 6f)), 0.012f);
        }
        for (float x = -w * 0.3f; x < w * 0.34f; x += 0.24f)
            f.Lathe(mTin, new Vector3(x, h * 0.72f + 0.02f, 0f), Quaternion.identity, 16, P2(0f, 0f), P2(0.06f, 0f), P2(0.075f, 0.05f), P2(0.075f, 0.11f), P2(0.045f, 0.15f), P2(0.05f, 0.17f), P2(0f, 0.17f));
        f.Build(t);
        Solid(t, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d));
    }

    static void Stove(Transform p, Vector3 floor, float pipe)
    {
        var t = At("Stove", p, floor, 0f);
        var f = NewForge();
        f.Lathe(mIron, Y(0.14f), Quaternion.identity, 28,
            P2(0f, 0f), P2(0.25f, 0f), P2(0.29f, 0.05f), P2(0.25f, 0.09f), P2(0.28f, 0.14f), P2(0.31f, 0.36f), P2(0.29f, 0.58f),
            P2(0.24f, 0.66f), P2(0.31f, 0.69f), P2(0.31f, 0.73f), P2(0.1f, 0.76f), P2(0f, 0.76f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 90f + 45f, 0f);
            f.Path(mIron, new[] { q * new Vector3(0f, 0.2f, 0.2f), q * new Vector3(0f, 0.1f, 0.27f), q * new Vector3(0f, 0.015f, 0.31f) }, new[] { 0.035f, 0.022f, 0.032f }, 8);
        }
        for (int i = 0; i < 4; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 90f, 0f);
            f.Box(mRust, q * new Vector3(0f, 0.48f, 0.3f), new Vector3(0.22f, 0.2f, 0.035f), q, 0.015f);
            for (int k = -2; k <= 2; k++) f.Rod(mBlack, q * new Vector3(k * 0.036f, 0.42f, 0.322f), q * new Vector3(k * 0.036f, 0.54f, 0.322f), 0.008f, 0.008f, 6);
            f.Ball(mBrass, q * new Vector3(0.085f, 0.57f, 0.32f), Vector3.one * 0.017f, 10);
        }
        foreach (float y in new[] { 0.3f, 0.78f }) f.Ring(mRust, Y(y), Quaternion.identity, 0.295f, 0.012f);
        f.Rod(mIron, Y(0.88f), Y(pipe), 0.075f, 0.075f, 16);
        for (float y = 1.05f; y < pipe; y += 0.45f) f.Ring(mRust, Y(y), Quaternion.identity, 0.078f, 0.012f);
        f.Build(t);
        Solid(t, Y(0.45f), new Vector3(0.62f, 0.9f, 0.62f), "stone");
    }

    static void Ladder(Transform p, Vector3 foot, float height, float width)
    {
        var t = At("Ladder", p, foot, 0f);
        var f = NewForge();
        Material rail = Grain(mWoodMid), rung = Grain(mWoodPale);
        foreach (float k in new[] { -0.5f, 0.5f })
            f.Box(rail, new Vector3(k * width, height * 0.5f, 0f), new Vector3(0.055f, height, 0.085f), Quaternion.identity, 0.022f);
        for (float y = 0.3f; y < height - 0.1f; y += 0.32f)
        {
            f.Path(rung, new[] { new Vector3(-width * 0.54f, y, 0f), new Vector3(0f, y - 0.006f, 0f), new Vector3(width * 0.54f, y, 0f) }, new[] { 0.022f, 0.028f, 0.022f }, 10);
            foreach (float k in new[] { -0.5f, 0.5f })
            {
                f.Ring(mRope, new Vector3(k * width - Mathf.Sign(k) * 0.04f, y, 0f), Quaternion.Euler(0f, 0f, 90f), 0.028f, 0.006f, 12);
                f.Ball(mIron, new Vector3(k * width, y, -0.045f), Vector3.one * 0.011f, 8);
            }
        }
        f.Build(t);
    }

    static void Pew(Transform p, Vector3 floor, float yaw, float w)
    {
        var t = At("Pew", p, floor, yaw);
        var f = NewForge();
        Material a = Grain(mWoodMid), b = Grain(mWoodDark);
        foreach (float z in new[] { -0.14f, 0f, 0.14f }) f.Box(a, new Vector3(0f, 0.45f, z), new Vector3(w, 0.05f, 0.135f), Quaternion.identity);
        for (int i = 0; i < 3; i++) f.Box(a, new Vector3(0f, 0.63f + i * 0.14f, -0.23f - i * 0.022f), new Vector3(w - 0.08f, 0.12f, 0.035f), Quaternion.Euler(-9f, 0f, 0f));
        foreach (float x in new[] { -w * 0.5f + 0.04f, 0f, w * 0.5f - 0.04f })
        {
            f.Box(b, new Vector3(x, 0.22f, 0.02f), new Vector3(0.06f, 0.42f, 0.4f), Quaternion.identity, 0.025f);
            f.Path(b, new[] { new Vector3(x, 0.02f, -0.21f), new Vector3(x, 0.45f, -0.2f), new Vector3(x, 0.99f, -0.29f) }, new[] { 0.035f, 0.033f, 0.025f }, 10);
            f.Ball(b, new Vector3(x, 1.02f, -0.295f), new Vector3(0.042f, 0.052f, 0.042f), 12);
        }
        f.Build(t);
        Solid(t, new Vector3(0f, 0.25f, 0f), new Vector3(w, 0.5f, 0.46f));
    }

    static void Plate(Transform p, Vector3 pos)
    {
        var t = At("Plate", p, pos, 0f);
        var f = NewForge();
        f.Lathe(mBone, Vector3.zero, Quaternion.identity, 32, P2(0f, 0.006f), P2(0.07f, 0.006f), P2(0.092f, 0.014f), P2(0.118f, 0.024f), P2(0.122f, 0.02f), P2(0.09f, 0.002f), P2(0.055f, 0f), P2(0f, 0f));
        f.Ring(mTin, Y(0.021f), Quaternion.identity, 0.108f, 0.0022f, 32);
        f.Rod(mTin, new Vector3(0.15f, 0.005f, -0.09f), new Vector3(0.15f, 0.005f, 0.06f), 0.005f, 0.004f);
        for (int i = -1; i <= 1; i++) f.Rod(mTin, new Vector3(0.15f, 0.005f, 0.06f), new Vector3(0.15f + i * 0.012f, 0.005f, 0.11f), 0.0035f, 0.0015f, 6);
        f.Build(t);
    }

    static void Well(Transform p, Vector3 floor)
    {
        var t = At("Well", p, floor, 0f);
        var f = NewForge();
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f + (row % 2) * 11.25f;
                Quaternion q = Quaternion.Euler(0f, a, 0f);
                f.Box(row % 2 == 0 ? mStone : mStoneDark, q * new Vector3(0f, 0.09f + row * 0.17f, 0.9f), new Vector3(0.37f, 0.162f, 0.24f), q, 0.045f, 0.016f);
            }
        for (int i = 0; i < 14; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 360f / 14f, 0f);
            f.Box(mStone, q * new Vector3(0f, 0.91f, 0.9f), new Vector3(0.43f, 0.1f, 0.36f), q, 0.035f, 0.012f);
        }
        f.Lathe(mBlack, Y(0.55f), Quaternion.identity, 32, P2(0.8f, 0f), P2(0f, 0f));
        Material wood = Grain(mWoodDark);
        foreach (float x in new[] { -0.95f, 0.95f })
        {
            f.Box(wood, new Vector3(x, 1.65f, 0f), new Vector3(0.13f, 1.5f, 0.15f), Quaternion.identity, 0.03f);
            f.Rod(wood, new Vector3(x, 1.9f, 0f), new Vector3(x * 0.68f, 2.34f, 0f), 0.038f, 0.038f);
        }
        f.Box(wood, Y(2.42f), new Vector3(2.25f, 0.13f, 0.17f), Quaternion.identity, 0.03f);
        foreach (float s in new[] { -1f, 1f })
            for (float x = -1.1f; x < 1.1f; x += 0.22f)
                f.Box(Grain(mWoodMid), new Vector3(x + 0.11f, 2.72f, s * 0.29f), new Vector3(0.21f, 0.035f, 0.66f), Quaternion.Euler(s * 30f, 0f, 0f), 0.01f);
        f.Lathe(wood, Y(2.05f), Quaternion.Euler(0f, 0f, 90f), 16, P2(0f, -0.88f), P2(0.07f, -0.88f), P2(0.07f, -0.3f), P2(0.1f, -0.22f), P2(0.1f, 0.22f), P2(0.07f, 0.3f), P2(0.07f, 0.88f), P2(0f, 0.88f));
        for (float x = -0.2f; x < 0.2f; x += 0.032f) f.Ring(mRope, new Vector3(x, 2.05f, 0f), Quaternion.Euler(0f, 0f, 90f), 0.112f, 0.016f, 16);
        f.Path(mIron, new[] { new Vector3(0.98f, 2.05f, 0f), new Vector3(1.15f, 2.05f, 0f), new Vector3(1.15f, 1.82f, 0f), new Vector3(1.3f, 1.82f, 0f) }, new[] { 0.022f }, 8);
        f.Rod(mRope, new Vector3(0f, 1.95f, 0.1f), new Vector3(0f, 1.52f, 0.1f), 0.014f, 0.014f, 8);
        f.Lathe(wood, new Vector3(0f, 1.12f, 0.1f), Quaternion.identity, 20, P2(0f, 0f), P2(0.12f, 0f), P2(0.155f, 0.26f), P2(0.135f, 0.26f), P2(0.11f, 0.05f), P2(0f, 0.05f));
        foreach (float y in new[] { 1.17f, 1.34f }) f.Ring(mRust, new Vector3(0f, y, 0.1f), Quaternion.identity, y < 1.25f ? 0.13f : 0.152f, 0.01f);
        f.Path(mIron, new[] { new Vector3(-0.14f, 1.36f, 0.1f), new Vector3(-0.07f, 1.5f, 0.1f), new Vector3(0f, 1.53f, 0.1f), new Vector3(0.07f, 1.5f, 0.1f), new Vector3(0.14f, 1.36f, 0.1f) }, new[] { 0.008f }, 8);
        f.Build(t);
        for (int i = 0; i < 4; i++)
        {
            var s = Grp("Rim", t);
            s.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
            Solid(s, Y(0.48f), new Vector3(2.02f, 0.96f, 0.84f), "stone");
        }
    }

    static Transform Boat(Transform p, Vector3 pos, float yaw, float roll)
    {
        var b = Grp("Boat", p);
        b.position = pos; b.rotation = Quaternion.Euler(0f, yaw, roll);
        var f = NewForge();
        Material hull = Grain(mWoodDark), trim = Grain(mWoodPale), seat = Grain(mWoodMid);
        System.Func<float, float, float, Vector3> S = (u, v, inset) =>
        {
            float z = -1.65f + u * 4.1f;
            float beam = u < 0.45f ? Mathf.Lerp(0.55f, 0.8f, Mathf.Sin(u / 0.45f * Mathf.PI * 0.5f)) : 0.8f * Mathf.Cos((u - 0.45f) / 0.55f * Mathf.PI * 0.485f);
            float sheer = 0.7f + 0.28f * (u - 0.4f) * (u - 0.4f);
            float a = v * Mathf.PI * 0.5f;
            return new Vector3(Mathf.Sign(a) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 0.8f) * Mathf.Max(0.02f, beam - inset), 0.1f + inset + (1f - Mathf.Cos(a)) * (sheer - 0.1f - inset), z);
        };
        for (int strake = 0; strake < 12; strake++)
        {
            float v0 = -1f + strake / 6f, v1 = v0 + 0.175f;
            foreach (float inset in new[] { 0f, 0.035f })
                f.Grid(hull, 30, 3, (i, j) => S(i / 30f, Mathf.Lerp(v0, v1, j / 3f), inset + (inset == 0f ? (1f - j / 3f) * 0.014f : 0f)),
                    (i, j) => new Vector2(i * 0.14f, j * 0.04f + strake), new Vector3(0f, inset == 0f ? 0.6f : -3f, 0.3f), 0.85f + (strake % 3) * 0.1f);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            var rail = new Vector3[21];
            for (int i = 0; i <= 20; i++) rail[i] = S(i / 20f, side, 0.01f);
            f.Path(trim, rail, new[] { 0.035f }, 8);
            for (int i = 2; i < 18; i += 3)
            {
                var rib = new Vector3[7];
                for (int k = 0; k <= 6; k++) rib[k] = S(i / 20f, side * k / 6f, 0.055f);
                f.Path(seat, rib, new[] { 0.025f }, 8);
            }
            f.Ring(mIron, S(0.45f, side, 0.01f) + Y(0.06f), Quaternion.Euler(0f, 0f, 90f), 0.045f, 0.012f, 14);
            f.Path(trim, new[] { new Vector3(side * 0.45f, 0.52f, -0.9f), new Vector3(side * 0.4f, 0.54f, 1.0f) }, new[] { 0.022f }, 10);
            f.Box(trim, new Vector3(side * 0.39f, 0.54f, 1.2f), new Vector3(0.13f, 0.025f, 0.48f), Quaternion.Euler(0f, side * -3f, 0f), 0.012f);
        }
        foreach (float u in new[] { 0.22f, 0.48f, 0.72f })
        {
            Vector3 l = S(u, -0.72f, 0.04f), r = S(u, 0.72f, 0.04f);
            f.Box(seat, new Vector3(0f, l.y, l.z), new Vector3(r.x - l.x, 0.05f, 0.24f), Quaternion.identity);
        }
        for (int i = 0; i <= 6; i++)
        {
            float x = Mathf.Lerp(-0.5f, 0.5f, i / 6f);
            f.Box(hull, new Vector3(x, 0.38f - x * x * 0.12f, -1.65f), new Vector3(0.162f, 0.56f - x * x * 0.7f, 0.06f), Quaternion.identity);
        }
        f.Path(trim, new[] { S(0.9f, 0f, 0f), S(1f, 0f, 0f) + Y(0.25f), S(1f, 0f, 0f) + Y(0.78f) }, new[] { 0.045f, 0.05f, 0.038f }, 10);
        f.Build(b);
        return b;
    }

    static void CandleModel(Transform g, Vector3 pos)
    {
        var t = At("CandleModel", g, pos, 0f);
        var f = NewForge();
        f.Lathe(mIron, Vector3.zero, Quaternion.identity, 24,
            P2(0f, 0f), P2(0.19f, 0f), P2(0.19f, 0.025f), P2(0.1f, 0.05f), P2(0.04f, 0.09f), P2(0.024f, 0.18f), P2(0.05f, 0.23f), P2(0.022f, 0.28f),
            P2(0.019f, 0.55f), P2(0.042f, 0.6f), P2(0.019f, 0.65f), P2(0.024f, 0.9f), P2(0.05f, 0.93f), P2(0f, 0.93f));
        f.Lathe(mBrass, Y(0.93f), Quaternion.identity, 28, P2(0f, 0f), P2(0.04f, 0f), P2(0.11f, 0.025f), P2(0.115f, 0.045f), P2(0.095f, 0.035f), P2(0.04f, 0.028f), P2(0f, 0.028f));
        f.Lathe(mBone, Y(0.955f), Quaternion.identity, 18, P2(0f, 0f), P2(0.034f, 0f), P2(0.029f, 0.02f), P2(0.028f, 0.17f), P2(0.022f, 0.19f), P2(0f, 0.182f));
        for (int i = 0; i < 5; i++)
        {
            Quaternion q = Quaternion.Euler(0f, f.Rnd(0f, 360f), 0f);
            f.Path(mBone, new[] { Y(1.135f) + q * new Vector3(0f, 0f, 0.027f), Y(f.Rnd(1.04f, 1.09f)) + q * new Vector3(0f, 0f, 0.031f) }, new[] { 0.004f, 0.007f }, 6);
        }
        f.Rod(mBlack, Y(1.135f), Y(1.16f), 0.003f, 0.002f, 5);
        for (int i = 0; i < 3; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 120f, 0f);
            f.Path(mIron, new[] { q * new Vector3(0f, 0.22f, 0.03f), q * new Vector3(0f, 0.09f, 0.11f), q * new Vector3(0f, 0.04f, 0.18f) }, new[] { 0.012f, 0.014f, 0.02f }, 8);
        }
        f.Build(t);
    }

    static void DollModel(Transform doll)
    {
        var f = NewForge();
        Material skin = Surfaces.Cloth(new Color(0.74f, 0.7f, 0.64f));
        Material dress = Surfaces.Cloth(new Color(0.34f, 0.3f, 0.25f));
        Material hair = Surfaces.Cloth(new Color(0.05f, 0.035f, 0.025f));
        Material lip = Surfaces.Cloth(new Color(0.24f, 0.05f, 0.045f));
        f.Lathe(dress, Vector3.zero, Quaternion.identity, 28, P2(0f, 0f), P2(0.145f, 0f), P2(0.112f, 0.05f), P2(0.064f, 0.15f), P2(0.052f, 0.2f), P2(0.066f, 0.27f), P2(0.056f, 0.31f), P2(0.022f, 0.325f), P2(0f, 0.325f));
        for (int i = 0; i < 26; i++)
        {
            float a = i * Mathf.PI * 2f / 26f;
            Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            f.Path(dress, new[] { d * 0.132f + Y(0.022f), d * f.Rnd(0.15f, 0.185f) + Y(f.Rnd(-0.012f, 0.008f)) }, new[] { 0.017f, 0.002f }, 5);
        }
        f.Ring(mRope, Y(0.195f), Quaternion.identity, 0.054f, 0.006f, 24);
        for (int i = 0; i < 4; i++) f.Ball(mBlack, new Vector3(0f, 0.215f + i * 0.027f, 0.054f + i * 0.0035f), new Vector3(0.006f, 0.006f, 0.004f), 8);
        f.Ball(skin, Y(0.335f), new Vector3(0.022f, 0.03f, 0.022f), 12);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 shoulder = new Vector3(s * 0.062f, 0.285f, 0f), elbow = new Vector3(s * 0.112f, 0.19f, 0.01f), wrist = new Vector3(s * 0.118f, 0.1f, 0.07f);
            f.Path(dress, new[] { shoulder, elbow }, new[] { 0.028f, 0.019f }, 10);
            f.Ball(skin, elbow, new Vector3(0.016f, 0.016f, 0.016f), 10);
            f.Path(skin, new[] { elbow, wrist }, new[] { 0.013f, 0.008f }, 8);
            f.Ball(skin, wrist, new Vector3(0.014f, 0.012f, 0.014f), 10);
            for (int k = 0; k < 4; k++)
            {
                float x = s * (-0.012f + k * 0.008f);
                f.Path(skin, new[] { wrist + new Vector3(x, -0.004f, 0.006f), wrist + new Vector3(x * 1.4f, -0.022f, 0.022f), wrist + new Vector3(x * 1.6f, -0.046f, 0.024f) }, new[] { 0.0045f, 0.0035f, 0.0015f }, 5);
            }
            Vector3 knee = new Vector3(s * 0.05f, 0.028f, 0.15f), ankle = new Vector3(s * 0.062f, -0.075f, 0.185f);
            f.Path(skin, new[] { new Vector3(s * 0.042f, 0.028f, 0.07f), knee }, new[] { 0.022f, 0.016f }, 10);
            f.Ball(skin, knee, new Vector3(0.019f, 0.019f, 0.019f), 10);
            f.Path(skin, new[] { knee, ankle }, new[] { 0.015f, 0.009f }, 10);
            f.Ball(mBlack, ankle + new Vector3(0f, -0.012f, 0.012f), new Vector3(0.018f, 0.016f, 0.03f), 12);
        }
        f.Build(doll);

        var head = Grp("Head", doll);
        head.localPosition = new Vector3(0f, 0.428f, 0.004f);
        head.localRotation = Quaternion.Euler(7f, 0f, -17f);
        var h = NewForge();
        h.Ball(skin, Vector3.zero, new Vector3(0.09f, 0.102f, 0.082f), 40);
        h.Ball(mBlack, DollFace(-0.033f, 0.012f, -0.004f), new Vector3(0.024f, 0.022f, 0.009f), 18);
        h.Ball(mBone, DollFace(0.033f, 0.012f, -0.003f), new Vector3(0.022f, 0.017f, 0.008f), 18);
        h.Ball(mBlack, DollFace(0.031f, 0.011f, 0.0045f), new Vector3(0.0065f, 0.0065f, 0.003f), 10);
        h.Ball(mBone, DollFace(0.029f, 0.014f, 0.0078f), new Vector3(0.0018f, 0.0018f, 0.001f), 6);
        h.Path(mBlack, new[] { DollFace(0.009f, 0.018f, 0.007f), DollFace(0.032f, 0.031f, 0.005f), DollFace(0.056f, 0.017f, 0.003f) }, new[] { 0.002f, 0.0035f, 0.0015f }, 6);
        for (int k = 0; k < 5; k++)
        {
            float x = 0.016f + k * 0.009f;
            h.Path(mBlack, new[] { DollFace(x, 0.029f, 0.006f), DollFace(x + 0.004f, 0.043f, 0.004f) }, new[] { 0.0012f, 0.0004f }, 4);
        }
        h.Ball(skin, DollFace(0f, -0.012f, 0f), new Vector3(0.007f, 0.01f, 0.008f), 10);
        var mouth = new Vector3[9];
        for (int i = 0; i < 9; i++)
        {
            float x = -0.042f + i * 0.0105f;
            mouth[i] = DollFace(x, -0.043f + x * x * 9f, 0.002f);
        }
        h.Path(lip, mouth, new[] { 0.0028f }, 6);
        for (int i = 1; i < 8; i++)
        {
            float x = -0.042f + i * 0.0105f, y = -0.043f + x * x * 9f;
            h.Path(mBlack, new[] { DollFace(x - 0.002f, y + 0.008f, 0.003f), DollFace(x + 0.002f, y - 0.008f, 0.003f) }, new[] { 0.0011f }, 4);
        }
        DollCrack(h, new[] { -0.012f, 0.082f, -0.022f, 0.062f, -0.012f, 0.048f, -0.03f, 0.033f });
        DollCrack(h, new[] { -0.034f, -0.009f, -0.046f, -0.025f, -0.04f, -0.037f, -0.055f, -0.052f });
        DollCrack(h, new[] { -0.052f, 0.014f, -0.066f, 0.022f, -0.073f, 0.01f });
        DollCrack(h, new[] { -0.022f, 0.062f, -0.04f, 0.064f });
        h.Ball(hair, new Vector3(0f, 0.022f, -0.022f), new Vector3(0.097f, 0.094f, 0.077f), 28);
        for (int i = 0; i < 44; i++)
        {
            float a = Mathf.Lerp(62f, 298f, i / 43f) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            h.Path(hair, new[] { d * 0.02f + Y(0.105f), d * 0.096f + Y(f.Rnd(0.035f, 0.065f)), d * f.Rnd(0.095f, 0.112f) + Y(f.Rnd(-0.05f, -0.01f)), d * f.Rnd(0.085f, 0.13f) + Y(f.Rnd(-0.18f, -0.1f)) }, new[] { 0.006f, 0.005f, 0.0035f, 0.001f }, 5);
        }
        for (int i = 0; i < 4; i++)
        {
            float x = f.Rnd(-0.07f, -0.02f) + (i > 1 ? 0.085f : 0f);
            h.Path(hair, new[] { new Vector3(x * 0.3f, 0.105f, 0.02f), DollFace(x, 0.062f, 0.012f), DollFace(x * 1.15f, 0.01f, 0.016f), DollFace(x * 1.2f, -0.06f, 0.014f) }, new[] { 0.0022f, 0.0018f, 0.0012f, 0.0005f }, 4);
        }
        h.Build(head);
    }

    static Vector3 DollFace(float x, float y, float lift)
    {
        float u = x / 0.09f, v = y / 0.102f;
        return new Vector3(x, y, 0.082f * Mathf.Sqrt(Mathf.Max(0.04f, 1f - u * u - v * v)) + lift);
    }

    static void DollCrack(Forge h, float[] xy)
    {
        var pts = new Vector3[xy.Length / 2];
        var radii = new float[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            pts[i] = DollFace(xy[i * 2], xy[i * 2 + 1], 0.0008f);
            radii[i] = Mathf.Lerp(0.0016f, 0.0004f, i / (pts.Length - 1f));
        }
        h.Path(mBlack, pts, radii, 4);
    }

    static void HorseModel(Transform h)
    {
        var f = NewForge();
        Material wood = Grain(mWoodPale), dark = Grain(mWoodDark);
        foreach (float x in new[] { -0.16f, 0.16f })
        {
            var run = new Vector3[13];
            for (int i = 0; i <= 12; i++) { float z = -0.55f + i * 1.1f / 12f; run[i] = new Vector3(x, z * z * 0.42f, z); }
            f.Path(dark, run, new[] { 0.028f }, 10);
            foreach (float z in new[] { -0.24f, 0.24f })
                f.Path(wood, new[] { new Vector3(x * 0.55f, 0.43f, z), new Vector3(x * 0.82f, 0.24f, z * 1.22f), new Vector3(x, z * z * 0.6f + 0.035f, z * 1.12f) }, new[] { 0.055f, 0.032f, 0.026f }, 12);
        }
        foreach (float z in new[] { -0.38f, 0.38f }) f.Rod(dark, new Vector3(-0.16f, 0.07f, z), new Vector3(0.16f, 0.07f, z), 0.018f, 0.018f);
        f.Path(wood, new[] { new Vector3(0f, 0.47f, -0.34f), new Vector3(0f, 0.47f, -0.22f), new Vector3(0f, 0.44f, 0f), new Vector3(0f, 0.47f, 0.22f), new Vector3(0f, 0.5f, 0.31f) }, new[] { 0.07f, 0.14f, 0.12f, 0.135f, 0.07f }, 24);
        f.Path(wood, new[] { new Vector3(0f, 0.5f, 0.24f), new Vector3(0f, 0.68f, 0.36f), new Vector3(0f, 0.82f, 0.4f) }, new[] { 0.095f, 0.065f, 0.052f }, 18);
        f.Path(wood, new[] { new Vector3(0f, 0.85f, 0.37f), new Vector3(0f, 0.82f, 0.47f), new Vector3(0f, 0.72f, 0.58f), new Vector3(0f, 0.69f, 0.61f) }, new[] { 0.05f, 0.064f, 0.04f, 0.032f }, 18);
        foreach (float s in new[] { -1f, 1f })
        {
            f.Path(wood, new[] { new Vector3(s * 0.035f, 0.86f, 0.4f), new Vector3(s * 0.052f, 0.95f, 0.39f) }, new[] { 0.022f, 0.002f }, 8);
            f.Ball(mBlack, new Vector3(s * 0.058f, 0.825f, 0.47f), Vector3.one * 0.012f, 10);
            f.Ball(mBlack, new Vector3(s * 0.022f, 0.7f, 0.625f), Vector3.one * 0.007f, 8);
            f.Path(mRope, new[] { new Vector3(s * 0.052f, 0.73f, 0.55f), new Vector3(s * 0.11f, 0.63f, 0.36f), new Vector3(s * 0.08f, 0.61f, 0.08f) }, new[] { 0.007f }, 6);
        }
        for (int i = 0; i < 40; i++)
        {
            float u = i / 39f;
            Vector3 root = Vector3.Lerp(new Vector3(0f, 0.9f, 0.39f), new Vector3(0f, 0.6f, 0.21f), u);
            float x = (i % 2 == 0 ? 1f : -1f) * f.Rnd(0.04f, 0.1f);
            f.Path(mShroud, new[] { root, root + new Vector3(x * 0.8f, -0.02f, -0.05f), root + new Vector3(x, -f.Rnd(0.08f, 0.17f), -0.07f) }, new[] { 0.008f, 0.006f, 0.001f }, 5);
        }
        for (int i = 0; i < 24; i++)
            f.Path(mShroud, new[] { new Vector3(0f, 0.53f, -0.33f), new Vector3(f.Rnd(-0.05f, 0.05f), 0.48f, -0.45f), new Vector3(f.Rnd(-0.1f, 0.1f), f.Rnd(0.18f, 0.3f), f.Rnd(-0.55f, -0.45f)) }, new[] { 0.007f, 0.007f, 0.001f }, 5);
        f.Box(mBlanket, new Vector3(0f, 0.585f, -0.03f), new Vector3(0.21f, 0.05f, 0.24f), Quaternion.identity, 0.025f);
        foreach (float z in new[] { -0.15f, 0.09f }) f.Box(mShroud, new Vector3(0f, 0.615f, z), new Vector3(0.17f, 0.07f, 0.045f), Quaternion.identity, 0.022f);
        f.Build(h);
        Solid(h, new Vector3(0f, 0.4f, 0f), new Vector3(0.34f, 0.8f, 0.8f));
    }

    static void MannequinModel(Transform man, Material cloth)
    {
        var f = NewForge();
        f.Lathe(cloth, Y(0.82f), Quaternion.identity, 32,
            P2(0f, 0f), P2(0.17f, 0f), P2(0.18f, 0.08f), P2(0.12f, 0.24f), P2(0.17f, 0.42f), P2(0.185f, 0.52f), P2(0.15f, 0.58f), P2(0.055f, 0.63f), P2(0.048f, 0.68f), P2(0f, 0.68f));
        f.Lathe(Grain(mWoodDark), Y(1.5f), Quaternion.identity, 16, P2(0.052f, 0f), P2(0.058f, 0.02f), P2(0.02f, 0.045f), P2(0.035f, 0.07f), P2(0f, 0.09f));
        f.Lathe(Grain(mWoodDark), Vector3.zero, Quaternion.identity, 16, P2(0f, 0f), P2(0.025f, 0.12f), P2(0.04f, 0.3f), P2(0.02f, 0.5f), P2(0.028f, 0.84f), P2(0f, 0.84f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 120f, 0f);
            f.Path(Grain(mWoodDark), new[] { Y(0.22f), q * new Vector3(0f, 0.12f, 0.17f), q * new Vector3(0f, 0.015f, 0.31f) }, new[] { 0.028f, 0.024f, 0.02f }, 10);
        }
        foreach (float y in new[] { 1.06f, 1.34f }) f.Ring(mRope, Y(y), Quaternion.identity, y < 1.2f ? 0.123f : 0.183f, 0.006f, 32);
        f.Path(mShroud, new[] { new Vector3(0f, 0.84f, 0.175f), new Vector3(0f, 1.07f, 0.125f), new Vector3(0f, 1.34f, 0.19f), new Vector3(0f, 1.44f, 0.07f) }, new[] { 0.004f }, 6);
        for (int i = 0; i < 7; i++) f.Ball(mTin, new Vector3(f.Rnd(-0.1f, 0.1f), f.Rnd(1.15f, 1.33f), 0.172f), Vector3.one * 0.008f, 8);
        f.Build(man);
    }


    public static void CinematicRowboat(Transform parent)
    {
        var b = Boat(parent, Vector3.zero, 0f, 0f);
        b.localPosition = Vector3.zero;
        b.localRotation = Quaternion.identity;
    }

    static void KeyModel(Transform t)
    {
        var f = NewForge();
        Quaternion flat = Quaternion.identity;
        f.Ring(mBrass, new Vector3(0f, 0.012f, 0.025f), flat, 0.044f, 0.009f, 32);
        f.Ring(mBrass, new Vector3(0f, 0.012f, 0.025f), flat, 0.022f, 0.004f, 24);
        for (int i = 0; i < 4; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 90f + 45f, 0f);
            f.Rod(mBrass, new Vector3(0f, 0.012f, 0.025f) + q * new Vector3(0f, 0f, 0.022f), new Vector3(0f, 0.012f, 0.025f) + q * new Vector3(0f, 0f, 0.044f), 0.004f, 0.004f, 6);
        }
        f.Lathe(mBrass, new Vector3(0f, 0.012f, -0.018f), Quaternion.Euler(-90f, 0f, 0f), 16,
            P2(0f, 0f), P2(0.015f, 0f), P2(0.015f, 0.008f), P2(0.008f, 0.012f), P2(0.008f, 0.13f), P2(0.012f, 0.136f), P2(0.008f, 0.142f), P2(0.008f, 0.16f), P2(0f, 0.166f));
        foreach (var v in new[] { new Vector2(-0.165f, 0.04f), new Vector2(-0.145f, 0.026f), new Vector2(-0.122f, 0.034f) })
            f.Box(mBrass, new Vector3(v.y * 0.5f + 0.004f, 0.012f, v.x), new Vector3(v.y, 0.01f, 0.012f), flat, 0.003f);
        f.Build(t);
    }

    static void OilCanModel(Transform t)
    {
        var f = NewForge();
        Material red = Surfaces.Metal(new Color(0.40f, 0.10f, 0.07f), 0.3f);
        f.Lathe(red, Vector3.zero, Quaternion.identity, 32,
            P2(0f, 0f), P2(0.12f, 0f), P2(0.128f, 0.012f), P2(0.115f, 0.03f), P2(0.115f, 0.27f), P2(0.128f, 0.29f), P2(0.11f, 0.31f), P2(0.05f, 0.35f), P2(0.03f, 0.36f), P2(0f, 0.36f));
        foreach (float y in new[] { 0.1f, 0.2f }) f.Ring(red, Y(y), Quaternion.identity, 0.117f, 0.006f, 32);
        f.Lathe(mBrass, Y(0.355f), Quaternion.identity, 16, P2(0.028f, 0f), P2(0.028f, 0.03f), P2(0.02f, 0.036f), P2(0f, 0.036f));
        f.Path(mIron, new[] { new Vector3(0.09f, 0.3f, 0f), new Vector3(0.17f, 0.37f, 0f), new Vector3(0.2f, 0.45f, 0f) }, new[] { 0.022f, 0.015f, 0.01f }, 10);
        f.Path(mIron, new[] { new Vector3(-0.1f, 0.3f, 0f), new Vector3(-0.16f, 0.37f, 0f), new Vector3(-0.13f, 0.45f, 0f), new Vector3(-0.03f, 0.43f, 0f), new Vector3(0f, 0.38f, 0f) }, new[] { 0.012f }, 8);
        f.Build(t);
    }

    static void MantleModel(Transform t)
    {
        var f = NewForge();
        Material net = Surfaces.Cloth(new Color(0.55f, 0.5f, 0.42f));
        Cloth(f, mBlanket, Y(0.008f), 0.28f, 0.28f, 0.004f, 0.012f);
        f.Lathe(net, Y(0.012f), Quaternion.identity, 24, P2(0f, 0f), P2(0.045f, 0.004f), P2(0.068f, 0.035f), P2(0.065f, 0.075f), P2(0.025f, 0.108f), P2(0.038f, 0.128f), P2(0f, 0.12f));
        for (int i = 0; i < 12; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 30f, 0f);
            f.Path(mRope, new[] { Y(0.016f) + q * new Vector3(0f, 0f, 0.046f), Y(0.047f) + q * new Vector3(0f, 0f, 0.07f), Y(0.087f) + q * new Vector3(0f, 0f, 0.067f), Y(0.12f) + q * new Vector3(0f, 0f, 0.027f) }, new[] { 0.0022f }, 5);
        }
        f.Ring(mRope, Y(0.12f), Quaternion.identity, 0.028f, 0.006f, 18);
        f.Build(t);
    }

    static void CrankModel(Transform t)
    {
        var f = NewForge();
        f.Path(mIron, new[] { new Vector3(0f, 0.025f, -0.17f), new Vector3(0f, 0.025f, 0.15f), new Vector3(0f, 0.05f, 0.18f), new Vector3(0f, 0.15f, 0.18f) }, new[] { 0.022f }, 12);
        f.Lathe(mRust, new Vector3(0f, 0.025f, -0.2f), Quaternion.Euler(90f, 0f, 0f), 6, P2(0f, 0f), P2(0.042f, 0f), P2(0.042f, 0.055f), P2(0.024f, 0.06f), P2(0f, 0.06f));
        f.Lathe(Grain(mWoodDark), new Vector3(0f, 0.15f, 0.17f), Quaternion.Euler(-90f, 0f, 0f), 18, P2(0f, 0f), P2(0.022f, 0f), P2(0.034f, 0.03f), P2(0.028f, 0.11f), P2(0.032f, 0.13f), P2(0f, 0.14f));
        foreach (float z in new[] { 0.17f, 0.03f }) f.Ring(mBrass, new Vector3(0f, 0.15f, z), Quaternion.Euler(90f, 0f, 0f), 0.024f, 0.006f, 16);
        f.Build(t);
    }

    static void CrowbarModel(Transform t)
    {
        var f = NewForge();
        f.Path(mIron, new[] { new Vector3(0f, 0.012f, -0.43f), new Vector3(0f, 0.03f, -0.36f), new Vector3(0f, 0.03f, 0.3f), new Vector3(0f, 0.045f, 0.37f), new Vector3(0f, 0.085f, 0.415f), new Vector3(0f, 0.14f, 0.41f), new Vector3(0f, 0.16f, 0.37f) },
            new[] { 0.006f, 0.022f, 0.022f, 0.022f, 0.019f, 0.014f, 0.006f }, 6);
        for (float z = -0.3f; z < -0.1f; z += 0.022f) f.Ring(mRope, new Vector3(0f, 0.03f, z), Quaternion.Euler(90f, 0f, 0f), 0.023f, 0.006f, 12);
        f.Build(t);
    }

    static void LensModel(Transform t)
    {
        var f = NewForge();
        Quaternion q = Quaternion.identity;
        f.Lathe(mLens, Y(0.12f), q, 36, P2(0f, -0.045f), P2(0.08f, -0.035f), P2(0.15f, -0.015f), P2(0.195f, 0f), P2(0.15f, 0.015f), P2(0.08f, 0.035f), P2(0f, 0.045f));
        f.Ring(mBrass, Y(0.12f), q, 0.21f, 0.022f, 40);
        foreach (float r in new[] { 0.165f, 0.12f, 0.07f }) f.Ring(mLens, Y(0.12f + (0.2f - r) * 0.28f), q, r, 0.008f, 36);
        for (int i = 0; i < 8; i++)
        {
            Quaternion a = Quaternion.Euler(0f, i * 45f, 0f);
            f.Ball(mIron, Y(0.142f) + a * new Vector3(0f, 0f, 0.21f), Vector3.one * 0.011f, 8);
        }
        f.Build(t);
    }

    static void WeightModel(Transform t)
    {
        var f = NewForge();
        f.Lathe(mIron, Vector3.zero, Quaternion.identity, 28,
            P2(0f, 0f), P2(0.12f, 0f), P2(0.14f, 0.025f), P2(0.12f, 0.045f), P2(0.12f, 0.23f), P2(0.14f, 0.25f), P2(0.11f, 0.28f), P2(0.05f, 0.31f), P2(0.03f, 0.33f), P2(0f, 0.33f));
        f.Ring(mRust, Y(0.37f), Quaternion.Euler(90f, 0f, 0f), 0.045f, 0.013f, 24);
        foreach (float y in new[] { 0.09f, 0.19f }) f.Ring(mRust, Y(y), Quaternion.identity, 0.123f, 0.008f, 32);
        f.Build(t);
    }

    static void FlaskModel(Transform t)
    {
        var f = NewForge();
        f.Lathe(Surfaces.Glow(new Color(0.55f, 0.22f, 0.04f)), Vector3.zero, Quaternion.identity, 24,
            P2(0f, 0f), P2(0.04f, 0f), P2(0.052f, 0.015f), P2(0.052f, 0.12f), P2(0.042f, 0.15f), P2(0.017f, 0.175f), P2(0.016f, 0.21f), P2(0.022f, 0.217f), P2(0.018f, 0.225f), P2(0f, 0.225f));
        f.Lathe(Grain(mWoodPale), Y(0.222f), Quaternion.identity, 14, P2(0.015f, 0f), P2(0.02f, 0.032f), P2(0.014f, 0.038f), P2(0f, 0.038f));
        f.Lathe(mPaper, Y(0.045f), Quaternion.identity, 24, P2(0.0535f, 0f), P2(0.0535f, 0.055f));
        f.Ring(mRope, Y(0.195f), Quaternion.identity, 0.018f, 0.004f, 14);
        f.Build(t);
    }

    static void NoteModel(Transform t)
    {
        var f = NewForge();
        System.Func<float, float, float> lift = (u, v) => 0.002f + Mathf.Pow(Mathf.Abs(u * v), 3f) * 0.014f + (Mathf.PerlinNoise(u * 3f + t.position.x, v * 3f + t.position.z) - 0.5f) * 0.003f;
        f.Grid(mPaper, 18, 24, (i, j) =>
        {
            float u = i / 9f - 1f, v = j / 12f - 1f;
            float ragged = 1f - (i == 0 || i == 18 || j == 0 || j == 24 ? Mathf.PerlinNoise(i * 0.7f, j * 0.7f) * 0.05f : 0f);
            return new Vector3(u * 0.11f * ragged, lift(u, v), v * 0.15f * ragged);
        }, (i, j) => new Vector2(i * 0.012f, j * 0.012f), Y(-1f), 1f);
        for (int line = 0; line < 9; line++)
        {
            float z = 0.11f - line * 0.026f, x = -0.085f;
            while (x < 0.07f - (line == 8 ? 0.08f : 0f))
            {
                float len = f.Rnd(0.012f, 0.032f);
                var pts = new Vector3[5];
                for (int k = 0; k < 5; k++)
                {
                    float px = x + len * k / 4f;
                    pts[k] = new Vector3(px, lift(px / 0.11f, z / 0.15f) + 0.0012f, z + f.Rnd(-0.003f, 0.003f));
                }
                f.Path(mBlack, pts, new[] { 0.0011f }, 4);
                x += len + 0.008f;
            }
        }
        f.Build(t);
    }
}
