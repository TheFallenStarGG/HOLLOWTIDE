using System.Collections.Generic;
using UnityEngine;

public enum SkinKind { Poster, Lined, Chart, Plank, Parchment, Drawing, Receipt, Scrap, Letter, Ledger, Slate, Stone, Rock, Card, Tally, Brass }

public class NoteStyle
{
    public SkinKind Kind;
    public Vector2 Size;
    public Color Base, Ink;
    public FontRole Role;
    public float Tilt;
    public int Seed;
    public int Stains;
    public bool Tape, Tacks, Nails, Torn, Holes, Folds, Moss, Engraved, Glow, Chalk;
    public string Stamp;
    public float PadL, PadR, PadT, PadB;
    public float BodySize;
}

public static class NoteSkins
{
    static readonly Dictionary<string, NoteStyle> styles = new Dictionary<string, NoteStyle>();
    static readonly Dictionary<string, Sprite> skins = new Dictionary<string, Sprite>();
    static readonly NoteStyle fallback;

    static Color C(float r, float g, float b)
    {
        return new Color(r, g, b, 1f);
    }

    static float Hash(int x, int y, int seed) { return BookArt.Hash(x, y, seed); }
    static float Fbm(float x, float y, float s) { return BookArt.Fbm(x, y, s); }
    static float Sm(float a, float b, float x) { return BookArt.Sm(a, b, x); }
    static Color Mul(Color c, float s) { return BookArt.Mul(c, s); }
    static float CovP(float d, float w) { return BookArt.CovP(d, w); }

    static NoteStyle Add(string id, SkinKind kind, float w, float h, Color bas, Color ink, FontRole role, float tilt, float pad, float body)
    {
        var s = new NoteStyle();
        s.Kind = kind;
        s.Size = new Vector2(w, h);
        s.Base = bas;
        s.Ink = ink;
        s.Role = role;
        s.Tilt = tilt;
        s.Seed = styles.Count + 1;
        s.PadL = pad;
        s.PadR = pad;
        s.PadT = pad;
        s.PadB = pad;
        s.BodySize = body;
        styles[id] = s;
        return s;
    }

