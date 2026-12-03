using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Procedural mesh builders: terrain, roofs, cones, rocks, grass, the lighthouse shell and light beams.
// Unity front faces are clockwise; every face below is wound so cross(b-a, c-a) points outwards.
public static class MeshKit
{
    // ------------------------------------------------------------------ small helpers
    class Buf
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        // polygon fan with one flat normal (taken from the first three points)
        public void Face(Color col, params Vector3[] p)
        {
            Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
            int b = V.Count;
            for (int i = 0; i < p.Length; i++) { V.Add(p[i]); N.Add(n); C.Add(col); UV.Add(Vector2.zero); }
            for (int i = 1; i < p.Length - 1; i++) { T.Add(b); T.Add(b + i); T.Add(b + i + 1); }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, UV); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    // ------------------------------------------------------------------ terrain
    // Height-field grid. H(x,z) gives the height, Col(x,z,h,normal) the sRGB vertex colour.
    public static Mesh Terrain(float x0, float x1, float z0, float z1, float step,
        System.Func<float, float, float> H, System.Func<float, float, float, Vector3, Color> Col)
    {
        int nx = Mathf.RoundToInt((x1 - x0) / step) + 1, nz = Mathf.RoundToInt((z1 - z0) / step) + 1;
        var v = new Vector3[nx * nz]; var n = new Vector3[nx * nz]; var c = new Color[nx * nz]; var uv = new Vector2[nx * nz];
        for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                float px = x0 + x * step, pz = z0 + z * step;
                float h = H(px, pz);
                int i = z * nx + x;
                v[i] = new Vector3(px, h, pz);
                float hx = H(px + step, pz) - H(px - step, pz);
                float hz = H(px, pz + step) - H(px, pz - step);
                n[i] = new Vector3(-hx, 2f * step, -hz).normalized;
                c[i] = Col(px, pz, h, n[i]).linear;
                uv[i] = new Vector2(px, pz);
            }
        var t = new int[(nx - 1) * (nz - 1) * 6];
        int k = 0;
        for (int z = 0; z < nz - 1; z++)
            for (int x = 0; x < nx - 1; x++)
            {
                int i0 = z * nx + x, i1 = i0 + 1, i2 = i0 + nx, i3 = i2 + 1;
                t[k++] = i0; t[k++] = i2; t[k++] = i1;
                t[k++] = i1; t[k++] = i2; t[k++] = i3;
            }
        var m = new Mesh { name = "Terrain" };
        if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32;
        m.vertices = v; m.normals = n; m.colors = c; m.uv = uv; m.triangles = t;
        m.RecalculateBounds();
        return m;
    }

    // flat sea sheet cut into cells so per-pixel fog and lighting stay accurate far away
    public static Mesh Sheet(float half, int cells, float y)
    {
        int n = cells + 1;
        var v = new Vector3[n * n]; var nr = new Vector3[n * n]; var c = new Color[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                v[i] = new Vector3(-half + 2f * half * x / cells, y, -half + 2f * half * z / cells);
                nr[i] = Vector3.up; c[i] = Color.white;
            }
        var t = new int[cells * cells * 6];
        int k = 0;
        for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int i0 = z * n + x, i1 = i0 + 1, i2 = i0 + n, i3 = i2 + 1;
                t[k++] = i0; t[k++] = i2; t[k++] = i1;
                t[k++] = i1; t[k++] = i2; t[k++] = i3;
            }
        var m = new Mesh { name = "Sheet" };
        m.vertices = v; m.normals = nr; m.colors = c; m.triangles = t;
        m.RecalculateBounds();
        return m;
    }

    // ------------------------------------------------------------------ roofs and cones
    // gable roof prism: base on y=0 (width w along X), ridge at y=h running along Z (length l), centred on x/z
    public static Mesh Gable(float w, float h, float l)
    {
        var b = new Buf();
        Color wc = Color.white;
        float hw = w * 0.5f, hl = l * 0.5f;
        b.Face(wc, new Vector3(-hw, 0, -hl), new Vector3(-hw, 0, hl), new Vector3(0, h, hl), new Vector3(0, h, -hl));
        b.Face(wc, new Vector3(0, h, -hl), new Vector3(0, h, hl), new Vector3(hw, 0, hl), new Vector3(hw, 0, -hl));
        b.Face(wc, new Vector3(-hw, 0, hl), new Vector3(hw, 0, hl), new Vector3(0, h, hl));
        b.Face(wc, new Vector3(-hw, 0, -hl), new Vector3(0, h, -hl), new Vector3(hw, 0, -hl));
        return b.ToMesh("Gable");
    }

    // cone with its base on y=0 and the apex at y=h
    public static Mesh Cone(float r, float h, int seg)
    {
        var b = new Buf();
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            Vector3 p0 = new Vector3(Mathf.Sin(a0) * r, 0, Mathf.Cos(a0) * r), p1 = new Vector3(Mathf.Sin(a1) * r, 0, Mathf.Cos(a1) * r);
            Vector3 n0 = new Vector3(Mathf.Sin(a0) * h, r, Mathf.Cos(a0) * h).normalized, n1 = new Vector3(Mathf.Sin(a1) * h, r, Mathf.Cos(a1) * h).normalized;
            int bi = b.V.Count;
            b.V.Add(p0); b.V.Add(p1); b.V.Add(new Vector3(0, h, 0));
            b.N.Add(n0); b.N.Add(n1); b.N.Add(Vector3.Lerp(n0, n1, 0.5f));
            for (int k = 0; k < 3; k++) { b.C.Add(Color.white); b.UV.Add(Vector2.zero); }
            b.T.Add(bi); b.T.Add(bi + 1); b.T.Add(bi + 2);
            b.Face(Color.white, Vector3.zero, p1, p0);
        }
        return b.ToMesh("Cone");
    }

    // glowing light cone along +Z: apex radius r0 at z=0, r1 at z=len. v runs 0..1 along the length.
    public static Mesh Beam(float len, float r0, float r1, int seg)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var nrm = new List<Vector3>(); var col = new List<Color>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            float s = Mathf.Sin(a), c = Mathf.Cos(a);
            v.Add(new Vector3(s * r0, c * r0, 0f)); uv.Add(new Vector2(i / (float)seg, 0f));
            v.Add(new Vector3(s * r1, c * r1, len)); uv.Add(new Vector2(i / (float)seg, 1f));
            nrm.Add(new Vector3(s, c, 0f)); nrm.Add(new Vector3(s, c, 0f));
            col.Add(Color.white); col.Add(Color.white);
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(c); t.Add(b); t.Add(d);
        }
        var m = new Mesh { name = "Beam" };
        m.SetVertices(v); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    // ------------------------------------------------------------------ rocks
    // faceted boulder: noisy ellipsoid, flat shaded, with per-face colour variation (white * brightness)
    public static Mesh Rock(int seed, float flatten)
    {
        var rng = new System.Random(seed);
        const int rings = 5, segs = 8;
        var pts = new List<Vector3>();
        float ox = seed * 7.13f;
        for (int r = 0; r <= rings; r++)
        {
            float lat = Mathf.PI * r / rings;
            for (int s = 0; s < segs; s++)
            {
                float lon = Mathf.PI * 2f * s / segs;
                Vector3 d = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                float n = 0.72f + 0.55f * Mathf.PerlinNoise(d.x * 1.7f + ox, d.z * 1.7f + d.y * 1.3f + ox) + (float)(rng.NextDouble() - 0.5) * 0.18f;
                pts.Add(new Vector3(d.x * n, d.y * n * flatten, d.z * n));
            }
        }
        var b = new Buf();
        System.Action<int, int, int> tri = (i0, i1, i2) =>
        {
            Vector3 a = pts[i0], bb = pts[i1], c = pts[i2];
            Vector3 nrm = Vector3.Cross(bb - a, c - a);
            if (Vector3.Dot(nrm, (a + bb + c) / 3f) < 0f) { Vector3 tmp = bb; bb = c; c = tmp; }
            float shade = 0.72f + 0.5f * (float)rng.NextDouble();
            Color col = new Color(shade, shade, shade, 1f).linear;
            b.Face(col, a, bb, c);
        };
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int s2 = (s + 1) % segs;
                int a = r * segs + s, c = r * segs + s2, d = (r + 1) * segs + s, e = (r + 1) * segs + s2;
                tri(a, c, d);
                tri(c, e, d);
            }
        return b.ToMesh("Rock");
    }

    // ------------------------------------------------------------------ grass
    // Crossed blades as single triangles (double-sided material). Vertex alpha = wind sway mask (0 root, 1 tip).
    public static Mesh Tufts(List<Vector3> pos, Color rootCol, Color tipCol, int seed, float minH, float maxH)
    {
        var rng = new System.Random(seed);
        var b = new Buf();
        Color root = rootCol.linear, tip = tipCol.linear;
        foreach (var p in pos)
        {
            int blades = 4;
            float tuftH = Mathf.Lerp(minH, maxH, (float)rng.NextDouble());
            for (int i = 0; i < blades; i++)
            {
                float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 off = new Vector3((float)(rng.NextDouble() - 0.5) * 0.28f, 0f, (float)(rng.NextDouble() - 0.5) * 0.28f);
                float h = tuftH * (0.6f + 0.6f * (float)rng.NextDouble());
                float wdt = 0.05f + 0.04f * (float)rng.NextDouble();
                Vector3 bend = new Vector3((float)(rng.NextDouble() - 0.5), 0f, (float)(rng.NextDouble() - 0.5)) * h * 0.5f;
                Vector3 b0 = p + off - dir * wdt, b1 = p + off + dir * wdt, tp = p + off + bend + Vector3.up * h;
                float shade = 0.8f + 0.4f * (float)rng.NextDouble();
                Color rc = new Color(root.r * shade, root.g * shade, root.b * shade, 0f);
                Color tc = new Color(tip.r * shade, tip.g * shade, tip.b * shade, 1f);
                int bi = b.V.Count;
                b.V.Add(b0); b.V.Add(b1); b.V.Add(tp);
                b.C.Add(rc); b.C.Add(rc); b.C.Add(tc);
                for (int k = 0; k < 3; k++) { b.N.Add(Vector3.up); b.UV.Add(Vector2.zero); }
                b.T.Add(bi); b.T.Add(bi + 1); b.T.Add(bi + 2);
            }
        }
        return b.ToMesh("Tufts");
    }

    // ------------------------------------------------------------------ lighthouse shell
    public struct Cut { public int Ring0, Ring1, Seg0, Seg1; public Cut(int r0, int r1, int s0, int s1) { Ring0 = r0; Ring1 = r1; Seg0 = s0; Seg1 = s1; } }

    // Hollow tapered tower. Local +Z is the door side. One ring = 1 m of height. Cuts are rectangles of whole
    // ring x segment cells left open (windows, door). Outer colours come from outerCol(ring).
    public static Mesh TowerShell(float r0, float r1, float thick, int rings, int segs, List<Cut> cuts,
        System.Func<int, Color> outerCol, Color innerCol)
    {
        var b = new Buf();
        System.Func<int, int, bool> isCut = (r, s) =>
        {
            foreach (var c in cuts) if (r >= c.Ring0 && r < c.Ring1 && s >= c.Seg0 && s < c.Seg1) return true;
            return false;
        };
        System.Func<int, float> R = r => Mathf.Lerp(r0, r1, r / (float)rings);
        System.Func<int, int, float, Vector3> P = (r, s, rad) =>
        {
            float a = (s) * Mathf.PI * 2f / segs - Mathf.PI / segs;     // segment 0 is centred on +Z
            return new Vector3(Mathf.Sin(a) * rad, r, Mathf.Cos(a) * rad);
        };
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                if (isCut(r, s)) continue;
                float ro0 = R(r), ro1 = R(r + 1), ri0 = ro0 - thick, ri1 = ro1 - thick;
                Color oc = outerCol(r).linear, ic = innerCol.linear;
                // outer
                Vector3 a = P(r, s, ro0), bb = P(r, s + 1, ro0), c = P(r + 1, s, ro1), d = P(r + 1, s + 1, ro1);
                b.Face(oc, a, bb, c); b.Face(oc, bb, d, c);
                // inner
                Vector3 ia = P(r, s, ri0), ib = P(r, s + 1, ri0), icc = P(r + 1, s, ri1), id = P(r + 1, s + 1, ri1);
                b.Face(ic, ia, icc, ib); b.Face(ic, ib, icc, id);
            }
        // reveals around every cut
        foreach (var c in cuts)
        {
            Color rc = innerCol.linear * 0.8f; rc.a = 1f;
            for (int s = c.Seg0; s < c.Seg1; s++)
            {
                // sill (bottom) and lintel (top)
                float rb0 = R(c.Ring0), rb1 = R(c.Ring0) - thick, rt0 = R(c.Ring1), rt1 = R(c.Ring1) - thick;
                b.Face(rc, P(c.Ring0, s, rb0), P(c.Ring0, s + 1, rb0), P(c.Ring0, s + 1, rb1), P(c.Ring0, s, rb1));
                b.Face(rc, P(c.Ring1, s, rt1), P(c.Ring1, s + 1, rt1), P(c.Ring1, s + 1, rt0), P(c.Ring1, s, rt0));
            }
            for (int r = c.Ring0; r < c.Ring1; r++)
            {
                float ra = R(r), rb = R(r + 1);
                b.Face(rc, P(r, c.Seg0, ra), P(r + 1, c.Seg0, rb), P(r + 1, c.Seg0, rb - thick), P(r, c.Seg0, ra - thick));
                b.Face(rc, P(r, c.Seg1, ra - thick), P(r + 1, c.Seg1, rb - thick), P(r + 1, c.Seg1, rb), P(r, c.Seg1, ra));
            }
        }
        return b.ToMesh("TowerShell");
    }
}
