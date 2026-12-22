using UnityEngine;

public class ViewState
{
    public float dt, speed, run, strafe, lagX, lagY, swing, focus, unease, vy, bobT;
    public bool grounded, wading;
}

public class ViewArm
{
    public const float LanternScale = 1f;

    const float BarHeight = 0.3555f;
    const float GripYawDeg = 11.3f;
    const float HangLen = 0.26f;
    const float UpperLen = 0.30f;
    const float ForeLen = 0.28f;
    const float PendOmega = 5.4f;
    const float PendDamp = 0.17f;
    const float MaxSwing = 0.2f;
    const float EquipTime = 1.15f;
    const float SpringK = 105f;
    const float SpringC = 13f;
    const string HandResource = "ViewModel/hand";
    const string ArmResource = "ViewModel/arm";

    static readonly Vector3 Shoulder = new Vector3(0.19f, -0.19f, -0.03f);
    static readonly Vector3 RestGrip = new Vector3(0.27f, -0.02f, 0.52f);
    static readonly Vector3 GripLocal = new Vector3(0.0072f, 0.006f, 0.0866f);
    static readonly Vector3 WristLocal = new Vector3(0f, 0.0305f, -0.030f);
    static readonly Vector3 ElbowPole = new Vector3(0.45f, -0.85f, -0.25f);
    static readonly Vector3 RunTuck = new Vector3(-0.035f, -0.045f, -0.07f);
    static readonly Vector3 EquipOffset = new Vector3(0.12f, -0.5f, -0.22f);

    static readonly string[] FingerNames = { "index", "middle", "ring", "pinky" };
    static readonly float[][] GripAngles = { new[] { 74.5f, 103.7f, 65.9f }, new[] { 82f, 108f, 70f }, new[] { 71.7f, 100.5f, 70f }, new[] { 37.6f, 88.5f, 70f } };
    static readonly float[][] RelaxAngles = { new[] { 16f, 22f, 12f }, new[] { 18f, 24f, 14f }, new[] { 22f, 26f, 15f }, new[] { 26f, 28f, 16f } };
    static readonly float[] ThumbGrip = { 35.3f, 42.6f, 42.4f };
    static readonly float[] ThumbRelax = { 4f, 8f, 6f };

    static readonly float[][] UpperProfile =
    {
        new[] { 0f, 0.052f, 0.052f },
        new[] { 0.5f, 0.048f, 0.048f },
        new[] { 1f, 0.043f, 0.043f },
    };

    static readonly float[][] ForeProfile =
    {
        new[] { 0f, 0.043f, 0.043f },
        new[] { 0.5f, 0.039f, 0.038f },
        new[] { 0.84f, 0.035f, 0.032f },
        new[] { 0.9f, 0.0405f, 0.035f },
        new[] { 0.97f, 0.041f, 0.036f },
        new[] { 1f, 0.036f, 0.030f },
    };

    class Joint
    {
        public Transform t;
        public Quaternion bind;
        public Vector3 axis;
    }

    Transform root, parent, handRoot, upper, fore, holder;
    Joint[][] fingers = new Joint[4][];
    Joint[] thumb;

    Vector3 springOff, springVel;
    Vector3 prevGrip, prevVel;
    bool hasPrev;
    float ux, uz, uvx, uvz;
    float equipT = 1f, strafeSm, wadeSm, airVy;
    bool wasGrounded = true;

    public static ViewArm Create(Transform camT, Transform lanternHolder)
    {
        var a = new ViewArm();
        a.Init(camT, lanternHolder);
        return a;
    }

    void Init(Transform camT, Transform lanternHolder)
    {
        parent = camT;
        holder = lanternHolder;
        root = new GameObject("ViewArm").transform;
        root.SetParent(camT, false);
        var skin = Surfaces.Flat(new Color(0.60f, 0.52f, 0.47f), 0.22f);
        var sleeve = Surfaces.Flat(new Color(0.15f, 0.13f, 0.11f), 0.05f);
        BuildArm(sleeve);
        BuildHand(skin);
    }

    public void SetVisible(bool v)
    {
        root.gameObject.SetActive(v);
        if (v) hasPrev = false;
    }

    public void Equip()
    {
        equipT = 0f;
        hasPrev = false;
        springOff = Vector3.zero;
        springVel = Vector3.zero;
        ux = uz = uvx = uvz = 0f;
        airVy = 0f;
    }

