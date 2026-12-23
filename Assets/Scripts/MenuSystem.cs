using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuSystem : MonoBehaviour
{
    public enum Page { None, Main, Pause, Settings, Layout, Journal, Reader, Results, Credits, Notice }

    public static MenuSystem I;
    public Canvas canvas;
    public Page Current { get { return page; } }

    RectTransform root;
    readonly Dictionary<Page, GameObject> pages = new Dictionary<Page, GameObject>();
    Page page = Page.None, origin = Page.None, bookPage = Page.Pause, readerReturn = Page.None;
    bool readerFromBook;
    GameObject loading;
    Text loadingTxt, resultsTitle, resultsBody;
    Button shareBtn;
    string shareText = "";
    float shareResetAt;
    BookView book;
    RectTransform noteHolder;
    CanvasGroup noteGroup;
    Image readerDim;
    Text readerHint;
    NoteStyle noteStyle;
    Vector2 readerFrom;
    float readerT, readerFit = 1f;
    GameSettings.Slot selected;
    Slider scaleSlider;
    float glowT;
    CanvasGroup mainGroup;
    Text titleTxt;
    float mainT;
    int shownFrame = -1;
    Button continueBtn, beginBtn, settingsBtn, creditsBtn, quitBtn;
    Page noticeReturn = Page.Main;
    Text noticeBtnTxt;
    float newGameArmedUntil;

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

        BuildMain();
        BuildLayout();
        BuildResults();
        BuildCredits();
        BuildNotice();
        if (PlatformInfo.IsPc) StylePcButtons(transform);
        BuildBook();
        BuildReader();
        BuildLoading();
        foreach (var kv in pages) kv.Value.SetActive(false);
    }

    static void StylePcButtons(Transform under)
    {
        var dim = new Color(0.82f, 0.82f, 0.82f, 1f);
        foreach (var b in under.GetComponentsInChildren<Button>(true))
        {
            var cb = b.colors;
            cb.normalColor = dim;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            b.colors = cb;
        }
    }

    GameObject NewPage(Page p)
    {
        var rt = UiKit.Stretch(p.ToString(), root);
        pages[p] = rt.gameObject;
        return rt.gameObject;
    }

    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    static float EaseOutCubic(float t)
    {
        float k = 1f - t;
        return 1f - k * k * k;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float k = t - 1f;
        return 1f + c3 * k * k * k + c1 * k * k;
    }

    void BuildMain()
    {
        var pg = NewPage(Page.Main).transform;
        mainGroup = pg.gameObject.AddComponent<CanvasGroup>();

        UiKit.Img(UiKit.Stretch("Vig", pg), UiKit.Vignette, new Color(0f, 0f, 0f, 0.85f));
        var side = UiKit.Stretch("SideShade", pg);
        side.anchorMax = new Vector2(0.62f, 1f);
        UiKit.Img(side, UiKit.SideFade, new Color(0f, 0f, 0f, 0.78f));

        var L = new Vector2(0f, 0.5f);
        titleTxt = UiKit.Txt(pg, "TitleMain", "Hollowtide", 172, TextAnchor.MiddleLeft, L, new Vector2(660f, 140f), new Vector2(1100f, 220f), false, false, FontRole.Title);
        titleTxt.color = UiKit.Bone;
        var tsh = titleTxt.GetComponent<Shadow>();
        tsh.effectDistance = new Vector2(4f, -4f);
        tsh.effectColor = new Color(0f, 0f, 0f, 0.85f);

        var sub = UiKit.Txt(pg, "Sub", "Gull's End Light", 44, TextAnchor.MiddleLeft, L, new Vector2(666f, 24f), new Vector2(1100f, 60f), false, false, FontRole.Italic);
        sub.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.6f);

        var demo = UiKit.Txt(pg, "Demo", "DEMO  -  A LIMITED PORTION OF THE FULL GAME", 30, TextAnchor.MiddleLeft, L, new Vector2(666f, 285f), new Vector2(1100f, 44f), false, false, FontRole.Ui);
        demo.color = UiKit.Ember;

        var menuSize = new Vector2(520f, 84f);
        continueBtn = UiKit.LinkBtn(pg, "Continue", L, new Vector2(370f, -110f), menuSize, () => GameManager.I.ContinueGame(), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);
        beginBtn = UiKit.LinkBtn(pg, "Begin", L, new Vector2(370f, -110f), menuSize, () => OnBeginPressed(), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);
        settingsBtn = UiKit.LinkBtn(pg, "Settings", L, new Vector2(370f, -200f), menuSize, () => Show(Page.Settings), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);
        creditsBtn = UiKit.LinkBtn(pg, "Credits", L, new Vector2(370f, -270f), menuSize, () => Show(Page.Credits), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);
        quitBtn = UiKit.LinkBtn(pg, "Quit", L, new Vector2(370f, -290f), menuSize, () => Application.Quit(), 56, TextAnchor.MiddleLeft, false, FontRole.Italic);

        var hint = UiKit.Txt(pg, "Hint", "Headphones recommended. Best played in the dark.", 24, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(610f, 60f), new Vector2(1000f, 36f), false, false, FontRole.Ui);
        hint.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.45f);

        var ver = UiKit.Txt(pg, "Version", "DEMO  v" + Application.version, 22, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-260f, 60f), new Vector2(300f, 36f), false, false, FontRole.Ui);
        ver.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.35f);

