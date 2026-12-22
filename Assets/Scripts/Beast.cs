using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Beast : MonoBehaviour
{
    public const float Size = 1.9f;

    public float Open = 0.06f;
    public float Squint = 0.75f;
    public float Pupil = 0.2f;
    public float Tremble = 0.4f;
    public Transform Watch;

    class Builder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();

        public void Tube(Vector3[] pts, float[] radii, Color[] cols, int sides, float ridge, float seed)
        {
            int start = V.Count, n = pts.Length;
            Vector3 side = Vector3.zero;
            for (int k = 0; k < n; k++)
            {
                Vector3 dir = (pts[Mathf.Min(k + 1, n - 1)] - pts[Mathf.Max(k - 1, 0)]).normalized;
                side = Vector3.ProjectOnPlane(side, dir);
                if (side.sqrMagnitude < 0.0001f) side = Vector3.ProjectOnPlane(Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right, dir);
                side.Normalize();
                Vector3 other = Vector3.Cross(dir, side);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    float bump = 1f + ridge * (Mathf.PerlinNoise(seed + (i % sides) * 0.9f, seed + k * 0.7f) - 0.5f) * 2f;
                    V.Add(pts[k] + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * radii[k] * bump);
                    C.Add(cols[k]);
                }
            }
            for (int k = 0; k + 1 < n; k++)
                for (int i = 0; i < sides; i++)
                {
                    int a = start + k * (sides + 1) + i, c = a + sides + 1;
                    T.Add(a); T.Add(c); T.Add(a + 1);
                    T.Add(a + 1); T.Add(c); T.Add(c + 1);
                }
        }

        public void Blob(Vector3 centre, Vector3 radius, int seg, float ragged, float seed)
        {
            int start = V.Count, rows = seg * 2 / 3;
            for (int j = 0; j <= rows; j++)
            {
                float b = -Mathf.PI * 0.5f + j * Mathf.PI / rows;
                for (int i = 0; i <= seg; i++)
                {
                    float a = (i % seg) * Mathf.PI * 2f / seg;
                    Vector3 d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b));
                    float big = Mathf.PerlinNoise(seed + d.x * 3.1f + d.z * 1.7f, seed + d.y * 3.1f - d.z * 2.3f) - 0.5f;
                    float fine = Mathf.PerlinNoise(seed + d.x * 9f - d.z * 5f, d.y * 9f + seed) - 0.5f;
                    float m = 1f + ragged * (big * 1.6f + fine * 0.7f);
                    V.Add(centre + Vector3.Scale(d, radius) * m);
                    C.Add(Color.black);
                }
            }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + j * (seg + 1) + i, c = a + seg + 1;
                    T.Add(a); T.Add(c); T.Add(a + 1);
                    T.Add(a + 1); T.Add(c); T.Add(c + 1);
                }
        }

        public GameObject Make(string name, Transform parent, Material mat)
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetColors(C);
            mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    class Arm
    {
        public float Side;
        public Transform Upper, Fore, Hand;
        public readonly List<Transform> Joints = new List<Transform>();
        public readonly List<float> Curls = new List<float>();
        public Vector3 Position, From, To;
        public float Move = 1f, Duration = 0.5f, Curl = 1f;
    }

    struct Drool { public Transform T; public float X, Sag; }

    Material voidMat, toothMat, gumMat, eyeMat;
    Transform head, upperJaw, lowerJaw;
    readonly Transform[] eyes = new Transform[2];
    readonly List<Transform> tendrils = new List<Transform>();
    readonly List<Drool> drool = new List<Drool>();
    readonly Arm[] arms = new Arm[2];
    Vector3 outward = Vector3.forward;
    System.Random rng;
    float blink;

    const float Upper1 = 1.9f, Fore1 = 2.1f;

    float R(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }

    static Vector3 UpperLip(float x) { return new Vector3(x * 0.52f, -0.02f + 0.2f * x * x, -0.23f * x * x); }
    static Vector3 LowerLip(float x) { return new Vector3(x * 0.52f, -0.19f + 0.37f * x * x, -0.23f * x * x - 0.01f); }

    static readonly Vector3 Hinge = new Vector3(0f, 0.16f, -0.34f);

    Material Mat(Shader s, float mode)
    {
        var m = new Material(s);
        m.SetFloat("_Mode", mode);
        Color flat = mode < 0.5f ? Color.black : (mode < 1.5f ? new Color(0.8f, 0.75f, 0.6f) : (mode < 2.5f ? new Color(0.15f, 0.02f, 0.02f) : new Color(1f, 0.65f, 0.1f)));
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", flat);
        return m;
    }

    public static Beast Create(Transform parent)
    {
        var go = new GameObject("Beast");
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<Beast>();
        b.Build();
        return b;
    }

    static Shader FindShader()
    {
        var packed = Resources.Load<Material>("HollowBeast");
        if (packed != null) return packed.shader;
        var loose = Resources.Load<Shader>("HollowBeast");
        if (loose != null) return loose;
        Debug.LogError("HollowBeast shader is missing from the build");
        return Resources.Load<Material>("BaseUnlit").shader;
    }

    void Build()
    {
        rng = new System.Random(9137);
        var shader = FindShader();
        voidMat = Mat(shader, 0f);
        toothMat = Mat(shader, 1f);
        gumMat = Mat(shader, 2f);
        eyeMat = Mat(shader, 3f);

        head = new GameObject("Head").transform;
        head.SetParent(transform, false);
        head.localScale = Vector3.one * Size;

        upperJaw = Jaw("UpperJaw", true);
        lowerJaw = Jaw("LowerJaw", false);
        Shroud();
        Eyes();
        Strands();
        arms[0] = MakeArm(-1f);
        arms[1] = MakeArm(1f);
    }

    Transform Jaw(string name, bool upper)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(head, false);
        pivot.localPosition = Hinge;

        var gum = new Builder();
        const int N = 36;
        var pts = new Vector3[N + 1];
        var rad = new float[N + 1];
        var col = new Color[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float x = Mathf.Lerp(-1f, 1f, i / (float)N);
            Vector3 lip = upper ? UpperLip(x) : LowerLip(x);
            pts[i] = lip + new Vector3(0f, upper ? 0.022f : -0.022f, -0.028f) - Hinge;
            rad[i] = (0.018f + 0.02f * (1f - x * x)) * R(0.8f, 1.25f);
            col[i] = new Color(0.13f, 0.012f, 0.016f) * R(0.6f, 1.2f);
        }
        gum.Tube(pts, rad, col, 12, 0.35f, upper ? 3f : 17f);
        gum.Make("Gum", pivot, gumMat);

        var teeth = new Builder();
        Row(teeth, upper, upper ? 31 : 28, 1f, 0f);
        Row(teeth, upper, upper ? 24 : 22, 0.55f, -0.075f);
        teeth.Make("Teeth", pivot, toothMat);
        return pivot;
    }

    void Row(Builder b, bool upper, int count, float scale, float back)
    {
        float dir = upper ? -1f : 1f;
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(-0.97f, 0.97f, (i + 0.5f) / count) + R(-0.012f, 0.012f);
            Vector3 root = (upper ? UpperLip(x) : LowerLip(x)) + new Vector3(0f, -dir * 0.012f, back) - Hinge;
            bool fang = scale > 0.9f && (i % 6 == 2);
            float centre = 1f - 0.6f * x * x;
            float len = R(0.065f, 0.125f) * centre * scale * (fang ? 1.75f : 1f);
            float width = R(0.011f, 0.017f) * scale * (fang ? 1.45f : 1f) * (0.75f + 0.25f * centre);
            float lean = R(-0.028f, 0.028f) - x * 0.012f;
            float hook = R(0.016f, 0.042f) * scale;
            const int K = 9;
            var pts = new Vector3[K];
            var rad = new float[K];
            var col = new Color[K];
            float tone = R(0.75f, 1.1f) * (scale < 0.9f ? 0.45f : 1f);
            for (int k = 0; k < K; k++)
            {
                float t = k / (float)(K - 1);
                pts[k] = root + new Vector3(lean * t * t, dir * len * t, Mathf.Sin(t * Mathf.PI * 0.8f) * hook - t * t * hook * 0.8f);
                rad[k] = width * Mathf.Pow(1f - t, 0.75f) + 0.0006f;
                Color c = Color.Lerp(new Color(0.20f, 0.09f, 0.035f), new Color(0.66f, 0.57f, 0.38f), Mathf.SmoothStep(0f, 1f, t * 2.2f));
                c = Color.Lerp(c, new Color(0.88f, 0.84f, 0.70f), Mathf.Clamp01(t * 1.6f - 0.6f)) * tone;
                c.a = t;
                col[k] = c;
            }
            b.Tube(pts, rad, col, 10, 0.12f, x * 13f + i);
        }
    }

    void Shroud()
    {
        var s = new Builder();
        s.Blob(new Vector3(0f, 0.22f, -0.74f), new Vector3(0.66f, 0.62f, 0.46f), 56, 0.28f, 4.2f);
        s.Blob(new Vector3(-0.3f, 0.06f, -0.86f), new Vector3(0.55f, 0.5f, 0.45f), 36, 0.5f, 11f);
        s.Blob(new Vector3(0.34f, 0.02f, -0.9f), new Vector3(0.55f, 0.52f, 0.45f), 36, 0.5f, 23f);
        s.Make("Shroud", head, voidMat);

        for (int i = 0; i < 34; i++)
        {
            float a = i / 34f * Mathf.PI * 2f + R(-0.08f, 0.08f);
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var root = new GameObject("Tendril").transform;
            root.SetParent(head, false);
            root.localPosition = new Vector3(d.x * 0.52f, 0.2f + d.y * 0.46f, -0.68f);
            const int K = 12;
            var pts = new Vector3[K];
            var rad = new float[K];
            var col = new Color[K];
            float len = R(0.25f, 0.75f), wig = R(0.03f, 0.09f), phase = R(0f, 6f);
            Vector3 side = new Vector3(-d.y, d.x, 0f);
            for (int k = 0; k < K; k++)
            {
                float t = k / (float)(K - 1);
                pts[k] = d * len * t + side * Mathf.Sin(t * 7f + phase) * wig * t + new Vector3(0f, -0.2f * t * t, -0.2f * t);
                rad[k] = 0.05f * (1f - t) + 0.001f;
                col[k] = Color.black;
            }
            var tb = new Builder();
            tb.Tube(pts, rad, col, 7, 0.3f, i);
            tb.Make("Strand", root, voidMat);
            tendrils.Add(root);
        }
    }

    void Eyes()
    {
        var f = new Builder();
        f.Blob(Vector3.zero, Vector3.one, 48, 0f, 1f);
        for (int i = 0; i < f.C.Count; i++) f.C[i] = Color.white;
        var proto = f.Make("EyeProto", head, eyeMat);
        var mesh = proto.GetComponent<MeshFilter>().sharedMesh;
        Destroy(proto);
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject("Eye");
            go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(i == 0 ? -0.23f : 0.23f, 0.39f, -0.13f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = eyeMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            eyes[i] = go.transform;

            float side = i == 0 ? -1f : 1f;
            var brow = new Builder();
            const int K = 14;
            var pts = new Vector3[K];
            var rad = new float[K];
            var col = new Color[K];
            for (int k = 0; k < K; k++)
            {
                float t = k / (float)(K - 1);
                pts[k] = new Vector3(side * Mathf.Lerp(0.07f, 0.46f, t), 0.415f + t * 0.14f + Mathf.Sin(t * Mathf.PI) * 0.025f, -0.035f - t * 0.09f);
                rad[k] = 0.012f + Mathf.Sin(t * Mathf.PI) * 0.045f;
                col[k] = Color.black;
            }
            brow.Tube(pts, rad, col, 12, 0.3f, i * 9f);
            brow.Make("Brow", head, voidMat);
        }
    }

    void Strands()
    {
        for (int i = 0; i < 9; i++)
        {
            float x = Mathf.Lerp(-0.8f, 0.8f, i / 8f) + R(-0.07f, 0.07f);
            const int K = 10;
            var pts = new Vector3[K];
            var rad = new float[K];
            var col = new Color[K];
            for (int k = 0; k < K; k++)
            {
                float t = k / (float)(K - 1);
                pts[k] = new Vector3(Mathf.Sin(t * 5f + i) * 0.004f, -t, 0f);
                rad[k] = 0.0016f + 0.0032f * Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 3f) + (k == 6 ? 0.003f : 0f);
                col[k] = new Color(0.30f, 0.30f, 0.27f);
            }
            var b = new Builder();
            b.Tube(pts, rad, col, 6, 0f, i);
            var go = b.Make("Drool", head, gumMat);
            drool.Add(new Drool { T = go.transform, X = x, Sag = R(0.6f, 1f) });
        }
    }

    GameObject Limb(string name, float length, float r0, float r1, float seed)
    {
        const int K = 18;
        var pts = new Vector3[K];
        var rad = new float[K];
        var col = new Color[K];
        for (int k = 0; k < K; k++)
        {
            float t = k / (float)(K - 1);
            pts[k] = new Vector3(Mathf.Sin(t * 9f + seed) * 0.02f, Mathf.Cos(t * 7f + seed) * 0.02f, t * length);
            float joint = Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 4f);
            rad[k] = Mathf.Lerp(r0, r1, t) * (0.75f + joint * 0.55f);
            col[k] = Color.black;
        }
        var b = new Builder();
        b.Tube(pts, rad, col, 16, 0.3f, seed);
        return b.Make(name, transform, voidMat);
    }

    Arm MakeArm(float side)
    {
        var a = new Arm { Side = side };
        a.Upper = Limb("UpperArm", Upper1, 0.26f, 0.14f, side * 3f + 5f).transform;
        a.Fore = Limb("Forearm", Fore1, 0.16f, 0.09f, side * 7f + 9f).transform;
        a.Hand = new GameObject("Hand").transform;
        a.Hand.SetParent(transform, false);
        var palm = new Builder();
        palm.Blob(new Vector3(0f, 0f, 0.14f), new Vector3(0.17f, 0.08f, 0.22f), 24, 0.25f, side + 30f);
        palm.Make("Palm", a.Hand, voidMat);
        for (int f = 0; f < 5; f++)
        {
            bool thumb = f == 4;
            float spread = thumb ? -side * 62f : (f - 1.5f) * 17f;
            Transform parent = a.Hand;
            Vector3 at = thumb ? new Vector3(-side * 0.14f, 0f, 0.08f) : new Vector3((f - 1.5f) * 0.085f, 0f, 0.27f);
            float[] lens = thumb ? new[] { 0.24f, 0.2f, 0.18f } : new[] { 0.34f, 0.3f, 0.27f };
            float scale = f == 0 || f == 3 ? 0.86f : 1f;
            for (int s = 0; s < 3; s++)
            {
                var joint = new GameObject("Joint").transform;
                joint.SetParent(parent, false);
                joint.localPosition = at;
                joint.localRotation = s == 0 ? Quaternion.Euler(0f, spread, 0f) : Quaternion.identity;
                float len = lens[s] * scale;
                float r = 0.048f - s * 0.011f;
                const int K = 8;
                var pts = new Vector3[K];
                var rad = new float[K];
                var col = new Color[K];
                for (int k = 0; k < K; k++)
                {
                    float t = k / (float)(K - 1);
                    pts[k] = new Vector3(0f, 0f, t * len);
                    rad[k] = r * (1f - t * 0.3f) * (k == 0 || k == K - 2 ? 1.3f : 0.95f);
                    if (s == 2) { rad[k] = r * Mathf.Pow(1f - t, 0.6f) + 0.001f; pts[k].y = -t * t * 0.09f; }
                    col[k] = Color.black;
                }
                var b = new Builder();
                b.Tube(pts, rad, col, 9, 0.2f, f * 3 + s);
                b.Make("Bone", joint, voidMat);
                a.Joints.Add(joint);
                a.Curls.Add(s == 0 ? -8f : (s == 1 ? 34f : 30f));
                parent = joint;
                at = new Vector3(0f, 0f, len);
            }
        }
        return a;
    }

    public void SetOutward(Vector3 dir) { outward = dir.normalized; }

    public void Grip(int arm, Vector3 point)
    {
        var a = arms[arm];
        a.Position = a.From = a.To = point;
        a.Move = 1f;
    }

    public void Reach(int arm, Vector3 point, float duration)
    {
        var a = arms[arm];
        a.From = a.Position;
        a.To = point;
        a.Duration = Mathf.Max(0.05f, duration);
        a.Move = 0f;
    }

    public void Blink() { blink = 0.16f; }

    public Vector3 FaceCentre { get { return head.TransformPoint(new Vector3(0f, 0.02f, 0f)); } }

    void LateUpdate()
    {
        float dt = Time.deltaTime, time = Time.time;
        float shake = Tremble * 0.012f;
        head.localPosition = new Vector3((Mathf.PerlinNoise(time * 17f, 1f) - 0.5f) * shake, (Mathf.PerlinNoise(2f, time * 19f) - 0.5f) * shake + Mathf.Sin(time * 2.1f) * 0.025f, 0f);
        float tilt = (Mathf.PerlinNoise(time * 0.8f, 7f) - 0.5f) * 16f;
        head.localRotation = Quaternion.Euler(0f, 0f, tilt * (1f - Mathf.Clamp01(Open)));

        float chatter = (Mathf.PerlinNoise(time * 23f, 4f) - 0.5f) * Tremble * 2.2f;
        upperJaw.localRotation = Quaternion.Euler(-Open * 24f, 0f, 0f);
        lowerJaw.localRotation = Quaternion.Euler(Open * 46f + chatter, 0f, 0f);

        blink = Mathf.Max(0f, blink - dt);
        float lid = blink > 0f ? Mathf.Abs(blink - 0.08f) / 0.08f : 1f;
        eyeMat.SetFloat("_Pupil", Pupil);
        eyeMat.SetFloat("_Glow", (1.15f + Mathf.Sin(time * 3.3f) * 0.08f) * Mathf.Clamp01(lid * 1.5f));
        for (int i = 0; i < 2; i++)
        {
            eyes[i].localScale = new Vector3(0.115f, Mathf.Max(0.004f, 0.078f * Squint * lid), 0.085f);
            if (Watch != null)
            {
                Vector3 to = Watch.position - eyes[i].position;
                Quaternion look = Quaternion.LookRotation(to, head.up);
                eyes[i].rotation = Quaternion.RotateTowards(head.rotation, look, 24f) * Quaternion.Euler(0f, 0f, i == 0 ? -17f : 17f);
            }
        }

        for (int i = 0; i < tendrils.Count; i++)
            tendrils[i].localRotation = Quaternion.Euler((Mathf.PerlinNoise(time * 1.3f, i * 0.37f) - 0.5f) * 36f, 0f, (Mathf.PerlinNoise(i * 0.53f, time * 1.1f) - 0.5f) * 44f);

        foreach (var d in drool)
        {
            Vector3 a = head.InverseTransformPoint(upperJaw.TransformPoint(UpperLip(d.X) - Hinge));
            Vector3 b = head.InverseTransformPoint(lowerJaw.TransformPoint(LowerLip(d.X) - Hinge));
            Vector3 span = b - a;
            float len = span.magnitude;
            bool show = len > 0.03f && len < 0.6f * d.Sag;
            d.T.gameObject.SetActive(show);
            if (!show) continue;
            d.T.localPosition = a;
            d.T.localRotation = Quaternion.FromToRotation(Vector3.down, span.normalized);
            d.T.localScale = new Vector3(Mathf.Clamp(0.12f / len, 0.3f, 1.3f), len, 1f);
        }

        foreach (var a in arms) Solve(a, dt);
    }

    void Solve(Arm a, float dt)
    {
        Vector3 up = Vector3.up;
        Vector3 side = Vector3.Cross(up, -outward).normalized * a.Side;
        if (a.Move < 1f)
        {
            a.Move = Mathf.Min(1f, a.Move + dt / a.Duration);
            float e = a.Move * a.Move * (3f - 2f * a.Move);
            a.Position = Vector3.Lerp(a.From, a.To, e) + outward * Mathf.Sin(a.Move * Mathf.PI) * 0.6f;
        }
        a.Curl = Mathf.MoveTowards(a.Curl, a.Move < 0.85f ? -0.3f : 1f, dt * 9f);
        for (int i = 0; i < a.Joints.Count; i++)
        {
            var j = a.Joints[i];
            float twitch = (Mathf.PerlinNoise(Time.time * 2.4f, i * 0.71f + a.Side) - 0.5f) * 9f;
            Vector3 e = j.localEulerAngles;
            j.localRotation = Quaternion.Euler(0f, e.y, 0f) * Quaternion.Euler(a.Curls[i] * a.Curl + twitch, 0f, 0f);
        }

        Vector3 shoulder = transform.position + side * 0.95f - up * 0.55f - outward * 0.8f;
        Vector3 wrist = a.Position;
        Vector3 d = wrist - shoulder;
        float dist = Mathf.Clamp(d.magnitude, 0.5f, Upper1 + Fore1 - 0.02f);
        Vector3 dn = d.normalized;
        float along = (Upper1 * Upper1 - Fore1 * Fore1 + dist * dist) / (2f * dist);
        float bend = Mathf.Sqrt(Mathf.Max(0f, Upper1 * Upper1 - along * along));
        Vector3 pole = Vector3.ProjectOnPlane(side + outward * 0.55f - up * 0.25f, dn).normalized;
        Vector3 elbow = shoulder + dn * along + pole * bend;
        wrist = shoulder + dn * dist;
        a.Upper.position = shoulder;
        a.Upper.rotation = Quaternion.LookRotation(elbow - shoulder, outward);
        a.Fore.position = elbow;
        a.Fore.rotation = Quaternion.LookRotation(wrist - elbow, outward);
        a.Hand.position = wrist;
        Vector3 fingers = (up + side * 0.3f - outward * 0.15f).normalized;
        a.Hand.rotation = Quaternion.LookRotation(fingers, outward);
    }

    void OnDestroy()
    {
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
        Destroy(voidMat); Destroy(toothMat); Destroy(gumMat); Destroy(eyeMat);
    }
}
