#if HOLLOWTIDE_TRAILER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Renders the shots in tools/trailer/timeline.json to JPG frames. Only exists in the trailer build.
public partial class TrailerDirector : MonoBehaviour
{
    [Serializable] class Key { public float[] v; }
    [Serializable] class Lamp2 { public float[] v; public bool g; public float on, fl; }
    [Serializable] class Shot
    {
        public string id, type, action, space, lookSpace, ease;
        public float dur, shake, roll, fog, expo, unease, dof;
        public float[] a;
        public Key[] keys;
        public Lamp2[] lights;
        public bool gp, gl;
    }
    [Serializable] class Timeline { public Shot[] shots; }

    GameManager gm;
    PlayerController player;
    Camera cam;
    Transform camT;
    RenderTexture rt, rtResolve, rtIdle;
    Texture2D grab;
    DepthOfField dofFx;
    string outDir;
    int width = 1920, height = 1080, fps = 30;
    bool preview;
    int fullMask;
    Transform stage;
    readonly List<Action> undo = new List<Action>();
    readonly List<string> report = new List<string>();

    public static void Begin(GameManager g)
    {
        var d = new GameObject("TrailerDirector").AddComponent<TrailerDirector>();
        d.gm = g;
        d.StartCoroutine(d.Guard(d.Run()));
    }

    // A failure must end the process, not leave the render job waiting for hours.
    IEnumerator Guard(IEnumerator it)
    {
        while (true)
        {
            object cur;
            try
            {
                if (!it.MoveNext()) break;
                cur = it.Current;
            }
            catch (Exception e)
            {
                Debug.LogError("TRAILER FAILED: " + e);
                Application.Quit(3);
                yield break;
            }
            yield return cur;
        }
    }

