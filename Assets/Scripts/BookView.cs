using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum BookKind { Contents, Notes, Items, Settings }

public class BookView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    struct Spread
    {
        public BookKind Kind;
        public int Index;
    }

    class Leaf
    {
        public RectTransform Root, Front, Back, FrontContent, BackContent;
        public Image FrontShade, BackShade;

        public void SetT(float t)
        {
            float ang = Mathf.Clamp01(t) * Mathf.PI;
            float sx = Mathf.Max(0.002f, Mathf.Abs(Mathf.Cos(ang)));
            bool front = t < 0.5f;
            Front.gameObject.SetActive(front);
            Back.gameObject.SetActive(!front);
            float sy = 1f + 0.03f * Mathf.Sin(ang);
            Front.localScale = new Vector3(sx, sy, 1f);
            Back.localScale = new Vector3(sx, sy, 1f);
            float sa = 0.5f * (1f - sx);
            FrontShade.color = new Color(0f, 0f, 0.01f, sa);
            BackShade.color = new Color(0f, 0f, 0.01f, sa);
        }

        public void Hide() { Root.gameObject.SetActive(false); }
        public void Show() { Root.gameObject.SetActive(true); }
    }

    class Tab
    {
        public RectTransform Rt;
        public Text Label;
        public int Kind;
        public float BaseX;
        public float Y;
    }

    const float W = 620f;
    const float H = 800f;
    const float M = 22f;
    const int RowsPer = 10;
    const int SettingsSpreads = 3;
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    static readonly string[] ItemOrder = { "lantern", "gatekey", "cottagekey", "towerkey", "schoolkey", "hollowkey", "crowbar", "oil", "mantle", "crank", "lens", "weight" };
    static readonly string[] PartNames = { "oil", "mantle", "crank", "lens", "weight" };

    public Action OnResume, OnRestart, OnTitle, OnEditLayout, OnResetLayout, OnBack;
    public Action<NoteData, RectTransform> OnNote;
    public Action<BookKind, BookKind> OnChanged;

    MonoBehaviour host;
    RectTransform fitRt, bookRt, leftContent, rightContent;
    GameObject leftSide;
    Image dim, castL, castR;
    CanvasGroup bookGroup, tabsGroup;
    Leaf pageLeaf, coverLeaf;
    readonly List<Tab> tabs = new List<Tab>();
    List<Spread> spreads = new List<Spread>();

    bool open, busy, closing, wantClose, titleMode, qOpen, qTitle;
    BookKind qKind;
    int cur, pending = -1, epoch;
    string selItem;
    string armedKey, armedOrig;
    Text armedLabel;
    float armedAt;
    Vector2 dragSum;

    public bool IsOpen { get { return open && !closing && !wantClose; } }
    public bool Visible { get { return gameObject.activeSelf; } }
    public bool TitleMode { get { return titleMode; } }
    public BookKind Kind { get { return (cur >= 0 && cur < spreads.Count) ? spreads[cur].Kind : BookKind.Contents; } }

    public static BookView Create(RectTransform parent, MonoBehaviour host)
    {
        var rt = UiKit.Stretch("Book", parent);
        var bv = rt.gameObject.AddComponent<BookView>();
        bv.host = host;
        bv.Build(rt);
        rt.gameObject.SetActive(false);
        return bv;
    }

    void Build(RectTransform self)
    {
        dim = UiKit.Img(UiKit.Stretch("Dim", self), UiKit.White, new Color(0f, 0f, 0.01f, 0.8f), false, true);
        fitRt = UiKit.RT("Fit", self, Mid, Vector2.zero, Vector2.zero);
        bookRt = UiKit.RT("BookRoot", fitRt, Mid, Vector2.zero, Vector2.zero);
        bookGroup = bookRt.gameObject.AddComponent<CanvasGroup>();

        var shadow = UiKit.RT("Shadow", bookRt, Mid, new Vector2(0f, -22f), new Vector2((W + M) * 2f + 280f, H + 2f * M + 240f));
        UiKit.Img(shadow, UiKit.Glow, new Color(0f, 0f, 0f, 0.8f));

        BuildTabs();

        var ls = UiKit.RT("LeftSide", bookRt, Mid, Vector2.zero, Vector2.zero);
        leftSide = ls.gameObject;
        var lb = UiKit.RT("LeftBoard", ls, Mid, Vector2.zero, new Vector2(W + M, H + 2f * M));
        lb.pivot = new Vector2(1f, 0.5f);
        UiKit.Img(lb, BookArt.Leather(false, true), Color.white);
        var ls2 = UiKit.RT("LStack2", ls, Mid, new Vector2(-10f, -12f), new Vector2(W, H));
        ls2.pivot = new Vector2(1f, 0.5f);
        UiKit.Img(ls2, UiKit.White, new Color(0.50f, 0.43f, 0.31f, 1f));
        var ls1 = UiKit.RT("LStack1", ls, Mid, new Vector2(-5f, -6f), new Vector2(W, H));
        ls1.pivot = new Vector2(1f, 0.5f);
        UiKit.Img(ls1, UiKit.White, new Color(0.66f, 0.58f, 0.43f, 1f));
        var lbase = UiKit.RT("LeftBase", ls, Mid, Vector2.zero, new Vector2(W, H));
        lbase.pivot = new Vector2(1f, 0.5f);
        UiKit.Img(lbase, BookArt.PageSprite(true), Color.white);
        leftContent = UiKit.Stretch("Content", lbase);
        var castLrt = UiKit.Stretch("Cast", lbase);
        castL = UiKit.Img(castLrt, UiKit.SideFade, new Color(0f, 0f, 0.01f, 0f));
        castLrt.localScale = new Vector3(-1f, 1f, 1f);

        var rs = UiKit.RT("RightSide", bookRt, Mid, Vector2.zero, Vector2.zero);
        var rb = UiKit.RT("RightBoard", rs, Mid, Vector2.zero, new Vector2(W + M, H + 2f * M));
        rb.pivot = new Vector2(0f, 0.5f);
        UiKit.Img(rb, BookArt.Leather(false, false), Color.white);
        var rs2 = UiKit.RT("RStack2", rs, Mid, new Vector2(10f, -12f), new Vector2(W, H));
        rs2.pivot = new Vector2(0f, 0.5f);
        UiKit.Img(rs2, UiKit.White, new Color(0.50f, 0.43f, 0.31f, 1f));
        var rs1 = UiKit.RT("RStack1", rs, Mid, new Vector2(5f, -6f), new Vector2(W, H));
        rs1.pivot = new Vector2(0f, 0.5f);
        UiKit.Img(rs1, UiKit.White, new Color(0.66f, 0.58f, 0.43f, 1f));
        var rbase = UiKit.RT("RightBase", rs, Mid, Vector2.zero, new Vector2(W, H));
        rbase.pivot = new Vector2(0f, 0.5f);
        UiKit.Img(rbase, BookArt.PageSprite(false), Color.white);
        rightContent = UiKit.Stretch("Content", rbase);
        var castRrt = UiKit.Stretch("Cast", rbase);
        castR = UiKit.Img(castRrt, UiKit.SideFade, new Color(0f, 0f, 0.01f, 0f));

        pageLeaf = MakeLeaf("PageLeaf", bookRt, W, H, BookArt.PageSprite(false), BookArt.PageSprite(true));
        pageLeaf.Hide();

        coverLeaf = MakeLeaf("CoverLeaf", bookRt, W + M, H + 2f * M, BookArt.Leather(true, false), BookArt.Leather(false, true));
        var paper = UiKit.RT("Paper", coverLeaf.Back, new Vector2(1f, 0.5f), new Vector2(-W * 0.5f, 0f), new Vector2(W, H));
        UiKit.Img(paper, BookArt.PageSprite(true), Color.white);
        paper.SetSiblingIndex(0);
        var ct = UiKit.Txt(coverLeaf.FrontContent, "Title", "HOLLOWTIDE", 76, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 262f), new Vector2(560f, 110f), false, false, FontRole.Title);
        ct.color = new Color(BookArt.Gold.r, BookArt.Gold.g, BookArt.Gold.b, 0.9f);
        var cs = UiKit.Txt(coverLeaf.FrontContent, "Sub", "KEEPER'S JOURNAL", 34, TextAnchor.MiddleCenter, Mid, new Vector2(0f, -285f), new Vector2(560f, 50f), false, false, FontRole.Italic);
        cs.color = new Color(BookArt.Gold.r, BookArt.Gold.g, BookArt.Gold.b, 0.6f);
        coverLeaf.Hide();
    }

    Leaf MakeLeaf(string name, RectTransform parent, float w, float h, Sprite frontSp, Sprite backSp)
    {
        var lf = new Leaf();
        lf.Root = UiKit.RT(name, parent, Mid, Vector2.zero, new Vector2(w, h));
        lf.Front = UiKit.RT("Front", lf.Root, Mid, Vector2.zero, new Vector2(w, h));
        lf.Front.pivot = new Vector2(0f, 0.5f);
        UiKit.Img(lf.Front, frontSp, Color.white);
        lf.FrontContent = UiKit.Stretch("Content", lf.Front);
        var fs = UiKit.Stretch("Shade", lf.Front);
        lf.FrontShade = UiKit.Img(fs, UiKit.White, new Color(0f, 0f, 0.01f, 0f));
        lf.Back = UiKit.RT("Back", lf.Root, Mid, Vector2.zero, new Vector2(w, h));
        lf.Back.pivot = new Vector2(1f, 0.5f);
        UiKit.Img(lf.Back, backSp, Color.white);
        lf.BackContent = UiKit.Stretch("Content", lf.Back);
        var bs = UiKit.Stretch("Shade", lf.Back);
        lf.BackShade = UiKit.Img(bs, UiKit.White, new Color(0f, 0f, 0.01f, 0f));
        lf.SetT(0f);
        return lf;
    }

    void BuildTabs()
    {
        var tr = UiKit.RT("Tabs", bookRt, Mid, Vector2.zero, Vector2.zero);
        tabsGroup = tr.gameObject.AddComponent<CanvasGroup>();
        string[] names = { "INDEX", "NOTES", "ITEMS", "SETTINGS", "CLOSE" };
        Color[] cols =
        {
            new Color(0.42f, 0.27f, 0.17f, 1f),
            new Color(0.28f, 0.38f, 0.30f, 1f),
            new Color(0.42f, 0.35f, 0.18f, 1f),
            new Color(0.27f, 0.33f, 0.42f, 1f),
            new Color(0.46f, 0.15f, 0.12f, 1f)
        };
        for (int i = 0; i < 5; i++)
        {
            var tab = new Tab();
            tab.Kind = i < 4 ? i : -1;
            tab.BaseX = W + M + 40f;
            tab.Y = 290f - i * 92f - (i == 4 ? 20f : 0f);
            tab.Rt = UiKit.RT("Tab" + names[i], tr, Mid, new Vector2(tab.BaseX, tab.Y), new Vector2(170f, 74f));
            var img = UiKit.Img(tab.Rt, UiKit.RRect(12), cols[i], true, true);
            var lbl = UiKit.Txt(tab.Rt, "Label", names[i], 26, TextAnchor.MiddleCenter, Mid, new Vector2(26f, 0f), new Vector2(110f, 60f), false, true, FontRole.Italic);
            lbl.verticalOverflow = VerticalWrapMode.Truncate;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 14;
            lbl.resizeTextMaxSize = lbl.fontSize;
            tab.Label = lbl;
            var btn = tab.Rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.fadeDuration = 0.05f;
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            int idx = i;
            btn.onClick.AddListener(() =>
            {
                BookAudio.Tap();
                if (idx < 4) GoTo((BookKind)idx);
                else if (titleMode) Fire(OnBack);
                else Fire(OnResume);
            });
            tabs.Add(tab);
        }
    }

    void ConfigureTabs()
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            var t = tabs[i];
            bool close = t.Kind < 0;
            t.Rt.gameObject.SetActive(!titleMode || close);
            if (close) t.Label.text = titleMode ? "BACK" : "CLOSE";
            float y = (titleMode && close) ? 290f : t.Y;
            t.Rt.anchoredPosition = new Vector2(t.BaseX, y);
        }
    }

    static void Fire(Action a)
    {
        if (a != null) a();
    }

    static float EaseOut(float t)
    {
        float k = 1f - t;
        return 1f - k * k * k;
    }

    void RebuildSpreads()
    {
        spreads.Clear();
        if (titleMode)
        {
            for (int i = 0; i < SettingsSpreads; i++) spreads.Add(new Spread { Kind = BookKind.Settings, Index = i });
            return;
        }
        spreads.Add(new Spread { Kind = BookKind.Contents, Index = 0 });
        int per = RowsPer * 2;
        int n = Mathf.Max(1, Mathf.CeilToInt(Story.Total / (float)per));
        for (int i = 0; i < n; i++) spreads.Add(new Spread { Kind = BookKind.Notes, Index = i });
        spreads.Add(new Spread { Kind = BookKind.Items, Index = 0 });
        for (int i = 0; i < SettingsSpreads; i++) spreads.Add(new Spread { Kind = BookKind.Settings, Index = i });
    }

    int FirstOf(BookKind k)
    {
        for (int i = 0; i < spreads.Count; i++) if (spreads[i].Kind == k) return i;
        return 0;
    }

    void ApplyFit()
    {
        var r = ((RectTransform)transform).rect;
        float tw = (W + M) * 2f + 150f, th = H + 2f * M + 40f;
        float f = Mathf.Max(0.3f, Mathf.Min(1f, Mathf.Min(r.width * 0.96f / tw, r.height * 0.96f / th)));
        fitRt.localScale = new Vector3(f, f, 1f);
    }

    void ApplyPose(float slide, float flip)
    {
        bookRt.anchoredPosition = new Vector2(-(W + M) * 0.5f * (1f - flip), -(1f - slide) * 240f);
        bookRt.localRotation = Quaternion.Euler(0f, 0f, -(1f - slide) * 4f);
        bookGroup.alpha = slide;
        dim.color = new Color(0f, 0f, 0.01f, 0.8f * slide);
        tabsGroup.alpha = Mathf.Clamp01((flip - 0.6f) / 0.4f) * slide;
    }

    static void ClearContent(RectTransform r)
    {
        for (int i = r.childCount - 1; i >= 0; i--)
        {
            var g = r.GetChild(i).gameObject;
            g.SetActive(false);
            Destroy(g);
        }
    }

    public void Open(BookKind kind, bool title)
    {
        if (closing)
        {
            qOpen = true;
            qKind = kind;
            qTitle = title;
            return;
        }
        if (open)
        {
            wantClose = false;
            GoTo(kind);
            return;
        }
        titleMode = title;
        selItem = null;
        RebuildSpreads();
        int idx = FirstOf(kind);
        ConfigureTabs();
        gameObject.SetActive(true);
        host.StartCoroutine(OpenRoutine(idx));
    }

    public void Close()
    {
        if (!open || closing) return;
        wantClose = true;
        qOpen = false;
        Pump();
    }

    public void HideNow()
    {
        epoch++;
        open = false;
        busy = false;
        closing = false;
        wantClose = false;
        qOpen = false;
        pending = -1;
        gameObject.SetActive(false);
    }

    public void Suspend()
    {
        gameObject.SetActive(false);
    }

    public void Restore()
    {
        gameObject.SetActive(true);
        ApplyFit();
        ApplyPose(1f, 1f);
        RefreshPages();
        bookGroup.blocksRaycasts = !busy;
    }

    public void Refresh()
    {
        if (open && !busy && gameObject.activeSelf) RefreshPages();
    }

    public void GoTo(BookKind kind)
    {
        if (!open) return;
        if (spreads[cur].Kind == kind && pending < 0) return;
        pending = FirstOf(kind);
        Pump();
    }

    public void FlipBy(int d)
    {
        if (!open) return;
        int basis = pending >= 0 ? pending : cur;
        int t = Mathf.Clamp(basis + d, 0, spreads.Count - 1);
        if (t == cur && pending < 0) return;
        pending = t;
        Pump();
    }

    void Pump()
    {
        if (busy) return;
        if (wantClose)
        {
            wantClose = false;
            host.StartCoroutine(CloseRoutine());
            return;
        }
        if (pending >= 0 && pending != cur)
        {
            int t = pending;
            pending = -1;
            host.StartCoroutine(FlipRoutine(t));
            return;
        }
        pending = -1;
    }

    void RefreshPages()
    {
        if (spreads.Count == 0) return;
        ClearContent(leftContent);
        ClearContent(rightContent);
        BuildPage(cur, true, leftContent);
        BuildPage(cur, false, rightContent);
    }

    void RefreshRight()
    {
        ClearContent(rightContent);
        BuildPage(cur, false, rightContent);
    }

    IEnumerator OpenRoutine(int idx)
    {
        int ep = epoch;
        busy = true;
        open = true;
        closing = false;
        wantClose = false;
        bookGroup.blocksRaycasts = false;
        ApplyFit();
        cur = idx;
        ClearContent(leftContent);
        ClearContent(rightContent);
        BuildPage(cur, false, rightContent);
        leftSide.SetActive(false);
        castL.color = new Color(0f, 0f, 0.01f, 0f);
        castR.color = new Color(0f, 0f, 0.01f, 0f);
        pageLeaf.Hide();
        coverLeaf.Show();
        coverLeaf.SetT(0f);
        ApplyPose(0f, 0f);
        BookAudio.Open();
        float T = 0f;
        bool swish = false;
        while (T < 1.15f)
        {
            T += Time.unscaledDeltaTime;
            float slide = EaseOut(Mathf.Clamp01(T / 0.45f));
            float flip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((T - 0.3f) / 0.8f));
            if (!swish && T > 0.3f)
            {
                swish = true;
                BookAudio.Flip();
            }
            coverLeaf.SetT(flip);
            ApplyPose(slide, flip);
            yield return null;
            if (ep != epoch) yield break;
        }
        coverLeaf.SetT(1f);
        ApplyPose(1f, 1f);
        coverLeaf.Hide();
        leftSide.SetActive(true);
        ClearContent(leftContent);
        BuildPage(cur, true, leftContent);
        busy = false;
        bookGroup.blocksRaycasts = true;
        Pump();
    }

    IEnumerator CloseRoutine()
    {
        int ep = epoch;
        busy = true;
        closing = true;
        bookGroup.blocksRaycasts = false;
        ClearArmed();
        leftSide.SetActive(false);
        pageLeaf.Hide();
        coverLeaf.Show();
        coverLeaf.SetT(1f);
        BookAudio.Close();
        float T = 0f;
        bool swish = false;
        while (T < 0.95f)
        {
            T += Time.unscaledDeltaTime;
            float f = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(T / 0.6f));
            float s = 1f - EaseOut(Mathf.Clamp01((T - 0.35f) / 0.55f));
            if (!swish && T > 0.05f)
            {
                swish = true;
                BookAudio.Flip();
            }
            coverLeaf.SetT(f);
            ApplyPose(s, f);
            yield return null;
            if (ep != epoch) yield break;
        }
        open = false;
        closing = false;
        busy = false;
        pending = -1;
        gameObject.SetActive(false);
        if (qOpen)
        {
            qOpen = false;
            Open(qKind, qTitle);
        }
    }

    IEnumerator FlipRoutine(int target)
    {
        int ep = epoch;
        busy = true;
        bookGroup.blocksRaycasts = false;
        ClearArmed();
        int from = cur;
        int dir = target > from ? 1 : -1;
        float dur = Mathf.Abs(target - from) > 1 ? 0.62f : 0.55f;
        BookAudio.Flip();
        ClearContent(pageLeaf.FrontContent);
        ClearContent(pageLeaf.BackContent);
        pageLeaf.Show();
        if (dir > 0)
        {
            BuildPage(from, false, pageLeaf.FrontContent);
            BuildPage(target, true, pageLeaf.BackContent);
            ClearContent(rightContent);
            BuildPage(target, false, rightContent);
            pageLeaf.SetT(0f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / dur)
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                pageLeaf.SetT(e);
                UpdateCast(e);
                yield return null;
                if (ep != epoch) yield break;
            }
            pageLeaf.SetT(1f);
            ClearContent(leftContent);
            BuildPage(target, true, leftContent);
        }
        else
        {
            BuildPage(from, true, pageLeaf.BackContent);
            BuildPage(target, false, pageLeaf.FrontContent);
            ClearContent(leftContent);
            BuildPage(target, true, leftContent);
            pageLeaf.SetT(1f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / dur)
            {
                float e = 1f - Mathf.SmoothStep(0f, 1f, t);
                pageLeaf.SetT(e);
                UpdateCast(e);
                yield return null;
                if (ep != epoch) yield break;
            }
            pageLeaf.SetT(0f);
            ClearContent(rightContent);
            BuildPage(target, false, rightContent);
        }
        pageLeaf.Hide();
        castL.color = new Color(0f, 0f, 0.01f, 0f);
        castR.color = new Color(0f, 0f, 0.01f, 0f);
        cur = target;
        busy = false;
        bookGroup.blocksRaycasts = true;
        if (OnChanged != null) OnChanged(spreads[from].Kind, spreads[cur].Kind);
        Pump();
    }

    void UpdateCast(float e)
    {
        float s = Mathf.Sin(e * Mathf.PI) * 0.55f;
        castR.color = new Color(0f, 0f, 0.01f, e < 0.5f ? s : 0f);
        castL.color = new Color(0f, 0f, 0.01f, e >= 0.5f ? s : 0f);
    }

    void Update()
    {
        if (!open) return;
        ApplyFit();
        for (int i = 0; i < tabs.Count; i++)
        {
            var t = tabs[i];
            if (!t.Rt.gameObject.activeSelf) continue;
            float tx = t.BaseX + (t.Kind == (int)Kind ? 22f : 0f);
            var p = t.Rt.anchoredPosition;
            t.Rt.anchoredPosition = new Vector2(Mathf.Lerp(p.x, tx, Time.unscaledDeltaTime * 14f), p.y);
        }
        if (armedKey != null && Time.unscaledTime > armedAt + 3f) ClearArmed();
        if (!busy)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) FlipBy(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) FlipBy(1);
        }
    }

    public void OnBeginDrag(PointerEventData e)
    {
        dragSum = Vector2.zero;
    }

    public void OnDrag(PointerEventData e)
    {
        dragSum += e.delta;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!open || busy) return;
        if (Mathf.Abs(dragSum.x) > 90f && Mathf.Abs(dragSum.x) > Mathf.Abs(dragSum.y) * 1.3f) FlipBy(dragSum.x < 0f ? 1 : -1);
    }

    void ClearArmed()
    {
        if (armedLabel != null) armedLabel.text = armedOrig;
        armedLabel = null;
        armedKey = null;
    }

    Text InkTxt(RectTransform p, string name, string s, FontRole role, int size, TextAnchor a, float x, float y, float w, float h, Color col, bool wrap = false, bool fit = false)
    {
        var t = UiKit.Txt(p, name, s, size, a, Mid, new Vector2(x, y), new Vector2(w, h), false, wrap, role);
        t.color = col;
        var sh = t.GetComponent<Shadow>();
        if (sh != null) sh.enabled = false;
        if (fit)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = t.fontSize;
        }
        return t;
    }

    RectTransform InkRule(RectTransform p, float x, float y, float w, Color col)
    {
        var r = UiKit.RT("Rule", p, Mid, new Vector2(x, y), new Vector2(w, 8f));
        UiKit.Img(r, BookArt.Rule(), col);
        return r;
    }

    Button Hit(RectTransform p, string name, float x, float y, float w, float h, Action click)
    {
        var rt = UiKit.RT(name, p, Mid, new Vector2(x, y), new Vector2(w, h));
        var img = UiKit.Img(rt, UiKit.White, new Color(1f, 1f, 1f, 0f), false, true);
        img.canvasRenderer.cullTransparentMesh = false;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        if (click != null) b.onClick.AddListener(() => { BookAudio.Tap(); click(); });
        return b;
    }

    Button InkLink(RectTransform p, string label, FontRole role, int size, TextAnchor a, float x, float y, float w, float h, Color col, Action click, out Text txt)
    {
        var b = Hit(p, label + "Link", x, y, w, h, click);
        var t = InkTxt((RectTransform)b.transform, "Label", label, role, size, a, 0f, 0f, w, h, col);
        b.transition = Selectable.Transition.ColorTint;
        b.targetGraphic = t;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(1f, 1f, 1f, 0.45f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;
        txt = t;
        return b;
    }

    Slider InkSlider(RectTransform parent, float x, float y, float width, float min, float max, float val, Action<float> onChange)
    {
        var rt = UiKit.RT("Slider", parent, Mid, new Vector2(x, y), new Vector2(width, 60f));
        UiKit.Img(rt, UiKit.White, new Color(1f, 1f, 1f, 0.003f), false, true);
        var track = UiKit.RT("Track", rt, Mid, Vector2.zero, new Vector2(width, 8f));
        UiKit.Img(track, UiKit.RRect(4), BookArt.InkFaint, true);
        var fillArea = UiKit.RT("FillArea", rt, Mid, Vector2.zero, new Vector2(width - 36f, 8f));
        var fill = UiKit.RT("Fill", fillArea, Mid, Vector2.zero, new Vector2(0f, 8f));
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        UiKit.Img(fill, UiKit.RRect(4), BookArt.InkSoft, true);
        var handleArea = UiKit.RT("HandleArea", rt, Mid, Vector2.zero, new Vector2(width - 36f, 60f));
        var handle = UiKit.RT("Handle", handleArea, Mid, Vector2.zero, new Vector2(34f, 34f));
        handle.anchorMin = new Vector2(0f, 0.5f);
        handle.anchorMax = new Vector2(0f, 0.5f);
        var hImg = UiKit.Img(handle, UiKit.Disc, BookArt.Ink, false, true);
        var sl = rt.gameObject.AddComponent<Slider>();
        sl.fillRect = fill;
        sl.handleRect = handle;
        sl.targetGraphic = hImg;
        sl.direction = Slider.Direction.LeftToRight;
        sl.minValue = min;
        sl.maxValue = max;
        sl.value = val;
        sl.navigation = new Navigation { mode = Navigation.Mode.None };
        if (onChange != null) sl.onValueChanged.AddListener(v => onChange(v));
        return sl;
    }

    void BuildPage(int si, bool left, RectTransform p)
    {
        Spread s = spreads[si];
        switch (s.Kind)
        {
            case BookKind.Contents:
                if (left) ContentsLeft(p); else ContentsRight(p);
                break;
            case BookKind.Notes:
                NotesPage(p, s.Index, left);
                break;
            case BookKind.Items:
                if (left) ItemsLeft(p); else ItemsRight(p);
                break;
            default:
                if (s.Index == 0)
                {
                    if (left) SettingsHud(p); else SettingsControls(p);
                }
                else if (s.Index == 1)
                {
                    if (left) SettingsPicture(p); else SettingsCamera(p);
                }
                else
                {
                    if (left) SettingsSound(p); else SettingsMore(p);
                }
                break;
        }
        PageChrome(si, left, p);
    }

    void PageChrome(int si, bool left, RectTransform p)
    {
        int no = si * 2 + (left ? 1 : 2);
        InkTxt(p, "No", no.ToString(), FontRole.Italic, 24, TextAnchor.MiddleCenter, 0f, -H * 0.5f + 34f, 120f, 36f, BookArt.InkFaint);
        if (left && si > 0)
        {
            Hit(p, "Prev", -W * 0.5f + 80f, -H * 0.5f + 56f, 140f, 100f, () => FlipBy(-1));
            InkTxt(p, "PrevGlyph", "<", FontRole.Italic, 44, TextAnchor.MiddleCenter, -W * 0.5f + 80f, -H * 0.5f + 56f, 100f, 80f, BookArt.InkSoft);
        }
        if (!left && si < spreads.Count - 1)
        {
            Hit(p, "Next", W * 0.5f - 80f, -H * 0.5f + 56f, 140f, 100f, () => FlipBy(1));
            InkTxt(p, "NextGlyph", ">", FontRole.Italic, 44, TextAnchor.MiddleCenter, W * 0.5f - 80f, -H * 0.5f + 56f, 100f, 80f, BookArt.InkSoft);
        }
    }

    string PageOf(BookKind k)
    {
        return (FirstOf(k) * 2 + 1).ToString();
    }

    void ContentsLeft(RectTransform p)
    {
        var gm = GameManager.I;
        InkTxt(p, "Title", "KEEPER'S\nJOURNAL", FontRole.Title, 58, TextAnchor.MiddleCenter, 0f, 270f, 520f, 170f, BookArt.Ink);
        InkRule(p, 0f, 175f, 440f, BookArt.InkSoft);
        InkTxt(p, "Lbl", "WHAT MUST BE DONE", FontRole.Italic, 26, TextAnchor.MiddleCenter, 0f, 140f, 520f, 40f, BookArt.InkSoft);
        string obj = gm != null ? gm.ObjectiveText() : "";
        InkTxt(p, "Obj", obj, FontRole.Hand, 28, TextAnchor.UpperLeft, 0f, 20f, 480f, 190f, BookArt.Ink, true, true);
        InkRule(p, 0f, -90f, 440f, BookArt.InkFaint);
        InkTxt(p, "NotesLbl", "PAGES RECOVERED", FontRole.Italic, 24, TextAnchor.MiddleCenter, 0f, -125f, 520f, 36f, BookArt.InkSoft);
        string cnt = (gm != null ? gm.NotesFound : 0) + " / " + Story.Total;
        InkTxt(p, "NotesVal", cnt, FontRole.Hand, 26, TextAnchor.MiddleCenter, 0f, -170f, 400f, 60f, BookArt.Ink);
        InkTxt(p, "LampLbl", "THE LAMP", FontRole.Italic, 24, TextAnchor.MiddleCenter, 0f, -228f, 520f, 36f, BookArt.InkSoft);
        for (int i = 0; i < GameManager.Parts.Length && i < PartNames.Length; i++)
        {
            float x = -192f + i * 96f;
            var ring = UiKit.RT("PartRing", p, Mid, new Vector2(x, -278f), new Vector2(46f, 46f));
            UiKit.Img(ring, UiKit.Ring, BookArt.InkSoft);
            if (gm != null && gm.HasItem(GameManager.Parts[i]))
            {
                var dot = UiKit.RT("PartDot", p, Mid, new Vector2(x, -278f), new Vector2(28f, 28f));
                UiKit.Img(dot, UiKit.Disc, BookArt.Ink);
            }
            InkTxt(p, "PartName", PartNames[i], FontRole.Italic, 20, TextAnchor.MiddleCenter, x, -322f, 96f, 30f, BookArt.InkSoft);
        }
    }

    void LinkRow(RectTransform p, string label, string number, float y, Action act)
    {
        Text t;
        InkLink(p, label, FontRole.Italic, 40, TextAnchor.MiddleLeft, -20f, y, 480f, 64f, BookArt.Ink, act, out t);
        if (!string.IsNullOrEmpty(number)) InkTxt(p, "No", number, FontRole.Hand, 26, TextAnchor.MiddleRight, 215f, y, 80f, 50f, BookArt.InkSoft);
        InkRule(p, 0f, y - 32f, 470f, BookArt.InkFaint);
    }

    void ConfirmRow(RectTransform p, string label, string key, float y, Action act)
    {
        Text t = null;
        InkLink(p, label, FontRole.Italic, 40, TextAnchor.MiddleLeft, -20f, y, 480f, 64f, BookArt.Ink, () =>
        {
            if (armedKey == key && Time.unscaledTime < armedAt + 3f)
            {
                armedKey = null;
                armedLabel = null;
                Fire(act);
            }
            else
            {
                ClearArmed();
                armedKey = key;
                armedAt = Time.unscaledTime;
                armedLabel = t;
                armedOrig = label;
                t.text = "Sure?  Tap again.";
            }
        }, out t);
        InkRule(p, 0f, y - 32f, 470f, BookArt.InkFaint);
    }

    void ContentsRight(RectTransform p)
    {
        InkTxt(p, "Title", "CONTENTS", FontRole.Title, 52, TextAnchor.MiddleCenter, 0f, 300f, 520f, 80f, BookArt.Ink);
        InkRule(p, 0f, 252f, 440f, BookArt.InkSoft);
        float y = 185f;
        LinkRow(p, "Resume the night", "", y, () => Fire(OnResume));
        y -= 70f;
        LinkRow(p, "Notes", PageOf(BookKind.Notes), y, () => GoTo(BookKind.Notes));
        y -= 70f;
        LinkRow(p, "Items", PageOf(BookKind.Items), y, () => GoTo(BookKind.Items));
        y -= 70f;
        LinkRow(p, "Settings", PageOf(BookKind.Settings), y, () => GoTo(BookKind.Settings));
        y -= 70f;
        LinkRow(p, GameSettings.HideHud ? "Show the HUD" : "Hide the HUD", "", y, () =>
        {
            GameSettings.HideHud = !GameSettings.HideHud;
            GameSettings.Save();
            Fire(OnResume);
        });
        y -= 70f;
        ConfirmRow(p, "Begin again", "restart", y, OnRestart);
        y -= 70f;
        ConfirmRow(p, "Leave the island", "title", y, OnTitle);
        InkTxt(p, "Tip", "The island does not wait.", FontRole.Italic, 26, TextAnchor.MiddleCenter, 0f, -330f, 520f, 40f, BookArt.InkFaint);
    }

    void NotesPage(RectTransform p, int k, bool left)
    {
        var gm = GameManager.I;
        int found = gm != null ? gm.NotesFound : 0;
        if (left)
        {
            InkTxt(p, "Title", k == 0 ? "NOTES" : "NOTES (CONT.)", FontRole.Title, k == 0 ? 54 : 40, TextAnchor.MiddleCenter, 0f, 300f, 520f, 80f, BookArt.Ink);
        }
        else
        {
            InkTxt(p, "Count", found + " of " + Story.Total + " found", FontRole.Italic, 28, TextAnchor.MiddleCenter, 0f, 300f, 520f, 50f, BookArt.InkSoft);
        }
        InkRule(p, 0f, 252f, 440f, BookArt.InkSoft);
        int start = k * 2 * RowsPer + (left ? 0 : RowsPer);
        for (int i = 0; i < RowsPer; i++)
        {
            int ni = start + i;
            if (ni >= Story.Order.Count) break;
            float y = 200f - i * 58f;
            string id = Story.Order[ni];
            bool has = gm != null && gm.HasNote(id);
            NoteStyle st = NoteSkins.StyleOf(id);
            var sw = UiKit.RT("Swatch", p, Mid, new Vector2(-236f, y), new Vector2(30f, 38f));
            if (has) UiKit.Img(sw, UiKit.RRect(3), st.Base, true);
            var swo = UiKit.RT("SwatchLine", p, Mid, new Vector2(-236f, y), new Vector2(30f, 38f));
            UiKit.Img(swo, UiKit.RRectOutline(3, 2f), has ? BookArt.InkSoft : BookArt.InkFaint, true);
            if (has)
            {
                NoteData n = Story.Get(id);
                Text t;
                var b = InkLink(p, n.Title, st.Role, 24, TextAnchor.MiddleLeft, 20f, y, 470f, 54f, BookArt.Ink, null, out t);
                var brt = (RectTransform)b.transform;
                b.onClick.AddListener(() =>
                {
                    BookAudio.Tap();
                    if (OnNote != null) OnNote(n, brt);
                });
            }
            else
            {
                InkTxt(p, "Unknown", "- - - - - - -", FontRole.Typewriter, 22, TextAnchor.MiddleLeft, 20f, y, 470f, 54f, BookArt.InkFaint);
            }
            InkRule(p, 0f, y - 27f, 490f, BookArt.InkFaint);
        }
    }

    static string ItemInfo(string id)
    {
        switch (id)
        {
            case "lantern": return "The keeper's lantern. It drinks oil, and it is not generous with its light. Keep it burning.";
            case "gatekey": return "A cold iron key from the radio hut. It fits the chain on the cliff gate.";
            case "cottagekey": return "A small brass key, worn smooth. The keeper's cottage.";
            case "towerkey": return "A heavy key green with salt. It opens the lighthouse door.";
            case "schoolkey": return "The key to the schoolhouse. The board inside still keeps the roll.";
            case "hollowkey": return "The iron key. After the collapse, nothing was meant to go into the Hollow without it.";
            case "crowbar": return "A pry bar for old nails. Pry gently. Boards remember who nailed them.";
            case "oil": return "A flask of lamp oil from the boathouse. Enough to feed the lamp, if the lamp is ever lit.";
            case "mantle": return "An incandescent mantle, wrapped in Wren's blanket and kept dry. Handle it by the neck.";
            case "crank": return "The lens crank, taken from the bell tower. The lamp turns because someone turns it.";
            case "lens": return "A fourth order Fresnel lens. Handle it by the brass. Do not look through it after dark.";
            case "weight": return "The counterweight from the cannery safe. The lamp keeps time because of it.";
            default: return "";
        }
    }

    void ItemsLeft(RectTransform p)
    {
        var gm = GameManager.I;
        if (gm != null && (selItem == null || !gm.HasItem(selItem)))
        {
            selItem = null;
            for (int i = 0; i < ItemOrder.Length; i++)
                if (gm.HasItem(ItemOrder[i])) { selItem = ItemOrder[i]; break; }
        }
        InkTxt(p, "Title", "CARRYING", FontRole.Title, 54, TextAnchor.MiddleCenter, 0f, 300f, 520f, 80f, BookArt.Ink);
        InkRule(p, 0f, 252f, 440f, BookArt.InkSoft);
        for (int i = 0; i < ItemOrder.Length; i++)
        {
            string id = ItemOrder[i];
            int col = i % 3, row = i / 3;
            float x = (col - 1) * 150f;
            float y = 170f - row * 142f;
            bool held = gm != null && gm.HasItem(id);
            if (held && selItem == id)
            {
                var bg = UiKit.RT("SlotSel", p, Mid, new Vector2(x, y), new Vector2(132f, 132f));
                UiKit.Img(bg, UiKit.RRect(8), new Color(BookArt.Ink.r, BookArt.Ink.g, BookArt.Ink.b, 0.10f), true);
            }
            var fr = UiKit.RT("Slot", p, Mid, new Vector2(x, y), new Vector2(132f, 132f));
            UiKit.Img(fr, UiKit.RRectOutline(8, 2.5f), held ? BookArt.InkSoft : BookArt.InkFaint, true);
            if (held)
            {
                var ic = UiKit.RT("Icon", p, Mid, new Vector2(x, y), new Vector2(92f, 92f));
                UiKit.Img(ic, BookArt.ItemIcon(id), BookArt.Ink);
                string pick = id;
                Hit(p, "SlotHit", x, y, 132f, 132f, () =>
                {
                    selItem = pick;
                    RefreshPages();
                });
            }
        }
    }

    void ItemsRight(RectTransform p)
    {
        var gm = GameManager.I;
        if (selItem != null && gm != null && gm.HasItem(selItem))
        {
            InkTxt(p, "Name", Story.ItemName(selItem).ToUpper(), FontRole.Title, 50, TextAnchor.MiddleCenter, 0f, 300f, 540f, 80f, BookArt.Ink, true, true);
            InkRule(p, 0f, 252f, 440f, BookArt.InkSoft);
            var ic = UiKit.RT("Big", p, Mid, new Vector2(0f, 100f), new Vector2(210f, 210f));
            UiKit.Img(ic, BookArt.ItemIcon(selItem), BookArt.Ink);
            InkRule(p, 0f, -30f, 300f, BookArt.InkFaint);
            InkTxt(p, "Desc", ItemInfo(selItem), FontRole.Italic, 32, TextAnchor.UpperCenter, 0f, -170f, 470f, 190f, BookArt.Ink, true, true);
        }
        else
        {
            InkTxt(p, "None", "Nothing here yet.", FontRole.Hand, 30, TextAnchor.MiddleCenter, 0f, 60f, 480f, 80f, BookArt.InkSoft);
        }
        InkTxt(p, "LampLbl", "THE LAMP NEEDS", FontRole.Italic, 22, TextAnchor.MiddleCenter, 0f, -288f, 520f, 30f, BookArt.InkSoft);
        var parts = new List<string>();
        for (int i = 0; i < GameManager.Parts.Length && i < PartNames.Length; i++)
        {
            bool has = gm != null && gm.HasItem(GameManager.Parts[i]);
            parts.Add((has ? "<color=#1A1209FF>" : "<color=#1A120940>") + PartNames[i] + "</color>");
        }
        InkTxt(p, "Parts", string.Join("   ", parts.ToArray()), FontRole.Hand, 24, TextAnchor.MiddleCenter, 0f, -325f, 560f, 40f, BookArt.Ink);
    }

    void SliderRow(RectTransform p, string label, float y, float min, float max, float val, Func<float, string> fmt, Action<float> set)
    {
        var l = InkTxt(p, "Lbl", label + "     " + fmt(val), FontRole.Italic, 30, TextAnchor.MiddleCenter, 0f, y + 52f, 520f, 44f, BookArt.Ink);
        InkSlider(p, 0f, y, 470f, min, max, val, v =>
        {
            set(v);
            l.text = label + "     " + fmt(v);
        });
    }

    void Heading(RectTransform p, string title)
    {
        InkTxt(p, "Title", title, FontRole.Title, 54, TextAnchor.MiddleCenter, 0f, 300f, 520f, 80f, BookArt.Ink);
        InkRule(p, 0f, 252f, 440f, BookArt.InkSoft);
    }

    void ToggleRow(RectTransform p, string label, float y, Func<string> value, Action click)
    {
        Text lt;
        var b = InkLink(p, label, FontRole.Italic, 34, TextAnchor.MiddleLeft, -30f, y, 480f, 60f, BookArt.Ink, null, out lt);
        var vt = InkTxt(p, "Val", value(), FontRole.Hand, 26, TextAnchor.MiddleRight, 200f, y, 150f, 60f, BookArt.Ink);
        b.onClick.AddListener(() =>
        {
            BookAudio.Tap();
            click();
            vt.text = value();
        });
        InkRule(p, 0f, y - 30f, 470f, BookArt.InkFaint);
    }

    static string OnOff(bool v)
    {
        return v ? "on" : "off";
    }

    void SettingsHud(RectTransform p)
    {
        Heading(p, "SCREEN");
        ToggleRow(p, "Hide HUD", 195f, () => OnOff(GameSettings.HideHud), () => GameSettings.HideHud = !GameSettings.HideHud);
        ToggleRow(p, "Crosshair", 125f, () => OnOff(GameSettings.Crosshair), () => GameSettings.Crosshair = !GameSettings.Crosshair);
        ToggleRow(p, "Hints", 55f, () => OnOff(GameSettings.Hints), () => GameSettings.Hints = !GameSettings.Hints);
        ToggleRow(p, "Subtitles", -15f, () => OnOff(GameSettings.Subtitles), () => GameSettings.Subtitles = !GameSettings.Subtitles);
        ToggleRow(p, "Large subtitles", -85f, () => OnOff(GameSettings.LargeSubtitles), () => GameSettings.LargeSubtitles = !GameSettings.LargeSubtitles);
        string help = PlatformInfo.IsPc
            ? "Hide HUD clears the screen for screenshots. Press F1 to switch it at any time. ESC still pauses."
            : "Hide HUD clears the screen for screenshots. You can still move and look. Tap the top right corner, where pause sits, to come back here.";
        InkTxt(p, "Help", help, FontRole.Italic, 26, TextAnchor.UpperCenter, 0f, -215f, 470f, 160f, BookArt.InkSoft, true, true);
    }

    void SettingsControls(RectTransform p)
    {
        Heading(p, "CONTROLS");
        SliderRow(p, PlatformInfo.IsPc ? "MOUSE SENSITIVITY" : "LOOK SPEED", 165f, 0.3f, 2f, GameSettings.Sensitivity, v => v.ToString("0.00"), v => GameSettings.Sensitivity = v);
        ToggleRow(p, "Invert look up/down", 75f, () => OnOff(GameSettings.InvertY), () => GameSettings.InvertY = !GameSettings.InvertY);
        if (PlatformInfo.IsPc)
        {
            InkTxt(p, "Controls", "MOVE   W A S D\nLOOK   MOUSE\nRUN   SHIFT\nINTERACT   E  /  LEFT CLICK\nLANTERN   F  /  RIGHT CLICK\nSHUTTER   Q  /  MIDDLE CLICK\nJOURNAL   J  /  TAB\nPAUSE   ESC\nHIDE HUD   F1\nFLIP PAGES   A D  /  ARROWS", FontRole.Typewriter, 20, TextAnchor.UpperLeft, 0f, -165f, 470f, 300f, BookArt.InkSoft, true, true);
        }
        else
        {
            SliderRow(p, "BUTTON OPACITY", -60f, 0.3f, 1f, GameSettings.Opacity, v => Mathf.RoundToInt(v * 100f) + "%", v => GameSettings.Opacity = v);
            Text t1, t2;
            InkLink(p, "Edit button layout", FontRole.Italic, 34, TextAnchor.MiddleLeft, -30f, -150f, 480f, 60f, BookArt.Ink, () => Fire(OnEditLayout), out t1);
            InkRule(p, 0f, -180f, 470f, BookArt.InkFaint);
            InkLink(p, "Reset button layout", FontRole.Italic, 34, TextAnchor.MiddleLeft, -30f, -220f, 480f, 60f, BookArt.Ink, () => Fire(OnResetLayout), out t2);
            InkRule(p, 0f, -250f, 470f, BookArt.InkFaint);
        }
    }

    void SettingsPicture(RectTransform p)
    {
        Heading(p, "PICTURE");
        SliderRow(p, "BRIGHTNESS", 165f, 0.6f, 1.8f, GameSettings.Brightness, v => v.ToString("0.00"), v => GameSettings.Brightness = v);
        ToggleRow(p, "Graphics", 75f, () => GameSettings.QualityName, () =>
        {
            GameSettings.Quality = (GameSettings.Quality + 1) % 3;
            GameSettings.Apply();
            if (GameManager.I != null) GameManager.I.ApplyQuality();
        });
        ToggleRow(p, "Film grain", 5f, () => OnOff(GameSettings.Grain), () => GameSettings.Grain = !GameSettings.Grain);
        ToggleRow(p, "Show FPS", -65f, () => OnOff(GameSettings.ShowFps), () => GameSettings.ShowFps = !GameSettings.ShowFps);
        if (PlatformInfo.IsPc)
            ToggleRow(p, "Fullscreen", -135f, () => OnOff(GameSettings.Fullscreen), () => GameSettings.ToggleFullscreen());
        else
            ToggleRow(p, "Frame rate", -135f, () => GameSettings.FrameCap.ToString(), () =>
            {
                GameSettings.FrameCap = GameSettings.FrameCap == 60 ? 30 : 60;
                GameSettings.Apply();
            });
    }

    void SettingsCamera(RectTransform p)
    {
        Heading(p, "CAMERA");
        SliderRow(p, "FIELD OF VIEW", 165f, 60f, 85f, GameSettings.Fov, v => Mathf.RoundToInt(v).ToString(), v => GameSettings.Fov = v);
        ToggleRow(p, "Head bob", 75f, () => OnOff(GameSettings.HeadBob), () => GameSettings.HeadBob = !GameSettings.HeadBob);
        ToggleRow(p, "Camera shake", 5f, () => OnOff(GameSettings.CameraShake), () => GameSettings.CameraShake = !GameSettings.CameraShake);
    }

    void SettingsSound(RectTransform p)
    {
        Heading(p, "SOUND");
        SliderRow(p, "VOLUME", 165f, 0f, 1f, GameSettings.Volume, v => Mathf.RoundToInt(v * 100f) + "%", v => { GameSettings.Volume = v; AudioListener.volume = v; });
        SliderRow(p, "AMBIENCE", 25f, 0f, 1f, GameSettings.Ambience, v => Mathf.RoundToInt(v * 100f) + "%", v => GameSettings.Ambience = v);
    }

    void SettingsMore(RectTransform p)
    {
        Heading(p, "OPTIONS");
        ConfirmRow(p, "Restore defaults", "defaults", 165f, () =>
        {
            GameSettings.ResetDefaults();
            if (GameManager.I != null) GameManager.I.ApplyQuality();
            RefreshPages();
        });
        InkTxt(p, "Note", "Your button layout and your save are not changed.", FontRole.Italic, 26, TextAnchor.UpperCenter, 0f, 50f, 470f, 100f, BookArt.InkSoft, true, true);
    }
}
