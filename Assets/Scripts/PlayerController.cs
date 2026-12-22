using System.Collections;
using UnityEngine;

public class LanternParts
{
    public Transform root;
    public Renderer glass;
    public GameObject flame;
    public Transform doorL, doorR;
    public Transform flameT;
    public Material glassMat, flameMat;
    public bool view;

    public void UpdateFlame(bool on, float flare, float flick, float noise, float swing)
    {
        flame.SetActive(on);
        float fk = Mathf.Clamp(flick, 0.25f, 1.4f);
        if (glassMat != null) glassMat.SetFloat("_Glow", on ? 0.95f * fk : 0f);
        if (flameMat != null) flameMat.SetFloat("_Glow", on ? fk : 0f);
        if (!on)
        {
            ViewModelMats.SetLight(Vector3.zero, Color.black, false);
            return;
        }
        float w = 1f + 0.18f * swing + 0.10f * (noise - 0.5f);
        flameT.localScale = new Vector3(w, flare * (0.85f + 0.3f * noise), w);
        Vector3 lp = flameT.position + flameT.up * 0.012f;
        ViewModelMats.SetLight(lp, new Color(1f, 0.55f, 0.22f) * (ViewModelMats.LanternGain * fk), true);
    }
}

public static class LanternModel
{
    public static LanternParts BuildView(Transform parent)
    {
        try
        {
            var ta = Resources.Load<TextAsset>("ViewModel/lantern");
            if (ta != null)
            {
                var model = ViewModelGltf.Load(ta.bytes, parent, ViewModelMats.Make);
                Transform fl, gl, dr, dl;
                if (model != null && model.nodes.TryGetValue("Flame", out fl) && model.nodes.TryGetValue("Glass", out gl)
                    && model.nodes.TryGetValue("ShutterRight", out dr) && model.nodes.TryGetValue("ShutterLeft", out dl))
                {
                    var parts = new LanternParts { root = model.root, flame = fl.gameObject, flameT = fl, doorR = dr, doorL = dl, view = true };
                    parts.glass = gl.GetComponent<Renderer>();
                    parts.glassMat = parts.glass.sharedMaterial;
                    parts.flameMat = fl.GetComponent<Renderer>().sharedMaterial;
                    return parts;
                }
                if (model != null && model.root != null) Object.Destroy(model.root.gameObject);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Lantern view model failed: " + e.Message);
        }
        return Build(parent, true, true);
    }

    public static LanternParts Build(Transform parent, bool lit, bool shutter = false)
    {
        var root = new GameObject("Lantern").transform;
        root.SetParent(parent, false);
        var iron = Surfaces.Metal(new Color(0.07f, 0.07f, 0.08f), 0.5f);
        var glassMat = Surfaces.Glow(lit ? new Color(1.1f, 0.55f, 0.18f) : new Color(0.10f, 0.08f, 0.06f));
        var parts = new LanternParts { root = root };

        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0f), new Vector3(0.17f, 0.015f, 0.17f), iron);
        var g = Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.105f, 0f), new Vector3(0.12f, 0.075f, 0.12f), glassMat);
        parts.glass = g.GetComponent<Renderer>();
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * Mathf.Deg2Rad;
            Part(root, PrimitiveType.Cube, new Vector3(Mathf.Sin(a) * 0.065f, 0.105f, Mathf.Cos(a) * 0.065f), new Vector3(0.012f, 0.17f, 0.012f), iron);
        }
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.17f, 0.01f, 0.17f), iron);
        var cap = new GameObject("Cap");
        cap.transform.SetParent(root, false);
        cap.transform.localPosition = new Vector3(0f, 0.21f, 0f);
        cap.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cone(0.085f, 0.07f, 10);
        cap.AddComponent<MeshRenderer>().sharedMaterial = iron;
        Part(root, PrimitiveType.Cube, new Vector3(-0.07f, 0.29f, 0f), new Vector3(0.01f, 0.13f, 0.01f), iron).transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
        Part(root, PrimitiveType.Cube, new Vector3(0.07f, 0.29f, 0f), new Vector3(0.01f, 0.13f, 0.01f), iron).transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(0.1f, 0.01f, 0.01f), iron);

        var flame = Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.095f, 0f), new Vector3(0.045f, 0.075f, 0.045f), Surfaces.Glow(new Color(4f, 2.1f, 0.55f)));
        flame.name = "Flame";
        flame.SetActive(lit);
        parts.flame = flame;

        if (shutter)
        {
            var brass = Surfaces.Metal(new Color(0.17f, 0.13f, 0.08f), 0.6f);
            parts.doorR = Door(root, brass, 50f, 180f, true);
            parts.doorL = Door(root, brass, 180f, 310f, false);
        }
        return parts;
    }

    static Transform Door(Transform parent, Material m, float a0, float a1, bool hingeAtStart)
    {
        const float r = 0.079f, y0 = 0.032f, y1 = 0.195f;
        float ha = (hingeAtStart ? a0 : a1) * Mathf.Deg2Rad;
        var hinge = new Vector3(Mathf.Sin(ha) * r, 0f, Mathf.Cos(ha) * r);
        var go = new GameObject(hingeAtStart ? "ShutterRight" : "ShutterLeft");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = hinge;
        go.AddComponent<MeshFilter>().sharedMesh = ArcShell(r, a0, a1, y0, y1, 12, hinge);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    static Mesh ArcShell(float r, float a0, float a1, float y0, float y1, int segs, Vector3 origin)
    {
        int n = segs + 1;
        int o = n * 2;
        var v = new Vector3[n * 4];
        var nm = new Vector3[n * 4];
        var col = new Color32[n * 4];
        for (int i = 0; i < col.Length; i++) col[i] = new Color32(255, 255, 255, 255);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(a0, a1, i / (float)segs) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var b = new Vector3(dir.x * r - origin.x, y0, dir.z * r - origin.z);
            var t = new Vector3(dir.x * r - origin.x, y1, dir.z * r - origin.z);
            v[i * 2] = b; v[i * 2 + 1] = t;
            nm[i * 2] = dir; nm[i * 2 + 1] = dir;
            v[o + i * 2] = b; v[o + i * 2 + 1] = t;
            nm[o + i * 2] = -dir; nm[o + i * 2 + 1] = -dir;
        }
        var tris = new int[segs * 12];
        int k = 0;
        for (int i = 0; i < segs; i++)
        {
            int bi = i * 2, ti = bi + 1, bj = bi + 2, tj = bi + 3;
            tris[k++] = tj; tris[k++] = ti; tris[k++] = bi;
            tris[k++] = tj; tris[k++] = bi; tris[k++] = bj;
            tris[k++] = bi + o; tris[k++] = ti + o; tris[k++] = tj + o;
            tris[k++] = bj + o; tris[k++] = bi + o; tris[k++] = tj + o;
        }
        var m = new Mesh();
        m.vertices = v;
        m.normals = nm;
        m.colors32 = col;
        m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }

    static GameObject Part(Transform p, PrimitiveType t, Vector3 pos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(t);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }
}

