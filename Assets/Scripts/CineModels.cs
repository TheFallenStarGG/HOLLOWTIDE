using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class CineFlame : MonoBehaviour
{
    Vector3 baseScale;
    float phase;

    void Awake()
    {
        baseScale = transform.localScale;
        phase = Random.value * 50f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * 7f, phase);
        float m = Mathf.PerlinNoise(Time.time * 11f, phase + 8f);
        transform.localScale = new Vector3(baseScale.x * (0.9f + 0.2f * m), baseScale.y * (0.8f + 0.4f * n), baseScale.z * (0.9f + 0.2f * m));
        transform.localRotation = Quaternion.Euler((m - 0.5f) * 10f, 0f, (n - 0.5f) * 10f);
    }
}

public static class CineModels
{
    class Set
    {
        public Mesh[] body, head, farBody, farHead;
        public Material[] bodyMats, headMats, farBodyMats, farHeadMats;
    }

    const int Variants = 4;
    static readonly Set[] figures = new Set[Variants];
    static Mesh flame, glass, shipGlobe;
    static Mesh[] lanternIron;
    static Material[] lanternIronMats;
    static int nextFigure;

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 P(float r, float y) { return new Vector2(r, y); }

    static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    static Mesh LatheMesh(int seed, int sides, params Vector2[] profile)
    {
        var f = new Forge(seed);
        var key = Surfaces.Flat(Color.white);
        f.Lathe(key, Vector3.zero, Quaternion.identity, sides, profile);
        Material[] mats;
        return f.Meshes(out mats)[0];
    }

    public static Mesh Flame()
    {
        if (flame == null)
            flame = LatheMesh(701, 20, P(0f, -0.5f), P(0.28f, -0.44f), P(0.45f, -0.3f), P(0.5f, -0.14f), P(0.44f, 0.04f), P(0.3f, 0.2f), P(0.16f, 0.33f), P(0.06f, 0.43f), P(0f, 0.5f));
        return flame;
    }