    static NoteSkins()
    {
        NoteStyle s;

        s = Add("notice", SkinKind.Poster, 640f, 860f, C(0.80f, 0.76f, 0.60f), C(0.10f, 0.08f, 0.07f), FontRole.Title, -1.2f, 70f, 38f);
        s.Tacks = true; s.Stains = 3;

        s = Add("gatelog", SkinKind.Lined, 640f, 820f, C(0.76f, 0.72f, 0.58f), C(0.07f, 0.07f, 0.10f), FontRole.Typewriter, 1.0f, 76f, 34f);
        s.Holes = true; s.Stains = 2; s.PadL = 112f;

        s = Add("tide", SkinKind.Chart, 600f, 800f, C(0.70f, 0.74f, 0.72f), C(0.08f, 0.10f, 0.12f), FontRole.Typewriter, 0.8f, 68f, 34f);
        s.Tacks = true; s.Stains = 1;

        s = Add("sign", SkinKind.Plank, 720f, 560f, C(0.38f, 0.30f, 0.22f), C(0.93f, 0.91f, 0.84f), FontRole.Title, -0.8f, 70f, 40f);
        s.Nails = true; s.Stains = 2;

        s = Add("hymn", SkinKind.Parchment, 640f, 860f, C(0.78f, 0.66f, 0.42f), C(0.22f, 0.10f, 0.06f), FontRole.Italic, 0.6f, 84f, 36f);
        s.Stains = 4;

        s = Add("diary", SkinKind.Lined, 620f, 820f, C(0.86f, 0.82f, 0.68f), C(0.10f, 0.12f, 0.30f), FontRole.Hand, -0.9f, 72f, 30f);
        s.Tape = true; s.Stains = 1; s.PadL = 104f;

        s = Add("drawing", SkinKind.Drawing, 680f, 840f, C(0.88f, 0.86f, 0.78f), C(0.55f, 0.10f, 0.08f), FontRole.Child, 1.4f, 60f, 34f);
        s.Tape = true; s.Stains = 1; s.PadT = 440f;

        s = Add("mantle", SkinKind.Receipt, 400f, 720f, C(0.88f, 0.88f, 0.84f), C(0.14f, 0.14f, 0.14f), FontRole.Typewriter, 2.2f, 52f, 30f);

        s = Add("boatlog", SkinKind.Lined, 640f, 800f, C(0.66f, 0.64f, 0.54f), C(0.08f, 0.09f, 0.12f), FontRole.Typewriter, -0.7f, 74f, 32f);
        s.Stains = 7; s.PadL = 94f;

        s = Add("bell", SkinKind.Scrap, 540f, 540f, C(0.84f, 0.80f, 0.68f), C(0.12f, 0.10f, 0.10f), FontRole.Hand, 3.2f, 66f, 30f);
        s.Torn = true; s.Stains = 2;

        s = Add("base", SkinKind.Letter, 640f, 860f, C(0.82f, 0.78f, 0.64f), C(0.13f, 0.11f, 0.09f), FontRole.Hand, -0.5f, 78f, 28f);
        s.Folds = true; s.Stains = 2; s.Tape = true;

        s = Add("last", SkinKind.Scrap, 620f, 840f, C(0.80f, 0.76f, 0.62f), C(0.16f, 0.07f, 0.05f), FontRole.Hand, 1.1f, 74f, 28f);
        s.Torn = true; s.Stains = 6;

        s = Add("marsh", SkinKind.Ledger, 700f, 800f, C(0.70f, 0.69f, 0.52f), C(0.09f, 0.10f, 0.10f), FontRole.Typewriter, -0.4f, 80f, 32f);
        s.Stains = 4; s.PadL = 124f;

        s = Add("beacons", SkinKind.Plank, 700f, 700f, C(0.30f, 0.24f, 0.18f), C(0.90f, 0.88f, 0.80f), FontRole.Title, 0.7f, 74f, 36f);
        s.Nails = true; s.Stains = 3;

        s = Add("wreckcap", SkinKind.Slate, 660f, 640f, C(0.12f, 0.14f, 0.15f), C(0.90f, 0.92f, 0.90f), FontRole.Hand, -1.3f, 84f, 30f);
        s.Chalk = true;

        s = Add("boarded", SkinKind.Plank, 780f, 520f, C(0.40f, 0.32f, 0.23f), C(0.88f, 0.82f, 0.70f), FontRole.Title, 1.2f, 74f, 40f);
        s.Nails = true; s.Stains = 3;

        s = Add("stones", SkinKind.Stone, 640f, 780f, C(0.46f, 0.48f, 0.47f), C(0.08f, 0.09f, 0.09f), FontRole.Title, -0.4f, 90f, 36f);
        s.Engraved = true; s.Moss = true;

        s = Add("school1", SkinKind.Ledger, 700f, 840f, C(0.80f, 0.76f, 0.62f), C(0.12f, 0.14f, 0.36f), FontRole.Hand, 0.8f, 80f, 30f);
        s.Stains = 2; s.PadL = 124f;

        s = Add("school2", SkinKind.Slate, 540f, 440f, C(0.16f, 0.17f, 0.18f), C(0.92f, 0.92f, 0.90f), FontRole.Child, -3.0f, 70f, 36f);
        s.Chalk = true;

        s = Add("hollow1", SkinKind.Card, 640f, 820f, C(0.78f, 0.66f, 0.46f), C(0.10f, 0.08f, 0.07f), FontRole.Italic, -0.8f, 74f, 34f);
        s.Stamp = "SEALED"; s.Stains = 3; s.Tape = true;

        s = Add("hollow2", SkinKind.Rock, 720f, 720f, C(0.11f, 0.12f, 0.12f), C(0.55f, 0.95f, 0.86f), FontRole.Hand, 0.5f, 90f, 34f);
        s.Glow = true;

        s = Add("cannery1", SkinKind.Card, 640f, 580f, C(0.80f, 0.70f, 0.46f), C(0.08f, 0.08f, 0.12f), FontRole.Typewriter, 1.5f, 70f, 32f);
        s.Tape = true; s.Stains = 2;

        s = Add("cannery2", SkinKind.Tally, 680f, 820f, C(0.74f, 0.72f, 0.60f), C(0.10f, 0.09f, 0.09f), FontRole.Typewriter, -0.9f, 78f, 32f);
        s.Stains = 4;

        s = Add("lens", SkinKind.Brass, 680f, 440f, C(0.66f, 0.52f, 0.24f), C(0.20f, 0.12f, 0.04f), FontRole.Typewriter, -0.3f, 86f, 32f);
        s.Engraved = true; s.Nails = true;

        s = Add("shrine", SkinKind.Stone, 600f, 540f, C(0.40f, 0.42f, 0.40f), C(0.07f, 0.08f, 0.07f), FontRole.Italic, 1.0f, 80f, 36f);
        s.Moss = true; s.Engraved = true;

        s = Add("orchard", SkinKind.Plank, 560f, 740f, C(0.30f, 0.27f, 0.17f), C(0.90f, 0.88f, 0.78f), FontRole.Title, -0.6f, 70f, 38f);
        s.Nails = true; s.Moss = true; s.Stains = 3;

        fallback = Add("_fallback", SkinKind.Poster, 640f, 820f, C(0.80f, 0.76f, 0.62f), C(0.10f, 0.08f, 0.07f), FontRole.Typewriter, 0f, 70f, 34f);
    }