public class PlayerController : MonoBehaviour
{
    public static PlayerController I;

    const float ShutterTime = 0.45f;
    const float ShutterOpenAngle = 115f;

    const float FloodRange = 30f, FloodAngle = 98f, FloodInner = 28f;
    const float FloodSpot = 7.4f, FloodFill = 2.2f, FloodPool = 5.5f;
    const float FloodFillRange = 7f, FloodPoolRange = 10f;

    const float FocusRange = 72f, FocusAngle = 34f, FocusInner = 9f;
    const float FocusNear = 3f, FocusFar = 135f;
    const float FocusFill = 0.3f, FocusPool = 0.45f;
    const float FocusFillRange = 3.5f, FocusPoolRange = 5f;
    const float FocusFarDist = 40f;

    public Camera cam;
    public bool Frozen, MoveLocked;
    public bool HasLantern, LanternOn, Focused;
    public float Oil = 100f;
    public float OilBurned, Distance;
    public float Unease;
    public float LookSensitivity = 0.13f;
    public bool Cinema;
    public float CineYaw, CinePitch, CineSpeed = 0.8f, CineShake;

    CharacterController cc;
    Transform camT, holder;
    Light spot, fill, pool;
    LanternParts lantern;
    ViewArm arm;
    readonly ViewState vs = new ViewState();
    Vector2 lastMove;
    bool wadeNow;
    AudioSource stepSrc;
    float yaw, pitch, vy, bobT, stepDist, uneaseAdd, holdT, flick, lagX, lagY;
    float spotDist = 8f, dip = 4f, dipT, echoCool = 20f;
    float shutterT;
    int echoSteps;
    Vector3 curVel, lastSafe;
    Interactable cur;
    bool holdBlocked;
    float titleYaw;
    float lastToast;
    Material matOn, matOff;

