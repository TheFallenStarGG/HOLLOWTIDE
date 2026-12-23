using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GameSettings
{
    public enum Anchor { BL, BR, TR }

    public class Slot
    {
        public string Id, Name;
        public Anchor Anchor;
        public Vector2 DefPos, Pos;
        public float Size, Scale = 1f;
    }

    public static readonly Slot[] Slots =
    {
        Make("joy",      "MOVE",     Anchor.BL,  330f,  290f, 300f),
        Make("interact", "INTERACT", Anchor.BR, -250f,  300f, 230f),
        Make("lantern",  "LANTERN",  Anchor.BR, -540f,  170f, 160f),
        Make("shutter",  "SHUTTER",  Anchor.BR, -570f,  345f, 120f),
        Make("run",      "RUN",      Anchor.BR, -230f,  570f, 130f),
        Make("journal",  "JOURNAL",  Anchor.TR, -200f,  -60f,  84f),
        Make("pause",    "PAUSE",    Anchor.TR,  -70f,  -60f,  84f),
    };

    public static float Sensitivity = 1f;
    public static float Opacity = 0.85f;
    public static float Volume = 1f;
    public static float Brightness = 1f;
    public static bool ShowFps = false;
    public static bool Hints = true;
    public static bool Grain = true;
    public static bool Fullscreen = true;
    public static int Quality = 1;
    public static bool HideHud = false;
    public static bool Crosshair = true;
    public static bool Subtitles = true;
    public static bool LargeSubtitles = false;
    public static bool InvertY = false;
    public static bool HeadBob = true;
    public static bool CameraShake = true;
    public static float Fov = 68f;
    public static float Ambience = 1f;
    public static int FrameCap = 60;

    static Slot Make(string id, string name, Anchor a, float x, float y, float size)
    {
        return new Slot { Id = id, Name = name, Anchor = a, DefPos = new Vector2(x, y), Pos = new Vector2(x, y), Size = size };
    }

    static GameSettings() { Load(); }

    public static Vector2 AnchorVec(Anchor a)
    {
        switch (a)
        {
            case Anchor.BR: return new Vector2(1f, 0f);
            case Anchor.TR: return new Vector2(1f, 1f);
            default: return Vector2.zero;
        }
    }

    public static Slot Get(string id)
    {
        foreach (var s in Slots) if (s.Id == id) return s;
        return null;
    }

    public static string QualityName { get { return Quality == 0 ? "LOW" : (Quality == 1 ? "MEDIUM" : "HIGH"); } }

    public static void Apply()
    {
        AudioListener.volume = Volume;
        if (PlatformInfo.IsPc)
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
        }
        else
        {
            Application.targetFrameRate = FrameCap;
        }
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (rp != null)
        {
            rp.shadowDistance = Quality == 0 ? 22f : (Quality == 1 ? 36f : 55f);
            rp.msaaSampleCount = Quality == 0 ? 1 : (Quality == 1 ? 2 : 4);
            rp.renderScale = Quality == 0 ? 0.8f : 1f;
        }
    }

    public static void ApplyWindow()
    {
        if (!PlatformInfo.IsPc) return;
        if (Fullscreen) Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        else Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
    }

    public static void ToggleFullscreen()
    {
        Fullscreen = !Fullscreen;
        ApplyWindow();
        Save();
    }

    public static void Load()
    {
        Sensitivity = PlayerPrefs.GetFloat("HT2_sens", 1f);
        Opacity = PlayerPrefs.GetFloat("HT2_opac", 0.85f);
        Volume = PlayerPrefs.GetFloat("HT2_vol", 1f);
        Brightness = PlayerPrefs.GetFloat("HT2_bright", 1f);
        ShowFps = PlayerPrefs.GetInt("HT2_fps", 0) == 1;
        Hints = PlayerPrefs.GetInt("HT2_hints", 1) == 1;
        Grain = PlayerPrefs.GetInt("HT2_grain", 1) == 1;
        Fullscreen = PlayerPrefs.GetInt("HT2_full", 1) == 1;
        Quality = Mathf.Clamp(PlayerPrefs.GetInt("HT2_quality", 1), 0, 2);
        HideHud = PlayerPrefs.GetInt("HT2_hidehud", 0) == 1;
        Crosshair = PlayerPrefs.GetInt("HT2_cross", 1) == 1;
        Subtitles = PlayerPrefs.GetInt("HT2_subs", 1) == 1;
        LargeSubtitles = PlayerPrefs.GetInt("HT2_bigsubs", 0) == 1;
        InvertY = PlayerPrefs.GetInt("HT2_invy", 0) == 1;
        HeadBob = PlayerPrefs.GetInt("HT2_bob", 1) == 1;
        CameraShake = PlayerPrefs.GetInt("HT2_shake", 1) == 1;
        Fov = Mathf.Clamp(PlayerPrefs.GetFloat("HT2_fov", 68f), 60f, 85f);
        Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat("HT2_amb", 1f));
        FrameCap = PlayerPrefs.GetInt("HT2_cap", 60) == 30 ? 30 : 60;
        foreach (var s in Slots)
        {
            string v = PlayerPrefs.GetString("HT2_L_" + s.Id, "");
            if (string.IsNullOrEmpty(v)) continue;
            var p = v.Split(',');
            float x, y, sc;
            if (p.Length == 3
                && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out sc))
            {
                s.Pos = new Vector2(x, y);
                s.Scale = Mathf.Clamp(sc, 0.6f, 1.6f);
            }
        }
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("HT2_sens", Sensitivity);
        PlayerPrefs.SetFloat("HT2_opac", Opacity);
        PlayerPrefs.SetFloat("HT2_vol", Volume);
        PlayerPrefs.SetFloat("HT2_bright", Brightness);
        PlayerPrefs.SetInt("HT2_fps", ShowFps ? 1 : 0);
        PlayerPrefs.SetInt("HT2_hints", Hints ? 1 : 0);
        PlayerPrefs.SetInt("HT2_grain", Grain ? 1 : 0);
        PlayerPrefs.SetInt("HT2_full", Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("HT2_quality", Quality);
        PlayerPrefs.SetInt("HT2_hidehud", HideHud ? 1 : 0);
        PlayerPrefs.SetInt("HT2_cross", Crosshair ? 1 : 0);
        PlayerPrefs.SetInt("HT2_subs", Subtitles ? 1 : 0);
        PlayerPrefs.SetInt("HT2_bigsubs", LargeSubtitles ? 1 : 0);
        PlayerPrefs.SetInt("HT2_invy", InvertY ? 1 : 0);
        PlayerPrefs.SetInt("HT2_bob", HeadBob ? 1 : 0);
        PlayerPrefs.SetInt("HT2_shake", CameraShake ? 1 : 0);
        PlayerPrefs.SetFloat("HT2_fov", Fov);
        PlayerPrefs.SetFloat("HT2_amb", Ambience);
        PlayerPrefs.SetInt("HT2_cap", FrameCap);
        foreach (var s in Slots)
            PlayerPrefs.SetString("HT2_L_" + s.Id,
                s.Pos.x.ToString("0.#", CultureInfo.InvariantCulture) + "," +
                s.Pos.y.ToString("0.#", CultureInfo.InvariantCulture) + "," +
                s.Scale.ToString("0.##", CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    public static void ResetDefaults()
    {
        Sensitivity = 1f;
        Opacity = 0.85f;
        Volume = 1f;
        Brightness = 1f;
        ShowFps = false;
        Hints = true;
        Grain = true;
        Quality = 1;
        HideHud = false;
        Crosshair = true;
        Subtitles = true;
        LargeSubtitles = false;
        InvertY = false;
        HeadBob = true;
        CameraShake = true;
        Fov = 68f;
        Ambience = 1f;
        FrameCap = 60;
        Apply();
        Save();
    }

    public static void ResetLayout()
    {
        foreach (var s in Slots) { s.Pos = s.DefPos; s.Scale = 1f; }
    }
}
