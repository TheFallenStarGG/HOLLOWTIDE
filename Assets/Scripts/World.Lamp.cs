using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    static void BuildLamp(Transform tower, out GameObject oil, out GameObject mantle, out GameObject crank, out GameObject lens, out GameObject weight)
    {
        Material brassDark = Surfaces.Metal(new Color(0.36f, 0.25f, 0.09f), 0.45f);
        Material ceramic = Surfaces.Flat(new Color(0.62f, 0.58f, 0.50f), 0.35f);
        Material gauze = Surfaces.Cloth(new Color(0.80f, 0.76f, 0.64f));
        Material thread = Surfaces.Cloth(new Color(0.52f, 0.47f, 0.36f));
        Material amber = Surfaces.Alpha(null, new Color(0.85f, 0.48f, 0.08f, 0.55f));
        Material prism = Surfaces.Alpha(null, new Color(0.62f, 0.88f, 0.90f, 0.20f));
        Material edge = Surfaces.Alpha(null, new Color(0.85f, 0.97f, 1f, 0.42f));

        var b = NewForge();
        foreach (float y in new[] { 24.03f, 24.16f, 24.92f, 25.07f })
            b.Ring(mBrass, new Vector3(0f, y, 0f), Quaternion.identity, 0.82f, y < 24.1f || y > 25f ? 0.04f : 0.022f, 64);
        for (int i = 0; i < 16; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 22.5f, 0f);
            b.Box(brassDark, q * new Vector3(0f, 24.54f, 0.81f), new Vector3(0.055f, 0.7f, 0.03f), q, 0.012f);
            foreach (float y in new[] { 24.24f, 24.84f }) b.Ball(mBrass, q * new Vector3(0f, y, 0.835f), Vector3.one * 0.022f, 10);
        }
        b.Lathe(mIron, new Vector3(0f, 25.1f, 0f), Quaternion.identity, 48, P2(0f, 0f), P2(0.46f, 0f), P2(0.46f, 0.025f), P2(0.16f, 0.04f), P2(0.09f, 0.08f), P2(0f, 0.08f));
        b.Lathe(mBrass, new Vector3(0f, 25.16f, 0f), Quaternion.identity, 32, P2(0.06f, 0f), P2(0.075f, 0.03f), P2(0.045f, 0.07f), P2(0.04f, 0.24f), P2(0.065f, 0.27f), P2(0.05f, 0.3f), P2(0.105f, 0.33f), P2(0.105f, 0.355f), P2(0f, 0.36f));
        b.Ring(mBrass, new Vector3(0f, 25.53f, 0f), Quaternion.identity, 0.105f, 0.01f, 32);
        for (int i = 0; i < 12; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 30f, 0f);
            b.Rod(brassDark, q * new Vector3(0f, 25.42f, 0.06f), q * new Vector3(0f, 25.52f, 0.102f), 0.006f, 0.006f, 6);
        }
        b.Path(mBrass, new[] { new Vector3(0.05f, 25.34f, 0f), new Vector3(0.14f, 25.34f, 0f), new Vector3(0.17f, 25.36f, 0f) }, new[] { 0.012f }, 8);
        b.Ring(brassDark, new Vector3(0.18f, 25.36f, 0f), Quaternion.Euler(0f, 0f, 90f), 0.035f, 0.008f, 20);
        b.Lathe(brassDark, new Vector3(0f, 26.6f, 0f), Quaternion.identity, 40, P2(0.34f, 0f), P2(0.36f, 0.03f), P2(0.14f, 0.24f), P2(0.12f, 0.6f), P2(0.2f, 0.68f), P2(0.08f, 0.76f));
        foreach (float y in new[] { 26.63f, 26.86f, 27.18f })
            b.Ring(mBrass, new Vector3(0f, y, 0f), Quaternion.identity, y < 26.7f ? 0.36f : 0.135f, 0.018f, 40);
        b.Build(tower);

        oil = Grp("OilV", tower).gameObject;
        var o = NewForge();
        o.Lathe(amber, new Vector3(0f, 25.18f, 0f), Quaternion.identity, 40, P2(0f, 0f), P2(0.28f, 0f), P2(0.34f, 0.05f), P2(0.34f, 0.1f), P2(0.26f, 0.15f), P2(0f, 0.16f));
        o.Ring(mBrass, new Vector3(0f, 25.19f, 0f), Quaternion.identity, 0.29f, 0.016f, 48);
        o.Ring(mBrass, new Vector3(0f, 25.33f, 0f), Quaternion.identity, 0.26f, 0.014f, 48);
        for (int i = 0; i < 8; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 45f, 0f);
            o.Path(mBrass, new[] { q * new Vector3(0f, 25.19f, 0.29f), q * new Vector3(0f, 25.26f, 0.355f), q * new Vector3(0f, 25.33f, 0.26f) }, new[] { 0.01f }, 6);
        }
        o.Lathe(mBrass, new Vector3(0f, 25.32f, 0.2f), Quaternion.identity, 20, P2(0.035f, 0f), P2(0.035f, 0.04f), P2(0.05f, 0.045f), P2(0.05f, 0.07f), P2(0f, 0.08f));
        o.Build(oil.transform);

        mantle = Grp("MantleV", tower).gameObject;
        var m = NewForge();
        m.Lathe(ceramic, new Vector3(0f, 25.52f, 0f), Quaternion.identity, 28, P2(0.05f, 0f), P2(0.092f, 0f), P2(0.092f, 0.025f), P2(0.07f, 0.04f), P2(0.05f, 0.04f));
        m.Lathe(gauze, new Vector3(0f, 25.55f, 0f), Quaternion.identity, 32, P2(0.066f, 0f), P2(0.07f, 0.02f), P2(0.105f, 0.08f), P2(0.118f, 0.14f), P2(0.102f, 0.21f), P2(0.055f, 0.265f), P2(0.028f, 0.285f), P2(0.04f, 0.31f), P2(0f, 0.3f));
        float[] rs = { 0.068f, 0.072f, 0.107f, 0.12f, 0.104f, 0.057f, 0.03f };
        float[] ys = { 25.55f, 25.57f, 25.63f, 25.69f, 25.76f, 25.815f, 25.835f };
        for (int d = -1; d <= 1; d += 2)
            for (int i = 0; i < 14; i++)
            {
                var pts = new Vector3[rs.Length];
                for (int k = 0; k < rs.Length; k++)
                    pts[k] = Quaternion.Euler(0f, i * (360f / 14f) + d * k * 13f, 0f) * new Vector3(0f, ys[k], rs[k] + 0.002f);
                m.Path(thread, pts, new[] { 0.0022f }, 4);
            }
        m.Ring(thread, new Vector3(0f, 25.835f, 0f), Quaternion.identity, 0.032f, 0.007f, 24);
        m.Rod(ceramic, new Vector3(0.115f, 25.54f, 0f), new Vector3(0.14f, 25.86f, 0f), 0.009f, 0.009f, 8);
        m.Rod(ceramic, new Vector3(0.14f, 25.86f, 0f), new Vector3(0f, 25.89f, 0f), 0.009f, 0.007f, 8);
        m.Rod(mIron, new Vector3(0f, 25.89f, 0f), new Vector3(0f, 25.845f, 0f), 0.003f, 0.003f, 6);
        m.Build(mantle.transform);

        crank = Grp("CrankV", tower).gameObject;
        crank.transform.localPosition = new Vector3(0f, 24.6f, 0f);
        crank.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        var c = NewForge();
        c.Lathe(brassDark, new Vector3(0f, 0f, 0.8f), Quaternion.Euler(90f, 0f, 0f), 28, P2(0f, 0f), P2(0.15f, 0f), P2(0.15f, 0.035f), P2(0.06f, 0.05f), P2(0.04f, 0.14f), P2(0f, 0.15f));
        for (int i = 0; i < 14; i++)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, i * (360f / 14f));
            c.Box(mBrass, new Vector3(0f, 0f, 0.825f) + q * new Vector3(0f, 0.17f, 0f), new Vector3(0.04f, 0.05f, 0.03f), q, 0.008f);
        }
        c.Path(mIron, new[] { new Vector3(0f, 0f, 0.93f), new Vector3(0.1f, -0.03f, 0.96f), new Vector3(0.23f, -0.14f, 0.96f) }, new[] { 0.024f, 0.018f, 0.022f }, 10);
        c.Lathe(Grain(mWoodDark), new Vector3(0.23f, -0.14f, 0.96f), Quaternion.Euler(90f, 0f, 0f), 18, P2(0f, 0f), P2(0.024f, 0f), P2(0.036f, 0.03f), P2(0.028f, 0.09f), P2(0.034f, 0.12f), P2(0f, 0.135f));
        c.Build(crank.transform);

        lens = Grp("LensV", tower).gameObject;
        var l = NewForge();
        for (int i = 0; i < 6; i++)
        {
            float y = 25.94f + i * 0.095f, r = 0.9f - i * i * 0.012f;
            l.Lathe(prism, new Vector3(0f, y, 0f), Quaternion.identity, 48, P2(r - 0.06f, 0f), P2(r, 0.02f), P2(r - 0.075f, 0.085f), P2(r - 0.06f, 0f));
            l.Ring(edge, new Vector3(0f, y + 0.02f, 0f), Quaternion.identity, r, 0.007f, 64);
        }
        for (int i = 0; i < 3; i++)
        {
            float y = 25.37f - i * 0.085f, r = 0.9f - i * 0.025f;
            l.Lathe(prism, new Vector3(0f, y, 0f), Quaternion.identity, 48, P2(r - 0.075f, 0f), P2(r, 0.06f), P2(r - 0.06f, 0.08f), P2(r - 0.075f, 0f));
            l.Ring(edge, new Vector3(0f, y + 0.06f, 0f), Quaternion.identity, r, 0.007f, 64);
        }
        l.Lathe(prism, new Vector3(0f, 25.46f, 0f), Quaternion.identity, 64, P2(0.89f, 0f), P2(0.92f, 0.08f), P2(0.93f, 0.24f), P2(0.92f, 0.4f), P2(0.89f, 0.47f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 90f + 22.5f, 0f);
            Quaternion face = q * Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 4; k++)
                l.Ring(edge, q * new Vector3(0f, 25.7f, 0.935f + (3 - k) * 0.012f), face, 0.055f + k * 0.052f, 0.012f, 40);
            l.Ball(edge, q * new Vector3(0f, 25.7f, 0.96f), new Vector3(0.045f, 0.045f, 0.045f), 14);
        }
        foreach (float y in new[] { 25.12f, 25.45f, 25.935f, 26.55f })
            l.Ring(mBrass, new Vector3(0f, y, 0f), Quaternion.identity, y > 26f ? 0.6f : 0.93f, 0.024f, 72);
        for (int i = 0; i < 8; i++)
        {
            Quaternion q = Quaternion.Euler(0f, i * 45f, 0f);
            l.Path(mBrass, new[] { q * new Vector3(0f, 25.12f, 0.93f), q * new Vector3(0f, 25.45f, 0.94f), q * new Vector3(0f, 25.935f, 0.94f), q * new Vector3(0f, 26.13f, 0.89f), q * new Vector3(0f, 26.33f, 0.8f), q * new Vector3(0f, 26.55f, 0.6f) }, new[] { 0.018f }, 8);
            l.Rod(brassDark, q * new Vector3(0f, 26.55f, 0.6f), q * new Vector3(0f, 26.62f, 0.34f), 0.014f, 0.014f, 8);
            l.Ball(mBrass, q * new Vector3(0f, 25.935f, 0.955f), Vector3.one * 0.026f, 10);
        }
        l.Build(lens.transform);
        foreach (var r in lens.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;

        weight = Grp("WeightV", tower).gameObject;
        weight.transform.localPosition = new Vector3(-1.15f, 25.0f, 0f);
        var w = NewForge();
        w.Lathe(mIron, new Vector3(0f, -0.22f, 0f), Quaternion.identity, 32, P2(0f, 0f), P2(0.1f, 0.01f), P2(0.15f, 0.06f), P2(0.15f, 0.34f), P2(0.11f, 0.4f), P2(0.04f, 0.43f), P2(0f, 0.43f));
        foreach (float y in new[] { -0.13f, -0.01f, 0.09f }) w.Ring(mRust, new Vector3(0f, y, 0f), Quaternion.identity, 0.153f, 0.014f, 40);
        w.Ring(mBrass, new Vector3(0f, 0.27f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.05f, 0.012f, 24);
        for (float y = 0.34f; y < 2.3f; y += 0.075f)
            w.Ring(mIron, new Vector3(0f, y, 0f), Quaternion.Euler(90f, Mathf.RoundToInt(y / 0.075f) % 2 * 90f, 0f), 0.032f, 0.007f, 12);
        w.Lathe(brassDark, new Vector3(0f, 2.36f, -0.03f), Quaternion.Euler(90f, 0f, 0f), 24, P2(0f, 0f), P2(0.1f, 0f), P2(0.065f, 0.03f), P2(0.1f, 0.06f), P2(0f, 0.06f));
        w.Rod(mIron, new Vector3(0f, 2.36f, 0f), new Vector3(1.15f, 2.36f, 0f), 0.02f, 0.02f, 8);
        w.Build(weight.transform);

        oil.SetActive(false); mantle.SetActive(false); crank.SetActive(false); lens.SetActive(false); weight.SetActive(false);
    }
}