    public void Kick(Vector3 velocity)
    {
        springVel += velocity;
    }

    void BuildArm(Material sleeve)
    {
        try
        {
            var ta = Resources.Load<TextAsset>(ArmResource);
            if (ta != null)
            {
                var model = ViewModelGltf.Load(ta.bytes, root, ViewModelMats.Make);
                Transform u, f;
                if (model != null && model.nodes.TryGetValue("UpperArm", out u) && model.nodes.TryGetValue("Forearm", out f))
                {
                    upper = u;
                    fore = f;
                    return;
                }
                if (model != null && model.root != null) Object.Destroy(model.root.gameObject);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("ViewArm: arm failed to load: " + e.Message);
        }
        upper = MakeTube("UpperArm", sleeve, UpperProfile);
        fore = MakeTube("Forearm", sleeve, ForeProfile);
    }

    void BuildHand(Material skin)
    {
        try
        {
            var ta = Resources.Load<TextAsset>(HandResource);
            if (ta != null)
            {
                var data = ViewModelGltf.Load(ta.bytes, root, ViewModelMats.Make);
                if (data != null)
                {
                    handRoot = data.root;
                    BindJoints(data.nodes);
                }
            }
            else Debug.LogWarning("ViewArm: Resources/" + HandResource + ".bytes not found");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("ViewArm: hand failed to load: " + e.Message);
            if (handRoot != null) Object.Destroy(handRoot.gameObject);
            handRoot = null;
            fingers = new Joint[4][];
            thumb = null;
        }
        if (handRoot == null) BuildFallbackHand(skin);
    }

    void BuildFallbackHand(Material skin)
    {
        var go = new GameObject("HandFallback");
        go.transform.SetParent(root, false);
        handRoot = go.transform;
        var fist = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(fist.GetComponent<Collider>());
        fist.transform.SetParent(handRoot, false);
        fist.transform.localPosition = new Vector3(0f, 0.02f, 0.07f);
        fist.transform.localScale = new Vector3(0.095f, 0.06f, 0.11f);
        var rd = fist.GetComponent<Renderer>();
        rd.sharedMaterial = skin;
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rd.receiveShadows = false;
    }

    void BindJoints(System.Collections.Generic.Dictionary<string, Transform> d)
    {
        for (int f = 0; f < 4; f++)
        {
            string n = FingerNames[f];
            string[] names = { n + "-finger-phalanx-proximal", n + "-finger-phalanx-intermediate", n + "-finger-phalanx-distal" };
            var arr = new Joint[3];
            bool ok = true;
            for (int k = 0; k < 3; k++)
            {
                Transform tr;
                if (!d.TryGetValue(names[k], out tr)) { ok = false; break; }
                arr[k] = MakeJoint(tr, Vector3.right);
            }
            fingers[f] = ok ? arr : null;
        }

        string[] tn = { "thumb-metacarpal", "thumb-phalanx-proximal", "thumb-phalanx-distal", "thumb-tip" };
        var tt = new Transform[4];
        bool tok = true;
        for (int k = 0; k < 4; k++)
        {
            Transform tr;
            if (!d.TryGetValue(tn[k], out tr)) { tok = false; break; }
            tt[k] = tr;
        }
        if (!tok) return;
        Vector3 target = new Vector3(0.4435f, 0.0266f, -0.8959f).normalized;
        thumb = new Joint[3];
        for (int k = 0; k < 3; k++)
        {
            Vector3 a = handRoot.InverseTransformPoint(tt[k].position);
            Vector3 b = handRoot.InverseTransformPoint(tt[k + 1].position);
            Vector3 axis = Vector3.Cross((b - a).normalized, target).normalized;
            thumb[k] = MakeJoint(tt[k], axis);
        }
    }

    Joint MakeJoint(Transform t, Vector3 axisHand)
    {
        var j = new Joint();
        j.t = t;
        j.bind = t.localRotation;
        Quaternion parentRel = Quaternion.Inverse(handRoot.rotation) * t.parent.rotation;
        j.axis = Quaternion.Inverse(parentRel) * axisHand;
        return j;
    }

    Transform MakeTube(string name, Material m, float[][] profile)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = TubeMesh(profile, 12);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go.transform;
    }