    public static NoteStyle StyleOf(string id)
    {
        NoteStyle s;
        return styles.TryGetValue(id, out s) ? s : fallback;
    }

    public static Sprite Get(string id)
    {
        Sprite sp;
        if (skins.TryGetValue(id, out sp)) return sp;
        NoteStyle st = StyleOf(id);
        int w = Mathf.Max(64, Mathf.RoundToInt(st.Size.x * 0.4f));
        int h = Mathf.Max(64, Mathf.RoundToInt(st.Size.y * 0.4f));
        var px = new Color32[w * h];
        float seed = st.Seed;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = Pixel(st, x, y, w, h, seed);
        sp = BookArt.Finish(px, w, h);
        skins[id] = sp;
        return sp;
    }

    static Color PaperBase(Color b, float n, float grain, float gs)
    {
        float s = 0.84f + n * 0.3f + grain * gs;
        return new Color(b.r * s, b.g * s, b.b * s, 1f);
    }

    static Color Doodle(float u, float v, int x, int y)
    {
        float cr = 0.65f + 0.35f * Hash(x, y, 77);
        Color o = new Color(0f, 0f, 0f, 0f);
        float wave = 0.2f + 0.02f * Mathf.Sin(u * 40f);
        if (v < wave) o = new Color(0.30f, 0.38f, 0.50f, 0.75f * cr);
        for (int i = 0; i < 9; i++)
        {
            float fx = 0.05f + i * 0.058f;
            bool body = Mathf.Abs(u - fx) < 0.014f && v > 0.12f && v < 0.30f;
            float hx = (u - fx) * 1.62f, hy = v - 0.33f;
            bool head = Mathf.Sqrt(hx * hx + hy * hy) < 0.03f;
            if (body || head) o = new Color(0.55f, 0.55f, 0.58f, 0.9f * cr);
        }
        float lc = 0.78f;
        float tv = (v - 0.14f) / 0.50f;
        float lw = Mathf.Abs(u - lc);
        if (tv > 0f && tv < 1f && lw < Mathf.Lerp(0.07f, 0.042f, tv))
            o = (((int)(tv * 5f)) % 2 == 0) ? new Color(0.78f, 0.15f, 0.12f, 0.92f * cr) : new Color(0.92f, 0.90f, 0.86f, 0.92f * cr);
        if (v >= 0.64f && v < 0.74f && lw < 0.05f) o = new Color(0.98f, 0.86f, 0.35f, 0.95f * cr);
        if (v >= 0.74f && v < 0.84f && lw < Mathf.Lerp(0.065f, 0f, (v - 0.74f) / 0.10f)) o = new Color(0.45f, 0.15f, 0.12f, 0.92f * cr);
        float bv = Mathf.Abs(v - 0.69f);
        if (lw > 0.05f && lw < 0.75f && bv < (lw - 0.04f) * 0.35f && o.a < 0.5f) o = new Color(0.98f, 0.88f, 0.45f, 0.22f * cr);
        float lamp = 0.60f;
        bool lb = Mathf.Abs(u - lamp) < 0.014f && v > 0.12f && v < 0.27f;
        float lhx = (u - lamp) * 1.62f, lhy = v - 0.30f;
        bool lh = Mathf.Sqrt(lhx * lhx + lhy * lhy) < 0.03f;
        if (lb || lh) o = new Color(0.22f, 0.22f, 0.28f, 0.95f * cr);
        float gx = (u - 0.66f) * 1.62f, gy = v - 0.24f;
        float gd = Mathf.Sqrt(gx * gx + gy * gy);
        if (gd < 0.045f) o = Color.Lerp(o, new Color(1f, 0.9f, 0.4f, 0.95f * cr), Sm(0.045f, 0.02f, gd));
        return o;
    }

