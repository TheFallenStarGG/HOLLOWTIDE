using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Title screen, pause menu, settings, touch-layout editor, journal, note reader and the end screen.
// The title is deliberately plain: no framed panel, just the name set in old printed type on the left,
// over the fog and a dark side fade, like a book cover.
public class MenuSystem : MonoBehaviour
{
    public enum Page { None, Main, Pause, Settings, Layout, Journal, Reader, Results }

    public static MenuSystem I;
    public Canvas canvas;
    public Page Current { get { return page; } }

    RectTransform root;
    readonly Dictionary<Page, GameObject> pages = new Dictionary<Page, GameObject>();
    Page page = Page.None, settingsReturn = Page.Pause, journalReturn = Page.None, readerReturn = Page.None;
    GameObject loading;
    Text loadingTxt, resultsTitle, resultsBody, readerTitle, readerBody;
    RectTransform journalDyn;
    Text objectiveTxt, itemsTxt;
    Text qualityLbl, grainLbl, hintsLbl, fpsLbl;
    readonly Dictionary<string, Text> sliderLbl = new Dictionary<string, Text>();
    GameSettings.Slot selected;
    Slider scaleSlider;
    Image glow;
    float glowT;
    CanvasGroup mainGroup;
    Text titleTxt;
    float mainT;

    public static MenuSystem Create(Transform parent)
    {
        var go = new GameObject("MenuSystem");
        go.transform.SetParent(parent, false);
        var m = go.AddComponent<MenuSystem>();
        I = m;
        m.Build();
        return m;
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = GetComponent<RectTransform>();

        BuildMain(); BuildPause(); BuildSettings(); BuildLayout(); BuildJournal(); BuildReader(); BuildResults(); BuildLoading();
        foreach (var kv in pages) kv.Value.SetActive(false);
    }

    GameObject NewPage(Page p)
    {
        var rt = UiKit.Stretch(p.ToString(), root);
        pages[p] = rt.gameObject;
        return rt.gameObject;
    }

    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    // ------------------------------------------------------------ main (title)
    // Everything hangs off a 110px left margin. Anchors are the left edge, so a box of width W is centred at 110 + W/2.
    void BuildMain()
    {
        var pg = NewPage(Page.Main).transform;
        mainGroup = pg.gameObject.AddComponent<CanvasGroup>();

        UiKit.Img(UiKit.Stretch("Vig", pg), UiKit.Vignette, new Color(0f, 0f, 0f, 0.85f));
        var side = UiKit.Stretch("SideShade", pg);
        side.anchorMax = new Vector2(0.62f, 1f);
        UiKit.Img(side, UiKit.SideFade, new Color(0f, 0f, 0f, 0.78f));
        var g = UiKit.RT("Glow", pg, new Vector2(0f, 0.5f), new Vector2(560f, 60f), new Vector2(1300f, 800f));
        glow = UiKit.Img(g, UiKit.Glow, new Color(0.25f, 0.55f, 0.55f, 0.10f));

        var L = new Vector2(0f, 0.5f);
        titleTxt = UiKit.Txt(pg, "TitleMain", "Hollowtide", 172, TextAnchor.MiddleLeft, L, new Vector2(660f, 140f), new Vector2(1100f, 220f), false, false, FontRole.Title);
        titleTxt.color = UiKit.Bone;
        var tsh = titleTxt.GetComponent<Shadow>();
        tsh.effectDistance = new Vector2(4f, -4f);
        tsh.effectColor = new Color(0f, 0f, 0f, 0.85f);

        var sub = UiKit.Txt(pg, "Sub", "Gull's End Light", 44, TextAnchor.MiddleLeft, L, new Vector2(666f, 24f), new Vector2(1100f, 60f), false, false, FontRole.Italic);
        sub.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.6f);

        var menuSize = new Vector2(520f, 84f);
        UiKit.LinkBtn(pg, "Begin", L, new Vector2(370f, -110f), menuSize, () => GameManager.I.StartGame(), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);
        UiKit.LinkBtn(pg, "Settings", L, new Vector2(370f, -200f), menuSize, () => { settingsReturn = Page.Main; Show(Page.Settings); }, 56, TextAnchor.MiddleLeft, false, FontRole.Italic);
        UiKit.LinkBtn(pg, "Quit", L, new Vector2(370f, -290f), menuSize, () => Application.Quit(), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);