    static Mesh TubeMesh(float[][] prof, int seg)
    {
        int rings = prof.Length;
        int row = seg + 1;
        var v = new Vector3[rings * row];
        var c = new Color32[v.Length];
        var tri = new int[(rings - 1) * seg * 6];
        for (int r = 0; r < rings; r++)
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                v[r * row + s] = new Vector3(Mathf.Cos(a) * prof[r][1], Mathf.Sin(a) * prof[r][2], prof[r][0]);
                c[r * row + s] = new Color32(255, 255, 255, 255);
            }
        int k = 0;
        for (int r = 0; r < rings - 1; r++)
            for (int s = 0; s < seg; s++)
            {
                int i0 = r * row + s, i1 = i0 + 1, i2 = i0 + row, i3 = i2 + 1;
                tri[k++] = i0; tri[k++] = i1; tri[k++] = i2;
                tri[k++] = i1; tri[k++] = i3; tri[k++] = i2;
            }
        var m = new Mesh();
        m.vertices = v;
        m.colors32 = c;
        m.triangles = tri;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static void PlaceTube(Transform t, Vector3 a, Vector3 b, Vector3 up)
    {
        Vector3 d = b - a;
        float len = Mathf.Max(d.magnitude, 0.001f);
        t.localPosition = a;
        t.localRotation = Quaternion.LookRotation(d / len, up);
        t.localScale = new Vector3(1f, 1f, len);
    }

    static Vector3 SolveElbow(Vector3 s, ref Vector3 w)
    {
        Vector3 d = w - s;
        float dist = d.magnitude;
        float maxD = (UpperLen + ForeLen) * 0.995f;
        if (dist > maxD)
        {
            w = s + d / dist * maxD;
            d = w - s;
            dist = maxD;
        }
        dist = Mathf.Max(dist, 0.1f);
        Vector3 dir = d.normalized;
        float a = (UpperLen * UpperLen - ForeLen * ForeLen + dist * dist) / (2f * dist);
        float h = Mathf.Sqrt(Mathf.Max(0f, UpperLen * UpperLen - a * a));
        Vector3 perp = ElbowPole - dir * Vector3.Dot(ElbowPole, dir);
        if (perp.sqrMagnitude < 0.000001f) perp = Vector3.down;
        perp.Normalize();
        return s + dir * a + perp * h;
    }

