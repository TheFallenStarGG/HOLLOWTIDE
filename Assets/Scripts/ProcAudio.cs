using System.Collections.Generic;
using UnityEngine;

public static class ProcAudio
{
    static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
    static readonly Dictionary<string, int> last = new Dictionary<string, int>();

    public static AudioClip Get(string key)
    {
        var set = Set(key);
        int v = 0;
        if (set.Length > 1)
        {
            int prev;
            if (!last.TryGetValue(key, out prev)) prev = -1;
            v = Random.Range(0, set.Length);
            if (v == prev) v = (v + 1) % set.Length;
            last[key] = v;
        }
        if (set[v] == null) set[v] = Make(key, v);
        return set[v];
    }

    public static bool Has(string key) { return cache.ContainsKey(key); }

    public static int Count(string key) { return Set(key).Length; }

    public static void Warm(string key, int v)
    {
        var set = Set(key);
        if (v >= 0 && v < set.Length && set[v] == null) set[v] = Make(key, v);
    }

    static AudioClip[] Set(string key)
    {
        AudioClip[] set;
        if (cache.TryGetValue(key, out set)) return set;
        set = new AudioClip[SoundSynth.Variants(key)];
        cache[key] = set;
        return set;
    }

    static AudioClip Make(string key, int v)
    {
        var d = SoundSynth.Build(key, v);
        var c = AudioClip.Create(key + v, d.Length, 1, SoundSynth.SR, false);
        c.SetData(d, 0);
        return c;
    }
}
