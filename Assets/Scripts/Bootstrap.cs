using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Entry point. The scene is empty; everything (camera, sky, light, post-processing, world, UI) is created here.
public class Bootstrap : MonoBehaviour
{
    // ---- look tuning: change these and rebuild if the night is too dark or too bright
    const float MoonIntensity = 0.85f;
    static readonly Color MoonColor = new Color(0.60f, 0.70f, 1.00f);
    static readonly Color FogColor = new Color(0.040f, 0.056f, 0.082f);
    const float MoonAzimuth = -25f;     // degrees west of north
    const float MoonElevation = 36f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (FindObjectOfType<Bootstrap>() != null) return;
        var go = new GameObject("Bootstrap");
        DontDestroyOnLoad(go);
        go.AddComponent<Bootstrap>();
    }

    IEnumerator Start()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.AutoRotation;
        GameSettings.Apply();

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // camera
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.06f; cam.farClipPlane = 170f; cam.fieldOfView = 68f; cam.allowHDR = true;
        camGo.AddComponent<AudioListener>();
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;

        // UI first, so there is a loading screen while the island is built
        var uiRoot = new GameObject("UI").transform;
        TouchControls.Create(uiRoot);
        MenuSystem.Create(uiRoot);
        MenuSystem.I.SetLoading(true, "Painting the sky");
        TouchControls.I.SetFade(1f);

        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        GameManager.I = gm;
        yield return null;

        // moon direction (the sky texture and the light must agree)
        float az = MoonAzimuth * Mathf.Deg2Rad, el = MoonElevation * Mathf.Deg2Rad;
        Vector3 moonDir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));

        var skyTex = PaintSky(moonDir);
        var skyBase = Resources.Load<Material>("Sky");
        Material sky = skyBase != null ? new Material(skyBase) : new Material(Shader.Find("Skybox/Panoramic"));
        sky.SetTexture("_MainTex", skyTex);
        RenderSettings.skybox = sky;
        yield return null;

        // atmosphere
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = FogColor;
        RenderSettings.fogDensity = gm.baseFog;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.10f, 0.14f, 0.24f);
        RenderSettings.ambientEquatorColor = new Color(0.065f, 0.085f, 0.14f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.035f, 0.05f);

        var moonGo = new GameObject("Moon");
        var moon = moonGo.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = MoonColor; moon.intensity = MoonIntensity;
        moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.9f; moon.shadowBias = 0.05f; moon.shadowNormalBias = 0.4f;
        moonGo.transform.rotation = Quaternion.LookRotation(-moonDir);
        RenderSettings.sun = moon;

        BuildPostProcessing(gm);
        yield return null;

        // the island
        yield return World.Build(s => MenuSystem.I.SetLoading(true, s));

        // player, audio, then the title screen
        var player = PlayerController.Create(cam, GameManager.TitlePos, 8f);
        gm.Init(player, cam);
        AudioDirector.Create(player.transform);
        yield return null;

        MenuSystem.I.SetLoading(false, null);
        gm.EnterTitle();
        yield return gm.FadeTo(0f, 2.2f);
    }

    // ------------------------------------------------------------------ post processing
    static void BuildPostProcessing(GameManager gm)
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 0.9f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.7f;

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.value = TonemappingMode.ACES;

        var col = profile.Add<ColorAdjustments>(true);
        col.postExposure.value = 0.35f; col.contrast.value = 12f; col.saturation.value = -8f;
        col.colorFilter.value = new Color(0.92f, 0.97f, 1f);

        var wb = profile.Add<WhiteBalance>(true);
        wb.temperature.value = -9f; wb.tint.value = -3f;

        var vig = profile.Add<Vignette>(true);
        vig.intensity.value = 0.3f; vig.smoothness.value = 0.5f; vig.color.value = Color.black;

        var grain = profile.Add<FilmGrain>(true);
        grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = 0.16f; grain.response.value = 0.8f;

        var ca = profile.Add<ChromaticAberration>(true);
        ca.intensity.value = 0f;

        var lens = profile.Add<LensDistortion>(true);
        lens.intensity.value = 0f;

        var go = new GameObject("PostFX");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 1; vol.sharedProfile = profile;

        gm.bloom = bloom; gm.vignette = vig; gm.grain = grain; gm.chroma = ca; gm.color = col; gm.lens = lens;
    }

    // ------------------------------------------------------------------ the night sky (equirectangular)
    // Matches Unity's Skybox/Panoramic mapping: u = 0.5 - atan2(z, x) / 2pi, v = 1 - acos(y) / pi.
    static Texture2D PaintSky(Vector3 moonDir)
    {
        const int W = 2048, Hh = 1024;
        var px = new Color32[W * Hh];
        var rng = new System.Random(77);

        // low-resolution cloud field, sampled bilinearly below
        const int CW = 512, CH = 256;
        var cloud = new float[CW * CH];
        for (int y = 0; y < CH; y++)
        {
            float lat = (1f - (y + 0.5f) / CH) * Mathf.PI;          // 0 = zenith
            float yy = Mathf.Cos(lat), sl = Mathf.Sin(lat);
            for (int x = 0; x < CW; x++)
            {
                float lon = (0.5f - (x + 0.5f) / CW) * Mathf.PI * 2f;
                float dx = sl * Mathf.Cos(lon), dz = sl * Mathf.Sin(lon);
                if (yy < 0.02f) { cloud[y * CW + x] = 0f; continue; }
                float k = 1.7f / (yy + 0.35f);
                float n = Mathf.PerlinNoise(dx * k + 40f, dz * k + 40f) * 0.55f
                        + Mathf.PerlinNoise(dx * k * 2.3f + 11f, dz * k * 2.3f + 7f) * 0.3f
                        + Mathf.PerlinNoise(dx * k * 5f + 3f, dz * k * 5f + 9f) * 0.15f;
                float c = Mathf.SmoothStep(0.42f, 0.78f, n) * Mathf.SmoothStep(0.02f, 0.3f, yy);
                cloud[y * CW + x] = c;
            }
        }

        var cosLon = new float[W]; var sinLon = new float[W];
        for (int x = 0; x < W; x++)
        {
            float lon = (0.5f - (x + 0.5f) / W) * Mathf.PI * 2f;
            cosLon[x] = Mathf.Cos(lon); sinLon[x] = Mathf.Sin(lon);
        }
        Vector3 horizon = new Vector3(0.036f, 0.052f, 0.078f), zenith = new Vector3(0.006f, 0.012f, 0.032f);
        for (int y = 0; y < Hh; y++)
        {
            float lat = (1f - (y + 0.5f) / Hh) * Mathf.PI;
            float yy = Mathf.Cos(lat), sl = Mathf.Sin(lat);
            float t = Mathf.Clamp01(yy);
            Vector3 baseC = Vector3.Lerp(horizon, zenith, Mathf.Pow(t, 0.55f));
            if (yy < 0f) baseC = horizon * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(-yy * 3f));
            float cy = (1f - (y + 0.5f) / Hh) * (CH - 1);
            int cy0 = Mathf.Clamp((int)cy, 0, CH - 2); float fy = cy - cy0;
            for (int x = 0; x < W; x++)
            {
                float dx = sl * cosLon[x], dz = sl * sinLon[x];
                float cx = (x + 0.5f) / W * (CW - 1);
                int cx0 = Mathf.Clamp((int)cx, 0, CW - 2); float fx = cx - cx0;
                float c00 = cloud[cy0 * CW + cx0], c10 = cloud[cy0 * CW + cx0 + 1], c01 = cloud[(cy0 + 1) * CW + cx0], c11 = cloud[(cy0 + 1) * CW + cx0 + 1];
                float cl = Mathf.Lerp(Mathf.Lerp(c00, c10, fx), Mathf.Lerp(c01, c11, fx), fy);
                float md = dx * moonDir.x + yy * moonDir.y + dz * moonDir.z;
                float lit = md > 0.5f ? Mathf.Pow(Mathf.Clamp01(md), 14f) : 0f;
                Vector3 c = baseC;
                // moon glow in the clear sky
                if (md > 0.8f)
                {
                    float ang = Mathf.Acos(Mathf.Clamp01(md));
                    c += new Vector3(0.36f, 0.45f, 0.62f) * (0.5f / (1f + (ang / 0.09f) * (ang / 0.09f)));
                }
                // clouds are darker than the sky, edged with moonlight
                Vector3 cc = Vector3.Lerp(new Vector3(0.012f, 0.018f, 0.03f), new Vector3(0.26f, 0.30f, 0.38f), Mathf.Clamp01(lit * 1.5f + 0.06f));
                c = Vector3.Lerp(c, cc, cl * 0.88f);
                px[y * W + x] = new Color32(
                    (byte)(Mathf.Clamp01(c.x) * 255f), (byte)(Mathf.Clamp01(c.y) * 255f), (byte)(Mathf.Clamp01(c.z) * 255f), 255);
            }
        }

        // stars
        for (int i = 0; i < 3400; i++)
        {
            float yy = Mathf.Lerp(0.02f, 1f, Mathf.Pow((float)rng.NextDouble(), 0.8f));
            float lon = (float)rng.NextDouble() * Mathf.PI * 2f;
            float u = 0.5f - lon / (Mathf.PI * 2f); if (u < 0f) u += 1f;
            float v = 1f - Mathf.Acos(yy) / Mathf.PI;
            int sx = Mathf.Clamp((int)(u * W), 1, W - 2), sy = Mathf.Clamp((int)(v * Hh), 1, Hh - 2);
            float b = 0.25f + 0.75f * Mathf.Pow((float)rng.NextDouble(), 3f);
            float cloudHere = cloud[Mathf.Clamp((int)(v * CH), 0, CH - 1) * CW + Mathf.Clamp((int)(u * CW), 0, CW - 1)];
            b *= 1f - Mathf.Clamp01(cloudHere * 1.6f);
            float tint = (float)rng.NextDouble();
            Color32 add = new Color32((byte)(255 * b * (0.8f + 0.2f * tint)), (byte)(255 * b * 0.9f), (byte)(255 * b * (1f - 0.2f * tint)), 255);
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    float f = (ox == 0 && oy == 0) ? 1f : (ox != 0 && oy != 0 ? 0.12f : 0.35f);
                    var o = px[(sy + oy) * W + sx + ox];
                    px[(sy + oy) * W + sx + ox] = new Color32(
                        (byte)Mathf.Min(255, o.r + add.r * f), (byte)Mathf.Min(255, o.g + add.g * f), (byte)Mathf.Min(255, o.b + add.b * f), 255);
                }
        }

        // the moon itself: soft disc with a few dark maria
        {
            float mLat = Mathf.Acos(Mathf.Clamp(moonDir.y, -1f, 1f));
            float mLon = Mathf.Atan2(moonDir.z, moonDir.x);
            float mu = 0.5f - mLon / (Mathf.PI * 2f); if (mu < 0f) mu += 1f;
            float mv = 1f - mLat / Mathf.PI;
            int mx = (int)(mu * W), my = (int)(mv * Hh);
            int rad = 28;
            for (int oy = -rad - 4; oy <= rad + 4; oy++)
                for (int ox = -rad - 4; ox <= rad + 4; ox++)
                {
                    float d = Mathf.Sqrt(ox * ox + oy * oy);
                    float a = Mathf.Clamp01(rad + 1f - d);
                    if (a <= 0f) continue;
                    int xx = ((mx + ox) % W + W) % W, yy2 = Mathf.Clamp(my + oy, 0, Hh - 1);
                    float maria = Mathf.PerlinNoise(ox * 0.08f + 3f, oy * 0.08f + 8f);
                    float shade = 0.82f - 0.28f * Mathf.SmoothStep(0.45f, 0.7f, maria);
                    var o = px[yy2 * W + xx];
                    float r = Mathf.Lerp(o.r / 255f, 0.92f * shade, a), g = Mathf.Lerp(o.g / 255f, 0.95f * shade, a), bl = Mathf.Lerp(o.b / 255f, 1.0f * shade, a);
                    px[yy2 * W + xx] = new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(bl * 255f), 255);
                }
        }

        var tex = new Texture2D(W, Hh, TextureFormat.RGBA32, false, false);
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(false, true);
        return tex;
    }
}
