using UnityEngine;
using UnityEngine.UI;

public static class NoteView
{
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    static Text MakeText(RectTransform parent, string name, string s, FontRole role, int maxSize, int minSize, TextAnchor align, Color col, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = UiKit.RT(name, parent, anchor, pos, size);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Fonts.Get(role);
        t.text = s;
        t.color = col;
        t.alignment = align;
        t.supportRichText = false;
        t.raycastTarget = false;
        t.fontSize = maxSize;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = minSize;
        t.resizeTextMaxSize = maxSize;
        t.lineSpacing = 1.06f;
        return t;
    }

    static void Tack(RectTransform root, Vector2 anchor, Vector2 pos)
    {
        var sh = UiKit.RT("TackShadow", root, anchor, pos + new Vector2(3f, -4f), new Vector2(28f, 28f));
        UiKit.Img(sh, UiKit.Disc, new Color(0f, 0f, 0f, 0.4f));
        var tk = UiKit.RT("Tack", root, anchor, pos, new Vector2(26f, 26f));
        UiKit.Img(tk, UiKit.Disc, new Color(0.52f, 0.12f, 0.10f, 1f));
        var hi = UiKit.RT("TackHi", root, anchor, pos + new Vector2(-4f, 5f), new Vector2(9f, 9f));
        UiKit.Img(hi, UiKit.Disc, new Color(1f, 0.75f, 0.7f, 0.6f));
    }

    public static RectTransform Build(Transform parent, NoteData n)
    {
        NoteStyle st = NoteSkins.StyleOf(n.Id);
        var root = UiKit.RT("Note", parent, Mid, Vector2.zero, st.Size);

        var shadow = UiKit.RT("Shadow", root, Mid, new Vector2(10f, -16f), st.Size * 1.1f + new Vector2(30f, 30f));
        UiKit.Img(shadow, UiKit.Glow, new Color(0f, 0f, 0f, 0.6f));

        var skin = UiKit.RT("Skin", root, Mid, Vector2.zero, st.Size);
        UiKit.Img(skin, NoteSkins.Get(n.Id), Color.white);

        float aw = st.Size.x - st.PadL - st.PadR;
        float ah = st.Size.y - st.PadT - st.PadB;
        var area = UiKit.RT("Area", root, Mid, new Vector2((st.PadL - st.PadR) * 0.5f, (st.PadB - st.PadT) * 0.5f), new Vector2(aw, ah));

        float headH = 96f;
        float scale = Fonts.Scale(st.Role);
        int hs = Mathf.RoundToInt(st.BodySize * 1.3f * scale);
        int bs = Mathf.RoundToInt(st.BodySize * scale);

        Text head = MakeText(area, "Heading", n.Title, st.Role, hs, 18, TextAnchor.MiddleCenter, st.Ink, new Vector2(0.5f, 1f), new Vector2(0f, -headH * 0.5f), new Vector2(aw, headH));
        Text body = MakeText(area, "Body", n.Body, st.Role, bs, 18, TextAnchor.UpperLeft, st.Ink, Mid, new Vector2(0f, -(headH + 10f) * 0.5f), new Vector2(aw, ah - headH - 10f));

        if (st.Engraved)
        {
            AddShadow(head, new Color(1f, 0.96f, 0.84f, 0.4f), new Vector2(1.4f, -1.4f));
            AddShadow(body, new Color(1f, 0.96f, 0.84f, 0.4f), new Vector2(1.4f, -1.4f));
        }
        if (st.Glow)
        {
            AddOutline(head, new Color(0.4f, 0.95f, 0.85f, 0.28f), new Vector2(2.5f, 2.5f));
            AddOutline(body, new Color(0.4f, 0.95f, 0.85f, 0.28f), new Vector2(2.5f, 2.5f));
        }
        if (st.Chalk)
        {
            AddOutline(head, new Color(1f, 1f, 1f, 0.1f), new Vector2(1.2f, 1.2f));
            AddOutline(body, new Color(1f, 1f, 1f, 0.1f), new Vector2(1.2f, 1.2f));
        }

        if (st.Tape)
        {
            var tp = UiKit.RT("Tape", root, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(200f, 56f));
            UiKit.Img(tp, UiKit.RRect(2), new Color(0.90f, 0.86f, 0.66f, 0.55f), true);
            tp.localRotation = Quaternion.Euler(0f, 0f, -3f - st.Tilt);
        }

        if (st.Tacks)
        {
            bool four = st.Kind != SkinKind.Chart;
            Vector2[] anchors = { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            Vector2[] offs = { new Vector2(36f, -36f), new Vector2(-36f, -36f), new Vector2(36f, 36f), new Vector2(-36f, 36f) };
            int count = four ? 4 : 2;
            for (int i = 0; i < count; i++) Tack(root, anchors[i], offs[i]);
        }

        if (!string.IsNullOrEmpty(st.Stamp))
        {
            var g = UiKit.RT("Stamp", root, Mid, new Vector2(st.Size.x * 0.18f, -st.Size.y * 0.27f), new Vector2(380f, 150f));
            g.localRotation = Quaternion.Euler(0f, 0f, 14f);
            Color red = new Color(0.62f, 0.10f, 0.08f, 0.62f);
            var box = UiKit.RT("Box", g, Mid, Vector2.zero, new Vector2(380f, 150f));
            UiKit.Img(box, UiKit.RRectOutline(8, 7f), red, true);
            MakeText(g, "Label", st.Stamp, FontRole.Title, 104, 40, TextAnchor.MiddleCenter, red, Mid, Vector2.zero, new Vector2(360f, 130f));
        }

        return root;
    }

    static void AddShadow(Text t, Color c, Vector2 d)
    {
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = c;
        sh.effectDistance = d;
    }

    static void AddOutline(Text t, Color c, Vector2 d)
    {
        var o = t.gameObject.AddComponent<Outline>();
        o.effectColor = c;
        o.effectDistance = d;
    }
}
