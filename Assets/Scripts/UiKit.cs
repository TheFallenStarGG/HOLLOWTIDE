using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shared UI look: generated sprites (no art files needed), icons drawn in code, and small widget builders.
// HOLLOWTIDE palette: bone-white text, sea-glass teal accent, lantern amber only for flame things.
// All text goes through Fonts (see Fonts.cs). Txt picks a role from the object's name unless you pass one.
public static class UiKit
{
    public static readonly Color Accent = new Color(0.48f, 0.83f, 0.78f, 1f);
    public static readonly Color Bone = new Color(0.86f, 0.84f, 0.77f, 1f);
    public static readonly Color Ember = new Color(1f, 0.66f, 0.30f, 1f);
    public static readonly Color PanelCol = new Color(0.025f, 0.04f, 0.05f, 0.95f);
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    // kept so any other script that still reads UiKit.Font gets the UI font instead of Arial
    public static Font Font { get { return Fonts.Get(FontRole.Ui); } }

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Sprite white, disc, ring, ringThick, vignette, glow, sideFade;

    public static Sprite White
    {
        get { if (white == null) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Mid, 100f); return white; }
    }
    public static Sprite Disc { get { if (disc == null) disc = MakeRing(128, 0f); return disc; } }
    public static Sprite Ring { get { if (ring == null) ring = MakeRing(256, 0.93f); return ring; } }
    public static Sprite RingThick { get { if (ringThick == null) ringThick = MakeRing(256, 0.84f); return ringThick; } }
    public static Sprite Vignette { get { if (vignette == null) vignette = MakeVignette(128); return vignette; } }
    public static Sprite Glow { get { if (glow == null) glow = MakeGlow(128); return glow; } }
    public static Sprite SideFade { get { if (sideFade == null) sideFade = MakeSideFade(); return sideFade; } }
    public static Sprite RRect(int r) { return Rounded(r, false, 0f); }
    public static Sprite RRectOutline(int r, float w) { return Rounded(r, true, w); }

    // ------------------------------------------------------------ sprites
    static Sprite Finish(Color32[] px, int w, int h, Vector4 border, bool sliced)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(px);
        tex.Apply();
        if (sliced) return Sprite.Create(tex, new Rect(0f, 0f, w, h), Mid, 100f, 0, SpriteMeshType.FullRect, border);
        return Sprite.Create(tex, new Rect(0f, 0f, w, h), Mid, 100f);
    }

    static Sprite MakeRing(int size, float innerFrac)
    {
        var px = new Color32[size * size];
        float r = size / 2f, inner = r * innerFrac;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d);
                if (innerFrac > 0f) a *= Mathf.Clamp01(d - inner);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, size, size, Vector4.zero, false);
    }

    static Sprite MakeVignette(int size)
    {
        var px = new Color32[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r, dy = (y + 0.5f - r) / r;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f;
                float a = Mathf.Clamp01((d - 0.35f) / 0.65f);
                a *= a;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, size, size, Vector4.zero, false);
    }

    // soft radial glow, brightest in the middle (used for the flickering lantern light on the menu)
    static Sprite MakeGlow(int size)
    {
        var px = new Color32[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r, dy = (y + 0.5f - r) / r;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = (1f - d) * (1f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, size, size, Vector4.zero, false);
    }

    // horizontal gradient: opaque on the left edge, fading to nothing on the right (title screen shade)
    static Sprite MakeSideFade()
    {
        const int W = 128, H = 4;
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W;
                float a = Mathf.Pow(1f - u, 1.6f);
                px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, W, H, Vector4.zero, false);
    }

    // rounded rectangle, 9-sliced so it stretches to any size
    static Sprite Rounded(int r, bool outline, float w)
    {
        string key = (outline ? "o" : "f") + r + "_" + w;
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;
        int size = r * 2 + 2;
        var px = new Color32[size * size];
        float half = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px0 = Mathf.Abs(x + 0.5f - half) - (half - r);
                float py0 = Mathf.Abs(y + 0.5f - half) - (half - r);
                float d = new Vector2(Mathf.Max(px0, 0f), Mathf.Max(py0, 0f)).magnitude + Mathf.Min(Mathf.Max(px0, py0), 0f) - r;
                float a = Mathf.Clamp01(0.5f - d);
                if (outline) a *= Mathf.Clamp01(d + w + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        s = Finish(px, size, size, new Vector4(r, r, r, r), true);
        cache[key] = s;
        return s;
    }

    // ------------------------------------------------------------ icons (drawn with distance functions)
    const float PX = 64f;   // 128px icon spans -1..1
    static float Cov(float d, float w) { return Mathf.Clamp01((w - d) * PX + 0.5f); }
    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.00001f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }
    static float Line(Vector2 p, float w, params Vector2[] pts)
    {
        float d = 1e9f;
        for (int i = 0; i < pts.Length - 1; i++) d = Mathf.Min(d, Seg(p, pts[i], pts[i + 1]));
        return Cov(d, w);
    }
    static float RingC(Vector2 p, float r, float w) { return Cov(Mathf.Abs(p.magnitude - r), w); }
    static float DiscC(Vector2 p, float r) { return Cov(p.magnitude - r, 0f); }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    public static Sprite Icon(string id)
    {
        string key = "i_" + id;
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;
        Func<Vector2, float> f;
        switch (id)
        {
            case "interact": f = IcoInteract; break;
            case "lantern": f = IcoLantern; break;
            case "run": f = IcoRun; break;
            case "journal": f = IcoJournal; break;
            case "pause": f = IcoPause; break;
            default: f = q => 0f; break;
        }
        const int S = 128;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                var pt = new Vector2((x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(pt)) * 255f));
            }
        s = Finish(px, S, S, Vector4.zero, false);
        cache[key] = s;
        return s;
    }

    static float IcoInteract(Vector2 p)
    {
        float a = Mathf.Max(RingC(p, 0.5f, 0.07f), DiscC(p, 0.15f));
        a = Mathf.Max(a, Line(p, 0.06f, V(0f, 0.68f), V(0f, 0.92f)));
        a = Mathf.Max(a, Line(p, 0.06f, V(0f, -0.68f), V(0f, -0.92f)));
        a = Mathf.Max(a, Line(p, 0.06f, V(0.68f, 0f), V(0.92f, 0f)));
        a = Mathf.Max(a, Line(p, 0.06f, V(-0.68f, 0f), V(-0.92f, 0f)));
        return a;
    }
    static float IcoLantern(Vector2 p)
    {
        float a = Line(p, 0.05f, V(-0.22f, 0.55f), V(-0.17f, 0.82f), V(0.17f, 0.82f), V(0.22f, 0.55f));
        a = Mathf.Max(a, Line(p, 0.07f, V(-0.36f, 0.55f), V(0.36f, 0.55f)));
        a = Mathf.Max(a, Line(p, 0.07f, V(-0.36f, -0.6f), V(0.36f, -0.6f)));
        a = Mathf.Max(a, Line(p, 0.05f, V(-0.3f, 0.55f), V(-0.3f, -0.6f)));
        a = Mathf.Max(a, Line(p, 0.05f, V(0.3f, 0.55f), V(0.3f, -0.6f)));
        a = Mathf.Max(a, DiscC(p - V(0f, -0.02f), 0.15f));
        a = Mathf.Max(a, Line(p, 0.05f, V(0f, 0.12f), V(0f, 0.3f)));
        return a;
    }
    static float IcoRun(Vector2 p)
    {
        return Mathf.Max(Line(p, 0.09f, V(-0.55f, 0.5f), V(-0.1f, 0f), V(-0.55f, -0.5f)),
                         Line(p, 0.09f, V(0f, 0.5f), V(0.45f, 0f), V(0f, -0.5f)));
    }
    static float IcoJournal(Vector2 p)
    {
        float a = Line(p, 0.05f, V(-0.5f, -0.7f), V(0.5f, -0.7f), V(0.5f, 0.7f), V(-0.5f, 0.7f), V(-0.5f, -0.7f));
        a = Mathf.Max(a, Line(p, 0.05f, V(-0.25f, -0.7f), V(-0.25f, 0.7f)));
        a = Mathf.Max(a, Line(p, 0.04f, V(-0.05f, 0.35f), V(0.32f, 0.35f)));
        a = Mathf.Max(a, Line(p, 0.04f, V(-0.05f, 0.1f), V(0.32f, 0.1f)));
        a = Mathf.Max(a, Line(p, 0.04f, V(-0.05f, -0.15f), V(0.2f, -0.15f)));
        return a;
    }
    static float IcoPause(Vector2 p)
    {
        return Mathf.Max(Line(p, 0.1f, V(-0.22f, -0.38f), V(-0.22f, 0.38f)), Line(p, 0.1f, V(0.22f, -0.38f), V(0.22f, 0.38f)));
    }

    // ------------------------------------------------------------ widget builders
    public static RectTransform RT(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor; rt.anchorMax = anchor;
        rt.pivot = Mid;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite s, Color c, bool sliced = false, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s; img.color = c; img.raycastTarget = raycast;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    // Which font a piece of text gets when the caller does not pass a role. HUD text is built in TouchControls
    // under these object names, so captions, subtitles and toasts get their fonts without editing that file.
    static FontRole DefaultRole(string name, bool bold)
    {
        switch (name)
        {
            case "Title": case "CapBig": return FontRole.Title;
            case "CapSmall": case "Subtitle": case "Objective": case "Kicker": case "Sub": case "Tip": return FontRole.Italic;
            default: return bold ? FontRole.UiBold : FontRole.Ui;
        }
    }

    // sets the font for a role and scales the size so the different faces look evenly sized
    public static void SetRole(Text t, FontRole role, int baseSize)
    {
        t.font = Fonts.Get(role);
        t.fontSize = Mathf.RoundToInt(baseSize * Fonts.Scale(role));
    }

    public static Text Txt(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, bool bold = true, bool wrap = false, FontRole? role = null)
    {
        var rt = RT(name, parent, anchor, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.alignment = align; t.color = Bone; t.text = text;
        t.raycastTarget = false; t.supportRichText = true;
        t.fontStyle = FontStyle.Normal;   // weight comes from the font itself, never faux-bold
        SetRole(t, role ?? DefaultRole(name, bold), size);
        t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
        sh.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    public static RectTransform Panel(Transform parent, string name, Vector2 size)
    {
        var rt = RT(name, parent, Mid, Vector2.zero, size);
        Img(rt, RRect(10), PanelCol, true, true);
        var line = Stretch("Outline", rt);
        Img(line, RRectOutline(10, 2f), new Color(Accent.r, Accent.g, Accent.b, 0.30f), true);
        return rt;
    }

    // framed button (settings / pause / results)
    public static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, bool primary, Action onClick, int fontSize = 40)
    {
        var rt = RT(label + "Btn", parent, anchor, pos, size);
        Color bg = primary ? new Color(Accent.r * 0.55f, Accent.g * 0.55f, Accent.b * 0.55f, 0.95f) : new Color(0.07f, 0.10f, 0.12f, 0.95f);
        var img = Img(rt, RRect(8), bg, true, true);
        var line = Stretch("Outline", rt);
        Img(line, RRectOutline(8, 2f), primary ? new Color(Accent.r, Accent.g, Accent.b, 0.8f) : new Color(1f, 1f, 1f, 0.14f), true);
        var t = Txt(rt, "Label", label, fontSize, TextAnchor.MiddleCenter, Mid, Vector2.zero, size, true, false, FontRole.UiBold);
        t.color = primary ? Color.white : Bone;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.ColorTint;
        var cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f); cb.fadeDuration = 0.05f;
        b.colors = cb;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    // text-only menu entry for the title screen. The label itself dims when pressed.
    // align = where the text sits in its box, rule = thin line under it, role = which font.
    public static Button LinkBtn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, int fontSize = 46, TextAnchor align = TextAnchor.MiddleCenter, bool rule = true, FontRole role = FontRole.Italic)
    {
        var rt = RT(label + "Link", parent, anchor, pos, size);
        Img(rt, White, new Color(1f, 1f, 1f, 0.003f), false, true);
        var t = Txt(rt, "Label", label, fontSize, align, Mid, Vector2.zero, size, false, false, role);
        t.color = Bone;
        if (rule)
        {
            var r = RT("Rule", rt, Mid, new Vector2(0f, -size.y * 0.42f), new Vector2(size.x * 0.38f, 2f));
            Img(r, White, new Color(Accent.r, Accent.g, Accent.b, 0.35f));
        }
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        b.transition = Selectable.Transition.ColorTint;
        var cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(1f, 1f, 1f, 0.5f); cb.fadeDuration = 0.05f;
        b.colors = cb;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    public static Slider Sld(Transform parent, Vector2 pos, float width, float min, float max, float val, Action<float> onChange)
    {
        var rt = RT("Slider", parent, Mid, pos, new Vector2(width, 60f));
        Img(rt, White, new Color(1f, 1f, 1f, 0.003f), false, true);   // invisible, makes the whole row tappable
        var track = RT("Track", rt, Mid, Vector2.zero, new Vector2(width, 12f));
        Img(track, RRect(6), new Color(1f, 1f, 1f, 0.14f), true);
        var fillArea = RT("FillArea", rt, Mid, Vector2.zero, new Vector2(width - 36f, 12f));
        var fill = RT("Fill", fillArea, Mid, Vector2.zero, new Vector2(0f, 12f));
        fill.anchorMin = new Vector2(0f, 0f); fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
        Img(fill, RRect(6), Accent, true);
        var handleArea = RT("HandleArea", rt, Mid, Vector2.zero, new Vector2(width - 36f, 60f));
        var handle = RT("Handle", handleArea, Mid, Vector2.zero, new Vector2(38f, 38f));
        handle.anchorMin = new Vector2(0f, 0.5f); handle.anchorMax = new Vector2(0f, 0.5f);
        var hImg = Img(handle, Disc, Bone, false, true);
        var s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hImg;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = min; s.maxValue = max; s.value = val;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        if (onChange != null) s.onValueChanged.AddListener(v => onChange(v));
        return s;
    }

    // round touch button: dark disc, bright rim, icon
    public static void BuildPad(RectTransform root, string id, bool raycast, out Image fill, out Image rim, out Image icon)
    {
        fill = Img(Stretch("Fill", root), Disc, new Color(0f, 0f, 0f, 0.42f), false, raycast);
        rim = Img(Stretch("Rim", root), Ring, new Color(1f, 1f, 1f, 0.7f));
        var ic = Stretch("Icon", root);
        ic.anchorMin = new Vector2(0.2f, 0.2f); ic.anchorMax = new Vector2(0.8f, 0.8f);
        icon = Img(ic, Icon(id), new Color(1f, 1f, 1f, 0.9f));
    }
}
