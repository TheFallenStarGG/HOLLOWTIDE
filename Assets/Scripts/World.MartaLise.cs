using UnityEngine;

public static partial class World
{
    const float MartaStern = -119.55f, MartaBow = -107.1f, MartaMid = 96f, MartaGapA = -113.5f, MartaGapB = -111.6f;

    static float MartaBeam(float x)
    {
        if (x > -110.4f)
        {
            float t = Mathf.Clamp01((x + 110.4f) / (MartaBow + 110.4f));
            return Mathf.Max(0.07f, 1.74f * (1f - t * t));
        }
        if (x < -117f) return Mathf.Lerp(1.58f, 1.74f, Mathf.InverseLerp(MartaStern, -117f, x));
        return 1.74f;
    }

    static Vector3 MartaSide(float x, float y, int side)
    {
        float v = Mathf.Clamp01((y + 0.15f) / 1.4f);
        float s = Mathf.Lerp(0.45f, 1f, Mathf.Pow(Mathf.Sin(v * Mathf.PI * 0.5f), 0.6f));
        return new Vector3(x, y, MartaMid + side * MartaBeam(x) * s);
    }

    static void MartaStrake(Forge f, Material m, float x0, float x1, float y, float h, int side, float thick)
    {
        if (x1 - x0 < 0.05f) return;
        int n = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 0.7f));
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(x0, x1, i / (float)n), b = Mathf.Lerp(x0, x1, (i + 1) / (float)n);
            Vector3 p = MartaSide(a, y, side), q = MartaSide(b, y, side);
            Vector3 d = q - p;
            Vector3 lean = MartaSide((a + b) * 0.5f, y + h * 0.5f, side) - MartaSide((a + b) * 0.5f, y - h * 0.5f, side);
            Vector3 fwd = Vector3.Cross(d.normalized, lean.normalized);
            f.Box(m, (p + q) * 0.5f, new Vector3(d.magnitude + 0.035f, lean.magnitude * 1.07f, thick), Quaternion.LookRotation(fwd, lean.normalized), 0.014f, 0.006f);
        }
    }

    static void MartaRope(Forge f, Vector3 a, Vector3 b, float sag, float r)
    {
        var pts = new Vector3[17];
        for (int i = 0; i <= 16; i++)
        {
            float t = i / 16f;
            pts[i] = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;
        }
        f.Path(mRope, pts, new[] { r }, 7);
    }

    static void MartaWallX(Forge f, Material plank, Material trim, float x, float z0, float z1, float y0, float y1)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 0.17f));
        float w = (z1 - z0) / n;
        for (int i = 0; i < n; i++)
            f.Box(plank, new Vector3(x, (y0 + y1) * 0.5f, z0 + (i + 0.5f) * w), new Vector3(0.16f, y1 - y0, w * 0.96f), Quaternion.identity, 0.012f, 0.005f);
        foreach (float z in new[] { z0, z1 })
            f.Box(trim, new Vector3(x, (y0 + y1) * 0.5f, z), new Vector3(0.22f, y1 - y0 + 0.04f, 0.09f), Quaternion.identity, 0.018f, 0.004f);
        f.Box(trim, new Vector3(x, y1, (z0 + z1) * 0.5f), new Vector3(0.24f, 0.09f, z1 - z0 + 0.09f), Quaternion.identity, 0.018f, 0.004f);
    }

    static void MartaWindow(Forge f, Material trim, Material glass, Material iron, Vector3 c)
    {
        f.Box(glass, c, new Vector3(0.5f, 0.36f, 0.22f), Quaternion.identity, 0.01f);
        foreach (int s in new[] { -1, 1 })
        {
            f.Box(trim, c + new Vector3(0f, s * 0.21f, 0f), new Vector3(0.62f, 0.07f, 0.27f), Quaternion.identity, 0.014f, 0.003f);
            f.Box(trim, c + new Vector3(s * 0.28f, 0f, 0f), new Vector3(0.07f, 0.44f, 0.27f), Quaternion.identity, 0.014f, 0.003f);
        }
        f.Box(iron, c, new Vector3(0.025f, 0.36f, 0.245f), Quaternion.identity, 0.006f);
        f.Box(iron, c, new Vector3(0.5f, 0.025f, 0.245f), Quaternion.identity, 0.006f);
    }

    static void MartaCollider(Transform p, Vector3 c, Vector3 s, float yaw)
    {
        var go = BoxR(p, c, s, yaw, mWoodDark, true);
        Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(go.GetComponent<MeshFilter>());
    }

    static void MartaModel(Transform wv, float dy)
    {
        var f = new Forge(1931);
        var dark = Surfaces.Grained(new Color(0.15f, 0.11f, 0.08f));
        var mid = Surfaces.Grained(new Color(0.22f, 0.165f, 0.11f));
        var tar = Surfaces.Grained(new Color(0.07f, 0.06f, 0.05f));
        var trim = Surfaces.Grained(new Color(0.27f, 0.22f, 0.15f));
        var iron = Surfaces.Metal(new Color(0.08f, 0.075f, 0.075f), 0.4f);
        var sail = Surfaces.Cloth(new Color(0.30f, 0.28f, 0.22f));
        var weed = Surfaces.Cloth(new Color(0.05f, 0.09f, 0.05f));
        var shell = Surfaces.Stone(new Color(0.34f, 0.33f, 0.29f));
        float deck = dy + 0.05f, rail = dy + 1.4f;

        foreach (int side in new[] { -1, 1 })
        {
            for (int j = 0; j < 8; j++)
            {
                float y = -0.15f + (j + 0.5f) * (deck + 0.15f) / 8f;
                MartaStrake(f, j < 3 ? tar : (j % 2 == 0 ? dark : mid), MartaStern, MartaBow, y, (deck + 0.15f) / 8f, side, 0.08f);
            }
            for (int j = 0; j < 7; j++)
            {
                float h = (rail - deck) / 7f, y = deck + (j + 0.5f) * h;
                var m = j % 3 == 1 ? mid : dark;
                if (side < 0)
                {
                    MartaStrake(f, m, MartaStern, MartaGapA, y, h, side, 0.09f);
                    MartaStrake(f, m, MartaGapB, MartaBow, y, h, side, 0.09f);
                }
                else MartaStrake(f, m, MartaStern, MartaBow, y, h, side, 0.09f);
            }
            MartaStrake(f, trim, MartaStern, MartaBow, deck, 0.13f, side, 0.17f);
            if (side < 0)
            {
                MartaStrake(f, trim, MartaStern, MartaGapA, rail + 0.02f, 0.09f, side, 0.22f);
                MartaStrake(f, trim, MartaGapB, MartaBow, rail + 0.02f, 0.09f, side, 0.22f);
            }
            else MartaStrake(f, trim, MartaStern, MartaBow, rail + 0.02f, 0.09f, side, 0.22f);

            for (float x = -116.1f; x < -108f; x += 0.8f)
            {
                if (side < 0 && x > MartaGapA - 0.1f && x < MartaGapB + 0.1f) continue;
                Vector3 p = MartaSide(x, deck, side) - new Vector3(0f, 0f, side * 0.09f);
                f.Box(mid, new Vector3(p.x, (deck + rail) * 0.5f, p.z), new Vector3(0.09f, rail - deck, 0.09f), Quaternion.identity, 0.018f, 0.005f);
                foreach (float y in new[] { deck + 0.22f, rail - 0.2f })
                    f.Ball(iron, MartaSide(x, y, side) + new Vector3(0f, 0f, side * 0.05f), new Vector3(0.022f, 0.022f, 0.012f), 10);
            }
            for (int i = 0; i < 150; i++)
            {
                float x = f.Rnd(MartaStern, MartaBow - 0.4f), y = f.Rnd(0.35f, 0.75f);
                Vector3 p = MartaSide(x, y, side) + new Vector3(0f, 0f, side * 0.04f);
                float r = f.Rnd(0.015f, 0.045f);
                f.Ball(shell, p, new Vector3(r, r * 0.8f, r * 0.5f), 9);
            }
            for (int i = 0; i < 34; i++)
            {
                float x = f.Rnd(MartaStern, MartaBow - 0.3f), y = f.Rnd(0.55f, 1.05f);
                Vector3 p = MartaSide(x, y, side) + new Vector3(0f, 0f, side * 0.07f);
                float len = f.Rnd(0.2f, 0.65f);
                f.Path(weed, new[] { p, p + new Vector3(f.Rnd(-0.05f, 0.05f), -len * 0.4f, side * 0.04f), p + new Vector3(f.Rnd(-0.1f, 0.1f), -len, side * 0.02f) }, new[] { 0.022f, 0.014f, 0.002f }, 6);
            }
        }

        for (int j = 0; j < 14; j++)
        {
            float h = (rail + 0.15f) / 14f, y = -0.15f + (j + 0.5f) * h;
            if (y > rail) break;
            float half = Mathf.Abs(MartaSide(MartaStern, y, 1).z - MartaMid);
            f.Box(j < 3 ? tar : dark, new Vector3(MartaStern, y, MartaMid), new Vector3(0.12f, h * 1.05f, half * 2f + 0.08f), Quaternion.identity, 0.014f, 0.006f);
        }
        f.Path(trim, new[] { new Vector3(-108.2f, -0.2f, MartaMid), new Vector3(-107.35f, 0.5f, MartaMid), new Vector3(-107.05f, dy + 0.5f, MartaMid), new Vector3(-106.95f, rail + 0.45f, MartaMid) }, new[] { 0.13f, 0.12f, 0.11f, 0.075f }, 16);
        f.Box(tar, new Vector3(-113.8f, -0.18f, MartaMid), new Vector3(11.4f, 0.22f, 0.24f), Quaternion.identity, 0.05f, 0.01f);

        foreach (float x in new[] { MartaGapA, MartaGapB })
        {
            float z = MartaMid - MartaBeam(x);
            f.Path(trim, new[] { new Vector3(x, deck, z), new Vector3(x, dy + 1.5f, z), new Vector3(x, dy + 2.45f, z) }, new[] { 0.095f, 0.08f, 0.07f }, 16);
            foreach (float y in new[] { dy + 0.35f, dy + 1.35f, dy + 2.35f })
                f.Ring(iron, new Vector3(x, y, z), Quaternion.identity, 0.09f, 0.012f, 24);
        }
        f.Box(trim, new Vector3((MartaGapA + MartaGapB) * 0.5f, dy + 2.42f, MartaMid - 1.74f), new Vector3(MartaGapB - MartaGapA + 0.3f, 0.11f, 0.13f), Quaternion.identity, 0.03f, 0.006f);
        for (int i = 0; i < 7; i++)
        {
            float t = i / 6f;
            f.Box(i % 2 == 0 ? dark : mid, new Vector3((MartaGapA + MartaGapB) * 0.5f, Mathf.Lerp(deck - 0.04f, 0.52f, t), MartaMid - 1.82f - t * 1.1f), new Vector3(1.5f, 0.055f, 0.2f), Quaternion.Euler(-32f, 0f, 0f), 0.012f, 0.006f);
        }

        for (float x = MartaStern + 0.25f; x < -116.5f; x += 0.5f)
            foreach (int side in new[] { -1, 1 })
                f.Box(mid, new Vector3(x, dy + 1.8f, MartaMid + side * (MartaBeam(x) - 0.02f)), new Vector3(0.49f, 0.82f, 0.1f), Quaternion.identity, 0.014f, 0.005f);
        foreach (int side in new[] { -1, 1 })
            foreach (float x in new[] { -118.75f, -117.35f })
                MartaWindow(f, trim, tar, iron, new Vector3(x, dy + 1.82f, MartaMid + side * (MartaBeam(x) - 0.02f)));
        MartaWallX(f, mid, trim, -116.6f, 94.3f, 95.4f, deck, dy + 2.2f);
        MartaWallX(f, mid, trim, -116.6f, 96.6f, 97.7f, deck, dy + 2.2f);
        MartaWallX(f, dark, trim, -119.45f, 94.3f, 97.7f, deck, dy + 2.2f);
        f.Box(trim, new Vector3(-116.6f, dy + 2.14f, MartaMid), new Vector3(0.24f, 0.16f, 1.3f), Quaternion.identity, 0.025f, 0.004f);
        for (int i = 0; i < 20; i++)
            f.Box(i % 2 == 0 ? tar : dark, new Vector3(-118f, dy + 2.36f, 94.2f + i * 0.19f), new Vector3(3.7f, 0.07f, 0.18f), Quaternion.identity, 0.016f, 0.006f);
        f.Path(iron, new[] { new Vector3(-118.9f, dy + 2.35f, 96.8f), new Vector3(-118.9f, dy + 2.95f, 96.8f), new Vector3(-118.9f, dy + 3.15f, 96.86f) }, new[] { 0.085f, 0.085f, 0.1f }, 20);

        Vector3 foot = new Vector3(-112f, dy, 96f), top = new Vector3(-110.6f, dy + 5.6f, 96.5f);
        f.Path(trim, new[] { foot, Vector3.Lerp(foot, top, 0.5f), top }, new[] { 0.15f, 0.12f, 0.07f }, 20);
        for (int i = 1; i < 7; i++)
            f.Ring(iron, Vector3.Lerp(foot, top, i / 7f), Quaternion.FromToRotation(Vector3.up, top - foot), Mathf.Lerp(0.16f, 0.09f, i / 7f), 0.014f, 24);
        Vector3 yardA = new Vector3(-111.2f, dy + 3.4f, 96.3f), yardB = new Vector3(-108.8f, dy + 3.0f, 98.4f);
        f.Path(mid, new[] { yardA - (yardB - yardA) * 0.5f, yardA, yardB }, new[] { 0.045f, 0.07f, 0.04f }, 14);
        Vector3 sa = yardA - (yardB - yardA) * 0.42f, sb = yardB - (yardB - yardA) * 0.08f;
        System.Func<int, int, Vector3> cloth = (i, j) =>
        {
            float u = i / 30f, v = j / 18f;
            float ragged = 0.75f + 0.75f * Mathf.PerlinNoise(u * 7f, 3f) + 0.25f * Mathf.PerlinNoise(u * 23f, 8f);
            return Vector3.Lerp(sa, sb, u) + Vector3.down * v * ragged + new Vector3(1f, 0f, -1f) * (Mathf.Sin(u * 19f) * 0.07f + Mathf.Sin(v * Mathf.PI) * 0.18f) * v;
        };
        System.Func<int, int, Vector2> cloth2 = (i, j) => new Vector2(i * 0.1f, j * 0.06f);
        f.Grid(sail, 30, 18, cloth, cloth2, (sa + sb) * 0.5f + new Vector3(-3f, 0f, 3f), 1f);
        f.Grid(sail, 30, 18, cloth, cloth2, (sa + sb) * 0.5f + new Vector3(3f, 0f, -3f), 0.9f);
        MartaRope(f, top, new Vector3(-106.98f, rail + 0.4f, MartaMid), 0.25f, 0.018f);
        MartaRope(f, top, new Vector3(-116.5f, dy + 2.4f, MartaMid), 0.35f, 0.018f);
        foreach (int side in new[] { -1, 1 })
            foreach (float x in new[] { -114.6f, -110f })
                MartaRope(f, Vector3.Lerp(foot, top, 0.9f), MartaSide(x, rail, side), 0.12f, 0.015f);
        for (int i = 0; i < 5; i++)
            f.Ring(mRope, new Vector3(-110.2f, deck + 0.03f + i * 0.03f, 96.7f), Quaternion.identity, 0.3f - i * 0.025f, 0.018f, 36);

        for (int i = 0; i < 6; i++)
        {
            Vector3 c = new Vector3(-113f + i * 0.7f, 0.9f, 93.2f - (i > 1 && i < 4 ? 1.9f : 0f));
            Quaternion q = Quaternion.Euler(Rnd(-12f, 12f), 0f, Rnd(-20f, 20f));
            f.Path(dark, new[] { c + q * new Vector3(0f, -0.8f, 0f), c, c + q * new Vector3(0f, 0.8f, 0f) }, new[] { 0.075f, 0.062f, 0.045f }, 14);
            f.Ring(mRope, c + q * new Vector3(0f, 0.55f, 0f), q, 0.065f, 0.012f, 20);
        }
        f.Build(wv);
    }

    static GameObject[] MartaLanterns(Transform wv, Transform wg, float dy)
    {
        var f = new Forge(1932);
        var iron = Surfaces.Metal(new Color(0.09f, 0.08f, 0.07f), 0.45f);
        f.Lathe(iron, new Vector3(0f, -0.15f, 0f), Quaternion.identity, 24, new Vector2(0f, 0f), new Vector2(0.085f, 0f), new Vector2(0.092f, 0.018f), new Vector2(0.07f, 0.032f), new Vector2(0.062f, 0.055f), new Vector2(0f, 0.055f));
        f.Lathe(mDeadGlass, new Vector3(0f, -0.095f, 0f), Quaternion.identity, 24, new Vector2(0f, 0f), new Vector2(0.046f, 0f), new Vector2(0.066f, 0.045f), new Vector2(0.06f, 0.1f), new Vector2(0.04f, 0.14f), new Vector2(0f, 0.14f));
        for (int i = 0; i < 6; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 60f, 0f);
            f.Path(iron, new[] { q * new Vector3(0.06f, -0.1f, 0f), q * new Vector3(0.077f, -0.03f, 0f), q * new Vector3(0.048f, 0.052f, 0f) }, new[] { 0.006f }, 6);
        }
        f.Ring(iron, new Vector3(0f, -0.03f, 0f), Quaternion.identity, 0.076f, 0.006f, 24);
        f.Lathe(iron, new Vector3(0f, 0.045f, 0f), Quaternion.identity, 24, new Vector2(0f, 0f), new Vector2(0.09f, 0f), new Vector2(0.088f, 0.014f), new Vector2(0.045f, 0.045f), new Vector2(0.03f, 0.075f), new Vector2(0.04f, 0.088f), new Vector2(0f, 0.105f));
        f.Ring(iron, new Vector3(0f, 0.17f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.05f, 0.006f, 24);
        Material[] mats;
        var meshes = f.Meshes(out mats);
        var hooks = new Forge(1933);

        var glints = new GameObject[40];
        for (int i = 0; i < 20; i++)
        {
            float lx = -116.2f + i * 0.4f;
            foreach (int side in new[] { 0, 1 })
            {
                bool hung = side == 0 && lx > MartaGapA - 0.05f && lx < MartaGapB + 0.05f;
                float lz = MartaMid + (side == 0 ? -1f : 1f) * (hung ? 1.74f : MartaBeam(lx) - 0.01f);
                float ly = dy + (hung ? 2.02f : 1.61f);
                var l = Grp("ShipLantern", wv);
                l.position = new Vector3(lx, ly, lz);
                l.rotation = Quaternion.Euler(0f, i * 47f + side * 20f, 0f);
                Forge.Attach(l, meshes, mats);
                if (hung) hooks.Rod(mRope, new Vector3(lx, ly + 0.21f, lz), new Vector3(lx, dy + 2.38f, lz), 0.008f, 0.008f, 7);
                var gl = Glint(wg, new Vector3(lx, ly, lz), new Color(1f, 0.65f, 0.3f, 0.55f), 0.7f);
                gl.SetActive(false);
                glints[i * 2 + side] = gl;
            }
        }
        hooks.Build(wv);
        return glints;
    }
}
