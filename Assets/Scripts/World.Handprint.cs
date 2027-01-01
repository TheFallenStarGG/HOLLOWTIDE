using UnityEngine;

public static partial class World
{
    static Material handPaint;
    static Mesh handMesh;

    static float Capsule(Vector2 p, Vector2 a, Vector2 b, float ra, float rb)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - a - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
    }

    static Texture2D HandTexture()
    {
        const int n = 512;
        var px = new Color32[n * n];
        Vector2[] fingers =
        {
            new Vector2(0.37f, 0.52f), new Vector2(0.31f, 0.65f), new Vector2(0.27f, 0.79f),
            new Vector2(0.46f, 0.55f), new Vector2(0.45f, 0.72f), new Vector2(0.44f, 0.90f),
            new Vector2(0.56f, 0.54f), new Vector2(0.59f, 0.70f), new Vector2(0.61f, 0.86f),
            new Vector2(0.64f, 0.49f), new Vector2(0.71f, 0.60f), new Vector2(0.77f, 0.72f),
            new Vector2(0.36f, 0.31f), new Vector2(0.24f, 0.40f), new Vector2(0.15f, 0.52f)
        };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x / (float)n, y / (float)n);
                float wob = (Mathf.PerlinNoise(p.x * 34f, p.y * 34f) - 0.5f) * 0.022f;
                float palm = Capsule(p, new Vector2(0.46f, 0.25f), new Vector2(0.50f, 0.41f), 0.135f, 0.165f);
                palm = Mathf.Min(palm, Capsule(p, new Vector2(0.38f, 0.43f), new Vector2(0.63f, 0.42f), 0.07f, 0.065f));
                float d = palm;
                float joint = 1f;
                for (int k = 0; k < 5; k++)
                {
                    float r = k == 4 ? 0.066f : (k == 3 ? 0.043f : 0.052f);
                    for (int s = 0; s < 2; s++)
                    {
                        Vector2 a = fingers[k * 3 + s], b = fingers[k * 3 + s + 1];
                        float c = Capsule(p, a, b, r * (1f - s * 0.12f), r * (0.88f - s * 0.16f));
                        if (c < d) d = c;
                    }
                    for (int s = 0; s < 2; s++)
                    {
                        float dist = Vector2.Distance(p, fingers[k * 3 + s]);
                        if (dist < r * 1.4f)
                        {
                            Vector2 dir = (fingers[k * 3 + s + 1] - fingers[k * 3 + s]).normalized;
                            float line = Mathf.Abs(Vector2.Dot(p - fingers[k * 3 + s], dir));
                            joint = Mathf.Min(joint, Mathf.Lerp(0.15f, 1f, Mathf.Clamp01(line / 0.014f)));
                        }
                    }
                }
                float cover = Mathf.Clamp01(0.5f - (d + wob) * 140f);
                float grain = Mathf.PerlinNoise(p.x * 11f + 5f, p.y * 11f) * 0.6f + Mathf.PerlinNoise(p.x * 60f, p.y * 60f + 9f) * 0.4f;
                float ridge = 0.78f + 0.22f * Mathf.Sin((p.x * 0.4f + p.y + Mathf.PerlinNoise(p.x * 6f, p.y * 6f) * 0.12f) * 430f);
                float crease = 1f;
                crease *= Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(Mathf.Abs(Capsule(p, new Vector2(0.38f, 0.43f), new Vector2(0.62f, 0.39f), 0f, 0f)) / 0.014f));
                crease *= Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(Mathf.Abs(Capsule(p, new Vector2(0.37f, 0.40f), new Vector2(0.47f, 0.20f), 0f, 0f)) / 0.014f));
                float hollow = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Vector2.Distance(p, new Vector2(0.51f, 0.32f)) / 0.12f));
                float v = cover * Mathf.Clamp01(0.35f + grain) * ridge * crease * joint * hollow;
                for (int k = 0; k < 4; k++)
                {
                    float dx = 0.34f + k * 0.1f + Mathf.Sin(p.y * 31f + k) * 0.006f;
                    float len = 0.08f + ((k * 37) % 5) * 0.025f;
                    if (p.y < 0.2f && p.y > 0.2f - len)
                        v = Mathf.Max(v, Mathf.Clamp01((0.014f - Mathf.Abs(p.x - dx)) * 120f) * 0.6f);
                    v = Mathf.Max(v, Mathf.Clamp01((0.02f - Vector2.Distance(p, new Vector2(dx, 0.2f - len))) * 120f) * 0.7f);
                }
                byte g = (byte)(Mathf.Clamp01(v) * 255f);
                px[y * n + x] = new Color32(g, g, g, g);
            }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply(true, true);
        return tex;
    }

    static void Handprint(Transform p, Vector3 lp, float yaw, float roll)
    {
        if (handPaint == null) handPaint = Surfaces.Additive(HandTexture(), new Color(0.35f, 1.5f, 1.0f, 1f));
        if (handMesh == null)
        {
            handMesh = new Mesh { name = "Handprint" };
            handMesh.vertices = new[] { new Vector3(-0.17f, -0.13f, 0f), new Vector3(0.17f, -0.13f, 0f), new Vector3(0.17f, 0.21f, 0f), new Vector3(-0.17f, 0.21f, 0f) };
            handMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            handMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            handMesh.triangles = yaw > 45f ? new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 } : new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            handMesh.RecalculateNormals();
            handMesh.RecalculateBounds();
        }
        var h = Grp("Hand", p);
        h.localPosition = lp;
        h.localRotation = Quaternion.Euler(0f, yaw, roll);
        var q = Grp("Print", h);
        q.localPosition = new Vector3(0f, 0f, yaw > 45f ? 0.012f : -0.012f);
        q.gameObject.AddComponent<MeshFilter>().sharedMesh = handMesh;
        var r = q.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = handPaint;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
