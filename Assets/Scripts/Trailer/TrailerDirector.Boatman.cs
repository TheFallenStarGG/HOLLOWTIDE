#if HOLLOWTIDE_TRAILER
using UnityEngine;

public partial class TrailerDirector
{
    class Boatman
    {
        public Transform torso, head;
        public Transform[] upper = new Transform[2], fore = new Transform[2], hand = new Transform[2], elbow = new Transform[2];
    }

    Boatman rower;

    const float UpperLen = 0.31f, ForeLen = 0.30f;

    static Transform Node(string name, Transform parent, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static void Tube(Forge f, Material m, float radiusStart, float radiusEnd, int sides, params Vector3[] pts)
    {
        var r = new float[pts.Length];
        for (int i = 0; i < pts.Length; i++) r[i] = Mathf.Lerp(radiusStart, radiusEnd, i / (float)(pts.Length - 1));
        f.Path(m, pts, r, sides);
    }

    Transform Sleeve(Transform parent, Material m, float r0, float r1, float length, int seed)
    {
        var t = Node("Sleeve", parent, Vector3.zero);
        var f = new Forge(seed);
        const int n = 25;
        var pts = new Vector3[n];
        var rad = new float[n];
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)(n - 1);
            pts[i] = new Vector3(0f, 0f, u * length);
            float fold = Mathf.Sin(u * 38f) * 0.0045f * (Mathf.Exp(-Mathf.Pow((u - 0.9f) * 6f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.08f) * 6f, 2f)));
            rad[i] = Mathf.Lerp(r0, r1, u) + fold;
        }
        f.Path(m, pts, rad, 28);
        f.Build(t);
        return t;
    }

    void BuildBoatman()
    {
        rower = new Boatman();
        var root = Node("Boatman", boat, Vector3.zero);
        var coat = Surfaces.Cloth(new Color(0.13f, 0.15f, 0.13f));
        var seam = Surfaces.Cloth(new Color(0.07f, 0.08f, 0.07f));
        var trousers = Surfaces.Cloth(new Color(0.11f, 0.09f, 0.07f));
        var leather = Surfaces.Cloth(new Color(0.12f, 0.075f, 0.045f));
        var hat = Surfaces.Cloth(new Color(0.17f, 0.13f, 0.07f));
        var skin = Surfaces.Flat(new Color(0.46f, 0.31f, 0.23f), 0.18f);
        var lip = Surfaces.Flat(new Color(0.24f, 0.11f, 0.09f), 0.25f);
        var beard = Surfaces.Cloth(new Color(0.42f, 0.41f, 0.38f));
        var eye = Surfaces.Flat(new Color(0.03f, 0.025f, 0.02f), 0.8f);
        var brass = Surfaces.Metal(new Color(0.45f, 0.32f, 0.12f), 0.6f);
        var wool = Surfaces.Cloth(new Color(0.24f, 0.07f, 0.05f));
        var plank = Surfaces.Grained(new Color(0.22f, 0.16f, 0.10f));

        var l = new Forge(811);
        l.Box(plank, new Vector3(0f, 0.37f, -0.38f), new Vector3(1.36f, 0.05f, 0.24f), Quaternion.identity, 0.012f, 0.002f);
        l.Ball(trousers, new Vector3(0f, 0.47f, -0.35f), new Vector3(0.19f, 0.11f, 0.15f), 32);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 hip = new Vector3(s * 0.10f, 0.47f, -0.33f), knee = new Vector3(s * 0.17f, 0.57f, 0.06f), ankle = new Vector3(s * 0.18f, 0.27f, 0.19f);
            Tube(l, trousers, 0.105f, 0.07f, 28, hip, Vector3.Lerp(hip, knee, 0.5f), knee);
            l.Ball(trousers, knee, new Vector3(0.073f, 0.073f, 0.073f), 24);
            Tube(l, trousers, 0.07f, 0.058f, 28, knee, Vector3.Lerp(knee, ankle, 0.5f), ankle);
            Tube(l, leather, 0.072f, 0.06f, 28, Vector3.Lerp(knee, ankle, 0.55f), ankle, ankle + new Vector3(0f, -0.04f, 0.015f));
            l.Ring(seam, Vector3.Lerp(knee, ankle, 0.55f), Quaternion.FromToRotation(Vector3.up, knee - ankle), 0.073f, 0.009f, 28);
            l.Ball(leather, ankle + new Vector3(0f, -0.045f, 0.06f), new Vector3(0.068f, 0.048f, 0.12f), 28);
            l.Box(seam, ankle + new Vector3(0f, -0.088f, 0.055f), new Vector3(0.13f, 0.022f, 0.24f), Quaternion.identity, 0.01f);
        }
        l.Build(root);

        rower.torso = Node("Torso", root, new Vector3(0f, 0.47f, -0.34f));
        var body = Node("Body", rower.torso, Vector3.zero);
        body.localScale = new Vector3(1f, 1f, 0.72f);
        var t = new Forge(812);
        t.Lathe(coat, Vector3.zero, Quaternion.identity, 48, new Vector2(0f, -0.02f), new Vector2(0.21f, -0.02f), new Vector2(0.19f, 0.08f), new Vector2(0.175f, 0.17f), new Vector2(0.19f, 0.26f), new Vector2(0.225f, 0.37f), new Vector2(0.235f, 0.46f), new Vector2(0.21f, 0.52f), new Vector2(0.15f, 0.565f), new Vector2(0.075f, 0.59f), new Vector2(0f, 0.6f));
        t.Ring(leather, new Vector3(0f, 0.14f, 0f), Quaternion.identity, 0.184f, 0.022f, 48);
        t.Box(brass, new Vector3(0f, 0.14f, 0.205f), new Vector3(0.075f, 0.055f, 0.018f), Quaternion.identity, 0.008f);
        Tube(t, seam, 0.009f, 0.009f, 10, new Vector3(0.03f, 0.01f, 0.205f), new Vector3(0.03f, 0.24f, 0.19f), new Vector3(0.03f, 0.38f, 0.233f), new Vector3(0.025f, 0.52f, 0.205f));
        for (int i = 0; i < 4; i++)
        {
            float y = 0.22f + i * 0.085f;
            float z = i == 0 ? 0.19f : (i == 1 ? 0.205f : (i == 2 ? 0.232f : 0.238f));
            t.Ball(brass, new Vector3(-0.02f, y, z), new Vector3(0.017f, 0.017f, 0.01f), 16);
        }
        foreach (float s in new[] { -1f, 1f })
        {
            t.Ball(coat, new Vector3(s * 0.19f, 0.48f, 0f), new Vector3(0.095f, 0.085f, 0.11f), 32);
            t.Box(seam, new Vector3(s * 0.11f, 0.19f, 0.165f), new Vector3(0.085f, 0.022f, 0.04f), Quaternion.Euler(0f, s * 32f, 0f), 0.008f);
            Tube(t, coat, 0.04f, 0.018f, 16, new Vector3(0f, 0.6f, -0.1f), new Vector3(s * 0.1f, 0.6f, -0.03f), new Vector3(s * 0.095f, 0.55f, 0.11f), new Vector3(s * 0.035f, 0.45f, 0.225f));
        }
        t.Build(body);

        var n = new Forge(813);
        n.Ring(wool, new Vector3(0f, 0.585f, 0.01f), Quaternion.Euler(8f, 0f, 0f), 0.066f, 0.03f, 40);
        n.Ring(wool, new Vector3(0f, 0.615f, 0.008f), Quaternion.Euler(-6f, 0f, 0f), 0.056f, 0.025f, 40);
        Tube(n, wool, 0.028f, 0.018f, 12, new Vector3(0.04f, 0.59f, 0.07f), new Vector3(0.07f, 0.5f, 0.17f), new Vector3(0.08f, 0.38f, 0.19f));
        n.Build(rower.torso);

        rower.head = Node("Head", rower.torso, new Vector3(0f, 0.70f, 0.015f));
        var h = new Forge(814);
        Tube(h, skin, 0.048f, 0.05f, 24, new Vector3(0f, -0.11f, -0.005f), new Vector3(0f, -0.03f, 0f));
        h.Ball(skin, Vector3.zero, new Vector3(0.084f, 0.108f, 0.09f), 48);
        h.Ball(skin, new Vector3(0f, -0.052f, 0.022f), new Vector3(0.062f, 0.05f, 0.064f), 32);
        Tube(h, skin, 0.011f, 0.018f, 16, new Vector3(0f, 0.022f, 0.083f), new Vector3(0f, -0.004f, 0.101f), new Vector3(0f, -0.022f, 0.106f));
        h.Ball(skin, new Vector3(0f, -0.024f, 0.101f), new Vector3(0.018f, 0.014f, 0.015f), 20);
        foreach (float s in new[] { -1f, 1f })
        {
            h.Ball(skin, new Vector3(s * 0.014f, -0.027f, 0.093f), new Vector3(0.011f, 0.009f, 0.011f), 14);
            h.Ball(eye, new Vector3(s * 0.031f, 0.012f, 0.081f), new Vector3(0.012f, 0.007f, 0.008f), 16);
            Tube(h, skin, 0.007f, 0.007f, 10, new Vector3(s * 0.016f, 0.017f, 0.087f), new Vector3(s * 0.032f, 0.021f, 0.089f), new Vector3(s * 0.047f, 0.014f, 0.081f));
            Tube(h, skin, 0.005f, 0.005f, 10, new Vector3(s * 0.017f, 0.004f, 0.086f), new Vector3(s * 0.032f, 0.001f, 0.087f), new Vector3(s * 0.046f, 0.006f, 0.081f));
            Tube(h, beard, 0.008f, 0.004f, 10, new Vector3(s * 0.008f, 0.032f, 0.094f), new Vector3(s * 0.034f, 0.039f, 0.091f), new Vector3(s * 0.059f, 0.027f, 0.07f));
            h.Ball(skin, new Vector3(s * 0.084f, -0.004f, -0.002f), new Vector3(0.014f, 0.03f, 0.02f), 20);
            h.Ring(skin, new Vector3(s * 0.094f, -0.002f, 0f), Quaternion.Euler(0f, 0f, 90f), 0.017f, 0.005f, 20);
            Tube(h, beard, 0.012f, 0.002f, 10, new Vector3(s * 0.004f, -0.038f, 0.104f), new Vector3(s * 0.032f, -0.046f, 0.095f), new Vector3(s * 0.058f, -0.07f, 0.07f));
        }
        Tube(h, lip, 0.005f, 0.005f, 10, new Vector3(-0.022f, -0.051f, 0.087f), new Vector3(0f, -0.054f, 0.092f), new Vector3(0.022f, -0.051f, 0.087f));
        for (int i = 0; i < 260; i++)
        {
            float a = h.Rnd(-1.45f, 1.45f), v = h.Rnd(0f, 1f);
            Vector3 rootP = new Vector3(Mathf.Sin(a) * (0.08f - v * 0.018f), Mathf.Lerp(-0.035f, -0.092f, v) + Mathf.Abs(a) * 0.012f, Mathf.Cos(a) * (0.082f - v * 0.008f));
            if (Mathf.Abs(a) < 0.3f && v < 0.35f) rootP.y -= 0.03f;
            float len = h.Rnd(0.03f, 0.085f) * (1f - Mathf.Abs(a) * 0.35f);
            Vector3 outDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Tube(h, beard, 0.0048f, 0.0006f, 6, rootP, rootP + outDir * 0.014f + Vector3.down * len * 0.5f, rootP + outDir * 0.006f + Vector3.down * len);
        }
        for (int i = 0; i < 90; i++)
        {
            float a = h.Rnd(1.25f, 5.03f);
            Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 rootP = d * 0.08f + Vector3.up * h.Rnd(0.02f, 0.06f);
            Tube(h, beard, 0.005f, 0.0008f, 6, rootP, rootP + d * 0.016f + Vector3.down * 0.045f, rootP + d * 0.008f + Vector3.down * h.Rnd(0.07f, 0.11f));
        }
        var tip = Quaternion.Euler(-9f, 0f, 3f);
        h.Lathe(hat, new Vector3(0f, 0.062f, -0.004f), tip, 48, new Vector2(0.092f, 0f), new Vector2(0.172f, -0.012f), new Vector2(0.179f, -0.004f), new Vector2(0.17f, 0.005f), new Vector2(0.096f, 0.012f), new Vector2(0.09f, 0.055f), new Vector2(0.077f, 0.098f), new Vector2(0.045f, 0.116f), new Vector2(0f, 0.108f));
        h.Ring(seam, new Vector3(0f, 0.062f, -0.004f) + tip * new Vector3(0f, 0.028f, 0f), tip, 0.094f, 0.01f, 48);
        h.Build(rower.head);

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            rower.upper[i] = Sleeve(root, coat, 0.074f, 0.052f, UpperLen, 820 + i);
            rower.fore[i] = Sleeve(root, coat, 0.055f, 0.039f, ForeLen, 822 + i);
            rower.elbow[i] = Node("Elbow", root, Vector3.zero);
            var e = new Forge(824 + i);
            e.Ball(coat, Vector3.zero, new Vector3(0.053f, 0.053f, 0.053f), 28);
            e.Build(rower.elbow[i]);

            var oar = i == 0 ? oarL : oarR;
            rower.hand[i] = Node("Hand", oar, new Vector3(s * -0.43f, 0f, 0f));
            var g = new Forge(826 + i);
            g.Ball(skin, new Vector3(0f, 0.032f, -0.022f), new Vector3(0.048f, 0.022f, 0.038f), 28);
            Tube(g, skin, 0.029f, 0.026f, 20, new Vector3(0f, 0.032f, -0.028f), new Vector3(0f, 0.042f, -0.064f));
            Tube(g, seam, 0.042f, 0.041f, 24, new Vector3(0f, 0.04f, -0.052f), new Vector3(0f, 0.047f, -0.078f));
            for (int k = 0; k < 4; k++)
            {
                float x = -0.033f + k * 0.022f;
                float r = k == 0 || k == 3 ? 0.0095f : 0.0108f;
                var pts = new Vector3[12];
                var rad = new float[12];
                for (int p = 0; p < 12; p++)
                {
                    float u = p / 11f, ang = Mathf.Lerp(-35f, 188f, u) * Mathf.Deg2Rad;
                    pts[p] = new Vector3(x, Mathf.Cos(ang) * 0.034f, Mathf.Sin(ang) * 0.034f);
                    rad[p] = r * (1f - u * 0.22f) * (p == 4 || p == 8 ? 1.13f : 1f);
                }
                g.Path(skin, pts, rad, 14);
                g.Ball(skin, pts[11], new Vector3(rad[11], rad[11], rad[11]), 12);
            }
            float tx = -s * 0.046f;
            Tube(g, skin, 0.016f, 0.0095f, 14, new Vector3(tx * 0.7f, 0.028f, -0.034f), new Vector3(tx, 0.002f, -0.04f), new Vector3(tx * 0.82f, -0.027f, -0.028f), new Vector3(tx * 0.55f, -0.037f, -0.004f));
            g.Build(rower.hand[i]);
        }
    }

    void TickBoatman(float t)
    {
        if (rower == null || rower.torso == null) return;
        float grip = 0f;
        for (int i = 0; i < 2; i++) grip += boat.InverseTransformPoint(rower.hand[i].position).z * 0.5f;
        float reach = Mathf.InverseLerp(0.02f, 0.38f, grip);
        float lean = Mathf.Lerp(-4f, 27f, reach);
        rower.torso.localRotation = Quaternion.Euler(lean, Mathf.Sin(t * 0.7f) * 1.5f, 0f);
        rower.head.localRotation = Quaternion.Euler(-lean * 0.65f + Mathf.Sin(t * 1.3f) * 1.5f, Mathf.Sin(t * 0.43f) * 7f, Mathf.Sin(t * 0.9f) * 1.5f);

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Vector3 shoulder = boat.InverseTransformPoint(rower.torso.TransformPoint(new Vector3(s * 0.215f, 0.48f, 0f)));
            Vector3 wrist = boat.InverseTransformPoint(rower.hand[i].TransformPoint(new Vector3(0f, 0.043f, -0.066f)));
            Vector3 d = wrist - shoulder;
            float dist = Mathf.Clamp(d.magnitude, 0.08f, UpperLen + ForeLen - 0.004f);
            Vector3 dn = d.normalized;
            float along = (UpperLen * UpperLen - ForeLen * ForeLen + dist * dist) / (2f * dist);
            float bend = Mathf.Sqrt(Mathf.Max(0f, UpperLen * UpperLen - along * along));
            Vector3 pole = Vector3.ProjectOnPlane(new Vector3(s * 0.75f, -0.6f, -0.3f), dn).normalized;
            Vector3 elbow = shoulder + dn * along + pole * bend;
            StretchLimb(rower.upper[i], shoulder, elbow, UpperLen);
            StretchLimb(rower.fore[i], elbow, wrist, ForeLen);
            rower.elbow[i].localPosition = elbow;
        }
    }

    static void StretchLimb(Transform seg, Vector3 a, Vector3 b, float length)
    {
        seg.localPosition = a;
        seg.localRotation = Quaternion.LookRotation(b - a, Vector3.up);
        seg.localScale = new Vector3(1f, 1f, (b - a).magnitude / length);
    }
}
#endif
