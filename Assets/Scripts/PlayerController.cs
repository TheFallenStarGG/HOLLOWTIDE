using System.Collections;
using UnityEngine;

public class LanternParts
{
    public Transform root;
    public Renderer glass;
    public GameObject flame;
}

public static class LanternModel
{
    public static LanternParts Build(Transform parent, bool lit)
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
        return parts;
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

    public Camera cam;
    public bool Frozen, MoveLocked;
    public bool HasLantern, LanternOn;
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
    AudioSource stepSrc;
    float yaw, pitch, vy, bobT, stepDist, uneaseAdd, holdT, flick, lagX, lagY;
    float spotDist = 8f, dip = 4f, dipT, echoCool = 20f;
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
        holder.localPosition = new Vector3(0.3f, -0.32f, 0.55f);
        lantern = LanternModel.Build(holder, true);
        lantern.root.localScale = Vector3.one * 1.15f;
        matOn = Surfaces.Glow(new Color(1.1f, 0.55f, 0.18f));
        matOff = Surfaces.Glow(new Color(0.10f, 0.08f, 0.06f));

        var sg = new GameObject("LanternSpot");
        sg.transform.SetParent(camT, false);
        sg.transform.localPosition = new Vector3(0.18f, -0.12f, 0.15f);
        spot = sg.AddComponent<Light>();
        spot.type = LightType.Spot; spot.range = 26f; spot.spotAngle = 98f; spot.innerSpotAngle = 28f;
        spot.color = new Color(1f, 0.66f, 0.34f); spot.intensity = 6f;
        spot.shadows = GameSettings.Quality > 0 ? LightShadows.Soft : LightShadows.None;
        spot.shadowStrength = 0.85f; spot.shadowBias = 0.05f; spot.shadowNormalBias = 0.6f;

        var fg = new GameObject("LanternFill");
        fg.transform.SetParent(holder, false);
        fg.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        fill = fg.AddComponent<Light>();
        fill.type = LightType.Point; fill.range = 7f; fill.intensity = 1.8f; fill.color = new Color(1f, 0.58f, 0.28f);
        fill.shadows = LightShadows.None;

        var pg = new GameObject("LanternPool");
        pg.transform.SetParent(transform, false);
        pg.transform.localPosition = new Vector3(0f, 0.95f, 0.2f);
        pool = pg.AddComponent<Light>();
        pool.type = LightType.Point; pool.range = 9f; pool.intensity = 4.6f; pool.color = new Color(1f, 0.6f, 0.3f);
        pool.shadows = LightShadows.None;

        stepSrc = gameObject.AddComponent<AudioSource>();
        stepSrc.spatialBlend = 0f; stepSrc.playOnAwake = false;

        SetLanternVisible(false);
    }

    public void SetLanternVisible(bool v)
    {
        holder.gameObject.SetActive(v);
        spot.enabled = v && LanternOn;
        fill.enabled = v && LanternOn;
        pool.enabled = v && LanternOn;
    }

    public void EquipLantern()
    {
        HasLantern = true; LanternOn = true;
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
        AudioDirector.Play2D("click", 0.7f, LanternOn ? 1.1f : 0.9f);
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
            mv = TouchControls.Move;
        }
        else
        {
            TouchControls.ConsumeLantern();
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
            float want = 12f;
            RaycastHit rh;
            if (Physics.Raycast(camT.position, camT.forward, out rh, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) want = rh.distance;
            spotDist = Mathf.MoveTowards(spotDist, want, dt * 16f);
        }
        float adapt = Mathf.Lerp(0.5f, 2.3f, Mathf.Clamp01((spotDist - 1f) / 8f));

        spot.enabled = LanternOn; fill.enabled = LanternOn; pool.enabled = LanternOn;
        spot.intensity = 6.2f * adapt * f;
        fill.intensity = 1.8f * f;
        pool.intensity = 4.6f * f;
        lantern.flame.SetActive(LanternOn);
        lantern.flame.transform.localScale = new Vector3(0.045f, 0.075f * (0.85f + 0.3f * n), 0.045f);
        var mat = LanternOn ? matOn : matOff;
        if (lantern.glass.sharedMaterial != mat) lantern.glass.sharedMaterial = mat;
        float bx = Mathf.Sin(bobT) * 0.012f * Mathf.Clamp01(hSpeed / 2f);
        float by = Mathf.Abs(Mathf.Cos(bobT)) * 0.014f * Mathf.Clamp01(hSpeed / 2f);
        holder.localPosition = new Vector3(0.3f + bx + lagX, -0.32f + by + lagY, 0.55f);
        holder.localRotation = Quaternion.Euler(lagY * 120f, 0f, lagX * -160f + Mathf.Sin(Time.time * 1.7f) * 0.8f);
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
