using UnityEngine;

public static partial class World
{
    static readonly Mesh[][] crowMeshes = new Mesh[4][];
    static readonly Material[][] crowMats = new Material[4][];
    static int crowCount;

    static void Scarecrow(Transform w)
    {
        int v = crowCount++ % 4;
        if (crowMeshes[v] == null || crowMeshes[v][0] == null) crowMeshes[v] = BuildCrow(v).Meshes(out crowMats[v]);
        Forge.Attach(w, crowMeshes[v], crowMats[v]);
    }

    static Forge BuildCrow(int variant)
    {
        var f = new Forge(700 + variant * 13);
        Material wood = Surfaces.Grained(new Color(0.17f, 0.13f, 0.1f)), straw = Surfaces.Cloth(new Color(0.42f, 0.33f, 0.15f));
        Material sack = Surfaces.Surf("cloth", new Color(0.32f, 0.25f, 0.16f), 0.03f, 6f, 1.4f, 0.02f, true);
        Material coat = Surfaces.Surf("cloth", new Color(0.06f, 0.05f, 0.045f), 0.03f, 5f, 1.4f, 0.02f, true);
        Material patch = Surfaces.Surf("cloth", new Color(0.19f, 0.09f, 0.06f), 0.03f, 6f, 1.4f, 0.02f, true);
        Material trouser = Surfaces.Surf("cloth", new Color(0.09f, 0.09f, 0.1f), 0.03f, 5f, 1.4f, 0.02f, true);
        float lean = (variant - 1.5f) * 0.04f;

        f.Path(wood, new[] { new Vector3(0f, -0.1f, -0.04f), new Vector3(0.03f, 0.4f, -0.07f), new Vector3(-0.02f, 0.95f, -0.08f), new Vector3(0.01f, 1.4f, -0.06f), new Vector3(lean, 1.8f, -0.03f) }, new[] { 0.065f, 0.055f, 0.052f, 0.045f, 0.032f }, 12);
        for (int i = 0; i < 26; i++)
        {
            float a = f.Rnd(0f, 6.28f), y = f.Rnd(0f, 0.7f);
            Vector3 o = new Vector3(Mathf.Sin(a) * 0.055f, y, Mathf.Cos(a) * 0.055f - 0.06f);
            f.Rod(wood, o, o + new Vector3(0f, f.Rnd(0.08f, 0.24f), 0f), 0.008f, 0.001f, 4);
        }

        var hands = new[] { new Vector3(-0.95f, 1.28f + variant * 0.05f, 0.12f), new Vector3(0.9f, 1.7f - variant * 0.08f, 0.2f) };
        foreach (var hand in hands)
        {
            float s = Mathf.Sign(hand.x);
            Vector3 shoulder = new Vector3(s * 0.18f, 1.55f, -0.04f), elbow = new Vector3(s * 0.55f, hand.y * 0.5f + 0.8f, f.Rnd(-0.05f, 0.08f));
            f.Path(wood, new[] { new Vector3(0f, 1.58f, -0.06f), shoulder, elbow, hand }, new[] { 0.042f, 0.036f, 0.027f, 0.018f }, 10);
            Vector3[] spine = { shoulder, Vector3.Lerp(shoulder, elbow, 0.55f), elbow, Vector3.Lerp(elbow, hand, 0.72f) };
            f.Path(coat, spine, new[] { 0.11f, 0.082f, 0.076f, 0.062f }, 18);
            for (int i = 0; i < 18; i++)
            {
                float u = f.Rnd(0.05f, 0.98f);
                Vector3 top = u < 0.5f ? Vector3.Lerp(shoulder, elbow, u * 2f) : Vector3.Lerp(elbow, spine[3], u * 2f - 1f);
                Strip(f, coat, top + Vector3.down * 0.04f, f.Rnd(0.1f, 0.42f), f.Rnd(0.04f, 0.1f), Vector3.forward);
            }
            for (int k = 0; k < 3; k++) f.Ring(straw, spine[3] + new Vector3(s * k * 0.014f, 0f, 0f), Quaternion.FromToRotation(Vector3.up, hand - elbow), 0.058f, 0.008f, 16);
            for (int i = 0; i < 4; i++)
            {
                Vector3 knuckle = hand + new Vector3(s * f.Rnd(0.07f, 0.13f), f.Rnd(-0.02f, 0.06f), (i - 1.5f) * 0.05f);
                Vector3 mid = knuckle + new Vector3(s * f.Rnd(0.02f, 0.09f), -f.Rnd(0.05f, 0.1f), f.Rnd(-0.02f, 0.05f));
                f.Path(wood, new[] { hand, knuckle, mid, mid + new Vector3(s * f.Rnd(-0.03f, 0.03f), -f.Rnd(0.08f, 0.15f), f.Rnd(0f, 0.08f)) }, new[] { 0.013f, 0.011f, 0.008f, 0.001f }, 7);
                f.Ball(wood, knuckle, Vector3.one * 0.014f, 8);
                f.Ball(wood, mid, Vector3.one * 0.011f, 8);
            }
            for (int i = 0; i < 70; i++)
            {
                Vector3 end = hand + new Vector3(s * f.Rnd(-0.06f, 0.13f), -f.Rnd(0.02f, 0.3f), f.Rnd(-0.11f, 0.11f));
                f.Path(straw, new[] { hand - new Vector3(s * 0.08f, 0f, 0f), Vector3.Lerp(hand, end, 0.35f) + Y(0.03f), end }, new[] { 0.0045f, 0.0035f, 0.0008f }, 4);
            }
        }

        System.Func<float, float, Vector3> torso = (a, t) =>
        {
            float rx = Mathf.Lerp(0.16f, 0.25f, t) * (t > 0.88f ? Mathf.Lerp(1f, 0.35f, (t - 0.88f) / 0.12f) : 1f);
            float rz = rx * 0.66f;
            float fold = 1f + Mathf.Sin(a * 13f + t * 4f + variant) * 0.055f * (1f - t * 0.5f) + (Mathf.PerlinNoise(a * 3f + variant, t * 7f) - 0.5f) * 0.22f;
            return new Vector3(Mathf.Sin(a) * rx * fold, Mathf.Lerp(0.82f, 1.66f, t), Mathf.Cos(a) * rz * fold - 0.04f);
        };
        f.Grid(coat, 52, 26, (i, j) => torso(0.3f + i / 52f * (Mathf.PI * 2f - 0.6f), j / 26f), (i, j) => new Vector2(i * 0.03f, j * 0.03f), new Vector3(0f, 1.2f, -0.04f), 1f);
        f.Grid(sack, 12, 20, (i, j) => Vector3.Lerp(torso(-0.34f, j / 22f), torso(0.34f, j / 22f), i / 12f) - new Vector3(0f, 0f, 0.035f + Mathf.Sin(i / 12f * Mathf.PI) * 0.01f), (i, j) => new Vector2(i * 0.02f, j * 0.03f), new Vector3(0f, 1.2f, -1f), 0.8f);
        foreach (float s in new[] { -1f, 1f })
        {
            var lapel = new Vector3[9];
            for (int i = 0; i <= 8; i++) lapel[i] = torso(s * 0.32f, i / 8f) + new Vector3(0f, 0f, 0.008f);
            f.Path(coat, lapel, new[] { 0.022f }, 8);
        }
        for (int i = 0; i < 4; i++)
        {
            Vector3 b = torso(0.4f, 0.22f + i * 0.17f) + new Vector3(0f, 0f, 0.02f);
            f.Lathe(wood, b, Quaternion.Euler(90f, 0f, 0f), 14, P2(0f, 0f), P2(0.026f, 0f), P2(0.026f, 0.009f), P2(0.016f, 0.012f), P2(0f, 0.008f));
        }
        for (int i = 0; i < 3; i++)
        {
            float a = i == 0 ? -0.95f : (i == 1 ? 1.15f : 2.9f), t = 0.25f + i * 0.2f;
            System.Func<float, float, Vector3> P = (u, v) => torso(a + u * 0.42f, t + v * 0.17f) + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.014f;
            f.Grid(patch, 8, 8, (x, y) => P(x / 8f, y / 8f), (x, y) => new Vector2(x * 0.02f, y * 0.02f), new Vector3(0f, 1.2f, -0.04f), 1f);
            for (int k = 0; k <= 5; k++)
                foreach (var e in new[] { new Vector4(k / 5f, 0f, 0f, 0.14f), new Vector4(k / 5f, 1f, 0f, 0.14f), new Vector4(0f, k / 5f, 0.14f, 0f), new Vector4(1f, k / 5f, 0.14f, 0f) })
                    f.Rod(straw, P(e.x - e.z, e.y - e.w), P(e.x + e.z, e.y + e.w), 0.0035f, 0.0035f, 4);
        }
        for (int i = 0; i < 46; i++)
        {
            float a = 0.3f + i / 46f * (Mathf.PI * 2f - 0.6f);
            Strip(f, coat, torso(a, 0.1f), f.Rnd(0.22f, 0.7f), f.Rnd(0.05f, 0.11f), new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
        }
        foreach (float y in new[] { 0.96f, 0.985f, 1.01f })
        {
            var belt = new Vector3[33];
            for (int i = 0; i <= 32; i++) belt[i] = torso(i / 32f * Mathf.PI * 2f, (y - 0.82f) / 0.84f) * 1f + new Vector3(Mathf.Sin(i / 32f * Mathf.PI * 2f), 0f, Mathf.Cos(i / 32f * Mathf.PI * 2f)) * 0.022f;
            f.Path(straw, belt, new[] { 0.012f }, 8);
        }
        f.Path(straw, new[] { new Vector3(0.09f, 0.98f, 0.14f), new Vector3(0.13f, 0.8f, 0.17f), new Vector3(0.1f, 0.62f, 0.15f) }, new[] { 0.012f }, 8);

        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 hip = new Vector3(s * 0.09f, 0.88f, -0.05f), knee = new Vector3(s * 0.14f + lean, 0.52f, 0.03f), ankle = new Vector3(s * 0.11f, 0.2f + (s > 0f ? variant * 0.03f : 0f), 0f);
            f.Path(trouser, new[] { hip, Vector3.Lerp(hip, knee, 0.5f), knee, Vector3.Lerp(knee, ankle, 0.5f), ankle }, new[] { 0.092f, 0.08f, 0.062f, 0.07f, 0.052f }, 18);
            f.Ring(straw, ankle + Y(0.02f), Quaternion.identity, 0.054f, 0.011f, 18);
            for (int i = 0; i < 55; i++)
            {
                Vector3 end = ankle + new Vector3(f.Rnd(-0.1f, 0.1f), -f.Rnd(0.05f, 0.2f), f.Rnd(-0.1f, 0.1f));
                f.Path(straw, new[] { ankle + Y(0.05f), end }, new[] { 0.0045f, 0.0008f }, 4);
            }
        }

        Vector3 c = new Vector3(0.04f + lean, 1.92f, 0.01f);
        Quaternion tilt = Quaternion.Euler(12f, -6f + variant * 3f, variant % 2 == 0 ? 17f : -14f);
        System.Func<float, float, Vector3> head = (a, b) =>
        {
            Vector3 d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b));
            float r = 1f + (Mathf.PerlinNoise(a * 2.2f + variant, b * 3f) - 0.5f) * 0.22f + Mathf.Sin(a * 17f) * Mathf.Max(0f, -Mathf.Sin(b) - 0.45f) * 0.2f;
            foreach (float s in new[] { -1f, 1f })
                r -= 0.22f * Mathf.Exp(-(Mathf.Pow((d.x - s * 0.36f) / 0.17f, 2f) + Mathf.Pow((d.y - 0.14f) / 0.14f, 2f))) * Mathf.Max(0f, d.z);
            return Vector3.Scale(d, new Vector3(0.19f, 0.225f, 0.175f)) * r;
        };
        System.Func<float, float, float, Vector3> onHead = (a, b, lift) => c + tilt * (head(a, b) * (1f + lift));
        f.Grid(sack, 56, 40, (i, j) => onHead(i / 56f * Mathf.PI * 2f - Mathf.PI, j / 40f * Mathf.PI - Mathf.PI * 0.5f, 0f), (i, j) => new Vector2(i * 0.022f, j * 0.017f), c, 1f);
        var seam = new Vector3[25];
        for (int i = 0; i <= 24; i++) seam[i] = onHead(0.14f, -1.3f + i * 0.11f, 0.012f);
        f.Path(wood, seam, new[] { 0.004f }, 5);
        for (int i = 1; i < 24; i += 2) f.Rod(straw, onHead(0.03f, -1.3f + i * 0.11f, 0.03f), onHead(0.25f, -1.26f + i * 0.11f, 0.03f), 0.0035f, 0.0035f, 4);
        foreach (float s in new[] { -1f, 1f })
        {
            f.Ball(mBlack, onHead(s * 0.39f, 0.14f, 0.015f), new Vector3(0.034f, 0.028f, 0.014f), 14);
            f.Ball(Surfaces.Glow(new Color(0.9f, 0.55f, 0.2f)), onHead(s * 0.39f, 0.14f, 0.1f), Vector3.one * (s < 0f ? 0.008f : 0.006f), 8);
            var brow = new Vector3[7];
            for (int i = 0; i <= 6; i++) brow[i] = onHead(s * (0.18f + i * 0.075f), 0.31f - (i - 3) * (i - 3) * 0.008f, 0.05f);
            f.Path(sack, brow, new[] { 0.006f, 0.013f, 0.016f, 0.017f, 0.016f, 0.012f, 0.005f }, 7);
        }
        var mouth = new Vector3[17];
        for (int i = 0; i <= 16; i++)
        {
            float a = -0.7f + i * 0.0875f;
            mouth[i] = onHead(a, -0.5f + a * a * 0.42f + (i % 2) * 0.07f, 0.04f);
            if (i > 0 && i < 16)
            {
                float base_ = -0.5f + a * a * 0.42f + 0.035f;
                f.Rod(straw, onHead(a, base_ + 0.11f, 0.035f), onHead(a + 0.02f, base_ - 0.11f, 0.035f), 0.004f, 0.004f, 5);
            }
        }
        f.Path(mBlack, mouth, new[] { 0.008f }, 6);

        for (int k = 0; k < 4; k++) f.Ring(straw, c + tilt * Y(-0.2f - k * 0.016f), tilt, 0.092f - k * 0.004f, 0.012f, 24);
        f.Path(straw, new[] { c + tilt * new Vector3(0.05f, -0.22f, 0.08f), c + tilt * new Vector3(0.09f, -0.45f, 0.19f), c + new Vector3(0.1f, -0.75f, 0.2f) }, new[] { 0.013f }, 8);
        for (int i = 0; i < 110; i++)
        {
            Quaternion q = Quaternion.Euler(0f, f.Rnd(0f, 360f), 0f);
            Vector3 root = c + tilt * (q * new Vector3(0f, -0.2f, 0.07f));
            f.Path(straw, new[] { root, root + q * new Vector3(0f, -f.Rnd(0.03f, 0.16f), f.Rnd(0.04f, 0.14f)) }, new[] { 0.004f, 0.0007f }, 4);
        }

        System.Func<float, float, Vector3> brim = (a, t) =>
        {
            float r = Mathf.Lerp(0.15f, 0.36f + Mathf.PerlinNoise(a * 3f, variant) * 0.08f - 0.04f, t);
            float y = 0.13f - t * t * 0.07f + Mathf.Sin(a * 3f + variant) * 0.035f * t;
            return c + tilt * new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        };
        f.Grid(coat, 48, 6, (i, j) => brim(i / 48f * Mathf.PI * 2f, j / 6f), (i, j) => new Vector2(i * 0.03f, j * 0.03f), c + tilt * Y(-2f), 1f);
        var crown = new[] { c + tilt * Y(0.12f), c + tilt * Y(0.22f), c + tilt * new Vector3(0.02f, 0.34f, -0.03f), c + tilt * new Vector3(0.09f, 0.43f, -0.08f), c + tilt * new Vector3(0.18f, 0.44f, -0.12f) };
        f.Path(coat, crown, new[] { 0.165f, 0.135f, 0.09f, 0.045f, 0.006f }, 28);
        f.Ring(patch, c + tilt * Y(0.165f), tilt, 0.158f, 0.02f, 32);
        return f;
    }

    static void Strip(Forge f, Material m, Vector3 top, float len, float width, Vector3 face)
    {
        face.y = 0f; face.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, face);
        float wave = f.Rnd(0f, 6f), drift = f.Rnd(-0.04f, 0.04f), flare = f.Rnd(0.01f, 0.09f);
        f.Grid(m, 4, 8, (i, j) =>
        {
            float v = j / 8f, u = i / 4f - 0.5f;
            float w = width * (1f - v * 0.75f) * (j == 8 ? 0.15f + Mathf.Abs(u) * 1.4f : 1f);
            return top + Vector3.down * (len * v * (j == 8 ? 1f - 0.12f * (i % 2) : 1f)) + side * (u * w + drift * v) + face * (flare * v + Mathf.Sin(v * 7f + wave + u * 4f) * 0.014f * v);
        }, (i, j) => new Vector2(i * 0.02f, j * len * 0.1f), top - face, f.Rnd(0.75f, 1.15f));
    }
}
