using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class IntroGlow : MonoBehaviour
{
    public float size = 1f, level = 1f, wobble = 0.1f, speed = 1.5f;
    float phase;
    Renderer rend;

    void Awake()
    {
        phase = Random.value * 6.28f;
        rend = GetComponent<Renderer>();
    }

    void LateUpdate()
    {
        var c = Camera.main;
        if (c != null) transform.rotation = c.transform.rotation;
        float k = Mathf.Max(0f, level) * (1f + wobble * Mathf.Sin(Time.unscaledTime * speed + phase));
        transform.localScale = Vector3.one * size * k;
        if (rend != null) rend.enabled = k > 0.01f;
    }
}

public class IntroDirector : MonoBehaviour
{
    class Beat
    {
        public string id, who, text;
        public float gap, dur, start, end;
        public AudioClip clip;
    }

    class Shot
    {
        public float start, end, fadeIn, fadeOut;
        public System.Action<float, float> cam;
    }

    class Ev
    {
        public float t;
        public System.Action a;
    }

    class Fig
    {
        public Transform root, head;
        public Vector3 rest;
        public float yaw, yaw0, tilt, sink, sinkAt, phase;
        public bool track, near;
        public float headYaw, delay, seenAt = -1f;
    }

    class GlowCtl
    {
        public IntroGlow g;
        public float target, rate = 1.6f;
        public Light light;
        public float power;
    }

    public bool Done { get; private set; }

    const string OrderText = "NORTHERN LIGHTS BOARD\nRELIEF ORDER No. 417\n\nTO THE RELIEF KEEPER:\n\nNo word from Gull's End Light\nin six days.\n\nThe radio is silent. The keeper's\nfamily is not accounted for.\n\nProceed by the first boat.\n\nKEEP THE LIGHT.";

    static readonly Vector3 P0 = new Vector3(-10f, 0f, -70f), P1 = new Vector3(-12f, 0f, -48f), P2 = new Vector3(-4f, 0f, -32f), P3 = new Vector3(-2.5f, 0f, -15.4f);
    static readonly Vector3 Lamp = new Vector3(6f, 37.1f, 98f);
    static readonly Vector3 FinalPos = new Vector3(0f, 2.55f, -14.6f);

    GameManager gm;
    Camera cam;
    Transform camT, origParent;
    float origFar;
    Vector3 origLocalPos;
    Quaternion origLocalRot;

    Transform stage, boatRoot, shipRoot, figRoot, beamRoot;
    LanternParts boatLantern;
    Light boatLight, lampLight, shipLightA, shipLightB;
    IntroGlow boatGlint, lampGlow;
    Material beamOuter, beamInner;
    Transform oarL, oarR;
    float oarPhase, oarAmt;
    readonly Renderer[] shipGlobes = new Renderer[40];
    Material shipLit, shipDark;
    readonly List<Fig> figs = new List<Fig>();
    readonly List<GlowCtl> ctls = new List<GlowCtl>();
    Transform paper, ansel;
    AudioSource seaSrc;
    Text titleT;
    float lid, seaVol = 0.3f, lanternFade = 1f;
    bool allWatch;
    readonly List<GlowCtl> schoolG = new List<GlowCtl>(), canneryG = new List<GlowCtl>(), postG = new List<GlowCtl>();
    IntroGlow[] shipGlints = new IntroGlow[40];
    float[] shipOffAt = new float[40];
    float[] shipLv = new float[40];

    readonly List<Beat> beats = new List<Beat>();
    readonly Dictionary<string, Beat> bm = new Dictionary<string, Beat>();
    readonly List<Shot> shots = new List<Shot>();
    readonly List<Ev> events = new List<Ev>();
    int evI;

    Canvas canvas;
    Image cover, topBar, botBar, hintBar;
    Text subT, logT, wrenT, hintTxt;
    RectTransform topRt, botRt;
    float barFrac, barPx, barAmt;

    AudioSource voiceSrc, humSrc;
    AudioSource[] srcs = new AudioSource[8];
    int srcI;
    AudioClip boomClip, swellClip;

    float T, skipHold, hintT, nextOar, nextTin, humTarget;
    float cFov = 60f, cRoll, fog = 1f, expo, bloomB, unease, bed = 0.7f, rowVol = 0.35f;
    Vector3 cPos, cLook;
    bool hand = true, rowing, tins, finished, seen;
    int curBeat = -1;
    float lampLevel, lampDeathT = -1f, lampOnT = -1f, beamAng;
    Vector3 shipBase;
    bool pendingRestore;

    public static IEnumerator Play(GameManager g)
    {
        IntroDirector d = null;
        try { d = Create(g); }
        catch (System.Exception e) { Debug.LogError("Intro setup failed: " + e); d = null; }
        if (d == null) yield break;
        float guard = 0f;
        while (d != null && !d.Done && guard < 420f)
        {
            guard += Time.unscaledDeltaTime;
            yield return null;
        }
        if (d != null && !d.Done) d.Restore();
    }

    static IntroDirector Create(GameManager g)
    {
        var go = new GameObject("IntroDirector");
        var d = go.AddComponent<IntroDirector>();
        try
        {
            d.gm = g;
            d.Setup();
            return d;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Intro build failed: " + e);
            d.Restore();
            return null;
        }
    }

