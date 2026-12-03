using System.Collections.Generic;
using UnityEngine;

// Every sound in the game is synthesised here (no audio files). Clips are built lazily and cached.
// Loops are cross-faded so they repeat without a click. Voices are formant-filtered noise/saw: murmurs, never words.
public static class ProcAudio
{
    const int SR = 22050;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static AudioClip Get(string key)
    {
        AudioClip c;
        if (cache.TryGetValue(key, out c)) return c;
        c = Build(key);
        cache[key] = c;
        return c;
    }

    public static bool Has(string key) { return cache.ContainsKey(key); }

    // ------------------------------------------------------------------ helpers
    static float Rnd(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }
    static float Rnd01(System.Random r) { return (float)r.NextDouble(); }

    class Res
    {
        float a, b1, b2, y1, y2;
        public Res(float f, float bw)
        {
            float r = Mathf.Exp(-Mathf.PI * bw / SR);
            float w = 2f * Mathf.PI * f / SR;
            b1 = 2f * r * Mathf.Cos(w); b2 = -r * r; a = 1f - r;
        }
        public float P(float x) { float y = a * x + b1 * y1 + b2 * y2; y2 = y1; y1 = y; return y; }
    }

    static AudioClip Mk(string name, float[] d, float peak)
    {
        float mx = 0.0001f;
        for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > mx) mx = a; }
        float g = peak / mx;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
        var c = AudioClip.Create(name, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    // d holds len + fade samples; the tail is cross-faded into the head
    static AudioClip MkLoop(string name, float[] d, int len, int fade, float peak)
    {
        var o = new float[len];
        for (int i = 0; i < len; i++) o[i] = d[i];
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            o[i] = o[i] * k + d[len + i] * (1f - k);
        }
        return Mk(name, o, peak);
    }

    static float Env(float t, float a, float decay) { return Mathf.Min(1f, t / Mathf.Max(0.0001f, a)) * Mathf.Exp(-t * decay); }

    // ------------------------------------------------------------------ builders
    static AudioClip Build(string key)
    {
        switch (key)
        {
            case "wind": return Wind();
            case "sea": return Sea();
            case "drone": return Drone();
            case "padOut": return Pad("padOut", new[] { 110f, 164.81f, 246.94f, 293.66f });
            case "padIn": return Pad("padIn", new[] { 73.42f, 110f, 155.56f, 196f });
            case "step_gravel": return StepGravel();
            case "step_wood": return StepWood();
            case "step_stone": return StepStone();
            case "step_grass": return StepGrass();
            case "step_water": return StepWater();
            case "creak": return Creak("creak", 1.3f, 170f, 11);
            case "door_open": return Creak("door_open", 1.6f, 130f, 23);
            case "gate": return Creak("gate", 2.3f, 95f, 37);
            case "door_close": return DoorClose();
            case "locked": return Locked();
            case "key": return Ping("key", new[] { 2200f, 2750f, 3300f }, 0.06f, 16f, 0.9f);
            case "pickup": return Ping("pickup", new[] { 523f, 784f }, 0.11f, 7f, 0.55f);
            case "paper": return Paper();
            case "ignite": return Ignite();
            case "flame": return Flame();
            case "snuff": return Snuff();
            case "click": return Click();
            case "drip": return Drip();
            case "bell": return Bell();
            case "horn": return Horn();
            case "whisper0": return Voice("whisper0", 2.4f, 101, false);
            case "whisper1": return Voice("whisper1", 2.8f, 202, false);
            case "whisper2": return Voice("whisper2", 2.0f, 303, false);
            case "voice0": return Voice("voice0", 6.0f, 11, true);
            case "voice1": return Voice("voice1", 6.5f, 22, true);
            case "voice2": return Voice("voice2", 5.5f, 33, true);
            case "heart": return Heart();
            case "knock": return Knock();
            case "static": return Static();
            case "ladder": return Ladder();
            case "hum": return Hum();
            default: return Mk(key, new float[SR / 10], 0.1f);
        }
    }

    static AudioClip Wind()
    {
        int n = SR * 10, fade = SR;
        var d = new float[n + fade];
        var r = new System.Random(7);
        float lp = 0f, lp2 = 0f;
        var w1 = new Res(620f, 160f); var w2 = new Res(1250f, 240f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float x = Rnd(r);
            float cut = 0.012f + 0.03f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 5.0f));
            lp += (x - lp) * cut; lp2 += (lp - lp2) * 0.25f;
            float gust = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 7.3f + 1f) * Mathf.Sin(2f * Mathf.PI * t / 3.1f);
            float whistle = (w1.P(x) * (0.5f + 0.5f * Mathf.Sin(t * 0.9f)) + w2.P(x) * (0.5f + 0.5f * Mathf.Sin(t * 0.55f + 2f))) * 0.9f;
            d[i] = lp2 * (0.4f + gust) * 3f + whistle;
        }
        return MkLoop("wind", d, n, fade, 0.8f);
    }

    static AudioClip Sea()
    {
        int n = SR * 14, fade = SR;
        var d = new float[n + fade];
        var r = new System.Random(8);
        float lp = 0f, lp2 = 0f, hp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float x = Rnd(r);
            lp += (x - lp) * 0.02f; lp2 += (lp - lp2) * 0.3f;
            hp += (x - hp) * 0.35f;
            float swell = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 7f), 2f);
            float swell2 = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 11f + 2f), 3f);
            d[i] = lp2 * (0.35f + swell * 0.9f) * 4f + (x - hp) * swell2 * 0.22f;
        }
        return MkLoop("sea", d, n, fade, 0.8f);
    }

    static AudioClip Drone()
    {
        int n = SR * 8, fade = SR / 2;
        var d = new float[n + fade];
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float a = Mathf.Sin(2f * Mathf.PI * 43f * t) + Mathf.Sin(2f * Mathf.PI * 43.7f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 86.3f * t + 1f) + 0.12f * Mathf.Sin(2f * Mathf.PI * 129f * t);
            float m = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 4f);
            d[i] = a * m;
        }
        return MkLoop("drone", d, n, fade, 0.7f);
    }

    static AudioClip Pad(string name, float[] freqs)
    {
        int n = SR * 16, fade = SR * 2;
        var d = new float[n + fade];
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            for (int v = 0; v < freqs.Length; v++)
            {
                float e = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / (8f + v * 2.5f) + v * 1.7f);
                e *= e;
                float f = freqs[v] * (1f + 0.003f * Mathf.Sin(2f * Mathf.PI * t * (0.2f + v * 0.05f)));
                float ph = 2f * Mathf.PI * f * t;
                s += (Mathf.Sin(ph) + 0.3f * Mathf.Sin(2f * ph) + 0.12f * Mathf.Sin(3f * ph)) * e;
                s += 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.004f * t) * e;
            }
            d[i] = s;
        }
        return MkLoop(name, d, n, fade, 0.6f);
    }

    static AudioClip StepGravel()
    {
        int n = (int)(SR * 0.3f);
        var d = new float[n];
        var r = new System.Random(101);
        float hp = 0f;
        for (int b = 0; b < 9; b++)
        {
            int start = (int)(Rnd01(r) * SR * 0.16f);
            float amp = 0.5f + 0.5f * Rnd01(r);
            float dec = 90f + 120f * Rnd01(r);
            for (int i = 0; i < SR * 0.08f && start + i < n; i++)
            {
                float t = i / (float)SR;
                float x = Rnd(r);
                hp += (x - hp) * 0.5f;
                d[start + i] += (x - hp) * Mathf.Exp(-t * dec) * amp;
            }
        }
        return Mk("step_gravel", d, 0.7f);
    }

    static AudioClip StepWood()
    {
        int n = (int)(SR * 0.35f);
        var d = new float[n];
        var r = new System.Random(102);
        float lp = 0f;
        var res = new Res(520f, 140f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float x = Rnd(r);
            lp += (x - lp) * 0.12f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 92f * t) * Mathf.Exp(-t * 24f) * 0.9f + lp * Mathf.Exp(-t * 34f) * 1.2f + res.P(x) * Mathf.Exp(-t * 14f) * 1.4f;
        }
        return Mk("step_wood", d, 0.75f);
    }

    static AudioClip StepStone()
    {
        int n = (int)(SR * 0.3f);
        var d = new float[n];
        var r = new System.Random(103);
        float hp = 0f;
        var res = new Res(1800f, 300f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float x = Rnd(r);
            hp += (x - hp) * 0.4f;
            d[i] = (x - hp) * Mathf.Exp(-t * 90f) * 0.8f + res.P(x) * Mathf.Exp(-t * 30f) * 2.2f + Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 40f) * 0.4f;
        }
        return Mk("step_stone", d, 0.7f);
    }

    static AudioClip StepGrass()
    {
        int n = (int)(SR * 0.3f);
        var d = new float[n];
        var r = new System.Random(104);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += (Rnd(r) - lp) * 0.09f;
            d[i] = lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.22f)) * 2f;
        }
        return Mk("step_grass", d, 0.5f);
    }

    static AudioClip StepWater()
    {
        int n = (int)(SR * 0.6f);
        var d = new float[n];
        var r = new System.Random(105);
        var res = new Res(900f, 500f);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float x = Rnd(r);
            lp += (x - lp) * 0.2f;
            float bub = Mathf.Sin(2f * Mathf.PI * (500f + 900f * t) * t) * Mathf.Exp(-t * 12f) * 0.3f * (Rnd01(r) > 0.995f ? 3f : 1f);
            d[i] = res.P(x) * Env(t, 0.01f, 7f) * 3f + lp * Env(t, 0.02f, 9f) + bub;
        }
        return Mk("step_water", d, 0.6f);
    }

    static AudioClip Creak(string name, float len, float f0, int seed)
    {
        int n = (int)(SR * len);
        var d = new float[n];
        var r = new System.Random(seed);
        float ph = 0f;
        var f1 = new Res(650f, 200f); var f2 = new Res(1400f, 350f);
        float a1 = 1.5f + Rnd01(r) * 1.5f, a2 = 4f + Rnd01(r) * 3f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = f0 + f0 * 0.35f * Mathf.Sin(2f * Mathf.PI * a1 * t) + f0 * 0.15f * Mathf.Sin(2f * Mathf.PI * a2 * t);
            ph += f / SR;
            float saw = 2f * (ph - Mathf.Floor(ph)) - 1f;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t / len), 0.7f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 9f * t + seed));
            float x = Rnd(r);
            d[i] = (f1.P(saw) * 1.6f + f2.P(saw) * 1.1f + x * 0.12f) * env;
        }
        return Mk(name, d, 0.55f);
    }

    static AudioClip DoorClose()
    {
        int n = (int)(SR * 0.7f);
        var d = new float[n];
        var r = new System.Random(55);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += (Rnd(r) - lp) * 0.1f;
            float latch = t > 0.09f ? (Mathf.Sin(2f * Mathf.PI * 1500f * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 90f) * 0.25f) : 0f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 68f * t) * Mathf.Exp(-t * 11f) + lp * Mathf.Exp(-t * 25f) * 1.5f + latch;
        }
        return Mk("door_close", d, 0.8f);
    }

    static AudioClip Locked()
    {
        int n = (int)(SR * 0.5f);
        var d = new float[n];
        var r = new System.Random(56);
        float[] times = { 0f, 0.09f, 0.17f };
        for (int k = 0; k < times.Length; k++)
            for (int i = 0; i < SR * 0.2f; i++)
            {
                int idx = (int)(times[k] * SR) + i;
                if (idx >= n) break;
                float t = i / (float)SR;
                d[idx] += (Mathf.Sin(2f * Mathf.PI * (880f + k * 190f) * t) * 0.6f + Rnd(r) * 0.4f) * Mathf.Exp(-t * 55f);
            }
        return Mk("locked", d, 0.6f);
    }

    static AudioClip Ping(string name, float[] freqs, float spacing, float decay, float peak)
    {
        int n = (int)(SR * (0.4f + spacing * freqs.Length));
        var d = new float[n];
        for (int k = 0; k < freqs.Length; k++)
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR - k * spacing;
                if (t < 0f) continue;
                d[i] += (Mathf.Sin(2f * Mathf.PI * freqs[k] * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * freqs[k] * 2.7f * t)) * Env(t, 0.003f, decay);
            }
        return Mk(name, d, peak);
    }

    static AudioClip Paper()
    {
        int n = (int)(SR * 0.45f);
        var d = new float[n];
        var r = new System.Random(57);
        var res = new Res(3200f, 1800f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float burst = (Mathf.Sin(t * 70f) > 0.2f ? 1f : 0.2f) * Env(t, 0.01f, 6f);
            d[i] = res.P(Rnd(r)) * burst * 3f;
        }
        return Mk("paper", d, 0.5f);
    }

    static AudioClip Ignite()
    {
        int n = (int)(SR * 1.1f);
        var d = new float[n];
        var r = new System.Random(58);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += (Rnd(r) - lp) * (0.05f + 0.25f * Mathf.Clamp01(t / 0.3f));
            float env = Mathf.Clamp01(t / 0.22f) * Mathf.Exp(-Mathf.Max(0f, t - 0.22f) * 3.2f);
            d[i] = lp * env * 3f + Mathf.Sin(2f * Mathf.PI * 58f * t) * env * 0.25f;
        }
        return Mk("ignite", d, 0.7f);
    }

    static AudioClip Flame()
    {
        int n = SR * 3, fade = SR / 3;
        var d = new float[n + fade];
        var r = new System.Random(59);
        float lp = 0f, ck = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            lp += (Rnd(r) - lp) * 0.025f;
            if (Rnd01(r) > 0.9965f) ck = 0.6f + 0.4f * Rnd01(r);
            ck *= 0.985f;
            d[i] = lp * 1.8f + Rnd(r) * ck * 0.5f;
        }
        return MkLoop("flame", d, n, fade, 0.5f);
    }

    static AudioClip Snuff()
    {
        int n = (int)(SR * 0.5f);
        var d = new float[n];
        var r = new System.Random(60);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += (Rnd(r) - lp) * Mathf.Lerp(0.3f, 0.04f, t / 0.5f);
            d[i] = lp * Env(t, 0.01f, 7f) * 3f;
        }
        return Mk("snuff", d, 0.5f);
    }

    static AudioClip Click()
    {
        int n = (int)(SR * 0.12f);
        var d = new float[n];
        var r = new System.Random(61);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            d[i] = Mathf.Sin(2f * Mathf.PI * 1350f * t) * Mathf.Exp(-t * 80f) * 0.7f + Rnd(r) * Mathf.Exp(-t * 220f) * 0.5f;
        }
        return Mk("click", d, 0.5f);
    }

    static AudioClip Drip()
    {
        int n = (int)(SR * 0.4f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = 1100f * Mathf.Exp(-t * 14f) + 380f;
            d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 26f);
        }
        return Mk("drip", d, 0.45f);
    }

    static AudioClip Bell()
    {
        int n = SR * 6;
        var d = new float[n];
        float[] ratio = { 0.5f, 1f, 1.19f, 1.56f, 2f, 2.74f, 3f, 4.1f };
        float[] amp = { 0.9f, 1f, 0.7f, 0.5f, 0.45f, 0.3f, 0.2f, 0.12f };
        float[] dec = { 0.8f, 1.0f, 1.4f, 1.8f, 2.2f, 3f, 3.5f, 4.5f };
        for (int k = 0; k < ratio.Length; k++)
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                d[i] += Mathf.Sin(2f * Mathf.PI * 233f * ratio[k] * t) * amp[k] * Env(t, 0.004f, dec[k]);
            }
        return Mk("bell", d, 0.7f);
    }

    static AudioClip Horn()
    {
        int n = SR * 4;
        var d = new float[n];
        float ph = 0f;
        var r1 = new Res(130f, 60f); var r2 = new Res(260f, 90f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            ph += (58f + 2f * Mathf.Sin(t * 3f)) / SR;
            float saw = 2f * (ph - Mathf.Floor(ph)) - 1f;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t / 4f), 0.8f);
            d[i] = (r1.P(saw) * 2f + r2.P(saw) * 1.2f) * env;
        }
        return Mk("horn", d, 0.7f);
    }

    // formant-filtered murmur: breathy whisper (voiced=false) or garbled radio voice (voiced=true)
    static AudioClip Voice(string name, float len, int seed, bool voiced)
    {
        int n = (int)(SR * len);
        var d = new float[n];
        var r = new System.Random(seed);
        float t0 = 0.12f;
        float ph = 0f;
        float lpOut = 0f, lpIn = 0f;
        while (t0 < len - 0.3f)
        {
            float dur = 0.14f + 0.2f * Rnd01(r);
            float f1 = 350f + 500f * Rnd01(r), f2 = 900f + 1500f * Rnd01(r);
            var a = new Res(f1, 120f); var b = new Res(f2, 220f);
            float f0 = 105f + 45f * Rnd01(r);
            int s0 = (int)(t0 * SR), s1 = Mathf.Min(n, (int)((t0 + dur) * SR));
            for (int i = s0; i < s1; i++)
            {
                float u = (i - s0) / (float)(s1 - s0);
                float env = Mathf.Sin(Mathf.PI * u);
                env *= env;
                float x = Rnd(r);
                float src;
                if (voiced)
                {
                    ph += f0 * (1f + 0.06f * Mathf.Sin(u * 9f)) / SR;
                    src = (2f * (ph - Mathf.Floor(ph)) - 1f) * 0.8f + x * 0.25f;
                }
                else src = x;
                d[i] += (a.P(src) * 1.4f + b.P(src) * 1.0f) * env;
            }
            t0 += dur + 0.04f + 0.22f * Rnd01(r);
        }
        if (voiced)
        {
            // telephone band + crunch + hiss
            for (int i = 0; i < n; i++)
            {
                lpIn += (d[i] - lpIn) * 0.45f;
                lpOut += (lpIn - lpOut) * 0.5f;
                float v = lpIn - lpOut * 0.0f;
                v = Mathf.Round(v * 24f) / 24f;
                d[i] = v + Rnd(r) * 0.03f;
            }
        }
        return Mk(name, d, voiced ? 0.6f : 0.4f);
    }

    static AudioClip Heart()
    {
        int n = (int)(SR * 1.0f);
        var d = new float[n];
        var r = new System.Random(62);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += (Rnd(r) - lp) * 0.05f;
            float t2 = t - 0.3f;
            d[i] = (Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 14f) + lp * Mathf.Exp(-t * 30f) * 2f)
                 + (t2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 46f * t2) * Mathf.Exp(-t2 * 16f) * 0.7f) : 0f);
        }
        return Mk("heart", d, 0.9f);
    }

    static AudioClip Knock()
    {
        int n = (int)(SR * 0.5f);
        var d = new float[n];
        var r = new System.Random(63);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += (Rnd(r) - lp) * 0.07f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 138f * t) * Mathf.Exp(-t * 28f) + lp * Mathf.Exp(-t * 55f) * 2f;
        }
        return Mk("knock", d, 0.8f);
    }

    static AudioClip Static()
    {
        int n = SR * 4, fade = SR / 4;
        var d = new float[n + fade];
        var r = new System.Random(64);
        float lp = 0f, ck = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float x = Rnd(r);
            lp += (x - lp) * 0.55f;
            if (Rnd01(r) > 0.999f) ck = 1f;
            ck *= 0.97f;
            d[i] = lp * (0.35f + ck * 0.9f);
        }
        return MkLoop("static", d, n, fade, 0.5f);
    }

    static AudioClip Ladder()
    {
        int n = (int)(SR * 0.9f);
        var d = new float[n];
        var r = new System.Random(65);
        float[] times = { 0f, 0.22f, 0.45f };
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < SR * 0.4f; i++)
            {
                int idx = (int)(times[k] * SR) + i;
                if (idx >= n) break;
                float t = i / (float)SR;
                d[idx] += (Mathf.Sin(2f * Mathf.PI * (420f + k * 70f) * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * (1130f + k * 60f) * t) + Rnd(r) * 0.2f) * Mathf.Exp(-t * 22f);
            }
        return Mk("ladder", d, 0.6f);
    }

    static AudioClip Hum()
    {
        int n = SR * 8, fade = SR;
        var d = new float[n + fade];
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float s = Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 110.4f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 165f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 220.8f * t);
            d[i] = s * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3f * t));
        }
        return MkLoop("hum", d, n, fade, 0.8f);
    }
}