    static string Arg(string name, string fallback)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == name) return a[i + 1];
        return fallback;
    }

    IEnumerator Run()
    {
        outDir = Arg("-rtOut", "trailer-out");
        width = int.Parse(Arg("-rtW", "1920"), CultureInfo.InvariantCulture);
        height = int.Parse(Arg("-rtH", "1080"), CultureInfo.InvariantCulture);
        fps = int.Parse(Arg("-rtFps", "30"), CultureInfo.InvariantCulture);
        preview = Arg("-rtPreview", "0") == "1";
        var tl = JsonUtility.FromJson<Timeline>(File.ReadAllText(Arg("-rtTimeline", "tools/trailer/timeline.json")));
        // "id:first:end,..." : which frames of which shots this job draws.
        var wanted = new Dictionary<string, int[]>();
        foreach (var item in Arg("-rtShots", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var p = item.Split(':');
            wanted[p[0]] = p.Length == 3 ? new[] { int.Parse(p[1]), int.Parse(p[2]) } : new[] { 0, int.MaxValue };
        }
        Directory.CreateDirectory(outDir);

        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        GameSettings.Quality = 2;
        GameSettings.Volume = 0f;
        GameSettings.Fov = 68f;
        GameSettings.Brightness = 1f;
        GameSettings.Grain = true;
        GameSettings.HeadBob = true;
        GameSettings.CameraShake = true;
        GameSettings.Apply();
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        QualitySettings.lodBias = 4f;
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (rp != null) { rp.shadowDistance = 80f; rp.maxAdditionalLightsCount = 8; rp.renderScale = 1f; }

        cam = gm.cam;
        camT = cam.transform;
        player = gm.player;
        fullMask = cam.cullingMask;

        rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        rt.Create();
        rtResolve = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rtResolve.Create();
        // Frames that will never be saved are drawn into this, so they cost next to nothing.
        rtIdle = new RenderTexture(64, 36, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rtIdle.Create();
        cam.targetTexture = rt;
        grab = new Texture2D(width, height, TextureFormat.RGB24, false);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        dofFx = profile.Add<DepthOfField>(true);
        dofFx.mode.value = DepthOfFieldMode.Off;
        dofFx.focalLength.value = 55f;
        dofFx.aperture.value = 2.4f;
        var blur = profile.Add<MotionBlur>(true);
        blur.intensity.value = 0.22f;
        var vol = gameObject.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 5; vol.sharedProfile = profile;

        // Let the fog bake and the title fade finish in real time before fixing the frame rate.
        if (FogDirector.I != null) FogDirector.I.fadeInSeconds = 0.05f;
        float wait = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < wait) yield return null;
        if (MenuSystem.I != null) { MenuSystem.I.SetLoading(false, null); MenuSystem.I.Show(MenuSystem.Page.None); }
        TouchControls.I.SetFade(0f);
        FreezeGameLogic();
        if (Arg("-rtSfx", "0") == "1") ExportSfx();

        Time.captureFramerate = fps;
        float shotStart = 0f;
        foreach (var s in tl.shots)
        {
            float start = shotStart;
            shotStart += s.dur;
            int[] range = new[] { 0, int.MaxValue };
            if (s.type != "3d" || (wanted.Count > 0 && !wanted.TryGetValue(s.id, out range))) continue;

            // Water, flames and fog move with the game clock. Put it at the same reading on every
            // machine, so pieces of one shot drawn by different jobs join without a jump.
            ResetStage();
            DrawFully(false);
            float clock = 400f + start;
            while (!preview && clock - Time.time > 0.001f)
            {
                Time.captureDeltaTime = Mathf.Min(clock - Time.time, 5f);
                yield return null;
            }
            Time.captureFramerate = fps;

            var it = RenderShot(s, range[0], range[1]);
            while (it.MoveNext()) yield return it.Current;
        }

        File.WriteAllLines(Path.Combine(outDir, "report.txt"), report.ToArray());
        File.WriteAllText(Path.Combine(outDir, "done.txt"), "ok");
        Debug.Log("TRAILER DONE");
        Application.Quit(0);
    }

    // ---------------------------------------------------------------- one shot

    IEnumerator RenderShot(Shot s, int first, int end)
    {
        float t0 = Time.realtimeSinceStartup;
        Debug.Log("TRAILER SHOT " + s.id);
        ResetStage();
        bool fpv = s.action == "fpv";
        stage = new GameObject("Stage_" + s.id).transform;
        UnityEngine.Random.InitState(s.id.GetHashCode() ^ 1234);
        BuildLights(s);
        if (fpv) EnterFirstPerson(s); else EnterCinematic(s);
        Setup(s);
        ApplyLook(s);

        int frames = Mathf.RoundToInt(s.dur * fps);
        int warm = fpv ? Mathf.RoundToInt(1.8f * fps) : 6;
        var picks = new[] { Mathf.RoundToInt((frames - 1) * 0.08f), (frames - 1) / 2, Mathf.RoundToInt((frames - 1) * 0.92f) };
        string dir = Path.Combine(outDir, "frames/" + s.id);
        if (!preview) Directory.CreateDirectory(dir);

        end = Mathf.Min(end, frames);
        for (int f = -warm; f < end; f++)
        {
            yield return null;
            float t = Mathf.Max(0, f) / (float)fps;
            float u = frames > 1 ? Mathf.Max(0, f) / (float)(frames - 1) : 0f;
            bool take = preview ? f >= 0 && (f == picks[0] || f == picks[1] || f == picks[2]) : f >= first;
            // A few frames ahead of each saved one are drawn properly too, so motion blur has a history.
            bool draw = take || (!preview && f >= first - 4);
            if (preview)
                foreach (int p in picks)
                    if (f >= p - 3 && f <= p) draw = true;
            DrawFully(draw);

            ApplyLook(s);
            UpdateLights(s, t);
            if (fpv) DriveFirstPerson(s, t, u, f >= 0);
            Tick(s, t, u);
            if (!fpv) PoseCamera(s, t, u);
            if (f == 0 && !fpv) CheckView(s);

            yield return new WaitForEndOfFrame();
            if (!take) continue;
            Graphics.Blit(rt, rtResolve);
            var prev = RenderTexture.active;
            RenderTexture.active = rtResolve;
            grab.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            RenderTexture.active = prev;
            string file = preview
                ? Path.Combine(outDir, "preview_" + s.id + "_" + Array.IndexOf(picks, f) + ".jpg")
                : Path.Combine(dir, f.ToString("00000") + ".jpg");
            File.WriteAllBytes(file, grab.EncodeToJPG(preview ? 85 : 96));
        }
        Debug.Log("TRAILER SHOT " + s.id + " took " + (Time.realtimeSinceStartup - t0).ToString("0") + " s");
    }

    // The camera stays enabled either way, because the game finds it through Camera.main.
    void DrawFully(bool on)
    {
        cam.targetTexture = on ? rt : rtIdle;
        cam.cullingMask = on ? fullMask : 0;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = on;
    }

    void ApplyLook(Shot s)
    {
        float fov = s.keys != null && s.keys.Length > 0 ? s.keys[0].v[6] : 60f;
        gm.FogScale = s.fog;
        gm.ExposureBias = s.expo;
        gm.BloomBias = 0.15f;
        gm.CineUnease = s.unease;
        gm.FovBias = fov - 68f;
    }

    void ResetStage()
    {
        for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
        undo.Clear();
        if (stage != null) DestroyImmediate(stage.gameObject);
        stage = null;
    }

    void EnterCinematic(Shot s)
    {
        gm.state = GameManager.State.Intro;
        player.enabled = false;
        player.SetPose(GameManager.TitlePos, 8f, 0f);
        player.LanternOn = false; player.HasLantern = false; player.Unease = 0f;
        player.SetLanternVisible(false);
        camT.SetParent(null, true);
        cam.farClipPlane = 420f;
        dofFx.mode.value = s.dof > 0f ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off;
        if (s.dof > 0f) dofFx.focusDistance.value = s.dof;
    }

    // ---------------------------------------------------------------- camera

    static Vector3 Spline(IList<Vector3> p, float u)
    {
        if (p.Count == 1) return p[0];
        float x = Mathf.Clamp01(u) * (p.Count - 1);
        int i = Mathf.Min((int)x, p.Count - 2);
        float t = x - i;
        if (p.Count == 2) return Vector3.LerpUnclamped(p[0], p[1], t);
        Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }

    static float Curve(Shot s, float u)
    {
        if (s.ease == "linear") return u;
        return Mathf.Lerp(u, u * u * (3f - 2f * u), 0.65f);
    }

    static float Floor(float x, float z) { return Mathf.Max(World.H(x, z), 0f); }

    Vector3 KeyPos(Shot s, int i)
    {
        var v = s.keys[i].v;
        var p = new Vector3(v[0], v[1], v[2]);
        if (s.gp) p.y += Floor(p.x, p.z);
        return p;
    }

    Vector3 KeyLook(Shot s, int i)
    {
        var v = s.keys[i].v;
        var p = new Vector3(v[3], v[4], v[5]);
        if (s.gl) p.y += Floor(p.x, p.z);
        return p;
    }

    void CameraAt(Shot s, float u, out Vector3 pos, out Vector3 look, out float fov)
    {
        var ps = new List<Vector3>(); var ls = new List<Vector3>();
        for (int i = 0; i < s.keys.Length; i++) { ps.Add(KeyPos(s, i)); ls.Add(KeyLook(s, i)); }
        float e = Curve(s, u);
        pos = Spline(ps, e);
        look = Spline(ls, e);
        float x = e * (s.keys.Length - 1);
        int k = Mathf.Clamp((int)x, 0, Mathf.Max(0, s.keys.Length - 2));
        fov = s.keys.Length == 1 ? s.keys[0].v[6] : Mathf.Lerp(s.keys[k].v[6], s.keys[k + 1].v[6], x - k);
        if (s.space == "boat" && boat != null) pos = boat.TransformPoint(pos);
        if (s.lookSpace == "boat" && boat != null) look = boat.TransformPoint(look);
    }

    void PoseCamera(Shot s, float t, float u)
    {
        if (s.action == "stairs") { PoseStairs(s, u); return; }
        Vector3 pos, look; float fov;
        CameraAt(s, u, out pos, out look, out fov);
        Place(s, t, pos, look, fov);
    }

    void Place(Shot s, float t, Vector3 pos, Vector3 look, float fov)
    {
        var rot = Quaternion.LookRotation(look - pos, Vector3.up);
        float seed = s.id.Length * 3.7f;
        float n1 = Mathf.PerlinNoise(t * 0.9f + seed, 3.1f) - 0.5f;
        float n2 = Mathf.PerlinNoise(t * 0.8f + seed, 8.7f) - 0.5f;
        float n3 = Mathf.PerlinNoise(t * 0.6f + seed, 1.7f) - 0.5f;
        rot *= Quaternion.Euler(n2 * s.shake * 2f, n1 * s.shake * 2.2f, s.roll + n3 * s.shake * 2f);
        camT.position = pos + new Vector3(n1, n2, n3) * (0.03f * s.shake);
        camT.rotation = rot;
        cam.fieldOfView = fov;
        gm.FovBias = fov - 68f;
    }

    void CheckView(Shot s)
    {
        if (s.action == "stairs" || s.keys == null || s.keys.Length == 0) return;
        Vector3 pos, look; float fov;
        CameraAt(s, 0f, out pos, out look, out fov);
        RaycastHit hit;
        if (Physics.Linecast(pos, look, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.distance < Vector3.Distance(pos, look) * 0.35f)
            report.Add(s.id + ": view may be blocked by '" + hit.collider.name + "' " + hit.distance.ToString("0.0") + " m from the camera");
    }

    // ---------------------------------------------------------------- lights

    readonly List<Light> shotLights = new List<Light>();

    void BuildLights(Shot s)
    {
        shotLights.Clear();
        if (s.lights == null) return;
        foreach (var d in s.lights)
        {
            var v = d.v;
            var l = new GameObject("TrailerLight").AddComponent<Light>();
            l.transform.SetParent(stage, false);
            l.transform.position = new Vector3(v[0], v[1] + (d.g ? Floor(v[0], v[2]) : 0f), v[2]);
            l.type = LightType.Point; l.range = v[3]; l.intensity = v[4];
            l.color = new Color(v[5], v[6], v[7]);
            l.shadows = LightShadows.None;
            shotLights.Add(l);
        }
    }

    void UpdateLights(Shot s, float t)
    {
        for (int i = 0; i < shotLights.Count; i++)
        {
            var d = s.lights[i];
            float n = Mathf.PerlinNoise(t * 9f, i * 7.3f);
            shotLights[i].enabled = t >= d.on;
            shotLights[i].intensity = d.v[4] * Mathf.Max(0f, 1f + d.fl * (n - 0.5f) * 1.8f);
        }
    }

    // ---------------------------------------------------------------- first person

    static float GroundY(float x, float z)
    {
        RaycastHit hit;
        if (Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out hit, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return Mathf.Max(hit.point.y, -1f);
        return Mathf.Max(World.H(x, z), -1f);
    }

    bool lanternHeld;

    void EnterFirstPerson(Shot s)
    {
        dofFx.mode.value = DepthOfFieldMode.Off;
        camT.SetParent(player.transform, false);
        camT.localPosition = new Vector3(0f, 1.62f, 0f);
        cam.farClipPlane = 300f;
        var k = s.keys[0].v;
        var p = new Vector3(k[0], GroundY(k[0], k[2]) + 0.08f, k[2]);
        float yaw, pitch;
        Aim(p + Vector3.up * 1.62f, new Vector3(k[3], k[4], k[5]), out yaw, out pitch);
        player.enabled = true;
        player.Frozen = false; player.MoveLocked = false;
        player.TrailerMove = Vector2.zero;
        player.SetPose(p, yaw, pitch);
        player.SetLook(yaw, pitch);
        player.Oil = 100f;
        gm.state = GameManager.State.Playing;
        lanternHeld = s.a[1] < 0f;
        if (lanternHeld) player.EquipLantern();
        else { player.HasLantern = false; player.LanternOn = false; player.SetLanternVisible(false); }
        undo.Add(() => { player.TrailerMove = Vector2.zero; player.TrailerRun = false; player.Focused = false; });
    }

    static void Aim(Vector3 from, Vector3 to, out float yaw, out float pitch)
    {
        Vector3 d = to - from;
        yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
    }

    // a = [forward input, pickup time or -1, lantern-out time or -1, unease, run]
    void DriveFirstPerson(Shot s, float t, float u, bool live)
    {
        var ls = new List<Vector3>();
        foreach (var key in s.keys) ls.Add(new Vector3(key.v[3], key.v[4], key.v[5]));
        float yaw, pitch;
        Aim(player.transform.position + Vector3.up * 1.62f, Spline(ls, Curve(s, u)), out yaw, out pitch);
        float shaky = s.a.Length > 4 ? 1f : 0.25f;
        yaw += (Mathf.PerlinNoise(t * 1.7f, 4f) - 0.5f) * 5f * shaky;
        pitch += (Mathf.PerlinNoise(t * 2.1f, 9f) - 0.5f) * 4f * shaky;
        player.SetLook(yaw, pitch);
        player.TrailerRun = s.a.Length > 4;
        player.TrailerMove = new Vector2(0f, live ? s.a[0] : 0f);
        player.Unease = s.a.Length > 3 ? s.a[3] : s.unease;

        if (!lanternHeld && live && s.a[1] >= 0f && t >= s.a[1])
        {
            lanternHeld = true;
            var pick = World.Root.Find("Dock/Pickup_lantern");
            if (pick != null) { var go = pick.gameObject; go.SetActive(false); undo.Add(() => go.SetActive(true)); }
            player.EquipLantern();
        }
        if (s.a[2] >= 0f && live)
        {
            if (t > s.a[2] - 1.4f) player.Oil = Mathf.Lerp(9f, 1f, (t - (s.a[2] - 1.4f)) / 1.4f);
            if (t >= s.a[2]) { player.LanternOn = false; player.Oil = 1f; }
        }
        cam.fieldOfView = s.keys[0].v[6];
    }

    // ---------------------------------------------------------------- sound effects for the mix

    void ExportSfx()
    {
        string dir = Path.Combine(outDir, "sfx");
        Directory.CreateDirectory(dir);
        foreach (var key in new[] { "bell", "boom", "swell", "whisper0", "ignite", "snuff", "creak", "heart", "drip", "horn", "sea",
                                    "step_wood", "step_gravel", "step_water", "knock", "paper" })
        {
            try
            {
                var clip = ProcAudio.Get(key);
                var data = new float[clip.samples * clip.channels];
                clip.GetData(data, 0);
                using (var w = new BinaryWriter(File.Create(Path.Combine(dir, key + ".wav"))))
                {
                    int bytes = data.Length * 2;
                    w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                    w.Write(16); w.Write((short)1); w.Write((short)clip.channels); w.Write(clip.frequency);
                    w.Write(clip.frequency * clip.channels * 2); w.Write((short)(clip.channels * 2)); w.Write((short)16);
                    w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                    foreach (var v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32000f));
                }
            }
            catch (Exception e) { Debug.LogWarning("SFX export " + key + ": " + e.Message); }
        }
    }
}
#endif