    void PoseFingers(float grip, float tighten, float t)
    {
        for (int f = 0; f < 4; f++)
        {
            var fj = fingers[f];
            if (fj == null) continue;
            float n = (Mathf.PerlinNoise(t * 0.7f + f * 3.7f, 1.3f) - 0.5f) * 5f * grip;
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Lerp(RelaxAngles[f][k], GripAngles[f][k], grip) + n + tighten;
                fj[k].t.localRotation = Quaternion.AngleAxis(a, fj[k].axis) * fj[k].bind;
            }
        }
        if (thumb != null)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Lerp(ThumbRelax[k], ThumbGrip[k], grip) + tighten * 0.6f;
                thumb[k].t.localRotation = Quaternion.AngleAxis(a, thumb[k].axis) * thumb[k].bind;
            }
        }
    }

    public void Tick(ViewState s)
    {
        if (s.dt <= 0f || handRoot == null) return;
        float dt = Mathf.Min(s.dt, 0.033f);
        float t = Time.time;
        float w = Mathf.Clamp01(s.speed / 2.4f);
        float r = Mathf.Clamp01(s.run);
        float sw = Mathf.Sin(s.bobT);
        float cs = Mathf.Cos(s.bobT);
        float bounce = Mathf.Sin(s.bobT * 2f + 0.9f);
        float breathe = Mathf.Sin(t * 1.15f) * 0.004f * (1f + s.unease * 2f);

        strafeSm = Mathf.Lerp(strafeSm, s.strafe * w, dt * 6f);
        wadeSm = Mathf.Lerp(wadeSm, s.wading ? 1f : 0f, dt * 3f);
        equipT = Mathf.MoveTowards(equipT, 1f, dt / EquipTime);
        float eq = Mathf.SmoothStep(0f, 1f, equipT);
        float inv = 1f - eq;

        if (!s.grounded) airVy = Mathf.Min(airVy, s.vy);
        else if (!wasGrounded)
        {
            if (airVy < -3f) springVel += new Vector3(0f, airVy * 0.1f, -airVy * 0.03f);
            airVy = 0f;
        }
        wasGrounded = s.grounded;

        springVel += (-SpringK * springOff - SpringC * springVel) * dt;
        springOff += springVel * dt;

        Vector3 g = RestGrip;
        g.x += cs * (0.012f * w + 0.012f * r) - strafeSm * 0.025f;
        g.y += bounce * (0.012f * w + 0.026f * r) + breathe + 0.025f * wadeSm;
        g.z += sw * (0.03f * w + 0.075f * r);
        g += RunTuck * r;
        g += new Vector3(s.lagX * 1.2f, s.lagY * 1.2f, 0f);
        g += new Vector3(-0.05f * s.swing, -0.03f * s.swing, 0.05f * s.swing);
        g += new Vector3(-0.012f, 0.015f, 0.03f) * s.focus;
        g += springOff;
        g += EquipOffset * inv;
        float tremble = s.unease * s.unease * 0.007f;
        g += new Vector3(Mathf.PerlinNoise(t * 9f, 1.7f) - 0.5f, Mathf.PerlinNoise(t * 8f, 5.3f) - 0.5f, Mathf.PerlinNoise(t * 7f, 9.1f) - 0.5f) * tremble;

        float pitchAdd = 13f * s.swing + 9f * r - s.lagY * 60f - springOff.y * 70f + inv * 35f;
        float yawAdd = -s.lagX * 55f - strafeSm * 4f + cs * 2.2f * w - inv * 25f;
        float rollAdd = -8f + cs * 3f * (w + r) + Mathf.Sin(t * 1.7f) * 0.8f - s.lagX * 60f + 7f * s.swing;
        Quaternion rh = Quaternion.Euler(pitchAdd, yawAdd, 0f)
            * Quaternion.LookRotation(new Vector3(0.02f, -0.2f, 1f).normalized, Vector3.up)
            * Quaternion.Euler(0f, 0f, rollAdd);

        Vector3 wrist = g - rh * (GripLocal - WristLocal);
        Vector3 sh = Shoulder + new Vector3(cs * 0.004f * w, bounce * 0.004f * (w + r) + breathe, 0f);
        Vector3 elbow = SolveElbow(sh, ref wrist);
        Vector3 handPos = wrist - rh * WristLocal;
        Vector3 grip = handPos + rh * GripLocal;

        handRoot.localPosition = handPos;
        handRoot.localRotation = rh;
        PlaceTube(upper, sh, elbow, Vector3.up);
        PlaceTube(fore, elbow, wrist, rh * Vector3.up);

        float gripAmt = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0.5f, 1f, equipT));
        float tighten = 4f * s.swing + 3f * r + 6f * s.unease;
        PoseFingers(gripAmt, tighten, t);

        Vector3 vel = hasPrev ? (grip - prevGrip) / dt : Vector3.zero;
        Vector3 acc = hasPrev ? (vel - prevVel) / dt : Vector3.zero;
        prevGrip = grip;
        prevVel = vel;
        hasPrev = true;
        acc = Vector3.ClampMagnitude(acc, 30f);

        float tx = s.lagX * 1.6f + Mathf.Sin(t * 0.9f) * 0.004f * (1f + s.unease * 2f);
        int steps = 2;
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            float ax = -PendOmega * PendOmega * (ux - tx) - 2f * PendDamp * PendOmega * uvx - acc.x * 0.9f;
            float az = -PendOmega * PendOmega * uz - 2f * PendDamp * PendOmega * uvz - acc.z * 0.9f;
            uvx += ax * h;
            uvz += az * h;
            ux += uvx * h;
            uz += uvz * h;
        }
        Vector2 u = Vector2.ClampMagnitude(new Vector2(ux, uz), MaxSwing);
        if (u.x != ux || u.y != uz)
        {
            ux = u.x;
            uz = u.y;
            uvx *= 0.5f;
            uvz *= 0.5f;
        }

        Vector3 worldDown = parent.InverseTransformDirection(Vector3.down);
        Vector3 down = Vector3.Slerp(Vector3.down, worldDown, 0.65f).normalized;
        Vector3 dir = (down * HangLen + new Vector3(ux, 0f, uz)).normalized;
        Vector3 hx = rh * Vector3.right;
        float yaw = Mathf.Atan2(-hx.z, hx.x) * Mathf.Rad2Deg;
        Quaternion lr = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, yaw + GripYawDeg, 0f);
        holder.localRotation = lr;
        holder.localPosition = grip - lr * (Vector3.up * (BarHeight * LanternScale));
    }
}
