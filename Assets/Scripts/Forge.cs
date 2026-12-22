using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Forge
{
    class Part
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();
    }

    readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
    readonly System.Random rng;

    public Forge(int seed) { rng = new System.Random(seed); }

    public float Rnd(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }

    Part Of(Material m)
    {
        Part p;
        if (!parts.TryGetValue(m, out p)) parts[m] = p = new Part();
        return p;
    }

    public void Grid(Material m, int nu, int nv, System.Func<int, int, Vector3> at, System.Func<int, int, Vector2> uv, Vector3 centre, float tone)
    {
        var p = Of(m);
        int start = p.V.Count;
        var pos = new Vector3[(nu + 1) * (nv + 1)];
        for (int j = 0; j <= nv; j++)
            for (int i = 0; i <= nu; i++) pos[j * (nu + 1) + i] = at(i, j);
        var nrm = new Vector3[pos.Length];
        var tris = new List<int>();
        float facing = 0f;
        for (int j = 0; j < nv; j++)
            for (int i = 0; i < nu; i++)
            {
                int a = j * (nu + 1) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                int[] q = { a, c, b, b, c, d };
                for (int k = 0; k < 6; k += 3)
                {
                    Vector3 n = Vector3.Cross(pos[q[k + 1]] - pos[q[k]], pos[q[k + 2]] - pos[q[k]]);
                    facing += Vector3.Dot(n, (pos[q[k]] + pos[q[k + 1]] + pos[q[k + 2]]) / 3f - centre);
                    for (int e = 0; e < 3; e++) { nrm[q[k + e]] += n; tris.Add(q[k + e]); }
                }
            }
        bool flip = facing < 0f;
        for (int i = 0; i < pos.Length; i++)
        {
            p.V.Add(pos[i]);
            p.N.Add((flip ? -nrm[i] : nrm[i]).normalized);
            p.U.Add(uv(i % (nu + 1), i / (nu + 1)));
            float g = tone * (0.86f + 0.28f * Mathf.PerlinNoise(pos[i].x * 5.3f + pos[i].y * 2.1f + 11f, pos[i].z * 5.3f + pos[i].y * 3.7f + 7f));
            p.C.Add(new Color(g, g, g, 1f));
        }
        for (int i = 0; i < tris.Count; i += 3)
        {
            p.T.Add(start + tris[i]);
            p.T.Add(start + tris[flip ? i + 2 : i + 1]);
            p.T.Add(start + tris[flip ? i + 1 : i + 2]);
        }
    }

    public void Box(Material m, Vector3 c, Vector3 s, Quaternion r, float radius = 0.012f, float rough = 0f)
    {
        Vector3 h = s * 0.5f;
        float rad = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
        Vector3 inner = h - Vector3.one * rad;
        float tone = Rnd(0.82f, 1.12f);
        int longAxis = s.x >= s.y && s.x >= s.z ? 0 : (s.y >= s.z ? 1 : 2);
        for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int a = (axis + 1) % 3, b = (axis + 2) % 3;
                float[] sa = Cuts(h[a], rad, rough), sb = Cuts(h[b], rad, rough);
                System.Func<int, int, Vector3> local = (i, j) =>
                {
                    Vector3 v = Vector3.zero;
                    v[axis] = sign * h[axis]; v[a] = sa[i]; v[b] = sb[j];
                    Vector3 core = new Vector3(Mathf.Clamp(v.x, -inner.x, inner.x), Mathf.Clamp(v.y, -inner.y, inner.y), Mathf.Clamp(v.z, -inner.z, inner.z));
                    Vector3 o = (v - core).normalized;
                    Vector3 q = core + o * rad;
                    if (rough > 0f)
                        q += o * ((Mathf.PerlinNoise(q.x * 7f + q.y * 3f + c.x, q.z * 7f + q.y * 5f + c.z) - 0.5f) * 2f * rough);
                    return q;
                };
                Grid(m, sa.Length - 1, sb.Length - 1, (i, j) => c + r * local(i, j), (i, j) =>
                {
                    Vector3 q = local(i, j);
                    float along = q[longAxis];
                    float across = longAxis == axis ? q[a] : q[3 - longAxis - axis];
                    if (longAxis == axis) return new Vector2(q[a] + tone, q[b]);
                    return new Vector2(along + tone * 3.1f, across + tone * 1.7f);
                }, c, tone);
            }
    }

    static float[] Cuts(float h, float r, float rough)
    {
        var l = new List<float> { -h, -h + r * 0.3f, -h + r };
        int mid = rough > 0f ? Mathf.Clamp(Mathf.CeilToInt(h * 2f / 0.12f), 2, 10) : 1;
        for (int i = 1; i < mid; i++) l.Add(Mathf.Lerp(-h + r, h - r, i / (float)mid));
        l.Add(h - r); l.Add(h - r * 0.3f); l.Add(h);
        return l.ToArray();
    }

    public void Lathe(Material m, Vector3 pos, Quaternion rot, int sides, params Vector2[] profile)
    {
        float tone = Rnd(0.86f, 1.1f);
        for (int k = 0; k + 1 < profile.Length; k++)
        {
            Vector2 a = profile[k], b = profile[k + 1];
            Vector3 centre = pos + rot * new Vector3(0f, (a.y + b.y) * 0.5f, 0f);
            float mr = (a.x + b.x) * 0.5f;
            Vector3 outward = new Vector3(b.y - a.y, a.x - b.x, 0f).normalized * 0.01f;
            var p = Of(m);
            int start = p.V.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                Vector3 d = new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t));
                Vector3 n = rot * (d * outward.x + Vector3.up * outward.y).normalized;
                foreach (var v in new[] { a, b })
                {
                    p.V.Add(pos + rot * (d * v.x + Vector3.up * v.y));
                    p.N.Add(n);
                    p.U.Add(new Vector2(v.y + tone, i / (float)sides * Mathf.Max(0.05f, mr) * 6.28f));
                    p.C.Add(new Color(tone, tone, tone, 1f));
                }
            }
            for (int i = 0; i < sides; i++)
            {
                int v0 = start + i * 2;
                Tri(p, v0, v0 + 2, v0 + 1);
                Tri(p, v0 + 1, v0 + 2, v0 + 3);
            }
        }
    }

    static void Tri(Part p, int a, int b, int c)
    {
        Vector3 g = Vector3.Cross(p.V[b] - p.V[a], p.V[c] - p.V[a]);
        if (Vector3.Dot(g, p.N[a] + p.N[b] + p.N[c]) < 0f) { int t = b; b = c; c = t; }
        p.T.Add(a); p.T.Add(b); p.T.Add(c);
    }

    public void Path(Material m, Vector3[] pts, float[] radii, int sides)
    {
        float tone = Rnd(0.85f, 1.12f);
        var p = Of(m);
        int start = p.V.Count, n = pts.Length;
        Vector3 side = Vector3.zero;
        float length = 0f;
        for (int k = 0; k < n; k++)
        {
            Vector3 dir = (pts[Mathf.Min(k + 1, n - 1)] - pts[Mathf.Max(k - 1, 0)]).normalized;
            if (dir == Vector3.zero) dir = Vector3.up;
            side = Vector3.ProjectOnPlane(side, dir);
            if (side.sqrMagnitude < 0.0001f) side = Vector3.ProjectOnPlane(Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right, dir);
            side.Normalize();
            Vector3 other = Vector3.Cross(dir, side);
            if (k > 0) length += (pts[k] - pts[k - 1]).magnitude;
            float r = radii[Mathf.Min(k, radii.Length - 1)];
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                Vector3 o = side * Mathf.Cos(t) + other * Mathf.Sin(t);
                p.V.Add(pts[k] + o * r); p.N.Add(o);
                p.U.Add(new Vector2(length, i / (float)sides * r * 6.28f));
                p.C.Add(new Color(tone, tone, tone, 1f));
            }
        }
        for (int k = 0; k + 1 < n; k++)
            for (int i = 0; i < sides; i++)
            {
                int a = start + k * (sides + 1) + i, c = a + sides + 1;
                Tri(p, a, a + 1, c);
                Tri(p, a + 1, c + 1, c);
            }
        foreach (int end in new[] { 0, n - 1 })
        {
            Vector3 dir = (pts[end] - pts[end == 0 ? 1 : n - 2]).normalized;
            int mid = p.V.Count;
            p.V.Add(pts[end]); p.N.Add(dir); p.U.Add(Vector2.zero); p.C.Add(new Color(tone, tone, tone, 1f));
            int ring = start + end * (sides + 1);
            for (int i = 0; i < sides; i++)
            {
                int a = p.V.Count;
                p.V.Add(p.V[ring + i]); p.V.Add(p.V[ring + i + 1]);
                for (int e = 0; e < 2; e++) { p.N.Add(dir); p.U.Add(Vector2.zero); p.C.Add(new Color(tone, tone, tone, 1f)); }
                Tri(p, mid, a, a + 1);
            }
        }
    }

    public void Rod(Material m, Vector3 a, Vector3 b, float r0, float r1, int sides = 10)
    {
        Path(m, new[] { a, b }, new[] { r0, r1 }, sides);
    }

    public void Ring(Material m, Vector3 c, Quaternion rot, float radius, float thick, int seg = 24)
    {
        var pts = new Vector3[seg + 1];
        for (int i = 0; i <= seg; i++)
        {
            float t = i * Mathf.PI * 2f / seg;
            pts[i] = c + rot * new Vector3(Mathf.Cos(t) * radius, 0f, Mathf.Sin(t) * radius);
        }
        Path(m, pts, new[] { thick }, 8);
    }

    public void Ball(Material m, Vector3 c, Vector3 r, int seg = 20)
    {
        Grid(m, seg, seg * 2 / 3, (i, j) =>
        {
            float a = i * Mathf.PI * 2f / seg, b = -Mathf.PI * 0.5f + j * Mathf.PI / (seg * 2 / 3);
            return c + new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * r.x, Mathf.Sin(b) * r.y, Mathf.Cos(a) * Mathf.Cos(b) * r.z);
        }, (i, j) => new Vector2(i * 0.05f, j * 0.05f), c, 1f);
    }

    public Mesh[] Meshes(out Material[] mats)
    {
        var meshes = new Mesh[parts.Count];
        mats = new Material[parts.Count];
        int k = 0;
        foreach (var kv in parts)
        {
            var p = kv.Value;
            var mesh = new Mesh { name = "Forge" };
            if (p.V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(p.V); mesh.SetNormals(p.N); mesh.SetUVs(0, p.U); mesh.SetColors(p.C); mesh.SetTriangles(p.T, 0);
            mesh.RecalculateBounds();
            meshes[k] = mesh; mats[k] = kv.Key; k++;
        }
        return meshes;
    }

    public static void Attach(Transform parent, Mesh[] meshes, Material[] mats)
    {
        for (int i = 0; i < meshes.Length; i++)
        {
            var go = new GameObject("Forge");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
            go.AddComponent<MeshRenderer>().sharedMaterial = mats[i];
        }
    }

    public Transform Build(Transform parent)
    {
        Material[] mats;
        var meshes = Meshes(out mats);
        Attach(parent, meshes, mats);
        return parent;
    }
}
