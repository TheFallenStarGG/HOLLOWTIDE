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
        public float yaw, yaw0, tilt, sink, trackAt, sinkAt, phase;
        public bool track;
    }

    class FloatLantern
    {
        public LanternParts parts;
        public Light light;
        public bool lit;
        public Vector3 basePos;
        public float phase;
    }

    class GlowCtl
    {
        public IntroGlow g;
        public float target, rate = 1.6f;
    }

    public bool Done { get; private set; }

    const string OrderText = "NORTHERN LIGHTS BOARD\nRELIEF ORDER No. 417\n\nTO THE RELIEF KEEPER:\n\nNO WORD FROM GULL'S END LIGHT IN SIX DAYS.\nTHE RADIO IS SILENT. THE KEEPER'S FAMILY\nIS NOT ACCOUNTED FOR.\n\nPROCEED BY THE FIRST BOAT.\nKEEP THE LIGHT.";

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
    Material figMat;
    readonly List<Fig> figs = new List<Fig>();
    readonly List<FloatLantern> floats = new List<FloatLantern>();
    readonly List<GlowCtl> ctls = new List<GlowCtl>();
    readonly List<GlowCtl> schoolG = new List<GlowCtl>(), canneryG = new List<GlowCtl>(), postG = new List<GlowCtl>();
    GlowCtl beaconG;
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
    Text orderT, subT, logT, wrenT, hintTxt;
    RectTransform topRt, botRt;
    float barFrac, barPx, barAmt;

    AudioSource voiceSrc, humSrc;
    AudioSource[] srcs = new AudioSource[8];
    int srcI;
    AudioClip boomClip, swellClip;

    float T, skipHold, hintT, orderStart, nextOar, nextTin, humTarget, humPitch = 1f;
    float cFov = 60f, cRoll, fog = 1f, expo, bloomB, unease, bed = 0.7f, rowVol = 0.35f;
    Vector3 cPos, cLook;
    bool hand = true, rowing, tins, finished, seen, sinkAll;
    int lastTyped = -1, curBeat = -1;
    float flare = 1f;
    float lampLevel, lampDeathT = -1f, lampOnT = -1f, beamAng;
    float shipDrift;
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

    static Vector3 Along(Vector3[] p, float u)
    {
        if (p.Length == 1) return p[0];
        float f = Mathf.Clamp01(u) * (p.Length - 1);
        int i = Mathf.Min((int)f, p.Length - 2);
        return Vector3.Lerp(p[i], p[i + 1], Ease(f - i));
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
        AddBeat("order", "", OrderText, 0.6f, 10.2f);
        AddBeat("ansel_01", "ansel", "There she is. Gull's End.", 1.6f, 0f);
        AddBeat("ansel_02", "ansel", "A hundred and six souls on that rock, last winter. Cannery hands. Quarrymen. A schoolmistress and her twelve. And the Hales, up in the light.", 1.0f, 0f);
        AddBeat("ansel_03", "ansel", "Thirty years I've worked this crossing, and I never once saw that lamp go dark.", 1.2f, 0f);
        AddBeat("ansel_04", "ansel", "Three nights, now.", 0.9f, 0f);
        AddBeat("chain", "", "", 0.5f, 5.2f);
        AddBeat("ansel_05", "ansel", "Eight weeks back, the Marta Lise came drifting in off the north rocks.", 0.4f, 0f);
        AddBeat("ansel_06", "ansel", "Forty lanterns hung along her rail. Every one burning. Not a soul aboard.", 0.5f, 0f);
        AddBeat("ansel_07", "ansel", "Cullen's men towed her in. A week later, the night crew at the cannery never came home. After that, the radio went quiet.", 1.2f, 0f);
        AddBeat("hale_01", "hale", "Night nine. The children have started counting at their desks. Not numbers. People. Miss Aldous asked whom they were counting, and they told her the names.", 2.4f, 0f);
        AddBeat("hale_02", "hale", "Night twenty-one. The cannery line is running by itself. We hear the tins from the light, all night long. Nobody goes to look.", 0.9f, 0f);
        AddBeat("hale_03", "hale", "Night thirty-eight. Every post from the dock to the light was burning when I woke. I did not light them.", 0.9f, 0f);
        AddBeat("beacon", "", "", 0.3f, 4.6f);
        AddBeat("ansel_08", "ansel", "When we get in close, you'll see them. Standing in the shallows.", 2.4f, 0f);
        AddBeat("ansel_09", "ansel", "Don't call out. Don't wave. Whatever you do, don't wave.", 0.8f, 0f);
        AddBeat("ansel_10", "ansel", "Long as that lamp was burning, they kept to the water. That's what we all believed.", 0.8f, 0f);
        AddBeat("ansel_11", "ansel", "This is as far as I go. Nobody lands on that dock after dark.", 1.0f, 0f);
        AddBeat("ansel_12", "ansel", "I'll be back at first light. If there's still a light to come back to.", 1.0f, 0f);
        AddBeat("wren_01", "wren", "Papa counts them every night. He never gets the same number twice.", 1.8f, 0f);
        AddBeat("tail", "", "", 0.2f, 3.4f);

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

    GameObject Part(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Material m, float yaw = 0f, float pitch = 0f, float roll = 0f)
    {
        var go = GameObject.CreatePrimitive(t);
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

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
        var wd = Surfaces.Wood(new Color(0.20f, 0.155f, 0.115f), 0.18f);
        var wm = Surfaces.Wood(new Color(0.30f, 0.225f, 0.155f), 0.2f);
        var wp = Surfaces.Wood(new Color(0.42f, 0.37f, 0.30f), 0.2f);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0f, 0.15f, 0f), new Vector3(1.3f, 0.08f, 3.4f), wd);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(-0.64f, 0.42f, 0f), new Vector3(0.07f, 0.6f, 3.4f), wd, 0f, 0f, -14f);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0.64f, 0.42f, 0f), new Vector3(0.07f, 0.6f, 3.4f), wd, 0f, 0f, 14f);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0f, 0.4f, -1.7f), new Vector3(1.3f, 0.55f, 0.07f), wd);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(-0.32f, 0.42f, 2.2f), new Vector3(0.07f, 0.6f, 1.1f), wd, 37.8f);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0.32f, 0.42f, 2.2f), new Vector3(0.07f, 0.6f, 1.1f), wd, -37.8f);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.05f, 0.3f), wm);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0f, 0.4f, -1f), new Vector3(1.2f, 0.05f, 0.3f), wm);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0f, 0.68f, 1.75f), new Vector3(0.7f, 0.05f, 0.9f), wm);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(-0.72f, 0.72f, 0f), new Vector3(0.05f, 0.05f, 3.4f), wp);
        Part(PrimitiveType.Cube, boatRoot, new Vector3(0.72f, 0.72f, 0f), new Vector3(0.05f, 0.05f, 3.4f), wp);
        boatLantern = LanternModel.Build(boatRoot, true);
        boatLantern.root.localPosition = new Vector3(0.28f, 0.71f, 1.7f);
        boatLantern.root.localScale = Vector3.one * 1.15f;
        boatLight = MakeLight(boatRoot, new Vector3(0.28f, 1.1f, 1.7f), new Color(1f, 0.62f, 0.3f), 15f, 3.2f, true);
        boatGlint = MakeGlow(boatRoot, new Vector3(0.28f, 1.0f, 1.7f), new Color(1f, 0.6f, 0.25f, 0.55f), 1.1f, 1f);
    }

    void BuildShip()
    {
        shipRoot = new GameObject("IShip").transform;
        shipRoot.SetParent(stage, false);
        var wd = Surfaces.Wood(new Color(0.10f, 0.08f, 0.06f), 0.15f);
        var cl = Surfaces.Cloth(new Color(0.05f, 0.05f, 0.055f));
        var gl = Surfaces.Glow(new Color(1.6f, 0.9f, 0.4f));
        Part(PrimitiveType.Cube, shipRoot, new Vector3(0f, 0.35f, 0f), new Vector3(3.2f, 1.7f, 8.6f), wd);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(-0.85f, 0.5f, 5.0f), new Vector3(0.3f, 1.7f, 2.4f), wd, 30f);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(0.85f, 0.5f, 5.0f), new Vector3(0.3f, 1.7f, 2.4f), wd, -30f);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(0f, 0.6f, -4.4f), new Vector3(3.2f, 2.0f, 0.3f), wd);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(-1.58f, 1.3f, 0f), new Vector3(0.08f, 0.1f, 8.6f), wd);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(1.58f, 1.3f, 0f), new Vector3(0.08f, 0.1f, 8.6f), wd);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(0f, 1.9f, -2.7f), new Vector3(2.0f, 1.2f, 2.6f), wd);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(0f, 2.55f, -2.7f), new Vector3(2.3f, 0.12f, 2.9f), wd);
        Part(PrimitiveType.Cylinder, shipRoot, new Vector3(0f, 4.6f, 0.6f), new Vector3(0.2f, 3.7f, 0.2f), wd);
        Part(PrimitiveType.Cylinder, shipRoot, new Vector3(0f, 2.5f, -0.9f), new Vector3(0.12f, 2.3f, 0.12f), wd, 0f, 90f, 0f);
        Part(PrimitiveType.Cube, shipRoot, new Vector3(0f, 2.7f, -0.9f), new Vector3(0.25f, 0.25f, 4.2f), cl);
        Part(PrimitiveType.Cylinder, shipRoot, new Vector3(0f, 1.9f, 6.2f), new Vector3(0.1f, 1.6f, 0.1f), wd, 0f, 70f, 0f);
        int n = 0;
        for (int i = 0; i < 20; i++)
        {
            float z = -3.9f + i * 0.4f;
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -1.58f : 1.58f;
                Part(PrimitiveType.Cube, shipRoot, new Vector3(x, 1.62f, z), new Vector3(0.1f, 0.16f, 0.1f), gl);
                shipGlints[n] = MakeGlow(shipRoot, new Vector3(x, 1.7f, z), new Color(1f, 0.62f, 0.28f, 0.6f), 0.95f, 1f);
                shipGlints[n].wobble = 0.06f;
                shipOffAt[n] = float.MaxValue;
                shipLv[n] = 1f;
                n++;
            }
        }
        shipLightA = MakeLight(shipRoot, new Vector3(0f, 2.2f, 2.5f), new Color(1f, 0.62f, 0.3f), 18f, 2.2f, true);
        shipLightB = MakeLight(shipRoot, new Vector3(0f, 2.2f, -2.5f), new Color(1f, 0.62f, 0.3f), 18f, 2.2f, true);
    }

    Fig MakeFig(Vector3 pos)
    {
        var f = new Fig();
        var r = new GameObject("IFig").transform;
        r.SetParent(figRoot, false);
        r.position = pos;
        f.root = r; f.rest = pos; f.phase = Random.value * 6.28f;
        Part(PrimitiveType.Cylinder, r, new Vector3(0f, 0.95f, 0f), new Vector3(0.4f, 0.55f, 0.4f), figMat);
        Part(PrimitiveType.Cube, r, new Vector3(0f, 1.5f, 0f), new Vector3(0.62f, 0.16f, 0.24f), figMat);
        Part(PrimitiveType.Cube, r, new Vector3(-0.32f, 1.05f, 0f), new Vector3(0.09f, 0.95f, 0.1f), figMat);
        Part(PrimitiveType.Cube, r, new Vector3(0.32f, 1.05f, 0f), new Vector3(0.09f, 0.95f, 0.1f), figMat);
        var pv = new GameObject("Head").transform;
        pv.SetParent(r, false);
        pv.localPosition = new Vector3(0f, 1.58f, 0f);
        f.head = pv;
        Part(PrimitiveType.Sphere, pv, new Vector3(0f, 0.14f, 0.02f), new Vector3(0.28f, 0.28f, 0.28f), figMat);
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
        pos.y = -0.85f;
        return MakeFig(pos);
    }

    void BuildStage()
    {
        stage = new GameObject("IntroStage").transform;
        BuildBoat();

        pb27 = BezP(0.27f);
        shipBase = pb27 + new Vector3(-36f, 0.1f, 2.5f);
        BuildShip();
        shipRoot.position = shipBase;
        shipRoot.rotation = Quaternion.Euler(0f, 84f, 0f);

        float[] cx = { -3.5f, -8.5f, -13.5f, -18.5f, -23f };
        float[] cz = { 1.0f, 1.6f, 2.0f, 2.4f, 2.6f };
        for (int i = 0; i < 5; i++)
        {
            var fl = new FloatLantern();
            fl.parts = LanternModel.Build(stage, false);
            fl.parts.root.localScale = Vector3.one * 1.3f;
            fl.basePos = pb27 + new Vector3(cx[i], -0.12f, cz[i]);
            fl.parts.root.position = fl.basePos;
            fl.phase = i * 1.7f;
            if (i == 0 || i == 2 || i == 4) fl.light = MakeLight(fl.parts.root, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.6f, 0.3f), 7f, 1.3f, false);
            floats.Add(fl);
        }

        figRoot = new GameObject("IFigs").transform;
        figRoot.SetParent(stage, false);
        figMat = Surfaces.Surf("none", new Color(0.035f, 0.045f, 0.055f), 0.35f, 1f, 0f, 0f);
        figA = FigAt(0.50f, 5.5f);
        figB = FigAt(0.56f, -6.5f);
        figC = FigAt(0.60f, 9f);
        var rnd = new System.Random(11);
        for (int i = 0; i < 15; i++)
        {
            float s = 0.44f + i * 0.036f;
            float lat = (4.5f + (float)rnd.NextDouble() * 12f) * (rnd.NextDouble() < 0.5 ? -1f : 1f);
            if (Mathf.Abs(s - 0.5f) < 0.02f || Mathf.Abs(s - 0.56f) < 0.02f || Mathf.Abs(s - 0.6f) < 0.02f) lat *= 2.2f;
            FigAt(s, lat);
        }
        FigAt(0.93f, 5.6f);
        FigAt(0.97f, -5.8f);
        figRoot.gameObject.SetActive(false);

        beamRoot = new GameObject("IBeam").transform;
        beamRoot.SetParent(stage, false);
        beamRoot.position = Lamp;
        var bmesh = MeshKit.Beam(150f, 0.3f, 11f, 20);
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

        Vector3[] school = { new Vector3(-37.4f, 6.0f, 160.4f), new Vector3(-30.6f, 6.0f, 160.4f), new Vector3(-34f, 9.9f, 165f) };
        foreach (var p in school) schoolG.Add(Ctl(MakeGlow(stage, p, new Color(1f, 0.62f, 0.3f, 0.7f), 5.5f, 0f), 1.4f));
        Vector3[] can = { new Vector3(62.75f, 4.0f, 188.5f), new Vector3(65.75f, 4.0f, 188.5f), new Vector3(60.5f, 4.7f, 212f) };
        foreach (var p in can) { var gc = Ctl(MakeGlow(stage, p, new Color(1f, 0.58f, 0.28f, 0.7f), 6f, 0f), 2.2f); gc.g.wobble = 0.25f; gc.g.speed = 4f; canneryG.Add(gc); }
        Vector2[] posts = { new Vector2(-7.2f, 7.4f), new Vector2(2.6f, 9.5f), new Vector2(-8f, 18.5f), new Vector2(3.4f, 24f), new Vector2(2.4f, 56.4f), new Vector2(10.6f, 88f) };
        for (int i = 0; i < posts.Length; i++)
        {
            float py = World.H(posts[i].x, posts[i].y) + 2.85f;
            float sz = i == posts.Length - 1 ? 4.5f : 4.0f;
            postG.Add(Ctl(MakeGlow(stage, new Vector3(posts[i].x, py, posts[i].y), new Color(1f, 0.62f, 0.3f, 0.75f), sz, 0f), 2.5f));
        }
        beaconG = Ctl(MakeGlow(stage, Vector3.zero, new Color(1f, 0.62f, 0.3f, 0.8f), 5f, 0f), 1.0f);
        beaconG.g.transform.SetParent(boatRoot, false);
        beaconG.g.transform.localPosition = new Vector3(0.28f, 1.0f, 1.7f);
    }

    Vector3 pb27;
    Fig figA, figB, figC;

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
        orderT = UiKit.Txt(root, "Order", "", 40, TextAnchor.MiddleLeft, mid, new Vector2(0f, 0f), new Vector2(1100f, 620f), false, true, FontRole.Typewriter);
        orderT.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);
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
        if (b.clip != null) voiceSrc.PlayOneShot(b.clip, b.who == "wren" ? 0.95f : 1f);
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

    void Pano(float bearing, float pitch)
    {
        float b = bearing * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
        cPos = new Vector3(6f, 38.4f, 98f) + dir * 4.9f;
        Vector3 f = new Vector3(dir.x * Mathf.Cos(p), Mathf.Sin(p), dir.z * Mathf.Cos(p));
        cLook = cPos + f * 80f;
    }

    void BuildShots()
    {
        Vector3 fwd = new Vector3(0f, 1.2f, -8f);

        AddShot(B("order").end + 0.8f, 0f, 0f, (u, t) =>
        {
            SetBoat(0f);
            cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
            cLook = new Vector3(6f, 26f, 98f);
            cFov = 60f; fog = 1f; bed = 0.3f; hand = false;
        });

        AddShot(B("ansel_01").end + 1.8f, 1.4f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0f, 0.04f, u));
            cPos = BoatPoint(Vector3.Lerp(new Vector3(0.12f, 0.92f, 0.7f), new Vector3(0f, 1f, 0.25f), Ease(u)));
            Vector3 lw = boatLantern.root.position + new Vector3(0f, 0.22f, 0f);
            cLook = Vector3.Lerp(lw, new Vector3(6f, 26f, 98f), Ease((u - 0.2f) * 1.4f));
            cFov = Mathf.Lerp(38f, 60f, Ease(u));
            fog = Mathf.Lerp(1f, 0.3f, Ease(u));
            expo = 0.15f; bloomB = (1f - u) * 0.4f; bed = 0.6f + 0.2f * u;
        });

        AddShot(B("ansel_02").end + 0.8f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.04f, 0.15f, u));
            cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
            cLook = Vector3.Lerp(new Vector3(6f, 20f, 98f), new Vector3(6f, 36f, 98f), Ease(u));
            cFov = Mathf.Lerp(58f, 42f, Ease(u));
            fog = 0.28f; expo = 0.25f; bed = 0.8f;
        });

        AddShot(B("chain").start, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.15f, 0.2f, u));
            cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
            cLook = new Vector3(6f, 36f - u * 2f, 98f);
            cFov = Mathf.Lerp(36f, 32f, u);
            fog = 0.26f; expo = 0.25f; bed = 0.8f;
            unease = Mathf.Clamp01((t - B("ansel_04").start) / 2f) * 0.3f;
        });

        AddShot(B("chain").end, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.2f, 0.27f, u));
            cPos = BoatPoint(Vector3.Lerp(new Vector3(0f, 1f, 0.25f), new Vector3(0.2f, 0.8f, 0.5f), Ease(u)));
            Vector3[] pts = { new Vector3(6f, 34f, 98f), floats[0].basePos + new Vector3(0f, 0.3f, 0f), floats[4].basePos + new Vector3(0f, 0.3f, 0f), shipRoot.position + new Vector3(0f, 1.8f, 0f) };
            cLook = Along(pts, u);
            cFov = Mathf.Lerp(48f, 50f, u);
            fog = Mathf.Lerp(0.3f, 0.5f, u); expo = 0.2f; bed = 0.75f; unease = 0.3f;
        });

        AddShot(B("ansel_07").end + 1.2f, 0f, 0.5f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.27f, 0.4f, u));
            cPos = BoatPoint(new Vector3(0.1f, 0.9f, 0.4f));
            cLook = shipRoot.position + new Vector3(0f, 1.6f, 0f);
            cFov = Mathf.Lerp(52f, 46f, Ease(u));
            fog = 0.55f; expo = 0.2f; bed = 0.7f; unease = 0.25f;
        });

        AddShot(B("hale_01").end + 0.5f, 0.6f, 0.3f, (u, t) =>
        {
            SetBoat(0.4f);
            Pano(Mathf.Lerp(306f, 342f, Ease(u)), -13f);
            cFov = 46f; fog = 0.3f; expo = 0.55f; bed = 0.5f; unease = 0.1f;
        });

        AddShot(B("hale_02").end + 0.4f, 0.4f, 0.3f, (u, t) =>
        {
            SetBoat(0.4f);
            Pano(Mathf.Lerp(8f, 42f, Ease(u)), -12f);
            cFov = 46f; fog = 0.3f; expo = 0.55f; bed = 0.5f; unease = 0.15f;
        });

        AddShot(B("beacon").end, 0.4f, 0.5f, (u, t) =>
        {
            SetBoat(0.4f);
            Pano(Mathf.Lerp(188f, 178f, Ease(u)), Mathf.Lerp(-15f, -22f, Ease(u)));
            cFov = Mathf.Lerp(46f, 38f, Ease(u)); fog = 0.3f; expo = 0.55f; bed = 0.5f; unease = 0.2f;
        });

        AddShot(B("ansel_08").end + 0.5f, 1.0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.4f, 0.52f, u));
            cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
            Vector3 fh = figA.rest + new Vector3(0f, 1.6f, 0f);
            cLook = u < 0.55f ? Vector3.Lerp(fwd, fh, Ease(u / 0.55f)) : Vector3.Lerp(fh, fwd, Ease((u - 0.55f) / 0.45f));
            cFov = Mathf.Lerp(58f, 52f, u); fog = 0.55f; expo = 0.2f; bed = 0.75f; unease = 0.2f;
        });

        AddShot(B("ansel_09").end + 0.4f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.52f, 0.62f, u));
            cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
            Vector3[] pts = { fwd, figB.rest + new Vector3(0f, 1.6f, 0f), figC.rest + new Vector3(0f, 1.6f, 0f), fwd };
            cLook = Along(pts, u);
            cFov = 56f; fog = 0.6f; expo = 0.2f; bed = 0.75f; unease = 0.3f;
        });

        AddShot(B("ansel_10").end + 0.4f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.62f, 0.76f, u));
            cPos = BoatPoint(new Vector3(0f, 1f, 0.25f));
            Vector3[] pts = { fwd, new Vector3(6f, 34f, 98f), new Vector3(0f, 0.6f, -2f) };
            cLook = Along(pts, u);
            cFov = Mathf.Lerp(56f, 50f, u); fog = Mathf.Lerp(0.6f, 0.7f, u); expo = 0.2f; bed = 0.75f; unease = 0.35f;
        });

        Vector3 finalLook = FinalPos + new Vector3(0f, -Mathf.Tan(4f * Mathf.Deg2Rad) * 10f, 10f);
        AddShot(B("ansel_11").end + 0.6f, 0f, 0f, (u, t) =>
        {
            SetBoat(Mathf.Lerp(0.76f, 1f, EaseOut(u)));
            float w = Ease((u - 0.55f) / 0.45f);
            Vector3 bc = BoatPoint(new Vector3(0f, 1f, 0.25f));
            cPos = Vector3.Lerp(bc, FinalPos, w);
            cLook = Vector3.Lerp(new Vector3(0f, 1.4f, -4f), finalLook, w);
            cFov = Mathf.Lerp(52f, 68f, w); fog = Mathf.Lerp(0.7f, 0.9f, u); expo = Mathf.Lerp(0.2f, 0f, w); bed = 0.7f; unease = 0.5f;
            hand = w < 0.5f;
            if (u > 0.4f) rowing = false;
        });

        AddShot(B("tail").end, 0f, 1.4f, (u, t) =>
        {
            SetBoat(1f);
            if (boatRoot.gameObject.activeSelf) boatRoot.gameObject.SetActive(false);
            cPos = FinalPos; cLook = finalLook;
            cFov = 68f; fog = Mathf.Lerp(0.9f, 1f, u); expo = 0f; bed = 0.6f; hand = false;
            unease = Mathf.Lerp(0.25f, 0f, u);
            rowing = u < 0.3f; rowVol = 0.25f * (1f - u / 0.3f);
        });
    }

    void BuildEvents()
    {
        foreach (var b in beats)
            if (b.who != "" && b.clip != null) { var bb = b; At(bb.start, () => Voice(bb)); }

        orderStart = B("order").start + 0.3f;
        At(B("order").end - 0.2f, () => Sfx("key", 0.2f, 0.6f));

        At(shots[1].start, () => { rowing = true; });
        At(B("ansel_01").start, () => Sfx("bell", 0.18f, 0.6f, 0.5f));

        At(B("ansel_03").start, () => { lampOnT = T; lampDeathT = -1f; humSrc.clip = ProcAudio.Get("hum"); humSrc.Play(); humTarget = 0.3f; Sfx("ignite", 0.8f, 0.9f); });
        At(B("ansel_04").start, () => { lampDeathT = 0f; rowing = false; humTarget = 0f; Sfx("snuff", 0.9f, 0.8f); Snd(boomClip, 0.9f); });

        float c0 = B("chain").start;
        At(c0 + 0.2f, () => Snd(swellClip, 0.5f));
        At(c0 + 0.6f, () => rowing = false);
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            At(c0 + 1.0f + k * 0.85f, () => IgniteFloat(k));
        }
        At(B("ansel_05").start - 0.3f, () => rowing = true);
        At(B("ansel_05").start, () => Sfx("bell", 0.35f, 0.7f, -0.6f));
        At(B("ansel_07").start + 3.2f, () =>
        {
            for (int i = 0; i < 40; i++) shipOffAt[i] = T + (i / 2) * 0.13f;
            Sfx("snuff", 0.3f, 0.7f, -0.5f);
            Snd(boomClip, 0.35f, 1.2f, -0.4f);
        });
        At(B("ansel_07").end + 0.4f, () => rowing = false);

        float h1 = B("hale_01").start, h2 = B("hale_02").start, h3 = B("hale_03").start;
        At(h1 - 1.0f, () => { Snd(swellClip, 0.35f, 1.1f); });
        At(h1 + 1.8f, () => SiteOn(schoolG, 0, -0.4f));
        At(h1 + 3.0f, () => SiteOn(schoolG, 1, -0.2f));
        At(h1 + 4.6f, () => { SiteOn(schoolG, 2, -0.3f); Sfx("bell", 0.35f, 0.9f, -0.3f); });
        At(h2 + 1.4f, () => { SiteOn(canneryG, 0, 0.3f); tins = true; });
        At(h2 + 2.2f, () => SiteOn(canneryG, 1, 0.4f));
        At(h2 + 3.4f, () => SiteOn(canneryG, 2, 0.5f));
        At(B("hale_02").end + 0.3f, () => tins = false);
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            At(h3 + 1.0f + k * 0.95f, () => PostOn(k));
        }
        At(B("beacon").start, () =>
        {
            beaconG.target = 1f;
            Sfx("heart", 0.6f, 0.9f);
        });
        At(B("beacon").start + 0.9f, () => Sfx("heart", 0.5f, 0.85f));

        At(shots[9].start - 0.01f, () => { figRoot.gameObject.SetActive(true); rowing = true; Snd(swellClip, 0.4f, 0.9f); });
        At(B("ansel_08").start + 2.6f, () => { StartTrack(figA, 0f); Sfx("whisper1", 0.14f, 0.9f, 0.8f); });
        At(B("ansel_09").start + 0.9f, () => { flare = 1.9f; Sfx("heart", 0.5f); StartTrack(figB, 0.4f); });
        At(B("ansel_09").start + 2.4f, () => StartTrack(figC, 0f));
        At(B("ansel_10").start + 1.0f, () => { flare = 2.6f; Snd(boomClip, 0.5f, 1.4f); });
        At(B("ansel_11").start + 0.2f, () =>
        {
            var rnd = new System.Random(3);
            foreach (var f in figs) if (!f.track) StartTrack(f, (float)rnd.NextDouble() * 2.5f);
        });
        At(B("ansel_11").start + 1.9f, () => { Sfx("knock", 0.9f, 0.6f); Sfx("creak", 0.5f, 0.7f); });
        At(B("ansel_11").start + 3.4f, () =>
        {
            var rnd = new System.Random(8);
            foreach (var f in figs) f.sinkAt = T + (float)rnd.NextDouble() * 2.2f;
            sinkAll = true;
        });
        At(B("ansel_12").start + 1.6f, () => Sfx("horn", 0.55f, 0.75f, 0.6f));
        At(B("tail").start + 0.5f, () => { Sfx("bell", 0.9f, 0.7f); Snd(boomClip, 0.6f, 0.9f); });

        events.Sort((a, b) => a.t.CompareTo(b.t));
    }

    void IgniteFloat(int k)
    {
        var f = floats[k];
        f.lit = true;
        f.parts.flame.SetActive(true);
        f.parts.glass.sharedMaterial = Surfaces.Glow(new Color(1.1f, 0.55f, 0.18f));
        if (f.light != null) f.light.enabled = true;
        Sfx("ignite", 0.22f, 1.3f, -0.1f - k * 0.1f);
    }

    void SiteOn(List<GlowCtl> l, int i, float pan)
    {
        l[i].target = 1f;
        Sfx("ignite", 0.3f, 0.95f, pan);
    }

    void PostOn(int i)
    {
        postG[i].target = 1f;
        Sfx("ignite", 0.35f, 0.8f + i * 0.06f, 0f);
        if (i == postG.Count - 1) Snd(boomClip, 0.5f, 1.3f);
    }

    void StartTrack(Fig f, float delay)
    {
        f.track = true;
        f.trackAt = T + delay;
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
        cLook = new Vector3(6f, 26f, 98f);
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

        fog = 1f; expo = 0f; bloomB = 0f; unease = 0f; bed = 0.7f; hand = true; cRoll = 0f; rowVol = 0.35f;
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
        flare = Mathf.MoveTowards(flare, 1f, dt * 0.9f);
        if (boatLight != null) boatLight.intensity = 3.2f * flare * (0.82f + 0.36f * n);
        if (boatGlint != null) boatGlint.level = (0.9f + 0.2f * n) * Mathf.Min(1.5f, flare);
        if (boatLantern != null && boatLantern.flame != null)
            boatLantern.flame.transform.localScale = new Vector3(0.045f, 0.075f * (0.85f + 0.3f * n), 0.045f);

        foreach (var c in ctls) c.g.level = Mathf.MoveTowards(c.g.level, c.target, dt * c.rate);

        for (int i = 0; i < floats.Count; i++)
        {
            var f = floats[i];
            float b = Mathf.Sin(T * 1.3f + f.phase) * 0.05f;
            f.parts.root.position = f.basePos + new Vector3(Mathf.Sin(T * 0.2f + f.phase) * 0.4f, b, 0f);
            f.parts.root.rotation = Quaternion.Euler(Mathf.Sin(T * 0.9f + f.phase) * 8f, f.phase * 40f, Mathf.Cos(T * 0.7f + f.phase) * 8f);
            if (f.lit) f.parts.flame.transform.localScale = new Vector3(0.045f, 0.075f * (0.8f + 0.4f * Mathf.PerlinNoise(T * 6f, f.phase)), 0.045f);
        }

        shipDrift += dt;
        shipRoot.position = shipBase + new Vector3(shipDrift * 0.25f, Mathf.Sin(T * 0.7f) * 0.08f, shipDrift * 0.04f);
        shipRoot.rotation = Quaternion.Euler(Mathf.Sin(T * 0.6f) * 1.2f, 84f, Mathf.Sin(T * 0.5f + 1f) * 1.6f);
        float shipAvg = 0f;
        for (int i = 0; i < 40; i++)
        {
            float want = T >= shipOffAt[i] ? 0f : 1f;
            shipLv[i] = Mathf.MoveTowards(shipLv[i], want, dt * (want > shipLv[i] ? 2f : 4f));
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
            bool tr = f.track && T >= f.trackAt;
            float want = f.yaw0;
            if (tr) want = Mathf.Atan2(cp.x - f.rest.x, cp.z - f.rest.z) * Mathf.Rad2Deg;
            f.yaw = Mathf.MoveTowardsAngle(f.yaw, want, 38f * dt);
            f.tilt = Mathf.MoveTowards(f.tilt, tr ? 13f : 0f, dt * 6f);
            if (f.head != null) f.head.localRotation = Quaternion.Euler(tr ? 9f : 0f, 0f, f.tilt);
            if (sinkAll && T >= f.sinkAt) f.sink = Mathf.MoveTowards(f.sink, 1f, dt * 0.35f);
            Vector3 p = f.rest + new Vector3(0f, Mathf.Sin(T * 0.9f + f.phase) * 0.03f - 3f * Ease(f.sink), 0f);
            f.root.position = p;
            f.root.rotation = Quaternion.Euler(0f, f.yaw, 0f);
        }

        if (rowing && T >= nextOar)
        {
            nextOar = T + 3.4f;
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
        cover.color = new Color(0f, 0f, 0f, black);

        float barT = si >= 1 ? Ease((T - shots[1].start) / 1.4f) : 0f;
        barAmt = barT;
        topRt.anchorMin = new Vector2(0f, 1f - barFrac * barAmt); topRt.anchorMax = new Vector2(1f, 1f);
        botRt.anchorMin = new Vector2(0f, 0f); botRt.anchorMax = new Vector2(1f, barFrac * barAmt);
        topRt.offsetMin = Vector2.zero; topRt.offsetMax = Vector2.zero;
        botRt.offsetMin = Vector2.zero; botRt.offsetMax = Vector2.zero;

        var ob = B("order");
        float ot = T - orderStart;
        string full = ob.text;
        float cps = full.Length / 7.4f;
        int typed = Mathf.Clamp(Mathf.FloorToInt(ot * cps), 0, full.Length);
        if (ot < 0f) typed = 0;
        if (typed != lastTyped)
        {
            if (typed > 0 && typed <= full.Length && full[typed - 1] != ' ' && full[typed - 1] != '\n') Sfx("click", 0.1f, 0.55f + Random.value * 0.15f);
            lastTyped = typed;
            orderT.text = full.Substring(0, typed);
        }
        float oa = Mathf.Clamp01((T - 0.3f) / 0.6f) * Mathf.Clamp01((shots[0].end - T) / 0.8f);
        orderT.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, oa);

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
        float va = a * (1f - black);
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
            foreach (var s in srcs) if (s != null) s.Stop();
            if (orderT != null) orderT.color = new Color(1f, 1f, 1f, 0f);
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
