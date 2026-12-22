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

    public static AudioClip Scratch(float length, int seed, int strokes)
    {
        var d = new float[(int)(SR * length)];
        var r = new System.Random(seed);
        float slot = length / strokes;
        for (int s = 0; s < strokes; s++)
        {
            int start = (int)(s * slot * SR);
            int n = (int)(slot * SR * (0.72f + 0.2f * (float)r.NextDouble()));
            float f0 = 2500f + 1200f * (float)r.NextDouble(), f1 = 800f + 500f * (float)r.NextDouble();
            var a = new Res(f0, 90f);
            var b = new Res(f0 * 1.53f, 140f);
            var body = new Res(210f + 60f * s, 50f);
            float grain = 0f, phase = 0f;
            for (int i = 0; i < n && start + i < d.Length; i++)
            {
                float u = i / (float)n;
                if ((i & 63) == 0)
                {
                    float f = Mathf.Lerp(f0, f1, u) * (1f + 0.07f * Noise(r));
                    a.Tune(f, 80f);
                    b.Tune(f * 1.53f, 130f);
                }
                phase += Mathf.Lerp(95f, 34f, u) * (1f + 0.5f * Noise(r)) / SR;
                if (phase >= 1f) { phase -= 1f; grain = 0.6f + 0.6f * (float)r.NextDouble(); }
                grain *= 0.988f;
                float env = Mathf.Min(1f, u * 14f) * Mathf.Min(1f, (1f - u) * 5f);
                float x = Noise(r) * (0.2f + grain);
                d[start + i] += (a.P(x) * 2.2f + b.P(x) * 1.3f + body.P(x) * 1.6f) * env;
            }
        }
        return Finish("scratch" + seed, d, 2.2f);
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
        var d = new float[(int)(SR * 1.4f)];
        var r = new System.Random(907);
        var a = new Res(1400f, 260f);
        var b = new Res(2900f, 400f);
        float p1 = 0f, p2 = 0f, p3 = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float rise = Mathf.Clamp01(t / 0.35f);
            float wob = 1f + 0.08f * Mathf.Sin(t * 190f) + 0.05f * Noise(r);
            p1 += Mathf.Lerp(220f, 720f, rise) * wob / SR;
            p2 += Mathf.Lerp(233f, 1010f, rise) * wob / SR;
            p3 += Mathf.Lerp(95f, 52f, rise) / SR;
            float saw = (p1 - Mathf.Floor(p1)) + (p2 - Mathf.Floor(p2)) - 1f;
            float x = saw + Noise(r) * 0.7f;
            float env = Mathf.Min(1f, t / 0.02f) * (0.55f + 0.45f * rise);
            d[i] = (a.P(x) * 2f + b.P(x) * 1.6f + saw * 0.5f + Mathf.Sin(2f * Mathf.PI * p3) * 0.8f) * env;
        }
        return Finish("shriek", d, 4f);
    }
}
