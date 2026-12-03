using System.Collections.Generic;
using UnityEngine;

public enum FontRole { Title, Italic, Ui, UiBold, Typewriter, Hand, Child }

public static class Fonts
{
    static readonly Dictionary<FontRole, Font> cache = new Dictionary<FontRole, Font>();
    static readonly HashSet<string> warned = new HashSet<string>();
    static Font builtin;

    public static string PackOf(FontRole r)
    {
        switch (r)
        {
            case FontRole.Title: return "font-title";
            case FontRole.Italic: return "font-italic";
            case FontRole.Ui: return "font-ui";
            case FontRole.UiBold: return "font-uibold";
            case FontRole.Typewriter: return "font-type";
            case FontRole.Hand: return "font-hand";
            default: return "font-child";
        }
    }

    static FontRole FallbackOf(FontRole r)
    {
        switch (r)
        {
            case FontRole.Title: return FontRole.Italic;
            case FontRole.Italic: return FontRole.Title;
            case FontRole.Ui: return FontRole.Title;
            case FontRole.UiBold: return FontRole.Ui;
            case FontRole.Typewriter: return FontRole.Ui;
            case FontRole.Hand: return FontRole.Typewriter;
            default: return FontRole.Hand;
        }
    }

    public static float Scale(FontRole r)
    {
        switch (r)
        {
            case FontRole.Italic: return 1.10f;
            case FontRole.Ui: return 1.12f;
            case FontRole.UiBold: return 1.12f;
            case FontRole.Typewriter: return 0.92f;
            case FontRole.Hand: return 1.50f;
            case FontRole.Child: return 0.95f;
            default: return 1f;
        }
    }

    static Font Load(string pack)
    {
        try
        {
            var all = Resources.LoadAll<Font>("Downloaded/" + pack);
            if (all != null && all.Length > 0) return all[0];
        }
        catch (System.Exception) { }
        return null;
    }

    public static Font Get(FontRole role)
    {
        Font f;
        if (cache.TryGetValue(role, out f)) return f;
        f = Load(PackOf(role));
        if (f == null)
        {
            if (warned.Add(PackOf(role)))
                Debug.LogWarning("Fonts: pack '" + PackOf(role) + "' is missing, falling back. Check the 'Download optional assets' step of the build.");
            var r = role;
            for (int i = 0; i < 6 && f == null; i++)
            {
                r = FallbackOf(r);
                f = Load(PackOf(r));
            }
            if (f == null)
            {
                if (builtin == null) builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                f = builtin;
            }
        }
        cache[role] = f;
        return f;
    }

    public static bool AllPresent
    {
        get
        {
            foreach (FontRole r in System.Enum.GetValues(typeof(FontRole)))
                if (Load(PackOf(r)) == null) return false;
            return true;
        }
    }
}