    public float Yaw { get { return yaw; } }
    public bool Moving { get; private set; }

    public static PlayerController Create(Camera camera, Vector3 pos, float yawDeg)
    {
        var go = new GameObject("Player");
        go.layer = 2;
        go.transform.position = pos;
        var p = go.AddComponent<PlayerController>();
        p.cam = camera;
        p.Init(yawDeg);
        return p;
    }

    void Init(float yawDeg)
    {
        I = this;
        cc = gameObject.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.32f; cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.42f; cc.slopeLimit = 52f; cc.skinWidth = 0.04f;
        camT = cam.transform;
        camT.SetParent(transform, false);
        camT.localPosition = new Vector3(0f, 1.62f, 0f);
        yaw = yawDeg; titleYaw = yawDeg;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        lastSafe = transform.position;

        holder = new GameObject("LanternHolder").transform;
        holder.SetParent(camT, false);
        lantern = LanternModel.BuildView(holder);
        lantern.root.localScale = Vector3.one * ViewArm.LanternScale;
        arm = ViewArm.Create(camT, holder);
        matOn = Surfaces.Glow(new Color(1.1f, 0.55f, 0.18f));
        matOff = Surfaces.Glow(new Color(0.10f, 0.08f, 0.06f));

        var sg = new GameObject("LanternSpot");
        sg.transform.SetParent(camT, false);
        sg.transform.localPosition = new Vector3(0.18f, -0.12f, 0.15f);
        spot = sg.AddComponent<Light>();
        spot.type = LightType.Spot; spot.range = FloodRange; spot.spotAngle = FloodAngle; spot.innerSpotAngle = FloodInner;
        spot.color = new Color(1f, 0.66f, 0.34f); spot.intensity = 6f;
        spot.shadows = GameSettings.Quality > 0 ? LightShadows.Soft : LightShadows.None;
        spot.shadowStrength = 0.85f; spot.shadowBias = 0.05f; spot.shadowNormalBias = 0.6f;

        var fg = new GameObject("LanternFill");
        fg.transform.SetParent(holder, false);
        fg.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        fill = fg.AddComponent<Light>();
        fill.type = LightType.Point; fill.range = FloodFillRange; fill.intensity = FloodFill; fill.color = new Color(1f, 0.58f, 0.28f);
        fill.shadows = LightShadows.None;

        var pg = new GameObject("LanternPool");
        pg.transform.SetParent(transform, false);
        pg.transform.localPosition = new Vector3(0f, 0.95f, 0.2f);
        pool = pg.AddComponent<Light>();
        pool.type = LightType.Point; pool.range = FloodPoolRange; pool.intensity = FloodPool; pool.color = new Color(1f, 0.6f, 0.3f);
        pool.shadows = LightShadows.None;

        stepSrc = gameObject.AddComponent<AudioSource>();
        stepSrc.spatialBlend = 0f; stepSrc.playOnAwake = false;

        SetLanternVisible(false);
    }

