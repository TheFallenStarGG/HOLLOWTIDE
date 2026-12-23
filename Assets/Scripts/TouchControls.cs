using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TouchControls : MonoBehaviour
{
    public static TouchControls I;
    public static Vector2 Move;
    public static Vector2 LookDelta;
    public static bool RunOn;
    public static bool InteractHeld;
    static bool interactDown, lanternDown, shutterDown;

    public static bool ConsumeInteract() { bool r = interactDown; interactDown = false; return r; }
    public static bool ConsumeLantern() { bool r = lanternDown; lanternDown = false; return r; }
    public static bool ConsumeShutter() { bool r = shutterDown; shutterDown = false; return r; }

    class Pad
    {
        public GameSettings.Slot Slot;
        public RectTransform Rt;
        public Image Fill, Rim, Icon;
        public int Finger = -1;
    }

    class Timed
    {
        public Text Txt; public float Timer, Hold;
        public void Show(string s, float hold) { Txt.text = s; Hold = hold; Timer = hold; }
        public void Tick(float dt, Color baseCol)
        {
            if (Timer > 0f) Timer -= dt;
            float a = Hold <= 0f ? 0f : Mathf.Clamp01(Timer / 0.6f) * Mathf.Clamp01((Hold - Timer) / 0.25f);
            Txt.color = new Color(baseCol.r, baseCol.g, baseCol.b, a * baseCol.a);
        }
    }

    const float KeyHintSeconds = 18f;

    Canvas canvas;
    RectTransform root;
    readonly Dictionary<string, Pad> pads = new Dictionary<string, Pad>();
    RectTransform joyBase, joyKnob;
    Image reticleRing, reticleDot, holdRing, unease, fade, oilFill, oilIcon, hudCanvasDim;
    Text promptTxt, fpsTxt, bigCap, smallCap, keyHint;
    Timed toast, subtitle, objective;
    GameObject hudGroup, oilGroup;
    CanvasGroup hudAlpha;
    Text hiddenTxt;
    float hiddenTimer;
    bool wasHidden;
    int subtitleSize;
    int joyFinger = -1, lookFinger = -1;
    Vector2 joyOrigin, lastLook;
    float promptAlpha, capTimer, capHold, fpsTimer; int fpsFrames;
    bool hudActive, lookOnly, canInteractNow;
    float fadeAlpha;
    float keyHintTimer = -1f;
    bool keyHintDone, pcWasLocked, clickArmed;

    public static TouchControls Create(Transform parent)
    {
        var go = new GameObject("TouchControls");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TouchControls>();
        t.Build();
        I = t;
        return t;
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        root = GetComponent<RectTransform>();

        var mid = new Vector2(0.5f, 0.5f);
        var uv = UiKit.Stretch("UneaseVignette", root);
        unease = UiKit.Img(uv, UiKit.Vignette, new Color(0.01f, 0.06f, 0.07f, 0f));

        hudGroup = UiKit.Stretch("Hud", root).gameObject;
        var hud = hudGroup.transform;
        hudAlpha = hudGroup.AddComponent<CanvasGroup>();

        joyBase = UiKit.RT("JoyBase", hud, Vector2.zero, Vector2.zero, new Vector2(230f, 230f));
        UiKit.Img(joyBase, UiKit.Ring, new Color(1f, 1f, 1f, 0.35f));
        joyKnob = UiKit.RT("JoyKnob", joyBase, mid, Vector2.zero, new Vector2(96f, 96f));
        UiKit.Img(joyKnob, UiKit.Disc, new Color(1f, 1f, 1f, 0.45f));
        joyBase.gameObject.SetActive(false);

        foreach (var s in GameSettings.Slots)
        {
            if (s.Id == "joy") continue;
            var p = new Pad { Slot = s };
            p.Rt = UiKit.RT("Pad_" + s.Id, hud, GameSettings.AnchorVec(s.Anchor), s.Pos, Vector2.one * s.Size * s.Scale);
            UiKit.BuildPad(p.Rt, s.Id, false, out p.Fill, out p.Rim, out p.Icon);
            pads[s.Id] = p;
            if (PlatformInfo.IsPc) p.Rt.gameObject.SetActive(false);
        }

        var dot = UiKit.RT("Dot", hud, mid, Vector2.zero, new Vector2(7f, 7f));
        reticleDot = UiKit.Img(dot, UiKit.Disc, new Color(1f, 1f, 1f, 0.5f));
        var ring = UiKit.RT("Ring", hud, mid, Vector2.zero, new Vector2(40f, 40f));
        reticleRing = UiKit.Img(ring, UiKit.Ring, new Color(1f, 1f, 1f, 0f));
        var hr = UiKit.RT("Hold", hud, mid, Vector2.zero, new Vector2(78f, 78f));
        holdRing = UiKit.Img(hr, UiKit.RingThick, new Color(UiKit.Ember.r, UiKit.Ember.g, UiKit.Ember.b, 0.95f));
        holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillAmount = 0f;
        holdRing.gameObject.SetActive(false);

        promptTxt = UiKit.Txt(hud, "Prompt", "", 36, TextAnchor.MiddleCenter, mid, new Vector2(0f, -92f), new Vector2(1100f, 70f));
        toast = new Timed { Txt = UiKit.Txt(hud, "Toast", "", 34, TextAnchor.MiddleCenter, mid, new Vector2(0f, -190f), new Vector2(1300f, 60f)) };
        subtitle = new Timed { Txt = UiKit.Txt(hud, "Subtitle", "", 34, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1500f, 130f), false, true) };
        objective = new Timed { Txt = UiKit.Txt(hud, "Objective", "", 30, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(1300f, 60f), false) };
        subtitle.Txt.color = UiKit.Bone;
        subtitleSize = subtitle.Txt.fontSize;

        hiddenTxt = UiKit.Txt(root, "HudHidden", PlatformInfo.IsPc ? "HUD HIDDEN.  F1 SHOWS IT.  ESC PAUSES." : "HUD HIDDEN.  TAP THE TOP RIGHT CORNER TO PAUSE.", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(1800f, 40f), false);
        hiddenTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);

        keyHint = UiKit.Txt(hud, "KeyHint", PlatformInfo.IsPc ? "WASD  MOVE      SHIFT  RUN      E / CLICK  INTERACT      F  LANTERN      Q  SHUTTER      J  JOURNAL      ESC  PAUSE" : "", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(1800f, 40f), false);
        keyHint.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);

        oilGroup = UiKit.RT("Oil", hud, new Vector2(0f, 1f), new Vector2(90f, -70f), new Vector2(200f, 60f)).gameObject;
        var ic = UiKit.RT("Icon", oilGroup.transform, mid, new Vector2(-70f, 0f), new Vector2(54f, 54f));
        oilIcon = UiKit.Img(ic, UiKit.Icon("lantern"), UiKit.Ember);
        var bg = UiKit.RT("Bg", oilGroup.transform, mid, new Vector2(30f, 0f), new Vector2(120f, 8f));
        UiKit.Img(bg, UiKit.White, new Color(1f, 1f, 1f, 0.18f));
        var fl = UiKit.RT("Fill", oilGroup.transform, mid, new Vector2(30f, 0f), new Vector2(120f, 8f));
        fl.pivot = new Vector2(0f, 0.5f); fl.anchoredPosition = new Vector2(-30f, 0f);
        oilFill = UiKit.Img(fl, UiKit.White, UiKit.Ember);
        oilGroup.SetActive(false);

        fpsTxt = UiKit.Txt(hud, "Fps", "", 24, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(200f, -150f), new Vector2(300f, 40f), false);

        var fd = UiKit.Stretch("Fade", root);
        fade = UiKit.Img(fd, UiKit.White, new Color(0f, 0f, 0f, 1f));
        bigCap = UiKit.Txt(root, "CapBig", "", 76, TextAnchor.MiddleCenter, mid, new Vector2(0f, 30f), new Vector2(1700f, 120f), false);
        smallCap = UiKit.Txt(root, "CapSmall", "", 36, TextAnchor.MiddleCenter, mid, new Vector2(0f, -50f), new Vector2(1700f, 70f), false);
        bigCap.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);
        smallCap.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0f);
        fadeAlpha = 1f;

        ApplyLayout();
        SetHudActive(false);
    }

    public void ApplyLayout()
    {
        foreach (var kv in pads)
        {
            var s = kv.Value.Slot;
            var rt = kv.Value.Rt;
            rt.anchorMin = rt.anchorMax = GameSettings.AnchorVec(s.Anchor);
            rt.anchoredPosition = s.Pos;
            rt.sizeDelta = Vector2.one * s.Size * s.Scale;
        }
    }

    public void SetHudActive(bool on, bool lookOnlyMode = false)
    {
        hudActive = on; lookOnly = lookOnlyMode;
        hudGroup.SetActive(on);
        if (on && !lookOnlyMode && PlatformInfo.IsPc && !keyHintDone)
        {
            keyHintDone = true;
            keyHintTimer = KeyHintSeconds;
        }
        if (on && !lookOnlyMode && GameSettings.HideHud) hiddenTimer = 3.5f;
        if (!on) ReleaseAll();
    }

    public void SetPrompt(string text, bool can, float hold01)
    {
        if (PlatformInfo.IsPc && can && text.Length > 0)
        {
            if (text.StartsWith("HOLD   ")) text = "HOLD  [E]   " + text.Substring(7);
            else text = "[E]   " + text;
        }
        promptTxt.text = text;
        canInteractNow = can;
        holdRing.gameObject.SetActive(hold01 > 0.001f);
        holdRing.fillAmount = hold01;
    }

    public void SetOil(float frac, bool has, bool on)
    {
        oilGroup.SetActive(has);
        if (!has) return;
        var r = oilFill.rectTransform;
        r.sizeDelta = new Vector2(120f * Mathf.Clamp01(frac), 8f);
        float pulse = frac < 0.15f ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
        oilFill.color = new Color(UiKit.Ember.r, UiKit.Ember.g, UiKit.Ember.b, pulse);
        oilIcon.color = on ? UiKit.Ember : new Color(0.5f, 0.5f, 0.5f, 0.7f);
    }

    public void SetUnease(float u) { unease.color = new Color(0.01f, 0.07f, 0.08f, Mathf.Clamp01(u) * 0.9f); }
    public void ShowToast(string s) { toast.Show(s, 2.6f); toast.Txt.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0f); }
    public void ShowSubtitle(string s, float dur) { subtitle.Show(s, dur); }
    public void ShowObjective(string s) { if (GameSettings.Hints) objective.Show(s, 7f); }
    public void SetFade(float a) { fadeAlpha = a; fade.color = new Color(0f, 0f, 0f, a); fade.raycastTarget = a > 0.5f; }
    public float Fade { get { return fadeAlpha; } }
    public void ShowCaption(string big, string small, float dur) { bigCap.text = big; smallCap.text = small; capHold = dur; capTimer = dur; }

    Vector2 PadCenterPx(Pad p)
    {
        float sc = canvas.scaleFactor;
        var a = GameSettings.AnchorVec(p.Slot.Anchor);
        return new Vector2(a.x * Screen.width, a.y * Screen.height) + p.Slot.Pos * sc;
    }

    string PadAt(Vector2 px)
    {
        float sc = canvas.scaleFactor;
        foreach (var kv in pads)
        {
            if (!kv.Value.Rt.gameObject.activeSelf) continue;
            if (GameSettings.HideHud && kv.Key != "pause") continue;
            float r = kv.Value.Slot.Size * kv.Value.Slot.Scale * 0.5f * sc * 1.18f;
            if ((px - PadCenterPx(kv.Value)).sqrMagnitude <= r * r) return kv.Key;
        }
        return null;
    }

    void ReleaseAll()
    {
        joyFinger = -1; lookFinger = -1; Move = Vector2.zero; InteractHeld = false;
        foreach (var kv in pads) kv.Value.Finger = -1;
        if (joyBase != null) joyBase.gameObject.SetActive(false);
    }

    void UpdatePc()
    {
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        bool fresh = locked && !pcWasLocked;
        pcWasLocked = locked;

        if (!locked)
        {
            clickArmed = false;
            Move = Vector2.zero;
            InteractHeld = false;
            return;
        }
        if (fresh) return;

        Vector2 axes = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Move = lookOnly ? Vector2.zero : Vector2.ClampMagnitude(axes, 1f);

        float mouseScale = 7f * Screen.height / 1080f;
        LookDelta += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * mouseScale;

        if (lookOnly)
        {
            RunOn = false;
            InteractHeld = false;
            return;
        }

        RunOn = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        bool mouse = Input.GetMouseButton(0);
        if (!mouse) clickArmed = true;
        bool clickDown = clickArmed && Input.GetMouseButtonDown(0);
        bool clickHeld = clickArmed && mouse;

        if (Input.GetKeyDown(KeyCode.E) || clickDown) interactDown = true;
        InteractHeld = Input.GetKey(KeyCode.E) || clickHeld;
        if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(1)) lanternDown = true;
        if (Input.GetKeyDown(KeyCode.Q) || Input.GetMouseButtonDown(2)) shutterDown = true;

        if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Tab))
        {
            ReleaseAll();
            MenuSystem.I.OpenJournalFromHud();
        }
    }

    void Update()
    {
        if (PlatformInfo.IsPc && Input.GetKeyDown(KeyCode.F1))
        {
            GameSettings.HideHud = !GameSettings.HideHud;
            GameSettings.Save();
            if (GameSettings.HideHud) hiddenTimer = 3.5f;
        }

        if (!hudActive)
        {
            Move = Vector2.zero;
            InteractHeld = false;
            pcWasLocked = false;
            return;
        }

        if (PlatformInfo.IsPc)
        {
            UpdatePc();
            return;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            Vector2 p = t.position;
            if (t.phase == TouchPhase.Began)
            {
                string pad = lookOnly ? null : PadAt(p);
                if (pad != null)
                {
                    pads[pad].Finger = t.fingerId;
                    if (pad == "interact") { interactDown = true; InteractHeld = true; }
                    else if (pad == "lantern") lanternDown = true;
                    else if (pad == "shutter") shutterDown = true;
                    else if (pad == "run") RunOn = !RunOn;
                    else if (pad == "journal") { ReleaseAll(); MenuSystem.I.OpenJournalFromHud(); return; }
                    else if (pad == "pause") { ReleaseAll(); MenuSystem.I.Show(MenuSystem.Page.Pause); return; }
                }
                else if (!lookOnly && p.x < Screen.width * 0.42f && joyFinger < 0)
                {
                    joyFinger = t.fingerId; joyOrigin = p;
                    joyBase.gameObject.SetActive(true);
                    joyBase.position = p;
                    joyKnob.anchoredPosition = Vector2.zero;
                }
                else if (lookFinger < 0 && p.x > Screen.width * 0.3f)
                {
                    lookFinger = t.fingerId; lastLook = p;
                }
            }
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                if (t.fingerId == joyFinger) { joyFinger = -1; Move = Vector2.zero; joyBase.gameObject.SetActive(false); }
                if (t.fingerId == lookFinger) lookFinger = -1;
                foreach (var kv in pads)
                    if (kv.Value.Finger == t.fingerId)
                    {
                        kv.Value.Finger = -1;
                        if (kv.Key == "interact") InteractHeld = false;
                    }
            }
            else
            {
                if (t.fingerId == joyFinger)
                {
                    float rad = 105f * canvas.scaleFactor;
                    Vector2 d = Vector2.ClampMagnitude((p - joyOrigin) / rad, 1f);
                    Move = d.magnitude < 0.12f ? Vector2.zero : d;
                    joyKnob.anchoredPosition = d * 80f;
                }
                if (t.fingerId == lookFinger)
                {
                    LookDelta += p - lastLook;
                    lastLook = p;
                }
            }
        }

        if (lookOnly) Move = Vector2.zero;
    }

    void LateUpdate()
    {
        LookDelta = Vector2.zero;
        float dt = Time.unscaledDeltaTime;

        bool hidden = GameSettings.HideHud;
        hudAlpha.alpha = hidden ? 0f : 1f;
        if (hidden && !wasHidden) hiddenTimer = 3.5f;
        wasHidden = hidden;
        if (hiddenTimer > 0f && hudActive) hiddenTimer -= dt;
        float noteAlpha = hidden && hudActive ? Mathf.Clamp01(hiddenTimer / 0.8f) * 0.75f : 0f;
        hiddenTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, noteAlpha);
        subtitle.Txt.fontSize = GameSettings.LargeSubtitles ? Mathf.RoundToInt(subtitleSize * 1.35f) : subtitleSize;

        foreach (var kv in pads)
        {
            var p = kv.Value;
            if (kv.Key == "shutter" && !PlatformInfo.IsPc)
            {
                bool has = PlayerController.I != null && PlayerController.I.HasLantern;
                if (p.Rt.gameObject.activeSelf != has) p.Rt.gameObject.SetActive(has);
            }
            bool down = p.Finger >= 0;
            float a = GameSettings.Opacity;
            bool focused = kv.Key == "shutter" && PlayerController.I != null && PlayerController.I.Focused;
            bool lit = (kv.Key == "run" && RunOn) || (kv.Key == "interact" && canInteractNow) || focused;
            p.Fill.color = new Color(lit ? 0.08f : 0f, lit ? 0.2f : 0f, lit ? 0.2f : 0f, 0.42f * a + (down ? 0.2f : 0f));
            p.Rim.color = lit ? new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, a) : new Color(1f, 1f, 1f, 0.7f * a);
            p.Icon.color = new Color(1f, 1f, 1f, 0.9f * a);
            p.Rt.localScale = Vector3.one * (down ? 0.92f : 1f);
            if (kv.Key == "lantern" && PlayerController.I != null)
                p.Icon.color = PlayerController.I.LanternOn ? new Color(UiKit.Ember.r, UiKit.Ember.g, UiKit.Ember.b, a) : new Color(1f, 1f, 1f, 0.55f * a);
            if (focused)
                p.Icon.color = new Color(UiKit.Ember.r, UiKit.Ember.g, UiKit.Ember.b, a);
        }

        float target = canInteractNow ? 1f : 0f;
        promptAlpha = Mathf.MoveTowards(promptAlpha, target, dt * 6f);
        reticleRing.color = new Color(1f, 1f, 1f, promptAlpha * 0.85f);
        reticleRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, promptAlpha);
        reticleDot.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.5f, 0.9f, promptAlpha));
        promptTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, promptAlpha);
        reticleRing.enabled = GameSettings.Crosshair;
        reticleDot.enabled = GameSettings.Crosshair;

        toast.Tick(dt, new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 1f));
        subtitle.Tick(dt, new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, GameSettings.Subtitles ? 1f : 0f));
        objective.Tick(dt, new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.8f));

        if (keyHintTimer > 0f && hudActive && !lookOnly) keyHintTimer -= dt;
        float hintAlpha = keyHintTimer > 0f
            ? Mathf.Clamp01(keyHintTimer / 1.5f) * Mathf.Clamp01((KeyHintSeconds - keyHintTimer) / 1f) * 0.6f
            : 0f;
        keyHint.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, hintAlpha);

        if (capTimer > 0f)
        {
            capTimer -= dt;
            float a = Mathf.Clamp01((capHold - capTimer) / 1.2f) * Mathf.Clamp01(capTimer / 1.2f);
            if (hidden) a = 0f;
            bigCap.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, a);
            smallCap.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, a * 0.9f);
        }
        else
        {
            bigCap.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0f);
            smallCap.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0f);
        }

        fpsTxt.gameObject.SetActive(GameSettings.ShowFps);
        if (GameSettings.ShowFps)
        {
            fpsFrames++; fpsTimer += dt;
            if (fpsTimer >= 0.5f) { fpsTxt.text = Mathf.RoundToInt(fpsFrames / fpsTimer) + " FPS"; fpsFrames = 0; fpsTimer = 0f; }
        }
    }
}