    static Color32 Pixel(NoteStyle st, int x, int y, int w, int h, float seed)
    {
        float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
        float dEdge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
        float minDim = Mathf.Min(w, h);
        float n = Fbm(u * 3.2f, v * 3.8f, seed);
        float grain = Hash(x, y, (int)seed) - 0.5f;
        Color c = st.Base;
        float alpha = 1f;
        bool paper = true;
        float corner = 1.5f;
        float burn = 0.6f;
        bool torn = st.Torn || st.Kind == SkinKind.Scrap;

        switch (st.Kind)
        {
            case SkinKind.Poster:
                {
                    c = PaperBase(st.Base, n, grain, 0.10f);
                    float b1 = Mathf.Abs(dEdge - minDim * 0.05f), b2 = Mathf.Abs(dEdge - minDim * 0.063f);
                    c = Color.Lerp(c, st.Ink, Mathf.Max(CovP(b1, 1.5f), CovP(b2, 0.6f)) * 0.7f);
                    break;
                }
            case SkinKind.Lined:
                {
                    c = PaperBase(st.Base, n, grain, 0.08f);
                    float sp = h / 24f;
                    float ld = Mathf.Abs(Mathf.Repeat(y + sp * 0.5f, sp) - sp * 0.5f);
                    float inside = (y > h * 0.07f && y < h * 0.94f) ? 1f : 0f;
                    c = Color.Lerp(c, C(0.38f, 0.48f, 0.66f), CovP(ld, 0.6f) * 0.38f * inside);
                    c = Color.Lerp(c, C(0.72f, 0.22f, 0.20f), CovP(Mathf.Abs(x - w * 0.15f), 0.7f) * 0.5f);
                    break;
                }
            case SkinKind.Chart:
                {
                    c = PaperBase(st.Base, n, grain, 0.08f);
                    float gs = w / 16f;
                    float gx = Mathf.Abs(Mathf.Repeat(x + gs * 0.5f, gs) - gs * 0.5f);
                    float gy = Mathf.Abs(Mathf.Repeat(y + gs * 0.5f, gs) - gs * 0.5f);
                    float gl = Mathf.Max(CovP(gx, 0.5f), CovP(gy, 0.5f));
                    c = Color.Lerp(c, C(0.30f, 0.45f, 0.45f), gl * 0.28f);
                    break;
                }
            case SkinKind.Parchment:
                {
                    c = PaperBase(st.Base, n, grain, 0.12f);
                    burn = 1.2f;
                    float p1 = Mathf.Abs(dEdge - minDim * 0.045f), p2 = Mathf.Abs(dEdge - minDim * 0.06f);
                    c = Color.Lerp(c, st.Ink, Mathf.Max(CovP(p1, 1.4f), CovP(p2, 0.6f)) * 0.55f);
                    break;
                }
            case SkinKind.Drawing:
                {
                    c = PaperBase(st.Base, n, grain, 0.07f);
                    float pu = (u - 0.06f) / 0.88f, pv = (v - 0.53f) / 0.43f;
                    if (pu >= 0f && pu <= 1f && pv >= 0f && pv <= 1f)
                    {
                        Color d = Doodle(pu, pv, x, y);
                        c = Color.Lerp(c, new Color(d.r, d.g, d.b, 1f), d.a);
                        float bd = Mathf.Min(Mathf.Min(pu, 1f - pu) * 0.88f * w, Mathf.Min(pv, 1f - pv) * 0.43f * h);
                        c = Color.Lerp(c, C(0.45f, 0.15f, 0.12f), CovP(Mathf.Abs(bd - 2f), 1.5f) * 0.6f);
                    }
                    break;
                }
            case SkinKind.Receipt:
                {
                    c = PaperBase(st.Base, n, grain, 0.05f);
                    if (y % 4 == 0) c = Mul(c, 0.97f);
                    burn = 0.2f;
                    corner = 0f;
                    float tooth = Mathf.Abs(Mathf.Repeat(x, 9f) - 4.5f) / 4.5f;
                    float ed = Mathf.Min(y, h - 1 - y);
                    alpha *= Sm(tooth * 7f - 0.7f, tooth * 7f + 0.7f, ed + 0.001f);
                    break;
                }
            case SkinKind.Scrap:
                {
                    c = PaperBase(st.Base, n, grain, 0.09f);
                    break;
                }
            case SkinKind.Letter:
                {
                    c = PaperBase(st.Base, n, grain, 0.08f);
                    break;
                }
            case SkinKind.Ledger:
                {
                    c = PaperBase(st.Base, n, grain, 0.08f);
                    float sp = h / 26f;
                    float ld = Mathf.Abs(Mathf.Repeat(y + sp * 0.5f, sp) - sp * 0.5f);
                    float inside = (y > h * 0.07f && y < h * 0.88f) ? 1f : 0f;
                    c = Color.Lerp(c, C(0.35f, 0.55f, 0.42f), CovP(ld, 0.55f) * 0.32f * inside);
                    float cd = Mathf.Min(Mathf.Min(Mathf.Abs(u - 0.62f), Mathf.Abs(u - 0.78f)), Mathf.Abs(u - 0.9f)) * w;
                    c = Color.Lerp(c, C(0.30f, 0.45f, 0.36f), CovP(cd, 0.6f) * 0.4f);
                    float m1 = Mathf.Abs(x - w * 0.14f), m2 = Mathf.Abs(x - w * 0.155f);
                    c = Color.Lerp(c, C(0.72f, 0.22f, 0.20f), Mathf.Max(CovP(m1, 0.6f), CovP(m2, 0.6f)) * 0.55f);
                    float h1 = Mathf.Abs(y - h * 0.9f), h2 = Mathf.Abs(y - h * 0.9f - 3f);
                    c = Color.Lerp(c, C(0.72f, 0.22f, 0.20f), Mathf.Max(CovP(h1, 0.6f), CovP(h2, 0.6f)) * 0.5f);
                    break;
                }
            case SkinKind.Tally:
                {
                    c = PaperBase(st.Base, n, grain, 0.08f);
                    float sp = h / 20f;
                    float ld = Mathf.Abs(Mathf.Repeat(y + sp * 0.5f, sp) - sp * 0.5f);
                    c = Color.Lerp(c, C(0.40f, 0.40f, 0.36f), CovP(ld, 0.5f) * 0.18f);
                    float cd = Mathf.Min(Mathf.Abs(u - 0.33f), Mathf.Abs(u - 0.66f)) * w;
                    float hd = Mathf.Abs(y - h * 0.9f);
                    c = Color.Lerp(c, st.Ink, Mathf.Max(CovP(cd, 0.7f), CovP(hd, 0.8f)) * 0.45f);
                    break;
                }
            case SkinKind.Card:
                {
                    c = PaperBase(st.Base, n, grain, 0.14f);
                    c = Mul(c, 0.94f + 0.08f * v);
                    break;
                }
            case SkinKind.Plank:
                {
                    paper = false;
                    corner = 3f;
                    int count = Mathf.Max(1, Mathf.RoundToInt(st.Size.y / 260f));
                    float by = v * count;
                    float local = by - Mathf.Floor(by);
                    float gx = Fbm(u * 1.6f, by * 11f, seed + Mathf.Floor(by) * 3f);
                    float ring = Mathf.Abs(Mathf.Sin((gx * 9f + by * 3f) * Mathf.PI));
                    float shade = 0.62f + gx * 0.55f - ring * 0.08f;
                    c = Mul(st.Base, shade + grain * 0.1f);
                    float sd = Mathf.Min(local, 1f - local) * h / count;
                    c = Color.Lerp(c, C(0.04f, 0.03f, 0.02f), (1f - Sm(0f, 3.5f, sd)) * 0.85f);
                    if (st.Nails)
                    {
                        float nxm = Mathf.Min(x, w - 1 - x);
                        float cy = (Mathf.Floor(by) + 0.5f) * h / count;
                        float nd = Mathf.Sqrt((nxm - w * 0.05f) * (nxm - w * 0.05f) + (y - cy) * (y - cy));
                        float nr = Mathf.Max(3f, w * 0.014f);
                        c = Color.Lerp(c, Mul(c, 0.55f), CovP(nd, nr * 1.8f) * 0.45f);
                        c = Color.Lerp(c, C(0.17f, 0.16f, 0.15f), CovP(nd, nr));
                    }
                    break;
                }
            case SkinKind.Slate:
                {
                    paper = false;
                    corner = minDim * 0.05f;
                    float frame = minDim * 0.075f;
                    if (dEdge < frame)
                    {
                        float gx = Fbm(u * 1.5f, v * 14f, seed + 1f);
                        c = Mul(C(0.36f, 0.25f, 0.15f), 0.55f + gx * 0.8f + grain * 0.1f);
                        c = Mul(c, 1f - 0.35f * Sm(frame - 4f, frame, dEdge));
                    }
                    else
                    {
                        c = Mul(st.Base, 0.8f + n * 0.5f + grain * 0.12f);
                        float smudge = Fbm(u * 5f, v * 5f, seed + 8f);
                        c = Color.Lerp(c, C(0.46f, 0.48f, 0.48f), Mathf.Clamp01((smudge - 0.55f) * 2.2f) * 0.35f);
                        float inner = Sm(frame, frame + 12f, dEdge);
                        c = Mul(c, 0.68f + 0.32f * inner);
                    }
                    break;
                }
            case SkinKind.Stone:
                {
                    paper = false;
                    corner = minDim * 0.07f;
                    float s1 = Fbm(u * 5f, v * 5f, seed);
                    float s2 = Mathf.PerlinNoise(u * 22f + seed, v * 22f);
                    float shade = 0.6f + s1 * 0.7f + (s2 - 0.5f) * 0.18f;
                    c = Mul(st.Base, shade + grain * 0.1f);
                    float cr = Mathf.Abs(Mathf.PerlinNoise(u * 7f + seed * 3f, v * 9f) - 0.5f);
                    c = Mul(c, 1f - (1f - Sm(0f, 0.012f, cr)) * 0.5f);
                    if (st.Moss)
                    {
                        float m = Mathf.Clamp01((Fbm(u * 8f, v * 8f, seed + 2f) - 0.5f) * 3f) * (1f - v * 0.7f);
                        c = Color.Lerp(c, C(0.20f, 0.30f, 0.14f), m * 0.7f);
                    }
                    break;
                }
            case SkinKind.Rock:
                {
                    paper = false;
                    corner = minDim * 0.06f;
                    float r1 = Fbm(u * 4f, v * 4f, seed);
                    float r2 = Mathf.PerlinNoise(u * 30f + seed, v * 30f);
                    c = Mul(st.Base, 0.5f + r1 * 1.1f + (r2 - 0.5f) * 0.35f);
                    float rr = Mathf.Abs(Mathf.PerlinNoise(u * 6f, v * 8f + seed) - 0.5f);
                    c = Mul(c, 0.7f + Sm(0f, 0.08f, rr) * 0.3f);
                    float vg = Sm(0f, 0.25f, Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)));
                    c = Mul(c, 0.55f + 0.45f * vg);
                    break;
                }
            case SkinKind.Brass:
                {
                    paper = false;
                    corner = 4f;
                    float bx = Fbm(u * 0.8f, v * 26f, seed);
                    c = Mul(st.Base, 0.72f + bx * 0.6f + grain * 0.06f);
                    float bev = 1f - Sm(0f, 9f, dEdge);
                    if (v > 0.5f) c = Color.Lerp(c, C(0.9f, 0.78f, 0.45f), bev * 0.5f);
                    else c = Color.Lerp(c, C(0.2f, 0.12f, 0.04f), bev * 0.6f);
                    float il = CovP(Mathf.Abs(dEdge - 22f), 1.2f);
                    c = Color.Lerp(c, C(0.25f, 0.16f, 0.05f), il * 0.6f);
                    if (st.Nails)
                    {
                        float sx = Mathf.Min(x, w - 1 - x), sy = Mathf.Min(y, h - 1 - y);
                        float sd = Mathf.Sqrt((sx - w * 0.06f) * (sx - w * 0.06f) + (sy - h * 0.1f) * (sy - h * 0.1f));
                        c = Color.Lerp(c, C(0.25f, 0.2f, 0.1f), CovP(sd, w * 0.018f));
                        float slot = CovP(Mathf.Abs((sx - w * 0.06f) - (sy - h * 0.1f)) * 0.7f, 0.8f) * CovP(sd, w * 0.018f);
                        c = Color.Lerp(c, C(0.05f, 0.04f, 0.02f), slot * 0.7f);
                    }
                    break;
                }
        }

        if (paper)
        {
            float eb = 1f - Sm(0f, minDim * 0.07f, dEdge);
            c = Color.Lerp(c, Mul(c, 0.5f), eb * burn);
        }

        for (int i = 0; i < st.Stains; i++)
        {
            float cx = Hash(i, 11, (int)seed) * w, cy = Hash(i, 23, (int)seed) * h;
            float rad = (0.07f + Hash(i, 37, (int)seed) * 0.15f) * minDim;
            float dx = x - cx, dy = y - cy;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / rad;
            d += (Mathf.PerlinNoise(x * 0.05f + i * 7f, y * 0.05f) - 0.5f) * 0.5f;
            float t = 1f - d;
            if (t > 0f)
            {
                float body = Sm(0f, 0.5f, t) * 0.32f;
                float rim = (1f - Sm(0f, 0.12f, Mathf.Abs(t - 0.14f))) * 0.22f;
                Color tint = paper ? new Color(c.r * 0.72f, c.g * 0.60f, c.b * 0.42f, 1f) : Mul(c, 0.55f);
                c = Color.Lerp(c, tint, Mathf.Clamp01(body + rim));
            }
        }

        if (st.Folds)
        {
            float fd = Mathf.Min(Mathf.Abs(u - 0.5f) * w, Mathf.Min(Mathf.Abs(v - 0.3333f), Mathf.Abs(v - 0.6667f)) * h);
            c = Mul(c, 1f - (1f - Sm(0f, 2.2f, fd)) * 0.28f);
            c = Color.Lerp(c, C(0.95f, 0.92f, 0.84f), Sm(2f, 3f, fd) * (1f - Sm(3f, 7f, fd)) * 0.12f);
        }

        if (st.Holes)
        {
            for (int i = 0; i < 3; i++)
            {
                float hx = w * 0.065f, hy = h * (0.2f + 0.3f * i);
                float hd = Mathf.Sqrt((x - hx) * (x - hx) + (y - hy) * (y - hy));
                float hr = w * 0.022f;
                alpha *= Mathf.Clamp01(hd - hr + 0.5f);
            }
        }

        if (torn)
        {
            float amp = minDim * 0.045f;
            float tear = (Fbm(u * 16f, v * 16f, seed + 4f) - 0.45f) * 2f * amp + (Hash(x, y, 5) - 0.5f) * 1.2f;
            float de = dEdge - (2f + amp * 0.8f + tear);
            alpha *= Mathf.Clamp01(de * 0.7f + 0.5f);
            float rim = 1f - Sm(0f, 3.5f, de);
            c = Color.Lerp(c, C(0.93f, 0.90f, 0.82f), rim * 0.55f);
        }

        float qx = Mathf.Max(corner - Mathf.Min(x, w - 1 - x), 0f), qy = Mathf.Max(corner - Mathf.Min(y, h - 1 - y), 0f);
        alpha *= Mathf.Clamp01(corner - Mathf.Sqrt(qx * qx + qy * qy) + 0.5f);

        return new Color32(BookArt.B(c.r), BookArt.B(c.g), BookArt.B(c.b), BookArt.B(alpha));
    }
}