#if HOLLOWTIDE_DEV
        UiKit.Btn(pg, "DEV: PLAY FINALE", new Vector2(1f, 1f), new Vector2(-300f, -100f), new Vector2(440f, 88f), true, () => GameManager.I.PlayFinaleNow(), 34);
#endif
    }

    Text Line(Transform pg, string name, string text, int size, float y, float height, Color col, FontRole role)
    {
        var t = UiKit.Txt(pg, name, text, size, TextAnchor.MiddleCenter, Mid, new Vector2(0f, y), new Vector2(1500f, height), false, true, role);
        t.color = col;
        return t;
    }

    void BuildCredits()
    {
        var pg = NewPage(Page.Credits).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.95f), false, true);
        var faint = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.7f);
        Line(pg, "Title", "Hollowtide", 96, 390f, 130f, UiKit.Bone, FontRole.Title);
        Line(pg, "Demo", "DEMO  -  A LIMITED PORTION OF THE FULL GAME", 28, 310f, 40f, UiKit.Ember, FontRole.Ui);
        Line(pg, "Studio", "FALLEN STAR STUDIOS", 46, 230f, 60f, UiKit.Accent, FontRole.Ui);
        Line(pg, "By", "Created and developed by The Fallen Star", 40, 165f, 56f, UiKit.Bone, FontRole.Italic);
        Line(pg, "Solo", "Solo developer", 30, 118f, 40f, faint, FontRole.Italic);
        Line(pg, "VoiceHead", "VOICES", 26, 55f, 36f, UiKit.Accent, FontRole.Ui);
        Line(pg, "Voices", "Generated with ElevenLabs (elevenlabs.io)", 28, 17f, 40f, faint, FontRole.Ui);
        Line(pg, "FontHead", "FONTS", 26, -42f, 36f, UiKit.Accent, FontRole.Ui);
        Line(pg, "Fonts", "IM Fell DW Pica, Barlow Condensed, Special Elite, Reenie Beanie, Schoolbell\n(Google Fonts, OFL and Apache 2.0)", 28, -102f, 80f, faint, FontRole.Ui);
        Line(pg, "TexHead", "TEXTURES", 26, -170f, 36f, UiKit.Accent, FontRole.Ui);
        Line(pg, "Tex", "ambientCG (CC0)", 28, -208f, 40f, faint, FontRole.Ui);
        Line(pg, "Thanks", "Made with Unity.  Thank you for playing.", 30, -285f, 44f, UiKit.Bone, FontRole.Italic);
        UiKit.Btn(pg, "CONTENT WARNING", Mid, new Vector2(-280f, -380f), new Vector2(520f, 84f), false, () => ShowNotice(Page.Credits), 32);
        UiKit.Btn(pg, "BACK", Mid, new Vector2(280f, -380f), new Vector2(520f, 84f), true, () => Show(Page.Main), 36);
    }

    void BuildNotice()
    {
        var pg = NewPage(Page.Notice).transform;
        UiKit.Img(UiKit.Stretch("Back", pg), UiKit.White, new Color(0f, 0f, 0f, 1f), false, true);
        Line(pg, "Head", "CONTENT WARNING", 62, 370f, 90f, UiKit.Ember, FontRole.Title);
        Line(pg, "Intro", "Hollowtide is a horror game intended for mature players. It contains:", 32, 290f, 50f, UiKit.Bone, FontRole.Italic);
        Line(pg, "List", "Death, drowning and lives lost at sea\nA missing family, including a child in danger\nBeing watched and followed by unnatural figures\nDarkness, isolation and psychological dread\nA sudden creature attack with a loud scream\nFlickering lights, camera shake and screen distortion", 30, 120f, 270f, UiKit.Bone, FontRole.Ui);
        Line(pg, "Care", "Please take a break if you feel unwell.", 28, -50f, 40f, new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.65f), FontRole.Italic);
        Line(pg, "DemoHead", "THIS IS A DEMO", 40, -140f, 56f, UiKit.Accent, FontRole.Title);
        Line(pg, "DemoBody", "You are playing a limited portion of the full game. The story does not end here, and content may change before the full release.", 28, -215f, 90f, UiKit.Bone, FontRole.Italic);
        var b = UiKit.Btn(pg, "I UNDERSTAND", Mid, new Vector2(0f, -360f), new Vector2(520f, 92f), true, () => Show(noticeReturn), 36);
        noticeBtnTxt = b.GetComponentInChildren<Text>();
    }

    public void ShowNotice(Page returnTo)
    {
        noticeReturn = returnTo;
        if (noticeBtnTxt != null) noticeBtnTxt.text = returnTo == Page.Credits ? "BACK" : "I UNDERSTAND";
        Show(Page.Notice);
    }

    static void SetLinkLabel(Button b, string s)
    {
        if (b == null) return;
        var t = b.GetComponentInChildren<Text>();
        if (t != null) t.text = s;
    }

    static void PlaceLink(Button b, float y)
    {
        ((RectTransform)b.transform).anchoredPosition = new Vector2(370f, y);
    }

    void RefreshMain()
    {
        bool has = SaveSystem.Exists();
        newGameArmedUntil = 0f;
        continueBtn.gameObject.SetActive(has);
        SetLinkLabel(beginBtn, has ? "New Game" : "Begin");
        float y = -60f;
        if (has)
        {
            PlaceLink(continueBtn, y);
            y -= 76f;
        }
        PlaceLink(beginBtn, y);
        y -= 76f;
        PlaceLink(settingsBtn, y);
        y -= 76f;
        PlaceLink(creditsBtn, y);
        y -= 76f;
        PlaceLink(quitBtn, y);
    }

    void OnBeginPressed()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        if (SaveSystem.Exists() && Time.unscaledTime > newGameArmedUntil)
        {
            newGameArmedUntil = Time.unscaledTime + 3.5f;
            SetLinkLabel(beginBtn, "Erase save? Press again");
            return;
        }
        newGameArmedUntil = 0f;
        gm.StartGame();
    }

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

    void BuildBook()
    {
        book = BookView.Create(root, this);
        book.OnResume = () => Show(Page.None);
        book.OnRestart = () => { Show(Page.None); GameManager.I.RestartLevel(); };
        book.OnTitle = () => GameManager.I.ToTitle();
        book.OnEditLayout = () => Show(Page.Layout);
        book.OnResetLayout = () => { GameSettings.ResetLayout(); if (TouchControls.I != null) TouchControls.I.ApplyLayout(); };
        book.OnBack = () => Back();
        book.OnNote = (n, rt) => ShowReaderFrom(n, Page.Journal, rt);
        book.OnChanged = (a, b) =>
        {
            if (a == BookKind.Settings && b != BookKind.Settings) GameSettings.Save();
            bookPage = b == BookKind.Contents ? Page.Pause : (b == BookKind.Settings ? Page.Settings : Page.Journal);
            if (page != Page.Reader && page != Page.Layout && page != Page.None) page = bookPage;
        };
    }

    void BuildReader()
    {
        var pg = NewPage(Page.Reader).transform;
        var dimRt = UiKit.Stretch("Dim", pg);
        readerDim = UiKit.Img(dimRt, UiKit.White, new Color(0f, 0f, 0.01f, 0.8f), false, true);
        var btn = dimRt.gameObject.AddComponent<Button>();
        btn.targetGraphic = readerDim;
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(() => Back());
        noteHolder = UiKit.RT("NoteHolder", pg, Mid, Vector2.zero, Vector2.zero);
        noteGroup = noteHolder.gameObject.AddComponent<CanvasGroup>();
        noteGroup.blocksRaycasts = false;
        noteGroup.interactable = false;
        readerHint = UiKit.Txt(pg, "Hint", "tap to put it down", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(800f, 40f), false, false, FontRole.Italic);
    }

    public void ShowReader(NoteData n, Page returnTo)
    {
        ShowReaderFrom(n, returnTo, null);
    }

    void ShowReaderFrom(NoteData n, Page returnTo, RectTransform src)
    {
        readerReturn = returnTo;
        readerFromBook = returnTo != Page.None && book.IsOpen;
        for (int i = noteHolder.childCount - 1; i >= 0; i--)
        {
            var g = noteHolder.GetChild(i).gameObject;
            g.SetActive(false);
            Destroy(g);
        }
        NoteView.Build(noteHolder, n);
        noteStyle = NoteSkins.StyleOf(n.Id);
        Vector2 start = new Vector2(0f, -240f);
        if (src != null)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, src.position);
            Vector2 lp;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out lp)) start = lp;
        }
        readerFrom = start;
        readerT = 0f;
        readerFit = Mathf.Max(0.3f, Mathf.Min(1f, Mathf.Min(root.rect.height * 0.94f / (noteStyle.Size.y + 30f), root.rect.width * 0.94f / (noteStyle.Size.x + 30f))));
        readerDim.color = readerFromBook ? new Color(0f, 0f, 0.01f, 0.55f) : new Color(0f, 0f, 0.01f, 0.8f);
        ApplyReaderPose(0f);
        if (readerFromBook)
        {
            pages[Page.Reader].SetActive(true);
            page = Page.Reader;
            if (GameManager.I != null) GameManager.I.SetMenuOpen(true, Page.Reader);
        }
        else
        {
            Show(Page.Reader);
        }
        BookAudio.Paper();
    }

    void ApplyReaderPose(float a)
    {
        if (noteStyle == null) return;
        float e = EaseOutBack(a), m = EaseOutCubic(a);
        noteHolder.anchoredPosition = Vector2.LerpUnclamped(readerFrom, Vector2.zero, m);
        float sc = Mathf.LerpUnclamped(0.5f, readerFit, e);
        noteHolder.localScale = new Vector3(sc, sc, 1f);
        float sway = Mathf.Sin(readerT * 1.1f) * 0.35f * a;
        noteHolder.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(noteStyle.Tilt + 16f, noteStyle.Tilt, m) + sway);
        noteGroup.alpha = Mathf.Clamp01(readerT / 0.22f);
        readerHint.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, Mathf.Clamp01((readerT - 0.8f) / 0.6f) * 0.55f);
    }

    void CloseReader()
    {
        if (readerFromBook)
        {
            pages[Page.Reader].SetActive(false);
            page = bookPage;
        }
        else
        {
            Show(Page.None);
        }
    }

    void BuildResults()
    {
        var pg = NewPage(Page.Results).transform;
        UiKit.Img(UiKit.Stretch("Dim", pg), UiKit.White, new Color(0f, 0f, 0.01f, 0.8f), false, true);
        var p = UiKit.Panel(pg, "Panel", new Vector2(1100f, 940f));
        var kicker = UiKit.Txt(p, "Kicker", "THE LIGHT IS LIT", 34, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 420f), new Vector2(900f, 50f), false);
        kicker.color = UiKit.Accent;
        resultsTitle = UiKit.Txt(p, "Title", "", 56, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 310f), new Vector2(980f, 150f), false, true);
        var epilogue = UiKit.Txt(p, "Epilogue", "The beam turns. One by one, the lights in the water go out.\nThey are not cold any more.\nSomebody has to keep the lamp burning.", 28, TextAnchor.UpperCenter, Mid, new Vector2(0f, 165f), new Vector2(980f, 120f), false, true, FontRole.Italic);
        epilogue.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, 0.7f);
        resultsBody = UiKit.Txt(p, "Body", "", 32, TextAnchor.UpperCenter, Mid, new Vector2(0f, -10f), new Vector2(900f, 210f), false, true);
        shareBtn = UiKit.Btn(p, "SHARE", Mid, new Vector2(0f, -255f), new Vector2(520f, 92f), false, () => CopyShare());
        UiKit.Btn(p, "CONTINUE", Mid, new Vector2(0f, -365f), new Vector2(520f, 92f), true, () => GameManager.I.ToTitle());
        var note = UiKit.Txt(p, "DemoNote", "This demo is a limited portion of the full game.", 24, TextAnchor.MiddleCenter, Mid, new Vector2(0f, -440f), new Vector2(980f, 36f), false, false, FontRole.Italic);
        note.color = UiKit.Ember;
    }

    void CopyShare()
    {
        GUIUtility.systemCopyBuffer = shareText;
        SetLinkLabel(shareBtn, "COPIED!");
        shareResetAt = Time.unscaledTime + 2.5f;
    }

    public void ShowResults(string title, string body, string share)
    {
        resultsTitle.text = title;
        resultsBody.text = body;
        shareText = share;
        shareResetAt = 0f;
        SetLinkLabel(shareBtn, "SHARE");
        Show(Page.Results);
    }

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

    public void OpenJournalFromHud()
    {
        Show(Page.Journal);
    }

    public void Show(Page p)
    {
        Page old = page;
        shownFrame = Time.frameCount;
        foreach (var kv in pages) kv.Value.SetActive(false);
        page = p;

        if (p == Page.Main)
        {
            book.HideNow();
            RefreshMain();
            mainT = 0f;
            mainGroup.alpha = 0f;
            pages[p].SetActive(true);
        }
        else if (p == Page.None)
        {
            if (book.Visible && book.IsOpen)
            {
                if (book.Kind == BookKind.Settings) GameSettings.Save();
                book.Close();
            }
        }
        else if (p == Page.Pause || p == Page.Journal || p == Page.Settings)
        {
            bookPage = p;
            BookKind k = p == Page.Pause ? BookKind.Contents : (p == Page.Journal ? BookKind.Notes : BookKind.Settings);
            if (old == Page.Layout)
            {
                book.Restore();
            }
            else
            {
                bool title = old == Page.Main && p == Page.Settings;
                if (!book.IsOpen) origin = p;
                book.Open(k, title);
            }
        }
        else if (p == Page.Layout)
        {
            book.Suspend();
            selected = null;
            foreach (var s in GameSettings.Slots)
            {
                proxies[s.Id].anchoredPosition = s.Pos;
                proxies[s.Id].sizeDelta = Vector2.one * s.Size * s.Scale;
            }
            pages[p].SetActive(true);
        }
        else if (p == Page.Credits || p == Page.Notice)
        {
            book.HideNow();
            pages[p].SetActive(true);
        }
        else if (p == Page.Results)
        {
            book.HideNow();
            pages[p].SetActive(true);
        }
        else if (p == Page.Reader)
        {
            pages[p].SetActive(true);
        }

        bool menuOpen = p != Page.None;
        if (GameManager.I != null) GameManager.I.SetMenuOpen(menuOpen, p);
        if (old == Page.Settings && (p == Page.None || p == Page.Main)) GameSettings.Save();
    }

    public void Back()
    {
        switch (page)
        {
            case Page.Pause:
            case Page.Journal:
            case Page.Settings:
                BookBack();
                break;
            case Page.Layout:
                Show(Page.Settings);
                break;
            case Page.Reader:
                CloseReader();
                break;
            case Page.Credits:
                Show(Page.Main);
                break;
            case Page.Notice:
                Show(noticeReturn);
                break;
        }
    }

    void BookBack()
    {
        if (book.TitleMode)
        {
            Show(Page.Main);
            return;
        }
        if (origin == Page.Pause && book.Kind != BookKind.Contents)
        {
            book.GoTo(BookKind.Contents);
            return;
        }
        Show(Page.None);
    }

    void PcKeys()
    {
        if (Input.GetKeyDown(KeyCode.F11))
        {
            GameSettings.ToggleFullscreen();
            if (page == Page.Settings) book.Refresh();
        }

        var gm = GameManager.I;
        if (gm == null) return;

        bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool confirm = !alt && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space));
        bool inBook = page == Page.Pause || page == Page.Journal || page == Page.Settings;

        if (page == Page.Main && confirm)
        {
            if (SaveSystem.Exists()) gm.ContinueGame();
            else gm.StartGame();
        }
        else if ((page == Page.Reader || page == Page.Notice) && confirm) Back();
        else if (inBook && origin == Page.Journal && !book.TitleMode && (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Tab))) Show(Page.None);
    }

    void Update()
    {
        if (page == Page.Main)
        {
            glowT += Time.unscaledDeltaTime;
            mainT += Time.unscaledDeltaTime;
            mainGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((mainT - 0.6f) / 1.8f));
            if (titleTxt != null)
            {
                float fl = 0.93f + 0.07f * Mathf.PerlinNoise(glowT * 2.1f, 9f);
                titleTxt.color = new Color(UiKit.Bone.r, UiKit.Bone.g, UiKit.Bone.b, fl);
            }
            if (newGameArmedUntil > 0f && Time.unscaledTime > newGameArmedUntil)
            {
                newGameArmedUntil = 0f;
                SetLinkLabel(beginBtn, SaveSystem.Exists() ? "New Game" : "Begin");
            }
        }
        if (page == Page.Results && shareResetAt > 0f && Time.unscaledTime > shareResetAt)
        {
            shareResetAt = 0f;
            SetLinkLabel(shareBtn, "SHARE");
        }
        if (page == Page.Reader && noteStyle != null)
        {
            readerT += Time.unscaledDeltaTime;
            ApplyReaderPose(Mathf.Clamp01(readerT / 0.55f));
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            var gm = GameManager.I;
            if (gm == null) return;
            if (page == Page.None && gm.Playing) Show(Page.Pause);
            else if (page == Page.Main) { }
            else Back();
            return;
        }
        if (PlatformInfo.IsPc && Time.frameCount != shownFrame) PcKeys();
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
