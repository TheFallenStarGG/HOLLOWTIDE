#if HOLLOWTIDE_TRAILER
using System;
using System.Collections.Generic;
using UnityEngine;

// What happens in front of the camera. Every change to the world is paired with an undo,
// so each shot starts from the same island no matter which render job draws it.
public partial class TrailerDirector
{
    static readonly Vector3 Lamp = new Vector3(6f, 37.1f, 98f);
    static readonly Vector3 P0 = new Vector3(-10f, 0f, -70f), P1 = new Vector3(-12f, 0f, -48f), P2 = new Vector3(-4f, 0f, -32f), P3 = new Vector3(-2.5f, 0f, -15.4f);

    class Fig { public Transform root, head; public float yaw, delay; }

    Transform boat, oarL, oarR, beamRoot, cans;
    LanternParts boatLantern;
    Light boatLight, lampLight;
    IntroGlow boatGlint, lampGlow;
    Material beamOuter, beamInner;
    readonly List<Fig> figs = new List<Fig>();
    readonly List<Action> timedOn = new List<Action>();
    readonly List<float> timedAt = new List<float>();
    Renderer[] handPrints;

    void FreezeGameLogic()
    {
        foreach (var c in FindObjectsOfType<UnseenShift>()) c.enabled = false;
        foreach (var c in FindObjectsOfType<Watcher>()) c.enabled = false;
        foreach (var c in FindObjectsOfType<Rocker>()) c.enabled = false;
        foreach (var g in FindObjectsOfType<GlowReveal>())
        {
            g.enabled = false;
            // Only the handprints are ever shown; the painted digits are a puzzle answer.
            var hands = new List<Renderer>();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = false;
                if (r.transform.parent != null && r.transform.parent.name == "Hand") hands.Add(r);
            }
            handPrints = hands.ToArray();
        }
        // The school blackboard is also a puzzle answer: wipe the chalk.
        foreach (var r in World.Root.GetComponentsInChildren<Renderer>(true))
        {
            Vector3 p = r.transform.position;
            if (Mathf.Abs(p.z - 168.74f) < 0.012f && p.x < -30f && p.x > -39f) r.enabled = false;
        }
    }

    void At(float t, Action a) { timedAt.Add(t); timedOn.Add(a); }

    void Toggle(GameObject go, bool on)
    {
        bool was = go.activeSelf;
        go.SetActive(on);
        undo.Add(() => { if (go != null) go.SetActive(was); });
    }

    void Remember(Transform t)
    {
        Vector3 p = t.position; Quaternion q = t.rotation;
        undo.Add(() => { if (t != null) { t.position = p; t.rotation = q; } });
    }

    IntroGlow Glow(Vector3 at, Color c, float size)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(stage, false);
        g.transform.position = at;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = Surfaces.Additive(Surfaces.SoftDisc(), c);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var ig = g.AddComponent<IntroGlow>();
        ig.size = size;
        ig.wobble = 0f;
        return ig;
    }

    Light Point(Vector3 at, Color c, float range, float intensity)
    {
        var l = new GameObject("StageLight").AddComponent<Light>();
        l.transform.SetParent(stage, false);
        l.transform.position = at;
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        return l;
    }

    Fig MakeFigure(Vector3 at, float yaw)
    {
        Transform head;
        var r = CineModels.Figure(stage, out head).transform;
        r.position = at;
        r.rotation = Quaternion.Euler(0f, yaw, 0f);
        var f = new Fig { root = r, head = head, yaw = yaw };
        figs.Add(f);
        return f;
    }

    void Setup(Shot s)
    {
        boat = null; beamRoot = null; cans = null;
        figs.Clear(); timedOn.Clear(); timedAt.Clear();
        float[] a = s.a;
        switch (s.action)
        {
            case "sea_beam": SetupBeam(); break;
            case "boat": SetupBoat(); break;
            case "lamps": SetupLamps(s); break;
            case "beacons": SetupBeacons(s); break;
            case "wreck":
            {
                var ship = FindObjectOfType<ShipLanterns>();
                if (ship == null) break;
                for (int i = 0; i < ship.glints.Length; i++)
                {
                    var g = ship.glints[i];
                    Toggle(g, a[0] < 0f);
                    if (a[0] >= 0f) At(a[0] + i * a[1], () => g.SetActive(true));
                }
                break;
            }
            case "gate":
            {
                foreach (var d in FindObjectsOfType<Door>())
                {
                    if (d.keyId != "gatekey") continue;
                    var door = d;
                    door.PersistRestore("00");
                    if (door.chain != null) door.chain.SetActive(true);
                    At(a[0], () => { if (door.chain != null) door.chain.SetActive(false); door.SetOpen(true, true); });
                    undo.Add(() => { door.PersistRestore("00"); if (door.chain != null) door.chain.SetActive(true); });
                }
                break;
            }
            case "cannery":
                cans = World.Root.Find("Cannery/Cans");
                if (cans != null) Remember(cans);
                break;
            case "handprints":
                if (handPrints != null)
                    foreach (var r in handPrints)
                    {
                        var rr = r;
                        rr.enabled = true;
                        undo.Add(() => rr.enabled = false);
                    }
                break;
            case "chairs": SetupChairs(s); break;
            case "doll":
            {
                var doll = World.Root.Find("School/Doll");
                if (doll == null) break;
                Remember(doll);
                doll.rotation = Quaternion.identity;
                Vector3 d = KeyPos(s, 0) - doll.position; d.y = 0f;
                At(a[0], () => doll.rotation = Quaternion.LookRotation(d));
                break;
            }
            case "watcher":
            {
                var all = FindObjectsOfType<Watcher>();
                if (all.Length == 0) break;
                Array.Sort(all, (x, y) => x.points[0].x.CompareTo(y.points[0].x));
                var w = all[0].transform;
                Remember(w);
                w.position = new Vector3(a[0], GroundY(a[0], a[1]), a[1]);
                Vector3 d = KeyPos(s, 0) - w.position; d.y = 0f;
                w.rotation = Quaternion.LookRotation(d);
                break;
            }
            case "sea_figs":
            {
                var rnd = new System.Random(19);
                int cols = (int)a[2], rows = (int)a[3];
                for (int row = 0; row < rows; row++)
                    for (int c = 0; c < cols; c++)
                    {
                        float x = a[0] + (c - (cols - 1) * 0.5f) * a[4] + (float)(rnd.NextDouble() - 0.5) * a[4] * 0.7f + (row % 2) * a[4] * 0.5f;
                        float z = a[1] + (row - (rows - 1) * 0.5f) * a[4] + (float)(rnd.NextDouble() - 0.5) * a[4] * 0.5f;
                        if (World.H(x, z) > -1f) continue;
                        float yaw = Mathf.Atan2(Lamp.x - x, Lamp.z - z) * Mathf.Rad2Deg;
                        var f = MakeFigure(new Vector3(x, -1f, z), yaw);
                        f.delay = a[5] + row * a[6] + (float)rnd.NextDouble() * 0.5f;
                    }
                break;
            }
            case "face":
            {
                float y = GroundY(a[0], a[1]);
                Vector3 d = KeyPos(s, 0) - new Vector3(a[0], y, a[1]); d.y = 0f;
                var f = MakeFigure(new Vector3(a[0], y, a[1]), Quaternion.LookRotation(d).eulerAngles.y);
                f.delay = a[3];
                break;
            }
        }
    }

    void Tick(Shot s, float t, float u)
    {
        for (int i = 0; i < timedOn.Count; i++)
            if (timedAt[i] >= 0f && t >= timedAt[i]) { timedOn[i](); timedAt[i] = -1f; }

        if (beamRoot != null) TickBeam(t, s.a[0]);
        if (boat != null) TickBoat(s, t, u);
        if (cans != null) cans.localPosition = new Vector3(Mathf.Repeat(t * 0.45f, 0.68f), 0f, 0f);

        if (s.action == "sea_figs")
        {
            foreach (var f in figs)
            {
                f.root.position = new Vector3(f.root.position.x, -1f + Mathf.Sin(t * 0.9f + f.yaw) * 0.025f, f.root.position.z);
                if (t < f.delay || f.head == null) continue;
                Vector3 to = camT.position - f.root.position;
                float want = Mathf.Clamp(Mathf.DeltaAngle(f.yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -150f, 150f);
                float k = Mathf.SmoothStep(0f, 1f, (t - f.delay) / 1.4f);
                f.head.localRotation = Quaternion.Euler(7f * k, want * k, 13f * k);
            }
        }
        else if (s.action == "face")
        {
            foreach (var f in figs)
            {
                if (f.head == null) continue;
                float k = Mathf.SmoothStep(0f, 1f, (t - f.delay) / 0.22f);
                f.head.localRotation = Quaternion.Euler(8f * k, 0f, 24f * k);
            }
        }
    }

    // ---------------------------------------------------------------- the lighthouse lamp

    void SetupBeam()
    {
        beamRoot = new GameObject("Beam").transform;
        beamRoot.SetParent(stage, false);
        beamRoot.position = Lamp;
        var mesh = MeshKit.Beam(150f, 0.3f, 11f, 48);
        beamOuter = Surfaces.Additive(Surfaces.BeamGradient(), new Color(1f, 0.88f, 0.65f, 0.3f));
        beamInner = Surfaces.Additive(Surfaces.BeamGradient(), new Color(1f, 0.92f, 0.75f, 0.35f));
        for (int side = 0; side < 2; side++)
        {
            var arm = new GameObject("Arm" + side).transform;
            arm.SetParent(beamRoot, false);
            arm.localRotation = Quaternion.Euler(0f, side * 180f, 0f);
            for (int c = 0; c < 2; c++)
            {
                var go = new GameObject("Cone");
                go.transform.SetParent(arm, false);
                float k = c == 0 ? 1f : 0.45f;
                go.transform.localScale = new Vector3(k, k, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = c == 0 ? beamOuter : beamInner;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        lampLight = Point(Lamp, new Color(1f, 0.78f, 0.45f), 70f, 7f);
        lampGlow = Glow(Lamp, new Color(1f, 0.8f, 0.5f, 0.6f), 16f);
    }

    void TickBeam(float t, float dieAt)
    {
        float level = 1f;
        if (t >= dieAt)
        {
            float tt = t - dieAt;
            float fl = Mathf.PerlinNoise(tt * 20f, 4f) > 0.4f ? 1f : 0.1f;
            level = Mathf.Clamp01((1.1f - tt) / 1.1f) * fl;
        }
        // Timed so that one arm sweeps across the lens just before the lamp dies.
        beamRoot.rotation = Quaternion.Euler(0f, 190f + (Mathf.Min(t, dieAt + 0.6f) - (dieAt - 1.6f)) * 30f, 0f);
        beamOuter.SetColor("_BaseColor", new Color(1f, 0.88f, 0.65f, 0.30f * level));
        beamInner.SetColor("_BaseColor", new Color(1f, 0.92f, 0.75f, 0.35f * level));
        lampLight.intensity = 7f * level;
        lampGlow.level = level;
    }

    // ---------------------------------------------------------------- the boat

    void SetupBoat()
    {
        boat = new GameObject("Boat").transform;
        boat.SetParent(stage, false);
        World.CinematicRowboat(boat);
        CineModels.RowboatFittings(boat);
        oarL = CineModels.Oar(boat, -1f);
        oarR = CineModels.Oar(boat, 1f);
        boatLantern = LanternModel.Build(boat, true);
        boatLantern.root.localPosition = new Vector3(0.28f, 0.71f, 1.7f);
        boatLantern.root.localScale = Vector3.one * 1.15f;
        boatLight = Point(Vector3.zero, new Color(1f, 0.62f, 0.3f), 15f, 3.2f);
        boatLight.transform.SetParent(boat, false);
        boatLight.transform.localPosition = new Vector3(0.28f, 1.1f, 1.7f);
        boatGlint = Glow(Vector3.zero, new Color(1f, 0.6f, 0.25f, 0.5f), 0.8f);
        boatGlint.transform.SetParent(boat, false);
        boatGlint.transform.localPosition = new Vector3(0.28f, 0.92f, 1.7f);
        BuildBoatman();
    }

    void BuildBoatman()
    {
        var t = new GameObject("Boatman").transform;
        t.SetParent(boat, false);
        t.localPosition = new Vector3(0f, 0f, -0.55f);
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
        f.Build(t);
    }

    // a = [path start, path end]
    void TickBoat(Shot s, float t, float u)
    {
        float p = Mathf.Lerp(s.a[0], s.a[1], u), k = 1f - p;
        Vector3 at = k * k * k * P0 + 3f * k * k * p * P1 + 3f * k * p * p * P2 + p * p * p * P3;
        Vector3 d = 3f * k * k * (P1 - P0) + 6f * k * p * (P2 - P1) + 3f * p * p * (P3 - P2);
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float bob = Mathf.Sin(t * 1.1f) * 0.045f + Mathf.Sin(t * 2.3f + 1f) * 0.02f;
        boat.position = new Vector3(at.x, 0.02f + bob, at.z);
        boat.rotation = Quaternion.Euler(Mathf.Sin(t * 0.65f + 0.5f), yaw, Mathf.Sin(t * 0.8f) * 1.4f + Mathf.Sin(t * 1.9f) * 0.5f);
        float phase = t * Mathf.PI * 2f / 3.4f;
        float sweep = Mathf.Cos(phase) * 27f, dip = 19f + Mathf.Sin(phase) * 9f;
        oarL.localRotation = Quaternion.Euler(0f, -sweep, dip);
        oarR.localRotation = Quaternion.Euler(0f, sweep, -dip);
        float n = Mathf.PerlinNoise(t * 7f, 3.3f);
        boatLight.intensity = 2.6f * (0.82f + 0.36f * n);
        boatGlint.level = 0.9f + 0.2f * n;
        if (boatLantern.flame != null) boatLantern.flame.transform.localScale = new Vector3(0.045f, 0.075f * (0.85f + 0.3f * n), 0.045f);
    }

    // ---------------------------------------------------------------- lamps and fires

    // a = [first ignition, gap, radius around the point the camera looks at]
    void SetupLamps(Shot s)
    {
        Vector3 focus = KeyLook(s, s.keys.Length - 1), from = KeyPos(s, 0);
        var posts = new List<Transform>();
        foreach (var tr in World.Root.GetComponentsInChildren<Transform>())
            if (tr.name == "LampPost" && Vector2.Distance(new Vector2(tr.position.x, tr.position.z), new Vector2(focus.x, focus.z)) < s.a[2]) posts.Add(tr);
        posts.Sort((x, y) => (x.position - from).sqrMagnitude.CompareTo((y.position - from).sqrMagnitude));
        for (int i = 0; i < posts.Count; i++)
        {
            var ls = posts[i].GetComponent<LampStation>();
            float when = s.a[0] + i * s.a[1];
            if (ls != null && ls.lampLight != null)
            {
                At(when, () => ls.Ignite(true));
                undo.Add(() => ls.Snuff());
            }
            else
            {
                Vector3 head = posts[i].position + Vector3.up * 2.85f;
                At(when, () => { Glow(head, new Color(1f, 0.62f, 0.3f, 0.7f), 2.2f); Point(head, new Color(1f, 0.6f, 0.28f), 12f, 2.6f); });
            }
        }
    }

    // a = [first ignition (negative: already lit), gap]
    void SetupBeacons(Shot s)
    {
        var all = new List<BeaconPost>(FindObjectsOfType<BeaconPost>());
        Vector3 from = KeyPos(s, 0);
        all.Sort((x, y) => (x.transform.position - from).sqrMagnitude.CompareTo((y.transform.position - from).sqrMagnitude));
        for (int i = 0; i < all.Count; i++)
        {
            var b = all[i];
            Action<bool> set = on => { b.lampLight.enabled = on; b.flame.SetActive(on); b.halo.SetActive(on); };
            set(s.a[0] < 0f);
            if (s.a[0] >= 0f) At(s.a[0] + i * s.a[1], () => set(true));
            undo.Add(() => set(false));
        }
    }

    // ---------------------------------------------------------------- school

    // a = [0: facing the board, 1: facing the camera]
    void SetupChairs(Shot s)
    {
        var school = World.Root.Find("School");
        var turner = school != null ? school.GetComponent<ChairTurner>() : null;
        if (turner == null) return;
        Vector3 eye = KeyPos(s, 0);
        foreach (var c in turner.chairs)
        {
            var chair = c;
            Remember(chair);
            Vector3 d = eye - chair.position; d.y = 0f;
            chair.rotation = s.a[0] > 0.5f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }
    }

    // ---------------------------------------------------------------- inside the tower

    // a = [first step, last step]
    void PoseStairs(Shot s, float u)
    {
        float i = Mathf.Lerp(s.a[0], s.a[1], u);
        Func<float, float, Vector3> step = (n, up) =>
        {
            float ang = (40f + 18f * n) * Mathf.Deg2Rad;
            return new Vector3(6f - Mathf.Sin(ang) * 2.0f, 11.5f + 0.25f * (n + 1f) + up, 98f - Mathf.Cos(ang) * 2.0f);
        };
        Vector3 pos = step(i, 1.55f);
        Place(s, u * s.dur, pos, step(i + 3.5f, 1.0f), s.keys[0].v[6]);
        if (figs.Count == 0 && stage.Find("StairLight") == null)
            Point(pos, new Color(1f, 0.62f, 0.3f), 8f, 2.4f).name = "StairLight";
        var l = stage.Find("StairLight");
        if (l != null) l.position = pos + Vector3.down * 0.2f;
    }
}
#endif