        var hint = UiKit.Txt(pg, "Hint", "Headphones recommended. Best played in the dark.", 24, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(610f, 60f), new Vector2(1000f, 36f), false, false, FontRole.Ui);
        hint.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.45f);

        var ver = UiKit.Txt(pg, "Version", "v" + Application.version, 22, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-260f, 60f), new Vector2(300f, 36f), false, false, FontRole.Ui);
        ver.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.35f);
    }

    // ------------------------------------------------------------ pause
    void BuildPause()
    {
        var pg = NewPage(Page.Pause).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.62f), false, true);
        var p = UiKit.Panel(pg, "Panel", new Vector2(640f, 860f));
        var title = UiKit.Txt(p, "Title", "PAUSED", 60, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 340f), new Vector2(560f, 80f));
        title.color = UiKit.Accent;
        UiKit.Btn(p, "RESUME", Mid, new Vector2(0f, 210f), new Vector2(480f, 96f), true, () => Show(Page.None));
        UiKit.Btn(p, "JOURNAL", Mid, new Vector2(0f, 100f), new Vector2(480f, 96f), false, () => { journalReturn = Page.Pause; Show(Page.Journal); });
        UiKit.Btn(p, "SETTINGS", Mid, new Vector2(0f, -10f), new Vector2(480f, 96f), false, () => { settingsReturn = Page.Pause; Show(Page.Settings); });
        UiKit.Btn(p, "RESTART", Mid, new Vector2(0f, -120f), new Vector2(480f, 96f), false, () => { Show(Page.None); GameManager.I.RestartLevel(); });
        UiKit.Btn(p, "MAIN MENU", Mid, new Vector2(0f, -230f), new Vector2(480f, 96f), false, () => GameManager.I.ToTitle());
        var tip = UiKit.Txt(p, "Tip", "The island does not wait.", 26, TextAnchor.MiddleCenter, Mid, new Vector2(0f, -350f), new Vector2(560f, 40f), false);
        tip.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.45f);
    }

    // ------------------------------------------------------------ settings
    void AddSlider(Transform p, string key, string label, float x, float y, float min, float max, float val, System.Func<float, string> fmt, System.Action<float> set)
    {
        var l = UiKit.Txt(p, key + "Lbl", label, 30, TextAnchor.MiddleLeft, Mid, new Vector2(x, y + 48f), new Vector2(620f, 44f));
        sliderLbl[key] = l;
        l.text = label + "     " + fmt(val);
        UiKit.Sld(p, new Vector2(x, y), 620f, min, max, val, v => { set(v); l.text = label + "     " + fmt(v); });
    }

    void BuildSettings()
    {
        var pg = NewPage(Page.Settings).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.75f), false, true);
        var p = UiKit.Panel(pg, "Panel", new Vector2(1560f, 980f));
        var title = UiKit.Txt(p, "Title", "SETTINGS", 60, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 410f), new Vector2(800f, 80f));
        title.color = UiKit.Accent;

        AddSlider(p, "sens", "LOOK SPEED", -400f, 250f, 0.3f, 2f, GameSettings.Sensitivity, v => v.ToString("0.00"), v => GameSettings.Sensitivity = v);
        AddSlider(p, "bright", "BRIGHTNESS", -400f, 100f, 0.6f, 1.8f, GameSettings.Brightness, v => v.ToString("0.00"), v => GameSettings.Brightness = v);
        AddSlider(p, "vol", "VOLUME", -400f, -50f, 0f, 1f, GameSettings.Volume, v => Mathf.RoundToInt(v * 100f) + "%", v => { GameSettings.Volume = v; AudioListener.volume = v; });
        AddSlider(p, "opac", "BUTTON OPACITY", -400f, -200f, 0.3f, 1f, GameSettings.Opacity, v => Mathf.RoundToInt(v * 100f) + "%", v => GameSettings.Opacity = v);

        var q = UiKit.Btn(p, "", Mid, new Vector2(400f, 290f), new Vector2(560f, 80f), false, () => { GameSettings.Quality = (GameSettings.Quality + 1) % 3; GameSettings.Apply(); GameManager.I.ApplyQuality(); RefreshSettings(); }, 32);
        qualityLbl = q.GetComponentInChildren<Text>();
        var g = UiKit.Btn(p, "", Mid, new Vector2(400f, 195f), new Vector2(560f, 80f), false, () => { GameSettings.Grain = !GameSettings.Grain; RefreshSettings(); }, 32);
        grainLbl = g.GetComponentInChildren<Text>();
        var h = UiKit.Btn(p, "", Mid, new Vector2(400f, 100f), new Vector2(560f, 80f), false, () => { GameSettings.Hints = !GameSettings.Hints; RefreshSettings(); }, 32);
        hintsLbl = h.GetComponentInChildren<Text>();
        var f = UiKit.Btn(p, "", Mid, new Vector2(400f, 5f), new Vector2(560f, 80f), false, () => { GameSettings.ShowFps = !GameSettings.ShowFps; RefreshSettings(); }, 32);
        fpsLbl = f.GetComponentInChildren<Text>();
        UiKit.Btn(p, "EDIT BUTTON LAYOUT", Mid, new Vector2(400f, -90f), new Vector2(560f, 80f), false, () => Show(Page.Layout), 32);
        UiKit.Btn(p, "RESET BUTTON LAYOUT", Mid, new Vector2(400f, -185f), new Vector2(560f, 80f), false, () => { GameSettings.ResetLayout(); TouchControls.I.ApplyLayout(); }, 32);
        UiKit.Btn(p, "BACK", Mid, new Vector2(0f, -400f), new Vector2(420f, 90f), true, () => Back());
        RefreshSettings();
    }

    void RefreshSettings()
    {
        qualityLbl.text = "GRAPHICS:  " + GameSettings.QualityName;
        grainLbl.text = "FILM GRAIN:  " + (GameSettings.Grain ? "ON" : "OFF");
        hintsLbl.text = "HINTS:  " + (GameSettings.Hints ? "ON" : "OFF");
        fpsLbl.text = "SHOW FPS:  " + (GameSettings.ShowFps ? "ON" : "OFF");
    }

    // ------------------------------------------------------------ layout editor
    readonly Dictionary<string, RectTransform> proxies = new Dictionary<string, RectTransform>();

    void BuildLayout()
    {
        var pg = NewPage(Page.Layout).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.7f));
        UiKit.Txt(pg, "Help", "DRAG A BUTTON TO MOVE IT.  TAP ONE TO RESIZE IT.", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1500f, 60f), false);
        foreach (var s in GameSettings.Slots)
        {
            var rt = UiKit.RT("Proxy_" + s.Id, pg, GameSettings.AnchorVec(s.Anchor), s.Pos, Vector2.one * s.Size * s.Scale);
            Image fill, rim, icon;
            if (s.Id == "joy")
            {
                UiKit.Img(rt, UiKit.Ring, new Color(1f, 1f, 1f, 0.5f), false, true);
                var k = UiKit.RT("Knob", rt, Mid, Vector2.zero, rt.sizeDelta * 0.4f);
                UiKit.Img(k, UiKit.Disc, new Color(1f, 1f, 1f, 0.35f));
            }
            else
            {
                UiKit.BuildPad(rt, s.Id, true, out fill, out rim, out icon);
            }
            var lbl = UiKit.Txt(rt, "Lbl", s.Name, 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, -22f), new Vector2(240f, 30f), false);
            var d = rt.gameObject.AddComponent<LayoutDragProxy>();
            d.Slot = s; d.Menu = this;
            proxies[s.Id] = rt;
        }
        var bar = UiKit.RT("Bar", pg, new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(700f, 90f));
        UiKit.Img(bar, UiKit.RRect(10), new Color(0f, 0f, 0f, 0.7f), true, true);
        scaleSlider = UiKit.Sld(bar, new Vector2(0f, -4f), 600f, 0.6f, 1.6f, 1f, v =>
        {
            if (selected == null) return;
            selected.Scale = v;
            proxies[selected.Id].sizeDelta = Vector2.one * selected.Size * v;
        });
        UiKit.Btn(pg, "DONE", new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(360f, 80f), true, () => { GameSettings.Save(); TouchControls.I.ApplyLayout(); Show(Page.Settings); }, 36);
        UiKit.Btn(pg, "RESET", new Vector2(0.5f, 0f), new Vector2(420f, 90f), new Vector2(260f, 80f), false, () =>
        {
            GameSettings.ResetLayout();
            foreach (var s in GameSettings.Slots) { proxies[s.Id].anchoredPosition = s.Pos; proxies[s.Id].sizeDelta = Vector2.one * s.Size; }
            if (scaleSlider != null) scaleSlider.value = 1f;
        }, 32);
    }

    public void Select(GameSettings.Slot s)
    {
        selected = s;
        if (scaleSlider != null) scaleSlider.SetValueWithoutNotify(s.Scale);
    }

    // ------------------------------------------------------------ journal
    void BuildJournal()
    {
        var pg = NewPage(Page.Journal).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.75f), false, true);
        var p = UiKit.Panel(pg, "Panel", new Vector2(1560f, 980f));
        var title = UiKit.Txt(p, "Title", "JOURNAL", 60, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 410f), new Vector2(800f, 80f));
        title.color = UiKit.Accent;
        objectiveTxt = UiKit.Txt(p, "Obj", "", 32, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 330f), new Vector2(1400f, 50f), false);
        itemsTxt = UiKit.Txt(p, "Items", "", 28, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 280f), new Vector2(1400f, 50f), false);
        itemsTxt.color = new Color(UiKit.Ember.r, UiKit.Ember.g, UiKit.Ember.b, 0.95f);
        journalDyn = UiKit.RT("Notes", p, Mid, Vector2.zero, new Vector2(1500f, 600f));
        UiKit.Btn(p, "BACK", Mid, new Vector2(0f, -410f), new Vector2(420f, 90f), true, () => Back());
    }

    void RefreshJournal()
    {
        for (int i = journalDyn.childCount - 1; i >= 0; i--) Destroy(journalDyn.GetChild(i).gameObject);
        var gm = GameManager.I;
        objectiveTxt.text = gm.ObjectiveText();
        itemsTxt.text = gm.ItemsText();
        var ids = Story.Order;
        for (int i = 0; i < ids.Count; i++)
        {
            int col = i % 2, row = i / 2;
            var pos = new Vector2(col == 0 ? -385f : 385f, 240f - row * 92f);
            var n = Story.Get(ids[i]);
            bool found = gm.HasNote(ids[i]);
            var b = UiKit.Btn(journalDyn, found ? n.Title : "- - - - - -", Mid, pos, new Vector2(740f, 78f), false, found ? (System.Action)(() => ShowReader(n, Page.Journal)) : null, 28);
            b.interactable = found;
        }
    }

    // ------------------------------------------------------------ reader
    void BuildReader()
    {
        var pg = NewPage(Page.Reader).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.72f), false, true);
        var p = UiKit.Panel(pg, "Panel", new Vector2(1300f, 900f));
        readerTitle = UiKit.Txt(p, "Title", "", 50, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 360f), new Vector2(1100f, 80f));
        readerTitle.color = UiKit.Accent;
        readerBody = UiKit.Txt(p, "Body", "", 36, TextAnchor.UpperLeft, Mid, new Vector2(0f, 20f), new Vector2(1100f, 600f), false, true);
        readerBody.color = new Color(0.9f, 0.88f, 0.8f, 1f);
        UiKit.Btn(p, "CLOSE", Mid, new Vector2(0f, -370f), new Vector2(400f, 86f), true, () => Back());
    }

    // The body of each note is set in the kind of writing it is: typed, handwritten, printed, a child's crayon.
    static FontRole NoteRole(string id)
    {
        switch (id)
        {
            case "notice": case "sign": return FontRole.Title;        // printed notices
            case "hymn": return FontRole.Italic;                      // printed verse
            case "gatelog": case "tide": case "mantle": case "boatlog": return FontRole.Typewriter;
            case "diary": case "bell": case "base": case "last": return FontRole.Hand;
            case "drawing": return FontRole.Child;
            default: return FontRole.Typewriter;
        }
    }

    public void ShowReader(NoteData n, Page returnTo)
    {
        readerReturn = returnTo;
        readerTitle.text = n.Title;
        UiKit.SetRole(readerBody, NoteRole(n.Id), 36);
        readerBody.text = n.Body;
        Show(Page.Reader);
    }

    // ------------------------------------------------------------ results
    void BuildResults()
    {
        var pg = NewPage(Page.Results).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.8f), false, true);
        var p = UiKit.Panel(pg, "Panel", new Vector2(1100f, 800f));
        var kicker = UiKit.Txt(p, "Kicker", "GULL'S END", 34, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 310f), new Vector2(900f, 50f), false);
        kicker.color = UiKit.Accent;
        resultsTitle = UiKit.Txt(p, "Title", "", 72, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 220f), new Vector2(1000f, 100f), false);
        resultsBody = UiKit.Txt(p, "Body", "", 34, TextAnchor.UpperCenter, Mid, new Vector2(0f, 30f), new Vector2(900f, 340f), false, true);
        UiKit.Btn(p, "PLAY AGAIN", Mid, new Vector2(0f, -230f), new Vector2(520f, 92f), true, () => { Show(Page.None); GameManager.I.RestartLevel(); });
        UiKit.Btn(p, "MAIN MENU", Mid, new Vector2(0f, -340f), new Vector2(520f, 92f), false, () => GameManager.I.ToTitle());
    }

    public void ShowResults(string title, string body)
    {
        resultsTitle.text = title; resultsBody.text = body;
        Show(Page.Results);
    }

    // ------------------------------------------------------------ loading
    void BuildLoading()
    {
        var rt = UiKit.Stretch("Loading", root);
        loading = rt.gameObject;
        UiKit.Img(rt, UiKit.White, new Color(0f, 0f, 0f, 1f), false, true);
        var t = UiKit.Txt(rt, "T", "Hollowtide", 96, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 40f), new Vector2(1600f, 140f), false, false, FontRole.Title);
        t.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.85f);
        loadingTxt = UiKit.Txt(rt, "S", "", 34, TextAnchor.MiddleCenter, Mid, new Vector2(0f, -60f), new Vector2(1200f, 50f), false, false, FontRole.Italic);
        loadingTxt.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.8f);
    }

    public void SetLoading(bool on, string status)
    {
        loading.SetActive(on);
        if (status != null) loadingTxt.text = status;
    }

    // ------------------------------------------------------------ navigation
    public void Show(Page p)
    {
        Page old = page;
        foreach (var kv in pages) kv.Value.SetActive(false);
        page = p;
        if (p == Page.Main) { mainT = 0f; mainGroup.alpha = 0f; }
        if (p != Page.None) pages[p].SetActive(true);
        if (p == Page.Journal) RefreshJournal();
        if (p == Page.Settings) RefreshSettings();
        if (p == Page.Layout) { selected = null; foreach (var s in GameSettings.Slots) { proxies[s.Id].anchoredPosition = s.Pos; proxies[s.Id].sizeDelta = Vector2.one * s.Size * s.Scale; } }
        bool menuOpen = p != Page.None;
        if (GameManager.I != null) GameManager.I.SetMenuOpen(menuOpen, p);
        if (old == Page.Settings && p != Page.Layout) GameSettings.Save();
    }

    public void Back()
    {
        switch (page)
        {
            case Page.Pause: Show(Page.None); break;
            case Page.Settings: Show(settingsReturn); break;
            case Page.Layout: Show(Page.Settings); break;
            case Page.Journal: Show(journalReturn); break;
            case Page.Reader: Show(readerReturn); break;
        }
    }

    void Update()
    {
        if (page == Page.Main)
        {
            glowT += Time.unscaledDeltaTime;
            mainT += Time.unscaledDeltaTime;
            // the whole title block fades in slowly after the screen comes up from black
            mainGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((mainT - 0.6f) / 1.8f));
            if (glow != null)
            {
                float f = 0.08f + 0.04f * Mathf.PerlinNoise(glowT * 1.3f, 4f) + 0.02f * Mathf.Sin(glowT * 0.7f);
                glow.color = new Color(0.25f, 0.55f, 0.55f, f);
            }
            if (titleTxt != null)
            {
                // faint lamplight wobble on the title
                float fl = 0.93f + 0.07f * Mathf.PerlinNoise(glowT * 2.1f, 9f);
                titleTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, fl);
            }
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            var gm = GameManager.I;
            if (gm == null) return;
            if (page == Page.None && gm.Playing) Show(Page.Pause);
            else if (page == Page.Main) { }
            else Back();
        }
    }
}

public class LayoutDragProxy : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public GameSettings.Slot Slot;
    public MenuSystem Menu;
    public void OnPointerDown(PointerEventData e) { Menu.Select(Slot); }
    public void OnDrag(PointerEventData e)
    {
        Slot.Pos += e.delta / Menu.canvas.scaleFactor;
        ((RectTransform)transform).anchoredPosition = Slot.Pos;
    }
}