    public void SetLanternVisible(bool v)
    {
        holder.gameObject.SetActive(v);
        if (!v) ViewModelMats.SetLight(Vector3.zero, Color.black, false);
        if (arm != null) arm.SetVisible(v);
        spot.enabled = v && LanternOn;
        fill.enabled = v && LanternOn;
        pool.enabled = v && LanternOn;
    }

    public void EquipLantern()
    {
        HasLantern = true; LanternOn = true;
        Focused = false; shutterT = 0f;
        arm.Equip();
        SetLanternVisible(true);
    }

    public void RefreshQuality() { spot.shadows = GameSettings.Quality > 0 ? LightShadows.Soft : LightShadows.None; }

    public void AddOil(float v) { Oil = Mathf.Min(100f, Oil + v); }
    public void AddUneaseRate(float perSecond) { uneaseAdd += perSecond; }

    public void SetPose(Vector3 pos, float yawDeg, float pitchDeg)
    {
        cc.enabled = false;
        transform.position = pos;
        cc.enabled = true;
        yaw = yawDeg; pitch = pitchDeg; titleYaw = yawDeg;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        camT.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        curVel = Vector3.zero; vy = 0f;
        lastSafe = pos;
    }

    public void ToggleLantern()
    {
        if (!HasLantern) return;
        if (!LanternOn && Oil <= 0.5f) { GameManager.I.Toast("NO OIL LEFT"); return; }
        LanternOn = !LanternOn;
        arm.Kick(new Vector3(0f, -0.35f, 0.25f));
        AudioDirector.Play2D("click", 0.7f, LanternOn ? 1.1f : 0.9f);
    }

    public void ToggleShutter()
    {
        if (!HasLantern) return;
        Focused = !Focused;
        arm.Kick(new Vector3(0.05f, 0.18f, -0.28f));
        StartCoroutine(ShutterClack(Focused));
    }

    IEnumerator ShutterClack(bool closing)
    {
        AudioDirector.Play2D("click", 0.45f, closing ? 0.65f : 1.35f);
        yield return new WaitForSeconds(ShutterTime * 0.85f);
        AudioDirector.Play2D("click", 0.8f, closing ? 0.85f : 1.15f);
    }

