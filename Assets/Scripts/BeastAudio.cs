using UnityEngine;

public static class BeastAudio
{
    const int SR = 22050;

    class Res
    {
        float a, b1, b2, y1, y2;
        public Res(float f, float bw) { Tune(f, bw); }
        public void Tune(float f, float bw)
        {
            float r = Mathf.Exp(-Mathf.PI * bw / SR);
            b1 = 2f * r * Mathf.Cos(2f * Mathf.PI * f / SR);
            b2 = -r * r;
            a = 1f - r;
        }
        public float P(float x) { float y = a * x + b1 * y1 + b2 * y2; y2 = y1; y1 = y; return y; }
    }

    static float Noise(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }

    static AudioClip Finish(string name, float[] d, float drive)
    {
        float max = 0.0001f;
        for (int i = 0; i < d.Length; i++) max = Mathf.Max(max, Mathf.Abs(d[i]));
        for (int i = 0; i < d.Length; i++)
        {
            float x = d[i] / max * drive;
            d[i] = x / (1f + Mathf.Abs(x)) * (1f + drive) / drive * 0.95f;
            int edge = Mathf.Min(i, d.Length - 1 - i);
            if (edge < 110) d[i] *= edge / 110f;
        }
        var c = AudioClip.Create(name, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    const int Fine = 44100;

    class Band
    {
        float b0, a1, a2, x1, x2, y1, y2;
        public Band(float f, float q) { Tune(f, q); }
        public void Tune(float f, float q)
        {
            float w = 2f * Mathf.PI * f / Fine;
            float al = Mathf.Sin(w) / (2f * q);
            b0 = al / (1f + al);
            a1 = -2f * Mathf.Cos(w) / (1f + al);
            a2 = (1f - al) / (1f + al);
        }
        public float P(float x)
        {
            float y = b0 * (x - x2) - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    class Dice
    {
        uint state;
        public Dice(int seed) { state = (uint)seed * 7919u + 12345u; }
        public float Next() { state = state * 1664525u + 1013904223u; return (state >> 8) / 16777216f; }
        public float Sign() { return Next() * 2f - 1f; }
        public float Range(float a, float b) { return a + (b - a) * Next(); }
    }

    public static AudioClip Scratch(float length, int seed, float loudness, string recording)
    {
        var real = Resources.Load<AudioClip>(recording);
        if (real != null) return real;

        int n = (int)(Fine * length);
        var d = new float[n];
        var r = new Dice(seed);
        var edge = new Band(1850f, 1.1f);
        var grain = new Band(3300f, 1.0f);
        var stone = new Band(620f, 2.2f);
        float pace = 0.8f, paceAim = 0.8f, rough = 0.5f, roughAim = 0.5f, rumble = 0f, smooth = 0f, tick = 0f;
        int paceHold = 0, roughHold = 0;
        float[] catches = { r.Range(0.26f, 0.34f) * length, r.Range(0.6f, 0.7f) * length };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Fine;
            if (paceHold-- <= 0)
            {
                paceHold = (int)(r.Range(0.3f, 0.7f) * Fine);
                paceAim = r.Range(0.55f, 1f);
            }
            if (roughHold-- <= 0)
            {
                roughHold = (int)(r.Range(0.008f, 0.035f) * Fine);
                roughAim = r.Range(0.25f, 1f);
            }
            pace += (paceAim - pace) * 0.00015f;
            rough += (roughAim - rough) * 0.006f;

            float speed = pace * Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((length - t) / 0.35f);
            for (int c = 0; c < catches.Length; c++)
            {
                float since = t - catches[c];
                if (since > 0f && since < 0.22f) speed *= 0.04f;
                else if (since >= 0.22f && since < 0.42f) speed *= 1f + 0.6f * (1f - (since - 0.22f) / 0.2f);
                if (i == (int)((catches[c] + 0.22f) * Fine)) tick = 7f;
            }

            if (r.Next() < speed * 1100f / Fine)
            {
                float v = r.Next();
                tick += r.Sign() * (0.3f + v * v * v * 3.5f);
            }
            float x = tick + r.Sign() * 0.11f * speed * rough;
            tick *= 0.82f;
            x *= 0.35f + rough * 0.65f;

            rumble += (r.Sign() * speed - rumble) * 0.014f;
            float y = edge.P(x) * 1.3f + grain.P(x) * 0.55f + stone.P(x) * 1.2f + rumble * 0.22f;
            smooth += (y - smooth) * 0.55f;
            d[i] = smooth;
        }

        var wet = (float[])d.Clone();
        int[] delays = { Fine * 29 / 1000, Fine * 53 / 1000, Fine * 89 / 1000 };
        float[] gains = { 0.22f, 0.14f, 0.09f };
        for (int e = 0; e < 3; e++)
        {
            float soft = 0f;
            for (int i = delays[e]; i < n; i++)
            {
                soft += (d[i - delays[e]] - soft) * 0.25f;
                wet[i] += soft * gains[e];
            }
        }

        double power = 0.0;
        for (int i = 0; i < n; i++) power += wet[i] * wet[i];
        float scale = loudness / Mathf.Max(0.00001f, Mathf.Sqrt((float)(power / n)));
        for (int i = 0; i < n; i++)
        {
            float v = wet[i] * scale / 0.4f;
            wet[i] = 0.4f * v / (1f + Mathf.Abs(v) * 0.5f);
            int rim = Mathf.Min(i, n - 1 - i);
            if (rim < 900) wet[i] *= rim / 900f;
        }
        var clip = AudioClip.Create("scratch" + seed, n, 1, Fine, false);
        clip.SetData(wet, 0);
        return clip;
    }

    public static AudioClip Breath()
    {
        var d = new float[SR * 3];
        var r = new System.Random(511);
        var a = new Res(320f, 180f);
        var b = new Res(760f, 260f);
        float phase = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            phase += (31f + 5f * Mathf.Sin(t * 3.7f)) / SR;
            float pulse = Mathf.Pow(1f - (phase - Mathf.Floor(phase)), 3f);
            float env = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI / 1.5f)), 0.7f);
            float x = pulse * 0.9f + Noise(r) * 0.18f;
            d[i] = (a.P(x) * 1.5f + b.P(x) + Mathf.Sin(2f * Mathf.PI * 41f * t) * 0.04f) * env;
        }
        return Finish("breath", d, 1.5f);
    }

    public static AudioClip Shriek()
    {
        const float burst = 0.97f;
        int n = (int)(Fine * 1.95f);
        var d = new float[n];
        var r = new Dice(2213);
        var mouth = new Band(400f, 5f);
        var throat = new Band(1100f, 6f);
        var teeth = new Band(2400f, 6f);
        var chest = new Band(170f, 2.5f);
        float wait = 0f, kick = 0f, pulse = 0f, size = 1f;
        float gurgle = 1f, gurgleAim = 1f, lurch = 0f, lurchAim = 0f, low = 0f;
        int gurgleHold = 0, lurchHold = 0, count = 0;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Fine;
            float roar = Mathf.Clamp01((t - burst) / 0.07f);
            float after = Mathf.Max(0f, t - burst);

            if (gurgleHold-- <= 0)
            {
                gurgleHold = (int)(r.Range(0.025f, 0.075f) * Fine);
                gurgleAim = r.Range(0.3f, 1f);
            }
            if (lurchHold-- <= 0)
            {
                lurchHold = (int)(r.Range(0.07f, 0.19f) * Fine);
                lurchAim = r.Sign();
            }
            gurgle += (gurgleAim - gurgle) * 0.006f;
            lurch += (lurchAim - lurch) * 0.001f;

            float rate = Mathf.Lerp(19f + 15f * (t / burst), 76f - after * 18f, roar) * (1f + lurch * 0.22f);
            wait -= 1f;
            if (wait <= 0f)
            {
                count++;
                wait = Fine / rate * (1f + r.Sign() * Mathf.Lerp(0.45f, 0.24f, roar));
                size = r.Range(0.45f, 1f) * (count % 2 == 0 ? 1f : Mathf.Lerp(0.85f, 0.45f, roar));
                kick = size;
            }
            pulse += (kick - pulse) * 0.2f;
            kick *= Mathf.Lerp(0.975f, 0.988f, roar);

            if ((i & 63) == 0)
            {
                float open = Mathf.Sin(Mathf.Clamp01(after / 0.8f) * Mathf.PI);
                mouth.Tune(Mathf.Lerp(390f, 330f + 400f * open, roar) * (1f + lurch * 0.1f), 4.5f);
                throat.Tune(Mathf.Lerp(1050f, 780f + 450f * open, roar) * (1f - lurch * 0.08f), 5f);
                teeth.Tune(2350f + lurch * 250f, 6f);
            }

            float hiss = r.Sign();
            float x = pulse * 3f + hiss * (pulse * 1.6f + 0.22f * roar);
            float voice = mouth.P(x) * 2.2f + throat.P(x) * 1.3f + teeth.P(x) * 0.45f + chest.P(x) * 1.8f;

            low += (r.Sign() - low) * 0.012f;
            float deep = (Mathf.Sin(2f * Mathf.PI * (43f + lurch * 7f) * t) * 0.35f + low * 2.2f) * roar * gurgle;

            float rise = 0.22f + 0.2f * (t / burst);
            float level = Mathf.Lerp(rise, 1f, roar) * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((n - i) / (0.15f * Fine));
            float drive = Mathf.Lerp(1.4f, 4.5f, roar);
            float wet = Mathf.Lerp(1f, 0.45f + 0.55f * gurgle, roar);
            d[i] = (float)System.Math.Tanh((voice * wet + deep) * drive) * level;
        }

        var mix = (float[])d.Clone();
        int[] delays = { Fine * 31 / 1000, Fine * 57 / 1000 };
        float[] gains = { 0.2f, 0.12f };
        for (int e = 0; e < 2; e++)
            for (int i = delays[e]; i < n; i++) mix[i] += d[i - delays[e]] * gains[e];

        float max = 0.0001f, soft = 0f;
        for (int i = 0; i < n; i++)
        {
            soft += (mix[i] - soft) * 0.5f;
            mix[i] = soft;
            max = Mathf.Max(max, Mathf.Abs(soft));
        }
        for (int i = 0; i < n; i++) mix[i] *= 0.9f / max;
        var clip = AudioClip.Create("shriek", n, 1, Fine, false);
        clip.SetData(mix, 0);
        return clip;
    }
}