    public static GameObject FlameObject(Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = Obj("Flame", parent, Flame(), mat, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        return go;
    }

    public static Renderer LanternBody(Transform root, Material glassMat)
    {
        if (lanternIron == null || lanternIron[0] == null)
        {
            var f = new Forge(702);
            var iron = Surfaces.Metal(new Color(0.07f, 0.07f, 0.08f), 0.5f);
            var brass = Surfaces.Metal(new Color(0.20f, 0.15f, 0.08f), 0.65f);
            f.Lathe(iron, Vector3.zero, Quaternion.identity, 32, P(0f, 0f), P(0.082f, 0f), P(0.088f, 0.008f), P(0.078f, 0.014f), P(0.07f, 0.024f), P(0.074f, 0.03f), P(0.05f, 0.034f), P(0f, 0.034f));
            f.Lathe(iron, V(0f, 0.18f, 0f), Quaternion.identity, 32, P(0f, 0f), P(0.072f, 0f), P(0.084f, 0.01f), P(0.082f, 0.018f), P(0.058f, 0.035f), P(0.036f, 0.045f), P(0.036f, 0.062f), P(0.05f, 0.068f), P(0.03f, 0.082f), P(0.012f, 0.088f), P(0f, 0.094f));
            f.Ring(brass, V(0f, 0.032f, 0f), Quaternion.identity, 0.068f, 0.005f, 32);
            f.Ring(brass, V(0f, 0.182f, 0f), Quaternion.identity, 0.07f, 0.005f, 32);
            f.Ring(iron, V(0f, 0.108f, 0f), Quaternion.identity, 0.072f, 0.0028f, 32);
            for (int i = 0; i < 6; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 60f + 30f, 0f);
                f.Path(iron, new[] { q * V(0f, 0.026f, 0.066f), q * V(0f, 0.065f, 0.073f), q * V(0f, 0.145f, 0.073f), q * V(0f, 0.19f, 0.066f) }, new[] { 0.0042f }, 8);
                f.Ball(brass, q * V(0f, 0.19f, 0.077f), Vector3.one * 0.006f, 8);
                f.Box(iron, q * V(0f, 0.234f, 0.037f), V(0.012f, 0.01f, 0.004f), q, 0.001f);
            }
            var arc = new Vector3[17];
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.PI * i / 16f;
                arc[i] = V(Mathf.Cos(a) * 0.082f, 0.2f + Mathf.Sin(a) * 0.155f, 0f);
            }
            f.Path(iron, arc, new[] { 0.0045f }, 8);
            f.Rod(brass, V(-0.028f, 0.354f, 0f), V(0.028f, 0.354f, 0f), 0.009f, 0.009f, 10);
            lanternIron = f.Meshes(out lanternIronMats);
        }
        if (glass == null)
            glass = LatheMesh(703, 28, P(0f, 0.032f), P(0.047f, 0.034f), P(0.061f, 0.064f), P(0.066f, 0.1f), P(0.06f, 0.14f), P(0.047f, 0.172f), P(0.038f, 0.182f), P(0f, 0.182f));
        for (int i = 0; i < lanternIron.Length; i++) Obj("LanternIron", root, lanternIron[i], lanternIronMats[i], false);
        return Obj("Glass", root, glass, glassMat, false).GetComponent<Renderer>();
    }

    public static void Raft(Transform lantern)
    {
        var f = new Forge(704);
        var wood = Surfaces.Grained(new Color(0.20f, 0.15f, 0.10f));
        var rope = Surfaces.Cloth(new Color(0.28f, 0.22f, 0.14f));
        for (int i = -2; i <= 2; i++)
            f.Box(wood, V(i * 0.05f, -0.018f, 0f), V(0.046f, 0.032f, 0.27f - Mathf.Abs(i) * 0.025f), Quaternion.Euler(0f, f.Rnd(-2f, 2f), 0f), 0.009f, 0.002f);
        foreach (float z in new[] { -0.08f, 0.08f })
            f.Path(rope, new[] { V(-0.13f, -0.012f, z), V(-0.08f, 0.002f, z), V(0.08f, 0.002f, z), V(0.13f, -0.012f, z) }, new[] { 0.0055f }, 6);
        f.Ring(rope, V(0f, -0.002f, 0f), Quaternion.identity, 0.095f, 0.008f, 28);
        f.Build(lantern);
    }

    public static void RowboatFittings(Transform boat)
    {
        var f = new Forge(705);
        var plank = Surfaces.Grained(new Color(0.24f, 0.18f, 0.12f));
        var dark = Surfaces.Grained(new Color(0.14f, 0.10f, 0.07f));
        var iron = Surfaces.Metal(new Color(0.08f, 0.08f, 0.09f), 0.45f);
        var rope = Surfaces.Cloth(new Color(0.34f, 0.27f, 0.17f));
        var sack = Surfaces.Cloth(new Color(0.30f, 0.26f, 0.18f));
        for (int i = -3; i <= 3; i++)
            f.Box(plank, V(i * 0.105f, 0.165f, -0.15f), V(0.09f, 0.025f, 2.5f - Mathf.Abs(i) * 0.12f), Quaternion.identity, 0.007f, 0.002f);
        for (int i = 0; i < 6; i++)
            f.Box(dark, V(0f, 0.145f, -1.2f + i * 0.45f), V(0.8f, 0.022f, 0.07f), Quaternion.identity, 0.006f);
        for (int i = -2; i <= 2; i++)
        {
            float x = i * 0.12f;
            f.Box(plank, V(x, 0.668f, 1.76f), V(0.112f, 0.034f, 0.52f - Mathf.Abs(i) * 0.05f), Quaternion.identity, 0.008f, 0.0015f);
            foreach (float z in new[] { 1.6f, 1.92f }) f.Ball(iron, V(x, 0.687f, z), V(0.008f, 0.004f, 0.008f), 8);
        }
        f.Box(dark, V(0f, 0.63f, 1.52f), V(0.66f, 0.07f, 0.05f), Quaternion.identity, 0.012f);
        var coil = new Vector3[121];
        for (int i = 0; i <= 120; i++)
        {
            float t = i / 120f, a = t * Mathf.PI * 10f, rad = 0.19f - 0.06f * t;
            coil[i] = V(-0.27f + Mathf.Cos(a) * rad, 0.195f + t * 0.085f, 1.02f + Mathf.Sin(a) * rad);
        }
        f.Path(rope, coil, new[] { 0.014f }, 7);
        f.Lathe(dark, V(0.3f, 0.175f, 0.82f), Quaternion.identity, 24, P(0f, 0f), P(0.105f, 0f), P(0.135f, 0.23f), P(0.123f, 0.23f), P(0.097f, 0.02f), P(0f, 0.02f));
        foreach (float y in new[] { 0.21f, 0.36f }) f.Ring(iron, V(0.3f, y, 0.82f), Quaternion.identity, y < 0.3f ? 0.112f : 0.132f, 0.007f, 28);
        f.Path(rope, new[] { V(0.17f, 0.4f, 0.82f), V(0.3f, 0.52f, 0.86f), V(0.43f, 0.4f, 0.82f) }, new[] { 0.007f }, 6);
        f.Ball(sack, V(-0.22f, 0.29f, -1.22f), V(0.22f, 0.14f, 0.27f), 24);
        f.Ball(sack, V(0.17f, 0.27f, -1.33f), V(0.19f, 0.12f, 0.22f), 24);
        f.Ring(rope, V(-0.22f, 0.3f, -0.96f), Quaternion.Euler(90f, 0f, 0f), 0.045f, 0.012f, 16);
        foreach (float s in new[] { -1f, 1f })
        {
            f.Box(dark, V(s * 0.77f, 0.72f, 0.2f), V(0.08f, 0.05f, 0.2f), Quaternion.identity, 0.012f);
            foreach (float z in new[] { 0.15f, 0.25f })
                f.Path(iron, new[] { V(s * 0.8f, 0.73f, z), V(s * 0.8f, 0.8f, z), V(s * 0.8f, 0.84f, z + (z < 0.2f ? -0.012f : 0.012f)) }, new[] { 0.012f, 0.011f, 0.009f }, 8);
        }
        f.Build(boat);
    }

    public static Transform Oar(Transform boat, float side)
    {
        var pivot = new GameObject(side < 0f ? "OarL" : "OarR").transform;
        pivot.SetParent(boat, false);
        pivot.localPosition = V(side * 0.8f, 0.775f, 0.2f);
        var f = new Forge(side < 0f ? 706 : 707);
        var wood = Surfaces.Grained(new Color(0.34f, 0.26f, 0.16f));
        var leather = Surfaces.Cloth(new Color(0.13f, 0.09f, 0.06f));
        var iron = Surfaces.Metal(new Color(0.08f, 0.08f, 0.09f), 0.45f);
        f.Path(wood, new[] { V(side * -0.52f, 0f, 0f), V(side * -0.38f, 0f, 0f), V(side * -0.34f, 0f, 0f), V(side * 1.25f, 0f, 0f) }, new[] { 0.022f, 0.022f, 0.031f, 0.024f }, 12);
        f.Path(leather, new[] { V(side * -0.09f, 0f, 0f), V(side * 0.09f, 0f, 0f) }, new[] { 0.036f }, 14);
        for (int i = -2; i <= 2; i++) f.Ring(leather, V(side * i * 0.038f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), 0.036f, 0.004f, 16);
        f.Box(wood, V(side * 1.5f, 0f, 0f), V(0.55f, 0.15f, 0.018f), Quaternion.identity, 0.008f);
        f.Box(wood, V(side * 1.44f, 0f, 0f), V(0.5f, 0.028f, 0.032f), Quaternion.identity, 0.012f);
        f.Box(iron, V(side * 1.775f, 0f, 0f), V(0.025f, 0.155f, 0.024f), Quaternion.identity, 0.004f);
        f.Build(pivot);
        return pivot;
    }

    static float Beam(float u)
    {
        if (u < 0.45f) return Mathf.Lerp(1.2f, 1.58f, Mathf.Sin(u / 0.45f * Mathf.PI * 0.5f));
        return Mathf.Max(0.03f, 1.58f * Mathf.Cos(Mathf.Pow((u - 0.45f) / 0.55f, 1.6f) * Mathf.PI * 0.5f));
    }

    static Vector3 Hull(float u, float v)
    {
        float side = Mathf.Sign(v), a = Mathf.Abs(v);
        float sheer = 1.25f + 1.5f * (u - 0.45f) * (u - 0.45f);
        float x = side * Beam(u) * Mathf.Pow(Mathf.Sin(a * Mathf.PI * 0.5f), 0.55f);
        float y = -0.55f + (sheer + 0.55f) * Mathf.Pow(a, 1.7f);
        return V(x, y, Mathf.Lerp(-4.4f, 5.9f, u));
    }

    public static void GhostShip(Transform ship)
    {
        var f = new Forge(708);
        var hull = Surfaces.Grained(new Color(0.10f, 0.075f, 0.055f));
        var wale = Surfaces.Grained(new Color(0.055f, 0.045f, 0.035f));
        var deck = Surfaces.Grained(new Color(0.17f, 0.13f, 0.09f));
        var trim = Surfaces.Grained(new Color(0.22f, 0.18f, 0.12f));
        var sail = Surfaces.Cloth(new Color(0.20f, 0.19f, 0.17f));
        var rope = Surfaces.Cloth(new Color(0.07f, 0.06f, 0.045f));
        var iron = Surfaces.Metal(new Color(0.05f, 0.05f, 0.055f), 0.4f);
        var pane = Surfaces.Metal(new Color(0.02f, 0.03f, 0.04f), 0.9f);

        foreach (float side in new[] { -1f, 1f })
        {
            for (int s = 0; s < 14; s++)
            {
                float v0 = s / 14f, v1 = (s + 1f) / 14f;
                f.Grid(hull, 44, 3, (i, j) =>
                {
                    Vector3 p = Hull(i / 44f, side * Mathf.Lerp(v0, v1, j / 3f));
                    p.x += side * (1f - j / 3f) * 0.028f;
                    return p;
                }, (i, j) => new Vector2(i * 0.23f, j * 0.05f + s), V(0f, 0.7f, 0.5f), 0.8f + (s % 4) * 0.09f);
            }
            foreach (float v in new[] { 0.62f, 0.82f, 1f })
            {
                var line = new Vector3[33];
                for (int i = 0; i <= 32; i++) line[i] = Hull(i / 32f, side * v) + V(side * 0.035f, 0f, 0f);
                f.Path(v > 0.99f ? trim : wale, line, new[] { v > 0.99f ? 0.075f : 0.048f }, 10);
            }
            var top = new Vector3[33];
            for (int i = 0; i <= 32; i++)
            {
                Vector3 p = Hull(i / 32f, side);
                top[i] = V(p.x * 0.97f, p.y + 0.36f, p.z);
            }
            f.Path(trim, top, new[] { 0.048f }, 10);
            for (int i = 1; i < 32; i++)
            {
                Vector3 p = Hull(i / 32f, side);
                f.Rod(wale, V(p.x * 0.97f, p.y, p.z), V(p.x * 0.97f, p.y + 0.36f, p.z), 0.04f, 0.03f, 8);
            }
        }

        for (int k = -13; k <= 13; k++)
        {
            float x = k * 0.115f;
            var line = new List<Vector3>();
            for (int i = 0; i <= 24; i++)
            {
                float u = i / 24f;
                if (Beam(u) - 0.08f < Mathf.Abs(x)) continue;
                line.Add(V(x, 1.17f + 1.1f * (u - 0.45f) * (u - 0.45f), Mathf.Lerp(-4.4f, 5.9f, u)));
            }
            if (line.Count > 1) f.Path(deck, line.ToArray(), new[] { 0.055f }, 6);
        }

        for (int i = 0; i < 21; i++)
        {
            float x = -1.19f + i * 0.119f;
            float bottom = -0.3f + Mathf.Abs(x) * Mathf.Abs(x) * 0.45f;
            f.Box(hull, V(x, (bottom + 1.55f) * 0.5f, -4.41f), V(0.114f, 1.55f - bottom, 0.08f), Quaternion.identity, 0.012f);
        }
        f.Box(trim, V(0f, 1.57f, -4.42f), V(2.55f, 0.1f, 0.14f), Quaternion.identity, 0.03f);
        f.Box(wale, V(0f, 0.3f, -4.62f), V(0.09f, 1.4f, 0.36f), Quaternion.identity, 0.03f);
        var stem = new Vector3[9];
        for (int i = 0; i <= 8; i++) stem[i] = V(0f, -0.55f + i * 0.34f, 5.55f + Mathf.Sin(i / 8f * Mathf.PI * 0.5f) * 0.55f);
        f.Path(wale, stem, new[] { 0.11f }, 12);

        for (int i = 0; i < 17; i++)
        {
            float x = -0.92f + i * 0.115f;
            foreach (float z in new[] { -3.85f, -1.95f }) f.Box(deck, V(x, 1.75f, z), V(0.108f, 1.08f, 0.07f), Quaternion.identity, 0.012f);
        }
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 16; i++) f.Box(deck, V(s * 0.98f, 1.75f, -3.82f + i * 0.123f), V(0.07f, 1.08f, 0.116f), Quaternion.identity, 0.012f);
            foreach (float z in new[] { -3.35f, -2.45f })
            {
                f.Box(pane, V(s * 1.022f, 1.95f, z), V(0.015f, 0.34f, 0.42f), Quaternion.identity, 0.004f);
                f.Box(trim, V(s * 1.037f, 1.95f, z), V(0.02f, 0.34f, 0.025f), Quaternion.identity, 0.006f);
                f.Box(trim, V(s * 1.037f, 1.95f, z), V(0.02f, 0.025f, 0.42f), Quaternion.identity, 0.006f);
                foreach (float e in new[] { -0.19f, 0.19f }) f.Box(trim, V(s * 1.03f, 1.95f + e, z), V(0.05f, 0.05f, 0.5f), Quaternion.identity, 0.012f);
                foreach (float e in new[] { -0.23f, 0.23f }) f.Box(trim, V(s * 1.03f, 1.95f, z + e), V(0.05f, 0.34f, 0.05f), Quaternion.identity, 0.012f);
            }
        }
        for (int i = 0; i < 20; i++)
        {
            float x = -1.09f + i * 0.115f;
            f.Box(wale, V(x, 2.36f + (1f - x * x / 1.3f) * 0.12f, -2.9f), V(0.114f, 0.06f, 2.3f), Quaternion.identity, 0.015f);
        }
        f.Lathe(iron, V(0.55f, 2.45f, -3.5f), Quaternion.identity, 20, P(0f, 0f), P(0.09f, 0f), P(0.075f, 0.45f), P(0.11f, 0.47f), P(0.11f, 0.52f), P(0f, 0.55f));

        var wheel = V(0f, 1.85f, -1.7f);
        Quaternion up = Quaternion.Euler(90f, 0f, 0f);
        f.Ring(trim, wheel, up, 0.34f, 0.025f, 36);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 0.25f;
            Vector3 d = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
            f.Rod(trim, wheel, wheel + d * 0.44f, 0.018f, 0.014f, 8);
            f.Ball(trim, wheel + d * 0.45f, Vector3.one * 0.027f, 10);
        }
        f.Lathe(wale, V(0f, 1.2f, -1.78f), Quaternion.identity, 16, P(0f, 0f), P(0.14f, 0f), P(0.08f, 0.2f), P(0.07f, 0.65f), P(0f, 0.7f));

        for (int m = 0; m < 2; m++)
        {
            float z = m == 0 ? 0.6f : 3.0f, h = m == 0 ? 7.6f : 6.6f;
            f.Path(trim, new[] { V(0f, 1.1f, z), V(0f, h * 0.55f + 1f, z), V(0f, h + 1f, z - 0.12f) }, new[] { 0.13f, 0.095f, 0.045f }, 16);
            foreach (float y in new[] { 1.5f, 2.4f, 5f }) f.Ring(iron, V(0f, y, z), Quaternion.identity, y > 4f ? 0.1f : 0.13f, 0.014f, 28);
            float boom = m == 0 ? -1.55f : 1.0f;
            f.Rod(trim, V(0f, 2.45f, z), V(0f, 2.6f, boom), 0.065f, 0.05f, 12);
            var roll = new Vector3[25];
            var rad = new float[25];
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f;
                roll[i] = V(Mathf.Sin(i * 1.9f) * 0.025f, Mathf.Lerp(2.6f, 2.75f, t) - Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 0.05f, Mathf.Lerp(z, boom, t));
                rad[i] = 0.07f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 0.09f;
            }
            f.Path(sail, roll, rad, 14);
            for (int i = 1; i < 6; i++) f.Ring(rope, Vector3.Lerp(V(0f, 2.57f, z), V(0f, 2.72f, boom), i / 6f), up, 0.12f, 0.01f, 16);
            f.Rod(trim, V(-1.05f, h - 0.6f, z - 0.05f), V(1.05f, h - 0.6f, z - 0.05f), 0.035f, 0.035f, 10);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 head = V(0f, h + 0.3f, z - 0.08f);
                for (int k = 0; k < 3; k++) f.Rod(rope, V(s * 1.45f, 1.55f, z - 0.55f + k * 0.4f), head, 0.012f, 0.012f, 5);
                Vector3 a = V(s * 1.45f, 1.55f, z - 0.55f), b = V(s * 1.45f, 1.55f, z + 0.25f);
                for (int k = 1; k < 13; k++)
                {
                    float t = k / 15f;
                    f.Rod(rope, Vector3.Lerp(a, head, t), Vector3.Lerp(b, head, t), 0.007f, 0.007f, 4);
                }
                for (int k = 0; k < 3; k++) f.Ball(iron, V(s * 1.45f, 1.53f, z - 0.55f + k * 0.4f), Vector3.one * 0.045f, 8);
            }
        }
        f.Rod(trim, V(0f, 1.6f, 5.4f), V(0f, 2.35f, 7.7f), 0.1f, 0.045f, 12);
        f.Rod(rope, V(0f, 2.35f, 7.7f), V(0f, 7.6f, 3f), 0.012f, 0.012f, 5);
        f.Rod(rope, V(0f, 7.4f, 3f), V(0f, 8.5f, 0.5f), 0.012f, 0.012f, 5);
        f.Rod(rope, V(0f, 8.6f, 0.48f), V(0f, 2.45f, -4.3f), 0.012f, 0.012f, 5);
        f.Rod(rope, V(0f, 2.35f, 7.7f), V(0f, 0.3f, 6f), 0.014f, 0.014f, 5);

        f.Box(deck, V(0f, 1.3f, 1.8f), V(1.0f, 0.2f, 0.9f), Quaternion.identity, 0.03f);
        for (int i = 0; i < 6; i++) f.Box(wale, V(-0.4f + i * 0.16f, 1.42f, 1.8f), V(0.05f, 0.04f, 0.92f), Quaternion.identity, 0.01f);
        foreach (var at in new[] { V(-0.85f, 1.2f, 1.7f), V(0.85f, 1.2f, -0.5f), V(0.7f, 1.2f, -0.95f) })
        {
            f.Lathe(deck, at, Quaternion.identity, 24, P(0f, 0f), P(0.17f, 0f), P(0.21f, 0.16f), P(0.21f, 0.34f), P(0.17f, 0.5f), P(0f, 0.5f));
            foreach (float y in new[] { 0.07f, 0.43f }) f.Ring(iron, at + V(0f, y, 0f), Quaternion.identity, 0.19f, 0.012f, 28);
        }
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 a = V(s * 0.93f, 1.0f, 4.65f);
            f.Rod(iron, a + V(0f, 0.45f, 0f), a + V(0f, -0.35f, 0f), 0.04f, 0.04f, 10);
            f.Path(iron, new[] { a + V(0f, -0.12f, -0.34f), a + V(0f, -0.35f, -0.17f), a + V(0f, -0.38f, 0f), a + V(0f, -0.35f, 0.17f), a + V(0f, -0.12f, 0.34f) }, new[] { 0.012f, 0.045f, 0.055f, 0.045f, 0.012f }, 10);
            f.Ring(iron, a + V(0f, 0.53f, 0f), Quaternion.Euler(0f, 0f, 90f), 0.09f, 0.018f, 20);
        }
        f.Build(ship);
    }

    public static Renderer ShipLantern(Transform ship, Vector3 at, Material lit)
    {
        if (shipGlobe == null)
            shipGlobe = LatheMesh(709, 14, P(0f, -0.08f), P(0.042f, -0.07f), P(0.06f, -0.02f), P(0.055f, 0.04f), P(0.032f, 0.075f), P(0f, 0.075f));
        var g = Obj("ShipGlobe", ship, shipGlobe, lit, false);
        g.transform.localPosition = at;
        return g.GetComponent<Renderer>();
    }

    public static void ShipLanternFrames(Transform ship, List<Vector3> at)
    {
        var f = new Forge(710);
        var iron = Surfaces.Metal(new Color(0.05f, 0.05f, 0.055f), 0.4f);
        foreach (var p in at)
        {
            float s = Mathf.Sign(p.x);
            f.Lathe(iron, p + V(0f, 0.072f, 0f), Quaternion.identity, 12, P(0f, 0f), P(0.072f, 0f), P(0.03f, 0.04f), P(0f, 0.055f));
            f.Lathe(iron, p + V(0f, -0.105f, 0f), Quaternion.identity, 12, P(0f, 0f), P(0.045f, 0f), P(0.055f, 0.03f), P(0f, 0.03f));
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                f.Rod(iron, p + q * V(0f, -0.08f, 0.057f), p + q * V(0f, 0.075f, 0.057f), 0.005f, 0.005f, 5);
            }
            f.Path(iron, new[] { p + V(0f, 0.12f, 0f), p + V(0f, 0.19f, 0f), p + V(-s * 0.1f, 0.17f, 0f) }, new[] { 0.007f }, 6);
        }
        f.Build(ship);
    }

    static float Bump(Vector3 d, float x, float y, float wx, float wy)
    {
        if (d.z < 0f) return 0f;
        float dx = (d.x - x) / wx, dy = (d.y - y) / wy;
        return Mathf.Exp(-dx * dx - dy * dy);
    }

    static void Head(Forge f, Material skin, Material eye, Material hair, Material mouth, int variant)
    {
        const int nu = 48, nv = 36;
        Vector3 c = V(0f, 0.155f, 0.012f);
        f.Grid(skin, nu, nv, (i, j) =>
        {
            float a = Mathf.PI + i * Mathf.PI * 2f / nu, b = -Mathf.PI * 0.5f + j * Mathf.PI / nv;
            Vector3 d = V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b));
            float jaw = d.y < -0.15f ? 1f - Mathf.Clamp01((-d.y - 0.15f) / 0.85f) * 0.35f : 1f;
            Vector3 p = V(d.x * 0.1f * jaw, d.y * 0.138f, d.z * 0.112f);
            float off = -0.026f * (Bump(d, -0.36f, 0.07f, 0.17f, 0.13f) + Bump(d, 0.36f, 0.07f, 0.17f, 0.13f))
                + 0.009f * Bump(d, 0f, 0.24f, 0.55f, 0.09f)
                + 0.015f * Bump(d, 0f, 0.02f, 0.085f, 0.18f)
                + 0.022f * Bump(d, 0f, -0.14f, 0.11f, 0.09f)
                - 0.014f * Bump(d, 0f, -0.42f, 0.25f, 0.06f)
                + 0.007f * Bump(d, 0f, -0.34f, 0.22f, 0.05f)
                + 0.007f * (Bump(d, -0.57f, -0.1f, 0.18f, 0.14f) + Bump(d, 0.57f, -0.1f, 0.18f, 0.14f))
                - 0.009f * (Bump(d, -0.5f, -0.36f, 0.2f, 0.17f) + Bump(d, 0.5f, -0.36f, 0.2f, 0.17f))
                + 0.012f * Bump(d, 0f, -0.68f, 0.2f, 0.13f);
            return c + p + d * off;
        }, (i, j) => new Vector2(i * 0.04f, j * 0.04f), c, 1f);
        foreach (float s in new[] { -1f, 1f })
        {
            f.Ball(eye, V(s * 0.035f, 0.164f, 0.092f), V(0.014f, 0.01f, 0.01f), 14);
            f.Path(skin, new[] { V(s * 0.018f, 0.172f, 0.102f), V(s * 0.036f, 0.179f, 0.107f), V(s * 0.056f, 0.17f, 0.096f) }, new[] { 0.004f, 0.006f, 0.003f }, 6);
            f.Path(skin, new[] { V(s * 0.098f, 0.185f, 0.0f), V(s * 0.112f, 0.175f, -0.005f), V(s * 0.108f, 0.14f, 0.0f), V(s * 0.095f, 0.122f, 0.008f) }, new[] { 0.007f, 0.01f, 0.009f, 0.006f }, 7);
        }
        f.Path(mouth, new[] { V(-0.028f, 0.094f, 0.099f), V(0f, 0.097f, 0.107f), V(0.028f, 0.093f, 0.099f) }, new[] { 0.002f, 0.0035f, 0.002f }, 6);
        f.Path(skin, new[] { V(0f, -0.02f, -0.005f), V(0f, 0.04f, 0f), V(0f, 0.09f, 0.002f) }, new[] { 0.055f, 0.048f, 0.05f }, 16);
        int strands = variant == 3 ? 70 : 130;
        for (int i = 0; i < strands; i++)
        {
            float a = f.Rnd(52f, 308f);
            Quaternion q = Quaternion.Euler(0f, a, 0f);
            float back = Mathf.Clamp01(1f - Mathf.Abs(a - 180f) / 128f);
            float end = variant == 3 ? f.Rnd(0.06f, 0.13f) : variant == 2 ? f.Rnd(-0.06f, 0.08f) : f.Rnd(-0.11f, 0.08f);
            f.Path(hair, new[] {
                c + V(f.Rnd(-0.012f, 0.012f), 0.14f, f.Rnd(-0.01f, 0.02f)),
                c + q * V(0f, f.Rnd(0.1f, 0.125f), 0.075f),
                c + q * V(0f, 0.035f, 0.108f + back * 0.012f),
                c + q * V(f.Rnd(-0.015f, 0.015f), -0.06f, 0.11f),
                V(0f, end, 0f) + q * V(f.Rnd(-0.02f, 0.02f), 0f, f.Rnd(0.095f, 0.13f)) },
                new[] { 0.007f, 0.008f, 0.006f, 0.0035f, 0.0008f }, 4);
        }
        if (variant == 2) f.Ball(hair, V(0f, 0.16f, -0.125f), V(0.055f, 0.052f, 0.045f), 24);
        if (variant == 1)
        {
            var oil = Surfaces.Surf("cloth", new Color(0.17f, 0.13f, 0.035f), 0.55f, 2.5f, 0.6f, 0.01f, true);
            f.Lathe(oil, V(0f, 0.218f, 0.004f), Quaternion.Euler(-9f, 0f, 0f), 36, P(0.185f, -0.022f), P(0.13f, 0.012f), P(0.108f, 0.028f), P(0.104f, 0.07f), P(0.082f, 0.102f), P(0.045f, 0.118f), P(0f, 0.124f));
            f.Ring(oil, V(0f, 0.248f, 0.009f), Quaternion.Euler(-9f, 0f, 0f), 0.108f, 0.006f, 36);
        }
        if (variant == 3)
        {
            var cap = Surfaces.Cloth(new Color(0.06f, 0.055f, 0.05f));
            f.Lathe(cap, V(0f, 0.232f, 0.008f), Quaternion.Euler(-6f, 0f, 0f), 32, P(0.108f, 0f), P(0.128f, 0.022f), P(0.12f, 0.055f), P(0.06f, 0.074f), P(0f, 0.076f));
            f.Box(cap, V(0f, 0.238f, 0.125f), V(0.13f, 0.012f, 0.075f), Quaternion.Euler(8f, 0f, 0f), 0.005f);
        }
    }

    static void Torso(Forge f, Material coat, int variant)
    {
        float[] ys = { 0.3f, 0.45f, 0.65f, 0.85f, 1.0f, 1.14f, 1.3f, 1.42f, 1.5f, 1.555f, 1.6f };
        float[] rx = { 0.245f, 0.22f, 0.19f, 0.165f, 0.15f, 0.165f, 0.205f, 0.228f, 0.19f, 0.082f, 0.062f };
        float[] rz = { 0.19f, 0.17f, 0.145f, 0.125f, 0.105f, 0.118f, 0.14f, 0.128f, 0.105f, 0.07f, 0.058f };
        float wide = variant == 2 ? 1.28f : 1f;
        const int nu = 56, nv = 40;
        f.Grid(coat, nu, nv, (i, j) =>
        {
            float t = j / (float)nv;
            float low = variant == 2 ? 0.05f : 0.3f;
            float y = Mathf.Lerp(low, 1.6f, t);
            int k = 0;
            while (k < ys.Length - 2 && y > ys[k + 1]) k++;
            float u = (y - ys[k]) / (ys[k + 1] - ys[k]);
            float x = Mathf.LerpUnclamped(rx[k], rx[k + 1], Mathf.Max(u, -1.2f)), z = Mathf.LerpUnclamped(rz[k], rz[k + 1], Mathf.Max(u, -1.2f));
            float a = (i % nu) * Mathf.PI * 2f / nu;
            float hang = Mathf.Clamp01((1.05f - y) / 0.75f);
            float fold = 1f + hang * (0.13f * Mathf.Sin(a * 11f + y * 2.3f + variant) + 0.06f * Mathf.Sin(a * 23f - y * 5f))
                + 0.025f * Mathf.Sin(a * 7f + y * 27f) * Mathf.Clamp01(1f - Mathf.Abs(y - 1.05f) * 4f);
            float flare = 1f + hang * (wide - 1f) * 1.6f;
            if (j == 0) y += (Mathf.PerlinNoise(a * 6f, variant * 3.1f) - 0.5f) * 0.16f;
            return V(Mathf.Sin(a) * x * fold * flare, y, Mathf.Cos(a) * z * fold * flare);
        }, (i, j) => new Vector2(i * 0.03f, j * 0.04f), V(0f, 0.9f, 0f), 1f);
    }

    static void Hand(Forge f, Material skin, Vector3 wrist, float side)
    {
        f.Ball(skin, wrist + V(0f, -0.045f, 0.008f), V(0.022f, 0.052f, 0.037f), 16);
        for (int i = 0; i < 4; i++)
        {
            float z = -0.018f + i * 0.018f;
            float len = i == 1 || i == 2 ? 0.115f : 0.095f;
            f.Path(skin, new[] { wrist + V(0f, -0.07f, z), wrist + V(-side * 0.004f, -0.07f - len * 0.45f, z * 1.18f), wrist + V(-side * 0.013f, -0.07f - len * 0.75f, z * 1.28f), wrist + V(-side * 0.028f, -0.07f - len, z * 1.34f) }, new[] { 0.0095f, 0.0083f, 0.007f, 0.0045f }, 7);
        }
        f.Path(skin, new[] { wrist + V(0f, -0.025f, 0.025f), wrist + V(-side * 0.008f, -0.065f, 0.052f), wrist + V(-side * 0.02f, -0.1f, 0.056f) }, new[] { 0.015f, 0.01f, 0.006f }, 8);
    }

    static Set Build(int variant)
    {
        var set = new Set();
        var f = new Forge(720 + variant);
        Color[] coats = { new Color(0.035f, 0.05f, 0.07f), new Color(0.15f, 0.115f, 0.03f), new Color(0.055f, 0.045f, 0.06f), new Color(0.06f, 0.055f, 0.045f) };
        var coat = Surfaces.Surf("cloth", coats[variant], variant == 1 ? 0.55f : 0.3f, 2.5f, 0.9f, 0.015f, true);
        var trim = Surfaces.Surf("cloth", coats[variant] * 0.55f, 0.35f, 2.5f, 0.9f, 0.015f);
        var skin = Surfaces.Surf("plaster", new Color(0.20f, 0.25f, 0.24f), 0.5f, 6f, 0.5f, 0.004f);
        var hair = Surfaces.Flat(new Color(0.012f, 0.016f, 0.015f), 0.55f);
        var weed = Surfaces.Flat(new Color(0.025f, 0.055f, 0.025f), 0.6f);
        var boot = Surfaces.Metal(new Color(0.02f, 0.018f, 0.016f), 0.5f);
        var button = Surfaces.Metal(new Color(0.12f, 0.095f, 0.05f), 0.7f);

        Torso(f, coat, variant);
        foreach (float s in new[] { -1f, 1f })
        {
            f.Path(coat, new[] { V(s * 0.15f, 1.445f, 0f), V(s * 0.245f, 1.4f, 0f), V(s * 0.3f, 1.25f, -0.008f), V(s * 0.318f, 1.09f, -0.015f), V(s * 0.322f, 0.95f, 0.012f), V(s * 0.318f, 0.8f, 0.04f), V(s * 0.316f, 0.72f, 0.052f) },
                new[] { 0.078f, 0.075f, 0.063f, 0.054f, 0.049f, 0.042f, 0.046f }, 18);
            f.Ring(trim, V(s * 0.3165f, 0.73f, 0.05f), Quaternion.Euler(-9f, 0f, 0f), 0.043f, 0.009f, 24);
            for (int i = 0; i < 3; i++) f.Ring(trim, V(s * 0.32f, 1.06f - i * 0.022f, -0.012f + i * 0.008f), Quaternion.Euler(6f - i * 7f, 0f, s * 6f), 0.052f - i * 0.002f, 0.0055f, 20);
            f.Path(skin, new[] { V(s * 0.316f, 0.75f, 0.047f), V(s * 0.315f, 0.66f, 0.06f) }, new[] { 0.029f, 0.026f }, 12);
            Hand(f, skin, V(s * 0.315f, 0.665f, 0.058f), s);
            f.Path(trim, new[] { V(s * 0.095f, 0.62f, 0f), V(s * 0.1f, 0.36f, 0.012f), V(s * 0.102f, 0.1f, 0f) }, new[] { 0.083f, 0.063f, 0.054f }, 14);
            f.Lathe(boot, V(s * 0.102f, 0f, 0f), Quaternion.identity, 20, P(0f, 0f), P(0.064f, 0.004f), P(0.062f, 0.1f), P(0.07f, 0.17f), P(0f, 0.175f));
            f.Box(boot, V(s * 0.102f, 0.04f, 0.075f), V(0.115f, 0.078f, 0.14f), Quaternion.identity, 0.037f);
            f.Path(trim, new[] { V(s * 0.035f, 1.555f, 0.066f), V(s * 0.095f, 1.515f, 0.1f), V(s * 0.07f, 1.4f, 0.138f), V(s * 0.014f, 1.25f, 0.147f) }, new[] { 0.014f, 0.022f, 0.016f, 0.006f }, 8);
        }
        if (variant != 2)
        {
            f.Path(trim, new[] { V(0.012f, 1.25f, 0.146f), V(0.014f, 1.02f, 0.112f), V(0.016f, 0.7f, 0.178f), V(0.018f, 0.36f, 0.215f) }, new[] { 0.009f }, 8);
            for (int i = 0; i < 4; i++)
            {
                float y = 1.2f - i * 0.11f;
                f.Ball(button, V(0.04f, y, i == 0 ? 0.138f : i == 1 ? 0.125f : 0.113f), V(0.015f, 0.015f, 0.008f), 12);
            }
        }
        if (variant == 0 || variant == 3)
        {
            f.Path(boot, Loop(1.0f, 0.163f, 0.117f), new[] { 0.018f }, 8);
            f.Box(button, V(0f, 1.0f, 0.132f), V(0.055f, 0.045f, 0.012f), Quaternion.identity, 0.006f);
        }
        if (variant == 3)
        {
            var apron = Surfaces.Surf("cloth", new Color(0.14f, 0.13f, 0.10f), 0.2f, 2.5f, 1f, 0.015f, true);
            f.Grid(apron, 10, 24, (i, j) =>
            {
                float t = j / 24f, x = (i / 10f - 0.5f) * Mathf.Lerp(0.36f, 0.2f, t);
                float y = Mathf.Lerp(0.42f, 1.32f, t);
                return V(x, y, Mathf.Lerp(0.235f, 0.158f, Mathf.Sqrt(t)) - x * x * 1.3f + 0.01f * Mathf.Sin(i * 2.1f + j * 0.4f));
            }, (i, j) => new Vector2(i * 0.04f, j * 0.04f), V(0f, 0.9f, -1f), 1f);
        }
        if (variant == 2)
        {
            f.Path(trim, new[] { V(-0.2f, 1.45f, 0.06f), V(-0.1f, 1.35f, 0.14f), V(0f, 1.2f, 0.158f), V(0.1f, 1.35f, 0.14f), V(0.2f, 1.45f, 0.06f) }, new[] { 0.035f, 0.045f, 0.022f, 0.045f, 0.035f }, 10);
            f.Path(trim, Loop(1.0f, 0.158f, 0.112f), new[] { 0.02f }, 8);
        }
        for (int i = 0; i < 9; i++)
        {
            float a = f.Rnd(0f, 360f);
            Quaternion q = Quaternion.Euler(0f, a, 0f);
            float r = f.Rnd(0.19f, 0.24f);
            var pts = new Vector3[8];
            var rad = new float[8];
            for (int k = 0; k < 8; k++)
            {
                float t = k / 7f;
                pts[k] = q * V(Mathf.Sin(t * 9f + i) * 0.022f, Mathf.Lerp(1.43f, f.Rnd(0.45f, 0.75f), t), Mathf.Lerp(0.11f, r, Mathf.Sin(t * Mathf.PI * 0.6f)));
                rad[k] = Mathf.Lerp(0.011f, 0.002f, t);
            }
            f.Path(weed, pts, rad, 5);
        }
        set.body = f.Meshes(out set.bodyMats);

        var h = new Forge(740 + variant);
        Head(h, skin, Surfaces.Flat(new Color(0.55f, 0.62f, 0.58f), 0.9f), hair, hair, variant);
        set.head = h.Meshes(out set.headMats);

        var far = new Forge(760 + variant);
        float spread = variant == 2 ? 1.35f : 1f;
        far.Lathe(coat, Vector3.zero, Quaternion.identity, 14, P(0f, 0.04f), P(0.21f * spread, 0.08f), P(0.2f * spread, 0.45f), P(0.155f, 0.95f), P(0.19f, 1.25f), P(0.23f, 1.42f), P(0.08f, 1.55f), P(0f, 1.6f));
        foreach (float s in new[] { -1f, 1f })
            far.Path(coat, new[] { V(s * 0.19f, 1.43f, 0f), V(s * 0.31f, 1.15f, 0f), V(s * 0.32f, 0.72f, 0.05f), V(s * 0.315f, 0.55f, 0.06f) }, new[] { 0.075f, 0.055f, 0.04f, 0.012f }, 7);
        set.farBody = far.Meshes(out set.farBodyMats);
        var fh = new Forge(780 + variant);
        fh.Ball(skin, V(0f, 0.155f, 0.012f), V(0.098f, 0.135f, 0.11f), 12);
        fh.Ball(hair, V(0f, 0.18f, -0.02f), V(0.115f, 0.13f, 0.11f), 12);
        set.farHead = fh.Meshes(out set.farHeadMats);
        return set;
    }

    static Vector3[] Loop(float y, float rx, float rz)
    {
        var p = new Vector3[33];
        for (int i = 0; i <= 32; i++)
        {
            float a = i * Mathf.PI * 2f / 32f;
            p[i] = V(Mathf.Sin(a) * rx, y, Mathf.Cos(a) * rz);
        }
        return p;
    }

    static void Put(Transform parent, Mesh[] meshes, Material[] mats, List<Renderer> list)
    {
        for (int i = 0; i < meshes.Length; i++)
            list.Add(Obj("Part", parent, meshes[i], mats[i], false).GetComponent<Renderer>());
    }

    public static GameObject Figure(Transform parent, out Transform head)
    {
        int variant = nextFigure++ % Variants;
        var set = figures[variant];
        if (set == null || set.body[0] == null) figures[variant] = set = Build(variant);
        var root = new GameObject("Figure");
        root.transform.SetParent(parent, false);
        head = new GameObject("HeadPivot").transform;
        head.SetParent(root.transform, false);
        head.localPosition = V(0f, 1.56f, 0f);
        var near = new List<Renderer>();
        var far = new List<Renderer>();
        Put(root.transform, set.body, set.bodyMats, near);
        Put(head, set.head, set.headMats, near);
        Put(root.transform, set.farBody, set.farBodyMats, far);
        Put(head, set.farHead, set.farHeadMats, far);
        var lod = root.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.07f, near.ToArray()), new LOD(0.002f, far.ToArray()) });
        lod.RecalculateBounds();
        return root;
    }
}