    IEnumerator EchoStep(string kind)
    {
        yield return new WaitForSeconds(Random.Range(0.4f, 0.55f));
        Vector3 pos = transform.position - transform.forward * Random.Range(2.5f, 4f) + transform.right * Random.Range(-1f, 1f);
        AudioDirector.Play("step_" + kind, pos, 0.55f, Random.Range(0.82f, 0.98f), 24f);
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        float dt = Time.deltaTime;
        bool title = gm.state == GameManager.State.Title;
        bool active = gm.Playing && !Frozen && !gm.InputBlocked;

        Vector2 mv = Vector2.zero;
        if (active)
        {
            Vector2 ld = TouchControls.LookDelta;
            float k = LookSensitivity * GameSettings.Sensitivity * (1080f / Mathf.Max(480f, Screen.height));
            yaw += ld.x * k;
            pitch = Mathf.Clamp(pitch - ld.y * k, -80f, 80f);
            lagX = Mathf.Lerp(lagX, Mathf.Clamp(-ld.x * 0.0009f, -0.05f, 0.05f), dt * 10f);
            lagY = Mathf.Lerp(lagY, Mathf.Clamp(-ld.y * 0.0009f, -0.05f, 0.05f), dt * 10f);
            if (TouchControls.ConsumeLantern()) ToggleLantern();
            if (TouchControls.ConsumeShutter()) ToggleShutter();
            mv = TouchControls.Move;
        }
        else
        {
            TouchControls.ConsumeLantern();
            TouchControls.ConsumeShutter();
            lagX = Mathf.Lerp(lagX, 0f, dt * 6f); lagY = Mathf.Lerp(lagY, 0f, dt * 6f);
            if (title) yaw = titleYaw + Mathf.Sin(Time.time * 0.12f) * 7f;
        }

        if (gm.state == GameManager.State.Finale && !Frozen && !Cinema)
        {
            Vector2 ld = TouchControls.LookDelta;
            float k = LookSensitivity * GameSettings.Sensitivity * (1080f / Mathf.Max(480f, Screen.height));
            yaw += ld.x * k; pitch = Mathf.Clamp(pitch - ld.y * k, -80f, 80f);
        }

        if (Cinema)
        {
            yaw = Mathf.LerpAngle(yaw, CineYaw, dt * CineSpeed);
            pitch = Mathf.Lerp(pitch, CinePitch, dt * CineSpeed);
        }

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        float feetH = transform.position.y;
        bool wading = feetH < 0.05f && transform.position.y < 0.05f && World.H(transform.position.x, transform.position.z) < -0.1f && !OnDeck();
        float speed = (TouchControls.RunOn ? 4.0f : 2.4f);
        if (wading) speed *= 0.55f;
        if (MoveLocked || !active) mv = Vector2.zero;
        lastMove = mv;
        wadeNow = wading;
        Vector3 want = (transform.forward * mv.y + transform.right * mv.x);
        if (want.sqrMagnitude > 1f) want.Normalize();
        want *= speed;
        curVel = Vector3.MoveTowards(curVel, want, 13f * dt);
        if (cc.isGrounded) vy = -2f; else vy -= 18f * dt;
        if (cc.enabled) cc.Move((curVel + Vector3.up * vy) * dt);
        Moving = curVel.magnitude > 0.3f;

        if (transform.position.y < -1.1f)
        {
            cc.enabled = false; transform.position = lastSafe; cc.enabled = true;
            if (Time.time - lastToast > 3f) { gm.Toast("THE WATER IS TOO DEEP"); lastToast = Time.time; }
        }
        else if (cc.isGrounded && transform.position.y > -0.5f) lastSafe = transform.position;

        float hSpeed = new Vector2(curVel.x, curVel.z).magnitude;
        if (gm.Playing) Distance += hSpeed * dt;
        bobT += hSpeed * dt * 1.8f;
        float run = Mathf.InverseLerp(2.4f, 4f, hSpeed);
        float amp = Mathf.Clamp01(hSpeed / 2.4f) * (0.032f + run * 0.02f);
        float breathe = Mathf.Sin(Time.time * 1.15f) * 0.004f * (1f + Unease * 2f);
        camT.localPosition = new Vector3(Mathf.Cos(bobT) * amp * 0.6f, 1.62f + Mathf.Sin(bobT * 2f) * amp + breathe, 0f);
        if (CineShake > 0.001f) camT.localPosition += Random.insideUnitSphere * CineShake * 0.03f;
        float roll = Mathf.Cos(bobT) * amp * 18f + Mathf.Sin(Time.time * 0.7f) * Unease * 0.8f;
        camT.localRotation = Quaternion.Euler(pitch, 0f, roll);

        if (Moving && cc.isGrounded && gm.Playing)
        {
            stepDist += hSpeed * dt;
            float stride = 1.5f - run * 0.25f;
            if (stepDist >= stride)
            {
                stepDist = 0f;
                string kind = wading ? "water" : DetectSurface();
                stepSrc.pitch = Random.Range(0.88f, 1.1f);
                stepSrc.PlayOneShot(ProcAudio.Get("step_" + kind), (0.35f + run * 0.3f) * (kind == "water" ? 0.9f : 1f));
                if (echoSteps > 0) { echoSteps--; StartCoroutine(EchoStep(kind)); }
            }
        }
        else stepDist = Mathf.Min(stepDist, 1f);

        UpdateLantern(dt, hSpeed);

        if (active) Interact(dt); else { ClearTarget(); }

        UpdateUnease(dt, gm);
    }