    static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
    static float EaseOut(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u); }

    static Vector3 BezP(float s)
    {
        s = Mathf.Clamp01(s);
        float k = 1f - s;
        return k * k * k * P0 + 3f * k * k * s * P1 + 3f * k * s * s * P2 + s * s * s * P3;
    }

    static Vector3 BezD(float s)
    {
        s = Mathf.Clamp01(s);
        float k = 1f - s;
        return 3f * k * k * (P1 - P0) + 6f * k * s * (P2 - P1) + 3f * s * s * (P3 - P2);
    }

    Beat B(string id) { return bm[id]; }

    void AddBeat(string id, string who, string text, float gap, float dur)
    {
        var b = new Beat { id = id, who = who, text = text, gap = gap, dur = dur };
        beats.Add(b);
        bm[id] = b;
    }

    void Schedule()
    {
        AddBeat("wren_01", "wren", "Papa says if the light goes out, we have to be very quiet.", 2.8f, 0f);
        AddBeat("ansel_01", "ansel", "Wake up. That's her. Gull's End.", 2.4f, 0f);
        AddBeat("order", "", "", 0.3f, 5.5f);
        AddBeat("ansel_02", "ansel", "Keeper's name is Hale. Got a wife, and a little girl.", 0.4f, 0f);
        AddBeat("ansel_03", "ansel", "Thirty years on this water, and I've never seen that lamp go\u2014", 1.8f, 0f);
        AddBeat("dead", "", "", 0f, 6f);
        AddBeat("ansel_04", "ansel", "...Row's not far now. Say nothing.", 0f, 0f);
        AddBeat("ansel_05", "ansel", "That's the Marta Lise. Don't look at her long.", 4.5f, 0f);
        AddBeat("ansel_06", "ansel", "She came home with every lantern lit, and nobody aboard.", 1.6f, 0f);
        AddBeat("hale_01", "hale", "Night nine. The children are counting people who aren't there.", 5.5f, 0f);
        AddBeat("hale_02", "hale", "Night twenty-one. The cannery is running. There's no one inside.", 2.6f, 0f);
        AddBeat("hale_03", "hale", "Night thirty-eight. Every lamp on the path was burning. I didn't light them.", 2.6f, 0f);
        AddBeat("ansel_07", "ansel", "Eyes in the boat. Whatever you do, don't wave.", 2.8f, 0f);
        AddBeat("ansel_08", "ansel", "They're not watching the tower anymore.", 5.5f, 0f);
        AddBeat("ansel_09", "ansel", "I'll be back at first light. If there's a light to come back to.", 8f, 0f);
        AddBeat("leave", "", "", 0.5f, 6.5f);
        AddBeat("wren_02", "wren", "You came on the boat. Will you turn it back on?", 0.6f, 0f);
        AddBeat("tail", "", "", 0.6f, 2.8f);

        float t = 0f;
        foreach (var b in beats)
        {
            b.start = t + b.gap;
            if (b.who != "")
            {
                b.clip = Resources.Load<AudioClip>("Intro/" + b.id);
                b.dur = b.clip != null ? b.clip.length + 0.15f : 0.55f + b.text.Length * 0.075f;
            }
            b.end = b.start + b.dur;
            t = b.end;
        }
    }

    void AddShot(float end, float fadeIn, float fadeOut, System.Action<float, float> cam)
    {
        float start = shots.Count == 0 ? 0f : shots[shots.Count - 1].end;
        shots.Add(new Shot { start = start, end = Mathf.Max(end, start + 0.5f), fadeIn = fadeIn, fadeOut = fadeOut, cam = cam });
    }

    void At(float t, System.Action a) { events.Add(new Ev { t = t, a = a }); }

    IntroGlow MakeGlow(Transform parent, Vector3 localPos, Color c, float size, float level)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        var col = g.GetComponent<Collider>();
        if (col != null) Destroy(col);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = Surfaces.Additive(Surfaces.SoftDisc(), c);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var ig = g.AddComponent<IntroGlow>();
        ig.size = size; ig.level = level;
        return ig;
    }

    GlowCtl Ctl(IntroGlow g, float rate)
    {
        var c = new GlowCtl { g = g, target = g.level, rate = rate };
        ctls.Add(c);
        return c;
    }

    GlowCtl Site(Vector3 at, float size, float range, float power, float rate)
    {
        var c = Ctl(MakeGlow(stage, at, new Color(1f, 0.62f, 0.3f, 0.7f), size, 0f), rate);
        c.light = MakeLight(stage, at + new Vector3(0f, 0f, -0.7f), new Color(1f, 0.6f, 0.28f), range, 0f, false);
        c.power = power;
        return c;
    }

    Light MakeLight(Transform parent, Vector3 localPos, Color c, float range, float intensity, bool on)
    {
        var go = new GameObject("ILight");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        l.enabled = on;
        return l;
    }

    void BuildBoat()
    {
        boatRoot = new GameObject("IBoat").transform;
        boatRoot.SetParent(stage, false);
        World.CinematicRowboat(boatRoot);
        CineModels.RowboatFittings(boatRoot);
        oarL = CineModels.Oar(boatRoot, -1f);
        oarR = CineModels.Oar(boatRoot, 1f);
        boatLantern = LanternModel.Build(boatRoot, true);
        boatLantern.root.localPosition = new Vector3(0.28f, 0.71f, 1.7f);
        boatLantern.root.localScale = Vector3.one * 1.15f;
        boatLight = MakeLight(boatRoot, new Vector3(0.28f, 1.1f, 1.7f), new Color(1f, 0.62f, 0.3f), 15f, 3.2f, true);
        boatGlint = MakeGlow(boatRoot, new Vector3(0.28f, 1.0f, 1.7f), new Color(1f, 0.6f, 0.25f, 0.55f), 1.1f, 1f);
        BuildPaper();
        BuildAnsel();
        AnimateOars(0f);
    }

    void BuildPaper()
    {
        var go = new GameObject("IOrder");
        go.transform.SetParent(boatRoot, false);
        Vector3 at = new Vector3(0f, 0.78f, 0.62f), eye = new Vector3(0f, 1f, 0.25f);
        go.transform.localPosition = at;
        go.transform.localRotation = Quaternion.LookRotation(at - eye, Vector3.up);
        paper = go.transform;

        var cgo = new GameObject("Sheet");
        cgo.transform.SetParent(paper, false);
        var cv = cgo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 3f;
        var rt = cgo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 760f);
        rt.localScale = Vector3.one * 0.00036f;
        UiKit.Img(UiKit.Stretch("Back", rt), UiKit.White, new Color(0.50f, 0.43f, 0.31f, 1f));
        var txt = UiKit.Txt(rt, "Order", OrderText, 33, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(550f, 720f), false, true, FontRole.Typewriter);
        txt.color = new Color(0.07f, 0.05f, 0.03f, 1f);
        var sh = txt.GetComponent<Shadow>();
        if (sh != null) Destroy(sh);

        var f = new Forge(811);
        var skin = Surfaces.Cloth(new Color(0.42f, 0.29f, 0.22f));
        var coat = Surfaces.Cloth(new Color(0.07f, 0.09f, 0.11f));
        foreach (float side in new[] { -1f, 1f })
        {
            f.Rod(skin, new Vector3(side * 0.125f, -0.105f, -0.004f), new Vector3(side * 0.082f, -0.075f, -0.012f), 0.017f, 0.01f, 12);
            f.Ball(skin, new Vector3(side * 0.082f, -0.075f, -0.012f), new Vector3(0.011f, 0.012f, 0.008f), 12);
            f.Ball(skin, new Vector3(side * 0.132f, -0.112f, 0.006f), new Vector3(0.028f, 0.036f, 0.024f), 14);
            f.Rod(coat, new Vector3(side * 0.14f, -0.13f, 0f), new Vector3(side * 0.24f, -0.3f, -0.07f), 0.033f, 0.055f, 14);
        }
        f.Build(paper);
    }

    void BuildAnsel()
    {
        var go = new GameObject("IAnsel");
        go.transform.SetParent(boatRoot, false);
        ansel = go.transform;
        ansel.localPosition = new Vector3(0f, 0f, -0.55f);
        var f = new Forge(812);
        var coat = Surfaces.Cloth(new Color(0.09f, 0.10f, 0.09f));
        var hat = Surfaces.Cloth(new Color(0.14f, 0.11f, 0.06f));
        var skin = Surfaces.Cloth(new Color(0.36f, 0.25f, 0.19f));
        var beard = Surfaces.Cloth(new Color(0.34f, 0.33f, 0.31f));
        f.Lathe(coat, new Vector3(0f, 0.3f, 0f), Quaternion.identity, 24, new Vector2(0f, 0f), new Vector2(0.27f, 0f), new Vector2(0.22f, 0.3f), new Vector2(0.25f, 0.55f), new Vector2(0.15f, 0.68f), new Vector2(0f, 0.7f));
        f.Ball(skin, new Vector3(0f, 1.11f, 0.02f), new Vector3(0.11f, 0.13f, 0.11f), 20);
        f.Ball(beard, new Vector3(0f, 1.05f, 0.09f), new Vector3(0.085f, 0.08f, 0.055f), 16);
        f.Lathe(hat, new Vector3(0f, 1.17f, 0.01f), Quaternion.identity, 24, new Vector2(0f, 0f), new Vector2(0.21f, 0f), new Vector2(0.125f, 0.035f), new Vector2(0.105f, 0.11f), new Vector2(0f, 0.135f));
        foreach (float side in new[] { -1f, 1f })
        {
            f.Rod(coat, new Vector3(side * 0.22f, 0.88f, 0f), new Vector3(side * 0.34f, 0.68f, 0.18f), 0.075f, 0.055f, 12);
            f.Rod(coat, new Vector3(side * 0.34f, 0.68f, 0.18f), new Vector3(side * 0.36f, 0.76f, 0.42f), 0.055f, 0.045f, 12);
            f.Ball(skin, new Vector3(side * 0.36f, 0.77f, 0.44f), new Vector3(0.042f, 0.042f, 0.05f), 12);
        }
        f.Build(ansel);
        go.SetActive(false);
    }

    void AnimateOars(float dt)
    {
        oarAmt = Mathf.MoveTowards(oarAmt, rowing ? 1f : 0f, dt * 1.2f);
        oarPhase += dt * oarAmt * Mathf.PI * 2f / 3.4f;
        float sweep = Mathf.Cos(oarPhase) * 27f * oarAmt;
        float dip = 19f + Mathf.Sin(oarPhase) * 9f * oarAmt;
        if (oarL != null) oarL.localRotation = Quaternion.Euler(0f, -sweep, dip);
        if (oarR != null) oarR.localRotation = Quaternion.Euler(0f, sweep, -dip);
    }

    void BuildShip()
    {
        shipRoot = new GameObject("IShip").transform;
        shipRoot.SetParent(stage, false);
        shipLit = Surfaces.Glow(new Color(1.6f, 0.9f, 0.4f));
        shipDark = Surfaces.Glow(new Color(0.03f, 0.025f, 0.02f));
        CineModels.GhostShip(shipRoot);
        var frames = new List<Vector3>();
        int n = 0;
        for (int i = 0; i < 20; i++)
        {
            float z = -3.9f + i * 0.4f;
            for (int side = 0; side < 2; side++)
            {
                float u = (z + 4.4f) / 10.3f;
                float half = u < 0.45f ? Mathf.Lerp(1.2f, 1.58f, Mathf.Sin(u / 0.45f * Mathf.PI * 0.5f)) : 1.58f * Mathf.Cos(Mathf.Pow((u - 0.45f) / 0.55f, 1.6f) * Mathf.PI * 0.5f);
                float x = (side == 0 ? -1f : 1f) * (half + 0.1f);
                float y = 1.42f + 1.5f * (u - 0.45f) * (u - 0.45f);
                var at = new Vector3(x, y, z);
                frames.Add(at);
                shipGlobes[n] = CineModels.ShipLantern(shipRoot, at, shipLit);
                shipGlints[n] = MakeGlow(shipRoot, at + Vector3.up * 0.02f, new Color(1f, 0.62f, 0.28f, 0.6f), 0.95f, 1f);
                shipGlints[n].wobble = 0.06f;
                shipOffAt[n] = float.MaxValue;
                shipLv[n] = 1f;
                n++;
            }
        }
        CineModels.ShipLanternFrames(shipRoot, frames);
        shipLightA = MakeLight(shipRoot, new Vector3(0f, 2.2f, 2.5f), new Color(1f, 0.62f, 0.3f), 18f, 2.2f, true);
        shipLightB = MakeLight(shipRoot, new Vector3(0f, 2.2f, -2.5f), new Color(1f, 0.62f, 0.3f), 18f, 2.2f, true);
    }

    Fig MakeFig(Vector3 pos)
    {
        var f = new Fig();
        Transform head;
        var r = CineModels.Figure(figRoot, out head).transform;
        r.position = pos;
        f.root = r; f.head = head; f.rest = pos; f.phase = Random.value * 6.28f;
        f.yaw0 = Mathf.Atan2(Lamp.x - pos.x, Lamp.z - pos.z) * Mathf.Rad2Deg;
        f.yaw = f.yaw0;
        r.rotation = Quaternion.Euler(0f, f.yaw, 0f);
        figs.Add(f);
        return f;
    }

    Fig FigAt(float s, float lateral)
    {
        Vector3 p = BezP(s);
        Vector3 d = BezD(s); d.y = 0f; d.Normalize();
        Vector3 right = new Vector3(d.z, 0f, -d.x);
        Vector3 pos = p + right * lateral;
        pos.y = -0.82f;
        var f = MakeFig(pos);
        f.delay = 0.25f + 0.6f * Random.value;
        return f;
    }

    void BuildStage()
    {
        stage = new GameObject("IntroStage").transform;
        BuildBoat();

        BuildShip();
        Vector3 sd = BezD(0.23f); sd.y = 0f; sd.Normalize();
        shipDir = sd;
        shipBase = BezP(0.23f) - new Vector3(sd.z, 0f, -sd.x) * 6f;
        shipYaw = Mathf.Atan2(-sd.x, -sd.z) * Mathf.Rad2Deg;
        PlaceShip(0f);
        shipRoot.gameObject.SetActive(false);

        figRoot = new GameObject("IFigs").transform;
        figRoot.SetParent(stage, false);
        float[] ss = { 0.49f, 0.535f, 0.575f, 0.615f, 0.65f, 0.69f, 0.73f, 0.80f, 0.85f, 0.90f, 0.945f };
        float[] lat = { 3.6f, -3.4f, 3.3f, -4.6f, 3.9f, -3.3f, 5.2f, -5.4f, 5.6f, -5.8f, 5.7f };
        for (int i = 0; i < ss.Length; i++)
        {
            FigAt(ss[i], lat[i]);
            FigAt(ss[i] + 0.018f, -Mathf.Sign(lat[i]) * (8f + (i % 3) * 3f));
        }
        figRoot.gameObject.SetActive(false);

        beamRoot = new GameObject("IBeam").transform;
        beamRoot.SetParent(stage, false);
        beamRoot.position = Lamp;
        var bmesh = MeshKit.Beam(150f, 0.3f, 11f, 48);
        beamOuter = Surfaces.Additive(Surfaces.BeamGradient(), new Color(1f, 0.88f, 0.65f, 0f));
        beamInner = Surfaces.Additive(Surfaces.BeamGradient(), new Color(1f, 0.92f, 0.75f, 0f));
        for (int side = 0; side < 2; side++)
        {
            var arm = new GameObject("Arm" + side).transform;
            arm.SetParent(beamRoot, false);
            arm.localRotation = Quaternion.Euler(0f, side * 180f, 0f);
            BeamMesh(arm, bmesh, beamOuter, 1f);
            BeamMesh(arm, bmesh, beamInner, 0.45f);
        }
        lampLight = MakeLight(stage, Lamp, new Color(1f, 0.78f, 0.45f), 70f, 0f, false);
        lampGlow = MakeGlow(stage, Lamp, new Color(1f, 0.8f, 0.5f, 0.6f), 16f, 0f);
        lampGlow.wobble = 0.05f;

        schoolG.Add(Site(new Vector3(-37.4f, 6.0f, 160.6f), 2.6f, 10f, 2.4f, 1.6f));
        schoolG.Add(Site(new Vector3(-30.6f, 6.0f, 160.6f), 2.6f, 10f, 2.4f, 1.6f));
        canneryG.Add(Site(new Vector3(62.75f, 4.0f, 188.6f), 2.8f, 11f, 2.6f, 2.4f));
        canneryG.Add(Site(new Vector3(65.75f, 4.0f, 188.6f), 2.8f, 11f, 2.6f, 2.4f));
        foreach (var c in canneryG) { c.g.wobble = 0.25f; c.g.speed = 4f; }
        Vector2[] posts = { new Vector2(10.6f, 88f), new Vector2(2.4f, 56.4f), new Vector2(3.4f, 24f), new Vector2(-8f, 18.5f), new Vector2(2.6f, 9.5f), new Vector2(-7.2f, 7.4f) };
        foreach (var q in posts)
            postG.Add(Site(new Vector3(q.x, World.H(q.x, q.y) + 2.85f, q.y), 2.2f, 12f, 2.6f, 3f));
    }

    Vector3 shipDir;
    float shipYaw;

    void PlaceShip(float u)
    {
        shipRoot.position = shipBase + shipDir * Mathf.Lerp(12f, -9f, u) + new Vector3(0f, Mathf.Sin(T * 0.7f) * 0.08f, 0f);
        shipRoot.rotation = Quaternion.Euler(Mathf.Sin(T * 0.6f) * 1.2f, shipYaw, Mathf.Sin(T * 0.5f + 1f) * 1.6f);
    }

    void BeamMesh(Transform arm, Mesh m, Material mat, float scale)
    {
        var go = new GameObject("Cone");
        go.transform.SetParent(arm, false);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void BuildUi()
    {
        var go = new GameObject("IntroUi");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        var root = go.GetComponent<RectTransform>();

        cover = UiKit.Img(UiKit.Stretch("Cover", root), UiKit.White, Color.black);
        topRt = UiKit.Stretch("BarTop", root);
        topBar = UiKit.Img(topRt, UiKit.White, Color.black);
        botRt = UiKit.Stretch("BarBottom", root);
        botBar = UiKit.Img(botRt, UiKit.White, Color.black);
        barFrac = Mathf.Clamp01((1f - (Screen.width / (float)Screen.height) / 2.39f) * 0.5f);
        barPx = barFrac * 1080f;

        var mid = new Vector2(0.5f, 0.5f);
        titleT = UiKit.Txt(root, "Title", "HOLLOWTIDE", 96, TextAnchor.MiddleCenter, mid, Vector2.zero, new Vector2(1400f, 200f), false, false, FontRole.Italic);
        titleT.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);
        subT = UiKit.Txt(root, "Sub", "", 40, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, barPx + 70f), new Vector2(1600f, 160f), false, true, FontRole.Italic);
        subT.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);
        logT = UiKit.Txt(root, "Log", "", 46, TextAnchor.MiddleCenter, mid, new Vector2(0f, -150f), new Vector2(1400f, 320f), false, true, FontRole.Hand);
        logT.color = new Color(1f, 0.84f, 0.58f, 0f);
        wrenT = UiKit.Txt(root, "Wren", "", 54, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, barPx + 170f), new Vector2(1400f, 140f), false, true, FontRole.Child);
        wrenT.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0f);
        hintTxt = UiKit.Txt(root, "Hint", "HOLD TO SKIP", 26, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-200f, barPx + 60f), new Vector2(500f, 40f), false, false, FontRole.Ui);
        hintTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);
        var hb = UiKit.RT("SkipBar", root, new Vector2(1f, 0f), new Vector2(-200f, barPx + 38f), new Vector2(200f, 3f));
        hintBar = UiKit.Img(hb, UiKit.White, new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f));
    }

    AudioClip MakeBoom()
    {
        int sr = 22050, n = (int)(sr * 3.2f);
        var d = new float[n];
        var r = new System.Random(91);
        float ph = 0f, lp = 0f, peak = 0.0001f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float f = 22f + 28f * Mathf.Exp(-t * 0.9f);
            ph += f / sr;
            float x = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += (x - lp) * 0.04f;
            float v = Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 1.1f) + lp * Mathf.Exp(-t * 3.5f) * 3f;
            d[i] = v;
            peak = Mathf.Max(peak, Mathf.Abs(v));
        }
        for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
        var c = AudioClip.Create("introBoom", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    AudioClip MakeSwell()
    {
        int sr = 22050, n = sr * 9;
        var d = new float[n];
        float[] fr = { 55f, 58.27f, 82.41f, 110f, 116.5f, 164.8f };
        float[] am = { 1f, 0.9f, 0.7f, 0.5f, 0.45f, 0.25f };
        float peak = 0.0001f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = t < 6f ? Mathf.Pow(t / 6f, 2f) : Mathf.Exp(-(t - 6f) * 1.4f);
            float s = 0f;
            for (int k = 0; k < fr.Length; k++)
                s += Mathf.Sin(2f * Mathf.PI * fr[k] * t + Mathf.Sin(t * (0.3f + k * 0.07f)) * 0.8f) * am[k];
            s *= env * (0.85f + 0.15f * Mathf.Sin(t * 5f));
            d[i] = s;
            peak = Mathf.Max(peak, Mathf.Abs(s));
        }
        for (int i = 0; i < n; i++) d[i] *= 0.7f / peak;
        var c = AudioClip.Create("introSwell", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    void BuildAudio()
    {
        voiceSrc = gameObject.AddComponent<AudioSource>();
        voiceSrc.playOnAwake = false; voiceSrc.spatialBlend = 0f;
        humSrc = gameObject.AddComponent<AudioSource>();
        humSrc.playOnAwake = false; humSrc.spatialBlend = 0f; humSrc.loop = true; humSrc.volume = 0f;
        for (int i = 0; i < srcs.Length; i++)
        {
            srcs[i] = gameObject.AddComponent<AudioSource>();
            srcs[i].playOnAwake = false; srcs[i].spatialBlend = 0f;
        }
        seaSrc = gameObject.AddComponent<AudioSource>();
        seaSrc.playOnAwake = false; seaSrc.spatialBlend = 0f; seaSrc.loop = true; seaSrc.volume = 0f;
        seaSrc.clip = ProcAudio.Get("sea");
        if (seaSrc.clip != null) seaSrc.Play();
        boomClip = MakeBoom();
        swellClip = MakeSwell();
    }

    void Snd(AudioClip c, float vol, float pitch = 1f, float pan = 0f)
    {
        if (c == null) return;
        var s = srcs[srcI];
        srcI = (srcI + 1) % srcs.Length;
        s.clip = c; s.volume = vol; s.pitch = pitch; s.panStereo = pan;
        s.Play();
    }

    void Sfx(string key, float vol, float pitch = 1f, float pan = 0f) { Snd(ProcAudio.Get(key), vol, pitch, pan); }

    void Voice(Beat b)
    {
        if (b.clip == null) return;
        voiceSrc.panStereo = b.id == "wren_02" ? -0.45f : 0f;
        voiceSrc.PlayOneShot(b.clip, 1f);
    }

    void SetBoat(float s)
    {
        Vector3 p = BezP(s);
        Vector3 d = BezD(s); d.y = 0f;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float bob = Mathf.Sin(T * 1.1f) * 0.045f + Mathf.Sin(T * 2.3f + 1f) * 0.02f;
        float roll = Mathf.Sin(T * 0.8f) * 1.4f + Mathf.Sin(T * 1.9f) * 0.5f;
        float pitch = Mathf.Sin(T * 0.65f + 0.5f) * 1f;
        boatRoot.position = new Vector3(p.x, 0.02f + bob, p.z);
        boatRoot.rotation = Quaternion.Euler(pitch, yaw, roll);
    }

    Vector3 BoatPoint(Vector3 local) { return boatRoot.TransformPoint(local); }

    Vector3 Ground(float x, float z, float up, float floor)
    {
        return new Vector3(x, Mathf.Max(World.H(x, z), floor) + up, z);
    }

    void Turn(float yaw, float pitch)
    {
        cLook = cPos + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * 10f;
    }

    void BuildShots()
    {
        Vector3 eye = new Vector3(0f, 1f, 0.25f);
        Vector3 lampAim = new Vector3(6f, 35f, 98f);

        AddShot(B("ansel_01").start - 0.2f, 0f, 0f, (u, t) =>
        {
            SetBoat(0f);
            cPos = BoatPoint(eye); cLook = paper.position;
            fog = 1f; bed = 0.1f; hand = false; lid = 1f; seaVol = Mathf.Lerp(0f, 0.45f, u * 3f);
        });

        AddShot(B("order").end, 0f, 0f, (u, t) =>
        {
            float k = t - (B("ansel_01").start - 0.2f);
            lid = k < 0.9f ? Mathf.Lerp(1f, 0.45f, Ease(k / 0.9f)) : k < 1.5f ? Mathf.Lerp(0.45f, 1f, Ease((k - 0.9f) / 0.6f)) : Mathf.Lerp(1f, 0f, Ease((k - 1.5f) / 1.6f));
            SetBoat(Mathf.Lerp(0f, 0.04f, u));
            cPos = BoatPoint(eye); cLook = paper.position;
            cFov = Mathf.Lerp(54f, 48f, Ease(u));
            fog = 0.5f; expo = 0.1f; bloomB = Mathf.Clamp01(1f - k / 3f) * 0.6f; bed = 0.35f; seaVol = 0.3f;
        });

        float upStart = B("ansel_02").start;
        AddShot(B("ansel_02").end + 1f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.04f, 0.11f, u));
            cPos = BoatPoint(eye);
            Vector3 a = (paper.position - cPos).normalized, b = (lampAim - cPos).normalized;
            float k = Ease((t - upStart) / 3.2f);
            cLook = cPos + Vector3.Slerp(a, b, k) * 20f;
            cFov = Mathf.Lerp(48f, 54f, k);
            fog = Mathf.Lerp(0.5f, 0.25f, k); expo = 0.2f; bed = 0.6f;
        });

        float death = B("ansel_03").end - 0.35f;
        AddShot(B("dead").end, 0f, 0f, (u, t) =>
        {
            bool dark = t >= death;
            SetBoat(Mathf.Lerp(0.11f, 0.18f, EaseOut(u)));
            cPos = BoatPoint(eye); cLook = lampAim;
            float z = Ease((t - B("ansel_03").start) / Mathf.Max(1f, death - B("ansel_03").start));
            cFov = Mathf.Lerp(54f, 36f, z);
            fog = dark ? Mathf.Lerp(0.25f, 0.8f, (t - death) / 5f) : 0.25f;
            expo = dark ? -0.1f : 0.2f;
            bed = dark ? 0f : 0.6f; seaVol = dark ? 0.06f : 0.3f;
            unease = dark ? Mathf.Clamp01((t - death) / 4f) * 0.45f : 0f;
        });

        AddShot(B("ansel_04").end + 2f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.18f, 0.19f, u));
            cPos = BoatPoint(eye);
            cLook = Vector3.Lerp(lampAim, boatLantern.root.position + new Vector3(0f, 0.15f, 0f), Ease(u * 1.8f));
            cFov = Mathf.Lerp(48f, 44f, u); fog = 0.85f; expo = -0.05f; bed = 0.15f; seaVol = 0.12f; unease = 0.35f;
        });

        float shipStart = shots[shots.Count - 1].end;
        float shipEnd = B("ansel_06").end + 3f;
        AddShot(shipEnd, 0f, 0.8f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.19f, 0.27f, u));
            PlaceShip(u);
            cPos = BoatPoint(new Vector3(-0.15f, 0.95f, 0.2f));
            Vector3 aim = shipRoot.position + new Vector3(0f, 1.9f, 0f);
            Vector3 ahead = BoatPoint(new Vector3(-2f, 1f, 6f));
            cLook = Vector3.Lerp(ahead, aim, Ease((t - shipStart) / 2.2f));
            cFov = Mathf.Lerp(64f, 56f, u); fog = 0.75f; expo = 0.15f; bed = 0.45f; seaVol = 0.25f; unease = 0.3f; rowVol = 0f;
        });

        AddShot(B("hale_01").end + 1.2f, 0.9f, 0.6f, (u, t) =>
        {
            SetBoat(0.4f);
            cPos = Vector3.Lerp(Ground(-31.5f, 148f, 0.75f, 4.4f), Ground(-33f, 152.5f, 0.75f, 4.4f), u);
            cLook = new Vector3(-34f, 6f, 161f);
            cFov = Mathf.Lerp(54f, 48f, u); fog = 0.55f; expo = 0.35f; bed = 0.35f; seaVol = 0.03f; unease = 0.2f;
        });

        AddShot(B("hale_02").end + 1.2f, 0.7f, 0.6f, (u, t) =>
        {
            SetBoat(0.4f);
            cPos = Vector3.Lerp(Ground(68f, 178f, 0.6f, 2f), Ground(65f, 181.5f, 0.6f, 2f), u);
            cLook = new Vector3(63f, 3.7f, 189f);
            cFov = Mathf.Lerp(54f, 48f, u); fog = 0.55f; expo = 0.35f; bed = 0.35f; seaVol = 0.03f; unease = 0.25f;
        });

        AddShot(B("hale_03").end + 1.4f, 0.7f, 0.9f, (u, t) =>
        {
            SetBoat(0.4f);
            cPos = Vector3.Lerp(Ground(-1.6f, -1f, 0.7f, 0.4f), Ground(-1.6f, 2.5f, 0.7f, 0.4f), u);
            cLook = Ground(-0.5f, 24f, 1.6f, 0f);
            cFov = Mathf.Lerp(58f, 50f, u); fog = 0.45f; expo = 0.35f; bed = 0.35f; seaVol = 0.08f; unease = 0.3f;
        });

        float watch = B("ansel_08").start - 1.2f;
        AddShot(B("ansel_08").end + 2.2f, 1.2f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.43f, 0.73f, u));
            cPos = BoatPoint(new Vector3(0.55f, 0.9f, 0.35f));
            Vector3 ahead = BoatPoint(new Vector3(0.55f + Mathf.Sin((t - B("ansel_07").start) * 0.55f) * 3.2f, 0.75f, 6f));
            Vector3 back = BoatPoint(new Vector3(2.4f, 0.75f, -6f));
            float k = Ease((t - watch) / 2.6f);
            Vector3 a = (ahead - cPos).normalized, b = (back - cPos).normalized;
            cLook = cPos + Vector3.Slerp(a, b, k) * 8f;
            cFov = Mathf.Lerp(62f, 52f, k); fog = 0.55f; expo = 0.25f; bed = 0.5f; seaVol = 0.3f;
            unease = 0.3f + 0.2f * k; rowVol = 0.25f;
        });

        Vector3 finalLook = FinalPos + new Vector3(0f, -Mathf.Tan(4f * Mathf.Deg2Rad) * 10f, 10f);
        AddShot(B("ansel_09").start - 0.4f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.73f, 1f, EaseOut(u * 1.35f)));
            float w = Ease((u - 0.6f) / 0.4f);
            cPos = Vector3.Lerp(BoatPoint(eye), FinalPos, w);
            cPos.y += Mathf.Sin(w * Mathf.PI) * 0.2f;
            Turn(Mathf.LerpAngle(0f, 180f, Ease((u - 0.72f) / 0.28f)), Mathf.Lerp(3f, 13f, w));
            cFov = Mathf.Lerp(56f, 66f, w); fog = 0.65f; expo = 0.15f; bed = 0.55f; unease = 0.35f;
            hand = w < 0.5f;
            if (u > 0.62f) rowing = false;
        });

        float away = B("ansel_09").start + 1.2f;
        float gone = B("leave").end;
        AddShot(gone, 0f, 0f, (u, t) =>
        {
            float k = Mathf.Clamp01((t - away) / (gone - away));
            SetBoat(Mathf.Lerp(1f, 0.76f, k * k * (2f - k)));
            cPos = FinalPos;
            cLook = BoatPoint(new Vector3(0f, 0.6f, 0.4f));
            cFov = Mathf.Lerp(66f, 44f, Ease(u)); fog = Mathf.Lerp(0.65f, 1.35f, k); expo = 0.15f;
            bed = 0.4f; seaVol = 0.25f; unease = 0.25f;
            lanternFade = 1f - Ease((k - 0.55f) / 0.45f);
            rowVol = 0.25f * (1f - k);
        });

        float turnAt = B("wren_02").end + 0.2f;
        AddShot(B("tail").end, 0f, 0f, (u, t) =>
        {
            lanternFade = 0f;
            cPos = FinalPos;
            float k = Ease((t - turnAt) / 1.5f);
            Turn(Mathf.LerpAngle(180f, 0f, k), Mathf.Lerp(12f, 4f, k));
            cFov = Mathf.Lerp(t < turnAt ? 50f : 50f, 68f, k); fog = Mathf.Lerp(1.35f, 1f, k); expo = 0f;
            bed = t < turnAt ? 0f : 0.6f; seaVol = t < turnAt ? 0.05f : 0.2f; unease = 0.5f * (1f - k);
            hand = false;
        });

        AddShot(B("tail").end + 3.2f, 0f, 0f, (u, t) =>
        {
            cPos = FinalPos; cLook = finalLook; cFov = 68f; hand = false; bed = 0.6f; seaVol = 0.1f;
        });
    }

    void BuildEvents()
    {
        foreach (var b in beats)
            if (b.who != "" && b.clip != null) { var bb = b; At(bb.start, () => Voice(bb)); }

        At(0.8f, () => Sfx("step_water", 0.3f, 0.6f, -0.4f));
        At(2.0f, () => Sfx("drip", 0.3f, 0.8f, 0.3f));
        At(B("ansel_01").start - 0.2f, () => { rowing = true; lampOnT = T; lampLevel = 1f; humSrc.clip = ProcAudio.Get("hum"); humSrc.Play(); humTarget = 0.18f; });
        At(B("order").start, () => Sfx("paper", 0.4f, 0.9f));
        At(B("ansel_02").start + 1.4f, () => Sfx("bell", 0.18f, 0.6f, 0.5f));

        float death = B("ansel_03").end - 0.35f;
        At(death, () => { lampDeathT = 0f; rowing = false; humTarget = 0f; Sfx("snuff", 0.9f, 0.6f); Snd(boomClip, 1f, 0.8f); });
        At(death + 3.8f, () => Sfx("drip", 0.35f, 0.7f, -0.6f));

        At(B("ansel_04").end + 2f, () => { rowing = true; shipRoot.gameObject.SetActive(true); paper.gameObject.SetActive(false); Snd(swellClip, 0.5f, 0.8f); });
        At(B("ansel_05").start - 1.2f, () => { Sfx("creak", 0.8f, 0.5f, -0.7f); Sfx("bell", 0.3f, 0.55f, -0.6f); });
        float off = B("ansel_06").start;
        float step = Mathf.Max(0.07f, (B("ansel_06").end + 1.6f - off) / 40f);
        At(off, () =>
        {
            for (int i = 0; i < 40; i++) shipOffAt[i] = T + i * step;
        });
        for (int i = 0; i < 40; i += 4)
        {
            float pitch = 1.3f - i * 0.012f;
            At(off + i * step, () => Sfx("snuff", 0.22f, pitch, -0.6f));
        }
        At(off + 40f * step, () => Snd(boomClip, 0.45f, 1.1f, -0.4f));

        float h1 = B("hale_01").start, h2 = B("hale_02").start, h3 = B("hale_03").start;
        At(h1 - 1.4f, () => { shipRoot.gameObject.SetActive(false); rowing = false; Sfx("paper", 0.6f, 0.75f); });
        At(h1 + 1.4f, () => SiteOn(schoolG, 0, -0.4f));
        At(h1 + 2.7f, () => { SiteOn(schoolG, 1, 0.4f); Sfx("whisper0", 0.12f, 1.35f, 0.3f); });
        At(h2 - 1.0f, () => Sfx("paper", 0.6f, 0.8f));
        At(h2 + 1.3f, () => { SiteOn(canneryG, 0, -0.2f); tins = true; });
        At(h2 + 2.0f, () => SiteOn(canneryG, 1, 0.3f));
        At(B("hale_02").end + 1.2f, () => { tins = false; Sfx("paper", 0.6f, 0.7f); });
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            At(h3 + 0.8f + k * 0.65f, () => PostOn(k));
        }

        At(B("hale_03").end + 1.4f, () => { figRoot.gameObject.SetActive(true); rowing = true; Snd(swellClip, 0.4f, 0.9f); foreach (var c in ctls) c.target = 0f; });
        At(B("ansel_07").end + 1.0f, () => Sfx("whisper1", 0.16f, 0.9f, 0.8f));
        At(B("ansel_07").end + 3.0f, () => Sfx("whisper2", 0.16f, 0.8f, -0.8f));
        At(B("ansel_08").start - 1.0f, () => { allWatch = true; Snd(boomClip, 0.55f, 1.3f); Sfx("heart", 0.6f, 0.9f); });
        At(B("ansel_08").end + 1.0f, () => Sfx("heart", 0.5f, 0.85f));

        float dock = B("ansel_09").start;
        At(dock - 2.2f, () => { Sfx("knock", 0.8f, 0.6f); Sfx("creak", 0.5f, 0.7f); });
        At(dock - 1.4f, () => Sfx("step_wood", 0.7f, 0.9f));
        At(dock - 0.8f, () => Sfx("step_wood", 0.6f, 0.85f));
        At(dock - 1.8f, () => ansel.gameObject.SetActive(true));
        At(dock + 1.2f, () => rowing = true);
        At(B("leave").start + 1.5f, () => Sfx("horn", 0.35f, 0.6f, 0.4f));
        At(B("leave").start + 2.5f, () =>
        {
            var rnd = new System.Random(8);
            foreach (var f in figs) f.sinkAt = T + (float)rnd.NextDouble() * 2.5f;
        });
        At(B("wren_02").end + 1.0f, () => { Sfx("bell", 0.8f, 0.6f); Snd(boomClip, 0.6f, 0.9f); });

        events.Sort((a, b) => a.t.CompareTo(b.t));
    }

    void SiteOn(List<GlowCtl> l, int i, float pan)
    {
        l[i].target = 1f;
        Sfx("ignite", 0.3f, 0.95f, pan);
    }

    void PostOn(int i)
    {
        postG[i].target = 1f;
        Sfx("ignite", 0.25f + i * 0.07f, 0.8f + i * 0.05f, 0f);
        if (i == postG.Count - 1) Snd(boomClip, 0.6f, 1.2f);
    }

    void Setup()
    {
        Schedule();
        seen = PlayerPrefs.GetInt("HT2_intro_seen", 0) == 1;
        cam = gm.cam;
        camT = cam.transform;
        BuildStage();
        BuildAudio();
        BuildUi();
        BuildShots();
        BuildEvents();
        origParent = camT.parent;
        origLocalPos = camT.localPosition;
        origLocalRot = camT.localRotation;
        origFar = cam.farClipPlane;
        pendingRestore = true;
        camT.SetParent(null, true);
        cam.farClipPlane = 320f;
        gm.player.enabled = false;
        gm.state = GameManager.State.Intro;
        if (AudioDirector.I != null) { AudioDirector.I.Quiet = true; AudioDirector.I.Intensity = 0.3f; }
        SetBoat(0f);
        cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
        cLook = paper.position;
        camT.position = cPos;
        camT.rotation = Quaternion.LookRotation(cLook - cPos, Vector3.up);
        TouchControls.I.SetFade(0f);
    }

    void Update()
    {
        if (finished || Done) return;
        try { Tick(); }
        catch (System.Exception e)
        {
            Debug.LogError("Intro aborted: " + e);
            Finish(false);
        }
    }

    void Tick()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        T += dt;
        HandleSkip(dt);

        while (evI < events.Count && events[evI].t <= T)
        {
            var a = events[evI].a;
            evI++;
            try { a(); } catch (System.Exception e) { Debug.LogWarning("Intro event: " + e.Message); }
        }

        int si = 0;
        for (int i = 0; i < shots.Count; i++) { if (T >= shots[i].start) si = i; }
        var s = shots[si];
        float u = Mathf.Clamp01((T - s.start) / (s.end - s.start));

        lid = 0f; seaVol = 0.3f; fog = 1f; expo = 0f; bloomB = 0f; unease = 0f; bed = 0.7f; hand = true; cRoll = 0f; rowVol = 0.35f;
        s.cam(u, T);

        Vector3 pos = cPos;
        Quaternion rot = Quaternion.LookRotation((cLook - cPos).sqrMagnitude < 0.0001f ? Vector3.forward : (cLook - cPos), Vector3.up);
        if (hand)
        {
            float n1 = Mathf.PerlinNoise(T * 0.45f, 3.1f) - 0.5f, n2 = Mathf.PerlinNoise(T * 0.38f, 8.7f) - 0.5f, n3 = Mathf.PerlinNoise(T * 0.3f, 1.7f) - 0.5f;
            rot = rot * Quaternion.Euler(n2 * 1.1f, n1 * 1.3f, cRoll + n3 * 1.2f);
            pos += new Vector3(n1, n2, n3) * 0.02f;
        }
        else rot = rot * Quaternion.Euler(0f, 0f, cRoll);
        camT.position = pos;
        camT.rotation = rot;

        gm.FovBias = cFov - 68f;
        gm.FogScale = fog;
        gm.ExposureBias = expo;
        gm.BloomBias = bloomB;
        gm.CineUnease = unease;
        if (AudioDirector.I != null) AudioDirector.I.Intensity = Mathf.MoveTowards(AudioDirector.I.Intensity, bed, dt * 0.6f);

        AnimateStage(dt);
        UpdateUi(dt, si, s);

        if (T >= shots[shots.Count - 1].end) Finish(false);
    }

    void HandleSkip(float dt)
    {
        bool pressed = Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetMouseButton(0) || Input.touchCount > 0;
        if (T < 0.6f) pressed = false;
        if (pressed) { skipHold += dt; hintT = 3f; }
        else { skipHold = Mathf.Max(0f, skipHold - dt * 2f); hintT -= dt; }
        if (skipHold >= 1.1f) Finish(true);
    }

    void AnimateStage(float dt)
    {
        float n = Mathf.PerlinNoise(T * 7f, 3.3f);
        if (boatLight != null) boatLight.intensity = 2.6f * lanternFade * (0.82f + 0.36f * n);
        if (boatGlint != null) boatGlint.level = (0.9f + 0.2f * n) * lanternFade;
        if (boatLantern != null && boatLantern.flame != null)
            boatLantern.flame.transform.localScale = new Vector3(0.045f, 0.075f * (0.85f + 0.3f * n), 0.045f) * lanternFade;
        seaSrc.volume = Mathf.MoveTowards(seaSrc.volume, seaVol, dt * 0.5f);

        foreach (var c in ctls)
        {
            c.g.level = Mathf.MoveTowards(c.g.level, c.target, dt * c.rate);
            if (c.light == null) continue;
            c.light.enabled = c.g.level > 0.01f;
            c.light.intensity = c.power * c.g.level;
        }

        float shipAvg = 0f;
        for (int i = 0; i < 40; i++)
        {
            float want = T >= shipOffAt[i] ? 0f : 1f;
            shipLv[i] = Mathf.MoveTowards(shipLv[i], want, dt * (want > shipLv[i] ? 2f : 4f));
            shipGlobes[i].sharedMaterial = shipLv[i] > 0.5f ? shipLit : shipDark;
            shipGlints[i].level = shipLv[i] * (0.88f + 0.12f * Mathf.Sin(T * 0.9f + i * 0.35f));
            shipAvg += shipLv[i];
        }
        shipAvg /= 40f;
        shipLightA.intensity = 2.2f * shipAvg;
        shipLightB.intensity = 2.2f * shipAvg;

        if (lampDeathT >= 0f)
        {
            lampDeathT += dt;
            float tt = lampDeathT;
            float fl = Mathf.PerlinNoise(tt * 20f, 4f) > 0.4f ? 1f : 0.1f;
            lampLevel = Mathf.Clamp01((1.6f - tt) / 1.6f) * fl;
            if (tt > 1.6f) lampLevel = 0f;
        }
        else if (lampOnT >= 0f) lampLevel = Mathf.MoveTowards(lampLevel, 1f, dt * 1.3f);
        beamAng += dt * 30f * lampLevel;
        beamRoot.rotation = Quaternion.Euler(0f, beamAng, 0f);
        beamOuter.SetColor("_BaseColor", new Color(1f, 0.88f, 0.65f, 0.30f * lampLevel));
        beamInner.SetColor("_BaseColor", new Color(1f, 0.92f, 0.75f, 0.35f * lampLevel));
        lampLight.enabled = lampLevel > 0.01f;
        lampLight.intensity = 7f * lampLevel;
        lampGlow.level = lampLevel;
        humSrc.volume = Mathf.MoveTowards(humSrc.volume, humTarget * Mathf.Clamp01(lampLevel + 0.001f), dt * 0.9f);
        humSrc.pitch = 0.4f + 0.6f * lampLevel;

        Vector3 cp = camT.position;
        foreach (var f in figs)
        {
            float dx = cp.x - f.rest.x, dz = cp.z - f.rest.z;
            if (!f.near && figRoot.gameObject.activeSelf && dx * dx + dz * dz < 42f) { f.near = true; f.seenAt = T + f.delay; }
            bool tr = allWatch || (f.near && T >= f.seenAt);
            float want = tr ? Mathf.Clamp(Mathf.DeltaAngle(f.yaw0, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg), -150f, 150f) : 0f;
            f.headYaw = Mathf.MoveTowards(f.headYaw, want, (allWatch ? 110f : 45f) * dt);
            f.tilt = Mathf.MoveTowards(f.tilt, tr ? 13f : 0f, dt * 6f);
            if (f.head != null) f.head.localRotation = Quaternion.Euler(tr ? 7f : 0f, f.headYaw, f.tilt);
            if (f.sinkAt > 0f && T >= f.sinkAt) f.sink = Mathf.MoveTowards(f.sink, 1f, dt * 0.3f);
            f.root.position = f.rest + new Vector3(0f, Mathf.Sin(T * 0.9f + f.phase) * 0.03f - 3f * Ease(f.sink), 0f);
        }

        AnimateOars(dt);
        if (rowing && T >= nextOar)
        {
            nextOar = T + 3.4f;
            oarPhase = 0f;
            Sfx("creak", rowVol * 0.5f, 1.5f, -0.3f);
            StartCoroutine(Splash(rowVol));
        }
        if (tins && T >= nextTin)
        {
            nextTin = T + 0.55f + Random.value * 0.2f;
            Sfx("click", 0.1f, 1.8f + Random.value * 0.4f, 0.4f);
        }
    }

    IEnumerator Splash(float vol)
    {
        yield return new WaitForSeconds(0.55f);
        Sfx("step_water", vol, 0.8f, 0.3f);
    }

    void UpdateUi(float dt, int si, Shot s)
    {
        float black = 0f;
        if (si == 0) black = 1f;
        else
        {
            if (s.fadeIn > 0f) black = Mathf.Max(black, 1f - Mathf.Clamp01((T - s.start) / s.fadeIn));
            if (s.fadeOut > 0f) black = Mathf.Max(black, 1f - Mathf.Clamp01((s.end - T) / s.fadeOut));
        }
        if (si == shots.Count - 1) black = 1f;
        if (si == shots.Count - 2) black = Mathf.Max(black, 1f - Mathf.Clamp01((s.end - T) / 1f));
        cover.color = new Color(0f, 0f, 0f, black);

        float ta = si == shots.Count - 1 ? Mathf.Clamp01((T - s.start - 0.3f) / 0.9f) * Mathf.Clamp01((s.end - T) / 0.7f) : 0f;
        titleT.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, ta);

        barAmt = si >= 1 ? 1f : 0f;
        float shut = lid * 0.5f;
        float top = si == 0 ? 0f : Mathf.Max(barFrac * barAmt, shut);
        topRt.anchorMin = new Vector2(0f, 1f - top); topRt.anchorMax = new Vector2(1f, 1f);
        botRt.anchorMin = new Vector2(0f, 0f); botRt.anchorMax = new Vector2(1f, top);
        topRt.offsetMin = Vector2.zero; topRt.offsetMax = Vector2.zero;
        botRt.offsetMin = Vector2.zero; botRt.offsetMax = Vector2.zero;

        int cb = -1;
        for (int i = 0; i < beats.Count; i++)
        {
            var b = beats[i];
            if (b.who != "" && T >= b.start - 0.05f && T <= b.end + 0.35f) { cb = i; break; }
        }
        float a = 0f;
        Beat cbeat = null;
        if (cb >= 0)
        {
            cbeat = beats[cb];
            a = Mathf.Clamp01((T - cbeat.start) / 0.25f) * Mathf.Clamp01((cbeat.end + 0.35f - T) / 0.35f);
        }
        if (cb != curBeat)
        {
            curBeat = cb;
            subT.text = cbeat != null && cbeat.who == "ansel" ? cbeat.text : "";
            wrenT.text = cbeat != null && cbeat.who == "wren" ? cbeat.text : "";
            logT.text = "";
        }
        if (cbeat != null && cbeat.who == "hale")
        {
            int n = Mathf.Clamp(Mathf.FloorToInt((T - cbeat.start) / Mathf.Max(0.5f, cbeat.dur * 0.85f) * cbeat.text.Length), 0, cbeat.text.Length);
            logT.text = cbeat.text.Substring(0, n);
        }
        float va = cbeat != null && cbeat.who == "wren" ? a : a * (1f - black);
        subT.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, cbeat != null && cbeat.who == "ansel" ? va : 0f);
        wrenT.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, cbeat != null && cbeat.who == "wren" ? va : 0f);
        logT.color = new Color(1f, 0.84f, 0.58f, cbeat != null && cbeat.who == "hale" ? va : 0f);

        float ha = Mathf.Clamp01(hintT) * 0.75f;
        if (seen && T < 9f && si > 0) ha = Mathf.Max(ha, 0.5f * Mathf.Clamp01((9f - T) / 1f));
        hintTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, ha);
        hintBar.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, ha * (skipHold > 0.05f ? 1f : 0f));
        hintBar.rectTransform.sizeDelta = new Vector2(200f * Mathf.Clamp01(skipHold / 1.1f), 3f);
    }

    void Finish(bool skipped)
    {
        if (finished) return;
        finished = true;
        PlayerPrefs.SetInt("HT2_intro_seen", 1);
        PlayerPrefs.Save();
        StartCoroutine(EndRoutine(skipped));
    }

    IEnumerator EndRoutine(bool skipped)
    {
        try
        {
            if (voiceSrc != null) voiceSrc.Stop();
            if (humSrc != null) humSrc.Stop();
            if (seaSrc != null) seaSrc.Stop();
            foreach (var s in srcs) if (s != null) s.Stop();
            if (titleT != null) titleT.color = new Color(1f, 1f, 1f, 0f);
            if (subT != null) subT.color = new Color(1f, 1f, 1f, 0f);
            if (logT != null) logT.color = new Color(1f, 1f, 1f, 0f);
            if (wrenT != null) wrenT.color = new Color(1f, 1f, 1f, 0f);
            if (hintTxt != null) hintTxt.color = new Color(1f, 1f, 1f, 0f);
            if (hintBar != null) hintBar.color = new Color(1f, 1f, 1f, 0f);
        }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }
        if (cover != null)
        {
            float a0 = cover.color.a;
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.5f)
            {
                cover.color = new Color(0f, 0f, 0f, Mathf.Lerp(a0, 1f, k));
                yield return null;
            }
            cover.color = Color.black;
        }
        Restore();
    }

    public void Restore()
    {
        if (Done) return;
        Done = true;
        try { if (TouchControls.I != null) TouchControls.I.SetFade(1f); } catch (System.Exception) { }
        try
        {
            if (pendingRestore && camT != null)
            {
                Transform pt = gm != null && gm.player != null ? gm.player.transform : origParent;
                camT.SetParent(pt, false);
                camT.localPosition = new Vector3(0f, 1.62f, 0f);
                camT.localRotation = Quaternion.Euler(4f, 0f, 0f);
            }
            if (cam != null) cam.farClipPlane = origFar > 0f ? origFar : 150f;
        }
        catch (System.Exception) { }
        try { if (gm != null && gm.player != null) gm.player.enabled = true; } catch (System.Exception) { }
        try
        {
            if (gm != null)
            {
                gm.FovBias = 0f; gm.ExposureBias = 0f; gm.BloomBias = 0f; gm.FogScale = 1f; gm.CineUnease = 0f;
            }
        }
        catch (System.Exception) { }
        try { if (AudioDirector.I != null) { AudioDirector.I.Quiet = false; AudioDirector.I.Intensity = 1f; } } catch (System.Exception) { }
        try { if (stage != null) Destroy(stage.gameObject); } catch (System.Exception) { }
        try { if (canvas != null) Destroy(canvas.gameObject); } catch (System.Exception) { }
        Destroy(gameObject, 0.1f);
    }
}