    bool OnDeck()
    {
        RaycastHit h;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out h, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return h.collider.GetComponentInParent<SurfaceTag>() != null;
        return false;
    }

    string DetectSurface()
    {
        RaycastHit h;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out h, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var t = h.collider.GetComponentInParent<SurfaceTag>();
            if (t != null) return t.kind;
            return World.TerrainSurface(h.point.x, h.point.z);
        }
        return "grass";
    }

    void UpdateLantern(float dt, float hSpeed)
    {
        if (!HasLantern) return;

        shutterT = Mathf.MoveTowards(shutterT, Focused ? 1f : 0f, dt / ShutterTime);
        float e = Mathf.SmoothStep(0f, 1f, shutterT);
        float swing = Mathf.Sin(shutterT * Mathf.PI);

        if (LanternOn)
        {
            float burn = Mathf.Min(Oil, 0.13f * dt);
            Oil -= burn;
            OilBurned += burn;
            if (Oil <= 0f) { Oil = 0f; LanternOn = false; GameManager.I.Toast("THE FLAME GUTTERS OUT"); AudioDirector.Play2D("snuff", 0.6f); }
        }
        float low = Mathf.Clamp01(Oil / 14f);
        flick += dt * (7f + (1f - low) * 14f);
        float n = Mathf.PerlinNoise(flick, 3.1f), n2 = Mathf.PerlinNoise(flick * 2.6f, 9.7f);
        float f = 0.9f + 0.12f * n + 0.06f * n2;
        if (low < 1f) f *= Mathf.Lerp(0.35f, 1f, low) * (0.75f + 0.25f * n2);
        f *= 1f - Unease * 0.18f * Mathf.PerlinNoise(Time.time * 3f, 1f);
        if (Unease > 0.55f)
        {
            dip -= dt;
            if (dip <= 0f) { dip = Random.Range(2f, 6f); dipT = 0.25f; }
        }
        if (dipT > 0f) { dipT -= dt; f *= 0.45f; }

        if (LanternOn)
        {
            float want = Mathf.Lerp(12f, 55f, e);
            RaycastHit rh;
            if (Physics.Raycast(camT.position, camT.forward, out rh, Mathf.Lerp(14f, 75f, e), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) want = rh.distance;
            spotDist = Mathf.MoveTowards(spotDist, want, dt * Mathf.Lerp(16f, 70f, e));
        }
        float adaptFlood = Mathf.Lerp(0.5f, 2.3f, Mathf.Clamp01((spotDist - 1f) / 8f));
        float reach = Mathf.Pow(Mathf.Clamp01((spotDist - 3f) / (FocusFarDist - 3f)), 1.5f);
        float focusI = Mathf.Lerp(FocusNear, FocusFar, reach);

        spot.enabled = LanternOn; fill.enabled = LanternOn; pool.enabled = LanternOn;
        spot.spotAngle = Mathf.Lerp(FloodAngle, FocusAngle, e);
        spot.innerSpotAngle = Mathf.Lerp(FloodInner, FocusInner, e);
        spot.range = Mathf.Lerp(FloodRange, FocusRange, e);
        spot.intensity = Mathf.Lerp(FloodSpot * adaptFlood, focusI, e) * f;
        fill.range = Mathf.Lerp(FloodFillRange, FocusFillRange, e);
        fill.intensity = Mathf.Lerp(FloodFill, FocusFill, e) * f;
        pool.range = Mathf.Lerp(FloodPoolRange, FocusPoolRange, e);
        pool.intensity = Mathf.Lerp(FloodPool, FocusPool, e) * f;

        if (lantern.doorR != null && lantern.doorL != null)
        {
            float eR = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shutterT * 1.2f));
            float eL = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shutterT * 1.2f - 0.2f));
            lantern.doorR.localRotation = Quaternion.Euler(0f, -ShutterOpenAngle * (1f - eR), 0f);
            lantern.doorL.localRotation = Quaternion.Euler(0f, ShutterOpenAngle * (1f - eL), 0f);
        }

        float flare = 1f + 0.45f * swing;
        if (lantern.view)
        {
            lantern.UpdateFlame(LanternOn, flare, f, n, swing);
        }
        else
        {
            lantern.flame.SetActive(LanternOn);
            lantern.flame.transform.localScale = new Vector3(0.045f * (1f + 0.2f * swing), 0.075f * (0.85f + 0.3f * n) * flare, 0.045f * (1f + 0.2f * swing));
            var mat = LanternOn ? matOn : matOff;
            if (lantern.glass.sharedMaterial != mat) lantern.glass.sharedMaterial = mat;
        }

        vs.dt = dt;
        vs.speed = hSpeed;
        vs.run = Mathf.InverseLerp(2.4f, 4f, hSpeed);
        vs.strafe = lastMove.x;
        vs.lagX = lagX;
        vs.lagY = lagY;
        vs.swing = swing;
        vs.focus = e;
        vs.unease = Unease;
        vs.vy = vy;
        vs.bobT = bobT;
        vs.grounded = cc.isGrounded;
        vs.wading = wadeNow;
        arm.Tick(vs);
    }

    void ClearTarget()
    {
        cur = null; holdT = 0f;
        if (TouchControls.I != null) TouchControls.I.SetPrompt("", false, 0f);
        TouchControls.ConsumeInteract();
    }

    void Interact(float dt)
    {
        RaycastHit hit;
        Interactable found = null;
        if (Physics.SphereCast(camT.position, 0.09f, camT.forward, out hit, 2.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            found = hit.collider.GetComponentInParent<Interactable>();
            if (found != null && !found.Available()) found = null;
        }
        if (found != cur) { cur = found; holdT = 0f; }
        if (cur == null) { ClearTarget(); return; }

        bool held = TouchControls.InteractHeld;
        if (!held) holdBlocked = false;
        string text = cur.GetPrompt();
        if (cur.holdTime <= 0f)
        {
            TouchControls.I.SetPrompt(text, true, 0f);
            if (TouchControls.ConsumeInteract()) cur.Interact();
        }
        else
        {
            TouchControls.ConsumeInteract();
            if (held && !holdBlocked)
            {
                holdT += dt;
                if (holdT >= cur.holdTime)
                {
                    holdT = 0f; holdBlocked = true;
                    var c = cur;
                    c.Interact();
                    TouchControls.I.SetPrompt("", false, 0f);
                    return;
                }
            }
            else holdT = Mathf.Max(0f, holdT - dt * 3f);
            TouchControls.I.SetPrompt("HOLD   " + text, true, holdT / cur.holdTime);
        }
    }

    void UpdateUnease(float dt, GameManager gm)
    {
        if (!gm.Playing || Frozen || !HasLantern) { Unease = Mathf.MoveTowards(Unease, gm.Playing ? Unease : 0f, dt * 0.2f); uneaseAdd = 0f; return; }
        bool dark = !LanternOn;
        float dread = World.DreadAt(transform.position);
        float rate = uneaseAdd;
        uneaseAdd = 0f;
        if (dark) rate += 0.05f;
        rate += dread * (dark ? 0.06f : 0.03f);
        if (World.NearLitLamp(transform.position)) rate -= 0.2f;
        else if (!dark && dread <= 0.01f) rate -= 0.03f;
        Unease = Mathf.Clamp01(Unease + rate * dt);
        if (Unease >= 1f) gm.Blackout();

        echoCool -= dt;
        if (echoCool <= 0f && Moving)
        {
            echoCool = Random.Range(25f, 55f);
            if (gm.Tier >= 1 && Random.value < 0.25f + dread * 0.8f + Unease * 0.5f) echoSteps = Random.Range(5, 10);
        }
    }
}
